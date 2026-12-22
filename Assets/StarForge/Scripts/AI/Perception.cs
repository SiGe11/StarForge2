// Perception.cs — fog-limited observation and a decaying memory of the enemy.
using System.Collections.Generic;
using UnityEngine;
using StarForge.Sim;
using StarForge.World;
using Unity.Scripting.LifecycleManagement;
using static StarForge.SFMath;

namespace StarForge.AI
{
    [NoAutoStaticsCleanup]
    public sealed class Perception
    {
        GameWorld w;
        int team;
        readonly List<Remembered> mem = new List<Remembered>(128);
        float eMechAntiLight = 0.5f, eMechHpFrac = 1f;
        bool eMechDesignKnown;
        readonly List<Vector2> guesses = new List<Vector2>(3);
        float aggrT = -1e9f;     // last time we saw them pressuring our base
        float aggrScore;         // cumulative aggression: a rusher stays high between waves
        float armyEst;           // decaying estimate of their total army
        float commitPeak;        // decaying peak of committed force
        // What has come onto our half of the map lately, each unit counted once, the first
        // time it is seen there, fading over 90 s. The peak above is how much stood there at
        // once: a rusher who keeps sending whatever he has trained arrives a few at a time, as
        // a raid does, and the two read alike by it; by this one sends several times the other.
        // Counted by the unit itself (cameAtUs), not by its memory entry: an entry goes when its
        // unit steps out of sight on seen ground and a new one is made when it is back, so three
        // raiders dipping in and out counted again each time, and a newcomer walking into a dead
        // man's entry was not counted at all. Only units in sight (Sees) are ever looked at.
        float commitFlow;
        readonly HashSet<int> cameAtUs = new HashSet<int>();
        // The memory entries this tick's sightings were matched to (Observe): one each, so an
        // entry is one unit, and "in sight now" is exactly these (Forget).
        readonly HashSet<Remembered> claimed = new HashSet<Remembered>();

        public readonly Snapshot Snap = new Snapshot();
        /// <summary>Every outcrop of the map's layout with the ore on it as last seen: one mined out in the fog still reads
        /// what it held then, as it looks to a player, until its ground is in sight again.</summary>
        public readonly List<Outcrop> Ore = new List<Outcrop>(48);
        /// <summary>The outcrops themselves, in `Ore`'s order: read by `LookAtOre` alone, while their ground is in sight.</summary>
        readonly List<Unit> oreNodes = new List<Unit>(48);
        public Vector2 Home { get; private set; }
        public IReadOnlyList<Remembered> Enemies => mem;
        /// <summary>Candidate enemy main-base sites, best guess first.</summary>
        public IReadOnlyList<Vector2> BaseGuesses => guesses;

        /// <summary>The AI may not react to something it only just laid eyes on.</summary>
        public bool Reactable(Remembered r, float reactionDelay) => w.time - r.firstSeen >= reactionDelay;

        /// <summary>The same for a unit in sight (focus fire, a raid's victim: they pick from what is seen,
        /// not from memory): seen without a break for its reaction time. Before, only home defence and the
        /// guns over its ore waited; its micro turned on a target the pass it appeared, at every level.</summary>
        public bool Reactable(Unit e, float reactionDelay) =>
            inSight.TryGetValue(e.id, out var v) && v.last >= w.time - SightGap && w.time - v.since >= reactionDelay;

        // Since when each enemy unit has been in sight without a break longer than SightGap, and when last.
        readonly Dictionary<int, (float since, float last)> inSight = new Dictionary<int, (float since, float last)>();
        readonly List<int> inSightGone = new List<int>();
        const float SightGap = 1.5f;
        /// <summary>Enemy units seen dying (their ids, each once) and where: their memory entries go with
        /// them (ForgetFallen).</summary>
        readonly HashSet<int> fallen = new HashSet<int>();
        /// <summary>Their men seen lying struck down (GameWorld.Wounds), once each until seen up again: their entry goes,
        /// as a dying man's does (else recon by fire took his spot for a man it had lost: Commander.ReconFire).</summary>
        readonly HashSet<int> struckSeen = new HashSet<int>();
        readonly List<(UnitType type, Vector2 pos)> fellNow = new List<(UnitType type, Vector2 pos)>();
        /// <summary>Editor A/B only: an entry goes the moment its ground is seen without it, as before
        /// the sight rules gave units concealment. The evaluation runner resets it.</summary>
        public static bool LegacyForget;
        /// <summary>How long a mobile unit not seen where it was, on ground in view, is still believed
        /// there: a soldier (who lies down, stands still, sits in a wood) and anything else.</summary>
        const float GraceSoldier = 8f, GraceOther = 4f;

