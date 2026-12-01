// ReloadGuardTrials.cs -- what a domain reload in play mode leaves behind, staged without one: Unity keeps
// a component's UnityEngine.Object fields and drops its float[,] arrays. Play mode, a match running.
using System;
using System.Reflection;
using UnityEditor;
using UnityEngine;
using StarForge.World;

namespace StarForge.EditorTools
{
    public static class ReloadGuardTrials
    {
        /// <summary>GroundDeformer with its height arrays gone, as after a mid-play reload: Drop and Crater
        /// must answer 0 / false without throwing. The arrays are put back after.</summary>
        public static string Deformer()
        {
            if (!EditorApplication.isPlaying) return "not playing";
            // It digs a real 3 m crater at the map centre: only in a play an agent started for itself.
            if (!AgentAudio.LastPlayWasAgent) return "refused: not an agent's play (start it with Tools/editor.sh play)";
            var g = GroundDeformer.Instance;
            var map = MapInfo.Instance;
            if (g == null || map == null) return "none: no GroundDeformer or MapInfo (start a match first)";
            const BindingFlags F = BindingFlags.NonPublic | BindingFlags.Instance;
            var fo = typeof(GroundDeformer).GetField("original", F);
            var fc = typeof(GroundDeformer).GetField("current", F);
            if (fo == null || fc == null) return "none: GroundDeformer has no original/current fields";
            object o = fo.GetValue(g), c = fc.GetValue(g);
            if (o == null || c == null) return "none: arrays already null";

            var at = new Vector3(map.mapSize * 0.5f, 0f, map.mapSize * 0.5f);
            var p = new Vector2(at.x, at.z);
            bool made = g.Crater(at, 3f, 0.5f);
            float drop = g.Drop(p);
            string guarded;
            fo.SetValue(g, null);
            fc.SetValue(g, null);
            try
            {
                float d = g.Drop(p);
                bool c2 = g.Crater(at, 3f, 0.5f);
                guarded = $"arrays null: Drop {d:0.00}, Crater {c2}, no exception";
            }
            catch (Exception e) { guarded = $"arrays null: THREW {e.GetType().Name}: {e.Message}"; }
            finally
            {
                fo.SetValue(g, o);
                fc.SetValue(g, c);
            }
            return $"control: crater made {made}, drop under it {drop:0.00} m; {guarded}; arrays restored {fo.GetValue(g) != null && fc.GetValue(g) != null}";
        }
    }
}
