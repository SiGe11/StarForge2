// OreTrials.cs -- checks for quenchstone as breakable cover (World/GameWorld.Ore.cs; World notes, "Ore as cover").
// Cover: the cover search beside a rock and an outcrop alike, beside an outcrop alone, and beside one sparking.
// Fire: rifles at men by an outcrop, and a seam set off from one end (the chain).
using System.Collections;
using System.Collections.Generic;
using System.Text;
using UnityEditor;
using UnityEngine;
using StarForge.Game;
using StarForge.Sim;
using StarForge.World;
using Unity.Scripting.LifecycleManagement;

namespace StarForge.EditorTools
{
    public static class OreTrials
    {
        /// <summary>The cover search with ore about (play mode, ~15 s). Targets: beside a rock and an outcrop
        /// equally near, the rock's place in 80% or more of the fields where either is taken; beside an outcrop
        /// alone, its place taken in most fields; beside one sparking, never.</summary>
        public static string Cover() => Stage<OreCoverTrial>("Cover");
        public static string CoverReport() => Report<OreCoverTrial>();

        /// <summary>Rifles at men by an outcrop, and a seam set off from one end (play mode, ~1 min). Targets: the
        /// outcrop chipped and sparking, men leaving it once it sparks where any other cover is near, a burst hurting
        /// those beside it; a seam set off at one end sets off others now and then (a free chain, the user's call).</summary>
        public static string Fire() => Stage<OreFireTrial>("Fire");
        public static string FireReport() => Report<OreFireTrial>();

        /// <summary>Maps the sweep found an outcrop no base reaches on: for each such outcrop, home or scattered, its
        /// nearest neighbours, what stands round it, and whether a Digger gets within its harvest reach from a base by
        /// some other side (play mode at the menu; regenerates the maps, then reloads the scene).</summary>
        public static string Reach()
        {
            if (!EditorApplication.isPlaying) return "not playing";
            var info = MapInfo.Instance;
            var rt = info != null ? info.GetComponent<MapRuntime>() : null;
            if (rt == null || rt.kit == null) return "no map runtime";
            var sb = new StringBuilder();
            var path = new UnityEngine.AI.NavMeshPath();
            int mask = GameWorld.GroundAreas;
            foreach (uint seed in new uint[] { 1473908091, 486158516, 1226511623 })
            {
                MapGenerator.Generate(info, rt.kit, seed, bakeNavMesh: true, sharedMaterials: false);
                var ores = new List<Transform>();
                foreach (Transform o in info.oreRoot) ores.Add(o);
                bool aOn = UnityEngine.AI.NavMesh.SamplePosition(info.Ground(info.StartPos(0)), out var ha, 8f, mask);
                bool bOn = UnityEngine.AI.NavMesh.SamplePosition(info.Ground(info.StartPos(1)), out var hb, 8f, mask);
                sb.Append($"\n{seed}: {ores.Count} outcrops");
                for (int i = 0; i < ores.Count; i++)
                {
                    var g = new Vector2(ores[i].position.x, ores[i].position.z);
                    bool Joined(Vector3 to)
                    {
                        UnityEngine.AI.NavMesh.CalculatePath(ha.position, to, mask, path);
                        if (path.status == UnityEngine.AI.NavMeshPathStatus.PathComplete) return true;
                        UnityEngine.AI.NavMesh.CalculatePath(hb.position, to, mask, path);
                        return path.status == UnityEngine.AI.NavMeshPathStatus.PathComplete;
                    }
                    if (!UnityEngine.AI.NavMesh.SamplePosition(info.Ground(g), out var ho, 8f, mask)) { sb.Append($"\n  #{i} no NavMesh within 8 m"); continue; }
                    if (Joined(ho.position)) continue;
                    // Some side within a Digger's reach (4 m of its middle) joined to a base?
                    int sides = 0;
                    for (int k = 0; k < 12; k++)
                    {
                        float a = k * Mathf.PI / 6f;
                        var q = g + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * 3.2f;
                        if (UnityEngine.AI.NavMesh.SamplePosition(info.Ground(q), out var hq, 0.8f, mask) && (new Vector2(hq.position.x, hq.position.z) - g).magnitude < 4f && Joined(hq.position)) sides++;
                    }
                    float near = float.MaxValue;
                    foreach (var o in ores) if (o != ores[i]) near = Mathf.Min(near, (new Vector2(o.position.x, o.position.z) - g).magnitude);
                    float rock = float.MaxValue;
                    foreach (var b in info.boulderRoot.GetComponentsInChildren<Boulder>()) rock = Mathf.Min(rock, (b.Pos - g).magnitude);
                    float sampled = (new Vector2(ho.position.x, ho.position.z) - g).magnitude;
                    sb.Append($"\n  #{i} {(i < 14 ? "home" : "scattered")} at ({g.x:0},{g.y:0}): nearest NavMesh {sampled:0.0} m off, {ho.position.y - info.HeightAt(g):0.0} m up; " +
                              $"sides joined within reach {sides} of 12; next outcrop {near:0.0} m, rock {rock:0.0} m");
                }
            }
            UnityEngine.SceneManagement.SceneManager.LoadScene(UnityEngine.SceneManagement.SceneManager.GetActiveScene().buildIndex);
            return "OreTrials.Reach" + sb;
        }

