// GuildTrials.cs -- checks for the Diggers under the guild's rule (World/GameWorld.Guild.cs; World notes, "The guild").
// Run: orders refused, a site pegged and raised, a peg struck, two hands on a big site, ore a seen gun covers left,
// a peg in a gun's reach waited out, the Prospector's gun at its work. EvalOld: a Quick run with the old rule, for the A/B.
using System.Collections;
using System.Collections.Generic;
using System.Text;
using UnityEditor;
using UnityEngine;
using StarForge.AI;
using StarForge.Game;
using StarForge.Sim;
using StarForge.View;
using StarForge.World;

namespace StarForge.EditorTools
{
    public static class GuildTrials
    {
        /// <summary>The guild's rule end to end (play mode, ~2 min at 3x, the opponent AI suspended). Targets: 0 of the
        /// orders reach a Digger, Hauler or Prospector while a Trooper in the same selection takes them; a pegged Bunkhouse
        /// claimed within 1 s, raised and finished; a Trooper sent onto a peg gets to its middle and is asked off when its Digger comes; a struck
        /// peg gives back all its ore and its Digger goes back to work; a Foundry peg gets two Diggers with hands spare;
        /// after a seen Sentinel by a seam, 0 workers on the ore it covers within 6 s; a peg in its reach unclaimed for 8 s,
        /// claimed within a few seconds once it is gone; the Prospector fires at a Trooper while it mines; 0 errors.</summary>
        public static string Run() => Stage<GuildTrial>("Run");
        public static string RunReport() => Report<GuildTrial>();

        /// <summary>Loads under a seen tower (play mode, ~1 min at 3x, the opponent AI suspended). A: three full Diggers set
        /// Idle 20-26 m from the main Foundry, on one side, which a seen Sentinel covers: walked beside it, they bring their
        /// loads in (target: all within about 15 s; one stood there for good before). B: a full Digger in a seen Sentinel's reach when
        /// every Foundry of its side falls: it walks out of the reach (target: within about 6 s; "never" under
        /// LegacyGuildMech). 0 errors.</summary>
        public static string Loads() => Stage<GuildLoadsTrial>("Loads");
        public static string LoadsReport() => Report<GuildLoadsTrial>();

        /// <summary>The guild's rarer paths, both sides, at 8x (play mode, ~1 min, the AIs suspended). N: with no Foundry
        /// left a full Digger waiting in Return stands where a Foundry is pegged: asked off, the site goes up (target: raised
        /// within about 10 s, given up 0). C: a claimer held where it stands lets its plan go after `PlanClaimFor` (target
        /// 90-91 s after the claim, given up +1). 0 errors.</summary>
        public static string Extra() => Stage<GuildExtraTrial>("Extra");
        public static string ExtraReport() => Report<GuildExtraTrial>();

        /// <summary>The guild round's A/B: a Quick evaluation with every game under the old rule (Diggers ordered, sites
        /// raised at the order; AIEvalRunner.HoldGuildLegacy, cleared when the run reports). Not in play mode.</summary>
        public static string EvalOld()
        {
            AIEvalRunner.HoldGuildLegacy = true;
            string refused = AIEvalMenu.Run(1, 720f);
            if (refused != null) AIEvalRunner.HoldGuildLegacy = false;
            return refused ?? "started: Quick with Diggers under orders (LegacyGuild)";
        }

        /// <summary>Five Macro games of the Full (900 s cap) under the guild (MacroNew) or with Diggers under orders
        /// (MacroOld): the guild Quick capped against Macro losing 47 Diggers where the old rule won (2026-12-03).
        /// TurtleNew/TurtleOld: the same against the Turtle (where the guild won sooner, 371 s against 715).</summary>
        public static string MacroNew() => OpponentRun(StarForge.AI.ScriptedOpponent.Kind.Macro, false);
        public static string MacroOld() => OpponentRun(StarForge.AI.ScriptedOpponent.Kind.Macro, true);
        public static string TurtleNew() => OpponentRun(StarForge.AI.ScriptedOpponent.Kind.Turtle, false);
        public static string TurtleOld() => OpponentRun(StarForge.AI.ScriptedOpponent.Kind.Turtle, true);

        /// <summary>The guild's answer to their Mech, A/B for a trial in the same play (e.g. BugTrials.MechInOreHuntingWhole
        /// after it): MechOld the first rule (a seam just outside its 40 m, nearest the Digger), MechNew today's (homeward,
        /// outlying seams 20 m further out, never a walk past it). Cleared at play stop (AgentInbox).</summary>
        public static string MechOld() { if (!EditorApplication.isPlaying) return "not playing (the switch is cleared at play stop)"; GameWorld.LegacyGuildMech = true; return "LegacyGuildMech on: the guild's first answer to their Mech, until play stops"; }
        public static string MechNew() { GameWorld.LegacyGuildMech = false; return "LegacyGuildMech off: Diggers their Mech drives go to ore nearest home, never past it"; }
        /// <summary>For a queue `wait` after MacroNew/MacroOld/TurtleNew/TurtleOld (a `call` that starts an evaluation):
        /// "running" while it is asked for or playing, then where its report is.</summary>
        public static string EvalReport() => AIEvalRunner.Pending
            ? $"running: {(EditorApplication.isPlaying ? "playing" : "starting")}"
            : "done: " + System.IO.Path.Combine(Application.persistentDataPath, "starforge_ai_eval.txt");

        /// <summary>Macro x5 under the guild with the probe on (debug: each AI worker lost near their Mech, what its guild knew).</summary>
        public static string MacroProbe() => Probed(() => OpponentRun(StarForge.AI.ScriptedOpponent.Kind.Macro, false), false);
        /// <summary>The same with the guild's first answer to their Mech held (`LegacyGuildMech`): the game-level A/B.</summary>
        public static string MacroMechOld() => Probed(() => OpponentRun(StarForge.AI.ScriptedOpponent.Kind.Macro, false), true);

        static string Probed(System.Func<string> run, bool mechOld)
        {
            AIEvalRunner.HoldGuildProbe = true;
            AIEvalRunner.HoldGuildMechLegacy = mechOld;
            string r = run();
            if (!r.StartsWith("started")) { AIEvalRunner.HoldGuildProbe = false; AIEvalRunner.HoldGuildMechLegacy = false; }
            return r + (mechOld ? ", the guild's first answer to their Mech" : "") + ", guild probe on";
        }

