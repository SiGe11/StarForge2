// FXDirector.cs — turns game events into effects, and draws the instanced
// overlays (selection rings, placement footprint, order markers, scorch marks,
// vehicle tracks, the glow under ore, health bars, projectile streaks). Nothing
// here changes the game.
//
// Effects are cut outside the player's vision: an explosion is live
// information, so fog of war has to hide it.
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using StarForge.Game;
using StarForge.Sim;
using StarForge.World;

namespace StarForge.View
{
    public sealed partial class FXDirector : MonoBehaviour
    {
        public GameWorld world;
        public PlayerController player;
        public RTSCamera rig;

        [Header("Particle materials")]
        public Material fireMaterial;
        [Tooltip("StarForge/Particle on the generated flame flipbook (Tools/make_flame_sheet.py).")]
        public Material flameMaterial;
        [Tooltip("StarForge/Smoke: smoke, dust and mist.")] public Material smokeMaterial;
        [Tooltip("StarForge/Smoke without billowing: water drops.")] public Material dropletMaterial;
        public Material glowMaterial;

        [Header("Instanced overlay materials")]
        public Material ringMaterial;
        public Material scorchMaterial;
        public Material barMaterial;
        public Material streakMaterial;

        [Header("Debris")]
        public Material debrisMaterial;
        [Tooltip("The soldiers' cape cloth (InfantryCape): a grey weave with an embroidered hem band, tinted by the cape's vertex colours.")]
        public Texture2D capeFabric;
        public Material trailMaterial;

        [Header("Water")]
        public Material rippleMaterial;

        // The wing each side wears this match (World/Wings; Blue against Red is the old pair exactly).
        public static Color PlayerColor => Wings.Pick(Wings.Fx, 0, Wings.Fx[Wings.Blue]);
        public static Color EnemyColor => Wings.Pick(Wings.Fx, 1, Wings.Fx[Wings.Red]);
        /// <summary>Deserters' health bars and their camp's ring: an old flag of truce.</summary>
        public static readonly Color DeserterColor = new Color(0.93f, 0.86f, 0.58f);

        sealed class Batch
        {
            public readonly Matrix4x4[] m = new Matrix4x4[1023];
            readonly Vector4[] color = new Vector4[1023], param = new Vector4[1023], uv = new Vector4[1023];
            // Created on first draw: a MaterialPropertyBlock may not be constructed
            // while the owning MonoBehaviour is being constructed.
            MaterialPropertyBlock mpb;
            public int n;

            public void Add(Matrix4x4 mat, Color c, Vector4 p, Vector4 rect = default)
            {
                if (n >= m.Length) return;
                m[n] = mat; color[n] = c; param[n] = p; uv[n] = rect;
                n++;
            }

            public void Draw(Mesh mesh, Material mat, uint layer = 1u)
            {
                if (n == 0 || mat == null || mesh == null) { n = 0; return; }
                mpb ??= new MaterialPropertyBlock();
                mpb.SetVectorArray("_Color", color);
                mpb.SetVectorArray("_Params", param);
                mpb.SetVectorArray("_UVRect", uv);
                var rp = new RenderParams(mat)
                {
                    matProps = mpb,
                    shadowCastingMode = ShadowCastingMode.Off,
                    receiveShadows = false,
                    renderingLayerMask = layer,
                    worldBounds = new Bounds(new Vector3(128f, 20f, 128f), new Vector3(2000f, 400f, 2000f))
                };
                Graphics.RenderMeshInstanced(rp, mesh, 0, m, n);
                n = 0;
            }
        }

        struct Scorch { public Vector3 pos; public float rot, size, born; public int frame; }
        struct TrackMark { public Vector3 pos; public float yaw, length, width, born, band, halfBand, pitch; public Color soil; }
        struct Marker { public Vector3 pos; public float born; public int kind; }
        struct FlashSlot { public Light light; public float t, life, intensity; }
        struct Blast { public Vector3 pos; public float t, scale; }

        /// <summary>A wall of air thrown out by a gun or a burst, expanding over the
        /// ground: the vegetation shaders read the live ones and bend away from them
        /// (Shaders/SF_Wind.hlsl). <c>cone</c> is how much it favours <c>dir</c>:
        /// 0 all round for a burst, near 1 out of a muzzle.</summary>
        struct Gust
        {
            public Vector2 pos, dir;
            public float born, life, speed, strength, cone, thickness;
            /// <summary>How far the front had travelled when the sweep last ran, so what
            /// it does to the water, the crowns and the loose ground happens as it
            /// arrives at each of them rather than all at once at the centre.</summary>
            public float swept;
        }

        /// <summary>What a Mauler's engine and gun are doing, between frames: last
        /// frame's speed (so a shove on the throttle can be told from cruising),
        /// when the stacks and the tracks are next due, and how long the barrel
        /// still smokes after a shot.</summary>
        struct Drive { public float speed, puff, dust, barrel; }

        ParticleSystem fire, flames, smoke, sparks, glow, embers, debris, trail, droplets;
        // Explosions' and heavy landings' chunks and clods (backlog 20): heavier pull, a dead bounce, spin that
        // stops when they stop. The ~20 other users of `debris` (ore glass, footfalls, MG clods) keep theirs.
        ParticleSystem heavyDebris;
        // Explosions: the simulated fireball-to-smoke flipbook played whole (fire plays
        // only its fireball stretch, for flamer puffs, jets and flare-ups).
        ParticleSystem blast;
        Mesh cube, quad;

        /// <summary>The one in the scene, for the physics that reports to it (ContactRelay).</summary>
        public static FXDirector Current { get; private set; }

        /// <summary>A/B for backlog 19/20/16 (2026-12-09): the old building fire, light debris and unmarked misses.
        /// `-sfoldfx` on the player; trials set and clear it.</summary>
        public static bool LegacyFireDebris = System.Array.IndexOf(System.Environment.GetCommandLineArgs(), "-sfoldfx") >= 0;

        // Missed rounds' marks in the ground (backlog 16): a ring of their own, never the shells' 96 scorches
        // (machine-gun fire would turn those over in seconds), rationed on real time and laid only near the focus.
        struct Pock { public Vector3 pos; public float rot, size, born, shade; public int frame; }
        const int MaxPocks = 192;
        const float PockLife = 20f, PocksPerSecond = 30f, PockReach = 90f;
        readonly Pock[] pocks = new Pock[MaxPocks];
        int pockHead, pockCount;
        float pockBank, pockAt;
        /// <summary>Marks laid since the play started (trials read it).</summary>
        public static int PocksLaid;

        // Where the ground is in a cell of fx_explosion.png (from the ground's pixel up,
        // as a share of the cell: Tools/blender/flipbooks/fx_explosion.json), and how much
        // of a cell a flame of fx_flame.png fills compared with the old sheet's tongue.
        const float BlastGround = 0.13f;
        static float flameW = 1f, flameH = 1f;
        static ParticleSystem upright;   // the fire system while it plays the explosion sheet
        bool flipbooks;
        readonly Batch rings = new Batch(), scorches = new Batch(), tracks = new Batch(), bars = new Batch(), streaks = new Batch(), ripples = new Batch();
        readonly List<Scorch> scorchList = new List<Scorch>();
        // Tracks are a ring buffer: the oldest mark gives way once the batch is full.
        const int MaxTracks = 1000;
        const float TrackLife = 60f;
        readonly TrackMark[] trackMarks = new TrackMark[MaxTracks];
        int trackHead, trackCount;
        readonly Dictionary<int, Vector3> lastTrack = new Dictionary<int, Vector3>();
        readonly List<int> trackGone = new List<int>();
        // TrackLaidAlready: the share of a mark's half-length that is not its faded end, and its
        // scratch lists. TrackDeep: how many marks may be drawn over one pixel (TrackMaterial).
        const float TrackSolid = 0.9f;
        const int TrackDeep = 3;
        readonly List<int> trackUnder = new List<int>();
        readonly List<TrackMark> trackAgain = new List<TrackMark>();
        Material trackMaterial;
        readonly List<Marker> markers = new List<Marker>();
        readonly List<Blast> blasts = new List<Blast>();

        // Pressure fronts. The shaders take the four strongest; the list holds a few
        // more so a volley does not lose the one that is about to matter most.
        const int MaxGusts = 4;
        readonly List<Gust> gusts = new List<Gust>(16);
        readonly Vector4[] gustUniforms = new Vector4[MaxGusts], gustShapes = new Vector4[MaxGusts];
        readonly int[] gustPicked = new int[MaxGusts];
        bool gustsUp;

        readonly List<int> blastPlants = new List<int>(64);
        readonly Dictionary<int, Drive> drives = new Dictionary<int, Drive>();
        readonly List<int> driveGone = new List<int>();

        // Muzzle blasts and other flashes too short and too directional for a
        // sprite: shaped quads along a direction, drawn with the streaks.
        struct Flare { public Vector3 pos, dir; public float born, life, length, width; public Color color; }
        readonly List<Flare> flares = new List<Flare>(128);

        // Emits held back a moment, so a fireball is not hidden behind the smoke
        // that should follow it.
        struct Delayed { public float at, size, life, rotation; public int system; public Vector3 pos, vel; public Color color; }
        readonly List<Delayed> delayed = new List<Delayed>(256);

        // Rings and foam on the water: wakes, splashes, shells landing in it.
        /// <summary>A ring or a patch of foam on the water. <c>color</c> is the tint and
        /// strength it is drawn with (alpha 0 means the default white of a wake).</summary>
        struct Ripple { public Vector3 pos; public float born, life, size, seed; public int kind; public Color color; }
        readonly List<Ripple> rippleList = new List<Ripple>(256);
        // Per unit: in the water last frame, and where it last dropped a wake ring.
        readonly Dictionary<int, (bool wet, Vector2 last)> waterState = new Dictionary<int, (bool, Vector2)>();
        readonly List<int> waterGone = new List<int>();

        // Firelight: a few flickering lights on the burning trees nearest the camera.
        readonly Light[] fireLights = new Light[8];
        // Burning buildings have two of their own: a wood on fire never takes them.
        readonly Light[] houseLights = new Light[4];
        readonly List<(Unit u, float heat)> houseFires = new List<(Unit, float)>(8);
        // When each building was last seen burning (world time), for the smoulder after.
        readonly Dictionary<int, float> houseBurnt = new Dictionary<int, float>();
        VegetationRenderer plantView;
        bool plantViewSought;

        // Where each shell in flight last dropped a puff of its smoke trail.
        readonly Dictionary<Projectile, (Vector3 last, float age)> trailState = new Dictionary<Projectile, (Vector3, float)>();
        readonly List<Projectile> trailGone = new List<Projectile>();
        const float TrailSpacing = 1.4f;
        readonly FlashSlot[] flashes = new FlashSlot[16];
        // By day the pools stand at their old sizes (the day's look and cost as before); by night they grow, the
        // field being dark enough for every blast, fire and wreck to show what it lights (the user's call, 2026-11-24).
        const int DayFlashes = 8, DayFireLights = 4, DayHouseLights = 2;
        int FlashesNow => nightK > 0.05f ? flashes.Length : DayFlashes;
        /// <summary>A light's gain by night: 1 by day, up to 1 + <paramref name="gain"/> at full night.</summary>
        float NightGain(float gain) => 1f + gain * nightK;
        readonly Light[] wreckLights = new Light[3];
        float nextFlash;

        static readonly int GustsId = Shader.PropertyToID("_SF_Gusts");
        static readonly int GustShapeId = Shader.PropertyToID("_SF_GustShape");
        static readonly int GustCountId = Shader.PropertyToID("_SF_GustCount");

        void Awake()
        {
            if (world == null) world = FindAnyObjectByType<GameWorld>();
            if (player == null) player = FindAnyObjectByType<PlayerController>();
            if (rig == null) rig = FindAnyObjectByType<RTSCamera>();
            cube = Resources.GetBuiltinResource<Mesh>("Cube.fbx");
            quad = Resources.GetBuiltinResource<Mesh>("Quad.fbx");

            fire = MakeSystem("Fire", fireMaterial, 1400, true, 0f, 0.65f, 1.3f, false, 0f);
            flames = MakeFlames();
            flipbooks = IsFlipbook(fireMaterial) && IsFlipbook(flameMaterial);
            flameW = flameH = 1f;   // statics outlive a play session (no domain reload)
            upright = null;
            if (flipbooks) MakeFlipbooks();
            smoke = MakeSystem("Smoke", smokeMaterial, 900, false, 0f, 0.45f, 1.6f, false, -0.02f);
            SmokeStreams(smoke);
            sparks = MakeSystem("Sparks", glowMaterial, 1600, false, 4f / 16f, 1f, 0.25f, true, 2.2f);
            // Sparks strike the ground and skip off it rather than falling through:
            // world collision at low quality (a voxel cache, cheap for a shower of them),
            // losing speed and life with each bounce.
            var sc = sparks.collision;
            sc.enabled = true;
            sc.type = ParticleSystemCollisionType.World;
            sc.mode = ParticleSystemCollisionMode.Collision3D;
            sc.quality = ParticleSystemCollisionQuality.Low;
            sc.bounce = new ParticleSystem.MinMaxCurve(0.25f, 0.55f);
            sc.dampen = new ParticleSystem.MinMaxCurve(0.25f, 0.5f);
            sc.lifetimeLoss = 0.3f;
            sc.radiusScale = 0.15f;
            sc.enableDynamicColliders = false;
            glow = MakeSystem("Glow", glowMaterial, 600, false, 4f / 16f, 1f, 0.4f, false, 0f);
            var lv = smoke.limitVelocityOverLifetime;
            lv.enabled = true;
            lv.drag = 0.9f;
            var fireCol = fire.colorOverLifetime;
            fireCol.color = new ParticleSystem.MinMaxGradient(Fade(0.02f, 0.6f));

            // Embers float up out of fireballs and wander on turbulence.
            embers = MakeSystem("Embers", glowMaterial, 900, false, 4f / 16f, 1f, 0.3f, false, -0.05f);
            var noise = embers.noise;
            noise.enabled = true;
            noise.strength = 1.2f;
            noise.frequency = 0.35f;
            noise.scrollSpeed = 0.4f;
            noise.quality = ParticleSystemNoiseQuality.Low;
            var elv = embers.limitVelocityOverLifetime;
            elv.enabled = true;
            elv.drag = 0.6f;
            if (debrisMaterial != null) { debris = MakeDebris(); heavyDebris = MakeDebris(true); }

            // Shell smoke trails, gun blast smoke and blast dust: puffs that start
            // large and swell less, with more drag, than the rising smoke above.
            trail = MakeSystem("Trail", smokeMaterial, 2000, false, 0f, 0.55f, 1.9f, false, -0.01f);
            SmokeStreams(trail);
            var tlv = trail.limitVelocityOverLifetime;
            tlv.enabled = true;
            tlv.drag = 1.2f;

            // Water thrown up by splashes: small bright drops, stretched along their
            // flight, falling back.
            droplets = MakeSystem("Droplets", dropletMaterial != null ? dropletMaterial : smokeMaterial, 900, false, 0f, 1f, 0.5f, true, 1.7f);
            SmokeStreams(droplets);
            var dr = droplets.GetComponent<ParticleSystemRenderer>();
            dr.velocityScale = 0.06f;
            dr.lengthScale = 1.1f;

            for (int i = 0; i < fireLights.Length; i++)
            {
                var go = new GameObject("FireLight" + i);
                go.transform.SetParent(transform, false);
                var l = go.AddComponent<Light>();
                l.type = LightType.Point;
                l.shadows = LightShadows.None;
                l.color = new Color(1f, 0.5f, 0.2f);
                l.range = 12f;
                l.enabled = false;
                fireLights[i] = l;
            }
            for (int i = 0; i < houseLights.Length; i++)
            {
                var go = new GameObject("HouseFireLight" + i);
                go.transform.SetParent(transform, false);
                var l = go.AddComponent<Light>();
                l.type = LightType.Point;
                l.shadows = LightShadows.None;
                l.color = new Color(1f, 0.5f, 0.2f);
                l.range = 16f;
                l.enabled = false;
                houseLights[i] = l;
            }

            for (int i = 0; i < wreckLights.Length; i++)
            {
                var go = new GameObject("WreckFireLight" + i);
                go.transform.SetParent(transform, false);
                var l = go.AddComponent<Light>();
                l.type = LightType.Point;
                l.shadows = LightShadows.None;
                l.color = new Color(1f, 0.48f, 0.18f);
                l.range = 10f;
                l.enabled = false;
                wreckLights[i] = l;
            }
            for (int i = 0; i < flashes.Length; i++)
            {
                var go = new GameObject("Flash" + i);
                go.transform.SetParent(transform, false);
                var l = go.AddComponent<Light>();
                l.type = LightType.Point;
                l.shadows = LightShadows.None;
                l.intensity = 0f;
                l.enabled = false;
                flashes[i].light = l;
            }
        }

        void OnEnable()
        {
            Current = this;
            if (world != null) world.Event += OnEvent;
            if (player != null) player.OrderMarker += OnMarker;
        }

        void OnDisable()
        {
            if (Current == this) Current = null;
            if (world != null) world.Event -= OnEvent;
            if (player != null) player.OrderMarker -= OnMarker;
            UnhookMechs();
            ClearWeather();
            ClearNight();
            EndTactical();
            DropMarkerMaterial();
            if (trackMaterial != null) { Destroy(trackMaterial); trackMaterial = null; }
        }

