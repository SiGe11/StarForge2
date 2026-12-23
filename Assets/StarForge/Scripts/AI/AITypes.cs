// AITypes.cs — shared types of the adaptive opponent.
//
// The AI plays under the same restrictions as the human: it only sees what its
// own units see (GameWorld.Visible), it issues orders exclusively through the
// same Cmd* API the mouse drives, and every order is paid for out of an APM
// budget. Structure follows ai-research.md:
//
//   Perception -> OpponentModel -> StrategySelector -> {Macro, Scouts, Tactics, Micro}
//        ^                                                      |
//        +------------------- observations ---------------------+
using System.Collections.Generic;
using UnityEngine;
using StarForge.Sim;

namespace StarForge.AI
{
    public enum Strategy
    {
        Eco = 0,        // workers, expand, tech up; minimal army
        TrooperRush,    // early garrison, commit troopers before maulers exist
        Harass,         // small fast squads into the worker line, refuse fights
        TimingPush,     // mass to a threshold, then commit everything
        TurtleTech,     // hold the ramp with Sentinels, tech to maulers
        Expand,         // take a second ore line
        CounterAttack,  // hit the base while their army is away from it
        Feint,          // show force one place, strike another
        Count
    }

    /// <summary>What we believe the player is doing.</summary>
    public enum PlayerStrat { Rushing = 0, Macro, Turtling, Harassing, Expanding, Teching, Count }

    public enum AIDifficulty { Recruit = 0, Veteran = 1, Commander = 2 }

    public static class AINames
    {
        public static string Of(Strategy s)
        {
            switch (s)
            {
                case Strategy.Eco: return "Economy";
                case Strategy.TrooperRush: return "Trooper Rush";
                case Strategy.Harass: return "Harass";
                case Strategy.TimingPush: return "Timing Push";
                case Strategy.TurtleTech: return "Turtle / Tech";
                case Strategy.Expand: return "Expand";
                case Strategy.CounterAttack: return "Counter-Attack";
                case Strategy.Feint: return "Feint";
                default: return "?";
            }
        }

        public static string Of(PlayerStrat s)
        {
            switch (s)
            {
                case PlayerStrat.Rushing: return "rushing";
                case PlayerStrat.Macro: return "macro";
                case PlayerStrat.Turtling: return "turtling";
                case PlayerStrat.Harassing: return "harassing";
                case PlayerStrat.Expanding: return "expanding";
                case PlayerStrat.Teching: return "teching";
                default: return "?";
            }
        }
    }

    /// <summary>Token bucket. `regen` is the sustained rate; `cap` allows bursts, which is
    /// how real APM behaves (a pro idles, then spikes during an engagement).</summary>
    public sealed class ActionBudget
    {
        public float tokens;
        public float regen = 5.5f;   // actions/sec sustained (330 APM, a top professional)
        public float cap = 14f;      // burst depth
        public int lifetime;
        public int denied;
        readonly List<float> stamps = new List<float>(512);

        public void Tick(float dt) => tokens = Mathf.Min(cap, tokens + regen * dt);
        public bool Can(int n = 1) => tokens >= n;

        public bool Spend(int n = 1)
        {
            if (tokens < n) { denied++; return false; }
            tokens -= n;
            lifetime += n;
            return true;
        }

        public void Note(float t)
        {
            stamps.Add(t);
            int drop = 0;
            while (drop < stamps.Count && t - stamps[drop] > 60f) drop++;
            if (drop > 0) stamps.RemoveRange(0, drop);
        }

        /// <summary>Rolling 60 s average.</summary>
        public float MeasuredAPM()
        {
            if (stamps.Count < 2) return 0f;
            float span = stamps[stamps.Count - 1] - stamps[0];
            return span < 1f ? 0f : stamps.Count / span * 60f;
        }

        /// <summary>Densest window anywhere in the last minute, as APM meters report.</summary>
        public float PeakAPM(float window = 5f)
        {
            if (stamps.Count < 2) return 0f;
            int best = 0, lo = 0;
            for (int hi = 0; hi < stamps.Count; hi++)
            {
                while (stamps[hi] - stamps[lo] > window) lo++;
                best = Mathf.Max(best, hi - lo + 1);
            }
            return best * (60f / window);
        }
    }

