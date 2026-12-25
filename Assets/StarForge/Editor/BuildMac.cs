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
//
// Three players come out of here. Builds/Quenchstone.app is the test build: it reads the -sf flags, and every
// measurement runs on it. Builds/eval/ is the evaluation's. Builds/release/ is what the public downloads
// (BuildRelease, docs/releasing.md): no -sf flags, no engine diagnostics, packed with its licences.
using System;
using System.Diagnostics;
using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEditor.EngineDiagnostics;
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
        /// <summary>The trials' player (Tools/lab.py, Game/LabRunner.cs): the eval build with nothing stripped, because the
        /// trials, loaded at run time, call engine parts the game does not. Never shipped, never measured.</summary>
        public const string LabPath = "Builds/lab/StarForge.app";
        public const string IconPath = "Assets/StarForge/Art/AppIcon.png";

        /// <summary>Everything a release makes. Its packed folder and zip are named by <see cref="GameVersion"/>.</summary>
        public const string ReleaseDir = "Builds/release";
        /// <summary>Compiled into the release player only: DevFlags.Args is empty there.</summary>
        public const string ReleaseDefine = "QUENCHSTONE_RELEASE";
        const string ChangelogPath = "CHANGELOG.md", ReadMePath = "docs/release-readme.txt";

        [MenuItem("StarForge/Build macOS Player (Apple silicon)", priority = 60)]
        public static void BuildMenu() => Build(true);

        [MenuItem("StarForge/Build macOS Release (for download)", priority = 61)]
        static void ReleaseMenu() => UnityEngine.Debug.Log("[StarForge] " + BuildRelease());

        /// <summary>The game's version: the newest heading of CHANGELOG.md ("## 0.1.0 ..."), so the two cannot disagree.
        /// Every build is stamped with it, and the menu's footer shows it (Application.version).</summary>
        public static string GameVersion()
        {
            var m = System.Text.RegularExpressions.Regex.Match(File.ReadAllText(ChangelogPath), @"^## (\d+\.\d+\.\d+)\b",
                System.Text.RegularExpressions.RegexOptions.Multiline);
            if (!m.Success) throw new BuildFailedException(ChangelogPath + " has no \"## x.y.z\" heading");
            return m.Groups[1].Value;
        }

        /// <summary>The public download (`editor.sh call StarForge.EditorTools.BuildMac.BuildRelease`): the player without the
        /// -sf flags, always Mono (what is measured), sending Unity no engine diagnostics; packed with its read-me, changelog
        /// and licences as Builds/release/Quenchstone-&lt;version&gt;-macos/, the same as a zip, and SHA256SUMS.txt. The app is
        /// built aside and copied in, because Unity leaves folders beside a build that must not ship. Uploads nothing.</summary>
        public static string BuildRelease()
        {
            string version = GameVersion(), name = $"Quenchstone-{version}-macos", app = ReleaseDir + "/build/Quenchstone.app";
            // This version's older output must not outlive a failed build: it would be checked, or uploaded, in its place.
            // Nothing else in the folder is touched.
            foreach (string d in new[] { ReleaseDir + "/build", $"{ReleaseDir}/{name}" }) if (Directory.Exists(d)) Directory.Delete(d, true);
            foreach (string f in new[] { $"{ReleaseDir}/{name}.zip", ReleaseDir + "/SHA256SUMS.txt" }) if (File.Exists(f)) File.Delete(f);
            string stray = FlagReaders();
            if (stray != "") throw new BuildFailedException("these read the command line past DevFlags.Args: " + stray);
            object diagnostics = DiagnosticsState();
            BuildReport report;
            try
            {
                EngineDiagnosticsSettings.enabled = false;
                if (EngineDiagnosticsSettings.enabled) throw new BuildFailedException("engine diagnostics could not be switched off");
                report = Build(false, app, true);
            }
            finally { DiagnosticsState(diagnostics); }
            var s = report.summary;
            if (s.result != BuildResult.Succeeded) throw new BuildFailedException($"release build {s.result}, {s.totalErrors} errors");
            string packed = Harden(app);
            if (!packed.Contains("FAILED")) packed += Pack(app, name, version);
            if (packed.Contains("FAILED")) throw new BuildFailedException("release built but not packed" + packed);
            return $"Succeeded: {name}, {s.totalTime.TotalSeconds:0}s, engine diagnostics off for it ({diagnostics} otherwise, put back){packed}";
        }

        /// <summary>The active build profile's engine-diagnostics state (Disabled, Enabled or Default); sets it when given one.
        /// By reflection: the public `enabled` flattens Default to true and writes only the other two, so putting it back
        /// through that would leave the profile at Enabled for good. Throws if an engine upgrade moved it.</summary>
        static object DiagnosticsState(object set = null)
        {
            const System.Reflection.BindingFlags any = System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic;
            var t = typeof(EngineDiagnosticsSettings);
            System.Reflection.MethodInfo get = t.GetMethod("GetActiveBuildProfileState", any), put = t.GetMethod("SetActiveBuildProfileState", any);
            if (get == null || put == null) throw new BuildFailedException("EngineDiagnosticsSettings has no three-state accessors any more: BuildMac.DiagnosticsState");
            if (set != null) put.Invoke(null, new[] { set });
            return get.Invoke(null, null);
        }

        /// <summary>Runtime scripts that read the command line themselves, so a release would still obey their flags.
        /// DisplaySettings reads Unity's own -screen-* arguments, which are the player's to use; it may do so once.</summary>
        static string FlagReaders()
        {
            var bad = new System.Text.StringBuilder();
            foreach (string dir in new[] { "Assets/StarForge/Scripts", "Assets/StarForge/UI" })
                foreach (string f in Directory.GetFiles(dir, "*.cs", SearchOption.AllDirectories))
                {
                    string name = Path.GetFileName(f);
                    if (name == "DevFlags.cs") continue;
                    int n = System.Text.RegularExpressions.Regex.Matches(File.ReadAllText(f), @"GetCommandLineArgs|Environment\.CommandLine").Count;
                    if (n > (name == "DisplaySettings.cs" ? 1 : 0)) bad.Append(bad.Length > 0 ? ", " : "").Append(name);
                }
            return bad.ToString();
        }

        static string Pack(string app, string name, string version)
        {
            string dir = Path.GetFullPath(ReleaseDir), folder = Path.Combine(dir, name), zip = folder + ".zip";
            Directory.CreateDirectory(folder);
            string packedApp = Path.Combine(folder, "Quenchstone.app");
            if (!Run("/usr/bin/ditto", $"\"{Path.GetFullPath(app)}\" \"{packedApp}\"")) return ", copy FAILED";
            File.WriteAllText(Path.Combine(folder, "Read me.txt"), File.ReadAllText(ReadMePath).Replace("{VERSION}", version));
            foreach (string f in new[] { ChangelogPath, "LICENSE", "THIRD-PARTY.md" }) File.Copy(f, Path.Combine(folder, Path.GetFileName(f)));
            Directory.CreateDirectory(Path.Combine(folder, "LICENSES"));
            foreach (string f in Directory.GetFiles("LICENSES"))
                if (!Path.GetFileName(f).StartsWith(".", StringComparison.Ordinal)) File.Copy(f, Path.Combine(folder, "LICENSES", Path.GetFileName(f)));
            if (!Run("/usr/bin/codesign", $"--verify --deep --strict \"{packedApp}\"")) return ", signature FAILED";
            if (!Run("/usr/bin/ditto", $"-c -k --keepParent \"{folder}\" \"{zip}\"")) return ", zip FAILED";
            using var sha = System.Security.Cryptography.SHA256.Create();
            using var fs = File.OpenRead(zip);
            string sum = BitConverter.ToString(sha.ComputeHash(fs)).Replace("-", "").ToLowerInvariant();
            File.WriteAllText(Path.Combine(dir, "SHA256SUMS.txt"), $"{sum}  {Path.GetFileName(zip)}\n");
            return $", {new FileInfo(zip).Length / (1024f * 1024f):0.0} MB zip, sha256 {sum}";
        }

        /// <summary>Builds <see cref="EvalPath"/> (`editor.sh call StarForge.EditorTools.BuildMac.BuildEval`); Mono,
        /// as the Editor runs the evaluation. Returns the result line.</summary>
        public static string BuildEval()
        {
            var s = Build(false, EvalPath).summary;
            string id = s.result == BuildResult.Succeeded ? GiveOwnId(EvalPath) : "";
            return $"{s.result}: {s.outputPath}, {s.totalTime.TotalSeconds:0}s, {s.totalErrors} errors{id}";
        }

        /// <summary>Builds <see cref="LabPath"/>; the stripping level goes back to the players' own.</summary>
        public static string BuildLab()
        {
            var target = NamedBuildTarget.Standalone;
            var was = PlayerSettings.GetManagedStrippingLevel(target);
            try
            {
                var s = Build(false, LabPath, whole: true).summary;
                return $"{s.result}: {s.outputPath}, {s.totalTime.TotalSeconds:0}s, {s.totalErrors} errors" + (s.result == BuildResult.Succeeded ? GiveOwnId(LabPath) : "");
            }
            finally { PlayerSettings.SetManagedStrippingLevel(target, was); AssetDatabase.SaveAssets(); }   // the build saved the settings with it off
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

        public static BuildReport Build(bool preferIl2Cpp, string output = OutputPath, bool release = false, bool whole = false)
        {
            var target = NamedBuildTarget.Standalone;
            bool il2cpp = preferIl2Cpp && Il2CppAvailable();
            PlayerSettings.SetScriptingBackend(target, il2cpp ? ScriptingImplementation.IL2CPP : ScriptingImplementation.Mono2x);
            if (il2cpp) PlayerSettings.SetIl2CppCodeGeneration(target, Il2CppCodeGeneration.OptimizeSpeed);
            UnityEditor.OSXStandalone.UserBuildSettings.architecture = OSArchitecture.ARM64;
            PlayerSettings.SetManagedStrippingLevel(target, whole ? ManagedStrippingLevel.Disabled : ManagedStrippingLevel.Low);
            PlayerSettings.bundleVersion = PlayerSettings.macOS.buildNumber = GameVersion();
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
                options = BuildOptions.None,
                extraScriptingDefines = release ? new[] { ReleaseDefine } : Array.Empty<string>()
            };
            var report = BuildPipeline.BuildPlayer(options);
            var s = report.summary;
            string hardening = "";
            if (s.result == BuildResult.Succeeded && output == OutputPath) hardening = Harden(output);   // not the eval copy: it stays as it was; BuildRelease hardens its own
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

        /// <summary>The free hardening of the release and of the test build (so what is measured is what ships), after the build: Info.plist says the game makes no insecure network
        /// connection (NSAllowsArbitraryLoads false; it makes none), the bundle is re-signed ad hoc with the hardened
        /// runtime and only the two entitlements Mono needs (Tools/entitlements.plist; never get-task-allow). Not notarised, no Developer ID: macOS still warns on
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
            }
            catch (Exception e) { note = ", hardening FAILED: " + e.Message; }
            return note;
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
