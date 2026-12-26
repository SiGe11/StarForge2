// SoldierRigView.cs -- a soldier's body under the new combat: the rigged soldier (Tools/blender/
// build_soldier_rig.py) in place of the rigid parts. Presentation only: it reads how the Unit stands
// and moves, and never writes to it. Seen to die, the rig itself goes to the wreck (SoldierFall).
//
// Three layers of the Animator (SoldierRigBuilder). The base has the whole man; while he walks its
// legs go the way he goes, whatever way he faces (MoveX, MoveZ). Over it, trunk and arms alone: Aim,
// in step with the walk, holds the rifle on his target up to AimSide either way; Act, on a clock of
// its own, reloads and fires the pistol as he goes.
using UnityEngine;
using StarForge.Sim;
using Unity.Scripting.LifecycleManagement;

namespace StarForge.World
{
    [NoAutoStaticsCleanup]
    public sealed class SoldierRigView
    {
        /// <summary>The A/B (-sfoldanim on the player; a trial that sets it puts it back): no layers over the
        /// walk, feet always going ahead, and the rigid parts' ragdoll for a man who dies.</summary>
        public static bool OldLook = System.Array.IndexOf(StarForge.Game.DevFlags.Args, "-sfoldanim") >= 0;
        public static readonly int MoveX = Animator.StringToHash("MoveX"), MoveZ = Animator.StringToHash("MoveZ"),
            AimYaw = Animator.StringToHash("AimYaw"), ActSpeed = Animator.StringToHash("ActSpeed");
        public const int AimLayer = 1, ActLayer = 2;
        /// <summary>Degrees aside the outer aim clips point (build_soldier_rig.py: AIM_SIDE), and how far past them
        /// he still holds the outer one before the rifle comes down.</summary>
        public const float AimSide = 60f, AimGivesUp = 85f;
        static readonly int MovePistol = Animator.StringToHash("MovePistol"), MovePistolFire = Animator.StringToHash("MovePistolFire"),
            MoveReload = Animator.StringToHash("MoveReload"), LowPistol = Animator.StringToHash("LowPistol"),
            LowPistolFire = Animator.StringToHash("LowPistolFire"), LowReload = Animator.StringToHash("LowReload");
        bool layered;
        Vector2 going = Vector2.up;
        float aimYaw, aimShare, actShare, shownX, shownZ = 1f, shownYaw, shownAim, shownAct, actUntil, actClip = 1f;
        int act;
        /// <summary>For the checks: how much of the aim and of the act shows, where the rifle is held, and the way
        /// his feet go against the way he faces (x right, y ahead).</summary>
        public float AimShare => aimShare;
        public float ActShare => actShare;
        public float AimAside => aimYaw;
        public Vector2 Going => going;
        public bool Walks => state == Walk || state == CrouchWalk;

        static readonly int Idle = Animator.StringToHash("Idle"), Walk = Animator.StringToHash("Walk"), Run = Animator.StringToHash("Run"),
            CrouchWalk = Animator.StringToHash("CrouchWalk"), CrouchIdle = Animator.StringToHash("CrouchIdle"), CrouchAim = Animator.StringToHash("CrouchAim"),
            Crawl = Animator.StringToHash("Crawl"), ProneAim = Animator.StringToHash("ProneAim"), Aim = Animator.StringToHash("Aim"),
            Fire = Animator.StringToHash("Fire"), CrouchFire = Animator.StringToHash("CrouchFire"), ProneFire = Animator.StringToHash("ProneFire"),
            Dive = Animator.StringToHash("Dive"), ThrowClip = Animator.StringToHash("Throw"), Stab = Animator.StringToHash("Stab"),
            VaultClip = Animator.StringToHash("Vault"),
            Reload = Animator.StringToHash("Reload"), CrouchReload = Animator.StringToHash("CrouchReload"), ProneReload = Animator.StringToHash("ProneReload"),
            PistolAim = Animator.StringToHash("PistolAim"), PistolFire = Animator.StringToHash("PistolFire"),
            CrouchPistol = Animator.StringToHash("CrouchPistol"), RunPistol = Animator.StringToHash("RunPistol");
        // The wounded and the drag (GameWorld.Wounds; build_soldier_rig.py), played where the controller has them.
        static readonly int DragWalk = Animator.StringToHash("DragWalk"), FallWounded = Animator.StringToHash("FallWounded"),
            WoundedLie = Animator.StringToHash("WoundedLie"), WoundedDragged = Animator.StringToHash("WoundedDragged"),
            WoundedCrawl = Animator.StringToHash("WoundedCrawl");
        // Feet at speed 1: DragWalk 0.91 m/s, WoundedCrawl 0.39; WoundedDragged runs with the drag (GameWorld.DragSpeed / 0.91).
        const float DragWalkFeet = 0.91f, WoundedCrawlFeet = 0.39f, FallWoundedLasts = 1.0f, DraggedPlay = 1.2f;
        bool woundShown;
        int hasWoundClips = -1;
        static readonly int FlashId = Shader.PropertyToID("_FlashColor"), DamageId = Shader.PropertyToID("_Damage"), BurnId = Shader.PropertyToID("_Burn"),
            BloodId = Shader.PropertyToID("_Blood"), DamageSeedId = Shader.PropertyToID("_DamageSeed");