        public void Init(GameWorld world, int t)
        {
            w = world;
            team = t;
            Home = w.Map.StartPos(t);
            mem.Clear();
            Ore.Clear(); oreNodes.Clear();
            aggrT = -1e9f;
            aggrScore = armyEst = commitPeak = commitFlow = 0f;
            cameAtUs.Clear();
            inSight.Clear();
            fallen.Clear();
            struckSeen.Clear();
            fellNow.Clear();

            // Reading a symmetric map is something a human does before scouting
            // too -- but a guess is all it is. Nothing counts as known until a unit
            // of ours actually lays eyes on an enemy structure.
            float S = w.MapSize;
            guesses.Clear();
            guesses.Add(new Vector2(S - Home.x, S - Home.y));   // rotational mirror
            guesses.Add(new Vector2(S - Home.x, Home.y));       // horizontal mirror
            guesses.Add(new Vector2(Home.x, S - Home.y));       // vertical mirror
            for (int i = 0; i < guesses.Count; i++) guesses[i] = w.NearestReachable(Home, guesses[i]);
        }

        /// <summary>An outcrop of the map's layout (Commander.NoteOreLayout, once a match): taken as fresh, never read here.</summary>
        public void NoteOutcrop(Unit n)
        {
            Ore.Add(new Outcrop { pos = n.pos, left = Mathf.RoundToInt(Unit.NodeCapacity * GameWorld.OreFactor) });
            oreNodes.Add(n);
        }

        void LookAtOre()
        {
            for (int i = 0; i < Ore.Count; i++)
                if (w.Visible(team, Ore[i].pos)) Ore[i].left = Unit.Live(oreNodes[i]) ? Mathf.Max(0, oreNodes[i].oreLeft) : 0;
        }

        public void Update(float dt)
        {
            LookAtOre();
            Observe();
            Forget();
            var s = Snap;
            // Units we kill vanish from memory immediately, so an instantaneous
            // count badly underestimates them. Track a decaying peak instead.
            if (s.eArmyValue > armyEst) armyEst = s.eArmyValue;
            else armyEst = Lerp(armyEst, s.eArmyValue, 1f - Mathf.Exp(-dt / 60f));
            s.eArmyEstimate = armyEst;
            // A wave we killed still tells us they are the kind of player who sends waves.
            if (s.eArmyOurHalf > commitPeak) commitPeak = s.eArmyOurHalf;
            else commitPeak = Lerp(commitPeak, s.eArmyOurHalf, 1f - Mathf.Exp(-dt / 120f));
            s.eCommitPeak = commitPeak;
            commitFlow *= Mathf.Exp(-dt / 90f);
            s.eCommitFlow = commitFlow;
            // Cumulative aggression: a rusher rebuilding between waves looks calm
            // for 45 s and would otherwise read as a turtle.
            float target = Saturate(s.eArmyOurHalf / 200f);
            if (target > aggrScore) aggrScore = Lerp(aggrScore, target, 1f - Mathf.Exp(-dt / 3f));
            else aggrScore = Lerp(aggrScore, target, 1f - Mathf.Exp(-dt / 240f));
            s.pressure = aggrScore;
        }

        static float Tol(UnitType t) => Defs.Get(t).building ? 2f : 7f;

