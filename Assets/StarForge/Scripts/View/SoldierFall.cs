// SoldierFall.cs -- how a rigged soldier goes down: the first moments of a fall as a clip
// (Tools/blender/build_soldier_rig.py: FallBack, FallBuckle, FallFront), then a limp body that keeps
// the speed every limb had in the clip, so the ground under him has the last word. Thrown by a burst,
// shot low or lying he goes limp at once. UnitWreck owns it and does the rest (shoves, freezing,
// sinking). Presentation only.
//
// The living soldier's skeleton is hidden inside the engine (optimised hierarchy, one exposed bone);
// only a man seen to die has his bones made into transforms, for as long as his body lies there.
using UnityEngine;
using StarForge.Sim;
using StarForge.World;

namespace StarForge.View
{
    public sealed class SoldierFall
    {
        static readonly int FallBack = Animator.StringToHash("FallBack"), FallBuckle = Animator.StringToHash("FallBuckle"),
            FallFront = Animator.StringToHash("FallFront");
        static readonly int DamageId = Shader.PropertyToID("_Damage"), FlashId = Shader.PropertyToID("_FlashColor"), BurnId = Shader.PropertyToID("_Burn");
        // Kilograms, armour and all, by SoldierBones.Order. The arms are heavier than a man's: at a tenth of the trunk
        // they were folded over backwards when it landed on them.
        static readonly float[] Mass = { 18f, 30f, 12f, 10f, 12f, 10f, 9f, 8f, 9f, 8f, 6f };
        // The chest this low over the ground and the clip has done its part: from there he only lies down (standing
        // it is at 1.16 m; the clips pass this at 0.42-0.49 s).
        const float LimpBelow = 0.9f, LimpBy = 0.6f, BlendIn = 0.1f;
        const float TurnFor = 0.25f, TurnMost = 45f;
        const float MaxSpeed = 7f, MaxSpin = 9f;

        public readonly Transform Root;
        /// <summary>Upright as he is in the bind pose, riding his chest (the cape's anchor): his facing and lean.</summary>
        public readonly Transform Frame;
        public bool Limp { get; private set; }
        /// <summary>Which way he went down, for the checks.</summary>
        public string How { get; private set; }
        /// <summary>By SoldierBones.Order once limp.</summary>
        public Rigidbody[] Bodies { get; private set; }
        public Collider[] Colliders { get; private set; }

        readonly Animator anim;
        readonly SoldierBones data;
        readonly SkinnedMeshRenderer smr;
        readonly Transform[] bones;
        readonly Vector3[] lastPos;
        readonly Quaternion[] lastRot;
        readonly MapInfo map;
        // By body: its joint, and for knees and elbows the fold: about which axis (the upper bone's space), from the
        // line of the upper bone to that of the lower (each in its own space).
        Joint[] joints;
        readonly Vector3[] foldAxis = new Vector3[11], seat = new Vector3[11], upperLine = new Vector3[11], lowerLine = new Vector3[11];
        Material surface;
        float shownDamage = -1f;
        Vector3 drift;
        float lift, raised, age, turnLeft, playing = 1f;
        bool sampled;

