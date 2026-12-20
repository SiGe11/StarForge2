// WingPaint.cs -- a unit's model in its side's wing paint (World/Wings). Prefabs are built per team in the
// Blue (T0) and Red (T1) paint; the generators also make every team material in Green (T2) and Yellow (T3),
// and list each set in Resources/WingMaterials (WingMaterialTable, written by Editor/PrefabBuilder). A side
// that wears another wing than its prefab's has those materials swapped for its wing's when its view is
// built (UnitView.Bind, SoldierRigView, MechView). Blue against Red swaps nothing: the old path exactly.
// Presentation only: never touches the Unit.
using System.Collections.Generic;
using Unity.Scripting.LifecycleManagement;
using UnityEngine;
using StarForge.World;

namespace StarForge.View
{
    // Statics reset at every play entry and exit (domain reload off): a table rebuilt between plays is read again.
    [AutoStaticsCleanup]
    public static partial class WingPaint
    {
        static Dictionary<Material, Material[]> sets;   // any wing's material -> its set, index = wing
        [NoAutoStaticsCleanup] static readonly List<Material> scratch = new List<Material>(8);


        static bool Load()
        {
            if (sets != null) return sets.Count > 0;
            sets = new Dictionary<Material, Material[]>();
            var table = Resources.Load<WingMaterialTable>(WingMaterialTable.ResourceName);
            if (table == null || table.sets == null) { Debug.LogWarning("[StarForge] no WingMaterials table: wings other than Blue and Red keep their prefab's paint"); return false; }
            foreach (var s in table.sets)
            {
                if (s?.byWing == null || s.byWing.Length != Wings.Count) continue;
                bool whole = true;
                foreach (var m in s.byWing) if (m == null) whole = false;
                if (!whole) continue;
                foreach (var m in s.byWing) sets[m] = s.byWing;
            }
            return sets.Count > 0;
        }

        /// <summary>Paints every renderer under root (inactive ones too) in team's wing. No-op when the team's wing is
        /// its prefab's own (team 0 Blue, team 1 Red) or it wears none.</summary>
        public static void Apply(GameObject root, int team)
        {
            int wing = Wings.Of(team);
            if (root == null || wing < 0 || wing == team) return;
            if (!Load()) return;
            foreach (var r in root.GetComponentsInChildren<Renderer>(true))
            {
                r.GetSharedMaterials(scratch);
                bool changed = false;
                for (int i = 0; i < scratch.Count; i++)
                {
                    var m = scratch[i];
                    if (m != null && sets.TryGetValue(m, out var set) && set[wing] != m) { scratch[i] = set[wing]; changed = true; }
                }
                if (changed) r.SetSharedMaterials(scratch);
            }
        }

        /// <summary>For WingTrials: materials under root that belong to another wing's set than team's.</summary>
        public static int Foreign(GameObject root, int team, List<string> names = null)
        {
            int wing = Wings.Of(team), bad = 0;
            if (root == null || wing < 0 || !Load()) return 0;
            foreach (var r in root.GetComponentsInChildren<Renderer>(true))
            {
                r.GetSharedMaterials(scratch);
                foreach (var m in scratch)
                    if (m != null && sets.TryGetValue(m, out var set) && set[wing] != m) { bad++; names?.Add($"{r.name}:{m.name}"); }
            }
            return bad;
        }

        /// <summary>Sets in the table (WingTrials).</summary>
        public static int SetCount { get { Load(); return sets.Count / Wings.Count; } }
    }
}
