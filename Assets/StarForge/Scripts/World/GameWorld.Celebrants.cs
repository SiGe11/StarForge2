// GameWorld.Celebrants.cs -- the field celebrants (lampwardens; lore section 4: "Every wing carries field
// celebrants ... the only white figures on a battlefield, and by custom nobody aims at them").
// Three a side live at the camp: by the side's field hospital, or by its start before one stands. Up to two
// a side walk out to the wounded, three times in four to their own side's: each kneels with a man (he bleeds
// no more while she stays), then drags her own side's man to their hospital; an enemy's man she only stays
// with, and his own side fetches him. Not Units: nothing picks them as a target or counts them; a round
// flying past its mark or a burst near her still hurts her (GameWorld.StraysOnLine, StraysInBurst). One
// killed is replaced from the camp after a while. Her own random stream. Drawn by View/FXDirector.Celebrants.
// Lore kept (the user's call, 2026-11-25): the guild's surgeons mend; celebrants comfort and bring men in.
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;
using StarForge.Sim;
using static StarForge.SFMath;

namespace StarForge.World
{
    public enum CelebrantDoing : byte { Home, Going, Kneeling, Dragging, Returning, Fallen }

    public sealed class Celebrant
    {
        public int id, team, slot;
        public Vector2 pos, heading;
        public float yaw;
        public float hp = GameWorld.CelebrantHp;
        public CelebrantDoing doing;
        /// <summary>The man she is going to, kneeling with or dragging; at camp, the man on her cot.</summary>
        public Unit patient;
        /// <summary>Dragging: she has him by the collar (else still stepping round to his head).</summary>
        public bool holding;
        /// <summary>Kneeling with a man on a cot at the camp, not one out on the field.</summary>
        public bool atCamp;
        public float until, since, pathAt, best, stallFrom;
        /// <summary>Match times of her last hurt and of her fall (-1 standing), for the view.</summary>
        public float hitAt = -99f, fellAt = -1f;
        /// <summary>Over the ground this tick, metres a second (the view's walk).</summary>
        public float speed;
        public readonly Vector3[] corners = new Vector3[24];
        public int cornerCount, corner;
        public Vector2 pathGoal;
        /// <summary>The last path asked for ends short of its goal (or there was none): she stops at its end.</summary>
        public bool pathShort;
        /// <summary>Her place at the camp, looked up again every two seconds (a hospital may go up or fall).</summary>
        public Vector2 home;
        public float homeAt = -1f;
        /// <summary>Going: since when she has stood short of him waiting for the rounds round him to stop (-1 not waiting).</summary>
        public float waitFrom = -1f;
        public bool Down => doing == CelebrantDoing.Fallen;
        public bool Out => doing == CelebrantDoing.Going || doing == CelebrantDoing.Kneeling || doing == CelebrantDoing.Dragging;
        /// <summary>How high she stands, for a round's line: kneeling, bent to a drag, upright.</summary>
        public float BodyHeight => doing == CelebrantDoing.Kneeling ? 1.15f : doing == CelebrantDoing.Dragging ? 1.4f : 1.7f;
    }

    public sealed partial class GameWorld
    {
        public const int CelebrantsPerSide = 3, CelebrantsOut = 2;
        // Her clips' paces (build_celebrant_rig.py check): Walk's feet 1.42 m/s, Drag's 0.84 at speed 1.
        public const float CelebrantHp = 40f, CelebrantWalk = 1.6f, CelebrantDragSpeed = 0.95f, CelebrantBodyR = 0.28f;
        public const float KneelMin = 6f, KneelMax = 10f, KneelEnemyFor = 30f, CelebrantReplace = 120f, FallenLies = 20f;
        public const float OwnShare = 0.75f, ScorcherBerth = 8f, CelebrantReach = 160f;
        // Ground is hot while a soldier within HotReach of it was fired at or hit in the last HotFor seconds; she
        // waits HotWaitFrom metres out for up to HotWaitMax, then goes in anyway.
        public const float HotReach = 12f, HotFor = 3f, HotWaitFrom = 35f, HotWaitMax = 25f;
        /// <summary>Seconds a man lies before the other side's celebrants may go to him (his own get the first call).</summary>
        public const float EnemyGrace = 20f;

