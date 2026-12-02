// MechDeathProbe.cs -- what the Mech's staged death (View/MechWreck, FXDirector.Mech) costs in the
// built player; nothing in a match reads it. Started by BenchmarkRunner:
//
//     StarForge -sfbench 350 -sfplay -sfmechdeath [stand] -sfbenchout <abs>
//
// In the benchmark's match (seed 1000, AI against AI) a bare heavy biped Mech of team 0 is put on
// open ground on team 0's flanks, off the armies' way, the camera is held on it, and it is
// killed every 45 s (first 33 s after the start). The seats alternate: alone (no friend near, so
// the fog closes on its death and FogOfWarRenderer.Glare lifts it), then with eight caped
// riflemen of its side 10-15 m off (outside the breach's 8 m), held in place. `stand` is the
// other arm: the same staging, same spots and times, no kill (the Mech stands through the window
// and is taken away silently at +6 s, as both arms' friends are). The fog is drawn for team 0 in both arms
// (a benchmark is spectated, and a spectator has no fog). Per death: frames from 7 s before the
// kill to 6 s after on the real clock; the kill's frame, the core's, the window's mean, frames over
// 40/100 ms, frames whose game step passed 0.1 s (capes and the Mech banner rest through those),
// cape hitches, GCs, island builds, whether the ground stayed in sight. Report() goes into the
// benchmark report.
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.Text;
using StarForge.Sim;
using StarForge.View;
using StarForge.World;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using Debug = UnityEngine.Debug;

namespace StarForge.Game
{
    // Before BenchmarkRunner (-70), so LateUpdate reads GameWorld.SimMs before it is zeroed.
    [DefaultExecutionOrder(-80)]
    public sealed class MechDeathProbe : MonoBehaviour
    {
        const float FirstKill = 33f, Every = 45f, SpawnLead = 12f, Before = 7f, After = 6f;
        const int Friends = 8;

        // ms is the previous frame's length (unscaledDeltaTime), so scale and sim are the previous frame's too.
        struct Frame { public float t, ms, dt, scale, sim; public int units, proj; }

        sealed class Death
        {
            public int index;
            public bool friends;
            public Vector2 at;
            public float kill = -1f, core = -1f, damageMs, coreAt;
            public int friendsPut, friendsAlive = -1, team0Near = -1, team1Near = -1;
            public int gc0, gc1, isl0, isl1, hitch0, hitch1, capesBefore = -1, capesLow = int.MaxValue, worn = -1;
            public int seen15 = -1, seen5 = -1;
            public float friendMin = -1f, friendMean = -1f, oreDist = -1f, structDist = -1f;
            public int friendsCaped = -1;
            public string backdrop0, backdrop1;
            // ~780 samples a window at the 60 cap: room enough that no window regrows its list (a GC in the count).
            public readonly List<Frame> frames = new List<Frame>(2000);
            public bool done;
        }

        bool kill;
        float t0;
        GameWorld world;
        RTSCamera rig;
        readonly List<Vector2> spots = new List<Vector2>();
        Vector2 facing;
        readonly List<Death> deaths = new List<Death>();
        Death cur;
        Unit mech;
        MechWreck wreck;
        readonly List<Unit> friends = new List<Unit>();
        float nextHold, rankAt = -1f, prevSim, prevScale = 1f;
        int next;
        readonly Stopwatch watch = new Stopwatch();

        int errors;
        string firstError;

        void OnLog(string text, string stack, LogType type)
        {
            if (type != LogType.Error && type != LogType.Exception && type != LogType.Assert) return;
            if (errors++ == 0) firstError = text.Split('\n')[0];
        }

        public void Begin(GameWorld w, RTSCamera r, bool killIt, float start)
        {
            Application.logMessageReceived += OnLog;
            world = w;
            rig = r;
            kill = killIt;
            t0 = start;
            FogOfWarRenderer.DrawWhileSpectating = true;
            Debug.Log($"[MechDeathProbe] {(kill ? "kill" : "stand (no kill)")} arm: a Mech of team 0 every {Every:0} s from {FirstKill:0} s, seats alone/friends in turn, fog drawn for team 0");
        }

