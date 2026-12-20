// The Returners' Yeomen (backlog 51c, docs/wing-doctrines.md section 3): from the knight's landing to his fall they
// are his (Unit.KnightsMan). He leads them as he leads himself, outside the staff's budget as he always was: they keep
// about 14 m of him on his flanks, clear of his lanes of fire and he of theirs, shoot what he shoots and first whatever
// kills knights, and stand by the gantry while he is mended. Orders go through the mouse's own paths
// (GameWorld.KnightMove/Mark).
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;
using StarForge.Sim;
using StarForge.World;
using Unity.Scripting.LifecycleManagement;

namespace StarForge.AI
{
    [NoAutoStaticsCleanup]
    public sealed partial class MechBrain
    {
        /// <summary>Their place: two files on his flanks, EscortSide out and EscortBack behind the way his guns face, a man
        /// every EscortSpread further out; re-sent past the slack. Straight behind him (8 m, until 2026-12-15) he stood in
        /// each man's lane to his mark and their rounds were held for him (GameWorld.FriendInLane): they never fired.</summary>
        const float EscortBack = 3f, EscortSide = 5.5f, EscortSpread = 3f, EscortSlack = 4.5f, KnightKillerReach = 45f;
        /// <summary>This far from his place a man runs to it (Unit.hurry). On a plain Move under fire he went from cover to
        /// cover in his squad's turns, and the knight walked on without him (a third of the time over 16 m off).</summary>
        const float EscortRun = 8f;
        readonly List<Unit> yeomen = new List<Unit>();
        readonly List<Unit> oneYeoman = new List<Unit>(1);

        void Escort(Unit m, MechCore core)
        {
            yeomen.Clear();
            foreach (var u in w.units)
                if (Unit.Live(u) && u.team == team && u.KnightsMan && u.aiding == null) yeomen.Add(u);
            if (yeomen.Count == 0) return;
            Unit killer = KnightKiller(m), his = HisMark(core);
            Unit lead = killer ?? his;
            Vector2 face = lead != null ? lead.pos - m.pos : new Vector2(Mathf.Sin(m.yaw), Mathf.Cos(m.yaw));
            if (face.sqrMagnitude < 0.01f) face = Foe - m.pos;
            face.Normalize();
            Vector2 side = new Vector2(-face.y, face.x);
            Vector2 back = m.pos - face * EscortBack;
            yeomen.Sort((a, b) => a.id.CompareTo(b.id));   // a stable slot each
            // Mirrored when that is clearly the shorter walk: his front turning about swaps the files' names, not every man
            // across him. No memory: the men walking to the files chosen keep that choice the shorter.
            float asIs = 0f, mirrored = 0f;
            for (int i = 0; i < yeomen.Count; i++)
            {
                Vector2 off = side * Flank(i);
                asIs += (yeomen[i].pos - (back + off)).sqrMagnitude;
                mirrored += (yeomen[i].pos - (back - off)).sqrMagnitude;
            }
            float turn = mirrored < asIs * 0.8f ? -1f : 1f;
            for (int i = 0; i < yeomen.Count; i++)
            {
                var y = yeomen[i];
                // Where the order would put him (CmdMove snaps a goal to ground he can reach): judged against the raw slot,
                // a man whose slot lay in a wall or the lake was sent again every think, his target cleared each time.
                Vector2 goal = EscortPlace(w, y.pos, m.pos, face, i, turn);
                // Pinned he is not hurried, and a hurry he has is taken off him: he cannot run, and a hurried man fires only
                // running shots, so he lay there with a clear shot and did neither.
                bool pinned = y.mode == SoldierMode.Pinned;
                bool run = !pinned && (y.pos - goal).sqrMagnitude > EscortRun * EscortRun;
                bool slow = pinned && y.hurry && y.order == Order.Move;
                bool sent = !slow && y.order == Order.Move && (y.orderPos - goal).sqrMagnitude < 2.5f * 2.5f && (y.hurry || !run);
                if (slow || (!sent && (y.pos - goal).sqrMagnitude > EscortSlack * EscortSlack))
                {
                    oneYeoman.Clear();
                    oneYeoman.Add(y);
                    w.KnightMove(oneYeoman, goal, run);
                }
                // Each man for himself: the knight-killer when he can take it, else what the knight shoots (one he could
                // not see or reach kept the whole company off the knight's mark).
                if (!Marks(y, killer)) Marks(y, his);
            }
        }

