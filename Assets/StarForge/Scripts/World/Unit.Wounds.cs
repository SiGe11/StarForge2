// Unit.Wounds.cs -- a soldier struck down but not killed (GameWorld.Wounds), and the comrade dragging him.
// The wounded man lies (or crawls for his side's field hospital), takes no orders, is aimed at by no one and
// is still struck by what flies past or bursts near him; left alone he bleeds out. A comrade or a field
// celebrant drags him by the collar to the hospital, where the guild's surgeons (never shown) mend him.
// Every link (fetchedBy, tendedBy, aiding) is checked from both ends each tick: a dead or gone partner
// leaves the man lying, never stuck in a drag.
using UnityEngine;
using UnityEngine.AI;
using StarForge.Sim;
using static StarForge.SFMath;

namespace StarForge.World
{
    public enum WoundStage : byte { None, Shock, Lying, Crawling, Dragged, Mending }

    public sealed partial class Unit
    {
        /// <summary>Struck down, alive: hp 1, no orders, aimed at by no one (folded into Untargetable), still
        /// struck by stray rounds and bursts (GameWorld.StraysOnLine, StraysInBurst).</summary>
        [System.NonSerialized] public bool wounded;
        [System.NonSerialized] public WoundStage woundStage;
        /// <summary>Seconds of lying or crawling left before he bleeds out (paused while someone has him).</summary>
        [System.NonSerialized] public float bleedLeft;
        [System.NonSerialized] public float woundAt, woundStageUntil;
        /// <summary>The comrade fetching or dragging him.</summary>
        [System.NonSerialized] public Unit fetchedBy;
        /// <summary>The field celebrant kneeling with or dragging him (her id), -1 none.</summary>
        [System.NonSerialized] public int tendedBy = -1;
        /// <summary>The field hospital he is crawling to or lies at, and his bed there (-1 waiting for one).</summary>
        [System.NonSerialized] public Unit hospital;
        [System.NonSerialized] public int bed = -1;
        /// <summary>A fetch of him ended stuck: no comrade tries again before this (a celebrant still may).</summary>
        [System.NonSerialized] public float noFetchUntil;
        [System.NonSerialized] float crawlPathAt, crawlBest, crawlStallFrom;

        /// <summary>The wounded man he has gone to fetch; dragging once he has him by the collar.</summary>
        [System.NonSerialized] public Unit aiding;
        [System.NonSerialized] public bool dragging;
        [System.NonSerialized] Order aidOrder;
        [System.NonSerialized] Vector2 aidOrderPos, aidFrom;
        [System.NonSerialized] Unit aidTarget;
        [System.NonSerialized] float aidPathAt, aidStallFrom;
        [System.NonSerialized] Vector2 aidStallAt;
        /// <summary>The squad he left to fetch a man: one fetch a squad at a time (GameWorld.LookForHelpers).</summary>
        [System.NonSerialized] public Squad aidSquad;

        /// <summary>By custom nobody aims at it: the guild's field hospital (lore section 10).</summary>
        public bool Spared => def != null && def.type == UnitType.FieldHospital;
        /// <summary>Struck by its own side (GameWorld.CmdDismantle): the view lowers it, no debris or char.</summary>
        [System.NonSerialized] public bool dismantled;
        /// <summary>Nothing can hurt it at all: a Mech still coming down, a unit in the sanctuary's grounds.</summary>
        public bool Immune => (mech != null && !mech.Landed) || inGrounds || OnLitter;

        /// <summary>On a Wain's litter: never hurt while it stands or goes down (set down the next tick, GameWorld.TickWounds).</summary>
        bool OnLitter => wounded && woundStage == WoundStage.Mending && bed >= 0 && hospital != null && hospital.def.type == UnitType.Wain;

        /// <summary>Free to go for a wounded comrade: out of the fight for a while, not pinned or hurried, on no
        /// order that needs him where he is (an Attack, a "Fire at ground").</summary>
        public bool MayAid =>
            !wounded && !deserted && !noMind && !hurry && aiding == null && def.bodyRadius > 0f && !inGrounds &&
            (mode == SoldierMode.Free || Braced) && throwing == Thrown.None && !Fleeing && !fireAtOrdered &&   // a defence position (Unit.Brace) is no fight
            suppression < GameWorld.AidSuppressionMax &&
            world.time - lastFiredAtT > GameWorld.AidQuietFor && world.time - lastDamagedT > GameWorld.AidQuietFor &&
            (order == Order.Idle || order == Order.Hold || order == Order.Move || order == Order.AttackMove) &&
            !Live(target) && (squad == null || !squad.contact);

