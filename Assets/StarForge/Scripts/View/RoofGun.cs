// RoofGun.cs -- a tank's roof machine gun, drawn (2026-11-25, the user's "machine gun on tanks should be better
// visible ... that they are using it"). Presentation only: the gun's rules are the world's (Unit.Vehicle TickTank,
// GameWorld.FireTankGun from TacticalRules.TankGunHeight); this turns a model to what the gun is on, kicks it back
// for each round FXDirector draws (MGFire), and tells the effects where its muzzle is, so the flash and the tracer
// start at the model. One model for all four tanks (Tools/blender/build_roofgun.py, Resources/SF_ROOFGUN.fbx), put
// on each turret's roof (the Ironclad's torso) at Bind, before the fog's renderer list is taken, so it hides with
// the tank, takes the tank's surface (flash, damage, burn) and goes to the wreck with the turret.
using UnityEngine;
using StarForge.Sim;
using StarForge.World;

namespace StarForge.View
{
    public sealed class RoofGun
    {
        /// <summary>build_roofgun.py's numbers: the bore over the ring's foot and the muzzle ahead of the yaw axis.</summary>
        const float BoreY = 0.40f, MuzzleZ = 1.02f;
        /// <summary>Drawn a size up, as the animals are: a real one is a few pixels at the game's camera.</summary>
        const float WorldScale = 1.35f;
        const float SlewDeg = 260f, KickBack = 0.09f, KickReturn = 14f;
        const string Resource = "SF_ROOFGUN";

        static GameObject prefab;
        static bool looked;

        readonly Unit unit;
        readonly Transform mount, root, barrel;
        readonly Vector3 barrelRest;
        float yawLocal, pitch, kick;
        Vector2 fogAt;

        /// <summary>For trials: how far the gun is turned from what it is on, in degrees (180 when on nothing).</summary>
        public float AimError { get; private set; } = 180f;
        public Transform Root => root;
        /// <summary>Its model still stands (a destroyed view takes it).</summary>
        public bool Alive => root != null;