        static string OpponentRun(StarForge.AI.ScriptedOpponent.Kind kind, bool old)
        {
            PlayerPrefs.SetInt(AIEvalRunner.PrefOnly, (int)kind);
            PlayerPrefs.SetInt(AIEvalRunner.PrefFirst, 0);
            AIEvalRunner.HoldGuildLegacy = old;
            string refused = AIEvalMenu.Run(5, 900f);
            if (refused != null) AIEvalRunner.HoldGuildLegacy = false;
            return refused ?? $"started: {kind} x5, 900 s, {(old ? "Diggers under orders (LegacyGuild)" : "the guild's rule")}";
        }

        static string Stage<T>(string name) where T : BugTrial
        {
            if (!EditorApplication.isPlaying) return "not playing";
            var old = Object.FindAnyObjectByType<T>();
            if (old != null) Object.Destroy(old.gameObject);
            new GameObject("Guild" + name + "Trial").AddComponent<T>();
            return $"staging; call GuildTrials.{name}Report in about two minutes";
        }

        static string Report<T>() where T : BugTrial
        {
            var r = Object.FindAnyObjectByType<T>();
            return r == null ? "no trial running" : r.report;
        }
    }

    public sealed class GuildLoadsTrial : BugTrial
    {
        // Foundries part B took away and has not put back yet (put back in OnDestroy if the trial is cut short).
        List<(UnitType t, Vector2 p, float yaw)> fallen;

        IEnumerator Start()
        {
            yield return EnsureMatch();
            if (!Ready) { report = "no match running"; yield break; }
            if (GameWorld.LegacyGuild) { report = "GameWorld.LegacyGuild is on: the trial is for the guild's rule"; yield break; }
            HoldStatics();
            var sb = new StringBuilder();
            sb.AppendLine($"LegacyGuildMech {GameWorld.LegacyGuildMech} (on: the first rule, B never walks clear)");
            using (var errors = new RosterTrials.ErrorCount())
            {
                Unit home = null;
                Vector2 start = map.StartPos(0);
                foreach (var u in world.units)
                    if (Unit.Live(u) && u.team == 0 && u.Type == UnitType.Foundry && u.Complete && (home == null || (u.pos - start).sqrMagnitude < (home.pos - start).sqrMagnitude)) home = u;
                if (home == null) { report = "no Foundry"; ReleaseStatics(); yield break; }
                float reach = Defs.Get(UnitType.Sentinel).range;
                Vector2 d = (map.StartPos(1) - home.pos).normalized;

                // A. The main Foundry under a seen Sentinel; a full Digger 20 m off on the far side, set Idle.
                {
                    var gun = Put(UnitType.Sentinel, 1, world.NearestWalkable(home.pos + d * (reach - 10f), 6f));
                    var look = Put(UnitType.Trooper, 0, world.NearestWalkable(gun.pos - d * 6f, 4f));
                    float t0 = world.time;
                    while (world.time - t0 < 6f && !(world.Sees(0, gun) && world.GuildDanger(0, home.pos))) { Hold(gun); yield return null; }
                    bool covered = world.GuildDanger(0, home.pos);
                    // Three on one side: they share WalkToFoundry's goal, so the later ones stop behind the first.
                    var digs = new Unit[3];
                    var inAt = new float[3];
                    for (int i = 0; i < 3; i++) digs[i] = Put(UnitType.Worker, 0, world.NearestReachable(home.pos, home.pos - d * (20f + 3f * i)));
                    yield return null;
                    int ore0 = world.factions[0].ore, flips = 0;
                    var last = new Order[3];
                    for (int i = 0; i < 3; i++)
                    { var g = digs[i]; g.harvestNode = null; g.carrying = g.def.carry; g.order = Order.Idle; g.Halt(); inAt[i] = -1f; last[i] = Order.Idle; }
                    float t1 = world.time;
                    while (world.time - t1 < 30f)
                    {
                        Hold(gun);
                        int left = 0;
                        for (int i = 0; i < 3; i++)
                        {
                            var g = digs[i];
                            if (!Unit.Live(g) || inAt[i] >= 0f) continue;
                            if (g.order != last[i]) { if (g.order == Order.Move) flips++; last[i] = g.order; }
                            if (g.carrying == 0) inAt[i] = world.time - t1; else left++;
                        }
                        if (left == 0) break;
                        yield return null;
                    }
                    sb.AppendLine($"covered core: Sentinel {(gun.pos - home.pos).magnitude:0} m from the main Foundry, seen {world.Sees(0, gun)}, covers it {covered}; " +
                                  $"three full Diggers 20-26 m off on one side brought their loads in after {Secs(inAt[0])}, {Secs(inAt[1])}, {Secs(inAt[2])} " +
                                  $"(target all within about 15 s; one stood there for good before), walks set {flips}, ore +{world.factions[0].ore - ore0}");
                    Vector2 gunAt = gun.pos;
                    Remove(gun);
                    yield return Wait(2f);   // its spot seen empty (the Trooper stands by), so the guild drops it
                    sb.AppendLine($"  the removed Sentinel still believed after 2 s: {world.GuildDanger(0, gunAt)} (target False)");
                    Remove(look); foreach (var g in digs) Remove(g);
                    yield return Wait(1f);
                }

                // B. Every Foundry of ours falls with a full Digger in a seen Sentinel's reach: it walks out of the reach.
                {
                    var gun = Put(UnitType.Sentinel, 1, world.NearestWalkable(home.pos + d * 30f, 6f));
                    var look = Put(UnitType.Trooper, 0, world.NearestWalkable(gun.pos + new Vector2(-d.y, d.x) * 8f, 4f));
                    var dig = Put(UnitType.Worker, 0, world.NearestReachable(home.pos, gun.pos - d * 15f));
                    float t0 = world.time;
                    // Until the guild holds it as a gun (TickGuild, twice a second), not merely seen.
                    while (world.time - t0 < 6f && !(world.Sees(0, gun) && world.GuildDanger(0, dig.pos))) { Hold(gun); yield return null; }
                    // Finished ones only (NearestDropoff skips sites); Remove is no Kill, so their supply is taken off here.
                    int cap0 = world.factions[0].supplyCap;
                    var fell = fallen = new List<(UnitType t, Vector2 p, float yaw)>();
                    foreach (var u in world.units)
                        if (Unit.Live(u) && u.team == 0 && u.Type == UnitType.Foundry && u.Complete)
                        { fell.Add((u.Type, u.pos, u.yaw)); world.factions[0].supplyCap -= u.def.supplyGive; Remove(u); }
                    dig.harvestNode = null; dig.carrying = dig.def.carry; dig.order = Order.Return; dig.Halt();
                    bool inReach0 = world.GuildDanger(0, dig.pos);
                    float t1 = world.time, outAt = -1f;
                    while (world.time - t1 < 12f && Unit.Live(dig))
                    {
                        Hold(gun);
                        if (!world.GuildDanger(0, dig.pos)) { outAt = world.time - t1; break; }
                        yield return null;
                    }
                    sb.AppendLine($"no Foundry: {fell.Count} Foundry fell, a full Digger {(dig.pos - gun.pos).magnitude:0} m from a seen Sentinel " +
                                  $"(in its reach {inReach0}) out of it after {Secs(outAt)} (target within about 6 s), order {dig.order}, load {dig.carrying}");
                    Vector2 gunAt = gun.pos;
                    Remove(gun);
                    yield return Wait(2f);
                    sb.AppendLine($"  the removed Sentinel still believed after 2 s: {world.GuildDanger(0, gunAt)} (target False)");
                    Remove(look); Remove(dig);
                    yield return Wait(3f);   // the ruins gone before a Foundry stands there again
                    PutBack();
                    yield return Wait(1f);
                    sb.AppendLine($"  put back: supply cap {cap0} -> {world.factions[0].supplyCap} (target equal)");
                }
                sb.AppendLine($"errors {errors.count}" + (errors.first != null ? " first: " + errors.first.Split('\n')[0] : ""));
            }
            ClearSpawned();
            ReleaseStatics();
            report = "GuildTrials.Loads\n" + sb;
        }

