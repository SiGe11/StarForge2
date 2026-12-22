// WoundTrials.cs -- checks for the wounds, the field hospital and the field celebrants (World/GameWorld.Wounds,
// GameWorld.Celebrants, AI/Commander.Wounds; design: Art/Source/staged/wounds/DESIGN.md). Editor, play mode:
//   Tools/editor.sh call StarForge.EditorTools.WoundTrials.Field
//   Tools/editor.sh wait StarForge.EditorTools.WoundTrials.FieldReport
// WoundTrials.Now answers at once with the running match's counters (any match, an evaluation's too).
using System.Collections;
using System.Collections.Generic;
using System.Text;
using UnityEditor;
using UnityEngine;
using UnityEngine.AI;
using StarForge.AI;
using StarForge.Sim;
using StarForge.World;

namespace StarForge.EditorTools
{
    public static class WoundTrials
    {
        /// <summary>Eight Troopers a side attack-move at each other on an open field, each side with a field
        /// hospital 30-40 m behind it, Commanders held. Targets: of lethal hits on soldiers about 35-45% wound
        /// (rounds 45%, bursts 25%); comrades and celebrants drag men in, men are mended back at half health;
        /// no unit ever holds a wounded man or a field hospital as its target (0 frames); an attack order on a
        /// hospital is refused; 0 exceptions (read the log).</summary>
        public static string Field() => Stage<WoundFieldTrial>("WoundField");
        public static string FieldReport() => Report<WoundFieldTrial>();

        /// <summary>The field hospital's cap and Dismantle (the user's, 2026-12-02), by base 0 with the Commanders held.
        /// Targets: a third hospital refused while two stand; Dismantle on a finished one gives back half its cost; the
        /// man on its pallet is set down by the door still wounded (not mending, no hospital); one being pitched is not
        /// dismantled; a new one may be pitched once one is struck; through the player's card (the user's, 2026-12-03):
        /// a greyed hospital or Mech Bay card starts no placement, Dismantle takes X twice (armed for that selection,
        /// for `DismantleConfirmFor` real seconds); 0 exceptions (read the log).</summary>
        public static string Dismantle() => Stage<WoundDismantleTrial>("WoundDismantle");
        public static string DismantleReport() => Report<WoundDismantleTrial>();

        /// <summary>Does a pitched field hospital close a way (backlog 21)? On a fresh match, Commanders held. Part 1: every
        /// place on the map (3 m grid) that takes a hospital and has blocked ground on two or more sides of it: its carve is put
        /// there and the way between the open sides measured before and after; target 0 closed (no way, or 20 m longer).
        /// Part 2: at the worst of them eight Troopers and three Maulers walk across it without and with a real hospital;
        /// target all 11 over both times. Part 3: a wall right across a field, Garrison - hospital - Garrison at the closest
        /// CanPlace allows, built in both orders; target a way beside the tent both times and all 11 through. Same maps
        /// before and after a change: Seed1000 / Seed1001 / Seed1002 before play, TacticalTrials.ClearSeed at the end.</summary>
        public static string Lanes() => Stage<HospitalLanesTrial>("Lanes");
        public static string LanesReport() => Report<HospitalLanesTrial>();
        public static string Seed1000() { AgentInbox.SetHeldMapSeed(1000); return "next Play on map 1000"; }
        public static string Seed1001() { AgentInbox.SetHeldMapSeed(1001); return "next Play on map 1001"; }
        public static string Seed1002() { AgentInbox.SetHeldMapSeed(1002); return "next Play on map 1002"; }

        /// <summary>Men at a hospital's edge and at a Garrison's, on the same ground: the share of lines of fire at them and from
        /// them that are stopped, riflemen all round 15 m off. Target: the tent's within 10 points of the Garrison's.</summary>
        public static string Edge() => Stage<HospitalEdgeTrial>("Edge");
        public static string EdgeReport() => Report<HospitalEdgeTrial>();

        /// <summary>The old rule for Diggers (they take orders) until play stops: Dismantle and BugTrials.Harvest order one.</summary>
        public static string OldGuild()
        {
            if (!EditorApplication.isPlaying) return "not playing";
            GameWorld.LegacyGuild = true;   // reset at play stop (AgentInbox)
            return "LegacyGuild on until play stops";
        }

        /// <summary>A finished hospital for side 0 at the pinch nearest its base (two or more blocked sides), left standing:
        /// before AgentPlay.OrderTrial in the same play, so its army has one in its way.</summary>
        public static string PitchInLane()
        {
            if (!EditorApplication.isPlaying) return "not playing";
            var w = GameWorld.Instance;
            var boot = StarForge.Game.GameBootstrap.Instance;
            if (w == null || boot == null) return "no match running";
            if (!w.running)
            {
                StarForge.Game.MatchSettings.spectate = false;   // as OrderTrial starts its own
                StarForge.Game.MatchSettings.aiMemory = false;
                StarForge.Game.MatchSettings.fixedSeed = true;
                boot.StartMatch();
            }
            if (!w.running) return "no match running";
            Vector2 home = w.Map.StartPos(0), best = default;
            float bestD = float.MaxValue;
            for (float x = -60f; x <= 60f; x += 2f)
                for (float z = -60f; z <= 60f; z += 2f)
                {
                    var p = home + new Vector2(x, z);
                    float d = (p - home).magnitude;
                    if (d < 14f || d >= bestD || !w.CanPlace(UnitType.FieldHospital, p) || HospitalLanesTrial.OpenSides(w, p).Count < 2) continue;
                    best = p; bestD = d;
                }
            if (bestD == float.MaxValue) return "no pinch takes a hospital within 60 m of base 0";
            w.Spawn(UnitType.FieldHospital, 0, best, true);
            return $"hospital pitched at {best}, {bestD:0} m from base 0, open sides {HospitalLanesTrial.OpenSides(w, best).Count}";
        }

        /// <summary>The running match's counters, at once.</summary>
        public static string Now()
        {
            if (!EditorApplication.isPlaying) return "not playing";
            var w = GameWorld.Instance;
            return w == null || !w.running ? "no match running" : WoundFieldTrial.Counters(w, null);
        }

        static string Stage<T>(string name) where T : BugTrial
        {
            if (!EditorApplication.isPlaying) return "not playing";
            var old = Object.FindAnyObjectByType<T>();
            if (old != null) Object.Destroy(old.gameObject);
            new GameObject(name + "Trial").AddComponent<T>();
            return $"staging; call {name}Report in about two minutes";
        }