        [System.NonSerialized] public readonly List<Celebrant> celebrants = new List<Celebrant>(8);
        [System.NonSerialized] readonly List<(int team, int slot, float at)> celebrantsDue = new List<(int, int, float)>(4);
        [System.NonSerialized] Rng celebrantRng;
        [System.NonSerialized] NavMeshPath celebrantPath;
        [System.NonSerialized] int celebrantIds;
        [System.NonSerialized] float celebrantLookNext;
        [System.NonSerialized] readonly List<Unit> pickOwn = new List<Unit>(16), pickTheirs = new List<Unit>(16);
        [System.NonSerialized] public int CelebrantTends, CelebrantTendsEnemy, CelebrantDragsDone, CelebrantHits, CelebrantsFell;

        void BeginCelebrants(uint seed)
        {
            celebrants.Clear();
            celebrantsDue.Clear();
            celebrantIds = 0;
            celebrantLookNext = 0f;
            CelebrantTends = CelebrantTendsEnemy = CelebrantDragsDone = CelebrantHits = CelebrantsFell = 0;
            if (LegacyWounds || !rules.celebrants || map == null) return;
            for (int t = 0; t < sideCount; t++)
                for (int k = 0; k < CelebrantsPerSide; k++)
                    SpawnCelebrant(t, k);
        }

        void SpawnCelebrant(int team, int slot)
        {
            var c = new Celebrant { id = ++celebrantIds, team = team, slot = slot, doing = CelebrantDoing.Home };
            c.pos = HomeSpot(team, slot);
            Vector2 mid = new Vector2(MapSize * 0.5f, MapSize * 0.5f) - c.pos;
            c.yaw = Mathf.Atan2(mid.x, mid.y);
            celebrants.Add(c);
        }

        /// <summary>Where she waits: before the side's hospital nearest its start, side by side; with none, beside
        /// the start toward the middle (where the night's still figure stood).</summary>
        Vector2 HomeSpot(int team, int slot)
        {
            Vector2 start = map.StartPos(team);
            var h = HospitalFor(team, start, true);   // a tent, never a Wain (it moves)
            Vector2 p;
            if (h != null)
            {
                Vector2 door = HospitalDoor(h);
                Vector2 z = door - h.pos;
                z = z.sqrMagnitude > 0.01f ? z.normalized : Vector2.up;
                Vector2 x = new Vector2(z.y, -z.x);
                p = door + z * 2.6f + x * (slot - 1) * 1.6f;
            }
            else
            {
                Vector2 mid = new Vector2(MapSize * 0.5f, MapSize * 0.5f);
                Vector2 dir = (mid - start).sqrMagnitude > 1f ? (mid - start).normalized : Vector2.up;
                Vector2 x = new Vector2(dir.y, -dir.x);
                p = start + dir * 9f + x * (slot - 1) * 1.6f;
            }
            return NavMesh.SamplePosition(map.Ground(p), out var hit, 4f, GroundAreas) ? new Vector2(hit.position.x, hit.position.z) : p;
        }

        internal bool CelebrantHas(int id, Unit man)
        {
            foreach (var c in celebrants)
                if (c.id == id) return !c.Down && c.patient == man && (c.doing == CelebrantDoing.Kneeling || c.doing == CelebrantDoing.Dragging);
            return false;
        }

        internal bool CelebrantDrags(int id, Unit man)
        {
            if (id < 0) return false;
            foreach (var c in celebrants)
                if (c.id == id) return !c.Down && c.doing == CelebrantDoing.Dragging && c.holding && c.patient == man;
            return false;
        }

        internal int CelebrantTeam(int id)
        {
            foreach (var c in celebrants) if (c.id == id) return c.team;
            return -1;
        }

        int CelebrantsOutOf(int team)
        {
            int n = 0;
            foreach (var c in celebrants) if (c.team == team && c.Out && !c.atCamp) n++;
            return n;
        }