    /// <summary>One remembered enemy object, kept after it leaves vision.</summary>
    public sealed class Remembered
    {
        public UnitType type;
        public Vector2 pos;
        public float firstSeen, lastSeen;
        public bool stillVisible;
        /// <summary>A structure still going up when last seen (scaffolding shows).</summary>
        public bool unfinished;
    }

    /// <summary>An outcrop as its side last saw it (`Perception.Ore`).</summary>
    public sealed class Outcrop
    {
        public Vector2 pos;
        /// <summary>Ore on it when last in sight; a fresh one's until it has been looked at (where the ore lies is the map's,
        /// known to both sides).</summary>
        public int left;
    }

    public sealed class Snapshot
    {
        // Own side (always fully known).
        public int workers, troopers, maulers, skimmers;
        public int foundries, garrisons, workshops, bunkhouses, sentinels, pending;
        public readonly int[] pendingType = new int[(int)UnitType.Count];
        public readonly int[] queuedType = new int[(int)UnitType.Count];
        public int ore, supplyUsed, supplyCap;
        public float armyValue;
        /// <summary>Every type of its own, finished, by count (the wider roster reads these), and
        /// its workers of every kind (Diggers, Haulers, Prospectors; <c>workers</c> is the Diggers).</summary>
        public readonly int[] own = new int[(int)UnitType.Count];
        public int harvesters;
        /// <summary>Its own Mech Bay and Mech (the Mech is not part of the army value: it
        /// takes no orders, it only joins in).</summary>
        public bool mechBay, mechAlive;
        public float mechHpFrac;

        // Believed enemy state, derived only from what has actually been observed.
        public int eWorkers, eTroopers, eMaulers, eSkimmers;
        public int eFoundries, eGarrisons, eWorkshops, eBunkhouses, eSentinels;
        public float eArmyValue;         // believed present right now
        /// <summary>What it remembers of theirs by type, and their army split by what answers it:
        /// aircraft, armour, light ground troops (infantry, creatures, Skimmers), and the share of
        /// their army that can shoot at aircraft.</summary>
        public readonly int[] seen = new int[(int)UnitType.Count];
        public float eAirValue, eHeavyValue, eLightValue, eAntiAirValue;
        public float eArmyEstimate;      // decaying peak: what we think they have overall
        public float eArmyOurHalf;       // enemy combat units on our side of the map
        public float eCommitPeak;        // decaying peak of force committed at us
        public float eCommitFlow;        // what has come onto our half lately, each unit once (fades over 90 s)
        public float eArmyNearOurBase;
        public float eArmyAwayFromHome;
        public float sinceAggression = 1e9f;
        public float pressure;           // cumulative aggression, decays slowly
        public bool enemyBaseKnown;
        public Vector2 enemyBase;
        public float scoutConfidence;    // 0..1, how fresh our picture of them is
        /// <summary>Their Mech, as seen: whether one is remembered, and where. Their Mech
        /// Bay likewise. Neither counts toward their army value or their aggression --
        /// the Mech is not the player's doing.</summary>
        public bool eMech, eMechBay;
        public Vector2 eMechPos, eMechBayPos;
        /// <summary>Their Mech's guns, as seen (a Mech's weapons are on the outside): the
        /// share of its firepower meant for infantry (0 all anti-armour .. 1 all
        /// anti-infantry), whether it has been seen close enough to tell, and how long ago
        /// it was last seen.</summary>
        public float eMechAntiLight = 0.5f, eMechSeenAgo = 1e9f;
        public bool eMechDesignKnown;
        /// <summary>Their Mech's health when last seen (its health bar shows, like anyone's).</summary>
        public float eMechHpFrac = 1f;

