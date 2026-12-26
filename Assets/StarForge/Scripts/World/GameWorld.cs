// GameWorld.cs — the authoritative match state and the one command API.
//
// The player's mouse and the AI both drive the game exclusively through the
// Cmd* methods here, so neither has a private path to the simulation. Both
// sides are fogged by the per-team visibility grids kept in this class; the
// AI reads enemy state only through Visible(), exactly as the HUD does.
using System;
using System.Collections.Generic;
using Unity.AI.Navigation;
using UnityEngine;
using UnityEngine.AI;
using StarForge.Game;
using StarForge.Sim;
using static StarForge.SFMath;

namespace StarForge.World
{
    public sealed class Faction
    {
        public int team;
        public int ore = 150;
        public int supplyUsed, supplyCap;
        public int lost, killed;
        public int oreMined, unitsProduced, structuresBuilt;
        /// <summary>Splash shells that caught what they were aimed at, and ones that
        /// burst on the ground short of it or where it used to be.</summary>
        public int shellHits, shellMisses;

        // ---- research (GameWorld.Survey): bearings in hand, all it ever took, sheets drawn, ore spent on them
        public int bearings, bearingsTaken, sheetsDrawn, surveyOreSpent;

        // ---- the testing cheat (GameWorld.Cheat)
        /// <summary>This side used it: its win will be taken away.</summary>
        public bool cheater;
        /// <summary>Its training runs at CheatTrainRate; the cheat's key turns this off and on.</summary>
        public bool fastTrain;
        /// <summary>Supply the cheat gave, over and above the ceiling.</summary>
        public int cheatSupply;

        // ---- the Mech (one a side, a match; see GameWorld's Mech Bay section)
        /// <summary>A Mech Bay has been placed: no second one, ever (unless the first was
        /// cancelled before it was finished).</summary>
        public bool bayPlaced;
        public Unit bay, mech;
        /// <summary>When the Mech comes down, once the bay is finished; -1 before.</summary>
        public float mechDropAt = -1f;
        public bool mechInbound, mechDropped, mechLost, bayLost;
        /// <summary>Its Mech: from the start only the pilot (and a placeholder loadout); the
        /// parts are fitted when the drop is called (<see cref="designChosen"/>).</summary>
        public MechDesign design;
        public bool designChosen;
        /// <summary>What the armoury weighed and picked, for the log and the evaluation.</summary>
        public string armouryNote = "";
        public readonly int[] upgrades = new int[(int)MechUpgrade.Count];
        /// <summary>The upgrade the bay is working on (-1 none) and the seconds it still needs.</summary>
        public int researching = -1;
        public float researchLeft, researchTotal;
        /// <summary>Where the Mech comes down (chosen as it is announced).</summary>
        public Vector2 dropSpot;
        public int upgradeOreSpent;

        // ---- the Armory (GameWorld.Roster): weapons and armour by class, two levels each
        public readonly int[] armyUpgrades = new int[(int)ArmyUpgrade.Count];
        public int armyUpgradeOreSpent;
        /// <summary>When this side may train its next Mech-Hunter (the wait after one fell).</summary>
        public float hunterReadyAt;
    }

    public enum GameEventKind
    {
        Fire, Impact, Death, Promoted, UnitReady, StructureComplete, StructurePlaced, UnderAttack, Refused, Notice,
        PlantFelled, PlantLanded, PlantIgnited, StructureIgnited, PlantCrushed,
        /// <summary>A hitscan shot from a Mech (laser, railgun, rotary cannon, flamer):
        /// <c>pos</c> the muzzle, <c>end</c> where it struck, <c>projectileKind</c> the MechWeapon.</summary>
        Beam,
        /// <summary>A Mech is on its way down (a few seconds before it lands).</summary>
        MechInbound,
        /// <summary>A Mech has struck the ground beside its bay.</summary>
        MechLanded,
        /// <summary>The Mech's AI speaks to its side: <c>advice</c>, <c>text</c>, <c>pos</c>.</summary>
        MechAdvice,
        /// <summary>A Mech Bay upgrade finished: <c>index</c> the MechUpgrade, <c>scale</c> its level.</summary>
        UpgradeComplete,
        /// <summary>A Mech's heavy footfall (only raised for effects that care about the
        /// ground: the view raises its own for every step).</summary>
        MechStomp,
        /// <summary>Soldiers of a side broke and ran (GameWorld.Morale): <c>team</c>, <c>index</c>
        /// how many, <c>text</c> who ("3 Troopers are"), <c>pos</c> the fight, <c>end</c> the camp.</summary>
        Desertion,
        /// <summary>An Armory upgrade finished: <c>index</c> the ArmyUpgrade, <c>scale</c> its level, <c>text</c> the alert.</summary>
        ArmyUpgradeComplete,
        /// <summary>A cheater's win was taken away: the animals come for <c>team</c> (GameWorld.Cheat).</summary>
        Reckoning,
        /// <summary>An animal bit one of the cheater's: <c>pos</c> where, <c>dir</c> the way it struck.</summary>
        AnimalBite,
        /// <summary>A squad tells its commander how it stands: <c>text</c>, <c>pos</c>, <c>men</c>; <c>index</c> a SquadReportKind.</summary>
        SquadReport,
        /// <summary>A night map's hour (GameWorld.Night): <c>index</c> 0 vespers, 1 the Quenching's
        /// darkening (the truce begins; <c>scale</c> its length), 2 lauds; <c>team</c> <see cref="GameWorld.Neutral"/> (every camp);
        /// <c>who</c> and <c>text</c> the picket's report, <c>pos</c> the player's base.</summary>
        Quenching,
        /// <summary>A round or blast struck an ore outcrop (GameWorld.Ore): <c>unit</c> the outcrop, <c>pos</c> where,
        /// <c>dir</c> the way it was going, <c>scale</c> how hard (a rifle round 1).</summary>
        OreStruck,
        /// <summary>An ore outcrop burst: <c>unit</c> the outcrop, <c>pos</c> its middle.</summary>
        OreBurst,
        /// <summary>A soldier struck down, not killed (GameWorld.Wounds): <c>unit</c> him, <c>dir</c> away from the blow.</summary>
        Wounded,
        /// <summary>A wounded soldier mended at a field hospital, standing again: <c>unit</c> him.</summary>
        Mended,
        /// <summary>A field celebrant fell to a stray round or burst (GameWorld.Celebrants): <c>team</c> hers, <c>pos</c> where.</summary>
        CelebrantFell,
        /// <summary>The field net says why something the player asked was declined (GameWorld.SayWhy): <c>text</c>, <c>pos</c> where.</summary>
        Why,
        /// <summary>A Surveyor's bearing (GameWorld.Survey): <c>pos</c> the outcrop, <c>index</c> the side's bearings now.</summary>
        BearingTaken,
        /// <summary>A sheet drawn at the Survey Post: <c>index</c> which (SurveySheet), <c>text</c> says so.</summary>
        SheetDrawn
    }

    /// <summary>What a Mech's AI tells its side (MechBrain).</summary>
    public enum MechAdviceKind { None = 0, Attack, Defend, Regroup, Warning, Morale, Status }

    public struct GameEvent
    {
        public GameEventKind kind;
        public Unit unit;
        public UnitType type;
        public int team;
        public Vector3 pos;
        public Vector3 dir;
        public float scale;
        /// <summary>How fast it was going: a falling tree's crown, in metres a second.</summary>
        public float speed;
        public int projectileKind;
        public string text;
        /// <summary>SquadReport: who is speaking, for the click to select.</summary>
        public Unit[] men;
        /// <summary>SquadReport: its call sign.</summary>
        public string who;
        /// <summary>The plant, for the Plant* events (index into Vegetation.plants).</summary>
        public int index;
        /// <summary>Where a Beam ended.</summary>
        public Vector3 end;
        public MechAdviceKind advice;
        /// <summary>MechAdvice: a call its side heard lately about the same place (MechBrain.Say).
        /// The HUD and the radio leave it out; anything weighing the advice still sees it.</summary>
        public bool repeat;
    }

    public sealed class Projectile
    {
        public bool alive;
        /// <summary>A Douser's smoke shell (backlog 51c): lands as a wider cloud that puts out fire. Pool: reset in Recycle.</summary>
        public bool douse;
        public int kind;            // 0 tracer, 1 shell, 2 pulse, 3 bolt, 4 autocannon, 5 missile, 6 mortar
        public Vector3 pos, prevPos, vel;
        public Unit target, shooter;
        public int team;
        public float dmg, splash, life, age;
        public float bonusVsWorkers = 1f;
        /// <summary>A Mech's rounds hit light and heavy targets, and structures, differently.</summary>
        public float vsLight = 1f, vsHeavy = 1f, vsStructure = 1f, vsAir = 1f;
        /// <summary>What its burst can catch: aircraft, things on the ground (a shell bursting
        /// on the ground does not reach an aircraft overhead; flak bursts in the air).</summary>
        public bool hitsAir, hitsGround = true;
        /// <summary>Further enemies the hit leaps to (the Razorwing's glaive).</summary>
        public int bounces;
        /// <summary>A Mech's round fired at its own side's deserters (GameWorld.Morale): its
        /// burst catches them too, never anyone loyal.</summary>
        public bool purge;

        public float ClassMul(Unit e) => (e.def.building ? vsStructure : e.def.flying ? vsAir : e.def.Heavy ? vsHeavy : vsLight) * (e.def.bodyRadius > 0f ? vsSoldier : 1f);
        /// <summary>Against a soldier, on top of vsLight (a Mech's rounds; 1 for everything else, Recycle puts it back).</summary>
        public float vsSoldier = 1f;
        /// <summary>A missile's curve (kind 5): from where, over what, to what it last aimed at.</summary>
        public Vector3 from, ctrl, aim;
        public float flight;
        /// <summary>Only what the player sees of a round already decided (GameWorld.Tactical): it flies
        /// to <see cref="aim"/> and, if <see cref="strikes"/>, sparks there. Recycle clears it.</summary>
        public bool cosmetic, strikes;
        /// <summary>A machine gun's round (its look only: FXDirector.MGTracer, MGImpact). Recycle clears it.</summary>
        public bool mg;
        /// <summary>Under the new rules its burst can catch its own side (a shell, a grenade), and a thrown
        /// thing that has come down, waiting on its fuse. Recycle clears them.</summary>
        public bool friendly, landed;
        /// <summary>A direct round at a soldier that cover stops (decided when fired, new combat): it flies on and hurts no one.</summary>
        public bool coverStopped;
        /// <summary>A flat shell aimed at a soldier with cover between him and the muzzle: he takes the burst as from behind it.</summary>
        public bool targetSheltered;
        public float landedAt;
    }

    [DefaultExecutionOrder(-50)]
    public sealed partial class GameWorld : MonoBehaviour
    {
        /// <summary>Cells a side of the fog grid, 4 m each on every field (64 on the 1 v 1 one).</summary>
        public int VIS { get; private set; } = 64;
        const float VisMetres = 4f, GridMetres = 8f;
        public const int MaxSupply = 200;
        /// <summary>What a side can train up to: its Bunkhouses' worth to the ceiling, and what the cheat gave on top.</summary>
        public int SupplyCap(int team) => Mathf.Min(factions[team].supplyCap, team < rules.SideCount ? rules.Side(team).supply : MaxSupply) + factions[team].cheatSupply;
        /// <summary>Cells a side of the unit hash, 8 m each on every field.</summary>
        int GRID = 32;

        public static GameWorld Instance { get; private set; }

        /// <summary>Evaluation runs only (AIEvalRunner sets it with the step pin, Unpin clears it; 0 in every match
        /// and trial): work that otherwise lands on the wall clock lands at a fixed step, so one seed and one build
        /// play one game. Bits: <see cref="RepeatField"/> the AI's influence readback is waited for at the next think,
        /// <see cref="RepeatNav"/> NavMesh rebuilds run in the step that asks, <see cref="RepeatIslands"/> the islands'
        /// rebuild spacing runs on the match clock (Time.time's offset at a match's start is the load's wall time);
        /// <see cref="RepeatPrint"/> is on in every pinned evaluation, inputs left loose or not (the trace's field prints).</summary>
        public static int Repeatable;
        public const int RepeatField = 1, RepeatNav = 2, RepeatIslands = 4, RepeatAll = 7, RepeatPrint = 8;
        /// <summary>NavMesh rebuilds started (either way), those done in their step (RepeatNav) and the longest of
        /// those, for the evaluation report (measurement only).</summary>
        public static int NavRebuildsStarted, NavRebuildsNow;
        public static float NavRebuildNowMsMax;

        [SerializeField] MapInfo map;
        public MapInfo Map => map;
        public float MapSize => map.mapSize;
        public float VisCell => map.mapSize / VIS;

        public readonly List<Unit> units = new List<Unit>(1024);
        public readonly List<Boulder> boulders = new List<Boulder>(64);
        /// <summary>Low walls and ruins (PlaceWalls).</summary>
        public readonly List<CoverWall> Walls = new List<CoverWall>(128);
        /// <summary>The ditches dug when the match began (the new combat's), as their bottoms' lines.</summary>
        public readonly List<(Vector2 a, Vector2 b)> Ditches = new List<(Vector2 a, Vector2 b)>(8);
        public MapGenerator.CoverResult CoverPlaced { get; private set; }
        /// <summary>One a side, sized in BeginSides; a pact shares nothing in it.</summary>
        public Faction[] factions = { new Faction { team = 0 }, new Faction { team = 1 } };
        public readonly List<Projectile> projectiles = new List<Projectile>(256);
        readonly Stack<Projectile> projectilePool = new Stack<Projectile>();