        static string Report<T>() where T : BugTrial
        {
            var r = Object.FindAnyObjectByType<T>();
            return r == null ? "no trial running" : r.report;
        }
    }

    public sealed class WoundDismantleTrial : BugTrial
    {
        IEnumerator Start()
        {
            yield return EnsureMatch();
            if (!Ready) { report = "no match running"; yield break; }
            if (GameWorld.LegacyWounds) { report = "LegacyWounds is on: nothing to measure"; yield break; }
            HoldStatics();
            report = "running: placing";
            const int T = 0;
            if (world.HospitalsOf(T) != 0) { report = "a hospital already stands for side 0: run on a fresh match"; yield break; }
            Vector2 home = map.StartPos(T);
            // A Garrison (the hospital's requirement) and three hospital sites, 11 m apart, all near base 0.
            Vector2 garrison = default;
            bool haveGarrison = false;
            var spots = new List<Vector2>();
            for (int k = 0; k < 600 && (!haveGarrison || spots.Count < 3); k++)
            {
                float a = k * 0.61f, r = 12f + (k / 12) * 1.0f;
                if (r > 45f) break;
                Vector2 p = home + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * r;
                if (!haveGarrison) { if (world.CanPlace(UnitType.Garrison, p)) { garrison = p; haveGarrison = true; } continue; }
                if (!world.CanPlace(UnitType.FieldHospital, p) || !world.NearOwnWorks(T, p) || (p - garrison).magnitude < 12f) continue;
                bool apart = true;
                foreach (var q in spots) if ((q - p).magnitude < 11f) apart = false;
                if (apart) spots.Add(p);
            }
            if (!haveGarrison || spots.Count < 3) { report = $"room near base 0: garrison {haveGarrison}, hospital sites {spots.Count} of 3"; yield break; }
            Put(UnitType.Garrison, T, garrison, true);
            var a0 = Put(UnitType.FieldHospital, T, spots[0], true);
            var b0 = Put(UnitType.FieldHospital, T, spots[1], true);
            Unit dig = null;
            foreach (var u in world.units) if (Unit.Live(u) && u.team == T && u.def.builder && !u.deserted) { dig = u; break; }
            if (dig == null) { report = "no Digger of side 0"; yield break; }
            world.factions[T].ore += 1000;
            var sel = new List<Unit> { dig };
            yield return null;
            yield return null;
            var sb = new StringBuilder();
            int fails = 0;
            void Check(bool ok, string what) { if (!ok) fails++; sb.Append(ok ? "ok   " : "FAIL ").Append(what).Append('\n'); }

            // 1. The cap: a third refused while two stand.
            int ore = world.factions[T].ore;
            bool third = world.CmdBuild(sel, UnitType.FieldHospital, spots[2]);
            Check(!third && world.HospitalsOf(T) == 2 && world.factions[T].ore == ore,
                $"third hospital while two stand: {(third ? "built" : "refused")} ('{world.lastRefusal}'), standing {world.HospitalsOf(T)}, ore {world.factions[T].ore - ore:+0;-0;0}");

            // 2. A man on a pallet of the first, then Dismantle.
            Vector2 door = world.HospitalDoor(a0);
            var man = Put(UnitType.Trooper, T, door, true);
            yield return null;
            yield return null;
            bool struck = world.WoundForTrial(man);
            typeof(GameWorld).GetMethod("HandOver", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)
                .Invoke(world, new object[] { man, a0 });
            yield return null;
            Check(struck && man.woundStage == WoundStage.Mending && man.bed >= 0 && man.hospital == a0,
                $"man on a pallet before: struck {struck}, stage {man.woundStage}, bed {man.bed}");
            ore = world.factions[T].ore;
            int debrisBefore = StarForge.View.DebrisBurst.Active.Count;
            bool dis = world.CmdDismantle(a0);
            int back = world.factions[T].ore - ore;
            int want = Mathf.RoundToInt(Defs.Get(UnitType.FieldHospital).cost * GameWorld.DismantleRefund);
            Check(dis && back == want, $"dismantle: {(dis ? "done" : "refused")}, ore back {back} (want {want})");
            yield return null;
            float fromDoor = (man.pos - door).magnitude;
            Check(Unit.Live(man) && man.wounded && man.woundStage != WoundStage.Mending && man.hospital != a0 && fromDoor < 2.5f,
                $"man after: live {Unit.Live(man)}, wounded {man.wounded}, stage {man.woundStage}, hospital {(man.hospital == null ? "none" : man.hospital == a0 ? "the struck one" : "another")}, {fromDoor:0.0} m from the door");
            Check(!Unit.Live(a0) && world.HospitalsOf(T) == 1, $"struck one gone: live {Unit.Live(a0)}, standing {world.HospitalsOf(T)}");
            Check(!world.CmdDismantle(dig) && !world.CmdDismantle(null) && !world.CmdDismantle(a0) && !world.CmdDismantle(man),
                "dismantle on a Digger, nothing, the struck one again or a wounded man refused");
            yield return Wait(0.6f);
            Check(StarForge.View.DebrisBurst.Active.Count == debrisBefore, $"struck tent lowered, not blown apart: debris bursts {StarForge.View.DebrisBurst.Active.Count - debrisBefore} (want 0)");

            // 3. With one struck, another may be pitched; one being pitched is not dismantled.
            yield return Wait(2f);
            ore = world.factions[T].ore;
            bool again = world.CmdBuild(sel, UnitType.FieldHospital, spots[2]);
            Unit pitching = null;
            foreach (var u in world.units) if (Unit.Live(u) && u.team == T && u.Spared && !u.Complete) pitching = u;
            Check(again && pitching != null && world.HospitalsOf(T) == 2, $"after one struck a new one: {(again ? "pitched" : "refused '" + world.lastRefusal + "'")}, standing {world.HospitalsOf(T)}");
            Check(pitching != null && !world.CmdDismantle(pitching), "one being pitched not dismantled");
            if (pitching != null) world.CmdCancelConstruction(pitching);
            Check(Unit.Live(b0) && b0.Complete, "the other hospital untouched");

            // 4. The player's card: greyed build cards start nothing; Dismantle takes X twice.
            var pc = Object.FindAnyObjectByType<StarForge.View.PlayerController>();
            if (pc == null || pc.team != T || !pc.CanCommand)
            {
                Check(false, $"card part: no player controller for side 0 that may command (found {pc != null}, spectate {StarForge.Game.MatchSettings.spectate})");
                report = (fails == 0 ? "PASS" : $"FAIL {fails}") + " WoundDismantle:\n" + sb;
                yield break;
            }
            var c0 = Put(UnitType.FieldHospital, T, spots[0], true);
            yield return null;
            yield return null;
            var said = new List<string>();
            void Heard(GameEvent e) { if (e.team == T && (e.kind == GameEventKind.Refused || e.kind == GameEventKind.Notice)) said.Add(e.text); }
            world.Event += Heard;
            var cards = new List<StarForge.View.CardAction>();
            StarForge.View.CardAction? CardOf(StarForge.View.CardKind kind, UnitType type)
            {
                pc.BuildCard(cards);
                foreach (var c in cards) if (c.kind == kind && (type == UnitType.None || c.type == type)) return c;
                return null;
            }
            try
            {
                pc.SelectOnly(dig);
                pc.Execute(new StarForge.View.CardAction { kind = StarForge.View.CardKind.BuildMenu, menu = StarForge.View.BuildMenu.Advanced });
                var hc = CardOf(StarForge.View.CardKind.Build, UnitType.FieldHospital);
                said.Clear();
                if (hc != null) pc.Execute(hc.Value);
                Check(hc != null && !hc.Value.enabled && pc.PlacingType == UnitType.None && said.Count == 1,
                    $"greyed hospital card ({world.HospitalsOf(T)} standing): enabled {hc?.enabled}, placing {pc.PlacingType}, said '{string.Join("|", said)}'");
                bool bayWas = world.factions[T].bayPlaced;
                world.factions[T].bayPlaced = true;
                var bc = CardOf(StarForge.View.CardKind.Build, UnitType.MechBay);
                said.Clear();
                if (bc != null) pc.Execute(bc.Value);
                world.factions[T].bayPlaced = bayWas;
                Check(bc != null && !bc.Value.enabled && pc.PlacingType == UnitType.None && said.Count == 1,
                    $"greyed Mech Bay card (one raised): enabled {bc?.enabled}, placing {pc.PlacingType}, said '{string.Join("|", said)}'");
                var ac = CardOf(StarForge.View.CardKind.Build, UnitType.Armory);
                if (ac != null) pc.Execute(ac.Value);
                Check(ac != null && ac.Value.enabled && pc.PlacingType == UnitType.Armory, $"an open card still places: Armory enabled {ac?.enabled}, placing {pc.PlacingType}");
                pc.Execute(new StarForge.View.CardAction { kind = StarForge.View.CardKind.CancelPlacement });
                pc.Execute(new StarForge.View.CardAction { kind = StarForge.View.CardKind.MenuBack });

                // X once arms, X again strikes.
                pc.SelectOnly(b0);
                var d1 = CardOf(StarForge.View.CardKind.Dismantle, UnitType.None);
                said.Clear();
                if (d1 != null) pc.Execute(d1.Value);
                yield return null;
                var d2 = CardOf(StarForge.View.CardKind.Dismantle, UnitType.None);
                Check(d1 != null && d2 != null && Unit.Live(b0) && said.Count == 1 && d2.Value.title != d1.Value.title,
                    $"first X arms: b0 live {Unit.Live(b0)}, said '{string.Join("|", said)}', card '{d1?.title}' -> '{d2?.title}'");
                if (d2 != null) pc.Execute(d2.Value);
                yield return null;
                Check(!Unit.Live(b0), $"second X strikes: b0 live {Unit.Live(b0)}");

                // Armed on one, another selected: arms afresh, strikes nothing.
                var e0 = Put(UnitType.FieldHospital, T, spots[1], true);
                yield return null;
                yield return null;
                pc.SelectOnly(c0);
                var x = CardOf(StarForge.View.CardKind.Dismantle, UnitType.None);
                if (x != null) pc.Execute(x.Value);
                pc.SelectOnly(e0);
                x = CardOf(StarForge.View.CardKind.Dismantle, UnitType.None);
                if (x != null) pc.Execute(x.Value);
                yield return null;
                Check(x != null && Unit.Live(c0) && Unit.Live(e0), $"armed on one, X on another: both stand ({Unit.Live(c0)}, {Unit.Live(e0)})");

                // The window ends: X after it arms again.
                yield return new WaitForSecondsRealtime(StarForge.View.PlayerController.DismantleConfirmFor + 0.4f);
                x = CardOf(StarForge.View.CardKind.Dismantle, UnitType.None);
                if (x != null) pc.Execute(x.Value);
                yield return null;
                Check(Unit.Live(e0), $"X after {StarForge.View.PlayerController.DismantleConfirmFor:0} s: arms again, e0 live {Unit.Live(e0)}");
                x = CardOf(StarForge.View.CardKind.Dismantle, UnitType.None);
                if (x != null) pc.Execute(x.Value);
                yield return null;
                Check(!Unit.Live(e0) && Unit.Live(c0), $"and X again strikes it: e0 live {Unit.Live(e0)}, c0 live {Unit.Live(c0)}");
            }
            finally { world.Event -= Heard; }
            report = (fails == 0 ? "PASS" : $"FAIL {fails}") + " WoundDismantle:\n" + sb;
        }
    }