        static Vector2 Fwd(float y) => new Vector2(Mathf.Sin(y), Mathf.Cos(y));

        // ------------------------------------------------------------ the wounded man
        /// <summary>Struck down (GameWorld.TryWound): nothing of how he was fighting comes with him.</summary>
        internal void Wound(float bleed, float shock)
        {
            if (aiding != null) EndAid(true, AidEnd.Struck);
            StandDown();
            EndFireAt();
            wounded = true;
            woundStage = WoundStage.Shock;
            woundAt = world.time;
            woundStageUntil = world.time + shock;
            bleedLeft = bleed;
            hp = 1f;
            posture = Posture.Prone;
            soldierPace = 0f;
            order = Order.Idle;
            target = null;
            targetOrdered = false;
            harvestNode = null;
            lineMem = null; gunMem = null;
            fetchedBy = null;
            tendedBy = -1;
            hospital = null;
            bed = -1;
            Halt();
        }

        void TickWounded(float dt)
        {
            float now = world.time;
            // A partner gone (dead, mended, given other orders) lets go of him.
            if (fetchedBy != null && (!Live(fetchedBy) || fetchedBy.aiding != this || fetchedBy.deserted)) fetchedBy = null;
            if (tendedBy >= 0 && !world.CelebrantHas(tendedBy, this)) tendedBy = -1;
            if (woundStage == WoundStage.Dragged && !(fetchedBy != null && fetchedBy.dragging && !fetchedBy.deserted) && !world.CelebrantDrags(tendedBy, this))
                LayDown();
            if (woundStage == WoundStage.Mending && (!Live(hospital) || !hospital.Complete)) { hospital = null; bed = -1; LayDown(); }

            switch (woundStage)
            {
                case WoundStage.Shock:
                    if (now >= woundStageUntil) world.AfterShock(this);
                    break;
                case WoundStage.Crawling:
                    Crawl(dt);
                    break;
            }
            // Bleeding, unless someone has him or he is in the surgeons' hands.
            bool held = tendedBy >= 0 || woundStage == WoundStage.Dragged || woundStage == WoundStage.Mending;
            if (!held && (bleedLeft -= dt) <= 0f) { world.BleedOut(this); return; }
            if (woundStage == WoundStage.Crawling) CrawlFacing(dt);
            else if (woundStage == WoundStage.Lying || woundStage == WoundStage.Shock) UpdateFacing(dt);
        }

        /// <summary>He crawls on his back, head first, pushing with a heel (build_soldier_rig.py WoundedCrawl): he goes
        /// against his forward, as he is dragged.</summary>
        void CrawlFacing(float dt)
        {
            if (agent == null || !agent.enabled) return;
            agent.speed = GameWorld.WoundCrawlSpeed;
            Vector3 v = agent.velocity;
            if (new Vector2(v.x, v.z).sqrMagnitude > 0.01f) yaw = ApproachAngle(yaw, Mathf.Atan2(-v.x, -v.z), 1.5f * dt);
            transform.rotation = Quaternion.Euler(0f, yaw * Mathf.Rad2Deg, 0f);
        }

        /// <summary>For his side's field hospital on his own, at a wounded man's crawl.</summary>
        internal void StartCrawl(Unit to)
        {
            hospital = to;
            woundStage = WoundStage.Crawling;
            soldierPace = GameWorld.WoundCrawlSpeed / Mathf.Max(0.5f, def.speed);
            crawlPathAt = 0f;
            crawlBest = float.MaxValue;
            crawlStallFrom = world.time;
        }

        void Crawl(float dt)
        {
            if (fetchedBy != null || tendedBy >= 0 || !Live(hospital) || !hospital.Complete) { hospital = null; LayDown(); return; }
            Vector2 door = world.HospitalDoor(hospital);
            if (world.AtHospital(hospital, pos, door)) { world.HandOver(this, hospital); return; }
            soldierPace = GameWorld.WoundCrawlSpeed / Mathf.Max(0.5f, def.speed);
            if ((crawlPathAt -= dt) <= 0f) { MoveTo(door); crawlPathAt = 1.5f; }
            float d = Dist(door);
            // Ten seconds and no half-metre gained (held by the crowd, no way there): he lies where he is.
            if (d < crawlBest - 0.5f) { crawlBest = d; crawlStallFrom = world.time; }
            else if (world.time - crawlStallFrom > 10f) { hospital = null; LayDown(); }
        }

