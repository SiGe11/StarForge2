// AIEvalRunner.cs — plays the adaptive AI against the four scripted archetypes
// in the real scene (NavMesh, fog, the full command API) and reports win rate,
// how often and how quickly it identifies the opponent, what it chose to do
// about it, and its APM. The Unity counterpart of the original's `make aieval`.
//
// Start it from StarForge > Evaluate AI. It runs with rendering cut to the
// minimum and the game clock accelerated, reloading the scene between matches.
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEngine;
using UnityEngine.SceneManagement;
using StarForge.AI;
using StarForge.World;

namespace StarForge.Game
{
    [DefaultExecutionOrder(-60)]
    public sealed class AIEvalRunner : MonoBehaviour
    {
        public const string PrefGames = "sf_eval_games";
        public const string PrefSeconds = "sf_eval_seconds";
        /// <summary>Replay one opponent's games only (-1: all four), from this game on
        /// (its seed), with the Mechs' reasoning traced every 30 s.</summary>
        public const string PrefOnly = "sf_eval_only", PrefFirst = "sf_eval_first";
        /// <summary>When the run was asked for (UTC ticks, a string, set by AIEvalMenu.Run). A request older than
        /// three minutes is dropped with every eval key: one whose play mode never started (compile errors, a
        /// refused Play) turned the next Play, the user's own included, into an 8x evaluation.</summary>
        public const string PrefGamesAt = "sf_eval_games_at";

        static bool Requested()
        {
            if (PlayerPrefs.GetInt(PrefGames, 0) <= 0) return false;
            if (long.TryParse(PlayerPrefs.GetString(PrefGamesAt, ""), out long at) &&
                System.Math.Abs((System.DateTime.UtcNow - new System.DateTime(at, System.DateTimeKind.Utc)).TotalSeconds) <= 180.0)
                return true;
            Debug.LogWarning("[AIEval] dropped an evaluation request older than three minutes (its play mode never started)");
            ClearRequest();
            return false;
        }

        /// <summary>Every key a run is asked for with.</summary>
        public static void ClearRequest()
        {
            foreach (var k in new[] { PrefGames, PrefGamesAt, PrefOnly, PrefFirst, PrefLegacy, PrefLegacyAt })
                PlayerPrefs.DeleteKey(k);
            PlayerPrefs.Save();
            HoldFogLegacy = false;   // the A/B holds go with the request they were set for
            HoldGuildLegacy = false;
        }

        sealed class KindStats
        {
            public int games, wins;
            public float length, beliefAcc, firstIdent, apm, peakApm, switches, flow, flowPeak;
            public int identN;
            public readonly float[] stratUse = new float[(int)Strategy.Count];
            public readonly float[] labelUse = new float[(int)PlayerStrat.Count];
            public long actions, denied;
        }

        static bool active;
        // The player's own match settings, put back when a run ends or is cut short: the run's
        // fixed seed, memory off and Commander difficulty stayed for every later match in the editor.
        static bool userSaved, userMemory, userFixedSeed, userSpectate;
        static int userVSync;
        static readonly List<string> gameLines = new List<string>();
        static AIDifficulty userDifficulty;
        static uint userSeed;

        /// <summary>An evaluation is running or about to start (the map stays the default one).</summary>
        public static bool Pending => active || Requested();
        /// <summary>The AI's level for the next run (Commander unless a trial asks for another:
        /// players meet Recruit and Veteran, which no run had measured); put back when the run ends.</summary>
        public static AIDifficulty EvalDifficulty = AIDifficulty.Commander;
        static int kind, game, gamesPerKind, onlyKind = -1, firstGame;
        static float maxSeconds;
        static KindStats[] stats;
        static float wallStart;
        // Morale over the run: matches where anyone deserted, soldiers who ran (AI side,
        // opponent), crises each side went through, deserters a Mech put down.
        static int moraleGames, desertedAI, desertedOpp, crisesAI, crisesOpp, executed;

        GameWorld world;
        GameBootstrap boot;
        ScriptedOpponent opponent;
        int samples, correct;
        float firstCorrect = -1f, apmSum, flowSum, flowPeak;
        int apmN;
        float peakApm;
        readonly float[] stratUse = new float[(int)Strategy.Count];
        readonly float[] labelUse = new float[(int)PlayerStrat.Count];
        readonly float[] mechIntent = new float[(int)MechIntent.Holding + 1];
        readonly float[] theirIntent = new float[(int)MechIntent.Holding + 1];
        readonly Dictionary<string, float> mechReason = new Dictionary<string, float>();
        float nextTrace = 30f;
        bool finished;
        string lastIntentText, lastWhy = "";

