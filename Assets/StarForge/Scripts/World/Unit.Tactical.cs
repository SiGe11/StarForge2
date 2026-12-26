// Unit.Tactical.cs -- what the game's combat keeps on a unit (GameWorld.Tactical.cs).
using UnityEngine;
using StarForge.Sim;

namespace StarForge.World
{
    public sealed partial class Unit
    {
        /// <summary>How it stands. Owned by the simulation; a soldier's thinking chooses it.</summary>
        [System.NonSerialized] public Posture posture;
        /// <summary>Until when each pact knows where it is (GameWorld.TickSpotting), and which of its units saw it last,
        /// tried first next time.</summary>
        [System.NonSerialized] PerSide<float> spotted;
        [System.NonSerialized] PerSide<Unit> seer;
        /// <summary>The side of the last foe whose hand hurt it, -1 before that (GameWorld.KillerOf).</summary>
        [System.NonSerialized] public int hurtBy = -1;
        /// <summary>When it last fired: a gun gives away where it is.</summary>
        [System.NonSerialized] public float firedAt = -99f;
        /// <summary>The wreck it left, for the view to keep while the record stands.</summary>
        [System.NonSerialized] public Hulk hulk;
        /// <summary>The fog cells it sees (GameWorld.UpdateSight), and where and when they were worked out.</summary>
        [System.NonSerialized] public ushort[] viewCells;
        [System.NonSerialized] public int viewCount = -1;
        [System.NonSerialized] public Vector2 viewFrom;
        /// <summary>Whom it found no line to, when and in what stance (GameWorld.NearestShootable and OpenTarget; and
        /// from its roof, TankGunTarget): a look tries those last, oldest first, so men behind cover nearer than the
        /// rest cannot use up every look. Made on first use.</summary>
        [System.NonSerialized] public GameWorld.LineMemory lineMem, gunMem;
        [System.NonSerialized] public float viewAt;
        /// <summary>Whether a round would reach its target from here, looked at a few times a second.</summary>
        [System.NonSerialized] public bool fireBlocked;
        /// <summary>Which way he leans out from cover for his shot at his target, -1, 0 or 1, and where
        /// that takes him on the ground. Set only by the look at his own target.</summary>
        [System.NonSerialized] public int leanSide;
        [System.NonSerialized] public Vector2 leanDir;
        [System.NonSerialized] bool fireLineClear;
        [System.NonSerialized] float fireLookAt = -99f;
        [System.NonSerialized] Unit fireLookedAt;
        /// <summary>When it next looks for another target, and how long it has stood with nowhere left
        /// to walk and no line to this one.</summary>
        [System.NonSerialized] float shootableLookAt, blockedFor, blockedBest;
        [System.NonSerialized] Unit blockedOf;
        const float GiveUpAfter = 3f;
        const float LineOnlyFor = 30f;   // long enough to have walked out of its sight
        /// <summary>It gave up on a target no way led to: until then it takes only what a round would reach.</summary>
        [System.NonSerialized] public float lineOnlyUntil;
        /// <summary>Where its side last knew its target to be. An order goes there, not to where a hidden
        /// unit has got to since.</summary>
        [System.NonSerialized] public Vector2 targetSeenAt;
        [System.NonSerialized] Unit targetSeenOf;

        /// <summary>Until when this pact knows where it is; ask <see cref="GameWorld.Sees"/> with a side.</summary>
        public float SpottedBy(int pact) => spotted[pact];
        public Unit SeenLastBy(int pact) => seer[pact];

        /// <summary>In cover he is out from it a moment before and after each round, and back behind it
        /// between them.</summary>
        public bool ShowsForShot => !Reloading && (cooldown <= PeekFor || cooldown >= def.cooldown - PeekFor);
        const float PeekFor = 0.12f;

        public void Spot(int pact, float until, Unit by)
        {
            spotted[pact] = Mathf.Max(until, gunShownUntil[pact]);   // the Gun Sheet's 5 s are not cut short (Unit.Survey)
            seer[pact] = by;
        }

        /// <summary>How tall a target it makes.</summary>
        public float BodyHeight
        {
            get
            {
                if (def.bodyRadius <= 0f) return Mathf.Max(0.5f, def.visualHeight);
                switch (posture)
                {
                    case Posture.Crouch: return Ducked ? DuckedHeight : 1.15f;
                    case Posture.Prone: return 0.5f;
                    default: return 1.8f;
                }
            }
        }