        void OnDestroy()
        {
            Application.logMessageReceived -= OnLog;
            FogOfWarRenderer.DrawWhileSpectating = false;
        }

        float Now => Time.realtimeSinceStartup;
        float KillTime(int i) => t0 + FirstKill + Every * i;

        void Update()
        {
            if (world == null || world.Map == null || rig == null) return;
            float now = Now;
            if (spots.Count == 0) { if (world.time < 1f) return; PickSpots(); if (spots.Count == 0) { enabled = false; return; } }
            if (now >= KillTime(next) - SpawnLead) Stage(next++);
            if (cur == null || cur.done) return;
            if (cur.friends && friends.Count > 0)
            {
                if (rankAt > 0f && now >= rankAt)
                {
                    // A promotion seen by the view rolls a cape (81% a rank): rank 3 rolls twice.
                    rankAt = -1f;
                    foreach (var f in friends) if (Unit.Live(f)) f.rank = 3;
                }
                if (now >= nextHold)
                {
                    nextHold = now + 0.5f;
                    // The proxy Commander may take them: held twice a second.
                    world.CmdHold(friends);
                    foreach (var f in friends) if (Unit.Live(f)) f.cooldown = Mathf.Max(f.cooldown, 30f);
                }
            }
            // The kill and core stamps share the frames' clock (Time.unscaledTime, the frame's start): the kill
            // frame's own sample (the frame before's length) then reads 0 and stays out of the kill's span.
            float frameT = Time.unscaledTime;
            if (cur.backdrop0 == null && now >= KillTime(cur.index) - Before) cur.backdrop0 = Backdrop();
            // What is about, a quarter second before the kill: the string stays out of the kill's own frame.
            if (cur.backdrop1 == null && now >= KillTime(cur.index) - 0.25f)
            {
                cur.backdrop1 = Backdrop();
                cur.team0Near = CountNear(0, cur.at, 45f);
                cur.team1Near = CountNear(1, cur.at, 60f);
                cur.worn = InfantryCape.Worn;
                FriendSpread(cur);
                if (cur.friends)
                {
                    int caped = 0;
                    foreach (var f in friends) if (Unit.Live(f) && f.GetComponentInChildren<InfantryCape>() != null) caped++;
                    cur.friendsCaped = caped;
                }
            }
            if (cur.kill < 0f && now >= KillTime(cur.index))
            {
                cur.kill = frameT;
                cur.gc0 = System.GC.CollectionCount(0);
                cur.isl0 = world.Islands != null ? world.Islands.Builds : 0;
                cur.hitch0 = InfantryCape.Hitches;
                if (kill && Unit.Live(mech))
                {
                    cur.coreAt = MechWreck.CoreAt(mech.id);
                    // A finished structure of its own side as the source: no UnderAttack ping (the proxy
                    // Commander answers pings and would walk its army into later windows), no kill credited and
                    // no morale loss (byOwnSide), which the stand arm has none of either. Itself as a fallback.
                    var source = OwnStructure() ?? mech;
                    watch.Restart();
                    world.Damage(mech, 1e7f, cur.at + facing * 30f, source);
                    watch.Stop();
                    cur.damageMs = (float)watch.Elapsed.TotalMilliseconds;
                }
            }
            if (cur.kill > 0f)
            {
                float since = frameT - cur.kill;
                if (since >= 1.5f && cur.seen15 < 0) cur.seen15 = world.Visible(0, cur.at) ? 1 : 0;
                if (since >= 5f && cur.seen5 < 0) cur.seen5 = world.Visible(0, cur.at) ? 1 : 0;
                if (kill && wreck == null && mech != null)
                    foreach (var w in MechWreck.Active) if (w != null && w.unitId == mech.id) { wreck = w; break; }
                if (wreck != null && wreck.Detonated && cur.core < 0f) cur.core = frameT;
                if (since >= After) Close();
            }
        }

