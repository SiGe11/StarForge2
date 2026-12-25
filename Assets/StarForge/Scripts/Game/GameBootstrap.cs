// GameBootstrap.cs — sets up a match: starting bases, the AI commander and the
// match lifecycle (menu -> playing -> ended). The Game layer owns no AI logic;
// it only constructs a Commander and ticks it after the world, exactly like the
// original's app and eval harness did.
using System;
using UnityEngine;
using UnityEngine.SceneManagement;
using StarForge.AI;
using StarForge.Sim;
using StarForge.World;
using Unity.Scripting.LifecycleManagement;
using static StarForge.SFMath;

namespace StarForge.Game
{
    public enum MatchState { Menu, Playing, Paused, Ended }

    /// <summary>Choices that survive a scene reload (restart keeps them).</summary>
    [NoAutoStaticsCleanup]
    public static class MatchSettings
    {
        public static AIDifficulty difficulty = AIDifficulty.Veteran;
        public static bool aiMemory = true;
        /// <summary>The map to build when the scene starts; 0 makes a new one every time (MapRuntime).</summary>
        public static uint mapSeed;
        /// <summary>How many bases that map has and where: the 1 v 1 field, whatever else is chosen, for the benchmark and
        /// the evaluation (MapRuntime).</summary>
        public static MapLayout mapLayout = MapLayout.Pair;
        public static bool skipMenu;
        public static bool spectate;
        /// <summary>The match seed (AI decisions, spawn order). Only used as given when
        /// <see cref="fixedSeed"/> is set; otherwise every match draws a new one.</summary>
        public static uint seed = 1000;
        /// <summary>Keep <see cref="seed"/> for every match: the benchmark and the AI
        /// evaluation, so their numbers compare across builds. In play it is off, and
        /// the AI -- whose personality comes from the seed -- plays each match its own way.</summary>
        public static bool fixedSeed;
        /// <summary>The wings chosen on Operation setup (World/Wings), the player's and the one across; worn only by a
        /// match deployed from the menu (MenuController.DeployedFromMenu), never by the benchmark, evaluation or trials.</summary>
        public static int playerWing = Wings.Blue, acrossWing = Wings.Red;
        /// <summary>Operation setup's "no Mechs": no Mech Bay and no Mech for either side (MatchRules.mechs). Read like the
        /// wings, only by a match deployed from the menu; a season and a mission set their own.</summary>
        public static bool noMechs;

        public static uint MatchSeed()
        {
            if (fixedSeed) return seed;
            uint s = (uint)System.Environment.TickCount ^ (uint)System.DateTime.Now.Ticks ^ 0x9E3779B9u;
            return s == 0 ? 1u : s;
        }

        /// <summary>Developer view of the AI: the inspector (I), its minimap marks, the
        /// memory toggle and reset on the title screen, and the end-of-match dossier.
        /// Players never see any of it. On with the <c>-sfdebug</c> launch argument, or
        /// in the editor with StarForge ▸ Debug ▸ AI Internals.</summary>
        public static bool debugAI =
            System.Array.IndexOf(DevFlags.Args, "-sfdebug") >= 0
#if UNITY_EDITOR
            || UnityEditor.EditorPrefs.GetBool("sf_debug_ai", false)
#endif
            ;
    }

    [DefaultExecutionOrder(-40)]
    [NoAutoStaticsCleanup]
    public sealed class GameBootstrap : MonoBehaviour
    {
        public GameWorld world;
        [Tooltip("Start a match immediately instead of showing the title screen (editor testing).")]
        public bool autoStart;

        public static GameBootstrap Instance { get; private set; }
        public Commander AI { get; private set; }
        /// <summary>When spectating, a second adaptive AI plays the player's side.</summary>
        public Commander PlayerProxy { get; private set; }
        /// <summary>Each side's Mech's own AI (idle until that side's Mech lands).</summary>
        public readonly MechBrain[] MechBrains = new MechBrain[2];
        /// <summary>For the benchmark: what the Mech brains cost in the last tick.</summary>
        public static float MechBrainMs;
        static readonly System.Diagnostics.Stopwatch brainWatch = new System.Diagnostics.Stopwatch();
        public MatchState State { get; private set; } = MatchState.Menu;
        public float MatchTime => world != null ? world.time : 0f;
        /// <summary>The game speed the player picked (',' and '.'). A pause stops the clock
        /// and gives this back unchanged: it used to come back at x1.</summary>
        public float Speed { get; private set; } = 1f;

        public void SetSpeed(float s)
        {
            Speed = Mathf.Clamp(s, 0.5f, 3f);
            if (State == MatchState.Playing && !Held) Time.timeScale = Speed;
        }

        /// <summary>A mission's line has the game wait on it (HUDController.Mission): the clock stands, the state stays
        /// Playing, and a pause over it comes back to it.</summary>
        public bool Held { get; private set; }
        public void Hold(bool on)
        {
            Held = on;
            if (State == MatchState.Playing) Time.timeScale = on ? 0f : Speed;
        }

