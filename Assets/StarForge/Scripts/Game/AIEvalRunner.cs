// AIEvalRunner.cs — plays the adaptive AI against the four scripted archetypes
// in the real scene (NavMesh, fog, the full command API) and reports win rate,
// how often and how quickly it identifies the opponent, what it chose to do
// about it, and its APM. The Unity counterpart of the original's `make aieval`.
//
// Start it from StarForge > Evaluate AI, or in a built player with
// `-sfeval quick|full -sfevalout <absolute path>` (it quits when the report is
// written: exit 0, 1 if the report could not be written, 2 for a bad flag). It
// runs with rendering cut to the minimum and the game clock accelerated,
// reloading the scene between matches.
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
    public sealed partial class AIEvalRunner : MonoBehaviour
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

        /// <summary>What a Quick and a Full are (AIEvalMenu and the player's -sfeval alike).</summary>
        public const int QuickGames = 1, FullGames = 5;
        public const float QuickCap = 720f, FullCap = 900f;

        /// <summary>The run's clock: 8x, and every frame exactly one world step of the world's own 0.1 s clamp
        /// (Time.captureDeltaTime, the user's card 2026-12-03), so world and NavMesh agents step alike however long a
        /// frame takes (before, the world clamped to 0.1 while the agents stepped the scaled frame time, ~0.11).
        /// What otherwise lands on the wall clock is put on the step with it (GameWorld.Repeatable: the influence
        /// readback, NavMesh rebuilds, the islands' spacing), so one seed and one build play one game.</summary>
        public const float Speed = 8f, Step = 0.1f;

        /// <summary>The pin's A/B: every game of the next run on the frame clock again, as every run before
        /// 2026-12-03; cleared when the run reports, by ClearRequest, by a plain Quick or Full and at play stop.</summary>
        public static bool HoldUnpinned;
        static bool pinSet;

        // A built player's run (-sfeval quick|full -sfevalout <absolute path>): games and cap from the flag, never
        // PlayerPrefs, which the player shares with the user's own game: a run must not read, clear or save them.
        // Parsed once; MapRuntime (order -1000) asks Pending before this runner's Awake.
        static int argGames = -1;   // -1 not parsed yet, 0 no -sfeval
        static float argSeconds;
        static string argOut, argError;
        // -sfevalloose field,nav,islands: those inputs left on the wall clock (repeatability's ablation);
        // -sfevaldetail <step>: the trace's per-unit window starts there (default 0) in every game.
        static int argLoose, argDetail;
        static bool argProbe;   // -sfevaldetail given: the window also prints the NavMesh and each agent's path state (costly)
        static bool argTaken;       // the flag's run has started: Pending goes by active from then on

        /// <summary>A built player started with -sfeval (never the Editor: its command line is Unity's own).</summary>
        public static bool FromArgs
        {
            get
            {
                if (argGames < 0)
                {
                    argGames = 0;
                    if (!Application.isEditor) ParseArgs(System.Environment.GetCommandLineArgs());
                }
                return argGames > 0 || argError != null;
            }
        }

        static void ParseArgs(string[] args)
        {
            if (System.Array.IndexOf(args, "-sfevaldrawn") >= 0) Undrawn.Keep = true;   // the A/B: the display left on; a league game's too
            // One self-play league game (AIEvalRunner.League.cs): its own flags, the same pin, isolation and quit.
            if (System.Array.IndexOf(args, "-sfleague") >= 0) { ParseLeague(args); return; }
            int i = System.Array.IndexOf(args, "-sfeval");
            if (i < 0)
            {
                // A normal game started with only the out flag would never end (no run, no quit).
                if (System.Array.IndexOf(args, "-sfevalout") >= 0) argError = "-sfevalout without -sfeval";
                return;
            }
            string what = i + 1 < args.Length ? args[i + 1] : "";
            if (what == "quick") { argGames = QuickGames; argSeconds = QuickCap; }
            else if (what == "full") { argGames = FullGames; argSeconds = FullCap; }
            else { argError = $"-sfeval wants quick or full, not '{what}'"; return; }
            int o = System.Array.IndexOf(args, "-sfevalout");
            argOut = o >= 0 && o + 1 < args.Length ? args[o + 1] : null;
            // The default report path is the Editor's too (editor.sh eval ends its wait on that file's mtime).
            if (string.IsNullOrEmpty(argOut) || !Path.IsPathFullyQualified(argOut))   // not C:foo or \foo
                argError = "-sfevalout wants an absolute path (the default report is the Editor's)";
            int l = System.Array.IndexOf(args, "-sfevalloose");
            if (l >= 0)
                foreach (var w in (l + 1 < args.Length ? args[l + 1] : "").Split(','))
                {
                    if (w == "field") argLoose |= GameWorld.RepeatField;
                    else if (w == "nav") argLoose |= GameWorld.RepeatNav;
                    else if (w == "islands") argLoose |= GameWorld.RepeatIslands;
                    else argError = $"-sfevalloose wants field, nav and/or islands, not '{w}'";
                }
            int d = System.Array.IndexOf(args, "-sfevaldetail");
            if (d >= 0 && (d + 1 >= args.Length || !int.TryParse(args[d + 1], out argDetail) || argDetail < 0))
                argError = "-sfevaldetail wants a step number";
            argProbe = d >= 0;
            argResume = System.Array.IndexOf(args, "-sfevalresume") >= 0;   // AIEvalRunner.Journal.cs
        }

        /// <summary>A run asked for through the prefs within the last three minutes (no side effect).</summary>
        static bool FreshRequest() =>
            PlayerPrefs.GetInt(PrefGames, 0) > 0 && long.TryParse(PlayerPrefs.GetString(PrefGamesAt, ""), out long at) &&
            System.Math.Abs((System.DateTime.UtcNow - new System.DateTime(at, System.DateTimeKind.Utc)).TotalSeconds) <= 180.0;

        static bool Requested()
        {
            if (FromArgs) return argError == null && !argTaken;
            // A built player runs only from -sfeval: its PlayerPrefs are the user's game's, and a key found there
            // made a plain launch an 8x evaluation that overwrote the Editor's default report.
            if (!Application.isEditor) return false;
            if (PlayerPrefs.GetInt(PrefGames, 0) <= 0) return false;
            if (FreshRequest()) return true;
            Debug.LogWarning("[AIEval] dropped an evaluation request older than three minutes (its play mode never started)");
            ClearRequest();
            return false;
        }

        /// <summary>Every key a run is asked for with.</summary>
        public static void ClearRequest()
        {
            if (Application.isEditor)   // a player's prefs are the user's game's: never written by the runner
            {
                foreach (var k in new[] { PrefGames, PrefGamesAt, PrefOnly, PrefFirst, PrefLegacy, PrefLegacyAt, PrefResume, PrefJournal })
                    PlayerPrefs.DeleteKey(k);
                PlayerPrefs.Save();
            }
            HoldFogLegacy = false;   // the A/B holds go with the request they were set for
            HoldGuildLegacy = false;
            HoldGuildMechLegacy = false;
            HoldRubbleLegacy = false;
            HoldGuildProbe = false;
            HoldPetitionLegacy = false;
            HoldUnpinned = false;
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
        static readonly List<string> sumLines = new List<string>();
        static float gameSeconds;   // match time over the run, for the clock line
        static string capSeen;      // a game that started with frames capped (vsync or a target): the run was slower than it could be
        static string inflBackend;  // the AI's influence backend, and its longest field in ms: 0 with a GPU backend = no readback ever landed (the CPU field stood in)
        static float inflMs;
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
        /// <summary>Held for one run (`GuildTrials.MacroMechOld`): the guild's first answer to their Mech (`LegacyGuildMech`).</summary>
        public static bool HoldGuildMechLegacy;
        /// <summary>Held for one run (`FireDebrisTrials.EvalOldRubble`): falling building chunks hurt no one (`LegacyRubble`, backlog 50;
        /// the player's arm is `-sfoldrubble`).</summary>
        public static bool HoldRubbleLegacy;
        /// <summary>Held for one run (`PetitionTrials.EvalOld`): the staff never petitions its knight (`Commander.LegacyPetition`, backlog 52).</summary>
        public static bool HoldPetitionLegacy;
        /// <summary>Held for one run (`GuildTrials.MacroProbe`, debug only): each AI worker lost near their Mech is
        /// written to its game's line with what its guild knew (`GameWorld.GuildMechProbe`).</summary>
        public static bool HoldGuildProbe;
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
            if (FromArgs && argError != null)
            {
                Debug.LogError("[AIEval] " + argError);
                enabled = false;
                Application.Quit(2);
                return;
            }
            if (!active && Requested())
            {
                active = true;
                userSaved = true;
                userSpectate = MatchSettings.spectate;
                userVSync = QualitySettings.vSyncCount;
                gameLines.Clear();
                sumLines.Clear();
                gameSeconds = 0f;
                capSeen = null;
                inflBackend = null; inflMs = 0f;
                userMemory = MatchSettings.aiMemory;
                userFixedSeed = MatchSettings.fixedSeed;
                userDifficulty = MatchSettings.difficulty;
                userSeed = MatchSettings.seed;
                bool resume, journalled;
                if (FromArgs)
                {
                    argTaken = true;   // no PlayerPrefs on this path (see argGames)
                    gamesPerKind = argGames;
                    maxSeconds = argSeconds;
                    onlyKind = -1;
                    firstGame = 0;
                    auditMask = 0;
                    resume = argResume;
                    journalled = true;   // player_eval.py's run folder is the run's own
                }
                else
                {
                    resume = PlayerPrefs.GetInt(PrefResume, 0) == 1;
                    journalled = PlayerPrefs.GetInt(PrefJournal, 0) == 1;   // a plain Quick/Full/QuickUnpinned/Resume, never a trial's run
                    PlayerPrefs.DeleteKey(PrefResume);
                    PlayerPrefs.DeleteKey(PrefJournal);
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
                }
                kind = onlyKind >= 0 ? onlyKind : 0;
                game = firstGame;
                stats = new KindStats[(int)ScriptedOpponent.Kind.Count];
                for (int i = 0; i < stats.Length; i++) stats[i] = new KindStats();
                wallStart = Time.realtimeSinceStartup;
                moraleGames = desertedAI = desertedOpp = crisesAI = crisesOpp = executed = 0;
                InfluenceComputeBackend.ResetDelays();
                GameWorld.NavRebuildsNow = GameWorld.NavRebuildsStarted = 0;
                GameWorld.NavRebuildNowMsMax = 0f;
                islandBuilds = 0;
                displayOff = int.MaxValue; displayGames = 0;
                trace = new StringBuilder();
                trace.Append("trace: every world step's sum, exact (units' ids, types, sides, position and hp bits, orders; ore), " +
                             $"and each unit's own over steps {argDetail}-{argDetail + DetailSteps - 1} of every game (id:sum:x,z:order; asked for with -sfevaldetail also :agent, " +
                             "its path pending, status, corners, steering target, desired and actual velocity, and nm= the NavMesh's triangulation); " +
                             "wall-clock work as it landed (c=: the match time's and the step's float bits; nav: a NavMesh rebuild started, now: done in " +
                             "its step; isl: islands built; fw: field waited for; fl: field landed; fh=: every influence field built so far, chained)" +
                             $"{StepName(HoldUnpinned)}{DisplayName()}, {(Application.isEditor ? "Editor" : "player build " + Application.buildGUID)}\n");
                // Every finished game goes into a journal beside the report; a resume request takes the run up at the
                // first game the journal lacks (AIEvalRunner.Journal.cs).
                // A league game is one game, and a trial's run (AIEvalMenu.Run from a trial) sets statics no journal can carry:
                // neither keeps a journal nor touches the one a stopped plain run left.
                string refused = league || !journalled ? NoJournal() : resume ? ResumeJournal() : FreshJournal();
                if (refused != null)
                {
                    Debug.LogError("[AIEval] resume refused: " + refused);
                    active = false;
                    RestoreUserSettings();
                    enabled = false;
#if UNITY_EDITOR
                    UnityEditor.EditorApplication.isPlaying = false;
#else
                    Application.Quit(ResumeRefusedExit);
#endif
                    return;
                }
                if (resumedGames > 0) Debug.Log($"[AIEval] resumed: {resumedGames} games from the journal, on at {(ScriptedOpponent.Kind)kind} game {game + 1}");
                Debug.Log($"[AIEval] {gamesPerKind} games per opponent, {maxSeconds:0}s cap{(auditMask != 0 ? $", audit switches held on: {AuditSwitchNames(auditMask)}" : "")}{HoldNames(HoldFogLegacy, HoldGuildLegacy)}{StepName(HoldUnpinned)}{DisplayName()}");
                if (HoldPetitionLegacy) Debug.Log("[AIEval] held for this run: the staff never petitions its knight (HoldPetitionLegacy)");
            }
            if (!active) { Unpin(); enabled = false; return; }   // a pin set at play entry for a request gone meanwhile

            // The pin, set before any world tick of the game (and before the first scene of a run: PinFromArgs,
            // ClearOnPlay) and kept through the scene reloads between games (Finish leaves it on); cleared by Unpin
            // when the run ends, is cut short or play stops.
            if (HoldUnpinned) { Unpin(); GameWorld.Repeatable = 0; }
            else Pin();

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
            Commander.LegacyLance = false;
            Commander.LegacyDiggerSafety = false;
            Commander.LegacyWayHome = false;
            SetAuditSwitches(auditMask);   // the audit's switches: off, or held on for this run's A/B
            World.GameWorld.LegacyBreakPick = false;   // the morale trials' A/B switch
            World.Unit.LegacyFogFire = HoldFogLegacy;  // fire into the fog, defence positions (2026-11-25); held on only for their A/B
            World.Unit.LegacyBrace = HoldFogLegacy;
            Commander.LegacyReconFire = HoldFogLegacy;
            World.GameWorld.LegacyGuild = HoldGuildLegacy;   // Diggers answer to the guild; held off only for its A/B
            World.GameWorld.LegacyGuildMech = HoldGuildMechLegacy;   // its answer to their Mech; held on only for its A/B (GuildTrials.MacroMechOld)
            World.GameWorld.LegacyRubble = HoldRubbleLegacy || World.GameWorld.OldRubbleFlag;   // falling building chunks hurt (backlog 50); held on only for its A/B
            Commander.LegacyPetition = HoldPetitionLegacy;   // the staff petitions its knight (backlog 52); held off only for its A/B
            EvalOverrides.Clear();   // the league's sides and doctrine variants: set only for a league game, below
            World.WingCreed.Clear();   // the wings' doctrines: StartMatch sets it again, on only for a league game given wings
            MatchSettings.skipMenu = true;
            MatchSettings.spectate = false;
            MatchSettings.aiMemory = false;          // every match starts from doctrine
            MatchSettings.difficulty = EvalDifficulty;
            MatchSettings.seed = 1000u + (uint)(game * 37);
            if (league) LeagueSetup();
            MatchSettings.fixedSeed = true;
            QualitySettings.vSyncCount = 0;
            Application.targetFrameRate = -1;
        }

        void Start()
        {
            if (resumeDone) { resumeDone = false; Report(); return; }   // every game was in the journal: only the report was missing
            world = FindAnyObjectByType<GameWorld>();
            boot = FindAnyObjectByType<GameBootstrap>();
            Application.targetFrameRate = -1;   // GameBootstrap.Awake capped it at 60
            QualitySettings.vSyncCount = 0;     // and turned vsync on for a test-flag player (DisplaySettings.Vsync)
            foreach (var cam in FindObjectsByType<Camera>()) cam.cullingMask = 0;
            boot.MatchStarted += OnMatchStarted;
            if (boot.State == MatchState.Playing) OnMatchStarted();
        }

        void OnMatchStarted()
        {
            if (league)
            {
                LeagueStarted();
                world.Ticked += OnLeagueTick;
            }
            else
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
            }
            trace.Append($"game vs {(ScriptedOpponent.Kind)kind} {game + 1} seed {MatchSettings.seed}\n");
            step = 0;
            seenNav = GameWorld.NavRebuildsStarted; seenNow = GameWorld.NavRebuildsNow;
            seenIslands = world.Islands != null ? world.Islands.Builds : 0;
            seenWaits = InfluenceComputeBackend.Waits; seenLandings = InfluenceComputeBackend.Landings;
            InfluenceMap.FieldPrint = 2166136261u; InfluenceMap.FieldPrints = seenFields = 0;
            // The world clamps each step to 0.1 s, so a high time scale buys speed
            // without coarsening the simulation beyond what it already tolerates.
            Time.timeScale = Speed;
            // A capped frame rate only slows the run (pinned) or coarsens it (unpinned): say so in the report.
            if (QualitySettings.vSyncCount != 0 || Application.targetFrameRate > 0)
                capSeen = $"vsync {QualitySettings.vSyncCount}, target {Application.targetFrameRate}";
        }

        /// <summary>What nobody watches goes off at the match's first tick, when every Start of the scene is over.
        /// Pinned runs only: on the frame clock a shorter frame is another step.</summary>
        void SwitchDisplayOff()
        {
            if (displayDone) return;
            displayDone = true;
            displayGames++;
            displayOff = Mathf.Min(displayOff, HoldUnpinned ? 0 : Undrawn.Apply());
        }
        bool displayDone;
        static int displayOff, displayGames;   // the fewest parts switched off in a game, and the games it was done in, this segment

        static string DisplayName() => HoldUnpinned ? ", display on" : Undrawn.Name;

        void OnTick(float dt)
        {
            SwitchDisplayOff();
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
            inflBackend = ai.Dbg.backend;
            if (ai.Dbg.influenceMs > inflMs) inflMs = ai.Dbg.influenceMs;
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
            if (HoldGuildProbe)
            {
                var m0 = world.MechOf(0);
                if (m0 != null)
                    foreach (var u in world.units)
                        if (Unit.Live(u) && u.team == 1 && u.Guild && (u.pos - m0.pos).sqrMagnitude < 60f * 60f) lastProbe[u] = world.GuildMechProbe(u, m0);
            }

            if (world.time >= nextSum)
            {
                nextSum += SumEvery;
                sums.Append(' ').Append(Mathf.RoundToInt(world.time)).Append(':').Append(WorldSum().ToString("x8"));
            }
            TraceStep(dt);

            if (world.winner >= 0 || world.time >= maxSeconds) Finish();
        }

        // The per-step trace (written beside the report as <report>.trace.txt): the first step at which two runs'
        // sums differ is where they parted, the units' own sums say who moved first, and the marks say what landed
        // on the wall clock round it. Exact bits, not the checksums' 0.1 m: a run is repeatable or it is not.
        const int DetailSteps = 150;
        static StringBuilder trace = new StringBuilder();   // replaced, not cleared: Clear on a big chunked builder keeps a copy its size
        static int islandBuilds;
        int step, seenNav, seenNow, seenIslands, seenWaits, seenLandings, seenFields;
        static readonly Vector3[] corners = new Vector3[32];

        /// <summary>The probe (detail window only): each agent's path state as the crowd holds it, exact, in parts:
        /// pending (P/-), status, corner count, then 16-bit sums of the corners, the steering target, the desired and
        /// the actual velocity, so the first part to differ names the stage.</summary>
        static string AgentPrint(UnityEngine.AI.NavMeshAgent a)
        {
            int n = a.hasPath ? a.path.GetCornersNonAlloc(corners) : 0;
            uint c = 2166136261u;
            for (int i = 0; i < n; i++) c = Bits(Bits(c, corners[i].x), corners[i].z);
            uint s = Bits(Bits(2166136261u, a.steeringTarget.x), a.steeringTarget.z);
            uint d = Bits(Bits(2166136261u, a.desiredVelocity.x), a.desiredVelocity.z);
            uint v = Bits(Bits(2166136261u, a.velocity.x), a.velocity.z);
            return $"{(a.pathPending ? 'P' : '-')}{(int)a.pathStatus}n{n}c{c & 0xFFFF:x4}s{s & 0xFFFF:x4}d{d & 0xFFFF:x4}v{v & 0xFFFF:x4}";
        }

        /// <summary>The probe: the whole NavMesh as Detour holds it now (carving included), exact.</summary>
        static uint NavPrint()
        {
            var tri = UnityEngine.AI.NavMesh.CalculateTriangulation();
            uint h = Fnv(Fnv(2166136261u, tri.vertices.Length), tri.indices.Length);
            foreach (var v in tri.vertices) h = Bits(Bits(Bits(h, v.x), v.y), v.z);
            foreach (int i in tri.indices) h = Fnv(h, i);
            foreach (int a in tri.areas) h = Fnv(h, a);
            return h;
        }

        static uint Bits(uint h, float f) => Fnv(h, System.BitConverter.SingleToInt32Bits(f));

        void TraceStep(float dt)
        {
            bool detail = step >= argDetail && step < argDetail + DetailSteps;
            var inv = System.Globalization.CultureInfo.InvariantCulture;
            trace.Append('s').Append(step).Append(' ');
            int hashAt = trace.Length;
            trace.Append("00000000");
            // The clock first: a step taken at another length (the first frame's, a frame off the pin) parts it at once.
            int tBits = System.BitConverter.SingleToInt32Bits(world.time), dtBits = System.BitConverter.SingleToInt32Bits(dt);
            uint h = Fnv(Fnv(2166136261u, tBits), dtBits);
            foreach (var u in world.units)
            {
                if (u == null || u.dying) continue;
                uint uh = Fnv(2166136261u, u.id);
                uh = Fnv(uh, (int)u.Type);
                uh = Fnv(uh, SumTeam(u));
                uh = Fnv(uh, System.BitConverter.SingleToInt32Bits(u.pos.x));
                uh = Fnv(uh, System.BitConverter.SingleToInt32Bits(u.pos.y));
                uh = Fnv(uh, System.BitConverter.SingleToInt32Bits(u.hp));
                uh = Fnv(uh, (int)u.order);
                h = Fnv(h, (int)uh);
                if (detail) trace.Append(' ').Append(u.id).Append(':').Append(uh.ToString("x8")).Append(':')
                                 .Append(u.pos.x.ToString("0.000", inv)).Append(',').Append(u.pos.y.ToString("0.000", inv)).Append(':').Append((int)u.order);
                if (detail && argProbe)
                    trace.Append(':').Append(u.agent != null && u.agent.isActiveAndEnabled && u.agent.isOnNavMesh ? AgentPrint(u.agent) : "-");
            }
            for (int t = 0; t < world.factions.Length; t++) h = Fnv(h, world.factions[t].ore);
            string hex = h.ToString("x8");
            for (int i = 0; i < 8; i++) trace[hashAt + i] = hex[i];
            trace.Append(" c=").Append(tBits.ToString("x8")).Append('/').Append(dtBits.ToString("x8"));
            int islands = world.Islands != null ? world.Islands.Builds : 0;
            if (GameWorld.NavRebuildsStarted != seenNav) trace.Append(GameWorld.NavRebuildsNow != seenNow ? " now" : " nav");
            if (islands != seenIslands) trace.Append(" isl");
            if (InfluenceComputeBackend.Waits != seenWaits) trace.Append(" fw");
            if (InfluenceComputeBackend.Landings != seenLandings) trace.Append(" fl");
            if (InfluenceMap.FieldPrints != seenFields) trace.Append(" fh=").Append(InfluenceMap.FieldPrint.ToString("x8"));
            if (detail && argProbe) trace.Append(" nm=").Append(NavPrint().ToString("x8"));
            seenFields = InfluenceMap.FieldPrints;
            trace.Append('\n');
            islandBuilds += islands - seenIslands;
            seenNav = GameWorld.NavRebuildsStarted; seenNow = GameWorld.NavRebuildsNow; seenIslands = islands;
            seenWaits = InfluenceComputeBackend.Waits; seenLandings = InfluenceComputeBackend.Landings;
            step++;
        }

        // The world's checksum every 10 s of match time (B4 of the headless-eval plan): the first mark at which two
        // runs' sums differ is where their games parted, which win counts alone cannot show.
        const float SumEvery = 10f;
        float nextSum = SumEvery;
        readonly StringBuilder sums = new StringBuilder();

        /// <summary>A neutral counts as 2 in the sums, as it did before there could be four sides: runs of either build compare.</summary>
        static int SumTeam(Unit u) => u.team == GameWorld.Neutral ? 2 : u.team;

        /// <summary>FNV-1a over each standing unit's id, type, side, position to 0.1 m and hp, then both sides' ore.</summary>
        uint WorldSum()
        {
            uint h = 2166136261u;
            foreach (var u in world.units)
            {
                if (u == null || u.dying) continue;
                h = Fnv(h, u.id);
                h = Fnv(h, (int)u.Type);
                h = Fnv(h, SumTeam(u));
                h = Fnv(h, Mathf.RoundToInt(u.pos.x * 10f));
                h = Fnv(h, Mathf.RoundToInt(u.pos.y * 10f));
                h = Fnv(h, Mathf.RoundToInt(u.hp));
            }
            for (int t = 0; t < world.factions.Length; t++) h = Fnv(h, world.factions[t].ore);
            return h;
        }

        static uint Fnv(uint h, int v)
        {
            unchecked
            {
                for (int b = 0; b < 4; b++, v >>= 8) h = (h ^ (uint)(v & 0xFF)) * 16777619u;
            }
            return h;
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
                if (HoldGuildProbe && probeLines.Count < 30 && lastProbe.TryGetValue(e.unit, out var pr)) probeLines.Add($"{world.time:0}s {pr}");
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
        readonly Dictionary<Unit, string> lastProbe = new Dictionary<Unit, string>();
        readonly List<string> probeLines = new List<string>();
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
            // What the run's table adds up, as one record: journalled, so a resumed run adds it up the same way.
            var rec = new GameRecord
            {
                kind = kind, game = game, won = world.Won(1), length = world.time,
                beliefAcc = samples > 0 ? (float)correct / samples : 0f,
                flow = samples > 0 ? flowSum / samples : 0f, flowPeak = flowPeak, firstCorrect = firstCorrect,
                apm = apmN > 0 ? apmSum / apmN : 0f, peakApm = peakApm, switches = ai.Dbg.switches,
                actions = ai.Dbg.actions, denied = ai.Dbg.denied,
                stratUse = (float[])stratUse.Clone(), labelUse = (float[])labelUse.Clone(),
            };

            string line = ($"[AIEval] vs {(ScriptedOpponent.Kind)kind} game {game + 1}: " +
                      $"{(world.Won(1) ? "AI won" : world.Won(0) ? "AI lost" : world.Drawn ? "draw" : "time cap")} at {world.time:0}s, " +
                      $"combat: {world.ShotsFired} rounds, {world.ShotsHit} struck, {world.SquadsMade[0] + world.SquadsMade[1]} squads formed, reports {world.ReportsMade[0]} and {world.ReportsMade[1]}, heard: fall back {world.SquadFallBacksHeard}, air {world.SquadAirCallsHeard}; " +
                      $"friendly fire: rounds struck friends {world.FriendRoundHits} ({world.FriendRoundKills} killed), held {world.RoundsHeldForFriends} looks, " +
                      $"crashes {world.CrashesLanded} struck {world.CrashHits} ({world.CrashFriendHits} friends, {world.CrashKills} killed), Mech shots over friends {world.MechShotsOverFriends}, friends hit {world.MechFriendHits}; " +
                      $"AI airfield passes wanted {ai.Dbg.airfieldWanted}, raised {ai.Dbg.airfieldRaised}, no spot {ai.Dbg.airfieldNoSpot}; " +
                      $"read correctly {(samples > 0 ? 100f * correct / samples : 0f):0}% of the time; " +
                      $"style {ai.Dbg.personality}; {ai.Dbg.waves} attack waves, last {ai.Dbg.wave}; " +
                      $"Mechs: AI {MechLine(1)}, opponent {MechLine(0)}; advice heeded {ai.Dbg.adviceHeeded}, ignored {ai.Dbg.adviceIgnored}, upgrades bought {ai.Dbg.upgradesBought}, wider roster trained {RosterTrained(ai)}, Armory research {ai.Dbg.researchBought}, waves while their Mech was away {ai.Dbg.mechWindows}, gathered on its Mech {ai.Dbg.stagedWithMech}; " +
                      $"AI Mech's time: {IntentShares()}; " +
                      $"petitions to its knight: {ai.PetitionLine()}; " +
                      $"their Mech's time: {Shares(theirIntent)}; " +
                      $"left at the end: AI {Left(1)}, opponent {Left(0)}; AI retreats {ai.Retreats}, waves at their Mech hurt {ai.Dbg.hurtWindows}, raids {ai.Dbg.raidSorties} ({ai.Dbg.sideRaidSorties} beside another plan), plans {PlanShares()}; " +
                      $"waves at a Mech it knew of: threshold {ai.Dbg.mechWavesBy[0]}, its Mech's call {ai.Dbg.mechWavesBy[1]}, theirs away {ai.Dbg.mechWavesBy[2]}, theirs hurt {ai.Dbg.mechWavesBy[3]}, broke {ai.Dbg.mechWavesBy[4]}; " +
                      $"their Mech alive {mechAliveT:0}s, believed gone {(mechAliveT > 0f ? 100f * mechForgottenT / mechAliveT : 0f):0}% of it, waves started meanwhile {wavesAtMech} ({wavesForgotten} believing it gone); " +
                      $"AI army peak {peakArmy:0} (supply up to {peakSupply}), at waves started while it knew of their Mech {(mechWavesKnown > 0 ? armyAtMechWaves / mechWavesKnown : 0f):0} on average, at the end {ArmyValue(1):0} against their {ArmyValue(0):0}; " +
                      $"{(massingFrom >= 0f ? $"massing from {massingFrom:0}s (last needed {massedNeed:0}), massed waves {ai.Dbg.massedWaves} ({ai.Dbg.stalledWaves} on a stalled army){(ai.Dbg.firstMassedAt >= 0f ? $" (first at {ai.Dbg.firstMassedAt:0}s)" : "")}" : "never massing")}, waves called off {ai.Dbg.wavesCalledOff}, beaten {ai.Dbg.wavesBeaten} ({ai.Dbg.spentRetreats} spent, {ai.Dbg.massedBeaten} massed), reinforced by {ai.Dbg.reinforcements} groups ({(ai.Dbg.reinforcements > 0 ? ai.Dbg.reinforcedValue / ai.Dbg.reinforcements : 0f):0} each), sweeps {ai.Dbg.sweeps} (longest {ai.Dbg.sweepMsMax:0.0} ms); " +
                      $"AI Diggers lost {diggersLost} ({diggersToMech} by their Mech: {toMechSeen} with it seen in the last 4 s, from {(diggersToMech > 0 ? toMechRange / diggersToMech : 0f):0} m on average, {toMechAtHome} within 40 m of its start, {toMechNearThem} within 60 m of theirs, {toMechByFoundry} within 25 m of a Foundry of its own; their Mech {ModeShares(toMechMode)}; mining {toMechDoing[0]}, carrying {toMechDoing[1]}, walking {toMechDoing[2]}, building {toMechDoing[3]}{BuiltShares()}, other {toMechDoing[4]}){(noDiggersAt >= 0f ? $", none left from {noDiggersAt:0}s" : "")}, moved off guns {ai.Dbg.diggersMoved}, cleared {ai.Dbg.diggersCleared}; " +
                      (probeLines.Count > 0 ? $"guild probe ({probeLines.Count}): {string.Join(" | ", probeLines)}; " : "") +
                      $"APM {ai.BudgetBySite()}; " +
                      $"ore: {OreLine()}; " +
                      $"rubble{(World.GameWorld.LegacyRubble ? " (off: LegacyRubble)" : "")}: chunks {world.RubbleLanded}, hits {world.RubbleHits} (own side {world.RubbleOwnHits}), kills {world.RubbleKills}, hp {world.RubbleDamageDealt:F0}, dives {world.RubbleDives}; " +
                      $"guild{(World.GameWorld.LegacyGuild ? " (off: LegacyGuild)" : "")}: both sides' plans claimed {world.GuildClaims}, raised {world.GuildRaised}, struck for room {world.GuildStruck}, given up {world.GuildGaveUp}, workers cleared {world.GuildCleared}, seams changed {world.GuildMoved}, plans left AI {PlansLeft(1)} opponent {PlansLeft(0)}, AI stale plans struck {ai.Dbg.plansStruck}; " +
                      $"wounds: struck down {world.Wounded} of {world.Wounded + world.KilledOutright} soldiers' killing blows, mended {world.MendedBack}, bled out {world.BledOut}, finished {world.FinishedWounded}, " +
                      $"comrades' drags {world.DragsDone} of {world.AidsBegun}, celebrants tended {world.CelebrantTends} (enemy {world.CelebrantTendsEnemy}) brought in {world.CelebrantDragsDone} fell {world.CelebrantsFell}, hospitals standing {world.Hospitals.Count}; " +
                      $"morale: {MoraleLine()}");
            Debug.Log(line);
            rec.line = line;   // the report file carries them: editor.sh shows 120 chars of the log's
            rec.sums = $"vs {(ScriptedOpponent.Kind)kind} game {game + 1}:{sums}";
            var m0 = world.morale[0];
            var m1 = world.morale[1];
            rec.deserted = m0.deserted + m1.deserted > 0;
            rec.desertedAI = m1.deserted; rec.desertedOpp = m0.deserted;
            rec.crisesAI = m1.crises; rec.crisesOpp = m0.crises;
            rec.executed = m0.executed + m1.executed;
            Accumulate(rec);
            SaveGame(rec);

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

        /// <summary>The pin and the wall-clock inputs on the step (see Speed). Also for a benchmark or trial that
        /// fast-forwards a match (-sfskipto, BayEdgeCases): set once the scene is up (Awake here takes it off), and
        /// taken off by the same caller.</summary>
        public static void Pin()
        {
            Time.captureDeltaTime = Step / Speed;
            pinSet = true;
            GameWorld.Repeatable = (GameWorld.RepeatAll & ~argLoose) | GameWorld.RepeatPrint;
        }

        /// <summary>A -sfeval player pins before its first scene: that scene's first frame is the match's first world
        /// step, and unpinned its length is the load's wall time (NavMesh agents step it unclamped).</summary>
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void PinFromArgs()
        {
            if (FromArgs && argError == null) Pin();
        }

        /// <summary>Takes the pin off (an engine setting: it outlives a play session like any static).</summary>
        public static void Unpin(bool always = false)
        {
            if (!pinSet && !always) return;   // always: play entry/exit, in case pinSet was lost while the engine kept the pin
            pinSet = false;
            Time.captureDeltaTime = 0f;
            GameWorld.Repeatable = 0;
        }

        static void RestoreUserSettings()
        {
            Unpin();
            EvalOverrides.Clear();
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
            Unpin(true);   // nothing else in the project sets captureDeltaTime
            resumeDone = false;
            if (active)
            {
                active = false;
                RestoreUserSettings();
            }
            // A run asked for: pinned from before its first scene, as PinFromArgs (Awake takes it off again if the
            // request is gone by then).
            if (!HoldUnpinned && FreshRequest()) Pin();
        }

        /// <summary>A run stopped part-way leaves the pin on into edit mode; the next Play clears it too (ClearOnPlay).</summary>
        [UnityEditor.InitializeOnLoadMethod]
        static void UnpinAtStop() => UnityEditor.EditorApplication.playModeStateChanged += s =>
        {
            if (s != UnityEditor.PlayModeStateChange.ExitingPlayMode) return;
            Unpin(true);
            if (trace.Length > 0) trace = new StringBuilder();   // a run cut short: its trace (10-20 MB a Full) goes with it
        };
#endif

        static string StepName(bool unpinned) =>
            unpinned ? ", step on the frame clock (HoldUnpinned)" : $", step pinned {Step:0.0} s" + LooseName(argLoose);

        /// <summary>The wall-clock inputs a pinned run left off the step (-sfevalloose), for its header.</summary>
        static string LooseName(int loose)
        {
            if (loose == 0) return ", wall-clock inputs on the step";
            var parts = new List<string>();
            if ((loose & GameWorld.RepeatField) != 0) parts.Add("field");
            if ((loose & GameWorld.RepeatNav) != 0) parts.Add("nav");
            if ((loose & GameWorld.RepeatIslands) != 0) parts.Add("islands");
            return ", left on the wall clock: " + string.Join(", ", parts);
        }

        /// <summary>The median and 95th percentile of a delay histogram, in frames ("-" with none; "256+" in the last bin).</summary>
        static string Percentiles(int[] bins, out int n)
        {
            int total = 0;
            foreach (var c in bins) total += c;
            n = total;
            if (total == 0) return "-";
            string At(float q)
            {
                int want = Mathf.CeilToInt(q * total), sum = 0;
                for (int i = 0; i < bins.Length; i++)
                    if ((sum += bins[i]) >= want) return i == bins.Length - 1 ? $"{i}+" : i.ToString();
                return "?";
            }
            return $"median {At(0.5f)}, p95 {At(0.95f)}";
        }

        /// <summary>The A/B holds a run played under, for its header and start line.</summary>
        static string HoldNames(bool fog, bool guild) =>
            (fog ? ", fog fire, bracing and recon fire OFF (HoldFogLegacy)" : "") + (guild ? ", Diggers under orders (HoldGuildLegacy)" : "") +
            (HoldGuildMechLegacy ? ", the guild's first answer to their Mech (HoldGuildMechLegacy)" : "") + (HoldGuildProbe ? ", guild probe on" : "") +
            (HoldRubbleLegacy ? ", falling chunks hurt no one (HoldRubbleLegacy)" : "");

        static void Report()
        {
            string holds = HoldNames(HoldFogLegacy, HoldGuildLegacy) + StepName(HoldUnpinned) + DisplayName();
            if (HoldPetitionLegacy) holds += ", the staff never petitions its knight (HoldPetitionLegacy)";
            bool fieldWaited = !HoldUnpinned && (argLoose & GameWorld.RepeatField) == 0;   // the next think waited for a late field
            HoldFogLegacy = false;
            HoldGuildLegacy = false;
            HoldGuildMechLegacy = false;
            HoldRubbleLegacy = false;
            HoldGuildProbe = false;
            HoldPetitionLegacy = false;
            HoldUnpinned = false;
            active = false;
            reportMask = auditMask;
            RestoreUserSettings();
            Time.timeScale = 1f;
            float wall = priorWall + Time.realtimeSinceStartup - wallStart;   // real time: the pin does not touch it; a resumed run adds its earlier segments'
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
            sb.AppendLine($"clock: {gameSeconds:0} game-s in {wall:0} wall-s ({gameSeconds / Mathf.Max(1f, wall):0.0}x), " +
                          $"{(Application.isEditor ? "Editor" : (Application.isBatchMode ? "batchmode player" : "player") + " build " + Application.buildGUID)}, frames {(capSeen != null ? $"CAPPED at a game's start ({capSeen})" : "uncapped")}, display parts off {(displayGames == 0 ? "- (no game in this segment)" : displayOff + " in every game")}");
            // Which influence field the AI read: a GPU field lands a frame or more late; with none landed the CPU one stands in.
            bool gpu = inflBackend != null && inflBackend.StartsWith("GPU");
            string landed = Percentiles(InfluenceComputeBackend.LandedIn, out int landedN), waited = Percentiles(InfluenceComputeBackend.WaitedAt, out int waitedN);
            sb.AppendLine($"influence: {inflBackend ?? "none"}, longest {(gpu ? "dispatch to readback" : "CPU build")} {inflMs:0.00} ms" +
                          (gpu && inflMs <= 0f ? " (no GPU readback ever landed: the CPU field stood in)" : "") +
                          (!gpu ? "" : fieldWaited
                              ? $"; readbacks back by the next think {landedN} ({landed} frames from dispatch), waited for there {waitedN} ({waited} frames)"
                              : $"; readbacks landed {landedN} ({landed} frames from dispatch, none waited for: the wall clock's own)"));
            sb.AppendLine($"navigation: NavMesh rebuilds {GameWorld.NavRebuildsStarted}, {GameWorld.NavRebuildsNow} done in their step " +
                          $"(longest {GameWorld.NavRebuildNowMsMax:0.0} ms), the rest asynchronous; islands built {islandBuilds}");
            if (resumedGames > 0)
                sb.AppendLine($"resumed: {resumedGames} of {totalGames} games from the journal of an earlier segment (same code and settings; " +
                              $"the interrupted game was played again from its start; wall time sums the segments); exceptions logged in all finished games: {runExceptions}");
            sb.AppendLine($"overall: {totalWins}/{totalGames} wins ({100f * totalWins / Mathf.Max(1, totalGames):0}%)  " +
                          $"wall time {wall:0}s");
            string text = sb.ToString();
            Debug.Log("[AIEval]\n" + text);
            // A -sfeval player writes only where it was told: the default path is the Editor's run's.
            string path = FromArgs ? argOut : Path.Combine(Application.persistentDataPath, "starforge_ai_eval.txt");
            bool written = false;
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(path));
                File.WriteAllText(path, text + "per game:\n" + string.Join("\n", gameLines) + "\n" +
                                        "checksums (every 10 s of match time: units' ids, types, sides, positions to 0.1 m, hp; ore):\n" +
                                        string.Join("\n", sumLines) + "\n");
                written = true;
            }
            catch (System.Exception e) { Debug.LogError($"[AIEval] the report could not be written to {path}: {e.Message}"); }
            // The per-step trace beside it (report.txt -> report.trace.txt), joined from the journal's parts; a failure
            // here fails nothing.
            try { JoinTrace(Path.ChangeExtension(path, null) + ".trace.txt"); }
            catch (System.Exception e) { Debug.LogWarning($"[AIEval] the trace could not be written beside {path}: {e.Message}"); }
            trace = new StringBuilder();
            if (written && journalOn) DropJournal();   // kept when the report failed: the games are not lost
            journalOn = false;
#if UNITY_EDITOR
            _ = written;
            UnityEditor.EditorApplication.isPlaying = false;
#else
            if (FromArgs) Application.Quit(written ? 0 : 1);
#endif
        }

        void OnDestroy()
        {
            if (world != null) { world.Ticked -= OnTick; world.Ticked -= OnLeagueTick; world.Event -= OnWorldEvent; }
            if (boot != null) boot.MatchStarted -= OnMatchStarted;
        }
    }
}
