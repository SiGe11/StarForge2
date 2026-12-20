// PetitionTrials.cs -- petition the knight (MechBrain.Petition), staged in play:
//   Run (play): for four orders x three tempers, each side's Mech is set down near its home and petitioned: team 0's through the
//   public GameWorld.CmdMechPetition as the player's right-click asks; team 1's by its Commander (backlog 52: Commander.Petition's
//   own ask, paid from its budget, through the same call): sensible (strike a lone Trooper, hold empty ground), reckless (strike
//   into twelve Maulers), hurt (strike; come home), the base attacked (hold far off), repeated (asks with the rest off until his
//   ears close). Prints grant rates and the reasons given, per side. Targets, each side: sensible granted >= 75%, reckless <= 10%,
//   hurt strike refused and hurt home granted with no goal kept, base refused, ears closed after a few asks; team 1: what its
//   Commander heard is the knight's own answer every time (0 mismatches, 0 asks it could not make).
//   Then the Commander's own moments, live (not suspended; its budget topped up, so they test the decisions, not the APM): Home
//   (a raid behind its base, its Mech 60+ m off: one ask, after its reaction time; none more in the raid held 25 s, nor a Hold by an
//   outlying line raided meanwhile; a new raid after 16 s quiet asked afresh), closed ears heard (no ask), the
//   A/B LegacyPetition (no ask), its own structures struck (a site: no ask; one strike: none; fire kept up with its Mech at
//   home: none; away: Home), Hold (a raid by an outlying Foundry of its own: a hold asked, not Home), Strike (a wave out at a
//   mark it does not see: no ask; seen: one at it).
//   Then: wait StarForge.EditorTools.PetitionTrials.Report "done|failed".
//   EvalOld (not in play): a Quick with the staff never petitioning (AIEvalRunner.HoldPetitionLegacy), the A/B against a plain one.
using System.Collections;
using System.Collections.Generic;
using System.Text;
using UnityEngine;
using StarForge.AI;
using StarForge.Game;
using StarForge.Sim;
using StarForge.World;
using Unity.Scripting.LifecycleManagement;

namespace StarForge.EditorTools
{
    public static class PetitionTrials
    {
        public static string Run()
        {
            if (!UnityEditor.EditorApplication.isPlaying) return "not playing";
            foreach (var old in Object.FindObjectsByType<PetitionStage>()) Object.Destroy(old.gameObject);
            new GameObject("PetitionStage").AddComponent<PetitionStage>();
            return "staging; wait StarForge.EditorTools.PetitionTrials.Report \"done|failed\"";
        }

        public static string Report()
        {
            var s = Object.FindAnyObjectByType<PetitionStage>();
            return s == null ? "no trial running" : s.report;
        }

        /// <summary>Backlog 52's A/B: a Quick with every game's staff never petitioning its knight (Commander.LegacyPetition, held
        /// by AIEvalRunner.HoldPetitionLegacy, cleared when the run reports). Not in play mode. Its report:
        /// GuildTrials.EvalReport.</summary>
        public static string EvalOld()
        {
            AIEvalRunner.HoldPetitionLegacy = true;
            string refused = AIEvalMenu.Run(AIEvalRunner.QuickGames, AIEvalRunner.QuickCap);
            if (refused != null) AIEvalRunner.HoldPetitionLegacy = false;
            return refused ?? "started: Quick with the staff never petitioning its knight (LegacyPetition)";
        }
    }

    [NoAutoStaticsCleanup]
    public sealed class PetitionStage : MonoBehaviour
    {
        public string report = "staging";
        bool suspendedWas, memoryWas, saved;
        float scaleWas = 1f;
        readonly List<Unit> spawned = new List<Unit>();

        void OnDestroy()
        {
            MechBrain.ForcePetitionOrder = null;
            MechBrain.ForcePetitionTemper = MechBrain.ForcePetitionPride = float.NaN;
            MechBrain.PetitionNoRest = MechBrain.ForcePetitionDuel = false;
            Commander.LegacyPetition = false;
            if (!saved) return;
            Commander.Suspended = suspendedWas;
            MatchSettings.aiMemory = memoryWas;
            Time.timeScale = scaleWas;
        }

        static readonly string[] Orders = { "the Order of the Iron Lantern", "the Emberguard", "the Ninth Vigil", "the Sable Oath" };
        static readonly (string name, float temper, float pride)[] Tempers = { ("warm-humble", 0.8f, 0.1f), ("plain", 0f, 0.5f), ("cold-proud", -0.8f, 0.9f) };

        /// <summary>One side's petitions: who asks (null Commander: the player's call), the tally.</summary>
        sealed class Side
        {
            public int team;
            public MechBrain brain;
            public Commander ai;
            public Unit m;
            public Vector2 home, dir, post;
            public int sensN, sensY, reckN, reckY, failed, partial, mismatch, unasked;
            public readonly Dictionary<string, int> reasons = new Dictionary<string, int>();
            public readonly StringBuilder sb = new StringBuilder(), border = new StringBuilder();
        }