        /// <summary>The man's rig, taken from his unit. Null if this prefab has no bone table (built before it).</summary>
        public static SoldierFall Take(Transform root, Animator anim, SkinnedMeshRenderer smr, Transform frame, Material surface, MapInfo map)
        {
            var data = root.GetComponent<SoldierBones>();
            if (data == null || data.names == null || data.names.Length != SoldierBones.Order.Length || frame == null || anim == null) return null;
            // His bones as transforms. The call starts the Animator over: what it was playing is put back.
            int layers = anim.layerCount;
            var at = new AnimatorStateInfo[layers];
            var weight = new float[layers];
            for (int l = 0; l < layers; l++)
            {
                at[l] = anim.IsInTransition(l) ? anim.GetNextAnimatorStateInfo(l) : anim.GetCurrentAnimatorStateInfo(l);
                weight[l] = anim.GetLayerWeight(l);
            }
            float mx = anim.GetFloat(SoldierRigView.MoveX), mz = anim.GetFloat(SoldierRigView.MoveZ), ay = anim.GetFloat(SoldierRigView.AimYaw);
            // The exposed chest is replaced with the rest: the anchor (his cape, his hat) waits on the root.
            Vector3 framePos = frame.localPosition; Quaternion frameRot = frame.localRotation; Vector3 frameScale = frame.localScale;
            frame.SetParent(root, true);
            AnimatorUtility.DeoptimizeTransformHierarchy(anim.gameObject);
            anim.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            var bones = new Transform[data.names.Length];
            for (int i = 0; i < bones.Length; i++)
                if ((bones[i] = SoldierRigView.Find(root, data.names[i])) == null) { Object.Destroy(root.gameObject); return null; }
            frame.SetParent(bones[SoldierBones.Chest], false);
            frame.localPosition = framePos; frame.localRotation = frameRot; frame.localScale = frameScale;
            anim.SetFloat(SoldierRigView.MoveX, mx); anim.SetFloat(SoldierRigView.MoveZ, mz); anim.SetFloat(SoldierRigView.AimYaw, ay);
            for (int l = 0; l < layers; l++)
            {
                anim.SetLayerWeight(l, weight[l]);
                if (at[l].fullPathHash != 0 && l != SoldierRigView.AimLayer) anim.Play(at[l].fullPathHash, l, at[l].normalizedTime);
            }
            anim.Update(0f);
            // His box goes where his hips go: the root stays where he was hit, and a man thrown far was culled in view.
            smr.rootBone = bones[SoldierBones.Hips];
            return new SoldierFall(root, anim, smr, frame, surface, map, data, bones);
        }

        SoldierFall(Transform root, Animator a, SkinnedMeshRenderer s, Transform frame, Material own, MapInfo m, SoldierBones d, Transform[] b)
        {
            Root = root; anim = a; smr = s; Frame = frame; surface = own; map = m; data = d; bones = b;
            lastPos = new Vector3[b.Length];
            lastRot = new Quaternion[b.Length];
            lift = root.position.y - map.HeightAt(new Vector2(root.position.x, root.position.z));
        }

        public Vector3 ChestAt => bones[SoldierBones.Chest].position;

        /// <summary>He is hit: <paramref name="k"/> the way it pushed him (flat, unit length), <paramref name="force"/>
        /// 0 a rifle round .. 1 a shell beside him, <paramref name="low"/> crouched, lying or wounded, <paramref name="vel"/>
        /// how he was moving.</summary>
        public void Hit(Vector3 k, float force, Posture posture, bool wounded, Vector3 vel)
        {
            Vector3 fwd = Root.forward;
            if (posture == Posture.Prone || wounded)
            {
                How = "lying";
                GoLimp(p => vel * 0.3f + k * (0.3f + 1.6f * force) + Vector3.up * (1.4f * force), Vector3.zero);
                return;
            }
            if (force >= 0.6f || posture == Posture.Crouch)
            {
                // Over about his feet, away from it: the higher on him, the faster (spun about his middle his feet dug in).
                How = force >= 0.6f ? "thrown" : "crouched";
                Vector3 fall = Quaternion.Euler(0f, Random.Range(-28f, 28f), 0f) * k;
                Vector3 spin = Vector3.Cross(Vector3.up, fall) * ((posture == Posture.Crouch ? 1.6f : 2.2f) + 2.4f * force)
                             + Vector3.up * Random.Range(-1.5f, 1.5f) * (0.3f + force);
                Vector3 feet = Root.position, all = vel * 0.6f + k * (0.2f + 2.6f * force) + Vector3.up * (0.1f + 1.7f * force);
                GoLimp(p => all + Vector3.Cross(spin, p - feet), spin);
                return;
            }
            float along = Vector3.Dot(k, fwd);
            bool running = Vector3.Dot(vel, fwd) > 3f;   // his own pace takes a running man over forward
            int clip;
            Vector3 face = fwd;
            if (running || along > 0.4f) { clip = FallFront; How = "forward"; face = running ? fwd : k; }
            else if (along < -0.4f && (force >= 0.3f || Random.value < 0.35f)) { clip = FallBack; How = "back"; face = -k; playing = Mathf.Lerp(0.75f, 1f, force * 2f); }
            else { clip = FallBuckle; How = "buckled"; }
            turnLeft = Mathf.Clamp(Vector3.SignedAngle(fwd, face, Vector3.up), -TurnMost, TurnMost);
            playing *= Random.Range(0.92f, 1.1f);
            drift = vel * 0.7f + k * (0.25f + 1.2f * force);
            drift.y = 0f;
            anim.speed = playing;
            // Buckling, the clip stands stunned a moment first: longer than a round takes.
            anim.CrossFadeInFixedTime(clip, BlendIn, 0, clip == FallBuckle ? 0.12f : 0f);
        }