        // A completed Spawn adds the supply back; the yaw is passed (set after, the model kept a random one).
        void PutBack()
        {
            // Not while the scene is torn down (play exit disables everything before OnDestroy).
            if (fallen == null || world == null || !world.isActiveAndEnabled) return;
            foreach (var f in fallen) world.Spawn(f.t, 0, f.p, true, f.yaw);
            fallen = null;
        }

        protected override void OnDestroy()
        {
            PutBack();
            base.OnDestroy();
        }

        static void Hold(Unit gun) { if (Unit.Live(gun)) { gun.cooldown = 99f; gun.hp = gun.MaxHp; } }
        static string Secs(float s) => s < 0f ? "never" : $"{s:0.0} s";
    }

    public sealed class GuildExtraTrial : BugTrial
    {
        // Foundries part N took away and has not put back yet (put back in OnDestroy if the trial is cut short).
        List<(int team, UnitType t, Vector2 p, float yaw)> fallen;

        IEnumerator Start()
        {
            yield return EnsureMatch();
            if (!Ready) { report = "no match running"; yield break; }
            if (GameWorld.LegacyGuild) { report = "GameWorld.LegacyGuild is on: the trial is for the guild's rule"; yield break; }
            HoldStatics();
            Time.timeScale = 8f;   // ReleaseStatics puts back the speed from before the hold
            var sb = new StringBuilder();
            var rng = new System.Random(1209);
            using (var errors = new RosterTrials.ErrorCount())
            {
                for (int team = 0; team < 2; team++)
                {
                    Unit home = null;
                    Vector2 start = map.StartPos(team);
                    foreach (var u in world.units)
                        if (Unit.Live(u) && u.team == team && u.Type == UnitType.Foundry && u.Complete && (home == null || (u.pos - start).sqrMagnitude < (home.pos - start).sqrMagnitude)) home = u;
                    if (home == null) { sb.AppendLine($"team {team}: no Foundry"); continue; }
                    int ore0 = world.factions[team].ore;

                    // C. Its claimer held where it stands: the plan is let go after PlanClaimFor.
                    {
                        Vector2 spot = SpotNear(team, home.pos, UnitType.Bunkhouse, 18f, 34f, rng);
                        if (float.IsNaN(spot.x)) sb.AppendLine($"team {team} claim timeout: no spot");
                        else
                        {
                            var hand = Put(UnitType.Worker, team, world.NearestReachable(home.pos, spot + (home.pos - spot).normalized * 12f));
                            yield return null;
                            int gave0 = world.GuildGaveUp;
                            world.factions[team].ore += Defs.Get(UnitType.Bunkhouse).cost;
                            world.CmdBuild(team, UnitType.Bunkhouse, spot);
                            var plan = world.PlanAt(team, spot);
                            float t0 = world.time, claimedAt = -1f, letGo = -1f, moved = 0f;
                            Unit first = null;
                            Vector2 at = Vector2.zero;
                            while (plan != null && world.time - t0 < 130f && world.Plans.Contains(plan))
                            {
                                if (first == null && plan.claimers.Count > 0) { first = plan.claimers[0]; claimedAt = plan.claimedAt; at = first.pos; }
                                if (first != null)
                                {
                                    foreach (var c in plan.claimers) if (Unit.Live(c)) c.Halt();
                                    if (Unit.Live(first)) moved = Mathf.Max(moved, (first.pos - at).magnitude);
                                    if (plan.claimers.Count == 0) { letGo = world.time - claimedAt; break; }
                                }
                                yield return null;
                            }
                            sb.AppendLine($"team {team} claim timeout: claimed {(first != null)}, let go {Secs(letGo)} after the claim (target 90-91 s), " +
                                          $"given up {world.GuildGaveUp - gave0} (target 1), the claimer moved {moved:0.0} m while held");
                            if (plan != null && world.Plans.Contains(plan)) world.CmdCancelPlan(plan);
                            Remove(hand);
                            yield return Wait(1f);
                        }
                    }

                    // N. No Foundry left: a full Digger waiting in Return stands where a Foundry is pegged.
                    {
                        Vector2 spot = SpotNear(team, home.pos, UnitType.Foundry, 22f, 40f, rng);
                        if (float.IsNaN(spot.x)) sb.AppendLine($"team {team} no-Foundry nudge: no spot");
                        else
                        {
                            // Two hands at the middle (a Foundry takes two, HandsFor): the nearest free Diggers, they claim it;
                            // the loaded one waits 2.5 m off, inside the footprint, and must be asked off (NudgeOff, guildToo).
                            var hand = Put(UnitType.Worker, team, spot);
                            var hand2 = Put(UnitType.Worker, team, world.NearestReachable(spot, spot + (home.pos - spot).normalized * -0.8f));
                            var wait = Put(UnitType.Worker, team, world.NearestReachable(spot, spot + (home.pos - spot).normalized * 2.5f));
                            int cap0 = world.factions[team].supplyCap;
                            fallen = new List<(int team, UnitType t, Vector2 p, float yaw)>();
                            foreach (var u in world.units)
                                if (Unit.Live(u) && u.team == team && u.Type == UnitType.Foundry && u.Complete)
                                { fallen.Add((team, u.Type, u.pos, u.yaw)); world.factions[team].supplyCap -= u.def.supplyGive; Remove(u); }
                            yield return null;
                            wait.harvestNode = null; wait.carrying = wait.def.carry; wait.order = Order.Return; wait.Halt();
                            yield return null;
                            int gave0 = world.GuildGaveUp;
                            world.factions[team].ore += Defs.Get(UnitType.Foundry).cost;
                            bool pegged = world.CmdBuild(team, UnitType.Foundry, spot);
                            var plan = world.PlanAt(team, spot);
                            Vector2 mid = plan != null ? plan.pos : spot;
                            float t0 = world.time, raisedAt = -1f, off = -1f, inAtPeg = (wait.pos - mid).magnitude;
                            bool waitClaimed = false, nudged = false;
                            while (plan != null && world.time - t0 < 40f)
                            {
                                waitClaimed |= plan.claimers.Contains(wait);
                                nudged |= wait.order == Order.Move;
                                if (!world.Plans.Contains(plan)) { raisedAt = world.time - t0; off = Unit.Live(wait) ? (wait.pos - mid).magnitude : -1f; break; }
                                yield return null;
                            }
                            sb.AppendLine($"team {team} no-Foundry nudge: {fallen.Count} Foundry gone, pegged {pegged}, the loaded Digger {inAtPeg:0.0} m in at the peg, " +
                                          $"claimed by it {waitClaimed} (target False), asked off {nudged} (target True), raised after {Secs(raisedAt)} (target within about 10 s), " +
                                          $"it {off:0.0} m from the middle then (radius {Defs.Get(UnitType.Foundry).radius:0.0}), load {wait.carrying}, given up {world.GuildGaveUp - gave0} (target 0)");
                            if (plan != null && world.Plans.Contains(plan)) world.CmdCancelPlan(plan);
                            foreach (var u in world.units)
                                if (Unit.Live(u) && u.team == team && u.Type == UnitType.Foundry && !u.Complete && (u.pos - mid).sqrMagnitude < 4f) Remove(u);
                            Remove(wait); Remove(hand); Remove(hand2);
                            yield return Wait(3f);   // the ruins gone before a Foundry stands there again
                            PutBack();
                            yield return Wait(1f);
                            sb.AppendLine($"  put back: supply cap {cap0} -> {world.factions[team].supplyCap} (target equal)");
                        }
                    }
                    world.factions[team].ore = ore0;
                }
                sb.AppendLine($"errors {errors.count}" + (errors.first != null ? " first: " + errors.first.Split('\n')[0] : ""));
            }
            ClearSpawned();
            ReleaseStatics();
            report = "GuildTrials.Extra\n" + sb;
        }

