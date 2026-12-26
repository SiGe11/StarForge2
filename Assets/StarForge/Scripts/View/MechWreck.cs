// MechWreck.cs — a Mech's death, played out with rigid bodies on the terrain.
//
// The killing blow breaches the reactor (GameWorld.Kill's blast, FXDirector's breach), and it
// dies on its feet: for about two seconds it shudders and sags, lurching at each cook-off, its
// hull glowing from inside while arcs crawl over it. Then the core goes (FXDirector's core
// blast): the torso is heaved off its waist -- or left slumped on it -- guns tear off their
// mounts and tumble away burning, and the legs buckle, knees folding, until what stood seven
// metres tall lies in the grass burning. It smoulders a long while (FXDirector), then sinks.
// The beats come from the unit's id (CoreAt, CookOffAt, AfterAt), so the wreck, FXDirector and
// AudioDirector keep one schedule without telling each other anything.
// Presentation only: the simulation removed the Mech when it died.
using System.Collections.Generic;
using UnityEngine;
using StarForge.World;
using Unity.Scripting.LifecycleManagement;

namespace StarForge.View
{
    [NoAutoStaticsCleanup]
    public sealed class MechWreck : MonoBehaviour
    {
        public static readonly List<MechWreck> Active = new List<MechWreck>(4);

        // ------------------------------------------------------------ the schedule
        /// <summary>Seconds from the death to the core going (the throes).</summary>
        public static float CoreAt(int id) => 1.7f + 0.5f * Hash01(id, 1);
        /// <summary>Cook-offs on the standing hull during the throes, in order.</summary>
        public const int CookOffs = 5;
        public static float CookOffAt(int id, int k) => 0.2f + (CoreAt(id) - 0.55f) * (k + 0.2f + 0.6f * Hash01(id, 10 + k)) / CookOffs;
        /// <summary>Ammunition going off in the wreck after the core, in order.</summary>
        public const int Afters = 4;
        public static float AfterAt(int id, int k) => CoreAt(id) + 1.1f + 1.5f * k + 1.2f * Hash01(id, 20 + k);
        /// <summary>A stable 0..1 from the unit's id: never the match's random stream (a draw there shifts a seeded match).</summary>
        public static float Hash01(int id, int k)
        {
            uint h = (uint)id * 2654435761u ^ (uint)(k + 1) * 2246822519u;
            h ^= h >> 15; h *= 2246822519u; h ^= h >> 13; h *= 3266489917u; h ^= h >> 16;
            return (h & 0xFFFFFF) / 16777216f;
        }
        /// <summary>Whether a dying Mech's death is staged by a wreck: MechView hands it over only if it was shown.
        /// Asked on the Death event, before MechView's LateUpdate makes the wreck.</summary>
        public static bool Staged(Unit u) => u != null && u.TryGetComponent(out MechView v) && v.Shown;

        // ------------------------------------------------------------ state
        public struct FirePoint { public Transform t; public float size; }

        public int unitId, team;
        public float age;
        /// <summary>The core has gone: the pieces are rigid bodies.</summary>
        public bool Detonated => detonated;
        /// <summary>0..1 through the throes; 1 once the core has gone.</summary>
        public float Throe => detonated ? 1f : Mathf.Clamp01(age / coreAt);
        /// <summary>How hard it burns, 0..1 (from the core on).</summary>
        public float Heat => detonated ? Mathf.Clamp01(1f - Since / BurnFor) * Mathf.Clamp01(Since * 3f) : 0f;
        /// <summary>Where the reactor sits, wherever the torso has gone.</summary>
        public Vector3 ReactorPos => reactor != null ? reactor.position : transform.position;
        /// <summary>Points on the wreck that burn (the torso, the hips, torn-off guns), wherever they came to rest;
        /// size 1 is the main fire, a torn-off gun's is small.</summary>
        public readonly List<FirePoint> fires = new List<FirePoint>(8);
        /// <summary>Points on the standing hull for arcs and cook-offs (gun mounts, the torso).</summary>
        public readonly List<Transform> hullPoints = new List<Transform>(8);