        /// <summary>From UnitWreck's LateUpdate, the pose of this frame being there. True on the frame he goes limp.</summary>
        public bool Tick(float dt)
        {
            if (Limp || dt <= 0f) return false;
            age += dt;
            for (int l = 1; l < anim.layerCount; l++) anim.SetLayerWeight(l, Mathf.MoveTowards(anim.GetLayerWeight(l), 0f, dt / BlendIn));
            float turn = age < TurnFor ? turnLeft * dt / TurnFor : 0f;
            var at = Root.position + drift * dt;
            drift *= Mathf.Exp(-3f * dt);
            at.y = map.HeightAt(new Vector2(at.x, at.z)) + lift;
            Root.SetPositionAndRotation(at, Quaternion.Euler(0f, turn, 0f) * Root.rotation);
            StraightenKnees();
            // The clips were made for a flat floor and go a hand's breadth under it: he is kept on this ground, or the
            // limp body starts inside it and is thrown out.
            float under = 0f;
            for (int i = 0; i < SoldierBones.Gun; i++)
            {
                Vector3 h = data.size[i] * 0.5f, c = bones[i].TransformPoint(data.centre[i]);
                Vector3 x = bones[i].right * h.x, y = bones[i].up * h.y, z = bones[i].forward * h.z;
                float low = c.y - Mathf.Abs(x.y) - Mathf.Abs(y.y) - Mathf.Abs(z.y);
                under = Mathf.Max(under, map.HeightAt(new Vector2(c.x, c.z)) - low);
            }
            raised = Mathf.MoveTowards(raised, under, 3f * dt);
            Root.position += Vector3.up * raised;
            float up = ChestAt.y - map.HeightAt(new Vector2(ChestAt.x, ChestAt.z));
            if (sampled && ((up < LimpBelow && age * playing > 0.15f) || age * playing > LimpBy))
            {
                var v = new Vector3[bones.Length];
                var w = new Vector3[bones.Length];
                for (int i = 0; i < bones.Length; i++)
                {
                    v[i] = Vector3.ClampMagnitude((bones[i].position - lastPos[i]) / dt, MaxSpeed);
                    (bones[i].rotation * Quaternion.Inverse(lastRot[i])).ToAngleAxis(out float deg, out Vector3 axis);
                    if (deg > 180f) deg -= 360f;
                    w[i] = float.IsInfinity(axis.x) ? Vector3.zero : Vector3.ClampMagnitude(axis * (deg * Mathf.Deg2Rad / dt), MaxSpin);
                }
                GoLimp(null, Vector3.zero, v, w);
                return true;
            }
            for (int i = 0; i < bones.Length; i++) { lastPos[i] = bones[i].position; lastRot[i] = bones[i].rotation; }
            sampled = true;
            return false;
        }

        /// <summary>KayKit's buckling man has a knee pushed 25 degrees through straight, and gone limp like that it could
        /// stay so under his weight: taken out of the pose, so he never has it.</summary>
        void StraightenKnees()
        {
            for (int i = 3; i <= 5; i += 2)
            {
                int p = data.parents[i];
                var thigh = bones[p].rotation * Quaternion.Inverse(data.restRot[p]);
                Vector3 axis = thigh * Vector3.right, shin = bones[i].rotation * Quaternion.Inverse(data.restRot[i]) * Vector3.down;
                float bend = Vector3.SignedAngle(thigh * Vector3.down, Vector3.ProjectOnPlane(shin, axis), axis);
                if (bend < 0f && bend > -90f) bones[i].rotation = Quaternion.AngleAxis(-bend, axis) * bones[i].rotation;
            }
        }