        public void Clear()
        {
            workers = troopers = maulers = skimmers = 0;
            foundries = garrisons = workshops = bunkhouses = sentinels = pending = 0;
            System.Array.Clear(pendingType, 0, pendingType.Length);
            System.Array.Clear(queuedType, 0, queuedType.Length);
            System.Array.Clear(own, 0, own.Length);
            System.Array.Clear(seen, 0, seen.Length);
            harvesters = 0;
            eAirValue = eHeavyValue = eLightValue = eAntiAirValue = 0f;
            ore = supplyUsed = supplyCap = 0;
            armyValue = 0f;
            eWorkers = eTroopers = eMaulers = eSkimmers = 0;
            eFoundries = eGarrisons = eWorkshops = eBunkhouses = eSentinels = 0;
            eArmyValue = eArmyEstimate = eArmyOurHalf = eCommitPeak = eCommitFlow = eArmyNearOurBase = eArmyAwayFromHome = 0f;
            sinceAggression = 1e9f;
            pressure = 0f;
            enemyBaseKnown = false;
            enemyBase = Vector2.zero;
            scoutConfidence = 0f;
            mechBay = mechAlive = false;
            mechHpFrac = 0f;
            eMech = eMechBay = false;
            eMechAntiLight = 0.5f; eMechSeenAgo = 1e9f; eMechDesignKnown = false; eMechHpFrac = 1f;
            eMechPos = eMechBayPos = Vector2.zero;
        }
    }

    /// <summary>How the AI opens a match.</summary>
    public enum Opening { Standard = 0, FastExpand, EarlyGarrison, SkimmerFirst, Count }

    /// <summary>The way an attack wave goes in.</summary>
    public enum Approach { Direct = 0, FlankLeft, FlankRight }

    /// <summary>What an attack wave goes for.</summary>
    public enum WaveTarget { Base = 0, Production, Expansion, Workers, MechBay }

    /// <summary>A match's playing style, drawn at the start from the seed and from what
    /// the AI did in its last few matches, so no two matches play out alike. It
    /// shades every plan -- unit mix, when to push, how to go in -- without
    /// replacing the read of the player that picks the plan.</summary>
    public sealed class Personality
    {
        public Opening opening;
        public float trooperShift;    // added to each plan's trooper share (-0.2 .. 0.2)
        public int extraSkimmers;     // 0 .. 2
        public int workshopShift;     // -1 .. 1
        public float timing;          // push threshold multiplier (0.8 .. 1.3)
        public float flankTaste;      // 0 .. 1, how much it likes to come in from the side
        public float raidTaste;       // 0 .. 1, how readily it splits off a second prong
        public float adviceTrust;     // 0.35 .. 0.95, how readily it acts on what its Mech tells it
        public float mechBayAt;       // seconds into the match it raises its Mech Bay
        /// <summary>The wider roster: which tech it leans to (0 armour, 1 aircraft, 2 the Biolab's
        /// creatures), when it raises its Armory, how keen it is on research (0..1) and on heavy
        /// workers (0..1). Drawn from their own stream, so the draws above are what they were.</summary>
        public int techPath;
        public float armoryAt, researchTaste, haulerTaste;
        public readonly float[] taste = new float[(int)Strategy.Count];   // per-plan score offsets

        public string Describe() =>
            $"{opening}, troopers {trooperShift:+0.00;-0.00}, skimmers +{extraSkimmers}, workshops {workshopShift:+0;-0;0}, " +
            $"timing x{timing:0.00}, flank {flankTaste:0.0}, raid {raidTaste:0.0}, trusts its Mech {adviceTrust:0.00}, bay at {mechBayAt:0}s, " +
            $"tech {(techPath == 1 ? "air" : techPath == 2 ? "bio" : "armour")}, armory at {armoryAt:0}s, research {researchTaste:0.0}, haulers {haulerTaste:0.0}";
    }