        /// <summary>For trials (Editor/AllyTrials): the rules of the next match started here, and of that one only.</summary>
        [NonSerialized] public MatchRules trialRules;

        public event Action MatchStarted;
        /// <summary>With the world's winner: a pact's number or GameWorld.Draw (ask GameWorld.Won and Drawn).</summary>
        public event Action<int> MatchEnded;
        public event Action<MatchState> StateChanged;

        InfluenceComputeBackend gpu;
        bool aiDormant;   // a league game's scripted team 1 (EvalOverrides), or a mission's side with no staff
        /// <summary>The campaign mission on the field (Campaign/MissionDirector), kept to the next match; null in every other match.</summary>
        public StarForge.Campaign.MissionDirector Mission { get; private set; }

        void Awake()
        {
            Instance = this;
            if (world == null) world = FindAnyObjectByType<GameWorld>();
            // The frame-rate limit and vsync picked in Settings (60 with vsync by default, which is
            // what every match ran at before there was a choice); a benchmark or evaluation sets its own after.
            StarForge.View.DisplaySettings.ApplyFrameRate();
        }

        void Start()
        {
            if (autoStart || MatchSettings.skipMenu)
            {
                MatchSettings.skipMenu = false;
                StartMatch();
            }
            else SetState(MatchState.Menu);
        }

        void SetState(MatchState s)
        {
            State = s;
            Time.timeScale = s == MatchState.Playing ? (Held ? 0f : Speed) : (s == MatchState.Menu ? 1f : 0f);
            StateChanged?.Invoke(s);
        }

        public void StartMatch()
        {
            if (State == MatchState.Playing) return;
            // A second start (a trial restarting from Paused or Ended) must not stack a second tick handler or leave the
            // first match's Commanders, Mech brains and GPU backend undisposed (a spectated match's proxy stayed too).
            world.Ticked -= OnTick;
            foreach (var b in MechBrains) b?.Dispose();
            AI?.Dispose();
            PlayerProxy?.Dispose();
            PlayerProxy = null;
            gpu?.Dispose();
            Mission?.Dispose();
            Mission = null;
            Held = false;
            // A campaign mission waiting for this scene, and the match's rules: a mission's own, else the setup's.
            var mission = StarForge.Campaign.Campaign.Take(out var campaign);
            bool deployed = Wings.TakesChoice(StarForge.UI.MenuController.DeployedFromMenu, MatchSettings.fixedSeed);
            var rules = mission != null ? mission.RulesFor(campaign) : trialRules ?? MatchRules.ForMatch(deployed);
            trialRules = null;
            world.SetRules(rules);
            if (mission != null) Mission = new StarForge.Campaign.MissionDirector(this, mission, campaign);
            uint seed = MatchSettings.MatchSeed();
            // Night maps (World/GameWorld.Night), the core's counsel (AI/MechSpeech.Counsel), the kept twin house and
            // the ruined cloisters (World/GameWorld.Sanctuary, placed in BeginMatch): real matches only.
            // A mission is one whoever starts it, or its trials would play another field than the player's.
            bool realMatch = mission != null || NightRules.RealMatch(StarForge.UI.MenuController.MatchFromMenu, MatchSettings.fixedSeed);
            GameWorld.SanctuaryAllowed = realMatch;
            // Santa hats at Christmas: Skirmish only, played or observed (DeployedFromMenu holds for both).
            StarForge.View.SantaHat.BeginMatch(StarForge.View.SantaHat.Skirmish(
                NightRules.RealMatch(StarForge.UI.MenuController.DeployedFromMenu, MatchSettings.fixedSeed), Season.InMatch, mission != null));
            // The wings before anything spawns: the setup's pair for a match deployed from the menu (played or
            // observed), Blue against Red for everything else, so benchmark, evaluation and trials draw as ever.
            // A wing chosen brings its doctrine (World/WingCreed, backlog 51): only then; a league game given wings (-sfwing0/1)
            // is the one other way in. Everything else reads no creed and draws nothing, so its seeded match is the same match.
            bool chosen = deployed;
            if (rules.wings is (int player, int across) pair) { Wings.Set(pair.player, pair.across); chosen = true; }
            else if (chosen) Wings.Set(MatchSettings.playerWing, MatchSettings.acrossWing);
            else if (EvalOverrides.Wings(out int w0, out int w1)) { Wings.Set(w0, w1); chosen = true; }
            else Wings.Reset();
            WingCreed.Begin(chosen);
            Wings.TrialTakesChoice = false;
            world.BeginMatch(seed);
            MechSpeech.CounselAllowed = realMatch;
            world.SetNight(rules.TrySky(out var sky) ? sky : NightRules.ForMatch(world.Map.seed, realMatch));

            for (int t = 0; t < 2; t++)
            {
                Vector2 basePos = world.Map.StartPos(t);
                var side = rules.Side(t);
                if (side.ore >= 0) world.factions[t].ore = side.ore;
                if (side.foundry) world.Spawn(UnitType.Foundry, t, basePos, true, t == 0 ? 0f : PI);
                for (int i = 0; i < side.diggers; i++)
                {
                    float a = TAU * i / (float)side.diggers + 0.4f;
                    Vector2 p = world.NearestWalkable(basePos + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * 8f, 6f);
                    var wkr = world.Spawn(UnitType.Worker, t, p);
                    wkr.order = Order.Harvest;
                    wkr.harvestNode = world.NearestFreeNode(wkr.pos, t);
                    if (wkr.harvestNode != null) wkr.MoveToOre(wkr.harvestNode);
                }
            }

            // A season's carried veterans, both sides alike (Game/Season; null outside a season engagement).
            Season.SpawnCarried(world);
            // A season area's rich or lean seams (one factor for every outcrop: the twins stay equal).
            Season.ApplyOre(world);
            if ((Season.InMatch || mission != null) && Season.DevSwitchesOn()) world.cheated = true;   // no developer switches in a season or the campaign
            Mission?.PlaceForces();   // after SpawnCarried, which clears the last match's irons
            var grade = rules.grade ?? MatchSettings.difficulty;

            gpu = InfluenceComputeBackend.TryCreate();
            AI = new Commander();
            // A mission's staff neither reads nor writes the Skirmish memory; where the rival commands she has a file of her
            // own, in the campaign's save. A field won before teaches her nothing more, nor one a staff plays for us.
            var ownFile = mission != null && mission.RivalCommands && !MatchSettings.spectate && !Mission.Data.Won(mission.Id) ? Mission.Data.rival : null;
            AI.Init(world, 1, seed, grade, MatchSettings.aiMemory && mission == null, gpu, ownFile);
            // The self-play league (AIEvalRunner -sfleague; EvalOverrides, null in every match) may give team 1 to a scripted
            // player (its Commander stays made, for what reads it, but is never ticked) and team 0 to a Commander.
            aiDormant = !EvalOverrides.Commands(1, true) || !rules.Side(1).staff;
            if (MatchSettings.spectate || EvalOverrides.Commands(0, false))
            {
                PlayerProxy = new Commander();
                PlayerProxy.Init(world, 0, seed ^ 0xABCDu, grade, false, null);
            }
            for (int t = 0; t < 2; t++)
            {
                MechBrains[t] = new MechBrain();
                MechBrains[t].Init(world, t, seed);
            }
            MechBrains[1].Listener = AI;   // it says nothing aloud: its calls go to its Commander
            world.Ticked += OnTick;
            SetState(MatchState.Playing);
            Mission?.Begin();
            MatchStarted?.Invoke();
        }

