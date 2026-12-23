// Unit.Truce.cs -- the Night of the Quenching's truce, for one unit (GameWorld.Night). From the
// darkening to lauds no gun fires: UpdateCombat stops here (a soldier after his own thinking, so he
// still takes orders and cover and his suppression ebbs), and TryThrow and the camp's alarm ask
// GameWorld.Truce too.
using StarForge.Sim;

namespace StarForge.World
{
    public sealed partial class Unit
    {
        /// <summary>A truce with one side alone (GameWorld.SetTruce): its men let go, an ordered attack on them too (it stands),
        /// and forgotten where they were last seen, or he would fire on at a man lost in the smoke or the fog.</summary>
        internal void LetGoForTruce(int side)
        {
            bool Theirs(Unit o) => o != null && o.team == side;
            if (Theirs(target))
            {
                HoldFireForTruce();
                target = null;
                targetOrdered = false;
                if (order == Order.Attack) { order = Order.Idle; Halt(); }
            }
            if (Theirs(blindOf)) { blindOf = null; if (!fireAtOrdered) blindFireUntil = -99f; }
            if (Theirs(seenOf)) seenOf = null;
            if (Theirs(tankGunTarget)) tankGunTarget = null;
            if (Theirs(gunSeenOf)) { gunSeenOf = null; gunFogUntil = -99f; }
            if (mech != null) foreach (var g in mech.guns) if (Theirs(g.target)) g.target = null;
        }

        /// <summary>Hold fire: a target it picked up itself is dropped (an ordered attack's is kept:
        /// it walks to it and stands), and so is an order to fire at ground.</summary>
        void HoldFireForTruce()
        {
            if (!(order == Order.Attack && targetOrdered)) target = null;
            fireAtOrdered = false;
            blindFireUntil = -99f;
            fireBlocked = false;
            throwing = Thrown.None;   // a frag in its wind-up is not thrown (one already in the air lands)
        }
    }
}
