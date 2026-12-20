// FriendFireTrials.cs -- the checks for the aircraft and friendly-fire round (2026-11-25): how aircraft hold their
// height over the ground, what a downed aircraft does where it falls, rounds and bursts near friends, and the Mech's
// judgement of its side's men round its guns' targets. Each runs the old rule (TacticalRules.LegacyAirHeight /
// LegacyFriendlyFire) and the new on the same fields. Called from a fresh Play at the menu, like TacticalTrials.
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using System.Text;
using UnityEditor;
using UnityEngine;
using StarForge.AI;
using StarForge.Sim;
using StarForge.View;
using StarForge.World;
using Unity.Scripting.LifecycleManagement;

namespace StarForge.EditorTools
{
    [NoAutoStaticsCleanup]
    public static class FriendFire
    {
        static string Stage<T>(string name) where T : BugTrial
        {
            if (!EditorApplication.isPlaying) return "not playing";
            var old = Object.FindAnyObjectByType<T>();
            if (old != null) Object.Destroy(old.gameObject);
            new GameObject(name + "Trial").AddComponent<T>();
            return $"staging; call {name}Report in a few minutes";
        }

        static string Report<T>() where T : BugTrial
        {
            var r = Object.FindAnyObjectByType<T>();
            return r == null ? "no trial running" : r.report;
        }

        /// <summary>A Kestrel and a Swift flown along three long lines over the map, old height rule then new. Per type:
        /// metres climbed and dropped for the ground's sake per 100 m flown, reversals of that a 10 s, its fastest climb,
        /// the lowest it came over the ground, and the most the drawn body strays from the point shots aim at. Target:
        /// new at most half the old travel, fewer reversals, never under 5.5 m, the body within 0.05 m (past its bob).</summary>
        public static string Height() => Stage<AirHeightTrial>("Height");
        public static string HeightReport() => Report<AirHeightTrial>();
        /// <summary>A Swift downed over six enemy riflemen with a friend 2.5 m off, and a hovering Kestrel downed over four,
        /// old rule then new: where it struck against where the wreck came down, and who it hurt.</summary>
        public static string Crash() => Stage<AirCrashTrial>("Crash");
        public static string CrashReport() => Report<AirCrashTrial>();
        /// <summary>Rounds near friends, old rule then new: a rifleman with a friend in his line 0, 1.5 and 3 m off it,
        /// then six attack-moving in two rows on six holding, three fields.</summary>
        public static string Rounds() => Stage<FriendRoundsTrial>("Rounds");
        public static string RoundsReport() => Report<FriendRoundsTrial>();
        /// <summary>A Mech with friends standing by its targets and one in its line, its knight careful (0), between (0.5)
        /// and spending (0.95): shots held, shots fired with friends at risk, friends its guns struck.</summary>
        public static string Mech() => Stage<FriendMechTrial>("Mech");
        /// <summary>The player's knight's one line on friendly fire: a Mech its brain drives (`asSides`), careful (forced 0) with
        /// a friend put on the beam to its targets and one by each target, then spending (forced 0.9) the same.</summary>
        public static string Knight() => Stage<FriendKnightTrial>("Knight");
        public static string KnightReport() => Report<FriendKnightTrial>();
        /// <summary>What the line-of-fire tests cost in a match: an AI-against-AI match on seed 1000 at 8x for 300 s,
        /// `LinesMs` a frame (DecideShot, LineOfFire and since this round FriendInLane), new rule; `CostOld` the old.</summary>
        public static string Cost() { FriendCostTrial.Old = false; return StageCost(); }
        public static string CostOld() { FriendCostTrial.Old = true; return StageCost(); }
        public static string CostReport() { var p = Object.FindAnyObjectByType<FriendCostTrial>(); return p == null ? "no trial running" : p.report; }
        static string StageCost()
        {
            if (!EditorApplication.isPlaying) return "not playing";
            var old = Object.FindAnyObjectByType<FriendCostTrial>();
            if (old != null) Object.Destroy(old.gameObject);
            new GameObject("FriendCost").AddComponent<FriendCostTrial>();
            return "staging; call CostReport";
        }
        /// <summary>A Kestrel firing over four friends at enemies past them, old rule then new.</summary>
        public static string Gunship() => Stage<FriendGunshipTrial>("Gunship");
        public static string GunshipReport() => Report<FriendGunshipTrial>();
        public static string MechReport() => Report<FriendMechTrial>();