        void TickCelebrants(float dt)
        {
            if (celebrants.Count == 0 && celebrantsDue.Count == 0) return;
            for (int i = celebrantsDue.Count - 1; i >= 0; i--)
                if (time >= celebrantsDue[i].at) { SpawnCelebrant(celebrantsDue[i].team, celebrantsDue[i].slot); celebrantsDue.RemoveAt(i); }
            bool look = time >= celebrantLookNext;
            if (look) celebrantLookNext = time + 1f;
            for (int i = celebrants.Count - 1; i >= 0; i--)
            {
                var c = celebrants[i];
                c.speed = 0f;
                switch (c.doing)
                {
                    case CelebrantDoing.Fallen:
                        if (time - c.fellAt > FallenLies)
                        {
                            celebrants.RemoveAt(i);
                            celebrantsDue.Add((c.team, c.slot, c.fellAt + CelebrantReplace));
                        }
                        break;
                    case CelebrantDoing.Home:
                        TickHome(c, dt, look);
                        break;
                    case CelebrantDoing.Going:
                        TickGoing(c, dt);
                        break;
                    case CelebrantDoing.Kneeling:
                        TickKneeling(c);
                        break;
                    case CelebrantDoing.Dragging:
                        TickCelebrantDrag(c, dt);
                        break;
                    case CelebrantDoing.Returning:
                        if (Walk(c, Home(c), CelebrantWalk, dt, false) < 0.8f) c.doing = CelebrantDoing.Home;
                        break;
                }
            }
        }

        void TickHome(Celebrant c, float dt, bool look)
        {
            // Out to the field when a man lies there and fewer than two of hers are out already.
            if (look && CelebrantsOutOf(c.team) < CelebrantsOut)
            {
                var man = PickPatient(c);
                if (man != null)
                {
                    Release(c);
                    c.patient = man;
                    c.doing = CelebrantDoing.Going;
                    c.pathAt = 0f;
                    c.best = float.MaxValue;
                    c.stallFrom = time;
                    return;
                }
            }
            // At the camp: by the man on her cot, if there is one (the view's comfort), else her place.
            Unit cot = null;
            foreach (var w in woundedNow)
                if (w.team == c.team && w.woundStage == WoundStage.Mending && w.bed == c.slot && w.hospital != null &&
                    HospitalFor(c.team, map.StartPos(c.team), true) == w.hospital) { cot = w; break; }
            if (cot != null)
            {
                // At the head of his pallet, facing down it (the next pallet lies 0.87 m to either side).
                Vector2 head = cot.pos - new Vector2(Mathf.Sin(cot.yaw), Mathf.Cos(cot.yaw)) * 1.75f;
                if (Walk(c, head, CelebrantWalk, dt, false) < 0.5f)
                {
                    c.patient = cot;
                    c.atCamp = true;
                    c.yaw = cot.yaw;
                }
                return;
            }
            c.patient = null;
            c.atCamp = false;
            Walk(c, Home(c), CelebrantWalk, dt, false);
        }

        Vector2 Home(Celebrant c)
        {
            if (time >= c.homeAt) { c.home = HomeSpot(c.team, c.slot); c.homeAt = time + 2f; }
            return c.home;
        }

