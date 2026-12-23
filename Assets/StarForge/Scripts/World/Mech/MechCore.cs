// MechCore.cs — the Mech's rules: what its parts and the Mech Bay's upgrades make
// of it (hull, armour, shield, speed, range), and its guns. Lives on the Mech's
// GameObject beside Unit, which ticks it; the Mech's own AI (AI/MechBrain) only
// moves it and names a target it would like shot first, through GameWorld.CmdMech*.
//
// Every weapon aims and fires on its own: each picks, several times a second, the
// enemy in its reach it is best against -- the rotary cannon and the flamer go for
// infantry, the laser and the railgun for armour, the launchers for a crowd -- and
// the torso turns to bring the arm guns onto the target that matters most. Guns on
// top mounts (missiles, mortar) fire upward and so shoot whichever way it faces.
using System.Collections.Generic;
using UnityEngine;
using StarForge.Sim;
using Unity.Scripting.LifecycleManagement;
using static StarForge.SFMath;

namespace StarForge.World
{
    public sealed class MechGun
    {
        public WeaponPart part;
        /// <summary>The new combat's friends check for a burst gun, kept a quarter second for one target; since friendly
        /// fire (2026-11-25) for every gun, with how many of its side's men the shot would risk.</summary>
        public Unit friendsFor;
        public float friendsUntil;
        public bool friendsOk, refusedForFriends;
        public int friendsRisked;
        public string mount;
        public MountKind kind;
        public bool aux;
        public float cooldown, burstT, retarget;
        public int burstLeft;
        public Unit target;
        /// <summary>Shots fired so far (the view watches it for recoil and spin), and
        /// when the last one went.</summary>
        public int shots;
        public float lastShot = -99f;
        /// <summary>A turret weapon's heading relative to the torso (radians).</summary>
        public float yaw;
        /// <summary>The flamer is playing, the rotary cannon spinning: 0..1.</summary>
        public float firing;
    }

    /// <summary>What the Mech's AI is about, for the HUD and the view.</summary>
    public enum MechIntent { Dropping = 0, Guarding, Defending, Supporting, Hunting, Duelling, Withdrawing, Repairing, Holding }

    [DisallowMultipleComponent]
    [NoAutoStaticsCleanup]
    public sealed class MechCore : MonoBehaviour
    {
        public const float DropTime = 3.4f;
        /// <summary>The kit is modelled at a working scale; on the field every Mech is drawn
        /// this much bigger, so it towers over the Foundries (MechView scales it; the
        /// muzzles here follow).</summary>
        public const float ModelScale = 1.2f;
        /// <summary>How close to its Mech Bay it stands to be repaired, beyond both radii.</summary>
        public const float RepairReach = 6f;
        /// <summary>Hull a second in the gantry once it is left alone: a Mech back at 38%
        /// needs about a minute to be whole. At 50 (of the hull before HullScale) it was back in
        /// twenty seconds, and what an army had cost it was gone before the next wave was built
        /// -- a player's attack on a Mech counted for nothing unless it finished the job.</summary>
        public const float BayRepairRate = 22f * MechParts.HullScale;
        /// <summary>The gantry's rate while the Mech is being shot at: its crews work in
        /// the lulls. At 15 under fire a Mech fighting beside its bay was all but
        /// unkillable, and matches between two of them never ended. Sized with the guns, not
        /// the hull: it holds the share of an enemy Mech's fire it always had (with the damage
        /// cut harder than the hull, a hull-sized rate would have mended twice that share).</summary>
        public const float BayRepairUnderFire = 6f * TacticalRules.MechGunScale, RepairQuiet = 4f;

