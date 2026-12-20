// ReadabilityTrials.cs — can a unit be seen, and told by side and by type, at RTS zoom (audit 7).
//   Tools/editor.sh call StarForge.EditorTools.ReadabilityTrials.Run    (then wait ...ReadabilityTrials.Report)
// One of every type a side fields (structures too), both sides, rendered one at a time from the
// game camera into a 1820x1139 target at render scale 0.76 (High's settled scale on the Neo; the
// Editor's small Game view would understate every size), at the default zoom (72) and the farthest
// (150), over meadow, stony dirt, a wood's shade and burnt grass, by day and by night. Per case:
//   px     the unit's visible pixels (grass in front of it counts against it), h x w their box;
//   dE     CIE76 distance between the unit's mean colour and the ground's round it (its own shadow in);
//   dL     the same in lightness alone;
//   side   share of its visible pixels that read as its side's colour: hue within 30 degrees of the
//          side's (SFMaterialLibrary.TeamLinear, so a third or fourth side is measured as it is added),
//          chroma 18+, L* 12+.
// Then how alike pairs of easily confused types look from the camera: masks of the six infantry types
// and the tanks at four facings, centred on their centroids, 1 - IoU (0 = the same outline).
// Each case is three renders in the same LateUpdate (after every view has placed itself): A as seen,
// B the unit unlit magenta with no shadow and C without it, both without post: B against C is the
// visible mask, read in A. The unit is moved onto the spot for the render and put back the same
// frame (the world is frozen at timeScale 0, the match spectated so fog plays no part), so the
// simulation never sees it. Full table: Temp/readability/<mode>.tsv. Leaves the match running; it
// puts back spectate, the night, the camera and the speed, and removes what it spawned.
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using StarForge.Game;
using StarForge.Sim;
using StarForge.View;
using StarForge.World;
using Unity.Scripting.LifecycleManagement;

namespace StarForge.EditorTools
{
    [NoAutoStaticsCleanup]
    public static class ReadabilityTrials
    {
        public static string Run() => Stage("plain");
        /// <summary>The same table with the tactical view held (FXDirector.TacticalForce 1).</summary>
        public static string RunTactical() => Stage("tactical");
        /// <summary>The far zoom with its class markers (one case a frame: the marker is drawn by the trial).</summary>
        public static string RunMarkers() => Stage("markers");
        /// <summary>Played as team 0, fog on: unseen enemies draw nothing with the aids up, a remembered
        /// structure only as remembered; the hold key's path through the Input System.</summary>
        public static string RunFog() => Stage("fog");

        /// <summary>After WingTrials.Choose + Paint (Green against Yellow deployed): the view held, every tagged
        /// renderer's colour code against its unit's wing. Call until it stops reading "running".
        /// Target: wrong 0, tagged units of both wings > 0.</summary>
        public static string WingTags()
        {
            if (!Application.isPlaying) return "play mode needed";
            var world = GameWorld.Instance;
            if (world == null) return "no match";
            if (wingTagsAt < 0f)
            {
                FXDirector.TacticalForce = 1f;
                wingTagsAt = Time.realtimeSinceStartup;
                return "running: tagging";
            }
            if (Time.realtimeSinceStartup - wingTagsAt < 1f) return "running: tagging";
            int right = 0, wrong = 0, untagged = 0; var byWing = new int[4]; var bad = new List<string>();
            foreach (var u in world.units)
            {
                if (!Unit.Live(u) || (u.team != 0 && u.team != 1) || u.dying || u.deserted) continue;
                int want = 1 + Wings.Of(u.team);
                int got = -1;
                foreach (var r in u.GetComponentsInChildren<Renderer>(false))
                {
                    if ((r.renderingLayerMask & TacticalLayer.Flag) == 0) continue;
                    int code = (int)((r.renderingLayerMask >> TacticalLayer.CodeShift) & 15u);
                    if (code >= 1 && code <= 4) { got = code; break; }
                }
                if (got < 0) { untagged++; continue; }
                if (got == want) { right++; byWing[got - 1]++; }
                else { wrong++; if (bad.Count < 6) bad.Add($"{u.Type} t{u.team} code {got} want {want}"); }
            }
            FXDirector.TacticalForce = -1f;
            wingTagsAt = -1f;
            return $"wings {Wings.NameOf(0)} against {Wings.NameOf(1)}: side-coded units right {right}, wrong {wrong}, untagged or other codes {untagged}; " +
                   $"by wing B/R/G/Y {byWing[0]}/{byWing[1]}/{byWing[2]}/{byWing[3]}; colour of team 0 {FXDirector.TacticalSideOf(0)}, team 1 {FXDirector.TacticalSideOf(1)}" +
                   (bad.Count > 0 ? "; " + string.Join(", ", bad) : "");
        }
        static float wingTagsAt = -1f;

        public static string Report()
        {
            var r = Object.FindAnyObjectByType<ReadabilityRun>();
            return r == null ? "no trial running" : r.report;
        }

        static string Stage(string mode)
        {
            if (!EditorApplication.isPlaying) return "not playing";
            var old = Object.FindAnyObjectByType<ReadabilityRun>();
            if (old != null) Object.Destroy(old.gameObject);
            var run = new GameObject("ReadabilityTrial").AddComponent<ReadabilityRun>();
            run.mode = mode;
            return $"staging {mode}; wait ReadabilityTrials.Report";
        }
    }

    [DefaultExecutionOrder(32000)]
    public sealed class ReadabilityRun : BugTrial
    {
        public string mode = "plain";

        const int W = 1820, H = 1139, MaxCrop = 1000;
        const float Scale = 0.76f, ZoomDefault = 72f, ZoomFar = 150f, Yaw = 45f;
        static readonly float[] Zooms = { ZoomDefault, ZoomFar };
        static readonly string[] GroundNames = { "meadow", "stony", "shade", "burnt" };