        float Since => age - coreAt;

        /// <summary>For trials: how far the standing hull's lowest part is above the ground under it (0 resting,
        /// over 0 floating, under 0 sunk), from its renderers' bounds.</summary>
        public float LowestAboveGround()
        {
            float best = float.MaxValue;
            if (standing == null) return 0f;
            foreach (var r in standing.GetComponentsInChildren<Renderer>())
            {
                var b = r.bounds;
                best = Mathf.Min(best, b.min.y - map.HeightAt(new Vector2(b.center.x, b.center.z)));
            }
            return best == float.MaxValue ? 0f : best;
        }
        const float Burnt = 0.95f;      // _Damage as the core goes: the end of the throes
        const float BurnFor = 40f, LieFor = 55f, SinkFor = 7f;
        /// <summary>How far the knees give before the core goes.</summary>
        const float ThroeFold = 0.32f;

        readonly List<Rigidbody> bodies = new List<Rigidbody>(8);
        readonly List<Collider> colliders = new List<Collider>(8);
        readonly List<(Transform t, Quaternion from, Quaternion to)> folds = new List<(Transform, Quaternion, Quaternion)>();
        readonly List<(Transform t, float rest)> feet = new List<(Transform, float)>(4);
        Renderer[] renderers;
        MaterialPropertyBlock mpb;
        bool frozen, detonated;
        float sunk, sinkDepth = 8f, coreAt = 2f;

        // Kept from the unit at its death: the unit itself is destroyed 1.3 s later, before the core goes.
        Transform standing, torso, reactor;
        MapInfo map;
        MechLocomotion loco;
        Vector3 origin, k, tipAxis, vel;
        Quaternion rot;
        float lean, sag, drop, craterDrop, jolt;
        Vector3 joltAxis;
        int cookOffsDone;

        static readonly int BurnId = Shader.PropertyToID("_Burn");
        static readonly int DamageId = Shader.PropertyToID("_Damage");
        static readonly int WreckId = Shader.PropertyToID("_Wreck");
        static readonly int FlashId = Shader.PropertyToID("_FlashColor");
        static PhysicsMaterial heavyMat;

        public static void Create(MechView view, Unit unit, Transform body, Transform legs, Transform torso, Vector3 velocity, float groundBefore)
        {
            if (body == null) return;
            var go = new GameObject("Mech Wreck");
            var w = go.AddComponent<MechWreck>();
            w.Build(view, unit, body, legs, torso, velocity, groundBefore);
        }

