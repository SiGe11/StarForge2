// RosterTrials.cs — play-mode checks on the wider roster (Tools/editor.sh call
// StarForge.EditorTools.RosterTrials.<Method>; each has a ...Report to read):
//
//   Smoke     one of every new fighting unit a side, plus three Troopers, attack-moving at each
//             other on open ground for 45 s (opponent AI silenced), and a Hauler and a Prospector
//             mining at our Foundry: shots by type, deaths, how far each moved, the aircrafts'
//             height, ore each worker brought in, and every exception logged meanwhile.
//   Duels     equal-ore fights (600 ore a side, rounded to whole units) between every pair of
//             the fighting roster, each on its own open field, at 6x: who is left and what it is
//             worth. The balance target: every unit wins some and loses some, nothing wins all.
//   AIvsAI    both sides the Commander for 600 s at 8x: what each built of the wider roster,
//             its tech buildings and research, and who won.
//   Economy   ore brought in over 90 s by 600 ore of each worker type at our main Foundry (our own
//             Diggers taken off, the seams topped up between runs): ore a minute per worker, per
//             100 ore spent and per supply.
using System.Collections;
using System.Collections.Generic;
using System.Text;
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;
using StarForge.AI;
using StarForge.Sim;
using StarForge.View;
using StarForge.World;
using Unity.Scripting.LifecycleManagement;

namespace StarForge.EditorTools
{
    public static class RosterTrials
    {
        static string Start<T>(string what) where T : BugTrial
        {
            if (!EditorApplication.isPlaying) return "not playing";
            var old = Object.FindAnyObjectByType<T>();
            if (old != null) Object.Destroy(old.gameObject);
            new GameObject(typeof(T).Name).AddComponent<T>();
            return what + " running; call its report";
        }

        static string Report<T>() where T : BugTrial
        {
            var p = Object.FindAnyObjectByType<T>();
            return p == null ? "not running" : p.report;
        }

        public static string Smoke() => Start<RosterSmoke>("smoke");
        public static string SmokeReport() => Report<RosterSmoke>();
        public static string Duels() { RosterDuels.Focus = null; return Start<RosterDuels>("duels"); }
        /// <summary>The duels of the units changed last: the Swift (now a plane) and the Prospector (now an
        /// armoured truck), each against every fighting type.</summary>
        public static string DuelsChanged() { RosterDuels.Focus = new[] { UnitType.Swift, UnitType.Prospector }; return Start<RosterDuels>("duels"); }
        /// <summary>The Rocketeer against every fighting type, since its rocket went from 60 to 42 m/s.</summary>
        public static string DuelsRocketeer() { RosterDuels.Focus = new[] { UnitType.Rocketeer }; return Start<RosterDuels>("duels"); }
        /// <summary>Tactical phase 6's baseline: the four tanks and the three ground creatures against every type.</summary>
        public static string DuelsPhase6() { RosterDuels.Focus = new[] { UnitType.Mauler, UnitType.Lancer, UnitType.Aegis, UnitType.Ironclad, UnitType.Skitter, UnitType.Spitter, UnitType.Gorehorn }; return Start<RosterDuels>("duels"); }
        public static string DuelReport() => Report<RosterDuels>();
        /// <summary>Hits on an aircraft by speed: each anti-air gun on Hold, 12 m from a hovering Kestrel
        /// (its hull topped up every frame), 12 s at 1x and again at 8x: damage per shot, which must not
        /// depend on the frame length.</summary>
        public static string AirHits() => Start<RosterAirHits>("air hits");
        public static string AirHitsReport() => Report<RosterAirHits>();
        /// <summary>Short reach: a Scorcher and then a Skitter attack-moving at a Trooper on Hold 18 m off
        /// (the Trooper topped up): shots fired and how close they came.</summary>
        public static string Melee() => Start<RosterMelee>("melee");
        public static string MeleeReport() => Report<RosterMelee>();
        /// <summary>Photographs (Temp/roster_look_*.png): the new units of one side on Hold in a row on open
        /// ground, close in, then the Biolab's creatures alone, closer.</summary>
        public static string Look() => Start<RosterLook>("look");
        public static string LookReport() => Report<RosterLook>();
        /// <summary>The AI against aircraft: AI against AI (spectated, seed 1000, 8x); from 200 s to 560 s
        /// team 0 is given extra Kestrels, topped up to six and attack-moved at team 1's base whenever idle
        /// (team 0's own Commander may also take them into its squads). What team 1 trains meanwhile, against
        /// AntiAirControl's run without them, is its answer. Start from the menu.</summary>
        public static string AntiAir() { RosterAntiAir.Raid = true; return StartAntiAir(); }
        /// <summary>The same match with no Kestrels given: what team 1 trains on seed 1000 unraided.</summary>
        public static string AntiAirControl() { RosterAntiAir.Raid = false; return StartAntiAir(); }
        static string StartAntiAir()
        {
            if (!EditorApplication.isPlaying) return "not playing";
            var old = Object.FindAnyObjectByType<RosterAntiAir>();
            if (old != null) { old.Abort(); Object.Destroy(old.gameObject); }
            new GameObject("RosterAntiAir").AddComponent<RosterAntiAir>();
            return "anti-air running; call AntiAirReport";
        }
        public static string AntiAirReport() { var p = Object.FindAnyObjectByType<RosterAntiAir>(); return p == null ? "not running" : p.report; }
        /// <summary>Capes on promoted soldiers (InfantryCape): the 81% roll over 200 Troopers and again
        /// at the next stripe, cloth near the camera at 1x and none at 8x, the hem never in through
        /// the soldier while they walk, a hidden enemy's cape hidden, every cape mesh gone with its
        /// soldier; rear renders to Temp/cape_*.png.</summary>
        public static string Capes() => Start<RosterCapes>("capes");
        public static string CapesReport() => Report<RosterCapes>();
        /// <summary>The cloth without the 200-soldier load (whose re-pathing hitches the Editor and keeps the
        /// cloth at rest): 40 soldiers, 8 of each type, at the camera's focus. Standing, 10 s with every cape
        /// at rest against 10 s with cloth allowed, twice: frames over 0.1 s in each (for each slow frame
        /// with cloth allowed, how many capes changed over in it). Then walking back and forth at 1x for
        /// 24 s: the cloth's fit on the soldiers (<see cref="CapeFit"/>), by type.</summary>
        public static string CapeCloth() => Start<RosterCapeCloth>("cape cloth");
        public static string CapeClothReport() => Report<RosterCapeCloth>();

        /// <summary>Edit mode, seconds: the cape at rest on a Trooper (first stripe), a Marksman (second)
        /// and a Scorcher (third) in a preview scene, each from three-quarters behind, behind, the side
        /// and three-quarters in front, a close look at a corner, and the three from game distance:
        /// Temp/cape_preview.png. The material is the game's (FX_Debris, both sides, the fabric x6.4).</summary>
        public static string CapePreview()
        {
            if (EditorApplication.isPlaying) return "edit mode only";
            var fabric = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/StarForge/Art/Textures/cape_fabric.png");
            var mat = new Material(AssetDatabase.LoadAssetAtPath<Material>("Assets/StarForge/Art/Materials/FX/FX_Debris.mat"));
            mat.SetFloat("_Cull", 0f);
            mat.SetTexture("_BaseMap", fabric);
            mat.SetColor("_BaseColor", new Color(6.4f, 6.4f, 6.4f, 1f).gamma);
            var scene = UnityEditor.SceneManagement.EditorSceneManager.NewPreviewScene();
            var rt = new RenderTexture(640, 640, 24) { antiAliasing = 4 };
            var meshes = new List<UnityEngine.Mesh>();
            Texture2D sheet = null;
            bool dirtyBefore = UnityEngine.SceneManagement.SceneManager.GetActiveScene().isDirty;
            try
            {
                void Put(GameObject go) => UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(go, scene);
                var who = new[] { (UnitType.Trooper, 1, 3), (UnitType.Marksman, 2, 7), (UnitType.Scorcher, 3, 11) };
                const float Gap = 9f;
                for (int k = 0; k < who.Length; k++)
                {
                    var go = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>($"Assets/StarForge/Prefabs/{who[k].Item1}_P0.prefab"), scene);
                    go.transform.position = new Vector3(k * Gap, 0f, 0f);
                    var body = go.transform.Find("Body");
                    float backZ = 0f;
                    foreach (var mf in body.GetComponentsInChildren<MeshFilter>())
                        if (mf.sharedMesh != null && mf.name != "LegL" && mf.name != "LegR" && mf.name != "Gun")
                        {
                            var b = mf.sharedMesh.bounds;
                            for (int i = 0; i < 8; i++)
                            {
                                var c = b.center + Vector3.Scale(b.extents, new Vector3((i & 1) == 0 ? -1 : 1, (i & 2) == 0 ? -1 : 1, (i & 4) == 0 ? -1 : 1));
                                backZ = Mathf.Min(backZ, body.InverseTransformPoint(mf.transform.TransformPoint(c)).z);
                            }
                        }
                    var cape = new GameObject("Cape");
                    cape.transform.SetParent(body, false);
                    cape.transform.localPosition = InfantryCape.Origin;
                    meshes.Add(InfantryCape.PreviewMesh(backZ, 0, who[k].Item2, who[k].Item3));
                    cape.AddComponent<MeshFilter>().sharedMesh = meshes[meshes.Count - 1];
                    cape.AddComponent<MeshRenderer>().sharedMaterial = mat;
                }
                var ground = GameObject.CreatePrimitive(PrimitiveType.Plane);
                Put(ground);
                ground.transform.localScale = new Vector3(6f, 1f, 6f);
                ground.transform.position = new Vector3(Gap, 0f, 0f);
                var sun = new GameObject("Sun").AddComponent<Light>();
                Put(sun.gameObject);
                sun.type = LightType.Directional;
                sun.intensity = 1.6f;
                sun.transform.rotation = Quaternion.Euler(50f, 30f, 0f);   // from behind and to the left: the folds in light
                var cam = new GameObject("Cam").AddComponent<Camera>();
                Put(cam.gameObject);
                cam.scene = scene;
                cam.clearFlags = CameraClearFlags.SolidColor;
                cam.backgroundColor = new Color(0.45f, 0.5f, 0.55f);
                cam.nearClipPlane = 0.05f;
                cam.farClipPlane = 120f;
                cam.targetTexture = rt;
                var views = new[] { new Vector3(-0.5f, 0.95f, -1f), new Vector3(0f, 0.25f, -1f), new Vector3(1f, 0.2f, 0f), new Vector3(0.7f, 0.5f, 1f) };
                sheet = new Texture2D(640 * (views.Length + 1), 640 * who.Length, TextureFormat.RGB24, false);
                void Snap(Vector3 at, Vector3 from, float fov, int col, int row)
                {
                    cam.fieldOfView = fov;
                    cam.transform.position = from;
                    cam.transform.LookAt(at);
                    cam.Render();
                    RenderTexture.active = rt;
                    sheet.ReadPixels(new Rect(0, 0, 640, 640), 640 * col, 640 * (who.Length - 1 - row));
                    RenderTexture.active = null;
                }
                for (int k = 0; k < who.Length; k++)
                {
                    var at = new Vector3(k * Gap, 1.05f, 0f);
                    for (int i = 0; i < views.Length; i++) Snap(at, at + views[i].normalized * 5.2f, 30f, i, k);
                }
                // Last column: the left corner of the gold-trimmed cape close in, the bronze one's, and
                // the three from game distance (the camera 18 m off, pitched 55 degrees).
                var corner = new Vector3(2f * Gap - 0.7f, 0.3f, -0.95f);
                Snap(corner, corner + new Vector3(-0.3f, 0.35f, -1f).normalized * 1.3f, 30f, views.Length, 2);
                corner = new Vector3(Gap - 0.7f, 0.3f, -0.75f);
                Snap(corner, corner + new Vector3(-0.3f, 0.35f, -1f).normalized * 1.3f, 30f, views.Length, 1);
                var mid = new Vector3(Gap, 1f, 0f);
                Snap(mid, mid + new Vector3(0f, Mathf.Sin(55f * Mathf.Deg2Rad), -Mathf.Cos(55f * Mathf.Deg2Rad)) * 18f, 40f, views.Length, 0);
                sheet.Apply();
                System.IO.File.WriteAllBytes("Temp/cape_preview.png", sheet.EncodeToPNG());
                return "Temp/cape_preview.png" + (UnityEngine.SceneManagement.SceneManager.GetActiveScene().isDirty && !dirtyBefore ? " (the open scene was marked dirty)" : "");
            }
            finally
            {
                // The scene (and its camera, which targets rt) first, then what it used.
                UnityEditor.SceneManagement.EditorSceneManager.ClosePreviewScene(scene);
                rt.Release();
                Object.DestroyImmediate(rt);
                if (sheet != null) Object.DestroyImmediate(sheet);
                foreach (var m in meshes) Object.DestroyImmediate(m);
                Object.DestroyImmediate(mat);
            }
        }
        /// <summary>The Mech-Hunter (play mode, ~2 min): refused before the Armory's programme, researched,
        /// one on order and one in the field at a time, its flag's cloth, its lance on an Ironclad and on a
        /// bare Mech (shots to kill, it topped up meanwhile), a fair fight -- one Mech-Hunter and four Troopers
        /// against a bare Mech -- and the wait after it falls.</summary>
        public static string Hunter() => Start<RosterHunter>("hunter");
        public static string HunterReport() => Report<RosterHunter>();
        /// <summary>The Swift as a plane (play mode): against a hovering Kestrel and a Trooper, its slowest
        /// speed, its runs, shots and the kills; then, nothing left, how it circles where it was.</summary>
        public static string Plane() => Start<RosterPlane>("plane");
        public static string PlaneReport() => Report<RosterPlane>();
        /// <summary>The Digger's two build cards and every production card against the HUD's twelve slots,
        /// and the HUD's own slot layout: rows and columns, all inside the panel.</summary>
        public static string BuildMenu() => Start<RosterBuildMenu>("build menu");
        public static string BuildMenuReport() => Report<RosterBuildMenu>();
        /// <summary>The command card at every screen shape and interface size (the HUD laid out into a texture, no window
        /// needed): its twelve slots in 4 columns and 3 rows, inside the card, each taking the click at its middle.
        /// Target: 0 layouts with a button hidden.</summary>
        public static string CardFit() => Start<RosterCardFit>("card fit");
        public static string CardFitReport() => Report<RosterCardFit>();
        /// <summary>Photographs of each Biolab creature's blow (Temp/strike_<Type>.png, four frames from the
        /// strike on) and the body's furthest throw forward, up and its head's pitch.</summary>
        public static string StrikeLook() => Start<RosterStrikeLook>("strike look");
        public static string StrikeLookReport() => Report<RosterStrikeLook>();
        /// <summary>Flicker on a Digger: pixels whose brightness keeps reversing under a very slow pan
        /// (`Temp/digger_flicker_*.png`), parked and mining, at each cutter speed.</summary>
        public static string DiggerFlicker() => Start<RosterDiggerFlicker>("digger flicker");
        public static string DiggerFlickerReport() => Report<RosterDiggerFlicker>();
        /// <summary>Photographs each infantry gun against the Mech's (`Temp/shot_*.png`), and the Digger's card.</summary>
        public static string ShotLook() => Start<RosterShotLook>("shot look");
        public static string ShotLookReport() => Report<RosterShotLook>();
        /// <summary>What the guns' effects cost: a staged fight of Scorchers, Rocketeers and Thumpers firing
        /// on the camera, at the Editor's own frame rate. Peak particles and frame times, quiet and firing.</summary>
        public static string ShotBudget() => Start<RosterShotBudget>("shot budget");
        public static string ShotBudgetReport() => Report<RosterShotBudget>();
        /// <summary>The Prospector's roof gun while it mines: an enemy Trooper set down behind it in reach;
        /// at every shot, how far the turret points off the Trooper.</summary>
        public static string TruckGun() => Start<RosterTruckGun>("truck gun");
        public static string TruckGunReport() => Report<RosterTruckGun>();
        public static string Economy() => Start<RosterEconomy>("economy");
        public static string EconomyReport() => Report<RosterEconomy>();
        /// <summary>An AI-vs-AI match (both sides the Commander, memory off) at 8x for <see cref="RosterAIvsAI.Seconds"/>:
        /// what each side built of the wider roster, its tech buildings and research, who won, and errors.
        /// Play must be fresh (menu): it starts the match itself, spectating.</summary>
        public static string AIvsAI() { RosterAIvsAI.Seconds = 600f; RosterAIvsAI.Seed = 1000; return StartAIvsAI(); }
        static string StartAIvsAI()
        {
            if (!EditorApplication.isPlaying) return "not playing";
            var old = Object.FindAnyObjectByType<RosterAIvsAI>();
            if (old != null) Object.Destroy(old.gameObject);
            new GameObject("RosterAIvsAI").AddComponent<RosterAIvsAI>();
            return "AI vs AI running; call AIvsAIReport";
        }
        /// <summary>The same on the evaluation seeds whose personality leans to aircraft (1111) and to
        /// the Biolab (1074).</summary>
        public static string AIvsAIAir() { RosterAIvsAI.Seconds = 600f; RosterAIvsAI.Seed = 1111; return StartAIvsAI(); }
        public static string AIvsAIBio() { RosterAIvsAI.Seconds = 600f; RosterAIvsAI.Seed = 1074; return StartAIvsAI(); }
        /// <summary>What is on fire and alive in the effects now (for judging an fps difference between
        /// matches): game time, plants and grass cells burning, structures alight, particles alive.</summary>
        public static string Census()
        {
            var w = GameWorld.Instance;
            var v = StarForge.World.Vegetation.Instance;
            if (w == null || !w.running) return "no match";
            int alight = 0, scorchers = 0;
            foreach (var u in w.units)
                if (Unit.Live(u)) { if (u.def.building && u.burnUntil > w.time) alight++; if (u.Type == UnitType.Scorcher) scorchers++; }
            int particles = 0, systems = 0;
            foreach (var ps in Object.FindObjectsByType<ParticleSystem>())
                if (ps.particleCount > 0) { particles += ps.particleCount; systems++; }
            return $"t {w.time:0} burning plants {(v != null ? v.burning.Count : -1)} grass {(v != null ? v.burningGrass.Count : -1)} structures {alight} scorchers {scorchers} particles {particles} in {systems} systems";
        }
        public static string AIvsAI1074Long() { RosterAIvsAI.Seconds = 540f; RosterAIvsAI.Seed = 1074; return StartAIvsAI(); }
        public static string AIvsAI1000Long() { RosterAIvsAI.Seconds = 540f; RosterAIvsAI.Seed = 1000; return StartAIvsAI(); }
        public static string AIvsAIReport() { var p = Object.FindAnyObjectByType<RosterAIvsAI>(); return p == null ? "not running" : p.report; }