        /// <summary>A man lying on the field nobody has: three times in four her own side's when both lie out,
        /// the nearest of that side; not a flame-trooper, nor one with a flame-trooper standing near (lore:
        /// celebrants keep their distance), nor one another celebrant is already going to.</summary>
        Unit PickPatient(Celebrant c)
        {
            pickOwn.Clear();
            pickTheirs.Clear();
            foreach (var w in woundedNow)
            {
                if (w.dying || !w.wounded || w.fetchedBy != null || (w.tendedBy >= 0 && !Relieves(c, w))) continue;
                // The other side's celebrants leave a man to his own for a while.
                if (w.team != c.team && time - w.woundAt < EnemyGrace) continue;
                if (w.woundStage != WoundStage.Lying && w.woundStage != WoundStage.Crawling) continue;
                if (w.Type == UnitType.Scorcher || ScorcherNear(w.pos)) continue;
                if (HotGround(w.pos)) continue;
                if ((w.pos - c.pos).sqrMagnitude > CelebrantReach * CelebrantReach) continue;
                bool taken = false;
                foreach (var o in celebrants)
                    if (o != c && o.patient == w && !o.Down && !(c.team == w.team && o.team != w.team)) { taken = true; break; }
                if (taken) continue;
                (w.team == c.team ? pickOwn : pickTheirs).Add(w);
            }
            if (pickOwn.Count == 0 && pickTheirs.Count == 0) return null;
            var from = pickOwn.Count > 0 && (pickTheirs.Count == 0 || celebrantRng.F01() < OwnShare) ? pickOwn : pickTheirs;
            Unit best = null;
            float bestD = float.MaxValue;
            foreach (var w in from)
            {
                float d = (w.pos - c.pos).sqrMagnitude;
                if (d < bestD) { bestD = d; best = w; }
            }
            return best;
        }

        bool ScorcherNear(Vector2 p)
        {
            CellRange(p, ScorcherBerth, out int x0, out int x1, out int z0, out int z1);
            for (int z = z0; z <= z1; z++)
                for (int x = x0; x <= x1; x++)
                    for (int i = gridHead[z * GRID + x]; i >= 0; i = gridNext[i])
                    {
                        var o = i < units.Count ? units[i] : null;
                        if (o != null && !o.dying && !o.wounded && o.Type == UnitType.Scorcher && (o.pos - p).sqrMagnitude < ScorcherBerth * ScorcherBerth) return true;
                    }
            return false;
        }

        /// <summary>His own side's celebrant takes over from the other side's kneeling with him (she then leaves).</summary>
        bool Relieves(Celebrant c, Unit w) => c.team == w.team && w.tendedBy >= 0 && CelebrantTeam(w.tendedBy) != w.team;

        static Vector2 KneelSpot(Unit w)
        {
            Vector2 fwd = new Vector2(Mathf.Sin(w.yaw), Mathf.Cos(w.yaw)), right = new Vector2(fwd.y, -fwd.x);
            return w.pos - fwd * 0.72f - right * 1.08f;
        }

        /// <summary>Kneeling at his left she faces his right: across him.</summary>
        static float KneelYaw(Unit w) => WrapAngle(w.yaw + Mathf.PI * 0.5f);

        static bool StillLying(Unit w) => Unit.Live(w) && w.wounded && (w.woundStage == WoundStage.Lying || w.woundStage == WoundStage.Crawling || w.woundStage == WoundStage.Shock);

        void TickGoing(Celebrant c, float dt)
        {
            var w = c.patient;
            if (!StillLying(w) || w.fetchedBy != null || (w.tendedBy >= 0 && w.tendedBy != c.id && !Relieves(c, w))) { Release(c); c.doing = CelebrantDoing.Returning; return; }
            // Rounds flying round him: she waits short of it till it is quiet (HotWaitMax at most), then goes in.
            if ((w.pos - c.pos).sqrMagnitude < HotWaitFrom * HotWaitFrom && HotGround(w.pos) && (c.waitFrom < 0f || time - c.waitFrom < HotWaitMax))
            {
                if (c.waitFrom < 0f) c.waitFrom = time;
                c.stallFrom = time;
                Face(c, w.pos);
                return;
            }
            // At his left, toward his chest, facing across him (build_celebrant_rig.py: her hands end 0.61 m before her).
            Vector2 side = KneelSpot(w);
            float d = Walk(c, side, CelebrantWalk, dt, false);
            if (d < 0.6f)
            {
                c.doing = CelebrantDoing.Kneeling;
                c.waitFrom = -1f;
                c.since = time;
                c.until = time + celebrantRng.Range(KneelMin, KneelMax);
                c.atCamp = false;
                w.tendedBy = c.id;
                if (w.woundStage == WoundStage.Crawling) { w.hospital = null; w.LayDown(); }
                CelebrantTends++;
                if (w.team != c.team) CelebrantTendsEnemy++;
                c.yaw = KneelYaw(w);
                return;
            }
            if (d < c.best - 0.5f) { c.best = d; c.stallFrom = time; }
            else if (time - c.stallFrom > 12f) { Release(c); c.doing = CelebrantDoing.Returning; }
        }