        static readonly UnitType[] Mobile =
        {
            UnitType.Worker, UnitType.Hauler, UnitType.Prospector,
            UnitType.Trooper, UnitType.Thumper, UnitType.Scorcher, UnitType.Marksman, UnitType.Rocketeer, UnitType.Gunner,
            UnitType.Skimmer, UnitType.Mauler, UnitType.Lancer, UnitType.Aegis, UnitType.Ironclad, UnitType.MechHunter,
            UnitType.Kestrel, UnitType.Swift,
            UnitType.Skitter, UnitType.Spitter, UnitType.Razorwing, UnitType.Gorehorn,
            UnitType.Mech,
        };
        static readonly UnitType[] Structures =
        {
            UnitType.Foundry, UnitType.Bunkhouse, UnitType.Garrison, UnitType.Sentinel, UnitType.Workshop,
            UnitType.Armory, UnitType.Airfield, UnitType.Biolab, UnitType.MechBay, UnitType.FieldHospital,
        };
        static readonly UnitType[] Infantry =
            { UnitType.Trooper, UnitType.Thumper, UnitType.Scorcher, UnitType.Marksman, UnitType.Rocketeer, UnitType.Gunner };
        static readonly UnitType[] Tanks =
            { UnitType.Mauler, UnitType.Lancer, UnitType.Aegis, UnitType.Ironclad, UnitType.MechHunter };

        sealed class Case
        {
            public Unit unit; public int ground; public bool night; public float zoom, face;
            public bool maskOnly; public string silKey;
        }

        public sealed class Row
        {
            public string light, ground, type, cls; public int team; public float zoom;
            public int px, h, w, mpx; public float dE, dL, lu, ls, side, gside, mside;
        }

        readonly Queue<Case> todo = new Queue<Case>();
        readonly List<Row> rows = new List<Row>();
        readonly Dictionary<string, Mask> masks = new Dictionary<string, Mask>();
        readonly Dictionary<Unit, Renderer[]> rends = new Dictionary<Unit, Renderer[]>();
        readonly Vector2[] spots = new Vector2[4];
        Vector2 curSpot;
        RTSCamera rig;
        Camera cam;
        UniversalAdditionalCameraData camData;
        RenderTexture rt;
        Texture2D tex;
        Material magenta;
        int done, total;

        sealed class Mask { public bool[] on; public int w, h; public float cx, cy; public int n; }

        IEnumerator Start()
        {
            report = "staging";
            yield return EnsureMatch();
            if (!Ready) { report = "no match running"; yield break; }
            rig = FindAnyObjectByType<RTSCamera>();
            if (rig == null || rig.cam == null) { report = "no RTS camera"; yield break; }
            cam = rig.cam;
            camData = cam.GetUniversalAdditionalCameraData();

            bool savedSpectate = MatchSettings.spectate;
            var savedNight = world.Night;
            var savedShot = rig.Capture();
            bool savedScripted = rig.scripted;
            HoldStatics();
            if (mode == "fog") { saved = (savedSpectate, savedNight, savedShot, savedScripted); held = true; rig.scripted = true; yield return FogCheck(); yield break; }
            MatchSettings.spectate = true;   // every unit shown, the fog pass atmosphere only
            rig.scripted = true;
            // The aids: plain has neither; tactical holds the view; markers draws them itself (one at a time).
            FXDirector.TacticalForce = mode == "tactical" ? 1f : 0f;
            FXDirector.MarkersForce = 0;
            string fault;
            // Cleanup is in Finish and OnDestroy (a coroutine's finally is skipped when its object goes).
            saved = (savedSpectate, savedNight, savedShot, savedScripted);
            held = true;

            report = "running: finding ground";
            fault = FindSpots();
            if (fault != null) { Finish(fault); yield break; }

            // Burnt ground: a meadow patch with no tree near, burnt out before anything is spawned.
            var veg = world.Plants;
            // A cell lights by a roll on its fuel: light again until the patch has gone.
            float until = world.time + 60f;
            while (world.time < until && BurntShare(veg, spots[3], 4f) < 0.8f)
            {
                veg.BurnGrass(world, spots[3], 9f, 1f);
                yield return Wait(2f);
            }
            burntShare = BurntShare(veg, spots[3], 4f);
            if (burntShare < 0.5f) { Finish($"the burn patch did not burn ({burntShare:P0} of its grass in 60 s)"); yield break; }
            yield return Wait(4f);   // flames and smoke settle (camera renders miss particles anyway)

            report = "running: spawning";
            for (int team = 0; team < 2; team++)
            {
                Vector2 start = map.StartPos(team), centre = new Vector2(world.MapSize, world.MapSize) * 0.5f;
                Vector2 toward = (centre - start).normalized, side = new Vector2(-toward.y, toward.x);
                Vector2 park = start + toward * 30f;
                for (int i = 0; i < Mobile.Length; i++)
                {
                    var at = park + toward * (8f + 6f * (i / 6)) + side * (6f * (i % 6) - 15f);
                    if (Mobile[i] == UnitType.Mech)
                    {
                        // A Mech needs a design (AudioDirector, MechView read it): the trials' own way in.
                        var m = world.TrialMech(team, MechParts.Generate(777u), at, 0f, false);
                        if (m != null) spawned.Add(m);
                    }
                    else Put(Mobile[i], team, at);
                }
                for (int i = 0; i < Structures.Length; i++)
                    Put(Structures[i], team, park + toward * (40f + 24f * (i / 4)) + side * (24f * (i % 4) - 36f));
            }
            yield return Wait(3f);
            spawned.RemoveAll(u => !Unit.Live(u));
            Time.timeScale = 0f;
            foreach (var u in world.units)
                if (Unit.Live(u)) rends[u] = u.GetComponentsInChildren<Renderer>(true);

            rt = new RenderTexture(W, H, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB) { antiAliasing = 2 };
            rt.Create();
            tex = new Texture2D(MaxCrop, MaxCrop, TextureFormat.RGBA32, false, false);
            magenta = new Material(Shader.Find("Universal Render Pipeline/Unlit"));
            magenta.SetColor("_BaseColor", new Color(1f, 0f, 1f, 1f));

            var measured = spawned.Where(Unit.Live).ToList();
            var zooms = mode == "markers" ? new[] { ZoomFar } : Zooms;
            total = 2 * GroundNames.Length * zooms.Length * measured.Count;
            foreach (bool night in new[] { false, true })
            {
                if (night)
                {
                    report = "running: dusk";
                    Time.timeScale = 3f;
                    world.SetNight(new NightPlan { night = true });
                    float realUntil = Time.realtimeSinceStartup + 60f;
                    var fx = FXDirector.Current;
                    while (Time.realtimeSinceStartup < realUntil && (world.time < 95f || fx == null || fx.NightLevel < 0.98f))
                        yield return null;
                    yield return Wait(4f);   // the lamps light within 3 s
                    Time.timeScale = 0f;
                    // Gathered again: by night the Sentinel and the Mech Bay came out with no rows (renderers swapped).
                    foreach (var u in measured)
                        if (Unit.Live(u)) rends[u] = u.GetComponentsInChildren<Renderer>(true);
                }
                for (int g = 0; g < GroundNames.Length; g++)
                    foreach (float zoom in zooms)
                    {
                        curSpot = spots[g];
                        rig.Snap(curSpot, Yaw, zoom);
                        for (int f = 0; f < 3; f++) yield return null;   // every view culls and places for this camera
                        foreach (var u in measured)
                            todo.Enqueue(new Case { unit = u, ground = g, night = night, zoom = zoom, face = Yaw + 150f });
                        while (todo.Count > 0) yield return null;
                    }
            }

            if (mode != "plain") { Finish(null); yield break; }
            // Silhouettes: team 0, stony ground by day, four facings at both zooms.
            world.SetNight(saved.night);
            Time.timeScale = 3f;
            yield return Wait(3f);
            Time.timeScale = 0f;
            foreach (float zoom in Zooms)
            {
                curSpot = spots[1];
                rig.Snap(curSpot, Yaw, zoom);
                for (int f = 0; f < 3; f++) yield return null;
                foreach (var u in measured)
                {
                    if (u.team != 0 || !(Infantry.Contains(u.Type) || Tanks.Contains(u.Type))) continue;
                    for (int k = 0; k < 4; k++)
                        todo.Enqueue(new Case { unit = u, ground = 1, zoom = zoom, face = Yaw + 30f + 90f * k, maskOnly = true,
                                                silKey = $"{u.Type}|{zoom}|{k}" });
                }
                while (todo.Count > 0) yield return null;
            }

            Finish(null);
        }

