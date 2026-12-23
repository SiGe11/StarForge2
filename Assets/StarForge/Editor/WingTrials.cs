// WingTrials.cs -- the wings (World/Wings, View/WingPaint): the player picks the wing they are posted to and the
// one across on Operation setup; Blue against Red stays the old look exactly.
//   Check (edit mode): the tables' Blue and Red entries are the old literals, the material table is whole
//     (four materials a set, named T0..T3), Set refuses one wing twice. Good: "0 failed".
//   Choose (play, at the menu, after LoreTrials.MemoryAside and MenuTrials.SaveRecord + Dismiss): Green across
//     Yellow chosen on setup, the legend read, Deploy. Then `wait StarForge.EditorTools.WingTrials.Paint "" 120`:
//     one of every type a side fields spawned for both sides beside the player's base and a Mech each, then after
//     4 s every renderer of every unit (debris prefabs too) scanned for a material of another wing's set, the FX
//     colours read, Temp/wings_paint.png. Good: "0 failed", 0 foreign materials. Stop the play after
//     (MatchSettings' wings are put back by AgentInbox at the stop), then MemoryBack and RestoreRecord.
using System.Collections.Generic;
using System.Text;
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;
using StarForge.Game;
using StarForge.Sim;
using StarForge.UI;
using StarForge.View;
using StarForge.World;
using Unity.Scripting.LifecycleManagement;

namespace StarForge.EditorTools
{
    [NoAutoStaticsCleanup]
    public static class WingTrials
    {
        static bool Same(Color a, Color b) => Mathf.Abs(a.r - b.r) < 1e-6f && Mathf.Abs(a.g - b.g) < 1e-6f && Mathf.Abs(a.b - b.b) < 1e-6f;