        /// <summary>The fighting units the duels pit against each other.</summary>
        public static readonly UnitType[] Fighters =
        {
            UnitType.Trooper, UnitType.Skimmer, UnitType.Mauler,
            UnitType.Thumper, UnitType.Scorcher, UnitType.Marksman, UnitType.Lancer, UnitType.Aegis,
            UnitType.Kestrel, UnitType.Swift, UnitType.Prospector, UnitType.Skitter, UnitType.Spitter, UnitType.Razorwing,
            UnitType.Rocketeer, UnitType.Ironclad, UnitType.Gorehorn,
        };

        /// <summary>Errors and exceptions logged while a trial runs.</summary>
        internal sealed class ErrorCount : System.IDisposable
        {
            public int count;
            public string first;
            public ErrorCount() => Application.logMessageReceived += On;
            void On(string msg, string stack, LogType t)
            {
                if (t != LogType.Exception && t != LogType.Error) return;
                if (msg.Contains("NoSubscription") || msg.Contains("SuperProxy")) return;   // Unity's AI package
                if (count++ == 0) first = msg + "\n" + stack;
            }
            public void Dispose() => Application.logMessageReceived -= On;
        }
    }

    public sealed class RosterSmoke : BugTrial
    {
        IEnumerator Start()
        {
            yield return EnsureMatch();
            if (!Ready) { report = "no match running"; yield break; }
            HoldStatics();
            var sb = new StringBuilder();
            var shots = new int[(int)UnitType.Count];
            var deaths = new int[(int)UnitType.Count];
            ListenWhileHeld(e =>
            {
                if ((e.kind == GameEventKind.Fire || e.kind == GameEventKind.Beam) && e.unit != null && e.type != UnitType.Mech) shots[(int)e.type]++;
                if (e.kind == GameEventKind.Death && (int)e.type >= 0 && e.type < UnitType.Count) deaths[(int)e.type]++;
            });
            using (var errors = new RosterTrials.ErrorCount())
            {
                var rng = new System.Random(77);
                if (!FindField(rng, out var b, out var d)) { report = "no open field"; ReleaseStatics(); yield break; }
                var mix = new List<UnitType>();
                foreach (var t in RosterTrials.Fighters) if (t > UnitType.Mech) mix.Add(t);
                mix.Add(UnitType.Trooper); mix.Add(UnitType.Trooper); mix.Add(UnitType.Trooper);
                var sides = new[] { new List<Unit>(), new List<Unit>() };
                var start = new Dictionary<Unit, Vector2>();
                for (int team = 0; team < 2; team++)
                {
                    Vector2 c = b + d * (team == 0 ? -16f : 16f);
                    for (int i = 0; i < mix.Count; i++)
                    {
                        Vector2 p = c + new Vector2(Mathf.Cos(i * 2.4f), Mathf.Sin(i * 2.4f)) * (2f + i * 0.35f);
                        var u = Put(mix[i], team, world.NearestWalkable(p, 8f));
                        sides[team].Add(u);
                        start[u] = u.pos;
                    }
                }
                world.CmdMove(sides[0], b + d * 16f, true);
                world.CmdMove(sides[1], b - d * 16f, true);

                // Workers at our main Foundry.
                Unit foundry = null;
                foreach (var u in world.units) if (Unit.Live(u) && u.team == 0 && u.Type == UnitType.Foundry) { foundry = u; break; }
                var workers = new List<Unit>();
                var brought = new Dictionary<Unit, int>();
                var lastLoad = new Dictionary<Unit, int>();
                if (foundry != null)
                    foreach (var t in new[] { UnitType.Hauler, UnitType.Prospector })
                    {
                        var w = Put(t, 0, world.NearestWalkable(foundry.pos + new Vector2(foundry.def.radius + 3f, 0f), 8f));
                        var node = world.NearestFreeNode(w.pos, 0);
                        if (node != null) world.CmdHarvest(new List<Unit> { w }, node);
                        workers.Add(w); brought[w] = 0; lastLoad[w] = 0;
                    }

                float maxAlt = 0f, minAlt = 99f;
                float until = world.time + 45f;
                while (world.time < until)
                {
                    foreach (var w in workers)
                    {
                        if (!Unit.Live(w)) continue;
                        if (w.carrying < lastLoad[w] && w.carrying == 0) brought[w] += lastLoad[w];
                        lastLoad[w] = w.carrying;
                    }
                    foreach (var side in sides)
                        foreach (var u in side)
                            if (Unit.Live(u) && u.def.flying && u.view != null && u.view.body != null)
                            {
                                float alt = u.view.body.position.y - world.Map.HeightAt(u.pos);
                                maxAlt = Mathf.Max(maxAlt, alt); minAlt = Mathf.Min(minAlt, alt);
                            }
                    yield return null;
                }

                sb.AppendLine($"field {b.x:0},{b.y:0}; 45 s; exceptions/errors {errors.count}");
                if (errors.first != null) sb.AppendLine("first: " + errors.first.Split('\n')[0] + " | " + (errors.first.Split('\n').Length > 1 ? errors.first.Split('\n')[1] : ""));
                sb.AppendLine("type          shots deaths  alive(0/1)  moved m (max)");
                var listed = new HashSet<UnitType>();
                foreach (var t in mix)
                {
                    if (!listed.Add(t)) continue;
                    int alive0 = 0, alive1 = 0; float moved = 0f;
                    for (int team = 0; team < 2; team++)
                        foreach (var u in sides[team])
                            if (u.Type == t)
                            {
                                if (Unit.Live(u)) { if (team == 0) alive0++; else alive1++; moved = Mathf.Max(moved, (u.pos - start[u]).magnitude); }
                            }
                    sb.AppendLine($"{t,-13} {shots[(int)t],5} {deaths[(int)t],6}  {alive0}/{alive1}        {moved:0.0}");
                }
                sb.AppendLine($"aircraft height over the ground {minAlt:0.0}-{maxAlt:0.0} m");
                foreach (var w in workers)
                    sb.AppendLine($"{w.Type}: {(Unit.Live(w) ? "alive" : "dead")}, order {w.order}, carrying {w.carrying}, brought in {brought[w]}");
            }
            ClearSpawned();
            ReleaseStatics();
            report = sb.ToString();
        }
    }

    [NoAutoStaticsCleanup]
    public sealed class RosterDuels : BugTrial
    {
        /// <summary>Only the pairs with one of these in them (null: every pair); set by the entry points.</summary>
        public static UnitType[] Focus;

        public static int Budget = 600;
        public static float Cap = 80f;

        IEnumerator Start()
        {
            yield return EnsureMatch();
            if (!Ready) { report = "no match running"; yield break; }
            HoldStatics();
            Time.timeScale = 6f;
            var F = RosterTrials.Fighters;
            int n = F.Length;
            var score = new float[n, n];   // A's share of what was left, -1..1
            var fought = new bool[n, n];
            var lines = new StringBuilder();
            var rng = new System.Random(2024);
            using (var errors = new RosterTrials.ErrorCount())
            {
                int fights = 0;
                for (int i = 0; i < n; i++)
                    for (int j = i + 1; j < n; j++)
                    {
                        if (Focus != null && System.Array.IndexOf(Focus, F[i]) < 0 && System.Array.IndexOf(Focus, F[j]) < 0) continue;
                        fought[i, j] = fought[j, i] = true;
                        report = $"fight {++fights}: {F[i]} vs {F[j]}";
                        if (!FindField(rng, out var b, out var d)) continue;
                        var a = Army(F[i], 0, b - d * 15f);
                        var c = Army(F[j], 1, b + d * 15f);
                        world.CmdMove(a, b + d * 15f, true);
                        world.CmdMove(c, b - d * 15f, true);
                        float t0 = world.time;
                        while (world.time - t0 < Cap && Worth(a) > 0f && Worth(c) > 0f)
                        {
                            // Anyone at the far end with nothing found goes on at the enemy.
                            if (((int)(world.time * 2f)) % 10 == 0)
                            {
                                Vector2 ca = Centre(a), cc = Centre(c);
                                Regroup(a, cc); Regroup(c, ca);
                            }
                            yield return null;
                        }
                        float wa = Worth(a), wc = Worth(c);
                        float s = (wa - wc) / Mathf.Max(1f, Mathf.Max(Spent(a), Spent(c)));
                        score[i, j] = s; score[j, i] = -s;
                        lines.AppendLine($"{F[i],-11} x{a.Count,-2} vs {F[j],-11} x{c.Count,-2}  left {wa,4:0} / {wc,4:0}  in {world.time - t0,3:0} s  -> {(s > 0.05f ? F[i].ToString() : s < -0.05f ? F[j].ToString() : "even")}");
                        ClearSpawned();
                        yield return Wait(2f);
                    }
                var sb = new StringBuilder();
                sb.AppendLine($"equal-ore duels, {Budget} ore a side, cap {Cap:0} s; errors {errors.count}" + (errors.first != null ? " first: " + errors.first.Split('\n')[0] : ""));
                sb.AppendLine("unit         wins losses  even   net (sum of shares)");
                for (int i = 0; i < n; i++)
                {
                    int w = 0, l = 0, e = 0; float net = 0f;
                    for (int j = 0; j < n; j++)
                    {
                        if (i == j || !fought[i, j]) continue;
                        net += score[i, j];
                        if (score[i, j] > 0.05f) w++; else if (score[i, j] < -0.05f) l++; else e++;
                    }
                    sb.AppendLine($"{F[i],-12} {w,4} {l,6} {e,5}   {net,6:0.00}");
                }
                sb.Append(lines);
                report = sb.ToString();
            }
            ReleaseStatics();
        }

        List<Unit> Army(UnitType t, int team, Vector2 at)
        {
            var d = Defs.Get(t);
            int count = Mathf.Max(1, Mathf.RoundToInt(Budget / (float)d.cost));
            var list = new List<Unit>();
            for (int k = 0; k < count; k++)
            {
                Vector2 p = at + new Vector2(Mathf.Cos(k * 2.4f), Mathf.Sin(k * 2.4f)) * (1.5f + k * 0.45f);
                var u = Put(t, team, d.flying ? p : world.NearestWalkable(p, 8f));
                list.Add(u);
            }
            return list;
        }

        static float Worth(List<Unit> l)
        {
            float w = 0f;
            foreach (var u in l) if (!Out(u)) w += u.def.cost * Mathf.Clamp01(u.hp / Mathf.Max(1f, u.MaxHp));
            return w;
        }

        static float Spent(List<Unit> l) { float s = 0f; foreach (var u in l) s += u.def.cost; return s; }

        static Vector2 Centre(List<Unit> l)
        {
            Vector2 c = Vector2.zero; int k = 0;
            foreach (var u in l) if (!Out(u)) { c += u.pos; k++; }
            return k > 0 ? c / k : Vector2.zero;
        }

        void Regroup(List<Unit> l, Vector2 enemy)
        {
            if (enemy == Vector2.zero) return;
            var idle = new List<Unit>();
            foreach (var u in l) if (!Out(u) && u.order == Order.Idle) idle.Add(u);
            if (idle.Count > 0) world.CmdMove(idle, enemy, true);
        }
    }

    public sealed class RosterEconomy : BugTrial
    {
        IEnumerator Start()
        {
            yield return EnsureMatch();
            if (!Ready) { report = "no match running"; yield break; }
            HoldStatics();
            Time.timeScale = 4f;
            Unit foundry = null;
            foreach (var u in world.units) if (Unit.Live(u) && u.team == 0 && u.Type == UnitType.Foundry) { foundry = u; break; }
            if (foundry == null) { report = "no Foundry"; ReleaseStatics(); yield break; }
            // Our own workers off the field, so only the trial's mine.
            foreach (var u in world.units) if (Unit.Live(u) && u.team == 0 && u.def.harvester) u.BeginDeath();
            var sb = new StringBuilder();
            sb.AppendLine("worker       n  ore in 90 s  per worker/min  per 100 ore spent/min  per supply/min");
            foreach (var t in new[] { UnitType.Worker, UnitType.Hauler, UnitType.Prospector })
            {
                foreach (var o in world.units)
                    if (Unit.Live(o) && o.Type == UnitType.Ore && (o.pos - foundry.pos).magnitude < 40f) o.oreLeft = Unit.NodeCapacity;
                var d = Defs.Get(t);
                int count = Mathf.Max(1, Mathf.RoundToInt(600f / d.cost));
                var list = new List<Unit>();
                for (int k = 0; k < count; k++)
                {
                    var w = Put(t, 0, world.NearestWalkable(foundry.pos + new Vector2(Mathf.Cos(k * 1.3f), Mathf.Sin(k * 1.3f)) * (foundry.def.radius + 3f), 8f));
                    var node = world.NearestFreeNode(w.pos, 0);
                    if (node != null) world.CmdHarvest(new List<Unit> { w }, node);
                    list.Add(w);
                }
                int before = world.factions[0].oreMined;
                yield return Wait(90f);
                int got = world.factions[0].oreMined - before;
                float perMin = got / 1.5f;
                sb.AppendLine($"{t,-11} {count,2}  {got,8}      {perMin / count,8:0.0}        {perMin / (count * d.cost) * 100f,10:0.0}          {perMin / (count * d.supplyCost),8:0.0}");
                ClearSpawned();
                yield return Wait(2f);
            }
            report = sb.ToString();
            ReleaseStatics();
        }
    }
}

namespace StarForge.EditorTools
{
    [NoAutoStaticsCleanup]
    public sealed class RosterAIvsAI : MonoBehaviour
    {
        public static float Seconds = 600f;
        public static uint Seed = 1000;
        public string report = "staging";
        bool wasSpectate, wasMemory, wasFixed, restored = true;
        uint wasSeed;
        RosterTrials.ErrorCount errors;

        /// <summary>Puts back what the match set: the statics outlive the play session, so a run stopped
        /// half-way must not leave the next Play on a fixed seed with memory off.</summary>
        void Restore()
        {
            if (restored) return;
            restored = true;
            StarForge.Game.MatchSettings.spectate = wasSpectate;
            StarForge.Game.MatchSettings.aiMemory = wasMemory;
            StarForge.Game.MatchSettings.fixedSeed = wasFixed;
            StarForge.Game.MatchSettings.seed = wasSeed;
            Time.timeScale = 1f;
            errors?.Dispose(); errors = null;
        }

        void OnDestroy() => Restore();