        [System.NonSerialized] public MechDesign design;
        [System.NonSerialized] public readonly List<MechGun> guns = new List<MechGun>(7);
        // PickTarget's scored candidates, reused.
        [System.NonSerialized] readonly List<Unit> candU = new List<Unit>(32);
        [System.NonSerialized] readonly List<float> candS = new List<float>(32);
        [System.NonSerialized] public float shield, dropLeft;
        [System.NonSerialized] public MechIntent intent = MechIntent.Dropping;
        [System.NonSerialized] public string intentText = "";
        /// <summary>How freely its knight spends his side's men round his guns' targets, 0..1 (MechBrain.FriendSpend:
        /// his order and temper, pride and mood, and what he is about; set each think, 0 until then: careful).</summary>
        [System.NonSerialized] public float friendSpend;
        /// <summary>Looks that held a gun for friends, and shots fired with friends at risk (the brain's one line, the trials).</summary>
        [System.NonSerialized] public int heldForFriends, firedOverFriends;
        /// <summary>The target the Mech's AI wants shot first (every gun that can reach it prefers it).</summary>
        [System.NonSerialized] public Unit focus;
        /// <summary>Being repaired at the bay this tick (the view draws the arcs).</summary>
        [System.NonSerialized] public bool repairing;
        [System.NonSerialized] public float lastShieldHit = -99f;
        /// <summary>Recoil the torso takes this frame, 0..1 (the view rocks it).</summary>
        [System.NonSerialized] public float kick;
        [System.NonSerialized] public int kills;

        Unit unit;
        GameWorld world;
        int[] levels;
        int mountedAux;
        readonly List<Unit> near = new List<Unit>(64);

        public Unit Unit => unit;
        public bool Landed => dropLeft <= 0f;
        public int Level(MechUpgrade u) => levels == null ? 0 : levels[(int)u];
        public bool HasShield => design != null && design.utility == MechUtility.Shield;
        public float ShieldMax => HasShield ? MechParts.ShieldCapacity : 0f;

        // ------------------------------------------------------------ stats
        /// <summary>For MechDuel's A/B only: the upgrade steps and the undamaged rate of fire
        /// a Mech had before the round that gave a player's army weight against one.</summary>
        public static bool LegacyBalance;
        static float HullPerLevel => LegacyBalance ? 0.10f : MechParts.ArmourHullPerLevel;
        static float PlatePerLevel => LegacyBalance ? 0.04f : MechParts.ArmourPerLevel;
        static float GunsPerLevel => LegacyBalance ? 0.10f : MechParts.WeaponsPerLevel;

        public float MaxHp
        {
            get
            {
                if (design == null) return unit != null ? unit.def.hp : 3000f;
                return design.Frame.hp * MechParts.HullScale * design.Loco.hpMul * (1f + design.spare * MechParts.SparePointHp)
                       * (1f + HullPerLevel * Level(MechUpgrade.Armour))
                       * TacticalRules.MechHullMulNow;
            }
        }

        /// <summary>Share of each blow the hull shrugs off.</summary>
        public float Armour => design == null ? 0.1f
            : Mathf.Clamp(design.Frame.armour + design.Loco.armour + PlatePerLevel * Level(MechUpgrade.Armour), 0f, 0.5f);

        public float Speed => design == null ? 4.5f : design.Loco.speed * (1f + 0.15f * Level(MechUpgrade.Servos));
        public float TurnRate => design == null ? 2f : design.Loco.turnRate * (1f + 0.15f * Level(MechUpgrade.Servos));
        /// <summary>What every shot's table damage is multiplied by: the scale, and Weapon Overcharge.</summary>
        public float DamageMul => (TacticalRules.LegacyMechPower ? MechParts.GunScale : TacticalRules.MechGunScale) * (1f + GunsPerLevel * Level(MechUpgrade.Weapons));

        /// <summary>How far battle damage has worn its guns down: 0 above 60% hull, 1 at 15%
        /// and below, where every gun reloads <see cref="BatteredSlow"/> longer. A Mech at a
        /// fifth of its hull used to fight as hard as a fresh one, so nothing an army did to
        /// it counted until the last shot.</summary>
        public float Battered => unit == null || LegacyBalance ? 0f : Mathf.Clamp01((0.6f - unit.hp / Mathf.Max(1f, MaxHp)) / 0.45f);
        public const float BatteredSlow = 0.45f;
        /// <summary>The share of its full rate of fire it still has.</summary>
        public float FireRate => 1f / (1f + BatteredSlow * Battered);
        public float RangeMul => (design == null ? 1f : design.Loco.rangeMul)
                                 // +6%: at 12% an upgraded Mech out-ranged a crowd of rifles (16 m) by so
                                 // much that it took twice the infantry a bare one did to break.
                                 * (Level(MechUpgrade.Targeting) > 0 ? (LegacyBalance ? 1.12f : 1.06f) : 1f)
                                 * (design != null && design.utility == MechUtility.Sensors ? 1.1f : 1f);
        public float Sight => 48f + (Level(MechUpgrade.Targeting) > 0 ? 10f : 0f)
                              + (design != null && design.utility == MechUtility.Sensors ? 14f : 0f);
        public float Range(MechGun g) => Reach(g.part);

