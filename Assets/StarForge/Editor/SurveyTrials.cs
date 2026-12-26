// SurveyTrials.cs -- research (backlog 34, docs/research-design.md section 11; World/GameWorld.Survey). Play mode, polled, or
// without the Editor: python3 Tools/lab.py run SurveyTrials.Rules --fast
//   Rules      check 1: readings, the cap, the post, its sheets, a barred field; target 0 failed
//   Stake      check 3: 8 staked Troopers against 8 without, 35 m, open ground, 40 fights; target 60-70% won
//   Guns       check 4: a Thumper behind a ridge and a Marksman at 55 m; shown within 1 s, gone 5 s after the last shot
//   Watch      check 5: a man standing 15 m from a read outcrop seen, one lying at 8 m not, 40 outcrops
//   WatchCost  check 5: sight's milliseconds with 40 outcrops watching against none (by the real clock); +10% at most
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using System.Text;
using UnityEditor;
using UnityEngine;
using StarForge.Game;
using StarForge.Sim;
using StarForge.World;

namespace StarForge.EditorTools
{
    public static class SurveyTrials
    {
        public static string Rules() => Stage<SurveyRules>("Rules");
        public static string RulesReport() => Report<SurveyRules>();
        public static string Stake() => Stage<SurveyStake>("Stake");
        public static string StakeReport() => Report<SurveyStake>();
        public static string Guns() => Stage<SurveyGuns>("Guns");
        public static string GunsReport() => Report<SurveyGuns>();
        public static string Watch() => Stage<SurveyWatch>("Watch");
        public static string WatchReport() => Report<SurveyWatch>();
        public static string WatchCost() => Stage<SurveyWatchCost>("WatchCost");
        public static string WatchCostReport() => Report<SurveyWatchCost>();

        static string Stage<T>(string name) where T : BugTrial
        {
            if (!EditorApplication.isPlaying) return "not playing";
            var old = Object.FindAnyObjectByType<T>();
            if (old != null) Object.Destroy(old.gameObject);
            new GameObject("Survey" + name).AddComponent<T>();
            return $"staging; call {name}Report in about a minute";
        }

        static string Report<T>() where T : BugTrial
        {
            var t = Object.FindAnyObjectByType<T>();
            return t != null ? t.report : "no trial running";
        }
    }

    public abstract class SurveyTrial : TacticalTrial
    {
        protected const BindingFlags Hidden = BindingFlags.Instance | BindingFlags.NonPublic;

        protected static void Set(object o, string field, object v) => o.GetType().GetField(field, Hidden).SetValue(o, v);
        protected static T Get<T>(object o, string field) => (T)o.GetType().GetField(field, Hidden).GetValue(o);

        protected List<Unit> Outcrops()
        {
            var l = new List<Unit>();
            foreach (var n in world.OreNodes) if (Unit.Live(n) && n.oreLeft > 0) l.Add(n);
            return l;
        }

        /// <summary>Ground a man can stand on this far from an outcrop's middle; false if there is none.</summary>
        protected bool Beside(Unit n, float r, out Vector2 at, float from = 0f)
        {
            for (float a = 0f; a < 6.2f; a += 0.35f)
            {
                at = n.pos + new Vector2(Mathf.Cos(from + a), Mathf.Sin(from + a)) * r;
                if (map.InBounds(at, 6f) && world.Walkable(at, 1f) && (world.NearestWalkable(at) - at).magnitude < 0.5f) return true;
            }
            at = n.pos;
            return false;
        }

        protected Unit Farthest(List<Unit> l, Vector2 from, System.Predicate<Unit> ok)
        {
            Unit best = null;
            foreach (var n in l) if (Unit.Live(n) && ok(n) && (best == null || (n.pos - from).sqrMagnitude > (best.pos - from).sqrMagnitude)) best = n;
            return best;
        }

        internal static string Errors(RosterTrials.ErrorCount e) => $"errors {e.count}" + (e.first != null ? " first: " + e.first.Split('\n')[0] : "");
    }

    public sealed class SurveyRules : SurveyTrial
    {
        readonly StringBuilder sb = new StringBuilder();
        int failed;

        void C(bool ok, string what) { if (!ok) failed++; sb.AppendLine((ok ? "ok   " : "FAIL ") + what); }

        Unit Surveyor(int team, Unit n)
        {
            Beside(n, n.def.radius + 1.6f, out var at);
            return Put(UnitType.Surveyor, team, at);
        }