        /// <summary>Edit mode, pure: how often a knight of each order is careful (spends under 0.35), over a grid of
        /// tempers and prides at a neutral mood, guarding and duelling.</summary>
        public static string SpendTable()
        {
            string[] orders = { "the Emberguard", "the Order of the Iron Lantern", "the Ashen Covenant", "the Ninth Vigil",
                                "the Wardens of the Long Night", "the Order of the Broken Crown", "the Brazen Host", "the Sable Oath", null };
            var sb = new StringBuilder("careful share (spend < 0.35) / spending 2+ (>= 0.6), temper -1..1 x pride 0..1, mood 0:\n");
            foreach (var o in orders)
            {
                sb.Append($"  {o ?? "no design"}:");
                foreach (var intent in new[] { MechIntent.Guarding, MechIntent.Supporting, MechIntent.Defending, MechIntent.Duelling })
                {
                    int n = 0, careful = 0, hard = 0;
                    for (int ti = 0; ti <= 20; ti++)
                        for (int pi = 0; pi <= 10; pi++)
                        {
                            float s = MechBrain.FriendSpend(o, -1f + ti * 0.1f, pi * 0.1f, 0f, intent);
                            n++;
                            if (s < 0.35f) careful++;
                            if (s >= 0.6f) hard++;
                        }
                    sb.Append($" {intent} {100f * careful / n:0}%/{100f * hard / n:0}%");
                }
                sb.AppendLine();
            }
            return sb.ToString();
        }

        internal static readonly FieldInfo ViewBody = typeof(UnitView).GetField("body", BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);
        internal static readonly FieldInfo ViewBaseY = typeof(UnitView).GetField("bodyBaseY", BindingFlags.NonPublic | BindingFlags.Instance);
    }

    public sealed class AirHeightTrial : TacticalTrial
    {
        sealed class Track
        {
            public float travel, dist, peak, lowest = 99f, gap, rawGap, gapSum, lastH = float.NaN, lastV, time, prevRel = float.NaN;
            public int reversals, lastSign, viewSamples;
        }

        IEnumerator Start()
        {
            yield return TacticalMatch();
            if (!Ready) { if (report == "staging") report = "no match running"; yield break; }
            HoldStatics();
            var sb = new StringBuilder();
            var lines = new List<(Vector2 a, Vector2 b)>();
            var rng = new System.Random(7171);
            for (int tries = 0; lines.Count < 3 && tries < 500; tries++)
            {
                var a = new Vector2((float)rng.NextDouble() * world.MapSize, (float)rng.NextDouble() * world.MapSize);
                var b = new Vector2((float)rng.NextDouble() * world.MapSize, (float)rng.NextDouble() * world.MapSize);
                if (!map.InBounds(a, 25f) || !map.InBounds(b, 25f) || (b - a).magnitude < 150f) continue;
                lines.Add((a, a + (b - a).normalized * 150f));
            }
            foreach (bool legacy in new[] { true, false })
            {
                TacticalRules.LegacyAirHeight = legacy;
                var kes = new Track();
                var swi = new Track();
                foreach (var (a, b) in lines)
                {
                    Vector2 d = (b - a).normalized, side = new Vector2(-d.y, d.x) * 25f;
                    var k = Put(UnitType.Kestrel, 0, a);
                    var s = Put(UnitType.Swift, 0, a + side);
                    k.yaw = s.yaw = Mathf.Atan2(d.x, d.y);
                    world.CmdMove(new List<Unit> { k }, b, false);
                    world.CmdMove(new List<Unit> { s }, world.ClampToMap(b + side + d * 200f), false);
                    float t0 = world.time;
                    kes.lastH = swi.lastH = float.NaN;   // each line its own track: no jump from the last line's end
                    kes.lastSign = swi.lastSign = 0;
                    kes.prevRel = swi.prevRel = float.NaN;
                    while (world.time - t0 < 11f && Unit.Live(k) && Unit.Live(s))
                    {
                        float dt = Time.deltaTime * Time.timeScale;
                        if (world.time - t0 > 1f) { Sample(k, kes, dt); Sample(s, swi, dt); }
                        yield return null;
                    }
                    ClearSpawned();
                    yield return null;
                }
                sb.AppendLine($"{(legacy ? "old" : "new")} rule, 3 lines of 150 m:");
                Line(sb, "Kestrel", kes);
                Line(sb, "Swift", swi);
            }
            TacticalRules.LegacyAirHeight = false;
            report = sb.ToString() + "target: new at most half the old travel, fewer reversals, lowest 5.5 m or more, body within 0.05 m";
            ReleaseStatics();
        }

        static void Line(StringBuilder sb, string name, Track t)
        {
            float per100 = t.dist > 1f ? t.travel / t.dist * 100f : 0f;
            sb.AppendLine($"  {name}: {per100:0.0} m up and down per 100 m flown ({t.dist:0} m), {(t.time > 0f ? t.reversals / t.time * 10f : 0f):0.0} reversals a 10 s, " +
                          $"fastest climb {t.peak:0.0} m/s, lowest {t.lowest:0.0} m over the ground, drawn body off the aim point up to {t.gap:0.00} m past its bob ({t.rawGap:0.00} raw, mean {(t.viewSamples > 0 ? t.gapSum / t.viewSamples : 0f):0.00}, {t.viewSamples} samples)");
        }