        /// <summary>A gun's reach with the frame's and the upgrades' multipliers. The new combat lengthened every rifle and
        /// tank (rifles 35 m, the Mauler 38) and left these at their old 15-46 m, so a Mech took fire it could not answer
        /// while it closed: 1.3x under the new combat, never past its own sight (unless the gun reached further already);
        /// the flamers as they were.</summary>
        float Reach(WeaponPart p)
        {
            float r = p.range * RangeMul;
            if (TacticalRules.LegacyMechReach || p.id == MechWeapon.Flamer || p.id == MechWeapon.FlameTower) return r;
            return Mathf.Max(r, Mathf.Min(r * TacticalRules.MechReachMul, Sight));
        }

        /// <summary>The guns whose rounds cover stops (`MechLineGets`, `CoverStops`): the railgun pierces, a flame wraps,
        /// missiles and the mortar burst over him.</summary>
        static bool StoppedByCover(WeaponPart p) => p.id == MechWeapon.Autocannon || p.id == MechWeapon.Gatling || p.id == MechWeapon.Laser;

        /// <summary>The longest reach of any gun it carries.</summary>
        public float MaxRange
        {
            get { float r = 0f; foreach (var g in guns) r = Mathf.Max(r, Range(g)); return r; }
        }

        /// <summary>The reach of its direct-fire guns (not the mortar), where it wants to stand.</summary>
        public float FightRange
        {
            get
            {
                float r = 0f;
                foreach (var g in guns) if (g.part.id != MechWeapon.Mortar) r = Mathf.Max(r, Range(g));
                return r > 0f ? r : MaxRange;
            }
        }

        /// <summary>The reach of its shortest direct-fire gun: closer than this, every gun works.</summary>
        public float ShortRange
        {
            get
            {
                float r = float.MaxValue;
                foreach (var g in guns) if (g.part.id != MechWeapon.Mortar) r = Mathf.Min(r, Range(g));
                return r < float.MaxValue ? r : MaxRange;
            }
        }

        /// <summary>Damage a second it puts out against light (or heavy) targets, with its upgrades.</summary>
        public float Dps(bool heavy)
        {
            float s = 0f;
            foreach (var g in guns) s += g.part.Dps(heavy);
            return s * DamageMul * FireRate;   // what it can do now, battle damage and all
        }

        /// <summary>Hit points a blow must get through: hull plus shield, grossed up for armour.</summary>
        public float EffectiveHp => (unit != null ? unit.hp : MaxHp) / (1f - Armour) + shield;

        // ------------------------------------------------------------ setup
        public void Bind(Unit u, GameWorld w)
        {
            unit = u;
            world = w;
        }

        /// <summary>Give it its parts and its side's upgrades; called as it is dropped.</summary>
        public void Init(MechDesign d, int[] upgradeLevels, bool drop)
        {
            design = d;
            levels = upgradeLevels;
            guns.Clear();
            mountedAux = 0;
            var frame = d.Frame;
            for (int i = 0; i < d.weapons.Count; i++)
            {
                int m = d.MountOf(i);
                guns.Add(new MechGun { part = MechParts.Weapon(d.weapons[i]), mount = frame.mounts[m], kind = frame.kinds[m] });
            }
            SyncHardpoints();
            unit.hp = MaxHp;
            shield = ShieldMax;
            dropLeft = drop ? DropTime : 0f;
            intent = drop ? MechIntent.Dropping : MechIntent.Guarding;
            ApplyAgent();
        }

        /// <summary>Mount the reserve weapons the Extra Hardpoint upgrade has paid for.</summary>
        void SyncHardpoints()
        {
            int want = Mathf.Min(Level(MechUpgrade.Hardpoint), design.reserve.Count);
            var frame = design.Frame;
            while (mountedAux < want)
            {
                int m = design.ReserveMountOf(mountedAux);
                if (m >= frame.mounts.Length) break;
                guns.Add(new MechGun { part = MechParts.Weapon(design.reserve[mountedAux]), mount = frame.mounts[m], kind = frame.kinds[m], aux = true });
                mountedAux++;
            }
        }