        IEnumerator Start()
        {
            yield return EnsureMatch();
            if (!Ready) { report = "no match running"; yield break; }
            HoldStatics();
            var errors = new RosterTrials.ErrorCount();
            var F = world.factions[0];
            var E = world.factions[1];
            F.ore = E.ore = 5000;
            Vector2 home = map.StartPos(0), across = map.StartPos(1);
            int refused = 0, taken = 0, drawn = 0;
            ListenWhileHeld(e =>
            {
                if (e.kind == GameEventKind.Refused) refused++;
                if (e.kind == GameEventKind.BearingTaken) taken++;
                if (e.kind == GameEventKind.SheetDrawn) drawn++;
            });

            // ---- the post: one a side, its Surveyors two
            Vector2 spot = home;
            for (float r = 14f; r < 40f && spot == home; r += 3f)
                for (float a = 0f; a < 6.2f; a += 0.5f)
                {
                    var p = home + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * r;
                    if (world.CanPlace(UnitType.SurveyPost, p, 0)) { spot = p; break; }
                }
            C(!world.CmdBuild(0, UnitType.SurveyPost, spot), "no Survey Post without a Garrison");
            Put(UnitType.Garrison, 0, world.NearestWalkable(home + (home - across).normalized * 4f + new Vector2(18f, -18f)));
            yield return null; yield return null;
            bool pegged = world.CmdBuild(0, UnitType.SurveyPost, spot);
            C(pegged && world.PostsOf(0) == 1, "pegged out with one");
            C(!world.CmdBuild(0, UnitType.SurveyPost, spot + (home - spot).normalized * 9f) && world.PostsOf(0) == 1, "a second is refused while the first is a plan");
            foreach (var p in new List<BuildPlan>(world.Plans)) if (p.team == 0 && p.type == UnitType.SurveyPost) world.CmdCancelPlan(p);
            C(world.PostsOf(0) == 0, "struck, it counts no more");
            var post = Put(UnitType.SurveyPost, 0, spot);
            yield return null; yield return null;
            C(world.CmdTrain(post, UnitType.Surveyor) && world.CmdTrain(post, UnitType.Surveyor), "two Surveyors on order");
            C(!world.CmdTrain(post, UnitType.Surveyor) && world.SurveyorsOf(0) == 2, "a third is refused");

            // ---- left alone they read their own half, never the same outcrop
            float t0 = world.time;
            bool shared = false, beyond = false;
            var mine = new List<Unit>();
            while (world.time - t0 < 110f)
            {
                mine.Clear();
                foreach (var u in world.units) if (Unit.Live(u) && u.Type == UnitType.Surveyor && u.team == 0) mine.Add(u);
                if (mine.Count == 2 && mine[0].order == Order.Survey && mine[1].order == Order.Survey && mine[0].surveyNode == mine[1].surveyNode) shared = true;
                foreach (var u in mine) if (u.order == Order.Survey && u.surveyNode != null && !world.OwnHalf(0, u.surveyNode.pos)) beyond = true;
                yield return null;
            }
            C(mine.Count == 2 && F.bearingsTaken >= 4, $"110 s after two were ordered (14 s each to train): {F.bearingsTaken} bearings by themselves (at least 4)");
            C(!shared, "never both at one outcrop");
            C(!beyond, "never beyond the middle unasked");
            C(taken == F.bearingsTaken && F.bearings == F.bearingsTaken, "every bearing told, all in hand");
            foreach (var u in mine) if (!spawned.Contains(u)) spawned.Add(u);
            foreach (var u in mine) Remove(u);
            yield return Wait(2f);

            // ---- one reading: its time, disturbed, both sides, a second time
            var ore = Outcrops();
            var mid = (home + across) * 0.5f;
            Vector2 far = home;
            var n1 = Farthest(ore, far, n => n.readBy == 0 && (n.pos - across).magnitude > 45f && Beside(n, n.def.radius + 1.6f, out _));
            var s1 = Surveyor(0, n1);
            yield return null; yield return null;
            int had = F.bearings;
            world.CmdSurvey(new List<Unit> { s1 }, n1);
            t0 = world.time;
            while (world.time - t0 < 40f && F.bearings == had) yield return null;
            float took = world.time - t0;
            C(F.bearings == had + 1 && took >= 15f && took < 19f, $"sent and beside it: a bearing after {took:0.0} s (15 and a few steps)");
            C(GameWorld.HasRead(0, n1) && !GameWorld.HasRead(1, n1) && !world.TakeBearing(0, n1), "one bearing an outcrop a side");
            Remove(s1);
            yield return Wait(1.5f);
            var s2 = Surveyor(1, n1);
            yield return null; yield return null;
            had = E.bearings;
            world.CmdSurvey(new List<Unit> { s2 }, n1);
            yield return Wait(8f);
            float before = s2.readFor;
            world.Damage(s2, 1f, s2.pos + Vector2.right * 5f, null);
            yield return null; yield return null;
            float after = s2.readFor;
            t0 = world.time;
            while (world.time - t0 < 45f && E.bearings == had) yield return null;
            took = world.time - t0;
            C(before > 4f && after == 0f, $"shot at after {before:0.0} s of reading: he stops");
            C(E.bearings == had + 1 && took >= 19f && took < 32f, $"and begins again when it is quiet: the bearing {took:0.0} s later (5 quiet and 15)");
            C(GameWorld.HasRead(0, n1) && GameWorld.HasRead(1, n1), "both sides have read the one outcrop");
            Remove(s2);
            yield return Wait(1.5f);

            // ---- mined out and broken unread; the reader struck down
            var strike = typeof(GameWorld).GetMethod("StrikeDown", Hidden);
            for (int k = 0; k < 3; k++)
            {
                var n = Farthest(Outcrops(), far, o => o.readBy == 0 && (o.pos - across).magnitude > 45f && Beside(o, o.def.radius + 1.6f, out _));
                if (n == null) { C(false, "no unread outcrop left for the case"); break; }
                var s = Surveyor(0, n);
                yield return null; yield return null;
                had = F.bearings;
                world.CmdSurvey(new List<Unit> { s }, n);
                yield return Wait(8f);
                bool reading = s.readFor > 3f && s.surveyNode == n;
                if (k == 0) { n.oreLeft = 0; world.Deplete(n); }
                else if (k == 1) world.StrikeOre(n, 1e6f, n.Ground, Vector3.right, false);
                else strike.Invoke(world, new object[] { s, 60f, 3f, null });
                yield return Wait(k == 2 ? 14f : 4f);
                string what = k == 0 ? "mined out" : k == 1 ? "broken" : "struck down";
                C(reading && F.bearings == had && !GameWorld.HasRead(0, n), $"{what} while he reads: no bearing");
                if (k < 2) C(Unit.Live(s) && s.surveyNode != n, $"{what}: he leaves it" + (s.order == Order.Survey ? " for the next" : ""));
                else C(s.wounded && world.SurveyorsOf(0) == 1, "struck down he still counts as one of the two");
                Remove(s);
                yield return Wait(1.5f);
            }

            // ---- an enemy near: he falls back, on Hold he stays
            for (int k = 0; k < 2; k++)
            {
                var n = Farthest(Outcrops(), far, o => o.readBy == 0 && (o.pos - across).magnitude > 45f && Beside(o, o.def.radius + 1.6f, out _));
                if (n == null) { C(false, "no unread outcrop left for the case"); break; }
                var s = Surveyor(0, n);
                yield return null; yield return null;
                if (k == 0) world.CmdSurvey(new List<Unit> { s }, n); else world.CmdHold(new List<Unit> { s });
                yield return Wait(3f);
                Vector2 stood = s.pos;
                var foe = Put(UnitType.Trooper, 1, world.NearestReachable(s, s.pos + (s.pos - n.pos).normalized * 14f));
                foe.noMind = true;
                foe.Spot(0, 1e9f, s);
                t0 = world.time;
                while (world.time - t0 < 4f) { foe.cooldown = 99f; if (Unit.Live(s)) s.cooldown = 99f; yield return null; }
                float went = (s.pos - stood).magnitude;
                if (k == 0) C(went > 4f, $"an armed enemy at 14 m: he falls back ({went:0.0} m in 4 s)");
                else C(went < 1.5f, $"on Hold he stays ({went:0.0} m)");
                Remove(s); Remove(foe);
                yield return Wait(1.5f);
            }

            // ---- unasked he always goes back to his work: from a defence position, and after he ran
            for (int k = 0; k < 2; k++)
            {
                var n = Farthest(Outcrops(), far, o => o.readBy == 0 && world.OwnHalf(0, o.pos) && (o.pos - home).magnitude > 30f && Beside(o, o.def.radius + 1.6f, out _));
                if (n == null) { C(false, "no unread outcrop left for the case"); break; }
                var s = Surveyor(0, n);
                yield return null; yield return null;
                had = F.bearings;
                if (k == 0)
                {
                    // By the nearest rock or wall that shelters: where BraceTick puts an idle man.
                    bool braced = false;
                    s.OrderSurvey(n, false);
                    typeof(Unit).GetMethod("DropOutcrop", Hidden).Invoke(s, null);
                    foreach (var b in world.boulders)
                    {
                        if (b == null || b.smashed || !world.OwnHalf(0, b.Pos) || (b.Pos - home).magnitude < 25f) continue;
                        world.CmdMove(new List<Unit> { s }, world.NearestWalkable(b.Pos + (home - b.Pos).normalized * (b.Radius + 1.5f)), false);
                        t0 = world.time;
                        while (world.time - t0 < 40f && !(braced |= s.Braced)) yield return null;
                        break;
                    }
                    t0 = world.time;
                    while (world.time - t0 < 90f && F.bearings == had) yield return null;
                    C(braced, "moved beside a rock and left there: he takes a defence position");
                    C(F.bearings > had, $"and goes back to his work: a bearing {world.time - t0:0} s later (90)");
                }
                else
                {
                    s.OrderSurvey(n, false);
                    yield return Wait(3f);
                    var foe = Put(UnitType.Trooper, 1, world.NearestReachable(s, s.pos + (s.pos - n.pos).normalized * 14f));
                    foe.noMind = true;
                    foe.Spot(0, 1e9f, s);
                    t0 = world.time;
                    while (world.time - t0 < 2f) { foe.cooldown = 99f; s.cooldown = 99f; yield return null; }
                    bool ran = s.order == Order.Idle && s.Moving;
                    Remove(foe);
                    // Sent while he still runs: he turns at once.
                    world.CmdSurvey(new List<Unit> { s }, n);
                    float from = (s.pos - n.pos).magnitude;
                    yield return Wait(1.5f);
                    C(ran && s.order == Order.Survey && (s.pos - n.pos).magnitude < from, $"sent back while he runs: he turns at once ({from:0.0} to {(s.pos - n.pos).magnitude:0.0} m in 1.5 s)");
                    s.OrderSurvey(n, false);
                    typeof(Unit).GetField("surveySent", Hidden).SetValue(s, false);
                    typeof(Unit).GetMethod("SurveyorRan", Hidden).Invoke(s, new object[] { s.pos });
                    yield return null;
                    var next = world.NextToRead(s);
                    C(next == null || (next.pos - n.pos).magnitude > 12f, "run from one outcrop he shuns its seam" + (next == null ? " (nothing else to read)" : ""));
                    t0 = world.time;
                    while (world.time - t0 < 110f && F.bearings == had) yield return null;
                    C(F.bearings > had, $"and is at work again by himself: a bearing {world.time - t0:0} s later (110)");
                }
                Remove(s);
                yield return Wait(1.5f);
            }

            // ---- the post's sheets: price, cancel, lost while drawing, the other gone, the second step
            F.bearings = 4;
            C(!world.CmdDrawSheet(post, SurveySheet.Watch), "4 bearings do not pay for a sheet of 5");
            F.bearings = 5; F.ore = 1000;
            C(!world.CmdDrawSheet(post, SurveySheet.Gun), "no sheet of the second step before one of the first");
            C(world.CmdDrawSheet(post, SurveySheet.Watch) && F.bearings == 0 && F.ore == 900, "Watch Sheet: 5 bearings and 100 ore");
            F.bearings = 5;
            C(!world.CmdDrawSheet(post, SurveySheet.Depth) && F.bearings == 5, "one sheet at a time");
            C(world.CmdCancelSheet(post) && F.bearings == 10 && F.ore == 1000 && post.sheetDrawing < 0, "called off: bearings and ore come back");
            world.CmdDrawSheet(post, SurveySheet.Watch);
            yield return Wait(10f);
            Remove(post);
            yield return Wait(35f);
            C(F.bearings == 5 && F.surveyOreSpent == 100 && F.sheetsDrawn == 0 && !world.HasSheet(0, SurveySheet.Watch), "the post lost while drawing: the price is lost, the bearings in hand stay");
            C(world.PostsOf(0) == 0, "and another may be raised");
            post = Put(UnitType.SurveyPost, 0, spot);
            yield return null; yield return null;
            world.CmdDrawSheet(post, SurveySheet.Watch);
            t0 = world.time;
            while (world.time - t0 < 60f && !world.HasSheet(0, SurveySheet.Watch)) yield return null;
            took = world.time - t0;
            C(world.HasSheet(0, SurveySheet.Watch) && Mathf.Abs(took - 40f) < 1f && drawn == 1 && F.sheetsDrawn == 1, $"the Watch Sheet drawn in {took:0.0} s (40)");
            F.bearings = 20; F.ore = 1000;
            C(!world.CmdDrawSheet(post, SurveySheet.Depth) && F.bearings == 20, "the Depth Sheet is gone for the match");
            C(world.CmdDrawSheet(post, SurveySheet.Stake) && F.bearings == 12 && F.ore == 825, "Stake Sheet: 8 bearings and 175 ore");
            t0 = world.time;
            while (world.time - t0 < 70f && !world.HasSheet(0, SurveySheet.Stake)) yield return null;
            took = world.time - t0;
            C(world.HasSheet(0, SurveySheet.Stake) && Mathf.Abs(took - 50f) < 1f && !world.CmdDrawSheet(post, SurveySheet.Gun), $"drawn in {took:0.0} s (50), and the Gun Sheet is gone");
            Remove(post);
            yield return Wait(1f);
            C(world.HasSheet(0, SurveySheet.Watch) && world.HasSheet(0, SurveySheet.Stake), "the post falls: the drawn sheets stay");

            // ---- the stakes: 15 s in one place, begun again by fire, gone when he leaves
            if (FindRange(new System.Random(77), 20f, out var a0, out var d0))
            {
                var m = Soldier(0, a0);
                var them = Soldier(1, a0 + d0 * 20f);
                m.noMind = them.noMind = true;
                t0 = world.time;
                bool early = false;
                while (world.time - t0 < 14f) { m.cooldown = them.cooldown = 99f; early |= m.Staked; yield return null; }
                while (world.time - t0 < 17f) { m.cooldown = them.cooldown = 99f; yield return null; }
                C(!early && m.Staked && !them.Staked, "15 s in one place: his stakes are out, the other side's man has none");
                float with = world.ProbeShots(m, them, 3000, out _, out _) / 3000f;
                Set(m, "staked", false);
                float without = world.ProbeShots(m, them, 3000, out _, out _) / 3000f;
                Set(m, "staked", true);
                C(with > without + 0.04f, $"he hits a standing man at 20 m {with * 100f:0}% of the time against {without * 100f:0}%");
                m.agent.Warp(map.Ground(a0 + d0 * 3f));
                yield return Wait(1f);
                C(!m.Staked, "he leaves the place: gone");
                t0 = world.time;
                while (world.time - t0 < 8f) { m.cooldown = them.cooldown = 99f; yield return null; }
                world.Damage(m, 1f, them.pos, null);
                while (world.time - t0 < 18f) { m.cooldown = them.cooldown = 99f; yield return null; }
                bool still = !m.Staked;
                while (world.time - t0 < 25f) { m.cooldown = them.cooldown = 99f; yield return null; }
                C(still && m.Staked, "shot at 8 s in: the 15 s begin again");
                Remove(m); Remove(them);
            }
            else C(false, "no open range for the stakes");

            // ---- Depth: a fifth once, whoever's sheet, at the drawing and at every later reading
            ore = Outcrops();
            int fifth = Mathf.RoundToInt(GameWorld.OreCapacity * GameWorld.DepthShare);
            var both = ore.Find(n => GameWorld.HasRead(1, n) && !n.deepened);
            int was = both != null ? both.oreLeft : 0;
            world.GiveSheet(1, SurveySheet.Depth);
            C(both != null && both.oreLeft - was == fifth, $"the Depth Sheet: an outcrop read before holds {fifth} more");
            var fresh = ore.Find(n => n.readBy == 0);
            was = fresh.oreLeft;
            world.TakeBearing(1, fresh);
            C(fresh.oreLeft - was == fifth, "and so does one read after");
            was = fresh.oreLeft;
            world.TakeBearing(0, fresh);
            world.GiveSheet(0, SurveySheet.Depth);
            C(fresh.oreLeft == was, "once an outcrop, though both sides have the sheet");

            // ---- a barred field
            world.Rules.Side(1).Sheets(SurveySheet.Gun);
            C(world.SheetBarred(1, SurveySheet.Stake) && !world.SheetBarred(1, SurveySheet.Gun) && !world.SheetBarred(0, SurveySheet.Stake), "a side's list of sheets is that side's only");
            C(world.SheetRefusal(1, SurveySheet.Stake) == GameWorld.BarredHere && world.SheetRefusal(1, SurveySheet.Gun) == null, "a barred sheet says so");
            world.Rules.Side(1).Allow(UnitType.Trooper);
            C(world.TechBarred(1, UnitType.SurveyPost) && world.TechBarred(1, UnitType.Surveyor), "a side with an allow-list has neither post nor Surveyor");

            C(refused > 0, $"the refusals were told ({refused})");
            sb.Append(Errors(errors));
            if (errors.count > 0) failed++;
            errors.Dispose();
            ReleaseStatics();
            report = $"{failed} failed\n" + sb;
        }
    }

