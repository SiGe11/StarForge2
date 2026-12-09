// FXDirector.MG.cs -- the machine guns read as machine guns (2026-11-25, the user's "machine gun on tanks should be
// better visible (that they are using it), also the heavy machine gunner"): the tanks' roof guns, the Gunner's
// belt-fed gun, the Kestrel's and the Prospector's (every round GameWorld raises with ProjMG). Each round: a flash
// that changes shape round to round (a long tongue and two short side tongues), a glow, now and then a light (only
// into a free slot: five rounds a second must never put out a blast's light), a brass casing thrown out to the
// right, and a bright tracer with a glow round it (GameWorld.Tracer's `mg` look), starting at the roof gun's own
// muzzle where a tank has one (RoofGun). Where a round comes down in the ground, a spurt of that ground's dust
// (GameWorld.TracerStep raises an Impact with ProjMG; RosterImpact hands it here). Casings and dust are rationed
// per second of real time, so 8x and a dozen guns cost what one does. `LegacyMGLook` puts back the rifle's look.
using UnityEngine;
using StarForge.World;

namespace StarForge.View
{
    public sealed partial class FXDirector
    {
        /// <summary>The A/B: the old look (a rifle's flare and tracer, no casings, no dust spurts). Cleared on play stop.</summary>
        public static bool LegacyMGLook;

        const float MGCasingsPerSecond = 60f, MGDustPerSecond = 45f, MGLightEvery = 0.25f;
        float mgCasingBank = 15f, mgCasingAt, mgDustBank = 11f, mgDustAt, mgLightAt = -99f;
        /// <summary>Trials read these as differences.</summary>
        public int MGFlashes, MGCasings, MGDustKicks, MGLights, MGTracersDrawn;

        static readonly Color Brass = new Color(0.78f, 0.58f, 0.26f, 1f);

        /// <summary>A token bucket on real time (frame rate and game speed do not multiply what it lets through).</summary>
        static bool Take(ref float bank, ref float at, float perSecond)
        {
            float now = Time.unscaledTime;
            bank = Mathf.Min(perSecond * 0.25f, bank + perSecond * Mathf.Max(0f, now - at));
            at = now;
            if (bank < 1f) return false;
            bank -= 1f;
            return true;
        }

        bool FreeFlashSlot()
        {
            int n = FlashesNow;
            for (int i = 0; i < n; i++) if (!flashes[i].light.enabled) return true;
            return false;
        }

        static RoofGun RoofOf(Unit u)
        {
            if (u == null || u.view == null) return null;
            var g = u.view.Roof;
            return g != null && g.Alive ? g : null;
        }

        void MGFire(GameEvent e)
        {
            Vector3 fwd = e.dir.sqrMagnitude > 1e-4f ? e.dir.normalized : Vector3.forward;
            if (LegacyMGLook)
            {
                AddFlare(e.pos, fwd, 1.5f, 0.42f, new Color(4.5f, 3.3f, 1.6f), 0.05f);
                if (Random.value < 0.25f) Emit(smoke, e.pos + fwd * 0.3f + Vector3.up * 0.1f, fwd * 1.2f + Vector3.up * 0.5f, 0.5f, 0.6f, new Color(0.6f, 0.58f, 0.56f, 0.28f), Random.Range(0f, 360f));
                return;
            }
            Vector3 at = e.pos;
            var rg = RoofOf(e.unit);
            if (rg != null) { at = rg.Muzzle; fwd = rg.Forward; rg.Kick(); }
            bool vehicle = e.unit == null || e.unit.def.bodyRadius <= 0f;
            float k = vehicle ? 1.2f : 1f, f = Random.Range(0.7f, 1.3f);
            Vector3 side = Vector3.Cross(Vector3.up, fwd);
            side = side.sqrMagnitude > 1e-4f ? side.normalized : Vector3.right;
            // The tongue and two short side tongues, each round a little different: a flicker, not a dash.
            AddFlare(at, fwd, 2.2f * k * f, 0.8f * k, new Color(5f, 3.9f, 1.9f), 0.06f);
            float s = 0.75f * k * Random.Range(0.6f, 1.25f);
            AddFlare(at, (fwd * 0.45f + side).normalized, s, 0.3f * k, new Color(4.2f, 3f, 1.4f), 0.04f);
            AddFlare(at, (fwd * 0.45f - side).normalized, s, 0.3f * k, new Color(4.2f, 3f, 1.4f), 0.04f);
            Emit(glow, at + fwd * 0.25f, Vector3.zero, 1.6f * k, 0.07f, new Color(1f, 0.72f, 0.38f));
            MGFlashes++;
            float now = Time.unscaledTime;   // real time: at 8x a game-time clock would light every frame
            if (now - mgLightAt >= MGLightEvery && FreeFlashSlot())
            {
                mgLightAt = now;
                MGLights++;
                Flash(at + fwd * 0.4f, new Color(1f, 0.74f, 0.42f), 3f * k, 7f * k, 0.05f);
            }
            if (Random.value < 0.3f)
                Emit(smoke, at + fwd * 0.3f + Vector3.up * 0.1f, fwd * 1.2f + Vector3.up * 0.5f, 0.6f * k, 0.7f, new Color(0.62f, 0.6f, 0.57f, 0.3f), Random.Range(0f, 360f));
            // A spent case out of the right side, tumbling down.
            if (debris != null && Take(ref mgCasingBank, ref mgCasingAt, MGCasingsPerSecond))
            {
                MGCasings++;
                Vector3 port = at - fwd * (vehicle ? 0.75f : 0.4f) + side * 0.05f;
                debris.Emit(new ParticleSystem.EmitParams
                {
                    position = port, velocity = side * Random.Range(1.6f, 2.8f) + Vector3.up * Random.Range(1.4f, 2.4f) - fwd * 0.4f,
                    startSize = Random.Range(0.045f, 0.06f), startLifetime = Random.Range(0.8f, 1.1f),
                    startColor = Brass, rotation3D = Random.insideUnitSphere * 180f, applyShapeToPosition = false
                }, 1);
            }
        }