        Vector2 SpotNear(int team, Vector2 c, UnitType t, float from, float to, System.Random rng)
        {
            for (int i = 0; i < 400; i++)
            {
                float a = (float)rng.NextDouble() * Mathf.PI * 2f, r = from + (float)rng.NextDouble() * (to - from);
                var p = c + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * r;
                if (!map.InBounds(p, 20f) || map.WaterDepth(p) > -0.3f || !world.Walkable(p, 1f)) continue;
                if (!world.CanPlace(t, p, team, true) || !world.Reaches(c, p)) continue;
                return p;
            }
            return new Vector2(float.NaN, float.NaN);
        }

        // Not while the scene is torn down (play exit disables everything before OnDestroy). A completed Spawn adds the
        // supply back; the yaw is passed.
        void PutBack()
        {
            if (fallen == null || world == null || !world.isActiveAndEnabled) return;
            foreach (var f in fallen) world.Spawn(f.t, f.team, f.p, true, f.yaw);
            fallen = null;
        }

        protected override void OnDestroy()
        {
            PutBack();
            base.OnDestroy();
        }

        static string Secs(float s) => s < 0f ? "never" : $"{s:0.0} s";
    }

    public sealed class GuildTrial : BugTrial
    {
        readonly List<BuildPlan> pegged = new List<BuildPlan>();
        readonly List<Unit> raised = new List<Unit>();