    public sealed class HospitalEdgeTrial : BugTrial
    {
        IEnumerator Start()
        {
            yield return EnsureMatch();
            if (!Ready) { report = "no match running"; yield break; }
            HoldStatics();
            report = "running: men at the edge";
            var rng = new System.Random(2113);
            var sb = new StringBuilder();
            var shutAt = new float[2];
            var shutFrom = new float[2];
            const int Fields = 4;
            int done = 0, empty = 0;
            for (int k = 0; k < 200 && done < Fields; k++)
            {
                if (!FindField(rng, out var at, out _) || !world.CanPlace(UnitType.FieldHospital, at) || !world.CanPlace(UnitType.Garrison, at)) continue;
                for (int what = 0; what < 2; what++)
                {
                    Put(what == 0 ? UnitType.FieldHospital : UnitType.Garrison, 0, at, true);
                    for (int i = 0; i < 4; i++) yield return null;
                    var men = new List<Unit>();
                    var guns = new List<Unit>();
                    for (int i = 0; i < 16; i++)
                    {
                        float a = i * Mathf.PI / 8f + 0.1f;
                        var d = new Vector2(Mathf.Cos(a), Mathf.Sin(a));
                        float edge = 0f;
                        for (float r = 2f; r < 9f; r += 0.02f) if (world.Walkable(at + d * r, 0.02f)) { edge = r; break; }
                        if (edge > 0f && edge < 6f) men.Add(Put(UnitType.Trooper, 1, at + d * edge, true));
                        guns.Add(Put(UnitType.Trooper, 0, at + d * (edge + 15f), true));
                    }
                    world.Sight.Refresh(world, true);
                    yield return null; yield return null;
                    int lines = 0, noAt = 0, noFrom = 0, inside = 0;
                    float near = 99f, far = 0f;
                    foreach (var m in men)
                    {
                        if (!Unit.Live(m)) continue;
                        float d = (m.pos - at).magnitude;
                        near = Mathf.Min(near, d); far = Mathf.Max(far, d);
                        foreach (var u in world.units) if (Unit.Live(u) && u.def.building && (u.pos - at).magnitude < 0.5f && d < u.BodyRadius) inside++;
                        foreach (var g in guns)
                        {
                            if (!Unit.Live(g)) continue;
                            lines++;
                            if (!world.LineOfFire(g, m)) noAt++;
                            if (!world.LineOfFire(m, g)) noFrom++;
                        }
                    }
                    if (lines == 0) empty++;
                    shutAt[what] += lines > 0 ? 100f * noAt / lines / Fields : 0f;
                    shutFrom[what] += lines > 0 ? 100f * noFrom / lines / Fields : 0f;
                    sb.Append($"  field {done + 1} {(what == 0 ? "hospital" : "Garrison")}: {men.Count} men {near:0.00}-{far:0.00} m from its middle, {inside} inside what rounds stop on; of {lines} lines stopped at them {noAt}, from them {noFrom}\n");
                    ClearSpawned();
                    yield return Wait(3f);
                    if (incomplete != null) yield break;
                }
                done++;
            }
            bool ok = done == Fields && empty == 0 && shutAt[0] <= shutAt[1] + 10f && shutFrom[0] <= shutFrom[1] + 10f;
            report = $"{(ok ? "PASS" : "FAIL")} Edge: map {map.seed}, {done} of {Fields} fields; lines stopped at men by the hospital {shutAt[0]:0}%, by the Garrison {shutAt[1]:0}%; from them {shutFrom[0]:0}% and {shutFrom[1]:0}%\n" + sb;
            ReleaseStatics();
        }
    }