        void LateUpdate()
        {
            // Read before BenchmarkRunner's LateUpdate zeroes it; recorded beside the next frame's sample, which
            // is this frame's length.
            float sim = prevSim, scale = prevScale;
            prevSim = GameWorld.SimMs;
            prevScale = GraphicsSettings.currentRenderPipeline is UniversalRenderPipelineAsset u ? u.renderScale : 1f;
            if (cur == null || cur.done || world == null) return;
            float now = Now;
            if (cur.kill < 0f && now < KillTime(cur.index) - Before) return;
            cur.frames.Add(new Frame { t = Time.unscaledTime, ms = Time.unscaledDeltaTime * 1000f, dt = Time.deltaTime, scale = scale, sim = sim,
                                       units = world.units.Count, proj = world.projectiles.Count });
            if (cur.kill > 0f)
            {
                cur.capesLow = Mathf.Min(cur.capesLow, InfantryCape.Simulating);
            }
            else if (now >= KillTime(cur.index) - 1f && cur.capesBefore < 0) cur.capesBefore = InfantryCape.Simulating;
        }

        void Close()
        {
            cur.done = true;
            cur.gc1 = System.GC.CollectionCount(0);
            cur.isl1 = world.Islands != null ? world.Islands.Builds : 0;
            cur.hitch1 = InfantryCape.Hitches;
            int alive = 0;
            foreach (var f in friends) if (Unit.Live(f)) alive++;
            cur.friendsAlive = alive;
            // The stand arm's Mech and both arms' friends go at +6 s: past the window the two arms' matches then
            // differ by nothing (a live Mech of its own counts in team 0's Commander: Perception.mechAlive).
            Clear();
            Debug.Log("[MechDeathProbe] " + Line(cur));
        }

        void Stage(int i)
        {
            if (cur != null && !cur.done) Close();
            Clear();
            var d = new Death { index = i, friends = (i & 1) == 1, at = spots[i % spots.Count] };
            deaths.Add(d);
            cur = d;
            wreck = null;
            Vector2 enemy = world.Map.StartPos(1);
            facing = (enemy - d.at).normalized;
            var design = new MechDesign
            {
                locomotion = MechLocomotion.Biped, frame = MechFrame.Heavy, utility = MechUtility.Sensors,
                className = "Death", pilot = "Probe", callsign = "PROBE", order = "probe"
            };
            design.weapons.AddRange(new[] { MechWeapon.Gatling, MechWeapon.Laser, MechWeapon.Missiles, MechWeapon.Mortar });
            mech = world.TrialMech(0, design, d.at, Mathf.Atan2(facing.x, facing.y), false);
            if (mech != null && mech.mech != null) foreach (var g in mech.mech.guns) g.cooldown = 99f;
            if (d.friends)
            {
                var side = new Vector2(-facing.y, facing.x);
                for (int k = 0; k < Friends; k++)
                {
                    // Round it at 10-15 m, a half ring toward the camera's side and the flanks.
                    float a = (k / (float)(Friends - 1) - 0.5f) * Mathf.PI * 1.2f;
                    float r = 10.5f + (k % 3) * 2f;
                    var p = d.at + (side * Mathf.Sin(a) - facing * Mathf.Cos(a)) * r;
                    p = world.NearestWalkable(p, 4f);
                    if ((p - d.at).magnitude < 9.5f) continue;   // the breach's 8 m and its edge
                    var f = world.Spawn(UnitType.Trooper, 0, p, true, Mathf.Atan2(facing.x, facing.y));
                    if (f == null) continue;
                    f.cooldown = 30f;
                    friends.Add(f);
                }
                d.friendsPut = friends.Count;
                rankAt = Now + 0.5f;
                nextHold = Now + 0.2f;
            }
            d.oreDist = Nearest(world.OreNodes, d.at, false);
            d.structDist = Nearest(world.units, d.at, true);
            rig.JumpTo(d.at - facing * 6f);
            rig.ZoomTo(48f);
            Debug.Log(string.Format(CultureInfo.InvariantCulture, "[MechDeathProbe] death {0} ({1}) staged at {2:0.0},{3:0.0}, kill at {4:0.0} s",
                i + 1, d.friends ? "friends near" : "alone", d.at.x, d.at.y, KillTime(i) - t0));
        }

