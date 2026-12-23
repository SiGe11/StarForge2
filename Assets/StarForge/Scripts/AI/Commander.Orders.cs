// Commander.Orders.cs -- a mission's orders to a staff (docs/campaign/campaign-design.md, R8): hold until, strike at, guard
// this. They say what the army is for and nothing else: the staff still pays every order from its ActionBudget, sees only
// what its side sees, meets a raid on its base, breaks off a lost fight and gathers again. With no order given (every
// match but a mission's) nothing here is read past one test and no random number is drawn.
using UnityEngine;

namespace StarForge.AI
{
    public enum StaffOrder { None, Hold, Strike, Guard }

    public sealed partial class Commander
    {
        StaffOrder staffOrder;
        Vector2 staffAt;
        float staffUntil;
        bool staffThere;   // the strike has reached its place: from there it fights as any wave

        public StaffOrder Standing => staffOrder;
        /// <summary>A strike's army has come to the place it was sent to.</summary>
        public bool StrikeArrived => staffOrder == StaffOrder.Strike && staffThere;

        /// <summary>No attack and no raid before <paramref name="until"/> (match seconds): it builds and keeps its base.</summary>
        public void OrderHold(float until) => Give(StaffOrder.Hold, Perception.Home, until);

        /// <summary>The army goes to <paramref name="at"/> now, whatever its plan would wait for, and fights there until <paramref name="until"/>.</summary>
        public void OrderStrike(Vector2 at, float until)
        {
            Give(StaffOrder.Strike, w.NearestReachable(Perception.Home, at), until);
            if (waveOn) { waveAt = staffAt; staging = false; reissueWave = true; }   // a wave already out turns to it
        }

        /// <summary>The army stands at <paramref name="at"/> instead of before its base, and attacks nothing else.</summary>
        public void OrderGuard(Vector2 at, float until) => Give(StaffOrder.Guard, w.NearestReachable(Perception.Home, at), until);

        /// <summary>Its own judgement again.</summary>
        public void OrderFree() { staffOrder = StaffOrder.None; staffThere = false; }

        void Give(StaffOrder order, Vector2 at, float until)
        {
            staffOrder = order;
            staffAt = at;
            staffUntil = until;
            staffThere = false;
        }

        /// <summary>First thing in RunTactics: an order whose time is up lapses.</summary>
        void LapseOrders() { if (staffOrder != StaffOrder.None && w.time >= staffUntil) OrderFree(); }

        /// <summary>Told to stay where it is: no wave, no raid.</summary>
        bool Kept => staffOrder == StaffOrder.Hold || staffOrder == StaffOrder.Guard;

        /// <summary>A strike still on its way to the place named.</summary>
        bool StrikeOnWay => staffOrder == StaffOrder.Strike && !staffThere;

        /// <summary>The order's word over the plan's on whether to attack. A beaten strike still gathers first.</summary>
        bool UnderOrders(bool wantAttack, float army)
        {
            if (staffOrder == StaffOrder.None) return wantAttack;
            if (Kept) return false;
            return w.time >= regroupUntil || army >= regroupArmy;
        }

        void NoteStrike(Vector2 mainCentre)
        {
            if (StrikeOnWay && (mainCentre - staffAt).magnitude < 18f) staffThere = true;
        }
    }
}
