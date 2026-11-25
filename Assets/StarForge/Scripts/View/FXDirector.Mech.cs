// FXDirector.Mech.cs — what the Mechs and the Mech Bay look like in action.
//
//   guns       each weapon its own muzzle: the autocannon's flash and puff, the
//              rotary cannon's stream of tracers, the missile rack's smoke-wreathed
//              launches and the corkscrewing trails the missiles leave, the mortar's
//              heavy slam, the laser's white-hot lance, the railgun's ionised line
//              that hangs in the air, the flamer's rolling jet of burning gel
//   impacts    missiles and mortar bombs burst as explosions sized to them; the
//              railgun's slug throws up a spray of rock
//   the drop   a beacon lights at the spot, then the Mech comes in hot from orbit on
//              retro-rockets, a streak of fire above it, and lands in a burst of dust,
//              flattening the grass for fifty metres
//   walking    every footfall kicks up dust (or water), leaves a footprint and sends a
//              ripple through the grass; the camera feels the heavy ones
//   the rest   engine haze from the stacks, a grav skirt's downwash, the shield
//              flaring where it is hit, welding arcs while the bay repairs it, smoke and
//              then fire from a badly hurt one
//   the death  staged over seconds with MechWreck: the reactor breached, the hull dying on
//              its feet (arcs, venting gel, sparks, the core's glow swelling blue-white, a
//              cook-off at each lurch), then the core: the biggest blast of the match, a
//              column of fire into a spreading cap of smoke, a wall of dust, metal raining
//              down, and a wreck that burns for forty seconds with ammunition still going
using System.Collections.Generic;
using UnityEngine;
using StarForge.Game;
using StarForge.Sim;
using StarForge.World;

namespace StarForge.View
{
    public sealed partial class FXDirector
    {
        struct Beam { public Vector3 from, to; public float born, life, width; public Color core, halo; public bool trail; }
        readonly List<Beam> beams = new List<Beam>(64);
        /// <summary>For trials: beams being drawn now.</summary>
        public int BeamCount => beams.Count;
        /// <summary>For trials: particles alive now in the systems the guns draw on.</summary>
        public string GunParticles() => $"trail {trail.particleCount}, flames {flames.particleCount}, fire {fire.particleCount}, smoke {smoke.particleCount}, sparks {sparks.particleCount}";
        public int GunParticleCount => trail.particleCount + flames.particleCount + fire.particleCount + smoke.particleCount + sparks.particleCount;
        /// <summary>For trials: flame tongues and smoke puffs alive now.</summary>
        public int FlameCount => flames.particleCount;
        public int SmokeCount => smoke.particleCount;
        /// <summary>For trials: every system's particles alive now against its cap, and the flash slots lit.</summary>
        public string ParticleLoad()
        {
            int lit = 0;
            for (int i = 0; i < flashes.Length; i++) if (flashes[i].light.enabled) lit++;
            return $"fire {fire.particleCount}/1400, smoke {smoke.particleCount}/900, trail {trail.particleCount}/2000, flames {flames.particleCount}/1400, " +
                   $"sparks {sparks.particleCount}/1600, glow {glow.particleCount}/600, embers {embers.particleCount}/900, blast {(blast != null ? blast.particleCount : 0)}/400, " +
                   $"debris {(debris != null ? debris.particleCount : 0)}, flashes {lit}/{FlashesNow}, beams {beams.Count}";
        }
        static readonly string[] Stacks = { "StackR", "StackL" }, Jets = { "JetFR", "JetFL", "JetBR", "JetBL" };
        struct Beacon { public Vector3 at; public float born, until; public int team; }
        readonly List<Beacon> beacons = new List<Beacon>(2);
        readonly Dictionary<Projectile, Vector3> missileTrail = new Dictionary<Projectile, Vector3>();
        readonly List<Projectile> missileGone = new List<Projectile>();
        readonly Dictionary<int, float> shieldSeen = new Dictionary<int, float>();
        float mechPuffT, repairT;
        bool mechHooked;

        void HookMechs()
        {
            if (mechHooked) return;
            mechHooked = true;
            MechView.Footfall += OnFootfall;
        }

        void UnhookMechs()
        {
            if (!mechHooked) return;
            mechHooked = false;
            MechView.Footfall -= OnFootfall;
        }

        // ------------------------------------------------------------ spent cases
        ParticleSystem casings;
        bool casingsTried;

        /// <summary>Brass thrown out of a Mech's cannons: little lit tubes spun end over end,
        /// bouncing and rolling on the ground (particle world collision) until they shrink
        /// away. Made on first use from the debris material with a brass colour, so no new
        /// shader variant.</summary>
        ParticleSystem Casings()
        {
            if (casingsTried) return casings;
            casingsTried = true;
            if (debrisMaterial == null) return null;
            var go = new GameObject("Casings");
            go.transform.SetParent(transform, false);
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = ps.main;
            main.playOnAwake = false;
            main.loop = true;
            main.maxParticles = 400;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.startSpeed = 0f;
            main.startLifetime = 2.5f;
            main.startSize = 1f;
            main.startRotation3D = true;
            main.gravityModifier = 1.3f;
            var em = ps.emission;
            em.rateOverTime = 0f;
            var shape = ps.shape;
            shape.enabled = false;
            var rot = ps.rotationOverLifetime;
            rot.enabled = true;
            rot.separateAxes = true;
            rot.x = new ParticleSystem.MinMaxCurve(-22f, 22f);
            rot.y = new ParticleSystem.MinMaxCurve(-6f, 6f);
            rot.z = new ParticleSystem.MinMaxCurve(-22f, 22f);
            var sol = ps.sizeOverLifetime;
            sol.enabled = true;
            sol.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(new Keyframe(0f, 1f), new Keyframe(0.85f, 1f), new Keyframe(1f, 0f)));
            var col = ps.collision;
            col.enabled = true;
            col.type = ParticleSystemCollisionType.World;
            col.mode = ParticleSystemCollisionMode.Collision3D;
            col.quality = ParticleSystemCollisionQuality.Low;
            col.dampen = new ParticleSystem.MinMaxCurve(0.25f, 0.45f);
            col.bounce = new ParticleSystem.MinMaxCurve(0.3f, 0.5f);
            col.lifetimeLoss = 0f;
            col.radiusScale = 0.4f;
            col.enableDynamicColliders = false;

            var r = go.GetComponent<ParticleSystemRenderer>();
            r.renderMode = ParticleSystemRenderMode.Mesh;
            r.mesh = BuildCasingMesh();
            r.alignment = ParticleSystemRenderSpace.World;
            var brass = new Material(debrisMaterial) { name = "FX_Casing" };
            brass.SetColor("_BaseColor", new Color(0.95f, 0.72f, 0.34f));
            r.sharedMaterial = brass;
            r.enableGPUInstancing = true;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            r.receiveShadows = true;
            ps.Play();
            return casings = ps;
        }