        /// <summary>What ore as cover does in real matches (play mode; reloads the scene per map): AI against AI on four
        /// random maps at 8x, up to 12 game minutes each. Per match: strikes, bursts, chains, outcrops broken, ore lost
        /// to fire against ore mined, and each side's units and Diggers lost in all and to bursts. Then MatchesReport.</summary>
        public static string Matches()
        {
            if (!EditorApplication.isPlaying) return "not playing";
            foreach (var old in Object.FindObjectsByType<OreMatchesTrial>()) Object.Destroy(old.gameObject);
            OreMatchesTrial.Last = null;
            new GameObject("OreMatchesTrial").AddComponent<OreMatchesTrial>();
            return "running; call OreTrials.MatchesReport in about eight minutes";
        }
        public static string MatchesReport() => OreMatchesTrial.Last ?? OreMatchesTrial.Progress;

        static string Stage<T>(string name) where T : BugTrial
        {
            if (!EditorApplication.isPlaying) return "not playing";
            var old = Object.FindAnyObjectByType<T>();
            if (old != null) Object.Destroy(old.gameObject);
            new GameObject("Ore" + name + "Trial").AddComponent<T>();
            return $"staging; call OreTrials.{name}Report in about a minute";
        }

        static string Report<T>() where T : BugTrial
        {
            var r = Object.FindAnyObjectByType<T>();
            return r == null ? "no trial running" : r.report;
        }
    }