        // ---------------------------------------------------------------- the fog check
        /// <summary>Played as team 0 with the fog on and both aids up: an enemy where team 0 has never
        /// looked, one where it looked before, and a structure it saw and then lost; a control pair in
        /// sight. Counts, in a window round each, the pixels of the enemy's tactical colour.</summary>
        IEnumerator FogCheck()
        {
            var sb = new StringBuilder();
            MatchSettings.spectate = false;
            int me = 0, foe = 1;

            // The key: Backquote pressed and released through the Input System, read back as held.
            FXDirector.TacticalForce = -1f;
            var kb = UnityEngine.InputSystem.Keyboard.current;
            string keyLine = "no keyboard device";
            if (kb != null)
            {
                UnityEngine.InputSystem.InputSystem.QueueStateEvent(kb, new UnityEngine.InputSystem.LowLevel.KeyboardState(PlayerController.TacticalKey));
                yield return null; yield return null;
                bool down = FXDirector.TacticalHeld;
                float strengthDown = FXDirector.Current != null ? FXDirector.Current.TacticalStrength : -1f;
                UnityEngine.InputSystem.InputSystem.QueueStateEvent(kb, new UnityEngine.InputSystem.LowLevel.KeyboardState());
                yield return null; yield return null;
                keyLine = $"key {PlayerController.TacticalKeyName}: held {down} (strength {strengthDown:0.00}), released {!FXDirector.TacticalHeld}";
            }
            sb.AppendLine(keyLine);

            Vector2 home = map.StartPos(me), there = map.StartPos(foe), centre = new Vector2(world.MapSize, world.MapSize) * 0.5f;
            // Never looked at: on the enemy's side, unexplored by team 0.
            Vector2 unknown = default; bool haveUnknown = false;
            for (float t = 0.35f; t <= 0.75f && !haveUnknown; t += 0.05f)
            {
                var p = Vector2.Lerp(there, centre, t);
                if (map.InBounds(p, 30f) && map.WaterDepth(p) < -0.6f && !world.Explored(me, p)) { unknown = p; haveUnknown = true; }
            }
            // Looked at, then left: a scout of ours by the place, then gone.
            // Far apart (a Trooper sees 45 m): at 0.55/0.35 the control's man saw the Bunkhouse, which then read live.
            Vector2 memo = Vector2.Lerp(home, centre, 0.75f), control = Vector2.Lerp(home, centre, 0.15f);
            if (!haveUnknown) { sb.AppendLine("failed: no unexplored dry ground on the enemy's side"); report = sb.ToString(); Finish2(); yield break; }

            Time.timeScale = 3f;
            var scout = Put(UnitType.Trooper, me, memo + new Vector2(-6f, 0f));
            var house = Put(UnitType.Bunkhouse, foe, memo + new Vector2(6f, 0f));
            yield return Wait(3f);
            bool houseSeen = house.everSeenByPlayer;
            Remove(scout);
            yield return Wait(3f);
            var lostFoe = Put(UnitType.Trooper, foe, memo + new Vector2(-3f, 4f));
            var farFoe = Put(UnitType.Trooper, foe, unknown);
            // The control pair last, at 1x for 1 s: spotted within a sight tick, not yet shot down
            // (placed with the others, 8 game seconds in, they had killed each other: control 0 px).
            Time.timeScale = 1f;
            var ctrlOwn = Put(UnitType.Trooper, me, control);
            var ctrlFoe = Put(UnitType.Trooper, foe, control + new Vector2(4f, 0f));
            yield return Wait(1f);
            Time.timeScale = 0f;
            sb.AppendLine($"memory to control {(memo - control).magnitude:0} m; remembered Bunkhouse: seen before {houseSeen}, visible now {house.visibleToPlayer}; enemy by it visible {lostFoe.visibleToPlayer}; " +
                          $"far enemy explored {world.Explored(me, unknown)} visible {farFoe.visibleToPlayer}; control enemy visible {ctrlFoe.visibleToPlayer} (hp {ctrlFoe.hp:0}, ours hp {ctrlOwn.hp:0})");

            FXDirector.TacticalForce = 1f;
            FXDirector.MarkersForce = 1;
            rt = new RenderTexture(W, H, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB) { antiAliasing = 2 };
            rt.Create();
            tex = new Texture2D(MaxCrop, MaxCrop, TextureFormat.RGBA32, false, false);
            Vector3 refLab = Lab(LinearToSrgb(FXDirector.TacticalSideOf(foe)));
            float refHue = Mathf.Atan2(refLab.z, refLab.y) * Mathf.Rad2Deg;

            var probes = new (string name, Unit u, Vector2 at, float zoom)[]
            {
                ("never-seen enemy", farFoe, unknown, ZoomDefault),
                ("never-seen enemy, far zoom", farFoe, unknown, ZoomFar),
                ("enemy where we looked before", lostFoe, memo, ZoomDefault),
                ("remembered Bunkhouse", house, memo, ZoomDefault),
                ("control: enemy in sight", ctrlFoe, control, ZoomDefault),
                ("control: enemy in sight, far zoom", ctrlFoe, control, ZoomFar),
            };
            foreach (var pr in probes)
            {
                rig.Snap(pr.at, Yaw, pr.zoom);
                for (int f = 0; f < 3; f++) yield return null;
                yield return new WaitForEndOfFrame();
                var urp = GraphicsSettings.currentRenderPipeline as UniversalRenderPipelineAsset;
                float savedScale = urp != null ? urp.renderScale : 1f;
                var savedTarget = cam.targetTexture;
                int hits = 0, n = 0; float sumL = 0f;
                try
                {
                    if (urp != null) urp.renderScale = Scale;
                    cam.targetTexture = rt;
                    camData.renderPostProcessing = true;
                    cam.Render();
                    Vector3 sp = cam.WorldToScreenPoint(FXDirector.MarkerPoint(pr.u));
                    int win = pr.u.def.building ? 90 : 45;
                    var crop = new RectInt(Mathf.Clamp((int)sp.x - win, 0, W - 1), Mathf.Clamp((int)sp.y - win, 0, H - 1), 0, 0);
                    crop.width = Mathf.Min(2 * win, W - crop.x); crop.height = Mathf.Min(2 * win, H - crop.y);
                    var px = Read(crop);
                    for (int y = 0; y < crop.height; y++)
                        for (int x = 0; x < crop.width; x++)
                        {
                            var lab = Lab(px[y * MaxCrop + x]);
                            n++;
                            float chroma = Mathf.Sqrt(lab.y * lab.y + lab.z * lab.z);
                            float hue = Mathf.Atan2(lab.z, lab.y) * Mathf.Rad2Deg;
                            if (chroma >= 12f && lab.x >= 6f && Mathf.Abs(Mathf.DeltaAngle(hue, refHue)) <= 30f) { hits++; sumL += lab.x; }
                        }
                }
                finally
                {
                    cam.targetTexture = savedTarget;
                    if (urp != null) urp.renderScale = savedScale;
                }
                sb.AppendLine($"  {pr.name} (z{pr.zoom:0}): {hits} of {n} px in the enemy's colour{(hits > 0 ? $", mean L* {sumL / hits:0}" : "")}");
            }
            sb.AppendLine("targets: never-seen and looked-before enemies 0 px; the Bunkhouse > 0 at a lower L* than the control; control > 0");
            report = sb.ToString();
            Finish2();
        }