        void Build(MechView view, Unit unit, Transform body, Transform legs, Transform torsoT, Vector3 velocity, float groundBefore)
        {
            team = unit.team;
            unitId = unit.id;
            coreAt = CoreAt(unit.id);
            // Unity's null check, not ??= (as UnitWreck and DebrisBurst): the static outlives a play
            // session while its native material does not, and the second session's wrecks had none.
            if (heavyMat == null) heavyMat = new PhysicsMaterial("Wreck Mech") { staticFriction = 0.9f, dynamicFriction = 0.7f, bounciness = 0.05f, frictionCombine = PhysicsMaterialCombine.Average, bounceCombine = PhysicsMaterialCombine.Minimum };
            map = unit.World.Map;
            loco = view.Locomotion;
            torso = torsoT;
            vel = velocity;
            origin = unit.transform.position;
            rot = unit.transform.rotation;
            // GameWorld.Kill has dug the blast's crater by now (before MechView hands the body over): the hull
            // stands on ground that is gone, so it slumps into the hole (the feet's rest heights below are
            // taken over the crater, so they measure only the knees' fold). Measured from the ground it lived
            // on the frame before (not the NavMesh, which craters never move: an old bowl or no new crater at
            // all, beside a structure, read as a drop).
            float before = float.IsNaN(groundBefore) ? map.HeightAt(unit.pos) : groundBefore;
            craterDrop = Mathf.Clamp(before - map.HeightAt(unit.pos), 0f, 2f) * 0.7f;
            k = new Vector3(unit.killDir.x, 0f, unit.killDir.y);
            if (k.sqrMagnitude < 1e-4f) k = Quaternion.Euler(0f, Random.Range(0f, 360f), 0f) * Vector3.forward;
            k.Normalize();
            // It lurches away from what killed it as it dies, a little to one side.
            Vector3 tip = Quaternion.Euler(0f, Random.Range(-35f, 35f), 0f) * k;
            tipAxis = Vector3.Cross(Vector3.up, tip).normalized;
            lean = Random.Range(6f, 10f);

            // Standing: the hull as it was, held by one root the throes shake (the unit's object goes in 1.3 s).
            // Not "Legs": IsLeg reads every ancestor's name, and a root called so left the walker's box
            // round nothing (the default half-metre bounds at its feet).
            standing = new GameObject("Standing").transform;
            standing.SetParent(transform, false);
            standing.SetPositionAndRotation(origin, rot);
            body.SetParent(standing, true);

            // The reactor point rides the torso wherever it goes.
            reactor = new GameObject("Reactor").transform;
            reactor.SetParent(torso != null ? torso : body, false);
            reactor.position = view.FramePoint("Reactor", new Vector3(0f, 1.5f, -1.4f));
            hullPoints.Add(reactor);
            if (torso != null)
                foreach (Transform c in torso)
                    if (c.name.StartsWith("MECH_W_")) hullPoints.Add(c);

            // Knees: a Strider's thighs swing forward and its shins fold back under it; an Arachnid's
            // legs lift and splay as its belly comes down. A third of it before the core, the rest after.
            if (legs != null)
                foreach (var t in legs.GetComponentsInChildren<Transform>())
                {
                    if (loco == MechLocomotion.Quad && t.name.StartsWith("Leg"))
                    {
                        Vector3 d = t.localPosition;
                        d.y = 0f;
                        Vector3 axis = Vector3.Cross(Vector3.up, d.sqrMagnitude > 1e-4f ? d.normalized : Vector3.forward);
                        folds.Add((t, t.localRotation, Quaternion.AngleAxis(-Random.Range(25f, 45f), axis) * t.localRotation));
                    }
                    else if (loco == MechLocomotion.Quad && t.name.StartsWith("Shin"))
                        folds.Add((t, t.localRotation, t.localRotation * Quaternion.Euler(Random.Range(-20f, 20f), 0f, Random.Range(-15f, 15f))));
                    else if (t.name.StartsWith("Thigh"))
                        folds.Add((t, t.localRotation, t.localRotation * Quaternion.Euler(-Random.Range(35f, 60f), Random.Range(-12f, 12f), 0f)));
                    else if (t.name.StartsWith("Shin"))
                        folds.Add((t, t.localRotation, t.localRotation * Quaternion.Euler(Random.Range(50f, 80f), 0f, 0f)));
                    else if (t.name.StartsWith("Foot"))
                        feet.Add((t, t.position.y - map.HeightAt(new Vector2(t.position.x, t.position.z))));
                }

            renderers = GetComponentsInChildren<Renderer>();
            mpb = new MaterialPropertyBlock();
            Surface();
            Active.Add(this);
        }