        void Sample(Unit u, Track t, float dt)
        {
            if (dt <= 0f) return;
            var ap = GameWorld.AirPoint(u);
            float ground = Mathf.Max(map.HeightAt(u.pos), map.waterLevel);
            t.lowest = Mathf.Min(t.lowest, ap.y - ground);
            // The ground's part: the dive is the plane's own, not the ground's.
            float h = ap.y + u.dip;
            var v = u.Velocity;
            t.dist += new Vector2(v.x, v.z).magnitude * dt;
            t.time += dt;
            if (!float.IsNaN(t.lastH))
            {
                float dh = h - t.lastH;
                t.travel += Mathf.Abs(dh);
                float vs = dh / dt;
                t.peak = Mathf.Max(t.peak, Mathf.Abs(vs));
                int sign = vs > 0.3f ? 1 : vs < -0.3f ? -1 : 0;
                if (sign != 0 && t.lastSign != 0 && sign != t.lastSign) t.reversals++;
                if (sign != 0) t.lastSign = sign;
            }
            t.lastH = h;
            if (u.view != null && FriendFire.ViewBody != null && FriendFire.ViewBaseY != null)
            {
                var body = FriendFire.ViewBody.GetValue(u.view) as Transform;
                // The view sets the body in LateUpdate, after this sample: what it shows now is last frame's aim point over
                // last frame's root, so it is read against the height over the root kept from the last sample.
                if (body != null && !float.IsNaN(t.prevRel))
                {
                    float drawnRel = body.localPosition.y - (float)FriendFire.ViewBaseY.GetValue(u.view);
                    float off = Mathf.Abs(drawnRel - t.prevRel);
                    t.gap = Mathf.Max(t.gap, off - 0.18f);
                    t.rawGap = Mathf.Max(t.rawGap, off);
                    t.gapSum += off;
                    t.viewSamples++;
                }
                t.prevRel = ap.y - u.transform.position.y;
            }
        }
    }

    public sealed class AirCrashTrial : TacticalTrial
    {
        IEnumerator Start()
        {
            yield return TacticalMatch();
            if (!Ready) { if (report == "staging") report = "no match running"; yield break; }
            HoldStatics();
            var sb = new StringBuilder();
            foreach (bool legacy in new[] { true, false })
            {
                TacticalRules.LegacyFriendlyFire = legacy;
                var rng = new System.Random(6161);
                sb.AppendLine(legacy ? "old rule:" : "new rule:");
                for (int k = 0; k < 2; k++)
                {
                    if (!FindRange(rng, 60f, out var a, out var d)) { sb.AppendLine("  no field"); continue; }
                    yield return k == 0 ? Swift(a, d, sb) : Kestrel(a, d, sb);
                    ClearSpawned();
                    yield return Wait(1f);
                }
            }
            TacticalRules.LegacyFriendlyFire = false;
            report = sb.ToString() + "target (new): the wreck's first touch within 1.5 m of the strike (it is still moving on); a man right under it down, men 2 m off hurt not killed, armour barely scratched; old: nobody hurt";
            ReleaseStatics();
        }

        List<Unit> Men(int team, Vector2 at, int n, float gap)
        {
            var list = new List<Unit>();
            for (int i = 0; i < n; i++)
            {
                var p = at + new Vector2((i % 3 - 1) * gap, (i / 3 - 0.5f) * gap);
                var u = Put(UnitType.Trooper, team, world.NearestWalkable(p));
                world.CmdHold(new List<Unit> { u });
                list.Add(u);
            }
            return list;
        }

        static float Lost(List<Unit> men, out int dead)
        {
            float lost = 0f;
            dead = 0;
            foreach (var u in men)
            {
                if (u == null || u.dying || u.hp <= 0f) { dead++; lost += u != null ? u.MaxHp : 0f; continue; }
                lost += u.MaxHp - u.hp;
            }
            return lost;
        }

        IEnumerator Swift(Vector2 a, Vector2 d, StringBuilder sb)
        {
            var plane = Put(UnitType.Swift, 0, world.ClampToMap(a - d * 30f));
            plane.yaw = Mathf.Atan2(d.x, d.y);
            plane.hp = 1e6f;
            world.CmdMove(new List<Unit> { plane }, world.ClampToMap(a + d * 300f), false);
            float t0 = world.time;
            while (Unit.Live(plane) && world.time - t0 < 12f && Vector2.Dot(a - plane.pos, d) > 0f) yield return null;
            yield return Down(plane, "Swift on its way, six men where it comes down, a friend 2.5 m off", 6, sb);
        }

        IEnumerator Kestrel(Vector2 a, Vector2 d, StringBuilder sb)
        {
            var gun = Put(UnitType.Kestrel, 0, a);
            gun.hp = 1e6f;
            world.CmdHold(new List<Unit> { gun });
            yield return Wait(2f);
            yield return Down(gun, "hovering Kestrel, four men under it, a Mauler 4 m off, a friend 2 m off", 4, sb);
        }

        /// <summary>Where the crash just begun will strike: its own fall, stepped as TickCrashes steps it.</summary>
        Vector3 Predict(GameWorld.AirCrash c)
        {
            Vector3 p = c.pos, v = c.vel;
            for (int i = 0; i < 400; i++)
            {
                v.y -= TacticalRules.CrashGravity * 0.01f;
                p += v * 0.01f;
                float floor = Mathf.Max(map.HeightAt(world.ClampToMap(new Vector2(p.x, p.z))), map.waterLevel);
                if (p.y <= floor) break;
            }
            return p;
        }

