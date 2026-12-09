// The Returners' Yeomen (backlog 51c, docs/wing-doctrines.md section 3): from the knight's landing to his fall they
// are his (Unit.KnightsMan). He leads them as he leads himself, outside the staff's budget as he always was: they keep
// about 14 m of him behind his lanes of fire, shoot what he shoots and first whatever kills knights, and stand by the
// gantry while he is mended (behind him there). Orders go through the mouse's own paths (GameWorld.KnightMove/Mark).
using System.Collections.Generic;
using UnityEngine;
using StarForge.Sim;
using StarForge.World;

namespace StarForge.AI
{
    public sealed partial class MechBrain
    {
        /// <summary>Their place: this far behind him, along the way his guns face; re-sent past the slack.</summary>
        const float EscortBack = 8f, EscortSpread = 3f, EscortSlack = 4.5f, KnightKillerReach = 45f;
        readonly List<Unit> yeomen = new List<Unit>();
        readonly List<Unit> oneYeoman = new List<Unit>(1);

        void Escort(Unit m, MechCore core)
        {
            yeomen.Clear();
            foreach (var u in w.units)
                if (Unit.Live(u) && u.team == team && u.KnightsMan && u.aiding == null) yeomen.Add(u);
            if (yeomen.Count == 0) return;
            Unit mark = KnightKiller(m);
            if (mark == null) mark = HisMark(core);
            Vector2 face = mark != null ? mark.pos - m.pos : new Vector2(Mathf.Sin(m.yaw), Mathf.Cos(m.yaw));
            if (face.sqrMagnitude < 0.01f) face = Foe - m.pos;
            face.Normalize();
            Vector2 side = new Vector2(-face.y, face.x);
            yeomen.Sort((a, b) => a.id.CompareTo(b.id));   // a stable slot each
            for (int i = 0; i < yeomen.Count; i++)
            {
                var y = yeomen[i];
                Vector2 slot = m.pos - face * EscortBack + side * ((i - (yeomen.Count - 1) * 0.5f) * EscortSpread);
                bool sent = y.order == Order.Move && (y.orderPos - slot).sqrMagnitude < 2.5f * 2.5f;
                if (!sent && (y.pos - slot).sqrMagnitude > EscortSlack * EscortSlack)
                {
                    oneYeoman.Clear();
                    oneYeoman.Add(y);
                    w.KnightMove(oneYeoman, slot);
                }
                if (mark != null) w.KnightMark(y, mark);
            }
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
