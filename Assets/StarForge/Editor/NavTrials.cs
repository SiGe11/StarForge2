// NavTrials.cs: orders under a NavMesh rebuild (backlog 115). Target in Scripts/World/CLAUDE.md, Navigation areas.
using System.Collections;
using System.Collections.Generic;
using System.Text;
using UnityEditor;
using UnityEngine;
using UnityEngine.AI;
using StarForge.Sim;
using StarForge.World;
using Unity.Scripting.LifecycleManagement;

namespace StarForge.EditorTools
{
    [NoAutoStaticsCleanup]
    public static class NavTrials
    {
        /// <summary>Play, under a minute at 3x, on a held map (TacticalTrials.UseSeed1000 before play, ClearSeed after). Men,
        /// Skimmers and Maulers sent through trees felled beside them, their order asked again while each rebuild runs, so it lands
        /// on ways being worked out and takes them (only those: a man on his way Unity re-paths itself). Goals on open
        /// ground, cut off from them (a partial path, long to work out: where nearly all are taken) built over on the way, and men turned back just after a rebuild. A man robbed of his way is not asked again. Good: 0 dropped (order ended
        /// with over 4 m still to walk), 0 standing with no way, at least 10 paths taken a run, and 30 over the runs together (7 of the first fix's 81 dropped); over 2 held up on a way they have: not judged.</summary>
        public static string Rebuild()
        {
            if (!EditorApplication.isPlaying) return "not playing";
            var old = Object.FindAnyObjectByType<NavRebuildTrial>();
            if (old != null) Object.Destroy(old.gameObject);
            new GameObject("NavRebuildTrial").AddComponent<NavRebuildTrial>();
            return "staging; call RebuildReport in about a minute";
        }

        public static string RebuildReport()
        {
            var r = Object.FindAnyObjectByType<NavRebuildTrial>();
            return r == null ? "no trial running" : r.report;
        }
    }

    /// <summary>Looks before GameWorld (-50) ticks: what a unit's agent reads at the moment KeepGoing judges it.</summary>
    [DefaultExecutionOrder(-60)]
    public sealed class NavRebuildTrial : BugTrial
    {
        enum Way { BuiltOver, CutOff, Open, Turned }
        static readonly int[] Cases = { 4, 8, 6, 6 };
        const float Left = 4f, Cap = 45f;