        IEnumerator Start()
        {
            yield return EnsureMatch();
            if (!Ready) { report = "no match running"; yield break; }
            if (GameWorld.LegacyGuild) { report = "GameWorld.LegacyGuild is on: the trial is for the guild's rule"; yield break; }
            HoldStatics();
            var sb = new StringBuilder();
            var rng = new System.Random(1203);
            using (var errors = new RosterTrials.ErrorCount())
            {
                Unit home = null, dig = null, foeFoundry = null;
                foreach (var u in world.units)
                {
                    if (!Unit.Live(u)) continue;
                    if (u.team == 0 && u.Type == UnitType.Foundry && u.Complete && home == null) home = u;
                    if (u.team == 1 && u.Type == UnitType.Foundry && foeFoundry == null) foeFoundry = u;
                    if (u.team == 0 && u.Type == UnitType.Worker && u.Complete && dig == null) dig = u;
                }
                if (home == null || dig == null || foeFoundry == null) { report = "no Foundry or Digger"; ReleaseStatics(); yield break; }
                world.CheatOre(0, 4000);

                // 1. Orders: none reach the guild, the Trooper beside them takes each.
                {
                    var hauler = Put(UnitType.Hauler, 0, world.NearestWalkable(home.pos + new Vector2(10f, 4f), 8f));
                    var truck = Put(UnitType.Prospector, 0, world.NearestWalkable(home.pos + new Vector2(-10f, 4f), 8f));
                    var rifle = Put(UnitType.Trooper, 0, world.NearestWalkable(home.pos + new Vector2(0f, 12f), 8f));
                    yield return Wait(3f);
                    var guild = new List<Unit> { dig, hauler, truck };
                    var sel = new List<Unit> { dig, hauler, truck, rifle };
                    Unit farOre = null;
                    foreach (var u in world.units)
                        if (Unit.Live(u) && u.Type == UnitType.Ore && u.oreLeft > 0 && (farOre == null || u.Dist(home) > farOre.Dist(home)) && u.Dist(home) < 90f) farOre = u;
                    Vector2 far = world.NearestWalkable(home.pos + (map.StartPos(1) - home.pos).normalized * 30f, 8f);
                    int changed = 0, tries = 0, rifleTook = 0;
                    var names = new StringBuilder();
                    void Try(string name, System.Action order)
                    {
                        var before = new (Order o, Vector2 p, Unit t, Unit n)[guild.Count];
                        for (int i = 0; i < guild.Count; i++) before[i] = (guild[i].order, guild[i].orderPos, guild[i].target, guild[i].harvestNode);
                        var rBefore = (rifle.order, rifle.orderPos, rifle.target);
                        order();
                        for (int i = 0; i < guild.Count; i++)
                        {
                            tries++;
                            var g = guild[i];
                            if (g.order != before[i].o || g.orderPos != before[i].p || g.target != before[i].t || g.harvestNode != before[i].n)
                            { changed++; names.Append($" {name}:{g.Type}"); }
                        }
                        if (rifle.order != rBefore.order || rifle.orderPos != rBefore.orderPos || rifle.target != rBefore.target) rifleTook++;
                    }
                    Try("move", () => world.CmdMove(sel, far, false));
                    Try("attack-move", () => world.CmdMove(sel, far + new Vector2(3f, 0f), true));
                    Try("hold", () => world.CmdHold(sel));
                    Try("attack", () => world.CmdAttack(sel, foeFoundry));
                    Try("stop", () => world.CmdStop(sel));
                    Try("smart", () => world.CmdSmart(sel, far + new Vector2(0f, 3f), null));
                    if (farOre != null) Try("mine", () => world.CmdHarvest(sel, farOre));
                    Try("fire-at", () => world.CmdFireAt(sel, far));
                    sb.AppendLine($"orders: {changed} of {tries} reached a guild worker (target 0){names}; the Trooper took {rifleTook} of 8 " +
                                  "(stop after hold changes nothing for it: 7 or 8)");
                    // The card: no orders for a Digger alone, the build cards with nothing selected.
                    var pc = Object.FindAnyObjectByType<PlayerController>();
                    if (pc != null)
                    {
                        var cards = new List<CardAction>();
                        string Line() { var s = new StringBuilder(); foreach (var c in cards) s.Append($" [{c.hotkey}]{c.title}"); return s.ToString(); }
                        pc.SelectOnly(dig);
                        pc.BuildCard(cards);
                        sb.AppendLine($"card, a Digger:{Line()}");
                        pc.Selection.Clear();
                        yield return null;
                        pc.BuildCard(cards);
                        sb.AppendLine($"card, nothing selected:{Line()}");
                    }
                    Remove(rifle);
                    yield return Wait(1f);
                }

                // 2. A Bunkhouse pegged near home: claimed, raised, finished; a Trooper walks through the peg meanwhile.
                {
                    Vector2 spot = SpotNear(home.pos, UnitType.Bunkhouse, 16f, 32f, rng);
                    if (float.IsNaN(spot.x)) sb.AppendLine("bunkhouse: no spot found");
                    else
                    {
                        int ore0 = world.factions[0].ore;
                        bool ok = world.CmdBuild(0, UnitType.Bunkhouse, spot);
                        var plan = world.PlanAt(0, spot);
                        if (plan != null) pegged.Add(plan);
                        int paid = ore0 - world.factions[0].ore;
                        float r = Defs.Get(UnitType.Bunkhouse).radius;
                        Vector2 across = (spot - home.pos).normalized;
                        Vector2 side = new Vector2(-across.y, across.x);
                        var walker = Put(UnitType.Trooper, 0, world.NearestWalkable(spot - side * (r + 9f), 6f));
                        float t0 = world.time, claimedAt = -1f, raisedAt = -1f, doneAt = -1f, closest = float.MaxValue;
                        bool sent = false;
                        Unit site = null;
                        while (world.time - t0 < 150f && plan != null)
                        {
                            // Sent to the peg's middle: a plan carves nothing, so it gets there; its Digger then asks it off.
                            if (!sent && world.time - t0 > 0.3f) { world.CmdMove(new List<Unit> { walker }, spot, false, true); sent = true; }
                            if (Unit.Live(walker)) closest = Mathf.Min(closest, (walker.pos - spot).magnitude);
                            if (claimedAt < 0f && plan.claimers.Count > 0) claimedAt = world.time - t0;
                            if (raisedAt < 0f && !world.Plans.Contains(plan))
                            {
                                raisedAt = world.time - t0;
                                site = SiteAt(UnitType.Bunkhouse, spot);
                                if (site != null) raised.Add(site);
                            }
                            if (site != null && site.Complete) { doneAt = world.time - t0; break; }
                            if (raisedAt >= 0f && site == null) break;
                            yield return null;
                        }
                        sb.AppendLine($"bunkhouse peg: pegged {ok}, {paid} ore paid at the peg; claimed after {Secs(claimedAt)} (target under 1 s), " +
                                      $"raised after {Secs(raisedAt)}, finished after {Secs(doneAt)}; a Trooper hurried across came within " +
                                      $"{closest:0.0} m of its middle (radius {r:0.0}: on the peg if under {r * 0.5f:0.0}), now {(Unit.Live(walker) ? (walker.pos - spot).magnitude : -1f):0.0} m from it " +
                                      $"(off the footprint once raised: over {r:0.0})");
                        Remove(walker);
                    }
                }

                // 3. A peg struck: every ore back, its Digger back to work.
                {
                    Vector2 spot = SpotNear(home.pos, UnitType.Garrison, 18f, 36f, rng);
                    if (float.IsNaN(spot.x)) sb.AppendLine("strike: no spot found");
                    else
                    {
                        world.CmdBuild(0, UnitType.Garrison, spot);
                        var plan = world.PlanAt(0, spot);
                        // Struck the frame it is claimed (a Digger standing near raised it within a second).
                        float t0 = world.time;
                        while (plan != null && world.Plans.Contains(plan) && plan.claimers.Count == 0 && world.time - t0 < 5f) yield return null;
                        Unit claimer = plan != null && plan.claimers.Count > 0 ? plan.claimers[0] : null;
                        int ore0 = world.factions[0].ore, paid = plan != null ? plan.paid : -1;
                        bool struck = world.CmdCancelPlan(plan);
                        int back = world.factions[0].ore - ore0;   // same frame: no delivery between
                        yield return Wait(4f);
                        sb.AppendLine($"strike: struck {struck}, {back} ore back of {paid} paid (target all); its Digger " +
                                      $"{(claimer == null ? "none claimed" : $"now {claimer.order}, plan {(claimer.plan == null ? "none" : "kept")}")} (target Harvest or Return, none)");
                    }
                }

                // 3b. A peg right over a Digger: it claims from inside the footprint, steps to its edge and raises it (on the
                //     footprint it blocked its own site until the give-up: the 2026-12-03 review).
                {
                    Vector2 spot = SpotNear(home.pos, UnitType.Bunkhouse, 14f, 30f, rng);
                    if (float.IsNaN(spot.x)) sb.AppendLine("peg over a Digger: no spot found");
                    else
                    {
                        var on = Put(UnitType.Worker, 0, spot);
                        yield return null;
                        int gave0 = world.GuildGaveUp;
                        world.CmdBuild(0, UnitType.Bunkhouse, on.pos);
                        var plan = world.PlanAt(0, on.pos);
                        Vector2 at = plan != null ? plan.pos : spot;
                        if (plan != null) pegged.Add(plan);
                        float t0 = world.time, raisedAt = -1f, fromMiddle = -1f;
                        bool byIt = false;
                        Unit site = null;
                        while (world.time - t0 < 40f && plan != null)
                        {
                            if (plan.claimers.Contains(on)) byIt = true;
                            if (!world.Plans.Contains(plan))
                            {
                                raisedAt = world.time - t0;
                                fromMiddle = Unit.Live(on) ? (on.pos - at).magnitude : -1f;
                                site = SiteAt(UnitType.Bunkhouse, at);
                                if (site != null) raised.Add(site);
                                break;
                            }
                            yield return null;
                        }
                        sb.AppendLine($"peg over a Digger: claimed by the Digger on it {byIt}, raised after {Secs(raisedAt)} (target a few s), " +
                                      $"it {fromMiddle:0.0} m from the middle then (radius {Defs.Get(UnitType.Bunkhouse).radius:0.0}), given up {world.GuildGaveUp - gave0} (target 0), site {(site != null ? "up" : "none")}");
                        if (site != null) { Remove(site); raised.Remove(site); }
                        Remove(on);
                    }
                }

                // 3c. A half-built site by home under a Sentinel of theirs it has seen, no Digger on it: tended all the same
                //     (under a tower by its base the site may be all there is; the static guns stopped the tending before).
                {
                    Vector2 spot = SpotNear(home.pos, UnitType.Bunkhouse, 14f, 26f, rng);
                    if (float.IsNaN(spot.x)) sb.AppendLine("site under a tower: no spot found");
                    else
                    {
                        var site = Put(UnitType.Bunkhouse, 0, spot, false);
                        raised.Add(site);
                        var gun = Put(UnitType.Sentinel, 1, world.NearestWalkable(spot + (spot - home.pos).normalized * 14f, 4f));
                        // A Trooper of ours beside it, so it is seen (a half-built site sees little) and its spot is looked at once gone.
                        var look = Put(UnitType.Trooper, 0, world.NearestWalkable(gun.pos + (home.pos - gun.pos).normalized * 6f, 4f));
                        float t0 = world.time, tendedAt = -1f;
                        bool seen = false;
                        while (world.time - t0 < 20f && Unit.Live(site))
                        {
                            if (Unit.Live(gun)) { gun.cooldown = 99f; gun.hp = gun.MaxHp; seen |= world.Sees(0, gun); }
                            bool tended = false;
                            foreach (var u in world.units)
                                if (Unit.Live(u) && u.team == 0 && u.Type == UnitType.Worker && u.order == Order.Build && u.buildTarget == site) { tended = true; break; }
                            if (tended && tendedAt < 0f && seen) { tendedAt = world.time - t0; break; }
                            yield return null;
                        }
                        Vector2 gunAt = gun.pos;
                        sb.AppendLine($"site under a tower: Sentinel {(gunAt - site.pos).magnitude:0} m off, seen {seen}, " +
                                      $"in its reach {world.GuildDanger(0, site.pos)}; a Digger took the site after {Secs(tendedAt)} (target within a few s)");
                        // With the main Foundry under it, a plan beyond its reach on the far side: a Digger from home takes it.
                        Vector2 away = (home.pos - gunAt).normalized, far = new Vector2(float.NaN, float.NaN);
                        for (float k = 10f; k <= 40f && float.IsNaN(far.x); k += 6f)
                        {
                            var p = SpotNear(home.pos + away * k, UnitType.Bunkhouse, 0f, 6f, rng);
                            if (!float.IsNaN(p.x) && !world.GuildDanger(0, p, GameWorld.PlanDangerMargin)) far = p;
                        }
                        if (float.IsNaN(far.x)) sb.AppendLine($"  plan beyond its reach: no spot (home under it {world.GuildDanger(0, home.pos)})");
                        else
                        {
                            world.CmdBuild(0, UnitType.Bunkhouse, far);
                            var plan = world.PlanAt(0, far);
                            if (plan != null) pegged.Add(plan);
                            float c0 = world.time, claimedAt = -1f;
                            Unit by = null;
                            while (plan != null && world.Plans.Contains(plan) && world.time - c0 < 8f)
                            {
                                if (Unit.Live(gun)) { gun.cooldown = 99f; gun.hp = gun.MaxHp; }
                                if (plan.claimers.Count > 0) { claimedAt = world.time - c0; by = plan.claimers[0]; break; }
                                yield return null;
                            }
                            sb.AppendLine($"  plan beyond its reach ({(far - gunAt).magnitude:0} m from it), home under it {world.GuildDanger(0, home.pos)}: " +
                                          $"claimed after {Secs(claimedAt)} by a Digger {(by != null ? (by.pos - home.pos).magnitude : -1f):0} m from home (target a few s)");
                            if (plan != null && world.Plans.Contains(plan)) world.CmdCancelPlan(plan);
                        }
                        Remove(gun);
                        Remove(site);
                        raised.Remove(site);
                        // Believed there until its spot is seen empty: the Trooper looks, or the rest of the trial runs under it.
                        t0 = world.time;
                        while (world.GuildDanger(0, home.pos) && world.time - t0 < 5f) yield return null;
                        sb.AppendLine($"  its spot looked at: home still under it {world.GuildDanger(0, home.pos)} (target False)");
                        Remove(look);
                        yield return Wait(1f);
                    }
                }

                // 3d. A peg packed against the Foundry with a Digger in the gap: straight out from the peg is the Foundry, so its
                //     walk-out goes round; raised within a few seconds (it stood inside until the claim timed out).
                {
                    float rb = Defs.Get(UnitType.Bunkhouse).radius, rf = home.def.radius;
                    Vector2 spot = new Vector2(float.NaN, float.NaN);
                    for (int k = 0; k < 24 && float.IsNaN(spot.x); k++)
                    {
                        float a = k * Mathf.PI * 2f / 24f;
                        var p = home.pos + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * (rf + rb + 1.0f);
                        if (world.CanPlace(UnitType.Bunkhouse, p, 0, true) && world.Walkable(p, 1f)) spot = p;
                    }
                    if (float.IsNaN(spot.x)) sb.AppendLine("peg against the Foundry: no spot 1 m off it");
                    else
                    {
                        Vector2 dir = (spot - home.pos).normalized;
                        var gap = Put(UnitType.Worker, 0, world.NearestWalkable(home.pos + dir * (rf + 0.9f), 2f));
                        yield return null;
                        int gave0 = world.GuildGaveUp;
                        world.CmdBuild(0, UnitType.Bunkhouse, spot);
                        var plan = world.PlanAt(0, spot);
                        if (plan != null) pegged.Add(plan);
                        float t0 = world.time, raisedAt = -1f;
                        bool byIt = false;
                        while (world.time - t0 < 30f && plan != null)
                        {
                            if (plan.claimers.Contains(gap)) byIt = true;
                            if (!world.Plans.Contains(plan))
                            {
                                raisedAt = world.time - t0;
                                var site = SiteAt(UnitType.Bunkhouse, spot);
                                if (site != null) { Remove(site); }
                                break;
                            }
                            yield return null;
                        }
                        sb.AppendLine($"peg against the Foundry ({(spot - home.pos).magnitude - rf - rb:0.0} m gap): the Digger in the gap {(gap.pos - home.pos).magnitude - rf:0.0} m off the Foundry, " +
                                      $"claimed by it {byIt}, raised after {Secs(raisedAt)} (target a few s), given up {world.GuildGaveUp - gave0} (target 0)");
                        Remove(gap);
                    }
                }

                // 3e. An idle Hauler on a footprint: its Digger's call moves it off (guild workers take no orders, so the
                //     nudge goes by the world's own move; through a plain order it stood there for good with no ore to go to).
                {
                    Vector2 spot = SpotNear(home.pos, UnitType.Bunkhouse, 16f, 32f, rng);
                    BuildPlan plan = null;
                    if (!float.IsNaN(spot.x)) { world.CmdBuild(0, UnitType.Bunkhouse, spot); plan = world.PlanAt(0, spot); }
                    if (float.IsNaN(spot.x)) sb.AppendLine("nudge a Hauler: no spot found");
                    else if (plan == null) sb.AppendLine("nudge a Hauler: the peg was refused");
                    else
                    {
                        pegged.Add(plan);
                        var hauler = Put(UnitType.Hauler, 0, spot);
                        yield return null;
                        hauler.order = Order.Idle;
                        hauler.harvestNode = null;
                        typeof(GameWorld).GetMethod("NudgeOff", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)
                            .Invoke(world, new object[] { plan });
                        float r = Defs.Get(UnitType.Bunkhouse).radius + hauler.def.radius;
                        sb.AppendLine($"nudge a Hauler: after the call {hauler.order}, to {(hauler.orderPos - spot).magnitude:0.0} m from the middle " +
                                      $"(target Move, over {r - 0.35f:0.0})");
                        if (plan != null && world.Plans.Contains(plan)) world.CmdCancelPlan(plan);
                        Remove(hauler);
                    }
                }

                // 4. Two hands on a Foundry peg (hands spare: two idle Diggers set down), pegged by an outer seam so that
                //    its builders take up that line, which the seen gun of part 5 covers without covering the main Foundry.
                Unit outer = null, outlying = null;
                {
                    // Hands spare by the rule's own test (six free; idle ones go to ore within a look): Diggers set down to make it.
                    int have = 0;
                    foreach (var u in world.units) if (Unit.Live(u) && u.team == 0 && u.Type == UnitType.Worker && u.Complete && u.plan == null && u.order != Order.Build) have++;
                    for (int k = have; k < 7; k++)
                        Put(UnitType.Worker, 0, world.NearestWalkable(home.pos + new Vector2(-9f + 3f * (k % 7), -8f), 6f));
                    foreach (var n in world.units)
                    {
                        if (!Unit.Live(n) || n.Type != UnitType.Ore || n.oreLeft <= 0) continue;
                        float dh = n.Dist(home), dt = (n.pos - map.StartPos(1)).magnitude;
                        if (dh < 50f || dh > 95f || dt < dh || !world.Reaches(home.pos, n.pos)) continue;
                        if (outer == null || dh < outer.Dist(home)) outer = n;
                    }
                    Vector2 spot = outer != null ? SpotNear(outer.pos, UnitType.Foundry, 11f, 20f, rng) : SpotNear(home.pos, UnitType.Foundry, 34f, 55f, rng);
                    if (float.IsNaN(spot.x)) sb.AppendLine("two hands: no spot found");
                    else
                    {
                        world.CmdBuild(0, UnitType.Foundry, spot);
                        var plan = world.PlanAt(0, spot);
                        if (plan != null) pegged.Add(plan);
                        float t0 = world.time, raisedAt = -1f, doneAt = -1f;
                        int mostClaimers = 0, mostBuilders = 0;
                        Unit site = null;
                        while (world.time - t0 < 200f && plan != null)
                        {
                            if (world.Plans.Contains(plan)) mostClaimers = Mathf.Max(mostClaimers, plan.claimers.Count);
                            else if (raisedAt < 0f) { raisedAt = world.time - t0; site = SiteAt(UnitType.Foundry, spot); if (site != null) raised.Add(site); }
                            if (site != null)
                            {
                                int n = 0;
                                foreach (var u in world.units) if (Unit.Live(u) && u.team == 0 && u.order == Order.Build && u.buildTarget == site) n++;
                                mostBuilders = Mathf.Max(mostBuilders, n);
                                if (site.Complete) { doneAt = world.time - t0; break; }
                            }
                            if (raisedAt >= 0f && site == null) break;
                            yield return null;
                        }
                        outlying = site;
                        sb.AppendLine($"foundry peg ({(outer != null ? $"by a seam {outer.Dist(home):0} m out" : "no outer seam")}): {mostClaimers} Diggers claimed it, " +
                                      $"{mostBuilders} built it (target 2 and 2), raised after {Secs(raisedAt)}, finished after {Secs(doneAt)}");
                    }
                }

                // 5. A Sentinel of theirs seen by a seam on the outlying line: its ore left.  6. A peg in its reach waited out.
                //    (A gun over the main Foundry's lines is worked under at a loss by design, so the outlying line is the test.)
                {
                    float reach = Defs.Get(UnitType.Sentinel).range + 5f;
                    Unit seam = null;
                    Vector2 gunAt = default;
                    if (Unit.Live(outlying) && outlying.Complete)
                    {
                        // Let its builders take up its line first.
                        yield return Wait(6f);
                        foreach (var n in world.units)
                        {
                            if (!Unit.Live(n) || n.Type != UnitType.Ore || n.oreLeft <= 0 || n.Dist(outlying) > GameWorld.GuildLineReach) continue;
                            Vector2 out1 = (n.pos - outlying.pos).normalized;
                            Vector2 at = world.NearestWalkable(n.pos + out1 * 6f, 3f);
                            if ((at - home.pos).magnitude < reach + 4f) continue;
                            if (seam == null || n.Dist(outlying) < seam.Dist(outlying)) { seam = n; gunAt = at; }
                        }
                    }
                    if (seam == null) sb.AppendLine($"seen gun: no seam on the outlying line (Foundry {(Unit.Live(outlying) ? (outlying.Complete ? "finished" : "unfinished") : "none")})");
                    else
                    {
                        int OnCovered()
                        {
                            int k = 0;
                            foreach (var u in world.units)
                                if (Unit.Live(u) && u.team == 0 && u.Guild && Unit.Live(u.harvestNode) && (u.harvestNode.pos - gunAt).magnitude < reach + 2f
                                    && (u.order == Order.Harvest || u.order == Order.Return)) k++;
                            return k;
                        }
                        int before = OnCovered(), moved0 = world.GuildMoved, cleared0 = world.GuildCleared;
                        var gun = Put(UnitType.Sentinel, 1, gunAt);
                        float t0 = world.time, emptyAt = -1f;
                        while (world.time - t0 < 10f)
                        {
                            if (Unit.Live(gun)) { gun.cooldown = 99f; gun.hp = gun.MaxHp; }
                            if (emptyAt < 0f && OnCovered() == 0) emptyAt = world.time - t0;
                            yield return null;
                        }
                        sb.AppendLine($"seen gun: Sentinel {(gunAt - seam.pos).magnitude:0} m past a seam {seam.Dist(outlying):0} m from the outlying Foundry ({(gunAt - home.pos).magnitude:0} m from the main one), seen {world.Sees(0, gun)}; " +
                                      $"workers on the ore it covers {before} before, {OnCovered()} after 10 s, none from {Secs(emptyAt)} (target 0 within 6 s); " +
                                      $"seams changed {world.GuildMoved - moved0}, cleared {world.GuildCleared - cleared0}");

                        Vector2 spot = SpotNear(gunAt, UnitType.Bunkhouse, 9f, reach - 4f, rng);
                        if (float.IsNaN(spot.x)) sb.AppendLine("peg in reach: no spot found");
                        else
                        {
                            world.CmdBuild(0, UnitType.Bunkhouse, spot);
                            var plan = world.PlanAt(0, spot);
                            if (plan != null) pegged.Add(plan);
                            int most = 0;
                            t0 = world.time;
                            while (world.time - t0 < 8f && plan != null)
                            {
                                if (Unit.Live(gun)) { gun.cooldown = 99f; gun.hp = gun.MaxHp; }
                                most = Mathf.Max(most, plan.claimers.Count);
                                yield return null;
                            }
                            Remove(gun);
                            // A gun is believed there until its side sees the spot empty: a Trooper set down to look (the
                            // workers it cleared left no eyes there).
                            bool seenEmptyBefore = world.Visible(0, gunAt);
                            var look = Put(UnitType.Trooper, 0, world.NearestWalkable(gunAt, 4f));
                            t0 = world.time;
                            float claimedAt = -1f;
                            while (world.time - t0 < 20f && plan != null && world.Plans.Contains(plan))
                            {
                                if (plan.claimers.Count > 0) { claimedAt = world.time - t0; break; }
                                yield return null;
                            }
                            sb.AppendLine($"peg in reach: {most} claimed it in 8 s with the gun there (target 0); with the gun gone and its spot " +
                                          $"{(seenEmptyBefore ? "in sight" : "looked at by a Trooper set down")}, claimed after {Secs(claimedAt)} (target a few s)");
                            Remove(look);
                        }
                    }
                }

                // 7. The Prospector's gun while the guild has it mining.
                {
                    Unit ore = null;
                    foreach (var u in world.units)
                        if (Unit.Live(u) && u.Type == UnitType.Ore && u.oreLeft > 0 && (ore == null || u.Dist(home) < ore.Dist(home))) ore = u;
                    if (ore == null) sb.AppendLine("prospector: no ore");
                    else
                    {
                        var truck = Put(UnitType.Prospector, 0, world.NearestReachable(home.pos, ore.pos + (home.pos - ore.pos).normalized * 4f));
                        yield return Wait(5f);
                        var working = truck.order;
                        Vector2 back = -new Vector2(Mathf.Sin(truck.yaw), Mathf.Cos(truck.yaw));
                        var foe = Put(UnitType.Trooper, 1, world.NearestReachable(truck.pos, truck.pos + back * 10f));
                        world.CmdHold(new List<Unit> { foe });
                        int shots = 0;
                        float foeHp = foe.hp;
                        ListenWhileHeld(e => { if (e.kind == GameEventKind.Fire && e.unit == truck) shots++; });
                        float t0 = world.time;
                        while (world.time - t0 < 20f && Unit.Live(foe) && Unit.Live(truck)) { truck.hp = truck.MaxHp; yield return null; }
                        ListenWhileHeld(null);
                        sb.AppendLine($"prospector: {working} 5 s after it was set down (target Harvest or Return), {shots} shots at a Trooper " +
                                      $"behind it (target some), the Trooper {(Unit.Live(foe) ? $"standing, {100f * (1f - foe.hp / foeHp):0}% of its hull lost" : "down")}, the truck now {truck.order}");
                    }
                }
                sb.Append($"counters: claims {world.GuildClaims}, raised {world.GuildRaised}, struck for room {world.GuildStruck}, " +
                          $"given up {world.GuildGaveUp}, cleared {world.GuildCleared}, seams changed {world.GuildMoved}; errors {errors.count}" +
                          (errors.first != null ? " first: " + errors.first.Split('\n')[0] : ""));
            }
            Tidy();
            ReleaseStatics();
            report = "GuildTrials.Run\n" + sb;
        }