        /// <summary>The last staging's Mech (stand arm) and friends go without a death: nothing is raised.
        /// Out of `units` first, as the Editor trials take theirs (MechTrials).</summary>
        void Clear()
        {
            if (mech != null && !mech.dying) { world.units.Remove(mech); Destroy(mech.gameObject); }
            mech = null;
            foreach (var f in friends) if (f != null && !f.dying) { world.units.Remove(f); Destroy(f.gameObject); }
            friends.Clear();
        }

        Unit OwnStructure()
        {
            foreach (var u in world.units)
                if (Unit.Live(u) && u.team == 0 && u.def.building && u.Complete) return u;
            return null;
        }

        void FriendSpread(Death d)
        {
            if (!d.friends || mech == null) return;
            int n = 0;
            float sum = 0f, min = float.MaxValue;
            foreach (var f in friends)
            {
                if (!Unit.Live(f)) continue;
                float r = (f.pos - mech.pos).magnitude;
                sum += r; min = Mathf.Min(min, r); n++;
            }
            if (n > 0) { d.friendMin = min; d.friendMean = sum / n; }
        }

        /// <summary>What else burns or lies about that the window may see: Mech wrecks, burning plants and grass.</summary>
        string Backdrop()
        {
            var veg = world.Plants;
            return string.Format(CultureInfo.InvariantCulture, "wrecks {0}, plants burning {1}, grass cells burning {2}",
                MechWreck.Active.Count, veg != null ? veg.burning.Count : 0, veg != null ? veg.burningGrass.Count : 0);
        }

        /// <summary>Distance to the nearest live unit of the list (structures only if asked), -1 if none.
        /// The Mech's blast strikes ore within 9 m of its edge (GameWorld.Ore), in the kill arm only.</summary>
        float Nearest(List<Unit> list, Vector2 at, bool structures)
        {
            float best = float.MaxValue;
            foreach (var u in list)
                if (Unit.Live(u) && u != mech && (!structures || u.def.building))
                    best = Mathf.Min(best, (u.pos - at).magnitude);
            return best == float.MaxValue ? -1f : best;
        }

        int CountNear(int team, Vector2 at, float r)
        {
            int n = 0;
            foreach (var u in world.units)
                if (Unit.Live(u) && u.team == team && u != mech && !friends.Contains(u) && (u.pos - at).sqrMagnitude < r * r) n++;
            return n;
        }