        IEnumerator Start()
        {
            var boot = GameBootstrap.Instance;
            if (boot == null) { report = "failed: no GameBootstrap"; yield break; }
            suspendedWas = Commander.Suspended; memoryWas = MatchSettings.aiMemory; scaleWas = Time.timeScale; saved = true;
            if (GameWorld.Instance == null || !GameWorld.Instance.running)
            {
                MatchSettings.aiMemory = false;
                boot.StartMatch();
                yield return new WaitForSecondsRealtime(1.5f);
            }
            var w = GameWorld.Instance;
            if (w == null || !w.running) { report = "failed: no match running"; yield break; }
            Commander.Suspended = true;
            Commander.LegacyPetition = false;
            Time.timeScale = 0.2f;
            if (boot.MechBrains[0] == null || boot.MechBrains[1] == null || boot.AI == null) { report = "failed: no brain or Commander"; yield break; }
            Vector2 home0 = w.Map.StartPos(0), home1 = w.Map.StartPos(1);
            Vector2 dir0 = (home1 - home0).normalized;
            var sides = new[]
            {
                new Side { team = 0, brain = boot.MechBrains[0], ai = null, home = home0, dir = dir0, post = w.NearestWalkable(home0 + dir0 * 45f) },
                new Side { team = 1, brain = boot.MechBrains[1], ai = boot.AI, home = home1, dir = -dir0, post = w.NearestWalkable(home1 - dir0 * 45f) },
            };
            foreach (var sd in sides)
            {
                var d = new MechDesign { locomotion = MechLocomotion.Biped, frame = MechFrame.Medium, utility = MechUtility.Shield,
                                         className = "Medium-Biped", pilot = "Marshal Anselm Wrenstar", callsign = "ANVIL", order = Orders[0] };
                d.weapons.Add(MechWeapon.Autocannon);
                sd.m = w.TrialMech(sd.team, d, sd.post, sd.team == 0 ? 0f : Mathf.PI, false, true);
            }
            yield return Frames(3);
            foreach (var sd in sides)
                if (w.MechOf(sd.team) != sd.m || !sd.m.mech.Landed) { report = $"failed: the trial Mech is not team {sd.team}'s landed Mech"; yield break; }

            foreach (var order in Orders)
                foreach (var t in Tempers)
                    foreach (var sd in sides)
                    {
                        MechBrain.ForcePetitionOrder = order;
                        MechBrain.ForcePetitionTemper = t.temper;
                        MechBrain.ForcePetitionPride = t.pride;
                        MechBrain.PetitionNoRest = true;
                        yield return Combo(w, sd, order, t.name);
                    }

            var head = new StringBuilder();
            int failed = 0;
            foreach (var sd in sides)
            {
                Fresh(w, sd);
                float sens = sd.sensY / (float)Mathf.Max(1, sd.sensN), reck = sd.reckY / (float)Mathf.Max(1, sd.reckN);
                if (sens < 0.75f) sd.failed++;
                if (reck > 0.1f) sd.failed++;
                if (sd.mismatch > 0 || sd.unasked > 0) sd.failed++;
                failed += sd.failed;
                var rs = new StringBuilder();
                foreach (var kv in sd.reasons) rs.Append($"{kv.Key} {kv.Value}, ");
                head.Append($"team {sd.team} ({(sd.ai == null ? "the player's call" : "its Commander asks")}): {sd.failed} failed; sensible granted {sd.sensY}/{sd.sensN} ({sens:P0}, target >= 75%), " +
                            $"reckless granted {sd.reckY}/{sd.reckN} ({reck:P0}, target <= 10%), done his own way {sd.partial}, closings {sd.brain.PetitionsClosed}, relentings {sd.brain.PetitionsRelented}" +
                            (sd.ai != null ? $", heard as answered: {sd.mismatch} mismatches, {sd.unasked} not asked (target 0, 0)" : "") +
                            $"\n  reasons: {rs}\n");
            }

            // ---- The Commander's own moments, live: its knight's own temper and order, real rests.
            MechBrain.ForcePetitionOrder = null;
            MechBrain.ForcePetitionTemper = MechBrain.ForcePetitionPride = float.NaN;
            MechBrain.PetitionNoRest = false;
            var s1 = sides[1];
            var ai = s1.ai;
            var ms = new StringBuilder();
            int mFailed = 0;
            void Check(bool ok, string what) { ms.Append($" {(ok ? "ok" : "FAIL")} {what};"); if (!ok) mFailed++; }
            int Asks() => ai.KnightAsks[0] + ai.KnightAsks[1] + ai.KnightAsks[2];
            Vector2 perp1 = new Vector2(s1.dir.y, -s1.dir.x);
            Fresh(w, sides[0]);
            park = sides[0];
            Commander.Suspended = false;
            Time.timeScale = 1f;
            Vector2 away = w.NearestWalkable(s1.home + s1.dir * 65f);

            // Home: a raid 24 m behind its base, its Mech 65 m out in front.
            yield return Settle(w, s1, away);
            int before = ai.KnightAsks[(int)MechPetition.Home];
            int heardBefore = ai.KnightHeard;
            float spawnT = w.time, askedAt = -1f;
            for (int i = 0; i < 4; i++) Spawn(w, UnitType.Mauler, 0, s1.home - s1.dir * 24f + perp1 * (i * 3f - 4.5f));
            while (w.time - spawnT < 6f)
            {
                ai.Budget.tokens = ai.Budget.cap;
                if (ai.KnightAsks[(int)MechPetition.Home] > before) { askedAt = w.time; break; }
                yield return null;
            }
            Check(askedAt >= 0f, askedAt >= 0f ? $"home asked {askedAt - spawnT:0.00} s after the raid appeared (by {ai.TrialHomeBy}: its reaction time, then a tactics pass)" : $"home never asked in 6 s ({ai.TrialPetitionState()})");
            if (askedAt >= 0f)
            {
                Check(ai.KnightHeard > heardBefore && ai.LastHeardKind == MechPetition.Home, $"heard a Home answer ({ai.LastHeardKind} {ai.LastHeard}; the knight: {s1.brain.LastPetition})");
                Check(Cls(s1.brain.LastPetition) == ai.LastHeard, "heard = the knight's own answer");
            }
            // The same raid held 25 s (raiders topped up, its Mech kept away: past the 10 s rest, inside the episode), and an outlying
            // line of its own raided meanwhile: no second Home, and no Hold while its base is attacked.
            float waitT = w.time;
            Unit hl = null;
            int holdB = ai.KnightAsks[(int)MechPetition.Hold];
            while (w.time - waitT < 25f)
            {
                ai.Budget.tokens = ai.Budget.cap;
                int live = 0;
                foreach (var u in spawned) if (Unit.Live(u) && u.team == 0 && u.Type == UnitType.Mauler) live++;
                for (int i = live; i < 4; i++) Spawn(w, UnitType.Mauler, 0, s1.home - s1.dir * 24f + perp1 * (i * 3f - 4.5f));
                if ((s1.m.pos - away).magnitude > 6f) Warp(s1.m, away);
                KeepBase(w, s1);   // its base kept whole: razed, nothing of its own would see or draw the next raid
                if (hl == null && w.time - waitT > 8f)
                {
                    hl = Spawn(w, UnitType.Foundry, 1, s1.home + perp1 * 62f);
                    w.CompleteConstruction(hl);
                    Vector2 o = (hl.pos - s1.home).normalized;
                    for (int i = 0; i < 3; i++) Spawn(w, UnitType.Trooper, 0, hl.pos + o * 16f + new Vector2(o.y, -o.x) * (i * 2f - 2f));
                }
                yield return null;
            }
            Check(ai.KnightAsks[(int)MechPetition.Home] == before + 1, $"one Home in a raid held 25 s ({ai.KnightAsks[(int)MechPetition.Home] - before} asked; target 1)");
            Check(ai.KnightAsks[(int)MechPetition.Hold] == holdB, $"no Hold by a raided outlying line while its base is attacked ({ai.KnightAsks[(int)MechPetition.Hold] - holdB} asked)");
            // The raid gone, 16 s quiet (the episode over), its Mech away again, a new raid: asked afresh.
            Fresh(w, s1);
            waitT = w.time;
            while (w.time - waitT < 12f && ai.TrialHomeThreat > 1f) yield return null;
            waitT = w.time;   // its structures struck keep the episode 6 s past the last hit: wait for its end, not a clock
            while (w.time - waitT < 40f && ai.TrialHomeSeenAgo <= 16f) yield return null;
            Warp(s1.m, away);
            yield return Frames(2);
            before = ai.KnightAsks[(int)MechPetition.Home];
            spawnT = w.time; askedAt = -1f;
            for (int i = 0; i < 4; i++) Spawn(w, UnitType.Mauler, 0, s1.home - s1.dir * 24f + perp1 * (i * 3f - 4.5f));
            while (w.time - spawnT < 6f)
            {
                if ((s1.m.pos - away).magnitude > 2f) Warp(s1.m, away);   // he walks home to a raid himself: under 60 m in a second, no longer away
                ai.Budget.tokens = ai.Budget.cap;
                if (ai.KnightAsks[(int)MechPetition.Home] > before) { askedAt = w.time; break; }
                yield return null;
            }
            Check(askedAt >= 0f, askedAt >= 0f ? $"a new raid after the episode ended asked afresh {askedAt - spawnT:0.00} s after it appeared (by {ai.TrialHomeBy})" : $"no Home asked for a new raid after the episode ended ({ai.TrialPetitionState()})");

            // Closed ears heard: nothing asked for a while, the same raid staged afresh.
            yield return Settle(w, s1, away);
            ai.HearPetition(MechPetition.Home, PetitionHeard.Closed);
            int asks0 = Asks();
            for (int i = 0; i < 4; i++) Spawn(w, UnitType.Mauler, 0, s1.home - s1.dir * 24f + perp1 * (i * 3f - 4.5f));
            waitT = w.time;
            while (w.time - waitT < 4f) { ai.Budget.tokens = ai.Budget.cap; yield return null; }
            Check(Asks() == asks0, $"closed ears heard: {Asks() - asks0} asked in 4 s (target 0)");

            // The A/B: LegacyPetition, the same raid.
            yield return Settle(w, s1, away);
            Commander.LegacyPetition = true;
            asks0 = Asks();
            int brainHeard0 = s1.brain.PetitionsHeard;
            for (int i = 0; i < 4; i++) Spawn(w, UnitType.Mauler, 0, s1.home - s1.dir * 24f + perp1 * (i * 3f - 4.5f));
            waitT = w.time;
            while (w.time - waitT < 4f) { ai.Budget.tokens = ai.Budget.cap; yield return null; }
            Check(Asks() == asks0 && s1.brain.PetitionsHeard == brainHeard0, $"LegacyPetition: {Asks() - asks0} asked, {s1.brain.PetitionsHeard - brainHeard0} heard by the knight (target 0, 0)");
            Commander.LegacyPetition = false;

            // Its own structures struck at its base, no enemy man seen there: a site struck asks nothing (the author's card: men or
            // damage to its structures, not sites); a finished Bunkhouse under fire kept up asks Home, one strike does not, nor fire
            // with its Mech at home.
            yield return Settle(w, s1, away);
            // Over 30 m apart: the world's alert pings once per 30 m per 4 s, so a site's ping would hide the Bunkhouse's first strike.
            // The Bunkhouse behind its base, its Mech kept 65 m out in front: over 60 m from it.
            var site = w.Spawn(UnitType.Bunkhouse, 1, w.NearestWalkable(s1.home + perp1 * 25f), false);
            spawned.Add(site);
            var bunk = Spawn(w, UnitType.Bunkhouse, 1, s1.home - s1.dir * 24f);
            w.CompleteConstruction(bunk);
            yield return Frames(2);
            asks0 = Asks();
            waitT = w.time;
            while (w.time - waitT < 5f)
            {
                ai.Budget.tokens = ai.Budget.cap;
                if (Unit.Live(site) && Time.frameCount % 10 == 0) w.Damage(site, 1f, site.pos, null);
                if ((s1.m.pos - away).magnitude > 6f) Warp(s1.m, away);
                yield return null;
            }
            Check(Asks() == asks0 && !site.Complete, $"a site of its own struck: {Asks() - asks0} asked in 5 s (target 0; site complete {site.Complete})");
            // One strike on a finished Bunkhouse (a stray round): no attack, nothing asked in 8 s (the episode and the alert's 4 s over).
            asks0 = Asks();
            w.Damage(bunk, 4f, bunk.pos, null);
            waitT = w.time;
            while (w.time - waitT < 8f)
            {
                ai.Budget.tokens = ai.Budget.cap;
                if ((s1.m.pos - away).magnitude > 6f) Warp(s1.m, away);
                yield return null;
            }
            Check(Asks() == asks0, $"one strike on a finished structure: {Asks() - asks0} asked in 8 s (target 0)");
            // Fire kept up on it with its Mech at home (40 m out in front: 64 m from the Bunkhouse, 40 from its start): no Home in 10 s.
            Vector2 atHome = w.NearestWalkable(s1.home + s1.dir * 40f);
            Warp(s1.m, atHome);
            int homeB = ai.KnightAsks[(int)MechPetition.Home];
            waitT = w.time;
            while (w.time - waitT < 10f)
            {
                ai.Budget.tokens = ai.Budget.cap;
                if (Unit.Live(bunk) && Time.frameCount % 10 == 0) w.Damage(bunk, 4f, bunk.pos, null);
                KeepBase(w, s1);
                if ((s1.m.pos - atHome).magnitude > 6f) Warp(s1.m, atHome);
                yield return null;
            }
            Check(ai.KnightAsks[(int)MechPetition.Home] == homeB, $"fire kept up on it, its Mech at home: {ai.KnightAsks[(int)MechPetition.Home] - homeB} Home asked in 10 s (target 0)");
            // The same fire, its Mech away: Home.
            Warp(s1.m, away);
            before = ai.KnightAsks[(int)MechPetition.Home];
            spawnT = w.time; askedAt = -1f;
            while (w.time - spawnT < 6f)
            {
                ai.Budget.tokens = ai.Budget.cap;
                if (Unit.Live(bunk) && Time.frameCount % 10 == 0) w.Damage(bunk, 4f, bunk.pos, null);
                KeepBase(w, s1);
                if ((s1.m.pos - away).magnitude > 6f) Warp(s1.m, away);
                if (ai.KnightAsks[(int)MechPetition.Home] > before) { askedAt = w.time; break; }
                yield return null;
            }
            Check(askedAt >= 0f && ai.LastHeardKind == MechPetition.Home && ai.TrialHomeBy == "struck",
                  askedAt >= 0f ? $"fire kept up on it, its Mech away: Home {askedAt - spawnT:0.00} s after he left (by {ai.TrialHomeBy}; {ai.LastHeardKind} {ai.LastHeard}; the knight: {s1.brain.LastPetition})"
                                : $"no Home for its structure under fire, its Mech away, in 6 s ({ai.TrialPetitionState()})");

            // Hold: an outlying Foundry of its own 62 m out on a flank, three Troopers of theirs 16 m past it.
            yield return Settle(w, s1, s1.post);
            var line = Spawn(w, UnitType.Foundry, 1, s1.home + perp1 * 62f);
            w.CompleteConstruction(line);
            yield return Frames(2);
            int holdBefore = ai.KnightAsks[(int)MechPetition.Hold], homeBefore = ai.KnightAsks[(int)MechPetition.Home];
            Vector2 out1 = (line.pos - s1.home).normalized;
            for (int i = 0; i < 3; i++) Spawn(w, UnitType.Trooper, 0, line.pos + out1 * 16f + new Vector2(out1.y, -out1.x) * (i * 2f - 2f));
            waitT = w.time;
            float holdAt = -1f;
            while (w.time - waitT < 6f)
            {
                ai.Budget.tokens = ai.Budget.cap;
                if (ai.KnightAsks[(int)MechPetition.Hold] > holdBefore) { holdAt = w.time; break; }
                yield return null;
            }
            Check(holdAt >= 0f && ai.KnightAsks[(int)MechPetition.Home] == homeBefore,
                  holdAt >= 0f ? $"hold asked by its outlying line {holdAt - waitT:0.00} s after the raid ({ai.LastHeardKind} {ai.LastHeard}; the knight: {s1.brain.LastPetition})"
                               : $"hold never asked in 6 s (home asks {ai.KnightAsks[(int)MechPetition.Home] - homeBefore}; {ai.TrialPetitionState()})");
            if (holdAt >= 0f) Check(ai.LastHeardKind == MechPetition.Hold && Cls(s1.brain.LastPetition) == ai.LastHeard, "heard a Hold answer, the knight's own");

            // Strike: a Garrison of theirs 75 m out in front, its Mech 18 m behind its base (out of sight of it, within reach).
            yield return Settle(w, s1, s1.home - s1.dir * 18f);
            var gar = Spawn(w, UnitType.Garrison, 0, s1.home + s1.dir * 75f);
            w.CompleteConstruction(gar);
            waitT = w.time;
            while (w.time - waitT < 1f) yield return null;
            int strikeBefore = ai.KnightAsks[(int)MechPetition.Strike];
            if (!w.Sees(1, gar))
            {
                ai.Budget.tokens = ai.Budget.cap;
                ai.TrialWave(gar.pos);
                ai.TrialAskKnight();
                Check(ai.KnightAsks[(int)MechPetition.Strike] == strikeBefore, "strike: no ask at a mark its side does not see");
            }
            else ms.Append(" (the unseen strike not staged: its side saw the Garrison);");
            for (int i = 0; i < 4; i++) Spawn(w, UnitType.Trooper, 1, gar.pos - s1.dir * 10f + perp1 * (i * 2f - 3f));
            waitT = w.time;
            while (w.time - waitT < 4f && !w.Sees(1, gar)) yield return null;
            waitT = w.time;
            while (w.time - waitT < 1f) yield return null;   // seen for its reaction time
            // Its own passes run meanwhile and may already have asked at the seen mark (the staged wave is on): noted, then both
            // sides' rests cleared so the staged ask is heard on its own.
            int liveStrikes = ai.KnightAsks[(int)MechPetition.Strike] - strikeBefore;
            if (liveStrikes > 0) ms.Append($" (its own pass asked Strike {liveStrikes}x at the seen mark first: {ai.LastHeard});");
            ai.TrialResetPetitions();
            s1.brain.ResetPetitions();
            strikeBefore = ai.KnightAsks[(int)MechPetition.Strike];
            ai.Budget.tokens = ai.Budget.cap;
            ai.TrialWave(gar.pos);
            ai.TrialAskKnight();
            Check(ai.KnightAsks[(int)MechPetition.Strike] == strikeBefore + 1 && ai.LastHeardKind == MechPetition.Strike,
                  $"strike asked at the seen mark ({ai.LastHeardKind} {ai.LastHeard}; the knight: {s1.brain.LastPetition}; seen {w.Sees(1, gar)})");
            Check(Cls(s1.brain.LastPetition) == ai.LastHeard, "heard = the knight's own answer");
            ai.TrialWaveOff();

            // A refused Home (his only one: a duel, forced here) is asked again after its own 30 s, not a granted Home's 60:
            // the same raid held 50 s, its Mech kept away. (The caller's stamp overwrote the refusal's retry until 2026-12-15:
            // the second ask came at 60 s.)
            yield return Settle(w, s1, away);
            MechBrain.ForcePetitionDuel = true;
            before = ai.KnightAsks[(int)MechPetition.Home];
            float refusedAt = -1f, againAt = -1f;
            var firstHeard = PetitionHeard.Granted;
            spawnT = w.time;
            while (w.time - spawnT < 50f && againAt < 0f)
            {
                ai.Budget.tokens = ai.Budget.cap;
                int live = 0;
                foreach (var u in spawned) if (Unit.Live(u) && u.team == 0 && u.Type == UnitType.Mauler) live++;
                for (int i = live; i < 4; i++) Spawn(w, UnitType.Mauler, 0, s1.home - s1.dir * 24f + perp1 * (i * 3f - 4.5f));
                if ((s1.m.pos - away).magnitude > 2f) Warp(s1.m, away);
                // The raiders too: driving at him they came within 60 m, and he was not away from the raid.
                foreach (var u in spawned)
                    if (Unit.Live(u) && u.team == 0 && u.Type == UnitType.Mauler && (u.pos - s1.home).magnitude > 34f) Warp(u, s1.home - s1.dir * 24f);
                KeepBase(w, s1);
                int n = ai.KnightAsks[(int)MechPetition.Home] - before;
                if (n >= 1 && refusedAt < 0f) { refusedAt = w.time; firstHeard = ai.LastHeard; }
                if (n >= 2) againAt = w.time;
                yield return null;
            }
            MechBrain.ForcePetitionDuel = false;
            Check(refusedAt >= 0f && firstHeard == PetitionHeard.Refused,
                  refusedAt >= 0f ? $"a Home in his duel heard {firstHeard} (target Refused; the knight: {s1.brain.LastPetition})" : $"no Home asked in 50 s ({ai.TrialPetitionState()})");
            if (refusedAt >= 0f)
                Check(againAt >= 0f && againAt - refusedAt >= 29f && againAt - refusedAt <= 36f,
                      againAt >= 0f ? $"a refused Home asked again {againAt - refusedAt:0.0} s later (target 30-36: its own retry, then a tactics pass)"
                                    : $"a refused Home not asked again in {w.time - refusedAt:0.0} s (target 30-36; {ai.TrialPetitionState()})");

            // A hold that runs its 60 s out is ended aloud (the player's knight; until 2026-12-15 the line was never reached).
            Commander.Suspended = true;
            park = null;
            Fresh(w, sides[0]); Fresh(w, s1);
            MechBrain.ForcePetitionOrder = Orders[0];
            MechBrain.ForcePetitionTemper = 0.8f;
            MechBrain.ForcePetitionPride = 0.1f;
            Time.timeScale = 3f;
            yield return Frames(3);
            var s0 = sides[0];
            Warp(s0.m, s0.post);
            Warp(s1.m, s1.post);   // their Mech near the place gates a hold
            yield return Frames(3);
            string lastSaid = "nothing";
            float saidAt = -1f;
            void Hear(GameEvent e) { if (e.kind == GameEventKind.MechAdvice && e.team == 0) { lastSaid = e.text; saidAt = w.time; } }
            string heldAns = Ask(w, s0, w.NearestWalkable(s0.m.pos + new Vector2(s0.dir.y, -s0.dir.x) * 25f), null);
            w.Event += Hear;
            float heldFrom = w.time;
            while (w.time - heldFrom < 70f && s0.brain.PetitionActive)
            {
                if ((s1.m.pos - s1.post).magnitude > 6f) Warp(s1.m, s1.post);
                foreach (var u in w.units) if (Unit.Live(u) && u.team == 1 && !u.def.building && u != s1.m && (u.pos - s0.m.pos).magnitude < 60f) w.Damage(u, 1e7f, u.pos, null);
                yield return null;
            }
            yield return Frames(2);
            w.Event -= Hear;
            Check(Granted(heldAns) && lastSaid.StartsWith("That is long enough there") && w.time - heldFrom >= 59f,
                  $"a hold ({heldAns}) ended after {w.time - heldFrom:0.0} s (target about 60), his last word {(saidAt < 0f ? "none" : $"\"{lastSaid}\"")}");
            MechBrain.ForcePetitionOrder = null;
            MechBrain.ForcePetitionTemper = MechBrain.ForcePetitionPride = float.NaN;
            Time.timeScale = 0.2f;
            Fresh(w, sides[0]); Fresh(w, s1);
            failed += mFailed;
            var bs = new StringBuilder();
            foreach (var sd in sides) bs.Append($"team {sd.team} borderline (1-8 Troopers at 40 m):\n{sd.border}");
            report = $"done: {failed} failed\n{head}commander moments: {mFailed} failed;{ms}\n" +
                     $"its asks by kind (hold, strike, home) {ai.KnightAsks[0]}, {ai.KnightAsks[1]}, {ai.KnightAsks[2]}; budget {ai.BudgetBySite()}\n" +
                     $"{bs}{sides[0].sb}{sides[1].sb}";
        }