        /// <summary>The fog check's end: its report already written.</summary>
        void Finish2()
        {
            string r = report;
            Restore();
            ClearSpawned();
            ReleaseStatics();
            report = r;
        }

        (bool spectate, NightPlan night, RTSCamera.Shot shot, bool scripted) saved;
        bool held;

        void Finish(string fault)
        {
            Restore();
            ClearSpawned();
            ReleaseStatics();
            if (fault != null) { report = $"failed: {fault}"; return; }
            report = Summarise();
        }

        void Restore()
        {
            if (!held) return;
            held = false;
            foreach (var kv in rends) foreach (var r in kv.Value) if (r != null) r.forceRenderingOff = false;
            MatchSettings.spectate = saved.spectate;
            FXDirector.TacticalForce = -1f;
            FXDirector.MarkersForce = -1;
            FXDirector.MarkerSkip = null;
            if (world != null) world.SetNight(saved.night);
            if (rig != null) { rig.scripted = saved.scripted; rig.GoTo(saved.shot); }
            if (rt != null) { rt.Release(); Destroy(rt); rt = null; }
            if (tex != null) Destroy(tex);
            if (magenta != null) Destroy(magenta);
        }

        protected override void OnDestroy()
        {
            Restore();
            base.OnDestroy();
        }

        // ---------------------------------------------------------------- the renders
        void LateUpdate()
        {
            if (todo.Count == 0 || cam == null) return;
            var urp = GraphicsSettings.currentRenderPipeline as UniversalRenderPipelineAsset;
            float savedScale = urp != null ? urp.renderScale : 1f;
            var savedTarget = cam.targetTexture;
            bool savedPost = camData != null && camData.renderPostProcessing;
            foreach (var kv in rends) foreach (var r in kv.Value) if (r != null) r.forceRenderingOff = true;
            try
            {
                if (urp != null) urp.renderScale = Scale;
                cam.targetTexture = rt;
                for (int n = 0; n < (mode == "markers" ? 1 : 3) && todo.Count > 0; n++)
                {
                    var c = todo.Dequeue();
                    if (Unit.Live(c.unit) && rends.TryGetValue(c.unit, out var mine)) Measure(c, mine);
                    done++;
                }
            }
            finally
            {
                cam.targetTexture = savedTarget;
                if (urp != null) urp.renderScale = savedScale;
                if (camData != null) camData.renderPostProcessing = savedPost;
                foreach (var kv in rends) foreach (var r in kv.Value) if (r != null) r.forceRenderingOff = false;
            }
            report = $"running: {done} of {total + 80} renders";
        }