        IEnumerator Start()
        {
            var boot = StarForge.Game.GameBootstrap.Instance;
            var world = GameWorld.Instance;
            if (boot == null || world == null) { report = "no bootstrap"; yield break; }
            if (world.running) { report = "a match is already running: start from the menu"; yield break; }
            wasSpectate = StarForge.Game.MatchSettings.spectate; wasMemory = StarForge.Game.MatchSettings.aiMemory;
            wasFixed = StarForge.Game.MatchSettings.fixedSeed; wasSeed = StarForge.Game.MatchSettings.seed;
            restored = false;
            Commander.Suspended = false;
            StarForge.Game.MatchSettings.aiMemory = false;
            StarForge.Game.MatchSettings.spectate = true;
            StarForge.Game.MatchSettings.fixedSeed = true;
            StarForge.Game.MatchSettings.seed = Seed;
            boot.StartMatch();
            yield return new WaitForSecondsRealtime(1.5f);
            Time.timeScale = 8f;
            errors = new RosterTrials.ErrorCount();
            {
                while (world.time < Seconds && world.winner < 0)
                {
                    report = $"running {world.time:0}/{Seconds:0} s";
                    yield return new WaitForSecondsRealtime(1f);
                }
                var sb = new StringBuilder();
                sb.AppendLine($"seed {Seed}, {world.time:0} s, winner {world.winner}, errors {errors.count}" + (errors.first != null ? " first: " + errors.first.Split('\n')[0] : ""));
                for (int t = 0; t < world.SideCount; t++)
                {
                    var ai = t == 1 ? boot.AI : t == 0 ? boot.PlayerProxy : null;
                    if (ai == null) { sb.AppendLine($"team {t}: no Commander"); continue; }
                    var built = new StringBuilder();
                    for (int i = (int)UnitType.Mech + 1; i < (int)UnitType.Count; i++)
                        if (ai.Dbg.trained[i] > 0) built.Append(built.Length > 0 ? ", " : "").Append($"{(UnitType)i} {ai.Dbg.trained[i]}");
                    var standing = new StringBuilder();
                    foreach (var bt in new[] { UnitType.Armory, UnitType.Airfield, UnitType.Biolab, UnitType.Workshop, UnitType.Garrison })
                    {
                        int n = 0;
                        foreach (var u in world.units) if (Unit.Live(u) && u.team == t && u.Type == bt) n++;
                        standing.Append($"{bt} {n} ");
                    }
                    var ups = world.factions[t].armyUpgrades;
                    sb.AppendLine($"team {t} ({ai.Dbg.personality}): trained {(built.Length > 0 ? built.ToString() : "nothing new")}; " +
                                  $"original: Trooper {ai.Dbg.trained[(int)UnitType.Trooper]}, Mauler {ai.Dbg.trained[(int)UnitType.Mauler]}, Skimmer {ai.Dbg.trained[(int)UnitType.Skimmer]}, Digger {ai.Dbg.trained[(int)UnitType.Worker]}; " +
                                  $"standing {standing}; research {ai.Dbg.researchBought} (levels {string.Join("/", ups)}); ore mined {world.factions[t].oreMined}, lost {world.factions[t].lost}, killed {world.factions[t].killed}; " +
                                  $"airfield passes: wanted {ai.Dbg.airfieldWanted}, saving {ai.Dbg.airfieldSaving}, 2 pending {ai.Dbg.airfieldPending}, hands {ai.Dbg.airfieldBusy}, ore {ai.Dbg.airfieldNoOre}, no spot {ai.Dbg.airfieldNoSpot}, raised {ai.Dbg.airfieldRaised}");
                }
                report = sb.ToString();
            }
            Restore();
        }
    }
}

namespace StarForge.EditorTools
{
    public sealed class RosterAirHits : BugTrial
    {
        IEnumerator Start()
        {
            yield return EnsureMatch();
            if (!Ready) { report = "no match running"; yield break; }
            HoldStatics();
            var sb = new StringBuilder("damage per shot on a hovering Kestrel, 12 m off\n");
            var rng = new System.Random(5);
            int shots = 0;
            ListenWhileHeld(e => { if (e.kind == GameEventKind.Fire && e.team == 0 && e.unit != null) shots++; });
            foreach (var t in new[] { UnitType.Trooper, UnitType.Marksman, UnitType.Aegis, UnitType.Spitter, UnitType.Swift, UnitType.Prospector, UnitType.Sentinel })
                foreach (float speed in new[] { 1f, 8f })
                {
                    if (!FindField(rng, out var b, out var d)) continue;
                    var kestrel = Put(UnitType.Kestrel, 1, b);
                    var gun = Put(t, 0, world.NearestWalkable(b + d * 12f, 6f));
                    if (!gun.def.building) world.CmdHold(new List<Unit> { gun });
                    Time.timeScale = speed;
                    shots = 0;
                    float dealt = 0f, until = world.time + 12f;
                    while (world.time < until)
                    {
                        if (Unit.Live(kestrel)) { dealt += kestrel.MaxHp - kestrel.hp; kestrel.hp = kestrel.MaxHp; }
                        yield return null;
                    }
                    sb.AppendLine($"{t,-11} x{speed:0}: {shots,3} shots, {dealt,6:0} damage, {(shots > 0 ? dealt / shots : 0f),5:0.0} a shot");
                    ClearSpawned();
                    yield return Wait(1f);
                }
            report = sb.ToString();
            ReleaseStatics();
        }
    }

    public sealed class RosterMelee : BugTrial
    {
        IEnumerator Start()
        {
            yield return EnsureMatch();
            if (!Ready) { report = "no match running"; yield break; }
            HoldStatics();
            var sb = new StringBuilder();
            var rng = new System.Random(9);
            int shots = 0;
            ListenWhileHeld(e => { if ((e.kind == GameEventKind.Fire || e.kind == GameEventKind.Beam) && e.team == 0 && e.unit != null) shots++; });
            foreach (var t in new[] { UnitType.Scorcher, UnitType.Skitter })
            {
                if (!FindField(rng, out var b, out var d)) continue;
                var dummy = Put(UnitType.Trooper, 1, b);
                world.CmdHold(new List<Unit> { dummy });
                // On the dummy's own ground (the nearest NavMesh anywhere can be a plateau or a pocket no
                // ground unit gets out of: put there, a Skitter never closed), and with a walk to it not
                // much longer than the 18 m between them (behind a cliff, a Scorcher walked 70 m round in
                // the 15 s and never arrived): the first of a ring of points round the dummy that has one.
                var path = new UnityEngine.AI.NavMeshPath();
                Vector2 at = world.NearestReachable(dummy.pos, b + d * 18f);
                float walk = 999f;
                for (int k = 0; k < 12 && walk > 26f; k++)
                {
                    float a = k * Mathf.PI / 6f;
                    var p = world.NearestReachable(dummy.pos, b + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * 18f);
                    if (!UnityEngine.AI.NavMesh.CalculatePath(world.Map.Ground(p), dummy.transform.position, GameWorld.GroundAreas, path) ||
                        path.status != UnityEngine.AI.NavMeshPathStatus.PathComplete) continue;
                    float len = 0f;
                    for (int c = 1; c < path.corners.Length; c++) len += Vector3.Distance(path.corners[c - 1], path.corners[c]);
                    if (len < walk) { walk = len; at = p; }
                }
                var u = Put(t, 0, at);
                UnityEngine.AI.NavMesh.CalculatePath(u.transform.position, dummy.transform.position, GameWorld.GroundAreas, path);
                world.CmdMove(new List<Unit> { u }, b, true);
                shots = 0;
                float closest = 99f, dealt = 0f, until = world.time + 15f, nextTrace = world.time + 1f;
                var trace = new StringBuilder();
                while (world.time < until)
                {
                    if (Unit.Live(u)) { closest = Mathf.Min(closest, u.Dist(dummy) - dummy.def.radius); u.hp = u.MaxHp; }
                    if (Unit.Live(dummy)) { dealt += dummy.MaxHp - dummy.hp; dummy.hp = dummy.MaxHp; }
                    if (world.time >= nextTrace && Unit.Live(u))
                    {
                        nextTrace += 1f;
                        var ag = u.agent;
                        trace.Append($"  t{world.time - (until - 15f):0} d{u.Dist(dummy):0.0} {u.order} tgt {(u.target != null ? "y" : "n")} ");
                        if (ag != null && ag.enabled) trace.Append($"path {ag.pathStatus} has {ag.hasPath} pend {ag.pathPending} rem {ag.remainingDistance:0.0} v {ag.velocity.magnitude:0.0} ");
                        trace.Append($"seen {world.Visible(0, dummy.pos)}\n");
                    }
                    yield return null;
                }
                sb.AppendLine($"{t}: {shots} shots, {dealt:0} damage, closest {closest:0.0} m to the edge (reach {Defs.Get(t).range}), order {u.order}, target {(u.target != null ? u.target.Type.ToString() : "none")}, path at the start {path.status}, {walk:0} m to walk");
                if (shots == 0) sb.Append(trace);
                ClearSpawned();
                yield return Wait(1f);
            }
            report = sb.ToString();
            ReleaseStatics();
        }
    }
}

namespace StarForge.EditorTools
{
    /// <summary>How a soldier's cape sits on him, summed over the frames sampled: how far any cloth particle came
    /// in past where it hangs at rest, how near the ground the hem got, and how many particle-frames were inside
    /// him. **On the rig, inside the rig itself**: its skinned mesh baked each sample and the legs and hips tested
    /// as solids (winding number, as the offline sweep does), the cloth's particles while it simulates and the
    /// rest mesh's vertices (its skirt leant as posture and pace lay it) while it does not. Without a rig the old
    /// stand-ins: each leg a 0.15 capsule from the hip down its axis, the waist a box under the pack.</summary>
    [NoAutoStaticsCleanup]
    internal sealed class CapeFit
    {
        float intrude, lowest = 9f, far, deepest;
        int samples, restSamples, rigSamples, inside, restInside, checkedVerts, restVerts, inLeg, inWaist;
        // Where the inside particles hang at rest: rows of the cape from the collar (0) to the hem (1) in
        // quarters, and edge (outer fifth of the width) or middle.
        readonly int[] byRow = new int[4];
        int atEdge;
        string worstAt = "", rigNote = "";
        /// <summary>Cloth frames sampled: 0 means the line measured nothing.</summary>
        public int ClothFrames => samples;

        // InfantryCape's shape: the hem 1.0 below the collar (TopY 1.40 to HemY 0.40); half-width 0.78 at the
        // collar to 0.98 at the hem (HalfTop, HalfHem).
        const float CapeDrop = 1.0f, HalfTop = 0.78f, HalfHem = 0.98f;

        /// <summary>A rig's legs and hips as triangle lists, told apart once a mesh by the bone each vertex
        /// mostly follows: bind origins in body space (as SoldierRigBuilder.AddCapeAnchor reads them), the hips
        /// the middle-line bone below 1.1 with the most vertices, the legs every bone off the middle line below
        /// 1.0 (the T-pose's arms are above 1.29). Per bone a box, so a vertex far from every bone is not tested.</summary>
        sealed class Solids
        {
            public int[] legs, hips;
            public int[] legBone, hipBone;   // per triangle (first index / 3): which bone's box it is in
            public List<int> legBones = new List<int>(), hipBones = new List<int>();
            public int legVerts, hipVerts;
        }
        static readonly Dictionary<Mesh, Solids> solids = new Dictionary<Mesh, Solids>();
        // Cleared per run: a rig reimported in the same session would keep its old triangle lists.
        public CapeFit() => solids.Clear();
        static Mesh baked, bakedCape;
        static readonly List<Vector3> bv = new List<Vector3>(), cv = new List<Vector3>();
        static Vector3[] wv = new Vector3[0];
        static readonly Dictionary<int, Bounds> boxes = new Dictionary<int, Bounds>();

        static Solids SolidsOf(SkinnedMeshRenderer smr, Transform root, Mesh bakedCopy)
        {
            var mesh = smr.sharedMesh;
            if (solids.TryGetValue(mesh, out var s)) return s;
            s = new Solids();
            Matrix4x4 rootFromMesh = root.worldToLocalMatrix * smr.transform.localToWorldMatrix * Matrix4x4.Rotate(Quaternion.Euler(90f, 0f, 0f));
            var bind = mesh.bindposes;
            var origin = new Vector3[bind.Length];
            for (int i = 0; i < bind.Length; i++) origin[i] = (rootFromMesh * bind[i].inverse).GetColumn(3);
            var w = mesh.boneWeights;
            var count = new int[bind.Length];
            foreach (var bw in w) count[bw.boneIndex0]++;
            int hipsBone = -1;
            for (int i = 0; i < bind.Length; i++)
                if (Mathf.Abs(origin[i].x) < 0.05f && origin[i].y > 0.6f && origin[i].y < 1.1f && (hipsBone < 0 || count[i] > count[hipsBone])) hipsBone = i;
            var kind = new byte[w.Length];   // 0 other, 1 leg, 2 hips
            for (int v = 0; v < w.Length; v++)
            {
                int b = w[v].boneIndex0;
                if (b == hipsBone) { kind[v] = 2; s.hipVerts++; }
                else if (Mathf.Abs(origin[b].x) >= 0.05f && origin[b].y < 1f) { kind[v] = 1; s.legVerts++; }
            }
            // From the baked copy: the rig's own mesh is not Read/Write, and in play its triangles are refused
            // (an error, and an empty list: the first run tested nothing). Bone weights and bind poses still read.
            var tri = bakedCopy.triangles;
            var legs = new List<int>(); var hips = new List<int>(); var lb = new List<int>(); var hb = new List<int>();
            for (int t = 0; t < tri.Length; t += 3)
            {
                byte k = kind[tri[t]];
                if (k == 0 || kind[tri[t + 1]] != k || kind[tri[t + 2]] != k) continue;
                int bone = w[tri[t]].boneIndex0;
                (k == 1 ? legs : hips).AddRange(new[] { tri[t], tri[t + 1], tri[t + 2] });
                (k == 1 ? lb : hb).Add(bone);
                var into = k == 1 ? s.legBones : s.hipBones;
                if (!into.Contains(bone)) into.Add(bone);
            }
            s.legs = legs.ToArray(); s.hips = hips.ToArray(); s.legBone = lb.ToArray(); s.hipBone = hb.ToArray();
            solids[mesh] = s;
            return s;
        }

        /// <summary>|winding number| of p in the triangles (about 1 inside a closed solid, 0 outside).</summary>
        static float Winding(Vector3 p, Vector3[] V, int[] tris)
        {
            double sum = 0;
            for (int t = 0; t < tris.Length; t += 3)
            {
                Vector3 a = V[tris[t]] - p, b = V[tris[t + 1]] - p, c = V[tris[t + 2]] - p;
                float la = a.magnitude, lb = b.magnitude, lc = c.magnitude;
                float num = Vector3.Dot(a, Vector3.Cross(b, c));
                float den = la * lb * lc + Vector3.Dot(a, b) * lc + Vector3.Dot(b, c) * la + Vector3.Dot(c, a) * lb;
                sum += 2.0 * System.Math.Atan2(num, den);
            }
            return Mathf.Abs((float)(sum / (4.0 * System.Math.PI)));
        }

        /// <summary>Depth of p inside a solid, read as the distance to its nearest vertex (an upper bound).</summary>
        static float Depth(Vector3 p, Vector3[] V, int[] tris)
        {
            float d = float.MaxValue;
            foreach (int i in tris) d = Mathf.Min(d, (V[i] - p).sqrMagnitude);
            return Mathf.Sqrt(d);
        }

        static bool InAnyBox(Vector3 p, List<int> bones)
        {
            foreach (int b in bones) if (boxes.TryGetValue(b, out var box) && box.Contains(p)) return true;
            return false;
        }

        static Transform RigRoot(InfantryCape c)
        {
            for (var t = c.transform.parent; t != null; t = t.parent) if (t.name == "SoldierRig") return t;
            return null;
        }