        public struct Ping { public Vector2 pos; public float t; public int team; }
        public readonly List<Ping> pings = new List<Ping>();

        public float time;
        /// <summary>-1 while it goes on; then the winning pact's number (ask <see cref="Won"/>) or <see cref="Draw"/>.</summary>
        public int winner = -1;
        public bool running;
        /// <summary>The match waits while the scene goes on (a mission's walk on foot): no tick, no orders carried out, and the
        /// clock's own things (wind, flames, figures) alive, which GameBootstrap.Hold's stopped time would freeze.</summary>
        [System.NonSerialized] public bool standing;
        public string lastRefusal;
        /// <summary>The player used the testing cheat this match (README, "Testing").</summary>
        public bool cheated;

        /// <summary>Every gameplay event, for effects, audio and the HUD.</summary>
        public event Action<GameEvent> Event;
        /// <summary>Raised after each simulation tick; AI commanders run here.</summary>
        public event Action<float> Ticked;

        // Reached by a side's number; the sides of one pact have the same grid (BeginSides).
        byte[][] vis;
        byte[][] explored;
        float[][] lastSeen;
        float visTimer;
        /// <summary>Goes up each time the sides' sight is worked out, the only time the
        /// visibility grid changes: what reads it every frame can skip the frames between.</summary>
        public int VisVersion { get; private set; }

        // Every Foundry that joined `units`, in the order it joined (the dead are
        // skipped when asked, and swept out with the unit list), so a Digger heading
        // back with ore does not walk every unit on the map each tick.
        readonly List<Unit> foundries = new List<Unit>(8);
        int nextId = 1;
        Rng rng = new Rng(1);
        public Rng Rng => rng;

        /// <summary>NavMesh areas every agent may use; Rubble (ground under a boulder)
        /// is left out, and only Maulers add it back.</summary>
        public static int GroundAreas
        {
            get
            {
                int rubble = NavMesh.GetAreaFromName("Rubble"), vault = NavMesh.GetAreaFromName("Vault"), wall = NavMesh.GetAreaFromName("Wall");
                int m = NavMesh.AllAreas;
                if (rubble >= 0) m &= ~(1 << rubble);
                if (vault >= 0) m &= ~(1 << vault);
                if (wall >= 0) m &= ~(1 << wall);
                m &= ~(1 << MapGenerator.SanctuaryArea);   // the kept twin house's grounds: on foot only
                return m;
            }
        }

        /// <summary>A soldier's: the ground, and the low walls he vaults (the new combat's; on a map with none the
        /// same as GroundAreas).</summary>
        public static int FootAreas
        {
            get
            {
                int vault = NavMesh.GetAreaFromName("Vault");
                int m = GroundAreas | (1 << MapGenerator.SanctuaryArea);
                return vault < 0 ? m : m | (1 << vault);
            }
        }

        NavMeshSurface navSurface;
        float navRebuildIn = -1f, navRebuildNotBefore;
        AsyncOperation navRebuild;
        /// <summary>A path request asked now may be thrown away when this ends.</summary>
        public bool NavRebuilding => navRebuild != null && !navRebuild.isDone;

        /// <summary>The map's trees and bushes (may be empty on an old map).</summary>
        public Vegetation Plants { get; private set; }
        /// <summary>Craters: the match's own copy of the terrain heights.</summary>
        public GroundDeformer GroundShape { get; private set; }
        /// <summary>Which stretches of the NavMesh join up (see NearestReachable).</summary>
        public NavIslands Islands { get; private set; }

        int[] gridHead;
        /// <summary>Units the spatial hash holds: those after it were spawned since it was built.</summary>
        int gridCount;
        int[] gridNext = new int[1024];
        float gridCell = 8f;

        void Awake()
        {
            Instance = this;
            if (map == null) map = FindAnyObjectByType<MapInfo>();
            // Path requests share this many A* steps a frame. At Unity's default of 100
            // a long request took many frames, and a NavMesh rebuild landing in the
            // middle started it over: Maulers crossing a wood (felling trees, so
            // rebuilding the tiles every second or so) waited up to nine seconds for a
            // path and stood still meanwhile. A thousand finishes nearly all of them in
            // the frame they are asked for.
            NavMesh.pathfindingIterationsPerFrame = 1000;
            SizeGrids();

            // Crushed boulders rebuild NavMesh tiles at runtime. Work on a copy of
            // the baked data, before any agent is placed on it: rebuilding the
            // asset itself would carry a match's craters back into the project.
            navSurface = map != null ? map.GetComponent<NavMeshSurface>() : null;
            navLinksRead = false;   // read again from this match's surface
            NavSourceChecks = NavSourceMismatches = NavSourceFallbacks = 0;   // counters are per match
            if (navSurface != null && navSurface.navMeshData != null)
            {
                var copy = Instantiate(navSurface.navMeshData);
                navSurface.RemoveData();
                navSurface.navMeshData = copy;
                navSurface.AddData();
            }
            Islands = new NavIslands(() => navRebuild != null && !navRebuild.isDone, navSurface != null ? navSurface.agentTypeID : 0);

            if (map != null && map.terrain != null)
            {
                GroundShape = map.gameObject.AddComponent<GroundDeformer>();
                GroundShape.Init(map);
                GroundShape.Deformed += OnGroundDeformed;
            }
            Plants = map != null ? map.GetComponentInChildren<Vegetation>() : null;
        }

        /// <summary>The grids over the field keep their cells in metres, so a man sees and is found the same on a bigger
        /// one: it has more of them. The map stands before this wakes (MapRuntime).</summary>
        void SizeGrids()
        {
            float size = map != null ? map.mapSize : MapLayout.Pair.size;
            VIS = Mathf.RoundToInt(size / VisMetres);
            GRID = Mathf.RoundToInt(size / GridMetres);
            gridHead = new int[GRID * GRID];
            vis = new[] { new byte[VIS * VIS], new byte[VIS * VIS] };
            explored = new[] { new byte[VIS * VIS], new byte[VIS * VIS] };
            lastSeen = new[] { new float[VIS * VIS], new float[VIS * VIS] };
            foreach (var seen in lastSeen) Array.Fill(seen, -1f);
        }

        /// <summary>A plant or rock no longer blocks its ground: rebuild the NavMesh tiles
        /// there shortly (batched with anything else that changes meanwhile).</summary>
        public void RequestNavRebuild()
        {
            // Start a countdown only if none is running, so a Mauler ploughing through
            // a grove does not keep putting the rebuild off.
            if (navRebuildIn < 0f) navRebuildIn = 0.35f;
        }

        void OnGroundDeformed(Vector2 c, float radius)
        {
            // The new combat's sight and rounds see the crater's rim.
            if (Sight != null) Sight.Regrid(map, c, radius + 1f);
            foreach (var b in boulders)
                if (b != null && !b.smashed && (b.Pos - c).magnitude < radius + 0.5f)
                    b.transform.position += Vector3.up * GroundShape.LastChange(b.Pos);
            if (Plants != null) Plants.Resettle(GroundShape, c, radius);
        }

        /// <summary>What an explosion does to the battlefield itself: rocks close in
        /// break, trees are thrown over and may catch fire, and the ground takes a
        /// crater (not under structures or ore, which stand on flattened pads).</summary>
        public void Blast(Vector3 at, float radius, float craterRadius, float craterDepth, float ignite)
        {
            Vector2 c = new Vector2(at.x, at.z);
            BlastOre(at, radius);
            for (int i = boulders.Count - 1; i >= 0; i--)
            {
                var b = boulders[i];
                if (b == null || b.smashed) { boulders.RemoveAt(i); continue; }
                Vector2 d = b.Pos - c;
                if (d.magnitude > radius * 0.55f + b.Radius * 0.6f) continue;
                b.Smash();
                boulders.RemoveAt(i);
                RequestNavRebuild();
                Raise(new GameEvent
                {
                    kind = GameEventKind.Death, type = UnitType.Boulder, team = Neutral,
                    pos = new Vector3(b.Pos.x, map.HeightAt(b.Pos) + 0.5f, b.Pos.y),
                    dir = d.sqrMagnitude > 1e-4f ? new Vector3(d.x, 0f, d.y).normalized : Vector3.forward, scale = b.Radius
                });
            }
            if (Plants != null) Plants.Blast(this, at, radius, ignite);

            if (craterRadius > 0f && GroundShape != null && at.y - map.HeightAt(c) < 1.5f)
            {
                foreach (var u in units)
                {
                    if (u == null || u.dying || !(u.def.building || u.Type == UnitType.Ore)) continue;
                    if ((u.pos - c).magnitude < craterRadius + u.def.radius + 1f) return;
                }
                GroundShape.Crater(at, craterRadius, craterDepth);
            }
        }

        public void BeginMatch(uint seed)
        {
            BeginSides();      // who is here and who fights whom, before anything is taken in (GameWorld.Sides)
            Night = default;   // day unless GameBootstrap says otherwise (GameWorld.Night)
            ResetWhys();       // "say why" starts afresh (GameWorld.SayWhy)
            nightPhase = 0;
            rng = new Rng(seed);
            fireRng = new Rng(seed ^ 0xB0F1u);
            rosterRng = new Rng(seed ^ 0x5C0B7u);
            nextFireCheck = 0f;
            time = 0f;
            winner = -1;
            ResetStanding();
            cheated = false;
            matchSeed = seed;
            BeginTactical(seed);
            ReckoningTeam = -1;
            avengers.Clear();
            Crashes.Clear();
            running = true;
            standing = false;
            gridCell = MapSize / GRID;
            // FindObjectsByType's order is not fixed run to run: ids and list order taken from it made two runs of one
            // seed part at step 0. Sorted by what the map put where.
            var placed = FindObjectsByType<Unit>();
            System.Array.Sort(placed, PlacedOrder);
            foreach (var u in placed)
                if (u.def != null && !units.Contains(u))
                {
                    u.Init(this, u.def, SideFor(u.def, u.team), nextId++, true, u.transform.eulerAngles.y * Mathf.Deg2Rad);
                    units.Add(u);
                    if (u.Type == UnitType.Foundry) foundries.Add(u);
                }
            boulders.Clear();
            var rocks = FindObjectsByType<Boulder>();
            System.Array.Sort(rocks, (a, b) => ByPosition(a.transform.position, b.transform.position));
            foreach (var b in rocks)
                if (!b.smashed) boulders.Add(b);
            PlaceWalls();
            // Each side's pilot is drawn now, from the match's seed; the Mech's parts are
            // picked when it is called down (MechArmoury), against what the enemy fields then.
            for (int t = 0; t < sideCount; t++)
            {
                factions[t].design = MechParts.Generate(seed * 2654435761u ^ (0x6D656368u + (uint)t * 0x9E3779B9u));
                factions[t].designChosen = false;
                factions[t].armouryNote = "";
            }
            NamePilotsApart(seed);
            BeginMorale(seed);
            BeginOre(seed);
            BeginWounds(seed);
            BeginGuild();
            BeginSurvey();
            BeginRubble();
            RebuildGrid();
            Sight.Refresh(this, true);
            UpdateVisibility();
        }

        static int PlacedOrder(Unit a, Unit b)
        {
            int c = a.team.CompareTo(b.team);
            if (c == 0) c = (a.def != null ? (int)a.def.type : -1).CompareTo(b.def != null ? (int)b.def.type : -1);
            return c != 0 ? c : ByPosition(a.transform.position, b.transform.position);
        }

        static int ByPosition(Vector3 a, Vector3 b)
        {
            int c = a.x.CompareTo(b.x);
            if (c == 0) c = a.z.CompareTo(b.z);
            return c != 0 ? c : a.y.CompareTo(b.y);
        }

        public void Raise(GameEvent e) => Event?.Invoke(e);

        // ------------------------------------------------------------ lifecycle
        public Unit Spawn(UnitType type, int team, Vector2 pos, bool complete = true, float yaw = float.NaN)
        {
            var def = Defs.Get(type);
            team = SideFor(def, team);
            var prefab = def.Prefab(team);
            GameObject go = prefab != null
                ? Instantiate(prefab, map.Ground(pos), Quaternion.identity)
                : new GameObject(def.displayName);
            go.name = def.displayName;
            if (prefab == null) go.transform.position = map.Ground(pos);
            var u = go.GetComponent<Unit>();
            if (u == null) u = go.AddComponent<Unit>();
            if (float.IsNaN(yaw)) yaw = rng.Range(-PI, PI);
            u.Init(this, def, team, nextId++, complete, yaw);
            // The Returners raise their Yeomen at the second stripe, in the cape of the second oath (backlog 51c).
            if (type == UnitType.Yeoman) { u.rank = 2; u.hp = u.MaxHp; u.carriedCape = true; }
            units.Add(u);
            if (type == UnitType.Foundry) foundries.Add(u);
            if (type == UnitType.Ore) OreNodes.Add(u);
            if (def.building && complete && IsSide(team)) factions[team].supplyCap += def.supplyGive;
            if (Plants != null) Plants.ClearGrassUnder(u);
            if ((def.building || type == UnitType.Ore) && Islands != null) Islands.Invalidate(pos);   // it carves the NavMesh
            return u;
        }