        /// <summary>Crouched in cover with his head down: hiding, or behind a low wall between the rounds he
        /// comes up for. The rig's crouch stands 1.15 m; a low wall stands at least
        /// <see cref="MapGenerator.DuckedClear"/> over a spot the cover search offers, and at 1.15 the top of his
        /// head took 2-9% of rounds there (against 29-75% in front of it).</summary>
        /// His eye is then 0.95 (at 1.05 he saw over what hid him).
        public bool Ducked => mode == SoldierMode.InCover && !risen && (hiding || leanSide == GameWorld.RiseOver);
        const float DuckedHeight = 1.0f;

        /// <summary>What a round stops on. A field hospital's no wider than its hole in the NavMesh: wider, a man at the tent's
        /// edge stood inside it, and no round reached him from any side.</summary>
        public float BodyRadius => def.bodyRadius > 0f ? def.bodyRadius : Mathf.Min(def.radius * 0.85f, CarveRadius(def));

        /// <summary>How high it looks from, over its own ground.</summary>
        public float EyeHeight
        {
            get
            {
                if (def.bodyRadius <= 0f) return Mathf.Max(1.5f, def.visualHeight * 0.8f);
                switch (posture)
                {
                    case Posture.Crouch: return Ducked ? 0.95f : 1.05f;
                    case Posture.Prone: return 0.35f;
                    default: return 1.7f;
                }
            }
        }

        /// <summary>How high its gun is, over its own ground.</summary>
        public float GunHeight
        {
            get
            {
                switch (posture)
                {
                    case Posture.Crouch: return 0.85f;
                    case Posture.Prone: return 0.3f;
                    default: return 1.25f;
                }
            }
        }

        /// <summary>What it is after, under the new rules: what its side no longer knows of it lets go,
        /// unless it was sent after it, and then it goes to where it was last known, and no further.</summary>
        void ReviewTarget()
        {
            if (!Live(target) || target.team == team) return;
            // Never an ally; nor a side a truce has since been made with.
            if (world.IsSide(target.team) && !world.AtWar(team, target.team)) { LetGoForTruce(target.team); return; }
            if (targetSeenOf != target) { targetSeenOf = target; targetSeenAt = target.pos; }
            if (world.Sees(team, target)) { targetSeenAt = target.pos; seenOf = target; seenPoint = target.pos; seenTime = world.time; return; }
            // Lost from sight: once, if smoke hides him, fire into it at where he was last seen.
            if (seenOf == target && blindFireUntil < seenTime) NoteLostInSmoke();
            if (!(order == Order.Attack && targetOrdered) || Dist(targetSeenAt) < 3f) { target = null; targetOrdered = false; }
        }

        /// <summary>Blind fire (2026-11-23): where its target was last seen and when, written only while its side sees
        /// him (never where an unseen enemy is), and, once he is lost in smoke, the point it fires into and until when.</summary>
        [System.NonSerialized] Vector2 seenPoint, blindAt;
        [System.NonSerialized] float seenTime = -99f, blindFireUntil = -99f, blindShotAt = -99f;
        [System.NonSerialized] int blindLobsLeft;
        [System.NonSerialized] Unit seenOf, blindOf;
        [System.NonSerialized] float blindFriendsLookAt;
        /// <summary>A blind or fire-at round held for a friend in its lane, until (its own clock: a cooldown rise plays a shot).</summary>
        [System.NonSerialized] float blindHoldUntil;
        [System.NonSerialized] bool blindFriendsOk;
        /// <summary>Firing at a point it was ordered to (CmdFireAt), not one it lost a man at.</summary>
        [System.NonSerialized] public bool fireAtOrdered;

        /// <summary>A rifle, machine gun or mortar on a soldier: it can fire at a point.</summary>
        public bool CanFireAtGround => CanFireBlind;

        /// <summary>A Hold or a Stop given (CmdHold, CmdStop) ends a "Fire at ground"; any other order ends it in UpdateCombat.</summary>
        public void EndFireAt()
        {
            if (!fireAtOrdered) return;
            fireAtOrdered = false;
            blindFireUntil = -99f;
        }

