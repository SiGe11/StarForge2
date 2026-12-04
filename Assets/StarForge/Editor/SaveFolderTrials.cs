// SaveFolderTrials.cs — checks for SaveFolder, the one-time copy of the save folder after the title became Quenchstone.
// Edit mode, no play: `editor.sh call StarForge.EditorTools.SaveFolderTrials.Check` (temp folders only) and `.Dossier`
// (reads the real Annalists' file, writes nothing).
using System;
using System.Collections.Generic;
using System.IO;
using StarForge.AI;
using StarForge.Game;
using UnityEngine;

namespace StarForge.EditorTools
{
    public static class SaveFolderTrials
    {
        /// <summary>SaveFolder.Copy on temp folders: first copy, no overwrite, the marker holding back a reset file,
        /// no old folder, same folder, Unity's subfolder and dot files left behind, a failed copy tried again with no
        /// temp file left. Target: "ok 7/7".</summary>
        public static string Check()
        {
            string root = Path.Combine(Path.GetTempPath(), "sf_savefolder_" + Guid.NewGuid().ToString("N"));
            var fails = new List<string>();
            int run = 0;
            void Expect(bool ok, string what) { run++; if (!ok) fails.Add(what); }
            try
            {
                string old = Path.Combine(root, "StarForge"), now = Path.Combine(root, "Quenchstone");
                Directory.CreateDirectory(Path.Combine(old, "Unity"));
                File.WriteAllText(Path.Combine(old, "starforge_ai_memory.json"), "{\"version\":1,\"games\":7}");
                File.WriteAllText(Path.Combine(old, "starforge_ai_eval.txt"), "report");
                File.WriteAllText(Path.Combine(old, ".DS_Store"), "x");
                File.WriteAllText(Path.Combine(old, "Unity", "cache.bin"), "x");

                string r1 = SaveFolder.Copy(old, now);
                Expect(r1.StartsWith("copied 2, kept 0", StringComparison.Ordinal)
                       && File.ReadAllText(Path.Combine(now, "starforge_ai_memory.json")) == "{\"version\":1,\"games\":7}"
                       && !File.Exists(Path.Combine(now, ".DS_Store")) && !Directory.Exists(Path.Combine(now, "Unity"))
                       && File.Exists(Path.Combine(now, SaveFolder.Marker))
                       && Directory.GetFiles(now, "*.part").Length == 0, "first copy: " + r1);

                File.Delete(Path.Combine(now, "starforge_ai_memory.json"));   // the player resets the Annalists' file
                string r2 = SaveFolder.Copy(old, now);
                Expect(r2 == "moved before" && !File.Exists(Path.Combine(now, "starforge_ai_memory.json")), "reset kept: " + r2);

                string now2 = Path.Combine(root, "Quenchstone2");
                Directory.CreateDirectory(now2);
                File.WriteAllText(Path.Combine(now2, "starforge_ai_memory.json"), "newer");
                string r3 = SaveFolder.Copy(old, now2);
                Expect(r3.StartsWith("copied 1, kept 1", StringComparison.Ordinal)
                       && File.ReadAllText(Path.Combine(now2, "starforge_ai_memory.json")) == "newer", "no overwrite: " + r3);

                string now3 = Path.Combine(root, "Quenchstone3");
                string r4 = SaveFolder.Copy(Path.Combine(root, "missing"), now3);
                Expect(r4.StartsWith("copied 0, kept 0", StringComparison.Ordinal) && File.Exists(Path.Combine(now3, SaveFolder.Marker)), "no old folder: " + r4);

                string r5 = SaveFolder.Copy(old, old + Path.DirectorySeparatorChar);
                Expect(r5 == "same folder: nothing to do" && !File.Exists(Path.Combine(old, SaveFolder.Marker)), "same folder: " + r5);

                string r6 = SaveFolder.Copy(old, Path.Combine(root, "Quenchstone"));
                Expect(r6 == "moved before", "second start: " + r6);

                // A folder squatting on a file's name makes its move fail after the temp copy is written.
                string now4 = Path.Combine(root, "Quenchstone4"), squat = Path.Combine(now4, "starforge_ai_eval.txt");
                Directory.CreateDirectory(squat);
                string r7 = SaveFolder.Copy(old, now4);
                bool failedClean = r7.StartsWith("failed", StringComparison.Ordinal) && !File.Exists(Path.Combine(now4, SaveFolder.Marker))
                                   && Directory.GetFiles(now4, "*.part").Length == 0;
                Directory.Delete(squat);
                string r7b = SaveFolder.Copy(old, now4);
                Expect(failedClean && r7b.StartsWith("copied", StringComparison.Ordinal) && File.Exists(Path.Combine(now4, SaveFolder.Marker))
                       && File.ReadAllText(Path.Combine(now4, "starforge_ai_eval.txt")) == "report", "failed copy: " + r7 + " / then " + r7b);
            }
            catch (Exception e) { fails.Add("threw: " + e.Message); }
            finally { try { Directory.Delete(root, true); } catch (Exception) { } }
            return (fails.Count == 0 ? "ok" : "FAILED") + $" {run - fails.Count}/{run}" + (fails.Count > 0 ? ": " + string.Join("; ", fails) : "");
        }

        /// <summary>Where the game reads the Annalists' file now, whether it loads, and whether it matches the old folder's
        /// copy byte for byte. Reads only.</summary>
        public static string Dossier()
        {
            string path = AIMemory.FilePath, parent = Path.GetDirectoryName(Application.persistentDataPath);
            string old = Path.Combine(parent ?? "", SaveFolder.OldProduct, "starforge_ai_memory.json");
            bool here = File.Exists(path), there = File.Exists(old);
            var d = AIMemory.Load();
            string same = here && there && path != old ? (File.ReadAllText(path) == File.ReadAllText(old) ? "same as the old folder's" : "DIFFERS from the old folder's") : "";
            return $"persistentDataPath {Application.persistentDataPath}; productName {Application.productName}; migration: {SaveFolder.Report}\n" +
                   $"dossier {path}: {(here ? "present" : "MISSING")} {same}; loaded games {d.games}, version {d.version}, doctrine {d.doctrine}";
        }
    }
}