    public sealed class AIDebug
    {
        public Strategy strategy = Strategy.Eco;
        public PlayerStrat believed = PlayerStrat.Macro;
        public readonly float[] beliefs = new float[(int)PlayerStrat.Count];
        public readonly float[] stratScores = new float[(int)Strategy.Count];
        public float entropy, scoutConfidence, apm, apmPeak, confidence;
        public int squads, switches, actions, denied;
        public string reason = "";
        public string backend = "cpu";
        public float influenceMs;
        /// <summary>Match seconds Think was told in all, and how often it ran (BugTrials.ThinkClock).</summary>
        public float thinkSeconds;
        public int thinks;
        public Vector2 scoutTarget;
        public bool enemyBaseKnown;
        public Vector2 enemyBase;
        public int question;
        public float aggression, expansion, defensive, harass, teching, volatility;
        public int memoryGames;
        public string personality = "";
        public string wave = "";
        public int waves;
        public string mechAdvice = "";
        public int adviceHeeded, adviceIgnored, upgradesBought;
        /// <summary>The wider roster: Armory research bought, and units trained by type.</summary>
        public int researchBought;
        public readonly int[] trained = new int[(int)UnitType.Count];
        /// <summary>The air tech step by step (2026-11-25, the user's "AI never creates aircraft"): macro passes that wanted an
        /// Airfield, of those held by saving for a Foundry, by two sites pending, by the pass's four orders spent, short of
        /// ore, with no spot its Digger could reach, and Airfields raised; what was trained is in `trained`.</summary>
        public int airfieldWanted, airfieldSaving, airfieldPending, airfieldBusy, airfieldNoOre, airfieldNoSpot, airfieldRaised;
        /// <summary>Macro passes in which the army held ore back for a tech building or a tech building's first pick.</summary>
        public int techSavePasses;
        /// <summary>Macro passes in which it held ore for its answer to Ironclads (Commander.LancePrice).</summary>
        public int lanceSavePasses;
        /// <summary>Waves sent while their Mech was away, and waves gathered on its own Mech.</summary>
        public int mechWindows, stagedWithMech;
        /// <summary>Waves sent at their Mech seen badly hurt, before its bay could mend it.</summary>
        public int hurtWindows;
        /// <summary>Raids its Skimmers went in on (a sortie: sent in from rest), and how many of
        /// them it kept at their Diggers beside another plan.</summary>
        public int raidSorties, sideRaidSorties;
        /// <summary>Waves sent at a Mech it knew was about, by what sent them: the plan's threshold,
        /// its own Mech's call, their Mech away, their Mech hurt, nothing left to wait for.</summary>
        public readonly int[] mechWavesBy = new int[5];
        /// <summary>Beaten back twice by their Mech: the army a plan wave now waits for (0 when not),
        /// the plan waves that went while massing (those on an army that had stopped growing short of
        /// it) and when the first did, and waves called off (not beaten).</summary>
        public float massedArmy, firstMassedAt = -1f, pushThreshold;
        public int massedWaves, stalledWaves, wavesCalledOff;
        /// <summary>Sweep's searches for what is left of theirs, and the longest one took.</summary>
        public int sweeps;
        public float sweepMsMax;
        /// <summary>Enemy guns over its ore: what it last saw, and Diggers moved to safe ore
        /// or stood clear.</summary>
        public string guns = "";
        public int diggersMoved, diggersCleared;
        /// <summary>Its own site plans it struck for want of a Digger to take them (Commander.StrikeStalePlans).</summary>
        public int plansStruck;
        /// <summary>Step 2's outcome per pass that wanted another Garrison (0..6) or Workshop (7..13): Commander.Prod*.</summary>
        public readonly int[] prodHeld = new int[2 * Commander.ProdKinds];
        /// <summary>Readings with their Mech by a structure within 25 m of home and an army past
        /// the plain gate but short of MechNeed: where the in-base rule and the gate differ.</summary>
        public int inBaseMechSplit;
        /// <summary>Groups that joined a wave from the reserve and what they were worth in all, and
        /// retreats called because the wave was spent (not by the field or its Mech's word).</summary>
        public int reinforcements, spentRetreats;
        /// <summary>Waves booked as beaten (a retreat, a wave bled under its threshold, an army that did
        /// not come back), and how many of them were massed waves.</summary>
        public int wavesBeaten, massedBeaten;
        public float reinforcedValue;
    }
}