        void OnTick(float dt)
        {
            // A trial that silences the opponent silences morale too (GameWorld.Morale).
            world.moraleOn = !Commander.Suspended && world.Rules.morale;
            world.TickNight();
            Mission?.Tick();
            if (!aiDormant) AI?.Update(dt);
            PlayerProxy?.Update(dt);
            brainWatch.Restart();
            foreach (var b in MechBrains) b?.Update(dt);
            MechBrainMs = (float)brainWatch.Elapsed.TotalMilliseconds;
            if (world.winner >= 0 && State == MatchState.Playing) EndMatch();
        }

        void EndMatch()
        {
            // Spectated games are not the player's style, so they teach nothing;
            // nor does a match played with the cheat, however it ended.
            if (Mission != null) Mission.End(world.winner);
            else if (!MatchSettings.spectate && !world.cheated) AI.EndMatch(world.Won(1));
            SetState(MatchState.Ended);
            Time.timeScale = 1f;
            MatchEnded?.Invoke(world.winner);
            // The rules stay for what still plays behind the report; StartMatch sets every match's own (the evaluation's next
            // game starts in this scene).
            StarForge.Campaign.Campaign.MatchOver();
        }

        public void Surrender()
        {
            if (State != MatchState.Playing && State != MatchState.Paused) return;
            world.GiveUp(GameWorld.LocalSide);
            SetState(MatchState.Playing);
            EndMatch();
        }

        public void TogglePause()
        {
            if (State == MatchState.Playing) SetState(MatchState.Paused);
            else if (State == MatchState.Paused) SetState(MatchState.Playing);
        }

        public void Restart()
        {
            StarForge.Campaign.Campaign.Again();   // a mission is fought again on its own field
            LoadForMatch();
        }

        /// <summary>The scene anew (MatchSettings.mapSeed's map, or a new one) and straight into a match.</summary>
        public void LoadForMatch()
        {
            MatchSettings.skipMenu = true;
            Time.timeScale = 1f;
            SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
        }

        public void ReturnToMenu()
        {
            MatchSettings.skipMenu = false;
            Time.timeScale = 1f;
            SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
        }

        void OnDestroy()
        {
            if (world != null) world.Ticked -= OnTick;
            Mission?.Dispose();
            foreach (var b in MechBrains) b?.Dispose();
            AI?.Dispose();
            PlayerProxy?.Dispose();
            gpu?.Dispose();
            if (Instance == this) { Instance = null; Wings.Reset(); WingCreed.Clear(); }
        }
    }
}