        // Metres a second the clips' feet move at, at their own speed (build_soldier_rig.py -- stride):
        // the Animator's speed follows the ground, or the feet slide.
        const float WalkFeet = 2.5f, RunFeet = 5.05f, CrouchFeet = 2.3f, CrawlFeet = 1.16f;
        const float FireLasts = 0.33f, DiveLasts = 0.42f, ThrowLasts = 1.1f, StabLasts = 1.1f;
        // Over a low wall at half pace: about half a second, so the 1.17 s clip plays twice as fast.
        const float VaultLasts = 0.6f, VaultClipLength = 1.17f;

        readonly Unit unit;
        readonly Transform root;
        readonly Animator anim;
        readonly SkinnedMeshRenderer smr;
        readonly Renderer[] rigidParts;
        Material surface;
        float shownFlash, shownDamage, shownBurn, shownBlood;
        int state;
        float busyUntil;
        float prevCooldown;
        Posture prevPosture;
        float shownThrow = -99f, shownStab = -99f, shownPistol = -99f, shownReload = -99f, shownVault = -99f;
        float pistolUntil, busySpeed;

        public readonly Renderer[] Renderers;
        /// <summary>Where his cape hangs: InfantryCape.Origin in the bind pose, riding his chest bone
        /// (SoldierRigBuilder); null on a prefab built before it (the cape then hangs on the rigid body).</summary>
        public readonly Transform CapeAnchor;
        /// <summary>The hidden rigid body's drop and lean with him down (his wreck starts from it); the lean is
        /// also how far from the vertical a cape on his chest lies (InfantryCape.PostureLean).</summary>
        public float CapeDrop { get; private set; }
        public float CapeLean { get; private set; }

        /// <summary>The rigged body in place of these parts; null if the prefab is not there (the old look).</summary>
        public static SoldierRigView Attach(Unit u, Renderer[] parts)
        {
            int side = Mathf.Clamp(u.team, 0, 1);
            // The wings' companies (backlog 51c) wear the nearest kind's rig until they have their own.
            var kind = u.Type == UnitType.Pathfinder || u.Type == UnitType.Yeoman || u.Type == UnitType.Surveyor ? UnitType.Trooper
                : u.Type == UnitType.Douser ? UnitType.Thumper : u.Type;
            var prefab = Resources.Load<GameObject>(kind == UnitType.Trooper ? $"SoldierRig_T{side}" : $"SoldierRig_{kind}_T{side}");
            return prefab == null ? null : new SoldierRigView(u, parts, prefab);
        }

        SoldierRigView(Unit u, Renderer[] parts, GameObject prefab)
        {
            unit = u;
            rigidParts = parts;
            foreach (var r in parts) if (r != null) r.enabled = false;
            var go = Object.Instantiate(prefab, u.transform, false);
            StarForge.View.WingPaint.Apply(go, u.team);
            go.name = "SoldierRig";
            root = go.transform;
            anim = go.GetComponentInChildren<Animator>();
            smr = go.GetComponentInChildren<SkinnedMeshRenderer>();
            Renderers = new Renderer[] { smr };
            CapeAnchor = Find(root, "CapeAnchor");
            layered = anim != null && anim.layerCount > ActLayer;
            state = Idle;
            prevCooldown = u.cooldown;
            prevPosture = u.posture;
        }