        /// <summary>Every physics step while he moves: a knee or an elbow the trunk's weight has forced past straight is
        /// turned back (under a heavy kit the solver loses a hinge's limit: elbows stood 85 degrees over).</summary>
        public void HoldHinges()
        {
            for (int i = 3; i <= 9; i += 2)
            {
                Rigidbody upper = Bodies[data.parents[i]], lower = Bodies[i];
                Vector3 axis = upper.rotation * foldAxis[i];
                float bend = Vector3.SignedAngle(upper.rotation * upperLine[i], lower.rotation * lowerLine[i], axis);
                if (bend > -8f || bend < -170f) continue;
                lower.rotation = Quaternion.AngleAxis(Mathf.Min(-bend, 8f), axis) * lower.rotation;   // in steps: at once it kicked him
                float over = Vector3.Dot(lower.angularVelocity - upper.angularVelocity, axis);
                if (over < 0f) lower.angularVelocity -= axis * over;
            }
        }

        /// <summary>0 loose .. 1 stiff: what is left in his limbs dies away. Written every step, so a man thrown again is loose.</summary>
        public void Calm(float share)
        {
            for (int i = 0; i < Bodies.Length; i++)
            {
                Bodies[i].linearDamping = 0.05f + 5f * share;
                Bodies[i].angularDamping = (i <= SoldierBones.Chest ? 0.6f : 1.2f) + 12f * share;
            }
        }

        /// <summary>A burst beside a man still going down.</summary>
        public void LimpNow()
        {
            if (Limp) return;
            var v = drift;
            GoLimp(p => v, Vector3.zero);
        }

        /// <summary>His own limbs go through each other, all but the shins. Asked again whenever the colliders have been
        /// off: Unity forgets it with them.</summary>
        public void OwnLimbsPass()
        {
            for (int a = 0; a < Colliders.Length; a++)
                for (int b = a + 1; b < Colliders.Length; b++)
                    if (!(a == 3 && b == 5)) Physics.IgnoreCollision(Colliders[a], Colliders[b]);
        }