    public sealed class SurveyStake : SurveyTrial
    {
        const int Fields = 20, Men = 8;
        const float Apart = 35f, Longest = 90f;

        IEnumerator Start()
        {
            yield return TacticalMatch();
            if (!Ready) { if (report == "staging") report = "no match running"; yield break; }
            HoldStatics();
            var errors = new RosterTrials.ErrorCount();
            var rng = new System.Random(3435);
            var lines = new StringBuilder();
            var sides = Get<int[]>(world, "sheetSides");
            float won = 0f; int fights = 0, leftWith = 0, leftWithout = 0, stakedLate = 0, stakedOf = 0;
            for (int f = 0; f < Fields; f++)
            {
                if (!FindRange(rng, Apart, out var a, out var d)) continue;
                var across = new Vector2(-d.y, d.x);
                // Each field twice, the stakes on the one end and then on the other.
                for (int pass = 0; pass < 2; pass++)
                {
                    sides[(int)SurveySheet.Stake] = 1 << pass;
                    var men = new[] { new List<Unit>(), new List<Unit>() };
                    for (int t = 0; t < 2; t++)
                    {
                        var c = t == 0 ? a : a + d * Apart;
                        for (int i = 0; i < Men; i++) men[t].Add(Put(UnitType.Trooper, t, world.NearestWalkable(c + across * ((i - (Men - 1) * 0.5f) * 1.8f))));
                        world.CmdHold(men[t]);
                    }
                    yield return null; yield return null;
                    foreach (var u in men[pass]) { Set(u, "stakeAt", u.pos); Set(u, "stakeClock", world.time); Set(u, "staked", true); }
                    int Standing(int t) { int n = 0; foreach (var u in men[t]) if (!Out(u)) n++; return n; }
                    float t0 = world.time;
                    bool looked = false;
                    while (world.time - t0 < Longest && Standing(0) > 0 && Standing(1) > 0)
                    {
                        if (!looked && world.time - t0 > 10f)
                        {
                            looked = true;
                            foreach (var u in men[pass]) if (!Out(u)) { stakedOf++; if (u.Staked) stakedLate++; }
                        }
                        yield return null;
                    }
                    int w = Standing(pass), o = Standing(1 - pass);
                    fights++;
                    won += w > o ? 1f : w == o ? 0.5f : 0f;
                    leftWith += w; leftWithout += o;
                    lines.Append($" {w}-{o}");
                    report = $"running: fight {fights}";
                    ClearSpawned();
                    yield return Wait(3f);
                }
            }
            sides[(int)SurveySheet.Stake] = 0;
            report = $"{fights} fights of {Men} Troopers with stakes against {Men} without, {Apart:0} m, open ground: {(fights > 0 ? won / fights * 100f : 0f):0}% won (target 60-70, a draw is half); " +
                     $"men left {leftWith} against {leftWithout}; after 10 s {stakedLate} of {stakedOf} still by their stakes\nleft with-without:{lines}\n" + Errors(errors);
            errors.Dispose();
            ReleaseStatics();
        }
    }