        /// <summary>Open, dry, walkable ground 45-120 m from team 0's start, off the line between the two
        /// starts (the armies' way) and clear of ore, spots 40 m apart: from the map alone, so both arms of a
        /// pair stage on the same ground. The bases sit ~60 m from the map's corners (MapGenerator.BaseA), so
        /// there is no ground behind a base: the flanks are used. Rules relax in steps until 4 spots are found;
        /// the log names the step and counts each refusal.</summary>
        void PickSpots()
        {
            var map = world.Map;
            Vector2 home = map.StartPos(0), enemy = map.StartPos(1), away = (home - enemy).normalized;
            // strict first, then looser: off the A-B line, margin to the edge, open radius, ore clearance
            float[] offLine = { 45f, 32f, 22f };
            float[] margin = { 25f, 20f, 16f };
            float[] openR = { 10f, 8f, 6f };
            float[] oreGap = { 15f, 12f, 10f };
            int[] refused = new int[7];
            int step = 0;
            for (; step < offLine.Length; step++)
            {
                spots.Clear();
                System.Array.Clear(refused, 0, refused.Length);
                for (float dist = 45f; dist <= 120f; dist += 12.5f)
                    for (int deg = 0; deg < 360; deg += 10)
                    {
                        if (spots.Count >= 8) break;
                        float a = deg * Mathf.Deg2Rad;
                        var b = home + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * dist;
                        if (!map.InBounds(b, margin[step])) { refused[0]++; continue; }
                        if ((b - enemy).magnitude < (b - home).magnitude + 50f) { refused[1]++; continue; }
                        if (DistToSegment(b, home, enemy) < offLine[step]) { refused[2]++; continue; }
                        if (map.WaterDepth(b) > -0.5f || !world.CanPlace(UnitType.Sentinel, b)) { refused[3]++; continue; }
                        bool open = true;
                        for (int k = 0; k < 8 && open; k++)
                        {
                            float ka = k * Mathf.PI * 0.25f;
                            var o = b + new Vector2(Mathf.Cos(ka), Mathf.Sin(ka)) * openR[step];
                            if (!world.Walkable(o, 1f) || map.WaterDepth(o) > -0.3f) open = false;
                        }
                        if (!open) { refused[4]++; continue; }
                        float ore = Nearest(world.OreNodes, b, false);
                        if (ore >= 0f && ore < oreGap[step]) { refused[5]++; continue; }
                        foreach (var q in spots) if ((q - b).sqrMagnitude < 40f * 40f) { open = false; break; }
                        if (!open) { refused[6]++; continue; }
                        spots.Add(b);
                    }
                if (spots.Count >= 4) break;
            }
            if (step == offLine.Length) step--;
            // A wreck lies 62 s and burns 40 s after its core, and kills are 45 s apart: order the spots round the
            // home and take them half the round apart in turn, so the last death's wreck and fires stay out of the
            // next one's view.
            spots.Sort((p, q) => Bearing(p, home, away).CompareTo(Bearing(q, home, away)));
            var order = new List<Vector2>(spots.Count);
            int half = (spots.Count + 1) / 2;
            for (int k = 0; k < half; k++)
            {
                order.Add(spots[k]);
                if (k + half < spots.Count) order.Add(spots[k + half]);
            }
            spots.Clear();
            spots.AddRange(order);
            var sb = new StringBuilder();
            float nearest = float.MaxValue;
            for (int k = 0; k < spots.Count; k++)
            {
                sb.Append(string.Format(CultureInfo.InvariantCulture, " {0:0.0},{1:0.0}", spots[k].x, spots[k].y));
                if (k > 0) nearest = Mathf.Min(nearest, (spots[k] - spots[k - 1]).magnitude);
            }
            Debug.Log(string.Format(CultureInfo.InvariantCulture,
                "[MechDeathProbe] {0} spots (rule step {1}: off the line {2:0} m, edge {3:0} m, open {4:0} m, ore {5:0} m) in staging order:{6}; " +
                "nearest consecutive pair {7:0} m; home {8:0.0},{9:0.0}, enemy {10:0.0},{11:0.0}, map {12:0}; " +
                "refused: edge {13}, toward the enemy {14}, on the line {15}, wet or unplaceable {16}, not open {17}, by ore {18}, near another {19}",
                spots.Count, step, offLine[step], margin[step], openR[step], oreGap[step], sb, nearest == float.MaxValue ? 0f : nearest,
                home.x, home.y, enemy.x, enemy.y, world.MapSize,
                refused[0], refused[1], refused[2], refused[3], refused[4], refused[5], refused[6]));
        }

        static float DistToSegment(Vector2 p, Vector2 a, Vector2 b)
        {
            var ab = b - a;
            float t = Mathf.Clamp01(Vector2.Dot(p - a, ab) / Mathf.Max(1e-4f, ab.sqrMagnitude));
            return (p - (a + ab * t)).magnitude;
        }

        static float Bearing(Vector2 p, Vector2 home, Vector2 away)
        {
            var v = p - home;
            return Mathf.Atan2(away.x * v.y - away.y * v.x, away.x * v.x + away.y * v.y);
        }

        // ------------------------------------------------------------ the numbers
        struct Span { public int n, over40, over100, longStep; public float meanMs, worst, worstAt, scale, simMax, simMean, units, proj; }