        void GoLimp(System.Func<Vector3, Vector3> speed, Vector3 spin, Vector3[] v = null, Vector3[] w = null)
        {
            Limp = true;
            anim.enabled = false;
            int n = bones.Length;
            // The joints take their middle from how the bones stand when they are made: made in the bind pose,
            // the limits are the body's own whatever he was doing, and then he is put back as he was.
            var pos = new Vector3[n];
            var rot = new Quaternion[n];
            for (int i = 0; i < n; i++) { pos[i] = bones[i].position; rot[i] = bones[i].rotation; }
            joints = new Joint[n];
            // Between hips and chest there is a spine with no body: bent, it holds the chest elsewhere than in the bind
            // pose, and hung from there the trunk jumped 12 cm. Every joint sits where it is now.
            for (int i = 0; i < n; i++) if (data.parents[i] >= 0) seat[i] = bones[data.parents[i]].InverseTransformPoint(pos[i]);
            for (int i = 0; i < n; i++)
                bones[i].SetPositionAndRotation(Root.TransformPoint(data.restPos[i]), Root.rotation * data.restRot[i]);
            Vector3 right = Root.right, up = Root.up, fwd = Root.forward;
            // A knee or an elbow is made straight, but with the roll the limb has now; an elbow folds in the plane it
            // is folded in (the arms' own roll is anything in the clips: about a fixed axis it was forced over).
            var foldTo = new float[n];
            for (int i = 3; i <= 9; i += 2)
            {
                int p = data.parents[i];
                bool knee = i < 6;
                Vector3 line = knee ? -up : (bones[i].position - bones[p].position).normalized;
                Vector3 axis = knee ? right : Vector3.Dot(line, right) < 0f ? up : -up;
                upperLine[i] = Quaternion.Inverse(bones[p].rotation) * line;
                lowerLine[i] = Quaternion.Inverse(bones[i].rotation) * line;
                foldAxis[i] = Quaternion.Inverse(bones[p].rotation) * axis;
                Vector3 u = rot[p] * upperLine[i], l = rot[i] * lowerLine[i];
                if (!knee && Vector3.Angle(u, l) > 15f) foldAxis[i] = Quaternion.Inverse(rot[p]) * Vector3.Cross(u, l).normalized;
                foldTo[i] = Vector3.SignedAngle(u, l, rot[p] * foldAxis[i]);
                // The shoulder's middle is an arm half forward and half down, not the T he is bound in: from there it
                // reaches over to the rifle's far side as well as out.
                if (!knee) bones[p].rotation = Quaternion.FromToRotation(line, (line * 0.45f + fwd * 0.7f - up * 0.55f).normalized) * bones[p].rotation;
                var straight = Quaternion.AngleAxis(-foldTo[i], rot[p] * foldAxis[i]) * rot[i];
                bones[i].rotation = bones[p].rotation * Quaternion.Inverse(rot[p]) * straight;
            }
            Bodies = new Rigidbody[n];
            Colliders = new Collider[n];
            for (int i = 0; i < n; i++)
            {
                var rb = Bodies[i] = bones[i].gameObject.AddComponent<Rigidbody>();
                rb.mass = Mass[i];
                rb.linearDamping = 0.05f;
                rb.angularDamping = i <= SoldierBones.Chest ? 0.6f : 1.2f;
                rb.maxDepenetrationVelocity = 1.5f;
                rb.solverIterations = 24;
                rb.solverVelocityIterations = 8;
                var box = bones[i].gameObject.AddComponent<BoxCollider>();
                box.center = data.centre[i];
                box.size = data.size[i];
                Colliders[i] = box;
                // A thin limb hardly resists being spun about its own length, and the solver loses hold of it there.
                var inertia = rb.inertiaTensor;
                rb.inertiaTensor = Vector3.Max(inertia, Vector3.one * (0.6f * Mathf.Max(inertia.x, Mathf.Max(inertia.y, inertia.z))));
            }
            OwnLimbsPass();
            // In the engine's joints a positive twist about `right` folds the limb forward (the Ragdoll Wizard's
            // knees are -80..0), so an axis is given such that a natural bend is the sign named here.
            Join(1, right, fwd, -20f, 45f, 18f, 18f);
            for (int leg = 2; leg <= 4; leg += 2)
            {
                Join(leg, right, fwd, -25f, 95f, 32f, 14f);
                Fold(leg + 1, foldTo[leg + 1], 125f);
            }
            for (int arm = 6; arm <= 8; arm += 2)
            {
                var line = bones[arm].rotation * upperLine[arm + 1];
                Join(arm, line, Vector3.Cross(line, right).normalized, -80f, 80f, 100f, 100f);
                Fold(arm + 1, foldTo[arm + 1], 135f);
            }
            for (int i = 0; i < n; i++) bones[i].SetPositionAndRotation(pos[i], rot[i]);
            for (int i = 0; i < n; i++)
            {
                var rb = Bodies[i];
                rb.position = pos[i]; rb.rotation = rot[i];
                rb.linearVelocity = v != null ? v[i] + Vector3.Cross(w[i], rb.worldCenterOfMass - pos[i]) : speed(rb.worldCenterOfMass);
                rb.angularVelocity = w != null ? w[i] : spin;
                rb.interpolation = RigidbodyInterpolation.Interpolate;
            }
        }

        /// <summary>A knee or an elbow: a hinge and nothing else (as a CharacterJoint with a few degrees of swing it was
        /// turned inside out when the trunk landed on it).</summary>
        void Fold(int i, float now, float most)
        {
            var upper = bones[data.parents[i]];
            var j = bones[i].gameObject.AddComponent<ConfigurableJoint>();
            joints[i] = j;
            j.autoConfigureConnectedAnchor = false;
            j.anchor = Vector3.zero;
            j.connectedAnchor = seat[i];
            j.axis = bones[i].InverseTransformDirection(upper.rotation * foldAxis[i]);
            j.secondaryAxis = bones[i].InverseTransformDirection(upper.rotation * upperLine[i]);
            j.xMotion = j.yMotion = j.zMotion = j.angularYMotion = j.angularZMotion = ConfigurableJointMotion.Locked;
            j.angularXMotion = ConfigurableJointMotion.Limited;
            j.lowAngularXLimit = new SoftJointLimit { limit = -Mathf.Min(170f, Mathf.Max(most, now + 2f)) };
            j.highAngularXLimit = new SoftJointLimit { limit = 2f };
            j.projectionMode = JointProjectionMode.PositionAndRotation;
            j.projectionDistance = 0.02f;
            j.projectionAngle = 8f;
            j.enablePreprocessing = false;
            j.connectedBody = Bodies[data.parents[i]];
        }

