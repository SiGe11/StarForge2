// SinceTheLift.cs -- mission T, the prologue and the tutorial (backlog 30): walk 1, then every control once, by doing, with
// one brief line at the control. Nothing is lost here: the picket cannot win, and if too few stand more come down the lift.
// The staff across is not there; its people defend themselves. Each step asks what stands on the field, not which key was
// pressed, so a player who already knows the way is never made to do a thing twice.
using StarForge.Game;
using StarForge.Sim;
using StarForge.UI;
using StarForge.View;
using StarForge.World;
using UnityEngine;

namespace StarForge.Campaign
{
    public sealed class SinceTheLift : Mission
    {
        public override string Id => "t";
        public override uint MapSeed => 186993122u;
        public override int Act => 1;

        // The camp's wall above the yard, the wall by the stream, the picket before it, the ford and its far bank.
        public static readonly Vector2 CampWall = new Vector2(60f, 82f), LowWall = new Vector2(84f, 110f), Picket = new Vector2(95f, 121f),
                                       NearBank = new Vector2(121f, 136f), FarBank = new Vector2(144f, 153f);
        static readonly Vector2 Forward = new Vector2(0.707f, 0.707f);

        public override void Setup(MatchRules r)
        {
            r.mechs = r.lance = r.morale = r.wounds = false;
            r.sky = SkyRule.Night;
            r.rung = true;          // the walk rang it
            r.duskLevel = 0.4f;
            r.duskEnd = 1500f;      // light enough to learn by, to the end
            r.house = HouseRule.Never;
            r.cloisters = 0;
            r.fieldWalls.Add(new Vector3(CampWall.x, CampWall.y, 0f));
            r.fieldWalls.Add(new Vector3(LowWall.x, LowWall.y, 45f));
            var us = r.Side(MissionRun.Us).Allow(UnitType.Bunkhouse, UnitType.Garrison, UnitType.Trooper, UnitType.Worker);
            us.stands = SideStands.Mission;
            us.ore = 350;
            Company.Field(us, 6, CampWall + new Vector2(0f, -3.5f));
            var them = r.Side(MissionRun.Across).UnitsOnly();
            them.stands = SideStands.Mission;
            them.staff = false;
            them.forces.Add(new Force(UnitType.Trooper, 3, Picket));
        }

        MissionRun m;
        string shown;

        // One hint at a time, looked up when it changes and not every tick.
        void Show(string key, HintAt at = HintAt.Screen, CardKind kind = CardKind.None, UnitType type = UnitType.None, BuildMenu menu = BuildMenu.None)
        { if (shown == key) return; shown = key; m.Hint(key, at, kind, type, menu); }
        void Show(string key, Vector2 place, float radius) { if (shown == key) return; shown = key; m.Hint(key, place, radius); }
        void Hide() { if (shown == null) return; shown = null; m.HintOff(); }

        public override void Run(MissionRun run)
        {
            m = run;
            Company.Lark(m);
            m.Each(Relief);
            m.Walk(new FirstWalk(m), Look);
        }

        // ---- the ground, the squad, the wall
        void Look()
        {
            m.Enter("look");
            var goal = m.Goal("obj.look");
            var rig = m.Player != null ? m.Player.rig : null;
            Vector3 from = rig != null ? rig.RigPosition : default;
            Show("hint.look");
            float until = m.Time + 25f;
            m.When("looked", () => rig == null || (rig.RigPosition - from).sqrMagnitude > 64f || m.Time > until, () => { m.Met(goal); Select(); });
        }

        void Select()
        {
            m.Enter("select");
            var goal = m.Goal("obj.select");
            var maud = m.Role("maud");
            Show("hint.select", maud.pos, 6f);
            m.When("selected", () => m.Player == null || !m.Stands("maud") || m.Player.Selection.Contains(maud), () => { m.Met(goal); Move(); });
        }

        void Move()
        {
            m.Enter("move");
            var goal = m.Goal("obj.move");
            var behind = LowWall - Forward * 3f;
            Show("hint.move", behind, 5f);
            m.When("there", () => m.AnyNear(MissionRun.Us, behind, 7f) || m.Standing(MissionRun.Across) == 0, () => { m.Met(goal); Fire(); });
        }

        void Fire()
        {
            m.Enter("picket");
            var goal = m.Goal("obj.picket", need: 3);
            Company.Maud(m, "maud.picket");
            Show("hint.fire", Picket, 5f);
            m.On("firing", GameEventKind.Fire, e => e.unit != null && e.unit.team == MissionRun.Us, _ => Hide());
            m.When("driven off", () => { goal.have = 3 - m.Standing(MissionRun.Across); return goal.have >= 3; }, () =>
            {
                Hide();
                m.Met(goal);
                Company.Maud(m, "maud.clear");
                Bunkhouse();
            });
        }

        // ---- the guild
        bool Pegged(UnitType what)
        {
            var plans = m.World.Plans;
            for (int i = 0; i < plans.Count; i++) if (plans[i].team == MissionRun.Us && plans[i].type == what) return true;
            return Company.Work(m, MissionRun.Us, what, false) != null;
        }