        public static Transform Find(Transform t, string name)
        {
            if (t.name == name) return t;
            for (int i = 0; i < t.childCount; i++)
            {
                var f = Find(t.GetChild(i), name);
                if (f != null) return f;
            }
            return null;
        }

        public void Tick(float dt, Vector3 velocity)
        {
            var posture = unit.posture;
            float speed = new Vector2(velocity.x, velocity.z).magnitude;
            float now = Time.time;
            if (unit.wounded || unit.ShownDragging) { TickHurt(dt, speed, now); Layers(dt, now, false, false); return; }
            bool layers = layered && !OldLook;
            bool low = posture == Posture.Crouch, onFeet = posture != Posture.Prone;
            bool upAgain = woundShown;   // mended: he gets up slowly
            woundShown = false;

            // Unit resets its cooldown when it fires.
            bool fired = unit.cooldown > prevCooldown + 0.05f;
            prevCooldown = unit.cooldown;
            if (fired && speed < 0.5f)
            {
                int shot = posture == Posture.Prone ? ProneFire : posture == Posture.Crouch ? CrouchFire : Fire;
                anim.Play(shot, 0, 0f);
                state = shot;
                busyUntil = now + FireLasts;
            }
            // Thrown down from a run he dives; otherwise he drops.
            if (posture == Posture.Prone && prevPosture != Posture.Prone && speed > 2f)
            {
                anim.CrossFadeInFixedTime(Dive, 0.08f, 0);
                state = Dive;
                busyUntil = now + DiveLasts;
            }
            prevPosture = posture;
            // Over a low wall: the vault, whatever he was doing.
            if (unit.vaultAtT != shownVault)
            {
                shownVault = unit.vaultAtT;
                anim.CrossFadeInFixedTime(VaultClip, 0.06f, 0);
                state = VaultClip;
                busyUntil = now + VaultLasts;
                busySpeed = VaultClipLength / VaultLasts;
            }
            // A round from the pistol, standing still: as a shot.
            if (unit.pistolAtT != shownPistol)
            {
                shownPistol = unit.pistolAtT;
                pistolUntil = now + 1.2f;
                if (speed < 0.5f && now >= busyUntil)
                {
                    int shot = posture == Posture.Prone ? ProneFire : posture == Posture.Crouch ? CrouchPistol : PistolFire;
                    anim.Play(shot, 0, 0f);
                    state = shot;
                    busyUntil = now + FireLasts;
                }
                // The round has left the pistol: whatever his hands were at gives way to it (running, to RunPistol).
                else if (layers && onFeet && speed > 4.4f) actUntil = now;
                else if (layers && onFeet && speed >= 0.5f) Act(low ? LowPistolFire : MovePistolFire, now + FireLasts, 1f);
            }
            if (unit.reloadAtT != shownReload)
            {
                shownReload = unit.reloadAtT;
                if (speed < 0.5f && unit.def.reloadTime > 0.2f)
                {
                    int clip = posture == Posture.Prone ? ProneReload : posture == Posture.Crouch ? CrouchReload : Reload;
                    anim.Play(clip, 0, 0f);
                    state = clip;
                    busyUntil = now + unit.def.reloadTime;
                    busySpeed = 2f / unit.def.reloadTime;   // the clips are two seconds long
                }
                // On the move his arms do it over the walk or the run.
                else if (layers && onFeet && speed >= 0.5f && unit.def.reloadTime > 0.2f)
                    Act(low ? LowReload : MoveReload, now + unit.def.reloadTime, 2f / unit.def.reloadTime);
            }
            if (unit.thrownAtT != shownThrow)
            {
                shownThrow = unit.thrownAtT;
                // Flat on the ground he has no room to swing: the smoke comes from where he lies.
                if (posture != Posture.Prone)
                {
                    anim.Play(ThrowClip, 0, 0f);
                    state = ThrowClip;
                    busyUntil = now + ThrowLasts;
                }
            }
            if (unit.stabbedAtT != shownStab)
            {
                shownStab = unit.stabbedAtT;
                anim.Play(Stab, 0, 0f);
                state = Stab;
                busyUntil = now + StabLasts;
            }

            // A stab, a throw, a vault, a shot: the whole man's, arms too. The layer over them lets go.
            if (now < busyUntil && state != Reload && state != CrouchReload) actUntil = Mathf.Min(actUntil, now);
            // Called on in the middle of a standing reload he takes it with him: the legs walk, the arms go on.
            if (layers && onFeet && speed > 0.6f && now < busyUntil && (state == Reload || state == CrouchReload))
            {
                float done = 1f - (busyUntil - now) / Mathf.Max(0.2f, unit.def.reloadTime);
                Act(low ? LowReload : MoveReload, busyUntil, 2f / Mathf.Max(0.2f, unit.def.reloadTime), done);
                busyUntil = now;
            }

            int want;
            float feet = 0f;
            bool aiming = (Unit.Live(unit.target) && !unit.hiding && unit.Dist(unit.target) - unit.target.def.radius <= unit.def.range) || unit.FiringBlind;
            if (posture == Posture.Prone)
            {
                want = speed > 0.2f ? Crawl : ProneAim;
                if (want == Crawl) feet = CrawlFeet;
            }
            else if (posture == Posture.Crouch)
            {
                want = speed > 0.3f ? CrouchWalk : now < pistolUntil ? CrouchPistol : aiming ? CrouchAim : CrouchIdle;
                if (want == CrouchWalk) feet = CrouchFeet;
            }
            else
            {
                want = speed > 4.4f ? (now < pistolUntil ? RunPistol : Run) : speed > 0.3f ? Walk : now < pistolUntil ? PistolAim : aiming ? Aim : Idle;
                if (want == Walk) feet = WalkFeet;
                else if (want == Run || want == RunPistol) feet = RunFeet;
            }
            if (now >= busyUntil) busySpeed = 0f;
            if (layers && (want == Walk || want == CrouchWalk)) feet *= Stride(going);
            anim.speed = busySpeed > 0f ? busySpeed : feet > 0f ? Mathf.Clamp(speed / feet, 0.4f, 1.8f) : 1f;
            if (now >= busyUntil && want != state)
            {
                anim.CrossFadeInFixedTime(want, upAgain ? 0.6f : want == Run || state == Run || want == RunPistol ? 0.12f : 0.2f, 0);
                state = want;
            }
            if (layers)
            {
                bool walks = Walks;
                if (speed > 0.3f)
                {
                    var v = Quaternion.Inverse(unit.transform.rotation) * velocity;
                    var way = walks ? new Vector2(v.x, v.z).normalized : Vector2.up;
                    going = Vector2.MoveTowards(going, way, dt * 7f);
                }
                // The pistol stays out over the walk as long as it does standing.
                if (walks && now < pistolUntil && now >= actUntil) Act(low ? LowPistol : MovePistol, pistolUntil, 1f);
                float aside = 0f;
                bool holds = aiming && walks;
                if (holds && Unit.Live(unit.target))
                {
                    var to = unit.target.pos - unit.pos;
                    aside = Vector3.SignedAngle(unit.transform.forward, new Vector3(to.x, 0f, to.y), Vector3.up);
                    if (Mathf.Abs(aside) > AimGivesUp) { holds = false; aside = aimYaw; }
                }
                else if (!holds) aside = aimYaw;   // where it was, while the rifle comes down
                aimYaw = Mathf.MoveTowards(aimYaw, Mathf.Clamp(aside, -AimSide, AimSide), dt * 480f);
                Layers(dt, now, holds, onFeet);
            }
            else if (layered) Layers(dt, now, false, false);

            var shape = unit.World.GroundShape;
            root.localPosition = shape != null ? Vector3.down * shape.Drop(unit.pos) : Vector3.zero;
            float wantDrop = posture == Posture.Prone ? -1.25f : posture == Posture.Crouch ? -0.55f : 0f;
            float wantLean = posture == Posture.Prone ? 82f : posture == Posture.Crouch ? 28f : 0f;
            CapeDrop = Mathf.MoveTowards(CapeDrop, wantDrop, dt * 3f);
            CapeLean = Mathf.MoveTowards(CapeLean, wantLean, dt * 180f);
        }

