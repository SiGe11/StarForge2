// DebrisBurst.cs — a destroyed structure's pre-cut chunks (SF_*_CHUNKS.fbx):
// thrown apart by the blast glowing hot, left to tumble and settle on the
// terrain while they cool to char, then sunk out of sight. Presentation only.
//
// The chunks are rigid bodies on the terrain collider. The structure's own blast
// throws them (AddExplosionForce from low in the building, so they fly up and out),
// later blasts nearby shove the ones still loose (Blast), each hard landing throws
// up dust (ContactRelay), and FXDirector trails smoke and embers off the hot ones
// while they fly.
using System.Collections.Generic;
using UnityEngine;
using Unity.Scripting.LifecycleManagement;

namespace StarForge.View
{
    [NoAutoStaticsCleanup]
    public sealed class DebrisBurst : MonoBehaviour
    {
        /// <summary>Bursts on the field (FXDirector trails smoke off their chunks).</summary>
        public static readonly List<DebrisBurst> Active = new List<DebrisBurst>(8);

        public float outward = 6f;
        public float upward = 7f;
        public float spin = 5f;
        public float settleTime = 5f;
        public float sinkTime = 3f;

        Rigidbody[] bodies;
        Renderer[] renderers;
        MaterialPropertyBlock mpb;
        float age, settleAt = -1f;
        bool frozen;

        public float Age => age;
        public bool Frozen => frozen;
        public Rigidbody[] Bodies => bodies;
        /// <summary>How hot the chunks still are, 1 at the blast.</summary>
        public float Heat => Mathf.Clamp01(1f - age / (settleTime * 0.6f));

        static readonly int BurnId = Shader.PropertyToID("_Burn");
        static PhysicsMaterial rubble, heavyRubble;

        /// <param name="unitId">The structure's id: its heaviest chunks are thrown to where the world has them land
        /// (GameWorld.Rubble, backlog 50); -1 for none.</param>
        public void Launch(Vector3 origin, int unitId = -1)
        {
            bodies = GetComponentsInChildren<Rigidbody>();
            renderers = GetComponentsInChildren<Renderer>();
            heavy = !FXDirector.LegacyFireDebris;
            // Broken masonry and plate: grips the ground, barely bounces.
            // Unity's null check, not ??=: the static outlives a play session (no domain
            // reload) while the native material it points at may not.
            if (rubble == null)
                rubble = new PhysicsMaterial("Rubble")
                {
                    staticFriction = 0.8f, dynamicFriction = 0.6f, bounciness = 0.12f,
                    frictionCombine = PhysicsMaterialCombine.Average, bounceCombine = PhysicsMaterialCombine.Minimum
                };
            if (heavyRubble == null)
                heavyRubble = new PhysicsMaterial("Heavy rubble")
                {
                    staticFriction = 0.95f, dynamicFriction = 0.75f, bounciness = 0.04f,
                    frictionCombine = PhysicsMaterialCombine.Average, bounceCombine = PhysicsMaterialCombine.Minimum
                };
            settleAt = settleTime;
            // Weight (backlog 20): the median chunk is the yardstick; a slab heavier than it leaves slower and
            // turns slower, a splinter a little faster. Mass alone changes nothing in PhysX (all fall alike),
            // so the weight shows in the throw, the spin, a stronger pull down and a dead landing.
            float median = 1f;
            if (heavy && bodies.Length > 0)
            {
                var masses = new float[bodies.Length];
                for (int i = 0; i < bodies.Length; i++) masses[i] = bodies[i].mass;
                System.Array.Sort(masses);
                median = Mathf.Max(1f, masses[masses.Length / 2]);
            }
            foreach (var rb in bodies)
            {
                var col = rb.GetComponent<Collider>();
                if (col != null) col.sharedMaterial = heavy ? heavyRubble : rubble;
                var relay = rb.gameObject.AddComponent<ContactRelay>();
                var b = col != null ? col.bounds : new Bounds(rb.worldCenterOfMass, Vector3.one);
                relay.size = Mathf.Max(b.extents.x, b.extents.z);
                if (heavy && col != null) LiftClear(rb, b);
                relay.minSpeed = heavy ? 2.5f : 3f;
                float k = 1f;
                if (heavy)
                {
                    k = Mathf.Clamp(Mathf.Pow(median / rb.mass, 0.18f), 0.55f, 1.2f);
                    relay.weight = Mathf.Clamp01(rb.mass / (median * 4f)) * 0.6f + 0.4f;
                    rb.linearDamping = 0.02f;   // the prefab's 0.2 held them up like cardboard
                    rb.angularDamping = Mathf.Lerp(0.6f, 1.4f, 1f - k / 1.2f);
                }

                // Up and out from low in the building, the upper chunks furthest: the
                // velocity it would give a unit mass, so a slab and a splinter fly alike
                // (but for the weight's k above).
                Vector3 away = rb.worldCenterOfMass - origin;
                away.y = 0f;
                if (away.sqrMagnitude < 1e-4f) away = new Vector3(Random.Range(-1f, 1f), 0f, Random.Range(-1f, 1f));
                // Under the stronger pull a throw needs sqrt(Gravity) more speed to carry as far; the heavy are
                // given less than that, so they go up less and come down sooner.
                float boost = heavy ? Mathf.Sqrt(Gravity) * 0.9f : 1f;
                rb.linearVelocity = (away.normalized * outward * Random.Range(0.5f, 1.2f) + Vector3.up * upward * Random.Range(0.4f, 1.1f)) * (k * boost);
                rb.angularVelocity = Random.insideUnitSphere * spin * (heavy ? k * k * 0.8f : 1f);
            }
            if (heavy && unitId >= 0) AimAtRubble(unitId);
            Active.Add(this);
        }