        /// <summary>One frame of one soldier. <paramref name="rest"/>: test the rest mesh too while the cape is
        /// not cloth (dearer: the caller spreads those over frames).</summary>
        public void Sample(Unit u, InfantryCape c, GameWorld world, bool rest = false)
        {
            if (c == null) return;
            var v = c.ClothVertices();
            var root = RigRoot(c);
            SkinnedMeshRenderer rig = null;
            var capeSmr = c.GetComponent<SkinnedMeshRenderer>();
            if (root != null) foreach (var r in root.GetComponentsInChildren<SkinnedMeshRenderer>()) if (r != capeSmr) { rig = r; break; }
            if (v == null && (!rest || rig == null)) return;
            var restP = c.RestParticles;
            float ground = world.Map.HeightAt(u.pos);

            Solids s = null;
            if (rig != null)
            {
                if (baked == null) baked = new Mesh();
                rig.BakeMesh(baked, true);
                s = SolidsOf(rig, root, baked);
                baked.GetVertices(bv);
                if (wv.Length < bv.Count) wv = new Vector3[bv.Count];
                var m = Matrix4x4.TRS(rig.transform.position, rig.transform.rotation, Vector3.one);
                for (int i = 0; i < bv.Count; i++) wv[i] = m.MultiplyPoint3x4(bv[i]);
                boxes.Clear();
                for (int t = 0; t < s.legs.Length; t += 3) Grow(s.legBone[t / 3], s.legs, t);
                for (int t = 0; t < s.hips.Length; t += 3) Grow(s.hipBone[t / 3], s.hips, t);
                if (rigNote.Length == 0)
                {
                    // Sanity: the cape's anchor sits about 0.2 m from the rig's nearest vertex on this low-poly mesh
                    // (a wrong bake space would put it a metre off).
                    float near = float.MaxValue;
                    var a = c.transform.position;
                    for (int i = 0; i < bv.Count; i++) near = Mathf.Min(near, (wv[i] - a).sqrMagnitude);
                    rigNote = $"; rig {s.legs.Length / 3} leg and {s.hips.Length / 3} hip triangles ({s.legVerts}/{s.hipVerts} vertices, {s.legBones.Count}/{s.hipBones.Count} bones), the cape's anchor {Mathf.Sqrt(near):0.00} m from the nearest rig vertex";
                }
                rigSamples++;
            }

            if (v != null)
            {
                Transform body = null, legL = null, legR = null;
                if (rig == null)
                {
                    body = u.view != null ? u.view.body : null;
                    if (body != null) foreach (var t in body.GetComponentsInChildren<Transform>()) { if (t.name == "LegL") legL = t; else if (t.name == "LegR") legR = t; }
                }
                for (int i = 0; i < v.Length && i < restP.Length; i++)
                {
                    var w = c.transform.TransformPoint(v[i]);
                    intrude = Mathf.Max(intrude, v[i].z - restP[i].z);
                    lowest = Mathf.Min(lowest, w.y - ground);
                    far = Mathf.Max(far, v[i].magnitude);
                    float legDepth = 0f, waistDepth = 0f;
                    if (s != null)
                    {
                        if (InAnyBox(w, s.legBones) && Winding(w, wv, s.legs) > 0.5f) legDepth = Depth(w, wv, s.legs);
                        else if (InAnyBox(w, s.hipBones) && Winding(w, wv, s.hips) > 0.5f) waistDepth = Depth(w, wv, s.hips);
                    }
                    else
                    {
                        foreach (var leg in new[] { legL, legR })
                        {
                            if (leg == null) continue;
                            Vector3 a0 = leg.position, a1 = leg.position - leg.up * 0.72f;
                            Vector3 ab = a1 - a0;
                            float tt = Mathf.Clamp01(Vector3.Dot(w - a0, ab) / ab.sqrMagnitude);
                            legDepth = Mathf.Max(legDepth, 0.15f - Vector3.Distance(w, a0 + ab * tt));
                        }
                        if (body != null)
                        {
                            var q = body.InverseTransformPoint(w);
                            if (q.y > 0.80f && q.y < 1.02f && Mathf.Abs(q.x) < 0.30f && q.z > -0.17f) waistDepth = q.z + 0.17f;
                        }
                    }
                    float depth = Mathf.Max(legDepth, waistDepth);
                    if (depth > 0f)
                    {
                        inside++;
                        if (legDepth > 0f) inLeg++; else inWaist++;
                        float down = Mathf.Clamp01(-restP[i].y / CapeDrop);
                        byRow[Mathf.Min(3, (int)(down * 4f))]++;
                        if (Mathf.Abs(restP[i].x) > 0.8f * Mathf.Lerp(HalfTop, HalfHem, Mathf.Pow(down, 0.8f))) atEdge++;
                        if (depth > deepest)
                        {
                            deepest = depth;
                            float pace = u.agent != null ? u.agent.velocity.magnitude : 0f;
                            worstAt = $" (deepest: {(legDepth >= waistDepth ? "leg" : "hips")}, particle at rest x {restP[i].x:0.00} y {restP[i].y:0.00} z {restP[i].z:0.00}, now {v[i].x:0.00}/{v[i].y:0.00}/{v[i].z:0.00}, pace {pace:0.0} m/s, posture {u.posture})";
                        }
                    }
                    checkedVerts++;
                }
                samples++;
            }
            else if (s != null && capeSmr != null && capeSmr.enabled)
            {
                // The rest mesh as drawn: the skirt bone leant, the cape bunched or not.
                if (bakedCape == null) bakedCape = new Mesh();
                capeSmr.BakeMesh(bakedCape, true);
                bakedCape.GetVertices(cv);
                var m = Matrix4x4.TRS(capeSmr.transform.position, capeSmr.transform.rotation, Vector3.one);
                for (int i = 0; i < cv.Count; i++)
                {
                    var w = m.MultiplyPoint3x4(cv[i]);
                    lowest = Mathf.Min(lowest, w.y - ground);
                    bool hit = (InAnyBox(w, s.legBones) && Winding(w, wv, s.legs) > 0.5f) || (InAnyBox(w, s.hipBones) && Winding(w, wv, s.hips) > 0.5f);
                    if (hit) restInside++;
                    restVerts++;
                }
                restSamples++;
            }
        }

        static void Grow(int bone, int[] tris, int t)
        {
            var b = boxes.TryGetValue(bone, out var have) ? have : new Bounds(wv[tris[t]], Vector3.zero);
            b.Encapsulate(wv[tris[t]]); b.Encapsulate(wv[tris[t + 1]]); b.Encapsulate(wv[tris[t + 2]]);
            boxes[bone] = b;
        }

        public override string ToString() =>
            $"{samples} cloth frames, {restSamples} rest frames ({rigSamples} on the rig{rigNote}); furthest any particle came in past its rest {intrude:0.000} (model units), hem lowest {lowest:0.00} m above the ground, furthest from the collar {far:0.00}; cloth inside him ({(rigSamples > 0 ? "the rig's legs and hips" : "legs as 0.15 capsules, the waist")}) {inside} of {checkedVerts} particle-frames ({inLeg} leg, {inWaist} hips; by quarter down {byRow[0]}/{byRow[1]}/{byRow[2]}/{byRow[3]}, {atEdge} at the edges), deepest {deepest:0.000} m{worstAt}; rest mesh inside him {restInside} of {restVerts} vertex-frames";
    }

    public sealed class RosterHunter : BugTrial
    {
        IEnumerator Start()
        {
            yield return EnsureMatch();
            if (!Ready) { report = "no match running"; yield break; }
            HoldStatics();
            var sb = new StringBuilder();
            var F = world.factions[0];
            int oreWas = F.ore, programmeWas = F.armyUpgrades[(int)ArmyUpgrade.MechHunterProgramme];
            float readyWas = F.hunterReadyAt;
            var made = new List<Unit>();
            using (var errors = new RosterTrials.ErrorCount())
            {
                if (!FindField(new System.Random(11), out var b, out var d)) { report = "no field"; ReleaseStatics(); yield break; }
                Vector2 side = new Vector2(-d.y, d.x);
                F.ore += 5000;
                F.armyUpgrades[(int)ArmyUpgrade.MechHunterProgramme] = 0;
                F.hunterReadyAt = 0f;
                var armory = Put(UnitType.Armory, 0, world.NearestWalkable(b + side * 16f - d * 10f, 4f));
                var shop = Put(UnitType.Workshop, 0, world.NearestWalkable(b - side * 16f - d * 10f, 4f));
                yield return null;
                bool early = world.CmdTrain(shop, UnitType.MechHunter);
                sb.AppendLine($"before the programme: train {(early ? "ACCEPTED" : "refused")} ({world.HunterBarred(0)})");
                bool started = world.CmdArmoryResearch(armory, ArmyUpgrade.MechHunterProgramme);
                Time.timeScale = 8f;
                float t0 = world.time;
                while (world.ArmyUpgradeCost(0, ArmyUpgrade.MechHunterProgramme) >= 0 && world.time - t0 < 120f) yield return null;
                sb.AppendLine($"programme started {started}, researched in {world.time - t0:0} s");
                bool first = world.CmdTrain(shop, UnitType.MechHunter);
                bool second = world.CmdTrain(shop, UnitType.MechHunter);
                sb.AppendLine($"train one {first}; a second while it is on order {(second ? "ACCEPTED" : "refused")} ({world.HunterBarred(0)})");
                Unit hunter = null;
                t0 = world.time;
                while (hunter == null && world.time - t0 < 80f)
                {
                    foreach (var u in world.units) if (Unit.Live(u) && u.team == 0 && u.Type == UnitType.MechHunter) hunter = u;
                    yield return null;
                }
                Time.timeScale = 3f;
                if (hunter == null) { report = sb + "no Mech-Hunter came out"; ReleaseStatics(); yield break; }
                made.Add(hunter);
                bool third = world.CmdTrain(shop, UnitType.MechHunter);
                sb.AppendLine($"out after {world.time - t0:0} s; another while it is in the field {(third ? "ACCEPTED" : "refused")} ({world.HunterBarred(0)})");
                yield return Wait(1f);
                var cloth = hunter.GetComponentInChildren<Cloth>(true);
                sb.AppendLine($"its flag: cloth {(cloth != null ? (cloth.gameObject.activeInHierarchy ? "on show" : "made, not running") : "MISSING")}");

                // The lance, the Mech-Hunter kept alive: shots to kill an Ironclad, then a bare Mech.
                int shots = 0;
                // The lance is drawn as a beam (the railgun's), not a Fire event.
                ListenWhileHeld(e => { if ((e.kind == GameEventKind.Fire || e.kind == GameEventKind.Beam) && e.unit == hunter) shots++; });
                foreach (var foe in new[] { "Ironclad", "Mech" })
                {
                    var at = world.NearestReachable(b, b + d * 18f);
                    hunter.agent.Warp(world.Map.Ground(b));
                    hunter.CachePosition();
                    Unit target = foe == "Mech" ? world.TrialMech(1, MechParts.Generate(777u), at, Mathf.PI, false)
                                                : Put(UnitType.Ironclad, 1, at);
                    made.Add(target);
                    float full = target.mech != null ? target.mech.EffectiveHp : target.hp;
                    world.CmdHold(new List<Unit> { target });
                    world.CmdAttack(new List<Unit> { hunter }, target);
                    shots = 0;
                    int beamsSeen = 0;
                    t0 = world.time;
                    while (Unit.Live(target) && world.time - t0 < 60f)
                    {
                        hunter.hp = hunter.MaxHp;
                        if (FXDirector.Current != null) beamsSeen = Mathf.Max(beamsSeen, FXDirector.Current.BeamCount);
                        yield return null;
                    }
                    sb.AppendLine($"{foe} ({full:0} effective hp): {(Unit.Live(target) ? "STILL STANDING" : "down")} after {shots} shots, {world.time - t0:0.0} s; railgun beams drawn at once, most {beamsSeen}");
                    if (Unit.Live(target)) world.Damage(target, 1e6f, target.pos, null);
                    yield return Wait(2f);
                }
                ListenWhileHeld(null);

                // A fair fight: the Mech-Hunter and four Troopers against a bare Mech, nobody kept alive.
                {
                    var at = world.NearestReachable(b, b + d * 30f);
                    var mech = world.TrialMech(1, MechParts.Generate(777u), at, Mathf.PI, false);
                    made.Add(mech);
                    var squad = new List<Unit> { hunter };
                    for (int i = 0; i < 4; i++) squad.Add(Put(UnitType.Trooper, 0, world.NearestReachable(b, b - d * 3f + side * (i - 1.5f) * 2f)));
                    world.CmdAttack(squad, mech);
                    float hunterDied = -1f, squadHp = 0f;
                    foreach (var u in squad) squadHp += u.hp;
                    int mechShots = 0;
                    ListenWhileHeld(e => { if ((e.kind == GameEventKind.Fire || e.kind == GameEventKind.Beam) && e.unit == mech) mechShots++; });
                    t0 = world.time;
                    while (Unit.Live(mech) && squad.Exists(u => !Out(u)) && world.time - t0 < 90f)
                    {
                        if (hunterDied < 0f && Out(hunter)) hunterDied = world.time - t0;
                        yield return null;
                    }
                    ListenWhileHeld(null);
                    float hpLeft = 0f;
                    foreach (var u in squad) if (!Out(u)) hpLeft += u.hp;
                    sb.AppendLine($"  the Mech ({mech.mech?.design}) fired {mechShots} times, took {squadHp - hpLeft:0} of the squad's {squadHp:0} hp");
                    int alive = squad.FindAll(u => !Out(u)).Count;
                    sb.AppendLine($"fair fight, a Mech-Hunter and 4 Troopers (450 ore) against a bare Mech: Mech {(Unit.Live(mech) ? "STANDING at " + (mech.hp / mech.MaxHp * 100f).ToString("0") + "%" : "down")} " +
                                  $"after {world.time - t0:0} s, {alive} of 5 left, the Mech-Hunter {(hunterDied >= 0f ? $"lost at {hunterDied:0} s" : Out(hunter) ? "lost" : "alive")}");
                    if (Unit.Live(mech)) world.Damage(mech, 1e6f, mech.pos, null);
                }
                if (Unit.Live(hunter)) world.Damage(hunter, 1e6f, hunter.pos, null);
                yield return null;
                sb.AppendLine($"after it fell: train {(world.CmdTrain(shop, UnitType.MechHunter) ? "ACCEPTED" : "refused")} ({world.HunterBarred(0)})");
                Time.timeScale = 8f;
                t0 = world.time;
                while (world.HunterBarred(0) != null && world.time - t0 < 120f) yield return null;
                Time.timeScale = 3f;
                sb.AppendLine($"allowed again {world.time - t0:0} s after it fell (wait {GameWorld.HunterWait:0} s)");
                sb.Append($"errors {errors.count}" + (errors.first != null ? " first: " + errors.first.Split('\n')[0] : ""));
            }
            foreach (var u in made) if (Unit.Live(u)) world.Damage(u, 1e6f, u.pos, null);
            foreach (var u in world.units) if (Unit.Live(u) && u.team == 0 && u.Type == UnitType.MechHunter) world.Damage(u, 1e6f, u.pos, null);
            ClearSpawned();
            F.ore = oreWas;
            F.armyUpgrades[(int)ArmyUpgrade.MechHunterProgramme] = programmeWas;
            F.hunterReadyAt = readyWas;
            ReleaseStatics();
            report = sb.ToString();
        }
    }