    public sealed class OreCoverTrial : BugTrial
    {
        IEnumerator Start()
        {
            yield return EnsureMatch();
            if (!Ready) { report = "no match running"; yield break; }
            report = "running";
            HoldStatics();
            var rng = new System.Random(20261125);
            var sb = new StringBuilder();
            Vector2 a = map.StartPos(0), b = map.StartPos(1);

            // A: a rock on one side of him and an outcrop on the other, as near, the enemy square to both.
            int rock = 0, ore = 0, other = 0, none = 0, fields = 0;
            var rocks = new List<Boulder>(Object.FindObjectsByType<Boulder>());
            for (int i = rocks.Count - 1; i > 0; i--) { int j = rng.Next(i + 1); (rocks[i], rocks[j]) = (rocks[j], rocks[i]); }
            foreach (var r in rocks)
            {
                if (fields >= 14) break;
                if (r == null || r.smashed || (r.Pos - a).magnitude < 45f || (r.Pos - b).magnitude < 45f || map.WaterDepth(r.Pos) > -0.3f) continue;
                float ang = (float)rng.NextDouble() * Mathf.PI * 2f;
                var side = new Vector2(Mathf.Cos(ang), Mathf.Sin(ang));
                var fwd = new Vector2(-side.y, side.x);
                float off = r.Radius + 3.5f;
                Vector2 s = r.Pos + side * off, o = s + side * off, t = s + fwd * 28f;
                if (!world.Walkable(s, 0.5f) || !world.Walkable(o, 0.5f) || !world.Walkable(t, 1f) || !Open(s, t)) continue;
                yield return Case(s, o, t, false);
                var place = casePlace;
                bool got = caseGot;
                fields++;
                if (!got) none++;
                else if (ByOre(place))
                {
                    ore++;
                    // Why not the rock: its place's sums, as the search weighed them.
                    if (Unit.Live(lastMan) && Unit.Live(lastFoe))
                        sb.AppendLine($"    outcrop taken; the rock's place: {world.CoverProbe(lastMan, lastFoe, r.Pos + (r.Pos - t).normalized * (r.Radius + 0.6f))}; the outcrop's: {world.CoverProbe(lastMan, lastFoe, place)}");
                }
                else if ((place - r.Pos).magnitude < r.Radius + 2.5f) rock++;
                else other++;
                ClearSpawned();
                yield return null;
            }
            sb.AppendLine($"  rock and outcrop as near: {fields} fields; rock {rock}, outcrop {ore}, elsewhere {other}, none {none} " +
                          $"(target: rock in 80%+ of rock-or-outcrop picks: {(rock + ore > 0 ? 100f * rock / (rock + ore) : 0f):0}%)");

            // B and C: an outcrop alone, where without it the search finds no cover (it is needed): taken as it
            // stands, never while it sparks.
            int needed = 0, took = 0, tookElse = 0, sparkTook = 0, sparkElse = 0, looked = 0;
            for (int tries = 0; tries < 600 && needed < 12; tries++)
            {
                if (!FindField(rng, out var at, out var dir)) break;
                var side = new Vector2(-dir.y, dir.x);
                Vector2 o = at + side * 4.5f, t = at + dir * 28f;
                if (!world.Walkable(o, 0.5f) || !Open(at, t)) continue;
                looked++;
                yield return Case(at, o, t, false, false);
                // Needed: nothing else found, and where he stands nothing shelters him (half-hidden in a fold, able to
                // fire, he keeps his place whatever is near: so he does by a rock).
                bool exposed = Unit.Live(lastMan) && Unit.Live(lastFoe) && !world.CoversFrom(lastMan.pos, lastFoe, lastMan.team);
                ClearSpawned();
                yield return null;
                if (caseGot || !exposed) continue;
                yield return Case(at, o, t, false);
                // Only where the place behind it really is one: on a slope it may not shelter, or lie off the mesh.
                if (!BehindValid(o, t)) { ClearSpawned(); yield return null; continue; }
                needed++;
                if (caseGot && ByOre(casePlace)) took++;
                else if (caseGot) tookElse++;
                else if (noneShown++ < 4 && Unit.Live(lastMan) && Unit.Live(lastFoe))
                    sb.AppendLine($"    none: {world.CoverProbe(lastMan, lastFoe, o + (o - t).normalized * (lastNode.def.radius + 0.6f))}");
                ClearSpawned();
                yield return null;
                yield return Case(at, o, t, true);
                if (caseGot && ByOre(casePlace)) sparkTook++;
                else if (caseGot) sparkElse++;
                ClearSpawned();
                yield return null;
            }
            sb.AppendLine($"  an outcrop where he stands exposed, nothing else shelters him and its place does ({needed} of {looked} open fields): taken {took}, elsewhere {tookElse}, " +
                          $"none {needed - took - tookElse} (target: taken in most); sparking: taken {sparkTook} (target 0), elsewhere {sparkElse}");
            // D: he is behind a rock; the enemy 20 m off is behind an outcrop that sparks. His rock is his cover, and he
            // must not read the enemy's outcrop as his (target 0 read as ore, 0 flanked by it).
            int dFields = 0, readOre = 0, flankedBy = 0;
            foreach (var r in rocks)
            {
                if (dFields >= 10) break;
                if (r == null || r.smashed || (r.Pos - map.StartPos(0)).magnitude < 45f || (r.Pos - map.StartPos(1)).magnitude < 45f || map.WaterDepth(r.Pos) > -0.3f) continue;
                float ang = (float)rng.NextDouble() * Mathf.PI * 2f;
                var dir = new Vector2(Mathf.Cos(ang), Mathf.Sin(ang));
                Vector2 s = r.Pos - dir * (r.Radius + 0.9f), t = r.Pos + dir * 20f, o = t - dir * 2.4f;
                if (!world.Walkable(s, 0.5f) || !world.Walkable(t, 1f) || !world.Walkable(o, 0.5f) || Open(s, t)) continue;
                yield return Case(s, o, t, true);
                if (!Unit.Live(lastMan) || !Unit.Live(lastFoe)) { ClearSpawned(); continue; }
                dFields++;
                if (world.ShelteredByOre(lastMan.pos, lastFoe, lastMan.team)) readOre++;
                if (world.OreSparkingFor(lastMan.pos, lastFoe, lastMan.team)) flankedBy++;
                ClearSpawned();
                yield return null;
            }
            sb.AppendLine($"  behind a rock, the enemy's outcrop sparking 20 m off: {dFields} fields; his place read as ore's {readOre}, flanked by it {flankedBy} (target 0 and 0)");
            ReleaseStatics();
            report = "OreTrials.Cover (the cover search alone, mistakes off)\n" + sb;
        }