        /// <summary>The AI audit's A/B switches (2026-11-22) a run holds on: a bit mask asked for through
        /// this pref (AuditTrials.EvalTurtle*), read when the run starts, applied at each game's start
        /// after the resets, and cleared with the run. 1 reserve groups (on: the others put the old rule back), 2 wave end, 4 re-orders, 8 reflex,
        /// 16 trooper share, 32 builder, 64 forget, 128 evidence, 256 learning, 512 Mech odds, 1024 the varied plan doctrine ON.</summary>
        /// <summary>The fog-fire round's A/B: every game of the next run with fog fire, bracing and recon fire off
        /// (DefenceTrials.MacroOld); cleared when the run reports.</summary>
        public static bool HoldFogLegacy;
        /// <summary>The guild round's A/B (2026-12-03): every game of the next run with Diggers under orders again
        /// (GameWorld.LegacyGuild; GuildTrials.EvalOld); cleared when the run reports.</summary>
        public static bool HoldGuildLegacy;
        public const string PrefLegacy = "sf_eval_legacy";
        /// <summary>When the mask was asked for (UTC ticks, a string): honoured only by a run that starts
        /// within three minutes of it, so one whose run never started cannot ride into a later Quick or Full.</summary>
        public const string PrefLegacyAt = "sf_eval_legacy_at";
        static int auditMask, reportMask;

        public static void SetAuditSwitches(int mask)
        {
            Commander.ReserveGroups = (mask & 1) != 0;   // the one tried rule left off: this bit turns it ON
            Commander.LegacyWaveEnd = (mask & 2) != 0;
            Commander.LegacyReorder = (mask & 4) != 0;
            Commander.LegacyReflex = (mask & 8) != 0;
            Commander.LegacyTrooperShare = (mask & 16) != 0;
            Commander.LegacyBuilder = (mask & 32) != 0;
            Perception.LegacyForget = (mask & 64) != 0;
            OpponentModel.LegacyEvidence = (mask & 128) != 0;
            StrategySelector.LegacyLearning = (mask & 256) != 0;
            MechBrain.LegacyRatio = (mask & 512) != 0;
            StrategySelector.VariedDoctrine = (mask & 1024) != 0;   // ON with the bit (left off after its gate, 2026-11-23)
        }

        public static string AuditSwitchNames(int mask)
        {
            if (mask == 0) return "none";
            string[] names = { "reserve groups ON", "wave end", "re-orders", "reflex", "trooper share", "builder", "forget", "evidence", "learning", "Mech odds", "varied doctrine ON" };
            var sb = new StringBuilder();
            for (int i = 0; i < names.Length; i++)
                if ((mask & (1 << i)) != 0) sb.Append(sb.Length > 0 ? ", " : "").Append(names[i]);
            return sb.ToString();
        }

        void Awake()
        {
            if (!active && Requested())
            {
                active = true;
                userSaved = true;
                userSpectate = MatchSettings.spectate;
                userVSync = QualitySettings.vSyncCount;
                gameLines.Clear();
                userMemory = MatchSettings.aiMemory;
                userFixedSeed = MatchSettings.fixedSeed;
                userDifficulty = MatchSettings.difficulty;
                userSeed = MatchSettings.seed;
                gamesPerKind = PlayerPrefs.GetInt(PrefGames);
                maxSeconds = PlayerPrefs.GetFloat(PrefSeconds, 600f);
                onlyKind = PlayerPrefs.GetInt(PrefOnly, -1);
                firstGame = Mathf.Max(0, PlayerPrefs.GetInt(PrefFirst, 0));
                auditMask = PlayerPrefs.GetInt(PrefLegacy, 0);
                if (!long.TryParse(PlayerPrefs.GetString(PrefLegacyAt, ""), out long askedAt) ||
                    System.Math.Abs((System.DateTime.UtcNow - new System.DateTime(askedAt, System.DateTimeKind.Utc)).TotalSeconds) > 180.0) auditMask = 0;
                PlayerPrefs.DeleteKey(PrefLegacy);
                PlayerPrefs.DeleteKey(PrefLegacyAt);
                PlayerPrefs.DeleteKey(PrefGames);
                PlayerPrefs.DeleteKey(PrefGamesAt);
                PlayerPrefs.DeleteKey(PrefOnly);
                PlayerPrefs.DeleteKey(PrefFirst);
                PlayerPrefs.Save();
                kind = onlyKind >= 0 ? onlyKind : 0;
                game = firstGame;
                stats = new KindStats[(int)ScriptedOpponent.Kind.Count];
                for (int i = 0; i < stats.Length; i++) stats[i] = new KindStats();
                wallStart = Time.realtimeSinceStartup;
                moraleGames = desertedAI = desertedOpp = crisesAI = crisesOpp = executed = 0;
                Debug.Log($"[AIEval] {gamesPerKind} games per opponent, {maxSeconds:0}s cap{(auditMask != 0 ? $", audit switches held on: {AuditSwitchNames(auditMask)}" : "")}{HoldNames(HoldFogLegacy, HoldGuildLegacy)}");
            }
            if (!active) { enabled = false; return; }

            // A trial that silenced the opponent AI and did not switch it back (statics
            // survive play sessions: the domain is not reloaded) once made a whole run of
            // losses by an AI that never moved.
            Commander.Suspended = false;
            Commander.MechGateInBase = false;
            World.MechCore.LegacyBalance = false;   // a duel's A/B switch, never a match's
            Commander.IgnoreSites = false;
            Commander.RepositionOff = false;   // the blocked-shot trial's A/B switch
            Perception.LegacyMechMemory = false;
            OpponentModel.LegacyRead = false;
            MechBrain.LegacyHunt = false;
            MechBrain.LegacyCommit = false;
            Commander.LegacyNoMaxOut = false;
            Commander.LegacySweep = false;
            Commander.LegacyDiggerSafety = false;
            Commander.LegacyWayHome = false;
            SetAuditSwitches(auditMask);   // the audit's switches: off, or held on for this run's A/B
            World.GameWorld.LegacyBreakPick = false;   // the morale trials' A/B switch
            World.Unit.LegacyFogFire = HoldFogLegacy;  // fire into the fog, defence positions (2026-11-25); held on only for their A/B
            World.Unit.LegacyBrace = HoldFogLegacy;
            Commander.LegacyReconFire = HoldFogLegacy;
            World.GameWorld.LegacyGuild = HoldGuildLegacy;   // Diggers answer to the guild; held off only for its A/B
            MatchSettings.skipMenu = true;
            MatchSettings.spectate = false;
            MatchSettings.aiMemory = false;          // every match starts from doctrine
            MatchSettings.difficulty = EvalDifficulty;
            MatchSettings.seed = 1000u + (uint)(game * 37);
            MatchSettings.fixedSeed = true;
            QualitySettings.vSyncCount = 0;
            Application.targetFrameRate = -1;
        }