        IEnumerator Down(Unit plane, string what, int men, StringBuilder sb)
        {
            if (!Unit.Live(plane)) { sb.AppendLine($"  {what}: the aircraft was down before its mark"); yield break; }
            int hits0 = world.CrashHits, kills0 = world.CrashKills, friends0 = world.CrashFriendHits, landed0 = world.CrashesLanded, crashes0 = world.Crashes.Count;
            float dealt0 = world.CrashDamageDealt;
            Vector3 at = GameWorld.AirPoint(plane);
            string wreckName = "Wreck " + plane.def.displayName;
            world.Damage(plane, 2e6f, plane.pos, null);
            // Placed where it will come down, once it is falling (they have about a second: no time for a fight).
            Vector2 mark = plane.pos;
            if (world.Crashes.Count > crashes0) { var p = Predict(world.Crashes[world.Crashes.Count - 1]); mark = new Vector2(p.x, p.z); }
            var foes = Men(1, mark, men, 1.6f);
            var others = new List<Unit>();
            if (plane.Type == UnitType.Swift) others.AddRange(Men(0, mark + new Vector2(2.5f, 0f), 1, 0f));
            else
            {
                var heavy = Put(UnitType.Mauler, 1, world.NearestWalkable(mark + new Vector2(0f, 4f)));
                world.CmdHold(new List<Unit> { heavy });
                others.Add(heavy);
                // A friend of the downed gunship 2 m off, alive at the strike (placed after the kill: a second to the landing).
                var friendNear = Men(0, mark + new Vector2(-2f, 0f), 1, 0f);
                friendNear[0].hp = 1e6f;   // the men under the gunship shoot him: he must live to the strike to be struck
                others.AddRange(friendNear);
            }
            float lostF0 = Lost(foes, out _), lostO0 = Lost(others, out _);
            Rigidbody hull = null;
            float touchGap = -1f;
            float t0 = world.time;
            while (world.time - t0 < 5f)
            {
                if (hull == null)
                {
                    var go = GameObject.Find(wreckName);
                    if (go != null) hull = go.GetComponentInChildren<Rigidbody>();
                }
                if (hull != null && touchGap < 0f && world.CrashesLanded > landed0)
                {
                    var cm = hull.worldCenterOfMass;
                    if (cm.y - map.HeightAt(new Vector2(cm.x, cm.z)) < 1.5f)
                        touchGap = new Vector2(cm.x - world.LastCrashAt.x, cm.z - world.LastCrashAt.z).magnitude;
                }
                yield return null;
            }
            float lostF = Lost(foes, out int deadF) - lostF0, lostO = Lost(others, out int deadO) - lostO0;
            bool landed = world.CrashesLanded > landed0;
            var strike = new Vector2(world.LastCrashAt.x, world.LastCrashAt.z);
            sb.AppendLine($"  {what}: downed {at.y - map.HeightAt(new Vector2(at.x, at.z)):0.0} m up, " +
                          (landed ? $"struck {(strike - mark).magnitude:0.0} m from the predicted point, " : "no strike recorded, ") +
                          $"the wreck's first touch {(touchGap < 0f ? (hull == null ? "(no wreck seen)" : "not seen") : touchGap.ToString("0.0") + " m")} from the strike; " +
                          $"crash hit {world.CrashHits - hits0} ({world.CrashFriendHits - friends0} friends), killed {world.CrashKills - kills0}, dealt {world.CrashDamageDealt - dealt0:0}; " +
                          $"the men there {deadF} dead, {lostF:0} hp lost in all; the others {deadO} dead, {lostO:0} hp lost");
        }
    }