        sealed class Man { public Unit u; public bool had, done, robbed, turned; public Vector2 from; public int atFeet; public float still; public string was = ""; }
        readonly List<Man> men = new List<Man>();
        readonly StringBuilder log = new StringBuilder();
        readonly int[] lost = new int[4], sent = new int[4], dropped = new int[4], going = new int[4], fell = new int[4], jostling = new int[4], ended = new int[4], held = new int[4];
        readonly float[] stoodMost = new float[4], idleAt = new float[4];
        readonly List<int> near = new List<int>();
        readonly Dictionary<string, int> lostHow = new Dictionary<string, int>();
        static readonly System.Reflection.FieldInfo RebuildField = typeof(GameWorld).GetField("navRebuild", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
        bool Rebuilding => RebuildField?.GetValue(world) is AsyncOperation op && !op.isDone;
        string lostNote = "";
        static readonly System.Reflection.FieldInfo EmptyField = typeof(Unit).GetField("keepEmpty", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance),
            RefusedField = typeof(Unit).GetField("keepRefused", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
        readonly HashSet<Unit> bogusMen = new HashSet<Unit>();
        int emptyMost, refusedMost, bogusMost, turned, turnRefused, noWayThere;
        int bogus, again, felled, way, atSelf, partial, logged;

        void Update()
        {
            if (world == null) return;
            foreach (var m in men)
            {
                var u = m.u;
                if (m.done) continue;
                if (!Unit.Live(u) || u.wounded) { m.done = true; fell[way]++; continue; }
                var a = u.agent;
                if (u.order != Order.Move)
                {
                    m.done = true;
                    float left = ToWalk(u);
                    idleAt[way] = Mathf.Max(idleAt[way], left <= Left ? left : 0f);
                    if (left <= Left) { ended[way]++; continue; }
                    dropped[way]++;
                    if (logged++ < 12) log.AppendLine($"  DROPPED {(Way)way} {u.Type}#{u.id} t={world.time:0.0}: {left:0.0} m still to walk, {u.Dist(u.orderPos):0.0} m from the goal");
                    continue;
                }
                bool has = a.hasPath || a.pathPending, none = !has;
                if (none && m.had) lostNote = $"{m.was} -> none {a.pathStatus}, rebuilding {Rebuilding}";
                m.was = $"{(a.hasPath ? "path" : "no path")}{(a.pathPending ? "+pending" : "")} {a.pathStatus}";
                if (m.had && none && ToWalk(u) > Left)
                {
                    lost[way]++;
                    m.robbed = true;
                    lostHow.TryGetValue(lostNote, out int c); lostHow[lostNote] = c + 1;
                    var d = a.destination - u.transform.position;
                    if (new Vector2(d.x, d.z).magnitude < 1.5f) atSelf++;
                    if (a.pathStatus == NavMeshPathStatus.PathPartial) partial++;
                }
                m.had = has;
                m.still = u.Velocity.sqrMagnitude < 0.04f ? m.still + Time.deltaTime : 0f;
                if (m.still > stoodMost[way] && ToWalk(u) > Left) stoodMost[way] = m.still;
                if (a.hasPath && !a.pathPending && Vector3.Distance(a.pathEndPosition, u.transform.position) < 1.5f && ToWalk(u) > Left) { bogus++; bogusMen.Add(u); bogusMost = Mathf.Max(bogusMost, ++m.atFeet); }
                else m.atFeet = 0;
                if (EmptyField != null) emptyMost = Mathf.Max(emptyMost, (int)EmptyField.GetValue(u));
                if (RefusedField != null) refusedMost = Mathf.Max(refusedMost, (int)RefusedField.GetValue(u));
            }
        }

        /// <summary>Metres of way left to as near his goal as the ground allows now, by a path of the trial's own.</summary>
        float ToWalk(Unit u)
        {
            int mask = u.agent.areaMask;
            if (!NavMesh.SamplePosition(map.Ground(u.orderPos), out var to, 10f, mask) ||
                !NavMesh.SamplePosition(u.transform.position, out var from, 3f, mask)) return u.Dist(u.orderPos);
            // No answer is no arrival: then as the crow flies.
            var p = new NavMeshPath();
            return NavMesh.CalculatePath(from.position, to.position, mask, p) && p.status != NavMeshPathStatus.PathInvalid ? Length(p) : u.Dist(u.orderPos);
        }

        static float Length(NavMeshPath p)
        {
            float l = 0f;
            var c = p.corners;
            for (int i = 1; i < c.Length; i++) l += Vector3.Distance(c[i - 1], c[i]);
            return l;
        }

        /// <summary>What holds a man who has a way: his agent told to stop, a neighbour, a wall.</summary>
        string Holding(Unit u)
        {
            var a = u.agent;
            var near = new System.Text.StringBuilder();
            foreach (var o in world.units)
                if (o != u && Unit.Live(o) && u.Dist(o) - o.def.radius < 3f) near.Append($" {o.Type}#{o.id} {u.Dist(o):0.0} m {o.order};");
            NavMesh.FindClosestEdge(u.transform.position, out var edge, a.areaMask);
            Vector3 c = a.steeringTarget - u.transform.position;
            return $"; at {u.pos}, stopped {a.isStopped}, speed {a.speed:0.0}, wants {a.desiredVelocity.magnitude:0.0}, goes {a.velocity.magnitude:0.0}, next corner {new Vector2(c.x, c.z).magnitude:0.0} m, edge {edge.distance:0.00} m, off mesh link {a.isOnOffMeshLink}, mode {u.mode}, near:{near}";
        }

        /// <summary>His own goal, only to a man who has never lost his way: an order asked again starts his counts afresh,
        /// so one robbed must get there on the order he had.</summary>
        void Again(List<Unit> group)
        {
            foreach (var u in group)
                if (!men.Exists(m => m.u == u && m.robbed) && Unit.Live(u) && !u.wounded && u.order == Order.Move && u.agent.isOnNavMesh && (u.agent.hasPath || u.agent.pathPending))
                    world.CmdMove(new List<Unit> { u }, u.orderPos, false);
        }

        /// <summary>Men on their way sent back where they came from, each once, spread over the 1.5 s after a rebuild, when Unity
        /// may refuse the request and leave them the way before.</summary>
        void TurnBack(float since)
        {
            foreach (var m in men)
            {
                var u = m.u;
                if (m.done || m.turned || !Unit.Live(u) || u.order != Order.Move || !u.agent.hasPath || since < u.id % 6 * 0.25f || since > 1.5f) continue;
                if (u.Dist(m.from) < 12f || ToWalk(u) < 12f) continue;
                m.turned = true; turned++;
                world.CmdMove(new List<Unit> { u }, m.from, false);
                if (u.agent.hasPath && !u.agent.pathPending) turnRefused++;
            }
        }

        void FellBeside(List<Unit> group, Vector2 side)
        {
            var veg = world.Plants;
            int tree = -1; float best = 14f;
            foreach (var u in group)
            {
                if (!Unit.Live(u) || u.order != Order.Move) continue;
                foreach (int i in veg.PlantsNear(u.pos, best, near))
                {
                    float d = (veg.Pos2(i) - u.pos).magnitude;
                    if (veg.Blocks(i) && d < best) { best = d; tree = i; }
                }
            }
            if (tree >= 0) { veg.Fell(world, tree, side); felled++; }
        }

        static float FromWay(NavMeshPath p, Vector2 at)
        {
            float best = float.MaxValue;
            var c = p.corners;
            for (int i = 1; i < c.Length; i++)
            {
                Vector2 a = new Vector2(c[i - 1].x, c[i - 1].z), ab = new Vector2(c[i].x, c[i].z) - a;
                float t = ab.sqrMagnitude < 1e-6f ? 0f : Mathf.Clamp01(Vector2.Dot(at - a, ab) / ab.sqrMagnitude);
                best = Mathf.Min(best, (a + ab * t - at).magnitude);
            }
            return best;
        }

        /// <summary>A blocking tree with a way of 30-80 m past it, from open ground 20-26 m off.</summary>
        bool Stage(System.Random rng, Way w, out int tree, out Vector2 from, out Vector2 goal)
        {
            tree = -1; from = goal = default;
            var veg = world.Plants;
            var path = new NavMeshPath();
            for (int tries = 0; tries < (w == Way.Turned ? 20000 : 6000); tries++)
            {
                int i = rng.Next(veg.plants.Length);
                if (!veg.Blocks(i)) continue;
                var t = veg.Pos2(i);
                if (!map.InBounds(t, 40f) || (t - map.StartPos(0)).magnitude < 60f || (t - map.StartPos(1)).magnitude < 60f) continue;
                float ang = (float)rng.NextDouble() * Mathf.PI * 2f, off = 20f + (float)rng.NextDouble() * 6f;
                var d = new Vector2(Mathf.Cos(ang), Mathf.Sin(ang));
                Vector2 a = t - d * off, b = t + d * (w == Way.CutOff ? 14f + (float)rng.NextDouble() * 26f : 24f);
                if (!map.InBounds(b, 20f) || !world.Walkable(a, 2f) || !world.OnMainGround(a, out _)) continue;
                bool joined = world.Reaches(a, b);
                if (w == Way.CutOff ? joined || !world.Walkable(b, 1f) : !joined || !world.Walkable(b, 2f)) continue;
                if (w == Way.BuiltOver && !world.CanPlace(UnitType.Garrison, b)) continue;
                if (!NavMesh.CalculatePath(map.Ground(a), map.Ground(b), GameWorld.GroundAreas, path)) continue;
                if (path.status != (w == Way.CutOff ? NavMeshPathStatus.PathPartial : NavMeshPathStatus.PathComplete)) continue;
                float len = Length(path);
                if (len < 30f || len > 80f || (w != Way.Turned && FromWay(path, t) > 4f)) continue;
                tree = i; from = a; goal = b;
                return true;
            }
            return false;
        }

        IEnumerator Start()
        {
            yield return EnsureMatch();
            if (!Ready) { report = "no match running"; yield break; }
            HoldStatics();
            bool reach = GameWorld.ReachabilityOff;
            var rng = new System.Random(115);
            int staged = 0, wanted = 0, rebuilds = GameWorld.NavRebuildsStarted;
            for (way = 0; way < 4; way++)
            {
                wanted += Cases[way];
                report = $"running: {(Way)way}";
                // Every way of a kind at once: the rebuilds are the match's, one every 1.5 s at most.
                var trees = new List<int>(); var sides = new List<Vector2>(); var goals = new List<Vector2>(); var groups = new List<List<Unit>>();
                for (int n = 0; n < Cases[way]; n++)
                {
                    if (!Stage(rng, (Way)way, out int tree, out var from, out var goal) || trees.Contains(tree)) { log.AppendLine($"  no place left for {(Way)way} {n + 1}"); continue; }
                    staged++;
                    var d = (goal - from).normalized;
                    var side = new Vector2(-d.y, d.x);
                    var all = new List<Unit>();
                    for (int k = 0; k < 6; k++)
                        all.Add(Put(k < 4 ? UnitType.Trooper : k == 5 && way != (int)Way.CutOff ? UnitType.Mauler : UnitType.Skimmer, 0, world.NearestWalkable(from + side * ((k % 3 - 1) * 2f) - d * (k / 3 * 2f), 4f)));
                    trees.Add(tree); sides.Add(side); goals.Add(goal); groups.Add(all);
                }
                yield return Wait(0.5f);
                // Cut off: the order as it was before goals were put on the unit's own ground, one at a time.
                GameWorld.ReachabilityOff = way == (int)Way.CutOff;
                for (int n = 0; n < groups.Count; n++)
                {
                    if (way == (int)Way.CutOff) foreach (var u in groups[n]) world.CmdMove(new List<Unit> { u }, goals[n], false);
                    else world.CmdMove(groups[n], goals[n], false);
                    // One put down on the wrong side of a ledge has a long way round: not this trial's.
                    foreach (var u in groups[n]) if (ToWalk(u) < 90f) { men.Add(new Man { u = u, from = u.pos }); sent[way]++; }
                }
                GameWorld.ReachabilityOff = reach;
                bool wasRebuilding = false; float rebuiltAt = -99f;
                float until = world.time + Cap, next = world.time + 1f, build = world.time + 3f;
                while (incomplete == null && world.time < until && men.Exists(m => !m.done && ToWalk(m.u) > Left))
                {
                    // As a Mauler goes through a wood beside them: a tree by each group down before every rebuild.
                    if (world.time >= next)
                    {
                        next = world.time + 1.6f;
                        for (int n = 0; n < groups.Count; n++) FellBeside(groups[n], sides[n]);
                    }
                    if (way == (int)Way.BuiltOver && world.time >= build)
                    {
                        build = float.MaxValue;
                        foreach (var g in goals) Put(UnitType.Garrison, 0, g);
                    }
                    // The same order asked again, a group a frame, while a rebuild runs: some way is being worked out as it lands.
                    bool now = Rebuilding;
                    if (wasRebuilding && !now) rebuiltAt = world.time;
                    wasRebuilding = now;
                    if (way == (int)Way.Turned) TurnBack(world.time - rebuiltAt);
                    else if (now)
                    {
                        GameWorld.ReachabilityOff = way == (int)Way.CutOff;
                        Again(groups[again++ % groups.Count]);
                        GameWorld.ReachabilityOff = reach;
                    }
                    yield return null;
                }
                yield return Wait(12f);   // time to end the order at the goal, jostled or not
                foreach (var m in men)
                    if (!m.done && ToWalk(m.u) <= Left)   // at the end of his way, among the others
                    {
                        if (Unit.Live(m.u) && !m.u.agent.hasPath && !m.u.agent.pathPending) noWayThere++; else jostling[way]++;
                    }
                    else if (!m.done)
                    {
                        if (m.u.agent.hasPath) held[way]++; else going[way]++;   // held up on a way he has (a crowd): no lost order
                        log.AppendLine($"  NOT THERE {(Way)way} {m.u.Type}#{m.u.id}: {ToWalk(m.u):0.0} m to walk, path {m.u.agent.hasPath} {m.u.agent.pathStatus}, pending {m.u.agent.pathPending}, {m.u.order}, target {(m.u.target != null ? m.u.target.Type.ToString() : "none")}, stood {m.still:0.0} s{Holding(m.u)}");
                    }
                men.Clear();
                ClearSpawned();
                if (incomplete != null) { report = log.ToString(); yield break; }
                yield return Wait(1.6f);   // the next kind's rebuild its own
            }
            int L = lost[0] + lost[1] + lost[2] + lost[3], D = dropped[0] + dropped[1] + dropped[2] + dropped[3], G = going[0] + going[1] + going[2] + going[3];
            int H = held[0] + held[1] + held[2] + held[3];
            var sb = new StringBuilder();
            sb.AppendLine($"{(staged < 12 || L < 10 || H > 2 ? "NOT JUDGED" : D + G + noWayThere == 0 ? "PASS" : "FAIL")}: map {map.seed}, {staged} of {wanted} ways, {felled} trees felled, {GameWorld.NavRebuildsStarted - rebuilds} rebuilds, {L} paths taken, {D} orders dropped, {G} standing with no way, {held[0] + held[1] + held[2] + held[3]} held up on a way they have, {ended[0] + ended[1] + ended[2] + ended[3]} ended at their goal, {jostling[0] + jostling[1] + jostling[2] + jostling[3]} there but not Idle yet (on a way still), {noWayThere} there, not Idle and with no way");
            for (int i = 0; i < 4; i++)
                sb.AppendLine($"  {(Way)i}: sent {sent[i]}, paths taken {lost[i]}, dropped {dropped[i]}, standing with no way {going[i]}, held up {held[i]}, at the end but not Idle {jostling[i]}, fallen {fell[i]}, ended there {ended[i]} (at most {idleAt[i]:0.0} m short), longest stand on the way {stoodMost[i]:0.0} s");
            sb.AppendLine($"  at the taking: agent.destination at the unit itself {atSelf} of {L}, status still partial {partial}; frames with a way ending at the unit itself, far from its goal: {bogus}, {bogusMen.Count} men, {bogusMost} on end at most");
            sb.AppendLine($"  most empty answers {emptyMost}, most refusals on end {refusedMost} (100 give up, with no new rebuild); turned back {turned}, {turnRefused} of them refused and left the way before");
            foreach (var kv in lostHow) sb.AppendLine($"    {kv.Value}x {kv.Key}");
            report = sb.Append(log).ToString();
            ReleaseStatics();
        }

        protected override void OnDestroy()
        {
            GameWorld.ReachabilityOff = false;
            base.OnDestroy();
        }
    }
}