        public static string Check()
        {
            var sb = new StringBuilder();
            int failed = 0;
            void C(bool ok, string what) { if (!ok) failed++; sb.AppendLine((ok ? "ok   " : "FAIL ") + what); }

            // The literals Blue and Red replaced (team 0 / team 1 before the wings).
            var old = new (string name, Color[] table, Color blue, Color red)[]
            {
                ("Fx", Wings.Fx, new Color(0.22f, 0.68f, 1f), new Color(1f, 0.28f, 0.16f)),
                ("Glow", Wings.Glow, new Color(0.15f, 0.55f, 1f), new Color(1f, 0.25f, 0.12f)),
                ("Light", Wings.Light, new Color(0.45f, 0.75f, 1f), new Color(1f, 0.55f, 0.35f)),
                ("Map", Wings.Map, new Color(0.35f, 0.75f, 1f), new Color(1f, 0.32f, 0.25f)),
                ("MGTracer", Wings.MGTracer, new Color(1.5f, 2.6f, 3.6f), new Color(3.9f, 1.9f, 0.7f)),
                ("Streak", Wings.Streak, new Color(0.6f, 1.8f, 2.8f), new Color(2.8f, 0.9f, 0.45f)),
                ("Tracer", Wings.Tracer, new Color(0.9f, 1.8f, 2.6f), new Color(2.6f, 1.2f, 0.5f)),
                ("PaintLinear", Wings.PaintLinear, new Color(0.03f, 0.28f, 1.00f), new Color(0.95f, 0.07f, 0.03f)),
                ("CreatureMark", Wings.CreatureMark, new Color(0.16f, 0.42f, 0.78f), new Color(0.80f, 0.28f, 0.10f)),
                ("CreaturePlate", Wings.CreaturePlate, new Color(0.08f, 0.10f, 0.20f), new Color(0.20f, 0.08f, 0.07f)),
                ("SkitterSkin", Wings.SkitterSkin, new Color(0.05f, 0.06f, 0.10f), new Color(0.10f, 0.05f, 0.05f)),
                ("SpitterSkin", Wings.SpitterSkin, new Color(0.10f, 0.16f, 0.17f), new Color(0.20f, 0.13f, 0.09f)),
                ("GorehornSkin", Wings.GorehornSkin, new Color(0.13f, 0.12f, 0.15f), new Color(0.17f, 0.12f, 0.11f)),
            };
            foreach (var t in old)
                C(t.table.Length == Wings.Count && Same(t.table[0], t.blue) && Same(t.table[1], t.red), $"{t.name}: four wings, Blue and Red as before");

            int saveP = Wings.Of(0), saveA = Wings.Of(1);
            Wings.Set(Wings.Green, Wings.Green);
            C(Wings.Of(0) == Wings.Blue && Wings.Of(1) == Wings.Red, "the same wing twice gives Blue against Red");
            Wings.Set(Wings.Yellow, Wings.Red);
            C(Wings.Of(0) == Wings.Yellow && Wings.Of(1) == Wings.Red && Wings.Of(2) == -1, "Yellow against Red; ore wears none");
            Wings.Set(saveP, saveA);

            var table = AssetDatabase.LoadAssetAtPath<WingMaterialTable>("Assets/StarForge/Resources/" + WingMaterialTable.ResourceName + ".asset");
            C(table != null && table.sets != null && table.sets.Length >= 14, $"material table: {table?.sets?.Length ?? 0} sets (palette, team, team_dark and 11 creature)");
            int badSets = 0;
            if (table?.sets != null)
                foreach (var s in table.sets)
                {
                    bool ok = s.byWing != null && s.byWing.Length == Wings.Count;
                    string stem = ok && s.byWing[0] != null ? s.byWing[0].name.Substring(0, s.byWing[0].name.Length - 1) : "";
                    for (int w = 0; ok && w < Wings.Count; w++) ok = s.byWing[w] != null && s.byWing[w].name == stem + w;
                    if (!ok) { badSets++; sb.AppendLine("     bad set " + stem); }
                }
            C(badSets == 0, $"every set is T0..T3 of one material: {badSets} not");
            // Every *_T0 material the generators made has its set (BuildWingTable only logs a missing sibling).
            int t0 = 0;
            foreach (string dir in new[] { SFMaterialLibrary.MaterialDir, MapBuilder.MapDir })
                foreach (string guid in AssetDatabase.FindAssets("t:Material", new[] { dir }))
                {
                    string p = AssetDatabase.GUIDToAssetPath(guid);
                    if (p.EndsWith("_T0.mat") && System.IO.Path.GetDirectoryName(p).Replace('\\', '/') == dir) t0++;
                }
            C(table?.sets != null && t0 == table.sets.Length, $"{t0} team materials (*_T0) and {table?.sets?.Length ?? 0} sets");

            // A migrated one-officer file keeps its house as Red's; no officer drawn later may take the same house.
            int shared = 0;
            for (int k = 0; k < 4; k++)
                for (uint seed = 1; seed <= 64; seed++)
                {
                    string taken = StarForge.AI.AIMemory.HousesOf(Wings.Blue)[k];
                    var d = new StarForge.AI.AIMemoryData
                    {
                        wingGiven = new[] { "", "Ilse", "", "" }, wingHouse = new[] { "", taken, "", "" }, wingStar = new[] { "", "Wren", "", "" },
                    };
                    StarForge.AI.AIMemory.EnsureOfficer(d, Wings.Blue, seed);
                    if (d.wingHouse[Wings.Blue] == taken) shared++;
                }
            C(shared == 0, $"Blue's officer drawn beside a migrated Red officer of a Blue house: {shared} of 256 share it");
            C(StarForge.EditorTools.SFMaterialLibrary.TeamLinear.Length == Wings.Count, "the material generator paints four wings");
            sb.Insert(0, $"{failed} failed\n");
            return sb.ToString();
        }

        // ---- play
        static float spawnedAt = -1f;
        static readonly List<Unit> spawned = new List<Unit>();

        public static string Choose()
        {
            if (!Application.isPlaying) return "play mode needed";
            var mc = Object.FindAnyObjectByType<MenuController>();
            if (mc == null) return "no menu";
            spawnedAt = -1f;
            spawned.Clear();
            // An agent's deploy never takes the setup's (or the Editor prefs') wings without the trial's override.
            bool gateHolds = !Wings.TakesChoice(true, false) && !Wings.TakesChoice(false, false);
            MatchSettings.playerWing = Wings.Green;
            MatchSettings.acrossWing = Wings.Yellow;
            Wings.TrialTakesChoice = true;   // an agent's deploy otherwise plays Blue against Red
            MatchSettings.noMechs = false;   // the choice kept from the setup page
            string open = MenuTrials.DeployPlayer();   // opens setup (its legend, its rows), then Deploy
            var root = mc.GetComponent<UIDocument>().rootVisualElement;
            var legend = root.Q<Label>("legendAcross")?.text;
            bool youGreen = root.Q("legendYouDot")?.ClassListContains("m-dot--green") ?? false;
            bool acrossYellow = root.Q("legendAcrossDot")?.ClassListContains("m-dot--yellow") ?? false;
            var map = root.Q<SFMapPreview>("mapPreview");
            bool markers = map != null && map.ColorA == SFMapPreview.WingDot[Wings.Green] && map.ColorB == SFMapPreview.WingDot[Wings.Yellow];
            return $"{open}; legend '{legend}', your dot green {youGreen}, across dot yellow {acrossYellow}, map markers {markers}, agent gate holds {gateHolds}";
        }