        void TickKneeling(Celebrant c)
        {
            var w = c.patient;
            if (!Unit.Live(w) || !w.wounded || w.tendedBy != c.id || w.woundStage == WoundStage.Mending) { Release(c); c.doing = CelebrantDoing.Returning; return; }
            // A comrade of his has come for him: she leaves him to them.
            if (w.fetchedBy != null) { Release(c); c.doing = CelebrantDoing.Returning; return; }
            c.yaw = KneelYaw(w);
            if (time < c.until) return;
            // Her own side's man, with a hospital to take him to and no comrade come for him: she brings him in.
            if (w.team == c.team && w.fetchedBy == null && HospitalFor(c.team, w.pos) != null)
            {
                c.doing = CelebrantDoing.Dragging;
                c.holding = false;
                c.pathAt = 0f;
                c.best = float.MaxValue;
                c.stallFrom = time;
                return;
            }
            // The other side's (or nowhere to take him): she stays a while, and leaves him to his own.
            if (w.fetchedBy != null || time - c.since > KneelEnemyFor) { Release(c); c.doing = CelebrantDoing.Returning; }
        }

        void TickCelebrantDrag(Celebrant c, float dt)
        {
            var w = c.patient;
            var h = Unit.Live(w) ? HospitalFor(c.team, w.pos) : null;
            if (!Unit.Live(w) || !w.wounded || w.tendedBy != c.id || h == null || w.fetchedBy != null)
            {
                Release(c);
                c.doing = CelebrantDoing.Returning;
                return;
            }
            if (!c.holding)
            {
                // Round to his head, then she takes him by the collar.
                Vector2 grip = w.pos - new Vector2(Mathf.Sin(w.yaw), Mathf.Cos(w.yaw)) * DragReach;
                if (Walk(c, grip, CelebrantWalk, dt, false) < 0.4f)
                {
                    c.holding = true;
                    c.yaw = w.yaw;
                    w.BeginDragged();
                    c.pathAt = 0f;
                    c.best = float.MaxValue;
                    c.stallFrom = time;
                }
                return;
            }
            Vector2 door = HospitalDoor(h);
            if (AtHospital(h, c.pos, door) || AtHospital(h, w.pos, door))
            {
                HandOver(w, h);
                w.tendedBy = -1;
                CelebrantDragsDone++;
                c.patient = null;
                c.holding = false;
                c.doing = CelebrantDoing.Returning;
                return;
            }
            float d = Walk(c, door, CelebrantDragSpeed, dt, true);
            w.PlaceDragged(c.pos + new Vector2(Mathf.Sin(c.yaw), Mathf.Cos(c.yaw)) * DragReach, c.yaw);
            if (d < c.best - 0.5f) { c.best = d; c.stallFrom = time; }
            else if (time - c.stallFrom > 12f) { Release(c); c.doing = CelebrantDoing.Returning; }
        }

        /// <summary>She lets go of her man: lying where he is, bleeding again unless another has him.</summary>
        void Release(Celebrant c)
        {
            var w = c.patient;
            if (w != null && w.tendedBy == c.id)
            {
                w.tendedBy = -1;
                // Only a man she has by the collar: one a comrade drags is his.
                if (c.holding && w.wounded && w.woundStage == WoundStage.Dragged && !w.dying && w.fetchedBy == null) w.LayDown();
            }
            c.patient = null;
            c.holding = false;
            c.atCamp = false;
            c.waitFrom = -1f;
        }