        /// <summary>An upgrade finished at the bay: apply it now (the hull keeps its share of health).</summary>
        public void OnUpgraded(MechUpgrade up, float oldMaxHp)
        {
            if (up == MechUpgrade.Armour && oldMaxHp > 0f) unit.hp *= MaxHp / oldMaxHp;
            if (up == MechUpgrade.Hardpoint) SyncHardpoints();
            ApplyAgent();
        }

        void ApplyAgent()
        {
            var a = unit.agent;
            if (a == null) return;
            a.speed = Speed;
            a.acceleration = Speed * 2.2f;
            a.radius = Mathf.Min(2.6f, design != null ? design.Frame.radius : 2.4f);
            a.height = 7f;
            a.avoidancePriority = 10;   // everything else steps aside
        }

        // ------------------------------------------------------------ damage
        /// <summary>What of a blow gets through the shield and the armour.</summary>
        public float Absorb(float dmg, bool splash)
        {
            if (!Landed) return 0f;
            float now = world.time;
            if (shield > 0f)
            {
                lastShieldHit = now;
                float took = Mathf.Min(shield, dmg);
                shield -= took;
                dmg -= took;
                if (dmg <= 0f) return 0f;
            }
            dmg *= 1f - Armour;
            if (design != null && design.utility == MechUtility.Reactive) dmg *= splash ? MechParts.ReactiveSplash : MechParts.ReactiveDirect;
            return dmg;
        }

        // ------------------------------------------------------------ tick
        public void Tick(float dt)
        {
            if (design == null || unit.dying) return;
            kick = Mathf.MoveTowards(kick, 0f, dt * 4f);
            if (!Landed)
            {
                dropLeft -= dt;
                if (dropLeft <= 0f) { dropLeft = 0f; world.MechTouchdown(unit); intent = MechIntent.Guarding; }
                return;
            }
            float now = world.time;
            float quiet = now - unit.lastDamagedT;

            // The shield comes back once nothing has hit it for a while.
            if (HasShield && shield < ShieldMax && now - lastShieldHit > MechParts.ShieldDelay)
                shield = Mathf.Min(ShieldMax, shield + MechParts.ShieldRegen * dt);
            if (design.utility == MechUtility.Nanites && unit.hp < MaxHp)
                unit.hp = Mathf.Min(MaxHp, unit.hp + (quiet > MechParts.NaniteDelay ? MechParts.NaniteRepair : MechParts.NaniteRepairCombat) * dt);

            // At the bay: the gantry mends it (GameWorld decides whether the bay can).
            repairing = world.MechBayRepairs(unit, dt);

            TickGuns(dt, now);
        }

        void TickGuns(float dt, float now)
        {
            // Arm guns aim with the torso: turn it onto the target that matters most.
            Unit aimAt = PrimaryTarget();
            float turn = 1.9f * (1f + 0.15f * Level(MechUpgrade.Servos));
            if (Unit.Live(aimAt))
                unit.turretYaw = ApproachAngle(unit.turretYaw, Mathf.Atan2(aimAt.pos.x - unit.pos.x, aimAt.pos.y - unit.pos.y), turn * dt);
            else
                unit.turretYaw = ApproachAngle(unit.turretYaw, unit.yaw, turn * 0.5f * dt);

            foreach (var g in guns)
            {
                // A turret swings onto its target on its own ring, and home again when idle.
                if (g.part.turret)
                {
                    float rel = Valid(g, g.target) ? WrapAngle(Mathf.Atan2(g.target.pos.x - unit.pos.x, g.target.pos.y - unit.pos.y) - unit.turretYaw) : 0f;
                    g.yaw = ApproachAngle(g.yaw, rel, g.part.turnRate * (Valid(g, g.target) ? 1f : 0.4f) * dt);
                }
                g.cooldown -= dt;
                g.firing = Mathf.MoveTowards(g.firing, 0f, dt * (g.part.id == MechWeapon.Gatling ? 1.2f : 6f));
                // Re-pick every fifth of a second, or at once when the target is gone; with
                // nothing in reach it looks again on the same clock, not every frame.
                if ((g.retarget -= dt) <= 0f || (g.target != null && !Valid(g, g.target)))
                {
                    g.retarget = 0.2f + (g.shots & 3) * 0.02f;
                    g.refusedForFriends = false;
                    g.target = PickTarget(g);
                    // Idle because every target it could take had its side's men in the way: a hold (the knight's word).
                    if (g.target == null && g.refusedForFriends) heldForFriends++;
                }
                if (g.burstLeft > 0)
                {
                    if ((g.burstT -= dt) > 0f) continue;
                    if (!Valid(g, g.target)) { g.burstLeft = 0; continue; }
                    Shoot(g, now);
                    g.burstLeft--;
                    g.burstT = g.part.burstGap;
                    continue;
                }
                if (g.cooldown > 0f || !Valid(g, g.target) || !Aimed(g, g.target)) continue;
                // The time already past the reload carries over (an idle gun banks at most a
                // tick): reset to the full period, a 0.1 s flamer fired every other 0.1 s tick
                // at the evaluation's speed, so the slightest battle damage halved it.
                g.cooldown = Mathf.Max(g.cooldown, -dt) + g.part.cooldown * (1f + BatteredSlow * Battered);
                g.burstLeft = g.part.burst - 1;
                g.burstT = g.part.burstGap;
                Shoot(g, now);
            }
        }