        static Gradient Fade(float fadeIn, float holdUntil)
        {
            var g = new Gradient();
            g.SetKeys(
                new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, fadeIn), new GradientAlphaKey(1f, holdUntil), new GradientAlphaKey(0f, 1f) });
            return g;
        }

        ParticleSystem MakeSystem(string name, Material mat, int max, bool animated, float frame,
                                  float sizeStart, float sizeEnd, bool stretch, float gravity)
        {
            var go = new GameObject(name);
            go.transform.SetParent(transform, false);
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = ps.main;
            main.playOnAwake = false;
            main.loop = true;
            main.maxParticles = max;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.startSpeed = 0f;
            main.startLifetime = 1f;
            main.startSize = 1f;
            main.gravityModifier = gravity;
            var em = ps.emission;
            em.rateOverTime = 0f;
            var shape = ps.shape;
            shape.enabled = false;
            var sol = ps.sizeOverLifetime;
            sol.enabled = true;
            sol.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.EaseInOut(0f, sizeStart, 1f, sizeEnd));
            var col = ps.colorOverLifetime;
            col.enabled = true;
            col.color = new ParticleSystem.MinMaxGradient(Fade(0.06f, 0.5f));
            var tsa = ps.textureSheetAnimation;
            tsa.enabled = true;
            tsa.mode = ParticleSystemAnimationMode.Grid;
            tsa.numTilesX = 4;
            tsa.numTilesY = 4;
            tsa.animation = ParticleSystemAnimationType.WholeSheet;
            tsa.frameOverTime = animated
                ? new ParticleSystem.MinMaxCurve(0.9999f, AnimationCurve.Linear(0f, 0f, 1f, 1f))
                : new ParticleSystem.MinMaxCurve(frame);
            var r = go.GetComponent<ParticleSystemRenderer>();
            r.sharedMaterial = mat;
            r.renderMode = stretch ? ParticleSystemRenderMode.Stretch : ParticleSystemRenderMode.Billboard;
            r.velocityScale = stretch ? 0.045f : 0f;
            r.lengthScale = stretch ? 1.2f : 2f;
            r.maxParticleSize = 4f;
            r.shadowCastingMode = ShadowCastingMode.Off;
            r.receiveShadows = false;
            ps.Play();
            return ps;
        }

        /// <summary>Burning plants: tongues of flame from the flipbook, upright (they
        /// stay vertical whatever the camera does) and taller than wide, playing the
        /// sheet once over a short life so each flickers on its own.</summary>
        ParticleSystem MakeFlames()
        {
            var ps = MakeSystem("Flames", flameMaterial != null ? flameMaterial : fireMaterial, 1400, true, 0f, 0.75f, 0.45f, false, -0.05f);
            var main = ps.main;
            main.startSize3D = true;
            var sol = ps.sizeOverLifetime;
            sol.separateAxes = false;
            // Flare up, then thin out and die as the tongue lifts off.
            sol.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(
                new Keyframe(0f, 0.55f), new Keyframe(0.25f, 1f), new Keyframe(1f, 0.35f)));
            var col = ps.colorOverLifetime;
            col.color = new ParticleSystem.MinMaxGradient(Fade(0.12f, 0.45f));
            var r = ps.GetComponent<ParticleSystemRenderer>();
            r.renderMode = ParticleSystemRenderMode.VerticalBillboard;
            r.maxParticleSize = 2f;
            return ps;
        }

        static bool IsFlipbook(Material m) => m != null && m.shader != null && m.shader.name == "StarForge/Flipbook";

        /// <summary>The simulated flipbooks (SF_Flipbook; Tools/blender/render_flipbooks.py):
        /// 8x8 cells crossfaded through the animation-blend stream. Explosions get a
        /// system of their own that plays the whole fireball-to-smoke sheet; fire plays
        /// only its fireball stretch, from the fireball at full size into the first smoke,
        /// for the flamer's puffs, the drop jets and a tree's flare-ups. A tongue of flame
        /// plays a quarter of the campfire from a random start, about at the fire's own
        /// pace; the sheet's flames fill their cell, where the old tongue filled half its
        /// quad, so EmitFlame draws them smaller, foot where it was.</summary>
        void MakeFlipbooks()
        {
            blast = MakeSystem("Blast", fireMaterial, 400, true, 0f, 1f, 1f, false, 0f);
            FlipbookStreams(blast);
            var bt = blast.textureSheetAnimation;
            bt.frameOverTime = new ParticleSystem.MinMaxCurve(63f / 64f, AnimationCurve.Linear(0f, 0f, 1f, 1f));
            blast.GetComponent<ParticleSystemRenderer>().sortMode = ParticleSystemSortMode.Distance;
            fire.GetComponent<ParticleSystemRenderer>().sortMode = ParticleSystemSortMode.Distance;
            upright = fire;
            var bc = blast.colorOverLifetime;
            bc.color = new ParticleSystem.MinMaxGradient(Fade(0.01f, 0.72f));
            // Premultiplied, so order matters (additive fire never cared): the fireball and
            // the flames draw over the smoke billows round them, not under.
            blast.GetComponent<ParticleSystemRenderer>().sortingFudge = -10f;
            fire.GetComponent<ParticleSystemRenderer>().sortingFudge = -5f;
            flames.GetComponent<ParticleSystemRenderer>().sortingFudge = -5f;

            FlipbookStreams(fire);
            var ft = fire.textureSheetAnimation;
            ft.frameOverTime = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 0.16f, 1f, 0.62f));
            // The sheet's fireball fills a third of its cell (the cell holds the whole smoke
            // column), where the photographed puffs filled most of theirs: drawn 2.4x.
            var fs = fire.sizeOverLifetime;
            fs.size = new ParticleSystem.MinMaxCurve(2.4f, AnimationCurve.EaseInOut(0f, 0.8f, 1f, 1.15f));
            var fc = fire.colorOverLifetime;
            fc.color = new ParticleSystem.MinMaxGradient(Fade(0.04f, 0.6f));

            FlipbookStreams(flames);
            var lt = flames.textureSheetAnimation;
            lt.frameOverTime = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 0f, 1f, 0.25f), AnimationCurve.Linear(0f, 0.72f, 1f, 0.97f));
            flameW = 0.6f;
            flameH = 0.8f;
        }

        static void FlipbookStreams(ParticleSystem ps)
        {
            var tsa = ps.textureSheetAnimation;
            tsa.numTilesX = 8;
            tsa.numTilesY = 8;
            // Mirrored half the time: one simulation, twice the shapes.
            var pr = ps.GetComponent<ParticleSystemRenderer>();
            pr.flip = new Vector3(0.5f, 0f, 0f);
            pr.SetActiveVertexStreams(new List<ParticleSystemVertexStream>
            {
                ParticleSystemVertexStream.Position, ParticleSystemVertexStream.Color,
                ParticleSystemVertexStream.UV, ParticleSystemVertexStream.UV2, ParticleSystemVertexStream.AnimBlend
            });
        }

        static void EmitFlame(ParticleSystem ps, Vector3 pos, Vector3 vel, float width, float height, float life, Color color)
        {
            // Callers size a tongue for the old sheet; keep its foot where they put it.
            pos.y -= 0.5f * height * (1f - flameH);
            width *= flameW;
            height *= flameH;
            var ep = new ParticleSystem.EmitParams
            {
                position = pos,
                velocity = vel,
                startSize3D = new Vector3(width, height, width),
                startLifetime = life,
                startColor = color,
                applyShapeToPosition = false
            };
            ps.Emit(ep, 1);
        }

        /// <summary>The per-particle data StarForge/Smoke picks, lights and erodes a puff
        /// with: a stable random seed and its age. Smoke has no animated sheet.</summary>
        static void SmokeStreams(ParticleSystem ps)
        {
            var tsa = ps.textureSheetAnimation;
            tsa.enabled = false;
            ps.GetComponent<ParticleSystemRenderer>().SetActiveVertexStreams(new List<ParticleSystemVertexStream>
            {
                ParticleSystemVertexStream.Position, ParticleSystemVertexStream.Color, ParticleSystemVertexStream.UV,
                ParticleSystemVertexStream.StableRandomX, ParticleSystemVertexStream.AgePercent
            });
        }

        /// <summary>Solid chunks thrown by explosions: lit mesh particles with 3D spin that
        /// bounce off the terrain collider and settle, the hottest trailing fire.</summary>
        ParticleSystem MakeDebris(bool heavy = false)
        {
            var go = new GameObject(heavy ? "HeavyDebris" : "Debris");
            go.transform.SetParent(transform, false);
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = ps.main;
            main.playOnAwake = false;
            main.loop = true;
            main.maxParticles = heavy ? 500 : 700;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.startSpeed = 0f;
            main.startLifetime = 3f;
            main.startSize = 1f;
            main.startRotation3D = true;
            main.gravityModifier = heavy ? 2.5f : 1.6f;
            var em = ps.emission;
            em.rateOverTime = 0f;
            var shape = ps.shape;
            shape.enabled = false;
            if (heavy)
            {
                // Tumbling with its speed, still once it lies (a constant spin kept them turning on the
                // ground: 58% of lying frames, the "confetti").
                var rbs = ps.rotationBySpeed;
                rbs.enabled = true;
                rbs.separateAxes = true;
                rbs.range = new Vector2(0f, 9f);
                var up = AnimationCurve.Linear(0f, 0f, 1f, 1f);
                var down = AnimationCurve.Linear(0f, 0f, 1f, -1f);
                rbs.x = new ParticleSystem.MinMaxCurve(8f, down, up);
                rbs.y = new ParticleSystem.MinMaxCurve(8f, down, up);
                rbs.z = new ParticleSystem.MinMaxCurve(8f, down, up);
            }
            else
            {
                var rot = ps.rotationOverLifetime;
                rot.enabled = true;
                rot.separateAxes = true;
                rot.x = new ParticleSystem.MinMaxCurve(-9f, 9f);
                rot.y = new ParticleSystem.MinMaxCurve(-9f, 9f);
                rot.z = new ParticleSystem.MinMaxCurve(-9f, 9f);
            }
            var sol = ps.sizeOverLifetime;
            sol.enabled = true;
            sol.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(new Keyframe(0f, 1f), new Keyframe(0.82f, 1f), new Keyframe(1f, 0f)));
            var col = ps.collision;
            col.enabled = true;
            col.type = ParticleSystemCollisionType.World;
            col.mode = ParticleSystemCollisionMode.Collision3D;
            col.quality = ParticleSystemCollisionQuality.Medium;
            col.dampen = heavy ? 0.7f : 0.45f;
            col.bounce = heavy ? 0.12f : 0.3f;
            col.lifetimeLoss = 0f;
            col.radiusScale = 0.6f;
            col.enableDynamicColliders = false;

            var r = go.GetComponent<ParticleSystemRenderer>();
            r.renderMode = ParticleSystemRenderMode.Mesh;
            r.mesh = BuildDebrisMesh();
            r.alignment = ParticleSystemRenderSpace.World;
            r.sharedMaterial = debrisMaterial;
            r.enableGPUInstancing = true;
            r.shadowCastingMode = ShadowCastingMode.Off;
            r.receiveShadows = true;

            if (trailMaterial != null)
            {
                var trails = ps.trails;
                trails.enabled = true;
                trails.ratio = 0.6f;
                trails.lifetime = new ParticleSystem.MinMaxCurve(0.28f);
                trails.minVertexDistance = 0.2f;
                trails.dieWithParticles = true;
                trails.sizeAffectsWidth = true;
                trails.inheritParticleColor = false;
                trails.widthOverTrail = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 0.9f, 1f, 0f));
                var hot = new Gradient();
                hot.SetKeys(
                    new[] { new GradientColorKey(new Color(1f, 0.6f, 0.25f), 0f), new GradientColorKey(new Color(1f, 0.35f, 0.1f), 0.35f) },
                    new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(0f, 0.35f) });
                trails.colorOverLifetime = new ParticleSystem.MinMaxGradient(hot);
                r.trailMaterial = trailMaterial;
            }
            ps.Play();
            return ps;
        }

        /// <summary>A unit cube with jittered corners: reads as a torn chunk of plating or rock.</summary>
        static Mesh BuildDebrisMesh()
        {
            var rnd = new System.Random(5);
            float J() => ((float)rnd.NextDouble() - 0.5f) * 0.35f;
            var c = new Vector3[8];
            for (int i = 0; i < 8; i++)
                c[i] = new Vector3((i & 1) == 0 ? -0.5f : 0.5f, (i & 2) == 0 ? -0.35f : 0.35f, (i & 4) == 0 ? -0.5f : 0.5f)
                       + new Vector3(J(), J(), J());
            int[][] faces = { new[] { 0, 1, 3, 2 }, new[] { 4, 5, 7, 6 }, new[] { 0, 1, 5, 4 }, new[] { 2, 3, 7, 6 }, new[] { 0, 2, 6, 4 }, new[] { 1, 3, 7, 5 } };
            var verts = new List<Vector3>();
            var tris = new List<int>();
            foreach (var f in faces)
            {
                Vector3 a = c[f[0]], b = c[f[1]], cc = c[f[2]], d = c[f[3]];
                if (Vector3.Dot(Vector3.Cross(b - a, cc - a), a + b + cc + d) < 0f) (b, d) = (d, b);
                int k = verts.Count;
                verts.Add(a); verts.Add(b); verts.Add(cc); verts.Add(d);
                tris.AddRange(new[] { k, k + 1, k + 2, k, k + 2, k + 3 });
            }
            var mesh = new Mesh { name = "SF_Debris" };
            mesh.SetVertices(verts);
            mesh.SetTriangles(tris, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }

        static void Emit(ParticleSystem ps, Vector3 pos, Vector3 vel, float size, float life, Color color, float rotation = 0f)
        {
            if (ps == upright)
            {
                // Callers spin a fire puff anywhere (the photographed puffs were round); the
                // sheet's column must stand up, and its fireball sits ~0.19 of the drawn
                // size (2.4x) below the cell's middle.
                rotation = Mathf.Repeat(rotation, 12f) - 6f;
                pos.y += 0.45f * size;
            }
            var ep = new ParticleSystem.EmitParams
            {
                position = pos,
                velocity = vel,
                startSize = size,
                startLifetime = life,
                startColor = color,
                rotation = rotation,
                applyShapeToPosition = false
            };
            ps.Emit(ep, 1);
        }

        /// <summary>The ore's glow colour and its violet rim (SFMaterialLibrary's crystal).</summary>
        static readonly Color OreLight = new Color(0.08f, 0.95f, 0.78f), OreRim = new Color(0.55f, 0.35f, 1f);

        /// <summary>A seam's slow breath, 0..1: the same phase and period as the
        /// crystal glow in SF_Unit, so the light on the ground swells with it.</summary>
        static float OreBreath(Vector2 p, float t) =>
            0.5f + 0.5f * Mathf.Sin(t * 1.25f + (p.x * 0.37f + p.y * 0.23f) * 3f);

        bool Seen(Vector3 p) => MatchSettings.spectate || world.Visible(player != null ? player.team : 0, new Vector2(p.x, p.z));

        static Color TeamColor(int team) => team == 0 ? PlayerColor : team == 1 ? EnemyColor : new Color(0.55f, 0.95f, 1f);

        /// <summary>A camera-facing quad along <paramref name="dir"/> ending at <paramref name="head"/>.</summary>
        void AddStreak(Vector3 head, Vector3 dir, float length, float width, Color color, float kind)
        {
            Vector3 center = head - dir * length * 0.5f;
            var mat = new Matrix4x4(
                new Vector4(dir.x * length, dir.y * length, dir.z * length, 0f),
                new Vector4(0f, width, 0f, 0f),
                new Vector4(0f, 0f, 1f, 0f),
                new Vector4(center.x, center.y, center.z, 1f));
            streaks.Add(mat, color, new Vector4(kind, 0f, 0f, 0f));
        }

        // ------------------------------------------------------------ events
        void OnEvent(GameEvent e)
        {
            switch (e.kind)
            {
                case GameEventKind.Fire:
                    if (!Seen(e.pos)) return;
                    if (e.type == UnitType.Mech) MechFire(e);
                    // The wider roster: flak and the interceptor's gun are the Mech's autocannon,
                    // the gunship's rockets its missiles; the rest have their own (FXDirector.Roster).
                    else if (e.projectileKind == 4 || e.projectileKind == 5) MechFire(e);
                    else if (e.projectileKind >= GameWorld.ProjSniper) RosterFire(e);
                    else MuzzleFlash(e);
                    break;
                case GameEventKind.Beam:
                    if (!Seen(e.pos) && !Seen(e.end)) return;
                    // The Scorcher's jet is a flame; the Mech's guns and the Mech-Hunter's lance (the railgun's
                    // beam) are drawn as the Mech's.
                    if (e.type != UnitType.Mech && e.type != UnitType.MechHunter) RosterFlame(e);
                    else MechBeam(e);
                    break;
                case GameEventKind.AnimalBite:
                    if (Seen(e.pos)) AnimalBite(e);
                    break;
                case GameEventKind.MechInbound:
                    if (e.team == (player != null ? player.team : 0) || Seen(e.pos) || MatchSettings.spectate) MechInbound(e);
                    break;
                case GameEventKind.MechLanded:
                    if (Seen(e.pos)) MechLanded(e);
                    break;
                case GameEventKind.Impact when e.projectileKind >= GameWorld.ProjSniper:
                    if (Seen(e.pos)) RosterImpact(e);
                    break;
                case GameEventKind.Impact when e.projectileKind >= 4:
                    if (Seen(e.pos)) MechImpact(e);
                    break;
                case GameEventKind.Impact:
                    if (!Seen(e.pos)) return;
                    // A Mauler's shell lands a size up from its splash scale: it is the
                    // heaviest thing in the game that does not destroy a building, and
                    // it should look it.
                    if (e.scale > 1f) Explosion(e.pos, e.projectileKind == 1 ? e.scale * 1.2f : e.scale, false);
                    else ImpactSparks(e.pos, e.team, e.projectileKind, e.dir);
                    break;
                case GameEventKind.Death:
                    if (!Seen(e.pos) && !(e.unit != null && e.unit.everSeenByPlayer && e.unit.def.building)
                        && !(e.type == UnitType.Mech && MechWreck.Staged(e.unit))) return;
                    if (e.type == UnitType.Boulder) RockSmash(e.pos, e.scale, e.dir);
                    else if (e.type == UnitType.Ore) CrystalShatter(e.pos);
                    // A man struck down earlier dies where he lies: no burst of his own (the round's or shell's shows).
                    else if (e.type == UnitType.Trooper || IsInfantry(e.type)) { if (e.unit == null || !e.unit.wounded) TrooperDown(e); }
                    else if (IsCreature(e.type)) CreatureDown(e);
                    else if (e.type == UnitType.Mech) MechDeath(e);
                    else
                    {
                        bool building = e.unit != null && e.unit.def.building;
                        Explosion(e.pos, e.scale, building, pressure: building ? 1f : PressureOf(e.type));
                    }
                    break;
                case GameEventKind.OreStruck:
                    if (Seen(e.pos)) OreSpark(e.pos, e.dir, e.scale);
                    break;
                case GameEventKind.OreBurst:
                    if (Seen(e.pos)) OreBurst(e.pos);
                    break;
                case GameEventKind.Promoted:
                    if (!Seen(e.pos) || (e.unit != null && !e.unit.visibleToPlayer && !MatchSettings.spectate)) return;
                    for (int i = 0; i < 18; i++)
                        Emit(sparks, e.pos + Vector3.up * 0.5f, new Vector3(Random.Range(-2f, 2f), Random.Range(4f, 9f), Random.Range(-2f, 2f)),
                             0.35f, Random.Range(0.5f, 0.9f), new Color(1f, 0.85f, 0.35f));
                    Emit(glow, e.pos + Vector3.up * 1.2f, Vector3.up, 4f, 0.6f, new Color(1f, 0.8f, 0.3f));
                    markers.Add(new Marker { pos = e.pos, born = Time.time, kind = 5 });
                    break;
                case GameEventKind.StructureComplete:
                    if (!Seen(e.pos)) return;
                    markers.Add(new Marker { pos = e.pos, born = Time.time, kind = e.team == 0 ? 6 : 7 });
                    break;
                case GameEventKind.PlantFelled:
                    if (Seen(e.pos)) PlantFelled(e);
                    break;
                case GameEventKind.PlantLanded:
                    if (Seen(e.pos)) PlantLanded(e);
                    break;
                case GameEventKind.PlantCrushed:
                    if (Seen(e.pos)) PlantCrushed(e);
                    break;
                case GameEventKind.PlantIgnited:
                    if (Seen(e.pos)) PlantIgnited(e);
                    break;
                case GameEventKind.StructureIgnited:
                    if (e.unit == null || !(Seen(e.pos) || e.unit.everSeenByPlayer)) return;
                    // It catches with a flare up the wall on the side the fire takes hold
                    // (BuildingFire spreads round from the same bearing).
                    {
                        var hu = e.unit;
                        var roof = RoofOf(hu.Type);
                        float from = HouseFireBearing(hu);
                        Vector3 toCam = rig != null && rig.cam != null ? (rig.cam.transform.position - hu.Ground).normalized : Vector3.up;
                        for (int i = 0; i < 9; i++)
                        {
                            float w = Random.Range(1.3f, 2.1f), h = w * Random.Range(1.6f, 2.1f);
                            var foot = HouseFlameFoot(hu, roof, from + Random.Range(-0.5f, 0.5f), i >= 6, toCam);
                            EmitFlame(flames, foot + Vector3.up * (h * 0.36f), Vector3.up * Random.Range(1.2f, 2.2f), w, h, Random.Range(0.5f, 0.8f), Color.white);
                        }
                        var side = hu.Ground + new Vector3(Mathf.Cos(from), 0f, Mathf.Sin(from)) * (hu.def.radius * 0.8f);
                        for (int i = 0; i < 10; i++)
                            Emit(sparks, side + Vector3.up * Random.Range(0.5f, hu.def.visualHeight * 0.6f),
                                 new Vector3(Random.Range(-2f, 2f), Random.Range(3f, 7f), Random.Range(-2f, 2f)), 0.2f, Random.Range(0.4f, 0.8f),
                                 new Color(1f, 0.7f, 0.3f));
                        Emit(glow, side + Vector3.up * (hu.def.visualHeight * 0.5f + 0.6f), Vector3.up * 0.5f, 5f + hu.def.radius, 0.6f, new Color(0.95f, 0.45f, 0.14f));
                    }
                    break;
            }
        }

        // ------------------------------------------------------------ vegetation
        Vegetation Plants => world != null ? world.Plants : null;

        /// <summary>A point in a plant's crown (or along its trunk, once the crown has
        /// burned away), where it stands, falls or lies now.</summary>
        Vector3 CrownPoint(Vegetation veg, int i)
        {
            var k = veg.KindOf(i);
            var pose = veg.Pose(i);
            float lost = veg.live[i].foliageLost;
            if (!plantViewSought) { plantView = FindAnyObjectByType<VegetationRenderer>(); plantViewSought = true; }
            // A slender tree whose leaves have gone is a bare stem (VegetationRenderer draws
            // it burnt down, too): its fire is on the stem that is left. With a fifth of the
            // flames still at the crown's place it wore a ball of fire on a pole.
            bool stem = plantView != null && plantView.Slender(i);
            float cut = plantView != null ? plantView.CutOf(i) : 1f;
            Vector3 local;
            if (k.HasCrown && Random.value > lost * (stem ? 1f : 0.8f))
            {
                Vector3 r = Random.insideUnitSphere;
                float shrink = 1f - lost * 0.6f;
                local = k.crownCenter + Vector3.Scale(r, k.crownRadii) * shrink * 0.85f;
            }
            else local = new Vector3(Random.Range(-0.2f, 0.2f), Random.Range(stem ? 0.12f : 0.3f, 0.85f) * k.height * cut, Random.Range(-0.2f, 0.2f));
            return pose.MultiplyPoint3x4(local);
        }

        void PlantFelled(GameEvent e)
        {
            var veg = Plants;
            if (veg == null) return;
            var k = veg.KindOf(e.index);
            float size = e.scale;
            bool leafy = k.HasCrown && veg.live[e.index].foliageLost < 0.7f;
            Color leaf = Color.Lerp(k.leaf, k.leaf2, Random.value) * 2.4f;
            leaf.a = 1f;
            if (debris != null)
            {
                // Leaves and twigs shaken out of the crown, splinters from the trunk.
                int nLeaves = leafy ? Mathf.RoundToInt((k.bush ? 10 : 18) * size) : 0;
                for (int i = 0; i < nLeaves; i++)
                {
                    Vector3 at = CrownPoint(veg, e.index);
                    debris.Emit(new ParticleSystem.EmitParams
                    {
                        position = at,
                        velocity = Random.insideUnitSphere * 3f + e.dir * 2f + Vector3.up * Random.Range(0.5f, 2.5f),
                        startSize = Random.Range(0.06f, 0.14f),
                        startLifetime = Random.Range(1.6f, 2.8f),
                        startColor = leaf * Random.Range(0.7f, 1.1f),
                        rotation3D = new Vector3(Random.Range(0f, 360f), Random.Range(0f, 360f), Random.Range(0f, 360f)),
                        applyShapeToPosition = false
                    }, 1);
                }
                if (!k.bush)
                    for (int i = 0; i < 7; i++)
                    {
                        Vector3 v = Random.insideUnitSphere * 3.5f - e.dir * 1.5f;
                        v.y = Mathf.Abs(v.y) + Random.Range(2f, 4.5f);
                        float g = Random.Range(0.9f, 1.3f);
                        debris.Emit(new ParticleSystem.EmitParams
                        {
                            position = e.pos + Vector3.up * Random.Range(0.3f, 1.2f),
                            velocity = v,
                            startSize = Random.Range(0.06f, 0.16f),
                            startLifetime = Random.Range(2f, 3f),
                            startColor = new Color(g * 0.62f, g * 0.48f, g * 0.34f),
                            rotation3D = new Vector3(Random.Range(0f, 360f), Random.Range(0f, 360f), Random.Range(0f, 360f)),
                            applyShapeToPosition = false
                        }, 1);
                    }
            }
            // A puff of leaf litter and dust at the foot.
            for (int i = 0; i < (k.bush ? 4 : 6); i++)
                Emit(trail, e.pos + Random.insideUnitSphere * 0.8f + Vector3.up * 0.4f,
                     Random.insideUnitSphere * 1.6f + Vector3.up * 0.5f + e.dir * 0.8f, Random.Range(1.4f, 2.2f) * Mathf.Sqrt(size),
                     Random.Range(1.0f, 1.6f), new Color(0.48f, 0.42f, 0.33f, 0.45f), Random.Range(0f, 360f));
        }

        void PlantLanded(GameEvent e)
        {
            var veg = Plants;
            if (veg == null) return;
            var k = veg.KindOf(e.index);
            float length = k.height * e.scale;
            bool leafy = k.HasCrown && veg.live[e.index].foliageLost < 0.7f;
            // How hard it came down (the crown's speed): a tree that topples from a
            // blast hits far harder than one that settles off a neighbour's boughs,
            // and everything here follows from it.
            float force = Mathf.Clamp(e.speed / 14f, 0.25f, 1.6f);
            // Dust thrown up all along the trunk where it hits, thickest at the crown.
            int n = Mathf.RoundToInt(length * 1.2f * force);
            for (int i = 0; i < n; i++)
            {
                float t = (i + Random.value) / n;
                Vector3 at = e.pos + e.dir * (t * length * 0.9f) + Vector3.up * 0.3f;
                at.y = world.Map.HeightAt(new Vector2(at.x, at.z)) + 0.3f;
                Vector3 side = Vector3.Cross(Vector3.up, e.dir) * (Random.value < 0.5f ? -1f : 1f);
                Emit(trail, at, side * Random.Range(1.5f, 3.5f) * force + Vector3.up * Random.Range(0.4f, 1.2f) * force,
                     Random.Range(1.8f, 2.8f) * Mathf.Lerp(0.8f, 1.4f, t) * Mathf.Lerp(0.7f, 1.2f, force), Random.Range(1.2f, 2f),
                     leafy && t > 0.5f ? new Color(0.42f, 0.44f, 0.30f, 0.45f) : new Color(0.50f, 0.44f, 0.36f, 0.5f), Random.Range(0f, 360f));
            }
            // Leaves and splinters knocked loose where the crown struck.
            if (debris != null && force > 0.5f)
            {
                Color leaf = Color.Lerp(k.leaf, k.leaf2, Random.value) * 2.4f;
                leaf.a = 1f;
                int bits = Mathf.RoundToInt((leafy ? 14 : 6) * force * e.scale);
                for (int i = 0; i < bits; i++)
                {
                    Vector3 at = e.pos + e.dir * (Random.Range(0.5f, 1f) * length * 0.9f);
                    at.y = world.Map.HeightAt(new Vector2(at.x, at.z)) + 0.2f;
                    debris.Emit(new ParticleSystem.EmitParams
                    {
                        position = at,
                        velocity = Random.insideUnitSphere * 2.5f + Vector3.up * Random.Range(1.5f, 4f) * force,
                        startSize = Random.Range(0.06f, 0.16f),
                        startLifetime = Random.Range(1.2f, 2.4f),
                        startColor = (leafy && Random.value < 0.7f ? leaf : new Color(0.34f, 0.26f, 0.18f, 1f)) * Random.Range(0.7f, 1.1f),
                        rotation3D = Random.insideUnitSphere * 180f,
                        angularVelocity3D = Random.insideUnitSphere * 360f
                    }, 1);
                }
            }
            if (rig != null && rig.cam != null)
                rig.Shake(Mathf.Clamp01(1f - Vector3.Distance(rig.cam.transform.position, e.pos) / 90f) * 0.06f * force * Mathf.Min(1f, length / 6f));
        }

        /// <summary>A fallen trunk giving way under a Mauler's tracks: splinters and bark
        /// spat out either side, and a little dust.</summary>
        void PlantCrushed(GameEvent e)
        {
            Vector3 side = Vector3.Cross(Vector3.up, e.dir);
            if (debris != null)
                for (int i = 0; i < 12; i++)
                {
                    float g = Random.Range(0.8f, 1.25f);
                    debris.Emit(new ParticleSystem.EmitParams
                    {
                        position = e.pos + side * Random.Range(-1.4f, 1.4f) + Random.insideUnitSphere * 0.3f,
                        velocity = side * Random.Range(-3f, 3f) + e.dir * Random.Range(-1f, 1.5f) + Vector3.up * Random.Range(1.5f, 4f),
                        startSize = Random.Range(0.05f, 0.14f),
                        startLifetime = Random.Range(1.2f, 2.2f),
                        startColor = Random.value < 0.6f ? new Color(g * 0.66f, g * 0.52f, g * 0.36f) : new Color(g * 0.3f, g * 0.24f, g * 0.18f),
                        rotation3D = Random.insideUnitSphere * 180f,
                        angularVelocity3D = Random.insideUnitSphere * 540f,
                        applyShapeToPosition = false
                    }, 1);
                }
            for (int i = 0; i < 3; i++)
                Emit(trail, e.pos + side * Random.Range(-1.2f, 1.2f), Random.insideUnitSphere * 0.8f + Vector3.up * 0.5f,
                     Random.Range(1.3f, 2f), Random.Range(1.2f, 1.8f), new Color(0.52f, 0.46f, 0.37f, 0.4f), Random.Range(0f, 360f));
        }

        void PlantIgnited(GameEvent e)
        {
            var veg = Plants;
            if (veg == null) return;
            // A crown going up rolls out as a fireball; a bush, low on the ground, flares
            // in tongues (fireballs there read as little explosions all over a grass fire).
            bool bush = veg.KindOf(e.index).bush;
            for (int i = 0; i < 3; i++)
            {
                float w = Random.Range(1.6f, 2.4f) * veg.plants[e.index].scale;
                if (bush)
                    EmitFlame(flames, CrownPoint(veg, e.index) - Vector3.up * w * 0.3f, Vector3.up * 1.5f + Random.insideUnitSphere * 0.4f,
                              w * 0.8f, w * 1.6f, Random.Range(0.5f, 0.8f), Color.white);
                else
                    Emit(fire, CrownPoint(veg, e.index), Vector3.up * 1.5f, w, Random.Range(0.6f, 0.9f), Color.white, Random.Range(0f, 360f));
            }
            Emit(glow, CrownPoint(veg, e.index), Vector3.zero, bush ? 2.5f : 5f, 0.3f,
                 bush ? new Color(0.35f, 0.19f, 0.07f) : new Color(0.5f, 0.28f, 0.1f));
        }

        void BurningPlants(float dt)
        {
            var veg = Plants;
            int lights = 0;
            Vector3 camFocus = rig != null ? new Vector3(rig.Focus.x, 0f, rig.Focus.y) : Vector3.zero;
            // The drift the wind gives smoke and embers (the same heading as the trees' sway).
            var w2 = StarForge.World.Wind.At(Time.time);
            var wind = new Vector3(w2.x, 0f, w2.y);
            if (veg != null)
            {
                // A trial that regenerates the map in place hands Vegetation new plants:
                // the indices held here belonged to the old ones.
                if (!ReferenceEquals(veg.live, firesOf)) { wasBurning.Clear(); smoulder.Clear(); firesOf = veg.live; }
                // Fires that went out since last frame start to smoulder.
                foreach (int i in wasBurning)
                    if (!veg.live[i].burning && !smoulder.ContainsKey(i)) smoulder[i] = Time.time;
                wasBurning.Clear();

                // Nearest fires to the view get the lights.
                fireOrder.Clear();
                foreach (int i in veg.burning)
                {
                    var p = veg.plants[i].pos;
                    wasBurning.Add(i);
                    if (!Seen(p)) continue;
                    fireOrder.Add((new Vector2(p.x - camFocus.x, p.z - camFocus.z).sqrMagnitude, i));
                    ref var s = ref veg.live[i];
                    var k = veg.KindOf(i);
                    float size = veg.plants[i].scale * (k.bush ? 0.55f : 1f) * Mathf.Lerp(0.45f, 1f, s.fire);
                    // Tongues of flame licking up through the crown, or along the bare
                    // limbs once it has gone; a hot, low fire at the foot.
                    // The flame fills about half its quad (the sheet leaves room for the
                    // tongues to sway), hence the sizes.
                    float rate = s.fire * (k.bush ? 16f : 38f);
                    for (int n = Mathf.FloorToInt(rate * dt + Random.value); n > 0; n--)
                    {
                        float w = Random.Range(2.0f, 3.3f) * size;
                        EmitFlame(flames, CrownPoint(veg, i) - Vector3.up * w * 0.4f,
                                  Vector3.up * Random.Range(0.8f, 1.8f) + wind * 0.3f + Random.insideUnitSphere * 0.25f,
                                  w, w * Random.Range(1.6f, 2.2f), Random.Range(0.55f, 0.95f), Color.white);
                    }
                    if (!k.bush && Random.value < dt * s.fire * 5f)
                    {
                        float w = Random.Range(2.0f, 3.0f) * size;
                        EmitFlame(flames, veg.plants[i].pos + Random.insideUnitSphere * 0.4f + Vector3.up * 0.2f,
                                  Vector3.up * 0.6f, w, w * 1.4f, Random.Range(0.6f, 0.9f), new Color(1f, 0.85f, 0.7f));
                    }
                    // A rolling billow of flame now and then, at the height of the blaze
                    // (a tree's: on a bush it reads as a small explosion).
                    if (!k.bush && s.fire > 0.6f && s.foliageLost < 0.6f && Random.value < dt * 0.5f)
                        Emit(fire, CrownPoint(veg, i), Vector3.up * Random.Range(1.5f, 2.5f), Random.Range(1.3f, 2.0f) * size,
                             Random.Range(0.6f, 0.9f), new Color(1f, 0.8f, 0.6f), Random.Range(0f, 360f));
                    if (Random.value < dt * s.fire * 3f)
                        Emit(glow, CrownPoint(veg, i), Vector3.up * 0.5f, Random.Range(6f, 9f) * size, Random.Range(0.4f, 0.7f), new Color(0.43f, 0.19f, 0.054f));
                    // A column of smoke leaning with the wind: dark and thick while the
                    // leaves burn, thinner and greyer once only wood is left.
                    if (Random.value < dt * s.fire * 6f)
                    {
                        bool leaves = k.HasCrown && s.foliageLost < 0.85f;
                        float shade = leaves ? Random.Range(0.24f, 0.33f) : Random.Range(0.38f, 0.48f);
                        var top = CrownPoint(veg, i) + Vector3.up * (1.5f + size);
                        Emit(smoke, top, Vector3.up * Random.Range(2.2f, 3.4f) + wind * Random.Range(0.8f, 1.4f) + Random.insideUnitSphere * 0.3f,
                             Random.Range(2.8f, 4.4f) * Mathf.Max(0.6f, size), Random.Range(4f, 6f),
                             new Color(shade, shade * 0.97f, shade * 0.93f, leaves ? 0.66f : 0.46f), Random.Range(0f, 360f));
                    }
                    if (Random.value < dt * s.fire * 10f)
                        Emit(embers, CrownPoint(veg, i), Random.insideUnitSphere * 1.0f + Vector3.up * Random.Range(1.8f, 3.8f) + wind * 0.8f,
                             Random.Range(0.07f, 0.14f), Random.Range(1.8f, 3.2f), new Color(1f, Random.Range(0.45f, 0.7f), 0.2f));
                }
                // Fires that have gone out smoulder: a thin, pale wisp of smoke from the
                // black wood for a while, and the odd ember.
                smoulderDone.Clear();
                foreach (var kv in smoulder)
                {
                    float age = Time.time - kv.Value;
                    if (age > 25f || veg.live[kv.Key].state == PlantState.Gone) { smoulderDone.Add(kv.Key); continue; }
                    var p = veg.plants[kv.Key].pos;
                    if (!Seen(p)) continue;
                    float strength = 1f - age / 25f;
                    if (Random.value < dt * 1.6f * strength)
                    {
                        float shade = Random.Range(0.42f, 0.52f);
                        Emit(smoke, p + Vector3.up * Random.Range(0.4f, 2.5f), Vector3.up * Random.Range(0.9f, 1.4f) + wind * 0.6f,
                             Random.Range(1.2f, 2.0f), Random.Range(3.5f, 5f), new Color(shade, shade, shade * 0.98f, 0.35f * strength), Random.Range(0f, 360f));
                    }
                    if (Random.value < dt * 0.8f * strength)
                        Emit(embers, p + Vector3.up * Random.Range(0.3f, 2f), Vector3.up * 1.2f + wind * 0.5f,
                             0.08f, Random.Range(1f, 2f), new Color(1f, 0.45f, 0.15f));
                }
                foreach (int i in smoulderDone) smoulder.Remove(i);

                fireOrder.Sort((a, b) => a.d.CompareTo(b.d));
                int fireCap = nightK > 0.05f ? fireLights.Length : DayFireLights;
                for (; lights < fireCap && lights < fireOrder.Count; lights++)
                {
                    int i = fireOrder[lights].i;
                    var l = fireLights[lights];
                    var k = veg.KindOf(i);
                    l.transform.position = veg.Pose(i).MultiplyPoint3x4(k.HasCrown ? k.crownCenter * 0.8f : Vector3.up * k.height * 0.5f);
                    // By night it hangs lower, nearer the ground it lights (at the crown's height the light fell off before it got there).
                    if (nightK > 0.05f) l.transform.position = Vector3.Lerp(l.transform.position, veg.plants[i].pos + Vector3.up * 2.5f, 0.6f * nightK);
                    // Two rates of flicker, so the light breathes and gutters like flame.
                    float flicker = 0.7f + 0.2f * Mathf.PerlinNoise(Time.time * 6f, i * 0.37f) + 0.1f * Mathf.PerlinNoise(Time.time * 17f, i * 1.3f);
                    l.intensity = 5f * veg.live[i].fire * flicker * NightGain(4f);
                    l.range = (10f + 4f * veg.plants[i].scale) * NightGain(0.8f);
                    l.color = Color.Lerp(new Color(1f, 0.45f, 0.15f), new Color(1f, 0.62f, 0.3f), flicker - 0.6f);
                    l.enabled = true;
                }
            }
            for (int i = lights; i < fireLights.Length; i++) fireLights[i].enabled = false;
            BurningGrass(veg, dt, camFocus, wind);
            WindBlown(veg, dt, camFocus, wind);
        }

        /// <summary>Leaves torn out of the crowns when it blows hard and carried downwind,
        /// so a gust is something you see in the air and not only in the sway.</summary>
        void WindBlown(StarForge.World.Vegetation veg, float dt, Vector3 camFocus, Vector3 wind)
        {
            if (veg == null || debris == null || veg.plants.Length == 0) return;
            float blowing = StarForge.World.Wind.Speed(Time.time);
            if (blowing < 0.55f) return;
            float rate = (blowing - 0.5f) * 14f;
            for (int n = Mathf.FloorToInt(rate * dt + Random.value); n > 0; n--)
            {
                int i = Random.Range(0, veg.plants.Length);
                ref var s = ref veg.live[i];
                var k = veg.KindOf(i);
                if (s.state != StarForge.World.PlantState.Standing || !k.HasCrown || s.foliageLost > 0.6f) continue;
                var p = veg.plants[i].pos;
                if (new Vector2(p.x - camFocus.x, p.z - camFocus.z).sqrMagnitude > 120f * 120f || !Seen(p)) continue;
                Color leaf = Color.Lerp(k.leaf, k.leaf2, Random.value) * 2.2f;
                leaf.a = 1f;
                debris.Emit(new ParticleSystem.EmitParams
                {
                    position = CrownPoint(veg, i),
                    velocity = wind * Random.Range(2.5f, 4.5f) + Random.insideUnitSphere * 1.2f + Vector3.up * Random.Range(0.2f, 1.6f),
                    startSize = Random.Range(0.05f, 0.11f),
                    startLifetime = Random.Range(2.5f, 4.5f),
                    startColor = leaf * Random.Range(0.7f, 1.1f),
                    rotation3D = Random.insideUnitSphere * 180f,
                    angularVelocity3D = Random.insideUnitSphere * 540f
                }, 1);
            }
        }

        /// <summary>A grass fire: a low line of flame creeping over the ground with thin
        /// smoke off it. Only the cells near the view are drawn -- a running fire can
        /// have a hundred of them alight.</summary>
        /// <summary>A structure a wildfire set alight (GameWorld.StructureFires): tongues
        /// of flame along its roof line and out of its walls, a dark column of smoke
        /// leaning with the wind, embers, and a glow. It takes hold and dies down with
        /// Unit.FireHeat.</summary>
        void BuildingFire(Unit u, float dt)
        {
            float heat = u.FireHeat;
            if (heat <= 0.01f) return;
            var w2 = StarForge.World.Wind.At(world.time);
            var wind = new Vector3(w2.x, 0f, w2.y);
            float rad = u.def.radius, top = u.def.visualHeight;
            float size = Mathf.Clamp(rad / 2.5f, 0.8f, 1.5f) * Mathf.Lerp(0.55f, 1f, heat);
            var at = u.Ground;
            var roof = RoofOf(u.Type);
            float crest = roof != null ? Mathf.Max(roof[1], 0.5f) : top;
            houseFires.Add((u, heat));
            houseBurnt[u.id] = world.time;
            // It takes hold on one side and works round: the arc alight opens from a
            // narrow front to the whole building over the first six seconds. (All of it
            // alight at once from the first frame read as a switch thrown.)
            float from = HouseFireBearing(u);
            float arc = Mathf.Lerp(0.5f, Mathf.PI, Mathf.SmoothStep(0f, 1f, (world.time - u.burnStart) / 6f));
            Vector3 toCam = rig != null && rig.cam != null ? (rig.cam.transform.position - at).normalized : Vector3.up;
            // Tongues standing on the roof where the roof really is (RoofOf: each model's
            // measured profile), their feet a little inside it so they come out of the
            // building, and up the outer walls.
            float rate = heat * (18f + 8f * rad);
            for (int n = Mathf.FloorToInt(rate * dt + Random.value); n > 0; n--)
            {
                bool wall = Random.value < 0.3f;
                float w = Random.Range(1.7f, 2.9f) * size * (wall ? 0.85f : 1f), h = w * Random.Range(1.6f, 2.2f);
                var foot = HouseFlameFoot(u, roof, from + Random.Range(-arc, arc), !wall, toCam);
                EmitFlame(flames, foot + Vector3.up * (h * 0.36f),
                          Vector3.up * Random.Range(0.7f, 1.5f) + wind * 0.3f + Random.insideUnitSphere * 0.2f,
                          w, h, Random.Range(0.55f, 0.9f), Color.white);
            }
            if (!LegacyFireDebris) { BuildingFireBody(u, dt, heat, rad, size, crest, at, roof, from, arc, toCam, wind); return; }
            // At its height the roof throws up rolling billows of flame, and something
            // inside gives way now and then in a burst of sparks.
            if (heat > 0.6f && Random.value < dt * 1.0f)
            {
                float a = Random.Range(0f, Mathf.PI * 2f), r = Random.value * rad * 0.3f;
                Emit(fire, at + new Vector3(Mathf.Cos(a) * r, crest * 0.9f, Mathf.Sin(a) * r), Vector3.up * Random.Range(1.5f, 2.5f) + wind * 0.4f,
                     Random.Range(0.4f, 0.6f) * Mathf.Clamp(rad, 2f, 5f), Random.Range(0.7f, 1f), new Color(1f, 0.82f, 0.62f), Random.Range(0f, 360f));
            }
            if (Random.value < dt * heat * 1.3f)
            {
                var p = HouseFlameFoot(u, roof, from + Random.Range(-arc, arc), true, toCam) + Vector3.up * 0.3f;
                for (int i = Random.Range(5, 10); i > 0; i--)
                    Emit(sparks, p, new Vector3(Random.Range(-2.5f, 2.5f), Random.Range(3f, 7.5f), Random.Range(-2.5f, 2.5f)) + wind,
                         Random.Range(0.16f, 0.24f), Random.Range(0.45f, 0.9f), new Color(1f, 0.72f, 0.32f));
            }
            // A column of smoke leaning with the wind, grey (a near-black one reads as
            // a hole in the scene), thick while it burns hard; and under it a darker,
            // heavier roll off the roof that the wind drags along before it lifts.
            // (About 55 puffs alive a building at its height, of the 900 the smoke system
            // shares with explosions: 50 before.)
            if (Random.value < dt * heat * 8f)
            {
                float shade = Random.Range(0.30f, 0.38f);
                Emit(smoke, at + new Vector3(Random.Range(-rad, rad) * 0.5f, crest + 1.0f, Random.Range(-rad, rad) * 0.5f),
                     Vector3.up * Random.Range(2.2f, 3.4f) + wind * Random.Range(0.8f, 1.4f) + Random.insideUnitSphere * 0.3f,
                     Random.Range(4.4f, 6.4f) * size, Random.Range(4.5f, 6.5f), new Color(shade, shade * 0.97f, shade * 0.93f, 0.66f), Random.Range(0f, 360f));
            }
            if (Random.value < dt * heat * heat * 3f)
            {
                float shade = Random.Range(0.24f, 0.30f);
                Emit(smoke, at + new Vector3(Random.Range(-rad, rad) * 0.6f, crest + 0.7f, Random.Range(-rad, rad) * 0.6f),
                     Vector3.up * Random.Range(1.0f, 1.8f) + wind * Random.Range(1.2f, 1.9f) + Random.insideUnitSphere * 0.3f,
                     Random.Range(4.6f, 6.6f) * size, Random.Range(3.2f, 4.6f), new Color(shade, shade * 0.96f, shade * 0.92f, 0.72f), Random.Range(0f, 360f));
            }
            if (Random.value < dt * heat * 9f)
                Emit(embers, at + new Vector3(Random.Range(-rad, rad) * 0.6f, crest * Random.Range(0.5f, 1f) + 0.3f, Random.Range(-rad, rad) * 0.6f),
                     Random.insideUnitSphere * 1.0f + Vector3.up * Random.Range(1.8f, 3.8f) + wind * 0.8f,
                     Random.Range(0.1f, 0.18f), Random.Range(1.2f, 2.4f), new Color(1f, 0.6f, 0.25f));
            if (Random.value < dt * heat * 3f)
                Emit(glow, at + Vector3.up * (crest + 0.6f), Vector3.up * 0.4f, Random.Range(5f, 7.5f) * size, Random.Range(0.4f, 0.7f), new Color(0.95f, 0.42f, 0.12f));
        }

        /// <summary>Backlog 19 (2026-12-09): the fire's body over the tongues, within the smoke it had (~50 puffs a
        /// building of the 900 shared). The column was emitted big at the roof, where the system's size-scaled drag
        /// held it: a dark disc behind the flames. Its puffs are now laid along a column of heights leaning with the
        /// wind (each lives a few seconds, so the column stands and churns), lit warm by the fire at its foot; the
        /// roof throws flipbook fire billows while it burns hard; light leaks at the walls; the ground round it is lit.</summary>
        void BuildingFireBody(Unit u, float dt, float heat, float rad, float size, float crest, Vector3 at, float[] roof,
                              float from, float arc, Vector3 toCam, Vector3 wind)
        {
            // Rolling billows of flame off the roof, from the flipbook's fireball stretch (fire), steady while it
            // burns hard and now and then early on.
            // Fewer and smaller than first tried: at 0.32-0.5 x radius and 1.6 + 0.35 rad a second they sat on a
            // Foundry's roof as round orange blobs (gallery 5i).
            if (Random.value < dt * (0.3f + heat * heat * (1.1f + 0.25f * rad)))
            {
                var p = HouseFlameFoot(u, roof, from + Random.Range(-arc, arc) * 0.8f, true, toCam);
                Emit(fire, p + Vector3.up * 1.0f + toCam * 1.2f, Vector3.up * Random.Range(1.4f, 2.4f) + wind * 0.4f,
                     Random.Range(0.24f, 0.38f) * Mathf.Clamp(rad, 2f, 5f) * Mathf.Lerp(0.7f, 1f, heat), Random.Range(0.8f, 1.15f),
                     new Color(1f, 0.82f, 0.62f), Random.Range(0f, 360f));
            }
            // Something inside gives way now and then in a burst of sparks.
            if (Random.value < dt * heat * 1.3f)
            {
                var p = HouseFlameFoot(u, roof, from + Random.Range(-arc, arc), true, toCam) + Vector3.up * 0.3f;
                for (int i = Random.Range(6, 12); i > 0; i--)
                    Emit(sparks, p, new Vector3(Random.Range(-2.5f, 2.5f), Random.Range(3.5f, 8f), Random.Range(-2.5f, 2.5f)) + wind,
                         Random.Range(0.16f, 0.24f), Random.Range(0.5f, 1f), new Color(1f, 0.72f, 0.32f));
            }
            // The column: puffs laid up a leaning line from 1.5 m over the crest (born on the roof, the soft fade
            // hid them) to 9-17 m, wider and thinner the higher, drifting up and downwind from there. Bigger puffs,
            // not more: at 3.6-5 m it read faint from the RTS camera, and 12 alight already use ~700 of the 900.
            float colH = (9f + 1.6f * rad) * Mathf.Lerp(0.6f, 1f, heat);
            if (Random.value < dt * heat * 7f)
            {
                float f = Mathf.Pow(Random.value, 0.85f);
                float h = 1.5f + f * colH;
                float shade = Mathf.Lerp(0.27f, 0.40f, f) + Random.Range(-0.03f, 0.03f);
                var c = at + new Vector3(Random.Range(-rad, rad) * Mathf.Lerp(0.35f, 0.6f, f), crest + h, Random.Range(-rad, rad) * Mathf.Lerp(0.35f, 0.6f, f))
                        + wind * (0.45f * h);
                Emit(smoke, c, Vector3.up * Random.Range(0.8f, 1.6f) + wind * Random.Range(0.9f, 1.4f) + Random.insideUnitSphere * 0.3f,
                     Random.Range(4.6f, 6.4f) * size * (0.8f + 0.5f * f), Random.Range(3.6f, 5.2f),
                     new Color(shade, shade * 0.97f, shade * 0.93f, Mathf.Lerp(0.95f, 0.68f, f)), Random.Range(0f, 360f));
            }
            // A darker, heavier roll off the roof that the wind drags along before it lifts.
            if (Random.value < dt * heat * heat * 2.5f)
            {
                float shade = Random.Range(0.22f, 0.28f);
                Emit(smoke, at + new Vector3(Random.Range(-rad, rad) * 0.5f, crest + 1.6f, Random.Range(-rad, rad) * 0.5f),
                     Vector3.up * Random.Range(1.0f, 1.8f) + wind * Random.Range(1.2f, 1.9f) + Random.insideUnitSphere * 0.3f,
                     Random.Range(3.4f, 4.8f) * size, Random.Range(3.0f, 4.2f), new Color(shade, shade * 0.96f, shade * 0.92f, 0.8f), Random.Range(0f, 360f));
            }
            // The column's foot lit by the fire under it: small warm puffs just over the flames, short-lived.
            if (Random.value < dt * heat * 5f)
            {
                var p = HouseFlameFoot(u, roof, from + Random.Range(-arc, arc), true, toCam);
                float warm = Random.Range(0.85f, 1f);
                Emit(smoke, p + Vector3.up * Random.Range(1.8f, 2.6f) + toCam * 1.2f, Vector3.up * Random.Range(1.2f, 2f) + wind * 0.6f,
                     Random.Range(1.8f, 2.6f) * size, Random.Range(1.0f, 1.5f), new Color(0.62f * warm, 0.38f * warm, 0.2f * warm, 0.62f), Random.Range(0f, 360f));
            }
            if (Random.value < dt * heat * 9f)
                Emit(embers, at + new Vector3(Random.Range(-rad, rad) * 0.6f, crest * Random.Range(0.5f, 1f) + 0.3f, Random.Range(-rad, rad) * 0.6f),
                     Random.insideUnitSphere * 1.0f + Vector3.up * Random.Range(2.2f, 4.4f) + wind * 0.8f,
                     Random.Range(0.1f, 0.18f), Random.Range(1.4f, 2.8f), new Color(1f, 0.6f, 0.25f));
            if (Random.value < dt * heat * 3f)
                Emit(glow, at + Vector3.up * (crest + 0.6f), Vector3.up * 0.4f, Random.Range(5f, 7.5f) * size, Random.Range(0.4f, 0.7f), new Color(0.95f, 0.42f, 0.12f));
            // Light leaking out low on the walls where the fire is (doors, windows, a breach): flickering patches.
            if (Random.value < dt * heat * 6f)
            {
                var p = HouseFlameFoot(u, roof, from + Random.Range(-arc, arc), false, toCam) + toCam * 0.6f;
                Emit(glow, p, Vector3.zero, Random.Range(1.4f, 2.4f) * size, Random.Range(0.25f, 0.5f), new Color(1f, 0.46f, 0.14f) * Random.Range(0.7f, 1f));
            }
            housePools.Add((u, heat));
        }

        // The ground lit round each burning building this frame (drawn with the overlays: an additive pool).
        readonly List<(Unit u, float heat)> housePools = new List<(Unit, float)>(8);

        void DrawHousePools(float now)
        {
            for (int i = 0; i < housePools.Count; i++)
            {
                var (u, heat) = housePools[i];
                if (u == null) continue;
                float flicker = 0.75f + 0.17f * Mathf.PerlinNoise(now * 5f, u.id * 0.37f) + 0.08f * Mathf.PerlinNoise(now * 15f, u.id * 1.3f);
                float size = (u.def.radius * 2f + 5f) * (0.92f + 0.08f * flicker);
                rings.Add(Matrix4x4.TRS(u.Ground, Quaternion.identity, new Vector3(size, 4f, size)),
                          new Color(1f, 0.42f, 0.13f) * (0.55f * heat * flicker * NightGain(0.6f)), new Vector4(7f, 0f, 0f, 0f));
            }
            housePools.Clear();
        }

        /// <summary>After its fire a building smoulders for a while: thin pale smoke off
        /// the roof and the odd ember (as a burnt tree does). Asked for every building;
        /// does nothing for one that has not burnt lately.</summary>
        void BuildingSmoulder(Unit u, float dt)
        {
            if (houseBurnt.Count == 0 || !houseBurnt.TryGetValue(u.id, out float since)) return;
            float age = world.time - since;
            if (age > 25f || age < 0f) { houseBurnt.Remove(u.id); return; }
            float strength = 1f - age / 25f;
            var w2 = StarForge.World.Wind.At(world.time);
            var wind = new Vector3(w2.x, 0f, w2.y);
            float rad = u.def.radius;
            var roof = RoofOf(u.Type);
            float crest = roof != null ? Mathf.Max(roof[1], 0.5f) : u.def.visualHeight;
            if (Random.value < dt * 2f * strength)
            {
                float shade = Random.Range(0.42f, 0.52f);
                Emit(smoke, u.Ground + new Vector3(Random.Range(-rad, rad) * 0.5f, crest + 0.8f, Random.Range(-rad, rad) * 0.5f),
                     Vector3.up * Random.Range(0.9f, 1.5f) + wind * 0.7f, Random.Range(1.8f, 3f), Random.Range(3.5f, 5f),
                     new Color(shade, shade, shade * 0.98f, 0.4f * strength), Random.Range(0f, 360f));
            }
            if (Random.value < dt * 1.2f * strength)
                Emit(embers, u.Ground + new Vector3(Random.Range(-rad, rad) * 0.5f, crest * Random.Range(0.4f, 1f), Random.Range(-rad, rad) * 0.5f),
                     Vector3.up * 1.2f + wind * 0.5f, 0.09f, Random.Range(1f, 2f), new Color(1f, 0.45f, 0.15f));
        }

        /// <summary>The bearing a building's fire takes hold at, the same all through one
        /// fire (from its id and when it caught), never from a random stream.</summary>
        static float HouseFireBearing(Unit u) => Mathf.Repeat(u.id * 2.399963f + u.burnStart * 0.37f, Mathf.PI * 2f);

        // The roof of each structure as its model has it: the model's radius, then the
        // roof's height in metres at r/R = 0, 1/8 .. 1 (the 15th percentile round the
        // circle, so a flame put there stands on or just inside the building wherever
        // it is not round; Tools/blender/roof_profile.py measures them
        // from the FBXs, whose meshes the player cannot read). A changed model wants
        // its row measured again.
        // The 7/8 knot reads 0.28 (the plinth's batter): kept under HouseFlameFoot's 0.2 wall cut, so the
        // wall's flames stay on the drum's foot (6/8) and not out on the grass by the plinth.
        static readonly float[] RoofFoundry = { 4.46f, 4.94f, 4.94f, 4.65f, 3.29f, 3.16f, 3.16f, 1.14f, 0.19f, 0f };
        static readonly float[] RoofGarrison = { 4.86f, 3.21f, 2.99f, 2.9f, 2.82f, 2.01f, 0.77f, 0f, 0f, 0f };
        static readonly float[] RoofWorkshop = { 5.57f, 3.4f, 3.3f, 3.03f, 2.59f, 0.94f, 0.94f, 0f, 0f, 0f };
        static readonly float[] RoofBunkhouse = { 2.61f, 1.75f, 1.64f, 1.51f, 1.36f, 1.36f, 0.31f, 0f, 0f, 0f };
        static readonly float[] RoofArmory = { 4.58f, 3.18f, 2.89f, 2.75f, 2.6f, 0.3f, 0.3f, 0f, 0f, 0f };
        static readonly float[] RoofAirfield = { 6.2f, 0.64f, 0.24f, 0.24f, 0.32f, 0.24f, 0.24f, 0f, 0f, 0f };
        static readonly float[] RoofBiolab = { 4.08f, 3.68f, 3.22f, 3.04f, 2.83f, 2.46f, 1.8f, 0.3f, 0.3f, 0f };
        static readonly float[] RoofSentinel = { 1.71f, 1.4f, 1.4f, 1.4f, 1.4f, 0.89f, 0.86f, 0.44f, 0.27f, 0f };
        static readonly float[] RoofMechBay = { 4.49f, 0.66f, 0.66f, 0.66f, 0.48f, 0.48f, 0.48f, 0.48f, 0f, 0f };

        static float[] RoofOf(UnitType t)
        {
            switch (t)
            {
                case UnitType.Foundry: return RoofFoundry;
                case UnitType.Garrison: return RoofGarrison;
                case UnitType.Workshop: return RoofWorkshop;
                case UnitType.Bunkhouse: return RoofBunkhouse;
                case UnitType.Armory: return RoofArmory;
                case UnitType.Airfield: return RoofAirfield;
                case UnitType.Biolab: return RoofBiolab;
                case UnitType.Sentinel: return RoofSentinel;
                case UnitType.MechBay: return RoofMechBay;
                default: return null;
            }
        }

        static float RoofHeight(float[] roof, float r)
        {
            float x = Mathf.Clamp01(r / roof[0]) * 8f;
            int i = Mathf.Min((int)x, 7);
            return Mathf.Lerp(roof[1 + i], roof[2 + i], x - i);
        }

        /// <summary>Where a tongue of flame stands on a building at bearing a: on its roof,
        /// or part-way up its outer wall, brought 0.7 m toward the camera so the soft
        /// fade against the wall behind does not thin it away (along the line of sight,
        /// so it stays where it was on the screen).</summary>
        Vector3 HouseFlameFoot(Unit u, float[] roof, float a, bool onRoof, Vector3 toCam)
        {
            var dir = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
            var at = u.Ground;
            float rad = u.def.radius, top = u.def.visualHeight;
            if (roof == null)
            {
                // No measured roof: the top of the middle, or low on the outer wall.
                return onRoof
                    ? at + dir * (Mathf.Sqrt(Random.value) * rad * 0.35f) + Vector3.up * (top * 0.97f)
                    : at + dir * (rad * Random.Range(0.88f, 1.0f)) + Vector3.up * (top * Random.Range(0.2f, 0.55f)) + toCam * 0.7f;
            }
            if (onRoof)
            {
                float r = Mathf.Sqrt(Random.value) * roof[0] * 0.95f;
                float y = RoofHeight(roof, r);
                if (y > 0.2f) return at + dir * r + Vector3.up * (y - 0.12f);
            }
            // The wall: the outermost ring the roof still stands over.
            int edge = 0;
            for (int i = 8; i >= 0; i--) if (roof[1 + i] > 0.2f) { edge = i; break; }
            float wallR = roof[0] * Mathf.Min(1f, (edge + 0.5f) / 8f), wallTop = roof[1 + edge];
            return at + dir * wallR + Vector3.up * (wallTop * Random.Range(0.1f, 0.75f)) + toCam * 0.7f;
        }

        /// <summary>The firelight of the burning buildings nearest the view: one flickering
        /// point light over each of the two hottest, so the walls, the ground and whatever
        /// stands by are lit by the fire. (Burning trees had lights; a burning base had none.)</summary>
        void HouseLights()
        {
            Vector2 focus = rig != null ? rig.Focus : Vector2.zero;
            int houseCap = nightK > 0.05f ? houseLights.Length : DayHouseLights;
            for (int k = houseCap; k < houseLights.Length; k++) houseLights[k].enabled = false;
            for (int k = 0; k < houseCap; k++)
            {
                int best = -1;
                float bestScore = 0f;
                for (int i = 0; i < houseFires.Count; i++)
                {
                    var (hu, heat) = houseFires[i];
                    if (hu == null || heat <= 0f) continue;
                    float score = heat / (1f + (hu.pos - focus).sqrMagnitude / 3600f);
                    if (score > bestScore) { bestScore = score; best = i; }
                }
                var l = houseLights[k];
                if (best < 0) { l.enabled = false; continue; }
                var (u, h) = houseFires[best];
                houseFires[best] = (u, -1f);
                var roof = RoofOf(u.Type);
                float crest = roof != null ? Mathf.Max(roof[1], 0.5f) : u.def.visualHeight;
                l.transform.position = u.Ground + Vector3.up * (crest + 1.6f);
                float flicker = 0.7f + 0.2f * Mathf.PerlinNoise(Time.time * 6f, u.id * 0.37f) + 0.1f * Mathf.PerlinNoise(Time.time * 17f, u.id * 1.3f);
                l.intensity = 8f * h * flicker * NightGain(3f);
                l.range = (10f + 2.5f * u.def.radius) * NightGain(0.7f);
                l.color = Color.Lerp(new Color(1f, 0.45f, 0.15f), new Color(1f, 0.62f, 0.3f), flicker - 0.6f);
                l.enabled = true;
            }
            houseFires.Clear();
        }

        void BurningGrass(StarForge.World.Vegetation veg, float dt, Vector3 camFocus, Vector3 wind)
        {
            if (veg == null || veg.burningGrass.Count == 0) return;
            float now = Time.time;
            // A running grass fire can have a hundred cells alight; drawing them all
            // would spend the flame budget the burning trees need. Only so many a
            // frame, starting somewhere different each time so none is left out.
            int budget = 60;
            int alight = veg.burningGrass.Count;
            grassFxCursor = (grassFxCursor + 17) % alight;
            for (int k = 0; k < alight && budget > 0; k++)
            {
                int c = veg.burningGrass[(grassFxCursor + k) % alight];
                var at = veg.GrassCentre(c);
                if (!Seen(at)) continue;
                float d2 = new Vector2(at.x - camFocus.x, at.z - camFocus.z).sqrMagnitude;
                if (d2 > 150f * 150f) continue;
                float fire = veg.GrassFire(c, now);
                if (fire <= 0.02f) continue;
                budget--;
                // A few low tongues along the cell, leaning downwind.
                float rate = fire * 7f;
                for (int n = Mathf.FloorToInt(rate * dt + Random.value); n > 0; n--)
                {
                    // On the grass, never on a bare patch of a cell that is only partly grown.
                    var p = veg.GrassTuft(c, Random.value, Random.value, Random.value);
                    p.y = at.y + 0.05f;
                    EmitFlame(flames, p, wind * Random.Range(0.3f, 0.9f) + Vector3.up * Random.Range(0.6f, 1.2f),
                              Random.Range(0.8f, 1.5f), Random.Range(0.9f, 1.8f) * (0.5f + fire),
                              Random.Range(0.35f, 0.6f), new Color(1f, 0.72f, 0.34f, 1f));
                }
                if (Random.value < 3f * dt * fire)
                    Emit(smoke, at + Vector3.up * 0.4f, Vector3.up * Random.Range(0.8f, 1.6f) + wind * Random.Range(0.8f, 1.6f),
                         Random.Range(1.4f, 2.6f), Random.Range(1.6f, 2.8f), new Color(0.38f, 0.36f, 0.33f, 0.42f), Random.Range(0f, 360f));
            }
        }

        int grassFxCursor;
        readonly HashSet<int> wasBurning = new HashSet<int>();
        object firesOf;   // the Vegetation.live array wasBurning and smoulder index into
        readonly Dictionary<int, float> smoulder = new Dictionary<int, float>();
        readonly List<int> smoulderDone = new List<int>();
        readonly List<(float d, int i)> fireOrder = new List<(float, int)>(64);

        void OnMarker(Vector3 pos, int kind) => markers.Add(new Marker { pos = pos, born = Time.time, kind = kind });

        void AddFlare(Vector3 pos, Vector3 dir, float length, float width, Color color, float life)
        {
            if (flares.Count < 256)
                flares.Add(new Flare { pos = pos, dir = dir, length = length, width = width, color = color, life = life, born = Time.time });
        }

        ParticleSystem SystemAt(int i) => i switch { 0 => fire, 1 => smoke, 2 => sparks, 3 => glow, 4 => embers, 6 => blast != null ? blast : fire, _ => trail };

        void EmitLater(float delay, int system, Vector3 pos, Vector3 vel, float size, float life, Color color, float rotation = 0f)
        {
            if (delayed.Count < 512)
                delayed.Add(new Delayed { at = Time.time + delay, system = system, pos = pos, vel = vel, size = size, life = life, color = color, rotation = rotation });
        }

        void MuzzleFlash(GameEvent e)
        {
            Color c = TeamColor(e.team);
            Vector3 fwd = e.dir.sqrMagnitude > 1e-4f ? e.dir.normalized : Vector3.forward;
            Vector3 side = Vector3.Cross(Vector3.up, fwd).normalized;
            // By night every gun lights the ground round its muzzle for a moment (by day only the big guns' flashes
            // cast light); the weakest in the pool, it gives way to any blast (Flash).
            if (nightK > 0.05f && e.projectileKind != 1) Flash(e.pos + fwd * 0.6f, new Color(1f, 0.72f, 0.42f), 2.6f * nightK, 7f, 0.06f);
            switch (e.projectileKind)
            {
                case 1:
                {
                    // The Mauler's gun: a white-hot core inside a long orange blast, jets
                    // out of the muzzle brake either side, a cone of smoke thrown
                    // forward and dragged to a stop, and dust kicked off the ground.
                    // The blast smoke uses the trail system's still frame: the
                    // animated smoke sheet opens on tiny puffs, and a gun's smoke is
                    // there the instant it fires.
                    AddFlare(e.pos, fwd, 6.6f, 3.8f, new Color(3.6f, 2.0f, 0.7f), 0.15f);
                    AddFlare(e.pos, fwd, 3.4f, 2.0f, new Color(5.0f, 4.3f, 3.1f), 0.09f);
                    // The bubble of burning gas that stands at the muzzle for an instant.
                    AddFlare(e.pos + fwd * 1.3f, fwd, 3.2f, 3.6f, new Color(2.6f, 1.2f, 0.38f), 0.12f);
                    AddFlare(e.pos - fwd * 0.3f, side, 2.8f, 1.4f, new Color(3.2f, 1.6f, 0.5f), 0.11f);
                    AddFlare(e.pos - fwd * 0.3f, -side, 2.8f, 1.4f, new Color(3.2f, 1.6f, 0.5f), 0.11f);
                    Emit(glow, e.pos + fwd * 0.8f, fwd * 1.5f, 6.4f, 0.20f, new Color(1f, 0.62f, 0.28f));
                    for (int i = 0; i < 8; i++)
                        Emit(trail, e.pos + fwd * Random.Range(0.3f, 1.8f),
                             fwd * Random.Range(4f, 16f) + Random.insideUnitSphere * 1.3f + Vector3.up * 0.5f,
                             Random.Range(2.8f, 4.0f), Random.Range(1.8f, 2.8f), new Color(0.80f, 0.77f, 0.73f, 0.66f), Random.Range(0f, 360f));
                    // A slower, fatter cone behind the first, which hangs where the
                    // shot was fired from long after the flash has gone.
                    for (int i = 0; i < 5; i++)
                        EmitLater(Random.Range(0.05f, 0.18f), 5, e.pos + fwd * Random.Range(0.5f, 2.8f) + Random.insideUnitSphere * 0.4f,
                                  fwd * Random.Range(1.2f, 3.5f) + Vector3.up * Random.Range(0.4f, 1.1f),
                                  Random.Range(2.8f, 4.0f), Random.Range(3.6f, 5.6f), new Color(0.74f, 0.72f, 0.69f, 0.34f), Random.Range(0f, 360f));
                    for (int k = -1; k <= 1; k += 2)
                        for (int i = 0; i < 2; i++)
                            Emit(trail, e.pos - fwd * 0.3f, side * k * Random.Range(3f, 6f) + Vector3.up * 0.6f,
                                 Random.Range(1.6f, 2.3f), Random.Range(1.1f, 1.6f), new Color(0.82f, 0.79f, 0.75f, 0.50f), Random.Range(0f, 360f));
                    for (int i = 0; i < 12; i++)
                        Emit(sparks, e.pos + fwd * 0.5f, fwd * Random.Range(14f, 26f) + Random.insideUnitSphere * 3f, 0.16f, Random.Range(0.15f, 0.3f), new Color(1f, 0.72f, 0.35f));
                    float gy = world.Map.HeightAt(new Vector2(e.pos.x, e.pos.z));
                    if (e.pos.y - gy < 2.6f)
                    {
                        Vector3 under = new Vector3(e.pos.x, gy, e.pos.z) + fwd * 1.8f;
                        for (int i = 0; i < 10; i++)
                        {
                            float a = i / 10f * Mathf.PI * 2f;
                            Vector3 d = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
                            Emit(trail, under + d * 0.8f + Vector3.up * 0.3f, (d + fwd * 1.1f) * Random.Range(3.5f, 6.5f) + Vector3.up * 0.35f,
                                 Random.Range(2.2f, 3.2f), Random.Range(1.3f, 2.0f), new Color(0.58f, 0.51f, 0.42f, 0.32f), Random.Range(0f, 360f));
                        }
                    }
                    Flash(e.pos + fwd * 1.5f, new Color(1f, 0.62f, 0.3f), 11f, 18f, 0.20f);
                    // The air out of the muzzle, thrown forward: the grass in front of
                    // the gun goes flat, the crowns beyond it are pushed over, the water
                    // rings and the dust lifts (PressureSweep).
                    PressureWave(e.pos, 0.75f, 34f, fwd, 0.75f);
                    // And the gun is left smoking (MaulerEffects).
                    if (e.unit != null)
                    {
                        drives.TryGetValue(e.unit.id, out var dv);
                        dv.barrel = BarrelSmokeTime;
                        drives[e.unit.id] = dv;
                    }
                    if (rig != null && rig.cam != null)
                        rig.Shake(Mathf.Clamp01(1f - Vector3.Distance(rig.cam.transform.position, e.pos) / 120f) * 0.18f);
                    break;
                }
                case 3:
                    // Sentinel: a hard amber bolt and a puff from the muzzle.
                    AddFlare(e.pos, fwd, 2.4f, 0.9f, new Color(3.2f, 2.0f, 0.8f), 0.07f);
                    Emit(glow, e.pos, fwd, 1.8f, 0.1f, new Color(1f, 0.75f, 0.35f));
                    Emit(smoke, e.pos + fwd * 0.4f, fwd * 2.5f + Vector3.up * 0.4f, 0.7f, 0.8f, new Color(0.62f, 0.6f, 0.58f, 0.35f));
                    break;
                case 2:
                    // Skimmer: a pulse of plasma in the team's colour.
                    AddFlare(e.pos, fwd, 1.5f, 0.7f, c * 2.6f + new Color(0.6f, 0.6f, 0.6f), 0.06f);
                    Emit(glow, e.pos, fwd, 1.2f, 0.08f, Color.Lerp(Color.white, c, 0.6f));
                    break;
                default:
                    // Rifles: a quick star-shaped flash.
                    AddFlare(e.pos, fwd, 0.9f, 0.38f, Color.Lerp(new Color(3f, 2.4f, 1.4f), c * 2f, 0.3f), 0.045f);
                    Emit(glow, e.pos, fwd, 0.7f, 0.05f, Color.Lerp(Color.white, c, 0.4f));
                    break;
            }
        }

        void ImpactSparks(Vector3 at, int team, int kind, Vector3 dir = default)
        {
            var p2 = new Vector2(at.x, at.z);
            bool low = at.y - world.Map.HeightAt(p2) < 0.4f;
            bool water = low && world.Map.WaterDepth(p2) > 0.15f;
            // Soil throws few sparks (backlog 16): its own dust instead, below.
            bool soil = low && !water && !LegacyFireDebris;
            Color c = kind == 3 ? new Color(1f, 0.7f, 0.3f) : Color.Lerp(new Color(1f, 0.75f, 0.4f), TeamColor(team), 0.35f);
            for (int i = soil ? 4 : 0; i < 6; i++)
                Emit(sparks, at, Random.insideUnitSphere * 7f + Vector3.up * 2f, 0.18f, Random.Range(0.15f, 0.35f), c);
            Emit(glow, at, Vector3.zero, soil ? 0.6f : 0.9f, 0.08f, c);
            // Rounds striking the water ring it; the ground, a puff of dust.
            if (water)
            {
                AddRipple(new Vector3(at.x, world.Map.waterLevel + 0.03f, at.z), 1.8f, 1.2f, 0);
                for (int i = 0; i < 4; i++)
                    Emit(droplets, new Vector3(at.x, world.Map.waterLevel, at.z), Random.insideUnitSphere * 1.2f + Vector3.up * Random.Range(2f, 4f),
                         Random.Range(0.1f, 0.18f), Random.Range(0.4f, 0.6f), new Color(0.86f, 0.94f, 1f, 0.75f));
            }
            // A round in the ground: its own soil thrown up (trail, not the smoke 900 the fires need) and a mark.
            else if (soil) GroundPuff(at, dir);
            else if (low)
                Emit(smoke, at + Vector3.up * 0.2f, Vector3.up * Random.Range(0.6f, 1.2f), Random.Range(0.6f, 0.9f), Random.Range(0.5f, 0.8f),
                     new Color(0.5f, 0.45f, 0.38f, 0.35f), Random.Range(0f, 360f));
        }

        /// <summary>A small-arms round into the ground (backlog 16): a spurt of that ground's dust, a low puff that
        /// lingers, and a pock mark. Rationed with the marks on real time, so 8x costs what 1x does.</summary>
        void GroundPuff(Vector3 at, Vector3 dir)
        {
            var g = GroundAt(at);
            float gy = world.Map.HeightAt(new Vector2(at.x, at.z));
            var foot = new Vector3(at.x, gy, at.z);
            float thick = Mathf.Clamp(g.dustAmount + 0.35f, 0.5f, 1.3f);
            Vector3 way = new Vector3(dir.x, 0f, dir.z);
            Emit(trail, foot + Vector3.up * 0.15f, Vector3.up * Random.Range(2.4f, 3.4f) + way * 0.6f, Random.Range(0.4f, 0.6f), Random.Range(0.45f, 0.7f),
                 new Color(g.dust.r, g.dust.g, g.dust.b, 0.5f * thick), Random.Range(0f, 360f));
            Emit(trail, foot + Vector3.up * 0.1f, way * 0.8f + Vector3.up * 0.3f, Random.Range(0.7f, 1.0f), Random.Range(0.6f, 0.9f),
                 new Color(g.dust.r, g.dust.g, g.dust.b, 0.28f * thick), Random.Range(0f, 360f));
            LayPock(foot, g.clod);
        }

        // A round that missed everything ends its drawn line in the air (the simulation decides a shot only out to
        // 1.25x the gun's range). Drawn on, it comes down somewhere: the line carried on under gravity to the ground,
        // and its dust and mark shown there when it would arrive. View only; pooled, no new events.
        struct PendingMiss { public Vector3 at, dir; public float due; }
        const int MaxPendingMisses = 64;
        const float RoundSpeed = 260f;   // GameWorld.Tracer's
        readonly PendingMiss[] pendingMisses = new PendingMiss[MaxPendingMisses];
        int pendingMissCount;
        float missBank, missAt;
        readonly Dictionary<Projectile, Vector3> missFrom = new Dictionary<Projectile, Vector3>();
        readonly List<Projectile> missGone = new List<Projectile>();
        /// <summary>Missed rounds carried on to the ground and shown there (trials read it).</summary>
        public static int MissesCarried;

        void NoteMiss(Projectile p)
        {
            // Projectiles are pooled: a reused one is a new shot when it comes from somewhere else.
            if (missFrom.TryGetValue(p, out var from) && from == p.from) return;
            missFrom[p] = p.from;
            var map = world.Map;
            Vector3 d = p.aim - p.from;
            float dl = d.magnitude;
            if (dl < 1f) return;
            d /= dl;
            // Already at the ground (a machine gun's: GameWorld raises its own dust there).
            if (p.aim.y - map.HeightAt(new Vector2(p.aim.x, p.aim.z)) < 0.45f) return;
            const float Step = 3f, Reach = 150f;
            Vector3 prev = p.aim;
            for (float s = Step; s <= Reach; s += Step)
            {
                float t = s / RoundSpeed;
                var q = p.aim + d * s + Vector3.down * (4.9f * t * t);
                if (q.x < 0f || q.z < 0f || q.x > world.MapSize || q.z > world.MapSize) return;
                float gy = map.HeightAt(new Vector2(q.x, q.z));
                if (q.y > gy) { prev = q; continue; }
                // Between the last point above and this one.
                float gp = map.HeightAt(new Vector2(prev.x, prev.z));
                float k = Mathf.Clamp01((prev.y - gp) / Mathf.Max(1e-3f, (prev.y - gp) - (q.y - gy)));
                var hit = Vector3.Lerp(prev, q, k);
                if (pendingMissCount >= MaxPendingMisses) return;
                pendingMisses[pendingMissCount++] = new PendingMiss
                {
                    at = new Vector3(hit.x, map.HeightAt(new Vector2(hit.x, hit.z)), hit.z), dir = d,
                    due = Time.time + ((p.aim - p.pos).magnitude + s - Step * (1f - k)) / RoundSpeed
                };
                return;
            }
        }

        /// <summary>Shows the carried-on misses whose time has come; forgets shots no longer flying.</summary>
        void MissedRounds(float now)
        {
            for (int i = pendingMissCount - 1; i >= 0; i--)
            {
                if (pendingMisses[i].due > now) continue;
                var m = pendingMisses[i];
                pendingMisses[i] = pendingMisses[--pendingMissCount];
                if (LegacyFireDebris || !Seen(m.at)) continue;
                if (world.Map.WaterDepth(new Vector2(m.at.x, m.at.z)) > 0.15f) { AddRipple(new Vector3(m.at.x, world.Map.waterLevel + 0.03f, m.at.z), 1.3f, 0.9f, 0); continue; }
                if (!Take(ref missBank, ref missAt, 45f)) continue;
                MissesCarried++;
                GroundPuff(m.at, m.dir);
            }
            if (missFrom.Count > 0)
            {
                missGone.Clear();
                foreach (var kv in missFrom) if (!kv.Key.alive) missGone.Add(kv.Key);
                foreach (var gone in missGone) missFrom.Remove(gone);
            }
        }

        /// <summary>A missed round's mark: a small dark pit, 0.4-0.55 m so it is not sub-pixel at the RTS camera
        /// (finer, it would flicker), faded over 20 s and with camera distance when drawn.</summary>
        void LayPock(Vector3 foot, Color soil)
        {
            if (LegacyFireDebris) return;
            if (rig != null && new Vector2(foot.x - rig.Focus.x, foot.z - rig.Focus.y).sqrMagnitude > PockReach * PockReach) return;
            if (!Take(ref pockBank, ref pockAt, PocksPerSecond)) return;
            pocks[pockHead] = new Pock
            {
                pos = foot, rot = Random.Range(0f, 6.283f), size = Random.Range(0.4f, 0.55f), born = Time.time,
                frame = Random.Range(0, 4), shade = Mathf.Clamp01((soil.r + soil.g + soil.b) / 3f)
            };
            pockHead = (pockHead + 1) % MaxPocks;
            pockCount = Mathf.Min(pockCount + 1, MaxPocks);
            PocksLaid++;
        }

        void CrystalShatter(Vector3 at)
        {
            // The seam gives up its light: a burst of shards, and motes that hang in
            // the air a while before they fade.
            for (int i = 0; i < 24; i++)
                Emit(sparks, at, Random.insideUnitSphere * 8f + Vector3.up * 4f, 0.3f, Random.Range(0.4f, 1.0f), OreLight * 1.4f);
            for (int i = 0; i < 14; i++)
                Emit(glow, at + Random.insideUnitSphere * 1.2f + Vector3.up, Random.insideUnitSphere * 0.4f + Vector3.up * 0.3f,
                     Random.Range(0.2f, 0.35f), Random.Range(2.5f, 4f), Color.Lerp(OreLight, OreRim, Random.value * 0.5f) * 1.3f);
            Emit(glow, at, Vector3.zero, 5f, 0.6f, OreLight);
        }

        /// <summary>A round or blast strikes quenchstone (GameWorld.Ore): teal sparks off the facet, back the way the
        /// round came, a flicker of the light inside, and from a hard blow a few motes that hang.</summary>
        void OreSpark(Vector3 at, Vector3 dir, float hard)
        {
            Vector3 back = dir.sqrMagnitude > 1e-4f ? -dir.normalized : Vector3.up;
            int n = Mathf.Clamp(Mathf.RoundToInt(5f + 4f * hard), 5, 18);
            for (int i = 0; i < n; i++)
            {
                Vector3 v = back * Random.Range(2f, 6f) + Random.insideUnitSphere * 4f + Vector3.up * 2f;
                Emit(sparks, at, v, 0.16f, Random.Range(0.25f, 0.6f), Color.Lerp(OreLight, OrePale, Random.value * 0.6f) * 1.6f);
            }
            Emit(glow, at, Vector3.zero, 0.8f + 0.4f * Mathf.Min(hard, 3f), 0.12f, OreLight * 1.5f);
            if (hard >= 1.5f)
                for (int i = 0; i < 3; i++)
                    Emit(glow, at + Random.insideUnitSphere * 0.3f, Random.insideUnitSphere * 0.2f + Vector3.up * 0.3f,
                         Random.Range(0.15f, 0.25f), Random.Range(1.2f, 2f), Color.Lerp(OreLight, OreRim, Random.value * 0.4f));
        }

        static readonly Color OrePale = new Color(0.75f, 1f, 0.95f);

        /// <summary>An outcrop bursts: a teal flash that lights the ground round it, shards of glass thrown all round,
        /// glittering dust, motes that hang, and the air shoved out over the grass.</summary>
        void OreBurst(Vector3 at)
        {
            float gy = world.Map.HeightAt(new Vector2(at.x, at.z));
            Flash(at + Vector3.up * 0.5f, OreLight, 6f, 14f, 0.35f);
            Emit(glow, at, Vector3.zero, 6.5f * NightGain(0.4f), 0.14f, OrePale * 1.6f);
            Emit(glow, at, Vector3.zero, 4f * NightGain(0.5f), 0.55f, OreLight * 1.4f);
            Emit(glow, at + Vector3.up * 0.4f, Vector3.zero, 2.6f, 0.9f, OreRim * 0.9f);
            for (int i = 0; i < 44; i++)
            {
                Vector3 v = Random.insideUnitSphere * 11f;
                v.y = Mathf.Abs(v.y) * 0.8f + Random.Range(2f, 6f);
                Emit(sparks, at, v, Random.Range(0.18f, 0.3f), Random.Range(0.4f, 1.2f), Color.Lerp(OreLight, OrePale, Random.value * 0.7f) * 1.8f);
            }
            if (debris != null)
                for (int i = 0; i < 22; i++)
                {
                    Vector3 v = Random.insideUnitSphere * 7f;
                    v.y = Mathf.Abs(v.y) + Random.Range(3f, 8f);
                    // Dark teal glass: the debris material's grey tinted.
                    float g = Random.Range(0.25f, 0.45f);
                    debris.Emit(new ParticleSystem.EmitParams
                    {
                        position = at + Random.insideUnitSphere * 0.5f,
                        velocity = v,
                        startSize = Random.Range(0.06f, 0.2f),
                        startLifetime = Random.Range(2f, 3.5f),
                        startColor = new Color(g * 0.35f, g * 1.4f, g * 1.3f),
                        rotation3D = new Vector3(Random.Range(0f, 360f), Random.Range(0f, 360f), Random.Range(0f, 360f)),
                        applyShapeToPosition = false
                    }, 1);
                }
            // Glass dust, pale and faintly teal, rolling out low.
            for (int i = 0; i < 10; i++)
            {
                float a = (i + Random.value * 0.5f) / 10f * Mathf.PI * 2f;
                Vector3 d = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
                Emit(trail, new Vector3(at.x, gy + 0.4f, at.z) + d * 0.6f, d * Random.Range(2.5f, 4.5f) + Vector3.up * Random.Range(0.5f, 1.4f),
                     Random.Range(2.2f, 3.2f), Random.Range(1.4f, 2.2f), new Color(0.6f, 0.68f, 0.66f, 0.38f), Random.Range(0f, 360f));
            }
            for (int i = 0; i < 16; i++)
                Emit(glow, at + Random.insideUnitSphere * 1.6f + Vector3.up * 0.6f, Random.insideUnitSphere * 0.5f + Vector3.up * 0.35f,
                     Random.Range(0.18f, 0.32f), Random.Range(2.5f, 4.5f), Color.Lerp(OreLight, OreRim, Random.value * 0.5f) * 1.3f);
            PressureWave(at, 0.8f, 26f, Vector3.up, 0f);
            if (rig != null && rig.cam != null)
                rig.Shake(Mathf.Clamp01(1.2f - Vector3.Distance(rig.cam.transform.position, at) / 140f) * 0.14f);
        }

        /// <summary>A Mauler driving through a boulder: no fire, just broken rock
        /// thrown forward and a cloud of dust, leaving a crater.</summary>
        void RockSmash(Vector3 at, float radius, Vector3 forward)
        {
            float t = Time.time;
            if (debris != null)
                for (int i = 0; i < 26; i++)
                {
                    Vector3 v = Random.insideUnitSphere * 5f + forward * 3.5f;
                    v.y = Mathf.Abs(v.y) + Random.Range(2.5f, 6f);
                    float g = Random.Range(0.32f, 0.5f);
                    debris.Emit(new ParticleSystem.EmitParams
                    {
                        position = at + Random.insideUnitSphere * radius * 0.6f,
                        velocity = v,
                        startSize = Random.Range(0.15f, 0.45f) * radius,
                        startLifetime = Random.Range(2.5f, 4f),
                        startColor = new Color(g, g * 0.95f, g * 0.9f),
                        rotation3D = new Vector3(Random.Range(0f, 360f), Random.Range(0f, 360f), Random.Range(0f, 360f)),
                        applyShapeToPosition = false
                    }, 1);
                }
            for (int i = 0; i < 14; i++)
            {
                float a = (i + Random.value * 0.5f) / 14f * Mathf.PI * 2f;
                Vector3 dir = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
                Emit(trail, at + dir * radius * 0.6f, dir * Random.Range(2.5f, 4.5f) + Vector3.up * Random.Range(0.6f, 1.6f),
                     Random.Range(2.4f, 3.4f) * radius, Random.Range(1.4f, 2.2f), new Color(0.58f, 0.52f, 0.44f, 0.42f), Random.Range(0f, 360f));
            }
            Vector3 ground = new Vector3(at.x, world.Map.HeightAt(new Vector2(at.x, at.z)), at.z);
            if (scorchList.Count >= 96) scorchList.RemoveAt(0);
            scorchList.Add(new Scorch { pos = ground, rot = Random.Range(0f, 6.283f), size = radius * 1.6f, born = t, frame = Random.Range(0, 4) });
            if (rig != null && rig.cam != null)
                rig.Shake(Mathf.Clamp01(1.2f - Vector3.Distance(rig.cam.transform.position, at) / 140f) * 0.12f);
        }

        /// <summary>How much air a thing displaces as it goes up, against a shell's.
        /// It follows what GameWorld.Kill actually blasts with: a wrecked hull throws
        /// a wall of it over the ground, a rifleman throws none.</summary>
        static bool IsInfantry(UnitType t) { var d = Defs.Get(t); return d != null && d.upgradeClass == UnitClass.Infantry; }
        static bool IsCreature(UnitType t) { var d = Defs.Get(t); return d != null && d.organic; }

        static float PressureOf(UnitType t) => t switch
        {
            UnitType.Mauler or UnitType.Lancer or UnitType.Aegis or UnitType.Hauler or UnitType.Ironclad => 1.1f,
            UnitType.Kestrel or UnitType.Swift => 0.5f,
            UnitType.Skimmer => 0.6f,
            UnitType.Worker => 0.5f,
            _ => 0f
        };

        void Explosion(Vector3 at, float scale, bool structure, bool secondary = false, float pressure = 1f)
        {
            float t = Time.time;
            float root = Mathf.Sqrt(scale);
            float gy = world.Map.HeightAt(new Vector2(at.x, at.z));
            bool grounded = at.y - gy < 3.5f * scale;
            // Over water, the ground burst is a burst of water instead.
            bool inWater = grounded && world.Map.WaterDepth(new Vector2(at.x, at.z)) > 0.25f;
            if (inWater)
            {
                WaterBurst(at, scale);
                grounded = false;
            }

            // 1. The flash: a white-hot core for a tenth of a second.
            // By night the fireball's halo spreads wider over the dark (by day as before).
            Emit(glow, at + Vector3.up * 0.6f * scale, Vector3.zero, 6.5f * scale * NightGain(0.4f), 0.12f, new Color(1f, 0.9f, 0.7f));
            Emit(glow, at + Vector3.up * scale, Vector3.zero, 9f * scale * NightGain(0.5f), 0.3f * NightGain(0.6f), new Color(1f, 0.5f, 0.18f));

            // 2. The fireball. With the simulated sheet: one burst (two for a building)
            // standing on the ground, playing from the flash through the rolling
            // fireball into the smoke it leaves -- upright, never spun, or the column
            // would lean. The sheet's smoke is its own, so fewer billows are added below.
            if (flipbooks)
            {
                int bursts = structure && !secondary ? 2 : 1;
                for (int i = 0; i < bursts; i++)
                {
                    float cell = (structure ? 7f : 5.5f) * scale * Random.Range(0.9f, 1.12f) * (i == 0 ? 1f : 0.75f);
                    Vector3 off = i == 0 ? Vector3.zero : new Vector3(Random.Range(-1f, 1f), 0f, Random.Range(-1f, 1f)) * scale * 1.2f;
                    Vector3 foot = grounded ? new Vector3(at.x, gy, at.z) : at - Vector3.up * cell * 0.2f;
                    var centre = foot + off + Vector3.up * cell * (0.5f - BlastGround);
                    float life = Random.Range(1.5f, 1.8f) * root * (structure ? 1.25f : 1f);
                    if (i == 0) Emit(blast, centre, Vector3.up * 0.3f * root, cell, life, Color.white, Random.Range(-6f, 6f));
                    else EmitLater(Random.Range(0.12f, 0.3f), 6, centre, Vector3.up * 0.3f * root, cell, life, Color.white, Random.Range(-6f, 6f));
                }
            }
            // Without it, several puffs of the photographed sheet of different sizes and
            // rotations billowing up and out.
            int puffs = flipbooks ? 0 : structure ? (secondary ? 3 : 7) : 4;
            for (int i = 0; i < puffs; i++)
            {
                Vector3 off = i == 0 ? Vector3.zero : Random.insideUnitSphere * scale * (structure ? 1.3f : 0.8f);
                off.y = Mathf.Abs(off.y) * 0.6f;
                Vector3 vel = Vector3.up * Random.Range(1.0f, 2.2f) * root + new Vector3(off.x, 0f, off.z) * 0.8f;
                float size = Random.Range(2.4f, 3.6f) * scale * (i == 0 ? 1.2f : 0.85f);
                Color tint = Color.Lerp(new Color(1f, 0.86f, 0.7f), new Color(1f, 0.7f, 0.5f), Random.value);
                if (i < 2) Emit(fire, at + off + Vector3.up * 0.5f * scale, vel, size, Random.Range(0.75f, 1.0f) * root, tint, Random.Range(0f, 360f));
                else EmitLater(Random.Range(0.03f, 0.12f), 0, at + off + Vector3.up * 0.5f * scale, vel, size, Random.Range(0.7f, 0.95f) * root, tint, Random.Range(0f, 360f));
            }

            // 3. Smoke: dark billows already full-sized while the fire burns (the
            // still frame), then a column from the animated sheet that takes over
            // as the fire dies, rising and spreading for seconds.
            int billows = flipbooks ? (structure ? (secondary ? 1 : 3) : 1) : structure ? (secondary ? 3 : 7) : 4;
            for (int i = 0; i < billows; i++)
            {
                // Grey, not near-black: dark smoke over a sunlit landscape still
                // reads grey, and a colour this dark came out as a hole in the scene.
                float shade = Random.Range(0.30f, 0.42f);
                EmitLater(Random.Range(0.02f, 0.12f), 5, at + Random.insideUnitSphere * scale * 0.8f + Vector3.up * scale * 0.6f,
                          new Vector3(Random.Range(-0.8f, 0.8f), Random.Range(1.4f, 2.6f) * root, Random.Range(-0.8f, 0.8f)),
                          Random.Range(3.6f, 5.2f) * scale, Random.Range(2.4f, 3.6f) * root, new Color(shade, shade * 0.95f, shade * 0.9f, 0.88f),
                          Random.Range(0f, 360f));
            }
            int plumes = structure ? (secondary ? 3 : 7) : (scale > 1.2f ? 4 : 3);
            for (int i = 0; i < plumes; i++)
            {
                float shade = Random.Range(0.38f, 0.50f);
                EmitLater(Random.Range(0.08f, 0.3f), 1, at + Random.insideUnitSphere * scale * 0.7f + Vector3.up * scale * 0.8f,
                          new Vector3(Random.Range(-0.6f, 0.6f), Random.Range(1.6f, 3.0f) * root, Random.Range(-0.6f, 0.6f)),
                          Random.Range(3.2f, 5f) * scale, Random.Range(3.0f, 4.6f) * root, new Color(shade, shade * 0.96f, shade * 0.92f, 0.80f),
                          Random.Range(0f, 360f));
            }

            // 4. Sparks: short, hot and quick to die, rather than long sticks.
            int nSparks = Mathf.RoundToInt(10 * scale);
            for (int i = 0; i < nSparks; i++)
            {
                Vector3 v = Random.insideUnitSphere * 12f * root;
                v.y = Mathf.Abs(v.y) + 4f;
                Emit(sparks, at, v, 0.22f * root, Random.Range(0.25f, 0.6f), new Color(1f, Random.Range(0.6f, 0.8f), 0.3f));
            }

            // 5. Debris: small, dark, charred chunks thrown out on arcs, the hot ones
            // trailing fire, bouncing off the terrain and settling.
            // Backlog 20: on the heavy system (a stronger pull, dead bounces, spin only while moving), the
            // larger pieces thrown lower and slower than the splinters.
            bool heavyBits = !LegacyFireDebris && heavyDebris != null;
            var chunks = heavyBits ? heavyDebris : debris;
            if (chunks != null)
            {
                int n = structure ? (secondary ? 8 : 30) : Mathf.RoundToInt(8f * scale);
                float sz = root * (structure ? 1.3f : 1f);
                for (int i = 0; i < n; i++)
                {
                    Vector3 v = Random.insideUnitSphere * 8f * scale;
                    v.y = Mathf.Abs(v.y) * 1.3f + Random.Range(4f, 10f) * root;
                    float bit = Random.Range(0.05f, 0.17f);
                    if (heavyBits) v *= Mathf.Lerp(1.2f, 0.75f, Mathf.InverseLerp(0.05f, 0.17f, bit));
                    float g = Random.Range(0.3f, 0.65f);
                    chunks.Emit(new ParticleSystem.EmitParams
                    {
                        position = at + Random.insideUnitSphere * 0.6f * scale + Vector3.up * 0.4f,
                        velocity = v,
                        startSize = bit * sz,
                        startLifetime = Random.Range(2.5f, 4.5f),
                        startColor = new Color(g, g * 0.97f, g * 0.95f),
                        rotation3D = new Vector3(Random.Range(0f, 360f), Random.Range(0f, 360f), Random.Range(0f, 360f)),
                        applyShapeToPosition = false
                    }, 1);
                }
            }

            // Embers drift up out of the fireball.
            int nEmbers = Mathf.RoundToInt((structure ? 26 : 8) * scale);
            for (int i = 0; i < nEmbers; i++)
                Emit(embers, at + Random.insideUnitSphere * scale + Vector3.up * 0.5f * scale,
                     Random.insideUnitSphere * 2.5f + Vector3.up * Random.Range(1.5f, 4f),
                     Random.Range(0.08f, 0.18f), Random.Range(1.4f, 2.8f), new Color(1f, Random.Range(0.45f, 0.7f), 0.2f));

            if (grounded)
            {
                Vector3 ground = new Vector3(at.x, gy, at.z);
                // 6. A ground burst throws a fountain of earth: dark clods on arcs
                // and a brown spray column that slows and hangs.
                if (chunks != null)
                    for (int i = 0; i < Mathf.RoundToInt(12 * scale); i++)
                    {
                        Vector3 v = Random.insideUnitSphere * 4f * root;
                        v.y = Random.Range(6f, 13f) * root * (heavyBits ? 1.1f : 1f);
                        // Tinted by the debris material's grey, so these read as soil.
                        float g = Random.Range(0.6f, 0.95f);
                        chunks.Emit(new ParticleSystem.EmitParams
                        {
                            position = ground + Random.insideUnitSphere * 0.5f * scale + Vector3.up * 0.2f,
                            velocity = v,
                            startSize = Random.Range(0.05f, 0.13f) * root,
                            startLifetime = Random.Range(1.8f, 3f),
                            startColor = new Color(g * 1.15f, g * 0.95f, g * 0.75f),
                            rotation3D = new Vector3(Random.Range(0f, 360f), Random.Range(0f, 360f), Random.Range(0f, 360f)),
                            applyShapeToPosition = false
                        }, 1);
                    }
                for (int i = 0; i < (structure ? 8 : 5); i++)
                    Emit(trail, ground + Random.insideUnitSphere * 0.6f * scale + Vector3.up * 0.3f,
                         new Vector3(Random.Range(-1.5f, 1.5f), Random.Range(6f, 12f) * root, Random.Range(-1.5f, 1.5f)),
                         Random.Range(2.2f, 3.2f) * scale, Random.Range(1.1f, 1.7f), new Color(0.50f, 0.43f, 0.34f, 0.55f), Random.Range(0f, 360f));

                // 7. A ring of dust rolling out over the ground behind a shockwave.
                int nDust = structure ? 18 : 11;
                for (int i = 0; i < nDust; i++)
                {
                    float a = (i + Random.value * 0.5f) / nDust * Mathf.PI * 2f;
                    Vector3 dir = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
                    Emit(trail, ground + dir * 0.8f * scale + Vector3.up * 0.4f,
                         dir * Random.Range(6f, 10f) * root + Vector3.up * 0.4f,
                         Random.Range(2.4f, 3.4f) * scale, Random.Range(1.3f, 2.1f), new Color(0.54f, 0.47f, 0.39f, 0.40f), Random.Range(0f, 360f));
                }
                if (scorchList.Count >= 96) scorchList.RemoveAt(0);
                scorchList.Add(new Scorch
                {
                    pos = ground, rot = Random.Range(0f, 6.283f),
                    size = (structure ? 3.2f : 2.1f) * scale, born = t, frame = Random.Range(0, 4)
                });
            }
            Flash(at + Vector3.up * 2f, new Color(1f, 0.55f, 0.22f), 9f * scale, 10f * scale, 0.4f);
            // By night the fireball's glow hangs on over the ground it lit, deep orange, a second and more.
            if (nightK > 0.05f) Flash(at + Vector3.up * 1.2f, new Color(1f, 0.38f, 0.1f), 3.2f * scale * nightK, 15f * Mathf.Sqrt(scale), 1.1f);

            // The blast shoves what is lying loose: wrecks (a rifleman's body is thrown,
            // a tank's hull only rocks) and a building's chunks still tumbling.
            float reach = (structure ? 9f : 6f) * root;
            UnitWreck.Blast(at, reach, (secondary ? 3f : 5.5f) * root);
            DebrisBurst.Blast(at, reach, (secondary ? 3f : 5f) * root);

            // The air it displaces, racing out over the ground: the grass is laid
            // flat away from it and stands up again behind, and it strips the crowns
            // it passes through. A secondary in a chain gets a weaker one, or a
            // dying structure would beat the same wood flat four times over.
            if (pressure > 0.01f)
                PressureWave(at, (secondary ? 0.45f : 1.05f) * root * pressure,
                             (structure ? 44f : 30f) * root * Mathf.Clamp(pressure, 0.5f, 1.2f), Vector3.zero, 0f);

            if (rig != null && rig.cam != null)
            {
                float d = Vector3.Distance(rig.cam.transform.position, at);
                rig.Shake(Mathf.Clamp01(1.2f - d / 140f) * 0.25f * scale * (secondary ? 0.5f : 1f));
            }

            // Structures come apart in a short chain of secondary blasts.
            if (structure && !secondary)
                for (int i = 0; i < 3; i++)
                {
                    Vector3 off = Random.insideUnitSphere * scale * 1.6f;
                    off.y = Mathf.Abs(off.y) + 0.5f;
                    blasts.Add(new Blast { t = t + Random.Range(0.18f, 1.1f), pos = at + off, scale = scale * Random.Range(0.45f, 0.65f) });
                }
        }

        // ------------------------------------------------------------ water
        void AddRipple(Vector3 at, float size, float life, int kind) => AddRipple(at, size, life, kind, default);

        void AddRipple(Vector3 at, float size, float life, int kind, Color color)
        {
            if (rippleList.Count >= 400) rippleList.RemoveAt(0);
            rippleList.Add(new Ripple { pos = at, size = size, life = life, kind = kind, born = Time.time, seed = Random.value, color = color });
        }

        /// <summary>A body breaking the surface: rings racing out, foam, a burst of
        /// drops and a little mist. <paramref name="size"/> is about the body's radius.</summary>
        void Splash(Vector3 at, float size, Vector3 push)
        {
            float w = world.Map.waterLevel + 0.03f;
            Vector3 s = new Vector3(at.x, w, at.z);
            AddRipple(s, size * 3.2f, 1.1f, 0);
            AddRipple(s, size * 5.5f, 1.8f, 0);
            AddRipple(s, size * 2.6f, 2.4f, 1);
            int drops = Mathf.RoundToInt(10 + size * 10);
            for (int i = 0; i < drops; i++)
            {
                Vector3 v = Random.insideUnitSphere * 2.2f * size + push * 0.6f;
                v.y = Random.Range(2.5f, 5.5f) * Mathf.Sqrt(size);
                Emit(droplets, s + Random.insideUnitSphere * size * 0.5f + Vector3.up * 0.1f, v,
                     Random.Range(0.14f, 0.3f), Random.Range(0.6f, 1.0f), new Color(0.86f, 0.94f, 1f, 0.8f));
            }
            for (int i = 0; i < 3; i++)
                Emit(trail, s + Random.insideUnitSphere * size * 0.6f + Vector3.up * 0.3f,
                     Random.insideUnitSphere * 0.8f + Vector3.up * 0.8f + push * 0.3f, Random.Range(1.2f, 2f) * size,
                     Random.Range(0.8f, 1.3f), new Color(0.88f, 0.93f, 0.95f, 0.35f), Random.Range(0f, 360f));
        }

        /// <summary>A shell bursting in the water: a white column and a spreading ring
        /// instead of a fountain of earth.</summary>
        void WaterBurst(Vector3 at, float scale)
        {
            float w = world.Map.waterLevel + 0.03f;
            Vector3 s = new Vector3(at.x, w, at.z);
            float root = Mathf.Sqrt(scale);
            AddRipple(s, 9f * scale, 1.6f, 0);
            AddRipple(s, 16f * scale, 2.6f, 0);
            AddRipple(s, 6f * scale, 3.5f, 1);
            for (int i = 0; i < Mathf.RoundToInt(40 * scale); i++)
            {
                Vector3 v = Random.insideUnitSphere * 2.5f * root;
                v.y = Random.Range(7f, 15f) * root;
                Emit(droplets, s + Random.insideUnitSphere * 0.6f * scale, v, Random.Range(0.2f, 0.45f), Random.Range(0.9f, 1.6f),
                     new Color(0.9f, 0.96f, 1f, 0.85f));
            }
            for (int i = 0; i < 7; i++)
                Emit(trail, s + Random.insideUnitSphere * 0.7f * scale + Vector3.up * 0.5f,
                     new Vector3(Random.Range(-1f, 1f), Random.Range(5f, 10f) * root, Random.Range(-1f, 1f)),
                     Random.Range(2f, 3f) * scale, Random.Range(1.2f, 1.9f), new Color(0.9f, 0.94f, 0.96f, 0.55f), Random.Range(0f, 360f));
        }

        /// <summary>Wakes behind units moving through water, and a splash where one goes
        /// in or comes out.</summary>
        void WaterEffects(float dt)
        {
            var map = world.Map;
            float level = map.waterLevel;
            foreach (var u in world.units)
            {
                if (u == null || u.dying || !u.def.IsMobile) continue;
                float depth = map.WaterDepth(u.pos);
                bool skimmer = u.Type == UnitType.Skimmer;
                bool wet = depth > (skimmer ? 0.05f : 0.18f);
                bool had = waterState.TryGetValue(u.id, out var st);
                if (!had) st = (wet, u.pos);
                bool seen = u.visibleToPlayer || MatchSettings.spectate;
                Vector3 vel = u.agent != null && u.agent.enabled ? u.agent.velocity : Vector3.zero;
                float speed = new Vector2(vel.x, vel.z).magnitude;
                float r = u.def.radius;

                if (had && wet != st.wet && seen && speed > 0.8f)
                    Splash(new Vector3(u.pos.x, level, u.pos.y), r * (skimmer ? 0.8f : 1f), vel.normalized * Mathf.Min(speed, 6f));

                if (wet && seen && speed > 0.6f)
                {
                    float spacing = skimmer ? 1.6f : Mathf.Max(0.7f, r * 0.9f);
                    if ((u.pos - st.last).sqrMagnitude > spacing * spacing)
                    {
                        st.last = u.pos;
                        Vector3 at = new Vector3(u.pos.x, level + 0.03f, u.pos.y);
                        // Deeper wading pushes a bigger bow wave.
                        float bulk = Mathf.Lerp(0.8f, 1.25f, Mathf.Clamp01(depth / 0.9f));
                        AddRipple(at, r * (skimmer ? 3.4f : 2.6f) * bulk, skimmer ? 2.4f : 2.0f, 0);
                        AddRipple(at - vel.normalized * r * 0.5f, r * (skimmer ? 2.4f : 1.8f), skimmer ? 1.6f : 2.2f, 1);
                        if (Random.value < 0.6f)
                            Emit(droplets, at + Random.insideUnitSphere * r * 0.6f + vel.normalized * r * 0.7f,
                                 vel * 0.4f + Vector3.up * Random.Range(1.5f, 3f) + Random.insideUnitSphere,
                                 Random.Range(0.1f, 0.2f), Random.Range(0.4f, 0.7f), new Color(0.86f, 0.94f, 1f, 0.7f));
                    }
                }
                else if (!wet) st.last = u.pos;
                st.wet = wet;
                waterState[u.id] = st;
            }
            if (Time.frameCount % 150 == 0 && waterState.Count > 0)
            {
                waterGone.Clear();
                foreach (var id in waterState.Keys)
                {
                    bool alive = false;
                    foreach (var u in world.units) if (u != null && !u.dying && u.id == id) { alive = true; break; }
                    if (!alive) waterGone.Add(id);
                }
                foreach (var id in waterGone) waterState.Remove(id);
            }
        }

        void Flash(Vector3 at, Color color, float intensity, float range, float life)
        {
            // By night a flash is brighter, reaches further and dies slower (by day all three gains are 1).
            intensity *= NightGain(1.4f);
            range *= NightGain(0.6f);
            life *= NightGain(0.8f);
            int slot = -1, n = FlashesNow;
            float weakest = float.MaxValue, now = Time.time;
            for (int i = 0; i < n; i++)
            {
                if (!flashes[i].light.enabled) { slot = i; break; }
                if (nightK <= 0.05f)
                {
                    // By day the oldest goes, as before.
                    if (flashes[i].t < weakest) { weakest = flashes[i].t; slot = i; }
                    continue;
                }
                // By night the weakest left goes, and only for a stronger one: a rifle's flash never puts out a blast's.
                float k = Mathf.Clamp01((now - flashes[i].t) / Mathf.Max(0.01f, flashes[i].life));
                float left = flashes[i].intensity * (1f - k) * (1f - k) * flashes[i].light.range;
                if (left < weakest) { weakest = left; slot = i; }
            }
            if (slot < 0) return;
            if (nightK > 0.05f && flashes[slot].light.enabled && weakest > intensity * range) return;
            ref var f = ref flashes[slot];
            f.t = Time.time;
            f.life = life;
            f.intensity = intensity;
            f.light.transform.position = at;
            f.light.color = color;
            f.light.range = range;
            f.light.intensity = intensity;
            f.light.enabled = true;
        }

        // ------------------------------------------------------------ per frame
        void LateUpdate()
        {
            if (world == null || !world.running)
            {
                // A match that ends mid-blast must not leave the field bent over, nor
                // the ground wet and the sky dimmed by a shower.
                if (gusts.Count > 0) { gusts.Clear(); UploadGusts(Time.time); }
                ClearWeather();
                ClearNight();
                ClearCelebrantViews();
                if (tacStrength > 0f || tacTagged.Count > 0) EndTactical();
                return;
            }
            float now = Time.time;
            float dt = Time.deltaTime;
            CelebrantViews(dt);   // FXDirector.Celebrants (before the night, which reads their lamps)
            TacticalTick();       // FXDirector.Tactical (after the celebrants' views are placed)

            for (int i = 0; i < flashes.Length; i++)
            {
                ref var f = ref flashes[i];
                if (!f.light.enabled) continue;
                float k = (now - f.t) / Mathf.Max(0.01f, f.life);
                if (k >= 1f) { f.light.enabled = false; continue; }
                f.light.intensity = f.intensity * (1f - k) * (1f - k);
            }

            for (int i = blasts.Count - 1; i >= 0; i--)
            {
                if (now < blasts[i].t) continue;
                var b = blasts[i];
                blasts.RemoveAt(i);
                Explosion(b.pos, b.scale, true, secondary: true);
            }

            for (int i = delayed.Count - 1; i >= 0; i--)
            {
                var d = delayed[i];
                if (now < d.at) continue;
                delayed.RemoveAt(i);
                Emit(SystemAt(d.system), d.pos, d.vel, d.size, d.life, d.color, d.rotation);
            }
            for (int i = flares.Count - 1; i >= 0; i--)
                if (now - flares[i].born > flares[i].life) flares.RemoveAt(i);

            AmbientEffects(dt);
            LayTracks(now);
            DrawOverlays(now);
            PressureSweep(now);
            UploadGusts(now);
        }

        // ------------------------------------------------------------ the Mauler
        /// <summary>How long the gun goes on smoking after a shot.</summary>
        const float BarrelSmokeTime = 2.6f;

        /// <summary>The weight of the thing: what a Mauler's engine and tracks leave
        /// behind it, and the smoke that hangs at the muzzle once it has fired.
        /// Only the ones near the view -- a dozen tanks all smoking would spend the
        /// smoke budget between them, and none of it would be seen.
        ///
        /// Hull geometry is the model's (Tools/blender/build_models.py): the stacks
        /// stand 0.62 m either side of the centre line on the stern wall, mouths at 1.56 m, the track
        /// runs 1.30 m out, and the muzzle is where GameWorld.Fire puts it.</summary>
        /// <summary>A rifleman going down: sparks off his armour where the round struck and,
        /// as he lands, a puff of dust. Not a fireball -- that hid the fall, which is
        /// the death now (UnitWreck).</summary>
        void TrooperDown(GameEvent e)
        {
            Vector3 k = e.dir.sqrMagnitude > 1e-4f ? e.dir.normalized : Vector3.zero;
            for (int i = 0; i < 9; i++)
            {
                Vector3 v = Random.insideUnitSphere * 2.6f + k * 2.2f;
                v.y = Mathf.Abs(v.y) + 1.2f;
                Emit(sparks, e.pos, v, 0.16f, Random.Range(0.15f, 0.35f), new Color(1f, Random.Range(0.62f, 0.82f), 0.38f));
            }
            Emit(glow, e.pos, Vector3.zero, 2.2f, 0.1f, new Color(1f, 0.72f, 0.42f));
            Vector3 g = world.Map.Ground(new Vector2(e.pos.x + k.x, e.pos.z + k.z));
            for (int i = 0; i < 3; i++)
                EmitLater(Random.Range(0.4f, 0.65f), 5, g + Random.insideUnitSphere * 0.5f + Vector3.up * 0.25f,
                          Random.insideUnitSphere * 0.6f + Vector3.up * 0.3f + k * 0.4f, Random.Range(1.1f, 1.7f), Random.Range(1.0f, 1.6f),
                          new Color(0.55f, 0.50f, 0.42f, 0.38f), Random.Range(0f, 360f));
        }

        /// <summary>Wrecks (UnitWreck) burning where they came to rest: flames off the hull
        /// and a column of smoke leaning downwind while the fire lasts, fading with it;
        /// and a Skimmer sliding on its belly throws up dust, or spray on the water.</summary>
        // The burning wrecks' lights this frame, hottest kept (night only; WreckLight fills, WreckLightsDone shows).
        readonly Vector4[] wreckLit = new Vector4[3];
        int wreckLitCount;

        void WreckLight(Vector3 at, float heat)
        {
            int slot = wreckLitCount < wreckLit.Length ? wreckLitCount++ : -1;
            if (slot < 0)
            {
                float low = float.MaxValue;
                for (int i = 0; i < wreckLit.Length; i++) if (wreckLit[i].w < low) { low = wreckLit[i].w; slot = i; }
                if (low >= heat) return;
            }
            wreckLit[slot] = new Vector4(at.x, at.y, at.z, heat);
        }

        void WreckLightsDone()
        {
            for (int i = 0; i < wreckLights.Length; i++)
            {
                var l = wreckLights[i];
                if (i >= wreckLitCount) { l.enabled = false; continue; }
                var w = wreckLit[i];
                float flicker = 0.75f + 0.25f * Mathf.PerlinNoise(Time.time * 7f, i * 0.71f);
                l.transform.position = new Vector3(w.x, w.y + 1.4f, w.z);
                l.intensity = 16f * Mathf.Clamp01(w.w) * flicker * nightK;
                l.range = 12f + 6f * Mathf.Clamp01(w.w);
                l.enabled = true;
            }
            wreckLitCount = 0;
        }

        void Wrecks(float dt, Vector3 camFocus, Vector3 wind)
        {
            int burning = 0;
            float water = world.Map.waterLevel;
            foreach (var w in UnitWreck.Active)
            {
                if (w == null) continue;
                Vector3 at = w.FirePoint;
                if (new Vector2(at.x - camFocus.x, at.z - camFocus.z).sqrMagnitude > 150f * 150f || !Seen(at)) continue;

                if (w.Skid > 1.2f && Random.value < dt * 26f * Mathf.Min(1f, w.Skid / 5f))
                {
                    var sp = w.SkidPoint;
                    bool wet = world.Map.WaterDepth(new Vector2(sp.x, sp.z)) > 0.05f;
                    Emit(trail, sp + Random.insideUnitSphere * 0.5f + Vector3.up * 0.2f,
                         Random.insideUnitSphere * 1.2f + Vector3.up * Random.Range(0.5f, 1.4f), Random.Range(1.2f, 2.0f), Random.Range(1.2f, 2.0f),
                         wet ? new Color(0.86f, 0.92f, 0.94f, 0.3f) : new Color(0.62f, 0.56f, 0.46f, 0.4f), Random.Range(0f, 360f));
                }

                float heat = w.Heat;
                if (heat <= 0.02f || at.y < water || burning >= 14) continue;
                burning++;
                float size = Mathf.Clamp(w.Size, 0.7f, 2.2f);
                if (nightK > 0.05f && heat > 0.15f) WreckLight(at, heat * Mathf.Sqrt(size));
                for (int n = Mathf.FloorToInt(heat * (5f + 4f * size) * dt + Random.value); n > 0; n--)
                {
                    var off = Random.insideUnitCircle * size * 0.55f;
                    float fw = Random.Range(0.8f, 1.35f) * Mathf.Lerp(0.5f, 1f, heat) * Mathf.Sqrt(size), fh = fw * Random.Range(1.5f, 2.1f);
                    EmitFlame(flames, at + new Vector3(off.x, fh * 0.3f, off.y),
                              Vector3.up * Random.Range(0.6f, 1.3f) + wind * 0.3f + Random.insideUnitSphere * 0.15f,
                              fw, fh, Random.Range(0.45f, 0.75f), Color.white);
                }
                if (Random.value < dt * (1.5f + heat * 5f))
                {
                    float shade = Random.Range(0.28f, 0.36f);
                    Emit(smoke, at + Vector3.up * 0.9f + Random.insideUnitSphere * 0.3f,
                         Vector3.up * Random.Range(1.8f, 2.8f) + wind * Random.Range(0.8f, 1.3f) + Random.insideUnitSphere * 0.3f,
                         Random.Range(2.2f, 3.2f) * Mathf.Sqrt(size), Random.Range(3.5f, 5f), new Color(shade, shade * 0.97f, shade * 0.93f, 0.4f + 0.3f * heat),
                         Random.Range(0f, 360f));
                }
                if (Random.value < dt * heat * 3f)
                    Emit(embers, at + Vector3.up * 0.4f, Random.insideUnitSphere * 0.8f + Vector3.up * Random.Range(1.5f, 3f) + wind * 0.8f,
                         Random.Range(0.08f, 0.15f), Random.Range(1f, 1.8f), new Color(1f, 0.6f, 0.25f));
                if (Random.value < dt * heat * 2.5f)
                    Emit(glow, at + Vector3.up * 0.8f, Vector3.up * 0.3f, Random.Range(3f, 4.5f) * size, Random.Range(0.35f, 0.6f), new Color(0.95f, 0.45f, 0.14f));
            }

            // A building's chunks trail smoke while they fly hot, the biggest a little
            // fire too, and shed embers.
            foreach (var d in DebrisBurst.Active)
            {
                if (d == null || d.Frozen || d.Bodies == null) continue;
                float heat = d.Heat;
                if (heat <= 0.05f) continue;
                foreach (var rb in d.Bodies)
                {
                    if (rb == null) continue;
                    Vector3 p = rb.worldCenterOfMass, v = rb.linearVelocity;
                    float speed = v.magnitude;
                    if (speed < 2.5f || new Vector2(p.x - camFocus.x, p.z - camFocus.z).sqrMagnitude > 150f * 150f) continue;
                    if (Random.value < dt * 22f * heat)
                    {
                        float shade = Random.Range(0.30f, 0.40f);
                        Emit(trail, p - v * 0.03f, v * 0.08f + Vector3.up * 0.4f, Random.Range(0.7f, 1.2f) * (0.6f + 0.4f * heat), Random.Range(0.9f, 1.5f),
                             new Color(shade, shade * 0.96f, shade * 0.92f, 0.55f * heat), Random.Range(0f, 360f));
                    }
                    if (rb.mass > 150f && Random.value < dt * 10f * heat * heat)
                        EmitFlame(flames, p + Vector3.up * 0.2f, v * 0.5f + Vector3.up, 0.9f, 1.3f, Random.Range(0.25f, 0.4f), Color.white);
                    if (Random.value < dt * 6f * heat)
                        Emit(embers, p, v * 0.3f + Random.insideUnitSphere * 1.2f, Random.Range(0.07f, 0.12f), Random.Range(0.6f, 1.2f), new Color(1f, 0.55f, 0.2f));
                }
            }
        }

        /// <summary>Something heavy came down hard (ContactRelay: a wreck, a building's
        /// chunk): dust thrown up round it and a few clods, a splash in the water.</summary>
        /// <summary>Hard landings reported so far (FxLook checks the relays are wired).</summary>
        public static int landings;

        public void Landed(Vector3 at, float speed, float size, float weight = 0f)
        {
            landings++;
            if (world == null || !world.running || !Seen(at)) return;
            if (rig != null && new Vector2(at.x - rig.Focus.x, at.z - rig.Focus.y).sqrMagnitude > 160f * 160f) return;
            float k = Mathf.Clamp01((speed - 2f) / 8f);
            size = Mathf.Clamp(size, 0.2f, 2.5f);
            if (world.Map.WaterDepth(new Vector2(at.x, at.z)) > 0.15f)
            {
                Splash(at, Mathf.Lerp(0.4f, 1.2f, k) * Mathf.Sqrt(size), Vector3.zero);
                return;
            }
            if (weight > 0f && !LegacyFireDebris) { HeavyLanding(at, k, size, weight); return; }
            int puffs = 2 + Mathf.RoundToInt(4f * k * Mathf.Sqrt(size));
            for (int i = 0; i < puffs; i++)
            {
                float a = (i + Random.value * 0.6f) / puffs * Mathf.PI * 2f;
                var dir = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
                Emit(trail, at + dir * size * 0.5f + Vector3.up * 0.15f,
                     dir * Random.Range(1.2f, 2.6f) * (0.5f + k) + Vector3.up * Random.Range(0.3f, 0.9f),
                     Random.Range(0.9f, 1.5f) * (0.6f + 0.6f * size), Random.Range(0.9f, 1.6f),
                     new Color(0.56f, 0.50f, 0.41f, 0.32f + 0.2f * k), Random.Range(0f, 360f));
            }
            if (debris != null)
                for (int i = 0; i < Mathf.RoundToInt(6f * k * size); i++)
                {
                    Vector3 v = Random.insideUnitSphere * 2.2f;
                    v.y = Random.Range(2f, 4.5f) * (0.5f + k);
                    float g = Random.Range(0.6f, 0.95f);
                    debris.Emit(new ParticleSystem.EmitParams
                    {
                        position = at + Vector3.up * 0.1f, velocity = v,
                        startSize = Random.Range(0.04f, 0.09f), startLifetime = Random.Range(1f, 1.8f),
                        startColor = new Color(g * 1.15f, g * 0.95f, g * 0.75f),
                        rotation3D = Random.insideUnitSphere * 180f, applyShapeToPosition = false
                    }, 1);
                }
        }

        /// <summary>A structure's chunk coming down hard (backlog 20): the ground's own dust thrown out low and
        /// wide from under it, clods of that ground, a dent where it struck, and for the heaviest a jolt.</summary>
        void HeavyLanding(Vector3 at, float k, float size, float weight)
        {
            var g = GroundAt(at);
            float gy = world.Map.HeightAt(new Vector2(at.x, at.z));
            var foot = new Vector3(at.x, gy, at.z);
            float w = Mathf.Clamp01(weight);
            float thick = Mathf.Clamp(g.dustAmount + 0.4f, 0.6f, 1.4f);
            int puffs = 3 + Mathf.RoundToInt(5f * k * Mathf.Sqrt(size) * w);
            for (int i = 0; i < puffs; i++)
            {
                float a = (i + Random.value * 0.6f) / puffs * Mathf.PI * 2f;
                var dir = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
                // Out low along the ground (a slab drives the air out from under it), not up.
                Emit(trail, foot + dir * size * 0.45f + Vector3.up * 0.2f,
                     dir * Random.Range(2.2f, 4.2f) * (0.5f + k) + Vector3.up * Random.Range(0.2f, 0.6f),
                     Random.Range(1.0f, 1.7f) * (0.6f + 0.7f * size), Random.Range(1.1f, 1.9f),
                     new Color(g.dust.r, g.dust.g, g.dust.b, (0.34f + 0.22f * k) * thick), Random.Range(0f, 360f));
            }
            Emit(trail, foot + Vector3.up * 0.4f, Vector3.up * Random.Range(1.2f, 2f) * (0.4f + k),
                 Random.Range(1.4f, 2f) * (0.6f + 0.5f * size), Random.Range(1.4f, 2.2f),
                 new Color(g.dust.r, g.dust.g, g.dust.b, 0.3f * thick), Random.Range(0f, 360f));
            if (heavyDebris != null)
                for (int i = 0; i < Mathf.RoundToInt((3f + 7f * k) * Mathf.Min(size, 1.5f) * g.clods); i++)
                {
                    Vector3 v = Random.insideUnitSphere * 2.6f;
                    v.y = Random.Range(2f, 4.5f) * (0.5f + k);
                    var c = g.clod * Random.Range(0.8f, 1.15f);
                    heavyDebris.Emit(new ParticleSystem.EmitParams
                    {
                        position = foot + Vector3.up * 0.15f, velocity = v,
                        startSize = Random.Range(0.05f, 0.11f), startLifetime = Random.Range(1.2f, 2f),
                        startColor = new Color(c.r, c.g, c.b, 1f), rotation3D = Random.insideUnitSphere * 180f, applyShapeToPosition = false
                    }, 1);
                }
            if (k > 0.35f && size > 0.4f)
                LayDent(foot, Mathf.Clamp(size * 0.8f, 0.5f, 1.6f), g.clod);
            if (w > 0.7f && k > 0.6f && rig != null && rig.cam != null)
                rig.Shake(Mathf.Clamp01(1.2f - Vector3.Distance(rig.cam.transform.position, at) / 120f) * 0.05f * w);
        }

        /// <summary>A heavy chunk's dent: the pock mark's ring, larger; not rationed with the misses (a building
        /// throws a dozen at most), and never past the focus's reach.</summary>
        void LayDent(Vector3 foot, float size, Color soil)
        {
            if (rig != null && new Vector2(foot.x - rig.Focus.x, foot.z - rig.Focus.y).sqrMagnitude > PockReach * PockReach) return;
            pocks[pockHead] = new Pock
            {
                pos = foot, rot = Random.Range(0f, 6.283f), size = size, born = Time.time,
                frame = Random.Range(0, 4), shade = Mathf.Clamp01((soil.r + soil.g + soil.b) / 3f)
            };
            pockHead = (pockHead + 1) % MaxPocks;
            pockCount = Mathf.Min(pockCount + 1, MaxPocks);
            DentsLaid++;
        }
        /// <summary>Dents heavy chunks have left since the play started (trials read it).</summary>
        public static int DentsLaid;

        void MaulerEffects(float dt, Vector3 camFocus, Vector3 wind)
        {
            foreach (var u in world.units)
            {
                if (u == null || u.dying || u.Type != UnitType.Mauler || !u.Complete) continue;
                if (!(u.visibleToPlayer || MatchSettings.spectate)) continue;
                Vector3 at = u.Ground;
                if (new Vector2(at.x - camFocus.x, at.z - camFocus.z).sqrMagnitude > 140f * 140f) continue;

                drives.TryGetValue(u.id, out var d);
                Vector3 fwd = new Vector3(Mathf.Sin(u.yaw), 0f, Mathf.Cos(u.yaw));
                // Zoomed out a plume is a couple of pixels; thin it there so a push of
                // Maulers cannot spend the smoke budget on what nobody can see.
                float shown = rig != null ? Mathf.Lerp(0.34f, 1f, Mathf.Clamp01(1f - (rig.distance - 26f) / 110f)) : 1f;
                Vector3 right = new Vector3(fwd.z, 0f, -fwd.x);
                float speed = u.agent != null && u.agent.enabled ? u.agent.velocity.magnitude : 0f;
                float top = Mathf.Max(1f, u.def.speed);
                float throttle = Mathf.Clamp01(speed / top);
                float accel = dt > 1e-4f ? (speed - d.speed) / dt : 0f;
                float load = Mathf.Clamp01(throttle * 0.8f + Mathf.Max(0f, accel) / 14f);
                // Shouldering a boulder or a tree out of the way: all engine, no speed.
                if (u.Moving && speed < top * 0.25f) load = Mathf.Max(load, 0.85f);
                load = Mathf.Max(load, u.pushLoad * 1.4f);

                // Born half a metre above the stack tops, not on them: SF_Smoke fades a
                // puff out where geometry sits just behind it (so smoke meets the ground
                // softly), and against the tank's own engine deck that faded every puff
                // to nothing -- the exhaust was there and could not be seen.
                Vector3 stackL = at + right * 0.62f - fwd * 1.86f + Vector3.up * 2.10f;
                Vector3 stackR = at - right * 0.62f - fwd * 1.86f + Vector3.up * 2.10f;

                // A black belch as it pulls away from a standstill. The engine's smoke
                // goes through the trail system, not the rising-smoke one: a base on
                // fire fills that one on its own, and a burning structure is a cue the
                // player needs at a distance more than a tank's exhaust is.
                if (d.speed < 0.8f && speed >= 0.8f)
                    for (int j = 0; j < 6; j++)
                        Emit(trail, (j < 3 ? stackL : stackR) + Random.insideUnitSphere * 0.15f,
                             Vector3.up * Random.Range(2.6f, 4.2f) + wind * 0.6f + Random.insideUnitSphere * 0.5f,
                             Random.Range(1.3f, 1.9f), Random.Range(2.8f, 4.0f),
                             new Color(0.15f, 0.14f, 0.13f, 0.72f), Random.Range(0f, 360f));

                // The stacks: a thin pale wisp at idle, dark and fast under load,
                // laid out behind the hull as it drives and leaning with the wind.
                d.puff -= dt;
                if (d.puff <= 0f)
                {
                    d.puff = Mathf.Lerp(0.40f, 0.11f, load) / shown;
                    // A wisp at idle, a grey-black plume under load. Tuned between
                    // two failures: the first pass poured out a cloud the size of the
                    // tank, the second a haze too thin to see at all.
                    // Grey-black, not black: seen from above, puffs any darker read as
                    // stains on the ground rather than smoke over it.
                    float shade = Mathf.Lerp(0.36f, 0.21f, load);
                    float size = Mathf.Lerp(0.75f, 1.60f, load);
                    for (int side = 0; side < 2; side++)
                        Emit(trail, (side == 0 ? stackL : stackR) + Random.insideUnitSphere * 0.08f,
                             Vector3.up * Random.Range(2.6f, 4.0f) + wind * Random.Range(0.5f, 1.0f)
                             - fwd * speed * 0.25f + Random.insideUnitSphere * 0.25f,
                             size * Random.Range(0.85f, 1.2f), Random.Range(2.0f, 3.2f),
                             new Color(shade, shade * 0.97f, shade * 0.93f, Mathf.Lerp(0.30f, 0.72f, load)),
                             Random.Range(0f, 360f));
                }

                // The tracks throw dust: a rolling plume off the back of each run,
                // thicker the faster it goes and nothing at all off wet ground.
                d.dust -= dt;
                if (speed > 0.6f && d.dust <= 0f && world.Map.WaterDepth(u.pos) < 0.12f)
                {
                    d.dust = Mathf.Lerp(0.17f, 0.055f, throttle) / shown;
                    for (int side = -1; side <= 1; side += 2)
                        Emit(trail, at + right * (1.30f * side) - fwd * 0.95f + Random.insideUnitSphere * 0.25f + Vector3.up * 0.15f,
                             -fwd * Random.Range(0.4f, 1.6f) + right * (side * Random.Range(0.3f, 1.1f)) + Vector3.up * Random.Range(0.4f, 1.2f),
                             Random.Range(1.5f, 2.4f) * (0.6f + throttle * 0.7f), Random.Range(1.5f, 2.6f),
                             new Color(0.74f, 0.68f, 0.58f, Mathf.Lerp(0.12f, 0.36f, throttle)), Random.Range(0f, 360f));
                    // And a low wake that hangs over the ruts after it has gone by, so
                    // the way it came reads for a few seconds, not a few frames.
                    if (throttle > 0.3f && Random.value < 0.5f)
                        Emit(trail, at - fwd * 1.6f + right * Random.Range(-1.2f, 1.2f) + Vector3.up * 0.2f,
                             -fwd * Random.Range(0.1f, 0.5f) + Vector3.up * Random.Range(0.05f, 0.25f) + wind * 0.3f,
                             Random.Range(2.6f, 3.8f), Random.Range(3.5f, 5.5f),
                             new Color(0.72f, 0.66f, 0.56f, 0.14f + 0.12f * throttle), Random.Range(0f, 360f));
                    // Stones flicked out from under the cleats.
                    if (debris != null && throttle > 0.4f && Random.value < 0.35f)
                    {
                        float g = Random.Range(0.35f, 0.6f);
                        debris.Emit(new ParticleSystem.EmitParams
                        {
                            position = at + right * (1.30f * Random.Range(-1.3f, 1.3f)) - fwd * 0.95f + Vector3.up * 0.15f,
                            velocity = -fwd * Random.Range(2f, 6f) + Random.insideUnitSphere * 2f + Vector3.up * Random.Range(1.5f, 4f),
                            startSize = Random.Range(0.04f, 0.10f),
                            startLifetime = Random.Range(1.2f, 2.2f),
                            startColor = new Color(g, g * 0.95f, g * 0.88f),
                            rotation3D = Random.insideUnitSphere * 180f,
                            angularVelocity3D = Random.insideUnitSphere * 540f,
                            applyShapeToPosition = false
                        }, 1);
                    }
                }

                // The gun goes on smoking after a shot: a rope of it out of the
                // muzzle brake, thinning as the barrel clears.
                if (d.barrel > 0f)
                {
                    d.barrel -= dt;
                    float k = Mathf.Clamp01(d.barrel / BarrelSmokeTime);
                    if (Random.value < dt * 24f * k)
                    {
                        Vector3 gun = new Vector3(Mathf.Sin(u.turretYaw), 0f, Mathf.Cos(u.turretYaw));
                        Emit(trail, at + Vector3.up * 1.70f + gun * 2.9f + Random.insideUnitSphere * 0.12f,
                             gun * Random.Range(0.3f, 1.1f) + Vector3.up * Random.Range(0.7f, 1.4f) + wind * 0.5f,
                             Random.Range(0.25f, 0.5f) * (0.5f + k), Random.Range(1.4f, 2.2f),
                             new Color(0.76f, 0.74f, 0.72f, 0.04f + 0.13f * k), Random.Range(0f, 360f));
                    }
                }

                d.speed = speed;
                drives[u.id] = d;
            }
        }

        // ------------------------------------------------------------ pressure
        /// <summary>The air a gun or a burst throws out: a front racing over the ground
        /// that the vegetation shaders bend away from. It draws nothing of its own --
        /// you see it only in the growth going over and standing up again, which is
        /// what air does. <paramref name="strength"/> is how far it shoves a plant as
        /// the front reaches it, in metres; <paramref name="cone"/> how much it favours
        /// <paramref name="dir"/> (0 all round for a burst, near 1 out of a muzzle).</summary>
        void PressureWave(Vector3 at, float strength, float reach, Vector3 dir, float cone)
        {
            // The front travels fast enough to read as a blast and slowly enough to
            // watch cross a meadow -- the point of it is being seen to travel.
            const float Speed = 52f;
            Vector2 d = new Vector2(dir.x, dir.z);
            d = d.sqrMagnitude > 1e-4f ? d.normalized : Vector2.up;
            if (gusts.Count >= 12) gusts.RemoveAt(0);
            gusts.Add(new Gust
            {
                pos = new Vector2(at.x, at.z), dir = d, born = Time.time, speed = Speed,
                life = reach / Speed, strength = strength, cone = cone,
                thickness = Mathf.Max(2.5f, reach * 0.2f), swept = 0f
            });
        }

        /// <summary>What the front does on its way out, as it arrives.
        ///
        /// The pressure still draws nothing of itself -- no ring, no ripple in the
        /// image. What it does is move things, and this is the rest of what it moves
        /// besides the grass and the crowns the shaders bend: it rings the water,
        /// tears leaves out of the crowns it crosses, and lifts the loose dust off dry
        /// ground. Each front remembers how far it has got (`swept`), so everything
        /// happens in the annulus it crossed this frame and travels outward with it.</summary>
        void PressureSweep(float now)
        {
            var veg = Plants;
            var map = world.Map;
            for (int gi = 0; gi < gusts.Count; gi++)
            {
                var g = gusts[gi];
                float r = (now - g.born) * g.speed;
                float was = g.swept;
                g.swept = r;
                gusts[gi] = g;
                if (r <= was + 0.05f) continue;
                float strength = GustStrength(g, now);
                if (strength < 0.06f) continue;

                // The front reaching the middle of the view is felt: a jolt that
                // arrives after the blast by the time the air took to get here, so a
                // shell landing across the valley thumps the camera a beat late.
                if (rig != null)
                {
                    Vector2 toView = rig.Focus - g.pos;
                    float fd = toView.magnitude;
                    if (fd > was && fd <= r)
                    {
                        Vector2 dirV = fd > 1e-3f ? toView / fd : g.dir;
                        float coneV = Mathf.Lerp(1f, Mathf.Clamp01(Vector2.Dot(dirV, g.dir) * 0.5f + 0.5f), g.cone);
                        rig.Shake(Mathf.Clamp01(strength * coneV) * 0.11f);
                    }
                }

                // Samples along the arc it crossed: more of them the wider the front
                // has grown, so the density along it stays about the same.
                int n = Mathf.Clamp(Mathf.RoundToInt(r * 0.55f), 3, 16);
                for (int i = 0; i < n; i++)
                {
                    float a = Random.value * Mathf.PI * 2f;
                    var outward = new Vector2(Mathf.Cos(a), Mathf.Sin(a));
                    // A muzzle blast goes out in front of the gun, not all round.
                    float cone = Mathf.Lerp(1f, Mathf.Clamp01(Vector2.Dot(outward, g.dir) * 0.5f + 0.5f), g.cone);
                    if (cone < 0.15f || Random.value > cone) continue;
                    Vector2 at2 = g.pos + outward * Random.Range(was, r);
                    if (!map.InBounds(at2)) continue;
                    Vector3 at = map.Ground(at2);
                    if (!Seen(at)) continue;
                    float push = strength * cone;
                    var away = new Vector3(outward.x, 0f, outward.y);

                    if (map.WaterDepth(at2) > 0.18f)
                    {
                        // The front roughens the surface as it crosses: small, thin rings,
                        // mostly darker than the water -- a ruffled patch reflects less sky --
                        // with now and then a faint bright one. Not the white of a wake: the
                        // first pass drew them as foam, and a blast turned the lake to snow.
                        var w = new Vector3(at2.x, map.waterLevel + 0.03f, at2.y);
                        bool bright = Random.value < 0.25f;
                        AddRipple(w, Random.Range(1.2f, 2.6f) * (0.6f + push), Random.Range(0.7f, 1.2f), 0,
                                  bright ? new Color(0.85f, 0.9f, 0.95f, 0.22f * push + 0.05f)
                                         : new Color(0.16f, 0.21f, 0.25f, 0.42f * push + 0.12f));
                        if (Random.value < push * 0.5f)
                            for (int k = 0; k < 3; k++)
                                Emit(droplets, w + Random.insideUnitSphere * 0.4f,
                                     away * Random.Range(1f, 3f) * push + Vector3.up * Random.Range(1.5f, 3.5f) * push,
                                     Random.Range(0.08f, 0.16f), Random.Range(0.4f, 0.8f), new Color(0.86f, 0.94f, 1f, 0.7f));
                    }
                    else if (Random.value < push * 0.7f)
                    {
                        // Close in, the front also throws clods and grit, not just dust.
                        if (r < 10f && debris != null && Random.value < push * 0.5f)
                        {
                            float gc = Random.Range(0.55f, 0.85f);
                            debris.Emit(new ParticleSystem.EmitParams
                            {
                                position = at + Vector3.up * 0.15f,
                                velocity = away * Random.Range(3f, 7f) * push + Vector3.up * Random.Range(1.5f, 4f) * push,
                                startSize = Random.Range(0.04f, 0.09f),
                                startLifetime = Random.Range(1.0f, 1.8f),
                                startColor = new Color(gc * 1.1f, gc * 0.95f, gc * 0.78f),
                                rotation3D = Random.insideUnitSphere * 180f,
                                angularVelocity3D = Random.insideUnitSphere * 540f,
                                applyShapeToPosition = false
                            }, 1);
                        }
                        // Dry ground: the loose dust on it is picked up and rolled
                        // outward, low and thin -- the front passing, not a ring drawn
                        // on the ground.
                        Emit(trail, at + Vector3.up * Random.Range(0.1f, 0.5f),
                             away * Random.Range(2.5f, 6f) * (0.5f + push) + Vector3.up * Random.Range(0.3f, 1.1f),
                             Random.Range(1.0f, 2.0f) * (0.6f + push), Random.Range(0.8f, 1.5f),
                             new Color(0.56f, 0.50f, 0.42f, Mathf.Clamp01(0.10f + 0.22f * push)), Random.Range(0f, 360f));
                    }
                }

                // And the crowns it crossed shed what it tore off them.
                if (veg != null && debris != null && veg.plants.Length > 0 && strength > 0.12f)
                {
                    foreach (int i in veg.PlantsNear(g.pos, r + 2f, blastPlants))
                    {
                        var k = veg.KindOf(i);
                        if (veg.live[i].state != PlantState.Standing || !k.HasCrown || veg.live[i].foliageLost > 0.8f) continue;
                        Vector2 rel = veg.Pos2(i) - g.pos;
                        float d = rel.magnitude;
                        if (d < was || d > r) continue;              // only what the front reaches now
                        Vector2 outward = d > 1e-3f ? rel / d : Vector2.up;
                        float cone = Mathf.Lerp(1f, Mathf.Clamp01(Vector2.Dot(outward, g.dir) * 0.5f + 0.5f), g.cone);
                        int leaves = Mathf.RoundToInt(Mathf.Clamp(strength * cone * 9f, 0f, 7f));
                        if (leaves <= 0) continue;
                        Color leaf = Color.Lerp(k.leaf, k.leaf2, Random.value) * 2.2f;
                        leaf.a = 1f;
                        var blow = new Vector3(outward.x, 0f, outward.y);
                        for (int j = 0; j < leaves; j++)
                            debris.Emit(new ParticleSystem.EmitParams
                            {
                                position = CrownPoint(veg, i),
                                velocity = blow * Random.Range(4f, 11f) * strength + Random.insideUnitSphere * 2f
                                           + Vector3.up * Random.Range(0.5f, 2.5f),
                                startSize = Random.Range(0.05f, 0.12f),
                                startLifetime = Random.Range(2f, 4f),
                                startColor = leaf * Random.Range(0.7f, 1.1f),
                                rotation3D = Random.insideUnitSphere * 180f,
                                angularVelocity3D = Random.insideUnitSphere * 720f,
                                applyShapeToPosition = false
                            }, 1);
                    }
                }
            }
        }

        /// <summary>The live pressure fronts, for SF_Tree and SF_Grass. Only the four
        /// strongest go up: a volley makes more than a field can show, and the one
        /// about to reach the camera is the one worth the slots.</summary>
        void UploadGusts(float now)
        {
            for (int i = gusts.Count - 1; i >= 0; i--)
                if (now - gusts[i].born > gusts[i].life) gusts.RemoveAt(i);

            int n = 0;
            while (n < MaxGusts && n < gusts.Count)
            {
                int best = -1;
                float bestWeight = 0f;
                for (int i = 0; i < gusts.Count; i++)
                {
                    bool taken = false;
                    for (int k = 0; k < n; k++) if (gustPicked[k] == i) { taken = true; break; }
                    if (taken) continue;
                    float w = GustStrength(gusts[i], now);
                    if (w > bestWeight) { bestWeight = w; best = i; }
                }
                if (best < 0) break;
                var g = gusts[best];
                gustPicked[n] = best;
                gustUniforms[n] = new Vector4(g.pos.x, g.pos.y, (now - g.born) * g.speed, bestWeight);
                gustShapes[n] = new Vector4(g.dir.x, g.dir.y, g.cone, g.thickness);
                n++;
            }
            // Nothing is blasting most of the time; leave the globals alone then
            // rather than pushing two arrays of zeroes up every frame.
            if (n == 0 && !gustsUp) return;
            for (int i = n; i < MaxGusts; i++) { gustUniforms[i] = Vector4.zero; gustShapes[i] = Vector4.zero; }
            Shader.SetGlobalVectorArray(GustsId, gustUniforms);
            Shader.SetGlobalVectorArray(GustShapeId, gustShapes);
            Shader.SetGlobalFloat(GustCountId, n);
            gustsUp = n > 0;
        }

        /// <summary>How hard a front is still pushing: it spends itself as it spreads.</summary>
        static float GustStrength(Gust g, float now)
        {
            float k = Mathf.Clamp01((now - g.born) / Mathf.Max(0.01f, g.life));
            float fade = (1f - k) * (1f - k);
            return g.strength * fade;
        }

        /// <summary>True when the stretch a new mark would cover is marked already: its middle and both
        /// its ends lie inside marks of the same width on the same heading (either way along it), no
        /// further to the side than half a tread. A lane the Diggers shuttle along is laid once, not
        /// once a trip: laid every trip its marks lay thirty deep, their alpha added up to a flat band
        /// of the decal's own unlit colour with the ground's texture gone from it, and every layer was
        /// drawn over the last. The marks under such a stretch, once past a quarter of their life, are
        /// laid again as they lie (at the ring's head, the old one retired): the same ground stays
        /// covered and the ring stays in order of age. (Judged by the middle alone, a mark skipped
        /// where it ran past a lane's end left 0.4 m of the groove bare, and an old mark retired under
        /// a shorter new one did the same.) Marks on other headings are not its business: where
        /// vehicles turn, at a Foundry's apron or on an ore field, no heading repeats, and how many
        /// may lie over one pixel is counted when they are drawn (<see cref="TrackMaterial"/>).</summary>
        bool TrackLaidAlready(Vector3 mid, float yaw, float width, float length, float now)
        {
            float r = yaw * Mathf.Deg2Rad, hx = Mathf.Sin(r), hz = Mathf.Cos(r);
            float reach = length * 0.5f * TrackSolid;
            bool atStart = false, atMid = false, atEnd = false;
            trackUnder.Clear();
            for (int k = 0; k < trackCount; k++)
            {
                int i = (trackHead - trackCount + k + MaxTracks) % MaxTracks;
                ref var m = ref trackMarks[i];
                float age = now - m.born;
                if (age > TrackLife || m.width != width) continue;
                float dx = m.pos.x - mid.x, dz = m.pos.z - mid.z;
                float far = (length + m.length + m.width) * 0.5f;
                if (dx * dx + dz * dz > far * far) continue;
                float turn = Mathf.Abs(Mathf.DeltaAngle(m.yaw, yaw));
                if (Mathf.Min(turn, 180f - turn) > 20f) continue;
                float along = dx * hx + dz * hz, across = dx * hz - dz * hx;
                if (Mathf.Abs(across) > m.halfBand * m.width * 0.5f) continue;
                // A mark's ends fade into its neighbours': only its solid part counts as cover.
                float solid = m.length * 0.5f * TrackSolid;
                atStart |= Mathf.Abs(along + reach) <= solid;
                atMid |= Mathf.Abs(along) <= solid;
                atEnd |= Mathf.Abs(along - reach) <= solid;
                if (age >= TrackLife * 0.25f && Mathf.Abs(along) <= (length + m.length) * 0.5f) trackUnder.Add(i);
            }
            if (!(atStart && atMid && atEnd)) return false;
            // Copies first: with the ring full, laying one overwrites the oldest slot, which may be
            // another of these.
            trackAgain.Clear();
            foreach (int i in trackUnder)
            {
                trackAgain.Add(trackMarks[i]);
                trackMarks[i].born = now - TrackLife - 1f;
            }
            foreach (var old in trackAgain)
            {
                var again = old;
                again.born = now;
                trackMarks[trackHead] = again;
                trackHead = (trackHead + 1) % MaxTracks;
                trackCount = Mathf.Min(trackCount + 1, MaxTracks);
            }
            return true;
        }

        /// <summary>The scorch material with SF_GroundDecal's stencil counting: a pixel takes
        /// <see cref="TrackDeep"/> tread marks and no more (a fragment passes while the count is under
        /// it, and adds one). Marks only darken, so where vehicles turn and their marks cross at every
        /// heading they multiplied the ground down to black, drawing every layer; the count bounds
        /// both. A copy made at run time, so the scorch marks and the generated asset are as they
        /// were; gone with the director (OnDisable).</summary>
        Material TrackMaterial()
        {
            if (trackMaterial == null && scorchMaterial != null)
            {
                trackMaterial = new Material(scorchMaterial) { name = scorchMaterial.name + " (tracks)" };
                trackMaterial.SetFloat("_StencilRef", TrackDeep);
                trackMaterial.SetFloat("_StencilComp", (float)UnityEngine.Rendering.CompareFunction.Greater);
                trackMaterial.SetFloat("_StencilPass", (float)UnityEngine.Rendering.StencilOp.IncrementSaturate);
            }
            return trackMaterial;
        }

        /// <summary>Tracked vehicles leave tread marks: a segment each time one has
        /// moved about a metre, laid only while the player can see it and not in
        /// the water. Marks fade over TrackLife seconds.</summary>
        void LayTracks(float now)
        {
            var map = world.Map;
            foreach (var u in world.units)
            {
                bool tracked = u != null && u.mech != null && u.mech.design != null && u.mech.design.locomotion == MechLocomotion.Tracks && u.mech.Landed;
                if (u == null || u.dying || (u.Type != UnitType.Mauler && u.Type != UnitType.Worker && !tracked)) continue;
                Vector3 p = u.Ground;
                if (!lastTrack.TryGetValue(u.id, out var last)) { lastTrack[u.id] = p; continue; }
                Vector3 d = p - last;
                d.y = 0f;
                float moved = d.magnitude;
                bool mauler = u.Type == UnitType.Mauler;
                if (moved < (mauler ? 1.0f : 0.8f)) continue;
                lastTrack[u.id] = p;
                if (moved > 6f || !(u.visibleToPlayer || MatchSettings.spectate)) continue;
                Vector3 mid = (p + last) * 0.5f;
                mid.y = map.HeightAt(new Vector2(mid.x, mid.z));
                if (mid.y < map.waterLevel + 0.05f) continue;
                // Mauler tracks sit 1.30 m either side of the centre line, 0.66 m wide;
                // a Digger's 0.60 m out, 0.32 m wide; a Juggernaut Mech's 1.86 m out and
                // 1.1 m wide (the kit's 1.55 and 0.92, drawn 1.2 times larger). Width is
                // the box across both, with room for the soil each tread pushes aside.
                float width = tracked ? 5.8f : mauler ? 3.9f : 1.9f;
                float band = tracked ? 1.86f : mauler ? 1.30f : 0.60f, half = tracked ? 0.55f : mauler ? 0.33f : 0.17f;
                // Pressed into the ground it crosses: the groove darkens toward that ground's
                // own soil, a little warmed (FXDirector.Ground).
                float yaw = Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg;
                if (TrackLaidAlready(mid, yaw, width, moved * 1.15f, now)) continue;
                var gr = GroundAt(mid);
                trackMarks[trackHead] = new TrackMark
                {
                    pos = mid, yaw = yaw, length = moved * 1.15f, width = width,
                    born = now, band = band / (width * 0.5f), halfBand = half / (width * 0.5f),
                    pitch = tracked ? 2.4f : mauler ? 3.2f : 4.5f,
                    soil = Color.Lerp(new Color(0.11f, 0.085f, 0.06f), gr.clod * 0.22f, 0.75f)
                };
                trackHead = (trackHead + 1) % MaxTracks;
                trackCount = Mathf.Min(trackCount + 1, MaxTracks);
            }
            if (lastTrack.Count > 256 || Time.frameCount % 120 == 0)
            {
                trackGone.Clear();
                foreach (var id in lastTrack.Keys) if (!Alive(id)) trackGone.Add(id);
                foreach (var id in trackGone) lastTrack.Remove(id);
                // The Maulers' engine state is keyed the same way and goes the same way.
                driveGone.Clear();
                foreach (var id in drives.Keys) if (!Alive(id)) driveGone.Add(id);
                foreach (var id in driveGone) drives.Remove(id);
            }
        }

        /// <summary>Is a unit with this id still in the match? For the per-unit caches
        /// (tread marks, engine state), swept now and then rather than on death.</summary>
        bool Alive(int id)
        {
            foreach (var u in world.units) if (u != null && !u.dying && u.id == id) return true;
            return false;
        }

        void AmbientEffects(float dt)
        {
            float water = world.Map.waterLevel;
            WaterEffects(dt);
            BurningPlants(dt);
            {
                var w2 = StarForge.World.Wind.At(Time.time);
                MaulerEffects(dt, rig != null ? new Vector3(rig.Focus.x, 0f, rig.Focus.y) : Vector3.zero,
                              new Vector3(w2.x, 0f, w2.y));
                Wrecks(dt, rig != null ? new Vector3(rig.Focus.x, 0f, rig.Focus.y) : Vector3.zero,
                       new Vector3(w2.x, 0f, w2.y));
                WreckLightsDone();
                FlameJets(dt);
                SmokeScreens(dt);
                FlareLights(dt);
                MechEffects(dt, rig != null ? new Vector3(rig.Focus.x, 0f, rig.Focus.y) : Vector3.zero,
                            new Vector3(w2.x, 0f, w2.y));
                NightEffects(dt);   // before the weather, which writes the sky with the night's gains
                WeatherEffects(dt, rig != null ? new Vector3(rig.Focus.x, 0f, rig.Focus.y) : Vector3.zero,
                               new Vector3(w2.x, 0f, w2.y));
            }
            foreach (var u in world.units)
            {
                if (u == null || u.dying) continue;
                // Motes of light rise off the ore the player can see, slowly, circling
                // the seam as they go, more of them as it breathes in; and now and then
                // a faint wisp of pale light drifts up the tallest shard.
                if (u.Type == UnitType.Ore && Seen(new Vector3(u.pos.x, 0f, u.pos.y)))
                {
                    float breathe = OreBreath(u.pos, Time.time);
                    if (Random.value < dt * (0.8f + 1.6f * breathe))
                    {
                        float a = Random.Range(0f, Mathf.PI * 2f), r = Random.Range(0.4f, 1.2f);
                        var off = new Vector3(Mathf.Cos(a) * r, Random.Range(0.2f, 1.6f), Mathf.Sin(a) * r);
                        var swirl = new Vector3(-Mathf.Sin(a), 0f, Mathf.Cos(a)) * Random.Range(0.12f, 0.3f);
                        Emit(glow, u.Ground + off, swirl + Vector3.up * Random.Range(0.25f, 0.6f),
                             Random.Range(0.14f, 0.28f), Random.Range(2.4f, 3.8f), Color.Lerp(OreLight, OreRim, Random.value * 0.35f) * 1.3f);
                    }
                    if (Random.value < dt * 0.25f * breathe)
                        Emit(glow, u.Ground + Vector3.up * Random.Range(0.8f, 1.6f), Vector3.up * 0.35f,
                             Random.Range(1.2f, 1.8f), Random.Range(2.5f, 3.5f), OreLight * 0.35f);
                }
                if (!u.visibleToPlayer) continue;
                // Wading and skimming over water throw up spray.
                if (u.agent != null && u.agent.enabled && u.def.IsMobile)
                {
                    float depth = world.Map.WaterDepth(u.pos);
                    float v2 = u.agent.velocity.sqrMagnitude;
                    if (depth > 0.12f && v2 > 1f && Random.value < dt * (u.Type == UnitType.Skimmer ? 26f : 12f))
                    {
                        Vector3 at = new Vector3(u.pos.x, water + 0.05f, u.pos.y);
                        Vector3 back = -u.agent.velocity.normalized;
                        Emit(trail, at + back * u.def.radius * 0.6f + Random.insideUnitSphere * u.def.radius * 0.4f,
                             back * Random.Range(0.4f, 1.2f) + Vector3.up * Random.Range(0.4f, 1.1f),
                             Random.Range(0.6f, 1.1f) * (0.6f + u.def.radius * 0.4f), Random.Range(0.6f, 1.0f),
                             new Color(0.86f, 0.92f, 0.94f, 0.20f), Random.Range(0f, 360f));
                    }
                }
                if (u.working)
                {
                    if (u.order == Order.Harvest && Unit.Live(u.harvestNode) && Random.value < dt * 20f)
                        Emit(sparks, u.harvestNode.Ground + Vector3.up * 1f + Random.insideUnitSphere * 0.6f,
                             new Vector3(Random.Range(-1f, 1f), Random.Range(1.5f, 4f), Random.Range(-1f, 1f)), 0.16f, Random.Range(0.3f, 0.6f),
                             new Color(0.45f, 0.95f, 1f));
                    else if (u.order == Order.Build && Unit.Live(u.buildTarget) && Random.value < dt * 28f)
                    {
                        var b = u.buildTarget;
                        Emit(sparks, b.Ground + Vector3.up * (b.def.visualHeight * b.buildProgress) + Random.insideUnitSphere * b.def.radius * 0.6f,
                             new Vector3(Random.Range(-1f, 1f), Random.Range(2f, 5f), Random.Range(-1f, 1f)), 0.2f, Random.Range(0.25f, 0.5f),
                             new Color(1f, 0.75f, 0.35f));
                    }
                }
                if (u.def.building && u.Complete && u.team < 2)
                {
                    float frac = u.hp / u.MaxHp;
                    // A burning structure is the clearest long-range cue that a base is under attack.
                    if (frac < 0.55f && Random.value < dt / (0.25f + frac * 0.7f))
                    {
                        float r = u.def.radius * 0.55f;
                        Vector3 p = u.Ground + new Vector3(Random.Range(-r, r), u.def.visualHeight * 0.8f, Random.Range(-r, r));
                        Emit(smoke, p, new Vector3(Random.Range(-0.4f, 0.4f), Random.Range(1.6f, 2.6f), Random.Range(-0.4f, 0.4f)),
                             u.def.radius * 1.4f, Random.Range(2.6f, 3.8f), new Color(0.42f, 0.41f, 0.39f, 0.58f));
                        if (frac < 0.3f) Emit(fire, p, Vector3.up, u.def.radius * 0.8f, 0.7f, Color.white, Random.Range(0f, 360f));
                    }
                }
                if (u.def.building)
                {
                    if (u.OnFire) BuildingFire(u, dt);
                    else BuildingSmoulder(u, dt);
                }
                if (u.Type == UnitType.Skimmer && u.agent != null && u.agent.enabled && u.agent.velocity.sqrMagnitude > 4f && Random.value < dt * 30f)
                {
                    float yaw = u.yaw;
                    Vector3 fwd = new Vector3(Mathf.Sin(yaw), 0f, Mathf.Cos(yaw));
                    Vector3 side = new Vector3(fwd.z, 0f, -fwd.x) * 0.8f;
                    Vector3 basePos = u.Ground + Vector3.up * 1.05f - fwd * 1.2f;
                    Color c = Color.Lerp(new Color(0.4f, 0.9f, 1f), TeamColor(u.team), 0.3f);
                    Emit(glow, basePos + side, -fwd * 2f, 0.45f, 0.22f, c);
                    Emit(glow, basePos - side, -fwd * 2f, 0.45f, 0.22f, c);
                }
            }
            HouseLights();

            // Shells leave a smoke trail: a puff every TrailSpacing metres along the
            // path, so it reads as a continuous arc whatever the frame rate.
            foreach (var p in world.projectiles)
            {
                if (p.kind != 1 && p.kind != 6 && p.kind != GameWorld.ProjLob) continue;
                if (!trailState.TryGetValue(p, out var st) || p.age < st.age)
                    st = (p.prevPos, p.age);
                Vector3 seg = p.pos - st.last;
                float len = seg.magnitude;
                if (len >= TrailSpacing && Seen(p.pos))
                {
                    Vector3 dir = seg / len;
                    int n = Mathf.Min(24, Mathf.FloorToInt(len / TrailSpacing));
                    for (int k = 1; k <= n; k++)
                        Emit(trail, st.last + dir * (k * TrailSpacing) + Random.insideUnitSphere * 0.08f,
                             Random.insideUnitSphere * 0.25f + Vector3.up * 0.15f, Random.Range(0.35f, 0.5f), Random.Range(0.7f, 1.1f),
                             new Color(0.82f, 0.80f, 0.77f, 0.16f), Random.Range(0f, 360f));
                    st.last += dir * (n * TrailSpacing);
                }
                else if (len >= TrailSpacing) st.last = p.pos;
                st.age = p.age;
                trailState[p] = st;
            }
            if (trailState.Count > 0)
            {
                trailGone.Clear();
                foreach (var kv in trailState) if (!kv.Key.alive) trailGone.Add(kv.Key);
                foreach (var gone in trailGone) trailState.Remove(gone);
            }
        }

        void DrawOverlays(float now)
        {
            int me = player != null ? player.team : 0;

            // Scorch marks outlive everything else a fight produces; they fade over a minute.
            for (int i = scorchList.Count - 1; i >= 0; i--)
            {
                var s = scorchList[i];
                float age = now - s.born;
                if (age > 60f) { scorchList.RemoveAt(i); continue; }
                if (!Seen(s.pos) && !world.Explored(me, new Vector2(s.pos.x, s.pos.z))) continue;
                float a = 0.82f * (1f - Mathf.SmoothStep(0f, 1f, age / 60f));
                var rect = new Vector4((s.frame % 2) * 0.5f, (s.frame / 2) * 0.5f, 0.5f, 0.5f);
                scorches.Add(Matrix4x4.TRS(s.pos, Quaternion.identity, new Vector3(s.size * 2f, 3f, s.size * 2f)),
                             new Color(0.035f, 0.03f, 0.026f, a), new Vector4(1f, 0f, s.rot, 0f), rect);
            }
            // Missed rounds' pocks (backlog 16): the scorch sheet small and in the soil's dark, fading over their
            // life and out with the camera's distance (past ~110 m one is a pixel or less and would only flicker).
            if (pockCount > 0 && !LegacyFireDebris)
            {
                float camDist = rig != null ? rig.distance : 40f;
                float far = 1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(70f, 110f, camDist));
                for (int k = 0; k < pockCount && far > 0f; k++)
                {
                    ref var pk = ref pocks[(pockHead - 1 - k + MaxPocks) % MaxPocks];
                    float age = now - pk.born;
                    if (age > PockLife || age < 0f) continue;
                    if (!Seen(pk.pos) && !world.Explored(me, new Vector2(pk.pos.x, pk.pos.z))) continue;
                    float a = 0.62f * far * (1f - Mathf.SmoothStep(0f, 1f, age / PockLife));
                    float d = Mathf.Lerp(0.05f, 0.12f, pk.shade);
                    var rect = new Vector4((pk.frame % 2) * 0.5f, (pk.frame / 2) * 0.5f, 0.5f, 0.5f);
                    scorches.Add(Matrix4x4.TRS(pk.pos, Quaternion.identity, new Vector3(pk.size * 2f, 1.5f, pk.size * 2f)),
                                 new Color(d, d * 0.9f, d * 0.78f, a), new Vector4(1f, 0f, pk.rot, 0f), rect);
                }
            }
            scorches.Draw(cube, scorchMaterial);

            // Newest first: the stencil lets TrackDeep marks through to a pixel, and those must be
            // the freshest (oldest first, a turning place showed its three most faded marks and
            // nothing a vehicle had just laid).
            for (int k = 0; k < trackCount; k++)
            {
                ref var m = ref trackMarks[(trackHead - 1 - k + MaxTracks) % MaxTracks];
                float age = now - m.born;
                if (age > TrackLife) continue;
                if (!Seen(m.pos) && !world.Explored(me, new Vector2(m.pos.x, m.pos.z))) continue;
                float fade = 1f - Mathf.SmoothStep(0f, 1f, age / TrackLife);
                // Groove colour in _Color, cleat pitch in _UVRect.x (SF_GroundDecal kind 6).
                tracks.Add(Matrix4x4.TRS(m.pos, Quaternion.Euler(0f, m.yaw, 0f), new Vector3(m.width, 2.5f, m.length)),
                           new Color(m.soil.r, m.soil.g, m.soil.b, 0.55f * fade), new Vector4(6f, fade, m.band, m.halfBand),
                           new Vector4(m.pitch, 0f, 0f, 0f));
            }
            tracks.Draw(cube, TrackMaterial());

            // Ore light pools on the ground round each seam the player knows about,
            // breathing slowly, and the glow a loaded Digger spills from its hopper.
            foreach (var u in world.units)
            {
                if (u == null || u.dying) continue;
                if (u.Type == UnitType.Ore)
                {
                    if (!Seen(new Vector3(u.pos.x, 0f, u.pos.y)) && !world.Explored(me, u.pos)) continue;
                    float left = Mathf.Lerp(0.45f, 1f, Mathf.Clamp01(u.oreLeft / (float)GameWorld.OreCapacity));
                    // In step with the crystals' own breath (SF_Unit's crystal path uses
                    // the same phase and period), deep and slow.
                    float breathe = OreBreath(u.pos, now);
                    float size = 8.5f * left * (0.94f + 0.06f * breathe);
                    rings.Add(Matrix4x4.TRS(u.Ground, Quaternion.identity, new Vector3(size, 3f, size)),
                              OreLight * (left * Mathf.Lerp(0.3f, 0.85f, breathe) * 0.6f), new Vector4(7f, 0f, 0f, 0f));
                }
                else if (u.def.harvester && (u.visibleToPlayer || MatchSettings.spectate) && u.view != null && u.view.OreGlow > 0.01f)
                {
                    float g = u.view.OreGlow;
                    rings.Add(Matrix4x4.TRS(u.Ground, Quaternion.identity, new Vector3(4.2f + g * 1.4f, 4f, 4.2f + g * 1.4f)),
                              OreLight * (g * (0.9f + 0.1f * Mathf.Sin(now * 1.6f + u.id))), new Vector4(7f, 0f, 0f, 0f));
                }
            }

            if (player != null)
            {
                foreach (var u in player.Selection)
                {
                    if (!Unit.Live(u)) continue;
                    float r = Mathf.Max(u.def.radius * 1.3f, u.def.visualRadius * 0.9f);
                    Color c = TeamColor(u.team) * 2.2f;
                    rings.Add(Matrix4x4.TRS(u.Ground, Quaternion.identity, new Vector3(r * 2f, 4f, r * 2f)), c, new Vector4(0f, 0f, 0f, 0f));
                    if (u.team == me && u.def.building && u.rallySet)
                        rings.Add(Matrix4x4.TRS(world.Map.Ground(u.rally), Quaternion.identity, new Vector3(1.6f, 3f, 1.6f)),
                                  PlayerColor * 1.5f, new Vector4(4f, 0f, 0f, 0f));
                    if (u.def.type == UnitType.Sentinel && u.team == me)
                        rings.Add(Matrix4x4.TRS(u.Ground, Quaternion.identity, new Vector3(u.def.range * 2f, 6f, u.def.range * 2f)),
                                  PlayerColor * 0.9f, new Vector4(4f, 0f, 0f, 0f));
                }
                // The squad a report is about, while the pointer is on its line: easy to find on a busy field.
                foreach (var u in player.Highlighted)
                {
                    if (!Unit.Live(u)) continue;
                    float r = Mathf.Max(u.def.radius * 1.3f, u.def.visualRadius * 0.9f);
                    float beat = 1f + 0.35f * Mathf.Sin(now * 9f);
                    rings.Add(Matrix4x4.TRS(u.Ground, Quaternion.identity, new Vector3(r * 3.4f * beat, 5f, r * 3.4f * beat)), new Color(3.2f, 2.5f, 0.7f), Vector4.zero);
                    rings.Add(Matrix4x4.TRS(u.Ground, Quaternion.identity, new Vector3(r * 2f, 4f, r * 2f)), new Color(3.6f, 3f, 1.2f), Vector4.zero);
                }
                var h = player.Hovered;
                if (Unit.Live(h) && !player.Selection.Contains(h))
                {
                    float r = Mathf.Max(h.def.radius * 1.3f, h.def.visualRadius * 0.9f);
                    rings.Add(Matrix4x4.TRS(h.Ground, Quaternion.identity, new Vector3(r * 2f, 4f, r * 2f)),
                              TeamColor(h.team) * 0.9f, Vector4.zero);
                }
                // Pegged sites (GameWorld.Guild): records, not units, so this ring is all there is of one until a Digger
                // raises it. Own side only (both when spectating); brighter selected, slowly beating once claimed.
                for (int i = 0; i < world.Plans.Count; i++)
                {
                    var p = world.Plans[i];
                    if (p.team != me && !MatchSettings.spectate) continue;
                    float r = p.Def.radius;
                    float beat = p.claimers.Count > 0 ? 0.8f + 0.2f * Mathf.Sin(now * 3f) : 1f;
                    Color c = TeamColor(p.team) * ((p == player.SelectedPlan ? 2.4f : 1.2f) * beat);
                    rings.Add(Matrix4x4.TRS(world.Map.Ground(p.pos), Quaternion.identity, new Vector3(r * 2f, 6f, r * 2f)), c, new Vector4(4f, 0f, 0f, 0f));
                }
                if (player.PlacingType != UnitType.None)
                {
                    var d = Defs.Get(player.PlacingType);
                    Vector3 g = world.Map.Ground(player.PlacementPos);
                    Color c = player.PlacementValid ? new Color(0.3f, 1.6f, 0.6f) : new Color(1.8f, 0.3f, 0.25f);
                    rings.Add(Matrix4x4.TRS(g, Quaternion.identity, new Vector3(d.radius * 2f, 6f, d.radius * 2f)), c, new Vector4(2f, 0f, 0f, 0f));
                    if (d.range > 0f)
                        rings.Add(Matrix4x4.TRS(g, Quaternion.identity, new Vector3(d.range * 2f, 8f, d.range * 2f)), c * 0.6f, new Vector4(4f, 0f, 0f, 0f));
                }
            }

            for (int i = markers.Count - 1; i >= 0; i--)
            {
                var m = markers[i];
                float life = m.kind >= 5 ? 1.2f : 0.6f;
                float t = (now - m.born) / life;
                if (t >= 1f) { markers.RemoveAt(i); continue; }
                Color c;
                float size = 3f;
                switch (m.kind)
                {
                    case 1: c = new Color(2f, 0.4f, 0.3f); break;
                    case 2: c = PlayerColor * 1.8f; break;
                    case 3: c = new Color(1.8f, 1.4f, 0.5f); size = 5f; break;
                    case 5: c = new Color(2.2f, 1.7f, 0.5f); size = 5f; break;
                    case 6: c = PlayerColor * 2.5f; size = 14f; break;
                    case 7: c = EnemyColor * 2.5f; size = 14f; break;
                    default: c = new Color(0.4f, 1.8f, 0.8f); break;
                }
                rings.Add(Matrix4x4.TRS(m.pos, Quaternion.identity, new Vector3(size, 4f, size)), c, new Vector4(3f, t, 0f, 0f));
            }
            // Deserters' camps: a dashed pale ring round each while anyone sits in it.
            for (int t = 0; t < 2; t++)
            {
                var M = world.morale[t];
                if (!M.campSet || M.deserters.Count == 0) continue;
                // The enemy's only while the player sees it: drawn on remembered ground, the ring
                // going out would tell them the deserters died out of sight.
                if (t != me && !MatchSettings.spectate && !world.Visible(me, M.camp)) continue;
                rings.Add(Matrix4x4.TRS(world.Map.Ground(M.camp), Quaternion.identity, new Vector3(15f, 6f, 15f)),
                          DeserterColor * 1.3f, new Vector4(4f, 0f, 0f, 0f));
            }
            DrawMechOverlays(now);
            DrawHousePools(now);
            rings.Draw(cube, ringMaterial);

            // Health bars: damaged, selected or hovered, and only what the player can see.
            if (rig != null && rig.cam != null)
            {
                Vector3 camPos = rig.cam.transform.position;
                foreach (var u in world.units)
                {
                    if (u == null || u.dying || u.def.neutral) continue;
                    if (u.team == 1 && !u.visibleToPlayer && !MatchSettings.spectate) continue;
                    bool selected = player != null && player.Selection.Contains(u);
                    bool hovered = player != null && player.Hovered == u;
                    float frac = u.hp / u.MaxHp;
                    // A deserter's bar is always up, in its own colour: the player should see who ran.
                    if (!selected && !hovered && frac > 0.995f && u.Complete && !u.deserted) continue;
                    Vector3 top = u.Ground + Vector3.up * (u.def.visualHeight + 0.7f);
                    float dist = Vector3.Distance(camPos, top);
                    float k = Mathf.Lerp(0.8f, 1.9f, Mathf.InverseLerp(30f, 150f, dist));
                    float w = Mathf.Clamp(u.def.visualRadius * 1.5f, 1.3f, 7f) * k;
                    float hgt = 0.26f * k;
                    Color c = frac > 0.6f ? new Color(0.35f, 0.95f, 0.55f) : frac > 0.3f ? new Color(1f, 0.75f, 0.25f) : new Color(1f, 0.3f, 0.25f);
                    if (u.team == 1) c = Color.Lerp(c, Wings.Fx[Wings.Red], 0.25f);   // hostile red whatever wing stands across: a green tint read as own
                    if (u.deserted) c = frac > 0.3f ? DeserterColor : Color.Lerp(DeserterColor, new Color(1f, 0.3f, 0.25f), 0.6f);
                    float segments = Mathf.Clamp(u.MaxHp / 50f, 1f, 30f);
                    float secondary = u.Complete ? 0f : u.buildProgress;
                    bars.Add(Matrix4x4.TRS(top, Quaternion.identity, new Vector3(w, hgt, 1f)), c, new Vector4(0f, frac, segments, secondary));
                }
                bars.Draw(quad, barMaterial, OverlayLayer);
            }
            DrawMarkers(me);   // FXDirector.Tactical: far zoom

            MissedRounds(now);
            foreach (var p in world.projectiles)
            {
                if (!Seen(p.pos)) continue;
                if (p.cosmetic && !p.strikes && p.kind == 0 && !LegacyFireDebris) NoteMiss(p);
                Vector3 seg = p.pos - p.prevPos;
                float len = seg.magnitude;
                if (len < 0.01f) continue;
                Vector3 dir = seg / len;
                if (p.mg && MGTracer(p, dir, len)) continue;   // FXDirector.MG
                float streak, width;
                Color c, halo;
                switch (p.kind)
                {
                    // Shell: a glowing slug inside a wide orange glow.
                    case 1: streak = Mathf.Clamp(len * 1.2f, 1.2f, 2.6f); width = 0.42f; c = new Color(3.4f, 2.0f, 0.8f); halo = new Color(0.9f, 0.4f, 0.12f); break;
                    case 2: streak = 1.8f; width = 0.4f; c = Wings.Pick(Wings.Streak, p.team, Wings.Streak[Wings.Red]); halo = c * 0.3f; break;
                    case 3: streak = 4.5f; width = 0.3f; c = new Color(2.8f, 1.7f, 0.65f); halo = new Color(0.7f, 0.4f, 0.12f); break;
                    // The Mech's: a heavy tracer, a missile's motor, a mortar bomb.
                    case 4: streak = Mathf.Clamp(len * 1.4f, 1.5f, 4f); width = 0.22f; c = new Color(3.4f, 2.4f, 1.0f); halo = new Color(0.8f, 0.45f, 0.15f); break;
                    case 5: streak = 1.4f; width = 0.34f; c = new Color(5f, 3.4f, 1.5f); halo = new Color(1.2f, 0.55f, 0.16f); break;
                    case 6: streak = Mathf.Clamp(len * 1.2f, 1.4f, 3f); width = 0.55f; c = new Color(3.6f, 2.2f, 0.9f); halo = new Color(1f, 0.45f, 0.12f); break;
                    // The wider roster's (FXDirector.Roster): a mortar bomb, a sniper's round, an
                    // armour-piercing slug, a glob of acid, a spinning glaive.
                    case GameWorld.ProjLob: streak = Mathf.Clamp(len * 1.2f, 1.1f, 2.4f); width = 0.42f; c = new Color(3.2f, 2.0f, 0.8f); halo = new Color(0.8f, 0.4f, 0.12f); break;
                    case GameWorld.ProjSniper: streak = Mathf.Clamp(len * 1.6f, 3f, 7f); width = 0.07f; c = new Color(4f, 3.8f, 3.2f); halo = Color.clear; break;
                    case GameWorld.ProjAP: streak = Mathf.Clamp(len * 1.4f, 2f, 5f); width = 0.24f; c = new Color(3.6f, 2.6f, 1.2f); halo = new Color(0.8f, 0.45f, 0.15f); break;
                    case GameWorld.ProjAcid: streak = 0.9f; width = 0.32f; c = AcidColor; halo = AcidColor * 0.25f; break;
                    case GameWorld.ProjGlaive: streak = 1.2f; width = 0.3f; c = GlaiveColor; halo = GlaiveColor * 0.25f; break;
                    // Something small and dark turning over in the air, with a glint to find it by.
                    case GameWorld.ProjFrag:
                    case GameWorld.ProjSmoke:
                    case GameWorld.ProjFlash: streak = 0.35f; width = 0.13f; c = new Color(1.3f, 1.15f, 0.9f); halo = new Color(0f, 0f, 0f, 0f); break;
                    case GameWorld.ProjRocket: streak = 1.7f; width = 0.38f; c = new Color(5f, 3.2f, 1.3f); halo = new Color(1.1f, 0.5f, 0.15f); break;
                    default: streak = Mathf.Min(len * 1.5f, 3.5f); width = 0.12f; c = Wings.Pick(Wings.Tracer, p.team, Wings.Tracer[Wings.Red]); halo = Color.clear; break;
                }
                AddStreak(p.pos, dir, streak, width, c, 1f);
                if (halo.maxColorComponent > 0f) AddStreak(p.pos, dir, streak * 1.4f, width * 3f, halo, 1f);
            }
            foreach (var f in flares)
            {
                float k = Mathf.Clamp01((now - f.born) / Mathf.Max(0.01f, f.life));
                float fade = (1f - k) * (1f - k);
                // A flare grows a little as it fades; uv 0 sits on the muzzle.
                float length = f.length * (0.75f + 0.35f * k);
                AddStreak(f.pos + f.dir * length, f.dir, length, f.width * (0.85f + 0.3f * k), f.color * fade, 2f);
            }
            streaks.Draw(quad, streakMaterial);

            // Wakes, splashes and foam, lying flat on the water.
            for (int i = rippleList.Count - 1; i >= 0; i--)
            {
                var r = rippleList[i];
                float t = (now - r.born) / r.life;
                if (t >= 1f) { rippleList.RemoveAt(i); continue; }
                ripples.Add(Matrix4x4.TRS(r.pos, Quaternion.Euler(90f, r.seed * 360f, 0f), new Vector3(r.size, r.size, 1f)),
                            r.color.a > 0f ? r.color : new Color(0.9f, 0.95f, 0.97f, r.kind == 0 ? 0.9f : 0.75f),
                            new Vector4(r.kind, t, r.seed, 0f));
            }
            ripples.Draw(quad, rippleMaterial);
        }
    }
}