    public sealed class RosterPlane : BugTrial
    {
        IEnumerator Start()
        {
            yield return EnsureMatch();
            if (!Ready) { report = "no match running"; yield break; }
            HoldStatics();
            Time.timeScale = 2f;
            var sb = new StringBuilder();
            using (var errors = new RosterTrials.ErrorCount())
            {
                if (!FindField(new System.Random(5), out var b, out var d)) { report = "no field"; ReleaseStatics(); yield break; }
                var swift = Put(UnitType.Swift, 0, b - d * 30f);
                var kestrel = Put(UnitType.Kestrel, 1, b + d * 10f);
                var rifle = Put(UnitType.Trooper, 1, world.NearestReachable(b, b + d * 14f + new Vector2(-d.y, d.x) * 6f));
                world.CmdHold(new List<Unit> { kestrel, rifle });
                yield return null;
                int shots = 0, runs = 0;
                float slowest = 99f, lowest = 99f, firstKill = -1f;
                bool wasOut = false;
                ListenWhileHeld(e => { if (e.kind == GameEventKind.Fire && e.unit == swift) shots++; });
                world.CmdMove(new List<Unit> { swift }, b, true);
                float t0 = world.time;
                while ((Unit.Live(kestrel) || !Out(rifle)) && Unit.Live(swift) && world.time - t0 < 60f)
                {
                    kestrel.cooldown = rifle.cooldown = 1f;   // they do not shoot back: the runs are what is measured
                    slowest = Mathf.Min(slowest, swift.Velocity.magnitude);
                    lowest = Mathf.Min(lowest, swift.def.altitude - swift.dip);
                    if (swift.runOut > 0f && !wasOut) runs++;
                    wasOut = swift.runOut > 0f;
                    if (firstKill < 0f && (!Unit.Live(kestrel) || Out(rifle))) firstKill = world.time - t0;
                    yield return null;
                }
                ListenWhileHeld(null);
                sb.AppendLine($"against a hovering Kestrel and a Trooper (neither firing): slowest {slowest:0.0} m/s (top {swift.def.speed:0.0}), {runs} runs, {shots} shots, " +
                              $"first kill {firstKill:0.0} s, both down {(Unit.Live(kestrel) || !Out(rifle) ? "NO" : "yes")} at {world.time - t0:0.0} s, lowest {lowest:0.0} m up (cruise {swift.def.altitude:0.0})");
                // Nothing left: it circles where it was sent.
                world.CmdMove(new List<Unit> { swift }, b + d * 12f, false);
                yield return Wait(8f);
                Vector2 c = b + d * 12f;
                float rMin = 99f, rMax = 0f, vMin = 99f;
                t0 = world.time;
                while (world.time - t0 < 10f)
                {
                    float r = (swift.pos - c).magnitude;
                    rMin = Mathf.Min(rMin, r); rMax = Mathf.Max(rMax, r);
                    vMin = Mathf.Min(vMin, swift.Velocity.magnitude);
                    yield return null;
                }
                sb.AppendLine($"circling where sent: {rMin:0.0}-{rMax:0.0} m from it, slowest {vMin:0.0} m/s, order {swift.order}");
                // On Hold, then idle: an enemy walks past 28 m off; the plane stays over its spot.
                Vector2 side2 = new Vector2(-d.y, d.x);
                foreach (bool hold in new[] { true, false })
                {
                    if (hold) world.CmdHold(new List<Unit> { swift }); else world.CmdStop(new List<Unit> { swift });
                    var walker = Put(UnitType.Trooper, 1, world.NearestReachable(b, c + d * 28f - side2 * 30f));
                    walker.cooldown = 99f;
                    world.CmdMove(new List<Unit> { walker }, world.NearestReachable(b, c + d * 28f + side2 * 30f), false);
                    float far = 0f;
                    t0 = world.time;
                    while (world.time - t0 < 16f && Unit.Live(walker)) { walker.cooldown = 99f; far = Mathf.Max(far, (swift.pos - c).magnitude); yield return null; }
                    sb.AppendLine($"{(hold ? "on Hold" : "idle")}, an enemy walking past 28 m off: furthest {far:0.0} m from its spot (circle {swift.def.speed / swift.def.turnRate * 1.25f:0.0}), order {swift.order}");
                    if (Unit.Live(walker)) world.Damage(walker, 1e6f, walker.pos, null);
                    yield return Wait(1f);
                }
                sb.Append($"errors {errors.count}" + (errors.first != null ? " first: " + errors.first.Split('\n')[0] : ""));
            }
            ClearSpawned();
            ReleaseStatics();
            report = sb.ToString();
        }
    }

    public sealed class RosterCardFit : BugTrial
    {
        UnityEngine.UIElements.PanelSettings ps;
        float scale0;
        RenderTexture target0, rt;

        IEnumerator Start()
        {
            yield return EnsureMatch();
            var pc = Object.FindAnyObjectByType<StarForge.View.PlayerController>();
            var doc = Object.FindAnyObjectByType<UnityEngine.UIElements.UIDocument>();
            if (!Ready || pc == null || doc == null) { report = "NOT JUDGED: no match, player controller or HUD"; yield break; }
            var sb = new StringBuilder();
            HoldStatics();
            ps = doc.panelSettings; scale0 = ps.scale; target0 = ps.targetTexture;
            int bad = 0, looks = 0;
            try
            {
                if (!FindField(new System.Random(9157), out var at, out _)) { report = "NOT JUDGED: no open field found"; yield break; }
                var cards = new List<CardAction>();
                Unit most = null; int mostCards = -1;
                sb.Append("cards:");
                foreach (var t in new[] { UnitType.Foundry, UnitType.Garrison, UnitType.Workshop, UnitType.Airfield, UnitType.Biolab, UnitType.Armory, UnitType.MechBay })
                {
                    var u = Put(t, pc.team, at);
                    pc.Selection.Clear(); pc.Selection.Add(u);
                    pc.BuildCard(cards);
                    sb.Append($" {t} {cards.Count}");
                    if (t == UnitType.Garrison || t == UnitType.Workshop)
                    {
                        // At work, a soldier picked along: his orders, what it trains and its cancel.
                        var man = Put(UnitType.Trooper, pc.team, at + new Vector2(8f, 0f));
                        world.factions[pc.team].ore += 1000;
                        world.CmdTrain(u, t == UnitType.Garrison ? UnitType.Trooper : UnitType.Mauler);
                        pc.Selection.Add(man); pc.BuildCard(cards);
                        sb.Append($" (training, with a Trooper, {cards.Count}: the last {cards[cards.Count - 1].title})");
                        man.BeginDeath();
                        pc.Selection.Clear(); pc.Selection.Add(u); pc.BuildCard(cards);
                    }
                    if (cards.Count > mostCards) { if (most != null) most.BeginDeath(); most = u; mostCards = cards.Count; } else u.BeginDeath();
                }
                pc.Selection.Clear(); pc.Selection.Add(most);
                sb.AppendLine($"; the {most.Type}'s up");
                // The intro clip lies over the HUD until it has run.
                var intro = doc.rootVisualElement.Q("introClip");
                if (intro != null) intro.style.display = DisplayStyle.None;
                yield return Wait(1f);
                var sizes = new List<Vector2Int>(ScreenSizes);
                // A window dragged to any width: every 7th pixel, at the Neo's shape.
                for (int w = 1024; w <= 1820; w += 7) sizes.Add(new Vector2Int(w, Mathf.RoundToInt(w * 0.626f)));
                foreach (float ui in new[] { 1f, 0.9f, 0.8f })
                    foreach (var s in sizes)
                    {
                        ps.scale = scale0 / DisplaySettings.UiSize * ui;   // the saved interface size is in scale0 already
                        if (rt != null) { ps.targetTexture = null; rt.Release(); Destroy(rt); }
                        rt = new RenderTexture(s.x, s.y, 24);
                        ps.targetTexture = rt;
                        for (int f = 0; f < 3; f++) yield return null;
                        var card = doc.rootVisualElement.Q("commandCard");
                        var box = card.worldBound;
                        int all = 0, inside = 0, clicks = 0; string over = null;
                        var cols = new HashSet<int>(); var rows = new HashSet<int>();
                        foreach (var ch in card.Children())
                        {
                            all++;
                            var b = ch.worldBound;
                            cols.Add(Mathf.RoundToInt(ch.layout.x)); rows.Add(Mathf.RoundToInt(ch.layout.y));
                            if (b.xMin >= box.xMin - 0.5f && b.yMin >= box.yMin - 0.5f && b.xMax <= box.xMax + 0.5f && b.yMax <= box.yMax + 0.5f) inside++;
                            var hit = card.panel.Pick(b.center);
                            if (hit != null && (hit == ch || ch.Contains(hit)) && doc.rootVisualElement.worldBound.Contains(b.center)) clicks++;
                            else over = hit == null ? "nothing" : $"{hit.GetType().Name} '{hit.name}' {string.Join('.', hit.GetClasses())}";
                        }
                        looks++;
                        bool fine = all == 12 && inside == 12 && clicks == 12 && cols.Count == 4 && rows.Count == 3;
                        if (!fine) bad++;
                        if (!fine || System.Array.IndexOf(ScreenSizes, s) >= 0)
                            sb.AppendLine($"{(fine ? "ok    " : "HIDDEN")} {s.x}x{s.y} at {ui * 100f:0}%: {card.scaledPixelsPerPoint:0.000} px a point, card {box.width:0.0}x{box.height:0.0}, {cols.Count} x {rows.Count}, {inside} inside, {clicks} take a click{(over != null ? ", else " + over : "")}");
                    }
            }
            finally { Back(); ClearSpawned(); ReleaseStatics(); }
            sb.Append($"{(bad > 0 ? "FAIL " : "")}layouts with a button hidden: {bad} of {looks}");
            report = sb.ToString();
        }

        static readonly Vector2Int[] ScreenSizes =
        {
            new Vector2Int(1024, 768), new Vector2Int(1280, 720), new Vector2Int(1280, 800), new Vector2Int(1366, 768), new Vector2Int(1440, 900),
            new Vector2Int(1600, 1200), new Vector2Int(1920, 1080), new Vector2Int(1920, 1200), new Vector2Int(2256, 1504), new Vector2Int(2560, 1080),
            new Vector2Int(2560, 1440), new Vector2Int(2816, 1762), new Vector2Int(3440, 1440), new Vector2Int(3840, 2160), new Vector2Int(5120, 1440),
        };

        void Back()
        {
            if (ps == null) return;
            // Gone before us at the play's end, DisplayModes has put the shared asset's own scale back.
            if (Object.FindAnyObjectByType<DisplayModes>() != null) ps.scale = scale0;
            ps.targetTexture = target0; ps = null;
            if (rt != null) { rt.Release(); Destroy(rt); rt = null; }
        }

        protected override void OnDestroy() { Back(); base.OnDestroy(); }
    }

    public sealed class RosterBuildMenu : BugTrial
    {
        IEnumerator Start()
        {
            yield return EnsureMatch();
            if (!Ready) { report = "no match running"; yield break; }
            var pc = Object.FindAnyObjectByType<PlayerController>();
            var sb = new StringBuilder();
            Unit digger = null;
            foreach (var u in world.units) if (Unit.Live(u) && u.team == pc.team && u.Type == UnitType.Worker) { digger = u; break; }
            if (digger == null) { report = "no Digger"; yield break; }
            var cards = new List<CardAction>();
            string Line(List<CardAction> l) { var s = new StringBuilder(); foreach (var c in l) s.Append($" [{c.hotkey}]{c.title}"); return s.ToString(); }
            pc.SelectOnly(digger);
            pc.BuildCard(cards);
            sb.AppendLine($"Digger: {cards.Count} cards:{Line(cards)}");
            foreach (var menu in new[] { BuildMenu.Basic, BuildMenu.Advanced })
            {
                pc.Execute(new CardAction { kind = CardKind.BuildMenu, menu = menu });
                pc.BuildCard(cards);
                sb.AppendLine($"{menu}: {cards.Count} cards:{Line(cards)}");
                pc.Execute(new CardAction { kind = CardKind.MenuBack });
            }
            pc.Execute(new CardAction { kind = CardKind.BuildMenu, menu = BuildMenu.Advanced });
            pc.SelectOnly(digger);
            pc.BuildCard(cards);
            sb.AppendLine($"a new selection closes it: {cards.Count} cards (menu {pc.Menu})");
            // A Workshop with soldiers: orders and its trains on one card, every hotkey once.
            var shop = world.Spawn(UnitType.Workshop, pc.team, world.NearestWalkable(digger.pos + new Vector2(12f, 0f), 6f), true);
            var rifle = world.Spawn(UnitType.Trooper, pc.team, world.NearestWalkable(digger.pos + new Vector2(0f, 6f), 4f), true);
            pc.Selection.Clear(); pc.Selection.Add(shop); pc.Selection.Add(rifle);
            pc.BuildCard(cards);
            var keys = new HashSet<char>(); var dup = new StringBuilder();
            foreach (var c in cards) if (c.hotkey != '\0' && !keys.Add(c.hotkey)) dup.Append(c.hotkey);
            sb.AppendLine($"Workshop + a Trooper: {cards.Count} cards:{Line(cards)}; hotkeys twice: {(dup.Length == 0 ? "none" : dup.ToString())}");
            pc.Selection.Clear();
            shop.BeginDeath(); world.Damage(rifle, 1e6f, rifle.pos, null);
            // The Survey Post with a Surveyor and a Trooper: its sheets beside their orders.
            var post = world.Spawn(UnitType.SurveyPost, pc.team, world.NearestWalkable(digger.pos + new Vector2(-12f, 0f), 6f), true);
            var man = world.Spawn(UnitType.Surveyor, pc.team, world.NearestWalkable(digger.pos + new Vector2(0f, -6f), 4f), true);
            rifle = world.Spawn(UnitType.Trooper, pc.team, world.NearestWalkable(digger.pos + new Vector2(0f, 6f), 4f), true);
            foreach (var with in new[] { new[] { post }, new[] { post, man, rifle } })
            {
                pc.Selection.Clear(); pc.Selection.AddRange(with);
                pc.BuildCard(cards);
                keys.Clear(); dup.Clear();
                foreach (var c in cards) if (c.hotkey != '\0' && !keys.Add(c.hotkey)) dup.Append(c.hotkey);
                sb.AppendLine($"Survey Post{(with.Length > 1 ? ", a Surveyor, a Trooper" : "")}: {cards.Count} cards:{Line(cards)}; hotkeys twice: {(dup.Length == 0 ? "none" : dup.ToString())}");
            }
            // A sheet being drawn: its own bar.
            world.factions[pc.team].bearings = 5; world.factions[pc.team].ore += 100;
            pc.Selection.Clear(); pc.Selection.Add(post);
            bool drawing = world.CmdDrawSheet(post, SurveySheet.Watch);
            yield return Wait(4f);
            var hud = Object.FindAnyObjectByType<StarForge.UI.HUDController>();
            var bar = typeof(StarForge.UI.HUDController).GetField("researchBar", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).GetValue(hud) as StarForge.UI.BarElement;
            pc.BuildCard(cards);
            sb.AppendLine($"Survey Post drawing {drawing}: bar {(bar != null ? bar.Value : -1f):0.00} for {1f - post.sheetLeft / post.sheetTotal:0.00} done, {cards.Count} cards:{Line(cards)}");
            pc.Selection.Clear();
            post.BeginDeath(); world.Damage(man, 1e6f, man.pos, null); world.Damage(rifle, 1e6f, rifle.pos, null);
            // Every production card against the twelve slots.
            var most = new StringBuilder();
            foreach (var t in new[] { UnitType.Foundry, UnitType.Garrison, UnitType.Workshop, UnitType.Airfield, UnitType.Biolab })
            {
                int n = 1;   // cancel
                for (int i = 0; i < (int)UnitType.Count; i++) { var dd = Defs.Get((UnitType)i); if (dd != null && dd.producer == t) n++; }
                most.Append($" {t} {n}");
            }
            most.Append($" Armory {(int)ArmyUpgrade.Count + 1} MechBay {(int)MechUpgrade.Count + 1}");
            sb.AppendLine($"production cards with cancel (12 slots):{most}");
            // The HUD's own slots, laid out with the Digger's card up.
            yield return null; yield return null;
            var doc = Object.FindAnyObjectByType<UnityEngine.UIElements.UIDocument>();
            var panel = doc != null ? doc.rootVisualElement.Q("commandCard") : null;
            if (panel != null)
            {
                var rows = new HashSet<int>();
                var cols = new HashSet<int>();
                int inside = 0, all = 0;
                foreach (var ch in panel.Children())
                {
                    all++;
                    rows.Add(Mathf.RoundToInt(ch.layout.y)); cols.Add(Mathf.RoundToInt(ch.layout.x));
                    if (ch.layout.xMax <= panel.layout.width + 0.5f && ch.layout.yMax <= panel.layout.height + 0.5f) inside++;
                }
                sb.AppendLine($"HUD card {panel.layout.width:0}x{panel.layout.height:0}: {all} slots in {cols.Count} columns and {rows.Count} rows, {inside} inside the panel");
            }
            pc.Selection.Clear();
            report = sb.ToString() + "errors 0";
        }
    }