        /// <summary>The player's "Fire at ground": at this point while TacticalRules.FireAtLasts lasts (mortars
        /// FireAtLobs bombs), smoke or none; CmdFireAt has put it on Hold, and any other order ends it.</summary>
        public void OrderFireAt(Vector2 at)
        {
            blindAt = at;
            blindOf = null;
            blindFireUntil = world.time + TacticalRules.FireAtLasts;
            blindLobsLeft = TacticalRules.FireAtLobs;
            fireAtOrdered = true;
        }

        /// <summary>Firing into smoke just now: the rig holds its aim (read only by the view).</summary>
        public bool FiringBlind => world != null && world.time < blindFireUntil && world.time - blindShotAt < 1.5f;

        bool CanFireBlind => def.bodyRadius > 0f && ((def.shotSpread > 0f && def.weapon != WeaponKind.Sniper) || def.weapon == WeaponKind.Mortar);

        void NoteLostInSmoke()
        {
            if (TacticalRules.LegacySmoke || fireAtOrdered || !CanFireBlind || world.time - seenTime > 3f) return;
            if (Live(seenOf) && seenOf.Untargetable) return;   // a man struck down is fired on by no one (Unit.FogFire)
            if (!world.SmokeScreens(pos, seenPoint, team)) { NoteLostInFog(); return; }   // Unit.FogFire
            blindFog = false;
            blindAt = seenPoint;
            blindOf = seenOf;
            blindFireUntil = world.time + TacticalRules.BlindFireFor;
            blindLobsLeft = TacticalRules.BlindLobs;
            world.BlindEpisodes++;
        }

        /// <summary>Fire into the smoke at where the lost target was last seen: a rifle or machine gun at a slower pace
        /// and a wider error, a mortar a few bombs round the point. Stopped, never hiding, pinned or running; false if
        /// it did not fire.</summary>
        bool BlindFire(float dt)
        {
            float now = world.time;
            if ((TacticalRules.LegacySmoke && !fireAtOrdered) || now >= blindFireUntil || hiding || Moving || noMind) return false;
            if (mode == SoldierMode.Panic || mode == SoldierMode.ToCover || mode == SoldierMode.Pinned) return false;
            // The smoke gone: he is either seen again or not there; either way no more firing blind.
            if (!fireAtOrdered && Live(blindOf) && blindOf.Untargetable) { blindFireUntil = -99f; return false; }   // struck down meanwhile
            if (!fireAtOrdered && !blindFog && !world.SmokeScreens(pos, blindAt, team)) { blindFireUntil = -99f; return false; }
            if (!fireAtOrdered && blindFog && world.OwnSmokeBlocks(pos, blindAt, team)) { blindFireUntil = -99f; return false; }   // own smoke came down: not out of or through it
            float d = Dist(blindAt);
            if (d > def.range || d < def.minRange) return false;
            // Ducked behind a low wall his gun is under its top: only up over it (his own wall would take the rounds).
            if (leanSide == GameWorld.RiseOver && posture != Posture.Stand) return false;
            if (def.weapon == WeaponKind.Mortar)
            {
                if (blindLobsLeft <= 0) return false;
                // Friends near the point: asked twice a second, as FriendsAllow is (a grid search a tick per mortar).
                if (now >= blindFriendsLookAt)
                {
                    blindFriendsLookAt = now + 0.5f;
                    blindFriendsOk = world.FriendsClear(this, blindAt, def.splash + TacticalRules.BlindLobScatter + 1.5f, 2.6f);
                }
                if (!blindFriendsOk) return false;
            }
            float want = Mathf.Atan2(blindAt.x - pos.x, blindAt.y - pos.y);
            yaw = StarForge.SFMath.ApproachAngle(yaw, want, def.turnRate * dt);
            if (Mathf.Abs(StarForge.SFMath.WrapAngle(want - yaw)) > 0.35f || cooldown > 0f || Reloading || now < blindHoldUntil) return true;
            if (def.weapon == WeaponKind.Mortar)
            {
                if (!world.LobAt(this, blindAt)) return false;
                blindLobsLeft--;
                cooldown = Mathf.Min(cooldown, 0f) + def.cooldown;
            }
            else
            {
                // Not past a friend (friendly fire): held, and looked at again in a quarter second.
                if (!TacticalRules.LegacyFriendlyFire &&
                    world.FriendInLane(this, blindAt, def.shotSpread * TacticalRules.BlindSpreadMul * (1f + 1.2f * Mathf.Min(1f, suppression))) != null)
                {
                    blindHoldUntil = now + 0.25f;
                    world.RoundsHeldForFriends++;
                    return true;
                }
                cooldown = Mathf.Min(cooldown, 0f) + def.cooldown * TacticalRules.BlindCadenceMul;
                world.FireBlind(this, blindAt);
            }
            blindShotAt = now;
            world.RevealShooter(this, null, blindAt);
            SpendRound();
            return true;
        }

