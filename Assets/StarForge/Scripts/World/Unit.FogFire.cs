// Unit.FogFire.cs -- fire into the fog (2026-11-25, the user's "anti fog strategy needs to be better: actively
// fire in it"). Blind fire (Unit.Tactical) answered smoke only; now a man who loses the enemy he was fighting --
// into woods, behind a rise, lying down where he cannot be made out -- fires where his side last saw him, as into
// smoke: FogFireFor at the blind spread and pace, a mortar FogFireLobs bombs. Only an enemy that fights back,
// only one he was in a fight with (either fired in the last 3 s), only within his reach; the aim is the point the
// side saw, never where the man went (no knowledge leak), and time is the only end (nothing the side does not
// know may stop it either). A tank's roof gun does the same at the man it was on (GunFogFire). Everything else
// is blind fire's: friends in the lane hold it, a new target ends it, hiding or moving he does not fire.
using UnityEngine;
using StarForge.Sim;

namespace StarForge.World
{
    public sealed partial class Unit
    {
        /// <summary>The A/B: blind fire into smoke only, a roof gun silent at a man it lost (cleared on play stop).</summary>
        public static bool LegacyFogFire;
        public const float FogFireFor = 4f, FogFireWindow = 3f, GunFogFor = 3f;
        public const int FogFireLobs = 2;

        /// <summary>The blind fire going on is at a man lost in the fog, not in smoke: no cloud's going ends it.</summary>
        [System.NonSerialized] bool blindFog;
        /// <summary>Its roof gun's last sighting of the man it was on, and its own fire at that spot until.</summary>
        [System.NonSerialized] Unit gunSeenOf;
        [System.NonSerialized] Vector2 gunSeenPoint, gunFogAt;
        [System.NonSerialized] float gunSeenTime = -99f, gunFogUntil = -99f;

        /// <summary>Where its roof gun is firing into the fog now, if it is (read by View/RoofGun only).</summary>
        public bool GunFogAim(out Vector2 at) { at = gunFogAt; return world != null && world.time < gunFogUntil; }

        /// <summary>From NoteLostInSmoke when no smoke screens the point: a man lost in the fight is fired at where he
        /// was seen. False if this one is not to be (then nothing changes).</summary>
        bool NoteLostInFog()
        {
            if (LegacyFogFire || !Live(seenOf) || seenOf.Untargetable || seenOf.def.flying || seenOf.def.building || !GameWorld.FightsBack(seenOf)) return false;
            float now = world.time;
            if (now - firedAt > FogFireWindow && now - seenOf.firedAt > FogFireWindow) return false;
            float d = Dist(seenPoint);
            if (d > def.range || d < def.minRange) return false;
            if (world.OwnSmokeBlocks(pos, seenPoint, team)) return false;
            blindFog = true;
            blindAt = seenPoint;
            blindOf = seenOf;
            blindFireUntil = now + FogFireFor;
            blindLobsLeft = FogFireLobs;
            world.FogEpisodes++;
            return true;
        }

        /// <summary>The roof gun (TickTank, after its plain-Move rule): it notes where its man was seen while it sees him,
        /// and once he is lost within its reach it keeps firing there for GunFogFor at the blind spread and pace. True
        /// while it does (the gun's own target waits).</summary>
        bool GunFogFire(float now)
        {
            if (LegacyFogFire) return false;
            if (Live(tankGunTarget) && !tankGunTarget.Untargetable && world.Sees(team, tankGunTarget))
            {
                gunSeenOf = tankGunTarget;
                gunSeenPoint = tankGunTarget.pos;
                gunSeenTime = now;
                gunFogUntil = -99f;
                return false;
            }
            // A man struck down (wounded) is fired on by no one, his last-seen spot neither (the wounds round's rule).
            if (Live(gunSeenOf) && gunSeenOf.Untargetable) { gunSeenOf = null; gunFogUntil = -99f; }
            if (gunFogUntil < gunSeenTime && Live(gunSeenOf) && now - gunSeenTime < FogFireWindow && !world.Sees(team, gunSeenOf) &&
                !gunSeenOf.def.flying && GameWorld.FightsBack(gunSeenOf) &&
                (gunSeenPoint - pos).magnitude <= Mathf.Max(TacticalRules.TankGunRange, def.range) && !world.OwnSmokeBlocks(pos, gunSeenPoint, team))
            {
                gunFogAt = gunSeenPoint;
                gunFogUntil = now + GunFogFor;
                world.FogEpisodes++;
            }
            if (now < gunFogUntil && world.OwnSmokeBlocks(pos, gunFogAt, team)) { gunFogUntil = now; return false; }
            if (now >= gunFogUntil) return false;
            if (now < tankGunReadyAt) return true;
            if (!TacticalRules.LegacyFriendlyFire && world.FriendInLane(this, gunFogAt, TacticalRules.TankGunSpread * TacticalRules.BlindSpreadMul) != null)
            {
                tankGunReadyAt = now + 0.25f;
                world.RoundsHeldForFriends++;
                return true;
            }
            tankGunReadyAt = (now - tankGunReadyAt < 0.1f ? tankGunReadyAt : now) + TacticalRules.TankGunCooldown * TacticalRules.BlindCadenceMul;
            world.FireTankGunAt(this, gunFogAt);
            return true;
        }
    }
}