        /// <summary>Something the arms do over the walk, till <paramref name="until"/>, at <paramref name="pace"/> times the clip's own.</summary>
        void Act(int clip, float until, float pace, float from = 0f)
        {
            // Holding the pistol out follows the shot: eased, or the arm snaps.
            if (act != clip || clip != LowPistol && clip != MovePistol)
            {
                if (actShare > 0.5f && act != clip) anim.CrossFadeInFixedTime(clip, 0.1f, ActLayer, 0f);
                else anim.Play(clip, ActLayer, from);
            }
            act = clip;
            actUntil = until;
            actClip = pace;
        }

        /// <summary>The upper layers' shares and what the blends read, each written only when it changed.</summary>
        void Layers(float dt, float now, bool holds, bool onFeet)
        {
            if (!layered) return;
            aimShare = Mathf.MoveTowards(aimShare, holds ? 1f : 0f, dt * 5f);
            actShare = Mathf.MoveTowards(actShare, onFeet && now < actUntil ? 1f : 0f, dt * 7f);
            if (!onFeet) actUntil = Mathf.Min(actUntil, now);
            if (OldLook) going = Vector2.up;
            Set(MoveX, going.x, ref shownX);
            Set(MoveZ, going.y, ref shownZ);
            Set(AimYaw, aimYaw, ref shownYaw);
            if (aimShare != shownAim) { shownAim = aimShare; anim.SetLayerWeight(AimLayer, Mathf.SmoothStep(0f, 1f, aimShare)); }
            if (actShare != shownAct) { shownAct = actShare; anim.SetLayerWeight(ActLayer, Mathf.SmoothStep(0f, 1f, actShare)); }
            // The Animator's speed follows his feet: the arms' clock is put right again.
            if (actShare > 0f) anim.SetFloat(ActSpeed, actClip / Mathf.Max(0.1f, anim.speed));
        }