        /// <param name="splash">A shell's burst at <paramref name="from"/> rather than a round
        /// striking home: it throws what it kills away from the burst.</param>
        public void Damage(Unit u, float dmg, Vector2 from, Unit source, bool splash = false)
        {
            // Not Untargetable: nobody aims at the wounded or a field hospital, yet a stray round or burst hurts them.
            if (u == null || u.dying || u.Immune) return;
            // A Mech's shield takes it first, then its armour.
            if (u.mech != null) dmg = u.mech.Absorb(dmg, splash);
            // The Armory's armour for its class (World/GameWorld.Roster).
            else dmg *= ArmourMul(u);
            if (dmg <= 0f) { u.lastDamagedT = time; return; }
            if (u.def.bodyRadius > 0f) u.Suppress(splash ? 0.5f : 0.12f);
            u.hp -= dmg;
            u.damageFlash = 1f;
            u.lastDamagedT = time;
            // No alarm for deserters (no longer the side's to defend), nor for a side's
            // Mech putting its own deserters down. An ally's hand is our own side's.
            bool ownSide = source != null && Allied(source.team, u.team);
            if (source != null && !ownSide && IsSide(source.team)) u.hurtBy = source.team;
            if (u.deserted) DeserterHit(u, source);
            if (IsSide(u.team) && !u.deserted && !ownSide)
            {
                bool near = false;
                foreach (var p in pings)
                    if (p.team == u.team && (p.pos - u.pos).sqrMagnitude < 30f * 30f) { near = true; break; }
                if (!near)
                {
                    pings.Add(new Ping { pos = u.pos, t = 0f, team = u.team });
                    Raise(new GameEvent { kind = GameEventKind.UnderAttack, unit = u, type = u.Type, team = u.team, pos = u.Ground });
                }
            }
            // Idle defenders retaliate against whatever just hit them.
            // (A soldier under the new rules answers for himself, and from where he has cover.)
            if (u.order == Order.Idle && !u.def.building && u.def.Armed && !u.def.Autonomous && !u.deserted && !ownSide && !(u.def.bodyRadius > 0f || u.def.harvester || StarForge.Sim.TacticalRules.IsTank(u.Type)))
            {
                var t = NearestEnemy(u, u.def.sight);
                // The nearest, not necessarily the shooter: its own pick, so it may give way.
                if (t != null) { u.order = Order.Attack; u.target = t; u.targetOrdered = false; }
            }
            if (u.hp <= 0f)
            {
                // Struck down, not killed (GameWorld.Wounds): no kill, no loss, no Death event till he dies.
                if (!u.wounded && TryWound(u, dmg, source, splash)) return;
                if (u.wounded) FinishedWounded++;
                if (source != null && !source.dying && IsSide(source.team) && !Allied(source.team, u.team)) source.CreditKill();
                Kill(u, from, source, splash);
            }
        }

        // ------------------------------------------------------------ wildfire at the walls
        // A structure a wildfire reaches can catch. While a burning plant's crown or a
        // burning patch of grass is at its walls, each second carries a small chance of
        // it catching, in proportion to how hard that fire is going. A fire that burns
        // up to a building delivers 7-20 heat-seconds at its walls (AgentPlay.
        // BuildingFireTrial), so a little under a third of them set it alight; a tree
        // blazing against it for a long while more often. Once alight it burns for a quarter of a minute
        // and loses 6-12% of its health -- enough to see on its bar, never enough to
        // bring it down (fire alone stops at 1 hp). Then it is safe for a while: what
        // was burning against it has burnt out. A separate stream of random numbers,
        // so a fire does not change what the rest of a seeded match draws.
        const float FireCheck = 0.5f;          // seconds between looks at each building
        public const float CatchRate = 0.025f; // chance per second of catching, at full heat
        const float FireReach = 1.5f;          // how far outside its footprint a fire reaches it
        Rng fireRng = new Rng(0xB0F1u);
        float nextFireCheck;

        void StructureFires(float dt)
        {
            // Burning ones burn down their share, spread over the time they burn.
            foreach (var u in units)
            {
                if (u == null || u.dying || u.burnUntil <= 0f) continue;
                if (time >= u.burnUntil)
                {
                    u.burnUntil = 0f;
                    u.burnDamageLeft = 0f;
                    u.burnSafeUntil = time + 45f;
                    continue;
                }
                float d = u.burnDamageLeft * Mathf.Min(1f, dt / (u.burnUntil - time));
                u.burnDamageLeft -= d;
                u.hp = Mathf.Max(Mathf.Min(u.hp, 1f), u.hp - d);
            }

            var veg = Plants;
            if (veg == null || veg.burning.Count + veg.burningGrass.Count == 0 || time < nextFireCheck) return;
            nextFireCheck = time + FireCheck;
            foreach (var u in units)
            {
                if (u == null || u.dying || !u.def.building || !IsSide(u.team)) continue;
                if (u.burnUntil > 0f || time < u.burnSafeUntil) continue;
                float heat = veg.FireNear(u.pos, u.def.radius + FireReach, time);
                if (heat < 0.1f) continue;
                if (fireRng.F01() >= 1f - Mathf.Exp(-CatchRate * heat * FireCheck)) continue;
                Ignite(u);
            }
        }

        /// <summary>Set a structure alight (see StructureFires).</summary>
        public void Ignite(Unit u)
        {
            if (u == null || u.dying || !u.def.building || u.burnUntil > 0f) return;
            u.burnStart = time;
            u.burnUntil = time + fireRng.Range(13f, 19f);
            u.burnDamageLeft = u.MaxHp * fireRng.Range(0.06f, 0.12f);
            Raise(new GameEvent { kind = GameEventKind.StructureIgnited, unit = u, type = u.Type, team = u.team, pos = u.Ground });
        }

        void Kill(Unit u, Vector2 from, Unit source, bool splash)
        {
            var d = u.def;
            if (!u.wounded) NoteLoss(u);   // a wounded man's was noted as he fell (TryWound)
            AddHulk(u);
            // Which way it goes down, and how hard: thrown away from a shell bursting
            // beside it (harder the closer), knocked back from whoever shot it.
            Vector2 away = u.pos - from;
            if (splash && away.sqrMagnitude > 0.04f) { u.killDir = away.normalized; u.killForce = Mathf.Lerp(1f, 0.45f, Saturate(away.magnitude / 4f)); }
            else if (source != null && (u.pos - source.pos).sqrMagnitude > 0.01f)
            {
                u.killDir = (u.pos - source.pos).normalized;
                u.killForce = source.Type == UnitType.Mauler || source.Type == UnitType.Mech || source.Type == UnitType.Lancer ||
                              source.Type == UnitType.Ironclad || source.Type == UnitType.Gorehorn || source.Type == UnitType.Rocketeer ? 0.8f : splash ? 0.9f : 0.25f;
            }
            // Not from the match's random stream: a draw here would shift everything a
            // seeded match draws after it.
            else { u.killDir = new Vector2(Mathf.Cos(u.id * 2.4f), Mathf.Sin(u.id * 2.4f)); u.killForce = 0.5f; }
            // A deserter its own side's Mech put down is no kill of the enemy's, nor is a man an ally's round found.
            bool byOwnSide = source != null && Allied(source.team, u.team);
            if (IsSide(u.team))
            {
                if (d.building && u.Complete) factions[u.team].supplyCap -= d.supplyGive;
                factions[u.team].lost++;
                int killer = byOwnSide ? -1 : KillerOf(u, source);
                if (killer >= 0) factions[killer].killed++;
                // A friend's burst (source is the man himself) is a loss like any other; only a Mech's
                // punishment is not.
                NoteLoss(u, byOwnSide && source != u);
                if (u.deserted)
                {
                    morale[u.team].deserters.Remove(u);
                    if (morale[u.team].deserters.Count == 0) morale[u.team].desertersGoneAt = time;
                    if (byOwnSide && source.team == u.team && source != u) morale[u.team].executed++;
                }
            }
            if (IsSide(u.team)) MechBookkeeping(u);
            if (d.type == UnitType.MechHunter && IsSide(u.team)) factions[u.team].hunterReadyAt = time + HunterWait;
            u.BeginDeath();
            float scale = d.type == UnitType.Mech ? 3.4f : d.building ? 2.6f : (d.type == UnitType.Mauler || d.heavyArmour ? 1.5f : 1f);
            // A wrecked structure or vehicle blasts what stands round it; infantry do not.
            // A Mech's reactor goes up like a small structure's worth of ordnance.
            if (d.type == UnitType.Mech)
            {
                Blast(u.Ground, 9f, 5.5f, 0.75f, 0.6f);
                foreach (var e in UnitsNear(u.pos, 8f).ToArray())
                    if (e != u && IsSide(e.team) && !e.def.building && !e.def.flying) Damage(e, 140f * (1f - Saturate((e.pos - u.pos).magnitude / 8f)), u.pos, null, true);
            }
            else if (d.building) { Blast(u.Ground, d.radius * 1.4f, 0f, 0f, 0.7f); PlanRubble(u); }   // its heavy chunks land and hurt (GameWorld.Rubble)
            else if (d.type == UnitType.Mauler || (d.heavyArmour && !d.organic)) Blast(u.Ground, 3.2f, 2.8f, 0.4f, 0.35f);
            // An aircraft falls on its way and strikes where it comes down (GameWorld.Air: BeginCrash, LandCrash;
            // its wreck falls the same: View/UnitWreck); a creature and a rifleman do not blow up.
            else if (d.flying && !d.organic)
            {
                if (TacticalRules.LegacyFriendlyFire) Blast(u.Ground, 1.8f, 1.4f, 0.2f, 0.25f);
                else BeginCrash(u);
            }
            else if (d.type == UnitType.Skimmer || d.type == UnitType.Worker || d.type == UnitType.Prospector) Blast(u.Ground, 2.2f, 2.0f, 0.25f, 0.2f);
            Raise(new GameEvent
            {
                kind = GameEventKind.Death, unit = u, type = d.type, team = u.team,
                // An aircraft bursts where it is hit, up in the air; it strikes the ground later (LandCrash).
                pos = d.flying && !d.organic && !TacticalRules.LegacyFriendlyFire ? AirPoint(u) : u.Ground + Vector3.up * (d.visualHeight * 0.4f), scale = scale,
                dir = new Vector3(u.killDir.x, 0f, u.killDir.y)
            });
        }

        public void Deplete(Unit node)
        {
            if (node == null || node.dying) return;
            node.BeginDeath();
            Raise(new GameEvent { kind = GameEventKind.Death, unit = node, type = node.Type, team = Neutral, pos = node.Ground + Vector3.up, scale = 0.7f });
        }

        /// <summary>Ore from nowhere, for trials (the player's key is <see cref="Cheat"/>). A match
        /// it was used in does not teach the AI's memory about the player.</summary>
        public void CheatOre(int team, int amount)
        {
            factions[team].ore += amount;
            cheated = true;
            Raise(new GameEvent { kind = GameEventKind.Notice, team = team, text = $"+{amount} ore" });
        }

        public void Deposit(int team, int amount)
        {
            factions[team].ore += amount;
            factions[team].oreMined += amount;
        }

        public void CompleteConstruction(Unit b)
        {
            factions[b.team].supplyCap += b.def.supplyGive;
            factions[b.team].structuresBuilt++;
            if (b.Type == UnitType.MechBay && IsSide(b.team))
            {
                var F = factions[b.team];
                F.bay = b;
                if (!F.mechDropped && F.mechDropAt < 0f) F.mechDropAt = time + MechDropDelay;
            }
            Raise(new GameEvent { kind = GameEventKind.StructureComplete, unit = b, type = b.Type, team = b.team, pos = b.Ground });
        }

        // ------------------------------------------------------------ tick
        /// <summary>For the benchmark: what the last Update cost, and the part of that
        /// spent in <see cref="Ticked"/> (the AIs and the Mech brains).</summary>
        public static float SimMs, TickedMs;
        static readonly System.Diagnostics.Stopwatch simWatch = new System.Diagnostics.Stopwatch();

        void Update()
        {
            if (!running || standing) return;
            float dt = Mathf.Min(Time.deltaTime, 0.1f);
            if (dt <= 0f) return;
            simWatch.Restart();
            time += dt;

            // A unit destroyed from outside (an editor trial, a scene coming down) is taken
            // out of the list below; reading its transform here threw and stopped the whole
            // tick, every frame.
            for (int i = 0; i < units.Count; i++)
            {
                var u = units[i];
                if (u != null) u.CachePosition();
            }
            RebuildGrid();

            bool anyRemoved = false;
            for (int i = 0; i < units.Count; i++)
            {
                var u = units[i];
                if (u == null) { anyRemoved = true; continue; }
                if (u.dying)
                {
                    u.deathTimer += dt;
                    float ttl = u.def.building ? 2.4f : 1.3f;
                    if (u.deathTimer > ttl)
                    {
                        if (u.def.building || u.Type == UnitType.Ore) Islands.Invalidate();   // its carving goes
                        Destroy(u.gameObject);
                        units[i] = null;
                        anyRemoved = true;
                    }
                    continue;
                }
                u.Tick(dt);
            }
            // Compaction shifts list indices and the spatial hash stores indices, so
            // rebuild it: projectiles and the AI commanders run after this point, and
            // a stale hash sends their queries past the end of the list or to the
            // wrong unit.
            if (anyRemoved)
            {
                units.RemoveAll(x => x == null);
                foundries.RemoveAll(x => x == null);
                RebuildGrid();
            }

            UpdateProjectiles(dt);
            TickCrashes(dt);
            TickRubble();
            TickCoverLooks(dt);
            TickSquads();
            TickSmoke();
            TickHulks();
            TickOre();
            CrushBoulders(dt);
            if (Plants != null) Plants.Tick(this, dt);
            StructureFires(dt);
            TickMechBays(dt);
            TickMorale();
            TickWounds(dt);
            TickGuild();
            TickSurvey();

            visTimer -= dt;
            if (visTimer <= 0f) { UpdateVisibility(); visTimer = 0.12f; }

            // Recount supply from live units plus everything still queued.
            foreach (var F in factions) F.supplyUsed = 0;
            foreach (var u in units)
            {
                // A deserter has left the army: it no longer counts against its side's supply. Nor does a man struck
                // down till he is mended (GameWorld.Wounds; held, it slowed the AI's wins 21% in the Full evaluation).
                if (u.dying || !IsSide(u.team) || u.deserted || u.wounded) continue;
                factions[u.team].supplyUsed += u.def.supplyCost;
                foreach (var q in u.queue) factions[u.team].supplyUsed += Defs.Get(q).supplyCost;
            }

            for (int i = pings.Count - 1; i >= 0; i--)
            {
                var p = pings[i];
                p.t += dt;
                if (p.t > 4f) pings.RemoveAt(i); else pings[i] = p;
            }

            if (Reckoning) TickReckoning(dt);
            if (winner < 0) CheckStanding();

            float beforeTicked = (float)simWatch.Elapsed.TotalMilliseconds;
            Ticked?.Invoke(dt);
            SimMs = (float)simWatch.Elapsed.TotalMilliseconds;
            TickedMs = SimMs - beforeTicked;
        }