        static Span Measure(Death d, float from, float to)
        {
            var s = new Span { worstAt = float.NaN };
            double sum = 0, sc = 0, sim = 0, un = 0, pr = 0;
            foreach (var f in d.frames)
            {
                float rel = f.t - d.kill;
                if (rel <= from || rel > to) continue;
                s.n++;
                sum += f.ms;
                sc += f.scale;
                if (f.ms > 40f) s.over40++;
                if (f.ms > 100f) s.over100++;
                if (f.dt > 0.1f) s.longStep++;
                if (f.ms > s.worst) { s.worst = f.ms; s.worstAt = rel; }
                s.simMax = Mathf.Max(s.simMax, f.sim);
                sim += f.sim; un += f.units; pr += f.proj;
            }
            s.meanMs = s.n > 0 ? (float)(sum / s.n) : 0f;
            s.scale = s.n > 0 ? (float)(sc / s.n) : 0f;
            s.simMean = s.n > 0 ? (float)(sim / s.n) : 0f;
            s.units = s.n > 0 ? (float)(un / s.n) : 0f;
            s.proj = s.n > 0 ? (float)(pr / s.n) : 0f;
            return s;
        }

        /// <summary>The first frame recorded after rel, whatever its length: a kill frame over 0.6 s is stamped
        /// past the kill's span and would leave it.</summary>
        static float FirstAfter(Death d, float rel)
        {
            foreach (var f in d.frames) if (f.t - d.kill > rel) return f.ms;
            return 0f;
        }

        static float KillWorst(Death d) => Mathf.Max(Measure(d, 0f, 0.6f).worst, FirstAfter(d, 0f));

        static float CoreWorst(Death d)
        {
            float c = d.core - d.kill;
            return Mathf.Max(Measure(d, c - 0.001f, c + 0.6f).worst, FirstAfter(d, c - 0.001f));
        }

        static string Fps(Span s) => s.n == 0 ? "n/a" : (1000f / Mathf.Max(0.01f, s.meanMs)).ToString("0.0", CultureInfo.InvariantCulture);

        string Line(Death d)
        {
            if (d.kill < 0f) return $"death {d.index + 1}: never reached its kill";
            var pre = Measure(d, -Before, -0.5f);
            var win = Measure(d, -0.5f, After);
            var k = Measure(d, 0f, 0.6f);
            string core = "no core";
            if (d.core > 0f)
            {
                float c = d.core - d.kill;
                core = string.Format(CultureInfo.InvariantCulture, "core at +{0:0.00} s (scheduled {1:0.00}): worst {2:0} ms", c, d.coreAt, CoreWorst(d));
            }
            else if (kill) core = "core not seen";
            var inv = CultureInfo.InvariantCulture;
            var sb = new StringBuilder(640);
            sb.AppendFormat(inv, "death {0} ({1}, {2}) at {3:0},{4:0}: ", d.index + 1, d.friends ? "friends near" : "alone", kill ? "killed" : "standing", d.at.x, d.at.y);
            sb.AppendFormat(inv, "before {0} fps ({1} frames, worst {2:0} ms); ", Fps(pre), pre.n, pre.worst);
            sb.AppendFormat(inv, "death window {0} fps (mean {1:0.0} ms, {2} frames, scale {3:0.00}), worst {4:0} ms at {5:+0.00;-0.00} s, ",
                Fps(win), win.meanMs, win.n, win.scale, win.worst, win.worstAt);
            sb.AppendFormat(inv, "over 40 ms {0}, over 100 ms {1}, game step over 0.1 s {2}; ", win.over40, win.over100, win.longStep);
            sb.AppendFormat(inv, "kill frame worst {0:0} ms (Damage call incl. its synchronous Death handlers {1:0.0} ms, sim max {2:0.0} ms); {3}; ",
                KillWorst(d), d.damageMs, k.simMax, core);
            sb.AppendFormat(inv, "background before/window: sim {0:0.00}/{1:0.00} ms, units {2:0}/{3:0}, projectiles {4:0}/{5:0}; ",
                pre.simMean, win.simMean, pre.units, win.units, pre.proj, win.proj);
            sb.AppendFormat(inv, "cape hitches +{0}, capes as cloth {1} before / {2} lowest ({3} worn); GCs {4}, island builds {5}; ",
                d.hitch1 - d.hitch0, d.capesBefore, d.capesLow == int.MaxValue ? -1 : d.capesLow, d.worn, d.gc1 - d.gc0, d.isl1 - d.isl0);
            sb.AppendFormat(inv, "ground in team 0's fog grid +1.5 s {0}, +5 s {1}; ",
                d.seen15 < 0 ? "?" : d.seen15 == 1 ? "seen" : "fogged", d.seen5 < 0 ? "?" : d.seen5 == 1 ? "seen" : "fogged");
            if (d.friends)
                sb.AppendFormat(inv, "friends {0} of {1} alive at the close, caped {2} of {1}, {3:0.0} m nearest / {4:0.0} m mean just before the kill; ",
                    d.friendsAlive < 0 ? 0 : d.friendsAlive, d.friendsPut, d.friendsCaped, d.friendMin, d.friendMean);
            sb.AppendFormat(inv, "other team-0 units within 45 m {0}, team-1 within 60 m {1}; nearest ore {2:0} m, structure {3:0} m; backdrop at -7 s: {4}; at -0.25 s: {5}",
                d.team0Near, d.team1Near, d.oreDist, d.structDist, d.backdrop0 ?? "?", d.backdrop1 ?? "?");
            return sb.ToString();
        }