        /// <summary>How long a step blended this way is against one straight ahead: half ahead and half aside go
        /// across the corner between them.</summary>
        public static float Stride(Vector2 way) => way.magnitude / Mathf.Max(0.01f, Mathf.Max(way.magnitude, Mathf.Abs(way.x) + Mathf.Abs(way.y)));

        void Set(int id, float value, ref float shown)
        {
            if (Mathf.Abs(value - shown) < 0.002f) return;
            shown = value;
            anim.SetFloat(id, value);
        }

        /// <summary>Struck down (lying, crawling, dragged) or dragging a comrade (GameWorld.Wounds): the wound and
        /// drag clips, or the nearest old pose while the controller has none of them.</summary>
        void TickHurt(float dt, float speed, float now)
        {
            prevCooldown = unit.cooldown;
            prevPosture = unit.posture;
            if (hasWoundClips < 0) hasWoundClips = anim.HasState(0, WoundedLie) ? 1 : 0;
            bool clips = hasWoundClips == 1;
            int want;
            float feet = 0f;
            if (!unit.wounded)
            {
                woundShown = false;
                want = clips && anim.HasState(0, DragWalk) ? DragWalk : CrouchWalk;
                feet = want == DragWalk ? DragWalkFeet : CrouchFeet;
            }
            else
            {
                if (!woundShown)
                {
                    woundShown = true;
                    if (clips && unit.woundStage == WoundStage.Shock && anim.HasState(0, FallWounded))
                    {
                        anim.CrossFadeInFixedTime(FallWounded, 0.06f, 0);
                        state = FallWounded;
                        busyUntil = now + FallWoundedLasts;
                        busySpeed = 0f;
                    }
                }
                if (unit.woundStage == WoundStage.Dragged) want = clips ? WoundedDragged : ProneAim;
                else if (speed > 0.1f) { want = clips && anim.HasState(0, WoundedCrawl) ? WoundedCrawl : Crawl; feet = want == Crawl ? CrawlFeet : WoundedCrawlFeet; }
                else want = clips ? WoundedLie : ProneAim;
            }
            if (now >= busyUntil) busySpeed = 0f;
            anim.speed = busySpeed > 0f ? busySpeed : feet > 0f ? Mathf.Clamp(speed / feet, 0.3f, 1.8f) : unit.woundStage == WoundStage.Dragged ? DraggedPlay : 1f;
            if (now >= busyUntil && want != state)
            {
                anim.CrossFadeInFixedTime(want, 0.25f, 0);
                state = want;
            }
            var shape = unit.World.GroundShape;
            root.localPosition = shape != null ? Vector3.down * shape.Drop(unit.pos) : Vector3.zero;
            CapeDrop = Mathf.MoveTowards(CapeDrop, unit.wounded ? -1.25f : -0.3f, dt * 3f);
            CapeLean = Mathf.MoveTowards(CapeLean, unit.wounded ? 82f : 20f, dt * 180f);
        }