        readonly List<Vector3> scratch = new List<Vector3>(4);

        /// <summary>The ground itself does not hide him from the enemy's gun (or nothing need shelter him).</summary>
        bool Open(Vector2 s, Vector2 t)
        {
            var gun = new Vector3(t.x, world.Sight.GroundAt(t.x, t.y) + 1.25f, t.y);
            return world.Sight.FirstStop(gun, new Vector3(s.x, world.Sight.GroundAt(s.x, s.y) + 0.75f, s.y), world.Plants, null) >= 1f;
        }
        Unit lastNode, lastFoe, lastMan;
        int noneShown;

        /// <summary>Beside the outcrop, or sheltered from the enemy by it.</summary>
        bool ByOre(Vector2 p) => world.OreBeside(p, GameWorld.OreCoverPad, out _) != null ||
                                 (Unit.Live(lastFoe) && world.ShelteredByOre(p, lastFoe, 1 - lastFoe.team));

        bool BehindValid(Vector2 o, Vector2 t)
        {
            if (!Unit.Live(lastNode) || !Unit.Live(lastFoe)) return false;
            var spot = o + (o - t).normalized * (lastNode.def.radius + 0.6f);
            return world.Walkable(spot, 0.5f) && world.CoversFrom(spot, lastFoe, 1 - lastFoe.team);
        }

        /// <summary>What the search sees at the place straight behind the outcrop from the enemy.</summary>
        string Why(Vector2 o, Vector2 t)
        {
            if (!Unit.Live(lastNode) || !Unit.Live(lastFoe)) return "(gone)";
            float r = GameWorld.OreStopRadius(lastNode);
            var behind = (o - t).normalized;
            var spot = o + behind * (lastNode.def.radius + 0.6f);
            var gun = lastFoe.Ground + Vector3.up * 1.25f;
            var body = new Vector3(spot.x, world.Sight.GroundAt(spot.x, spot.y) + 0.75f, spot.y);
            float stop = world.Sight.FirstStop(gun, body, world.Plants, null);
            bool byOre = world.Sight.StopOre == lastNode;
            var at = Vector3.Lerp(gun, body, stop);
            float bare = world.Sight.FirstStop(gun, body, null, null);
            string where = $"stop {(stop * (body - gun).magnitude):0.0} m from the gun, line {at.y:0.00} ground {world.Sight.GroundAt(at.x, at.z):0.00}, no plants {bare:0.00}; " +
                           $"gun {gun.y - world.Sight.GroundAt(gun.x, gun.z):0.00} over its ground (Ground.y {lastFoe.Ground.y:0.00} vs {world.Sight.GroundAt(gun.x, gun.z):0.00}); ";
            return where + $"behind it: walkable {world.Walkable(spot, 0.5f)}, covers {world.CoversFrom(spot, lastFoe, 1 - lastFoe.team)}, line stopped at {stop:0.00} by the outcrop {byOre}, " +
                   $"sparking {world.OreSparkingBeside(spot)}, outcrops listed {world.OreNodes.Count}, r {r:0.00} h {GameWorld.OreStopHeight(lastNode):0.00}";
        }