        /// <summary>Rounds flying round here lately: a soldier near it fired at or hit in the last few seconds.
        /// A celebrant picks no man lying there and waits short of one she is going to (the first trial: three of
        /// six fell walking into the fight).</summary>
        bool HotGround(Vector2 p)
        {
            CellRange(p, HotReach, out int x0, out int x1, out int z0, out int z1);
            for (int z = z0; z <= z1; z++)
                for (int x = x0; x <= x1; x++)
                    for (int i = gridHead[z * GRID + x]; i >= 0; i = gridNext[i])
                    {
                        var o = i < units.Count ? units[i] : null;
                        if (o == null || o.dying || o.wounded || o.def.bodyRadius <= 0f) continue;
                        if (time - o.lastFiredAtT > HotFor && time - o.lastDamagedT > HotFor) continue;
                        if ((o.pos - p).sqrMagnitude < HotReach * HotReach) return true;
                    }
            return false;
        }

        static void Face(Celebrant c, Vector2 p)
        {
            Vector2 to = p - c.pos;
            if (to.sqrMagnitude > 0.01f) c.yaw = Mathf.Atan2(to.x, to.y);
        }

        /// <summary>A step along the ground units walk (a path re-asked now and then, as the Avenger's); backwards,
        /// she faces away from where she goes. Returns how far the goal still is.</summary>
        float Walk(Celebrant c, Vector2 goal, float speed, float dt, bool backwards)
        {
            float left = (goal - c.pos).magnitude;
            if (left < 0.05f) return left;
            if ((c.pathAt -= dt) <= 0f || (c.pathGoal - goal).sqrMagnitude > 1f)
            {
                c.pathAt = 1.2f + 0.1f * (c.id % 5);
                c.pathGoal = goal;
                c.cornerCount = c.corner = 0;
                c.pathShort = true;
                celebrantPath ??= new NavMeshPath();
                if (NavMesh.SamplePosition(map.Ground(c.pos), out var from, 3f, GroundAreas) &&
                    NavMesh.SamplePosition(map.Ground(goal), out var end, 3f, GroundAreas) &&
                    NavMesh.CalculatePath(from.position, end.position, GroundAreas, celebrantPath) &&
                    celebrantPath.status != NavMeshPathStatus.PathInvalid)
                {
                    c.cornerCount = celebrantPath.GetCornersNonAlloc(c.corners);
                    c.corner = 1;
                    c.pathShort = celebrantPath.status == NavMeshPathStatus.PathPartial;
                }
            }
            Vector2 next = goal;
            bool more = false;
            while (c.corner < c.cornerCount)
            {
                var k = new Vector2(c.corners[c.corner].x, c.corners[c.corner].z);
                if ((k - c.pos).sqrMagnitude > 0.09f) { next = k; more = true; break; }
                c.corner++;
            }
            // Past a short path's end, or with none, she goes no further (straight on she walked through walls
            // and water); the stall timers of whoever called send her elsewhere. The last metre to a man lying just
            // off the ground units walk (on a low wall's band) she still covers.
            if (!more && c.pathShort && left > 1.2f) return left;
            Vector2 to = next - c.pos;
            float len = to.magnitude;
            if (len < 1e-3f) return left;
            Vector2 h = to / len;
            float step = Mathf.Min(len, speed * dt);
            c.pos += h * step;
            c.heading = h;
            c.speed = dt > 0f ? step / dt : 0f;
            float want = Mathf.Atan2(h.x, h.y) + (backwards ? Mathf.PI : 0f);
            c.yaw = ApproachAngle(c.yaw, WrapAngle(want), (backwards ? 2.5f : 6f) * dt);
            return (goal - c.pos).magnitude;
        }

        /// <summary>A round or a burst found her. She lets go of nothing for a graze; she falls at 0.</summary>
        void HurtCelebrant(Celebrant c, float dmg, Unit by)
        {
            if (c.Down || dmg <= 0f) return;
            c.hp -= dmg;
            c.hitAt = time;
            CelebrantHits++;
            if (c.hp > 0f) return;
            Release(c);
            c.doing = CelebrantDoing.Fallen;
            c.fellAt = time;
            CelebrantsFell++;
            Raise(new GameEvent { kind = GameEventKind.CelebrantFell, team = c.team, pos = map.Ground(c.pos), unit = by });
        }
    }
}