        void Observe()
        {
            var s = Snap;
            float keepEst = s.eArmyEstimate, keepCommit = s.eCommitPeak, keepPressure = s.pressure, keepFlow = s.eCommitFlow;
            bool keepBaseKnown = s.enemyBaseKnown;
            Vector2 keepBase = s.enemyBase;
            s.Clear();
            s.eArmyEstimate = keepEst; s.eCommitPeak = keepCommit; s.pressure = keepPressure; s.eCommitFlow = keepFlow;
            claimed.Clear();
            // Where we took them to live as of the last pass (this pass's belief is made below).
            Vector2 theirs = keepBaseKnown ? keepBase : (guesses.Count > 0 ? guesses[0] : Home);
            int enemy = 1 - team;
            var F = w.factions[team];
            s.ore = F.ore;
            s.supplyUsed = F.supplyUsed;
            s.supplyCap = F.supplyCap;
            float now = w.time;
            // Its own site plans are structures on the way, as a site going up is (GameWorld.Guild): else every macro pass
            // pegged the same building again. Its own side's only.
            foreach (var q in w.Plans)
                if (q.team == team) { s.pending++; s.pendingType[(int)q.type]++; }

            foreach (var e in w.units)
            {
                if (e == null) continue;
                if (e.dying)
                {
                    // Their Mech going down in sight: now it is gone (Forget lets go of it).
                    if (e.team == 1 - team && e.Type == UnitType.Mech && w.Sees(team, e)) mechSeenFalling = true;
                    // Anything of theirs seen to fall is gone from memory too (once: it lies dying a while).
                    // Its entry would otherwise outlive it by the grace Forget gives a unit out of sight.
                    // (Not a deserter: they have no entry, and the nearest loyal man's would go instead.)
                    else if (e.team == 1 - team && !e.deserted && !e.wounded && !LegacyForget && w.Sees(team, e) && fallen.Add(e.id)) fellNow.Add((e.Type, e.pos));
                    continue;
                }
                if (e.team == team)
                {
                    if (e.deserted) continue;   // gone from the army (GameWorld.Morale)
                    if (e.wounded) continue;    // struck down: out of the fight till mended (GameWorld.Wounds)
                    if (!e.Complete) { s.pending++; s.pendingType[(int)e.Type]++; continue; }
                    s.own[(int)e.Type]++;
                    if (e.def.harvester) s.harvesters++;
                    // The wider roster's fighters by what they cost (the original three below, as before).
                    if (e.def.IsArmy && e.Type > UnitType.Mech) s.armyValue += Defs.ArmyValue(e.Type);
                    switch (e.Type)
                    {
                        case UnitType.Worker: s.workers++; break;
                        case UnitType.Trooper: s.troopers++; s.armyValue += 50f; break;
                        case UnitType.Mauler: s.maulers++; s.armyValue += 150f; break;
                        case UnitType.Skimmer: s.skimmers++; s.armyValue += 75f; break;
                        case UnitType.Foundry: s.foundries++; break;
                        case UnitType.Garrison: s.garrisons++; break;
                        case UnitType.Workshop: s.workshops++; break;
                        case UnitType.Bunkhouse: s.bunkhouses++; break;
                        case UnitType.Sentinel: s.sentinels++; break;
                        case UnitType.MechBay: s.mechBay = true; break;
                        case UnitType.Mech: s.mechAlive = true; s.mechHpFrac = e.hp / Mathf.Max(1f, e.MaxHp); break;
                    }
                    foreach (var q in e.queue) s.queuedType[(int)q]++;
                    continue;
                }
                if (e.team != enemy) continue;
                // Enemy: only if one of our units can currently see it.
                if (!w.Sees(team, e)) continue;
                // In the kept twin house's grounds: no army, no target (GameWorld.Sanctuary).
                if (e.inGrounds) continue;
                // Their deserters are out of the war, as ours are (the player sees their bars in the
                // deserter colour too): remembered, a camp 40-68 m out read as their army away from home.
                if (e.deserted) continue;
                // Their wounded and their field hospital: by custom nobody aims at them (GameWorld.Wounds).
                // Only a man whose own entry was touched lately (seen up within the soldier's grace): one first seen
                // wounded (on a pallet, struck out of sight) has none, and the nearest comrade's would go instead.
                if (e.wounded)
                {
                    if (struckSeen.Add(e.id) && !LegacyForget && inSight.TryGetValue(e.id, out var up) && now - up.last <= GraceSoldier)
                        fellNow.Add((e.Type, e.pos));
                    continue;
                }
                struckSeen.Remove(e.id);
                if (e.Spared) continue;
                // In sight since when (Reactable): a break of over SightGap starts it again.
                inSight[e.id] = inSight.TryGetValue(e.id, out var seenRec) && now - seenRec.last <= SightGap ? (seenRec.since, now) : (now, now);
                // A fighting unit of theirs seen on our half for the first time: into the flow.
                if (!e.def.building && !e.def.harvester && e.Type != UnitType.Mech &&
                    (e.pos - Home).sqrMagnitude < (e.pos - theirs).sqrMagnitude && cameAtUs.Add(e.id))
                    commitFlow += Defs.ArmyValue(e.Type);
                // Their Mech: its guns are on the outside, so seeing it is knowing what it
                // is built to kill.
                if (e.Type == UnitType.Mech && e.mech != null && e.mech.design != null)
                {
                    float lightDps = 0f, heavyDps = 0f;
                    foreach (var g in e.mech.guns)
                    {
                        lightDps += g.part.Dps(false) * (g.part.antiGroup ? 2f : 1f);
                        heavyDps += g.part.Dps(true);
                    }
                    eMechAntiLight = lightDps / Mathf.Max(1f, lightDps + heavyDps);
                    eMechDesignKnown = true;
                    eMechHpFrac = e.hp / Mathf.Max(1f, e.MaxHp);
                }

                // Each sighting takes the nearest entry of its kind that no other sighting has
                // taken this tick: within a few metres, or -- a unit out of sight a while -- as
                // far as it could have walked since, so the same Troopers coming back into view
                // further on are not counted twice. Taking the first entry within reach folded
                // a whole clump into one: five Troopers side by side were remembered as one or
                // two, and a rush read as a raid.
                Remembered hit = null;
                float tol = Tol(e.Type), hitKey = float.MaxValue;
                bool walks = !e.def.building;
                foreach (var r in mem)
                {
                    if (r.type != e.Type) continue;
                    float d = (r.pos - e.pos).magnitude;
                    float reach = walks ? Mathf.Min(60f, tol + 6f * (now - r.lastSeen)) : tol;
                    // Their Mech is one of a kind: whatever it is seen, it is the one remembered.
                    // (Matched only within how far it could have walked, a Mech seen across the map
                    // got a second entry, which -- kept now until it is seen to fall -- could stand in
                    // for it in the snapshot while the real one was in plain sight.)
                    if (e.Type == UnitType.Mech && !LegacyMechMemory) reach = float.MaxValue;
                    if (d > reach || claimed.Contains(r)) continue;
                    float key = d <= tol ? d : 1000f + d;   // one close by before one that walked
                    if (key < hitKey) { hitKey = key; hit = r; }
                }
                if (hit == null)
                {
                    hit = new Remembered { type = e.Type, firstSeen = now };
                    mem.Add(hit);
                }
                hit.pos = e.pos;
                hit.lastSeen = now;
                hit.stillVisible = true;
                hit.unfinished = e.def.building && !e.Complete;
                claimed.Add(hit);
            }

            ForgetFallen();
            if (inSight.Count > 384)
            {
                inSightGone.Clear();
                foreach (var kv in inSight) if (now - kv.Value.last > SightGap) inSightGone.Add(kv.Key);
                foreach (int id in inSightGone) inSight.Remove(id);
            }

            Vector2 believedBase = guesses.Count > 0 ? guesses[0] : Home;
            float bestBaseScore = -1f;
            foreach (var r in mem)
            {
                if (!Defs.Get(r.type).building) continue;
                float wgt = r.type == UnitType.Foundry ? 3f : 1f;
                if (wgt > bestBaseScore) { bestBaseScore = wgt; believedBase = r.pos; s.enemyBaseKnown = true; }
            }

            foreach (var r in mem)
            {
                s.seen[(int)r.type]++;
                var RD = Defs.Get(r.type);
                if (RD != null && RD.IsArmy)
                {
                    float v = Defs.ArmyValue(r.type);
                    if (r.type > UnitType.Mech) s.eArmyValue += v;   // the original three below, as before
                    if (RD.flying) s.eAirValue += v;
                    else if (RD.Heavy) s.eHeavyValue += v;
                    else s.eLightValue += v;
                    if (RD.hitsAir) s.eAntiAirValue += v;
                }
                switch (r.type)
                {
                    case UnitType.Worker: s.eWorkers++; break;
                    case UnitType.Trooper: s.eTroopers++; s.eArmyValue += 50f; break;
                    case UnitType.Mauler: s.eMaulers++; s.eArmyValue += 150f; break;
                    case UnitType.Skimmer: s.eSkimmers++; s.eArmyValue += 75f; break;
                    case UnitType.Foundry: s.eFoundries++; break;
                    case UnitType.Garrison: s.eGarrisons++; break;
                    case UnitType.Workshop: s.eWorkshops++; break;
                    case UnitType.Bunkhouse: s.eBunkhouses++; break;
                    case UnitType.Sentinel: s.eSentinels++; break;
                    case UnitType.Mech:
                        // The freshest sighting, should there be more than one entry.
                        if (s.eMech && w.time - r.lastSeen >= s.eMechSeenAgo) break;
                        s.eMech = true; s.eMechPos = r.pos;
                        s.eMechSeenAgo = w.time - r.lastSeen;
                        s.eMechAntiLight = eMechAntiLight; s.eMechDesignKnown = eMechDesignKnown;
                        s.eMechHpFrac = eMechHpFrac;
                        break;
                    case UnitType.MechBay: s.eMechBay = true; s.eMechBayPos = r.pos; break;
                }
                var D = Defs.Get(r.type);
                // The Mech is nobody's style: it is left out of the read of the player.
                if (!D.building && !D.harvester && r.type != UnitType.Mech)
                {
                    float dHome = (r.pos - Home).magnitude;
                    if (dHome < 70f) s.eArmyNearOurBase += Defs.ArmyValue(r.type);
                    // Anything of theirs on our side of the map is aggression, wherever
                    // the fight actually happens -- engagements rarely occur in the base.
                    float dThem = (r.pos - (s.enemyBaseKnown ? believedBase : guesses[0])).magnitude;
                    if (dHome < dThem)
                    {
                        s.eArmyOurHalf += Defs.ArmyValue(r.type);
                        if (now - r.lastSeen < 6f) aggrT = now;
                    }
                }
            }
            s.enemyBase = s.enemyBaseKnown ? believedBase : guesses[0];

            if (s.enemyBaseKnown)
                foreach (var r in mem)
                {
                    if (Defs.Get(r.type).building || Defs.Get(r.type).harvester || r.type == UnitType.Mech) continue;
                    if ((r.pos - s.enemyBase).magnitude > 45f) s.eArmyAwayFromHome += Defs.ArmyValue(r.type);
                }

            // How current is our picture of them? Purely a function of when we
            // last looked at the place we believe they live.
            s.sinceAggression = aggrT < -1e8f ? 1e9f : now - aggrT;
            float stale = w.Staleness(team, s.enemyBase);
            s.scoutConfidence = s.enemyBaseKnown ? Mathf.Exp(-stale / 40f) : 0f;
        }