    public sealed class SurveyGuns : SurveyTrial
    {
        IEnumerator Start()
        {
            yield return TacticalMatch();
            if (!Ready) { if (report == "staging") report = "no match running"; yield break; }
            HoldStatics();
            var errors = new RosterTrials.ErrorCount();
            var rng = new System.Random(808);
            var sb = new StringBuilder();
            int failed = 0;
            var sides = Get<int[]>(world, "sheetSides");
            for (int gunKind = 0; gunKind < 2; gunKind++)
            {
                Vector2 a, b;
                if (gunKind == 0)
                {
                    if (!FindRidge(rng, 30f, out a, out b)) { sb.AppendLine("FAIL no ridge to fire a mortar over"); failed++; continue; }
                }
                else
                {
                    if (!FindRange(rng, 55f, out a, out var d)) { sb.AppendLine("FAIL no open range 55 m long"); failed++; continue; }
                    b = a + d * 54f;
                }
                for (int with = 0; with < 2; with++)
                {
                    sides[(int)SurveySheet.Gun] = with;   // side 0's bit
                    var squad = new List<Unit>();
                    for (int i = 0; i < 3; i++) { var m = Soldier(0, world.NearestWalkable(a + new Vector2(i * 1.5f, 0f))); m.noMind = true; squad.Add(m); }
                    var gun = Soldier(1, b, gunKind == 0 ? UnitType.Thumper : UnitType.Marksman);
                    gun.noMind = true;
                    yield return Wait(1f);
                    float t0 = world.time, last = gun.firedAt, lastShot = -1f, worst = 0f, lost = -1f;
                    int shots = 0, seen = 0, frames = 0;
                    bool waiting = false;
                    float shotAt = 0f;
                    while (world.time - t0 < 45f)
                    {
                        foreach (var m in squad) { m.cooldown = 99f; m.Spot(1, world.time + 5f, null); }
                        // 25 s of fire, then none.
                        if (world.time - t0 > 25f) gun.cooldown = 99f;
                        else if (gun.order != Order.Attack) world.CmdAttack(new List<Unit> { gun }, squad[0]);
                        yield return null;
                        bool sees = world.Sees(0, gun);
                        frames++;
                        if (sees) seen++;
                        if (gun.firedAt != last) { last = gun.firedAt; shots++; lastShot = last; if (!waiting) { waiting = true; shotAt = last; } }
                        if (waiting && sees) { worst = Mathf.Max(worst, world.time - shotAt); waiting = false; }
                        if (lastShot > 0f && sees) lost = world.time - lastShot;
                    }
                    string name = gunKind == 0 ? "Thumper behind a ridge" : "Marksman at 54 m";
                    bool ok = shots > 1 && (with == 0 ? seen == 0 : !waiting && worst <= 1f && lost > 4.5f && lost < 5.5f);
                    if (!ok) failed++;
                    sb.AppendLine((ok ? "ok   " : "FAIL ") + $"{name}, {(with == 0 ? "no sheet" : "Gun Sheet")}: {shots} shots, seen in {seen} of {frames} frames" +
                                  (with == 0 ? " (target 0)" : $", at the latest {worst:0.00} s after a shot (1), last seen {lost:0.0} s after the last one (5)"));
                    ClearSpawned();
                    yield return Wait(2f);
                }
            }
            sides[(int)SurveySheet.Gun] = 0;
            sb.Append(Errors(errors));
            if (errors.count > 0) failed++;
            errors.Dispose();
            ReleaseStatics();
            report = $"{failed} failed\n" + sb;
        }