    public sealed class HospitalLanesTrial : BugTrial
    {
        const float Ring = 4.6f;          // just past today's hole (carve 3.86 + the agent's 0.6)
        const float Loop = 4.05f;         // GameWorld.HospitalLoop
        const float Longer = 20f;         // a way this much longer counts as closed
        static readonly Vector2 Known1001 = new Vector2(42f, 159f);
        readonly List<GameObject> props = new List<GameObject>();

        protected override void OnDestroy()
        {
            foreach (var g in props) if (g != null) Destroy(g);
            props.Clear();
            base.OnDestroy();
        }

        static Vector2 Dir(float a) => new Vector2(Mathf.Cos(a), Mathf.Sin(a));

        /// <summary>The middles (as angles) of the open stretches of the ring round p; one entry when it is open all round.</summary>
        internal static List<float> OpenSides(GameWorld w, Vector2 p, int areas = 0, float ring = Ring)
        {
            const int N = 160;   // 0.18 m apart: at 40 a strip under half a metre was not seen, and what it lost not counted
            if (areas == 0) areas = GameWorld.GroundAreas;
            var open = new bool[N];
            int closed = -1;
            for (int i = 0; i < N; i++)
            {
                var q = p + Dir(i * Mathf.PI * 2f / N) * ring;
                open[i] = NavMesh.SamplePosition(w.Map.Ground(q), out var hit, 1.5f, areas) &&
                          new Vector2(hit.position.x - q.x, hit.position.z - q.y).sqrMagnitude < 0.01f;
                if (!open[i]) closed = i;
            }
            var mids = new List<float>();
            if (closed < 0) { mids.Add(0f); return mids; }
            int run = 0;
            for (int k = 1; k <= N; k++)
            {
                int i = (closed + k) % N;
                if (open[i]) { run++; continue; }
                if (run >= 1) mids.Add((closed + k - 0.5f - run * 0.5f) * Mathf.PI * 2f / N);
                run = 0;
            }
            return mids;
        }

        /// <summary>Length of the ground way, or -1 with no complete one.</summary>
        float Way(Vector2 a, Vector2 b, int areas = 0, float near = 2f)
        {
            if (areas == 0) areas = GameWorld.GroundAreas;
            if (!NavMesh.SamplePosition(map.Ground(a), out var ha, near, areas) ||
                !NavMesh.SamplePosition(map.Ground(b), out var hb, near, areas)) return -1f;
            var path = new NavMeshPath();
            if (!NavMesh.CalculatePath(ha.position, hb.position, areas, path) || path.status != NavMeshPathStatus.PathComplete) return -1f;
            float d = 0f;
            var c = path.corners;
            for (int i = 1; i < c.Length; i++) d += Vector3.Distance(c[i - 1], c[i]);
            return d;
        }

        void Bar(Vector2 from, Vector2 along, float length)
        {
            var go = new GameObject("LanesBar");
            go.transform.SetPositionAndRotation(map.Ground(from + along * (length * 0.5f)), Quaternion.LookRotation(new Vector3(along.x, 0f, along.y)));
            var ob = go.AddComponent<NavMeshObstacle>();
            ob.shape = NavMeshObstacleShape.Box; ob.size = new Vector3(1f, 40f, length);
            ob.carving = true; ob.carveOnlyStationary = false;
            props.Add(go);
        }

        static IEnumerator Settle() { for (int i = 0; i < 4; i++) yield return null; }