        RoofGun(Unit u, Transform mount, Transform root, Transform barrel)
        {
            unit = u;
            this.mount = mount;
            this.root = root;
            this.barrel = barrel;
            barrelRest = barrel != null ? barrel.localPosition : Vector3.zero;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { prefab = null; looked = false; }

        /// <summary>The gun on this tank's turret roof, or null (not a tank, no turret, no model).</summary>
        public static RoofGun Attach(Unit u, Transform turret)
        {
            if (turret == null || !TacticalRules.IsTank(u.Type)) return null;
            if (!looked) { looked = true; prefab = Resources.Load<GameObject>(Resource); }
            if (prefab == null) return null;
            // Where its roof is: the top of the turret's own mesh, toward the right and back (the barrel is the turret's).
            // The turret's own mesh only: its gun groups (Barrel, Barrels, Head) would pull the box forward and up.
            // The prefab's turret is a pivot; its mesh is on it or on a child of its own name (MAULER_TURRET).
            var own = turret.GetComponent<MeshFilter>();
            if (own == null || own.sharedMesh == null)
            {
                own = null;
                foreach (Transform c in turret)
                {
                    var mf = c.GetComponent<MeshFilter>();
                    if (mf == null || mf.sharedMesh == null || c.name.Contains("Barrel") || c.name.Contains("Head")) continue;
                    own = mf;
                    break;
                }
            }
            if (own == null) return null;
            var mb = own.sharedMesh.bounds;
            Bounds b = new Bounds(turret.InverseTransformPoint(own.transform.TransformPoint(mb.center)), Vector3.zero);
            for (int k = 0; k < 8; k++)
            {
                var corner = mb.center + Vector3.Scale(mb.extents, new Vector3((k & 1) != 0 ? 1 : -1, (k & 2) != 0 ? 1 : -1, (k & 4) != 0 ? 1 : -1));
                b.Encapsulate(turret.InverseTransformPoint(own.transform.TransformPoint(corner)));
            }
            Vector3 at = Seat(u.Type, b);
            var go = Object.Instantiate(prefab, turret, false);
            go.name = "RoofGun";
            var t = go.transform;
            t.localPosition = at;
            t.localRotation = Quaternion.identity;
            float parentScale = Mathf.Max(1e-3f, turret.lossyScale.x);
            t.localScale = Vector3.one * (WorldScale / parentScale);
            // The tank's own palette material (its team's), so it reads as part of the hull.
            var skin = own.GetComponent<MeshRenderer>();
            Material mat = skin != null ? skin.sharedMaterial : null;
            Transform barrel = null;
            foreach (var r in go.GetComponentsInChildren<MeshRenderer>(true))
            {
                if (mat != null) r.sharedMaterial = mat;
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
            }
            foreach (var c in go.GetComponentsInChildren<Transform>(true))
                if (c.name.EndsWith("Barrel")) barrel = c;
            return new RoofGun(u, turret, t, barrel);
        }

        /// <summary>Where on a turret's box the ring sits (turret space): on its top, right of the main gun and back.
        /// The tops are not flat, so each sits a little into its box's top (a ring on the slope's high side).</summary>
        static Vector3 Seat(UnitType type, Bounds b)
        {
            Vector3 c = b.center, e = b.extents;
            switch (type)
            {
                case UnitType.Mauler: return new Vector3(c.x + e.x * 0.30f, b.max.y - 0.06f, c.z - e.z * 0.30f);
                case UnitType.Lancer: return new Vector3(c.x + e.x * 0.32f, b.max.y - 0.04f, c.z - e.z * 0.35f);
                case UnitType.Aegis: return new Vector3(c.x + e.x * 0.45f, b.max.y - 0.10f, c.z - e.z * 0.45f);
                default: return new Vector3(c.x + e.x * 0.35f, b.max.y - 0.06f, c.z - e.z * 0.30f);   // the Ironclad's torso
            }
        }

        /// <summary>A round fired (FXDirector.MGFire): the gun kicks back.</summary>
        public void Kick() => kick = 1f;

        /// <summary>Where a round leaves it, in the world.</summary>
        public Vector3 Muzzle
        {
            get
            {
                var t = barrel != null ? barrel : root;
                return t.TransformPoint(new Vector3(0f, barrel != null ? 0f : BoreY, MuzzleZ));
            }
        }

        public Vector3 Forward => (barrel != null ? barrel : root).forward;

        /// <summary>After the turret has turned (UnitView): onto what the gun is on, else back along the turret.</summary>
        public void Tick(float dt)
        {
            if (root == null || mount == null) return;
            float wantLocal = 0f, wantPitch = 0f;
            var tgt = unit.tankGunTarget;
            bool on = Unit.Live(tgt) && unit.World != null && unit.World.Sees(unit.team, tgt);
            Vector3 from = root.position + Vector3.up * BoreY * WorldScale;
            // Firing into the fog at where its man was lost (Unit.FogFire): the gun turns there too, so flash and tracer agree.
            bool fog = !on && unit.World != null && unit.GunFogAim(out fogAt);
            if (on || fog)
            {
                Vector3 aim = on ? tgt.Ground + Vector3.up * Mathf.Min(1.0f, tgt.def.visualHeight * 0.5f)
                                 : unit.World.Map.Ground(fogAt) + Vector3.up * 0.7f;
                Vector3 d = aim - from;
                Vector3 flat = mount.InverseTransformDirection(new Vector3(d.x, 0f, d.z));
                wantLocal = Mathf.Atan2(flat.x, flat.z) * Mathf.Rad2Deg;
                float horiz = new Vector2(d.x, d.z).magnitude;
                wantPitch = Mathf.Clamp(-Mathf.Atan2(d.y, Mathf.Max(0.5f, horiz)) * Mathf.Rad2Deg, -20f, 12f);
            }
            yawLocal = Mathf.MoveTowardsAngle(yawLocal, wantLocal, SlewDeg * dt);
            pitch = Mathf.MoveTowards(pitch, wantPitch, SlewDeg * 0.5f * dt);
            root.localRotation = Quaternion.Euler(0f, yawLocal, 0f);
            if (barrel != null)
            {
                kick = Mathf.Max(0f, kick - KickReturn * dt);
                barrel.localRotation = Quaternion.Euler(pitch, 0f, 0f);
                barrel.localPosition = barrelRest - Vector3.forward * (KickBack * kick * kick);
            }
            if (on)
            {
                Vector3 to = tgt.Ground - root.position;
                Vector3 fw = root.forward;
                AimError = Vector2.Angle(new Vector2(fw.x, fw.z), new Vector2(to.x, to.z));
            }
            else AimError = 180f;
        }
    }
}