        Unit Soldier(int team, Vector2 at, UnitType type)
        {
            var u = Put(type, team, at);
            u.hp = 1e6f;
            world.CmdHold(new List<Unit> { u });
            return u;
        }

        /// <summary>Two standing places this far apart with the ground between them in the way of a look.</summary>
        bool FindRidge(System.Random rng, float length, out Vector2 a, out Vector2 b)
        {
            for (int tries = 0; tries < 20000; tries++)
            {
                a = new Vector2((float)rng.NextDouble() * world.MapSize, (float)rng.NextDouble() * world.MapSize);
                float ang = (float)rng.NextDouble() * Mathf.PI * 2f;
                b = a + new Vector2(Mathf.Cos(ang), Mathf.Sin(ang)) * length;
                if (!WalkClear(a) || !WalkClear(b)) continue;
                bool hidden = true;
                foreach (var off in new[] { Vector2.zero, new Vector2(1.5f, 0f), new Vector2(3f, 0f) })
                    if (world.Sight.Clear(Eye(a + off), Eye(b))) hidden = false;
                if (hidden) return true;
            }
            a = b = default;
            return false;
        }
    }

    public sealed class SurveyWatch : SurveyTrial
    {
        float Nearest(Unit but, Vector2 at)
        {
            float d = 1e9f;
            foreach (var n in Outcrops()) if (n != but) d = Mathf.Min(d, (n.pos - at).magnitude);
            return d;
        }

