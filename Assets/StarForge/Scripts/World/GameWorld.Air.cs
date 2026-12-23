// GameWorld.Air.cs -- the new combat's aircraft (phase 7): cannon rounds decided when fired, missiles and flares,
// rearming, who is on whose tail. The plane's own state is in Unit.Air.cs; numbers in TacticalRules.
using UnityEngine;
using StarForge.Sim;
using Unity.Scripting.LifecycleManagement;
using static StarForge.SFMath;

namespace StarForge.World
{
    [NoAutoStaticsCleanup]
    public partial class GameWorld
    {
        /// <summary>Counters for the dogfight trial.</summary>
        public int CannonShotsAtAir, CannonHitsAtAir, AirMissilesFired, FlaresPopped, MissilesDecoyed, PlaneBreaks;
        /// <summary>Squad reports a Commander acted on (phase 8).</summary>
        public int SquadFallBacksHeard, SquadAirCallsHeard;

        /// <summary>How high a gun on it stands over the ground: a tank's roof, or an aircraft's height.</summary>
        float GunHeightOf(Unit s) => s.def.flying ? AirPoint(s).y - s.Ground.y : TacticalRules.TankGunHeight;

        // ------------------------------------------------------------ a downed aircraft falls (2026-11-25)
        /// <summary>An aircraft on its way down: it falls on its way under gravity and strikes what it lands on
        /// (LandCrash). The world's, not the unit's: the unit is gone 1.3 s after it dies, and the fall from its height
        /// takes about as long. The view's wreck starts on the same way and falls the same (View/UnitWreck).</summary>
        public sealed class AirCrash
        {
            public Vector3 pos, vel;
            public int team, unitId;
            public UnitType type;
            public bool landed;
            public float landedAt;
        }
        public readonly System.Collections.Generic.List<AirCrash> Crashes = new System.Collections.Generic.List<AirCrash>();
        readonly System.Collections.Generic.List<Unit> crashBuf = new System.Collections.Generic.List<Unit>();
        /// <summary>The crash trial's counters, and the last landing (read against where the wreck came down).</summary>
        public int CrashesBegun, CrashesLanded, CrashesWet, CrashHits, CrashFriendHits, CrashKills;
        public float CrashDamageDealt;
        public Vector3 LastCrashAt;

        /// <summary>A downed aircraft starts its fall from where it flew, on its way, knocked a little along the blow
        /// that downed it (the kill's own direction and force: no random number).</summary>
        void BeginCrash(Unit u)
        {
            Vector2 v = u.flyVel + u.killDir * (u.killForce * 2f);
            var c = new AirCrash { pos = AirPoint(u), vel = new Vector3(v.x, 0f, v.y), team = u.team, unitId = u.id, type = u.Type };
            u.crash = c;
            Crashes.Add(c);
            CrashesBegun++;
        }

        void TickCrashes(float dt)
        {
            for (int i = Crashes.Count - 1; i >= 0; i--)
            {
                var c = Crashes[i];
                if (c.landed)
                {
                    if (time - c.landedAt > 5f) Crashes.RemoveAt(i);
                    continue;
                }
                c.vel.y -= TacticalRules.CrashGravity * dt;
                Vector3 np = c.pos + c.vel * dt;
                var flat = new Vector2(np.x, np.z);
                var inside = ClampToMap(flat);
                if (inside != flat) { np.x = inside.x; np.z = inside.y; c.vel.x = c.vel.z = 0f; }
                float ground = Map.HeightAt(inside);
                float floor = Mathf.Max(ground, Map.waterLevel);
                if (np.y > floor) { c.pos = np; continue; }
                // Where along the step it met the ground.
                float drop = c.pos.y - np.y;
                float f = drop > 1e-4f ? Mathf.Clamp01((c.pos.y - floor) / drop) : 1f;
                Vector3 at = Vector3.Lerp(c.pos, np, f);
                var at2 = new Vector2(at.x, at.z);
                ground = Map.HeightAt(at2);
                at.y = Mathf.Max(ground, Map.waterLevel);
                c.pos = at;
                c.landed = true;
                c.landedAt = time;
                LandCrash(c, ground < Map.waterLevel - 0.3f);
            }
        }