        void Measure(Case c, Renderer[] mine)
        {
            var root = c.unit.transform;
            Vector3 p0 = root.position;
            Quaternion q0 = root.rotation;
            Vector3 g0 = map.Ground(c.unit.pos), g1 = map.Ground(curSpot);
            Vector3 delta = g1 - g0;

            // Where it will be on screen: its renderers' box now, moved, widened for the turn.
            Bounds b = default; bool any = false;
            foreach (var r in mine)
            {
                if (r == null || !r.enabled || !r.gameObject.activeInHierarchy) continue;
                if (!any) { b = r.bounds; any = true; } else b.Encapsulate(r.bounds);
            }
            if (!any) return;
            float yawNow = c.unit.view != null && c.unit.view.body != null ? c.unit.view.body.eulerAngles.y : root.eulerAngles.y;
            Quaternion turn = Quaternion.Euler(0f, c.face - yawNow, 0f);
            root.SetPositionAndRotation(p0 + delta, turn * q0);
            try
            {
                b.center += delta;
                float spread = Mathf.Max(b.extents.x, b.extents.z);
                b.Expand(new Vector3(spread, 0.5f, spread));
                if (mode == "markers") b.Expand(new Vector3(4f, 7f, 4f));   // the marker over it
                RectInt crop = ScreenRect(b);
                if (crop.width < 4 || crop.height < 4) return;

                foreach (var r in mine) if (r != null) r.forceRenderingOff = false;
                Color32[] A = null, A0 = null;
                if (!c.maskOnly)
                {
                    camData.renderPostProcessing = true;
                    if (mode == "markers")
                    {
                        // Without the marker first: a queued draw cannot be taken back within the frame.
                        cam.Render();
                        A0 = Read(crop);
                        var fx = FXDirector.Current;
                        Vector3 at = FXDirector.MarkerPoint(c.unit) + delta;
                        if (fx == null || !fx.DrawMarkerNow(c.unit, at, cam)) A0 = null;
                    }
                    cam.Render();
                    A = Read(crop);
                }
                camData.renderPostProcessing = false;
                // The tactical pass must not paint over the magenta: off for the mask renders.
                float tacSaved = TacticalLayer.Strength;
                TacticalLayer.Strength = 0f;
                Shader.SetGlobalFloat("_SF_Tactical", 0f);
                var mats = new Material[mine.Length][];
                var shadows = new ShadowCastingMode[mine.Length];
                for (int i = 0; i < mine.Length; i++)
                {
                    var r = mine[i];
                    if (r == null) continue;
                    mats[i] = r.sharedMaterials;
                    shadows[i] = r.shadowCastingMode;
                    var m = new Material[mats[i].Length];
                    for (int k = 0; k < m.Length; k++) m[k] = magenta;
                    r.sharedMaterials = m;
                    r.shadowCastingMode = ShadowCastingMode.Off;
                }
                cam.Render();
                var B = Read(crop);
                for (int i = 0; i < mine.Length; i++)
                {
                    var r = mine[i];
                    if (r == null) continue;
                    r.sharedMaterials = mats[i];
                    r.shadowCastingMode = shadows[i];
                    r.forceRenderingOff = true;
                }
                cam.Render();
                var C = Read(crop);
                TacticalLayer.Strength = tacSaved;
                Shader.SetGlobalFloat("_SF_Tactical", tacSaved);

                int cw = crop.width, ch = crop.height;
                var on = new bool[cw * ch];
                var mk = new bool[cw * ch];   // the marker's own pixels (markers mode)
                int npx = 0, x0 = cw, x1 = -1, y0 = ch, y1 = -1;
                float sx = 0f, sy = 0f;
                for (int y = 0; y < ch; y++)
                    for (int x = 0; x < cw; x++)
                    {
                        int i = y * MaxCrop + x;
                        var pb = B[i]; var pc = C[i];
                        int d = Mathf.Abs(pb.r - pc.r) + Mathf.Abs(pb.g - pc.g) + Mathf.Abs(pb.b - pc.b);
                        bool marker = false;
                        if (A0 != null)
                        {
                            var pa = A[i]; var p0x = A0[i];
                            marker = Mathf.Abs(pa.r - p0x.r) + Mathf.Abs(pa.g - p0x.g) + Mathf.Abs(pa.b - p0x.b) >= 45;
                        }
                        if (!marker && (d < 60 || pb.r - pb.g < 40 || pb.b - pb.g < 40)) continue;
                        on[y * cw + x] = true;
                        mk[y * cw + x] = marker;
                        npx++; sx += x; sy += y;
                        if (x < x0) x0 = x; if (x > x1) x1 = x; if (y < y0) y0 = y; if (y > y1) y1 = y;
                    }

                if (c.maskOnly)
                {
                    if (npx > 0) masks[c.silKey] = new Mask { on = on, w = cw, h = ch, cx = sx / npx, cy = sy / npx, n = npx };
                    return;
                }

                var row = new Row
                {
                    light = c.night ? "night" : "day", ground = GroundNames[c.ground], type = c.unit.Type.ToString(),
                    cls = ClassOf(c.unit), team = c.unit.team, zoom = c.zoom, px = npx,
                    h = npx > 0 ? y1 - y0 + 1 : 0, w = npx > 0 ? x1 - x0 + 1 : 0,
                };
                if (npx > 0)
                {
                    Vector3 ref3 = Lab(LinearToSrgb(mode == "plain" ? SideColour(c.unit.team) : FXDirector.TacticalSideOf(c.unit.team)));
                    float refHue = Mathf.Atan2(ref3.z, ref3.y) * Mathf.Rad2Deg;
                    Vector3 sumU = Vector3.zero, sumS = Vector3.zero;
                    int nS = 0, nSide = 0, nGSide = 0, nMk = 0, nMkSide = 0;
                    int pad = Mathf.Max(6, Mathf.RoundToInt(0.6f * Mathf.Max(row.h, row.w)));
                    for (int y = Mathf.Max(0, y0 - pad); y <= Mathf.Min(ch - 1, y1 + pad); y++)
                        for (int x = Mathf.Max(0, x0 - pad); x <= Mathf.Min(cw - 1, x1 + pad); x++)
                        {
                            var pa = A[y * MaxCrop + x];
                            var lin = new Vector3(Lin[pa.r], Lin[pa.g], Lin[pa.b]);
                            if (on[y * cw + x])
                            {
                                sumU += lin;
                                Vector3 lab = LabLinear(lin);
                                float chroma = Mathf.Sqrt(lab.y * lab.y + lab.z * lab.z);
                                float hue = Mathf.Atan2(lab.z, lab.y) * Mathf.Rad2Deg;
                                bool sideLike = lab.x >= 12f && chroma >= 18f && Mathf.Abs(Mathf.DeltaAngle(hue, refHue)) <= 30f;
                                if (sideLike) nSide++;
                                if (mk[y * cw + x]) { nMk++; if (sideLike) nMkSide++; }
                            }
                            else
                            {
                                sumS += lin; nS++;
                                Vector3 lab = LabLinear(lin);
                                float chroma = Mathf.Sqrt(lab.y * lab.y + lab.z * lab.z);
                                float hue = Mathf.Atan2(lab.z, lab.y) * Mathf.Rad2Deg;
                                if (lab.x >= 12f && chroma >= 18f && Mathf.Abs(Mathf.DeltaAngle(hue, refHue)) <= 30f) nGSide++;
                            }
                        }
                    Vector3 lu = LabLinear(sumU / npx), ls = nS > 0 ? LabLinear(sumS / nS) : lu;
                    row.dE = (lu - ls).magnitude;
                    row.dL = Mathf.Abs(lu.x - ls.x);
                    row.lu = lu.x; row.ls = ls.x;
                    row.side = (float)nSide / npx;
                    row.gside = nS > 0 ? (float)nGSide / nS : 0f;
                    row.mpx = nMk;
                    row.mside = nMk > 0 ? (float)nMkSide / nMk : 0f;
                }
                rows.Add(row);
            }
            finally
            {
                root.SetPositionAndRotation(p0, q0);
                foreach (var r in mine) if (r != null) r.forceRenderingOff = true;
            }
        }