        public string Report()
        {
            if (cur != null && !cur.done && cur.kill > 0f && Now - cur.kill > 0.6f) Close();
            var sb = new StringBuilder();
            sb.AppendLine($"mech death probe ({(kill ? "kill" : "stand: no kill")} arm): {deaths.Count} staged, {spots.Count} spots; errors in the run {errors}" + (firstError != null ? " first: " + firstError : ""));
            foreach (var d in deaths) if (d.done) sb.AppendLine("  " + Line(d));
            // Per seat over the deaths after the first (the first carries first-use costs).
            foreach (bool fr in new[] { false, true })
            {
                int n = 0, o100 = 0, steps = 0;
                double win = 0, pre = 0, worstKill = 0, worstCore = 0, worstAll = 0, simPre = 0, simWin = 0, unPre = 0, unWin = 0;
                foreach (var d in deaths)
                {
                    if (!d.done || d.index == 0 || d.friends != fr) continue;
                    var w = Measure(d, -0.5f, After);
                    var p = Measure(d, -Before, -0.5f);
                    n++;
                    win += w.meanMs;
                    pre += p.meanMs;
                    simPre += p.simMean; simWin += w.simMean; unPre += p.units; unWin += w.units;
                    worstKill = System.Math.Max(worstKill, KillWorst(d));
                    worstAll = System.Math.Max(worstAll, w.worst);
                    if (d.core > 0f) worstCore = System.Math.Max(worstCore, CoreWorst(d));
                    o100 += w.over100;
                    steps += w.longStep;
                }
                if (n == 0) continue;
                sb.AppendLine(string.Format(CultureInfo.InvariantCulture,
                    "  {0} (deaths 2+, {1}): window {2:0.0} fps, before {3:0.0} fps; worst kill frame {4:0} ms, worst core frame {5}, worst in window {6:0} ms; over 100 ms {7}, game steps over 0.1 s {8}; " +
                    "sim before/window {9:0.00}/{10:0.00} ms, units {11:0}/{12:0}",
                    fr ? "friends near" : "alone", n, 1000.0 * n / win, 1000.0 * n / pre, worstKill, kill ? worstCore.ToString("0", CultureInfo.InvariantCulture) + " ms" : "-", worstAll, o100, steps,
                    simPre / n, simWin / n, unPre / n, unWin / n));
            }
            return sb.ToString().TrimEnd();
        }
    }
}
