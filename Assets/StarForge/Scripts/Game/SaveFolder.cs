// SaveFolder.cs — the save folder follows the title, StarForge to Quenchstone (2026-12-04).
// productName names Application.persistentDataPath (<company>/<product>: ~/Library/Application Support/StarForge/<product>,
// AppData/LocalLow/StarForge/<product> on Windows), so the rename left the Annalists' file (starforge_ai_memory.json)
// and the reports in the old StarForge/StarForge folder. They are copied across once; the old folder stays (an older
// build still reads it). A macOS player's PlayerPrefs need nothing: they live under the bundle id, com.starforge.game,
// which did not change. The Editor's (unity.<company>.<product>) and a Windows player's (registry,
// HKCU\Software\<company>\<product>) follow the product name: on the dev Mac the Editor's were copied across by hand
// (`defaults import`), and no Windows build had shipped.
using System;
using System.IO;
using UnityEngine;
using Unity.Scripting.LifecycleManagement;

namespace StarForge.Game
{
    [NoAutoStaticsCleanup]
    public static class SaveFolder
    {
        /// <summary>The product name the save folder had before the rename: a sibling of today's folder.</summary>
        public const string OldProduct = "StarForge";
        /// <summary>Written once the copy is made. Without it a dossier the player resets later would come back from the
        /// old folder at the next start.</summary>
        public const string Marker = ".moved_from_StarForge";
        public static string Report { get; private set; } = "not run";

        // Before the first scene, so AIMemory and the runners read the copied files.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void AtLoad() => Migrate();

#if UNITY_EDITOR
        // Edit-mode readers (AIEvalMenu, trials) look before any play: copy at every domain reload too (once, by the marker).
        [UnityEditor.InitializeOnLoadMethod]
        static void AtEditorLoad() => Migrate();
#endif

        /// <summary>Copies the old folder's files into today's, once (`editor.sh call StarForge.Game.SaveFolder.Migrate`).</summary>
        public static string Migrate()
        {
            string now = Application.persistentDataPath;   // empty when Unity could not make the folder
            if (string.IsNullOrEmpty(now)) return Report = "no save folder: nothing done";
            string parent = Path.GetDirectoryName(now);
            if (string.IsNullOrEmpty(parent)) return Report = "no parent folder: nothing done";
            return Report = Copy(Path.Combine(parent, OldProduct), now);
        }

        /// <summary>The copy on any two folders (`SaveFolderTrials` runs it on temp folders): top-level files only (Unity's
        /// own `Unity/` cache stays behind), none overwritten, dot files skipped, each written under a temp name and then
        /// renamed (a copy cut short must not stand as a whole file); the marker only once every copy has gone through, so a
        /// failed copy is tried again at the next start.</summary>
        public static string Copy(string from, string to)
        {
            try
            {
                if (string.Equals(Full(from), Full(to), StringComparison.OrdinalIgnoreCase)) return "same folder: nothing to do";
                string marker = Path.Combine(to, Marker);
                if (File.Exists(marker)) return "moved before";
                Directory.CreateDirectory(to);
                int copied = 0, kept = 0;
                if (Directory.Exists(from))
                    foreach (string src in Directory.GetFiles(from))
                    {
                        string name = Path.GetFileName(src);
                        if (name.StartsWith(".", StringComparison.Ordinal)) continue;
                        string dst = Path.Combine(to, name);
                        if (File.Exists(dst)) { kept++; continue; }
                        // One temp name per call: an Editor and a player starting together must not move or delete each other's.
                        string part = Path.Combine(to, "." + name + "." + Guid.NewGuid().ToString("N") + ".part");
                        try { File.Copy(src, part, true); File.Move(part, dst); copied++; }
                        finally { if (File.Exists(part)) File.Delete(part); }   // a failed move left it behind for good
                    }
                File.WriteAllText(marker, $"{DateTime.UtcNow:o} copied {copied}, kept {kept}, from {from}\n");
                string r = $"copied {copied}, kept {kept} already there, from {from}";
                if (copied > 0) Debug.Log("[StarForge] save folder: " + r);
                return r;
            }
            catch (Exception e)
            {
                Debug.LogWarning("[StarForge] save folder: the copy from the old folder failed, tried again next start: " + e.Message);
                return "failed: " + e.Message;
            }
        }

        static string Full(string p) => Path.GetFullPath(p).TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
    }
}