        void Start()
        {
            world = FindAnyObjectByType<GameWorld>();
            boot = FindAnyObjectByType<GameBootstrap>();
            Application.targetFrameRate = -1;   // GameBootstrap.Awake capped it at 60
            foreach (var cam in FindObjectsByType<Camera>()) cam.cullingMask = 0;
            boot.MatchStarted += OnMatchStarted;
            if (boot.State == MatchState.Playing) OnMatchStarted();
        }

        void OnMatchStarted()
        {
            opponent = new ScriptedOpponent(world, 0, (ScriptedOpponent.Kind)kind);
            // Its own morale rolls per opponent: the five seeds alone gave every opponent the same.
            world.ReseedCombat(MatchSettings.seed ^ ((uint)kind + 1u) * 0x9E3779B1u);
            world.ReseedMorale(MatchSettings.seed ^ ((uint)kind + 1u) * 0x9E3779B1u);
            world.ReseedWounds(MatchSettings.seed ^ ((uint)kind + 1u) * 0x2C1B3C6Du);
            // And its Mechs' verdicts on deserters, for the same reason.
            foreach (var b in boot.MechBrains) b?.ReseedPunish(MatchSettings.seed ^ ((uint)kind + 1u) * 0x85EBCA6Bu);
            world.Ticked += OnTick;
            world.Event += OnWorldEvent;
            // The world clamps each step to 0.1 s, so a high time scale buys speed
            // without coarsening the simulation beyond what it already tolerates.
            Time.timeScale = 8f;
        }

        void OnTick(float dt)
        {
            if (finished) return;
            opponent.Update(dt);
            var ai = boot.AI;
            if (ai == null) return;
            if (world.time > 30f)
            {
                samples++;
                if (ai.Dbg.believed == opponent.Truth)
                {
                    correct++;
                    if (firstCorrect < 0f) firstCorrect = world.time;
                }
                stratUse[(int)ai.Dbg.strategy]++;
                labelUse[(int)ai.Dbg.believed]++;
                // The flow of force onto the AI's half, as its opponent model reads it.
                float flow = ai.Perception.Snap.eCommitFlow;
                flowSum += flow;
                if (flow > flowPeak) flowPeak = flow;
            }
            if (ai.Dbg.apm > 0f) { apmSum += ai.Dbg.apm; apmN++; }
            // How the AI's Mech spends its time once it is down, and (replaying one
            // game) what both Mechs were thinking every half minute.
            // The other side's Mech (the player's doctrine, playing for the scripted opponent): its
            // time by intent too, so the evaluation shows whether it attacks when it safely can.
            var brain0 = boot.MechBrains[0];
            if (brain0 != null && world.MechOf(0) != null) theirIntent[(int)brain0.Mode] += dt;
            var brain = boot.MechBrains[1];
            var aiMech = world.MechOf(1);
            if (brain != null && aiMech != null)
            {
                mechIntent[(int)brain.Mode] += dt;
                // The reason behind the intent, without its numbers and places (the regex only when the text changed).
                string said = aiMech.mech.intentText ?? "";
                if (said != lastIntentText)
                {
                    lastIntentText = said;
                    lastWhy = System.Text.RegularExpressions.Regex.Replace(said, @"\(.*?\)|[0-9%]+| (at the base|on their side,.*|(north|south|east|west).*)$", "").Trim();
                }
                string why = lastWhy;
                mechReason.TryGetValue(why, out float had);
                mechReason[why] = had + dt;
            }
            if (onlyKind >= 0 && world.time >= nextTrace)
            {
                nextTrace += 30f;
                for (int t = 1; t >= 0; t--)
                {
                    var m = world.MechOf(t);
                    if (m == null || boot.MechBrains[t] == null) continue;
                    Debug.Log($"[AIEval] {world.time:0}s team {t} Mech at ({m.pos.x:0},{m.pos.y:0}) {m.hp / m.MaxHp * 100f:0}% {m.kills} kills: {boot.MechBrains[t].Debug}; " +
                              $"army {ArmyValue(t):0} (theirs {ArmyValue(1 - t):0}), {world.factions[t].ore} ore; AI wave {ai.Dbg.wave}");
                }
            }
            peakApm = Mathf.Max(peakApm, ai.Dbg.apmPeak);
            // Their Mech alive and landed while the AI believes there is none (it forgets what it
            // has not seen): how long, and how many waves it started then.
            var theirMech = world.MechOf(0);
            bool alive = theirMech != null && theirMech.mech != null && theirMech.mech.Landed;
            bool forgotten = alive && !ai.Perception.Snap.eMech;
            if (alive) mechAliveT += dt;
            if (forgotten) mechForgottenT += dt;
            if (ai.Dbg.waves > lastWaves && alive)
            {
                wavesAtMech++;
                if (forgotten) wavesForgotten++;
                else { armyAtMechWaves += ai.Perception.Snap.armyValue; mechWavesKnown++; }
            }
            // How big its army got, and how full its supply: whether it ever had the army a maxed push
            // would bring.
            peakArmy = Mathf.Max(peakArmy, ai.Perception.Snap.armyValue);
            peakSupply = Mathf.Max(peakSupply, world.factions[1].supplyUsed);
            // From when it waits for a massed army (beaten back twice by their Mech), and how big.
            if (ai.Dbg.massedArmy > 0f) { if (massingFrom < 0f) massingFrom = world.time; massedNeed = ai.Dbg.massedArmy; }
            lastWaves = ai.Dbg.waves;
            foreach (var u in world.units)
                if (Unit.Live(u) && u.team == 1 && u.def.harvester)
                {
                    lastOrder[u] = u.order;
                    if (u.order == StarForge.Sim.Order.Build && u.buildTarget != null) lastBuild[u] = u.buildTarget.Type;
                }

            if (world.winner >= 0 || world.time >= maxSeconds) Finish();
        }