        public static string Paint()
        {
            if (!Application.isPlaying) return "play mode needed";
            var boot = GameBootstrap.Instance;
            var world = boot != null ? boot.world : null;
            if (world == null || boot.State != MatchState.Playing) return "waiting for the match";
            if (spawnedAt < 0f)
            {
                Vector2 at = world.Map.StartPos(0);
                Vector2 toMid = (world.Map.StartPos(1) - at).normalized;
                int k = 0;
                foreach (UnitType t in System.Enum.GetValues(typeof(UnitType)))
                {
                    if (t == UnitType.None || t == UnitType.Mech) continue;
                    UnitDef def;
                    try { def = Defs.Get(t); } catch (System.IndexOutOfRangeException) { continue; }   // a type past the catalogue
                    if (def == null || def.neutral) continue;
                    for (int team = 0; team < 2; team++)
                    {
                        Vector2 p = at + toMid * (30f + 9f * (k / 6)) + new Vector2(-toMid.y, toMid.x) * (9f * (k % 6) - 22f) + (team == 1 ? toMid * 4.5f : Vector2.zero);
                        spawned.Add(world.Spawn(t, team, world.NearestWalkable(p, 6f)));
                    }
                    k++;
                }
                for (int team = 0; team < 2; team++)
                    spawned.Add(world.TrialMech(team, StarForge.World.MechParts.Generate(777u + (uint)team), world.NearestWalkable(at + toMid * 20f + new Vector2(-toMid.y, toMid.x) * (team == 0 ? -12f : 12f), 6f), 0f, false));
                Object.FindAnyObjectByType<RTSCamera>()?.JumpTo(at + toMid * 40f);
                spawnedAt = Time.realtimeSinceStartup;
                return "staging: " + spawned.Count + " units";
            }
            float age = Time.realtimeSinceStartup - spawnedAt;
            if (age < 4f) return $"running {age:0.0} s";
            if (age < 5f) { ScreenCapture.CaptureScreenshot("Temp/wings_paint.png"); return "running: capture"; }

            var sb = new StringBuilder();
            int failed = 0;
            void C(bool ok, string what) { if (!ok) failed++; sb.AppendLine((ok ? "ok   " : "FAIL ") + what); }
            C(Wings.Of(0) == Wings.Green && Wings.Of(1) == Wings.Yellow, $"the match wears {Wings.NameOf(0)} against {Wings.NameOf(1)}");
            C(WingPaint.SetCount >= 14, $"{WingPaint.SetCount} material sets loaded");
            int units = 0, foreign = 0;
            var names = new List<string>();
            foreach (var u in world.units)
            {
                if (!Unit.Live(u) || (u.team != 0 && u.team != 1)) continue;
                units++;
                foreign += WingPaint.Foreign(u.gameObject, u.team, names);
            }
            C(foreign == 0, $"{units} units: {foreign} materials of another wing" + (names.Count > 0 ? ": " + string.Join(", ", names.GetRange(0, Mathf.Min(8, names.Count))) : ""));
            // The debris each structure throws: instantiated and painted as UnitView does, then scanned.
            int debrisBad = 0, debrisSeen = 0;
            foreach (var u in spawned)
            {
                var v = u != null ? u.GetComponent<UnitView>() : null;
                if (v == null || v.debris == null) continue;
                var d = Object.Instantiate(v.debris);
                WingPaint.Apply(d, u.team);
                debrisSeen++;
                debrisBad += WingPaint.Foreign(d, u.team, names);
                Object.Destroy(d);
            }
            C(debrisSeen > 0 && debrisBad == 0, $"{debrisSeen} debris prefabs: {debrisBad} materials of another wing");
            C(Same(FXDirector.PlayerColor, Wings.Fx[Wings.Green]) && Same(FXDirector.EnemyColor, Wings.Fx[Wings.Yellow]), "FX colours follow the wings");
            spawned.Clear();   // left standing: the job stops the play next
            spawnedAt = -1f;
            sb.Insert(0, $"{failed} failed · Temp/wings_paint.png\n");
            return sb.ToString();
        }
    }
}