        /// <summary>Where the rule reads the loop round a pitched tent as in pieces: the way across each break, found as the rule
        /// finds it (a point off the NavMesh, or a ray stopped between two on it). Cut: no way, or longer than right round.</summary>
        void Nicked(Vector2 p, int[] masks, ref int split, ref int cut, ref string nicks)
        {
            if (world.WayRoundHospital(p)) return;
            split++;
            const int N = 72;
            int measured = 0;
            for (int m = 0; m < 3; m++)
            {
                var at = new List<Vector3>();
                var index = new List<int>();
                for (int i = 0; i < N; i++)
                {
                    var q = p + Dir(i * Mathf.PI * 2f / N) * Loop;
                    if (NavMesh.SamplePosition(map.Ground(q), out var hit, 1.5f, masks[m]) &&
                        new Vector2(hit.position.x - q.x, hit.position.z - q.y).sqrMagnitude < 0.01f) { at.Add(hit.position); index.Add(i); }
                }
                var breaks = new List<int>();
                for (int k = 0; k < at.Count; k++)
                {
                    int n = (k + 1) % at.Count;
                    if ((index[k] + 1) % N != index[n] || NavMesh.Raycast(at[k], at[n], out _, masks[m])) breaks.Add(k);
                }
                if (breaks.Count < 2) continue;
                foreach (int k in breaks)
                {
                    Vector3 a = at[k], b = at[(k + 1) % at.Count];
                    float d = Way(new Vector2(a.x, a.z), new Vector2(b.x, b.z), masks[m], 0.3f);
                    measured++;
                    if (d < 0f || d > Loop * 2f * Mathf.PI) cut++;
                    if (nicks.Length < 700) nicks += $" {p.ToString("0")}/{m}: {(b - a).magnitude:0.0} m apart, {(d < 0f ? "no way" : $"way {d:0.0} m")};";
                }
            }
            if (measured == 0) { cut++; nicks += $" {p.ToString("0")}: nothing measured;"; }
        }

        string marched;
        /// <summary>All sent to the goal; there = within 9 m of it (by distance, never by "no path"). Ends when all are, or at the limit.</summary>
        IEnumerator March(List<Unit> men, Vector2 goal, float limit)
        {
            world.CmdMove(men, goal, false);
            float t0 = world.time, last = t0;
            var stood = new Dictionary<Unit, float>();
            var was = new Dictionary<Unit, Vector2>();
            foreach (var u in men) { stood[u] = 0f; was[u] = u.pos; }
            float worst = 0f, took = -1f;
            while (world != null && world.time - t0 < limit)
            {
                yield return null;
                foreach (var u in men) if (Unit.Live(u)) u.hp = u.MaxHp;   // a camp or a tower on the way kills nobody: the way is what is tested
                float dt = world.time - last;
                if (dt < 0.5f) continue;
                last = world.time;
                int near = 0;
                foreach (var u in men)
                {
                    if (!Unit.Live(u)) continue;
                    if (u.Dist(goal) < 9f) { near++; continue; }
                    stood[u] = (u.pos - was[u]).magnitude < 0.15f * dt ? stood[u] + dt : 0f;
                    worst = Mathf.Max(worst, stood[u]);
                    was[u] = u.pos;
                }
                if (near == men.Count) { took = world.time - t0; break; }
            }
            int there = 0, dropped = 0, lost = 0;
            foreach (var u in men) if (!Unit.Live(u)) lost++; else if (u.Dist(goal) < 9f) there++; else if (u.order == Order.Idle) dropped++;
            marched = $"{there} of {men.Count} there{(took >= 0f ? $" in {took:0} s" : $" after {limit:0} s")}, longest stand {worst:0.0} s, order dropped short {dropped}, killed {lost}";
        }

        List<Unit> Company(Vector2 at)
        {
            var men = new List<Unit>();
            for (int i = 0; i < 11; i++)
            {
                Vector2 p = world.NearestReachable(at, at + new Vector2((i % 4 - 1.5f) * 2.4f, (i / 4 - 1f) * 2.4f));
                men.Add(Put(i < 8 ? UnitType.Trooper : UnitType.Mauler, 0, p, true));
            }
            return men;
        }