        /// <summary>It strikes the ground: everything round where it lands is hurt, friend and foe alike (a friend's
        /// source is himself, as from a friend's burst: no alarm, no kill for the enemy, a loss to morale); in the lake
        /// it sinks and hurts nothing. A crash is no gun: the truce does not stop it (none is downed in one).</summary>
        void LandCrash(AirCrash c, bool wet)
        {
            CrashesLanded++;
            LastCrashAt = c.pos;
            if (wet) { CrashesWet++; return; }
            var at = new Vector2(c.pos.x, c.pos.z);
            float r = TacticalRules.CrashRadius(c.type), dmg = TacticalRules.CrashDamage(c.type);
            if (!TacticalRules.LegacyFriendlyFire)
            {
                crashBuf.Clear();
                CellRange(at, r + LargestRadius, out int x0, out int x1, out int z0, out int z1);
                for (int z = z0; z <= z1; z++)
                    for (int x = x0; x <= x1; x++)
                        for (int i = gridHead[z * GRID + x]; i >= 0; i = gridNext[i])
                        {
                            var o = i < units.Count ? units[i] : null;
                            if (o == null || o.dying || !IsSide(o.team) || o.def.flying || o.Untargetable) continue;
                            if ((o.pos - at).magnitude - (o.def.bodyRadius > 0f ? o.BodyRadius : o.def.radius) <= r) crashBuf.Add(o);
                        }
                foreach (var o in crashBuf)
                {
                    if (o.dying) continue;
                    float d = Mathf.Max(0f, (o.pos - at).magnitude - (o.def.bodyRadius > 0f ? o.BodyRadius : o.def.radius));
                    float k = 1f - 0.8f * Saturate(d / r);
                    float cls = o.def.building ? TacticalRules.CrashVsStructure : o.def.Heavy ? TacticalRules.CrashVsHeavy
                              : o.def.bodyRadius > 0f ? (o.posture == Posture.Prone ? 0.6f : 1f) : TacticalRules.CrashVsLight;
                    bool own = Allied(o.team, c.team);
                    CrashHits++;
                    if (own) CrashFriendHits++;
                    CrashDamageDealt += dmg * k * cls;
                    Damage(o, dmg * k * cls, at, own ? o : null, true);
                    if (o.dying) CrashKills++;
                    else if (!o.def.building) Shove(o, o.pos - at, 4f * k);
                }
            }
            Blast(c.pos, r * 0.9f, r * 0.6f, 0.3f, 0.45f);
            Vector3 way = new Vector3(c.vel.x, 0f, c.vel.z);
            Raise(new GameEvent
            {
                kind = GameEventKind.Impact, team = c.team, pos = c.pos, dir = way.sqrMagnitude > 1e-4f ? way.normalized : Vector3.down,
                scale = c.type == UnitType.Kestrel ? 2f : 1.6f, projectileKind = 1
            });
        }

        /// <summary>A cannon round at an aircraft, decided when fired: the nearer its nose is on the target and the
        /// closer, the likelier a hit; a miss flies on and hurts no one.</summary>
        void DecideCannon(Unit s, Unit t, Projectile p)
        {
            Vector2 to = t.pos - s.pos;
            float d = to.magnitude;
            float off = Mathf.Abs(Mathf.DeltaAngle(s.yaw * Mathf.Rad2Deg, Mathf.Atan2(to.x, to.y) * Mathf.Rad2Deg)) * Mathf.Deg2Rad;
            float cone = Mathf.Clamp01(off / 0.35f);
            float pk = TacticalRules.CannonHitBase * (1f - cone * cone) * (1f - 0.5f * Mathf.Clamp01(d / Mathf.Max(1f, s.def.range)));
            CannonShotsAtAir++;
            // A dogfight is passes, not a snap kill: four hits took a Swift down (vsAir 2.0) in about 0.7 s of fire.
            p.vsAir = TacticalRules.CannonVsAir;
            if (CombatRoll() < pk) { CannonHitsAtAir++; return; }
            p.coverStopped = true;
        }

        /// <summary>A missile at an aircraft: a seeker on its tail, harmless if flares draw it off.</summary>
        public void FireAirMissile(Unit s, Unit t)
        {
            Vector3 m = Muzzle(s, -0.2f, 0.8f);
            var p = Round(s, t, 5, m, TacticalRules.MissileSpeed);
            Vector3 aim = AimPoint(t);
            p.from = m;
            p.aim = aim;
            p.ctrl = Vector3.Lerp(m, aim, 0.4f) + Vector3.up * 1.5f;
            p.dmg = TacticalRules.MissileDamage * WeaponMul(s);
            p.splash = 0f;
            p.hitsAir = true;
            p.hitsGround = false;
            p.vsAir = 1f;
            p.flight = Mathf.Max(0.3f, (t.pos - s.pos).magnitude / TacticalRules.MissileSpeed);
            p.life = p.flight + 1f;
            AirMissilesFired++;
            RaiseFire(s, m, (AimPoint(t) - m).normalized, 5);
        }