        float mechAliveT, mechForgottenT, armyAtMechWaves, peakArmy, massingFrom = -1f, massedNeed;
        int mechWavesKnown, peakSupply;
        int lastWaves, wavesAtMech, wavesForgotten;

        // The AI's Diggers lost: how many, how many by their Mech (within 45 m of it), and when it
        // had none left -- whether its economy survives a hunting Mech.
        void OnWorldEvent(GameEvent e)
        {
            // Every kind of worker (Diggers, Haulers, Prospectors): the economy a hunting Mech can break.
            if (finished || e.kind != GameEventKind.Death || e.team != 1 || !StarForge.Sim.Defs.IsWorkerType(e.type)) return;
            diggersLost++;
            var m = world.MechOf(0);
            Vector2 at = new Vector2(e.pos.x, e.pos.z);
            if (m != null && (m.pos - at).magnitude < 45f)
            {
                diggersToMech++;
                var sn = boot.AI.Perception.Snap;
                if (sn.eMech && sn.eMechSeenAgo < 4f) toMechSeen++;
                toMechRange += (m.pos - at).magnitude;
                // What it was doing the tick before (a dying unit's order is already cleared).
                lastOrder.TryGetValue(e.unit, out var o);
                if (o == StarForge.Sim.Order.Harvest) toMechDoing[0]++;
                else if (o == StarForge.Sim.Order.Return) toMechDoing[1]++;
                else if (o == StarForge.Sim.Order.Move) toMechDoing[2]++;
                else if (o == StarForge.Sim.Order.Build) { toMechDoing[3]++; if (lastBuild.TryGetValue(e.unit, out var bt)) builderLostAt[(int)bt]++; }
                else toMechDoing[4]++;
                if ((at - world.Map.StartPos(1)).magnitude < 40f) toMechAtHome++;
                if ((at - world.Map.StartPos(0)).magnitude < 60f) toMechNearThem++;
                float nf = 1e9f;
                foreach (var u in world.units)
                    if (Unit.Live(u) && u.team == 1 && u.Type == StarForge.Sim.UnitType.Foundry) nf = Mathf.Min(nf, (u.pos - at).magnitude);
                if (nf < 25f) toMechByFoundry++;
                var brain0 = boot.MechBrains[0];
                if (brain0 != null) toMechMode[(int)brain0.Mode]++;
            }
            int left = 0;
            foreach (var u in world.units)
                if (Unit.Live(u) && u.team == 1 && u.def.harvester && u != e.unit) left++;
            if (left == 0 && noDiggersAt < 0f) noDiggersAt = world.time;
        }
        /// <summary>The wider roster the AI trained this match, by type ("none" if it stuck to the original three).</summary>
        static string RosterTrained(StarForge.AI.Commander ai)
        {
            var sb = new System.Text.StringBuilder();
            for (int i = (int)StarForge.Sim.UnitType.Mech + 1; i < (int)StarForge.Sim.UnitType.Count; i++)
                if (ai.Dbg.trained[i] > 0) sb.Append(sb.Length > 0 ? ", " : "").Append($"{(StarForge.Sim.UnitType)i} {ai.Dbg.trained[i]}");
            return sb.Length > 0 ? sb.ToString() : "none";
        }