        IEnumerator Start()
        {
            yield return EnsureMatch();
            if (!Ready) { report = "no match running"; yield break; }
            HoldStatics();
            report = "running: the hole";
            var rng = new System.Random(2112);
            var sb = new StringBuilder();
            int fails = 0;

            // The wall's field first: a real hospital there gives the carve everything after is judged with.
            const float Apart = 9.52f;   // hospital 4.2 + Garrison 4.3 + CanPlace's 1, and a hair
            Vector2 at = default, dir = default, side = default;
            bool field = false;
            for (int k = 0; k < 300 && !field; k++)
            {
                if (!FindField(rng, out at, out dir)) continue;
                side = new Vector2(-dir.y, dir.x);
                field = world.CanPlace(UnitType.FieldHospital, at) && world.CanPlace(UnitType.Garrison, at + side * Apart) && world.CanPlace(UnitType.Garrison, at - side * Apart) &&
                        Way(at - dir * 14f, at + dir * 14f) is float open && open > 0f && open < 32f;
            }
            if (!field) { report = "no open field for the wall"; yield break; }
            var tent = Put(UnitType.FieldHospital, 0, at, true);
            yield return Settle();
            var like = tent.GetComponent<NavMeshObstacle>();
            float carve = like.radius;   // read now: this tent is struck before the sweep
            float holeMin = 99f, holeMax = 0f;
            for (int i = 0; i < 24; i++)
                for (float r = 0.5f; r < 9f; r += 0.05f)
                    if (world.Walkable(at + Dir(i * Mathf.PI / 12f) * r, 0.03f)) { holeMin = Mathf.Min(holeMin, r); holeMax = Mathf.Max(holeMax, r); break; }
            sb.Append($"map {map.seed}; carve {like.radius:0.00} m, hole in the NavMesh {holeMin:0.00}-{holeMax:0.00} m from the middle\n");

            // 3a. The wall, the tent first and the Garrisons after it.
            bool c1 = world.CanPlace(UnitType.Garrison, at + side * Apart), c2 = world.CanPlace(UnitType.Garrison, at - side * Apart);
            var g1 = Put(UnitType.Garrison, 0, at + side * Apart, true);
            var g2 = Put(UnitType.Garrison, 0, at - side * Apart, true);
            Bar(at + side * Apart, side, 60f);
            Bar(at - side * Apart, -side, 60f);
            yield return Settle();
            float w1 = Way(at - dir * 14f, at + dir * 14f);
            bool ok = !(c1 && c2) || (w1 > 0f && w1 < 28f + Longer);
            if (!ok) fails++;
            string wall = $"{(ok ? "ok  " : "FAIL")} wall, tent first: Garrisons beside it {(c1 && c2 ? "allowed" : "refused")}, way through {(w1 < 0f ? "none" : $"{w1:0} m")}\n";
            report = "running: the wall's march";
            var men = Company(at - dir * 16f);
            yield return Settle();
            yield return March(men, at + dir * 16f, 60f);
            if (incomplete != null) yield break;
            ok = marched.StartsWith("11 of 11"); if (!ok) fails++;
            wall += $"{(ok ? "ok  " : "FAIL")} through the wall by the tent: {marched}\n";
            // 3b. The Garrisons first, the tent into the gap (dismantled, asked again).
            Remove(tent);
            yield return Wait(4f);
            if (incomplete != null) yield break;
            bool c3 = world.CanPlace(UnitType.FieldHospital, at, -1, true);
            if (c3) { tent = Put(UnitType.FieldHospital, 0, at, true); yield return Settle(); }
            float w2 = Way(at - dir * 14f, at + dir * 14f);
            ok = !c3 || (w2 > 0f && w2 < 28f + Longer);
            if (!ok) fails++;
            wall += $"{(ok ? "ok  " : "FAIL")} wall, Garrisons first: hospital in the gap {(c3 ? "allowed" : "refused")}, way through {(w2 < 0f ? "none" : $"{w2:0} m")}\n";
            Remove(tent); Remove(g1); Remove(g2);
            foreach (var g in props) if (g != null) Destroy(g);
            props.Clear();
            yield return Wait(4f);
            if (incomplete != null) yield break;

            // 1. Every place on the map that takes one with blocked ground on two or more sides, for each kind of walker.
            report = "running: the sweep";
            var masks = new[] { GameWorld.GroundAreas, GameWorld.FootAreas, NavMesh.AllAreas & ~(1 << MapGenerator.SanctuaryArea) };   // Unit.Init's
            var pinches = new List<Vector2>();
            var all = new List<Vector2>();
            int fits = 0;
            for (float x = 6f; x < world.MapSize - 6f; x += 3f)
            {
                for (float z = 6f; z < world.MapSize - 6f; z += 3f)
                {
                    var p = new Vector2(x, z);
                    if (!world.CanPlace(UnitType.FieldHospital, p)) continue;
                    fits++; all.Add(p);
                    foreach (int m in masks) if (OpenSides(world, p, m).Count >= 2) { pinches.Add(p); break; }
                }
                yield return null;
            }
            var stamp = new GameObject("LanesStamp").AddComponent<NavMeshObstacle>();
            props.Add(stamp.gameObject);
            stamp.enabled = false;
            stamp.shape = NavMeshObstacleShape.Capsule; stamp.radius = carve; stamp.height = 4f; stamp.center = new Vector3(0f, 2f, 0f);
            stamp.carving = true; stamp.carveOnlyStationary = false;
            int noWay = 0, nearBase = 0, ways = 0, split = 0, cut = 0, closedN = 0;
            string nicks = "";
            var closedBy = new int[3];
            var waysBy = new int[3];
            float worst = 0f, sumMore = 0f;
            Vector2 worstAt = default, wa = default, wb = default, ka = default, kb = default;
            bool known = false;
            string first = null;
            for (int i = 0; i < pinches.Count; i++)
            {
                report = $"running: pinch {i + 1} of {pinches.Count}";
                var p = pinches[i];
                var pts = new List<Vector2>[3];
                var before = new List<float>[3];
                for (int m = 0; m < 3; m++)
                {
                    pts[m] = new List<Vector2>(); before[m] = new List<float>();
                    foreach (float a in OpenSides(world, p, masks[m])) pts[m].Add(p + Dir(a) * Ring);
                    for (int k = 0; k < pts[m].Count; k++) before[m].Add(Way(pts[m][k], pts[m][(k + 1) % pts[m].Count], masks[m], 0.5f));
                }
                stamp.transform.position = map.Ground(p);
                stamp.enabled = true;
                yield return Settle();
                bool none = false, any = false;
                for (int m = 0; m < 3; m++)
                {
                    bool shut = false;
                    int n = pts[m].Count;
                    for (int k = 0; k < n && n > 1 && (n > 2 || k == 0); k++)
                    {
                        if (before[m][k] < 0f) continue;
                        ways++; waysBy[m]++;
                        float after = Way(pts[m][k], pts[m][(k + 1) % n], masks[m], 0.5f);
                        float more = after < 0f ? 999f : after - before[m][k];
                        if (after >= 0f) sumMore += more;
                        if (more > Longer) shut = true;
                        if (after < 0f) none = true;
                        if (m > 0) continue;   // the march is of Troopers and Maulers together: over ground all walk
                        if (map.seed == 1001 && (p - Known1001).magnitude < 0.5f && !known) { known = true; ka = pts[m][k]; kb = pts[m][(k + 1) % n]; }
                        if (more > worst) { worst = more; worstAt = p; wa = pts[m][k]; wb = pts[m][(k + 1) % n]; }
                    }
                    if (shut) { closedBy[m]++; any = true; }
                }
                if (any) { closedN++; first ??= p.ToString("0"); if (world.NearOwnWorks(0, p) || world.NearOwnWorks(1, p)) nearBase++; }
                if (none) noWay++;
                Nicked(p, masks, ref split, ref cut, ref nicks);
                stamp.enabled = false;
                yield return Settle();
            }
            // The loop each of the other places is judged on, with the hole cut: a neighbour built later leans on it being whole.
            var pinched = new HashSet<Vector2>(pinches);
            stamp.enabled = true;
            for (int i = 0; i < all.Count; i++)
            {
                if (pinched.Contains(all[i])) continue;
                report = $"running: loop {i + 1} of {all.Count}";
                stamp.transform.position = map.Ground(all[i]);
                yield return Settle();
                Nicked(all[i], masks, ref split, ref cut, ref nicks);
            }
            stamp.enabled = false;
            yield return Settle();
            if (closedN > 0) fails++;
            if (cut > 0) fails++;
            if (ways > 0 && worst <= 0.01f) incomplete = "the stamp carved nothing";
            sb.Append($"{(closedN == 0 ? "ok  " : "FAIL")} sweep: {fits} places take a hospital, {pinches.Count} of them between blocked ground ({waysBy[0]} / {waysBy[1]} / {waysBy[2]} ways measured on the ground, for soldiers, for Maulers): it closes {closedN} " +
                      $"(for all on the ground {closedBy[0]}, for soldiers {closedBy[1]}, for Maulers {closedBy[2]}; {noWay} with no way left, {nearBase} within reach of a start base{(first != null ? ", first at " + first : "")}), " +
                      $"ways left {(ways > 0 ? sumMore / ways : 0f):0.0} m longer on average (0.0: the stamp did not carve), worst {(worst > 900f ? "no way" : $"+{worst:0} m")} at {worstAt}\n");
            sb.Append($"{(cut == 0 ? "ok  " : "FAIL")} with the tent's hole cut, the loop it is judged on is in pieces at {split} of {all.Count} places, a piece of it cut off {cut} times{(nicks != "" ? $" (place/walker, way between the pieces:{nicks})" : "")}\n");
            sb.Append(wall);

            // On map 1001 always the lane that stranded three Maulers before the fix, so the marches compare.
            if (map.seed == 1001)
            {
                if (known) { worstAt = Known1001; wa = ka; wb = kb; worst = Mathf.Max(worst, 2.1f); }
                else sb.Append($"     the lane that stranded Maulers, {Known1001}: takes no hospital now ({world.CanPlace(UnitType.FieldHospital, Known1001)})\n");
            }

            // 2. The march across the worst.
            if (worst > 2f)
            {
                report = "running: the lane's march";
                Vector2 A = world.NearestReachable(wa, worstAt + (wa - worstAt).normalized * 14f), B = world.NearestReachable(wb, worstAt + (wb - worstAt).normalized * 14f);
                foreach (var u in men) if (Unit.Live(u)) u.agent.Warp(map.Ground(world.NearestReachable(A, A + new Vector2((u.id % 4 - 1.5f) * 2f, (u.id / 4 % 3 - 1f) * 2f))));
                yield return Settle();
                yield return March(men, B, 60f);
                if (incomplete != null) yield break;
                sb.Append($"     lane at {worstAt}, no hospital: {marched}\n");
                yield return March(men, A, 60f);
                if (incomplete != null) yield break;
                var h = Put(UnitType.FieldHospital, 0, worstAt, true);
                yield return Settle();
                yield return March(men, B, 60f);
                if (incomplete != null) yield break;
                ok = marched.StartsWith("11 of 11"); if (!ok) fails++;
                sb.Append($"{(ok ? "ok  " : "FAIL")} lane, a hospital in it: {marched}\n");
            }
            report = (fails == 0 ? "PASS" : $"FAIL {fails}") + " Lanes: " + sb;
            ClearSpawned();
            ReleaseStatics();
        }
    }