        /// <summary>A pair of unguided rockets off the Swift's wings at a ground target: each a short curve down onto
        /// where the target will be by what is seen of its pace, a couple of metres apart, bursting there on whatever stands.</summary>
        public void FireSwiftRockets(Unit s, Unit t)
        {
            Vector3 v = t.Velocity;
            for (int i = 0; i < 2; i++)
            {
                float side = i == 0 ? -1f : 1f;
                Vector3 m = Muzzle(s, -0.5f, 0.4f) + new Vector3(Mathf.Cos(s.yaw), 0f, -Mathf.Sin(s.yaw)) * (0.9f * side);
                var p = projectilePool.Count > 0 ? projectilePool.Pop() : new Projectile();
                p.alive = true;
                p.kind = 5;
                p.pos = p.prevPos = m;
                p.shooter = s;
                p.team = s.team;
                p.bounces = 0;
                p.purge = false;
                p.age = 0f;
                p.vsSoldier = 1f;
                float dist = (AimPoint(t) - m).magnitude;
                float flight = Mathf.Clamp(dist / TacticalRules.SwiftRocketSpeed + 0.15f, 0.3f, 1.2f);
                int k = s.id * 7 + (int)(time * 13f) + i;
                Vector2 jitter = new Vector2(Mathf.Cos(k * 2.39996f), Mathf.Sin(k * 2.39996f)) * (0.6f + 0.8f * Mathf.Repeat(k * 0.618034f, 1f));
                Vector3 aim = Map.Ground(t.pos + new Vector2(v.x, v.z) * flight + jitter) + Vector3.up * 0.4f;
                // Unguided: no target to follow; a burst, not a direct round, so no cover verdict.
                p.target = null;
                p.coverStopped = false;
                p.targetSheltered = false;
                p.vel = (aim - m).normalized;
                p.from = m;
                p.aim = aim;
                p.ctrl = Vector3.Lerp(m, aim, 0.5f) + Vector3.up * 0.6f;
                p.flight = flight;
                p.life = flight + 0.5f;
                p.dmg = TacticalRules.SwiftRocketDamage * WeaponMul(s);
                p.splash = TacticalRules.SwiftRocketSplash;
                p.bonusVsWorkers = 1f;
                p.vsLight = 1f; p.vsHeavy = 1f; p.vsStructure = 0.8f; p.vsAir = 0f;
                p.hitsAir = false;
                p.hitsGround = true;
                SwiftRocketsFired++;
                projectiles.Add(p);
                RaiseFire(s, m, (aim - m).normalized, 5);
            }
        }

        /// <summary>A missile has just been launched at this aircraft.</summary>
        public void WarnAir(Unit shooter, Unit t)
        {
            if (t == null || !t.def.flying) return;
            t.airWarnedAt = time;
        }

        /// <summary>Flares: each missile in the air at it is drawn off on a `FlareDecoy` roll.</summary>
        public void PopFlares(Unit u)
        {
            FlaresPopped++;
            foreach (var p in projectiles)
            {
                if (!p.alive || p.kind != 5 || p.target != u || Allied(p.team, u.team) || p.coverStopped) continue;
                if (CombatRoll() < TacticalRules.FlareDecoy) { p.coverStopped = true; MissilesDecoyed++; }
            }
        }

        /// <summary>Within reach of its side's finished Airfield, to take on missiles and flares.</summary>
        public bool NearAirfield(Unit u)
        {
            float r = TacticalRules.AirRearmReach;
            CellRange(u.pos, r + 6f, out int x0, out int x1, out int z0, out int z1);
            for (int z = z0; z <= z1; z++)
                for (int x = x0; x <= x1; x++)
                    for (int i = gridHead[z * GRID + x]; i >= 0; i = gridNext[i])
                    {
                        var o = i < units.Count ? units[i] : null;
                        if (o == null || o.dying || o.team != u.team || o.Type != UnitType.Airfield || !o.Complete) continue;
                        if ((o.pos - u.pos).magnitude <= r + o.def.radius) return true;
                    }
            return false;
        }

        /// <summary>An enemy plane within 25 m behind with this one in its nose's 0.5 rad, if any.</summary>
        public Unit ChaserBehind(Unit u)
        {
            CellRange(u.pos, 26f, out int x0, out int x1, out int z0, out int z1);
            for (int z = z0; z <= z1; z++)
                for (int x = x0; x <= x1; x++)
                    for (int i = gridHead[z * GRID + x]; i >= 0; i = gridNext[i])
                    {
                        var o = i < units.Count ? units[i] : null;
                        if (o == null || o.dying || !AtWar(u.team, o.team) || !o.def.fixedWing || !Sees(u.team, o)) continue;
                        Vector2 heading = new Vector2(Mathf.Sin(u.yaw), Mathf.Cos(u.yaw));
                        if (Vector2.Dot(heading, o.pos - u.pos) >= 0f) continue;
                        Vector2 to = u.pos - o.pos;
                        float d = to.magnitude;
                        if (d > 25f || d < 1e-3f) continue;
                        float off = Mathf.Abs(Mathf.DeltaAngle(o.yaw * Mathf.Rad2Deg, Mathf.Atan2(to.x, to.y) * Mathf.Rad2Deg));
                        if (off < 30f) return o;
                    }
            return null;
        }
    }
}