        /// <summary>What the torso turns to: the AI's focus if an arm gun can reach it,
        /// else the target of its heaviest arm gun.</summary>
        Unit PrimaryTarget()
        {
            if (Unit.Live(focus) && world.Hostile(unit, focus) && (world.Allied(focus.team, unit.team) || world.Sees(unit.team, focus)))
                foreach (var g in guns)
                    if (g.kind == MountKind.Arm && InRange(g, focus)) return focus;
            Unit best = null;
            float bestDps = -1f;
            foreach (var g in guns)
            {
                if (g.kind != MountKind.Arm || !Valid(g, g.target)) continue;
                float d = g.part.Dps(g.target.def.Heavy);
                if (d > bestDps) { bestDps = d; best = g.target; }
            }
            if (best == null)
                foreach (var g in guns) if (Valid(g, g.target)) return g.target;
            return best;
        }

        bool InRange(MechGun g, Unit t)
        {
            float d = unit.Dist(t) - t.def.radius;
            return d <= Range(g) && d >= g.part.minRange;
        }

        bool Valid(MechGun g, Unit t) =>
            Unit.Live(t) && world.Hostile(unit, t) && !t.Untargetable && !world.SanctBlocks(unit, t) && (!t.def.flying || g.part.HitsAir) && InRange(g, t) &&
            // The new combat: the guns take only what its side knows of (its brain still knows everything), and a gun
            // with a burst holds while friends are by the target. Its own deserters, under the punishment, are its own.
            (world.Allied(t.team, unit.team) ||
             (world.Sees(unit.team, t) && FriendsOk(g, t)));

        /// <summary>A burst gun holds while friends are by its target (the flamers' splash is a cone's width, not a
        /// burst). Asked often (every frame's validity tests), so kept a quarter second for one target. Since friendly fire
        /// (2026-11-25) every gun counts the men it would catch (GameWorld.MechFriendsRisked) and fires if its knight
        /// will risk that many (FriendsAllowed); held, it looks for another target.</summary>
        bool FriendsOk(MechGun g, Unit t)
        {
            if (TacticalRules.LegacyFriendlyFire)
            {
                if (g.part.splash <= 0f || g.part.id == MechWeapon.Flamer || g.part.id == MechWeapon.FlameTower) return true;
                if (g.friendsFor == t && world.time < g.friendsUntil) return g.friendsOk;
                g.friendsFor = t;
                g.friendsUntil = world.time + 0.25f;
                g.friendsRisked = 0;
                g.friendsOk = world.FriendsClear(unit, t.pos, g.part.splash + 1.5f, 1f);
                return g.friendsOk;
            }
            if (g.friendsFor == t && world.time < g.friendsUntil) { if (!g.friendsOk) g.refusedForFriends = true; return g.friendsOk; }
            g.friendsFor = t;
            g.friendsUntil = world.time + 0.25f;
            g.friendsRisked = world.MechFriendsRisked(unit, this, g, t);
            g.friendsOk = g.friendsRisked <= FriendsAllowed(t);
            // Counted when a gun gives up its own target or the brain's focus, or stands idle for friends (TickGuns),
            // not every candidate a pick weighed.
            if (!g.friendsOk && (t == g.target || t == focus)) heldForFriends++;
            if (!g.friendsOk) g.refusedForFriends = true;
            return g.friendsOk;
        }