    public sealed class FriendRoundsTrial : TacticalTrial
    {
        IEnumerator Start()
        {
            yield return TacticalMatch();
            if (!Ready) { if (report == "staging") report = "no match running"; yield break; }
            HoldStatics();
            var sb = new StringBuilder();
            foreach (bool legacy in new[] { true, false })
            {
                TacticalRules.LegacyFriendlyFire = legacy;
                sb.AppendLine(legacy ? "old rule:" : "new rule:");
                var rng = new System.Random(5252);
                foreach (float off in new[] { 0f, 1.5f, 3f })
                {
                    if (!FindRange(rng, 30f, out var a, out var d)) { sb.AppendLine("  no field"); continue; }
                    var shooter = Soldier(0, a);
                    var foe = Soldier(1, a + d * 24f);
                    var friend = Soldier(0, a + d * 12f + new Vector2(-d.y, d.x) * off);
                    friend.hp = 1e6f;
                    int fired = 0;
                    float offMin = 99f, offMax = 0f;
                    var kinds = new SortedDictionary<int, int>();
                    var shotLog = new StringBuilder();
                    ListenWhileHeld(e =>
                    {
                        if (e.kind != GameEventKind.Fire || e.unit != shooter) return;
                        fired++;
                        kinds[e.projectileKind] = kinds.TryGetValue(e.projectileKind, out int n) ? n + 1 : 1;
                        if (shotLog.Length < 600)
                        {
                            Vector2 l0 = foe.pos - shooter.pos, f0 = friend.pos - shooter.pos;
                            float o0 = l0.sqrMagnitude > 1e-4f ? Mathf.Abs(f0.x * l0.y - f0.y * l0.x) / l0.magnitude : 0f;
                            shotLog.Append($" [t {world.time:0.0} kind {e.projectileKind} friend {o0:0.00} m off, {(Unit.Live(friend) ? friend.posture.ToString() : "gone")}, shooter {shooter.posture} lean {shooter.leanSide}]");
                        }
                        // Where the friend stood off the line as this round went: 0 m means it went past him on the line.
                        Vector2 l = foe.pos - shooter.pos, f = friend.pos - shooter.pos;
                        float off = l.sqrMagnitude > 1e-4f ? Mathf.Abs(f.x * l.y - f.y * l.x) / l.magnitude : 0f;
                        offMin = Mathf.Min(offMin, off); offMax = Mathf.Max(offMax, off);
                    });
                    int fh0 = world.FriendRoundHits, held0 = world.RoundsHeldForFriends;
                    yield return Wait(8f);
                    string kindText = string.Join(", ", System.Linq.Enumerable.Select(kinds, kv => $"kind {kv.Key} x{kv.Value}"));
                    sb.AppendLine($"  friend {off:0.0} m off the line at 12 m: the rifleman fired {fired}{(fired > 0 ? $" (the friend {offMin:0.0}-{offMax:0.0} m off the line as they went; {kindText})" : "")}, rounds into friends {world.FriendRoundHits - fh0}, looks held {world.RoundsHeldForFriends - held0}, his target {(shooter.target == foe ? "kept" : shooter.target == null ? "none" : "another")}");
                    if (off == 0f && fired > 0) sb.AppendLine($"    shots:{shotLog}");
                    ListenWhileHeld(null);
                    ClearSpawned();
                    yield return null;
                }
                // Two rows of six attack-moving on six holding: the rear row fires past the front.
                int fields = 0, rounds = 0, fHits = 0, fKills = 0, held = 0, burstFriends = 0, lostA = 0, lostB = 0;
                for (int k = 0; k < 3; k++)
                {
                    if (!FindRange(rng, 50f, out var a, out var d)) continue;
                    fields++;
                    var side = new Vector2(-d.y, d.x);
                    var us = new List<Unit>();
                    var them = new List<Unit>();
                    for (int i = 0; i < 6; i++)
                    {
                        var u = Put(UnitType.Trooper, 0, world.NearestWalkable(a + side * ((i % 3 - 1) * 2.2f) - d * (i / 3 * 4f)));
                        us.Add(u);
                        var e = Put(UnitType.Trooper, 1, world.NearestWalkable(a + d * 38f + side * ((i % 3 - 1) * 2.5f) + d * (i / 3 * 2f)));
                        them.Add(e);
                    }
                    world.CmdHold(them);
                    world.CmdMove(us, a + d * 30f, true);
                    int r0 = world.ShotsFired, h0 = world.FriendRoundHits, kk0 = world.FriendRoundKills, hl0 = world.RoundsHeldForFriends, b0 = world.FriendHurt;
                    float t0 = world.time;
                    while (world.time - t0 < 30f)
                    {
                        int aliveA = 0, aliveB = 0;
                        foreach (var u in us) if (Unit.Live(u)) aliveA++;
                        foreach (var u in them) if (Unit.Live(u)) aliveB++;
                        if (aliveA == 0 || aliveB == 0) break;
                        yield return null;
                    }
                    rounds += world.ShotsFired - r0;
                    fHits += world.FriendRoundHits - h0;
                    fKills += world.FriendRoundKills - kk0;
                    held += world.RoundsHeldForFriends - hl0;
                    burstFriends += world.FriendHurt - b0;
                    foreach (var u in us) if (!Unit.Live(u)) lostA++;
                    foreach (var u in them) if (!Unit.Live(u)) lostB++;
                    ClearSpawned();
                    yield return Wait(1f);
                }
                sb.AppendLine($"  {fields} fights, six attack-moving in two rows on six holding, 30 s: {rounds} rounds, {fHits} into friends ({(rounds > 0 ? 100f * fHits / rounds : 0f):0.00}%), {fKills} friends killed by them, " +
                              $"{held} looks held for a friend, {burstFriends} friends hurt by bursts; lost: attackers {lostA}, holders {lostB}");
                yield return Focus(rng, sb);
                yield return Melee(rng, sb);
            }
            TacticalRules.LegacyFriendlyFire = false;
            report = sb.ToString() + "target: new holds at 0 m off (0 rounds fired, 0 into friends) and fires at 3 m; rounds into friends under 1% in the fights; losses within the fights' noise; " +
                     "focus fire: the back row fires (not silent); the Gorehorns and Skitters strike as often as under the old rule; the gunship fires over the men under it";
            ReleaseStatics();
        }