        RectInt ScreenRect(Bounds b)
        {
            float xmin = float.MaxValue, ymin = float.MaxValue, xmax = float.MinValue, ymax = float.MinValue;
            for (int i = 0; i < 8; i++)
            {
                var corner = b.center + Vector3.Scale(b.extents, new Vector3((i & 1) == 0 ? -1 : 1, (i & 2) == 0 ? -1 : 1, (i & 4) == 0 ? -1 : 1));
                var s = cam.WorldToScreenPoint(corner);
                if (s.z <= 0f) continue;
                xmin = Mathf.Min(xmin, s.x); xmax = Mathf.Max(xmax, s.x);
                ymin = Mathf.Min(ymin, s.y); ymax = Mathf.Max(ymax, s.y);
            }
            float padX = 16f + 0.5f * (xmax - xmin), padY = 16f + 0.5f * (ymax - ymin);
            int x0 = Mathf.Clamp(Mathf.FloorToInt(xmin - padX), 0, W - 1), y0 = Mathf.Clamp(Mathf.FloorToInt(ymin - padY), 0, H - 1);
            int x1 = Mathf.Clamp(Mathf.CeilToInt(xmax + padX), 0, W), y1 = Mathf.Clamp(Mathf.CeilToInt(ymax + padY), 0, H);
            int w = Mathf.Min(MaxCrop, x1 - x0), h = Mathf.Min(MaxCrop, y1 - y0);
            return new RectInt(x0, y0, w, h);
        }

        Color32[] Read(RectInt crop)
        {
            var prev = RenderTexture.active;
            RenderTexture.active = rt;
            tex.ReadPixels(new Rect(crop.x, crop.y, crop.width, crop.height), 0, 0, false);
            RenderTexture.active = prev;
            return tex.GetPixels32();
        }

        // ---------------------------------------------------------------- ground
        string FindSpots()
        {
            var veg = world.Plants;
            Vector3 sun = SunForward();
            Quaternion rot = Quaternion.Euler(RTSCamera.PitchFor(ZoomFar), Yaw, 0f);
            Vector3 toCam = -(rot * Vector3.forward);
            Quaternion rot72 = Quaternion.Euler(RTSCamera.PitchFor(ZoomDefault), Yaw, 0f);
            Vector3 toCam72 = -(rot72 * Vector3.forward);
            float bestMeadow = -1f, bestStony = -1f, bestShade = -1f;
            bool haveMeadow = false, haveStony = false, haveShade = false, haveBurn = false;
            Vector2 centre = new Vector2(world.MapSize, world.MapSize) * 0.5f;
            var near = new List<int>();
            for (float x = 40f; x < world.MapSize - 40f; x += 5f)
                for (float z = 40f; z < world.MapSize - 40f; z += 5f)
                {
                    var p = new Vector2(x, z);
                    if (!map.InBounds(p, 40f) || map.WaterDepth(p) > -0.6f) continue;
                    if ((p - map.StartPos(0)).magnitude < 75f || (p - map.StartPos(1)).magnitude < 75f) continue;
                    Vector3 n = map.NormalAt(p);
                    if (n.y < 0.97f) continue;
                    var splat = MapGenerator.SplatAt(p.x, p.y, map.HeightAt(p), n);
                    bool crownsNear = CrownWithin(veg, p, 12f, near);
                    float central = -(p - centre).magnitude;
                    int cell = veg.GrassIndex(p);
                    int fuel = cell >= 0 ? veg.GrassFuel(cell) : 0;
                    if (splat.x >= 0.85f && fuel >= 150 && !crownsNear && (!haveMeadow || central > bestMeadow))
                    { spots[0] = p; bestMeadow = central; haveMeadow = true; }
                    if (splat.y >= 0.6f && !CrownWithin(veg, p, 10f, near) && (!haveStony || central > bestStony))
                    { spots[1] = p; bestStony = central; haveStony = true; }
                    if (!veg.UnderCrown(p, 1.5f) && Shaded(veg, p, sun, near)
                        && Clear(veg, p, toCam, near) && Clear(veg, p, toCam72, near) && (!haveShade || central > bestShade))
                    { spots[2] = p; bestShade = central; haveShade = true; }
                }
            if (!haveMeadow) return "no meadow spot";
            if (!haveStony) return "no stony spot";
            if (!haveShade) return "no spot in a wood's shade with a clear view";
            // The burn: another meadow spot away from the measured meadow (fire spreads), the most
            // central at 60 m or more, else the farthest at 35 m or more.
            float bestBurn = -1e9f, farBurn = -1f; Vector2 farSpot = default; int cands = 0;
            for (float x = 40f; x < world.MapSize - 40f; x += 5f)
                for (float z = 40f; z < world.MapSize - 40f; z += 5f)
                {
                    var p = new Vector2(x, z);
                    if (!map.InBounds(p, 40f) || map.WaterDepth(p) > -0.6f || map.NormalAt(p).y < 0.97f) continue;
                    if ((p - map.StartPos(0)).magnitude < 75f || (p - map.StartPos(1)).magnitude < 75f) continue;
                    if ((p - spots[2]).magnitude < 40f) continue;
                    int cell = veg.GrassIndex(p);
                    if (cell < 0 || veg.GrassFuel(cell) < 100 || CrownWithin(veg, p, 14f, near)) continue;
                    var splat = MapGenerator.SplatAt(p.x, p.y, map.HeightAt(p), map.NormalAt(p));
                    if (splat.x < 0.6f) continue;
                    cands++;
                    float d = (p - spots[0]).magnitude;
                    if (d >= 35f && d > farBurn) { farBurn = d; farSpot = p; }
                    if (d < 60f) continue;
                    float score = -(p - centre).magnitude;
                    if (score > bestBurn) { bestBurn = score; spots[3] = p; haveBurn = true; }
                }
            if (!haveBurn && farBurn > 0f) { spots[3] = farSpot; haveBurn = true; }
            return haveBurn ? null : $"no meadow to burn ({cands} grassy spots, none 35 m from the meadow spot {spots[0]})";
        }

