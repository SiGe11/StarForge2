// LongVespers.cs -- mission 3: a battery of Maulers against a line of Sentinels across an open valley. The guns out-range
// the towers and see less than they shoot; the wing across sends Lancers after them down the valley. Those Lancers go to
// the valley's middle, a place on the map, never to where the guns stand: the staff finds them or it does not.
using StarForge.Game;
using StarForge.Sim;
using StarForge.UI;
using StarForge.World;
using UnityEngine;

namespace StarForge.Campaign
{
    public sealed class LongVespers : Mission
    {
        public override string Id => "03";
        public override uint MapSeed => 322237165u;
        public override int Act => 1;

        public const int Towers = 5;
        public static readonly Vector2 Line = new Vector2(149f, 143f), Valley = new Vector2(104f, 100f);
        static readonly Vector2 Forward = new Vector2(0.707f, 0.707f), Along = new Vector2(0.707f, -0.707f);

        public override void Setup(MatchRules r)
        {
            r.mechs = r.lance = false;
            r.sky = SkyRule.Day;
            r.house = HouseRule.Never;
            r.cloisters = 0;
            var us = r.Side(MissionRun.Us).Allow(UnitType.Worker, UnitType.Hauler, UnitType.Bunkhouse, UnitType.Garrison, UnitType.Workshop, UnitType.Sentinel, UnitType.FieldHospital,
                                                 UnitType.Trooper, UnitType.Rocketeer, UnitType.Mauler, UnitType.Lancer, UnitType.Skimmer);
            us.stands = SideStands.Mission;
            var home = new Vector2(56f, 67f);
            us.forces.Add(new Force(UnitType.Garrison, 1, home + new Vector2(14f, 2f)));
            us.forces.Add(new Force(UnitType.Bunkhouse, 2, home + new Vector2(-4f, 16f)));
            us.forces.Add(new Force(UnitType.Workshop, 1, home + new Vector2(4f, 20f)));
            Company.Field(us, 4, home + Forward * 27f);
            us.forces.Add(new Force(UnitType.Mauler, 1, home + Forward * 22f, 1, "long_vespers"));
            us.forces.Add(new Force(UnitType.Mauler, 2, home + Forward * 16f));
            us.forces.Add(new Force(UnitType.Skimmer, 2, home + Forward * 20f + Along * 9f));
            var them = r.Side(MissionRun.Across).Allow(UnitType.Worker, UnitType.Hauler, UnitType.Bunkhouse, UnitType.Garrison, UnitType.Workshop,
                                                       UnitType.Trooper, UnitType.Rocketeer, UnitType.Lancer);
            them.stands = SideStands.Mission;
            them.supply = By(28, 44, 60);
            for (int i = 0; i < Towers; i++) them.forces.Add(new Force(UnitType.Sentinel, 1, Line + Along * ((i - 2) * 14f), role: "line." + i));
            them.forces.Add(new Force(UnitType.Trooper, By(3, 5, 7), Line + Forward * 9f));
        }

        int raid, coming;
        Trigger seen;

        public override void Run(MissionRun m)
        {
            Company.Lark(m);
            m.Keep("long_vespers");
            var line = m.Goal("obj.line", need: Towers);
            var vespers = m.Extra("opt.vespers");
            bool lost = false;

            m.Say("godwin", "godwin.set");
            m.Hint("hint.spot", Line, 12f);
            m.When("read", () => m.Time > 35f || line.have > 0, m.HintOff);
            for (int i = 0; i < Towers; i++) m.OnFall("line." + i, () => line.have++);
            m.When("first", () => line.have > 0, () => { if (m.Stands("long_vespers")) m.Say("godwin", "godwin.first"); });
            m.When("the first gone", () => !m.Stands("long_vespers"), () =>   // struck, or gone over: it did not come through
            {
                lost = true;
                m.Missed(vespers);
                Company.Maud(m, "maud.lost");
                m.After("second", 45f, () =>
                {
                    m.Arrive(MissionRun.Us, new Force(UnitType.Mauler, 1, m.World.Map.StartPos(0) + Forward * 14f, 0, "second_vespers"));
                    m.Keep("second_vespers");
                    m.Say("cerdic", "cerdic.second");
                });
            });
            m.When("open", () => line.have >= Towers, () =>
            {
                m.Met(line);
                if (!lost) { m.Met(vespers); m.Say("godwin", "godwin.won"); m.Say("cerdic", "cerdic.won"); }
                else m.Say("cerdic", "cerdic.wonlost");
                m.WinIn(9f);
            });
            m.When("no foundry", () => Company.Work(m, MissionRun.Us, UnitType.Foundry) == null, () => m.Lose("loss.foundry"));

            m.Staff?.OrderHold(By(240f, 180f, 130f));
            Raids(m, By(240f, 180f, 130f));
        }

        // Lancers down the valley, a few more each time.
        void Raids(MissionRun m, float at) => m.At("raid", at, () =>
        {
            int n = Mathf.Min(By(1, 2, 3) + raid, By(3, 5, 7));
            raid++;
            m.Arrive(MissionRun.Across, new Force(UnitType.Lancer, n, m.World.Map.StartPos(1) - Forward * 18f));
            m.Staff?.OrderStrike(Valley, at + 110f);
            coming = n;
            if (seen == null || seen.Fired > 0) seen = m.When("lancers seen", () => Company.Shows(m, UnitType.Lancer), () => Company.Maud(m, "maud.lancers", ("count", coming)));
            float apart = By(300f, 240f, 190f);
            m.At("gather", at + 110f, () => m.Staff?.OrderHold(at + apart));
            Raids(m, at + apart);
        });
    }
}