        /// <summary>The longest walk from the knight to a man's place; further is another side of a bluff or the lake.</summary>
        const float EscortWay = 20f;
        static NavMeshPath escortPath;
        static readonly Vector3[] escortCorners = new Vector3[16];

        /// <summary>File i's place by a knight at <paramref name="at"/> facing <paramref name="face"/>, for a man at
        /// <paramref name="from"/>: his flank; behind him where the flank is a long walk round (a man sent there left him by
        /// 91 m); the ground by his feet where that is too.</summary>
        public static Vector2 EscortPlace(GameWorld w, Vector2 from, Vector2 at, Vector2 face, int i, float turn)
        {
            Vector2 side = new Vector2(-face.y, face.x);
            Vector2 goal = w.NearestReachable(from, at - face * EscortBack + side * (turn * Flank(i)));
            Vector2 feet = w.NearestReachable(from, at);
            if (EscortWalk(w, feet, goal) <= EscortWay) return goal;
            goal = w.NearestReachable(from, at - face * 8f + side * ((i % 4 - 1.5f) * 3f));
            return EscortWalk(w, feet, goal) <= EscortWay ? goal : feet;
        }

        /// <summary>The walk between two points on a soldier's ground, m; 0 when no path can be had (nothing to judge by),
        /// infinite when the way does not get there.</summary>
        public static float EscortWalk(GameWorld w, Vector2 a, Vector2 b)
        {
            escortPath ??= new NavMeshPath();
            if (!NavMesh.CalculatePath(w.Map.Ground(a), w.Map.Ground(b), GameWorld.GroundAreas, escortPath)) return 0f;
            if (escortPath.status == NavMeshPathStatus.PathPartial) return float.PositiveInfinity;
            int n = escortPath.GetCornersNonAlloc(escortCorners);
            if (n >= escortCorners.Length) return float.PositiveInfinity;
            float len = 0f;
            for (int k = 1; k < n; k++) len += (escortCorners[k] - escortCorners[k - 1]).magnitude;
            return len;
        }

        /// <summary>File i's place across his front: even to one flank, odd to the other, further out by pairs.</summary>
        static float Flank(int i) => (i % 2 == 0 ? -1f : 1f) * (EscortSide + (i / 2) * EscortSpread);

        /// <summary>Puts a man on a mark he can take now. Not a structure with no gun (the knight's guns' work: marked onto a
        /// wall each think, a man traded it back for whoever shot at him, think after think), nor one with a friend in his
        /// lane (a held round: his own pick fires meanwhile).</summary>
        bool Marks(Unit y, Unit mark)
        {
            if (mark == null || (mark.def.building && !mark.def.Armed)) return false;
            if (w.FriendInLane(y, mark) != null) return false;
            return w.KnightMark(y, mark);
        }

        /// <summary>What his guns are on: the focus, else the first gun's target; never a deserter (his guns alone go
        /// after those) nor one of his side.</summary>
        Unit HisMark(MechCore core)
        {
            if (Unit.Live(core.focus) && !core.focus.deserted && core.focus.team != team) return core.focus;
            foreach (var g in core.guns)
                if (Unit.Live(g.target) && !g.target.deserted && g.target.team != team) return g.target;
            return null;
        }

        /// <summary>What kills knights, nearest him first: a Mech-Hunter, a Rocketeer or a Lancer of theirs within
        /// KnightKillerReach of him (his own guns' choice stands; this is only what his men shoot first).</summary>
        Unit KnightKiller(Unit m)
        {
            Unit best = null;
            float bestD = KnightKillerReach * KnightKillerReach;
            foreach (var e in w.units)
            {
                if (!Unit.Live(e) || e.team == team || e.team > 1 || e.deserted || e.Untargetable) continue;
                if (e.Type != UnitType.MechHunter && e.Type != UnitType.Rocketeer && e.Type != UnitType.Lancer) continue;
                float d = (e.pos - m.pos).sqrMagnitude;
                if (d < bestD) { bestD = d; best = e; }
            }
            return best;
        }
    }
}
