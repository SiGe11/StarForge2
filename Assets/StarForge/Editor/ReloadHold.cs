// ReloadHold.cs -- keeps Unity's "Script Changes While Playing" at Recompile After Finished Playing on
// every machine that opens this project. Several agent sessions share one Editor: a .cs compiled during
// someone's play reloads the domain mid-match, and running components lose their float[,] arrays and
// delegates (2026-11-25: 128k NREs a minute from GroundDeformer, Sight, the fog, the HUD).
// EditorPrefs belong to the user, not the project: this sets it for every project on the machine.
using UnityEditor;
using UnityEngine;

namespace StarForge.EditorTools
{
    [InitializeOnLoad]
    public static class ReloadHold
    {
        const string Key = "ScriptCompilationDuringPlay";
        const int RecompileAfterFinishedPlaying = 1;   // UnityEditor.ScriptChangesDuringPlayOptions
        const string OptOut = "StarForge.ReloadHold.Off";   // EditorPrefs bool: true leaves the user's choice alone

        static ReloadHold()
        {
            if (EditorPrefs.GetBool(OptOut, false) || EditorPrefs.GetInt(Key, 0) == RecompileAfterFinishedPlaying) return;
            EditorPrefs.SetInt(Key, RecompileAfterFinishedPlaying);
            Debug.Log("[StarForge] Preferences > Script Changes While Playing set to Recompile After Finished Playing " +
                      "(a reload mid-play breaks running matches; Editor/ReloadHold.cs)");
        }

        /// <summary>`Tools/editor.sh call StarForge.EditorTools.ReloadHold.State`.</summary>
        public static string State() =>
            $"ScriptCompilationDuringPlay={EditorPrefs.GetInt(Key, -1)} (1 = Recompile After Finished Playing), opt-out {EditorPrefs.GetBool(OptOut, false)}";
    }
}
