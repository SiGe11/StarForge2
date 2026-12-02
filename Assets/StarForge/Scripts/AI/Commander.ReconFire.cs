// Commander.ReconFire.cs -- recon by fire (2026-11-25, the user's "anti fog strategy needs to be better: actively
// fire in it"). The units' own rule (World/Unit.FogFire) fires at a man they lost in their fight; this is the
// Commander's: an enemy that fights back, seen 1.5-12 s ago and not now (its memory, `Perception.Enemies`: fog-fair),
// gets up to four of its idle or holding riflemen, machine gunners and mortars within reach firing at where it was
// last seen, through the player's own "Fire at ground" (GameWorld.CmdFireAt: 12 s, a mortar 5 bombs; paid 3 actions,
// as select, F and a click). The freshest such spot first, one order a look (every 1.5 s), each spot rested 15 s.
// CmdFireAt leaves them on Hold, which no rule of the Commander's ends (the guard post re-orders only Idle men), so
// once the fire is spent they are handed back with a Stop (2 actions): idle where they stand, they take a defence
// position there (Unit.Brace) or the guard post calls them in. Never in the Quenching's truce.
using System.Collections.Generic;
using UnityEngine;
using StarForge.Sim;
using StarForge.World;

namespace StarForge.AI
{
    public sealed partial class Commander
    {
        /// <summary>The A/B: no recon by fire (AgentInbox and AIEvalRunner clear it).</summary>
        public static bool LegacyReconFire;
        const float ReconEvery = 1.5f, ReconLostMin = 1.5f, ReconLostMax = 12f, ReconSpotRest = 15f, ReconSpotApart = 10f, ReconNearest = 8f;
        const int ReconShooters = 4;

        float reconLookAt, reconBackAt;
        readonly List<Unit> reconSel = new List<Unit>(8), reconOut = new List<Unit>(16);
        readonly List<(Vector2 at, float until)> reconSpots = new List<(Vector2 at, float until)>(16);
        readonly List<Remembered> reconLost = new List<Remembered>(16);
        static readonly System.Comparison<Remembered> ByFreshest = (a, b) => b.lastSeen.CompareTo(a.lastSeen);

        /// <summary>Orders given, units sent, units handed back (the evaluation line and trials).</summary>
        public int ReconOrders, ReconUnits, ReconHandedBack;
        public Vector2 LastReconAt { get; private set; }

        /// <summary>From RunMicro, after the truce's return.</summary>
        void RunReconFire()
        {
            if (LegacyReconFire || w.Truce) return;
            float now = w.time;
            HandBackRecon(now);
            if (now < reconLookAt) return;
            reconLookAt = now + ReconEvery;
            for (int i = reconSpots.Count - 1; i >= 0; i--) if (now >= reconSpots[i].until) reconSpots.RemoveAt(i);
            if (main.Count == 0 || !Budget.Can(3)) return;

            // What it lost lately: armed, on the ground, not a building, a worker or a Mech (its guns are not a rifle's to answer).
            reconLost.Clear();
            foreach (var r in Perception.Enemies)
            {
                float age = now - r.lastSeen;
                if (age < ReconLostMin || age > ReconLostMax || r.stillVisible) continue;
                if (r.type == UnitType.Worker || r.type == UnitType.Mech || r.type == UnitType.None || r.type >= UnitType.Count) continue;
                var D = Defs.Get(r.type);
                if (D.building || D.flying || !D.Armed || D.Autonomous) continue;
                if (!Perception.Reactable(r, reactionDelay)) continue;
                bool rested = false;
                foreach (var sp in reconSpots) if ((sp.at - r.pos).sqrMagnitude < ReconSpotApart * ReconSpotApart) { rested = true; break; }
                if (!rested) reconLost.Add(r);
            }
            if (reconLost.Count == 0) return;
            reconLost.Sort(ByFreshest);

            foreach (var r in reconLost)
            {
                reconSel.Clear();
                foreach (var u in main)
                {
                    if (!Unit.Live(u) || u.deserted || !u.CanFireAtGround || u.fireAtOrdered || Unit.Live(u.target) || u.Moving) continue;
                    if (u.order != Order.Idle && u.order != Order.Hold) continue;
                    if (u.mode == SoldierMode.Panic || u.mode == SoldierMode.Pinned || reconOut.Contains(u)) continue;
                    float d = u.Dist(r.pos);
                    if (d > u.def.range - 1f || d < Mathf.Max(ReconNearest, u.def.minRange + 1f)) continue;
                    // Nearest first: an insertion into a short list.
                    int at = reconSel.Count;
                    while (at > 0 && reconSel[at - 1].Dist(r.pos) > d) at--;
                    if (at < ReconShooters) { reconSel.Insert(at, u); if (reconSel.Count > ReconShooters) reconSel.RemoveAt(ReconShooters); }
                }
                if (reconSel.Count == 0) continue;
                if (!Pay(3, "ReconFire", 9201)) return;   // select, F, click
                Budget.Note(now);
                lastSelHash = -1f;
                w.CmdFireAt(reconSel, r.pos);
                reconSpots.Add((r.pos, now + ReconSpotRest));
                foreach (var u in reconSel) if (!reconOut.Contains(u)) reconOut.Add(u);
                reconBackAt = Mathf.Max(reconBackAt, now + TacticalRules.FireAtLasts + 0.5f);
                ReconOrders++;
                ReconUnits += reconSel.Count;
                LastReconAt = r.pos;
                return;
            }
        }

        /// <summary>Those whose fire is spent, still on the Hold it left them on, are stopped (Idle where they stand).</summary>
        void HandBackRecon(float now)
        {
            if (reconOut.Count == 0 || now < reconBackAt) return;
            reconSel.Clear();
            for (int i = reconOut.Count - 1; i >= 0; i--)
            {
                var u = reconOut[i];
                if (!Unit.Live(u) || u.order != Order.Hold) { reconOut.RemoveAt(i); continue; }
                if (!u.fireAtOrdered) reconSel.Add(u);
            }
            if (reconSel.Count == 0) { if (reconOut.Count > 0) reconBackAt = now + 1f; return; }
            if (!Pay(2, "ReconBack", 9202)) { reconBackAt = now + 1f; return; }
            Budget.Note(now);
            lastSelHash = -1f;
            w.CmdStop(reconSel);
            ReconHandedBack += reconSel.Count;
            foreach (var u in reconSel) reconOut.Remove(u);
            if (reconOut.Count > 0) reconBackAt = now + 1f;
        }
    }
}