        /// <summary>Six sent after one enemy (CmdAttack: an ordered target, as focus fire) in two rows 3 m apart, the back
        /// row behind the front: how many rounds each row fired in 15 s.</summary>
        IEnumerator Focus(System.Random rng, StringBuilder sb)
        {
            if (!FindRange(rng, 40f, out var a, out var d)) { sb.AppendLine("  focus: no field"); yield break; }
            var side = new Vector2(-d.y, d.x);
            var front = new List<Unit>();
            var back = new List<Unit>();
            for (int i = 0; i < 3; i++)
            {
                front.Add(Soldier(0, world.NearestWalkable(a + side * ((i - 1) * 1.2f))));
                back.Add(Soldier(0, world.NearestWalkable(a - d * 3f + side * ((i - 1) * 1.2f))));
            }
            var foe = Soldier(1, a + d * 30f);
            var all = new List<Unit>(front);
            all.AddRange(back);
            world.CmdAttack(all, foe);
            int f = 0, b = 0, held0 = world.RoundsHeldForFriends, fh0 = world.FriendRoundHits;
            ListenWhileHeld(e => { if (e.kind == GameEventKind.Fire && e.unit != null) { if (front.Contains(e.unit)) f++; else if (back.Contains(e.unit)) b++; } });
            yield return Wait(15f);
            ListenWhileHeld(null);
            float moved = 0f;
            foreach (var u in back) moved += (u.pos - (a - d * 3f)).magnitude / 3f;
            sb.AppendLine($"  focus fire, two rows of three on one man 30 m off, 15 s: front fired {f}, back {b}, back row moved {moved:0.0} m on average, looks held {world.RoundsHeldForFriends - held0}, rounds into friends {world.FriendRoundHits - fh0}");
            ClearSpawned();
            yield return null;
        }

        /// <summary>Two Gorehorns and four Skitters set on three riflemen holding: their blows in 10 s (they hurt no
        /// friend, so they must not hold for one).</summary>
        IEnumerator Melee(System.Random rng, StringBuilder sb)
        {
            if (!FindRange(rng, 30f, out var a, out var d)) { sb.AppendLine("  melee: no field"); yield break; }
            var side = new Vector2(-d.y, d.x);
            var foes = new List<Unit>();
            for (int i = 0; i < 3; i++) foes.Add(Soldier(1, world.NearestWalkable(a + d * 12f + side * ((i - 1) * 1.5f))));
            var beasts = new List<Unit>();
            for (int i = 0; i < 6; i++)
            {
                var u = Put(i < 2 ? UnitType.Gorehorn : UnitType.Skitter, 0, world.NearestWalkable(a + side * ((i - 2.5f) * 2f)));
                u.hp = 1e6f;
                beasts.Add(u);
            }
            world.CmdAttack(beasts, foes[1]);
            int gore = 0, skit = 0;
            ListenWhileHeld(e => { if (e.kind == GameEventKind.Fire && e.unit != null && beasts.Contains(e.unit)) { if (e.unit.Type == UnitType.Gorehorn) gore++; else skit++; } });
            yield return Wait(10f);
            ListenWhileHeld(null);
            sb.AppendLine($"  melee, two Gorehorns and four Skitters on one of three riflemen, 10 s: Gorehorn blows {gore}, Skitter bites {skit}");
            ClearSpawned();
            yield return null;
        }

    }

    public sealed class FriendGunshipTrial : TacticalTrial
    {
        IEnumerator Start()
        {
            yield return TacticalMatch();
            if (!Ready) { if (report == "staging") report = "no match running"; yield break; }
            HoldStatics();
            var sb = new StringBuilder();
            var host = gameObject.AddComponent<FriendRoundsHost>();
            foreach (bool legacy in new[] { true, false })
            {
                TacticalRules.LegacyFriendlyFire = legacy;
                sb.AppendLine(legacy ? "old rule:" : "new rule:");
                var rng = new System.Random(4343);
                for (int k = 0; k < 2; k++) yield return host.Run(this, rng, sb);
            }
            TacticalRules.LegacyFriendlyFire = false;
            report = sb.ToString() + "target: the gunship fires over the men under it, 0 rounds into them";
            ReleaseStatics();
        }
        internal bool FindRangePublic(System.Random rng, float length, out Vector2 a, out Vector2 d) => FindRange(rng, length, out a, out d);
        internal Unit PutPublic(UnitType t, int team, Vector2 at) => Put(t, team, at);
        internal Unit SoldierPublic(int team, Vector2 at) => Soldier(team, at);
        internal IEnumerator WaitPublic(float s) => Wait(s);
        internal void Clear() => ClearSpawned();
        internal GameWorld World => world;
    }