        IEnumerator Start()
        {
            yield return TacticalMatch();
            if (!Ready) { if (report == "staging") report = "no match running"; yield break; }
            HoldStatics();
            var errors = new RosterTrials.ErrorCount();
            // Each outcrop watches for the side whose base is the farther: nobody else of it is near enough to see the man.
            var nodes = Outcrops();
            foreach (var n in nodes) { world.TakeBearing(0, n); world.TakeBearing(1, n); }
            int tried = 0, stood = 0, lay = 0, before = 0, skipped = 0, fog = 0;
            var missed = new StringBuilder();
            var picked = new List<(Unit node, int side, Vector2 far, Vector2 near)>();
            foreach (var n in nodes)
            {
                if (picked.Count == 40) break;
                int side = (n.pos - map.StartPos(0)).sqrMagnitude > (n.pos - map.StartPos(1)).sqrMagnitude ? 0 : 1;
                bool Clear(float r, float low, out Vector2 at)
                {
                    // In the open, and no other outcrop of the seam nearer: that one would see him.
                    for (float from = 0f; from < 6.2f; from += 0.1f)
                        if (Beside(n, r, out at, from) && world.Sight.WoodsAt(at) <= 0f && Nearest(n, at) >= r && world.Sight.Clear(Eye(n.pos), map.Ground(at) + Vector3.up * low, n.def.radius)) return true;
                    at = default;
                    return false;
                }
                if (!Clear(15f, 1.5f, out var far) || !Clear(8f, 0.6f, out var near)) { skipped++; continue; }
                picked.Add((n, side, far, near));
            }
            for (int with = 0; with < 2; with++)
            {
                if (with == 1) { world.GiveSheet(0, SurveySheet.Watch); world.GiveSheet(1, SurveySheet.Watch); yield return Wait(3f); }
                foreach (var (node, side, far, near) in picked)
                {
                    for (int p = 0; p < 2; p++)
                    {
                        if (with == 0 && p == 1) continue;
                        var m = Soldier(1 - side, p == 0 ? far : near);
                        m.noMind = true;
                        m.posture = p == 0 ? Posture.Stand : Posture.Prone;
                        float t0 = world.time;
                        while (world.time - t0 < 1.5f) { m.cooldown = 99f; m.posture = p == 0 ? Posture.Stand : Posture.Prone; yield return null; }
                        bool sees = world.Sees(side, m);
                        if (with == 0) { if (sees) before++; }
                        else if (p == 0)
                        {
                            tried++;
                            if (sees) stood++; else missed.Append($"\n  standing unseen ({m.pos.x:0},{m.pos.y:0}) {(m.pos - node.pos).magnitude:0.0} m, {m.posture}, hides {world.Conceal(m):0.00}, woods {world.Sight.WoodsAt(m.pos):0.00}, from {node.pos.x:0},{node.pos.y:0}, line to 1.5 m {world.Sight.Clear(Eye(node.pos), map.Ground(m.pos) + Vector3.up * 1.5f, node.def.radius)}, to his head {world.Sight.Clear(Eye(node.pos), m.Ground + Vector3.up * m.BodyHeight * 0.9f, node.def.radius)}, ground {map.Ground(node.pos).y:0.0} to {m.Ground.y:0.0}");
                            if (world.Visible(side, node.pos)) fog++;
                        }
                        else if (sees) { lay++; missed.Append($"\n  lying seen ({m.pos.x:0},{m.pos.y:0}) {(m.pos - node.pos).magnitude:0.0} m from {node.pos.x:0},{node.pos.y:0}, {m.posture}, hides {world.Conceal(m):0.00}, speed {m.Velocity.magnitude:0.0}, by {(m.SeenLastBy(side) != null ? m.SeenLastBy(side).Type.ToString() : "the outcrop")}, nearest other outcrop {Nearest(node, m.pos):0.0} m"); }
                        ClearSpawned();
                        yield return null; yield return null;
                    }
                }
            }
            report = $"{tried} outcrops ({skipped} with no clear place): a man standing at 15 m seen by {stood} (target all), one lying at 8 m by {lay} (target 0); " +
                     $"before the sheet the standing man was seen {before} times (0); the ground lit at {fog}\n" +
                     (missed.Length > 0 ? "not seen:" + missed + "\n" : "") + Errors(errors);
            errors.Dispose();
            ReleaseStatics();
        }
    }