    public sealed class WoundFieldTrial : BugTrial
    {
        int[] before;
        int badTargets, mendedSeen, deaths;
        float mendedHp;

        static int[] Snap(GameWorld w) => new[] { w.Wounded, w.KilledOutright, w.BledOut, w.FinishedWounded, w.Crawled, w.AidsBegun,
            w.DragsTaken, w.DragsDone, w.MendedBack, w.CelebrantTends, w.CelebrantTendsEnemy, w.CelebrantDragsDone, w.CelebrantHits, w.CelebrantsFell };

        internal static string Counters(GameWorld w, int[] from)
        {
            var n = Snap(w);
            if (from != null) for (int i = 0; i < n.Length; i++) n[i] -= from[i];
            int lethal = n[0] + n[1];
            return $"lethal hits on soldiers {lethal}: wounded {n[0]} ({(lethal > 0 ? 100f * n[0] / lethal : 0f):0}%, target 35-45), outright {n[1]}; " +
                   $"bled out {n[2]}, finished {n[3]}, crawled {n[4]}; comrades: aids {n[5]}, took hold {n[6]}, brought in {n[7]}; mended back {n[8]}; " +
                   $"celebrants: tends {n[9]} (enemy {n[10]}), brought in {n[11]}, hits {n[12]}, fell {n[13]}; out now {CelebrantsOut(w)}, wounded lying now {w.WoundedNow.Count}, hospitals {w.Hospitals.Count}; " +
                   $"fetches ended (match so far): gone {w.AidEnds[0]}, new order {w.AidEnds[1]}, fire {w.AidEnds[2]}, no hospital {w.AidEnds[3]}, stuck {w.AidEnds[4]}, handed over {w.AidEnds[5]}, struck {w.AidEnds[6]}, deserted {w.AidEnds[7]}";
        }

        static int CelebrantsOut(GameWorld w)
        {
            int k = 0;
            foreach (var c in w.celebrants) if (c.Out && !c.atCamp) k++;
            return k;
        }