        /// <summary>What was seen to fall this pass takes its memory entry with it: the nearest one of
        /// its type within reach that no sighting claimed.</summary>
        void ForgetFallen()
        {
            foreach (var f in fellNow)
            {
                Remembered hit = null;
                float best = Tol(f.type) + 1f;
                foreach (var r in mem)
                {
                    if (r.type != f.type || claimed.Contains(r)) continue;
                    float d = (r.pos - f.pos).magnitude;
                    if (d < best) { best = d; hit = r; }
                }
                if (hit != null) mem.Remove(hit);
            }
            fellNow.Clear();
        }

        void Forget()
        {
            forgetNow = w.time;
            // In sight now is what Observe matched this tick's sightings to. (Matching again
            // here, first come first served, kept one entry per clump and dropped the rest as
            // "looked and it's gone".)
            foreach (var r in mem) r.stillVisible = claimed.Contains(r);
            // Evidence of absence: if we can see where we last saw something and it
            // is not there, drop it -- "I looked and it's gone" is information.
            mem.RemoveAll(forgetDrop ??= Forgotten);
            mechSeenFalling = false;
        }

        // Forget's test, a method held in one delegate: a lambda here built a closure every tick.
        float forgetNow;
        System.Predicate<Remembered> forgetDrop;
        bool Forgotten(Remembered r)
        {
            float now = forgetNow;
            {
                if (r.stillVisible) return false;
                // Their Mech is one of a kind and does not fall unseen: once seen, it is about until
                // it is seen to fall -- or has not been seen at all for five minutes. Not seeing it
                // where it stood says only that it walked off. Forgotten like a rifleman, 50 s after
                // the last look, the AI's push threshold dropped to the no-Mech one between waves and
                // the next wave walked into a base the Mech still held (14-24 waves a match into a
                // Mech on 101-159 kills, in each match against the Macro player that ran to the cap).
                if (r.type == UnitType.Mech && !LegacyMechMemory) return mechSeenFalling || now - r.lastSeen > 300f;
                // Seeing the ground is not seeing the man since units have concealment (a soldier lying
                // down or standing still, a wood, the outer part of a spotter's sight): gone only once
                // it has not shown there for a while. Dropped at once, a squad that went to ground in
                // view was out of the influence field and of home defence the same pass, and came back
                // as new sightings with their reaction time to wait again. (A structure is spotted from
                // its ground every pass, so its ground seen empty is still the end of it.)
                var RD = Defs.Get(r.type);
                if (w.Visible(team, r.pos))
                    return LegacyForget || RD.building || now - r.lastSeen > (RD.bodyRadius > 0f ? GraceSoldier : GraceOther);
                if (RD.building) return false;  // buildings do not move
                return now - r.lastSeen > 50f;
            }
        }

        /// <summary>Editor A/B only: forget their Mech like any unit (50 s unseen, or its spot seen
        /// empty), as before. The evaluation runner resets it.</summary>
        public static bool LegacyMechMemory;
        // Their Mech seen going down this pass (its wreck in sight).
        bool mechSeenFalling;
    }
}
