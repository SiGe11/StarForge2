// AllyTrials.cs -- matches of three and four sides (docs/alliances-design.md, 8.2; backlog 32). The menu offers two sides
// until a later build, so each trial loads the scene, hands its own rules to GameBootstrap.trialRules and puts the bases of
// sides 2 and 3 down itself (nothing else does yet), in MatchStarted: before the first tick, so before the first win check.
// Every staff is quiet (Commander.Suspended). Play mode, polled:
//   Tools/editor.sh call StarForge.EditorTools.AllyTrials.Sides   then   wait StarForge.EditorTools.AllyTrials.SidesReport
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using StarForge.Game;
using StarForge.Sim;
using StarForge.World;
using Unity.Scripting.LifecycleManagement;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace StarForge.EditorTools
{
    public static class AllyTrials
    {
        /// <summary>Four sides, each alone: every pair of them sees, aims at, shoots and hurts the other within 15 s; a side 2
        /// Digger's ore is side 2's; the ore stays neutral and nobody aims at it; the last side up wins and the others lose.</summary>
        public static string Sides() => Stage<AllySides>("Sides");
        public static string SidesReport() => Report<AllySides>();

        /// <summary>Sides 0 and 2 together, 1 and 3 each alone: what one ally sees the other does, in the fog's grid (every
        /// cell) and by Sees, and nobody else; when the seer is gone both lose it.</summary>
        public static string Sight() => Stage<AllySight>("Sight");
        public static string SightReport() => Report<AllySight>();

        /// <summary>Two armies in each other's reach. Allied: 300 s, 0 shots and 0 targets; then a foe comes between them and
        /// both shoot, at him alone. Not allied (the control): they shoot within 10 s; a truce stops it in 2 s, its end
        /// starts it again.</summary>
        public static string NoHostile() => Stage<AllyNoHostile>("NoHostile");
        public static string NoHostileReport() => Report<AllyNoHostile>();

        /// <summary>A side without a base fights on while its ally stands, and the match ends by pact: seven matches.</summary>
        public static string Fallen() => Stage<AllyFallen>("Fallen");
        public static string FallenReport() => Report<AllyFallen>();

        /// <summary>The same on the field for four, sides 2 and 3 at their own starts: the fog, sight and unit grids of a 320 m map.</summary>
        public static string SightFour()
        {
            AllyTrial.On = MapLayout.Four;
            var s = Stage<AllySight>("Sight");
            if (!s.StartsWith("staging")) AllyTrial.On = null;
            return s;
        }

        /// <summary>The generator alone, 200 maps a layout (no NavMesh: BugTrials.MapSweepThree and Four bake it): every outcrop
        /// has its own twin through the centre, home ore its whole ring, every place is joined on the ground with its rocks and
        /// trees; how fair the ore is, and what the fair draw makes of it.</summary>
        public static string Rings() => Stage<AllyRings>("Rings");
        public static string RingsReport() => AllyRings.Last ?? Report<AllyRings>();

        static string Stage<T>(string name) where T : AllyTrial
        {
            if (!EditorApplication.isPlaying) return "not playing";
            if (typeof(T) == typeof(AllyRings)) AllyRings.Last = null;
            var old = Object.FindAnyObjectByType<T>();
            // Put back now: Destroy waits, and the new one's Awake would keep the old one's field as the user's.
            if (old != null) { old.PutBack(); Object.Destroy(old.gameObject); }
            new GameObject("Ally" + name).AddComponent<T>();
            return $"staging; call {name}Report in about a minute";
        }

        static string Report<T>() where T : AllyTrial
        {
            var r = Object.FindAnyObjectByType<T>();
            return r == null ? "no trial running" : r.report;
        }
    }

    /// <summary>The start of a match of any pacts, and the counting of what passed.</summary>
    public abstract class AllyTrial : BugTrial
    {
        protected GameBootstrap boot;
        protected System.Random rng;
        protected readonly StringBuilder sb = new StringBuilder();
        protected int failed, checks, ends;
        /// <summary>The Foundry each of sides 2 and 3 was given; null for a side left without one.</summary>
        protected readonly Unit[] foundry = new Unit[GameWorld.MaxSides];
        readonly List<Vector2> taken = new List<Vector2>();
        int errors; string firstError;
        bool saved, wasSpectate, wasMemory; uint wasMap; MapLayout wasLayout;
        /// <summary>The field of the next trial staged; the 1 v 1 one if none is set.</summary>
        internal static MapLayout On;
        MapLayout layout;

        void Awake()
        {
            DontDestroyOnLoad(gameObject);
            rng = new System.Random(20261223);
            wasSpectate = MatchSettings.spectate; wasMemory = MatchSettings.aiMemory; wasMap = MatchSettings.mapSeed;
            wasLayout = MatchSettings.mapLayout; layout = On ?? MapLayout.Pair; On = null;
            saved = true;
            Application.logMessageReceived += OnLog;
        }

        void OnLog(string m, string stack, LogType type)
        {
            if (type != LogType.Exception && type != LogType.Error && type != LogType.Assert) return;
            errors++;
            firstError ??= (m.Length > 160 ? m.Substring(0, 160) : m) + " @ " + (stack.Split('\n').FirstOrDefault(l => l.Contains("StarForge")) ?? "").Trim();
        }

        protected override void OnDestroy()
        {
            base.OnDestroy();
            Application.logMessageReceived -= OnLog;
            PutBack();
        }

        /// <summary>The match settings as this trial found them, once.</summary>
        internal void PutBack()
        {
            if (!saved) return;
            saved = false;
            MatchSettings.spectate = wasSpectate; MatchSettings.aiMemory = wasMemory; MatchSettings.mapSeed = wasMap;
            MatchSettings.mapLayout = wasLayout;
        }

        protected void C(bool ok, string what)
        {
            checks++;
            if (!ok) failed++;
            sb.AppendLine((ok ? "ok   " : "FAIL ") + what);
        }

        /// <summary>The report, and a fresh menu: a trial after this one starts its match in the scene it finds, and what this one's
        /// third and fourth sides left there belongs to nobody in a 1 v 1.</summary>
        protected void Done(string name)
        {
            C(errors == 0, $"{errors} errors and exceptions logged" + (errors > 0 ? $", the first: {firstError}" : ""));
            ReleaseStatics();
            ListenWhileHeld(null);
            spawned.Clear();
            PutBack();   // before the load: the menu's map is the next trial's field
            SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
            report = $"{(failed == 0 ? "PASS" : "FAIL")} {name}: {checks - failed} of {checks} checks\n{sb}";
        }

        /// <summary>A fresh scene (seed 1000's map) and a match on it: one number a side, the side it fights beside or -1.
        /// <paramref name="bare"/>: a side given no Foundry here (2 or 3).</summary>
        protected IEnumerator Match(string what, int[] pacts, float scale = 4f, int bare = -1)
        {
            report = "staging: " + what;
            ListenWhileHeld(null);
            spawned.Clear(); taken.Clear();
            System.Array.Clear(foundry, 0, foundry.Length);
            MatchSettings.mapLayout = layout;
            MatchSettings.mapSeed = 1000; MatchSettings.spectate = false; MatchSettings.aiMemory = false; MatchSettings.skipMenu = false;
            Time.timeScale = 1f;
            var before = GameWorld.Instance;
            SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
            float until = Time.realtimeSinceStartup + 60f;
            do { yield return null; boot = GameBootstrap.Instance; world = GameWorld.Instance; map = MapInfo.Instance; }
            while ((boot == null || world == null || map == null || ReferenceEquals(world, before)) && Time.realtimeSinceStartup < until);
            yield return null; yield return null;
            if (boot == null || world == null || boot.State != MatchState.Menu) { incomplete = $"no menu after the scene load ({what})"; yield break; }
            var rules = new MatchRules();
            for (int t = 0; t < pacts.Length; t++)
            {
                var s = t < 2 ? rules.Side(t) : rules.AddSide();
                s.pact = pacts[t];
            }
            boot.trialRules = rules;
            ends = 0;
            boot.MatchEnded += _ => ends++;
            void Place()
            {
                for (int t = 2; t < pacts.Length; t++)
                {
                    if (t == bare) continue;
                    Vector2 at = map.StartPos(t);
                    if (t >= map.startLocations.Length && !FoundrySpot(out at)) { incomplete = "no place for a Foundry"; return; }
                    foundry[t] = world.Spawn(UnitType.Foundry, t, at, true, 0f);
                }
            }
            boot.MatchStarted += Place;
            boot.StartMatch();
            boot.MatchStarted -= Place;
            HoldStatics();
            Time.timeScale = scale;
            yield return Wait(1f);
        }

        /// <summary>By an outcrop away from every base, so its side has ore to mine.</summary>
        bool FoundrySpot(out Vector2 at)
        {
            foreach (var n in world.units.Where(u => Unit.Live(u) && u.Type == UnitType.Ore).OrderBy(_ => rng.Next()).ToList())
                for (int k = 0; k < 24; k++)
                {
                    float a = k * Mathf.PI / 12f;
                    at = n.pos + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * 14f;
                    if (!Clear(at, 60f) || !map.InBounds(at, 25f) || !world.CanPlace(UnitType.Foundry, at)) continue;
                    if (!world.Reaches(map.StartPos(0), world.NearestReachable(map.StartPos(0), at))) continue;
                    taken.Add(at);
                    return true;
                }
            at = default;
            return false;
        }

        bool Clear(Vector2 at, float far) =>
            map.BaseDistance(at) >= far && taken.All(o => (o - at).magnitude >= far);

        /// <summary>Open ground no other fight or base is near.</summary>
        protected bool Field(out Vector2 at, out Vector2 dir, float far = 55f)
        {
            for (int i = 0; i < 60; i++)
                if (FindField(rng, out at, out dir) && Clear(at, far)) { taken.Add(at); return true; }
            at = dir = default;
            return false;
        }

        protected List<Unit> Works(int team) =>
            world.units.Where(u => Unit.Live(u) && u.team == team && (u.def.building || u.def.builder)).ToList();

        /// <summary>Everything that keeps these sides in the match, gone in one frame: between two win checks.</summary>
        protected void Raze(params int[] teams)
        {
            foreach (int t in teams) foreach (var u in Works(t)) Remove(u);
        }

        protected string Sees4(Unit u) => string.Join("", Enumerable.Range(0, world.SideCount).Select(t => world.Sees(t, u) ? "1" : "0"));
    }

    public sealed class AllySides : AllyTrial
    {
        /// <summary>Whose kill a loss is among several foes: the hand's, else the last foe's to hurt him, else nobody's.</summary>
        void Hands()
        {
            if (!Field(out var at, out _, 30f)) { C(false, "no field for the kills"); return; }
            string Killed(string how, System.Action<Unit> blow, string want)
            {
                var u = Put(UnitType.Mauler, 0, at);
                var was = world.factions.Select(x => x.killed).ToArray();
                blow(u);
                string got = u.dying ? string.Join("", world.factions.Select((x, i) => x.killed - was[i])) : "alive";
                C(got == want, $"{how}: kills {got} ({want})");
                return got;
            }
            var one = Put(UnitType.Skimmer, 1, at + new Vector2(6f, 0f)); var three = Put(UnitType.Skimmer, 3, at + new Vector2(-6f, 0f));
            Killed("side 3's hand", u => world.Damage(u, 1e6f, at, three), "0001");
            Killed("hurt by 3, then by 1, dead by no hand", u => { world.Damage(u, 5f, at, three); world.Damage(u, 5f, at, one); world.Damage(u, 1e6f, at, null); }, "0100");
            Killed("dead by no hand, never hurt", u => world.Damage(u, 1e6f, at, null), "0000");
            Remove(one); Remove(three);
        }

        sealed class Duel { public int a, b; public Unit ua, ub; public bool aSaw, bSaw, aAimed, bAimed, aShot, bShot, aHurt, bHurt; public bool Done => aSaw && bSaw && aAimed && bAimed && aShot && bShot && (aHurt || bHurt); }

        IEnumerator Start()
        {
            yield return Match("four sides, each alone", new[] { -1, -1, -1, -1 });
            if (incomplete != null) { report = sb.ToString(); yield break; }
            C(world.SideCount == 4 && world.Pacts.Length == 4, $"{world.SideCount} sides in {world.Pacts.Length} pacts (4, 4)");
            C(world.winner == -1, $"nobody has won at the start (winner {world.winner})");
            var ore = world.units.Where(u => Unit.Live(u) && u.Type == UnitType.Ore).ToList();
            C(ore.Count > 0 && ore.All(u => u.team == GameWorld.Neutral && !world.IsSide(u.team)), $"{ore.Count} outcrops, all neutral ({GameWorld.Neutral}) and no side's");
            C(ore.All(u => Enumerable.Range(0, 4).All(t => !world.AtWar(t, u.team) && !world.Allied(t, u.team))), "neutral: at war with nobody, allied with nobody");

            // Side 2's own economy: two Diggers at its Foundry (the guild works by itself).
            for (int i = 0; i < 2; i++) world.Spawn(UnitType.Worker, 2, world.NearestReachable(foundry[2].pos + Vector2.right * 6f, foundry[2].pos + new Vector2(6f, i * 2f)));
            int ore2 = world.factions[2].ore, ore3 = world.factions[3].ore;

            var duels = new List<Duel>();
            for (int a = 0; a < 4; a++)
                for (int b = a + 1; b < 4; b++)
                {
                    if (!Field(out var at, out var dir, 45f)) { C(false, $"no field for {a} against {b}"); continue; }
                    duels.Add(new Duel { a = a, b = b, ua = Put(UnitType.Trooper, a, at - dir * 6f), ub = Put(UnitType.Trooper, b, at + dir * 6f) });
                }
            int neutralAims = 0;
            ListenWhileHeld(e =>
            {
                if (e.kind != GameEventKind.Fire || e.unit == null) return;
                foreach (var d in duels)
                {
                    if (e.unit == d.ua && d.ua.target == d.ub) d.aShot = true;
                    if (e.unit == d.ub && d.ub.target == d.ua) d.bShot = true;
                }
            });
            float t0 = world.time;
            while (world.time - t0 < 15f && duels.Any(d => !d.Done))
            {
                report = $"running: the pairs, {world.time - t0:0} s";
                foreach (var d in duels)
                {
                    if (d.ua != null && d.ub != null)
                    {
                        d.aSaw |= world.Sees(d.a, d.ub); d.bSaw |= world.Sees(d.b, d.ua);
                        d.aAimed |= d.ua.target == d.ub; d.bAimed |= d.ub.target == d.ua;
                    }
                    d.aHurt |= d.ua == null || d.ua.hp < d.ua.MaxHp; d.bHurt |= d.ub == null || d.ub.hp < d.ub.MaxHp;
                }
                foreach (var u in world.units) if (Unit.Live(u) && Unit.Live(u.target) && u.target.def.neutral && u.order != Order.Harvest && !u.def.harvester) neutralAims++;
                yield return null;
            }
            foreach (var d in duels)
                C(d.Done, $"{d.a} against {d.b}: saw {d.aSaw}/{d.bSaw}, aimed {d.aAimed}/{d.bAimed}, shot {d.aShot}/{d.bShot}, hurt {d.aHurt}/{d.bHurt}");
            C(neutralAims == 0, $"nobody aimed at a neutral ({neutralAims})");

            Hands();

            while (world.time - t0 < 120f && world.factions[2].ore <= ore2) { report = $"running: side 2's Diggers, {world.time - t0:0} s"; yield return null; }
            C(world.factions[2].ore > ore2 && world.factions[3].ore == ore3, $"side 2's Diggers brought ore to side 2 ({ore2} to {world.factions[2].ore}), none to side 3 ({ore3} to {world.factions[3].ore})");

            Raze(0);
            yield return Wait(1f);
            C(world.winner == -1 && world.Fallen(0) && !world.Fallen(3), $"side 0 falls and the match goes on (winner {world.winner})");
            Raze(1, 2);
            yield return Wait(0.5f);
            C(world.winner == 3 && world.Won(3) && !world.Won(0) && !world.Won(1) && !world.Won(2) && !world.Drawn, $"sides 1 and 2 fall in one tick and side 3 has won (winner {world.winner})");
            C(boot.State == MatchState.Ended && ends == 1, $"the match is over, once ({boot.State}, {ends})");
            Done("Sides");
        }
    }

    public sealed class AllySight : AllyTrial
    {
        int Differ(int a, int b, bool explored)
        {
            int n = 0;
            for (int z = 0; z < world.VIS; z++)
                for (int x = 0; x < world.VIS; x++)
                    if (explored ? world.ExploredCell(a, x, z) != world.ExploredCell(b, x, z) : world.VisibleCell(a, x, z) > 0 != world.VisibleCell(b, x, z) > 0) n++;
            return n;
        }

        string Lit4(Vector2 p) => string.Join("", Enumerable.Range(0, world.SideCount).Select(t => world.Visible(t, p) ? "1" : "0"));

        IEnumerator Start()
        {
            yield return Match("0 and 2 together, 1 and 3 alone", new[] { -1, -1, 0, -1 });
            if (incomplete != null) { report = sb.ToString(); yield break; }
            C(world.Allied(0, 2) && !world.Allied(0, 3) && !world.AtWar(0, 2) && world.AtWar(2, 1) && world.AtWar(1, 3), "0 and 2 are allies, everyone else at war");
            if (!Field(out var f, out var d) || !Field(out var g, out var h)) { report = "no two open fields"; yield break; }
            // Wains: unarmed, so whoever is seen lives to be seen, and no guild sends them off to work as it does Diggers.
            var a = Put(UnitType.Wain, 0, f - d * 5f); var foe1 = Put(UnitType.Wain, 1, f + d * 5f);
            var b = Put(UnitType.Wain, 2, g - h * 5f); var foe3 = Put(UnitType.Wain, 3, g + h * 5f);
            foreach (var u in new[] { a, b, foe1, foe3 }) world.CmdHold(new List<Unit> { u });
            report = "running: looking";
            yield return Wait(2.5f);
            C(Sees4(foe1) == "1110", $"side 1's man before side 0's: seen by {Sees4(foe1)} (1110: the pact and his own)");
            C(Sees4(foe3) == "1011", $"side 3's man before side 2's: seen by {Sees4(foe3)} (1011)");
            C(Sees4(a) == "1110" && Sees4(b) == "1011", $"side 0's and side 2's men: seen by {Sees4(a)} and {Sees4(b)} (1110, 1011)");
            C(Lit4(foe1.pos) == "1110", $"the ground there: lit for {Lit4(foe1.pos)} (1110)");
            C(Lit4(foe3.pos) == "1011", $"the ground at the other field: lit for {Lit4(foe3.pos)} (1011)");
            int v02 = Differ(0, 2, false), v03 = Differ(0, 3, false), v01 = Differ(0, 1, false), e02 = Differ(0, 2, true), e03 = Differ(0, 3, true);
            C(v02 == 0 && e02 == 0, $"the allies' fog is one: {v02} cells differ in sight, {e02} in what they have explored");
            C(v03 > 0 && v01 > 0 && e03 > 0, $"the others' is their own: {v03} and {v01} cells differ, {e03} explored");

            var where = foe1.pos;
            Remove(a);
            float t0 = world.time, lost0 = -1f, lost2 = -1f, dark0 = -1f, dark2 = -1f;
            while (world.time - t0 < 12f && (lost0 < 0f || lost2 < 0f || dark0 < 0f || dark2 < 0f) && foe1 != null)
            {
                if (lost0 < 0f && !world.Sees(0, foe1)) lost0 = world.time - t0;
                if (lost2 < 0f && !world.Sees(2, foe1)) lost2 = world.time - t0;
                if (dark0 < 0f && !world.Visible(0, where)) dark0 = world.time - t0;
                if (dark2 < 0f && !world.Visible(2, where)) dark2 = world.time - t0;
                yield return null;
            }
            C(lost0 > 0f && lost0 == lost2, $"the seer gone, both lose the man together ({lost0:0.00} and {lost2:0.00} s)");
            C(dark0 > 0f && dark0 == dark2, $"and the ground ({dark0:0.00} and {dark2:0.00} s)");
            C(world.Explored(0, where) && world.Explored(2, where) && !world.Explored(3, where), "both have been there, side 3 has not");
            C(world.Staleness(0, where) == world.Staleness(2, where), $"last seen {world.Staleness(0, where):0.0} and {world.Staleness(2, where):0.0} s ago");
            Done("Sight");
        }
    }

    public sealed class AllyNoHostile : AllyTrial
    {
        static readonly UnitType[] Army = { UnitType.Trooper, UnitType.Trooper, UnitType.Gunner, UnitType.Marksman, UnitType.Rocketeer, UnitType.Thumper,
                                            UnitType.Skimmer, UnitType.Mauler, UnitType.Ironclad, UnitType.Skitter, UnitType.Kestrel, UnitType.Sentinel };
        readonly int[] shots = new int[GameWorld.MaxSides];
        int atAlly, aims;

        void Line(int team, Vector2 at, Vector2 across, Vector2 away, List<Unit> into)
        {
            for (int i = 0; i < Army.Length; i++)
            {
                var p = at + across * ((i % 6 - 2.5f) * 4f) + away * (i / 6 * 5f);
                into.Add(Put(Army[i], team, Army[i] == UnitType.Sentinel ? p : world.NearestReachable(at, p)));
            }
            world.CmdHold(into.Where(u => u.team == team && u.def.IsMobile).ToList());
        }

        void Count(GameEvent e)
        {
            if ((e.kind != GameEventKind.Fire && e.kind != GameEventKind.Beam) || !world.IsSide(e.team)) return;
            shots[e.team]++;
            if (e.unit != null && Unit.Live(e.unit.target) && e.unit.target.team != e.team && world.Allied(e.team, e.unit.target.team)) atAlly++;
        }

        /// <summary>Any gun of its on one of these: its own, a tank's or a gunship's second gun, a Mech's.</summary>
        static bool Aims(Unit u, System.Func<Unit, bool> at) =>
            (Unit.Live(u.target) && at(u.target)) || (Unit.Live(u.tankGunTarget) && at(u.tankGunTarget)) ||
            (u.mech != null && u.mech.guns.Any(g => Unit.Live(g.target) && at(g.target)));

        /// <summary>For so long, counting whoever aims at an ally.</summary>
        IEnumerator Watch(float seconds, string what, System.Func<bool> until = null)
        {
            float t0 = world.time;
            while (world.time - t0 < seconds && (until == null || !until()))
            {
                if (!ReferenceEquals(GameWorld.Instance, world)) { incomplete = "the world was replaced"; yield break; }
                report = $"running: {what}, {world.time - t0:0} of {seconds:0} s";
                foreach (var u in world.units) if (Unit.Live(u) && u.def.Armed && Aims(u, o => o.team != u.team && world.Allied(u.team, o.team))) aims++;
                yield return null;
            }
        }

        IEnumerator Start()
        {
            // Allies.
            yield return Match("0 and 2 allied", new[] { -1, -1, 0 }, 6f);
            if (incomplete != null) { report = sb.ToString(); yield break; }
            if (!Field(out var f, out var d)) { report = "no open field"; yield break; }
            var side = new Vector2(-d.y, d.x);
            var men = new List<Unit>();
            Line(0, f - d * 7f, side, -d, men); Line(2, f + d * 7f, side, d, men);
            for (int t = 0; t <= 2; t += 2)
            {
                var m = world.TrialMech(t, world.factions[t].design, world.NearestReachable(f, f + d * (t == 0 ? -16f : 16f)), 0f, false);
                spawned.Add(m); men.Add(m);
            }
            ListenWhileHeld(Count);
            float hp = men.Sum(u => u.hp);
            yield return Watch(300f, "allies face to face");
            int left = men.Count(Unit.Live);
            C(shots[0] == 0 && shots[2] == 0 && aims == 0, $"300 s, {men.Count} units 14 m apart, a Mech each: {shots[0]} and {shots[2]} shots, {aims} aims at an ally (0)");
            C(left == men.Count && men.Where(Unit.Live).Sum(u => u.hp) >= hp - 0.5f, $"{left} of {men.Count} still up, unhurt");
            var foes = new List<Unit>();
            for (int i = 0; i < 4; i++) foes.Add(Put(UnitType.Mauler, 1, world.NearestReachable(f, f + side * (22f + i * 4f))));
            world.CmdMove(foes, f, true);
            yield return Watch(40f, "a foe between them", () => foes.All(u => !Unit.Live(u)));
            C(shots[0] > 0 && shots[2] > 0 && shots[1] > 0, $"four Maulers of side 1 come in: shots {shots[0]} and {shots[2]} at them, {shots[1]} back");
            C(aims == 0 && atAlly == 0, $"and none meant for the ally ({aims} aims, {atAlly} shots)");

            // The control, and a truce.
            yield return Match("0, 1 and 2 each alone", new[] { -1, -1, -1 }, 3f);
            if (incomplete != null) { report = sb.ToString(); yield break; }
            if (!Field(out f, out d)) { report = "no open field"; yield break; }
            side = new Vector2(-d.y, d.x);
            men.Clear(); System.Array.Clear(shots, 0, shots.Length);
            // Tanks with a roof gun and riflemen on both sides: the kinds that fire on at a man they lost.
            for (int i = 0; i < 6; i++)
            {
                var kind = i % 2 == 0 ? UnitType.Mauler : UnitType.Trooper;
                men.Add(Put(kind, 0, world.NearestReachable(f, f - d * 10f + side * (i * 4f - 10f))));
                men.Add(Put(kind, 2, world.NearestReachable(f, f + d * 10f + side * (i * 4f - 10f))));
            }
            ListenWhileHeld(Count);
            float t0 = world.time;
            yield return Watch(10f, "the control", () => shots[0] > 1 && shots[2] > 1 && men.Any(u => Unit.Live(u) && Unit.Live(u.tankGunTarget)));
            C(shots[0] > 0 && shots[2] > 0, $"with no pact they shoot: {shots[0]} and {shots[2]} within {world.time - t0:0.0} s");
            int roof = men.Count(u => Unit.Live(u) && Unit.Live(u.tankGunTarget));
            world.SetTruce(0, 2, true);
            C(roof > 0 && men.All(u => !Unit.Live(u) || !Aims(u, _ => true)), $"a truce drops every target at once, {roof} roof guns' too");
            int was = shots[0] + shots[2];
            // Side 2 out of sight within the seconds a lost man is still fired at.
            foreach (var u in men.Where(u => Unit.Live(u) && u.team == 2).ToList()) Remove(u);
            yield return Watch(6f, "the truce, side 2 gone from sight");
            C(shots[0] + shots[2] == was, $"{shots[0] + shots[2] - was} shots where side 2 was last seen (0)");
            for (int i = 0; i < 4; i++) men.Add(Put(UnitType.Mauler, 2, world.NearestReachable(f, f + d * 10f + side * (i * 5f - 7.5f))));
            yield return Watch(20f, "the truce");
            C(shots[0] + shots[2] == was, $"{shots[0] + shots[2] - was} shots in 20 s of it (0)");
            C(!world.Allied(0, 2) && world.Pacts.Length == 3, "a truce is no pact");
            world.SetTruce(0, 2, false);
            yield return Watch(10f, "the truce over", () => shots[0] + shots[2] > was + 1);
            C(shots[0] + shots[2] > was, $"over, they shoot again ({shots[0] + shots[2] - was})");
            Done("NoHostile");
        }
    }

    public sealed class AllyFallen : AllyTrial
    {
        IEnumerator Start()
        {
            // 1. Two pacts of two. A side without a base fights on; the pact falls with its last side.
            yield return Match("0 and 2 against 1 and 3", new[] { -1, -1, 0, 1 });
            if (incomplete != null) { report = sb.ToString(); yield break; }
            yield return Wait(2f);
            C(world.Pacts.Length == 2 && world.winner == -1, $"two pacts of two, the match runs from its first tick (winner {world.winner})");
            if (!Field(out var f, out var d)) { report = "no open field"; yield break; }
            var men = new List<Unit>();
            for (int i = 0; i < 3; i++) men.Add(Put(UnitType.Mauler, 0, world.NearestReachable(f, f - d * 8f + new Vector2(-d.y, d.x) * (i * 5f - 5f))));
            Raze(0);
            yield return Wait(1f);
            C(world.Fallen(0) && !world.Fallen(2) && world.winner == -1 && boot.State == MatchState.Playing, $"side 0 has no base, its ally stands: the match goes on (winner {world.winner}, {boot.State})");
            C(men.All(Unit.Live), $"{men.Count(Unit.Live)} of 3 Maulers of side 0 still on the field");
            int shots = 0;
            ListenWhileHeld(e => { if (e.kind == GameEventKind.Fire && e.team == 0) shots++; });
            var foe = Put(UnitType.Mauler, 3, world.NearestReachable(f, f + d * 10f));
            float t0 = world.time;
            while (world.time - t0 < 15f && shots < 3) { report = "running: the fallen side's fight"; yield return null; }
            C(shots >= 3, $"they fight on: {shots} shots at side 3's Mauler");
            var to = world.NearestReachable(men[0].pos, men[0].pos - d * 12f); var from = men[0].pos;
            if (Unit.Live(foe)) Remove(foe);
            world.CmdMove(new List<Unit> { men[0] }, to, false, true);
            yield return Wait(4f);
            C(Unit.Live(men[0]) && (men[0].pos - from).magnitude > 4f, $"and take orders: one drove {(Unit.Live(men[0]) ? (men[0].pos - from).magnitude : 0f):0.0} m");
            Raze(2);
            yield return Wait(0.5f);
            C(world.winner == 1 && world.Won(1) && world.Won(3) && !world.Won(0) && !world.Won(2) && ends == 1, $"side 2 falls too: sides 1 and 3 have both won (winner {world.winner}, ended {ends}x)");

            // 2. Everyone in one tick, by pacts.
            yield return Match("0 and 2 against 1, all at once", new[] { -1, -1, 0 });
            if (incomplete != null) { report = sb.ToString(); yield break; }
            Raze(0, 1, 2);
            yield return Wait(0.5f);
            C(world.Drawn && world.winner == GameWorld.Draw && !world.Won(0) && !world.Won(1) && ends == 1, $"all fall in one tick: a draw (winner {world.winner})");

            // 3. A side that never had anything is down from the start and ends nothing.
            yield return Match("three alone, side 2 with nothing", new[] { -1, -1, -1 }, 4f, 2);
            if (incomplete != null) { report = sb.ToString(); yield break; }
            yield return Wait(2f);
            C(world.Fallen(2) && world.winner == -1, $"a side with nothing at the first tick is down, the match runs (winner {world.winner})");
            Raze(0);
            yield return Wait(0.5f);
            C(world.winner == 1, $"side 0 falls: side 1 has won (winner {world.winner})");

            // 4. The player gives up in a pact: the foe still standing has it.
            yield return Match("the player gives up", new[] { -1, -1, 0, -1 });
            if (incomplete != null) { report = sb.ToString(); yield break; }
            Raze(1);
            yield return Wait(0.5f);
            C(world.winner == -1, $"side 1 of three pacts down, the match runs (winner {world.winner})");
            boot.Surrender();
            C(world.winner == 3 && boot.State == MatchState.Ended && ends == 1, $"given up: the win is side 3's, not the fallen side 1's (winner {world.winner})");

            // 5. The cheat: the pact's win is taken away.
            yield return Match("a cheater's pact", new[] { -1, -1, 0 });
            if (incomplete != null) { report = sb.ToString(); yield break; }
            world.factions[2].cheater = true;
            Raze(1);
            yield return Wait(1f);
            C(world.Reckoning && world.ReckoningTeam == 2 && world.winner == -1, $"the ally cheated: a reckoning for side {world.ReckoningTeam}, no winner yet ({world.winner})");
            Raze(2);
            yield return Wait(0.5f);
            C(world.winner == 1 && !world.Won(0) && ends == 1, $"and it falls: the win is side 1's (winner {world.winner})");
            yield return Match("a cheater fallen before the end", new[] { -1, -1, 0 });
            if (incomplete != null) { report = sb.ToString(); yield break; }
            world.factions[2].cheater = true;
            Raze(2);
            yield return Wait(0.5f);
            Raze(1);
            yield return Wait(1f);
            C(world.Reckoning && world.ReckoningTeam == 0 && world.winner == -1, $"the cheater fell first: the reckoning is for side {world.ReckoningTeam}, still up, no winner yet ({world.winner})");
            Raze(0);
            yield return Wait(0.5f);
            C(world.winner == 1 && ends == 1, $"and it falls: the win is side 1's (winner {world.winner})");

            // 6 and 7. A 1 v 1 after matches of more sides, each in its own scene as the menu starts them.
            yield return Match("a 1 v 1", new[] { -1, -1 });
            if (incomplete != null) { report = sb.ToString(); yield break; }
            C(world.SideCount == 2 && world.factions.Length == 2 && world.morale.Length == 2, $"{world.SideCount} sides, {world.factions.Length} factions");
            Raze(1);
            yield return Wait(0.5f);
            C(world.winner == 0 && world.Won(0) && ends == 1, $"side 1 falls: side 0 has won (winner {world.winner})");
            yield return Match("a 1 v 1, both", new[] { -1, -1 });
            if (incomplete != null) { report = sb.ToString(); yield break; }
            Raze(0, 1);
            yield return Wait(0.5f);
            C(world.Drawn && ends == 1, $"both in one tick: a draw (winner {world.winner})");
            Done("Fallen");
        }
    }

    [NoAutoStaticsCleanup]
    public sealed class AllyRings : AllyTrial
    {
        const int Count = 200;
        /// <summary>The finished report: the scene load at the end takes this trial's map with it.</summary>
        public static string Last;

        /// <summary>Outcrops left over when each is given one of its own within 5 m of the point across (each may stand 2.5 m
        /// from where it was drawn). A matching, not the nearest one: a seam's steps are 2.7 m, so beside an outcrop moved
        /// 2 m its neighbour's twin can be the nearer. worst: the farthest a point across is from any outcrop.</summary>
        static int Twinless(MapLayout on, List<Vector2> ore, out float worst)
        {
            int n = ore.Count, bad = 0; worst = 0f;
            var twinOf = new int[n];
            for (int i = 0; i < n; i++) twinOf[i] = -1;
            bool Give(int i, bool[] seen)
            {
                for (int o = 0; o < n; o++)
                {
                    if (o == i || seen[o] || (ore[o] - on.Twin(ore[i])).magnitude > 5f) continue;
                    seen[o] = true;
                    if (twinOf[o] >= 0 && !Give(twinOf[o], seen)) continue;
                    twinOf[o] = i;
                    return true;
                }
                return false;
            }
            for (int i = 0; i < n; i++)
            {
                if (!Give(i, new bool[n])) bad++;
                float near = float.MaxValue;
                for (int o = 0; o < n; o++) near = Mathf.Min(near, (ore[o] - on.Twin(ore[i])).magnitude);
                worst = Mathf.Max(worst, near);
            }
            return bad;
        }

        IEnumerator Start()
        {
            var info = MapInfo.Instance;
            var rt = info != null ? info.GetComponent<MapRuntime>() : null;
            if (rt == null || rt.kit == null) { report = "no map runtime"; yield break; }
            if (GameBootstrap.Instance == null || GameBootstrap.Instance.State != MatchState.Menu) { report = "a match is running: call it from the menu"; yield break; }
            foreach (var on in MapLayout.All)
            {
                var draw = new System.Random(20261224);
                int twinless = 0, ringless = 0, apart = 0, usedUp = 0, unreached = 0, forced = 0, scatterShort = 0, sitesShort = 0, plain = 0, carved = 0, unfair = 0, stillUnfair = 0, redraws = 0, wrongCount = 0;
                float worst = 0f;
                var shares = new List<float>();
                for (int k = 0; k < Count; k++)
                {
                    uint seed = (uint)draw.Next(1, int.MaxValue);
                    MapGenerator.recordGroveGrid = true;
                    var r = MapGenerator.Generate(info, rt.kit, seed, bakeNavMesh: false, sharedMaterials: false, on);
                    var ore = new List<Vector2>();
                    foreach (Transform o in info.oreRoot) if (o.gameObject.activeInHierarchy) ore.Add(new Vector2(o.position.x, o.position.z));
                    if (r.seed != seed || ore.Count != r.homeOre + r.scatteredOre || info.startLocations.Length != on.starts) wrongCount++;
                    if (Twinless(on, ore, out float off) > 0) twinless++;
                    worst = Mathf.Max(worst, off);
                    // The home seams come first, all of one place before the next: outcrop i of each is outcrop i of the first, turned.
                    int home = r.homeOre / on.places.Length;
                    bool ring = r.homeForced || r.homeOre == home * on.ring;
                    for (int i = 0; i < home && !r.homeForced; i++)
                        for (int t = 1; t < on.ring && ring; t++) ring = (on.Turn(ore[i], t) - ore[t * home + i]).magnitude <= 5f;
                    if (!ring) ringless++;
                    var cells = MapGenerator.groveGrid;
                    int n = (int)on.size;
                    foreach (var p in on.places)
                    {
                        byte c = cells[(int)p.y * n + (int)p.x];
                        if (c != MapGenerator.CellReached && c != MapGenerator.CellLink) { apart++; break; }
                    }
                    if (r.corridorsUsedUp) usedUp++;
                    if (r.corridors > 0) carved++;
                    if (r.unreachable.Count > 0) unreached++;
                    if (r.homeForced) forced++;
                    if (r.scatteredOre < on.scattered) scatterShort++;
                    if (r.oreSites < on.ring * on.bigRings) sitesShort++;
                    plain += r.scatteredOre - r.scatteredRings;
                    if (on.starts > 2)
                    {
                        shares.Add(r.oreShare);
                        if (r.oreShare < MapGenerator.FairShare)
                        {
                            unfair++;
                            var again = MapGenerator.Generate(info, rt.kit, seed, bakeNavMesh: false, sharedMaterials: false, on, fairDraw: true);
                            redraws += again.redraws;
                            if (again.oreShare < MapGenerator.FairShare) stillUnfair++;
                            if (again.redraws == 0 || info.seed != again.seed) wrongCount++;
                        }
                    }
                    report = $"running: {on.name} {k + 1} of {Count}";
                    // A map leaves its terrain data, textures and meshes behind (about 9 MB): 600 of them filled an 8 GB Mac.
                    if (k % 20 == 19) yield return Resources.UnloadUnusedAssets();
                    yield return null;
                }
                shares.Sort();
                C(twinless == 0, $"{on.name}: maps with an outcrop without its twin {twinless} of {Count} (the farthest twin {worst:0.0} m from the point across)");
                C(ringless == 0, $"{on.name}: maps whose home ore is not the first place's, turned {ringless}");
                C(apart == 0 && usedUp == 0 && unreached == 0, $"{on.name}: a place not joined to the first {apart}, corridor limit used up {usedUp}, something no unit reaches {unreached} (carved: {carved})");
                C(wrongCount == 0, $"{on.name}: maps with the wrong seed, starts or number of outcrops {wrongCount}");
                sb.AppendLine($"     {on.name}: home ore forced {forced}, scattered short of {on.scattered} {scatterShort}, under {on.ring * on.bigRings} Foundry sites {sitesShort}; {plain / (float)Count:0.0} outcrops a map in plain pairs");
                if (on.starts > 2)
                    C(stillUnfair <= Count / 50, $"{on.name}: the poorest base's ore {shares[shares.Count / 2]:0.00} of the richest's (median; least {shares[0]:0.00}); under {MapGenerator.FairShare} {unfair} of {Count}, after the fair draw {stillUnfair} ({redraws} redraws)");
            }
            Done("Rings");
            Last = report;
        }
    }
}