        /// <summary>The core goes: the hull comes apart into rigid bodies, thrown as it stood at that moment.</summary>
        void Detonate()
        {
            detonated = true;
            jolt = 0f;
            Vector3 up = Vector3.up;
            Vector3 at = standing.position;
            // What it was doing as it died hardly matters now: the blast throws it.
            Vector3 v0 = vel * 0.25f;

            // Guns first: most tear away on their own, burning where they land.
            var loose = new List<Transform>();
            if (torso != null)
                foreach (Transform c in torso)
                    if (c.name.StartsWith("MECH_W_") && Random.value < 0.75f) loose.Add(c);

            // The torso: blown off the waist more often than not, and high.
            bool torsoOff = torso != null && Random.value < 0.8f;
            if (torsoOff)
            {
                var tg = Holder("Torso", torso);
                var torsoRb = Body(tg, 9000f, 0.4f);
                torsoRb.linearVelocity = v0 + up * Random.Range(8f, 12f) + (k + Random.insideUnitSphere * 0.4f) * Random.Range(2.5f, 5f);
                torsoRb.angularVelocity = Random.insideUnitSphere * Random.Range(1.5f, 3.2f);
                tg.AddComponent<ContactRelay>().size = 2.2f;
                Fire(tg.transform, 0.6f, 1f);
            }

            foreach (var g in loose)
            {
                var hg = Holder(g.name, g);
                var rb = Body(hg, 700f, 0.8f);
                Vector3 away = g.position - at;
                away.y = 0f;
                away = away.sqrMagnitude > 0.01f ? away.normalized : Random.insideUnitSphere;
                rb.linearVelocity = v0 + up * Random.Range(7f, 14f) + (away + k * 0.4f) * Random.Range(5f, 11f);
                rb.angularVelocity = Random.insideUnitSphere * Random.Range(4f, 11f);
                hg.AddComponent<ContactRelay>().size = 0.6f;
                Fire(hg.transform, 0.2f, 0.3f);
            }

            // What is left standing: the legs (and the torso, if it stayed on), falling over.
            bool walker = loco == MechLocomotion.Biped || loco == MechLocomotion.Quad;
            // A walker's legs give way under it: the box is round the hips alone (and the
            // torso if it stayed on), so the body comes down as the knees fold, the legs
            // splaying out through the grass, instead of standing on a box the size of
            // its stride.
            var legsRb = Body(standing.gameObject, 30000f, 0.2f, walker ? (System.Func<Transform, bool>)(t => !IsLeg(t, standing)) : null);
            var lb = legsRb.GetComponent<BoxCollider>();
            if (lb != null) legsRb.centerOfMass = lb.center + Vector3.up * lb.size.y * (walker ? 0.2f : -0.2f);
            Vector3 tip = Vector3.Cross(tipAxis, Vector3.up);
            legsRb.linearVelocity = v0 + up * (walker ? 1.6f : 3.5f) + tip * 1.2f;
            legsRb.angularVelocity = tipAxis * (walker ? Random.Range(0.6f, 1.0f) : Random.Range(0.25f, 0.55f));
            standing.gameObject.AddComponent<ContactRelay>().size = 2.5f;
            Fire(standing, walker ? 4f : 2f, 0.8f);
            if (!torsoOff && torso != null) Fire(torso, 0.6f, 1f);

            // The pieces overlap where they were joined: they must not push each other apart.
            for (int i = 0; i < colliders.Count; i++)
                for (int j = i + 1; j < colliders.Count; j++)
                    Physics.IgnoreCollision(colliders[i], colliders[j]);

            // Clear of the ground (PhysX throws out a body it finds buried).
            foreach (var rb in bodies)
            {
                var c = rb.GetComponent<Collider>();
                if (c == null) continue;
                float g = map.HeightAt(new Vector2(rb.position.x, rb.position.z));
                float bottom = c.bounds.min.y;
                if (bottom < g + 0.05f) rb.transform.position += Vector3.up * (g + 0.05f - bottom);
            }

            if (lb != null) sinkDepth = lb.size.y + 1f;
            renderers = GetComponentsInChildren<Renderer>();
        }

        GameObject Holder(string name, Transform part)
        {
            var g = new GameObject(name);
            g.transform.SetParent(transform, false);
            g.transform.SetPositionAndRotation(part.position, part.rotation);
            part.SetParent(g.transform, true);
            return g;
        }

        static bool IsLeg(Transform t, Transform stop)
        {
            for (; t != null && t != stop; t = t.parent)
                if (t.name.StartsWith("Thigh") || t.name.StartsWith("Shin") || t.name.StartsWith("Foot") || t.name.StartsWith("Leg")) return true;
            return false;
        }