        Vector2 casePlace;
        bool caseGot;

        /// <summary>One look: a rifleman at s, an outcrop at o, an enemy rifleman at t; where his search takes him.
        /// Asked two frames after they are put down: a unit's ground height is cached on the world's tick, and
        /// asked at once the enemy's gun stood under the terrain and every line struck the ground.</summary>
        IEnumerator Case(Vector2 s, Vector2 o, Vector2 t, bool sparking, bool withOre = true)
        {
            var node = withOre ? Put(UnitType.Ore, 2, o) : null;
            var man = Put(UnitType.Trooper, 0, s);
            var foe = Put(UnitType.Trooper, 1, t);
            lastNode = node; lastFoe = foe; lastMan = man;
            yield return null;
            yield return null;
            caseGot = false;
            casePlace = default;
            if ((withOre && !Unit.Live(node)) || !Unit.Live(man) || !Unit.Live(foe)) yield break;
            if (sparking) world.StrikeOre(node, 1f, node.Ground + Vector3.up, Vector3.down, false);
            bool was = TacticalRules.NoMistakes;
            TacticalRules.NoMistakes = true;
            caseGot = world.FindCover(man, foe, 12f, false, false, out casePlace);
            TacticalRules.NoMistakes = was;
        }
    }

    public sealed class OreFireTrial : BugTrial
    {
        IEnumerator Start()
        {
            yield return EnsureMatch();
            if (!Ready) { report = "no match running"; yield break; }
            report = "running";
            HoldStatics();
            var rng = new System.Random(4511);
            var sb = new StringBuilder();
            var rocks = new List<Boulder>(Object.FindObjectsByType<Boulder>());

            // 1. Six rifles on Hold 28 m off, three men left to themselves beside an outcrop, a rock 7 m behind them.
            int fights = 0;
            for (int tries = 0; tries < 300 && fights < 3; tries++)
            {
                Boulder r = rocks[rng.Next(rocks.Count)];
                if (r == null || r.smashed || (r.Pos - map.StartPos(0)).magnitude < 45f || (r.Pos - map.StartPos(1)).magnitude < 45f || map.WaterDepth(r.Pos) > -0.3f) continue;
                float ang = (float)rng.NextDouble() * Mathf.PI * 2f;
                var dir = new Vector2(Mathf.Cos(ang), Mathf.Sin(ang));
                var side = new Vector2(-dir.y, dir.x);
                Vector2 o = r.Pos + dir * (r.Radius + 7f), shooters = o + dir * 28f;
                if (!world.Walkable(o, 0.5f) || !world.Walkable(shooters, 1f) || !world.Walkable(o - dir * 2.2f, 0.5f)) continue;
                var node = Put(UnitType.Ore, 2, o);
                var men = new List<Unit>();
                for (int k = 0; k < 3; k++) men.Add(Put(UnitType.Trooper, 0, o - dir * 2.2f + side * (k - 1) * 1.1f));
                var foes = new List<Unit>();
                for (int k = 0; k < 6; k++) foes.Add(Put(UnitType.Trooper, 1, shooters + side * (k - 2.5f) * 1.5f));
                yield return null;
                world.CmdHold(foes);
                int shots0 = world.ShotsFired, strikes0 = world.OreStrikes, chipped0 = world.OreChipped, bursts0 = world.OreBursts;
                int left0 = node.oreLeft;
                float byOre = 0f, bySparking = 0f, offIt = 0f, firstSpark = -1f, leftAfter = -1f;
                float t0 = world.time;
                while (world.time - t0 < 40f)
                {
                    const float dt = 0.1f;
                    yield return Wait(dt);
                    bool sparkingNow = Unit.Live(node) && world.OreSparkingBeside(node.pos);
                    if (sparkingNow && firstSpark < 0f) firstSpark = world.time - t0;
                    foreach (var m in men)
                    {
                        if (!Unit.Live(m)) continue;
                        bool beside = Unit.Live(node) && (m.pos - node.pos).magnitude < GameWorld.OreStopRadius(node) + GameWorld.OreCoverPad + 0.3f;
                        if (beside) { byOre += dt; if (sparkingNow) bySparking += dt; }
                        else offIt += dt;
                        if (!beside && firstSpark >= 0f && leftAfter < 0f) leftAfter = world.time - t0 - firstSpark;
                    }
                }
                int dead = 0; foreach (var m in men) if (!Unit.Live(m)) dead++;
                sb.AppendLine($"  fight {fights + 1}: {world.ShotsFired - shots0} rounds, outcrop struck {world.OreStrikes - strikes0}x, " +
                              $"{left0} -> {(Unit.Live(node) ? node.oreLeft : 0)} ore ({world.OreChipped - chipped0} chipped), bursts {world.OreBursts - bursts0}, " +
                              $"men down {dead} of 3; man-seconds beside it {byOre:0.0} ({bySparking:0.0} sparking), away {offIt:0.0}; " +
                              $"first spark {(firstSpark < 0f ? "none" : $"{firstSpark:0.0} s")}, first man off it {(leftAfter < 0f ? "never" : $"{leftAfter:0.0} s after")}");
                ClearSpawned();
                fights++;
                yield return Wait(1f);
            }

            // 2. A seam of four set off at one end, twelve times: how far the chain runs.
            var chain = new int[5];
            int seams = 0, hurt = 0;
            for (int tries = 0; tries < 400 && seams < 12; tries++)
            {
                if (!FindField(rng, out var at, out var dir)) break;
                var nodes = new List<Unit>();
                bool ok = true;
                for (int k = 0; k < 4 && ok; k++) ok = world.Walkable(at + dir * (k * 3f), 0.5f);
                if (!ok) continue;
                for (int k = 0; k < 4; k++) nodes.Add(Put(UnitType.Ore, 2, at + dir * (k * 3f)));
                var by = Put(UnitType.Trooper, 0, at + new Vector2(-dir.y, dir.x) * 3.5f);
                world.CmdHold(new List<Unit> { by });
                yield return null;
                int b0 = world.OreBursts;
                float hp0 = by.hp;
                // A blow no outcrop survives whole: it bursts for certain.
                world.StrikeOre(nodes[0], 400f, nodes[0].Ground + Vector3.up, new Vector3(dir.x, 0f, dir.y), true);
                yield return Wait(4f);
                int burst = world.OreBursts - b0;
                chain[Mathf.Clamp(burst - 1, 0, 4)]++;
                if (!Unit.Live(by) || by.hp < hp0) hurt++;
                ClearSpawned();
                seams++;
                yield return Wait(0.5f);
            }
            sb.AppendLine($"  seams of four set off at one end: {seams}; bursts in all 1: {chain[0]}, 2: {chain[1]}, 3: {chain[2]}, 4: {chain[3]}, 5+: {chain[4]}; " +
                          $"a man 3.5 m off hurt {hurt} of {seams} (target: the chain runs on now and then)");
            // 3. One full outcrop bursts beside a man on Hold 3.5 m from its middle: his hp lost against the burst's own rule
            // (60 x (1 - (d - outcrop - body) / 5), standing; x0.6 if he has gone prone, x0.12 behind something).
            var lost = new List<string>();
            for (int tries = 0; tries < 300 && lost.Count < 6; tries++)
            {
                if (!FindField(rng, out var at, out var dir)) break;
                var side = new Vector2(-dir.y, dir.x);
                if (!world.Walkable(at + side * 3.5f, 0.5f)) continue;
                var node = Put(UnitType.Ore, 2, at);
                var man = Put(UnitType.Trooper, 0, at + side * 3.5f);
                world.CmdHold(new List<Unit> { man });
                yield return null;
                yield return null;
                float hp0 = man.hp, d = (man.pos - node.pos).magnitude;
                float want = GameWorld.OreBurstDamage * (1f - Mathf.Clamp01((d - GameWorld.OreStopRadius(node) - man.BodyRadius) / GameWorld.OreBurstReach));
                world.StrikeOre(node, 400f, node.Ground + Vector3.up, new Vector3(dir.x, 0f, dir.y), true);
                yield return Wait(1.5f);
                lost.Add($"{(Unit.Live(man) ? hp0 - man.hp : hp0):0} of {want:0} at {d:0.0} m");
                ClearSpawned();
                yield return Wait(0.5f);
            }
            sb.AppendLine($"  a full outcrop bursting beside a man on Hold: hp lost {string.Join(", ", lost)} (target: about the rule's figure, never a tenth of it)");
            ReleaseStatics();
            report = "OreTrials.Fire\n" + sb;
        }
    }