        IEnumerator Start()
        {
            yield return EnsureMatch();
            if (!Ready) { report = "no match running"; yield break; }
            if (GameWorld.LegacyWounds) { report = "LegacyWounds is on: nothing to measure"; yield break; }
            HoldStatics();
            var rng = new System.Random(2511);
            report = "running: placing";
            // Far from both bases: with the Commanders held, a squad on attack-move razed the undefended base nearest
            // its field and ended the match at 62 s (2026-11-25).
            Vector2 at = default, dir = default;
            bool fieldA = false;
            for (int k = 0; k < 40 && !fieldA; k++)
                if (FindField(rng, out at, out dir) && (at - map.StartPos(0)).magnitude > 95f && (at - map.StartPos(1)).magnitude > 95f) fieldA = true;
            if (!fieldA) { report = "no open field found 95 m from both bases"; yield break; }
            Vector2 side = new Vector2(-dir.y, dir.x);
            // A hospital behind each line (forward hospitals: the drags are short enough to watch).
            var hosp = new Unit[2];
            for (int t = 0; t < 2; t++)
            {
                Vector2 back = t == 0 ? -dir : dir;
                for (int k = 0; k < 120 && hosp[t] == null; k++)
                {
                    float a = k * 0.5236f, r = 4f + (k / 12) * 3f;   // a spiral round the point 32 m behind the line
                    Vector2 p = at + back * 32f + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * r;
                    if (world.CanPlace(UnitType.FieldHospital, p)) hosp[t] = Put(UnitType.FieldHospital, t, p, true);
                }
            }
            if (hosp[0] == null || hosp[1] == null) { report = "no room for the two hospitals"; yield break; }
            var men = new List<Unit>[] { new List<Unit>(), new List<Unit>() };
            for (int t = 0; t < 2; t++)
                for (int i = 0; i < 8; i++)
                {
                    Vector2 p = at + (t == 0 ? -dir : dir) * (14f + (i / 4) * 2f) + side * ((i % 4) - 1.5f) * 2f;
                    men[t].Add(Put(UnitType.Trooper, t, p, true));
                }
            yield return null;
            yield return null;
            before = Snap(world);
            ListenWhileHeld(e =>
            {
                if (e.kind == GameEventKind.Mended && e.unit != null) { mendedSeen++; mendedHp += e.unit.hp / Mathf.Max(1f, e.unit.MaxHp); }
                if (e.kind == GameEventKind.Death && e.unit != null && e.unit.def.bodyRadius > 0f) deaths++;
            });
            world.CmdMove(men[0], at + dir * 20f, true);
            world.CmdMove(men[1], at - dir * 20f, true);
            float until = world.time + 210f;
            bool askedAttack = false;
            Unit tester = null;
            string attackLine = "attack order on a hospital: not tried (no man of side 0 standing at 150 s)";
            while (world.time < until)
            {
                if (!ReferenceEquals(GameWorld.Instance, world)) { incomplete = "the world was replaced"; break; }
                foreach (var u in world.units)
                    if (Unit.Live(u) && Unit.Live(u.target) && (u.target.wounded || u.target.Spared)) badTargets++;
                if (!askedAttack && world.time > until - 60f)
                {
                    askedAttack = true;
                    foreach (var u in men[0]) if (Unit.Live(u) && !u.wounded && u.aiding == null) { tester = u; break; }
                    if (tester != null && Unit.Live(hosp[1])) world.CmdAttack(new List<Unit> { tester }, hosp[1]);
                }
                if (askedAttack && tester != null && attackLine.StartsWith("attack order on a hospital: not"))
                    attackLine = $"attack order on a hospital: {(Unit.Live(tester) && tester.target == hosp[1] ? "TAKEN (fault)" : "refused")}";
                report = $"running: {until - world.time:0} s left; {Counters(world, before)}";
                yield return null;
            }
            var sb = new StringBuilder();
            sb.AppendLine($"WoundField: 8 v 8 Troopers, hospitals {(hosp[0].pos - at).magnitude:0} m behind each line, 210 s at 3x");
            sb.AppendLine(Counters(world, before));
            sb.AppendLine($"mended stood at {(mendedSeen > 0 ? mendedHp / mendedSeen : 0f):0.00} of their health (target 0.50); soldiers' deaths {deaths}");
            sb.AppendLine($"frames a unit held a wounded man or a hospital as its target: {badTargets} (target 0)");
            sb.AppendLine(attackLine);
            int left0 = 0, left1 = 0, w0 = 0, w1 = 0;
            foreach (var u in men[0]) if (Unit.Live(u)) { if (u.wounded) w0++; else left0++; }
            foreach (var u in men[1]) if (Unit.Live(u)) { if (u.wounded) w1++; else left1++; }
            sb.AppendLine($"standing at the end {left0} / {left1}, wounded still {w0} / {w1}, hospitals standing {(Unit.Live(hosp[0]) ? 1 : 0)} / {(Unit.Live(hosp[1]) ? 1 : 0)}");
            ClearSpawned();
            yield return null;

            // Part B, staged: three of six idle Troopers struck down 18 m from their hospital, no enemy near, and a
            // lone man 35 m off to the side, out of his comrades' reach (the celebrants' to fetch).
            report = "running: part B";
            Vector2 at2 = default, dir2 = default;
            bool found = false;
            for (int k = 0; k < 30 && !found; k++)
                if (FindField(rng, out at2, out dir2) && (at2 - at).magnitude > 80f &&
                    (at2 - map.StartPos(0)).magnitude > 95f && (at2 - map.StartPos(1)).magnitude > 95f) found = true;
            if (!found) { sb.Append("part B: no second field"); report = sb.ToString(); yield break; }
            Vector2 side2 = new Vector2(-dir2.y, dir2.x);
            Unit hb = null;
            for (int k = 0; k < 120 && hb == null; k++)
            {
                float a = k * 0.5236f, r = 6f + (k / 12) * 3.5f;   // a spiral out to ~40 m, twelve bearings a turn
                Vector2 p = at2 + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * r;
                if (world.CanPlace(UnitType.FieldHospital, p)) hb = Put(UnitType.FieldHospital, 0, p, true);
            }
            if (hb == null) { sb.Append("part B: no room for the hospital"); report = sb.ToString(); yield break; }
            var crew = new List<Unit>();
            Vector2 off = (at2 - hb.pos).sqrMagnitude > 1f ? (at2 - hb.pos).normalized : dir2;
            Vector2 crewAt = world.NearestReachable(hb.pos, hb.pos + off * 16f);
            for (int i = 0; i < 6; i++) crew.Add(Put(UnitType.Trooper, 0, crewAt + new Vector2(-off.y, off.x) * (i - 2.5f) * 2f, true));
            var lone = Put(UnitType.Trooper, 0, world.NearestReachable(hb.pos, crewAt + new Vector2(-off.y, off.x) * 35f), true);
            yield return null;
            yield return null;
            var b0 = Snap(world);
            mendedSeen = 0; mendedHp = 0f;
            var struck = new List<Unit> { crew[0], crew[2], crew[4], lone };
            int forced = 0;
            for (int i = 0; i < struck.Count; i++) if (world.WoundForTrial(struck[i], i == 3 ? 400f : 150f)) forced++;
            float until2 = world.time + 200f;
            while (world.time < until2)
            {
                if (!ReferenceEquals(GameWorld.Instance, world)) { incomplete = "the world was replaced in part B"; break; }
                foreach (var u in world.units)
                    if (Unit.Live(u) && Unit.Live(u.target) && (u.target.wounded || u.target.Spared)) badTargets++;
                int open = 0;
                foreach (var u in struck) if (Unit.Live(u) && u.wounded) open++;
                report = $"running: part B, {until2 - world.time:0} s left, {open} still down; {Counters(world, b0)}";
                if (open == 0) break;
                yield return null;
            }
            sb.AppendLine($"part B (struck down by trial: {forced} of 4; 3 among 6 idle comrades 12 m before their hospital, 1 alone 35 m aside): {Counters(world, b0)}");
            var fates = new StringBuilder();
            foreach (var u in struck)
                fates.Append(!Unit.Live(u) ? "dead " : u.wounded ? $"{u.woundStage.ToString().ToLowerInvariant()} " : $"mended({u.hp / Mathf.Max(1f, u.MaxHp):0.00}) ");
            sb.AppendLine($"  their fates: {fates}(target: the three mended at 0.50; the lone man brought in by a celebrant or crawled)");
            sb.Append($"  frames a unit held a wounded man or a hospital as its target, both parts: {badTargets} (target 0)");
            report = sb.ToString();
        }
    }
}