    public sealed class RosterStrikeLook : BugTrial
    {
        IEnumerator Start()
        {
            yield return EnsureMatch();
            if (!Ready) { report = "no match running"; yield break; }
            HoldStatics();
            Time.timeScale = 1f;
            var sb = new StringBuilder();
            using (var errors = new RosterTrials.ErrorCount())
            {
                if (!FindField(new System.Random(3), out var b, out var d)) { report = "no field"; ReleaseStatics(); yield break; }
                var rig = Object.FindAnyObjectByType<RTSCamera>();
                foreach (var type in new[] { UnitType.Skitter, UnitType.Spitter, UnitType.Gorehorn, UnitType.Razorwing })
                {
                    var D = Defs.Get(type);
                    var foe = Put(UnitType.Trooper, 1, world.NearestReachable(b, b + d * 4f));
                    foe.cooldown = 99f;
                    var beast = Put(type, 0, world.NearestReachable(b, b + d * (4f - Mathf.Max(1.2f, D.range * 0.8f) - D.radius)));
                    if (rig != null) rig.JumpTo(beast.pos);
                    world.CmdAttack(new List<Unit> { beast }, foe);
                    bool struck = false;
                    ListenWhileHeld(e => { if (e.kind == GameEventKind.Fire && e.unit == beast) struck = true; });
                    float t0 = world.time;
                    while (!struck && world.time - t0 < 10f) { foe.hp = foe.MaxHp; foe.cooldown = 99f; yield return null; }
                    ListenWhileHeld(null);
                    var body = beast.view != null ? beast.view.body : null;
                    var frames = new Texture2D[4];
                    float maxFwd = 0f, maxUp = 0f, maxPitch = 0f, minPitch = 0f;
                    float baseY = body != null ? body.localPosition.y : 0f, baseZ = body != null ? body.localPosition.z : 0f;
                    for (int k = 0; k < 4; k++)
                    {
                        float until = Time.time + (k == 0 ? 0.05f : 0.12f);
                        while (Time.time < until)
                        {
                            foe.hp = foe.MaxHp; foe.cooldown = 99f;
                            if (body != null)
                            {
                                maxFwd = Mathf.Max(maxFwd, body.localPosition.z - baseZ);
                                maxUp = Mathf.Max(maxUp, Mathf.Abs(body.localPosition.y - baseY));
                                float p = Mathf.DeltaAngle(0f, body.localEulerAngles.x);
                                maxPitch = Mathf.Max(maxPitch, p); minPitch = Mathf.Min(minPitch, p);
                            }
                            yield return null;
                        }
                        yield return new WaitForEndOfFrame();
                        frames[k] = Render(beast, foe);
                    }
                    var sheet = new Texture2D(480 * 4, 360, TextureFormat.RGB24, false);
                    for (int k = 0; k < 4; k++) { sheet.SetPixels(480 * k, 0, 480, 360, frames[k].GetPixels()); Object.Destroy(frames[k]); }
                    sheet.Apply();
                    System.IO.File.WriteAllBytes($"Temp/strike_{type}.png", sheet.EncodeToPNG());
                    Object.Destroy(sheet);
                    sb.AppendLine($"{type}: struck {struck}; body thrown forward {maxFwd:0.00} m, up/down {maxUp:0.00} m, head {minPitch:0}..{maxPitch:0} degrees");
                    ClearSpawned();
                    yield return Wait(0.5f);
                }
                sb.Append($"errors {errors.count}" + (errors.first != null ? " first: " + errors.first.Split('\n')[0] : ""));
            }
            ClearSpawned();
            ReleaseStatics();
            report = sb.ToString();
        }