        /// <summary>A round's end in the ground: dust of that ground (or a ring on water); in anything else, as a rifle's.</summary>
        void MGImpact(GameEvent e)
        {
            var map = world.Map;
            var p2 = new Vector2(e.pos.x, e.pos.z);
            float ground = map.HeightAt(p2);
            if (LegacyMGLook || e.pos.y - ground > 0.45f)
            {
                if (e.scale >= 0.4f) ImpactSparks(e.pos, e.team, 0);
                return;
            }
            if (!Take(ref mgDustBank, ref mgDustAt, MGDustPerSecond)) return;
            MGDustKicks++;
            Vector3 at = new Vector3(e.pos.x, ground, e.pos.z);
            if (map.WaterDepth(p2) > 0.15f)
            {
                AddRipple(new Vector3(at.x, map.waterLevel + 0.03f, at.z), 1.3f, 0.9f, 0);
                Emit(droplets, new Vector3(at.x, map.waterLevel, at.z), Vector3.up * Random.Range(3f, 5f) + Random.insideUnitSphere * 0.5f,
                     Random.Range(0.1f, 0.16f), Random.Range(0.4f, 0.6f), new Color(0.86f, 0.94f, 1f, 0.75f));
                return;
            }
            var g = GroundAt(at);
            LayPock(at, g.clod);   // backlog 16: the round leaves its mark (off under LegacyFireDebris)
            float thick = Mathf.Clamp(g.dustAmount + 0.35f, 0.5f, 1.3f);
            Vector3 way = new Vector3(e.dir.x, 0f, e.dir.z);
            // A spurt thrown up (a little along the round's way) and a low puff that lingers.
            Emit(trail, at + Vector3.up * 0.15f, Vector3.up * Random.Range(2.6f, 3.8f) + way * 0.7f, Random.Range(0.45f, 0.65f), Random.Range(0.45f, 0.7f),
                 new Color(g.dust.r, g.dust.g, g.dust.b, 0.55f * thick), Random.Range(0f, 360f));
            Emit(trail, at + Vector3.up * 0.1f, way * 0.9f + Vector3.up * 0.35f, Random.Range(0.8f, 1.1f), Random.Range(0.7f, 1.0f),
                 new Color(g.dust.r, g.dust.g, g.dust.b, 0.32f * thick), Random.Range(0f, 360f));
            if (debris != null && Random.value < 0.5f * Mathf.Min(1f, g.clods + 0.2f))
            {
                var c = g.clod * Random.Range(0.8f, 1.15f);
                debris.Emit(new ParticleSystem.EmitParams
                {
                    position = at + Vector3.up * 0.1f, velocity = Random.insideUnitSphere * 1.5f + Vector3.up * Random.Range(2f, 3.5f),
                    startSize = Random.Range(0.04f, 0.08f), startLifetime = Random.Range(0.7f, 1.2f),
                    startColor = new Color(c.r, c.g, c.b, 1f), rotation3D = Random.insideUnitSphere * 180f, applyShapeToPosition = false
                }, 1);
            }
        }

        /// <summary>A machine gun's tracer (the projectile loop's hook): brighter, longer and haloed, and for a roof gun
        /// drawn from the model's muzzle, its line closing on the round's true end as it flies. False under the A/B.</summary>
        bool MGTracer(Projectile p, Vector3 dir, float len)
        {
            if (LegacyMGLook) return false;
            Vector3 head = p.pos, start = p.from;
            var rg = RoofOf(p.shooter);
            if (rg != null)
            {
                float whole = (p.aim - p.from).magnitude;
                Vector3 off = rg.Muzzle - p.from;
                if (whole > 0.5f && off.sqrMagnitude < 9f)
                {
                    float k = Mathf.Clamp01((p.aim - p.pos).magnitude / whole);
                    head += off * k;
                    start += off;
                    Vector3 d = p.aim - head;
                    if (d.sqrMagnitude > 1e-4f) dir = d.normalized;
                }
            }
            // Never back past its own muzzle.
            float streak = Mathf.Min(Mathf.Clamp(len * 2.2f, 2.2f, 6f), (head - start).magnitude + 0.2f);
            if (streak < 0.05f) return true;
            Color c = Wings.Pick(Wings.MGTracer, p.team, Wings.MGTracer[Wings.Red]);
            AddStreak(head, dir, streak, 0.2f, c, 1f);
            AddStreak(head, dir, streak * 1.25f, 0.62f, c * 0.2f, 1f);
            MGTracersDrawn++;
            return true;
        }
    }
}
