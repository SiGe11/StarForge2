// BuildMac.cs — builds the macOS player for Apple silicon (MacBook Neo, A18 Pro).
//
// IL2CPP is used when this editor has the macOS IL2CPP variation installed and
// a C++ toolchain is present (it compiles the sim and AI to native code, which
// matters on a 2-performance-core CPU); otherwise the build falls back to Mono
// and says so.
//
// The icon is Art/AppIcon.png (made by Tools/make_app_icon.py): Apple's icon
// grid with transparent corners. After a build the bundle is touched and
// re-registered with Launch Services, because Unity rebuilds into the same
// bundle without changing its date and macOS otherwise keeps showing whatever
// icon it cached the first time it saw the app -- here, none.
using System;
using System.Diagnostics;
using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace StarForge.EditorTools
{
    public static class BuildMac
    {
        /// <summary>Named after the game's title, Quenchstone (Builds/StarForge.app until 2026-12-04): the bundle's file
        /// name is what Finder, the Dock and the executable inside it are called.</summary>
        public const string OutputPath = "Builds/Quenchstone.app";
        /// <summary>The headless evaluation's player (-sfeval, Tools/player_eval.py): a build of its own, so the
        /// user's Builds/Quenchstone.app is never replaced by it, and runs go from a copy of it. Never shipped, so it
        /// keeps its old name (player_eval.py and the queue's snapshots look for it).</summary>
        public const string EvalPath = "Builds/eval/StarForge.app";
        public const string IconPath = "Assets/StarForge/Art/AppIcon.png";

        [MenuItem("StarForge/Build macOS Player (Apple silicon)", priority = 60)]
        public static void BuildMenu() => Build(true);

        /// <summary>Builds <see cref="EvalPath"/> (`editor.sh call StarForge.EditorTools.BuildMac.BuildEval`); Mono,
        /// as the Editor runs the evaluation. Returns the result line.</summary>
        public static string BuildEval()
        {
            var s = Build(false, EvalPath).summary;
            string id = s.result == BuildResult.Succeeded ? GiveOwnId(EvalPath) : "";
            return $"{s.result}: {s.outputPath}, {s.totalTime.TotalSeconds:0}s, {s.totalErrors} errors{id}";
        }

        /// <summary>BuildEval, then an APFS clone of it under Builds/eval/snap/&lt;stamp&gt;/ for the queue's player lane
        /// (`queue.py player-eval`): the clone is taken inside the job, so a later build cannot replace it before the
        /// run starts. Last line `snapshot: &lt;absolute path&gt;` on success; the queue removes the folder after the run.</summary>
        public static string BuildEvalSnapshot()
        {
            string r = BuildEval();
            if (!r.StartsWith(nameof(BuildResult.Succeeded), StringComparison.Ordinal)) return r;
            string dir = Path.GetFullPath(Path.Combine("Builds", "eval", "snap", DateTime.Now.ToString("yyyyMMdd-HHmmss-fff")));
            string dst = Path.Combine(dir, "StarForge.app");
            try
            {
                Directory.CreateDirectory(dir);
                using var p = Process.Start(new ProcessStartInfo("/bin/cp", $"-cR \"{Path.GetFullPath(EvalPath)}\" \"{dst}\"")
                    { UseShellExecute = false, CreateNoWindow = true });
                bool ok = p != null && p.WaitForExit(120000) && p.ExitCode == 0 && Directory.Exists(dst);
                return r + (ok ? $"\nsnapshot: {dst}" : "\nsnapshot failed (cp)");
            }
            catch (Exception e)
            {
                return r + "\nsnapshot failed: " + e.Message;
            }
        }

        /// <summary>The eval copy under its own bundle id (com.starforge.eval), set in its Info.plist and re-signed ad
        /// hoc: launched by hand it would write the user's com.starforge.game prefs, and Launch Services would hold two
        /// apps by the user's id. Not through PlayerSettings, which would leave ProjectSettings.asset changed.</summary>
        static string GiveOwnId(string app)
        {
            string full = Path.GetFullPath(app), plist = Path.Combine(full, "Contents", "Info.plist");
            if (!File.Exists("/usr/bin/plutil") || !File.Exists(plist)) return ", bundle id left (no plutil)";
            bool Run(string exe, string args)
            {
                using var p = Process.Start(new ProcessStartInfo(exe, args) { UseShellExecute = false, CreateNoWindow = true });
                return p != null && p.WaitForExit(60000) && p.ExitCode == 0;
            }
            try
            {
                if (!Run("/usr/bin/plutil", $"-replace CFBundleIdentifier -string com.starforge.eval \"{plist}\"")) return ", BUNDLE ID NOT SET";
                return Run("/usr/bin/codesign", $"--force --deep --sign - \"{full}\"") ? ", bundle id com.starforge.eval" : ", RE-SIGN FAILED";
            }
            catch (Exception e) { return ", bundle id: " + e.Message; }
        }

        public static BuildReport Build(bool preferIl2Cpp, string output = OutputPath)
        {
            var target = NamedBuildTarget.Standalone;
            bool il2cpp = preferIl2Cpp && Il2CppAvailable();
            PlayerSettings.SetScriptingBackend(target, il2cpp ? ScriptingImplementation.IL2CPP : ScriptingImplementation.Mono2x);
            if (il2cpp) PlayerSettings.SetIl2CppCodeGeneration(target, Il2CppCodeGeneration.OptimizeSpeed);
            UnityEditor.OSXStandalone.UserBuildSettings.architecture = OSArchitecture.ARM64;
            PlayerSettings.SetManagedStrippingLevel(target, ManagedStrippingLevel.Low);
            PlayerSettings.macOS.buildNumber = "1";
            PlayerSettings.bundleVersion = "1.0";
            PlayerSettings.SetApplicationIdentifier(target, "com.starforge.game");
            // CPU, GPU and present-wait times per frame (FrameTimingManager) for the
            // benchmark: frame times alone could not tell the game's cost from the wait for
            // the display, when runs came out as 8 and 80 ms frames.
            PlayerSettings.enableFrameTimingStats = true;
            ConfigureIcon();

            Directory.CreateDirectory(Path.GetDirectoryName(output));
            var options = new BuildPlayerOptions
            {
                scenes = new[] { MapBuilder.ScenePath },
                locationPathName = output,
                target = BuildTarget.StandaloneOSX,
                targetGroup = BuildTargetGroup.Standalone,
                options = BuildOptions.None
            };
            var report = BuildPipeline.BuildPlayer(options);
            var s = report.summary;
            string hardening = "";
            if (s.result == BuildResult.Succeeded && output == OutputPath) hardening = Harden(output);   // the release app only: the eval copy stays as it was
            if (s.result == BuildResult.Succeeded && output == OutputPath) RefreshIcon(output);   // not the eval copy: one app for Launch Services
            UnityEngine.Debug.Log($"[StarForge] macOS build {s.result}: {s.outputPath}  " +
                      $"{s.totalSize / (1024f * 1024f):0.0} MB, {s.totalTime.TotalSeconds:0}s, " +
                      $"backend {(il2cpp ? "IL2CPP" : "Mono")}, {s.totalErrors} errors, {s.totalWarnings} warnings{hardening}");
            return report;
        }

        // ------------------------------------------------------------ release hardening (free: no paid certificate)
        static bool Run(string exe, string args)
        {
            using var p = Process.Start(new ProcessStartInfo(exe, args) { UseShellExecute = false, CreateNoWindow = true });
            return p != null && p.WaitForExit(120000) && p.ExitCode == 0;
        }

        public const string EntitlementsPath = "Tools/entitlements.plist";

        /// <summary>The release app's free hardening, after the build: Info.plist says the game makes no insecure network
        /// connection (NSAllowsArbitraryLoads false; it makes none), the bundle is re-signed ad hoc with the hardened
        /// runtime and only the two entitlements Mono needs (Tools/entitlements.plist; never get-task-allow), and a SHA-256
        /// sums file is written for the zip a release would ship. Not notarised, no Developer ID: macOS still warns on
        /// first launch. Returns a log suffix; a step that fails is named, never fatal (the build itself stands).</summary>
        static string Harden(string app)
        {
            string full = Path.GetFullPath(app), plist = Path.Combine(full, "Contents", "Info.plist"), note = "";
            try
            {
                const string pb = "/usr/libexec/PlistBuddy";
                Run(pb, $"-c \"Delete :NSAppTransportSecurity\" \"{plist}\"");   // absent the first time: that failure is fine
                bool ats = Run(pb, $"-c \"Add :NSAppTransportSecurity dict\" -c \"Add :NSAppTransportSecurity:NSAllowsArbitraryLoads bool false\" \"{plist}\"");
                string ent = Path.GetFullPath(EntitlementsPath);
                bool signed = File.Exists(ent) && Run("/usr/bin/codesign", $"--force --deep --options runtime --entitlements \"{ent}\" --sign - \"{full}\"")
                              && Run("/usr/bin/codesign", $"--verify --deep --strict \"{full}\"");
                note = $", hardened runtime {(signed ? "ok (ad hoc)" : "FAILED")}, ATS {(ats ? "closed" : "FAILED")}";
                note += ReleaseSums(full);
            }
            catch (Exception e) { note = ", hardening: " + e.Message; }
            return note;
        }

        /// <summary>Builds/Quenchstone.zip (ditto, as Finder zips an app) and Builds/SHA256SUMS.txt with its SHA-256 (and a
        /// Quenchstone.dmg's, if one stands beside it): what a download is checked against.</summary>
        static string ReleaseSums(string fullApp)
        {
            string dir = Path.GetDirectoryName(fullApp), zip = Path.Combine(dir, "Quenchstone.zip"), dmg = Path.Combine(dir, "Quenchstone.dmg");
            if (File.Exists(zip)) File.Delete(zip);
            if (!Run("/usr/bin/ditto", $"-c -k --keepParent \"{fullApp}\" \"{zip}\"")) return ", zip FAILED";
            var lines = new System.Text.StringBuilder();
            foreach (string f in new[] { zip, dmg })
            {
                if (!File.Exists(f)) continue;
                using var sha = System.Security.Cryptography.SHA256.Create();
                using var fs = File.OpenRead(f);
                lines.Append(BitConverter.ToString(sha.ComputeHash(fs)).Replace("-", "").ToLowerInvariant()).Append("  ").Append(Path.GetFileName(f)).Append('\n');
            }
            File.WriteAllText(Path.Combine(dir, "SHA256SUMS.txt"), lines.ToString());
            return ", Builds/SHA256SUMS.txt written";
        }

        static void ConfigureIcon()
        {
            var importer = AssetImporter.GetAtPath(IconPath) as TextureImporter;
            if (importer == null) { UnityEngine.Debug.LogWarning("[StarForge] no app icon at " + IconPath); return; }
            if (importer.textureCompression != TextureImporterCompression.Uncompressed || importer.mipmapEnabled ||
                !importer.alphaIsTransparency || importer.npotScale != TextureImporterNPOTScale.None || importer.maxTextureSize < 1024)
            {
                importer.textureType = TextureImporterType.Default;
                importer.textureCompression = TextureImporterCompression.Uncompressed;
                importer.mipmapEnabled = false;
                importer.alphaIsTransparency = true;
                importer.npotScale = TextureImporterNPOTScale.None;
                importer.maxTextureSize = 1024;
                importer.SaveAndReimport();
            }
            var icon = AssetDatabase.LoadAssetAtPath<Texture2D>(IconPath);
            PlayerSettings.SetIcons(NamedBuildTarget.Unknown, new[] { icon }, IconKind.Any);
        }

        static void RefreshIcon(string app)
        {
            try
            {
                string full = Path.GetFullPath(app);
                Directory.SetLastWriteTimeUtc(full, DateTime.UtcNow);
                const string lsregister = "/System/Library/Frameworks/CoreServices.framework/Frameworks/LaunchServices.framework/Support/lsregister";
                if (!File.Exists(lsregister)) return;
                using var p = Process.Start(new ProcessStartInfo(lsregister, $"-f \"{full}\"") { UseShellExecute = false, CreateNoWindow = true });
                p?.WaitForExit(10000);
            }
            catch (Exception e)
            {
                UnityEngine.Debug.LogWarning("[StarForge] could not refresh the app icon: " + e.Message);
            }
        }

        /// <summary>xcode-select points into an Xcode app (the Command Line Tools alone cannot build IL2CPP), or one is in /Applications.</summary>
        static bool FullXcode()
        {
            try
            {
                var p = System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo("/usr/bin/xcode-select", "-p")
                    { RedirectStandardOutput = true, UseShellExecute = false, CreateNoWindow = true });
                string dir = p.StandardOutput.ReadToEnd().Trim();
                p.WaitForExit(5000);
                if (dir.Contains(".app/Contents/Developer")) return true;
            }
            catch (Exception) { }
            return Directory.Exists("/Applications") && Directory.GetDirectories("/Applications", "Xcode*.app").Length > 0;
        }

        static bool Il2CppAvailable()
        {
            string engines = Path.Combine(EditorApplication.applicationContentsPath, "PlaybackEngines", "MacStandaloneSupport", "Variations");
            bool variation = Directory.Exists(engines) &&
                             Directory.GetDirectories(engines, "*il2cpp*").Length > 0;
            bool toolchain = FullXcode();
            return variation && toolchain;
        }
    }
}