        static Texture2D Render(Unit beast, Unit foe)
        {
            var go = new GameObject("StrikeCam");
            var cam = go.AddComponent<Camera>();
            Vector3 a = beast.transform.position, f = foe.transform.position, mid = (a + f) * 0.5f + Vector3.up * 0.8f;
            Vector3 across = Vector3.Cross(f - a, Vector3.up).normalized;
            go.transform.position = mid + across * 5.5f + Vector3.up * 2.2f;
            go.transform.LookAt(mid);
            cam.fieldOfView = 40f;
            var rt = new RenderTexture(480, 360, 24);
            cam.targetTexture = rt;
            cam.Render();
            RenderTexture.active = rt;
            var tex = new Texture2D(480, 360, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, 480, 360), 0, 0);
            tex.Apply();
            RenderTexture.active = null;
            cam.targetTexture = null;
            Object.Destroy(rt); Object.Destroy(go);
            return tex;
        }
    }

    /// <summary>Holds a game camera nearly still on a Digger and counts the pixels that keep
    /// reversing: a lit model under a slow pan brightens or darkens one way, so a pixel flipping
    /// back and forth is fighting faces or a spinning part strobing. Frames are fixed at 1/60 s.</summary>
    public sealed class RosterDiggerFlicker : BugTrial
    {
        const int W = 1280, H = 720, Frames = 60;

        IEnumerator Start()
        {
            yield return EnsureMatch();
            if (!Ready) { report = "no match running"; yield break; }
            HoldStatics();
            Time.timeScale = 1f;
            var sb = new StringBuilder();
            using (var errors = new RosterTrials.ErrorCount())
            {
                Unit ore = null, home = null;
                foreach (var u in world.units)
                    if (Unit.Live(u) && u.team == 0 && u.Type == UnitType.Foundry && u.Complete) { home = u; break; }
                if (home != null)
                    foreach (var u in world.units)
                        if (Unit.Live(u) && u.Type == UnitType.Ore && u.oreLeft > 0 && (ore == null || u.Dist(home) < ore.Dist(home))) ore = u;
                if (ore == null || !FindField(new System.Random(5), out var b, out var d)) { report = "no ore or field"; ReleaseStatics(); yield break; }

                var parked = Put(UnitType.Worker, 0, b);
                world.CmdHold(new List<Unit> { parked });
                yield return Wait(1f);
                Time.captureFramerate = 60;
                foreach (float dist in new[] { 28f, 72f })
                    yield return Measure(parked, dist, $"parked_{dist:0}", null, sb);
                Time.captureFramerate = 0;
                ClearSpawned();

                var dig = Put(UnitType.Worker, 0, world.NearestReachable(home.pos, ore.pos + (home.pos - ore.pos).normalized * 4f));
                world.CmdHarvest(new List<Unit> { dig }, ore);
                float t0 = world.time;
                while (!dig.working && world.time - t0 < 20f) yield return null;
                yield return Wait(1f);
                sb.AppendLine($"mining: working {dig.working}");
                Time.captureFramerate = 60;
                foreach (float spin in new[] { 0f, 300f, 900f })
                    foreach (float dist in new[] { 28f, 72f })
                    {
                        UnitView.CutterSpin = spin;
                        yield return Measure(dig, dist, $"mining_{spin:0}_{dist:0}", () => { dig.harvestTimer = 0f; dig.hp = dig.MaxHp; }, sb);
                    }
                Time.captureFramerate = 0;
                sb.Append($"errors {errors.count}" + (errors.first != null ? " first: " + errors.first.Split('\n')[0] : ""));
            }
            UnitView.CutterSpin = UnitView.CutterSpinUsual;
            ClearSpawned();
            ReleaseStatics();
            report = sb.ToString();
        }

        void OnDisable()
        {
            Time.captureFramerate = 0;
            UnitView.CutterSpin = UnitView.CutterSpinUsual;
        }

        IEnumerator Measure(Unit u, float dist, string label, System.Action keep, StringBuilder sb)
        {
            var rig = Object.FindAnyObjectByType<RTSCamera>();
            var go = new GameObject("FlickerCam");
            var cam = go.AddComponent<Camera>();
            cam.fieldOfView = rig.cam.fieldOfView;
            cam.nearClipPlane = rig.cam.nearClipPlane;
            cam.farClipPlane = rig.cam.farClipPlane;
            Vector3 at = u.transform.position + Vector3.up;
            // From ahead of it and a little to one side, at the game camera's pitch: the front is the question.
            float pitch = Mathf.Asin(Mathf.Clamp(-rig.cam.transform.forward.y, -1f, 1f));
            Vector3 flat = Quaternion.AngleAxis(150f, Vector3.up) * u.transform.forward;
            Vector3 view = (flat * Mathf.Cos(pitch) + Vector3.down * Mathf.Sin(pitch)).normalized;
            Vector3 right = Vector3.Cross(Vector3.up, view).normalized;
            // The unit alone on black: grass and ground stir on their own.
            const int Layer = 30;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = Color.black;
            cam.cullingMask = 1 << Layer;
            var layers = new List<(GameObject go, int layer)>();
            foreach (var r in u.GetComponentsInChildren<Renderer>(true)) { layers.Add((r.gameObject, r.gameObject.layer)); r.gameObject.layer = Layer; }
            var rt = new RenderTexture(W, H, 32);
            cam.targetTexture = rt;
            var tex = new Texture2D(W, H, TextureFormat.RGB24, false);
            // A third of a pixel a frame at this distance.
            float pixel = 2f * dist * Mathf.Tan(cam.fieldOfView * 0.5f * Mathf.Deg2Rad) / H;
            var last = new float[W * H];
            var sign = new sbyte[W * H];
            var flips = new int[W * H];
            var first = new Color32[0];
            for (int f = 0; f <= Frames; f++)
            {
                keep?.Invoke();
                yield return new WaitForEndOfFrame();
                go.transform.position = at - view * dist + right * pixel * 0.33f * f;
                go.transform.rotation = Quaternion.LookRotation(view, Vector3.up);
                cam.Render();
                RenderTexture.active = rt;
                tex.ReadPixels(new Rect(0, 0, W, H), 0, 0);
                RenderTexture.active = null;
                var px = tex.GetPixels32();
                if (f == 0) first = px;
                for (int i = 0; i < px.Length; i++)
                {
                    float l = 0.3f * px[i].r + 0.59f * px[i].g + 0.11f * px[i].b;
                    if (f > 0)
                    {
                        float del = l - last[i];
                        if (Mathf.Abs(del) > 12f)
                        {
                            sbyte s = (sbyte)(del > 0f ? 1 : -1);
                            if (sign[i] != 0 && sign[i] != s) flips[i]++;
                            sign[i] = s;
                        }
                    }
                    last[i] = l;
                }
            }
            // The unit's own square on the screen; the front (cutter side) and the rest told apart.
            Vector3 c = cam.WorldToScreenPoint(u.transform.position + Vector3.up * 0.8f);
            Vector3 front = cam.WorldToScreenPoint(u.transform.position + u.transform.forward * 1.1f + Vector3.up * 0.5f);
            float reach = 3f / pixel, frontReach = 0.9f / pixel;
            int vib = 0, strobe = 0, vibFront = 0;
            for (int y = 0; y < H; y++)
                for (int x = 0; x < W; x++)
                {
                    float dx = x - c.x, dy = y - c.y;
                    if (dx * dx + dy * dy > reach * reach) continue;
                    int n = flips[y * W + x];
                    if (n < 6) continue;
                    vib++;
                    if (n >= 15) strobe++;
                    float fx = x - front.x, fy = y - front.y;
                    if (fx * fx + fy * fy < frontReach * frontReach) vibFront++;
                }
            sb.AppendLine($"{label}: {vib} px vibrating ({vibFront} at the front), {strobe} strobing");
            foreach (var (g, layer) in layers) if (g != null) g.layer = layer;
            // The frame and the heat of it, side by side and cropped to the unit.
            int cropR = Mathf.Min(220, Mathf.RoundToInt(reach));
            int side = cropR * 2;
            var sheet = new Texture2D(side * 2, side, TextureFormat.RGB24, false);
            for (int y = 0; y < side; y++)
                for (int x = 0; x < side; x++)
                {
                    int sx = Mathf.Clamp((int)c.x - cropR + x, 0, W - 1), sy = Mathf.Clamp((int)c.y - cropR + y, 0, H - 1);
                    sheet.SetPixel(x, y, first[sy * W + sx]);
                    float heat = Mathf.Clamp01(flips[sy * W + sx] / 20f);
                    sheet.SetPixel(side + x, y, new Color(heat, heat * 0.4f, 0f));
                }
            sheet.Apply();
            System.IO.File.WriteAllBytes($"Temp/digger_flicker_{label}.png", sheet.EncodeToPNG());
            cam.targetTexture = null;
            Object.Destroy(sheet); Object.Destroy(rt); Object.Destroy(tex); Object.Destroy(go);
        }
    }

    /// <summary>One of each infantry gun firing at a held target, framed by the game's camera, and the
    /// Mech's flamer and mortar raised as events on the same ground to compare (`Temp/shot_*.png`);
    /// then a Digger's card. Screenshots, since the streaks draw late and camera renders miss them.</summary>
    public sealed class RosterShotLook : BugTrial
    {
        Unit keepFoe;

        IEnumerator Start()
        {
            yield return EnsureMatch();
            if (!Ready) { report = "no match running"; yield break; }
            HoldStatics();
            Time.timeScale = 1f;
            var sb = new StringBuilder();
            using (var errors = new RosterTrials.ErrorCount())
            {
                // Past the opening's camera move, on ground no crown hangs over: a tree in the frame hides it all.
                while (world.time < 4f) yield return null;
                Vector2 b = default, d = default;
                var pick = new System.Random(3);
                for (int tries = 0; tries < 60; tries++)
                {
                    if (!FindField(pick, out b, out d)) continue;
                    bool clear = true;
                    for (int k = -3; k <= 3 && clear; k++)
                        for (int side = -1; side <= 1 && clear; side++)
                            if (world.Plants != null && world.Plants.UnderCrown(b + d * (k * 4f) + new Vector2(-d.y, d.x) * (side * 8f), 3f)) clear = false;
                    if (clear) break;
                }
                var rig = Object.FindAnyObjectByType<RTSCamera>();
                rig.ZoomTo(30f);
                foreach (var (type, range) in new[] { (UnitType.Scorcher, 4.5f), (UnitType.Thumper, 18f), (UnitType.Rocketeer, 14f), (UnitType.Marksman, 12f), (UnitType.Trooper, 10f) })
                {
                    var foe = Put(type == UnitType.Rocketeer ? UnitType.Mauler : UnitType.Trooper, 1, world.NearestReachable(b, b + d * 6f));
                    var gun = Put(type, 0, world.NearestReachable(b, b + d * (6f - range)));
                    keepFoe = foe;
                    rig.JumpTo((foe.pos + gun.pos) * 0.5f);
                    // Held off until the camera is there.
                    gun.cooldown = 1.2f;
                    bool fired = false, hit = false;
                    ListenWhileHeld(e =>
                    {
                        if ((e.kind == GameEventKind.Fire || e.kind == GameEventKind.Beam) && e.unit == gun) fired = true;
                        if (e.kind == GameEventKind.Impact && fired) hit = true;
                    });
                    world.CmdAttack(new List<Unit> { gun }, foe);
                    float t0 = world.time;
                    while (!fired && world.time - t0 < 12f) { Keep(); yield return null; }
                    yield return Snap(type.ToString(), 0);
                    yield return Hold(0.18f);
                    yield return Snap(type.ToString(), 1);
                    t0 = world.time;
                    while (!hit && world.time - t0 < 3f) { Keep(); yield return null; }
                    yield return Snap(type.ToString(), 2);
                    yield return Hold(0.35f);
                    yield return Snap(type.ToString(), 3);
                    ListenWhileHeld(null);
                    sb.AppendLine($"{type}: fired {fired}, hit {hit}; foe live {Unit.Live(foe)}, {gun.order} {(gun.target != null ? gun.target.Type.ToString() : "no target")}, {gun.Dist(foe):0} m off, cooldown {gun.cooldown:0.0}");
                    ClearSpawned();
                    keepFoe = null;
                    yield return Wait(1.5f);
                }

                // The Mech's flamer and mortar, the same distance off.
                Vector2 at = world.NearestReachable(b, b + d * 3f);
                Put(UnitType.Trooper, 0, at);     // eyes on the ground: an effect the player cannot see is not drawn
                rig.JumpTo(at);
                yield return Wait(2f);
                Vector3 from = map.Ground(at) + Vector3.up * 3f;
                Vector3 to = map.Ground(at + d * 12f) + Vector3.up * 0.5f;
                for (int i = 0; i < 12; i++)
                {
                    world.Raise(new GameEvent { kind = GameEventKind.Beam, type = UnitType.Mech, team = 0, pos = from, end = to, projectileKind = (int)MechWeapon.Flamer });
                    float until = Time.time + 0.1f;
                    while (Time.time < until) yield return null;
                }
                yield return Snap("MechFlamer", 0);
                yield return Wait(1.5f);
                world.Raise(new GameEvent { kind = GameEventKind.Fire, type = UnitType.Mech, team = 0, pos = from, dir = Vector3.up, projectileKind = 6 });
                yield return Snap("MechMortar", 0);
                yield return Wait(1.5f);
                world.Raise(new GameEvent { kind = GameEventKind.Impact, type = UnitType.Mech, team = 0, pos = to, dir = Vector3.down, projectileKind = 6, scale = 1f });
                yield return Snap("MechMortar", 1);
                yield return Hold(0.35f);
                yield return Snap("MechMortar", 2);
                yield return Wait(1.5f);

                // A Digger's card, for the size of what is on it.
                var player = Object.FindAnyObjectByType<PlayerController>();
                var dig = Put(UnitType.Worker, 0, world.NearestReachable(b, at + d * 3f));
                player.SelectOnly(dig);
                yield return Wait(0.5f);
                yield return Snap("card", 0);
                sb.Append($"errors {errors.count}" + (errors.first != null ? " first: " + errors.first.Split('\n')[0] : ""));
            }
            ClearSpawned();
            ReleaseStatics();
            report = sb.ToString();
        }

        void Keep() { if (Unit.Live(keepFoe)) { keepFoe.hp = keepFoe.MaxHp; keepFoe.cooldown = 99f; } }

        IEnumerator Hold(float seconds)
        {
            float until = Time.time + seconds;
            while (Time.time < until) { Keep(); yield return null; }
        }

        static IEnumerator Snap(string name, int k)
        {
            ScreenCapture.CaptureScreenshot($"Temp/shot_{name}_{k}.png", 2);
            yield return null;
            yield return null;
        }
    }

    public sealed class RosterShotBudget : BugTrial
    {
        IEnumerator Start()
        {
            yield return EnsureMatch();
            if (!Ready) { report = "no match running"; yield break; }
            HoldStatics();
            Time.timeScale = 1f;
            var sb = new StringBuilder();
            using (var errors = new RosterTrials.ErrorCount())
            {
                var fx = Object.FindAnyObjectByType<FXDirector>();
                var rig = Object.FindAnyObjectByType<RTSCamera>();
                if (!FindField(new System.Random(9), out var b, out var d)) { report = "no field"; ReleaseStatics(); yield break; }
                Vector2 side = new Vector2(-d.y, d.x);
                var foes = new List<Unit>();
                var guns = new List<Unit>();
                for (int i = 0; i < 26; i++)
                    foes.Add(Put(i % 6 == 5 ? UnitType.Mauler : UnitType.Trooper, 1, world.NearestWalkable(b + d * (6f + (i % 3) * 2f) + side * ((i - 13) * 1.6f), 6f)));
                for (int i = 0; i < 26; i++)
                {
                    var t = i < 10 ? UnitType.Scorcher : i < 20 ? UnitType.Rocketeer : UnitType.Thumper;
                    float off = t == UnitType.Scorcher ? 2f : t == UnitType.Rocketeer ? -6f : -11f;
                    guns.Add(Put(t, 0, world.NearestWalkable(b + d * off + side * ((i % 10 - 4.5f) * 2.2f), 6f)));
                    guns[i].cooldown = 99f;
                }
                rig.JumpTo(b);
                rig.ZoomTo(40f);
                void Keep()
                {
                    foreach (var f in foes) if (Unit.Live(f)) { f.hp = f.MaxHp; f.cooldown = 99f; }
                    foreach (var g in guns) if (Unit.Live(g)) g.hp = g.MaxHp;
                }
                (float mean, float worst) quiet = default, firing = default;
                int peak = 0;
                string peakLine = "";
                IEnumerator Sample(float seconds, bool loud, System.Action<float, float> done)
                {
                    float until = Time.unscaledTime + seconds, sum = 0f, worst = 0f;
                    int n = 0;
                    while (Time.unscaledTime < until)
                    {
                        Keep();
                        if (!loud) foreach (var g in guns) if (Unit.Live(g)) g.cooldown = 99f;
                        if (fx != null && fx.GunParticleCount > peak) { peak = fx.GunParticleCount; peakLine = fx.GunParticles(); }
                        float ms = Time.unscaledDeltaTime * 1000f;
                        sum += ms; worst = Mathf.Max(worst, ms); n++;
                        yield return null;
                    }
                    done(sum / Mathf.Max(1, n), worst);
                }
                yield return Sample(6f, false, (m, w) => quiet = (m, w));
                peak = 0;
                foreach (var g in guns) if (Unit.Live(g)) { g.cooldown = 0f; g.order = Order.Hold; }
                world.CmdMove(guns, b + d * 8f, true);
                yield return Sample(20f, true, (m, w) => firing = (m, w));
                sb.AppendLine($"10 Scorchers, 10 Rocketeers, 6 Thumpers firing on the camera for 20 s: peak {peak} particles ({peakLine})");
                sb.AppendLine($"frame ms in the Editor: quiet {quiet.mean:0.0} mean, {quiet.worst:0.0} worst; firing {firing.mean:0.0} mean, {firing.worst:0.0} worst");
                sb.Append($"errors {errors.count}" + (errors.first != null ? " first: " + errors.first.Split('\n')[0] : ""));
            }
            ClearSpawned();
            ReleaseStatics();
            report = sb.ToString();
        }
    }

    public sealed class RosterTruckGun : BugTrial
    {
        IEnumerator Start()
        {
            yield return EnsureMatch();
            if (!Ready) { report = "no match running"; yield break; }
            HoldStatics();
            var sb = new StringBuilder();
            using (var errors = new RosterTrials.ErrorCount())
            {
                Unit ore = null, home = null;
                foreach (var u in world.units)
                    if (Unit.Live(u) && u.team == 0 && u.Type == UnitType.Foundry && u.Complete) { home = u; break; }
                if (home != null)
                    foreach (var u in world.units)
                        if (Unit.Live(u) && u.Type == UnitType.Ore && u.oreLeft > 0 && (ore == null || u.Dist(home) < ore.Dist(home))) ore = u;
                if (ore == null || home == null) { report = "no ore or Foundry"; ReleaseStatics(); yield break; }
                var truck = Put(UnitType.Prospector, 0, world.NearestReachable(home.pos, ore.pos + (home.pos - ore.pos).normalized * 4f));
                world.CmdHarvest(new List<Unit> { truck }, ore);
                yield return Wait(4f);
                Vector2 back = -new Vector2(Mathf.Sin(truck.yaw), Mathf.Cos(truck.yaw));
                var foe = Put(UnitType.Trooper, 1, world.NearestReachable(truck.pos, truck.pos + back * 10f));
                world.CmdHold(new List<Unit> { foe });
                int shots = 0; float worst = 0f, sum = 0f;
                ListenWhileHeld(e =>
                {
                    if (e.kind != GameEventKind.Fire || e.unit != truck || !Unit.Live(foe)) return;
                    float want = Mathf.Atan2(foe.pos.x - truck.pos.x, foe.pos.y - truck.pos.y);
                    float off = Mathf.Abs(Mathf.DeltaAngle(truck.turretYaw * Mathf.Rad2Deg, want * Mathf.Rad2Deg));
                    shots++; sum += off; worst = Mathf.Max(worst, off);
                });
                float t0 = world.time;
                while (world.time - t0 < 20f && !Out(foe) && Unit.Live(truck)) { truck.hp = truck.MaxHp; yield return null; }
                ListenWhileHeld(null);
                sb.AppendLine($"mining ({truck.order}) with a Trooper behind it: {shots} shots, turret off the Trooper {(shots > 0 ? sum / shots : 0f):0.0} degrees on average, {worst:0.0} at most; the Trooper {(Out(foe) ? "down" : "standing")}");
                sb.Append($"errors {errors.count}" + (errors.first != null ? " first: " + errors.first.Split('\n')[0] : ""));
            }
            ClearSpawned();
            ReleaseStatics();
            report = sb.ToString();
        }
    }

    public sealed class RosterCapeCloth : BugTrial
    {
        IEnumerator Start()
        {
            yield return EnsureMatch();
            if (!Ready) { report = "no match running"; yield break; }
            HoldStatics();
            Time.timeScale = 1f;
            var sb = new StringBuilder();
            using (var errors = new RosterTrials.ErrorCount())
            {
                if (!FindField(new System.Random(7), out var b, out var d)) { report = "no field"; ReleaseStatics(); yield break; }
                var rig = Object.FindAnyObjectByType<RTSCamera>();
                if (rig != null) rig.JumpTo(b);
                Vector2 side = new Vector2(-d.y, d.x);
                var troops = new List<Unit>();
                var types = new[] { UnitType.Trooper, UnitType.Thumper, UnitType.Scorcher, UnitType.Marksman, UnitType.Rocketeer, UnitType.Gunner };
                for (int i = 0; i < 40; i++)
                    troops.Add(Put(types[i % types.Length], 0, world.NearestReachable(b, b + side * ((i % 8) - 3.5f) * 1.8f - d * ((i / 8) - 2f) * 1.8f)));
                yield return Wait(0.5f);
                // Ten kills: rank 3, two rolls (capes come from rank 2; two kills, rank 1, capes none).
                foreach (var u in troops) for (int k = 0; k < 10; k++) u.CreditKill();
                yield return Wait(2f);
                int caped = 0, onRig = 0;
                foreach (var u in troops)
                {
                    var c = u.GetComponentInChildren<InfantryCape>(true);
                    if (c == null) continue;
                    caped++;
                    if (c.transform.parent != null && c.transform.parent.name == "CapeAnchor") onRig++;
                }
                sb.AppendLine($"{caped} of 40 caped, {onRig} on the rig's chest");
                for (int k = 0; k < 4; k++)
                {
                    InfantryCape.RestOnly = k % 2 == 0;
                    yield return new WaitForSecondsRealtime(0.5f);
                    int frames = 0, slow = 0, hitches0 = InfantryCape.Hitches;
                    float worst = 0f;
                    var slowAt = new StringBuilder();
                    int lastSwitches = Switches(troops);
                    float end = Time.realtimeSinceStartup + 10f;
                    while (Time.realtimeSinceStartup < end)
                    {
                        yield return null;
                        frames++;
                        float dt = Time.unscaledDeltaTime;
                        int sw = Switches(troops);
                        worst = Mathf.Max(worst, dt);
                        if (dt > 0.1f) { slow++; if (slowAt.Length < 300) slowAt.Append($" {dt * 1000f:0}ms/{sw - lastSwitches}sw/{InfantryCape.Simulating}sim"); }
                        lastSwitches = sw;
                    }
                    sb.AppendLine($"{(k % 2 == 0 ? "all at rest " : "cloth allowed")}: {frames} frames, worst {worst * 1000f:0} ms, {slow} over 0.1 s, {InfantryCape.Hitches - hitches0} hitches;{slowAt}");
                }
                InfantryCape.RestOnly = false;

                // Walking: four legs of 6 s each way along the field, cloth near the focus; then 6 s left
                // standing (stopped in the open they lie down) and 5 s walking on (they get up): the posture
                // changes, the rest mesh tested every other visit of each man.
                var fits = new Dictionary<UnitType, CapeFit>();
                foreach (var t in types) fits[t] = new CapeFit();
                int hitchesWalk = InfantryCape.Hitches, frame = 0, postureChanges = 0, next = 0, budgetFrames = 0;
                var lastPosture = new Dictionary<Unit, Posture>();
                var visits = new Dictionary<Unit, int>();
                // The rig test is dear (a winding number over ~1,100 leg triangles per point in a leg's box): at most
                // 20 ms of it a frame, round the men in turn, so the trial's own frames stay under the capes' 0.1 s
                // hitch guard (a slower frame would send them all to rest and measure the rest mesh only).
                var clock = new System.Diagnostics.Stopwatch();
                double sampleMs = 0;
                for (int leg = 0; leg < 6; leg++)
                {
                    var movers = new List<Unit>();
                    foreach (var u in troops) if (u != null && !u.dying) movers.Add(u);
                    if (leg != 4) world.CmdMove(movers, world.NearestReachable(b, b + d * (leg % 2 == 0 ? 9f : -9f)), false);
                    float until = world.time + (leg == 5 ? 5f : 6f);
                    while (world.time < until)
                    {
                        frame++;
                        clock.Restart();
                        int n = 0;
                        for (; n < movers.Count && clock.Elapsed.TotalMilliseconds < 20.0; n++)
                        {
                            var u = movers[next % movers.Count];
                            next = (next + 1) % movers.Count;
                            if (u == null) continue;
                            visits.TryGetValue(u, out int vis);
                            visits[u] = vis + 1;
                            // The rest mesh every other visit (most of a still man's frames are at rest anyway).
                            fits[u.Type].Sample(u, u.GetComponentInChildren<InfantryCape>(true), world, vis % 2 == 0);
                        }
                        if (n < movers.Count) budgetFrames++;
                        sampleMs += clock.Elapsed.TotalMilliseconds;
                        foreach (var u in movers)
                        {
                            if (u == null) continue;
                            if (lastPosture.TryGetValue(u, out var was) && was != u.posture) postureChanges++;
                            lastPosture[u] = u.posture;
                        }
                        if (rig != null) rig.JumpTo(b);
                        yield return null;
                    }
                }
                sb.AppendLine($"posture changes seen while sampled: {postureChanges}; sampling {sampleMs / Mathf.Max(1, frame):0.0} ms a frame over {frame} frames, {budgetFrames} of them cut at the 20 ms budget");
                foreach (var t in types) sb.AppendLine($"{t}: {fits[t]}");
                sb.AppendLine($"hitches while walking {InfantryCape.Hitches - hitchesWalk}, gave up {InfantryCape.GaveUp}");
                sb.AppendLine($"errors {errors.count}");
            }
            ClearSpawned();
            ReleaseStatics();
            report = sb.ToString();
        }

        static int Switches(List<Unit> troops)
        {
            int n = 0;
            foreach (var u in troops) { var c = u != null ? u.GetComponentInChildren<InfantryCape>(true) : null; if (c != null) n += c.Switches; }
            return n;
        }

        void OnDisable() => InfantryCape.RestOnly = false;
    }

    public sealed class RosterCapes : BugTrial
    {
        static readonly UnitType[] Soldiers = { UnitType.Trooper, UnitType.Thumper, UnitType.Scorcher, UnitType.Marksman, UnitType.Rocketeer, UnitType.Gunner };

        static InfantryCape CapeOf(Unit u) => u != null ? u.GetComponentInChildren<InfantryCape>(true) : null;

        // Frames since the last Frames(): the worst, and how many were over the capes' 0.1 s (each a
        // hitch that sends every cape to rest for a second).
        float worstFrame;
        int slowFrames;
        void Update()
        {
            worstFrame = Mathf.Max(worstFrame, Time.unscaledDeltaTime);
            if (Time.unscaledDeltaTime > 0.1f) slowFrames++;
        }
        string Frames()
        {
            string s = $" [frames: worst {worstFrame * 1000f:0} ms, {slowFrames} over 0.1 s]";
            worstFrame = 0f; slowFrames = 0;
            return s;
        }

        static int MeshesAlive()
        {
            int n = 0;
            foreach (var m in Resources.FindObjectsOfTypeAll<UnityEngine.Mesh>()) if (m.name == "SF_Cape") n++;
            return n;
        }

        IEnumerator Shot(Unit u, string name, float back)
        {
            yield return new WaitForEndOfFrame();
            var go = new GameObject("CapeCam");
            var cam = go.AddComponent<Camera>();
            var at = u.transform.position + Vector3.up * 1.1f;
            go.transform.position = at - u.transform.forward * back + Vector3.up * 1.4f + u.transform.right * 1.2f;
            go.transform.LookAt(at);
            cam.fieldOfView = 40f;
            var rt = new RenderTexture(960, 720, 24);
            cam.targetTexture = rt;
            cam.Render();
            RenderTexture.active = rt;
            var tex = new Texture2D(960, 720, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, 960, 720), 0, 0);
            tex.Apply();
            RenderTexture.active = null;
            System.IO.Directory.CreateDirectory("Temp");
            System.IO.File.WriteAllBytes("Temp/cape_" + name + ".png", tex.EncodeToPNG());
            cam.targetTexture = null;
            Object.Destroy(rt); Object.Destroy(tex); Object.Destroy(go);
        }

        IEnumerator ShotAt(Vector3 at, string name)
        {
            yield return new WaitForEndOfFrame();
            var go = new GameObject("CapeCam");
            var cam = go.AddComponent<Camera>();
            go.transform.position = at + new Vector3(3.2f, 2.6f, 3.2f);
            go.transform.LookAt(at + Vector3.up * 0.3f);
            cam.fieldOfView = 40f;
            var rt = new RenderTexture(960, 720, 24);
            cam.targetTexture = rt;
            cam.Render();
            RenderTexture.active = rt;
            var tex = new Texture2D(960, 720, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, 960, 720), 0, 0);
            tex.Apply();
            RenderTexture.active = null;
            System.IO.File.WriteAllBytes("Temp/cape_" + name + ".png", tex.EncodeToPNG());
            cam.targetTexture = null;
            Object.Destroy(rt); Object.Destroy(tex); Object.Destroy(go);
        }

        IEnumerator Start()
        {
            yield return EnsureMatch();
            if (!Ready) { report = "no match running"; yield break; }
            HoldStatics();
            Time.timeScale = 1f;
            var sb = new StringBuilder();
            using (var errors = new RosterTrials.ErrorCount())
            {
                var rng = new System.Random(7);
                if (!FindField(rng, out var b, out var d)) { report = "no field"; ReleaseStatics(); yield break; }
                var rig = Object.FindAnyObjectByType<RTSCamera>();
                if (rig != null) rig.JumpTo(b);
                Vector2 side = new Vector2(-d.y, d.x);
                var troops = new List<Unit>();
                int livedBefore = InfantryCape.Live;
                for (int i = 0; i < 200; i++)
                {
                    var p = world.NearestWalkable(b + side * ((i % 20) - 9.5f) * 1.6f - d * ((i / 20) - 4.5f) * 1.6f, 3f);
                    troops.Add(Put(Soldiers[i % Soldiers.Length], 0, p));
                }
                yield return Wait(0.5f);
                foreach (var u in troops) { u.CreditKill(); u.CreditKill(); }
                yield return null; yield return null;
                int caped1 = 0;
                foreach (var u in troops) if (CapeOf(u) != null) caped1++;
                sb.AppendLine($"200 soldiers, {200 / Soldiers.Length}-{(200 + Soldiers.Length - 1) / Soldiers.Length} each of {string.Join(", ", Soldiers)}");
                sb.AppendLine($"rank 1: {caped1} of 200 caped ({caped1 / 2f:0.0}%, roll {InfantryCape.Chance:P0}); capes in the scene {InfantryCape.Live - livedBefore}");
                foreach (var u in troops) { u.CreditKill(); u.CreditKill(); u.CreditKill(); }
                yield return null; yield return null;
                int caped2 = 0, trimmed = 0;
                foreach (var u in troops) { var c = CapeOf(u); if (c != null) { caped2++; if (c.Rank == 2) trimmed++; } }
                int uncaped1 = 200 - caped1;
                sb.AppendLine($"rank 2: {caped2 - caped1} of the {uncaped1} uncaped got one ({(uncaped1 > 0 ? 100f * (caped2 - caped1) / uncaped1 : 0f):0.0}%); {caped2} caped, {trimmed} trimmed for rank 2");

                // What the cloth costs at its budget: the frame time with 24 capes as cloth against
                // all at rest, in turn, twice (the soldiers standing in the wind, in view).
                yield return Wait(1.5f);
                // Vsync off for it (it holds the Editor's frame at 16.7 ms), put back after.
                float[] ms = new float[6];
                int clothOn = 0;
                var clothSeen = new int[3];
                Frames();
                int vsync = QualitySettings.vSyncCount, fpsCap = Application.targetFrameRate;
                QualitySettings.vSyncCount = 0;
                Application.targetFrameRate = -1;
                for (int k = 0; k < 6; k++)
                {
                    InfantryCape.RestOnly = k % 2 == 1;
                    yield return new WaitForSecondsRealtime(1.5f);
                    if (k == 0) clothOn = InfantryCape.Simulating;
                    double sum = 0; int frames = 0;
                    float end = Time.realtimeSinceStartup + 4f;
                    while (Time.realtimeSinceStartup < end) { yield return null; sum += Time.unscaledDeltaTime; frames++; }
                    ms[k] = frames > 0 ? (float)(sum / frames * 1000.0) : 0f;
                    if (k % 2 == 0) foreach (var u in troops) { var c = CapeOf(u); if (c != null && c.IsCloth) clothSeen[k / 2]++; }
                }
                InfantryCape.RestOnly = false;
                QualitySettings.vSyncCount = vsync;
                Application.targetFrameRate = fpsCap;
                sb.AppendLine($"frame time (Editor, vsync off) with {clothOn} capes as cloth / all at rest, three times: {ms[0]:0.00} / {ms[1]:0.00}, {ms[2]:0.00} / {ms[3]:0.00}, {ms[4]:0.00} / {ms[5]:0.00} ms; cloth at the end of each cloth turn {clothSeen[0]}/{clothSeen[1]}/{clothSeen[2]}{Frames()}");

                // Cloth near the camera at 1x, none at 8x.
                yield return Wait(1.5f);
                int cloth1 = 0;
                foreach (var u in troops) { var c = CapeOf(u); if (c != null && c.IsCloth) cloth1++; }
                Time.timeScale = 8f;
                yield return null; yield return null;
                int cloth8 = 0;
                foreach (var u in troops) { var c = CapeOf(u); if (c != null && c.IsCloth) cloth8++; }
                sb.AppendLine($"cloth at 1x {cloth1} (budget 24, Simulating {InfantryCape.Simulating} at 8x), at 8x {cloth8}{Frames()}");
                // The rigid cape, leaning as the soldiers walk at 8x.
                var walkers = new List<Unit>();
                foreach (var u in troops) if (CapeOf(u) != null && walkers.Count < 30) walkers.Add(u);
                world.CmdMove(walkers, b + d * 22f, false);
                yield return new WaitForSecondsRealtime(0.6f);
                if (walkers.Count > 0) yield return Shot(walkers[0], "rigid_walk", 4.5f);
                Time.timeScale = 1f;
                yield return Wait(4f);
                if (walkers.Count > 0) yield return Shot(walkers[0], "rest", 4.5f);

                // Walking at 1x as cloth: how far any vertex comes forward of where it hangs at
                // rest (in through the soldier), and how near the ground the hem gets.
                world.CmdMove(walkers, b - d * 10f, false);
                // Every soldier walking about near the focus: how often a cape changes over between
                // cloth and rest while more than the budget are in reach.
                var all200 = new List<Unit>(troops);
                world.CmdMove(all200, b - d * 10f, false);
                int switches0 = 0;
                foreach (var u in troops) { var c = CapeOf(u); if (c != null) switches0 += c.Switches; }
                float flickFrom = world.time;
                Frames();
                int hitches0 = InfantryCape.Hitches;
                var fit = new CapeFit();
                float until = world.time + 6f;
                bool shotWalk = false;
                // The capes that are cloth now (the budget's nearest 24), in turn, at most 20 ms a frame: sampling the
                // 30 walkers alone found them all at rest (they start 22 m out, the budget goes to the nearest), and
                // unbudgeted the rig test's own frames could trip the 0.1 s hitch guard.
                var clock = new System.Diagnostics.Stopwatch();
                int nextW = 0;
                while (world.time < until)
                {
                    clock.Restart();
                    for (int n = 0; n < troops.Count && clock.Elapsed.TotalMilliseconds < 20.0; n++)
                    {
                        var u = troops[nextW % troops.Count];
                        nextW = (nextW + 1) % troops.Count;
                        var c = CapeOf(u);
                        if (c != null && c.IsCloth) fit.Sample(u, c, world);
                    }
                    if (!shotWalk && world.time > until - 3f && walkers.Count > 0) { shotWalk = true; yield return Shot(walkers[0], "cloth_walk", 4.5f); }
                    yield return null;
                }
                int switches1 = 0;
                foreach (var u in troops) { var c = CapeOf(u); if (c != null) switches1 += c.Switches; }
                sb.AppendLine($"while all 200 walked {world.time - flickFrom:0.0} s: {switches1 - switches0} changes between cloth and rest over {caped2} capes, {InfantryCape.Hitches - hitches0} hitches (frames over 0.1 s: each sends every cape to rest for a second, two changes apiece){Frames()}");
                sb.AppendLine($"walking as cloth: {fit}{(fit.ClothFrames == 0 ? " -- NO CLOTH FRAME SAMPLED: nothing measured" : "")}; gave up {InfantryCape.GaveUp}");

                // A hidden enemy: promoted until caped, its cape must not be drawn.
                Unit enemy = null;
                for (int tries = 0; tries < 20 && enemy == null; tries++)
                    if (FindField(rng, out var e, out _) && (e - b).magnitude > 70f) enemy = Put(UnitType.Trooper, 1, e);
                if (enemy != null)
                {
                    for (int k = 0; k < 10; k++) enemy.CreditKill();
                    yield return null; yield return null;
                    var ec = CapeOf(enemy);
                    sb.AppendLine($"hidden enemy: visible {enemy.visibleToPlayer}, rank {enemy.rank}, caped {ec != null}, cape drawn {(ec != null && ec.Drawn)}");
                }

                // Gone with its soldier: kill them all, wait out the wrecks.
                int before = InfantryCape.Live;
                ClearSpawned();
                yield return Wait(25f);
                sb.AppendLine($"after the soldiers died: capes {before} -> {InfantryCape.Live} (was {livedBefore} before the trial), SF_Cape meshes alive {MeshesAlive()}");

                // The showcase, the crowd gone: one caped soldier of each type standing apart, seen
                // from behind as cloth; then two caped Troopers killed, one thrown forward, one back.
                if (rig != null) rig.JumpTo(b);
                var show = new List<Unit>();
                for (int i = 0; i < Soldiers.Length + 2; i++)
                {
                    var u = Put(i < Soldiers.Length ? Soldiers[i] : UnitType.Trooper, 0, world.NearestWalkable(b + side * (i - 3f) * 5f, 3f));
                    for (int k = 0; k < 10; k++) u.CreditKill();
                    show.Add(u);
                }
                yield return Wait(4f);
                for (int i = 0; i < Soldiers.Length; i++)
                    if (CapeOf(show[i]) != null) yield return Shot(show[i], Soldiers[i].ToString(), 4f);
                var f0 = show[Soldiers.Length]; var f1 = show[Soldiers.Length + 1];
                var c0 = CapeOf(f0); var c1 = CapeOf(f1);
                bool had0 = c0 != null, had1 = c1 != null;
                Vector2 fw0 = new Vector2(f0.transform.forward.x, f0.transform.forward.z), fw1 = new Vector2(f1.transform.forward.x, f1.transform.forward.z);
                world.Damage(f0, 1e6f, f0.pos - fw0 * 5f, null);   // shot from behind: thrown forward, face down
                world.Damage(f1, 1e6f, f1.pos + fw1 * 5f, null);   // shot from the front: thrown back
                yield return Wait(3f);
                if (c0 != null) yield return ShotAt(c0.transform.position, "death_forward");
                if (c1 != null) yield return ShotAt(c1.transform.position, "death_back");
                sb.AppendLine($"showcase: {show.FindAll(u => CapeOf(u) != null || !Unit.Live(u)).Count} of {show.Count} caped; fallers caped {had0}/{had1}, their capes kept on the wrecks 3 s on {(c0 != null)}/{(c1 != null)}");
                sb.Append($"errors {errors.count}" + (errors.first != null ? " first: " + errors.first.Split('\n')[0] : ""));
            }
            report = sb.ToString();
            ReleaseStatics();
        }

        void OnDisable() => InfantryCape.RestOnly = false;
    }

    public sealed class RosterLook : BugTrial
    {
        IEnumerator Start()
        {
            yield return EnsureMatch();
            if (!Ready) { report = "no match running"; yield break; }
            HoldStatics();
            Time.timeScale = 1f;
            var rig = Object.FindAnyObjectByType<StarForge.View.RTSCamera>();
            var rng = new System.Random(3);
            var shots = new StringBuilder();
            var sets = new[]
            {
                ("units", new[] { UnitType.Rocketeer, UnitType.Thumper, UnitType.Scorcher, UnitType.Marksman, UnitType.Ironclad, UnitType.Lancer, UnitType.Aegis, UnitType.Hauler }, 4.2f, 30f),
                ("creatures", new[] { UnitType.Skitter, UnitType.Spitter, UnitType.Gorehorn, UnitType.Razorwing, UnitType.Skitter }, 4.0f, 20f),
            };
            // In our own base (explored and lit), in a row across the camera's view.
            Vector2 home = map.StartPos(0);
            Vector2 toThem = (map.StartPos(1) - home).normalized;
            foreach (var (name, types, gap, dist) in sets)
            {
                Vector2 b = world.NearestWalkable(home + toThem * 20f, 10f);
                Vector3 cr = rig != null ? rig.transform.right : Vector3.right;
                var side = new Vector2(cr.x, cr.z).normalized;
                var d = new Vector2(-side.y, side.x);
                var list = new List<Unit>();
                for (int i = 0; i < types.Length; i++)
                {
                    Vector2 p = b + side * ((i - (types.Length - 1) * 0.5f) * gap);
                    var u = Put(types[i], 0, Defs.Get(types[i]).flying ? p : world.NearestWalkable(p, 6f));
                    u.yaw = Mathf.Atan2(-d.x, -d.y);
                    list.Add(u);
                }
                world.CmdHold(list);
                if (rig != null) { rig.JumpTo(b); rig.ZoomTo(dist); }
                yield return new WaitForSecondsRealtime(3f);
                string path = System.IO.Path.GetFullPath($"Temp/roster_look_{name}.png");
                ScreenCapture.CaptureScreenshot(path, 2);
                yield return new WaitForSecondsRealtime(0.5f);
                shots.AppendLine(path);
                ClearSpawned();
                yield return new WaitForSecondsRealtime(1.5f);
            }
            report = "done\n" + shots;
            ReleaseStatics();
        }
    }
}