        /// <summary>How many of his side's men the knight will risk on a shot at <paramref name="t"/>: none when careful,
        /// up to four when he holds them cheap; one more for their Mech or a Mech-killer while he risks any.</summary>
        public int FriendsAllowed(Unit t)
        {
            float s = friendSpend;
            int n = s < 0.35f ? 0 : s < 0.6f ? 1 : s < 0.8f ? 2 : 4;
            if (n > 0 && (t.mech != null || t.def.vsMech > 2f)) n++;
            return n;
        }

        bool Aimed(MechGun g, Unit t)
        {
            if (g.part.turret)
                return Mathf.Abs(WrapAngle(Mathf.Atan2(t.pos.x - unit.pos.x, t.pos.y - unit.pos.y) - (unit.turretYaw + g.yaw))) < 0.35f;
            if (g.kind == MountKind.Top) return true;
            float want = Mathf.Atan2(t.pos.x - unit.pos.x, t.pos.y - unit.pos.y);
            // The arms swing a little either way of the torso.
            return Mathf.Abs(WrapAngle(want - unit.turretYaw)) < (g.part.id == MechWeapon.Flamer ? 0.45f : 0.3f);
        }

        /// <summary>The enemy in reach this gun is best used on: the AI's focus if it is
        /// fair game, else by what the gun is for, how close, how hurt and how crowded.</summary>
        Unit PickTarget(MechGun g)
        {
            float range = Range(g);
            // The enemy -- and its own side's deserters, while it is out to punish them.
            world.FoesNear(unit, range + 3f, near);
            var p = g.part;
            Unit best = null;
            float bestScore = float.MaxValue;
            candU.Clear();
            candS.Clear();
            foreach (var e in near)
            {
                // The new combat: only what this gun may fire at (unseen, or a burst with friends by it, it was picked
                // again every frame and never fired at).
                if (!world.Allied(e.team, unit.team) && !Valid(g, e)) continue;
                if (e.Untargetable || e.Type == UnitType.Ore) continue;
                if (e.def.flying && !p.HitsAir) continue;
                float d = unit.Dist(e) - e.def.radius;
                if (d > range || d < p.minRange) continue;
                bool heavy = e.def.Heavy;
                float score = d;
                // What the gun is for: a laser on a rifleman is a waste of a shot.
                float fit = heavy ? p.vsHeavy : p.vsLight;
                score -= fit * 25f;
                if (e.def.building) score += e.def.Armed ? 8f : 30f;     // units first, towers before barracks
                else if (!e.def.Armed) score += 10f;                     // Diggers after soldiers
                if (e.Type == UnitType.Mech) score -= 25f;               // the enemy Mech above all
                else if (e.def.vsMech > 2f) score -= 22f;                // then what is built to kill it (the Mech-Hunter)
                // Finish what is nearly dead.
                score -= (1f - Mathf.Clamp01(e.hp / Mathf.Max(1f, e.MaxHp))) * 12f;
                if (p.antiGroup)
                {
                    int crowd = 0;
                    foreach (var o in near)
                        if (o != e && (o.pos - e.pos).sqrMagnitude < p.splash * p.splash * 1.4f) crowd++;
                    score -= crowd * 9f;
                }
                if (e == focus) score -= 40f;
                // An arm gun fires only along the torso: something off to the side it
                // would have to wait for the torso to come round to.
                if (g.kind == MountKind.Arm)
                {
                    float off = Mathf.Abs(WrapAngle(Mathf.Atan2(e.pos.x - unit.pos.x, e.pos.y - unit.pos.y) - unit.turretYaw));
                    score += off * 14f;
                }
                // A turret turns quickly, but not instantly: what it already faces first.
                else if (p.turret)
                    score += Mathf.Abs(WrapAngle(Mathf.Atan2(e.pos.x - unit.pos.x, e.pos.y - unit.pos.y) - (unit.turretYaw + g.yaw))) * 3f;
                if (e == g.target) score -= 4f;                          // do not flit between equals
                candU.Add(e);
                candS.Add(score);
                if (score < bestScore) { bestScore = score; best = e; }
            }
            // A gun cover stops takes, of its three best, the first a round reaches: its sensors find men behind rocks and
            // walls, and one lying behind a rock soaked a gun's every round. All three behind cover, the best, to keep his
            // head down. The old senses never saw such a man, so `LegacyMechSensors` keeps the old pick.
            if (best == null || TacticalRules.LegacyMechSensors || !StoppedByCover(p)) return best;
            for (int tries = 0; tries < 3; tries++)
            {
                int k = -1;
                float s = float.MaxValue;
                for (int i = 0; i < candU.Count; i++) if (candS[i] < s) { s = candS[i]; k = i; }
                if (k < 0) break;
                var u = candU[k];
                if (u.def.bodyRadius <= 0f || world.MechLineOpen(Muzzle(g), u, unit)) return u;
                candS[k] = float.MaxValue;
            }
            return best;
        }