        void Join(int i, Vector3 twist, Vector3 swing, float low, float high, float swing1, float swing2)
        {
            var j = bones[i].gameObject.AddComponent<CharacterJoint>();
            joints[i] = j;
            j.autoConfigureConnectedAnchor = false;
            j.anchor = Vector3.zero;
            j.connectedAnchor = seat[i];
            j.axis = bones[i].InverseTransformDirection(twist);
            j.swingAxis = bones[i].InverseTransformDirection(swing);
            j.lowTwistLimit = new SoftJointLimit { limit = low };
            j.highTwistLimit = new SoftJointLimit { limit = high };
            j.swing1Limit = new SoftJointLimit { limit = swing1 };
            j.swing2Limit = new SoftJointLimit { limit = swing2 };
            j.enableProjection = true;
            j.projectionDistance = 0.02f;   // Unity's own 0.1 let a shoulder stand 10 cm out
            j.projectionAngle = 8f;
            j.enablePreprocessing = false;
            j.connectedBody = Bodies[data.parents[i]];
        }

        /// <summary>For the checks: how far his trunk leans from upright, degrees, and how high his chest may lie: on its
        /// corner, an arm under it.</summary>
        public float Tilt => Vector3.Angle(bones[SoldierBones.Chest].rotation * Quaternion.Inverse(data.restRot[SoldierBones.Chest]) * Vector3.up, Vector3.up);
        public float LiesUnder => 0.5f * new Vector2(data.size[SoldierBones.Chest].x, data.size[SoldierBones.Chest].z).magnitude + 0.2f;

        /// <summary>How far each knee and elbow is bent the wrong way (degrees, 0 none) and the widest gap at a joint
        /// (metres), for the checks.</summary>
        public void Strain(out float wrongWay, out float apart) => Strain(out wrongWay, out apart, out _);

        public void Strain(out float wrongWay, out float apart, out string where)
        {
            wrongWay = apart = 0f;
            int worst = -1; float worstBend = 0f;
            for (int i = 0; i < bones.Length; i++)
            {
                int p = data.parents[i];
                if (p < 0) continue;
                if (joints[i] == null) continue;
                apart = Mathf.Max(apart, Vector3.Distance(bones[i].position, bones[p].TransformPoint(seat[i])));
                if (i != 3 && i != 5 && i != 7 && i != 9) continue;
                float bend = Vector3.SignedAngle(bones[p].rotation * upperLine[i], bones[i].rotation * lowerLine[i], bones[p].rotation * foldAxis[i]);
                if (bend < -170f) bend = 180f;   // folded right up, which way is noise
                if (-bend > wrongWay) { wrongWay = -bend; worst = i; worstBend = bend; }
            }
            where = worst < 0 ? "" : $"{data.names[worst]} {worstBend:0}";
        }

        /// <summary>Scorched a little, the hit's flash gone; on the material that was his own (or one made now: a
        /// property block would take him out of the SRP Batcher). Written only when it changes.</summary>
        public void Char(float damage)
        {
            if (Mathf.Abs(damage - shownDamage) < 0.01f) return;
            if (surface == null) surface = smr.material;
            if (shownDamage < 0f) { surface.SetColor(FlashId, Color.black); surface.SetFloat(BurnId, 0f); }
            shownDamage = damage;
            surface.SetFloat(DamageId, damage);
        }

        public void Destroyed()
        {
            if (surface != null) Object.Destroy(surface);
            surface = null;
        }
    }
}