        IEnumerator Combo(GameWorld w, Side sd, string order, string temper)
        {
            var sb = sd.sb;
            sb.Append($"team {sd.team} {order} / {temper}:");
            void Note(string what, string ans)
            {
                sb.Append($" {what}={ans};");
                int c = ans.IndexOf(':');
                string key = c < 0 ? ans : ans.Substring(0, c) + ":" + ans.Substring(c + 1).Trim();
                sd.reasons[key] = sd.reasons.TryGetValue(key, out int k) ? k + 1 : 1;
                if (ans.StartsWith("own way")) sd.partial++;
            }
            Vector2 post = sd.post, dir = sd.dir, home = sd.home;
            int foe = 1 - sd.team;
            // Sensible: a lone Trooper 25 m out; empty ground 30 m out.
            Fresh(w, sd);
            var lone = Spawn(w, UnitType.Trooper, foe, post + dir * 25f);
            yield return Frames(2);
            string a = Ask(w, sd, lone.pos, lone); Note("strike-lone", a); sd.sensN++; if (Granted(a)) sd.sensY++;
            Fresh(w, sd);
            yield return Frames(2);
            a = Ask(w, sd, w.NearestWalkable(post + new Vector2(dir.y, -dir.x) * 30f), null); Note("hold-empty", a); sd.sensN++; if (Granted(a)) sd.sensY++;
            // Reckless: twelve Maulers 50 m out.
            Fresh(w, sd);
            Unit first = null;
            for (int i = 0; i < 12; i++) { var u = Spawn(w, UnitType.Mauler, foe, post + dir * 50f + new Vector2(i % 4 * 3f, i / 4 * 3f)); first ??= u; }
            yield return Frames(2);
            a = Ask(w, sd, first.pos, first); Note("strike-12-maulers", a); sd.reckN++; if (Granted(a)) sd.reckY++;
            // Borderline: 1-8 Troopers 40 m out, a strike asked at each: the orders and tempers should part here.
            int bY = 0, bOwn = 0, bN = 0;
            for (int n = 1; n <= 8; n++)
            {
                Fresh(w, sd);
                bN++;
                Unit f = null;
                for (int i = 0; i < n; i++) { var u = Spawn(w, UnitType.Trooper, foe, post + dir * 40f + new Vector2(i % 5 * 2f, i / 5 * 2f)); f ??= u; }
                yield return Frames(2);
                a = Ask(w, sd, f.pos, f);
                if (Granted(a)) bY++;
                if (order == Orders[0] && temper == "plain") sd.border.Append($" n{n}={a};");
                if (a.StartsWith("own way")) bOwn++;
            }
            sd.border.AppendLine($"\n  {order} / {temper}: borderline granted {bY}/{bN}, his own way {bOwn}, compliance {sd.brain.Compliance():0.00}");
            // Hurt: 20% hull, with a finished bay of his own (without one he fights on, judged by odds).
            Fresh(w, sd);
            lone = Spawn(w, UnitType.Trooper, foe, post + dir * 25f);
            var bay = Spawn(w, UnitType.MechBay, sd.team, home - dir * 18f + new Vector2(dir.y, -dir.x) * 12f);
            w.CompleteConstruction(bay);
            sd.m.hp = sd.m.MaxHp * 0.2f;
            yield return Frames(2);
            a = Ask(w, sd, lone.pos, lone); Note("hurt-strike", a); if (Granted(a)) sd.failed++;
            sd.brain.ResetPetitions();
            a = Ask(w, sd, home, null); Note("hurt-home", a); if (!Granted(a)) sd.failed++;
            if (sd.brain.PetitionActive) { sd.failed++; sb.Append(" FAIL hurt-home kept a goal the repairs override;"); }
            if (w.BayOf(sd.team) != bay) { sd.failed++; sb.Append(" FAIL the trial bay is not his side's bay;"); }
            // The base attacked: eight Troopers by the start, a hold asked 40 m out from his post.
            Fresh(w, sd);
            for (int i = 0; i < 8; i++) Spawn(w, UnitType.Trooper, foe, home + new Vector2(10f + i * 1.5f, 6f));
            yield return Frames(2);
            a = Ask(w, sd, w.NearestWalkable(post + dir * 40f), null); Note("base-attacked-hold", a); if (Granted(a)) sd.failed++;
            // Repeated: empty-ground holds with the rest off until his ears close (or he relents).
            Fresh(w, sd);
            yield return Frames(2);
            int asks = 0; string last = "";
            for (; asks < 10 && last != "closed"; asks++) last = Ask(w, sd, w.NearestWalkable(post + dir * (10f + asks)), null);
            sb.Append($" repeated: {last} after {asks} asks (relented so far {sd.brain.PetitionsRelented})\n");
        }