    /// <summary>The gunship case's body, shared by the trial above.</summary>
    public sealed class FriendRoundsHost : MonoBehaviour
    {
        internal IEnumerator Run(FriendGunshipTrial t, System.Random rng, StringBuilder sb)
        {
            var world = t.World;
            if (!t.FindRangePublic(rng, 40f, out var a, out var d)) { sb.AppendLine("  no field"); yield break; }
            var side = new Vector2(-d.y, d.x);
            var gun = t.PutPublic(UnitType.Kestrel, 0, a - d * 4f);
            gun.hp = 1e6f;
            world.CmdHold(new List<Unit> { gun });
            for (int i = 0; i < 4; i++) t.SoldierPublic(0, world.NearestWalkable(a + side * ((i - 1.5f) * 2f)));
            for (int i = 0; i < 3; i++) t.SoldierPublic(1, world.NearestWalkable(a + d * 20f + side * ((i - 1) * 2f)));
            int mg0 = world.TankGunShots, held0 = world.RoundsHeldForFriends, fh0 = world.FriendRoundHits;
            yield return t.WaitPublic(12f);
            sb.AppendLine($"  gunship 4 m behind four friends, enemies 20 m on, 12 s: machine-gun rounds {world.TankGunShots - mg0}, rounds into friends {world.FriendRoundHits - fh0}, looks held {world.RoundsHeldForFriends - held0}");
            t.Clear();
            yield return null;
        }
    }

    public sealed class FriendKnightTrial : TacticalTrial
    {
        IEnumerator Start()
        {
            yield return TacticalMatch();
            if (!Ready) { if (report == "staging") report = "no match running"; yield break; }
            HoldStatics();
            var sb = new StringBuilder();
            MechDesign design = null;
            for (uint seed = 1; seed < 400 && design == null; seed++)
            {
                var dz = MechParts.Generate(seed);
                bool beam = dz.weapons.Contains(MechWeapon.Gatling) || dz.weapons.Contains(MechWeapon.Laser);
                bool burst = dz.weapons.Contains(MechWeapon.Missiles) || dz.weapons.Contains(MechWeapon.Mortar);
                if (beam && burst) design = dz;
            }
            var lines = new List<string>();
            ListenWhileHeld(e => { if (e.kind == GameEventKind.MechAdvice && e.team == 0 && e.text != null) lines.Add(e.text); });
            MechBrain.ForceFriendWords = true;
            var rng = new System.Random(9191);
            foreach (float spend in new[] { 0f, 0.9f })
            {
                MechBrain.ForceFriendSpend = spend;
                if (!FindRange(rng, 40f, out var a, out var d)) { sb.AppendLine("  no field"); continue; }
                var side = new Vector2(-d.y, d.x);
                var m = world.TrialMech(0, design, a, Mathf.Atan2(d.x, d.y), false, true);
                spawned.Add(m);
                for (int i = 0; i < 3; i++) Soldier(1, world.NearestWalkable(a + d * 24f + side * ((i - 1) * 3f)));
                int l0 = lines.Count, h0 = m.mech.heldForFriends, f0 = m.mech.firedOverFriends;
                yield return Wait(4f);
                // Now a friend on the line to its targets, and (spending) friends by them.
                Soldier(0, world.NearestWalkable(a + d * 12f));
                for (int i = 0; i < 3; i++) Soldier(0, world.NearestWalkable(a + d * 25.5f + side * ((i - 1) * 3f + 0.8f)));
                yield return Wait(12f);
                sb.AppendLine($"  spend {spend:0.0} ({design.className}: {string.Join(", ", design.weapons)}): held {m.mech.heldForFriends - h0}, fired over friends {m.mech.firedOverFriends - f0}, its knight said:");
                for (int i = l0; i < lines.Count; i++) sb.AppendLine($"    \"{lines[i]}\"");
                ClearSpawned();
                yield return Wait(1f);
            }
            MechBrain.ForceFriendWords = false;
            MechBrain.ForceFriendSpend = -1f;
            report = sb.ToString() + "target: careful, the held line once; spending, the fired line once";
            ReleaseStatics();
        }

        protected override void OnDestroy()
        {
            MechBrain.ForceFriendWords = false;
            MechBrain.ForceFriendSpend = -1f;
            base.OnDestroy();
        }
    }

    /// <summary>An AI-against-AI match on seed 1000 at 8x, 300 s: what the line-of-fire tests cost a frame.</summary>
    [NoAutoStaticsCleanup]
    public sealed class FriendCostTrial : MonoBehaviour
    {
        public static bool Old;
        public string report = "staging";
        bool wasSpectate, wasMemory, wasFixed, restored = true;
        uint wasSeed;

