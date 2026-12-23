// Unit.Air.cs -- the new combat's aircraft (phase 7): the Swift's energy and break turns, missiles with a lock,
// flares, rearming by an Airfield; the Kestrel's machine gun at the ground. Numbers in TacticalRules.
using UnityEngine;
using StarForge.Sim;
using Unity.Scripting.LifecycleManagement;
using static StarForge.SFMath;

namespace StarForge.World
{
    [NoAutoStaticsCleanup]
    public partial class Unit
    {
        /// <summary>The Swift's speed under the new combat (0 until it first flies).</summary>
        [System.NonSerialized] public float planeSpeed;
        [System.NonSerialized] public int airMissiles = -1, airFlares = -1, airRockets = -1;
        [System.NonSerialized] float rocketReadyAt;
        [System.NonSerialized] public float airWarnedAt = -99f;
        [System.NonSerialized] float airRearmAt, flareReadyAt, lockSince = -1f, breakUntil, breakSide, breakLookAt;
        [System.NonSerialized] Unit lockOn;
        /// <summary>The ground an aircraft holds its height over (world y): the terrain or lake under it and ahead on its
        /// way, eased, so it does not copy every rise and dip (TacticalRules.Air*). NaN until it first flies.</summary>
        [System.NonSerialized] public float airBase = float.NaN;
        [System.NonSerialized] float airBaseVel;
        /// <summary>A downed aircraft's fall (GameWorld.Air), for its wreck to start on the same way; null otherwise.</summary>
        [System.NonSerialized] public GameWorld.AirCrash crash;

        /// <summary>What an aircraft's height is measured from: its eased ground, or (not flown yet, or the old rule) the
        /// ground or water right under it. AirPoint, its muzzles and the view all take it.</summary>
        public float AirBaseY => TacticalRules.LegacyAirHeight || float.IsNaN(airBase) ? AirGroundAt(pos) : airBase;

        float AirGroundAt(Vector2 p)
        {
            var m = world.Map;
            return Mathf.Max(m.HeightAt(world.ClampToMap(p)), m.waterLevel);
        }

        /// <summary>Ease the height's ground toward the highest of what is under it and ahead along <paramref name="vel"/>:
        /// a crest is climbed for before it comes, a dip is not dropped into. Per second, so 1x and 8x fly alike; no random.</summary>
        void TickAirBase(float dt, Vector2 vel)
        {
            float under = AirGroundAt(pos);
            if (float.IsNaN(airBase)) { airBase = under; airBaseVel = 0f; }
            float want = under;
            float step = TacticalRules.AirAhead / TacticalRules.AirAheadSteps;
            for (int i = 1; i <= TacticalRules.AirAheadSteps; i++)
                want = Mathf.Max(want, AirGroundAt(pos + vel * (step * i)));
            float w = want > airBase ? TacticalRules.AirRise : TacticalRules.AirSettle;
            airBaseVel += (-w * w * (airBase - want) - 2f * w * airBaseVel) * dt;
            airBaseVel = Mathf.Clamp(airBaseVel, -TacticalRules.AirClimbMax, TacticalRules.AirClimbMax);
            airBase += airBaseVel * dt;
            if (airBase < under - TacticalRules.AirSag)
            {
                airBase = under - TacticalRules.AirSag;
                if (airBaseVel < 0f) airBaseVel = 0f;
            }
        }

        void TickAir(float dt)
        {
            float now = world.time;
            if (airMissiles < 0)
            {
                airMissiles = Type == UnitType.Swift ? TacticalRules.AirMissiles : 0;
                airRockets = Type == UnitType.Swift ? TacticalRules.SwiftRockets : 0;
                airFlares = Type == UnitType.Swift || Type == UnitType.Kestrel ? TacticalRules.AirFlares : 0;
            }
            // Flares as a missile comes at it.
            if (airFlares > 0 && now - airWarnedAt < 0.5f && now >= flareReadyAt)
            {
                airFlares--;
                flareReadyAt = now + 4f;
                world.PopFlares(this);
            }
            if (now >= airRearmAt)
            {
                airRearmAt = now + 10f;
                int fullM = Type == UnitType.Swift ? TacticalRules.AirMissiles : 0;
                int fullF = Type == UnitType.Swift || Type == UnitType.Kestrel ? TacticalRules.AirFlares : 0;
                int fullR = Type == UnitType.Swift ? TacticalRules.SwiftRockets : 0;
                if ((airMissiles < fullM || airFlares < fullF || airRockets < fullR) && world.NearAirfield(this))
                {
                    if (airMissiles < fullM) airMissiles++;
                    if (airFlares < fullF) airFlares++;
                    if (airRockets < fullR) airRockets = Mathf.Min(fullR, airRockets + 2);
                }
            }
            // The Night of the Quenching. TickAir is reached only from UpdateCombat, after its gate, so this is a second
            // guard; a new gun path still asks the truce itself (World notes).
            if (world.Truce) return;
            if (Type == UnitType.Swift) { TickMissileLock(now); if (!TacticalRules.LegacyAir) TickRockets(now); }
            if (Type == UnitType.Kestrel) TickGunship(now);
        }

