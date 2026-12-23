// SevenMinutes.cs -- mission 4: raise a gantry, hold it for the drop's own seven minutes, then ask a knight for something.
// The clock is the game's (Faction.mechDropAt); the setting changes how much comes, never how long it is.
using StarForge.Game;
using StarForge.Sim;
using StarForge.UI;
using StarForge.View;
using StarForge.World;
using UnityEngine;

namespace StarForge.Campaign
{
    public sealed class SevenMinutes : Mission
    {
        public override string Id => "04";
        public override uint MapSeed => 1000u;
        public override int Act => 1;
        public override bool RivalCommands => true;
        public override string Note(MissionRun m, StarForge.AI.Commander staff) => staff == null || !staff.Learns ? null : StaffRead.Note(staff.Memory, new StaffRead.Facts
        {
            style = staff.ReadStyle(), opening = staff.OpeningStyle(), plan = (int)staff.LongestPlan(),
            planPaid = staff.PlanPaid(staff.LongestPlan()), result = 1, onFile = staff.Memory.games,
        }, m.Data.acrossWing);

        /// <summary>The knight has this long on the field, or until it is clear.</summary>
        public const float KnightFor = 180f;
        static readonly Vector2 Home = new Vector2(56f, 67f);

        public override void Setup(MatchRules r)
        {
            r.lance = false;
            r.sky = SkyRule.Day;
            r.house = HouseRule.Never;
            r.cloisters = 0;
            var us = r.Side(MissionRun.Us).Allow(UnitType.Worker, UnitType.Hauler, UnitType.Bunkhouse, UnitType.Garrison, UnitType.Workshop, UnitType.Sentinel, UnitType.FieldHospital,
                                                 UnitType.MechBay, UnitType.Trooper, UnitType.Rocketeer, UnitType.Mauler, UnitType.Lancer, UnitType.Skimmer);
            us.stands = SideStands.Mission;
            us.ore = 450;
            us.knight = ("Knight-Warden Gervase Heronstar", "THIRD LANTERN", "the Order of the Iron Lantern");
            us.forces.Add(new Force(UnitType.Garrison, 1, Home + new Vector2(14f, -2f)));
            us.forces.Add(new Force(UnitType.Bunkhouse, 2, Home + new Vector2(-12f, 6f)));
            us.forces.Add(new Force(UnitType.Workshop, 1, Home + new Vector2(-8f, 18f)));
            us.forces.Add(new Force(UnitType.Sentinel, 1, Home + new Vector2(2f, 28f)));
            us.forces.Add(new Force(UnitType.Sentinel, 1, Home + new Vector2(14f, 22f)));
            Company.Field(us, 6, Home + new Vector2(6f, 20f));
            us.forces.Add(new Force(UnitType.Rocketeer, 3, Home + new Vector2(0f, 14f)));
            var them = r.Side(MissionRun.Across).Allow(UnitType.Worker, UnitType.Hauler, UnitType.Bunkhouse, UnitType.Garrison, UnitType.Workshop,
                                                       UnitType.Trooper, UnitType.Rocketeer, UnitType.Lancer, UnitType.Mauler);
            them.stands = SideStands.Mission;
            // Under arms already when the gantry is lit.
            them.forces.Add(new Force(UnitType.Garrison, By(1, 1, 2)));
            them.forces.Add(new Force(UnitType.Bunkhouse, 2));
            them.supply = By(28, 60, 90);
        }

        bool asked, told;
        float landed = -1f;

        public override void Run(MissionRun m)
        {
            Company.Lark(m);
            var F = m.World.factions[MissionRun.Us];
            var raise = m.Goal("obj.bay");
            var sentinels = m.Extra("opt.sentinels");
            m.Hint("hint.bay", HintAt.Card, CardKind.BuildMenu, menu: View.BuildMenu.Advanced);
            m.When("pegged", () => m.Time > 60f || Bay(m, false), m.HintOff);
            m.On("a sentinel", GameEventKind.Death, e => e.unit != null && e.unit.team == MissionRun.Us && e.unit.Type == UnitType.Sentinel, _ => m.Missed(sentinels));
            m.Staff?.OrderHold(float.MaxValue);
            // A bay lost before his ship let him go, half raised or whole, is the only one there was.
            m.When("no bay", () => F.mechLost && !F.mechDropped, () => m.Lose("loss.bay"));
            m.When("nobody to raise it", () => F.mechDropAt <= 0f && !F.mechDropped && Company.Work(m, MissionRun.Us, UnitType.Foundry) == null && m.Standing(MissionRun.Us, UnitType.Worker) == 0, () => m.Lose("loss.foundry"));

            m.When("lit", () => F.mechDropAt > 0f, () =>
            {
                float drop = F.mechDropAt, start = m.Time;
                m.HintOff();
                m.Met(raise);
                var hold = m.Goal("obj.hold", until: drop);
                m.Say("cerdic", "cerdic.lit");
                Waves(m, 0, start + By(75f, 55f, 40f), drop - 20f);
                m.At("middle", start + (drop - start) * 0.5f, () => m.Say("cerdic", "cerdic.middle"));
                m.At("minute", drop - 60f, () => m.Say("cerdic", "cerdic.minute"));
                m.On("landed", GameEventKind.MechLanded, e => e.team == MissionRun.Us, _ => { landed = m.Time; m.Met(hold); Knight(m, sentinels); });
            });
        }