        // ------------------------------------------------------------ walls
        /// <summary>Under the new combat, the map's low walls and ruins, placed now (MapGenerator.PlaceCover):
        /// the map was built before the combat was chosen. The NavMesh is rebuilt with them on it, and any
        /// that cut a base off from the other or from ore are taken away again. The old combat places none.</summary>
        void PlaceWalls()
        {
            Walls.Clear();
            Ditches.Clear();
            CoverPlaced = null;
            ResetSanctuary();
            if (map != null && map.transform.Find("Cover") != null) MapGenerator.CoverRoot(map, true);
            if (map == null || navSurface == null) return;
            var rt = map.GetComponent<MapRuntime>();
            if (rt == null || rt.kit == null) return;
            uint mapSeed = MapRuntime.LastSeed != 0 ? MapRuntime.LastSeed : matchSeed;
            // The kept twin house first (GameWorld.Sanctuary): the ditches and the cover keep off its ground.
            PlaceSanctuary(rt.kit, mapSeed);
            // Ditches first: dug into the match's ground before the NavMesh is rebuilt over them.
            MapGenerator.DigDitches(map, GroundShape, mapSeed, Ditches);
            CoverPlaced = MapGenerator.PlaceCover(map, rt.kit, mapSeed, Walls, Ditches, CloistersWanted(mapSeed), Sanct != null ? Sanct.piece : null,
                                                  rules.fieldWalls.Count > 0 ? rules.fieldWalls : null);
            MapGenerator.ClearSanctuaryReserve();
            CoverPlaced.ditches = Ditches.Count;
            if (Walls.Count > 0 || Ditches.Count > 0 || Sanct != null)
            {
                // The data it replaces is Awake's copy: a match's own.
                MapGenerator.Rebuild(navSurface);
                // A way cut with the house standing: the house goes first (the cover alone cut 0 of 200 seeds), then
                // whatever cover still cuts one.
                // A court no soldier can walk into goes the same way.
                if (Sanct != null && (MapGenerator.CoverCut(map, out _) || MapGenerator.CourtsCut(map, Sanct))) { DropSanctuary(); MapGenerator.Rebuild(navSurface); SanctuaryDropped++; }
                CoverPlaced.dropped = MapGenerator.OpenCutWays(map, navSurface, Walls);
                CoverPlaced.walls = Walls.Count;
                Islands.Invalidate();
            }
            Sight?.SetWalls(SightRuns());
            Debug.Log($"[StarForge] cover: {CoverPlaced}");
        }

        readonly List<Unity.AI.Navigation.NavMeshModifierVolume> wallVolumes = new List<Unity.AI.Navigation.NavMeshModifierVolume>(8);

        /// <summary>A Mauler or a Mech drives through a wall: the piece goes down, its ground is free.</summary>
        void CrushWalls(Unit u)
        {
            float reach = (u.mech != null ? u.agent.radius : u.def.radius) * 0.8f;
            for (int i = Walls.Count - 1; i >= 0; i--)
            {
                var w = Walls[i];
                if (w.smashed || w.Distance(u.pos) > reach + w.half) continue;
                var piece = w.piece;
                foreach (var o in Walls)
                    if (o.piece == piece && !o.smashed)
                    {
                        o.smashed = true;
                        Vector2 m = o.Mid;
                        Raise(new GameEvent
                        {
                            kind = GameEventKind.Death, type = UnitType.Boulder, team = Neutral, pos = new Vector3(m.x, o.top - o.height * 0.5f, m.y),
                            dir = new Vector3(Mathf.Sin(u.yaw), 0f, Mathf.Cos(u.yaw)), scale = 0.9f
                        });
                    }
                if (piece != null)
                {
                    piece.GetComponentsInChildren(wallVolumes);   // kept list: the array form allocates per crushed piece
                    foreach (var vol in wallVolumes) vol.enabled = false;
                    wallVolumes.Clear();
                    piece.SetActive(false);
                }
                RequestNavRebuild();
            }
        }

        // ------------------------------------------------------------ boulders
        /// <summary>Maulers drive through rocks and break them. Crushed rocks free
        /// their ground, so the NavMesh tiles under them are rebuilt shortly after
        /// (batched, and in the background).</summary>
        void CrushBoulders(float dt)
        {
            if (boulders.Count > 0 || Walls.Count > 0)
                foreach (var u in units)
                {
                    if (u == null || u.dying || (u.Type != UnitType.Mauler && u.Type != UnitType.Mech) || u.agent == null || !u.agent.enabled) continue;
                    if (u.agent.velocity.sqrMagnitude < 0.25f) continue;
                    if (Walls.Count > 0) CrushWalls(u);
                    for (int i = boulders.Count - 1; i >= 0; i--)
                    {
                        var b = boulders[i];
                        if (b == null || b.smashed) { boulders.RemoveAt(i); continue; }
                        float reach = (u.mech != null ? u.agent.radius : u.def.radius) * 0.8f + b.Radius * 0.75f;
                        if ((b.Pos - u.pos).sqrMagnitude > reach * reach) continue;
                        Vector3 at = new Vector3(b.Pos.x, map.HeightAt(b.Pos), b.Pos.y);
                        b.Smash();
                        boulders.RemoveAt(i);
                        RequestNavRebuild();
                        Raise(new GameEvent
                        {
                            kind = GameEventKind.Death, type = UnitType.Boulder, team = Neutral, pos = at + Vector3.up * 0.5f,
                            dir = new Vector3(Mathf.Sin(u.yaw), 0f, Mathf.Cos(u.yaw)), scale = b.Radius
                        });
                    }
                }

            TickNavRebuild(dt);
        }

        /// <summary>The batched NavMesh rebuild a crush (or a felled tree) asked for. The package's CollectSources built
        /// a new ~140 KB source list a rebuild (at most one every 1.5 s of game time; a profiler blamed it on
        /// CrushBoulders, backlog 73): CollectNavSources keeps the lists (backlog 75).</summary>
        void TickNavRebuild(float dt)
        {
            if (navRebuildIn >= 0f && (navRebuild == null || navRebuild.isDone))
            {
                navRebuildIn -= dt;
                // Every rebuild takes the path from any unit whose way ran over the tiles
                // it changes; so no more than one every second and a half, however fast a
                // Mauler goes through a wood.
                if (navRebuildIn < 0f && time < navRebuildNotBefore) navRebuildIn = 0f;
                else if (navRebuildIn < 0f && navSurface != null && navSurface.navMeshData != null)
                {
                    navRebuild = (Repeatable & RepeatNav) != 0 && RebuildNavNow() ? null : UpdateNavAsync();
                    NavRebuildsStarted++;
                    navRebuildNotBefore = time + 1.5f;
                    Islands.Invalidate();
                }
            }
        }

        // ---- The rebuild's source list in kept lists (backlog 75). NavMeshSurface.UpdateNavMesh/CollectSources builds a new
        // ~140 KB list (and its markups) every rebuild; this is its Children-mode CollectSources into lists kept here, the
        // package's own private steps called by reflection so they stay the package's. Any difference from the package
        // (another collect mode, a method gone after a package update) falls back to the package's path.
        // NavSourcesOwn is the A/B; NavSourcesVerify compares every collection with SurfaceSources and counts (trials).
        public static bool NavSourcesOwn = true, NavSourcesVerify;
        public static int NavSourceChecks, NavSourceMismatches, NavSourceFallbacks;
        static readonly List<NavMeshBuildSource> navSources = new List<NavMeshBuildSource>(4096);
        static readonly List<NavMeshBuildMarkup> navMarkups = new List<NavMeshBuildMarkup>(256);
        static readonly List<NavMeshModifier> navModifiers = new List<NavMeshModifier>(256);
        static readonly Dictionary<GameObject, bool> navHas = new Dictionary<GameObject, bool>(64);
        static readonly object[] navArg1 = new object[1], navArgBounds = new object[1];
        static readonly System.Reflection.BindingFlags NonPublicInst = System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic;
        static readonly System.Reflection.MethodInfo SurfaceVolumes = typeof(NavMeshSurface).GetMethod("AppendModifierVolumes", NonPublicInst, null, new[] { typeof(List<NavMeshBuildSource>).MakeByRefType() }, null);
        static readonly System.Reflection.MethodInfo SurfaceTrees = typeof(NavMeshSurface).GetMethod("AppendTerrainTrees", NonPublicInst, null, new[] { typeof(List<NavMeshBuildSource>) }, null);

        /// <summary>Own CollectSources into the kept list (valid until the next call), or null where the package's own must run.</summary>
        List<NavMeshBuildSource> CollectNavSources()
        {
            var s = navSurface;
            if (!NavSourcesOwn || s == null || s.collectObjects != CollectObjects.Children || SurfaceVolumes == null) return null;
            var src = navSources; src.Clear();
            var markups = navMarkups; markups.Clear();
            var mods = navModifiers;
            s.GetComponentsInChildren(mods);   // active ones only, as the package's; it clears the list first
            for (int i = 0; i < mods.Count; i++)
            {
                var m = mods[i];
                if (!m.isActiveAndEnabled) continue;
                if ((s.layerMask & (1 << m.gameObject.layer)) == 0) continue;
                if (!m.AffectsAgentType(s.agentTypeID)) continue;
                var markup = new NavMeshBuildMarkup();
                markup.root = m.transform;
                markup.overrideArea = m.overrideArea;
                markup.area = m.area;
                markup.ignoreFromBuild = m.ignoreFromBuild;
                markup.applyToChildren = m.applyToChildren;
                markup.overrideGenerateLinks = m.overrideGenerateLinks;
                markup.generateLinks = m.generateLinks;
                markups.Add(markup);
            }
            mods.Clear();
            NavMeshBuilder.CollectSources(s.transform, s.layerMask, s.useGeometry, s.defaultArea, NavSurfaceLinks(s), markups, false, src);
            if (SurfaceTrees != null) { navArg1[0] = src; SurfaceTrees.Invoke(s, navArg1); }   // null where the package compiled it out
            if (s.ignoreNavMeshAgent) RemoveNavSourcesWith<NavMeshAgent>(src);
            if (s.ignoreNavMeshObstacle) RemoveNavSourcesWith<NavMeshObstacle>(src);
            navHas.Clear();
            navArg1[0] = src;
            SurfaceVolumes.Invoke(s, navArg1);   // its `ref List`: the same list comes back
            var res = (List<NavMeshBuildSource>)navArg1[0];
            navArg1[0] = null;
            return res;
        }