        /// <summary>A missile once an enemy aircraft has stood in its nose's cone, 15-45 m off, for a second.</summary>
        void TickMissileLock(float now)
        {
            if (airMissiles <= 0 || !Live(target) || !target.def.flying || !world.AtWar(team, target.team) || !world.Sees(team, target)) { lockSince = -1f; return; }
            Vector2 to = target.pos - pos;
            float d = to.magnitude;
            float off = Mathf.Abs(WrapAngle(Mathf.Atan2(to.x, to.y) - yaw));
            if (d < TacticalRules.MissileLockMin || d > TacticalRules.MissileLockMax || off > TacticalRules.MissileCone) { lockSince = -1f; return; }
            if (lockOn != target || lockSince < 0f) { lockOn = target; lockSince = now; return; }
            if (now - lockSince < TacticalRules.MissileLockTime) return;
            airMissiles--;
            lockSince = -1f;
            world.FireAirMissile(this, target);
        }

        /// <summary>The Swift's rockets: a pair on a run at what it is after on the ground, once its nose is on it at
        /// 10-32 m (not on a plain Move).</summary>
        void TickRockets(float now)
        {
            if (airRockets < 2 || now < rocketReadyAt || !Live(target) || target.def.flying || !world.AtWar(team, target.team)) return;
            if ((order == Order.Move && !hurry) || !world.Sees(team, target) || world.SanctBlocks(this, target)) return;   // the kept twin house
            Vector2 to = target.pos - pos;
            float d = to.magnitude;
            if (d < TacticalRules.SwiftRocketMin || d > TacticalRules.SwiftRocketMax) return;
            if (Mathf.Abs(WrapAngle(Mathf.Atan2(to.x, to.y) - yaw)) > TacticalRules.SwiftRocketCone) return;
            // Its own men by the target (the Commander sends aircraft to squads in contact): held, looked at again in a
            // quarter second. The reach covers the burst, the rockets' scatter and the target's lead.
            if (!TacticalRules.LegacyFriendlyFire && !world.FriendsClear(this, target.pos, TacticalRules.SwiftRocketSplash + 3f, 1f))
            {
                rocketReadyAt = now + 0.25f;
                world.RoundsHeldForFriends++;
                return;
            }
            airRockets -= 2;
            rocketReadyAt = now + TacticalRules.SwiftRocketEvery;
            world.FireSwiftRockets(this, target);
        }

        /// <summary>The Kestrel stays a hovering gunship: its rockets as before, and a machine gun at men and light things
        /// on the ground (the tanks' gun, from its height).</summary>
        void TickGunship(float now)
        {
            if (now >= tankLookAt)
            {
                tankLookAt = now + 0.5f;
                tankGunTarget = world.TankGunTarget(this);
            }
            if (order == Order.Move && !hurry) return;
            if (!Live(tankGunTarget) || now < tankGunReadyAt) return;
            if (!world.Sees(team, tankGunTarget)) { tankGunTarget = null; return; }
            tankGunReadyAt = (now - tankGunReadyAt < 0.1f ? tankGunReadyAt : now) + TacticalRules.TankGunCooldown;
            world.FireTankGun(this, tankGunTarget);
        }

        /// <summary>A break: an enemy aircraft close behind with it in its nose, or a missile after it, and it turns
        /// hard to one side and dives for 2 s.</summary>
        bool PlaneBreaks(ref Vector2 steer, Vector2 heading)
        {
            float now = world.time;
            if (now >= breakUntil)
            {
                if (now < breakUntil + 3f || now < breakLookAt) return false;
                breakLookAt = now + 0.25f;
                var chaser = world.ChaserBehind(this);
                if (chaser == null) return false;
                Vector2 from = chaser.pos;
                Vector2 side = new Vector2(heading.y, -heading.x);
                breakSide = Vector2.Dot(from - pos, side) > 0f ? -1f : 1f;
                breakUntil = now + 2f;
                world.PlaneBreaks++;
            }
            Vector2 s = new Vector2(heading.y, -heading.x) * breakSide;
            steer = pos + (heading * 0.3f + s).normalized * 20f;
            return true;
        }
    }
}