        float burntShare;

        /// <summary>Of the cells within r that carry fuel enough to burn, the share burnt out.</summary>
        static float BurntShare(Vegetation veg, Vector2 c, float r)
        {
            var st = veg.GrassState;
            int burnt = 0, all = 0;
            for (float dx = -r; dx <= r; dx += 1.5f)
                for (float dz = -r; dz <= r; dz += 1.5f)
                {
                    int i = veg.GrassIndex(c + new Vector2(dx, dz));
                    if (i < 0 || (veg.GrassFuel(i) < 25 && st[i] != 2)) continue;
                    all++;
                    if (st[i] == 2) burnt++;
                }
            return all > 0 ? burnt / (float)all : 0f;
        }

        static bool CrownWithin(Vegetation veg, Vector2 p, float r, List<int> near)
        {
            near.Clear();
            foreach (int i in veg.PlantsNear(p, r, near))
            {
                var k = veg.KindOf(i);
                if (!k.bush && k.HasCrown && veg.live[i].state == PlantState.Standing) return true;
            }
            return false;
        }

        static Vector3 CrownCentre(Vegetation veg, int i, out float radius)
        {
            var k = veg.KindOf(i);
            var pl = veg.plants[i];
            float s = pl.scale, st = pl.stretch > 0f ? pl.stretch : 1f;
            radius = k.crownRadii.x * s;
            return pl.pos + new Vector3(k.crownCenter.x * s, k.crownCenter.y * s * st, k.crownCenter.z * s);
        }

        /// <summary>Is the spot in a standing crown's sun shadow?</summary>
        static bool Shaded(Vegetation veg, Vector2 p, Vector3 sunFwd, List<int> near)
        {
            near.Clear();
            var from = new Vector3(p.x, 0f, p.y);
            foreach (int i in veg.PlantsNear(p, 25f, near))
            {
                var k = veg.KindOf(i);
                if (k.bush || !k.HasCrown || veg.live[i].state != PlantState.Standing) continue;
                var c = CrownCentre(veg, i, out float r);
                var o = new Vector3(p.x, veg.plants[i].pos.y + 0.6f, p.y);
                if (DistToRay(c, o, -sunFwd) < 0.7f * r) return true;
            }
            return false;
        }

        /// <summary>No crown between the spot and the camera.</summary>
        static bool Clear(Vegetation veg, Vector2 p, Vector3 toCam, List<int> near)
        {
            near.Clear();
            foreach (int i in veg.PlantsNear(p, 30f, near))
            {
                var k = veg.KindOf(i);
                if (k.bush || !k.HasCrown || veg.live[i].state != PlantState.Standing) continue;
                var c = CrownCentre(veg, i, out float r);
                var o = new Vector3(p.x, veg.plants[i].pos.y + 0.5f, p.y);
                if (DistToRay(c, o, toCam) < r + 1.5f) return false;
            }
            return true;
        }

        static float DistToRay(Vector3 c, Vector3 o, Vector3 dir)
        {
            float t = Vector3.Dot(c - o, dir);
            if (t < 0f) return (c - o).magnitude;
            return (c - (o + dir * t)).magnitude;
        }

        static Vector3 SunForward()
        {
            var sun = RenderSettings.sun;
            if (sun == null)
                foreach (var l in FindObjectsByType<Light>())
                    if (l.type == LightType.Directional && (sun == null || l.intensity > sun.intensity)) sun = l;
            return sun != null ? sun.transform.forward : new Vector3(0.3f, -0.8f, 0.4f).normalized;
        }

        // ---------------------------------------------------------------- colour
        /// <summary>The side's colour as the palettes paint it (linear): parametric, so a third or
        /// fourth side is measured with its own colour once the generators carry it.</summary>
        static Color SideColour(int team) =>
            StarForge.World.Wings.Of(team) is int w && w >= 0 && w < SFMaterialLibrary.TeamLinear.Length ? SFMaterialLibrary.TeamLinear[w] : Color.grey;

        static Color32 LinearToSrgb(Color c) => (Color32)c.gamma;

        static readonly float[] Lin = BuildLin();
        static float[] BuildLin()
        {
            var t = new float[256];
            for (int i = 0; i < 256; i++) t[i] = Mathf.GammaToLinearSpace(i / 255f);
            return t;
        }

        static Vector3 Lab(Color32 c) => LabLinear(new Vector3(Lin[c.r], Lin[c.g], Lin[c.b]));

        static Vector3 LabLinear(Vector3 l)
        {
            float X = (0.4124f * l.x + 0.3576f * l.y + 0.1805f * l.z) / 0.95047f;
            float Y = 0.2126f * l.x + 0.7152f * l.y + 0.0722f * l.z;
            float Z = (0.0193f * l.x + 0.1192f * l.y + 0.9505f * l.z) / 1.08883f;
            float fx = F(X), fy = F(Y), fz = F(Z);
            return new Vector3(116f * fy - 16f, 500f * (fx - fy), 200f * (fy - fz));
        }

        static float F(float t) => t > 0.008856f ? Mathf.Pow(t, 1f / 3f) : 7.787f * t + 16f / 116f;

        static string ClassOf(Unit u)
        {
            var d = u.def;
            if (d.building) return "structure";
            if (u.Type == UnitType.Mech) return "mech";
            if (d.harvester) return "worker";
            if (d.organic) return "creature";
            if (d.flying) return "aircraft";
            if (Infantry.Contains(u.Type)) return "infantry";
            return "vehicle";
        }