        // The surface's generateLinks (a private field here), read once.
        static bool navLinksRead, navLinks;
        static bool NavSurfaceLinks(NavMeshSurface s)
        {
            if (!navLinksRead)
            {
                var f = typeof(NavMeshSurface).GetField("m_GenerateLinks", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
                navLinks = f != null && (bool)f.GetValue(s);
                navLinksRead = true;
            }
            return navLinks;
        }

        /// <summary>The package's RemoveSourcesOfObjectsWith, with a kept dictionary and no closure (a source of an object holding a T is dropped).</summary>
        static void RemoveNavSourcesWith<T>(List<NavMeshBuildSource> list) where T : Component
        {
            navHas.Clear();
            int w = 0;
            for (int r = 0; r < list.Count; r++)
            {
                var x = list[r];
                bool drop = false;
                if (x.component != null)
                {
                    var go = x.component.gameObject;
                    if (!navHas.TryGetValue(go, out drop)) { drop = go.TryGetComponent<T>(out _); navHas.Add(go, drop); }
                }
                if (!drop) list[w++] = x;
            }
            list.RemoveRange(w, list.Count - w);
        }

        Bounds NavBoundsFor(List<NavMeshBuildSource> sources)
        {
            if (navSurface.collectObjects == CollectObjects.Volume)
                return new Bounds(navSurface.center, new Vector3(Mathf.Abs(navSurface.size.x), Mathf.Abs(navSurface.size.y), Mathf.Abs(navSurface.size.z)));
            navArgBounds[0] = sources;
            return (Bounds)SurfaceBounds.Invoke(navSurface, navArgBounds);
        }

        /// <summary>UpdateNavMesh's asynchronous rebuild over the kept source list (the package's own path when it cannot).</summary>
        AsyncOperation UpdateNavAsync()
        {
            var own = SurfaceBounds != null ? CollectNavSources() : null;
            if (own == null) { NavSourceFallbacks++; return navSurface.UpdateNavMesh(navSurface.navMeshData); }
            if (NavSourcesVerify) VerifyNavSources(own);
            return NavMeshBuilder.UpdateNavMeshDataAsync(navSurface.navMeshData, navSurface.GetBuildSettings(), own, NavBoundsFor(own));
        }

        /// <summary>Compares a collected list with the package's, element by element (shape, transform, size, area, component, source object, links).</summary>
        void VerifyNavSources(List<NavMeshBuildSource> own)
        {
            var pkg = (List<NavMeshBuildSource>)SurfaceSources.Invoke(navSurface, null);
            NavSourceChecks++;
            int bad = pkg.Count != own.Count ? 1 : 0;
            for (int i = 0; i < own.Count && i < pkg.Count; i++)
            {
                var a = own[i]; var b = pkg[i];
                if (a.shape != b.shape || !a.transform.Equals(b.transform) || !a.size.Equals(b.size) || a.area != b.area ||
                    a.component != b.component || a.sourceObject != b.sourceObject || a.generateLinks != b.generateLinks) bad++;
            }
            if (bad > 0) { NavSourceMismatches++; Debug.LogWarning($"[GameWorld] NavMesh sources differ from the package's at {time:0.0}s: {own.Count} own, {pkg.Count} package, {bad} bad"); }
        }

        // The surface's own source list and bounds (internal in com.unity.ai.navigation; UpdateNavMesh's first half).
        static readonly System.Reflection.MethodInfo SurfaceSources = typeof(NavMeshSurface).GetMethod("CollectSources",
            System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic, null, Type.EmptyTypes, null);
        static readonly System.Reflection.MethodInfo SurfaceBounds = typeof(NavMeshSurface).GetMethod("CalculateWorldBounds",
            System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
        static bool warnedNavNow;

        /// <summary>RepeatNav: the same incremental rebuild UpdateNavMesh starts on worker threads, done in this step
        /// (the asynchronous one lands after however many frames the threads take). False only when the surface's
        /// internals are not there (then the caller goes asynchronous).</summary>
        bool RebuildNavNow()
        {
            if (SurfaceSources == null || SurfaceBounds == null)
            {
                if (!warnedNavNow) Debug.LogWarning("[GameWorld] NavMeshSurface.CollectSources/CalculateWorldBounds not found: NavMesh rebuilds stay asynchronous");
                warnedNavNow = true;
                return false;
            }
            var sw = System.Diagnostics.Stopwatch.StartNew();   // its cost, for the report (decides nothing)
            var sources = CollectNavSources();
            if (sources == null) { NavSourceFallbacks++; sources = (List<NavMeshBuildSource>)SurfaceSources.Invoke(navSurface, null); }
            else if (NavSourcesVerify) VerifyNavSources(sources);
            var bounds = NavBoundsFor(sources);
            if (!NavMeshBuilder.UpdateNavMeshData(navSurface.navMeshData, navSurface.GetBuildSettings(), sources, bounds))
                Debug.LogWarning($"[GameWorld] synchronous NavMesh rebuild at {time:0.0}s failed");
            NavRebuildsNow++;
            NavRebuildNowMsMax = Mathf.Max(NavRebuildNowMsMax, (float)sw.Elapsed.TotalMilliseconds);
            return true;
        }

        // ------------------------------------------------------------ spatial hash
        void RebuildGrid()
        {
            Array.Fill(gridHead, -1);
            if (gridNext.Length < units.Count) gridNext = new int[units.Count * 2];
            for (int i = 0; i < units.Count; i++)
            {
                var u = units[i];
                if (u == null || u.dying) continue;
                int c = CellIndex(u.pos);
                gridNext[i] = gridHead[c];
                gridHead[c] = i;
            }
            gridCount = units.Count;
        }

        int CellIndex(Vector2 p)
        {
            int x = ClampI((int)(p.x / gridCell), 0, GRID - 1);
            int z = ClampI((int)(p.y / gridCell), 0, GRID - 1);
            return z * GRID + x;
        }

        void CellRange(Vector2 p, float r, out int x0, out int x1, out int z0, out int z1)
        {
            x0 = ClampI((int)((p.x - r) / gridCell), 0, GRID - 1);
            x1 = ClampI((int)((p.x + r) / gridCell), 0, GRID - 1);
            z0 = ClampI((int)((p.y - r) / gridCell), 0, GRID - 1);
            z1 = ClampI((int)((p.y + r) / gridCell), 0, GRID - 1);
        }

        // ------------------------------------------------------------ queries
        public float GroundY(Vector2 p) => map.HeightAt(p);

        /// <summary>The enemy of <paramref name="u"/> nearest by its edge within
        /// <paramref name="reach"/> -- what it can shoot from where it stands (the range test
        /// takes off the target's radius, so a Foundry or a bay whose middle is past
        /// <paramref name="reach"/> may still be in it) -- or null. With
        /// <paramref name="fightsBackOnly"/>, only what can hurt it (<see cref="FightsBack"/>).</summary>
        public Unit NearestEnemyInReach(Unit u, float reach, bool fightsBackOnly)
        {
            Unit best = null;
            float bestD = reach + 1e-3f;
            CellRange(u.pos, reach + LargestRadius, out int x0, out int x1, out int z0, out int z1);
            for (int z = z0; z <= z1; z++)
                for (int x = x0; x <= x1; x++)
                    for (int i = gridHead[z * GRID + x]; i >= 0; i = gridNext[i])
                    {
                        var o = i < units.Count ? units[i] : null;
                        if (o == null || o.dying || !AtWar(u.team, o.team) || o.Untargetable || !CanHit(u, o)) continue;
                        // Seen, and no line over the kept twin house's grounds (a gun locked across it stood silent).
                        if (!Sees(u.team, o) || SanctBlocks(u, o)) continue;
                        if (fightsBackOnly && !FightsBack(o)) continue;
                        float within = reach + o.def.radius;
                        float d2 = (o.pos - u.pos).sqrMagnitude;
                        if (d2 > within * within) continue;
                        float d = Mathf.Sqrt(d2) - o.def.radius;
                        if (d < bestD) { bestD = d; best = o; }
                    }
            return best;
        }

        /// <summary>The widest footprint (Foundry, Workshop: 5 m), with room to spare.</summary>
        const float LargestRadius = 6f;

        /// <summary>Hurts what shoots at it: a soldier, a tank, a Skimmer, a finished tower or
        /// bay, a Mech -- not a Digger (its cutter reaches two metres), a structure without a
        /// gun, or a tower still going up (it cannot fire until it stands).</summary>
        public static bool FightsBack(Unit e) => e.def.Armed && e.Complete && e.Type != UnitType.Worker;

        public Unit NearestEnemy(Unit u, float radius)
        {
            Unit best = null;
            float bestD = radius * radius;
            CellRange(u.pos, radius, out int x0, out int x1, out int z0, out int z1);
            for (int z = z0; z <= z1; z++)
                for (int x = x0; x <= x1; x++)
                    for (int i = gridHead[z * GRID + x]; i >= 0; i = gridNext[i])
                    {
                        var o = i < units.Count ? units[i] : null;
                        if (o == null || o.dying || !AtWar(u.team, o.team) || o.Untargetable || !CanHit(u, o)) continue;
                        // Seen, and no line over the kept twin house's grounds (a gun locked across it stood silent).
                        if (!Sees(u.team, o) || SanctBlocks(u, o)) continue;
                        float d = (o.pos - u.pos).sqrMagnitude;
                        if (d < bestD) { bestD = d; best = o; }
                    }
            return best;
        }

        /// <summary>Every live enemy of <paramref name="u"/> (no neutral, no ally) within
        /// <paramref name="radius"/> of it, into <paramref name="into"/>.</summary>
        public void EnemiesNear(Unit u, float radius, List<Unit> into)
        {
            into.Clear();
            CellRange(u.pos, radius, out int x0, out int x1, out int z0, out int z1);
            float r2 = (radius + 3f) * (radius + 3f);
            for (int z = z0; z <= z1; z++)
                for (int x = x0; x <= x1; x++)
                    for (int i = gridHead[z * GRID + x]; i >= 0; i = gridNext[i])
                    {
                        var o = i < units.Count ? units[i] : null;
                        if (o == null || o.dying || !AtWar(u.team, o.team)) continue;
                        if ((o.pos - u.pos).sqrMagnitude <= r2) into.Add(o);
                    }
        }

        readonly List<Unit> nearScratch = new List<Unit>(64);

        /// <summary>Every live unit or structure within <paramref name="radius"/> of a point
        /// (a shared list: use it before asking again).</summary>
        public List<Unit> UnitsNear(Vector2 p, float radius)
        {
            nearScratch.Clear();
            CellRange(p, radius, out int x0, out int x1, out int z0, out int z1);
            for (int z = z0; z <= z1; z++)
                for (int x = x0; x <= x1; x++)
                    for (int i = gridHead[z * GRID + x]; i >= 0; i = gridNext[i])
                    {
                        var o = i < units.Count ? units[i] : null;
                        if (o == null || o.dying) continue;
                        if ((o.pos - p).magnitude <= radius + o.def.radius) nearScratch.Add(o);
                    }
            return nearScratch;
        }

        /// <summary>The entity under a ground point; the tightest fit wins so a unit
        /// standing on a structure is still pickable.</summary>
        public Unit Pick(Vector2 p, float extra = 0f)
        {
            Unit best = null;
            float bestScore = 1e30f;
            CellRange(p, 6f + extra, out int x0, out int x1, out int z0, out int z1);
            for (int z = z0; z <= z1; z++)
                for (int x = x0; x <= x1; x++)
                    for (int i = gridHead[z * GRID + x]; i >= 0; i = gridNext[i])
                    {
                        var o = i < units.Count ? units[i] : null;
                        if (o == null || o.dying) continue;
                        float d = (o.pos - p).magnitude;
                        if (d > o.def.radius + extra) continue;
                        float score = d - o.def.radius;
                        if (score < bestScore) { bestScore = score; best = o; }
                    }
            return best;
        }

        public Unit NearestDropoff(Unit u)
        {
            Unit best = null;
            float bestD = 1e30f;
            foreach (var o in foundries)
            {
                if (o == null || o.dying || o.team != u.team || !o.Complete) continue;
                float d = (o.pos - u.pos).sqrMagnitude;
                if (d < bestD) { bestD = d; best = o; }
            }
            return best;
        }

        readonly List<(float d, Unit n)> nodeCand = new List<(float, Unit)>(64);
        /// <summary>How far a Digger whose ore ran out looks for more by itself.</summary>
        public const float NextOreReach = 80f;

        /// <summary>Nearest ore with a bias toward lightly worked nodes, so a mineral
        /// line spreads out instead of stacking every Digger on one crystal. Within 40 m, else within
        /// `NextOreReach` (the ore lies scattered since 2026-11-25: "anywhere" walked a Digger whose
        /// seam ran dry across the map to a lone outcrop by the enemy's base); none further.</summary>
        public Unit NearestFreeNode(Vector2 near, int team)
        {
            nodeCand.Clear();
            foreach (var o in units)
            {
                if (o == null || o.dying || o.Type != UnitType.Ore || o.oreLeft <= 0) continue;
                float d = (o.pos - near).magnitude;
                if (d < 40f) nodeCand.Add((d, o));
            }
            if (nodeCand.Count == 0)
                foreach (var o in units)
                    if (o != null && !o.dying && o.Type == UnitType.Ore && o.oreLeft > 0 && (o.pos - near).sqrMagnitude < NextOreReach * NextOreReach)
                        nodeCand.Add(((o.pos - near).magnitude, o));
            if (nodeCand.Count == 0) return null;
            nodeCand.Sort((a, b) => a.d.CompareTo(b.d));
            if (nodeCand.Count > 64) nodeCand.RemoveRange(64, nodeCand.Count - 64);

            Unit best = null;
            float bestScore = 1e30f;
            foreach (var (d, n) in nodeCand)
            {
                int load = 0;
                foreach (var w in units)
                    if (w != null && !w.dying && w.team == team && w.def.harvester && w.harvestNode == n) load++;
                float score = d + load * 6f;
                if (score < bestScore) { bestScore = score; best = n; }
            }
            return best;
        }

        /// <summary>The nearest NavMesh to <paramref name="p"/> -- anywhere, including a
        /// patch no unit can get onto (a plateau top, a clearing ringed by trees and
        /// boulders). To send a unit somewhere, use <see cref="NearestReachable(Unit, Vector2)"/>.</summary>
        public Vector2 NearestWalkable(Vector2 p, float maxDistance = 48f)
        {
            if (NavMesh.SamplePosition(map.Ground(p), out var hit, maxDistance, GroundAreas))
                return new Vector2(hit.position.x, hit.position.z);
            return p;
        }

        /// <summary>Editor A/B only: send units to the nearest NavMesh anywhere again, as
        /// before NavIslands, to measure what reachable goals are worth.</summary>
        public static bool ReachabilityOff;

        /// <summary>The nearest point to <paramref name="p"/> that a unit standing at
        /// <paramref name="from"/> can walk to: <paramref name="p"/> itself when it is on
        /// the NavMesh and that joins the unit's, else the closest point of the unit's own
        /// stretch of it (NavIslands). Sent to the nearest NavMesh anywhere, a unit could
        /// get a partial path, walk to its end and stand there. <paramref name="rubble"/>:
        /// for a Mauler, which drives through boulders and trunks.</summary>
        public Vector2 NearestReachable(Vector2 from, Vector2 p, bool rubble = false)
        {
            if (!ReachabilityOff && Islands != null &&
                Islands.TryNearest(from, p, rubble ? NavIslands.WithRubble : NavIslands.Ground, out var q)) return q;
            return NearestWalkable(p);
        }

        public Vector2 NearestReachable(Unit u, Vector2 p) => NearestReachable(u.pos, p, DrivesThroughRubble(u));

        /// <summary>Whether a unit standing at <paramref name="from"/> can walk to
        /// <paramref name="p"/> (to the NavMesh under it, or nearest it).</summary>
        public bool Reaches(Vector2 from, Vector2 p, bool rubble = false) =>
            ReachabilityOff || Islands == null || Islands.Connected(from, p, rubble ? NavIslands.WithRubble : NavIslands.Ground);

        public bool Reaches(Unit u, Vector2 p) => Reaches(u.pos, p, DrivesThroughRubble(u));

        /// <summary>Whether a unit put down at <paramref name="p"/> stands on the ground the bases
        /// share (the largest stretch of the NavMesh): judged where the ground NavMesh within
        /// 1.5 m puts it (<paramref name="at"/>), on islands brought up to date first if a
        /// structure has carved since.</summary>
        public bool OnMainGround(Vector2 p, out Vector2 at)
        {
            if (!GroundPoint(p, out at)) return false;
            return ReachabilityOff || Islands == null || Islands.OnMain(at, NavIslands.Ground);
        }

        /// <summary>The ground NavMesh (no Rubble) within 1.5 m of <paramref name="p"/>: where a
        /// unit put down there stands. False, and <paramref name="at"/> = p, when there is none.</summary>
        public bool GroundPoint(Vector2 p, out Vector2 at)
        {
            at = p;
            if (!NavMesh.SamplePosition(map.Ground(p), out var hit, 1.5f, GroundAreas)) return false;
            at = new Vector2(hit.position.x, hit.position.z);
            return true;
        }

        /// <summary>Productions this match whose first free exit spot was off the ground the
        /// bases share, so the unit came out elsewhere (Unit.UpdateProduction).</summary>
        public int ExitsMovedOffPocket { get; set; }

        // By type, not by mask: the heavies' mask leaves out the sanctuary's grounds (MapGenerator.SanctuaryArea).
        static bool DrivesThroughRubble(Unit u) => u.agent != null && (u.Type == UnitType.Mauler || u.Type == UnitType.Mech);

        public bool Walkable(Vector2 p, float tolerance = 0.5f)
        {
            if (!map.InBounds(p, 1f)) return false;
            if (!NavMesh.SamplePosition(map.Ground(p), out var hit, 1.5f, GroundAreas)) return false;
            return new Vector2(hit.position.x - p.x, hit.position.z - p.y).sqrMagnitude <= tolerance * tolerance;
        }

        public bool HasComplete(int team, UnitType t)
        {
            foreach (var u in units)
                if (u != null && !u.dying && u.team == team && u.Type == t && u.Complete) return true;
            return false;
        }

        /// <summary>Whether a structure fits here. With a side in <paramref name="team"/> its site plans block too, and its
        /// allies' (GameWorld.Guild; a foe's are not its to know). <paramref name="overMen"/>: men and vehicles standing
        /// there do not block (a plan is pegged over them; they step off when its Digger comes).
        /// <paramref name="ignore"/>: the plan being raised.</summary>
        public bool CanPlace(UnitType what, Vector2 where, int team = -1, bool overMen = false, BuildPlan ignore = null)
        {
            var D = Defs.Get(what);
            float r = D.radius;
            if (IsSide(team))
                foreach (var q in Plans)
                {
                    if (q == ignore || !Allied(q.team, team)) continue;
                    float needQ = r + q.Def.radius + 1f;
                    if ((q.pos - where).sqrMagnitude < needQ * needQ) return false;
                }
            if (!map.InBounds(where, r + 2f)) return false;
            // Nothing built on the kept twin house or before its gates (a footprint there closed a gate).
            if (Sanct != null && Sanct.DistanceToPlan(where) < r + 2f) return false;
            float hMin = 1e9f, hMax = -1e9f;
            for (int ring = 0; ring <= 2; ring++)
            {
                float rr = r * ring * 0.5f;
                int n = ring == 0 ? 1 : 10;
                for (int i = 0; i < n; i++)
                {
                    float a = TAU * i / n;
                    var p = where + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * rr;
                    if (!Walkable(p, 0.6f)) return false;
                    float h = map.HeightAt(p);
                    // Units wade into the shallows; foundations need dry ground.
                    if (h < map.waterLevel + 0.25f) return false;
                    hMin = Mathf.Min(hMin, h); hMax = Mathf.Max(hMax, h);
                }
            }
            if (hMax - hMin > 1.3f) return false;

            CellRange(where, r + 7f, out int x0, out int x1, out int z0, out int z1);
            for (int z = z0; z <= z1; z++)
                for (int x = x0; x <= x1; x++)
                    for (int i = gridHead[z * GRID + x]; i >= 0; i = gridNext[i])
                    {
                        var o = i < units.Count ? units[i] : null;
                        if (o == null || o.dying || o.def.flying || (overMen && o.def.IsMobile)) continue;
                        float need = r + o.def.radius + (o.def.building || o.def.neutral ? 1f : -0.35f);
                        if ((o.pos - where).sqrMagnitude < need * need) return false;
                    }
            // Raised since the hash was built (this tick) is not in it: two sites the AI ordered
            // in one pass could go up on top of each other.
            for (int i = gridCount; i < units.Count; i++)
            {
                var o = units[i];
                if (o == null || o.dying || o.def.flying || (overMen && o.def.IsMobile)) continue;
                float need = r + o.def.radius + (o.def.building || o.def.neutral ? 1f : -0.35f);
                if ((o.pos - where).sqrMagnitude < need * need) return false;
            }
            return what != UnitType.FieldHospital || WayRoundHospital(where);   // last: 216 NavMesh samples
        }

        // ------------------------------------------------------------ visibility
        public bool Visible(int team, Vector2 p)
        {
            int x = (int)(p.x / VisCell), z = (int)(p.y / VisCell);
            if (x < 0 || z < 0 || x >= VIS || z >= VIS || !IsSide(team)) return false;
            return vis[team][z * VIS + x] > 0;
        }

        public bool Explored(int team, Vector2 p)
        {
            int x = (int)(p.x / VisCell), z = (int)(p.y / VisCell);
            if (x < 0 || z < 0 || x >= VIS || z >= VIS || !IsSide(team)) return false;
            return explored[team][z * VIS + x] != 0;
        }

        public float Staleness(int team, Vector2 p)
        {
            int x = (int)(p.x / VisCell), z = (int)(p.y / VisCell);
            if (x < 0 || z < 0 || x >= VIS || z >= VIS || !IsSide(team)) return 1e9f;
            float t = lastSeen[team][z * VIS + x];
            return t < 0f ? 1e9f : time - t;
        }

        public byte VisibleCell(int team, int x, int z) => vis[team][z * VIS + x];
        public byte ExploredCell(int team, int x, int z) => explored[team][z * VIS + x];

        void UpdateVisibility()
        {
            UpdateSight();
        }

        // ------------------------------------------------------------ combat
        /// <summary>A tower's or a bay gun's muzzle: how high, how far forward (Fire, TowerOpen).</summary>
        static (float up, float forward) StructureMuzzle(UnitType type) => type == UnitType.MechBay ? (MechBayMuzzleHeight, 1.9f) : (1.78f, 1.75f);

        public void Fire(Unit shooter, Unit target)
        {
            // The Night of the Quenching: no gun of any kind fires from the darkening to lauds (GameWorld.Night).
            // The kept twin house: nothing fires into, out of or across its grounds (GameWorld.Sanctuary).
            if (Truce || SanctBlocks(shooter, target)) return;
            var D = shooter.def;
            // Small arms are decided when fired, at aircraft too (as real homing rounds they all but never missed).
            if (D.shotSpread > 0f && target.def.flying && !TacticalRules.LegacyRounds) { FireShotAtAir(shooter, target); return; }
            if (D.shotSpread > 0f && !target.def.flying) { FireShot(shooter, target); return; }
            if (D.weapon != WeaponKind.Auto) { FireRoster(shooter, target); return; }
            float ang = shooter.HasTurret ? shooter.turretYaw : shooter.yaw;
            Vector3 fwd = new Vector3(Mathf.Sin(ang), 0f, Mathf.Cos(ang));
            float muzzleH, muzzleF;
            int kind;
            switch (D.type)
            {
                case UnitType.Mauler: muzzleH = 1.70f; muzzleF = 2.9f; kind = 1; break;
                case UnitType.Skimmer: muzzleH = 0.85f; muzzleF = 1.4f; kind = 2; break;
                case UnitType.Sentinel: case UnitType.MechBay: (muzzleH, muzzleF) = StructureMuzzle(D.type); kind = 3; break;
                case UnitType.Trooper: muzzleH = 1.25f; muzzleF = 0.7f; kind = 0; break;
                default: muzzleH = 0.8f; muzzleF = 0.7f; kind = 0; break;
            }
            Vector3 muzzle = shooter.Ground + Vector3.up * muzzleH + fwd * muzzleF;
            Vector3 aim = AimPoint(target);

            var p = projectilePool.Count > 0 ? projectilePool.Pop() : new Projectile();
            p.alive = true;
            p.kind = kind;
            p.pos = p.prevPos = muzzle;
            p.target = target;
            p.shooter = shooter;
            p.team = shooter.team;
            p.friendly = kind == 1 && shooter.Type == UnitType.Mauler;
            p.dmg = D.damage * (1f + 0.15f * shooter.rank) * WeaponMul(shooter);
            p.splash = D.splash;
            p.bonusVsWorkers = D.bonusVsWorkers;
            // The pool is shared with the Mech's guns: a round reused from one must not
            // keep its multipliers (a rifle round came out at half damage on infantry).
            p.vsLight = D.vsLight; p.vsHeavy = D.vsHeavy; p.vsStructure = D.vsStructure; p.vsAir = D.vsAir;
            p.hitsAir = D.hitsAir; p.hitsGround = D.hitsGround;
            p.vsSoldier = 1f;
            p.bounces = 0;
            p.purge = false;
            p.flight = 0f;
            p.age = 0f;
            if (kind == 1)
            {
                // Ballistic arc: solve the vertical velocity for a fixed flight time.
                float dist = (aim - muzzle).magnitude;
                float t = Clamp(dist / 55f, 0.25f, 2f);
                p.life = t;
                Vector3 d = aim - muzzle;
                p.vel = new Vector3(d.x / t, d.y / t + 0.5f * 42f * t, d.z / t);
            }
            else
            {
                float speed = kind == 3 ? 140f : (kind == 2 ? 90f : 115f);
                p.vel = (aim - muzzle).normalized * speed;
                p.life = HomingLife(muzzle, aim, speed, target.def.flying);
            }
            CoverStops(p, muzzle);
            projectiles.Add(p);
            Raise(new GameEvent { kind = GameEventKind.Fire, unit = shooter, type = D.type, team = shooter.team, pos = muzzle, dir = fwd, projectileKind = kind });
        }

        /// <summary>How far short of <paramref name="target"/> a Mauler standing at
        /// <paramref name="from"/> would burst its shell: 0 if it arrives. The same
        /// muzzle, aim point and flight time as Fire, followed half a metre at a time
        /// against the terrain. A shell's arc is nearly flat -- at full range it climbs
        /// about a metre over the line -- so a low rise between the two stops it, and a
        /// tank on the wrong side of one will shell that rise all day. Only a stretch of
        /// two metres under the ground counts: a real shell moves a metre or two a
        /// frame and tests only where it lands, so it goes through a thinner crest.</summary>
        public float ShellFallsShort(Vector2 from, Unit target, float minUnder = 2f)
        {
            if (!Unit.Live(target) || !map.InBounds(from)) return float.MaxValue;
            Vector2 d2 = target.pos - from;
            float flat = d2.magnitude;
            if (flat < 1e-3f) return 0f;
            Vector2 f2 = d2 / flat;
            Vector3 muzzle = map.Ground(from) + Vector3.up * 1.70f + new Vector3(f2.x, 0f, f2.y) * 2.9f;
            Vector3 aim = target.Ground + Vector3.up * (target.def.radius * 0.6f);
            Vector3 d = aim - muzzle;
            float t = Clamp(d.magnitude / 55f, 0.25f, 2f);
            Vector3 v = new Vector3(d.x / t, d.y / t + 0.5f * 42f * t, d.z / t);
            int steps = Mathf.Max(16, Mathf.CeilToInt(flat / 0.5f));
            float stepLen = flat / steps, under = 0f;
            Vector2 entered = Vector2.zero;
            for (int i = 1; i < steps; i++)
            {
                float s = t * i / steps;
                Vector3 p = muzzle + v * s + Vector3.down * (0.5f * 42f * s * s);
                var p2 = new Vector2(p.x, p.z);
                if (!map.InBounds(p2)) return float.MaxValue;
                if (p.y <= map.HeightAt(p2))
                {
                    if (under <= 0f) entered = p2;
                    under += stepLen;
                    if (under >= minUnder) return (entered - target.pos).magnitude;
                }
                else under = 0f;
            }
            return 0f;
        }

        /// <summary>Does a shell from here do its job? A burst within
        /// <paramref name="splash"/> of the target counts: a big structure behind a low
        /// bank is hit through the bank.</summary>
        public bool ShellClears(Vector2 from, Unit target, float splash) =>
            ShellFallsShort(from, target) <= splash + target.def.radius;

        void UpdateProjectiles(float dt)
        {
            for (int k = projectiles.Count - 1; k >= 0; k--)
            {
                var p = projectiles[k];
                p.prevPos = p.pos;
                p.life -= dt;
                p.age += dt;
                if (p.cosmetic) { if (TracerStep(p, dt)) Recycle(k); continue; }
                if (p.kind >= ProjFrag && p.kind <= ProjFlash) { if (ThrownStep(p, dt)) Recycle(k); continue; }
                var t = p.target;
                bool targetOk = t != null && !t.dying;

                bool ballistic = p.kind == 1 || p.kind == 6 || p.kind == ProjLob;
                if (p.kind == 5)
                {
                    // A missile flies a curve from the rack, up over the top and down on
                    // what it is after, following it as it moves.
                    if (targetOk) p.aim = AimPoint(t);
                }
                else if (!ballistic)
                {
                    if (targetOk)
                    {
                        Vector3 tp = AimPoint(t);
                        float speed = p.vel.magnitude;
                        Vector3 want = (tp - p.pos).normalized * speed;
                        p.vel = Vector3.Lerp(p.vel, want, Mathf.Min(1f, dt * 14f)).normalized * speed;
                    }
                }
                else p.vel.y -= (p.kind == 6 || p.kind == ProjLob ? MortarGravity : 42f) * dt;

                Vector3 np;
                if (p.kind == 5)
                {
                    float u = Mathf.Clamp01(p.age / Mathf.Max(0.05f, p.flight));
                    np = (1f - u) * (1f - u) * p.from + 2f * (1f - u) * u * p.ctrl + u * u * p.aim;
                    p.vel = (np - p.pos) / Mathf.Max(dt, 1e-4f);
                }
                else np = p.pos + p.vel * dt;
                // The kept twin house: a step that enters its grounds is cut where it meets them and, if it struck
                // nothing on the way, ends there harmless (cut before the hit test, a round passing its target just
                // outside was lost). Rounds to or from an aircraft pass over the walls (the sky stays open).
                bool walled = false;
                if (Sanct != null)
                {
                    float e = Sanct.Enter(new Vector2(p.pos.x, p.pos.z), new Vector2(np.x, np.z));
                    if (e <= 1f)
                    {
                        Vector3 at = Vector3.Lerp(p.pos, np, e);
                        bool air = (targetOk && t.def.flying) || (p.shooter != null && p.shooter.def != null && p.shooter.def.flying);
                        if (!air || at.y < map.HeightAt(new Vector2(at.x, at.z)) + Sanctuary.WallTop + 0.5f) { np = at; walled = true; }
                    }
                }
                bool hit = false;
                Vector3 hitAt = np;
                if (p.kind == 5)
                {
                    if (p.age >= p.flight) { hit = true; hitAt = walled ? np : p.aim; }
                }
                else if (!ballistic)
                {
                    if (targetOk)
                    {
                        Vector3 tp = AimPoint(t);
                        if ((np - tp).magnitude < t.def.radius + 0.7f) { hit = true; hitAt = walled && Sanct.Contains(new Vector2(tp.x, tp.z)) ? np : tp; }
                        // The nearest the round came to it over this step's flight. At an evaluation's 0.1 s
                        // steps a round moves 11-26 m and stepped past it, turned, and ran out of life without a
                        // hit; at a ground target, tested only where a step ended, a round that overshot at 25-40 fps
                        // or a sped-up clock turned back and looped round him to its 2 s life (2026-11-23).
                        else if ((t.def.flying || !TacticalRules.LegacyRounds) && DistToSegment3(tp, p.pos, np) < t.def.radius + 0.7f) { hit = true; hitAt = walled && Sanct.Contains(new Vector2(tp.x, tp.z)) ? np : tp; }
                    }
                    else if (p.life > 0.12f) p.life = 0.12f;
                }
                float gy = map.InBounds(new Vector2(np.x, np.z)) ? map.HeightAt(new Vector2(np.x, np.z)) : 0f;
                if (!hit && np.y <= gy) { hit = true; hitAt = new Vector3(np.x, gy, np.z); }
                // A shell's flight time is solved to land it on its aim point, which
                // sits a little above the target's base, so it bursts there when the
                // time is up. Retired instead, it never reached the ground at 60 fps:
                // every Mauler shot vanished without exploding or doing damage (only
                // the long frames of an accelerated clock carried shells into the
                // ground).
                if (!hit && ballistic && p.life <= 0f) { hit = true; hitAt = new Vector3(np.x, Mathf.Max(np.y, gy), np.z); }

                if (!hit)
                {
                    if (walled) { Recycle(k); continue; }
                    if (p.life <= 0f) { if (!ballistic && p.kind != 5) HomingExpired++; Recycle(k); continue; }
                    p.pos = np;
                    continue;
                }

                p.pos = hitAt;
                var c = new Vector2(hitAt.x, hitAt.z);
                if (p.splash > 0f && !p.coverStopped)
                {
                    // Friendly fire (2026-11-25): every burst on the ground catches friends too, not only the shells and
                    // grenades marked so (their guns hold for friends by the target: Unit.FriendsAllow); one at an aircraft
                    // (flak, a missile) does not -- by the target's layer, as a direct hit on a tall wall bursts metres up --
                    // and a burst at deserters under the punishment keeps its own rule.
                    bool friendly = p.friendly || (!TacticalRules.LegacyFriendlyFire && !p.purge &&
                                                   (t != null ? !t.def.flying : hitAt.y - gy <= 2.5f));
                    for (int i = units.Count - 1; i >= 0; i--)
                    {
                        var e = units[i];
                        if (e == null || e.dying || e.team == Neutral) continue;
                        // A round fired at deserters catches them only while the punishment is on (a
                        // mortar bomb still in the air when it is called off does not).
                        bool ours = Allied(e.team, p.team), punished = p.purge && e.team == p.team && e.deserted && Purging(p.team);
                        bool ownSide = ours && friendly && !e.def.building && e != p.shooter && !punished;
                        if (ours && !ownSide && !punished) continue;
                        // A burst on the ground does not reach an aircraft overhead, nor flak a tank.
                        if (e.def.flying ? !p.hitsAir : !p.hitsGround) continue;
                        float d = (e.pos - c).magnitude;
                        if (d > p.splash + e.def.radius || e.Untargetable) continue;
                        float falloff = 1f - Saturate((d - e.def.radius) / p.splash) * 0.6f;
                        // Under the new combat what stands between the burst and a man shelters him, as from a frag.
                        if (e.def.bodyRadius > 0f && Sight != null &&
                            (!RoundGets(hitAt + Vector3.up * 0.3f, e.Ground + Vector3.up * (e.BodyHeight * 0.55f), p.target, e) || (e == p.target && p.targetSheltered))) falloff *= 0.12f;
                        if (ownSide) FriendHurt++;
                        // A friend's source is himself: the alarm and the kill count know a same-side hit by it.
                        Damage(e, p.dmg * falloff * p.ClassMul(e), c, ownSide ? e : p.shooter, true);
                        // A heavy burst throws the light ones round it off their feet.
                        if ((p.kind == 5 || p.kind == 6 || p.kind == ProjLob) && !e.dying) Shove(e, e.pos - c, (p.kind == 6 ? 7f : 3.5f) * falloff);
                    }
                    // The wounded, field hospitals and field celebrants the loop leaves out (GameWorld.Wounds).
                    if (p.hitsGround) StraysInBurst(c, hitAt + Vector3.up * 0.3f, p.splash, p.dmg, p.team, p.shooter, friendly, p, false);
                    // Did it catch what it was aimed at, or just dig a hole near it?
                    // (Not flak on an aircraft: the shell statistics and the reposition rule are the Mauler's.)
                    // Lobbed shells only (the Mauler's, the Mech's mortar and missiles, the Thumper's): a
                    // straight rocket into a crest is no shell falling short, and the reposition rule models an arc.
                    if (Unit.Live(p.shooter) && targetOk && !t.def.flying &&
                        (p.kind == 1 || p.kind == 6 || p.kind == ProjLob || (p.kind == 5 && p.shooter.mech != null)))
                    {
                        bool caught = (t.pos - c).magnitude <= p.splash + t.def.radius;
                        var sh = p.shooter;
                        if (caught) { sh.shotsMissed = 0; sh.missFrom = sh.pos; }
                        else if ((sh.pos - sh.missFrom).sqrMagnitude > 25f) { sh.shotsMissed = 1; sh.missFrom = sh.pos; }
                        else sh.shotsMissed++;
                        if (p.team >= 0 && p.team < factions.Length)
                        {
                            if (caught) factions[p.team].shellHits++;
                            else factions[p.team].shellMisses++;
                        }
                    }
                    // A burst in the air (flak on an aircraft) digs nothing.
                    if (hitAt.y - gy > 2.5f) { }
                    else if (p.kind == 5) Blast(hitAt, p.splash * 0.6f, p.splash * 0.4f, 0.14f, 0.18f);
                    else if (p.kind == 6) Blast(hitAt, p.splash * 0.8f, p.splash * 0.6f, 0.45f, 0.35f);
                    else if (p.kind == ProjLob) Blast(hitAt, p.splash * 0.7f, p.splash * 0.5f, 0.25f, 0.3f);
                    else Blast(hitAt, p.splash * 0.7f, p.splash * 0.55f, 0.35f, 0.3f);
                }
                // A Mech's round at a deserter still in the air when the punishment ends does nothing.
                else if (targetOk && !p.coverStopped && !(p.purge && !Purging(p.team)))
                {
                    float dmg = p.dmg * (t.def.harvester && !t.def.Heavy ? p.bonusVsWorkers : 1f) * p.ClassMul(t);
                    Damage(t, dmg, c, p.shooter);
                    if (p.bounces > 0) Bounce(p, t, dmg);
                }
                float impact = p.kind == 6 ? 2.1f : p.kind == ProjLob ? 1.25f : p.kind == ProjRocket ? 1.05f : p.kind == 5 ? 1.02f : p.kind == 4 ? 0.6f
                             : p.kind >= ProjSniper ? 0.4f : p.splash > 0f ? 1.35f : 0.4f;
                Raise(new GameEvent { kind = GameEventKind.Impact, team = p.team, pos = hitAt, dir = p.vel.normalized, scale = impact, projectileKind = p.kind });
                Recycle(k);
            }
        }

        /// <summary>How long a homing round lives: long enough to get there, not to circle (2 s under the old rounds, and at
        /// an aircraft, which it may have to chase across the sky; the swept hit test keeps those from looping).</summary>
        static float HomingLife(Vector3 from, Vector3 to, float speed, bool air) =>
            TacticalRules.LegacyRounds || air ? 2f : Mathf.Min(2f, (to - from).magnitude / Mathf.Max(1f, speed) * TacticalRules.HomingLifeMul + TacticalRules.HomingLifeAdd);

        void Recycle(int index)
        {
            var p = projectiles[index];
            p.vsSoldier = 1f;
            p.alive = false;
            p.target = null;
            p.shooter = null;
            p.cosmetic = false;
            p.strikes = false;
            p.mg = false;
            p.friendly = false;
            p.coverStopped = false;
            p.targetSheltered = false;
            p.landed = false;
            p.douse = false;
            int last = projectiles.Count - 1;
            projectiles[index] = projectiles[last];
            projectiles.RemoveAt(last);
            projectilePool.Push(p);
        }

        // ------------------------------------------------------------ commands
        bool runIn;   // CmdMove: this unit's goal was taken into the kept twin house's grounds

        /// <summary><paramref name="guildToo"/>: the world's own move (the kept house turning a side out), which reaches
        /// guild workers too; no side's order does (GameWorld.Guild).</summary>
        public void CmdMove(IReadOnlyList<Unit> sel, Vector2 dest, bool attackMove, bool hurry = false, bool guildToo = false)
        {
            TellKnightsMen(sel);
            SquadFromOrder(sel, dest, null);
            // Spread the destination over a ring so a group does not stack on one point.
            int n = 0;
            foreach (var u in sel) if (Unit.Live(u) && u.def.IsMobile && Obeys(u, guildToo)) n++;
            int i = 0;
            float spread = Mathf.Sqrt(Mathf.Max(1, n)) * 1.25f;
            foreach (var u in sel)
            {
                if (!Unit.Live(u) || !u.def.IsMobile || !Obeys(u, guildToo)) continue;
                Vector2 goal = dest;
                if (n > 1)
                {
                    float a = TAU * i / n + 0.6f;
                    float rr = spread * (0.4f + 0.6f * Mathf.Sqrt((float)(i + 1) / n));
                    goal = dest + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * rr;
                }
                // Onto ground this unit can walk to. The nearest NavMesh may be a patch it
                // has no way onto (it walked to the end of a partial path and stood, on
                // attack-move asking again every second), and a goal inside a structure's
                // footprint left it standing short of it with the order never done.
                // An aircraft goes anywhere over the map.
                Vector2 asked = goal;
                if (u.def.flying) goal = ClampToMap(goal);
                else if (ReachabilityOff) { if (n > 1) goal = NearestWalkable(goal, 8f); }
                else goal = NearestReachable(u, goal);
                // Into the kept twin house's grounds, on foot: the islands leave them out, so the point is taken as asked.
                // The clicked point decides (not this unit's ring offset), and only the grounds' own NavMesh is taken.
                if (!u.def.flying && Sanct != null && OnFoot(u) && !TurnedOut(u.team) && Sanct.Contains(dest) && Sanct.Contains(asked) &&
                    u.agent != null && (u.agent.areaMask & (1 << MapGenerator.SanctuaryArea)) != 0 &&
                    NavMesh.SamplePosition(map.Ground(asked), out var inside, 2f, 1 << MapGenerator.SanctuaryArea))
                {
                    goal = new Vector2(inside.position.x, inside.position.z);
                    // Sent into the grounds he runs straight in: careful, the house's own wall read as cover by his goal.
                    if (u.def.bodyRadius > 0f) runIn = true;
                }
                // The same order asked again does not set him walking out of his turn.
                bool again = u.order == (attackMove ? Order.AttackMove : Order.Move) && (u.orderPos - goal).sqrMagnitude < 36f;
                u.order = attackMove ? Order.AttackMove : Order.Move;
                u.orderPos = goal;
                u.target = null;
                u.harvestNode = null;
                u.buildTarget = null;
                u.hurry = hurry || runIn;
                runIn = false;
                if ((!again || u.MayWalkNow) && !u.Stunned) u.MoveTo(goal);
                i++;
            }
        }

        static bool Obeys(Unit u, bool guildToo) => u.TakesOrders || (guildToo && u.Guild && !u.deserted && !u.wounded) || (knightSpeaks && u.KnightsMan);

        public void CmdAttack(IReadOnlyList<Unit> sel, Unit target, bool hurry = false)
        {
            // No one is attacked in the kept twin house's grounds (the player's order and the AI's alike).
            // Nor a man struck down, nor a field hospital: by custom nobody aims at them (GameWorld.Wounds).
            if (!Unit.Live(target) || target.inGrounds || target.wounded || target.Spared)
            {
                if (Unit.Live(target) && (target.wounded || target.Spared)) TellNoAim(sel, target);
                return;
            }
            // An ally is never a target, nor a side there is a truce with. (Its own side's it may be sent at, as ever: the
            // knight's judgement of his deserters.)
            int by = SideOf(sel);
            if (IsSide(by) && by != target.team && IsSide(target.team) && !AtWar(by, target.team)) return;
            TellKnightsMen(sel);
            SquadFromOrder(sel, target.pos, target);
            List<Unit> cannot = null;
            foreach (var u in sel)
            {
                if (!Unit.Live(u) || u.def.building || !u.def.Armed || !Obeys(u, false)) continue;
                // A gun that cannot reach it (a tank at an aircraft) goes there on attack-move
                // instead, and fights what it can on the way.
                if (!CanHit(u, target)) { (cannot ??= new List<Unit>()).Add(u); continue; }
                bool again = u.order == Order.Attack && u.target == target;
                u.order = Order.Attack;
                u.target = target;
                u.targetOrdered = true;
                u.harvestNode = null;
                u.hurry = hurry;
                if ((!again || u.MayWalkNow) && !u.Stunned) u.MoveTo(target.pos);
            }
            if (cannot != null) CmdMove(cannot, target.pos, true, hurry);
        }

        public void CmdHarvest(IReadOnlyList<Unit> sel, Unit node)
        {
            foreach (var u in sel)
            {
                // Under the guild's rule no side sends a worker anywhere (GameWorld.Guild).
                if (!Unit.Live(u) || !u.def.harvester || u.deserted || u.Guild) continue;
                u.order = Order.Harvest;
                u.harvestNode = node;
                u.target = null;
                u.buildTarget = null;
                if (Unit.Live(node)) u.MoveToOre(node);
            }
        }

        public void CmdStop(IReadOnlyList<Unit> sel)
        {
            foreach (var u in sel)
            {
                if (!Unit.Live(u) || !u.TakesOrders) continue;
                u.CancelAid();
                u.order = Order.Idle;
                u.EndFireAt();
                u.target = null;
                u.harvestNode = null;
                u.buildTarget = null;
                u.Halt();
            }
        }

        public void CmdHold(IReadOnlyList<Unit> sel)
        {
            foreach (var u in sel)
            {
                if (!Unit.Live(u) || u.def.building || !u.TakesOrders) continue;
                u.CancelAid();
                u.order = Order.Hold;
                u.EndFireAt();
                u.Halt();
            }
        }

        /// <summary>Fire at a point (the player's "Fire at ground"): the selection holds where it stands, and every rifle,
        /// machine gun and mortar in it fires at the point for TacticalRules.FireAtLasts (mortars FireAtLobs bombs), into
        /// smoke or behind cover; a round strikes whatever is really on its line.</summary>
        public void CmdFireAt(IReadOnlyList<Unit> sel, Vector2 at)
        {
            var able = new List<Unit>();
            foreach (var u in sel)
                if (Unit.Live(u) && !u.def.building && u.TakesOrders && u.CanFireAtGround && !Shells(u, at)) able.Add(u);   // a Douser shells it (GameWorld.Companies)
            CmdHold(able);
            foreach (var u in able) u.OrderFireAt(at);
        }

        public void CmdRally(IReadOnlyList<Unit> sel, Vector2 dest)
        {
            foreach (var u in sel)
            {
                if (!Unit.Live(u) || !u.def.building) continue;
                u.rally = dest;
                u.rallySet = true;
            }
        }

        /// <summary>Asks for a structure. Under the guild's rule (GameWorld.Guild) a site plan is pegged out for the side of
        /// the first Digger or Foundry in <paramref name="sel"/> (what opens the build card; the player's card itself
        /// calls CmdBuild(team, ...)); <see cref="LegacyGuild"/>: the selected Digger walks there and the site goes up at
        /// once, as before.</summary>
        public bool CmdBuild(IReadOnlyList<Unit> sel, UnitType what, Vector2 where)
        {
            if (what < 0 || what >= UnitType.Count) return false;   // None or Count: no def to read (BugTrials.Fuzz threw here)
            if (!LegacyGuild)
            {
                foreach (var u in sel)
                    if (Unit.Live(u) && IsSide(u.team) && !u.deserted && (u.def.builder || (u.Type == UnitType.Foundry && u.Complete)))
                        return PegPlan(u.team, what, where);
                return Refuse(-1, "Select a Digger or a Foundry to ask for a structure");
            }
            var D = Defs.Get(what);
            Unit worker = null;
            foreach (var u in sel)
                if (Unit.Live(u) && u.def.builder && !u.deserted) { worker = u; break; }
            if (worker == null) return Refuse(-1, "Select a Digger to build");
            int team = worker.team;
            if (!D.building) return Refuse(team, "Cannot build that");
            if (TechBarred(team, what)) return Refuse(team, BarredHere);
            if (what == UnitType.MechBay && factions[team].bayPlaced)
                return Refuse(team, factions[team].bayLost ? "The Mech Bay is lost and cannot be raised again" : "Only one Mech Bay can be raised");
            if (D.requires != UnitType.None && !HasComplete(team, D.requires))
                return Refuse(team, $"Requires a {Defs.Get(D.requires).displayName}");
            if (factions[team].ore < D.cost) return Refuse(team, "Not enough ore");
            if (!CanPlace(what, where)) return Refuse(team, "Cannot build there");
            if (what == UnitType.FieldHospital && !NearOwnWorks(team, where)) return Refuse(team, "A field hospital must stand near your own structures");
            if (what == UnitType.FieldHospital && HospitalsOf(team) >= HospitalsMax) return Refuse(team, "Two field hospitals stand already: dismantle one first");
            if (what == UnitType.SurveyPost && PostsOf(team) > 0) return Refuse(team, OnePost);

            factions[team].ore -= D.cost;
            // Structures sit square to the map so a base reads as planned.
            float yaw = Mathf.Round(rng.Range(-PI, PI) / (PI * 0.5f)) * (PI * 0.5f);
            var b = Spawn(what, team, where, false, yaw);
            if (what == UnitType.MechBay) { factions[team].bayPlaced = true; factions[team].bay = b; }
            worker.order = Order.Build;
            worker.buildTarget = b;
            worker.harvestNode = null;
            worker.target = null;
            worker.MoveTo(where);
            Raise(new GameEvent { kind = GameEventKind.StructurePlaced, unit = b, type = what, team = team, pos = b.Ground });
            return true;
        }

        /// <summary>Asks for a structure for a side (the player's card with nothing selected, the AI): a site plan its
        /// Diggers raise (GameWorld.Guild). Under <see cref="LegacyGuild"/> the side's nearest Digger is sent at once.</summary>
        public bool CmdBuild(int team, UnitType what, Vector2 where)
        {
            if (what < 0 || what >= UnitType.Count || !IsSide(team)) return false;
            if (!LegacyGuild) return PegPlan(team, what, where);
            Unit best = null;
            float bestD = float.MaxValue;
            foreach (var u in units)
            {
                if (!Unit.Live(u) || u.team != team || !u.def.builder || u.deserted || u.wounded) continue;
                float d = (u.pos - where).sqrMagnitude + (u.order == Order.Build ? 4000f : 0f);
                if (d < bestD) { bestD = d; best = u; }
            }
            if (best == null) return Refuse(team, "Select a Digger to build");
            buildOne.Clear();
            buildOne.Add(best);
            return CmdBuild(buildOne, what, where);
        }
        readonly List<Unit> buildOne = new List<Unit>(1);

        public bool CmdTrain(Unit building, UnitType what)
        {
            if (!Unit.Live(building) || !building.def.building || !building.Complete) return false;
            if (what < 0 || what >= UnitType.Count) return false;
            var D = Defs.Get(what);
            int team = building.team;
            if (D.producer != building.Type) return Refuse(team, $"{building.def.displayName} cannot train that");
            if (TechBarred(team, what)) return Refuse(team, BarredHere);
            if (D.requires != UnitType.None && !HasComplete(team, D.requires))
                return Refuse(team, $"Requires a {Defs.Get(D.requires).displayName}");
            if (what == UnitType.MechHunter)
            {
                string why = HunterBarred(team);
                if (why != null) return Refuse(team, why);
            }
            if (WingCreed.WingOf(what) >= 0 || what == UnitType.Surveyor)   // a wing's own company (backlog 51c); two Surveyors a side
            {
                string why = TrainBarred(team, what);
                if (why != null) return Refuse(team, why);
            }
            if (factions[team].ore < D.cost) return Refuse(team, "Not enough ore");
            int cap = SupplyCap(team);
            if (factions[team].supplyUsed + D.supplyCost > cap) return Refuse(team, "Not enough supply — build a Bunkhouse");
            if (building.queue.Count >= 5) return Refuse(team, "Production queue is full");
            factions[team].ore -= D.cost;
            factions[team].supplyUsed += D.supplyCost;
            if (building.queue.Count == 0) building.queueTimer = D.buildTime;
            building.queue.Add(what);
            return true;
        }

        public bool CmdCancelTrain(Unit building)
        {
            if (!Unit.Live(building) || building.queue.Count == 0) return false;
            var last = building.queue[building.queue.Count - 1];
            building.queue.RemoveAt(building.queue.Count - 1);
            factions[building.team].ore += Defs.Get(last).cost;
            if (building.queue.Count > 0 && building.queue.Count == 1 && building.queueTimer <= 0f)
                building.queueTimer = Defs.Get(building.queue[0]).buildTime;
            return true;
        }

        public bool CmdCancelConstruction(Unit building)
        {
            if (!Unit.Live(building) || building.Complete) return false;
            factions[building.team].ore += Mathf.RoundToInt(building.def.cost * 0.75f);
            // A bay called off before it stood was never raised: another may be.
            if (building.Type == UnitType.MechBay && IsSide(building.team)) { factions[building.team].bayPlaced = false; factions[building.team].bay = null; }
            building.BeginDeath();
            return true;
        }

        /// <summary>Contextual right-click: attack enemies, harvest ore, otherwise move (to an ally's man or structure too).</summary>
        public void CmdSmart(IReadOnlyList<Unit> sel, Vector2 worldPos, Unit hovered, bool hurry = false)
        {
            if (Unit.Live(hovered))
            {
                if (hovered.Type == UnitType.Ore)
                {
                    CmdHarvest(sel, hovered);
                    CmdSurvey(sel, hovered);
                    var rest = new List<Unit>();
                    foreach (var u in sel) if (Unit.Live(u) && !u.def.harvester && u.Type != UnitType.Surveyor && u.def.IsMobile) rest.Add(u);
                    if (rest.Count > 0) CmdMove(rest, worldPos, false);
                    return;
                }
                if (IsSide(hovered.team))
                {
                    foreach (var u in sel)
                        if (Unit.Live(u) && AtWar(u.team, hovered.team) && u.TakesOrders && !hovered.wounded && !hovered.Spared) { CmdAttack(sel, hovered, hurry); return; }
                    if (hovered.wounded || hovered.Spared)
                        foreach (var u in sel)
                            if (Unit.Live(u) && AtWar(u.team, hovered.team) && u.TakesOrders) { TellNoAim(sel, hovered); break; }
                    // Right-clicking an own structure under construction sends Diggers to help; an ally's guild raises its own.
                    if (!hovered.Complete && hovered.def.building && (SideOf(sel) == hovered.team || !Allied(SideOf(sel), hovered.team)))
                    {
                        foreach (var u in sel)
                            if (Unit.Live(u) && u.team == hovered.team && u.def.builder && !u.deserted && !u.Guild)
                            {
                                u.order = Order.Build; u.buildTarget = hovered; u.harvestNode = null; u.MoveTo(hovered.pos);
                            }
                        return;
                    }
                }
            }
            CmdMove(sel, worldPos, false, hurry);
        }

        /// <summary>An attack on a man struck down or a field hospital is refused by custom: say so once (SayWhy).</summary>
        void TellNoAim(IReadOnlyList<Unit> sel, Unit target)
        {
            int team = -1;
            foreach (var u in sel) if (Unit.Live(u) && AtWar(u.team, target.team) && u.TakesOrders) { team = u.team; break; }
            if (team < 0) return;
            if (target.wounded) SayWhy(team, WhyCause.NoAimWounded, target.pos, "Our men will not fire on a man struck down");
            else SayWhy(team, WhyCause.NoAimHospital, target.pos, "Our men will not fire on a field hospital");
        }

        bool Refuse(int team, string why)
        {
            lastRefusal = why;
            if (team == LocalSide || team < 0) Raise(new GameEvent { kind = GameEventKind.Refused, team = LocalSide, text = why });
            return false;
        }
    }
}
