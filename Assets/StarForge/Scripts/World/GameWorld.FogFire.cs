// GameWorld.FogFire.cs -- a tank's roof gun firing at a point (Unit.FogFire: where the man it was on was last seen),
// decided when fired like any other round: it strikes whatever is really on its line. The soldiers' fire into the
// fog is blind fire's own (FireBlind).
using UnityEngine;
using StarForge.Sim;

namespace StarForge.World
{
    public sealed partial class GameWorld
    {
        /// <summary>Losses fired into: a man lost in the fight (Unit.NoteLostInFog) or a roof gun's (GunFogFire); and
        /// a roof gun's rounds at a point. Trials read them as differences.</summary>
        public int FogEpisodes, GunFogShots, GunFogHits;

        /// <summary>Smoke the fog fire must respect, as blind fire does: he stands in a cloud, or his own side's lies on the line
        /// (firing out of or through it gives away the men it screens).</summary>
        public bool OwnSmokeBlocks(Vector2 from, Vector2 to, int team)
        {
            float inside = TacticalRules.SmokeRadius + 1f;
            for (int i = 0; i < SmokeClouds.Count; i++)
            {
                var c = SmokeClouds[i];
                if (time >= c.until) continue;
                if ((c.at - from).sqrMagnitude < inside * inside) return true;
                if (c.team == team && DistToSegment(c.at, from, to) < TacticalRules.SmokeRadius) return true;
            }
            return false;
        }

        public void FireTankGunAt(Unit s, Vector2 at)
        {
            if (Truce || s.inGrounds || SanctBlocks(s.pos, at)) return;
            Vector2 to2 = at - s.pos;
            float len = to2.magnitude;
            Vector2 n = len > 1e-3f ? to2 / len : Vector2.up;
            Vector3 muzzle = s.Ground + Vector3.up * GunHeightOf(s) + new Vector3(n.x, 0f, n.y) * 0.6f;
            LastBlindAt = at;
            Vector3 aim = Map.Ground(at) + Vector3.up * 0.7f;
            Vector3 dir = aim - muzzle;
            float dist = dir.magnitude;
            dir = dist > 1e-3f ? dir / dist : new Vector3(n.x, 0f, n.y);
            Vector3 right = Vector3.Cross(Vector3.up, dir).normalized;
            Vector3 up = Vector3.Cross(dir, right);
            Gauss(out float ex, out float ey);
            float sd = TacticalRules.TankGunSpread * TacticalRules.BlindSpreadMul;
            dir = (dir + right * (ex * sd) + up * (ey * sd)).normalized;
            float reach = Mathf.Max(TacticalRules.TankGunRange, s.def.range);
            Vector3 far = muzzle + dir * Mathf.Max(reach * 1.25f, dist + 6f);
            float stop = Sight.FirstStop(muzzle, far, Plants, boulders);
            var ore = Sight.StopOre;
            float oreStop = stop;
            Unit struck = StruckOnLine(s, muzzle, far, ref stop);
            struck = StraysOnLine(s, muzzle, far, ref stop, struck);   // GameWorld.Wounds: the wounded and celebrants on the line
            Vector3 end = muzzle + (far - muzzle) * stop;
            float dmg = TacticalRules.TankGunDamage * TacticalRules.TankGunMul(s.Type) * (1f + 0.15f * s.rank) * WeaponMul(s);
            if (struck == null && ore != null && stop >= oreStop) StrikeOre(ore, dmg, end, dir, false);
            TankGunShots++;
            GunFogShots++;
            if (struck != null)
            {
                TankGunHits++;
                GunFogHits++;
                RoundStrikes(s, struck, struck.def.bodyRadius > 0f ? dmg : struck.def.Heavy || struck.def.building ? dmg * 0.1f : dmg * 0.4f);
            }
            Tracer(s, muzzle, end, stop < 1f, true);
            SuppressAlong(s, muzzle, end);
            RevealShooter(s);
            Raise(new GameEvent { kind = GameEventKind.Fire, unit = s, type = s.Type, team = s.team, pos = muzzle, dir = new Vector3(n.x, 0f, n.y), projectileKind = ProjMG });
        }
    }
}