        Rigidbody Body(GameObject g, float mass, float shrink, System.Func<Transform, bool> include = null)
        {
            var b = LocalBounds(g.transform, include);
            var box = g.AddComponent<BoxCollider>();
            box.center = b.center;
            box.size = new Vector3(Mathf.Max(0.2f, b.size.x * (1f - shrink * 0.3f)), Mathf.Max(0.2f, b.size.y), Mathf.Max(0.2f, b.size.z * (1f - shrink * 0.3f)));
            box.sharedMaterial = heavyMat;
            colliders.Add(box);
            var rb = g.AddComponent<Rigidbody>();
            rb.mass = mass;
            rb.interpolation = RigidbodyInterpolation.Interpolate;
            rb.maxDepenetrationVelocity = 2f;
            rb.linearDamping = 0.05f;
            rb.angularDamping = 0.3f;
            bodies.Add(rb);
            return rb;
        }

        void Fire(Transform on, float up, float size)
        {
            var f = new GameObject("Fire").transform;
            f.SetParent(on, false);
            f.localPosition = Vector3.up * up;
            fires.Add(new FirePoint { t = f, size = size });
        }

        void OnDestroy() => Active.Remove(this);

        void Update()
        {
            float dt = Time.deltaTime;
            if (dt <= 0f) return;
            age += dt;
            if (!detonated)
            {
                Throes(dt);
                if (age >= coreAt) Detonate();
            }
            else
            {
                float fk = ThroeFold + (1f - ThroeFold) * Ease(Since / 0.9f);
                foreach (var (t, from, to) in folds) if (t != null) t.localRotation = Quaternion.Slerp(from, to, fk);
                if (!frozen)
                {
                    bool still = true;
                    foreach (var rb in bodies)
                        if (rb != null && !rb.IsSleeping() && (rb.linearVelocity.sqrMagnitude > 0.02f || rb.angularVelocity.sqrMagnitude > 0.02f)) { still = false; break; }
                    if ((still && Since > 3f) || Since > 9f) Freeze();
                }
            }
            Surface();
            if (Since > LieFor)
            {
                if (!frozen) Freeze();
                float step = sinkDepth / SinkFor * dt;
                sunk += step;
                transform.position += Vector3.down * step;
                if (sunk >= sinkDepth) Destroy(gameObject);
            }
        }

        static float Ease(float x) { x = Mathf.Clamp01(x); return 1f - (1f - x) * (1f - x); }

        /// <summary>Dying on its feet: it shakes harder as the core runs away, sags as the knees give,
        /// leans away from what killed it, and lurches at each cook-off (the beats FXDirector bursts).</summary>
        void Throes(float dt)
        {
            float x = Mathf.Clamp01(age / coreAt);
            while (cookOffsDone < CookOffs && age >= CookOffAt(unitId, cookOffsDone))
            {
                cookOffsDone++;
                jolt += Random.Range(2.5f, 4.5f);
                joltAxis = (Random.insideUnitSphere + tipAxis).normalized;
            }
            // A jolt dies in about a fifth of a second (framerate-independent, and long frames at 8x are fine).
            jolt *= Mathf.Exp(-dt * 11f);

            float fk = ThroeFold * x * x;
            foreach (var (t, from, to) in folds) if (t != null) t.localRotation = Quaternion.Slerp(from, to, fk);

            // How far it has sunk: a biped's feet stay on the ground as its knees bend; the rest settle a little.
            // (the crater's drop is apart and counts toward it: the larger of the two, not both)
            float target = Mathf.Max(0f, (loco == MechLocomotion.Quad ? 0.35f * x * x : loco == MechLocomotion.Biped ? 0f : 0.15f * x) - drop);
            float shake = (0.03f + 0.09f * x * x) * Mathf.Min(1f, 0.4f + jolt * 0.2f);
            float n = age * 23f;
            Vector3 jitter = new Vector3(Mathf.PerlinNoise(n, 0.31f) - 0.5f, (Mathf.PerlinNoise(0.77f, n) - 0.5f) * 0.4f, Mathf.PerlinNoise(n * 0.9f, n + 5f) - 0.5f) * (2f * shake);
            Quaternion wobble = Quaternion.Euler((Mathf.PerlinNoise(n * 0.8f, 3.1f) - 0.5f) * 3.5f * x, 0f, (Mathf.PerlinNoise(6.2f, n * 0.8f) - 0.5f) * 3.5f * x);
            Quaternion tilt = Quaternion.AngleAxis(lean * x * x, tipAxis) * Quaternion.AngleAxis(jolt, joltAxis);
            drop = Mathf.MoveTowards(drop, craterDrop, dt * 3f);
            standing.SetPositionAndRotation(origin + Vector3.down * (sag + drop) + jitter, tilt * wobble * rot);
            if (loco == MechLocomotion.Biped && feet.Count > 0)
            {
                // Lower the hips until the lowest foot is back on the ground as it was (the knees fold); the
                // crater's drop is apart, so it is added back.
                float over = float.MaxValue;
                foreach (var (t, rest) in feet)
                    if (t != null) over = Mathf.Min(over, t.position.y - map.HeightAt(new Vector2(t.position.x, t.position.z)) - rest);
                if (over < float.MaxValue) target = Mathf.Max(0f, sag + over + drop);
            }
            sag = Mathf.MoveTowards(sag, Mathf.Min(target, 1.2f), dt * 1.5f);
        }