        /// <summary>Out of the ground before it is thrown: a house stands level on ground that may rise 1.3 m under it,
        /// and a chunk thrown from inside the terrain stuck where it was or fell through.</summary>
        static void LiftClear(Rigidbody rb, Bounds b)
        {
            var map = StarForge.World.MapInfo.Instance;
            if (map == null) return;
            float g = map.HeightAt(new Vector2(b.center.x, b.center.z));
            for (int i = 0; i < 4; i++)
                g = Mathf.Max(g, map.HeightAt(new Vector2((i & 1) == 0 ? b.min.x : b.max.x, (i & 2) == 0 ? b.min.z : b.max.z)));
            float up = g + 0.05f - b.min.y;
            if (up <= 0f) return;
            // Both: the aim reads the body's own place this frame, before the transform reaches it.
            rb.position = rb.transform.position = rb.transform.position + Vector3.up * up;
        }

        static readonly List<StarForge.World.GameWorld.RubbleFall> falls = new List<StarForge.World.GameWorld.RubbleFall>(8);
        Rigidbody[] aimBodies;
        Vector3[] aimAt;
        float[] aimDue, aimDist, aimLate, aimVy;

        /// <summary>The heaviest chunks go where the world lands its rubble (GameWorld.PlanRubble, heaviest first):
        /// a ballistic throw under the stronger pull, timed to the world's due time. What hurts is the world's;
        /// this makes the drawn chunk come down on it.</summary>
        void AimAtRubble(int unitId)
        {
            var w = StarForge.World.GameWorld.Instance;
            if (w == null || bodies.Length == 0) return;
            falls.Clear();
            foreach (var f in w.Rubble) if (f.unitId == unitId && !f.landed) falls.Add(f);
            if (falls.Count == 0) return;
            var order = (Rigidbody[])bodies.Clone();
            System.Array.Sort(order, (a, b) => b.mass.CompareTo(a.mass));
            int n = Mathf.Min(falls.Count, order.Length);
            aimBodies = new Rigidbody[n]; aimAt = new Vector3[n];
            aimDue = new float[n]; aimDist = new float[n]; aimLate = new float[n]; aimVy = new float[n];
            float g = -Physics.gravity.y * Gravity;
            // The world steps at most 0.1 s a frame while physics runs the whole scaled frame (above ~6x at 60 fps
            // the world lags): a world interval is that much longer in physics time.
            float dtScaled = Mathf.Max(1e-4f, Time.deltaTime);
            float toPhysics = dtScaled / Mathf.Min(dtScaled, 0.1f);
            for (int i = 0; i < n; i++)
            {
                var rb = order[i];
                var f = falls[i];
                float t = Mathf.Max(0.35f, (f.due - w.time) * toPhysics);
                Vector3 to = f.at + Vector3.up * 0.4f;
                Vector3 v = (to - rb.worldCenterOfMass) / t;
                v.y += 0.5f * g * t;
                rb.linearVelocity = v;
                aimBodies[i] = rb; aimAt[i] = f.at; aimDue[i] = f.due; aimDist[i] = -1f;
            }
            for (int i = 0; i < n; i++) PassThrough(i, true);
        }

        /// <summary>An aimed chunk passes through the burst's others until it is down: their boxes overlap in the
        /// standing house, and pushed apart the aimed ones came down 6-11 m off the point that hurts. Down, it meets
        /// them again, but for one it lies in (PhysX would throw the two apart) or one still on its own way.</summary>
        void PassThrough(int i, bool on)
        {
            var c = aimBodies[i] != null ? aimBodies[i].GetComponent<Collider>() : null;
            if (c == null) return;
            foreach (var rb in bodies)
            {
                if (rb == null || rb == aimBodies[i]) continue;
                var o = rb.GetComponent<Collider>();
                if (o == null) continue;
                if (!on)
                {
                    int j = System.Array.IndexOf(aimBodies, rb);
                    if ((j >= 0 && aimDist[j] < 0f) || c.bounds.Intersects(o.bounds)) continue;
                }
                Physics.IgnoreCollision(c, o, on);
            }
        }

