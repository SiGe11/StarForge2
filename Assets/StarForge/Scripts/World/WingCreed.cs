// WingCreed.cs -- a wing's doctrine (backlog 51, docs/wing-doctrines.md; lore section 5, the Division): what the wing
// wants with the Starforge, put into how its staff leans and how it asks its knight. A trade, never plain strength: every
// lean is paid on another side of the same rule. Called a creed in code: "doctrine" is taken (StrategySelector.DoctrineVersion,
// DoctrineVariant, AI/MechDoctrine.cs).
// Off means off: Active is set only where GameBootstrap.StartMatch takes a wing choice (a match deployed from the menu by a
// person, or a league game given wings); evaluation, benchmark and trials stay Blue against Red with no creed, read nothing
// and draw nothing, so their seeded matches are the same matches. Of(team) is the one accessor (2 v 2 changes it alone).
// The staff's plan leans live with the selector (AI/StrategySelector.CreedLeans): World does not name AI types.
using UnityEngine;
using StarForge.Sim;
using Unity.Scripting.LifecycleManagement;

namespace StarForge.World
{
    [NoAutoStaticsCleanup]
    public sealed class WingCreed
    {
        public readonly int wing;
        /// <summary>The wing's name in the lore ("the Kindlers").</summary>
        public readonly string host;
        /// <summary>What it wants with the Starforge, in the lore's words (section 5).</summary>
        public readonly string wants;

        // ---- the knight, as the wing asks him (AI/MechBrain.Petition, .Friends, .Night): leans well inside the orders' own,
        // and none where the order's own lean is OrderBound or more (a wing never overturns an order's repute).
        /// <summary>Added to the order's heed on a strike asked / a hold asked (lowers the margin he asks of the odds).</summary>
        public readonly float strikeHeed, holdHeed;
        /// <summary>Asks he bears before his ears close, added to the order's.</summary>
        public readonly int patience;
        /// <summary>Added to the chance a granted ask is done his own way.</summary>
        public readonly float ownWay;
        /// <summary>On how freely he spends the men round his guns' targets (FriendSpend).</summary>
        public readonly float spendLean;
        /// <summary>On the verdict over deserters (PunishWill).</summary>
        public readonly float punishLean;

        // ---- the staff's habits (AI/Commander, after its personality is drawn: offsets, no draw moves).
        public readonly float raidTaste, adviceTrust, haulerTaste;
        /// <summary>Sentinels over what the plan asks.</summary>
        public readonly int extraSentinels;
        /// <summary>Soldiers at which it pitches its field hospital (0: the Commander's own number).</summary>
        public readonly int hospitalAt;

        /// <summary>The setup page's line: what its staff and its knight do, in the world's words, no side taken.</summary>
        public readonly string line;

        WingCreed(int wing, string host, string wants, float strikeHeed, float holdHeed, int patience, float ownWay,
                  float spendLean, float punishLean, float raidTaste, float adviceTrust, float haulerTaste,
                  int extraSentinels, int hospitalAt, string line)
        {
            this.wing = wing; this.host = host; this.wants = wants;
            this.strikeHeed = strikeHeed; this.holdHeed = holdHeed; this.patience = patience; this.ownWay = ownWay;
            this.spendLean = spendLean; this.punishLean = punishLean;
            this.raidTaste = raidTaste; this.adviceTrust = adviceTrust; this.haulerTaste = haulerTaste;
            this.extraSentinels = extraSentinels; this.hospitalAt = hospitalAt; this.line = line;
        }

        /// <summary>A wing adds nothing to a judgement where the order's own lean is this or more either way (the Sable Oath
        /// and the Emberguard on deserters, the Emberguard on the men).</summary>
        public const float OrderBound = 0.25f;
        public static float Lean(float wingLean, float orderLean) => Mathf.Abs(orderLean) >= OrderBound ? 0f : wingLean;

        /// <summary>The wing's heed by kind of ask; "come home" is always granted and never leaned.</summary>
        public float Heed(MechPetition kind) => kind == MechPetition.Strike ? strikeHeed : kind == MechPetition.Hold ? holdHeed : 0f;