        /// <summary>A case: an eight-sided tube a metre long along z and 0.36 across (the
        /// particle's size scales it), necked at the front.</summary>
        static Mesh BuildCasingMesh()
        {
            const int Sides = 8;
            var verts = new List<Vector3>();
            var tris = new List<int>();
            float[] zs = { -0.5f, 0.28f, 0.38f, 0.5f };
            float[] rs = { 0.18f, 0.18f, 0.12f, 0.12f };
            for (int ring = 0; ring < zs.Length; ring++)
                for (int s = 0; s < Sides; s++)
                {
                    float a = s * Mathf.PI * 2f / Sides;
                    verts.Add(new Vector3(Mathf.Cos(a) * rs[ring], Mathf.Sin(a) * rs[ring], zs[ring]));
                }
            for (int ring = 0; ring < zs.Length - 1; ring++)
                for (int s = 0; s < Sides; s++)
                {
                    int a = ring * Sides + s, b = ring * Sides + (s + 1) % Sides;
                    tris.AddRange(new[] { a, b, a + Sides, b, b + Sides, a + Sides });
                }
            int back = verts.Count; verts.Add(new Vector3(0f, 0f, -0.5f));
            int front = verts.Count; verts.Add(new Vector3(0f, 0f, 0.5f));
            int last = (zs.Length - 1) * Sides;
            for (int s = 0; s < Sides; s++)
            {
                tris.AddRange(new[] { back, (s + 1) % Sides, s });
                tris.AddRange(new[] { front, last + s, last + (s + 1) % Sides });
            }
            var mesh = new Mesh { name = "SF_Casing" };
            mesh.SetVertices(verts);
            mesh.SetTriangles(tris, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }

        /// <summary>One spent case out of the breech <paramref name="breech"/> metres behind the
        /// muzzle, to the gun's right and up, tumbling. Only near the camera: from further
        /// out a case is under a pixel.</summary>
        void EjectCase(Vector3 muzzle, Vector3 fwd, float breech, float size)
        {
            if (rig != null && rig.distance > 85f) return;
            var ps = Casings();
            if (ps == null) return;
            Vector3 right = Vector3.Cross(Vector3.up, fwd);
            right = right.sqrMagnitude < 1e-4f ? Vector3.right : right.normalized;
            ps.Emit(new ParticleSystem.EmitParams
            {
                position = muzzle - fwd * breech + Vector3.up * 0.15f,
                velocity = right * Random.Range(2.5f, 4.5f) + Vector3.up * Random.Range(1.5f, 3.2f) - fwd * Random.Range(0f, 1.2f),
                startSize = size * Random.Range(0.92f, 1.08f),
                startLifetime = Random.Range(2.2f, 3f),
                startColor = Color.Lerp(new Color(1f, 0.92f, 0.8f), new Color(0.8f, 0.7f, 0.6f), Random.value),
                rotation3D = new Vector3(Random.Range(0f, 360f), Random.Range(0f, 360f), Random.Range(0f, 360f)),
                applyShapeToPosition = false
            }, 1);
        }

        // ------------------------------------------------------------ guns
        /// <summary>A Mech's projectile gun fired (autocannon, missile rack, mortar).</summary>
        void MechFire(GameEvent e)
        {
            Vector3 fwd = e.dir.sqrMagnitude > 1e-4f ? e.dir.normalized : Vector3.forward;
            Vector3 flat = new Vector3(fwd.x, 0f, fwd.z);
            switch (e.projectileKind)
            {
                case 4:   // autocannon: a hard orange flash, a puff, a spent case
                    AddFlare(e.pos, fwd, 2.8f, 1.4f, new Color(3.8f, 2.2f, 0.8f), 0.07f);
                    AddFlare(e.pos, fwd, 1.2f, 0.9f, new Color(5f, 4.2f, 3f), 0.05f);
                    Emit(glow, e.pos, fwd, 2.4f, 0.08f, new Color(1f, 0.7f, 0.35f));
                    Emit(trail, e.pos + fwd * 0.4f, fwd * Random.Range(2f, 5f) + Vector3.up * 0.5f, Random.Range(0.9f, 1.4f), Random.Range(0.9f, 1.4f),
                         new Color(0.78f, 0.75f, 0.71f, 0.35f), Random.Range(0f, 360f));
                    for (int i = 0; i < 4; i++)
                        Emit(sparks, e.pos, fwd * Random.Range(10f, 18f) + Random.insideUnitSphere * 3f, 0.12f, Random.Range(0.1f, 0.2f), new Color(1f, 0.75f, 0.4f));
                    Flash(e.pos, new Color(1f, 0.65f, 0.3f), 5f, 10f, 0.1f);
                    PressureWave(e.pos, 0.18f, 14f, fwd, 0.7f);
                    EjectCase(e.pos, fwd, 1.6f, 0.28f);
                    break;
                case 5:   // missile: a burst of flame and smoke out of the rack
                    AddFlare(e.pos, Vector3.up, 2.2f, 1.2f, new Color(3.5f, 2.0f, 0.8f), 0.08f);
                    Emit(glow, e.pos + Vector3.up * 0.4f, Vector3.up * 2f, 2.2f, 0.12f, new Color(1f, 0.6f, 0.3f));
                    for (int i = 0; i < 3; i++)
                        Emit(trail, e.pos + Random.insideUnitSphere * 0.3f, Random.insideUnitSphere * 2.2f + Vector3.up * Random.Range(1f, 3f),
                             Random.Range(1.2f, 2.0f), Random.Range(1.6f, 2.6f), new Color(0.82f, 0.8f, 0.77f, 0.45f), Random.Range(0f, 360f));
                    break;
                case 6:   // mortar: a heavy slam, a ring of smoke round the mount, the ground shoved
                    MortarSlam(e.pos, fwd, 1f);
                    break;
            }
        }

        /// <summary>A mortar leaving its tube, the Mech's at 1 and the Thumper's the same a man's size.</summary>
        void MortarSlam(Vector3 at, Vector3 fwd, float k)
        {
            AddFlare(at, fwd, 4.2f * k, 2.8f * k, new Color(3.8f, 2.1f, 0.7f), 0.12f);
            AddFlare(at, fwd, 2.0f * k, 1.8f * k, new Color(5f, 4.3f, 3f), 0.08f);
            Emit(glow, at + fwd * k, fwd * 2f * k, 5.5f * k, 0.18f, new Color(1f, 0.6f, 0.28f));
            for (int i = 0; i < 8; i++)
                Emit(trail, at + fwd * Random.Range(0.3f, 1.5f) * k, (fwd * Random.Range(3f, 9f) + Random.insideUnitSphere * 1.5f) * k,
                     Random.Range(2.2f, 3.4f) * k, Random.Range(2.2f, 3.4f), new Color(0.8f, 0.77f, 0.73f, 0.55f), Random.Range(0f, 360f));
            for (int i = 0; i < 10; i++)
            {
                float a = i / 10f * Mathf.PI * 2f;
                var d = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
                Emit(trail, at - Vector3.up * 0.4f * k + d * 0.5f * k, d * Random.Range(2.5f, 4.5f) * k, Random.Range(1.4f, 2.2f) * k, Random.Range(1.2f, 1.8f),
                     new Color(0.8f, 0.77f, 0.73f, 0.35f), Random.Range(0f, 360f));
            }
            Flash(at, new Color(1f, 0.6f, 0.28f), 12f * k, 20f * k, 0.2f);
            PressureWave(at, 0.6f * k, 30f * k, Vector3.zero, 0f);
            ShakeFrom(at, 0.12f * k);
        }

        /// <summary>A hitscan shot from a Mech: the beam, tracer or jet from muzzle to mark.</summary>
        void MechBeam(GameEvent e)
        {
            Vector3 from = e.pos, to = e.end;
            Vector3 d = to - from;
            float len = d.magnitude;
            if (len < 0.1f) return;
            Vector3 dir = d / len;
            Color team = TeamColor(e.team);
            switch ((MechWeapon)e.projectileKind)
            {
                case MechWeapon.Gatling:
                    // One tracer in three shows; the muzzle flickers every round.
                    if (Random.value < 0.4f)
                        beams.Add(new Beam { from = from + dir * Random.Range(0f, 3f), to = Vector3.Lerp(from, to, Random.Range(0.55f, 1f)), born = Time.time, life = 0.05f, width = 0.10f,
                                             core = new Color(3.2f, 2.3f, 1.1f), halo = Color.clear });
                    AddFlare(from, dir, Random.Range(0.8f, 1.3f), 0.55f, new Color(4f, 2.8f, 1.2f), 0.035f);
                    if (Random.value < 0.25f) Emit(glow, from, dir, 1.3f, 0.05f, new Color(1f, 0.75f, 0.4f));
                    if (Random.value < 0.15f)
                        Emit(trail, from + dir * 0.3f, dir * 2f + Vector3.up * 0.6f, 0.6f, 0.8f, new Color(0.8f, 0.78f, 0.74f, 0.18f), Random.Range(0f, 360f));
                    if (Random.value < 0.5f) EjectCase(from, dir, 1.2f, 0.18f);
                    break;
                case MechWeapon.Laser:
                {
                    Color core = Color.Lerp(new Color(3.2f, 4.6f, 6f), team * 5f, 0.25f);
                    beams.Add(new Beam { from = from, to = to, born = Time.time, life = 0.22f, width = 0.34f, core = core, halo = team * 0.9f + new Color(0.2f, 0.3f, 0.5f) });
                    AddFlare(from, dir, 1.6f, 1.2f, core, 0.12f);
                    Emit(glow, from, Vector3.zero, 2.2f, 0.15f, Color.Lerp(new Color(0.7f, 0.85f, 1f), team, 0.3f));
                    Emit(glow, to, Vector3.zero, 3f, 0.2f, new Color(1f, 0.85f, 0.6f));
                    for (int i = 0; i < 10; i++)
                        Emit(sparks, to, Random.insideUnitSphere * 7f + Vector3.up * 3f - dir * 3f, 0.16f, Random.Range(0.2f, 0.45f), new Color(1f, 0.8f, 0.45f));
                    Emit(smoke, to + Vector3.up * 0.3f, Vector3.up * 1.2f, 1.2f, 1.2f, new Color(0.45f, 0.42f, 0.4f, 0.35f), Random.Range(0f, 360f));
                    Flash(to, new Color(0.7f, 0.85f, 1f), 8f, 12f, 0.18f);
                    GroundScar(to, 0.9f);
                    break;
                }
                case MechWeapon.Railgun:
                {
                    Color core = new Color(4.5f, 5.5f, 7f);
                    beams.Add(new Beam { from = from, to = to, born = Time.time, life = 0.35f, width = 0.5f, core = core, halo = new Color(0.4f, 0.6f, 1.2f) });
                    beams.Add(new Beam { from = from, to = to, born = Time.time, life = 1.6f, width = 0.18f, core = new Color(0.5f, 0.7f, 1.3f) * 0.8f, halo = Color.clear, trail = true });
                    AddFlare(from, dir, 5.5f, 2.8f, new Color(3.4f, 4.4f, 6f), 0.14f);
                    AddFlare(from, -dir, 2.4f, 1.6f, new Color(2f, 2.4f, 3f), 0.1f);
                    Emit(glow, from, dir * 3f, 6f, 0.2f, new Color(0.7f, 0.85f, 1f));
                    // Ionised air along the line, hanging and drifting.
                    int n = Mathf.Min(24, Mathf.RoundToInt(len / 2.2f));
                    for (int i = 0; i < n; i++)
                    {
                        Vector3 p = Vector3.Lerp(from, to, (i + Random.value) / n);
                        Emit(trail, p, Random.insideUnitSphere * 0.3f + Vector3.up * 0.15f, Random.Range(0.6f, 1.0f), Random.Range(1.2f, 2.2f),
                             new Color(0.86f, 0.88f, 0.92f, 0.28f), Random.Range(0f, 360f));
                    }
                    Flash(from, new Color(0.6f, 0.8f, 1f), 14f, 22f, 0.22f);
                    PressureWave(from, 0.5f, 24f, dir, 0.8f);
                    ShakeFrom(from, 0.14f);
                    break;
                }
                case MechWeapon.Flamer:
                case MechWeapon.FlameTower:
                {
                    // A rolling jet: tongues of flame thrown along the line, spreading and
                    // rising, with a glow at the nozzle and smoke off the far end.
                    Vector3 v = dir * Mathf.Clamp(len * 1.9f, 8f, 22f);
                    for (int i = 0; i < 3; i++)
                    {
                        float w = Random.Range(0.9f, 1.4f);
                        EmitFlame(flames, from + dir * Random.Range(0.2f, 1.2f) + Random.insideUnitSphere * 0.15f,
                                  v * Random.Range(0.8f, 1.05f) + Random.insideUnitSphere * 1.6f + Vector3.up * 0.8f, w, w * 1.3f, Random.Range(0.45f, 0.6f), Color.white);
                    }
                    Emit(fire, from + dir * Random.Range(1f, 3f), v * 0.7f + Random.insideUnitSphere, Random.Range(1.2f, 2f), Random.Range(0.4f, 0.55f),
                         new Color(1f, 0.8f, 0.6f), Random.Range(0f, 360f));
                    if (Random.value < 0.5f)
                        EmitFlame(flames, to + Random.insideUnitSphere * 1.2f + Vector3.up * 0.4f, Vector3.up * Random.Range(1f, 2f), 1.4f, 2.4f, Random.Range(0.5f, 0.8f), Color.white);
                    Emit(glow, from, dir * 2f, 2.2f, 0.1f, new Color(1f, 0.55f, 0.2f));
                    if (Random.value < 0.35f)
                        Emit(smoke, to + Vector3.up * 1.2f, Vector3.up * Random.Range(1.5f, 2.5f), Random.Range(1.6f, 2.4f), Random.Range(2f, 3f),
                             new Color(0.24f, 0.22f, 0.2f, 0.45f), Random.Range(0f, 360f));
                    if (Random.value < 0.3f) Flash(Vector3.Lerp(from, to, 0.5f), new Color(1f, 0.55f, 0.2f), 6f, 12f, 0.12f);
                    break;
                }
            }
        }

        void MechImpact(GameEvent e)
        {
            switch (e.projectileKind)
            {
                case 4:
                    ImpactSparks(e.pos, e.team, 1);
                    for (int i = 0; i < 3; i++)
                        Emit(trail, e.pos + Vector3.up * 0.3f, Random.insideUnitSphere * 1.2f + Vector3.up * 1.2f, Random.Range(0.8f, 1.3f), Random.Range(0.8f, 1.2f),
                             new Color(0.55f, 0.5f, 0.42f, 0.4f), Random.Range(0f, 360f));
                    Emit(glow, e.pos, Vector3.zero, 2.2f, 0.1f, new Color(1f, 0.7f, 0.35f));
                    break;
                case 5:
                    Explosion(e.pos, 0.85f, false, pressure: 0.55f);
                    break;
                case 6:
                    Explosion(e.pos, 2.2f, false, pressure: 1.3f);
                    ShakeFrom(e.pos, 0.2f);
                    break;
                case 7:
                    // The railgun's slug going into the ground: rock and dust flung up the line it came in on.
                    Explosion(e.pos, 0.7f, false, pressure: 0.6f);
                    for (int i = 0; i < 10; i++)
                        Emit(sparks, e.pos, (-e.dir + Random.insideUnitSphere * 0.7f + Vector3.up) * Random.Range(6f, 14f), 0.2f, Random.Range(0.3f, 0.6f), new Color(0.8f, 0.9f, 1f));
                    break;
            }
        }

        void GroundScar(Vector3 at, float size)
        {
            float gy = world.Map.HeightAt(new Vector2(at.x, at.z));
            if (at.y - gy > 0.8f) return;
            if (scorchList.Count >= 96) scorchList.RemoveAt(0);
            scorchList.Add(new Scorch { pos = new Vector3(at.x, gy, at.z), rot = Random.Range(0f, 6.283f), size = size, born = Time.time, frame = Random.Range(0, 4) });
        }

        void ShakeFrom(Vector3 at, float amount)
        {
            if (rig == null || rig.cam == null) return;
            rig.Shake(Mathf.Clamp01(1.2f - Vector3.Distance(rig.cam.transform.position, at) / 140f) * amount);
        }

        // ------------------------------------------------------------ the drop
        void MechInbound(GameEvent e)
        {
            beacons.Add(new Beacon { at = e.pos, born = Time.time, until = Time.time + GameWorld.MechInboundLead + 1.5f, team = e.team });
        }

        void MechLanded(GameEvent e)
        {
            Vector3 at = e.pos;
            // A ground burst without fire: the dust thrown out in a ring, clods, a flash
            // of the retro-rockets' last push, and the air rolling out over the field.
            Flash(at + Vector3.up * 3f, new Color(1f, 0.7f, 0.4f), 16f, 28f, 0.35f);
            Emit(glow, at + Vector3.up * 1.5f, Vector3.zero, 12f, 0.25f, new Color(1f, 0.7f, 0.4f));
            int ring = 30;
            for (int i = 0; i < ring; i++)
            {
                float a = (i + Random.value * 0.5f) / ring * Mathf.PI * 2f;
                var d = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
                Emit(trail, at + d * 2.5f + Vector3.up * 0.5f, d * Random.Range(9f, 16f) + Vector3.up * Random.Range(0.4f, 1.6f),
                     Random.Range(3.4f, 5f), Random.Range(2.2f, 3.4f), new Color(0.62f, 0.55f, 0.46f, 0.55f), Random.Range(0f, 360f));
            }
            for (int i = 0; i < 10; i++)
                Emit(trail, at + Random.insideUnitSphere * 2f + Vector3.up, Vector3.up * Random.Range(4f, 9f) + Random.insideUnitSphere * 2f,
                     Random.Range(3f, 4.5f), Random.Range(2.5f, 4f), new Color(0.58f, 0.52f, 0.44f, 0.5f), Random.Range(0f, 360f));
            if (debris != null)
                for (int i = 0; i < 40; i++)
                {
                    Vector3 v = Random.insideUnitSphere * 9f;
                    v.y = Random.Range(5f, 13f);
                    float g = Random.Range(0.55f, 0.9f);
                    debris.Emit(new ParticleSystem.EmitParams
                    {
                        position = at + Random.insideUnitSphere * 2f + Vector3.up * 0.3f, velocity = v,
                        startSize = Random.Range(0.08f, 0.22f), startLifetime = Random.Range(2f, 3.5f),
                        startColor = new Color(g * 1.1f, g * 0.95f, g * 0.75f),
                        rotation3D = Random.insideUnitSphere * 180f, applyShapeToPosition = false
                    }, 1);
                }
            for (int i = 0; i < 16; i++)
                Emit(sparks, at + Vector3.up, Random.insideUnitSphere * 10f + Vector3.up * 5f, 0.25f, Random.Range(0.3f, 0.7f), new Color(1f, 0.7f, 0.35f));
            GroundScar(at, 5.5f);
            PressureWave(at, 2.2f, 60f, Vector3.zero, 0f);
            ShakeFrom(at, 0.55f);
            if (world.Map.WaterDepth(new Vector2(at.x, at.z)) > 0.1f) WaterBurst(at, 2f);
            for (int i = beacons.Count - 1; i >= 0; i--) if (beacons[i].team == e.team) beacons.RemoveAt(i);
        }

        // ------------------------------------------------------------ the death
        // The killing blow breaches the reactor: a burst where the simulation's blast is, light
        // on the air. While the wreck dies on its feet (MechWreck) arcs crawl over the hull,
        // burning gel vents in jets, sparks fountain and the core's glow swells blue-white,
        // with a cook-off at each of its lurches; at CoreAt the core goes. The beats are the
        // wreck's (from the unit's id), so the lurches and the bursts land together.
        struct DyingMech { public int id; public float born, lightT, glowT; public Vector3 pos; public int cooks, afters; public bool core; }
        readonly List<DyingMech> dyingMechs = new List<DyingMech>(2);
        /// <summary>For trials: core blasts shown since the director woke (MechDeathLook).</summary>
        public static int CoreBlasts;
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetDeathCount() => CoreBlasts = 0;

        void MechDeath(GameEvent e)
        {
            if (!MechWreck.Staged(e.unit))
            {
                // No wreck stages it (it fell where the player did not see it): all of it at once.
                Explosion(e.pos, 3.0f, true, pressure: 1.6f);
                Flash(e.pos + Vector3.up * 3f, new Color(0.7f, 0.85f, 1f), 22f, 36f, 0.5f);
                Emit(glow, e.pos + Vector3.up * 3f, Vector3.zero, 18f, 0.3f, new Color(0.75f, 0.88f, 1f));
                for (int i = 0; i < 5; i++)
                {
                    Vector3 off = Random.insideUnitSphere * 3.5f;
                    off.y = Mathf.Abs(off.y) + 1f;
                    blasts.Add(new Blast { t = Time.time + Random.Range(0.3f, 2.6f), pos = e.pos + off, scale = Random.Range(0.8f, 1.5f) });
                }
                ShakeFrom(e.pos, 0.7f);
                return;
            }
            // The breach: the simulation's blast (what it did to those standing round it), with a
            // weak shove of air; the strong one is the core's.
            Explosion(e.pos, 2.0f, false, pressure: 0.6f);
            Flash(e.pos + Vector3.up * 3f, new Color(0.7f, 0.85f, 1f), 14f, 26f, 0.35f);
            Emit(glow, e.pos + Vector3.up * 3f, Vector3.zero, 12f, 0.2f, new Color(0.75f, 0.88f, 1f));
            for (int i = 0; i < 40; i++)
                Emit(sparks, e.pos + Vector3.up * 1.5f, (Random.onUnitSphere + Vector3.up * 0.8f) * Random.Range(6f, 16f), 0.24f, Random.Range(0.4f, 0.9f), new Color(1f, 0.75f, 0.4f));
            ShakeFrom(e.pos, 0.5f);
            dyingMechs.Add(new DyingMech { id = e.unit.id, born = Time.time, pos = e.pos });
            // The death's own ground only, for the death's own seconds: a lit disc round it reads as ground in
            // sight while the enemies on it stay hidden (a burn-time glare, 0.6 over 22 m to 36 s, was dropped:
            // it showed no more fire than the fog's memory did, 113 warm pixels against 104).
            float core = Time.time + MechWreck.CoreAt(e.unit.id);
            FogOfWarRenderer.Glare(e.pos, 22f, core + 5f, core + 8f);
        }

        void DyingMechs(float dt, Vector3 wind)
        {
            if (dyingMechs.Count == 0) return;
            float now = Time.time, step = Mathf.Min(dt, 0.1f);
            for (int i = dyingMechs.Count - 1; i >= 0; i--)
            {
                var d = dyingMechs[i];
                float t = now - d.born;
                // Time gone back (a new match in this scene) or long over.
                if (t < 0f || t > 20f) { dyingMechs.RemoveAt(i); continue; }
                MechWreck w = null;
                foreach (var a in MechWreck.Active) if (a != null && a.unitId == d.id) { w = a; break; }
                Vector3 r = w != null ? w.ReactorPos : d.pos;
                // Seen at its fall, it plays to the end (and FogOfWarRenderer.Glare keeps its ground in sight):
                // a Mech that dies alone takes its own sight with it, and judged by the fog each frame the throes
                // and the core went unseen.
                if (!d.core)
                {
                    float coreAt = MechWreck.CoreAt(d.id);
                    for (; d.cooks < MechWreck.CookOffs && t >= MechWreck.CookOffAt(d.id, d.cooks); d.cooks++)
                        CookOff(w, r, 1f);
                    // Paused, nothing moves (a glow a frame piled up at the reactor); far from the camera the throes
                    // are not drawn (the core is, as any blast).
                    if (step > 0f && (rig == null || new Vector2(r.x - rig.Focus.x, r.z - rig.Focus.y).sqrMagnitude < 170f * 170f))
                        Throes(w, r, Mathf.Clamp01(t / coreAt), step, now, ref d, wind);
                    if (t >= coreAt)
                    {
                        d.core = true;
                        CoreBlast(r);
                    }
                }
                else
                {
                    // Ammunition still going in the burning wreck.
                    for (; d.afters < MechWreck.Afters && t >= MechWreck.AfterAt(d.id, d.afters); d.afters++)
                    {
                        if (w == null || w.fires.Count == 0) continue;
                        var fp = w.fires[Random.Range(0, w.fires.Count)].t;
                        if (fp != null) CookOff(null, fp.position + Vector3.up * 0.5f, 0.75f);
                    }
                    if (d.afters >= MechWreck.Afters) { dyingMechs.RemoveAt(i); continue; }
                }
                dyingMechs[i] = d;
            }
        }

        /// <summary>One frame of a hull dying on its feet, x 0..1 through the throes.</summary>
        void Throes(MechWreck w, Vector3 r, float x, float step, float now, ref DyingMech d, Vector3 wind)
        {
            // The core's glow swelling, orange to blue-white, flickering; in its last fifth of a
            // second it draws in before it goes.
            float last = Mathf.Clamp01((x - 0.9f) / 0.1f);
            float flick = Random.Range(0.75f, 1.25f);
            Color c = Color.Lerp(new Color(1f, 0.55f, 0.2f), new Color(0.7f, 0.85f, 1f), x);
            if (now >= d.glowT)
            {
                d.glowT = now + 0.04f;
                Emit(glow, r, Vector3.zero, (2.5f + 8f * x * x) * flick * (1f - 0.45f * last), 0.06f, c * (0.7f + 0.6f * x));
            }
            if (now >= d.lightT)
            {
                d.lightT = now + 0.08f;
                Flash(r, c, (3f + 11f * x * x) * flick, 12f + 16f * x, 0.12f);
            }
            ShakeFrom(r, 0.06f + 0.16f * x * x);
            // Arcs crawling over the hull, from the core to a gun mount or between mounts.
            for (int n = Mathf.FloorToInt((6f + 30f * x) * step + Random.value); n > 0; n--)
            {
                Vector3 a = w != null && w.hullPoints.Count > 1 && Random.value < 0.4f ? w.hullPoints[Random.Range(0, w.hullPoints.Count)].position : r + Random.insideUnitSphere * 0.6f;
                Vector3 b = w != null && w.hullPoints.Count > 1 ? w.hullPoints[Random.Range(0, w.hullPoints.Count)].position + Random.insideUnitSphere * 0.8f
                                                                : r + Random.onUnitSphere * Random.Range(1.5f, 3.2f);
                Arc(a, b, now);
            }
            // Sparks fountaining out of the breach; at the very end the core pulls them in.
            for (int n = Mathf.FloorToInt((25f + 70f * x) * step + Random.value); n > 0; n--)
            {
                if (Random.value < last)
                {
                    Vector3 from = r + Random.onUnitSphere * Random.Range(3f, 5f);
                    Emit(sparks, from, (r - from) * Random.Range(4f, 6f), 0.18f, 0.2f, new Color(0.8f, 0.9f, 1f));
                }
                else Emit(sparks, r + Random.insideUnitSphere * 0.8f, (Random.onUnitSphere + Vector3.up) * Random.Range(4f, 11f), 0.2f, Random.Range(0.3f, 0.7f),
                          new Color(1f, Random.Range(0.6f, 0.85f), 0.35f));
            }
            // Burning gel venting from the seams in jets.
            for (int n = Mathf.FloorToInt((3f + 12f * x) * step + Random.value); n > 0; n--)
            {
                Vector3 dir = (Random.onUnitSphere + Vector3.up * 0.3f).normalized;
                Emit(fire, r + dir * 1.2f, dir * Random.Range(5f, 10f) + Vector3.up * 1.5f, Random.Range(1.0f, 1.8f), Random.Range(0.25f, 0.4f), new Color(1f, 0.8f, 0.6f), Random.Range(0f, 360f));
            }
            // Black smoke pouring off it.
            for (int n = Mathf.FloorToInt((4f + 8f * x) * step + Random.value); n > 0; n--)
            {
                float shade = Random.Range(0.2f, 0.28f);
                Emit(smoke, r + Vector3.up * 0.8f + Random.insideUnitSphere * 0.8f, Vector3.up * Random.Range(2.5f, 4f) + wind, Random.Range(2f, 3.2f), Random.Range(3f, 4.5f),
                     new Color(shade, shade * 0.97f, shade * 0.94f, 0.6f), Random.Range(0f, 360f));
            }
        }

        /// <summary>A jagged arc of three short beams, blue-white, with a spark of light where it lands.</summary>
        void Arc(Vector3 a, Vector3 b, float now)
        {
            Vector3 m1 = Vector3.Lerp(a, b, 0.33f) + Random.insideUnitSphere * 0.5f, m2 = Vector3.Lerp(a, b, 0.66f) + Random.insideUnitSphere * 0.5f;
            float life = Random.Range(0.05f, 0.09f), width = Random.Range(0.08f, 0.14f);
            Color core = new Color(2.4f, 3.6f, 5f), halo = new Color(0.2f, 0.35f, 0.8f);
            beams.Add(new Beam { from = a, to = m1, born = now, life = life, width = width, core = core, halo = halo });
            beams.Add(new Beam { from = m1, to = m2, born = now, life = life, width = width, core = core, halo = halo });
            beams.Add(new Beam { from = m2, to = b, born = now, life = life, width = width, core = core, halo = halo });
            Emit(glow, b, Vector3.zero, 1.2f, 0.06f, new Color(0.6f, 0.8f, 1f));
        }

        /// <summary>Ammunition cooking off on the hull (at a mount, when there is a wreck to find one on).</summary>
        void CookOff(MechWreck w, Vector3 r, float scale)
        {
            Vector3 at = (w != null && w.hullPoints.Count > 0 ? w.hullPoints[Random.Range(0, w.hullPoints.Count)].position : r) + Random.insideUnitSphere * 0.6f;
            Explosion(at, Random.Range(0.7f, 1.05f) * scale, false, secondary: true, pressure: 0.25f);
            for (int i = 0; i < 14; i++)
                Emit(sparks, at, (Random.onUnitSphere + Vector3.up * 0.6f) * Random.Range(6f, 14f), 0.2f, Random.Range(0.3f, 0.6f), new Color(1f, 0.72f, 0.35f));
        }

        /// <summary>The core goes: the brightest light and biggest blast of a match, the one strong shove of air
        /// of the death, a column of fire climbing into a cap of smoke, a wall of dust rolling out, metal raining.</summary>
        void CoreBlast(Vector3 r)
        {
            CoreBlasts++;
            float gy = world.Map.HeightAt(new Vector2(r.x, r.z));
            Vector3 g = new Vector3(r.x, gy, r.z), at = g + Vector3.up * 2.5f;
            Flash(at + Vector3.up * 3f, new Color(0.75f, 0.88f, 1f), 36f, 85f, 0.7f);
            Flash(at + Vector3.up * 2f, new Color(1f, 0.5f, 0.18f), 14f, 50f, 2.4f);
            Emit(glow, at + Vector3.up * 2f, Vector3.zero, 38f, 0.3f, new Color(0.8f, 0.9f, 1f));
            Emit(glow, at + Vector3.up * 3f, Vector3.zero, 26f, 0.7f, new Color(1f, 0.55f, 0.2f));
            // The fireball, with its shove of air (laid flat for about a hundred metres), its shake and its shove of the dead.
            Explosion(at, 4.4f, true, pressure: 1.45f);
            ShakeFrom(g, 1f);
            // A column of fire climbing out of it: fireballs stacked up the column, each a little later and higher.
            for (int i = 0; i < 3; i++)
                EmitLater(0.12f + i * 0.14f, 6, g + new Vector3(Random.Range(-1f, 1f), 7f + i * 5f, Random.Range(-1f, 1f)), Vector3.up * (4f - i),
                          Random.Range(11f, 14f) - i * 1.2f, Random.Range(1.6f, 2.1f), Color.white, Random.Range(-6f, 6f));
            // Its stem of smoke, and the cap spreading at its head.
            for (int i = 0; i < 8; i++)
            {
                float shade = Random.Range(0.26f, 0.34f);
                EmitLater(0.5f + i * 0.08f, 1, g + Random.insideUnitSphere * 1.2f + Vector3.up * (2f + i * 1.8f),
                          new Vector3(Random.Range(-0.4f, 0.4f), Random.Range(3f, 5f), Random.Range(-0.4f, 0.4f)), Random.Range(5f, 7f), Random.Range(6f, 8f),
                          new Color(shade, shade * 0.96f, shade * 0.92f, 0.8f), Random.Range(0f, 360f));
            }
            for (int i = 0; i < 12; i++)
            {
                float a = (i + Random.value * 0.6f) / 12f * Mathf.PI * 2f;
                var dir = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
                float shade = Random.Range(0.28f, 0.38f);
                EmitLater(0.9f + Random.Range(0f, 0.6f), 1, g + Vector3.up * Random.Range(18f, 22f) + dir * Random.Range(2.5f, 5f),
                          dir * Random.Range(1.6f, 3f) + Vector3.up * Random.Range(1.2f, 2f), Random.Range(8f, 11f), Random.Range(8f, 11f),
                          new Color(shade, shade * 0.96f, shade * 0.92f, 0.75f), Random.Range(0f, 360f));
            }
            // A wall of dust rolling out over dry ground (in water the explosion bursts the water itself, past 0.25 m).
            if (world.Map.WaterDepth(new Vector2(g.x, g.z)) <= 0.25f)
            {
                var gr = GroundAt(g);
                if (gr.dustAmount > 0.1f)
                    for (int i = 0; i < 28; i++)
                    {
                        float a = (i + Random.value * 0.5f) / 28f * Mathf.PI * 2f;
                        var dir = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
                        Emit(trail, g + dir * 3f + Vector3.up * 0.6f, dir * Random.Range(14f, 22f) + Vector3.up * Random.Range(0.5f, 1.5f),
                             Random.Range(3.5f, 5f), Random.Range(1.8f, 2.6f), new Color(gr.dust.r, gr.dust.g, gr.dust.b, 0.45f * Mathf.Clamp01(gr.dustAmount)), Random.Range(0f, 360f));
                    }
            }
            // Metal raining down, and hot fragments on long arcs.
            if (debris != null)
                for (int i = 0; i < 40; i++)
                {
                    Vector3 v = Random.insideUnitSphere * 16f;
                    v.y = Random.Range(9f, 22f);
                    float sh = Random.Range(0.18f, 0.4f);
                    debris.Emit(new ParticleSystem.EmitParams
                    {
                        position = at + Random.insideUnitSphere * 2f, velocity = v,
                        startSize = Random.Range(0.12f, 0.34f), startLifetime = Random.Range(3.5f, 5.5f),
                        startColor = new Color(sh, sh * 0.97f, sh * 0.95f),
                        rotation3D = Random.insideUnitSphere * 180f, applyShapeToPosition = false
                    }, 1);
                }
            for (int i = 0; i < 50; i++)
            {
                Vector3 v = Random.onUnitSphere * Random.Range(14f, 28f);
                v.y = Mathf.Abs(v.y) * 0.8f + 6f;
                Emit(sparks, at + Random.insideUnitSphere, v, Random.Range(0.3f, 0.45f), Random.Range(0.9f, 1.6f), new Color(1f, Random.Range(0.55f, 0.8f), 0.3f));
            }
        }

        // ------------------------------------------------------------ footfalls
        void OnFootfall(Unit u, Vector3 at, float weight)
        {
            if (u == null || !(u.visibleToPlayer || u.team == (player != null ? player.team : 0) || MatchSettings.spectate)) return;
            if (rig != null && new Vector2(at.x - rig.Focus.x, at.z - rig.Focus.y).sqrMagnitude > 130f * 130f) return;
            bool wet = world.Map.WaterDepth(new Vector2(at.x, at.z)) > 0.05f;
            if (wet)
            {
                AddRipple(new Vector3(at.x, world.Map.waterLevel + 0.03f, at.z), 4.5f * weight, 1.6f, 0);
                Splash(new Vector3(at.x, world.Map.waterLevel, at.z), 1.2f * weight, Vector3.zero);
            }
            else GroundStrike(at, weight, u.yaw * Mathf.Rad2Deg);
            PressureWave(at, 0.28f * weight, 12f, Vector3.zero, 0f);
            ShakeFrom(at, 0.05f * weight);
            // A foot coming down beside a body or a wreck kicks it, and knocks on the
            // chunks of a building still tumbling (presentation only, like a blast's shove).
            UnitWreck.Blast(at, 2.8f, 2.2f * weight);
            DebrisBurst.Blast(at, 2.8f, 2f * weight);
        }

        // ------------------------------------------------------------ every frame
        void MechEffects(float dt, Vector3 camFocus, Vector3 wind)
        {
            HookMechs();
            DyingMechs(dt, wind);
            float now = Time.time;
            mechPuffT -= dt;
            repairT -= dt;
            bool puff = mechPuffT <= 0f;
            if (puff) mechPuffT = 0.14f;
            bool weld = repairT <= 0f;
            if (weld) repairT = 0.07f;

            foreach (var v in MechView.Active)
            {
                if (v == null || v.Unit == null || v.Core == null || v.Core.design == null) continue;
                var u = v.Unit;
                if (u.dying) continue;
                bool seen = u.team == (player != null ? player.team : 0) || u.visibleToPlayer || MatchSettings.spectate;
                if (!seen) continue;
                Vector3 pos = v.transform.position;
                if (new Vector2(pos.x - camFocus.x, pos.z - camFocus.z).sqrMagnitude > 170f * 170f && v.DropHeight <= 0f) continue;
                var core = v.Core;

                // Coming down: retro-rockets under it, fire streaming off it, smoke behind.
                if (v.DropHeight > 0.5f && v.Torso != null)
                {
                    Vector3 body = v.Torso.position;
                    float h = v.DropHeight;
                    float burn = Mathf.Clamp01(1f - h / 170f) * 0.6f + 0.4f;
                    // Four retro-rockets firing straight down: a white-hot jet each (the
                    // flame sprites stand upward from where they are born, so a downward jet
                    // is a streak), fire boiling off its end, a glow at the nozzle.
                    float flick = 0.8f + 0.4f * Random.value;
                    for (int k = 0; k < 4; k++)
                    {
                        Vector3 nozzle = pos + Vector3.up * (h + 0.5f) + new Vector3((k & 1) == 0 ? 1.4f : -1.4f, 0f, (k & 2) == 0 ? 1.2f : -1.2f);
                        float jet = (3.5f + 3f * burn) * flick;
                        beams.Add(new Beam { from = nozzle, to = nozzle + Vector3.down * jet, born = now, life = 0.05f, width = 0.9f * burn,
                                             core = new Color(4.5f, 3.2f, 1.6f), halo = new Color(1.4f, 0.55f, 0.15f) });
                        if (Random.value < 0.6f)
                            Emit(fire, nozzle + Vector3.down * jet * Random.Range(0.6f, 1f), Vector3.down * Random.Range(6f, 12f) + Random.insideUnitSphere * 2f,
                                 Random.Range(1.2f, 2f) * burn, Random.Range(0.25f, 0.4f), new Color(1f, 0.8f, 0.6f), Random.Range(0f, 360f));
                        if (Random.value < 0.5f)
                            Emit(glow, nozzle, Vector3.down * 3f, 2.6f * burn, 0.07f, new Color(1f, 0.62f, 0.28f));
                    }
                    if (Random.value < dt * 30f)
                        Emit(trail, body + Random.insideUnitSphere * 1.5f, Vector3.up * Random.Range(4f, 12f) + Random.insideUnitSphere * 2f,
                             Random.Range(2.5f, 4f), Random.Range(2.5f, 4f), new Color(0.55f, 0.52f, 0.5f, 0.55f), Random.Range(0f, 360f));
                    if (Random.value < dt * 20f)
                        beams.Add(new Beam { from = body + Vector3.up * 3f, to = body + Vector3.up * Random.Range(18f, 40f), born = now, life = 0.1f, width = 2.2f,
                                             core = new Color(2.2f, 1.1f, 0.4f) * burn, halo = new Color(0.6f, 0.25f, 0.08f) });
                    // The downwash reaches the ground before it does.
                    if (h < 40f && Random.value < dt * 25f)
                    {
                        float a = Random.Range(0f, Mathf.PI * 2f);
                        var d = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
                        Vector3 g = world.Map.Ground(new Vector2(pos.x, pos.z));
                        Emit(trail, g + d * Random.Range(1f, 4f) + Vector3.up * 0.3f, d * Random.Range(5f, 12f) * (1f - h / 40f) + Vector3.up * 0.6f,
                             Random.Range(2.5f, 4f), Random.Range(1.5f, 2.5f), new Color(0.64f, 0.58f, 0.48f, 0.45f), Random.Range(0f, 360f));
                    }
                    continue;
                }

                // Engine haze from the stacks: a light shimmer, darker when it is hurt.
                float hp = u.hp / Mathf.Max(1f, u.MaxHp);
                if (puff && Random.value < 0.55f)
                {
                    float shade = Mathf.Lerp(0.42f, 0.2f, 1f - hp);
                    foreach (var stack in Stacks)
                    {
                        Vector3 s = v.FramePoint(stack, new Vector3(0.5f, 2.2f, -1.4f)) + Vector3.up * 0.5f;
                        Emit(trail, s + Random.insideUnitSphere * 0.1f, Vector3.up * Random.Range(2f, 3.2f) + wind * 0.7f - v.Velocity * 0.2f,
                             Random.Range(0.7f, 1.1f), Random.Range(1.6f, 2.4f), new Color(shade, shade * 0.97f, shade * 0.94f, 0.18f + 0.3f * (1f - hp)), Random.Range(0f, 360f));
                    }
                }
                // Hurt: a column of smoke from the reactor, fire at a quarter.
                if (hp < 0.5f && Random.value < dt * (4f + 10f * (0.5f - hp)))
                {
                    Vector3 r = v.FramePoint("Reactor", new Vector3(0f, 1.5f, -1.4f));
                    Emit(smoke, r + Random.insideUnitSphere * 0.3f, Vector3.up * Random.Range(2f, 3f) + wind, Random.Range(1.6f, 2.4f), Random.Range(3f, 4.5f),
                         new Color(0.24f, 0.23f, 0.22f, 0.5f), Random.Range(0f, 360f));
                    if (hp < 0.25f)
                        EmitFlame(flames, r + Vector3.up * 0.4f + Random.insideUnitSphere * 0.3f, Vector3.up * 1.2f + wind * 0.3f, 0.8f, 1.4f, Random.Range(0.35f, 0.55f), Color.white);
                }
                // A grav skirt's downwash and its jets.
                if (v.Locomotion == MechLocomotion.Hover)
                {
                    if (Random.value < dt * 10f)
                    {
                        Vector3 j = v.LocoPoint(Jets[Random.Range(0, 4)], new Vector3(1.7f, 0.5f, 1.5f));
                        Vector3 g = world.Map.Ground(new Vector2(j.x, j.z));
                        bool overWater = world.Map.WaterDepth(new Vector2(j.x, j.z)) > 0.05f;
                        Vector3 d = new Vector3(j.x - pos.x, 0f, j.z - pos.z).normalized;
                        Emit(trail, new Vector3(j.x, Mathf.Max(g.y, world.Map.waterLevel) + 0.2f, j.z), d * Random.Range(2f, 5f) + Vector3.up * 0.3f,
                             Random.Range(1.2f, 2f), Random.Range(0.9f, 1.5f), overWater ? new Color(0.86f, 0.92f, 0.94f, 0.3f) : new Color(0.66f, 0.6f, 0.5f, 0.28f), Random.Range(0f, 360f));
                        Emit(glow, j, Vector3.down * 2f, 1.4f, 0.1f, new Color(0.45f, 0.8f, 1f));
                    }
                }
                // Tracks: dust off the runs.
                if (v.Locomotion == MechLocomotion.Tracks && v.Velocity.sqrMagnitude > 1f && Random.value < dt * 14f && world.Map.WaterDepth(u.pos) < 0.1f)
                {
                    Vector3 fwd = v.transform.forward, right = v.transform.right;
                    float side = Random.value < 0.5f ? -1f : 1f;
                    Vector3 runEnd = pos + right * 1.55f * side - fwd * 2.1f;
                    var gr = GroundAt(runEnd);
                    if (Random.value < Mathf.Clamp01(gr.dustAmount))
                        Emit(trail, runEnd + Vector3.up * 0.2f, -fwd * Random.Range(0.5f, 1.8f) + Vector3.up * Random.Range(0.4f, 1.1f),
                             Random.Range(1.8f, 2.8f), Random.Range(1.8f, 2.8f), new Color(gr.dust.r, gr.dust.g, gr.dust.b, 0.3f), Random.Range(0f, 360f));
                }

                // The shield flares where it is hit.
                shieldSeen.TryGetValue(u.id, out float lastHit);
                if (core.lastShieldHit > lastHit + 0.01f)
                {
                    shieldSeen[u.id] = core.lastShieldHit;
                    if (core.HasShield && now - lastHit > 0.08f)
                    {
                        Vector3 c = pos + Vector3.up * (u.def.visualHeight * 0.55f);
                        float strength = core.ShieldMax > 0f ? core.shield / core.ShieldMax : 0f;
                        Emit(glow, c, Vector3.zero, 8.5f, 0.16f, new Color(0.3f, 0.65f, 1f) * (0.35f + 0.5f * strength));
                        Emit(glow, c + Random.onUnitSphere * 3.2f, Vector3.zero, 2.4f, 0.12f, new Color(0.55f, 0.85f, 1f));
                    }
                }

                // At the bay: welding arcs from the gantry's arms and sparks off the hull.
                if (core.repairing && weld)
                {
                    var bay = world.BayOf(u.team);
                    if (bay != null)
                    {
                        Vector3 target = pos + Vector3.up * Random.Range(2f, u.def.visualHeight * 0.8f) + Random.insideUnitSphere * 1.2f;
                        Vector3 arm = bay.transform.TransformPoint(MechKit.Point("MECH_BAY", Random.value < 0.5f ? "ArmR" : "ArmL", new Vector3(2f, 3.9f, 3f)));
                        Vector3 mid = Vector3.Lerp(arm, target, 0.5f) + Random.insideUnitSphere * 0.8f;
                        beams.Add(new Beam { from = arm, to = mid, born = now, life = 0.06f, width = 0.12f, core = new Color(2.4f, 3.6f, 5f), halo = Color.clear });
                        beams.Add(new Beam { from = mid, to = target, born = now, life = 0.06f, width = 0.12f, core = new Color(2.4f, 3.6f, 5f), halo = Color.clear });
                        for (int i = 0; i < 3; i++)
                            Emit(sparks, target, Random.insideUnitSphere * 4f + Vector3.up * 2f, 0.12f, Random.Range(0.2f, 0.5f), new Color(0.8f, 0.9f, 1f));
                        Emit(glow, target, Vector3.zero, 1.6f, 0.08f, new Color(0.6f, 0.8f, 1f));
                    }
                }
            }

            // Missiles in flight: a bright motor and a twisting trail of smoke.
            missileGone.Clear();
            foreach (var kv in missileTrail) if (!kv.Key.alive || (kv.Key.kind != 5 && kv.Key.kind != GameWorld.ProjRocket)) missileGone.Add(kv.Key);
            foreach (var p in missileGone) missileTrail.Remove(p);
            foreach (var p in world.projectiles)
            {
                bool rocket = p.kind == GameWorld.ProjRocket;
                if ((p.kind != 5 && !rocket) || !Seen(p.pos)) continue;
                if (!missileTrail.TryGetValue(p, out var last)) { missileTrail[p] = p.pos; continue; }
                // A bazooka's rocket is one round, in the air under half a second: thick and close-set.
                if (rocket)
                {
                    float run = (p.pos - last).magnitude;
                    if (run < 0.7f) continue;
                    int puffs = Mathf.Min(4, Mathf.FloorToInt(run / 0.7f));
                    for (int i = 1; i <= puffs; i++)
                    {
                        Vector3 q = Vector3.Lerp(last, p.pos, i / (float)puffs);
                        Emit(trail, q + Random.insideUnitSphere * 0.08f, Random.insideUnitSphere * 0.35f + Vector3.up * 0.3f + wind * 0.4f,
                             Random.Range(1.0f, 1.5f), Random.Range(0.9f, 1.4f), new Color(0.86f, 0.84f, 0.82f, 0.8f), Random.Range(0f, 360f));
                    }
                    Emit(glow, p.pos, Vector3.zero, 2.2f, 0.08f, new Color(1f, 0.6f, 0.25f));
                    missileTrail[p] = p.pos;
                    continue;
                }
                // A puff every 1.5 m, two a frame at most, gone in a second or so: a salvo is eight
                // missiles, and at a puff every 0.9 m lasting two seconds a Mech firing two racks
                // kept several hundred soft smoke puffs alive and cost the frame its refresh.
                float step = (p.pos - last).magnitude;
                if (step < 1.5f) continue;
                int n = Mathf.Min(2, Mathf.FloorToInt(step / 1.5f));
                for (int i = 1; i <= n; i++)
                {
                    Vector3 q = Vector3.Lerp(last, p.pos, i / (float)n);
                    Emit(trail, q + Random.insideUnitSphere * 0.1f, Random.insideUnitSphere * 0.3f + Vector3.up * 0.25f + wind * 0.4f,
                         Random.Range(0.55f, 0.85f), Random.Range(0.9f, 1.4f), new Color(0.84f, 0.82f, 0.8f, 0.46f), Random.Range(0f, 360f));
                }
                missileTrail[p] = p.pos;
            }

            // Wrecks burn for forty seconds: the main fire throws a tall column of smoke, a torn-off gun burns out sooner.
            float burnStep = Mathf.Min(dt, 0.1f);
            foreach (var w in MechWreck.Active)
            {
                if (w == null) continue;
                float heat = w.Heat;
                if (heat <= 0.02f) continue;
                foreach (var fp in w.fires)
                {
                    if (fp.t == null) continue;
                    float sz = fp.size, h = sz >= 0.5f ? heat : Mathf.Clamp01(heat * 2f - 1f);
                    if (h <= 0.02f) continue;
                    Vector3 at = fp.t.position;
                    // Every Mech wreck was seen to fall (MechView makes one only then): it burns on in the fog.
                    if (new Vector2(at.x - camFocus.x, at.z - camFocus.z).sqrMagnitude > 160f * 160f) continue;
                    for (int n = Mathf.FloorToInt(h * 14f * Mathf.Sqrt(sz) * burnStep + Random.value); n > 0; n--)
                    {
                        var off = Random.insideUnitCircle * 1.4f * Mathf.Sqrt(sz);
                        float fw = Random.Range(1.1f, 1.8f) * Mathf.Lerp(0.5f, 1f, h) * (0.5f + 0.5f * sz), fh = fw * Random.Range(1.5f, 2.2f);
                        EmitFlame(flames, at + new Vector3(off.x, fh * 0.3f, off.y), Vector3.up * Random.Range(0.8f, 1.6f) + wind * 0.3f, fw, fh, Random.Range(0.5f, 0.8f), Color.white);
                    }
                    if (Random.value < burnStep * (1.5f + h * 6f) * sz)
                    {
                        float shade = Random.Range(0.22f, 0.3f);
                        bool column = sz >= 1f;
                        Emit(smoke, at + Vector3.up * 1.4f, Vector3.up * (column ? Random.Range(3f, 4.5f) : Random.Range(2.2f, 3.4f)) + wind,
                             column ? Random.Range(3.5f, 5.5f) : Random.Range(2.4f, 3.6f), column ? Random.Range(5f, 8f) : Random.Range(3.5f, 5f),
                             new Color(shade, shade * 0.97f, shade * 0.93f, 0.5f + 0.3f * h), Random.Range(0f, 360f));
                    }
                    if (Random.value < burnStep * h * 4f * sz)
                        Emit(embers, at + Vector3.up, Random.insideUnitSphere + Vector3.up * Random.Range(2f, 4f) + wind, Random.Range(0.08f, 0.16f), Random.Range(1.2f, 2f), new Color(1f, 0.6f, 0.25f));
                }
            }
        }

        /// <summary>Beams, and the drop beacons, drawn with the streaks each frame.</summary>
        void DrawMechOverlays(float now)
        {
            for (int i = beams.Count - 1; i >= 0; i--)
            {
                var b = beams[i];
                float k = (now - b.born) / Mathf.Max(0.01f, b.life);
                if (k >= 1f) { beams.RemoveAt(i); continue; }
                Vector3 d = b.to - b.from;
                float len = d.magnitude;
                if (len < 0.05f || !Seen(b.to) && !Seen(b.from)) continue;
                Vector3 dir = d / len;
                float fade = b.trail ? (1f - k) * (1f - k) * 0.6f : 1f - k * k;
                float width = b.width * (b.trail ? 1f + k * 3f : 1f - 0.4f * k);
                AddStreak(b.to, dir, len, width, b.core * fade, 1f);
                if (b.halo.maxColorComponent > 0f) AddStreak(b.to, dir, len, width * 3.2f, b.halo * fade * 0.8f, 1f);
            }
            for (int i = beacons.Count - 1; i >= 0; i--)
            {
                var bc = beacons[i];
                if (now > bc.until) { beacons.RemoveAt(i); continue; }
                float pulse = 0.5f + 0.5f * Mathf.Sin((now - bc.born) * 9f);
                Color c = (bc.team == 0 ? PlayerColor : EnemyColor) * (1.2f + pulse * 1.5f);
                if (!Seen(bc.at) && bc.team != (player != null ? player.team : 0)) continue;
                rings.Add(Matrix4x4.TRS(bc.at, Quaternion.identity, new Vector3(9f, 4f, 9f)), c, new Vector4(4f, 0f, 0f, 0f));
                rings.Add(Matrix4x4.TRS(bc.at, Quaternion.identity, new Vector3(5f + pulse * 3f, 4f, 5f + pulse * 3f)), c * 0.7f, new Vector4(3f, pulse, 0f, 0f));
                AddStreak(bc.at + Vector3.up * 60f, Vector3.up, 60f, 0.45f + pulse * 0.3f, c * 0.8f, 1f);
            }
        }
    }
}