        /// <summary>Chunks thrown at the world's rubble points (the trial reads these).</summary>
        public int Aimed => aimBodies?.Length ?? 0;
        /// <summary>Per aimed chunk: how far from its point it first came down (m) and how late against the world's
        /// time (s), or "-" if it has not landed.</summary>
        public string AimReport()
        {
            if (aimBodies == null) return "none";
            var sb = new System.Text.StringBuilder();
            for (int i = 0; i < aimBodies.Length; i++)
            {
                if (aimDist[i] >= 0f) { sb.Append($"{aimDist[i]:0.0}m/{aimLate[i]:+0.00;-0.00}s "); continue; }
                var rb = aimBodies[i];
                if (rb == null) { sb.Append("- "); continue; }
                var p = rb.worldCenterOfMass - aimAt[i];
                sb.Append($"-(now {new Vector2(p.x, p.z).magnitude:0.0}m off, {p.y:0.0}m up, falling {-rb.linearVelocity.y:0.0}, fastest {-aimVy[i]:0.0}) ");
            }
            return sb.ToString();
        }

        void TrackAimed()
        {
            var w = StarForge.World.GameWorld.Instance;
            for (int i = 0; i < aimBodies.Length; i++)
            {
                var rb = aimBodies[i];
                if (rb == null || aimDist[i] >= 0f) continue;
                float vy = rb.linearVelocity.y;
                if (aimVy[i] < -1f && vy > -0.2f)
                {
                    var p = rb.worldCenterOfMass;
                    aimDist[i] = new Vector2(p.x - aimAt[i].x, p.z - aimAt[i].z).magnitude;
                    aimLate[i] = w != null ? w.time - aimDue[i] : 0f;
                    PassThrough(i, false);
                }
                aimVy[i] = Mathf.Min(aimVy[i], vy);   // the fastest fall so far: one that tips as it lands slows over several steps
            }
        }

        /// <summary>The stronger pull on a thrown chunk (backlog 20): falling at 1 g a building's pieces hung in
        /// the air like confetti from the RTS camera.</summary>
        const float Gravity = 1.9f;
        bool heavy;

        void FixedUpdate()
        {
            if (!heavy || frozen || bodies == null) return;
            if (aimBodies != null) TrackAimed();
            var extra = Physics.gravity * (Gravity - 1f);
            foreach (var rb in bodies)
                if (rb != null && !rb.isKinematic) rb.AddForce(extra, ForceMode.Acceleration);
        }

        /// <summary>A blast nearby shoves the chunks still loose, the lighter ones further.</summary>
        public static void Blast(Vector3 at, float radius, float strength)
        {
            foreach (var d in Active)
            {
                if (d == null || d.frozen || d.bodies == null) continue;
                // Too near the end to be thrown and land again before it settles: left alone,
                // rather than frozen in mid-air when its time runs out.
                if (d.age + 2.5f > d.settleTime + 6f) continue;
                bool hit = false;
                foreach (var rb in d.bodies)
                {
                    if (rb == null || rb.isKinematic) continue;
                    if ((rb.worldCenterOfMass - at).sqrMagnitude > radius * radius) continue;
                    float light = Mathf.Clamp(200f / rb.mass, 0.25f, 1f);
                    rb.AddExplosionForce(strength * light, at, radius, 0.7f, ForceMode.VelocityChange);
                    rb.AddTorque(Random.insideUnitSphere * strength * light * 0.6f, ForceMode.VelocityChange);
                    hit = true;
                }
                // Thrown again, it settles again -- never past six seconds beyond its time (the
                // guard above), or a fight going on beside it would keep it simulating for ever.
                if (hit) d.settleAt = Mathf.Max(d.settleAt, d.age + 2.5f);
            }
        }

        void OnDestroy() => Active.Remove(this);

        void Update()
        {
            age += Time.deltaTime;
            if (settleAt < 0f) settleAt = settleTime;   // not launched (placed by hand)
            mpb ??= new MaterialPropertyBlock();
            float burn = Mathf.Lerp(0.95f, 0.4f, Mathf.Clamp01(age / settleTime));
            if (renderers != null)
                foreach (var r in renderers)
                {
                    if (r == null) continue;
                    r.GetPropertyBlock(mpb);
                    mpb.SetFloat(BurnId, burn);
                    r.SetPropertyBlock(mpb);
                }

            if (!frozen && age > settleAt)
            {
                // Settled: stop simulating, then sink into the ground.
                frozen = true;
                if (bodies != null)
                    foreach (var rb in bodies)
                    {
                        rb.interpolation = RigidbodyInterpolation.None;
                        rb.isKinematic = true;
                        var c = rb.GetComponent<Collider>();
                        if (c != null) c.enabled = false;
                    }
            }
            if (frozen) transform.position += Vector3.down * (Time.deltaTime * 1.4f);
            if (age > settleAt + sinkTime) Destroy(gameObject);
        }
    }
}