        static bool Granted(string ans) => ans.StartsWith("granted") || ans.StartsWith("own way");

        /// <summary>The knight's last answer as its staff hears it (Commander.HearPetition's outcome).</summary>
        static PetitionHeard Cls(string ans) => Granted(ans) ? PetitionHeard.Granted : ans.StartsWith("too soon") ? PetitionHeard.TooSoon
                                             : ans.StartsWith("closed") ? PetitionHeard.Closed : PetitionHeard.Refused;

        /// <summary>Team 0: the player's call. Team 1: its Commander's own ask (budget topped up: the trial suspends it, and with it
        /// the budget's refill), and what it heard must be the knight's answer.</summary>
        static string Ask(GameWorld w, Side sd, Vector2 at, Unit target)
        {
            if (sd.ai == null)
            {
                w.CmdMechPetition(sd.team, at, target);
                return sd.brain.LastPetition;
            }
            sd.ai.Budget.tokens = sd.ai.Budget.cap;
            var kind = target != null && target.team != sd.team ? MechPetition.Strike
                     : target != null || (at - sd.home).magnitude <= 20f ? MechPetition.Home : MechPetition.Hold;
            int heard = sd.ai.TrialAsk(kind, at, target);
            string ans = sd.brain.LastPetition;
            if (heard == -2) { sd.unasked++; sd.sb.Append(" NOT ASKED;"); }
            else if (heard < 0 || (PetitionHeard)heard != Cls(ans)) { sd.mismatch++; sd.sb.Append($" MISMATCH heard {(heard < 0 ? "nothing" : ((PetitionHeard)heard).ToString())};"); }
            return ans;
        }