        /// <summary>Lying where he is, on the ground units walk (others step round him), bleeding again unless held.</summary>
        internal void LayDown()
        {
            woundStage = WoundStage.Lying;
            posture = Posture.Prone;
            soldierPace = 0f;
            RestoreAgent(transform.position);
            Halt();
        }

        /// <summary>Carried by another: off the NavMesh, put where the hands holding him are.</summary>
        internal void BeginDragged()
        {
            woundStage = WoundStage.Dragged;
            posture = Posture.Prone;
            if (agent != null && agent.enabled) { if (agent.isOnNavMesh) agent.ResetPath(); agent.enabled = false; }
        }

        internal void PlaceDragged(Vector2 at, float facing)
        {
            transform.position = world.Map.Ground(at);
            yaw = facing;
            transform.rotation = Quaternion.Euler(0f, yaw * Mathf.Rad2Deg, 0f);
        }

        /// <summary>His hospital struck (GameWorld.CmdDismantle): set down by its door, still wounded, bleeding again.</summary>
        internal void SetDownAt(Vector2 at)
        {
            hospital = null;
            bed = -1;
            PlaceDragged(at, yaw);
            LayDown();
        }

        /// <summary>On a cot at the hospital (or by its door, waiting for one): in the surgeons' hands.</summary>
        internal void LieAt(Unit h, int bedIndex, Vector2 at, float facing, float lift = 0f)
        {
            hospital = h;
            bed = bedIndex;
            woundStage = WoundStage.Mending;
            woundStageUntil = world.time + world.MendTimeOf(h);   // a Wain's litter is slower (GameWorld.Companies)
            posture = Posture.Prone;
            if (agent != null && agent.enabled) { if (agent.isOnNavMesh) agent.ResetPath(); agent.enabled = false; }
            PlaceDragged(at, facing);
            if (lift > 0f) transform.position += Vector3.up * lift;   // on the pallet, not in it
        }

        /// <summary>Mended: up at half his strength, standing by the hospital, his side's again to command.</summary>
        internal void Rise(float hpShare)
        {
            wounded = false;
            woundStage = WoundStage.None;
            hp = Mathf.Max(1f, MaxHp * hpShare);
            posture = Posture.Stand;
            soldierPace = 1f;
            fetchedBy = null;
            tendedBy = -1;
            hospital = null;
            bed = -1;
            order = Order.Idle;
            suppression = 0f;
            lastDamagedT = world.time;   // no veteran's patching-up the moment he stands
            RestoreAgent(transform.position);
            Halt();
        }

        void RestoreAgent(Vector3 near)
        {
            if (agent == null) return;
            if (agent.enabled && agent.isOnNavMesh) return;
            if (!NavMesh.SamplePosition(near, out var hit, 4f, agent.areaMask) && !NavMesh.SamplePosition(near, out hit, 10f, NavMesh.AllAreas)) return;
            agent.enabled = true;
            agent.Warp(hit.position);
            CachePosition();
        }

        // ------------------------------------------------------------ the comrade fetching him
        /// <summary>Off to fetch a wounded comrade (GameWorld.LookForHelpers). He leaves his squad and comes back
        /// to his order when the man is handed over.</summary>
        internal void BeginAid(Unit man)
        {
            aiding = man;
            dragging = false;
            man.fetchedBy = this;
            if (man.woundStage == WoundStage.Crawling) { man.hospital = null; man.LayDown(); }
            aidOrder = order;
            aidOrderPos = orderPos;
            aidTarget = target;
            aidFrom = pos;
            aidPathAt = 0f;
            aidStallAt = pos;
            aidStallFrom = world.time;
            aidSquad = squad;
            world.DropFromSquad(this);
            StandDown();
            Halt();
        }