        void Restore()
        {
            if (restored) return;
            restored = true;
            StarForge.Game.MatchSettings.spectate = wasSpectate;
            StarForge.Game.MatchSettings.aiMemory = wasMemory;
            StarForge.Game.MatchSettings.fixedSeed = wasFixed;
            StarForge.Game.MatchSettings.seed = wasSeed;
            TacticalRules.LegacyFriendlyFire = false;
            Time.timeScale = 1f;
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
            TacticalRules.LegacyFriendlyFire = Old;
            StarForge.Game.MatchSettings.aiMemory = false;
            StarForge.Game.MatchSettings.spectate = true;
            StarForge.Game.MatchSettings.fixedSeed = true;
            StarForge.Game.MatchSettings.seed = 1000;
            boot.StartMatch();
            yield return new WaitForSecondsRealtime(1.5f);
            Time.timeScale = 8f;
            int f0 = Time.frameCount;
            while (world.time < 300f && world.winner < 0)
            {
                report = $"running {world.time:0}/300 s";
                yield return new WaitForSecondsRealtime(1f);
            }
            int frames = Mathf.Max(1, Time.frameCount - f0);
            report = $"{(Old ? "old" : "new")} rule, seed 1000, {world.time:0} s at 8x, {frames} frames: lines {world.LinesMs / frames:0.000} ms a frame ({world.LinesMs:0} ms), sight {world.SightMs / frames:0.000} ms a frame; " +
                     $"{world.ShotsFired} rounds, {world.FriendRoundHits} into friends, {world.RoundsHeldForFriends} looks held";
            Restore();
        }
    }

    public sealed class FriendMechTrial : TacticalTrial
    {
        IEnumerator Start()
        {
            yield return TacticalMatch();
            if (!Ready) { if (report == "staging") report = "no match running"; yield break; }
            HoldStatics();
            var sb = new StringBuilder();
            // Designs with a burst gun and a beam or flame gun: what the judgement weighs.
            var designs = new List<MechDesign>();
            for (uint seed = 1; seed < 400 && designs.Count < 2; seed++)
            {
                var dz = MechParts.Generate(seed);
                bool burst = false, line = false;
                foreach (var wpn in dz.weapons)
                {
                    if (wpn == MechWeapon.Missiles || wpn == MechWeapon.Mortar) burst = true;
                    if (wpn == MechWeapon.Gatling || wpn == MechWeapon.Laser || wpn == MechWeapon.Railgun || wpn == MechWeapon.Flamer || wpn == MechWeapon.FlameTower) line = true;
                }
                if (burst && line && (designs.Count == 0 || designs[0].weapons.Contains(MechWeapon.Railgun) != dz.weapons.Contains(MechWeapon.Railgun))) designs.Add(dz);
            }
            var rng = new System.Random(8383);
            var fields = new List<(Vector2 a, Vector2 d)>();
            for (int k = 0; k < 2; k++) if (FindRange(rng, 40f, out var a, out var d)) fields.Add((a, d));
            foreach (var design in designs)
            {
                sb.AppendLine($"design {design.className}: {string.Join(", ", design.weapons)}");
                foreach (bool legacy in new[] { true, false })
                    foreach (float spend in legacy ? new[] { 0f } : new[] { 0f, 0.5f, 0.95f })
                    {
                        TacticalRules.LegacyFriendlyFire = legacy;
                        int over = 0, hits = 0, kills = 0, heldN = 0, shots = 0;
                        float foeLost = 0f;
                        foreach (var (a, d) in fields)
                        {
                            var side = new Vector2(-d.y, d.x);
                            var m = world.TrialMech(0, design, a, Mathf.Atan2(d.x, d.y), false);
                            spawned.Add(m);
                            var foes = new List<Unit>();
                            var friends = new List<Unit>();
                            for (int i = 0; i < 4; i++)
                            {
                                var e = Soldier(1, world.NearestWalkable(a + d * 24f + side * ((i - 1.5f) * 3f)));
                                foes.Add(e);
                                if (i < 3) friends.Add(Soldier(0, world.NearestWalkable(a + d * 25.5f + side * ((i - 1f) * 3f + 1.2f))));
                            }
                            friends.Add(Soldier(0, world.NearestWalkable(a + d * 12f)));
                            int o0 = world.MechShotsOverFriends, h0 = world.MechFriendHits, k0 = world.MechFriendKills, held0 = m.mech.heldForFriends;
                            int s0 = 0;
                            foreach (var g in m.mech.guns) s0 += g.shots;
                            float t0 = world.time;
                            while (world.time - t0 < 10f && Unit.Live(m))
                            {
                                m.mech.friendSpend = spend;
                                yield return null;
                            }
                            over += world.MechShotsOverFriends - o0;
                            hits += world.MechFriendHits - h0;
                            kills += world.MechFriendKills - k0;
                            heldN += m.mech.heldForFriends - held0;
                            foreach (var g in m.mech.guns) shots += g.shots;
                            shots -= s0;
                            foreach (var e in foes) foeLost += Unit.Live(e) ? 1e6f - e.hp : 1e6f;
                            ClearSpawned();
                            yield return Wait(1f);
                        }
                        sb.AppendLine($"  {(legacy ? "old rule" : $"spend {spend:0.00}")}: {shots} shots, {heldN} looks held for friends, {over} fired with friends at risk, " +
                                      $"its guns struck friends {hits} times ({kills} killed), the enemy took {foeLost:0} hp");
                    }
            }
            TacticalRules.LegacyFriendlyFire = false;
            report = sb.ToString() + "target: careful 0 fired with friends at risk and 0 struck; spending some of each; the old rule never strikes a friend but by a burst";
            ReleaseStatics();
        }
    }
}