        void Freeze()
        {
            frozen = true;
            foreach (var rb in bodies)
            {
                if (rb == null) continue;
                rb.interpolation = RigidbodyInterpolation.None;
                rb.isKinematic = true;
            }
            foreach (var c in colliders) if (c != null) c.enabled = false;
        }

        void Surface()
        {
            float burn, damage;
            Color flash = Color.black;
            if (!detonated)
            {
                // The core running away: the cracks glow brighter and brighter and the hull pulses
                // blue-white, faster as the end nears.
                float x = Mathf.Clamp01(age / coreAt);
                float pulse = 0.5f + 0.5f * Mathf.Sin(age * Mathf.Lerp(14f, 60f, x * x));
                burn = (0.08f + 0.3f * x * x) * (0.85f + 0.3f * pulse);
                damage = Mathf.Lerp(0.85f, 0.95f, x);   // from MechView's at hp 0, so the cracks do not cool at the death
                flash = new Color(0.35f, 0.55f, 1f) * (0.08f + 0.32f * x * x) * pulse;
            }
            else
            {
                // A dull glow in the cracks for the first seconds after, not a hull of lava.
                float s = Since;
                burn = Mathf.Lerp(0.35f, 0.16f, Mathf.Clamp01(s / 1.2f)) * (1f - Mathf.Clamp01(s / 9f));
                damage = Burnt * Mathf.Lerp(1f, 0.6f, Mathf.Clamp01(s / (BurnFor * 0.6f)));
            }
            foreach (var r in renderers)
            {
                if (r == null) continue;
                r.GetPropertyBlock(mpb);
                mpb.SetFloat(BurnId, burn);
                mpb.SetFloat(DamageId, damage);
                // As black as the core burnt it, for good (as UnitWreck): by _Damage alone it went pale as it cooled.
                mpb.SetFloat(WreckId, detonated ? Burnt : 0f);
                mpb.SetColor(FlashId, flash);
                r.SetPropertyBlock(mpb);
            }
        }

        static Bounds LocalBounds(Transform space, System.Func<Transform, bool> include = null)
        {
            bool any = false;
            var b = new Bounds(Vector3.up * 0.5f, Vector3.one * 0.5f);
            foreach (var mf in space.GetComponentsInChildren<MeshFilter>())
            {
                if (include != null && !include(mf.transform)) continue;
                var m = mf.sharedMesh;
                if (m == null) continue;
                var mb = m.bounds;
                var toSpace = space.worldToLocalMatrix * mf.transform.localToWorldMatrix;
                for (int i = 0; i < 8; i++)
                {
                    var c = mb.center + Vector3.Scale(mb.extents, new Vector3((i & 1) == 0 ? -1f : 1f, (i & 2) == 0 ? -1f : 1f, (i & 4) == 0 ? -1f : 1f));
                    var p = toSpace.MultiplyPoint3x4(c);
                    if (!any) { b = new Bounds(p, Vector3.zero); any = true; }
                    else b.Encapsulate(p);
                }
            }
            return b;
        }
    }
}