        /// <summary>Between the Commander's moments: the last one's men gone, its home defence seeing nothing there (a killed
        /// raid's entries go as they are seen to fall or after 10 s; at most 12 s), every ask and answer forgotten on both sides
        /// (an ask made meanwhile would hold the next one off), its Mech set at <paramref name="at"/>.</summary>
        IEnumerator Settle(GameWorld w, Side s1, Vector2 at)
        {
            Fresh(w, s1);
            if (park != null) Warp(park.m, park.home - park.dir * 20f);   // their Mech behind its own base: seen near ours, it asks only Home
            float t = w.time;
            while (w.time - t < 12f && s1.ai.TrialHomeThreat > 1f) yield return null;
            t = w.time;
            while (w.time - t < 0.5f) yield return null;
            s1.ai.TrialResetPetitions();
            s1.brain.ResetPetitions();
            Warp(s1.m, at);
            yield return Frames(2);
        }

        static void Warp(Unit m, Vector2 p)
        {
            var w = GameWorld.Instance;
            if (m.agent != null) m.agent.Warp(w.Map.Ground(w.NearestWalkable(p)));
            m.CachePosition();
        }

        Side park;

        static void KeepBase(GameWorld w, Side sd)
        {
            foreach (var u in w.units)
                if (Unit.Live(u) && u.team == sd.team && u.def.building && (u.pos - sd.home).magnitude < 60f) u.hp = u.MaxHp;
        }

        Unit Spawn(GameWorld w, UnitType t, int team, Vector2 p)
        {
            var u = w.Spawn(t, team, w.NearestWalkable(p));
            spawned.Add(u);
            return u;
        }

        void Fresh(GameWorld w, Side sd)
        {
            foreach (var u in spawned) if (Unit.Live(u)) w.Damage(u, 1e7f, u.pos, null);
            spawned.Clear();
            sd.m.hp = sd.m.MaxHp;
            sd.brain.ResetPetitions();
        }

        static IEnumerator Frames(int n) { for (int i = 0; i < n; i++) yield return null; }
    }
}