    [NoAutoStaticsCleanup]
    public sealed class OreMatchesTrial : MonoBehaviour
    {
        public static string Last, Progress = "no trial running";
        public static int Maps = 4;
        public static float Minutes = 12f;
        readonly int[] lost = new int[GameWorld.MaxSides], diggersLost = new int[GameWorld.MaxSides];
        bool held;
        bool wasSpectate, wasMemory, wasSkip;
        uint wasMap;

        void OnEvent(GameEvent e)
        {
            if (e.kind != GameEventKind.Death || !GameWorld.Instance.IsSide(e.team) || e.unit == null || e.unit.def.building) return;
            lost[e.team]++;
            if (e.unit.def.harvester) diggersLost[e.team]++;
        }

        void OnDestroy()
        {
            if (!held) return;
            MatchSettings.mapSeed = wasMap; MatchSettings.spectate = wasSpectate; MatchSettings.aiMemory = wasMemory; MatchSettings.skipMenu = wasSkip;
            Time.timeScale = 1f;
        }

        IEnumerator Start()
        {
            DontDestroyOnLoad(gameObject);
            held = true;
            wasMap = MatchSettings.mapSeed; wasSpectate = MatchSettings.spectate; wasMemory = MatchSettings.aiMemory; wasSkip = MatchSettings.skipMenu;
            var rng = new System.Random(20261126);
            var sb = new StringBuilder($"OreTrials.Matches: AI against AI at 8x, up to {Minutes:0} game minutes, {Maps} random maps\n");
            int[] sumLost = new int[GameWorld.MaxSides], sumDig = new int[GameWorld.MaxSides], sumBurstKills = new int[GameWorld.MaxSides], sumBurstWorkers = new int[GameWorld.MaxSides];
            int sumBursts = 0, sumStrikes = 0, sumBroken = 0, sumChains = 0; long sumChipped = 0, sumMined = 0; float sumMinutes = 0f;
            for (int m = 0; m < Maps; m++)
            {
                uint mapSeed = (uint)rng.Next(1, int.MaxValue);
                Progress = $"running: map {m + 1} of {Maps} ({mapSeed})";
                MatchSettings.mapSeed = mapSeed;
                MatchSettings.spectate = true;
                MatchSettings.aiMemory = false;
                MatchSettings.skipMenu = false;
                UnityEngine.SceneManagement.SceneManager.LoadScene(UnityEngine.SceneManagement.SceneManager.GetActiveScene().buildIndex);
                yield return null; yield return null;
                GameBootstrap boot = null;
                for (int i = 0; i < 600 && (boot == null || GameWorld.Instance == null); i++) { yield return null; boot = GameBootstrap.Instance; }
                if (boot == null) { sb.AppendLine($"  map {mapSeed}: no GameBootstrap after the reload"); continue; }
                yield return new WaitForSecondsRealtime(1f);
                if (boot.State != MatchState.Playing) boot.StartMatch();
                yield return new WaitForSecondsRealtime(1f);
                var world = GameWorld.Instance;
                lost[0] = lost[1] = diggersLost[0] = diggersLost[1] = 0;
                world.Event += OnEvent;
                Time.timeScale = 8f;
                float t0 = world.time;
                while (world != null && ReferenceEquals(GameWorld.Instance, world) && world.time - t0 < Minutes * 60f && world.winner < 0)
                {
                    Progress = $"running: map {m + 1} of {Maps} ({mapSeed}), {(world.time - t0) / 60f:0.0} min";
                    yield return null;
                }
                Time.timeScale = 1f;
                if (world == null) { sb.AppendLine($"  map {mapSeed}: the world went away"); continue; }
                world.Event -= OnEvent;
                float mins = (world.time - t0) / 60f;
                int mined = world.factions[0].oreMined + world.factions[1].oreMined;
                sb.AppendLine($"  map {mapSeed}: {mins:0.0} min, winner {world.winner}; ore struck {world.OreStrikes}x, bursts {world.OreBursts} ({world.OreChains} set off by another), " +
                              $"outcrops broken {world.OreBroken}, ore lost to fire {world.OreChipped} against {mined} mined; units lost {lost[0]}/{lost[1]} " +
                              $"(to bursts {world.OreBurstKills[0]}/{world.OreBurstKills[1]}), Diggers and other workers lost {diggersLost[0]}/{diggersLost[1]} " +
                              $"(to bursts {world.OreBurstWorkerKills[0]}/{world.OreBurstWorkerKills[1]}), burst harm {world.OreBurstHarm[0]:0}/{world.OreBurstHarm[1]:0} hp");
                for (int t = 0; t < world.SideCount; t++)
                {
                    sumLost[t] += lost[t]; sumDig[t] += diggersLost[t];
                    sumBurstKills[t] += world.OreBurstKills[t]; sumBurstWorkers[t] += world.OreBurstWorkerKills[t];
                }
                sumBursts += world.OreBursts; sumStrikes += world.OreStrikes; sumBroken += world.OreBroken; sumChains += world.OreChains;
                sumChipped += world.OreChipped; sumMined += mined; sumMinutes += mins;
            }
            int allLost = sumLost[0] + sumLost[1], allDig = sumDig[0] + sumDig[1], burstKills = sumBurstKills[0] + sumBurstKills[1], burstWorkers = sumBurstWorkers[0] + sumBurstWorkers[1];
            sb.AppendLine($"  in all ({sumMinutes:0} game minutes): ore struck {sumStrikes}x, bursts {sumBursts} ({sumChains} chained, {(sumMinutes > 0 ? sumBursts / sumMinutes : 0f):0.00} a minute), " +
                          $"outcrops broken {sumBroken}, ore lost to fire {sumChipped} ({(sumMined > 0 ? 100.0 * sumChipped / sumMined : 0):0.0}% of what was mined); " +
                          $"units killed by bursts {burstKills} of {allLost} lost ({(allLost > 0 ? 100f * burstKills / allLost : 0f):0.0}%), workers {burstWorkers} of {allDig} ({(allDig > 0 ? 100f * burstWorkers / allDig : 0f):0.0}%)");
            Last = sb.ToString();
            Debug.Log("[OreMatches] " + Last);
            Destroy(gameObject);
        }
    }
}