        /// <summary>The fetch, while it lasts (true): to the man's head, then backwards to the hospital with him.</summary>
        bool TickAid(float dt)
        {
            var man = aiding;
            if (!Live(man) || !man.wounded || man.fetchedBy != this || man.woundStage == WoundStage.Mending) { EndAid(false, AidEnd.Gone); return false; }
            // His owner's order comes first: a new one, and he lets go (keeping the way the order gave him).
            if (order != aidOrder || target != aidTarget || (orderPos - aidOrderPos).sqrMagnitude > 1f) { EndAid(true, AidEnd.NewOrder); return false; }
            // Fire on him: he drops the man and goes back to his own order.
            if (suppression > GameWorld.AidSuppressionMax * 2f || world.time - lastDamagedT < 0.3f) { EndAid(true, AidEnd.Fire); return false; }
            var hosp = world.HospitalFor(team, man.pos);
            if (hosp == null) { EndAid(true, AidEnd.NoHospital); return false; }
            posture = Posture.Stand;
            if (!dragging)
            {
                // To his head (he lies with his feet to his front): there the man is before him as he takes hold.
                Vector2 grip = man.pos - Fwd(man.yaw) * GameWorld.DragReach;
                if (Dist(grip) < 0.7f || Dist(man) < GameWorld.DragReach * 0.6f)
                {
                    dragging = true;
                    yaw = man.yaw;
                    man.BeginDragged();
                    aidPathAt = 0f;
                    aidStallAt = pos;
                    aidStallFrom = world.time;
                    world.DragsTaken++;
                    return true;
                }
                soldierPace = 1f;
                if ((aidPathAt -= dt) <= 0f) { MoveTo(world.NearestReachable(this, grip)); aidPathAt = 0.8f; }
                if (Stuck()) { EndAid(true, AidEnd.Stuck); return false; }
                UpdateFacing(dt);
                return true;
            }
            Vector2 door = world.HospitalDoor(hosp);
            if (world.AtHospital(hosp, pos, door) || world.AtHospital(hosp, man.pos, door))
            {
                world.HandOver(man, hosp);
                world.DragsDone++;
                EndAid(false, AidEnd.HandedOver);
                return false;
            }
            if ((aidPathAt -= dt) <= 0f) { MoveTo(door); aidPathAt = 1f; }
            DragStep(dt, man, GameWorld.DragSpeed);
            if (Stuck()) { EndAid(true, AidEnd.Stuck); return false; }
            return true;
        }

        /// <summary>Eight seconds and not three-quarters of a metre moved: held by the crowd or no way on. Judged by
        /// movement, not by nearing the goal (the way round a tent first leads away from its door).</summary>
        bool Stuck()
        {
            if ((pos - aidStallAt).sqrMagnitude > 0.75f * 0.75f) { aidStallAt = pos; aidStallFrom = world.time; return false; }
            return world.time - aidStallFrom > 8f;
        }

        /// <summary>Walking backwards at the drag's pace, facing the man, who lies before him.</summary>
        void DragStep(float dt, Unit man, float speed)
        {
            if (agent != null && agent.enabled) agent.speed = speed;
            Vector3 v = agent != null && agent.enabled ? agent.velocity : Vector3.zero;
            if (new Vector2(v.x, v.z).sqrMagnitude > 0.04f)
                yaw = ApproachAngle(yaw, Mathf.Atan2(-v.x, -v.z), 2.5f * dt);
            transform.rotation = Quaternion.Euler(0f, yaw * Mathf.Rad2Deg, 0f);
            man.PlaceDragged(pos + Fwd(yaw) * GameWorld.DragReach, yaw);
        }

        internal enum AidEnd : byte { Gone, NewOrder, Fire, NoHospital, Stuck, HandedOver, Struck, Deserted }

        /// <summary>Done with the fetch. Dropped, the man lies where he is. Handed over (or the man gone), he goes back
        /// to his order, or to where he left from if it was to stand; under fire or stuck he takes up his order where he
        /// is; a new order keeps the way it gave him (a Halt here left a Move with no path, which KeepGoing then read
        /// as arrived; it would now cost him the asking again).</summary>
        internal void EndAid(bool dropped, AidEnd why)
        {
            var man = aiding;
            aiding = null;
            aidSquad = null;
            world.AidEnded(why);
            if (man != null)
            {
                if (man.fetchedBy == this) man.fetchedBy = null;
                if (dropped && dragging && Live(man) && man.wounded && man.woundStage == WoundStage.Dragged) man.LayDown();
                if (why == AidEnd.Stuck) man.noFetchUntil = world.time + 20f;
            }
            dragging = false;
            soldierPace = 1f;
            if (why == AidEnd.NewOrder || dying) return;
            Halt();
            if (why == AidEnd.HandedOver || why == AidEnd.Gone)
            {
                if (order == Order.Idle || order == Order.Hold) { order = Order.Move; orderPos = aidFrom; MoveTo(aidFrom); }
                else if (order == Order.Move || order == Order.AttackMove) MoveTo(orderPos);
            }
            else if (order == Order.Move || order == Order.AttackMove) MoveTo(orderPos);
        }

        /// <summary>Stop or Hold given: he lets go (CmdStop, CmdHold: the order kind may stay the same).</summary>
        public void CancelAid() { if (aiding != null) EndAid(true, AidEnd.NewOrder); }

        /// <summary>What the view shows him doing (presentation only).</summary>
        public bool ShownDragging => dragging && aiding != null;
    }
}
