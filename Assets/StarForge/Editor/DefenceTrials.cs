// DefenceTrials.cs -- starforge-c2's round (2026-11-25): machine guns seen (MGLook), fire into the fog (FogFire),
// defence positions (Brace, BraceFight), and an AI-against-AI match counting what the new rules do (Match).
// Play mode, through editor.sh call / wait. Targets: the World and View area notes.
using System.Collections;
using System.Collections.Generic;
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
    public static class DefenceTrials
    {
        /// <summary>Five Macro games of the Full (900 s cap), the round's rules on (MacroNew) or all three off (MacroOld):
        /// whether fog fire, bracing or recon fire is why the AI caps against the macro player. Run with editor.sh call.</summary>
        public static string MacroNew() => MacroRun(false);
        public static string MacroOld() => MacroRun(true);
        static string MacroRun(bool old)
        {
            UnityEngine.PlayerPrefs.SetInt(StarForge.Game.AIEvalRunner.PrefOnly, (int)StarForge.AI.ScriptedOpponent.Kind.Macro);
            UnityEngine.PlayerPrefs.SetInt(StarForge.Game.AIEvalRunner.PrefFirst, 0);
            StarForge.Game.AIEvalRunner.HoldFogLegacy = old;
            string refused = AIEvalMenu.Run(5, 900f);
            if (refused != null) StarForge.Game.AIEvalRunner.HoldFogLegacy = false;
            return refused ?? $"started: Macro x5, 900 s, {(old ? "fog fire, bracing and recon fire OFF" : "the round's rules on")}";
        }
        /// <summary>Four tanks and a Gunner on Hold, six riflemen 22 m off: roof guns fitted, the share of rounds fired
        /// with the gun turned within 10 degrees of its man (target 90%+), the effects counted per second (flashes,
        /// tracers, casings, dust, lights) and under the old look (casings and dust 0), shots `Temp/mg_*.png`.</summary>
        public static string MGLook() => Stage<MGLookTrial>("MGLook");
        public static string MGLookReport() => Report<MGLookTrial>();
        /// <summary>Three fields: three riflemen, a Gunner and a Mauler on Hold fight three riflemen 24 m off, who then
        /// lie down and fall silent (lost: prone at 24 m is not made out). Old rule against new: rounds into the fog
        /// (target: old 0, new some), the roof gun's (old 0, new some), aimed at the spot seen (mean under 0.6 m) and
        /// not where they crawled to (over 2 m).</summary>
        public static string FogFire() => Stage<FogFireTrial>("FogFire");
        public static string FogFireReport() => Report<FogFireTrial>();
        /// <summary>Six riflemen sent to 6 m short of a boulder or a low wall on the enemy's side, then left (Idle), and
        /// on Hold: old rule against new. Sheltered share from the enemy's side (old about what the ground gives, new
        /// 0.6+ for most), braced, how far from their goal (Idle under 7 m + the ring, Hold under 4 m).</summary>
        public static string Brace() => Stage<BraceTrial>("Brace");
        public static string BraceReport() => Report<BraceTrial>();
        /// <summary>Six riflemen left at a field for 15 s (old: standing; new: braced), then eight attack-move at them
        /// from 45 m on the enemy's side, both thinking, 45 s. Men left each side, old against new, over the fields.</summary>
        public static string BraceFight() => Stage<BraceFightTrial>("BraceFight");
        public static string BraceFightReport() => Report<BraceFightTrial>();
        /// <summary>An AI-against-AI match on seed 1000 at 8x, 360 s: per side the recon fire orders, men sent and handed
        /// back, the actions it spent on them; the world's fog episodes, roof-gun rounds into the fog, defence positions
        /// taken; errors (target 0).</summary>
        /// <summary>The AI's memory of a man seen struck down (Perception's struckSeen rule): a Trooper of ours seen by its
        /// riflemen is struck down, a second lies prone and hidden 3 m off after being seen. Target: the struck man's entry
        /// gone at once (Troopers remembered drop by one), the hidden comrade's kept; recon fire 0 orders at the spot in 12 s.</summary>
        public static string StruckMemory() => Stage<StruckMemoryTrial>("StruckMemory");
        public static string StruckMemoryReport() => Report<StruckMemoryTrial>();
        public static string Match() => Stage<DefenceMatchTrial>("Match");
        public static string MatchReport() => Report<DefenceMatchTrial>();

        static string Stage<T>(string name) where T : MonoBehaviour
        {
            if (!EditorApplication.isPlaying) return "not playing";
            var old = Object.FindAnyObjectByType<T>();
            if (old != null) Object.Destroy(old.gameObject);
            new GameObject(name + "Trial").AddComponent<T>();
            return $"staging; call DefenceTrials.{name}Report";
        }

        static string Report<T>() where T : MonoBehaviour
        {
            var r = Object.FindAnyObjectByType<T>();
            if (r == null) return "no trial running";
            return r is BugTrial b ? b.report : r is DefenceMatchTrial m ? m.report : "no trial running";
        }

        internal static void Keep(List<Unit> us) { foreach (var u in us) if (Unit.Live(u)) u.hp = 1e6f; }
    }

    public sealed class MGLookTrial : TacticalTrial
    {
        IEnumerator Start()
        {
            yield return TacticalMatch();
            if (!Ready) { if (report == "staging") report = "no match running"; yield break; }
            HoldStatics();
            var errors = new RosterTrials.ErrorCount();
            var sb = new StringBuilder();
            var rng = new System.Random(2511);
            var fx = Object.FindAnyObjectByType<FXDirector>();
            var rig = Object.FindAnyObjectByType<RTSCamera>();
            if (fx == null || rig == null || !FindRange(rng, 34f, out var a, out var d)) { report = "no effects, camera or field"; ReleaseStatics(); yield break; }
            var side = new Vector2(-d.y, d.x);
            UnitType[] kinds = { UnitType.Mauler, UnitType.Lancer, UnitType.Aegis, UnitType.Ironclad };
            var tanks = new List<Unit>();
            for (int i = 0; i < kinds.Length; i++) tanks.Add(Put(kinds[i], 0, world.NearestReachable(a, a + side * ((i - 1.5f) * 7f))));
            var gunner = Put(UnitType.Gunner, 0, world.NearestReachable(a, a - d * 3f + side * 12f));
            var ours = new List<Unit>(tanks) { gunner };
            var foes = new List<Unit>();
            for (int i = 0; i < 6; i++) { var m = Put(UnitType.Trooper, 1, world.NearestReachable(a, a + d * 22f + side * ((i - 2.5f) * 3f))); m.noMind = true; foes.Add(m); }
            DefenceTrials.Keep(ours); DefenceTrials.Keep(foes);
            world.CmdHold(ours);
            world.CmdHold(foes);
            if (world.Truce) { report = "the Quenching's truce is on: no gun fires (start a fresh day match)"; ClearSpawned(); ReleaseStatics(); errors.Dispose(); yield break; }
            yield return Wait(2f);
            int roofs = 0;
            foreach (var t in tanks) if (t.view != null && t.view.Roof != null) roofs++;
            sb.AppendLine($"roof guns fitted {roofs} of {tanks.Count}");
            int f0 = fx.MGFlashes, c0 = fx.MGCasings, k0 = fx.MGDustKicks, l0 = fx.MGLights, t0 = fx.MGTracersDrawn, s0 = world.TankGunShots;
            float r0 = Time.realtimeSinceStartup;
            int samples = 0, good = 0;
            var perType = new int[kinds.Length, 2];
            float tEnd = world.time + 10f;
            while (world.time < tEnd)
            {
                DefenceTrials.Keep(ours); DefenceTrials.Keep(foes);
                foreach (var m in foes) m.cooldown = 99f;
                for (int i = 0; i < tanks.Count; i++)
                {
                    var t = tanks[i];
                    var rg = t.view != null ? t.view.Roof : null;
                    if (rg == null || !Unit.Live(t.tankGunTarget) || !world.Sees(0, t.tankGunTarget)) continue;
                    samples++; perType[i, 0]++;
                    if (rg.AimError < 10f) { good++; perType[i, 1]++; }
                }
                yield return null;
            }
            float real = Mathf.Max(0.01f, Time.realtimeSinceStartup - r0);
            var byType = new StringBuilder();
            for (int i = 0; i < kinds.Length; i++) byType.Append($"{(i > 0 ? ", " : "")}{kinds[i]} {perType[i, 1]}/{perType[i, 0]}");
            sb.AppendLine($"aim within 10 deg {good} of {samples} samples ({100f * good / Mathf.Max(1, samples):0}%; target 90%+): {byType}");
            sb.AppendLine($"10 s at 3x ({real:0.0} s real): roof-gun rounds {world.TankGunShots - s0}; per real second flashes {(fx.MGFlashes - f0) / real:0.0}, tracers drawn {(fx.MGTracersDrawn - t0) / real:0}, casings {(fx.MGCasings - c0) / real:0.0} (cap 60), dust {(fx.MGDustKicks - k0) / real:0.0} (cap 45), lights {(fx.MGLights - l0) / real:0.0} (cap 4)");
            // The old look for the A/B: no casings, no dust, no MG tracers.
            FXDirector.LegacyMGLook = true;
            f0 = fx.MGFlashes; c0 = fx.MGCasings; k0 = fx.MGDustKicks; t0 = fx.MGTracersDrawn;
            tEnd = world.time + 4f;
            while (world.time < tEnd) { DefenceTrials.Keep(ours); DefenceTrials.Keep(foes); foreach (var m in foes) m.cooldown = 99f; yield return null; }
            FXDirector.LegacyMGLook = false;
            sb.AppendLine($"old look 4 s: casings {fx.MGCasings - c0}, dust {fx.MGDustKicks - k0}, MG tracers {fx.MGTracersDrawn - t0} (target 0 each)");
            // Pictures: each tank close, the Gunner, the field wide.
            Time.timeScale = 0.3f;
            for (int i = 0; i <= tanks.Count; i++)
            {
                var u = i < tanks.Count ? tanks[i] : gunner;
                float yaw = Mathf.Atan2(d.x, d.y) * Mathf.Rad2Deg + 60f;
                rig.Snap(u.pos + d * 3f, yaw, i < tanks.Count ? 15f : 11f);
                float until = Time.realtimeSinceStartup + 1.2f;
                while (Time.realtimeSinceStartup < until) { DefenceTrials.Keep(ours); DefenceTrials.Keep(foes); foreach (var m in foes) m.cooldown = 99f; yield return null; }
                ScreenCapture.CaptureScreenshot($"Temp/mg_{(i < tanks.Count ? kinds[i].ToString() : "Gunner")}.png", 2);
                yield return null; yield return null;
            }
            rig.Snap(a + d * 10f, Mathf.Atan2(d.x, d.y) * Mathf.Rad2Deg + 70f, 34f);
            float u2 = Time.realtimeSinceStartup + 1.2f;
            while (Time.realtimeSinceStartup < u2) { DefenceTrials.Keep(ours); DefenceTrials.Keep(foes); foreach (var m in foes) m.cooldown = 99f; yield return null; }
            ScreenCapture.CaptureScreenshot("Temp/mg_wide.png", 2);
            yield return null; yield return null;
            Time.timeScale = 3f;
            sb.Append($"errors {errors.count}" + (errors.first != null ? " first: " + errors.first.Split('\n')[0] : "") + "; shots Temp/mg_<Mauler|Lancer|Aegis|Ironclad|Gunner|wide>.png");
            errors.Dispose();
            ClearSpawned();
            ReleaseStatics();
            report = sb.ToString();
        }

        protected override void OnDestroy() { FXDirector.LegacyMGLook = false; base.OnDestroy(); }
    }

    public sealed class FogFireTrial : TacticalTrial
    {
        IEnumerator Start()
        {
            yield return TacticalMatch();
            if (!Ready) { if (report == "staging") report = "no match running"; yield break; }
            HoldStatics();
            var errors = new RosterTrials.ErrorCount();
            var rng = new System.Random(7307);
            var sb = new StringBuilder();
            int fields = 0;
            var rounds = new int[2]; var gunRounds = new int[2]; var episodes = new int[2]; var taken = new float[2]; var lost = new int[2];
            float aimSeen = 0f, aimNow = 0f; int aimN = 0;
            for (int f = 0; f < 3; f++)
            {
                if (!FindRange(rng, 34f, out var a, out var d)) continue;
                fields++;
                var side = new Vector2(-d.y, d.x);
                for (int pass = 0; pass < 2; pass++)
                {
                    Unit.LegacyFogFire = pass == 0;
                    world.SmokeClouds.Clear();
                    yield return Wait(2.2f);
                    var ours = new List<Unit>();
                    for (int i = 0; i < 3; i++) ours.Add(Put(UnitType.Trooper, 0, world.NearestReachable(a, a + side * ((i - 1f) * 2.2f))));
                    ours.Add(Put(UnitType.Gunner, 0, world.NearestReachable(a, a + side * 4.5f)));
                    var tank = Put(UnitType.Mauler, 0, world.NearestReachable(a, a - d * 5f - side * 6f));
                    ours.Add(tank);
                    world.CmdHold(ours);
                    Vector2 them = a + d * 24f;
                    var foes = new List<Unit>();
                    for (int i = 0; i < 3; i++) { var m = Put(UnitType.Trooper, 1, world.NearestReachable(a, them + side * ((i - 1) * 1.8f))); m.noMind = true; foes.Add(m); }
                    world.CmdHold(foes);
                    // Seen and fought first.
                    float t0 = world.time;
                    while (world.time - t0 < 4f) { DefenceTrials.Keep(ours); DefenceTrials.Keep(foes); foreach (var m in foes) m.posture = Posture.Stand; yield return null; }
                    // Then down and silent: lost to the side (prone at 24 m is not made out once the gun has been quiet 3 s).
                    var seenAt = new List<Vector2>();
                    foreach (var m in foes) seenAt.Add(m.pos);
                    int b0 = world.BlindShots, g0 = world.GunFogShots, e0 = world.FogEpisodes, last = world.BlindShots;
                    var hp = new float[foes.Count];
                    bool crawled = false;
                    int lostNow = 0;
                    t0 = world.time;
                    while (world.time - t0 < 10f)
                    {
                        DefenceTrials.Keep(ours);
                        for (int i = 0; i < foes.Count; i++)
                        {
                            var m = foes[i];
                            if (!Unit.Live(m)) continue;
                            m.posture = Posture.Prone;
                            m.cooldown = 99f;
                            if (m.hp < 1e6f) taken[pass] += 1e6f - m.hp;
                            m.hp = 1e6f;
                        }
                        // Away along their line, crawling, once lost: the aim must stay where they were seen.
                        if (!crawled && world.time - t0 > 5f)
                        {
                            crawled = true;
                            for (int i = 0; i < foes.Count; i++) world.CmdMove(new List<Unit> { foes[i] }, seenAt[i] + side * 5f, false);
                            lostNow = 0;
                            foreach (var m in foes) if (!world.Sees(0, m)) lostNow++;
                            lost[pass] += lostNow;
                        }
                        if (pass == 1 && crawled && world.BlindShots > last && world.LastBlindAt != Vector2.zero)
                        {
                            float ms = float.MaxValue, mn = float.MaxValue;
                            for (int i = 0; i < foes.Count; i++)
                            {
                                ms = Mathf.Min(ms, (world.LastBlindAt - seenAt[i]).magnitude);
                                mn = Mathf.Min(mn, (world.LastBlindAt - foes[i].pos).magnitude);
                            }
                            aimSeen += ms; aimNow += mn; aimN++;
                        }
                        last = world.BlindShots;
                        yield return null;
                    }
                    rounds[pass] += world.BlindShots - b0;
                    gunRounds[pass] += world.GunFogShots - g0;
                    episodes[pass] += world.FogEpisodes - e0;
                    ClearSpawned();
                    yield return Wait(1f);
                }
            }
            Unit.LegacyFogFire = false;
            sb.AppendLine($"{fields} fields; foes lost to the side 5 s after going down: old {lost[0]}, new {lost[1]} of {3 * fields}");
            sb.AppendLine($"rounds into the fog (soldiers): old {rounds[0]}, new {rounds[1]} (target old 0, new some); roof gun's: old {gunRounds[0]}, new {gunRounds[1]}; episodes old {episodes[0]}, new {episodes[1]}");
            sb.AppendLine($"damage those rounds did to the hidden men: old {taken[0]:0}, new {taken[1]:0}");
            sb.AppendLine(aimN > 0 ? $"after they crawled 5 m: {aimN} rounds, aimed {aimSeen / aimN:0.00} m from where they were seen (target under 0.6) and {aimNow / aimN:0.0} m from where they are (target over 2)" : "after they crawled: no rounds sampled");
            sb.Append($"errors {errors.count}" + (errors.first != null ? " first: " + errors.first.Split('\n')[0] : ""));
            errors.Dispose();
            ReleaseStatics();
            report = sb.ToString();
        }

        protected override void OnDestroy() { Unit.LegacyFogFire = false; base.OnDestroy(); }
    }

    /// <summary>Fields beside cover on the enemy's side: a boulder or a low wall, away from both bases, open ground in front.</summary>
    public abstract class BraceTrialBase : TacticalTrial
    {
        protected bool FindCoverField(System.Random rng, out Vector2 goal, out Vector2 foeDir)
        {
            goal = foeDir = default;
            var cands = new List<Vector2>();
            foreach (var b in world.boulders)
                if (b != null && !b.smashed && b.Radius > 0.7f) cands.Add(b.Pos);
            if (world.Sight != null) foreach (var w in world.Sight.Runs) if (!w.smashed && w.height < 1.3f) cands.Add(w.Mid);
            for (int tries = 0; tries < 300 && cands.Count > 0; tries++)
            {
                var c = cands[rng.Next(cands.Count)];
                if ((c - map.StartPos(0)).magnitude < 60f || (c - map.StartPos(1)).magnitude < 60f || !map.InBounds(c, 40f)) continue;
                var fd = (map.StartPos(1) - c).normalized;
                var g = c - fd * 6f;
                if (!world.Walkable(g, 0.8f) || !world.Walkable(g - fd * 25f, 1f) || map.WaterDepth(g) > -0.3f) continue;
                if ((world.NearestReachable(g, g - fd * 25f) - (g - fd * 25f)).magnitude > 3f) continue;
                goal = g; foeDir = fd;
                return true;
            }
            return false;
        }
    }

    public sealed class BraceTrial : BraceTrialBase
    {
        IEnumerator Start()
        {
            yield return TacticalMatch();
            if (!Ready) { if (report == "staging") report = "no match running"; yield break; }
            HoldStatics();
            var errors = new RosterTrials.ErrorCount();
            var rng = new System.Random(3131);
            var sb = new StringBuilder();
            int fields = 0;
            int braceMoves0 = world.BraceMoves;
            // [hold 0/1][old 0 / new 1]: men, sheltered >= 0.6, braced, share sum, farthest from goal
            var detail = new StringBuilder();
            var men = new int[2, 2]; var shel = new int[2, 2]; var braced = new int[2, 2]; var share = new float[2, 2]; var far = new float[2, 2];
            for (int f = 0; f < 4; f++)
            {
                if (!FindCoverField(rng, out var goal, out var fd)) continue;
                fields++;
                for (int hold = 0; hold < 2; hold++)
                    for (int pass = 0; pass < 2; pass++)
                    {
                        Unit.LegacyBrace = pass == 0;
                        var start = goal - fd * 25f;
                        var sel = new List<Unit>();
                        var side = new Vector2(-fd.y, fd.x);
                        for (int i = 0; i < 6; i++) sel.Add(Put(UnitType.Trooper, 0, world.NearestReachable(start, start + side * ((i - 2.5f) * 1.5f))));
                        DefenceTrials.Keep(sel);
                        world.CmdMove(sel, goal, false);
                        float t0 = world.time;
                        bool all;
                        do { yield return Wait(0.5f); all = true; foreach (var u in sel) if (u.order != Order.Idle) all = false; } while (!all && world.time - t0 < 30f);
                        var anchor = new Vector2[sel.Count];
                        for (int i = 0; i < sel.Count; i++) anchor[i] = hold == 1 ? sel[i].pos : sel[i].orderPos;
                        if (hold == 1) world.CmdHold(sel);
                        yield return Wait(15f);
                        int arrived = 0, brN = 0; float brS = 0f, unS = 0f;
                        for (int i = 0; i < sel.Count; i++)
                        {
                            var u = sel[i];
                            // Only men who got to the goal (a start on ground with no way there stops them short).
                            if ((anchor[i] - goal).magnitude > 10f) continue;
                            arrived++;
                            float s = world.BraceShelterProbe(u.pos, fd, 0);
                            if (u.Braced) { brN++; brS += s; } else unS += s;
                            men[hold, pass]++;
                            share[hold, pass] += s;
                            if (s >= 0.6f) shel[hold, pass]++;
                            if (u.Braced) braced[hold, pass]++;
                            far[hold, pass] = Mathf.Max(far[hold, pass], (u.pos - anchor[i]).magnitude);
                        }
                        detail.AppendLine($"  f{f} {(hold == 1 ? "hold" : "idle")} {(pass == 0 ? "old" : "new")}: arrived {arrived}/6, braced {brN} (share {(brN > 0 ? brS / brN : 0f):0.00}), not braced share {(arrived - brN > 0 ? unS / (arrived - brN) : 0f):0.00}");
                        ClearSpawned();
                        yield return Wait(1f);
                    }
            }
            Unit.LegacyBrace = false;
            sb.Append(detail);
            sb.AppendLine($"{fields} fields (a boulder or low wall 6 m ahead of the goal, toward the enemy's side)");
            for (int hold = 0; hold < 2; hold++)
                sb.AppendLine($"{(hold == 0 ? "Idle at the goal" : "Hold where they stopped")}: sheltered 0.6+ old {shel[hold, 0]}/{men[hold, 0]}, new {shel[hold, 1]}/{men[hold, 1]}; " +
                              $"mean share old {share[hold, 0] / Mathf.Max(1, men[hold, 0]):0.00}, new {share[hold, 1] / Mathf.Max(1, men[hold, 1]):0.00}; braced new {braced[hold, 1]}; " +
                              $"farthest from {(hold == 0 ? "his goal" : "where he stood")} old {far[hold, 0]:0.0} m, new {far[hold, 1]:0.0} m (target {(hold == 0 ? "7" : "4")} m + a step)");
            sb.Append($"defence positions taken {world.BraceMoves - braceMoves0}; errors {errors.count}" + (errors.first != null ? " first: " + errors.first.Split('\n')[0] : ""));
            errors.Dispose();
            ReleaseStatics();
            report = sb.ToString();
        }

        protected override void OnDestroy() { Unit.LegacyBrace = false; base.OnDestroy(); }
    }

    public sealed class BraceFightTrial : BraceTrialBase
    {
        IEnumerator Start()
        {
            yield return TacticalMatch();
            if (!Ready) { if (report == "staging") report = "no match running"; yield break; }
            HoldStatics();
            var errors = new RosterTrials.ErrorCount();
            var rng = new System.Random(4242);
            var sb = new StringBuilder();
            int fields = 0;
            var defLeft = new int[2]; var attLeft = new int[2];
            var lines = new StringBuilder();
            for (int f = 0; f < 5; f++)
            {
                if (!FindCoverField(rng, out var goal, out var fd)) continue;
                fields++;
                for (int pass = 0; pass < 2; pass++)
                {
                    Unit.LegacyBrace = pass == 0;
                    var side = new Vector2(-fd.y, fd.x);
                    var start = goal - fd * 20f;
                    var def = new List<Unit>();
                    for (int i = 0; i < 6; i++) def.Add(Put(UnitType.Trooper, 0, world.NearestReachable(start, start + side * ((i - 2.5f) * 1.5f))));
                    world.CmdMove(def, goal, false);
                    yield return Wait(22f);
                    var att = new List<Unit>();
                    var from = goal + fd * 45f;
                    for (int i = 0; i < 8; i++) att.Add(Put(UnitType.Trooper, 1, world.NearestReachable(goal, from + side * ((i - 3.5f) * 1.6f))));
                    world.CmdMove(att, goal, true);
                    yield return Wait(45f);
                    int d = 0, a = 0;
                    foreach (var u in def) if (Unit.Live(u)) d++;
                    foreach (var u in att) if (Unit.Live(u)) a++;
                    defLeft[pass] += d; attLeft[pass] += a;
                    lines.Append($" f{f}{(pass == 0 ? "old" : "new")} {d}-{a}");
                    ClearSpawned();
                    yield return Wait(2f);
                }
            }
            Unit.LegacyBrace = false;
            sb.AppendLine($"{fields} fields, six defenders against eight attack-moving from 45 m, 45 s: defenders left old {defLeft[0]}, new {defLeft[1]} of {6 * fields}; attackers left old {attLeft[0]}, new {attLeft[1]} of {8 * fields}");
            sb.AppendLine("per field (defenders-attackers):" + lines);
            sb.Append($"errors {errors.count}" + (errors.first != null ? " first: " + errors.first.Split('\n')[0] : ""));
            errors.Dispose();
            ReleaseStatics();
            report = sb.ToString();
        }

        protected override void OnDestroy() { Unit.LegacyBrace = false; base.OnDestroy(); }
    }

    public sealed class StruckMemoryTrial : TacticalTrial
    {
        IEnumerator Start()
        {
            yield return TacticalMatch();
            if (!Ready) { if (report == "staging") report = "no match running"; yield break; }
            var boot = StarForge.Game.GameBootstrap.Instance;
            var ai = boot != null ? boot.AI : null;
            if (ai == null) { report = "no AI Commander"; yield break; }
            HoldStatics();
            Commander.Suspended = false;   // its Perception must run (it gives no orders in 20 s worth checking but recon fire)
            var rng = new System.Random(919);
            var errors = new RosterTrials.ErrorCount();
            var sb = new StringBuilder();
            var strike = typeof(GameWorld).GetMethod("StrikeDown", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
            int fields = 0, struckGone = 0, comradeKept = 0, reconAt = 0;
            for (int f = 0; f < 3 && strike != null; f++)
            {
                if (!FindRange(rng, 30f, out var a, out var d)) continue;
                fields++;
                var side = new Vector2(-d.y, d.x);
                var watchers = new List<Unit>();
                for (int i = 0; i < 3; i++) { var w = Put(UnitType.Trooper, 1, world.NearestReachable(a, a + side * ((i - 1) * 2f))); w.noMind = true; w.cooldown = 99f; watchers.Add(w); }
                world.CmdHold(watchers);
                var them = a + d * 22f;
                var struck = Put(UnitType.Trooper, 0, world.NearestReachable(a, them));
                var comrade = Put(UnitType.Trooper, 0, world.NearestReachable(a, them + side * 3f));
                struck.noMind = comrade.noMind = true;
                struck.cooldown = comrade.cooldown = 99f;
                world.CmdHold(new List<Unit> { struck, comrade });
                float t0 = world.time;
                while (world.time - t0 < 3f) { foreach (var w in watchers) w.cooldown = 99f; struck.cooldown = comrade.cooldown = 99f; yield return null; }
                int Near(Vector2 p) { int n = 0; foreach (var r in ai.Perception.Enemies) if (r.type == UnitType.Trooper && (r.pos - p).magnitude < 2f) n++; return n; }
                int before = Near(struck.pos), compBefore = Near(comrade.pos);
                // The comrade goes down flat and quiet (unseen at 22 m prone), then the struck man is struck down in sight.
                comrade.posture = Posture.Prone;
                t0 = world.time;
                while (world.time - t0 < 2.5f) { comrade.posture = Posture.Prone; comrade.cooldown = 99f; foreach (var w in watchers) w.cooldown = 99f; yield return null; }
                Vector2 spot = struck.pos;
                strike.Invoke(world, new object[] { struck, 30f, 3f, watchers[0] });
                int r0 = ai.ReconOrders;
                t0 = world.time;
                // Read 1 s after the strike: by 8 s unseen the comrade's entry goes by Forget's grace anyway.
                int after = -1, compAfter = -1;
                while (world.time - t0 < 12f)
                {
                    comrade.posture = Posture.Prone; comrade.cooldown = 99f; foreach (var w in watchers) w.cooldown = 99f;
                    if (after < 0 && world.time - t0 > 1f) { after = Near(spot); compAfter = Near(comrade.pos); }
                    yield return null;
                }
                if (before > 0 && after == 0) struckGone++;
                if (compBefore > 0 && compAfter > 0) comradeKept++;
                if (ai.ReconOrders > r0 && (ai.LastReconAt - spot).magnitude < 3f) reconAt++;
                sb.AppendLine($"  field {f}: struck man's entry {before} -> {after}; comrade {compBefore} -> {compAfter} (seen now {world.Sees(1, comrade)}); recon orders at the spot {(ai.ReconOrders > r0 && (ai.LastReconAt - spot).magnitude < 3f ? 1 : 0)}");
                ClearSpawned();
                yield return Wait(1f);
            }
            sb.Insert(0, $"{fields} fields: struck man's entry gone {struckGone}/{fields} (target all), hidden comrade's kept {comradeKept}/{fields} (target all), recon fire at the spot {reconAt} (target 0)\n");
            sb.Append($"errors {errors.count}" + (errors.first != null ? " first: " + errors.first.Split('\n')[0] : "") + (strike == null ? "; StrikeDown not found" : ""));
            errors.Dispose();
            ReleaseStatics();
            report = sb.ToString();
        }
    }

    /// <summary>An AI-against-AI match (RosterAIvsAI's staging): what the round's rules do in play.</summary>
    [NoAutoStaticsCleanup]
    public sealed class DefenceMatchTrial : MonoBehaviour
    {
        public string report = "staging";
        public static float Seconds = 360f;
        bool wasSpectate, wasMemory, wasFixed, restored = true;
        uint wasSeed;
        RosterTrials.ErrorCount errors;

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
            StarForge.Game.MatchSettings.seed = 1000;
            boot.StartMatch();
            yield return new WaitForSecondsRealtime(1.5f);
            Time.timeScale = 8f;
            errors = new RosterTrials.ErrorCount();
            while (world.time < Seconds && world.winner < 0)
            {
                report = $"running {world.time:0}/{Seconds:0} s";
                yield return new WaitForSecondsRealtime(1f);
            }
            var sb = new StringBuilder();
            sb.AppendLine($"seed 1000, {world.time:0} s, winner {world.winner}, errors {errors.count}" + (errors.first != null ? " first: " + errors.first.Split('\n')[0] : ""));
            sb.AppendLine($"fog episodes {world.FogEpisodes}, blind rounds {world.BlindShots} (hits {world.BlindHits}), roof-gun rounds into the fog {world.GunFogShots} (hits {world.GunFogHits}), defence positions taken {world.BraceMoves}");
            for (int t = 0; t < world.SideCount; t++)
            {
                var ai = t == 1 ? boot.AI : t == 0 ? boot.PlayerProxy : null;
                if (ai == null) { sb.AppendLine($"team {t}: no Commander"); continue; }
                sb.AppendLine($"team {t}: recon fire orders {ai.ReconOrders}, men sent {ai.ReconUnits}, handed back {ai.ReconHandedBack}; APM {ai.BudgetBySite()}");
            }
            report = sb.ToString();
            Restore();
        }
    }
}