        protected override void OnDestroy()
        {
            base.OnDestroy();
            Tidy();
        }

        void Tidy()
        {
            if (world == null) return;
            foreach (var p in pegged) if (world.Plans.Contains(p)) world.CmdCancelPlan(p);
            pegged.Clear();
            foreach (var s in raised) Remove(s);
            raised.Clear();
            ClearSpawned();
        }

        Vector2 SpotNear(Vector2 c, UnitType t, float from, float to, System.Random rng)
        {
            for (int i = 0; i < 400; i++)
            {
                float a = (float)rng.NextDouble() * Mathf.PI * 2f, r = from + (float)rng.NextDouble() * (to - from);
                var p = c + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * r;
                if (!map.InBounds(p, 20f) || map.WaterDepth(p) > -0.3f || !world.Walkable(p, 1f)) continue;
                if (!world.CanPlace(t, p, 0, true) || !world.Reaches(c, p)) continue;
                return p;
            }
            return new Vector2(float.NaN, float.NaN);
        }

        Unit SiteAt(UnitType t, Vector2 p)
        {
            foreach (var u in world.units)
                if (Unit.Live(u) && u.team == 0 && u.Type == t && (u.pos - p).sqrMagnitude < 1f) return u;
            return null;
        }

        static string Secs(float s) => s < 0f ? "never" : $"{s:0.0} s";
    }
}