        string BuiltShares()
        {
            var sb = new StringBuilder();
            for (int i = 0; i < builderLostAt.Length; i++)
                if (builderLostAt[i] > 0) sb.Append($"{(sb.Length > 0 ? ", " : " (")}{(StarForge.Sim.UnitType)i} {builderLostAt[i]}");
            return sb.Length > 0 ? sb.Append(')').ToString() : "";
        }
        static string ModeShares(int[] by)
        {
            var sb = new StringBuilder();
            for (int i = 0; i < by.Length; i++)
                if (by[i] > 0) sb.Append($"{(sb.Length > 0 ? ", " : "")}{(MechIntent)i} {by[i]}");
            return sb.Length > 0 ? sb.ToString() : "-";
        }
        int diggersLost, diggersToMech, toMechSeen, toMechAtHome, toMechNearThem, toMechByFoundry;
        readonly Dictionary<Unit, StarForge.Sim.Order> lastOrder = new Dictionary<Unit, StarForge.Sim.Order>();
        readonly Dictionary<Unit, StarForge.Sim.UnitType> lastBuild = new Dictionary<Unit, StarForge.Sim.UnitType>();
        readonly int[] builderLostAt = new int[(int)StarForge.Sim.UnitType.Count];
        readonly int[] toMechMode = new int[16];
        float toMechRange;
        readonly int[] toMechDoing = new int[5];
        float noDiggersAt = -1f;

        void Finish()
        {
            finished = true;
            world.Ticked -= OnTick;
            world.Event -= OnWorldEvent;
            var ai = boot.AI;
            var s = stats[kind];
            s.games++;
            if (world.winner == 1) s.wins++;
            s.length += world.time;
            s.beliefAcc += samples > 0 ? (float)correct / samples : 0f;
            s.flow += samples > 0 ? flowSum / samples : 0f;
            s.flowPeak += flowPeak;
            if (firstCorrect >= 0f) { s.firstIdent += firstCorrect; s.identN++; }
            s.apm += apmN > 0 ? apmSum / apmN : 0f;
            s.peakApm = Mathf.Max(s.peakApm, peakApm);
            s.switches += ai.Dbg.switches;
            s.actions += ai.Dbg.actions;
            s.denied += ai.Dbg.denied;
            for (int i = 0; i < stratUse.Length; i++) s.stratUse[i] += stratUse[i];
            for (int i = 0; i < labelUse.Length; i++) s.labelUse[i] += labelUse[i];

            string line = ($"[AIEval] vs {(ScriptedOpponent.Kind)kind} game {game + 1}: " +
                      $"{(world.winner == 1 ? "AI won" : world.winner == 0 ? "AI lost" : world.winner == 2 ? "draw" : "time cap")} at {world.time:0}s, " +
                      $"combat: {world.ShotsFired} rounds, {world.ShotsHit} struck, {world.SquadsMade[0] + world.SquadsMade[1]} squads formed, reports {world.ReportsMade[0]} and {world.ReportsMade[1]}, heard: fall back {world.SquadFallBacksHeard}, air {world.SquadAirCallsHeard}; " +
                      $"friendly fire: rounds struck friends {world.FriendRoundHits} ({world.FriendRoundKills} killed), held {world.RoundsHeldForFriends} looks, " +
                      $"crashes {world.CrashesLanded} struck {world.CrashHits} ({world.CrashFriendHits} friends, {world.CrashKills} killed), Mech shots over friends {world.MechShotsOverFriends}, friends hit {world.MechFriendHits}; " +
                      $"AI airfield passes wanted {ai.Dbg.airfieldWanted}, raised {ai.Dbg.airfieldRaised}, no spot {ai.Dbg.airfieldNoSpot}; " +
                      $"read correctly {(samples > 0 ? 100f * correct / samples : 0f):0}% of the time; " +
                      $"style {ai.Dbg.personality}; {ai.Dbg.waves} attack waves, last {ai.Dbg.wave}; " +
                      $"Mechs: AI {MechLine(1)}, opponent {MechLine(0)}; advice heeded {ai.Dbg.adviceHeeded}, ignored {ai.Dbg.adviceIgnored}, upgrades bought {ai.Dbg.upgradesBought}, wider roster trained {RosterTrained(ai)}, Armory research {ai.Dbg.researchBought}, waves while their Mech was away {ai.Dbg.mechWindows}, gathered on its Mech {ai.Dbg.stagedWithMech}; " +
                      $"AI Mech's time: {IntentShares()}; " +
                      $"their Mech's time: {Shares(theirIntent)}; " +
                      $"left at the end: AI {Left(1)}, opponent {Left(0)}; AI retreats {ai.Retreats}, waves at their Mech hurt {ai.Dbg.hurtWindows}, raids {ai.Dbg.raidSorties} ({ai.Dbg.sideRaidSorties} beside another plan), plans {PlanShares()}; " +
                      $"waves at a Mech it knew of: threshold {ai.Dbg.mechWavesBy[0]}, its Mech's call {ai.Dbg.mechWavesBy[1]}, theirs away {ai.Dbg.mechWavesBy[2]}, theirs hurt {ai.Dbg.mechWavesBy[3]}, broke {ai.Dbg.mechWavesBy[4]}; " +
                      $"their Mech alive {mechAliveT:0}s, believed gone {(mechAliveT > 0f ? 100f * mechForgottenT / mechAliveT : 0f):0}% of it, waves started meanwhile {wavesAtMech} ({wavesForgotten} believing it gone); " +
                      $"AI army peak {peakArmy:0} (supply up to {peakSupply}), at waves started while it knew of their Mech {(mechWavesKnown > 0 ? armyAtMechWaves / mechWavesKnown : 0f):0} on average, at the end {ArmyValue(1):0} against their {ArmyValue(0):0}; " +
                      $"{(massingFrom >= 0f ? $"massing from {massingFrom:0}s (last needed {massedNeed:0}), massed waves {ai.Dbg.massedWaves} ({ai.Dbg.stalledWaves} on a stalled army){(ai.Dbg.firstMassedAt >= 0f ? $" (first at {ai.Dbg.firstMassedAt:0}s)" : "")}" : "never massing")}, waves called off {ai.Dbg.wavesCalledOff}, beaten {ai.Dbg.wavesBeaten} ({ai.Dbg.spentRetreats} spent, {ai.Dbg.massedBeaten} massed), reinforced by {ai.Dbg.reinforcements} groups ({(ai.Dbg.reinforcements > 0 ? ai.Dbg.reinforcedValue / ai.Dbg.reinforcements : 0f):0} each), sweeps {ai.Dbg.sweeps} (longest {ai.Dbg.sweepMsMax:0.0} ms); " +
                      $"AI Diggers lost {diggersLost} ({diggersToMech} by their Mech: {toMechSeen} with it seen in the last 4 s, from {(diggersToMech > 0 ? toMechRange / diggersToMech : 0f):0} m on average, {toMechAtHome} within 40 m of its start, {toMechNearThem} within 60 m of theirs, {toMechByFoundry} within 25 m of a Foundry of its own; their Mech {ModeShares(toMechMode)}; mining {toMechDoing[0]}, carrying {toMechDoing[1]}, walking {toMechDoing[2]}, building {toMechDoing[3]}{BuiltShares()}, other {toMechDoing[4]}){(noDiggersAt >= 0f ? $", none left from {noDiggersAt:0}s" : "")}, moved off guns {ai.Dbg.diggersMoved}, cleared {ai.Dbg.diggersCleared}; " +
                      $"APM {ai.BudgetBySite()}; " +
                      $"ore: {OreLine()}; " +
                      $"guild{(World.GameWorld.LegacyGuild ? " (off: LegacyGuild)" : "")}: both sides' plans claimed {world.GuildClaims}, raised {world.GuildRaised}, struck for room {world.GuildStruck}, given up {world.GuildGaveUp}, workers cleared {world.GuildCleared}, seams changed {world.GuildMoved}, plans left AI {PlansLeft(1)} opponent {PlansLeft(0)}, AI stale plans struck {ai.Dbg.plansStruck}; " +
                      $"wounds: struck down {world.Wounded} of {world.Wounded + world.KilledOutright} soldiers' killing blows, mended {world.MendedBack}, bled out {world.BledOut}, finished {world.FinishedWounded}, " +
                      $"comrades' drags {world.DragsDone} of {world.AidsBegun}, celebrants tended {world.CelebrantTends} (enemy {world.CelebrantTendsEnemy}) brought in {world.CelebrantDragsDone} fell {world.CelebrantsFell}, hospitals standing {world.Hospitals.Count}; " +
                      $"morale: {MoraleLine()}");
            Debug.Log(line);
            gameLines.Add(line);   // the report file carries them: editor.sh shows 120 chars of the log's
            var m0 = world.morale[0];
            var m1 = world.morale[1];
            if (m0.deserted + m1.deserted > 0) moraleGames++;
            desertedAI += m1.deserted; desertedOpp += m0.deserted;
            crisesAI += m1.crises; crisesOpp += m0.crises;
            executed += m0.executed + m1.executed;

            game++;
            if (game >= firstGame + gamesPerKind) { game = firstGame; kind++; }
            if (kind >= (int)ScriptedOpponent.Kind.Count || (onlyKind >= 0 && kind != onlyKind)) { Report(); return; }
            Time.timeScale = 1f;
            SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
        }

        /// <summary>A side's site plans still pegged (GameWorld.Guild).</summary>
        int PlansLeft(int team)
        {
            int n = 0;
            foreach (var q in world.Plans) if (q.team == team) n++;
            return n;
        }

        /// <summary>Desertions this match (GameWorld.Morale): crises, soldiers who ran, and
        /// how many of them their own Mech went after and put down.</summary>
        /// <summary>What the ore as cover did (World/GameWorld.Ore.cs): strikes, bursts and chains, outcrops broken, ore lost,
        /// and the bursts' kills and harm on each side.</summary>
        string OreLine() =>
            $"struck {world.OreStrikes}, bursts {world.OreBursts} ({world.OreChains} set off by another), outcrops broken {world.OreBroken}, " +
            $"{world.OreChipped} ore lost to them; burst kills AI {world.OreBurstKills[1]} ({world.OreBurstWorkerKills[1]} workers), " +
            $"opponent {world.OreBurstKills[0]} ({world.OreBurstWorkerKills[0]} workers), harm {world.OreBurstHarm[1]:0}/{world.OreBurstHarm[0]:0}";

        string MoraleLine()
        {
            string Side(int t)
            {
                var M = world.morale[t];
                var b = boot != null ? boot.MechBrains[t] : null;
                return $"crises {M.crises}, deserted {M.deserted}" +
                       (M.unfitBreaks > 0 ? $", {M.unfitBreaks} roll(s) broke with nobody fit to run" : "") +
                       (M.deserted > 0 ? $" (at {M.lastEpisode:0}s; camp {M.campFromHome:0} m from base, {M.campClearance:0} m clear of its buildings; its Mech " +
                                         $"{(!M.mechAtBreak ? "not on the field" : M.mechLostAt >= M.lastEpisode ? $"on the field, fell {M.mechLostAt - M.lastEpisode:0} s later" : "on the field")}; " +
                                         $"{(M.desertersGoneAt >= M.lastEpisode ? $"all dead {M.desertersGoneAt - M.lastEpisode:0} s after" : $"{M.deserters.Count} alive at the end")})" : "") +
                       (b != null && b.LastVerdict.Length > 0 ? $", Mech {(b.Punishments > 0 ? "punished" : "spared")} them, {M.executed} put down" : "") +
                       $"; readings stopped at {M.GateLine()}";
            }
            return $"AI {Side(1)}; opponent {Side(0)}";
        }

        string MechLine(int team)
        {
            var F = world.factions[team];
            var m = world.MechOf(team);
            string bay = F.bay != null ? "bay up" : F.bayLost ? "bay lost" : F.bayPlaced ? "bay ?" : "no bay";
            string mech = m != null ? $"mech alive ({m.hp / m.MaxHp * 100f:0}%, {m.kills} kills)" : F.mechLost ? "mech lost" : F.mechDropped ? "mech ?" : "no mech";
            return $"{bay}, {mech}";
        }

        /// <summary>What a side still has at the end -- a side stands while it has structures or
        /// Diggers -- and what it mined: tells a match that ran out of ore, or one the winner
        /// could not finish, from a stand-off.</summary>
        string Left(int team)
        {
            int structures = 0, diggers = 0, remembered = 0;
            var kinds = new List<string>();
            var ai = boot.AI;
            foreach (var u in world.units)
            {
                if (u == null || u.dying || u.team != team) continue;
                if (u.def.building)
                {
                    structures++;
                    if (kinds.Count < 6) kinds.Add(u.def.displayName);
                    // The opponent's: does the AI still have it in mind? (a match that ran to the
                    // cap against a side with two structures left)
                    if (team == 0 && ai != null)
                        foreach (var r in ai.Perception.Enemies)
                            if (r.type == u.Type && (r.pos - u.pos).sqrMagnitude < 4f) { remembered++; break; }
                }
                else if (u.Type == StarForge.Sim.UnitType.Worker) diggers++;
            }
            string what = team == 0 && structures > 0 && structures <= 6 ? $" ({string.Join(", ", kinds)}; the AI remembers {remembered})" : "";
            return $"{structures} structures{what}, {diggers} Diggers, {world.factions[team].oreMined} ore mined";
        }

        /// <summary>This match's plans, by share of the time from 30 s on.</summary>
        string PlanShares()
        {
            float sum = 0f;
            foreach (var v in stratUse) sum += v;
            if (sum <= 0f) return "none";
            var parts = new List<string>();
            for (int i = 0; i < stratUse.Length; i++)
                if (stratUse[i] / sum >= 0.05f) parts.Add($"{AINames.Of((Strategy)i)} {100f * stratUse[i] / sum:0}%");
            return string.Join(", ", parts);
        }

        float ArmyValue(int team)
        {
            float v = 0f;
            foreach (var u in world.units)
                if (u != null && !u.dying && u.team == team && u.def.IsArmy && !u.deserted && !u.wounded) v += StarForge.Sim.Defs.ArmyValue(u.Type);
            return v;
        }

        static string Shares(float[] t)
        {
            float sum = 0f;
            foreach (var v in t) sum += v;
            if (sum <= 0f) return "not on the field";
            var parts = new List<string>();
            for (int i = 0; i < t.Length; i++)
                if (t[i] / sum >= 0.02f) parts.Add($"{((MechIntent)i).ToString().ToLowerInvariant()} {100f * t[i] / sum:0}%");
            return $"{sum:0}s, " + string.Join(", ", parts);
        }

        string IntentShares()
        {
            float sum = 0f;
            foreach (var v in mechIntent) sum += v;
            if (sum <= 0f) return "not on the field";
            var parts = new List<string>();
            for (int i = 0; i < mechIntent.Length; i++)
                if (mechIntent[i] / sum >= 0.02f) parts.Add($"{((MechIntent)i).ToString().ToLowerInvariant()} {100f * mechIntent[i] / sum:0}%");
            var reasons = new List<KeyValuePair<string, float>>(mechReason);
            reasons.Sort((a, b) => b.Value.CompareTo(a.Value));
            var why = new List<string>();
            for (int i = 0; i < reasons.Count && i < 6; i++) why.Add($"\"{reasons[i].Key}\" {100f * reasons[i].Value / sum:0}%");
            return $"{sum:0}s, " + string.Join(", ", parts) + "; doing: " + string.Join(", ", why);
        }

        static void RestoreUserSettings()
        {
            EvalDifficulty = AIDifficulty.Commander;   // a run at another level is asked for each time
            if (auditMask != 0) { auditMask = 0; SetAuditSwitches(0); }   // a held A/B ends with its run
            if (!userSaved) return;
            userSaved = false;
            MatchSettings.aiMemory = userMemory || !MatchSettings.debugAI;   // players cannot turn it off (a trial may have)
            MatchSettings.fixedSeed = userFixedSeed;
            MatchSettings.difficulty = userDifficulty;
            MatchSettings.seed = userSeed;
            MatchSettings.spectate = userSpectate;
            QualitySettings.vSyncCount = userVSync;   // the run turns vsync off; Editor play after it ran AdaptiveResolution's vsync-off rule
        }

#if UNITY_EDITOR
        /// <summary>Statics survive play sessions (domain reload off): a run stopped part-way left
        /// <c>active</c> on, and the next Play -- the user's own -- took the run up again at 8x, its
        /// own side scripted. A run that is wanted comes in through the prefs and starts afresh.</summary>
        [UnityEditor.InitializeOnEnterPlayMode]
        static void ClearOnPlay()
        {
            if (!active) return;
            active = false;
            RestoreUserSettings();
        }
#endif

        /// <summary>The A/B holds a run played under, for its header and start line.</summary>
        static string HoldNames(bool fog, bool guild) =>
            (fog ? ", fog fire, bracing and recon fire OFF (HoldFogLegacy)" : "") + (guild ? ", Diggers under orders (HoldGuildLegacy)" : "");

        static void Report()
        {
            string holds = HoldNames(HoldFogLegacy, HoldGuildLegacy);
            HoldFogLegacy = false;
            HoldGuildLegacy = false;
            active = false;
            reportMask = auditMask;
            RestoreUserSettings();
            Time.timeScale = 1f;
            var sb = new StringBuilder();
            sb.AppendLine($"Adaptive AI evaluation — {gamesPerKind} games per opponent, {maxSeconds:0}s cap{(reportMask != 0 ? $", audit switches held on: {AuditSwitchNames(reportMask)}" : "")}{holds}");
            sb.AppendLine("opponent    wins   avg len  belief acc  1st ident  APM avg/peak  switches  top plans / read as");
            int totalWins = 0, totalGames = 0;
            for (int k = 0; k < stats.Length; k++)
            {
                var s = stats[k];
                if (s.games == 0) continue;
                totalWins += s.wins;
                totalGames += s.games;
                int a = 0, b = -1;   // b: the runner-up, if any other plan was used at all
                for (int i = 0; i < s.stratUse.Length; i++) if (s.stratUse[i] > s.stratUse[a]) a = i;
                for (int i = 0; i < s.stratUse.Length; i++) if (i != a && s.stratUse[i] > 0f && (b < 0 || s.stratUse[i] > s.stratUse[b])) b = i;
                float labels = 0f;
                foreach (var v in s.labelUse) labels += v;
                var read = new List<string>();
                for (int i = 0; i < s.labelUse.Length; i++)
                    if (labels > 0f && s.labelUse[i] / labels >= 0.1f)
                        read.Add($"{AINames.Of((PlayerStrat)i)} {100f * s.labelUse[i] / labels:0}%");
                sb.AppendLine(
                    $"{(ScriptedOpponent.Kind)k,-10}  {s.wins}/{s.games,-3}  {s.length / s.games,6:0}s  {100f * s.beliefAcc / s.games,8:0}%  " +
                    $"{(s.identN > 0 ? s.firstIdent / s.identN : -1f),7:0}s   {s.apm / s.games,4:0}/{s.peakApm,-4:0}      {s.switches / s.games,5:0.0}   " +
                    $"{AINames.Of((Strategy)a)}{(b >= 0 ? ", " + AINames.Of((Strategy)b) : "")} / {string.Join(", ", read)}");
                sb.AppendLine($"            actions {s.actions / s.games} per game, {s.denied / s.games} refused by the APM cap " +
                              $"({100.0 * s.denied / System.Math.Max(1L, s.actions + s.denied):0}% of intents); " +
                              $"force come onto its half (each unit once, fading over 90 s): mean {s.flow / s.games:0}, peak {s.flowPeak / s.games:0}");
            }
            sb.AppendLine($"morale: desertion in {moraleGames} of {totalGames} matches; soldiers deserted AI {desertedAI}, opponent {desertedOpp}; " +
                          $"crises AI {crisesAI}, opponent {crisesOpp}; put down by their own Mech {executed}");
            sb.AppendLine($"overall: {totalWins}/{totalGames} wins ({100f * totalWins / Mathf.Max(1, totalGames):0}%)  " +
                          $"wall time {Time.realtimeSinceStartup - wallStart:0}s");
            string text = sb.ToString();
            Debug.Log("[AIEval]\n" + text);
            try { File.WriteAllText(Path.Combine(Application.persistentDataPath, "starforge_ai_eval.txt"), text + "per game:\n" + string.Join("\n", gameLines) + "\n"); }
            catch { /* the console copy is enough */ }
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#endif
        }

        void OnDestroy()
        {
            if (world != null) world.Ticked -= OnTick;
            if (boot != null) boot.MatchStarted -= OnMatchStarted;
        }
    }
}