        static bool Bay(MissionRun m, bool complete)
        {
            if (!complete) foreach (var p in m.World.Plans) if (p.team == MissionRun.Us && p.type == UnitType.MechBay) return true;
            return Company.Work(m, MissionRun.Us, UnitType.MechBay, complete) != null;
        }

        // ---- what they send: soldiers, then Lancers and guns with them.
        void Waves(MissionRun m, int n, float at, float until)
        {
            if (at >= until) return;
            m.At("wave", at, () =>
            {
                int troopers = By(3, 7, 11) + n * By(1, 3, 4), rockets = n / 2 + By(0, 1, 2), armour = n < 2 ? 0 : By(0, 1, 2) + (n - 2) / 2;
                Vector2 from = m.World.Map.StartPos(1) + new Vector2(-16f, -16f);
                m.Arrive(MissionRun.Across, new Force(UnitType.Trooper, troopers, from));
                if (rockets > 0) m.Arrive(MissionRun.Across, new Force(UnitType.Rocketeer, rockets, from + new Vector2(5f, 5f)));
                if (armour > 0) m.Arrive(MissionRun.Across, new Force(UnitType.Lancer, armour, from + new Vector2(-6f, 4f)));
                var bay = m.World.factions[MissionRun.Us].bay;
                // A lit gantry is seen from the whole field: where it stands is no secret.
                m.Staff?.OrderStrike(bay != null ? bay.pos : m.World.Map.StartPos(0), at + 90f);
                if (n == 0) m.On("contact", GameEventKind.Fire, e => e.unit != null && e.unit.team == MissionRun.Across && !e.unit.def.building, _ => Company.Maud(m, "maud.strike", ("count", troopers + rockets)));
                if (armour > 0 && !told) { told = true; m.When("armour", () => Company.Shows(m, UnitType.Lancer), () => Company.Maud(m, "maud.armour")); }
                Waves(m, n + 1, at + By(105f, 80f, 65f), until);
            });
        }

        // ---- the knight
        void Knight(MissionRun m, Objective sentinels)
        {
            var ask = m.Goal("obj.petition");
            m.Say("cerdic", "cerdic.petition");
            var mech = m.World.factions[MissionRun.Us].mech;
            var world = m.World;
            void Heard(int team, MechPetition kind, Vector2 at, Unit target)
            {
                if (team != MissionRun.Us) return;
                asked = true;
                world.MechPetitioned -= Heard;
            }
            world.MechPetitioned += Heard;
            if (mech != null) m.Hint("hint.petition", mech.pos, 6f);
            m.When("asked", () => asked, () =>
            {
                m.HintOff();
                m.Met(ask);
                m.Goal("obj.clear", until: landed + KnightFor);
            });
            m.When("clear", () => (asked && m.Time > landed + 20f && !Near(m)) || m.Time >= landed + KnightFor, () =>
            {
                m.HintOff();
                if (sentinels.Open) m.Met(sentinels);
                m.Say("cerdic", "cerdic.won");
                m.WinIn(7f);
            });
        }

        // Any of theirs on our half of the field.
        static bool Near(MissionRun m)
        {
            Vector2 a = m.World.Map.StartPos(0), b = m.World.Map.StartPos(1);
            foreach (var u in m.World.units)
                if (Unit.Live(u) && u.team == MissionRun.Across && u.def.IsArmy && !u.def.building && !u.deserted && (u.pos - a).sqrMagnitude < (u.pos - b).sqrMagnitude) return true;
            return false;
        }
    }
}
