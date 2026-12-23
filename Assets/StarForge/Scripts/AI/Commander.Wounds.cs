// Commander.Wounds.cs -- the field hospital (World/GameWorld.Wounds): one, near home on the side toward the
// enemy, once the side fields a company of soldiers (step 2a in RunMacro). Paid from ActionBudget and placed
// through CmdBuild like any structure; fog-fair (its Snapshot only). The rest of the wounded's care (who
// drags whom) is the soldiers' own judgement, for both sides alike, never the Commander's.
using StarForge.Sim;
using StarForge.World;
using UnityEngine;
using static StarForge.SFMath;

namespace StarForge.AI
{
    public sealed partial class Commander
    {
        // After its Armory and ten soldiers: raised at six, its 125 ore and a Digger came early and its wounded seldom
        // reached it (7 mended in 20 evaluation games); the AI's wins ran 21% longer (Full, 2026-11-26).
        const int HospitalAfterSoldiers = 10;
        static readonly UnitType[] HospitalSoldiers =
            { UnitType.Trooper, UnitType.Marksman, UnitType.Thumper, UnitType.Scorcher, UnitType.Rocketeer, UnitType.Gunner,
              UnitType.Pathfinder, UnitType.Douser, UnitType.Yeoman };

        bool WantsHospital(Snapshot s)
        {
            if (s.garrisons < 1 || s.own[(int)UnitType.Armory] < 1 || GameWorld.LegacyWounds || w.TechBarred(team, UnitType.FieldHospital)) return false;
            if (s.own[(int)UnitType.FieldHospital] + s.pendingType[(int)UnitType.FieldHospital] > 0) return false;
            int men = 0;
            foreach (var t in HospitalSoldiers) men += s.own[(int)t];
            return men >= (creed != null && creed.hospitalAt > 0 ? creed.hospitalAt : HospitalAfterSoldiers);   // the Bearers' at six
        }

        bool HospitalSpot(Snapshot s, Vector2 home, out Vector2 spot)
        {
            Vector2 face = s.enemyBaseKnown ? s.enemyBase : Perception.BaseGuesses[0];
            Vector2 around = home + Norm(face - home) * 14f;
            return PlaceNear(UnitType.FieldHospital, around, 0f, 10f, out spot) || PlaceNear(UnitType.FieldHospital, home, 10f, 26f, out spot);
        }

        // The Bearers' Wain (backlog 51c, design section 6): the companies cost the staff no actions but this one move
        // every WainEvery s, keeping each Wain about WainBehind m behind the middle of its soldiers on the home side.
        // Its own units only; paid from ActionBudget through Issue.
        const float WainEvery = 10f, WainBehind = 25f, WainNear = 8f;
        float wainNext;
        public int wainOrders, wainUnpaid;   // trials (CreedTrials.Wain)
        readonly System.Collections.Generic.List<Unit> wainsOut = new System.Collections.Generic.List<Unit>();

        void KeepWainsBehind()
        {
            if (w.time < wainNext) return;
            var wains = OwnOf(UnitType.Wain);
            if (wains.Count == 0) { wainNext = w.time + WainEvery; return; }
            Vector2 sum = Vector2.zero;
            int n = 0;
            foreach (var e in w.units)
            {
                if (e == null || e.dying || e.team != team || !e.Complete || e.deserted || e.wounded || e.aiding != null) continue;
                if (System.Array.IndexOf(HospitalSoldiers, e.Type) < 0) continue;
                sum += e.pos;
                n++;
            }
            if (n == 0) { wainNext = w.time + WainEvery; return; }
            Vector2 mid = sum / n, home = Perception.Home;
            Vector2 to = mid + Norm(home - mid) * Mathf.Min(WainBehind, (home - mid).magnitude);
            wainsOut.Clear();
            foreach (var u in wains) if ((u.pos - to).sqrMagnitude > WainNear * WainNear) wainsOut.Add(u);
            if (wainsOut.Count == 0) { wainNext = w.time + WainEvery; return; }
            // Last in the tactics pass, the budget is often spent: unpaid, it asks again next pass, not in 10 s.
            if (Issue(wainsOut, 0, to, null)) { wainOrders++; wainNext = w.time + WainEvery; }
            else wainUnpaid++;
        }
    }
}