        // The "plain" size (the author's card, 2026-12-09; design section 4): petitions 0.05 by kind, own way 0.06, one more
        // ask, the men 0.06-0.08, deserters 0.08. Index = wing (World/Wings).
        public static readonly WingCreed[] All =
        {
            new WingCreed(Wings.Blue, "the Kindlers", "find it and relight it",
                strikeHeed: 0.05f, holdHeed: -0.05f, patience: 0, ownWay: 0f, spendLean: 0.06f, punishLean: 0f,
                raidTaste: 0.25f, adviceTrust: 0f, haulerTaste: 0f, extraSentinels: 0, hospitalAt: 0,
                line: "The Kindlers would find the Starforge and relight it. Their staff raids and pushes and seldom walls up. " +
                      "Their captains ask the knight to strike, and he strikes more readily, stands more slowly and spends the men more freely."),
            new WingCreed(Wings.Red, "the Keepers", "find it and seal it cold",
                strikeHeed: -0.05f, holdHeed: 0.05f, patience: 0, ownWay: 0f, spendLean: 0f, punishLean: 0.08f,
                raidTaste: 0f, adviceTrust: 0f, haulerTaste: 0f, extraSentinels: 1, hospitalAt: 0,
                line: "The Keepers would find the Starforge and seal it cold. Their staff walls up, counter-attacks and seldom raids. " +
                      "Their captains ask the knight to stand and to judge the oathbroken, and he stands more readily and strikes more slowly."),
            new WingCreed(Wings.Green, "the Bearers", "carry it whole to Matins",
                strikeHeed: 0f, holdHeed: 0f, patience: 0, ownWay: 0f, spendLean: -0.08f, punishLean: -0.08f,
                raidTaste: 0f, adviceTrust: 0f, haulerTaste: 0.3f, extraSentinels: 0, hospitalAt: 6,
                line: "The Bearers would carry the Starforge whole to Matins, for both hands to decide. Their staff builds its economy and seldom rushes. " +
                      "Their captains ask the knight to spare the men and to leave the oathbroken for a joint bench, and his gun holds more often."),
            new WingCreed(Wings.Yellow, "the Returners", "give it back to the orders",
                strikeHeed: 0f, holdHeed: 0f, patience: 1, ownWay: 0.06f, spendLean: 0f, punishLean: 0f,
                raidTaste: 0f, adviceTrust: 0.2f, haulerTaste: 0f, extraSentinels: 0, hospitalAt: 0,
                line: "The Returners would give the Starforge back to the orders. Their staff waits behind its wall for its knight, marches with him and goes back if he falls. " +
                      "Their captains trust his calls, and he bears more asking and goes his own way more often."),
        };

        // ---- the wing's own company (backlog 51c; design section 3): one unit type only that wing trains, at the Garrison's Y,
        // capped. Read through GameWorld.TrainBarred, which asks Active before any read (a default run reads nothing).
        public UnitType Company => CompanyOf(wing);
        public static UnitType CompanyOf(int wing) =>
            wing == Wings.Blue ? UnitType.Pathfinder : wing == Wings.Red ? UnitType.Douser :
            wing == Wings.Green ? UnitType.Wain : wing == Wings.Yellow ? UnitType.Yeoman : UnitType.None;
        /// <summary>The wing that raises this company, or -1 for every type of the common roster.</summary>
        public static int WingOf(UnitType t) =>
            t == UnitType.Pathfinder ? Wings.Blue : t == UnitType.Douser ? Wings.Red :
            t == UnitType.Wain ? Wings.Green : t == UnitType.Yeoman ? Wings.Yellow : -1;
        /// <summary>A side's most of it, fielded and on order (the "plain" size: Wain 2, Yeomen a half of 4, the rest 3).</summary>
        public static int CapOf(UnitType t) => t == UnitType.Wain ? 2 : t == UnitType.Yeoman ? 4 : 3;
        /// <summary>Companies whose rules are in (51c lands them one a commit): the rest stay refused and their cards hidden.</summary>
        public static bool Raised(UnitType t) => t == UnitType.Douser || t == UnitType.Pathfinder || t == UnitType.Wain || t == UnitType.Yeoman;

        /// <summary>Whether this match reads doctrines at all.</summary>
        public static bool Active { get; private set; }
        /// <summary>Doctrine reads this play session (zeroed at each play entry by ResetStatics): read it after a
        /// default-wing run, where it must be 0.</summary>
        public static int Reads { get; private set; }

        /// <summary>The one accessor: team's creed, or null when the match reads none (counted only when it returns one).</summary>
        public static WingCreed Of(int team)
        {
            if (!Active) return null;
            int w = Wings.Of(team);
            if (w < 0) return null;
            Reads++;
            return All[w];
        }

        /// <summary>GameBootstrap.StartMatch, before anything spawns: on only for a match that took a wing choice.</summary>
        public static void Begin(bool on) => Active = on;
        public static void Clear() => Active = false;

        /// <summary>Trials: the creed a wing would bring, read without a match (counts no read).</summary>
        public static WingCreed ForWing(int wing) => wing >= 0 && wing < All.Length ? All[wing] : null;

        // Statics survive play sessions (domain reload off).
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { Active = false; Reads = 0; }
    }
}