    public sealed class SurveyWatchCost : SurveyTrial
    {
        IEnumerator Start()
        {
            yield return TacticalMatch();
            if (!Ready) { if (report == "staging") report = "no match running"; yield break; }
            HoldStatics();
            Time.timeScale = 1f;
            var sides = Get<int[]>(world, "sheetSides");
            var watching = Get<List<Unit>>(world, "watching");
            var nodes = Outcrops();
            if (nodes.Count > 40) nodes.RemoveRange(40, nodes.Count - 40);
            foreach (var n in nodes) { world.TakeBearing(0, n); world.TakeBearing(1, n); }
            // 30 men a side about the map's middle: a battle's worth of looks.
            var rng = new System.Random(5);
            Vector2 mid = Vector2.one * world.MapSize * 0.5f;
            for (int i = 0; i < 60; i++)
            {
                var at = mid + new Vector2((float)rng.NextDouble() - 0.5f, (float)rng.NextDouble() - 0.5f) * 110f;
                var u = Soldier(i % 2, world.NearestWalkable(at));
                u.noMind = true;
            }
            yield return Wait(2f);
            var each = new List<double>[] { new List<double>(), new List<double>() };
            yield return Wait(4f);   // the plants, the paths and the pages settle
            var lines = new StringBuilder();
            for (int k = 0; k < 16; k++)
            {
                int on = (k + 1) / 2 % 2;   // off on on off: a drift falls on both alike
                watching.Clear();
                sides[(int)SurveySheet.Watch] = on == 1 ? 3 : 0;
                if (on == 1) watching.AddRange(nodes);
                yield return Settle();
                double s0 = world.SightMs; float t0 = world.time;
                while (world.time - t0 < 4f) { foreach (var u in spawned) if (u != null) u.cooldown = 99f; yield return null; }
                double took = world.SightMs - s0;
                each[on].Add(took / (world.time - t0));
                lines.Append($" {(on == 1 ? "on" : "off")} {took / (world.time - t0):0.00}");
            }
            each[0].Sort(); each[1].Sort();   // medians: one disturbed block is no cost
            double off = (each[0][3] + each[0][4]) / 2, with = (each[1][3] + each[1][4]) / 2;
            report = $"{nodes.Count} outcrops watching for both sides, {world.units.Count} units: sight {with:0.00} ms a second against {off:0.00}, {(with / off - 1) * 100:+0.0;-0.0}% (target +10 at most)\nms a second in turn:{lines}";
            ReleaseStatics();
        }

        IEnumerator Settle()
        {
            float t0 = world.time;
            while (world.time - t0 < 1f) { foreach (var u in spawned) if (u != null) u.cooldown = 99f; yield return null; }
        }
    }
}