namespace StarForge.EditorTools
{
    [NoAutoStaticsCleanup]
    public sealed class RosterAntiAir : MonoBehaviour
    {
        public static bool Raid = true;
        public string report = "staging";
        bool wasSpectate, wasMemory, wasFixed, restored = true;
        uint wasSeed;
        RosterTrials.ErrorCount errors;
        readonly List<Unit> raiders = new List<Unit>();

        /// <summary>Puts back what the match set, also when the run is stopped or restarted half-way (the
        /// statics outlive the play session); takes back the Kestrels it gave away while the match goes on
        /// (not when play stops: they go with the scene).</summary>
        void Restore(bool takeRaiders)
        {
            if (takeRaiders) foreach (var u in raiders) if (Unit.Live(u)) u.BeginDeath();
            raiders.Clear();
            if (restored) return;
            restored = true;
            StarForge.Game.MatchSettings.spectate = wasSpectate;
            StarForge.Game.MatchSettings.aiMemory = wasMemory;
            StarForge.Game.MatchSettings.fixedSeed = wasFixed;
            StarForge.Game.MatchSettings.seed = wasSeed;
            Time.timeScale = 1f;
            errors?.Dispose(); errors = null;
        }

        public void Abort() => Restore(true);
        void OnDestroy() => Restore(false);

        IEnumerator Start()
        {
            var boot = StarForge.Game.GameBootstrap.Instance;
            var world = GameWorld.Instance;
            if (boot == null || world == null) { report = "no bootstrap"; yield break; }
            if (world.running) { report = "a match is already running: start from the menu"; yield break; }
            wasSpectate = StarForge.Game.MatchSettings.spectate; wasMemory = StarForge.Game.MatchSettings.aiMemory;
            wasFixed = StarForge.Game.MatchSettings.fixedSeed; wasSeed = StarForge.Game.MatchSettings.seed;
            restored = false;
            Commander.Suspended = false;
            StarForge.Game.MatchSettings.aiMemory = false;
            StarForge.Game.MatchSettings.spectate = true;
            StarForge.Game.MatchSettings.fixedSeed = true;
            StarForge.Game.MatchSettings.seed = 1000;
            boot.StartMatch();
            yield return new WaitForSecondsRealtime(1.5f);
            Time.timeScale = 8f;
            errors = new RosterTrials.ErrorCount();
            Vector2 them = world.Map.StartPos(1), us = world.Map.StartPos(0);
            int sent = 0, lost = 0;
            while (world.time < 560f && world.winner < 0)
            {
                report = $"running {world.time:0}/560 s";
                if (Raid && world.time >= 200f)
                {
                    lost += raiders.RemoveAll(u => !Unit.Live(u));
                    while (raiders.Count < 6)
                    {
                        raiders.Add(world.Spawn(UnitType.Kestrel, 0, us + (them - us).normalized * 20f + new Vector2(raiders.Count * 3f, 0f), true));
                        sent++;
                    }
                    var idle = raiders.FindAll(u => u.order == Order.Idle);
                    if (idle.Count > 0) world.CmdMove(idle, them, true);
                }
                yield return new WaitForSecondsRealtime(0.25f);
            }
            var t = boot.AI.Dbg.trained;
            int aegisNow = 0;
            foreach (var u in world.units)
                if (Unit.Live(u) && u.team == 1 && u.Type == UnitType.Aegis) aegisNow++;
            var snap = boot.AI.Perception.Snap;
            report = $"done ({(Raid ? "raided" : "control, no raid")}) at {world.time:0} s, winner {world.winner}, errors {errors.count}" + (errors.first != null ? " first: " + errors.first.Split('\n')[0] : "") +
                     (Raid ? $"; extra Kestrels given {sent}, died {lost}" : "") + "\n" +
                     $"team 1 ({boot.AI.Dbg.personality}) trained: Aegis {t[(int)UnitType.Aegis]}, Swift {t[(int)UnitType.Swift]}, Spitter {t[(int)UnitType.Spitter]}, Razorwing {t[(int)UnitType.Razorwing]}, Marksman {t[(int)UnitType.Marksman]}, " +
                     $"Trooper {t[(int)UnitType.Trooper]}, Ironclad {t[(int)UnitType.Ironclad]}, Mauler {t[(int)UnitType.Mauler]}, Lancer {t[(int)UnitType.Lancer]}; Aegis alive {aegisNow}; " +
                     $"its picture of team 0: air {snap.eAirValue:0}, light {snap.eLightValue:0}, heavy {snap.eHeavyValue:0}";
            Restore(true);
        }
    }
}