        // Which key next, by what is open on the card.
        void Peg(string key, UnitType what)
        {
            var p = m.Player;
            if (p == null) return;
            if (p.PlacingType == what) Show("hint.place", m.World.Map.StartPos(0) + Forward * 13f, 9f);
            else if (p.Menu == BuildMenu.Basic) Show(key, HintAt.Card, CardKind.Build, what);
            else if (p.Selection.Count > 0) Show("hint.letgo");
            else Show("hint.build", HintAt.Card, CardKind.BuildMenu, menu: BuildMenu.Basic);
        }

        void Bunkhouse()
        {
            m.Enter("bunkhouse");
            var goal = m.Goal("obj.bunkhouse");
            m.When("pegged", () => { if (Pegged(UnitType.Bunkhouse)) return true; Peg("hint.bunkhouse", UnitType.Bunkhouse); return false; }, () => { m.Met(goal); Raise(); });
        }

        void Raise()
        {
            m.Enter("raise");
            var goal = m.Goal("obj.raise");
            m.Say("cerdic", "cerdic.guild");
            Vector2 site = m.World.Map.StartPos(0);
            foreach (var plan in m.World.Plans) if (plan.team == MissionRun.Us && plan.type == UnitType.Bunkhouse) site = plan.pos;
            Show("hint.guild", site, 5f);
            m.When("raised", () => Company.Work(m, MissionRun.Us, UnitType.Bunkhouse) != null, () => { Hide(); m.Met(goal); Garrison(); });
            // Its site struck by the player's own hand: the step before again.
            m.When("struck", () => !Pegged(UnitType.Bunkhouse), () => { Hide(); m.Missed(goal); Bunkhouse(); });
        }

        void Garrison()
        {
            m.Enter("garrison");
            var goal = m.Goal("obj.garrison");
            m.Say("cerdic", "cerdic.lift");
            m.When("stands", () =>
            {
                if (Pegged(UnitType.Garrison)) Hide(); else Peg("hint.garrison", UnitType.Garrison);
                return Company.Work(m, MissionRun.Us, UnitType.Garrison) != null;
            }, () => { Hide(); m.Met(goal); Train(); });
        }

        // ---- a squad
        void Train()
        {
            m.Enter("train");
            var goal = m.Goal("obj.train", need: 5);
            int before = m.Standing(MissionRun.Us, UnitType.Trooper);
            m.When("five", () =>
            {
                goal.have = Mathf.Clamp(m.Standing(MissionRun.Us, UnitType.Trooper) - before, 0, 5);
                var g = Company.Work(m, MissionRun.Us, UnitType.Garrison);
                if (g != null && m.Player != null)
                {
                    if (g.queue.Count + goal.have >= 5) Hide();
                    else if (m.Player.Selection.Contains(g)) Show("hint.train", HintAt.Card, CardKind.Train, UnitType.Trooper);
                    else Show("hint.pick", g.pos, 5f);
                }
                return goal.have >= 5;
            }, () => { Hide(); m.Met(goal); Ford(); });
        }

        // ---- the ford
        bool nobodyLost = true;
        void Ford()
        {
            m.Enter("ford");
            m.Arrive(MissionRun.Across, new Force(UnitType.Trooper, 5, FarBank));
            var goal = m.Goal("obj.ford", need: 5);
            var nobody = m.Extra("opt.nobody");
            Company.Maud(m, "maud.ford");
            Show("hint.attack", FarBank, 9f);
            m.On("lost one", GameEventKind.Death, e => e.unit != null && e.unit.team == MissionRun.Us && !e.unit.def.building && e.unit.def.IsArmy, _ => { nobodyLost = false; m.Missed(nobody); });
            m.On("first shot", GameEventKind.Fire, e => e.unit != null && e.unit.team == MissionRun.Us, _ => Hide());
            m.When("held", () =>
            {
                goal.have = 5 - Mathf.Min(5, m.Standing(MissionRun.Across));
                return goal.have >= 5 && m.AnyNear(MissionRun.Us, FarBank, 16f);
            }, () =>
            {
                Hide();
                m.Met(goal);
                if (nobodyLost) m.Met(nobody);
                m.Say("cerdic", "cerdic.held");
                m.WinIn(6f);
            });
        }

        // ---- too few left: more come down
        float relief = -1f;
        void Relief()
        {
            if (m.Phase == "" || m.Standing(MissionRun.Us, UnitType.Trooper) >= 4) { relief = -1f; return; }
            if (relief < 0f) { relief = m.Time + 12f; return; }
            if (m.Time < relief) return;
            relief = -1f;
            Vector2 lift = m.World.Map.StartPos(0) + Forward * 10f;
            m.Arrive(MissionRun.Us, new Force(UnitType.Trooper, 5, lift));
            m.Net("net.down", lift, ("came", Company.Count((UnitType.Trooper, 5))));
        }
    }
}