        void OwnSurface()
        {
            surface = smr.material;
            // xyz alone: his marks sit in his own places; w stays 0 (no holes in a man, no parts to lose).
            if (!UnitView.LegacyDamage) surface.SetVector(DamageSeedId, new Vector4((unit.id & 63) * 0.71f, (unit.id & 63) * 0.37f, (unit.id & 31) * 0.53f, 0f));
        }

        /// <summary>The hit flash, damage and burning, on a material of his own: a property block would take
        /// him out of the SRP Batcher, and most soldiers in a fight are hurt. Written only when it changes.</summary>
        public void ApplySurface(float flash, float damage, float burn)
        {
            if (surface == null && flash <= 0.01f && damage <= 0.01f && burn <= 0.01f) return;
            if (surface == null) OwnSurface();
            // His wounds bleed (the author's card, 2026-12-24: dark and restrained); his iron chars less than a hull.
            if (!UnitView.LegacyDamage)
            {
                if (Mathf.Abs(damage - shownBlood) > 0.004f) { shownBlood = damage; surface.SetFloat(BloodId, damage); }
                damage *= 0.6f;
            }
            if (!Mathf.Approximately(flash, shownFlash))
            {
                shownFlash = flash;
                surface.SetColor(FlashId, new Color(1f, 0.55f, 0.3f) * (flash * 1.2f));
            }
            if (Mathf.Abs(damage - shownDamage) > 0.004f) { shownDamage = damage; surface.SetFloat(DamageId, damage); }
            if (Mathf.Abs(burn - shownBurn) > 0.004f) { shownBurn = burn; surface.SetFloat(BurnId, burn); }
        }

        /// <summary>He is dead. Seen, his rig goes to a wreck of its own, cape and hat with it (true). The old
        /// look, or a prefab with no bones listed: lying flat he stays as he lay (true); from his feet the rigid
        /// parts come back for the wreck to take (false).</summary>
        public bool Die(bool seen, Vector3 velocity)
        {
            if (seen && !UnitView.LegacyDamage && shownBlood < 0.6f)
            {
                // Shot dead from full health he bled too; the wreck chars him by the blow, never washes him.
                if (surface == null) OwnSurface();
                shownBlood = 0.6f;
                surface.SetFloat(BloodId, shownBlood);
            }
            if (seen && !OldLook)
            {
                var fall = StarForge.View.SoldierFall.Take(root, anim, smr, CapeAnchor, surface, unit.World.Map);
                if (fall != null)
                {
                    surface = null;
                    StarForge.View.UnitWreck.CreateMan(unit, fall, velocity);
                    return true;
                }
            }
            if (unit.posture == Posture.Prone && seen)
            {
                anim.enabled = false;
                root.SetParent(null, true);
                root.gameObject.AddComponent<SoldierBody>().Begin(surface);
                surface = null;
                return true;
            }
            root.gameObject.SetActive(false);
            // Only for a wreck: out of sight there is none, and nothing is shown for his last moment.
            if (seen) foreach (var r in rigidParts) if (r != null) r.enabled = true;
            return false;
        }

        public void Destroyed()
        {
            if (surface != null) Object.Destroy(surface);
            surface = null;
        }
    }

    /// <summary>A man who died lying down: he stays a while, then goes into the ground like any wreck.</summary>
    public sealed class SoldierBody : MonoBehaviour
    {
        const float Lies = 7f, Sinks = 2f;
        float born;
        Material own;

        public void Begin(Material surface)
        {
            own = surface;
            born = Time.time;
        }

        void Update()
        {
            float age = Time.time - born;
            if (age < Lies) return;
            transform.position += Vector3.down * (0.6f * Time.deltaTime / Sinks);
            if (age > Lies + Sinks) Destroy(gameObject);
        }

        void OnDestroy()
        {
            if (own != null) Destroy(own);
        }
    }
}