        // ---------------------------------------------------------------- report
        string Summarise()
        {
            var sb = new StringBuilder();
            Directory.CreateDirectory("Temp/readability");
            string path = $"Temp/readability/{mode}.tsv";
            using (var w = new StreamWriter(path))
            {
                w.WriteLine("light\tground\tzoom\ttype\tteam\tclass\tpx\th\tw\tdE\tdL\tLunit\tLground\tside\tgside\tmpx\tmside");
                foreach (var r in rows)
                    w.WriteLine($"{r.light}\t{r.ground}\t{r.zoom:0}\t{r.type}\t{r.team}\t{r.cls}\t{r.px}\t{r.h}\t{r.w}\t{r.dE:0.0}\t{r.dL:0.0}\t{r.lu:0.0}\t{r.ls:0.0}\t{r.side:0.000}\t{r.gside:0.000}\t{r.mpx}\t{r.mside:0.000}");
            }
            sb.AppendLine($"readability {mode}: {rows.Count} cases, table {path}; spots meadow {spots[0]}, stony {spots[1]}, shade {spots[2]}, burnt {spots[3]} ({burntShare:P0} burnt)");
            string Med(IEnumerable<float> v) { var a = v.OrderBy(x => x).ToArray(); return a.Length == 0 ? "-" : a[a.Length / 2].ToString("0.##"); }
            foreach (float zoom in Zooms.Where(z => rows.Any(r => r.zoom == z)))
            {
                sb.AppendLine($"zoom {zoom:0}: class  px(median)  dE day/night  side day/night (medians over grounds and sides)");
                foreach (var g in rows.Where(r => r.zoom == zoom).GroupBy(r => r.cls).OrderBy(g => g.Key))
                    sb.AppendLine($"  {g.Key,-10} {Med(g.Select(r => (float)r.px)),7}  {Med(g.Where(r => r.light == "day").Select(r => r.dE)),5}/{Med(g.Where(r => r.light == "night").Select(r => r.dE)),-5}  " +
                                  $"{Med(g.Where(r => r.light == "day").Select(r => r.side)),5}/{Med(g.Where(r => r.light == "night").Select(r => r.side))}");
            }
            // Worst by type: the type's minimum over grounds, light and side at each zoom.
            sb.AppendLine("per type at zoom 150 (min over grounds, light, sides): px  dE  side");
            foreach (var g in rows.Where(r => r.zoom == ZoomFar).GroupBy(r => r.type).OrderBy(g => g.Min(r => r.px)))
                sb.AppendLine($"  {g.Key,-12} {g.Min(r => r.px),5}  {g.Min(r => r.dE),5:0.0}  {g.Min(r => r.side):0.00}  (night side {(g.Any(r => r.light == "night") ? g.Where(r => r.light == "night").Min(r => r.side).ToString("0.00") : "none")})");
            sb.AppendLine("worst 8 contrast (dE):");
            foreach (var r in rows.OrderBy(r => r.dE).Take(8))
                sb.AppendLine($"  {r.type} t{r.team} {r.light} {r.ground} z{r.zoom:0}: dE {r.dE:0.0}, dL {r.dL:0.0}, px {r.px}");
            sb.AppendLine("worst 8 side share:");
            foreach (var r in rows.OrderBy(r => r.side).Take(8))
                sb.AppendLine($"  {r.type} t{r.team} {r.light} {r.ground} z{r.zoom:0}: side {r.side:0.000}, px {r.px}");
            sb.AppendLine($"ground false side share (median gside): day {Med(rows.Where(r => r.light == "day").Select(r => r.gside))}, night {Med(rows.Where(r => r.light == "night").Select(r => r.gside))}");
            sb.AppendLine($"per team, all zooms: side day/night  t0 {Med(rows.Where(r => r.team == 0 && r.light == "day").Select(r => r.side))}/{Med(rows.Where(r => r.team == 0 && r.light == "night").Select(r => r.side))}" +
                          $"  t1 {Med(rows.Where(r => r.team == 1 && r.light == "day").Select(r => r.side))}/{Med(rows.Where(r => r.team == 1 && r.light == "night").Select(r => r.side))}" +
                          $"; dE min {(rows.Count > 0 ? rows.Min(r => r.dE) : 0f):0.0}, cases dE<10: {rows.Count(r => r.dE < 10f)}, side<0.10: {rows.Count(r => r.side < 0.10f)} of {rows.Count}");
            if (mode == "markers")
            {
                // The badge alone (what the marker is for): its pixels and their side share.
                var mrows = rows.Where(r => r.mpx > 0).ToList();
                sb.AppendLine("marker badge alone, by class: px(median)  side t0 day/night  t1 day/night");
                foreach (var g in mrows.GroupBy(r => r.cls).OrderBy(g => g.Key))
                    sb.AppendLine($"  {g.Key,-10} {Med(g.Select(r => (float)r.mpx)),5}  {Med(g.Where(r => r.team == 0 && r.light == "day").Select(r => r.mside))}/{Med(g.Where(r => r.team == 0 && r.light == "night").Select(r => r.mside))}" +
                                  $"  {Med(g.Where(r => r.team == 1 && r.light == "day").Select(r => r.mside))}/{Med(g.Where(r => r.team == 1 && r.light == "night").Select(r => r.mside))}");
                sb.AppendLine($"marker badge: {mrows.Count} of {rows.Count} cases drawn; side min {(mrows.Count > 0 ? mrows.Min(r => r.mside) : 0f):0.00}, cases under 0.5: {mrows.Count(r => r.mside < 0.5f)}");
                foreach (var r in mrows.OrderBy(r => r.mside).Take(4))
                    sb.AppendLine($"  {r.type} t{r.team} {r.light} {r.ground}: badge side {r.mside:0.00}, px {r.mpx}");
            }
            if (mode != "plain") return sb.ToString();
            sb.AppendLine("silhouettes (1 - IoU at matched facing, mean of 4; z72 / z150):");
            foreach (var set in new[] { Infantry, Tanks })
                for (int i = 0; i < set.Length; i++)
                    for (int j = i + 1; j < set.Length; j++)
                        sb.AppendLine($"  {set[i]}-{set[j]}: {SilDiff(set[i], set[j], ZoomDefault):0.00} / {SilDiff(set[i], set[j], ZoomFar):0.00}");
            return sb.ToString();
        }

        float SilDiff(UnitType a, UnitType b, float zoom)
        {
            float sum = 0f; int n = 0;
            for (int k = 0; k < 4; k++)
            {
                if (!masks.TryGetValue($"{a}|{zoom}|{k}", out var ma) || !masks.TryGetValue($"{b}|{zoom}|{k}", out var mb)) continue;
                int inter = 0;
                int dx = Mathf.RoundToInt(mb.cx - ma.cx), dy = Mathf.RoundToInt(mb.cy - ma.cy);
                for (int y = 0; y < ma.h; y++)
                    for (int x = 0; x < ma.w; x++)
                    {
                        if (!ma.on[y * ma.w + x]) continue;
                        int xb = x + dx, yb = y + dy;
                        if (xb >= 0 && yb >= 0 && xb < mb.w && yb < mb.h && mb.on[yb * mb.w + xb]) inter++;
                    }
                int uni = ma.n + mb.n - inter;
                sum += uni > 0 ? 1f - (float)inter / uni : 0f;
                n++;
            }
            return n > 0 ? sum / n : float.NaN;
        }
    }
}