        /// <summary>Where a closing unit walks for its target.</summary>
        Vector2 TargetGoal => world.Sees(team, target) ? target.pos : targetSeenAt;

        /// <summary>The same, for the half of a squad working round it: to one side, on ground he can reach.</summary>
        Vector2 ClosingGoal
        {
            get
            {
                Vector2 way = world.FlankPull(this, target);
                return way == Vector2.zero ? TargetGoal : world.NearestReachable(this, TargetGoal + way * FlankWide);
            }
        }
        const float FlankWide = 12f;

        /// <summary>Its target is out of reach, or no round would get to it. Free to choose, it takes another
        /// a round would reach: what fights back first, and closing on something that fights back only
        /// another that does (as the old give-way rule). If the way there does not get there (a partial
        /// path: it may stand on ground cut off from it) and three seconds gain it nothing, it gives the
        /// target up: an attack-move walks on, an attack order ends, and for a while it takes only what a
        /// round would reach. A longer way round that does get there, it walks.</summary>
        void FireBlocked(float dt)
        {
            bool closing = order == Order.Attack || order == Order.AttackMove;
            if (!(order == Order.Attack && targetOrdered) && def.DirectFire && world.time >= shootableLookAt)
            {
                shootableLookAt = world.time + 0.5f;
                var open = world.NearestShootable(this, true);
                // Anything else only once no fresh man was left untried: with one left, the next look may find him.
                if (open == null && world.LastLookWalkedAll && !(closing && GameWorld.FightsBack(target))) open = world.NearestShootable(this, false);
                if (open != null && open != target) { target = open; targetOrdered = false; fireLookAt = -99f; blockedFor = 0f; return; }
            }
            if (!closing || agent == null || !agent.enabled || !agent.isOnNavMesh) { blockedFor = 0f; return; }
            // Stopped for his turn he gains nothing, and that says nothing about the way.
            if (!SquadLetsMove()) { blockedFor = 0f; return; }
            // Closing asks for its path afresh every half second or so: asking says nothing either way.
            if (agent.pathPending) return;
            if (agent.pathStatus == UnityEngine.AI.NavMeshPathStatus.PathComplete) { blockedFor = 0f; return; }
            float d = Dist(target);
            if (blockedOf != target || blockedFor <= 0f || d < blockedBest - 0.5f) { blockedOf = target; blockedBest = d; blockedFor = dt; return; }
            blockedFor += dt;
            if (blockedFor < GiveUpAfter) return;
            lineOnlyUntil = world.time + LineOnlyFor;
            target = null;
            targetOrdered = false;
            blockedFor = 0f;
            // Off the partial path it was on, or it walks that to its end first.
            if (order == Order.AttackMove) MoveTo(orderPos);
        }

        /// <summary>Having given a target up, what it takes instead: only what a round would reach,
        /// looked for twice a second.</summary>
        Unit ShootableNow()
        {
            if (world.time < shootableLookAt) return null;
            shootableLookAt = world.time + 0.5f;
            var open = world.NearestShootable(this, true);
            if (open == null && world.LastLookWalkedAll) open = world.NearestShootable(this, false);
            return open;
        }

        /// <summary>Would a round reach what it is aimed at? Asked as it aims, so kept for a quarter of
        /// a second: the ground under a walking soldier does not change faster than that.</summary>
        bool LineOfFireNow()
        {
            if (fireLookedAt != target || world.time >= fireLookAt)
            {
                fireLookedAt = target;
                fireLineClear = world.LineOfFire(this, target, out leanSide);
                fireLookAt = world.time + (fireLineClear ? 0.25f : 0.5f);
                Vector2 to = target.pos - pos;
                float len = to.magnitude;
                // Which way that takes him, on the ground: what shows of him to anyone.
                leanDir = leanSide == 0 || leanSide == GameWorld.RiseOver || len < 1e-3f ? Vector2.zero : new Vector2(-to.y, to.x) / len * leanSide;
            }
            return fireLineClear;
        }
    }
}