        void Shoot(MechGun g, float now)
        {
            g.shots++;
            g.lastShot = now;
            g.firing = 1f;
            kick = Mathf.Max(kick, g.part.kick);
            world.FireMechGun(unit, this, g, g.target);
        }

        /// <summary>Where a gun's shot leaves it, in the world: the waist, the mount on the
        /// frame and the muzzle on the weapon, turned with the torso.</summary>
        public Vector3 Muzzle(MechGun g)
        {
            var frame = design.Frame;
            float waist = MechKit.Point(design.Loco.model, "Waist", new Vector3(0f, design.Loco.waist, 0f)).y;
            Vector3 mount = MechKit.Point(frame.model, g.mount, DefaultMount(design.frame, g.mount));
            Vector3 muzzle = MechKit.Point(g.part.model, "Muzzle", DefaultMuzzle(g.part.id));
            // Left-hand mounts carry the weapon mirrored.
            if (mount.x < 0f) muzzle.x = -muzzle.x;
            // A turret's muzzle turns with its ring.
            if (g.part.turret)
            {
                float tc = Mathf.Cos(g.yaw), ts = Mathf.Sin(g.yaw);
                muzzle = new Vector3(muzzle.x * tc + muzzle.z * ts, muzzle.y, -muzzle.x * ts + muzzle.z * tc);
            }
            Vector3 local = (new Vector3(0f, waist, 0f) + mount + muzzle) * ModelScale;
            float c = Mathf.Cos(unit.turretYaw), s = Mathf.Sin(unit.turretYaw);
            Vector3 world3 = new Vector3(local.x * c + local.z * s, local.y, -local.x * s + local.z * c);
            return unit.Ground + world3 - Vector3.up * (world.GroundShape != null ? world.GroundShape.Drop(unit.pos) : 0f);
        }

        // Where the Blender kit puts things (Tools/blender/build_mechs.py), for a kit
        // that has not been built into the project yet.
        public static Vector3 DefaultMount(MechFrame f, string mount)
        {
            float s = f == MechFrame.Light ? 0.86f : f == MechFrame.Medium ? 1f : 1.14f;
            switch (mount)
            {
                case "ArmR": return new Vector3(1.95f, 0.95f, 0.30f) * s;
                case "ArmL": return new Vector3(-1.95f, 0.95f, 0.30f) * s;
                case "ShoulderR": return new Vector3(1.30f, 2.30f, -0.25f) * s;
                case "ShoulderL": return new Vector3(-1.30f, 2.30f, -0.25f) * s;
                case "Back": return new Vector3(0f, 2.15f, -1.05f) * s;
                case "Chest": return new Vector3(0f, 0.85f, 1.25f) * s;
                case "Crown": return new Vector3(0f, 3.05f, -0.15f) * s;
                default: return new Vector3(0f, 1.5f, 0f);
            }
        }

        public static Vector3 DefaultMuzzle(MechWeapon w)
        {
            switch (w)
            {
                case MechWeapon.Autocannon: return new Vector3(0f, 0f, 2.3f);
                case MechWeapon.Gatling: return new Vector3(0f, -0.05f, 2.1f);
                case MechWeapon.Missiles: return new Vector3(0f, 0.55f, 0.1f);
                case MechWeapon.Mortar: return new Vector3(0f, 1.15f, 0.55f);
                case MechWeapon.Laser: return new Vector3(0f, 0f, 2.7f);
                case MechWeapon.Flamer: return new Vector3(0f, -0.05f, 1.9f);
                case MechWeapon.FlameTower: return new Vector3(0f, 0.46f, 1.08f);
                case MechWeapon.Railgun: return new Vector3(0f, 0.05f, 3.7f);
                default: return new Vector3(0f, 0f, 1.5f);
            }
        }
    }
}
