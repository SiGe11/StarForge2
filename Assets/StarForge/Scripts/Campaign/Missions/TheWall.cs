// TheWall.cs -- mission 2: a company with no base takes the one old wall on the ground before the first star. What comes,
// comes down the lift every two minutes. The bell is the sky's own (AtSky): on Story it waits until the wall is taken.
// The field hospital's rule wants a structure of ours near it, so the lift has its shed (a Bunkhouse) by it.
using StarForge.Game;
using StarForge.Sim;
using StarForge.UI;
using StarForge.View;
using StarForge.World;
using UnityEngine;

namespace StarForge.Campaign
{
    public sealed class TheWall : Mission
    {
        public override string Id => "02";
        public override uint MapSeed => 1354894345u;
        public override int Act => 1;

        public const float FirstStar = 600f, LiftEvery = 120f, FirstLift = 60f;   // the first soon: a charge at the start must not end the field alone
        const int Squad = 5;
        public static readonly Vector2 Wall = new Vector2(90f, 131.5f), Lift = new Vector2(76f, 97f);
        static readonly Vector2 Forward = new Vector2(0.707f, 0.707f), Along = new Vector2(0.707f, -0.707f);

        public override void Setup(MatchRules r)
        {
            r.mechs = r.lance = false;
            r.sky = SkyRule.Night;
            r.firstStar = By(99999f, FirstStar, FirstStar);
            r.duskLevel = 0.05f;
            r.duskEnd = 720f;
            r.house = HouseRule.Never;
            r.cloisters = 0;
            r.fieldWalls.Add(new Vector3(Wall.x, Wall.y, 45f));
            var half = Vector2.Lerp(Lift, Wall, 0.6f);
            r.fieldWalls.Add(new Vector3(half.x, half.y, 45f));   // one to go by, half way
            var us = r.Side(MissionRun.Us).UnitsOnly().Allow(UnitType.FieldHospital);
            us.stands = SideStands.Mission;
            us.ore = 125;
            us.diggers = 0;
            Company.Field(us, 6, Lift);
            us.forces.Add(new Force(UnitType.Rocketeer, 4, Lift - Forward * 6f));
            us.forces.Add(new Force(UnitType.Bunkhouse, 1, Lift - Forward * 12f));
            us.forces.Add(new Force(UnitType.Worker, 2, Lift - Forward * 12f + Along * 6f));
            var them = r.Side(MissionRun.Across).UnitsOnly();
            them.stands = SideStands.Mission;
            them.forces.Add(new Force(UnitType.Sentinel, 1, Wall + Forward * 6f + Along * 7f, role: "tower.a"));
            them.forces.Add(new Force(UnitType.Sentinel, 1, Wall + Forward * 6f - Along * 7f, role: "tower.b"));
            them.forces.Add(new Force(UnitType.Trooper, By(4, 6, 9), Wall + Forward * 3f));
            them.forces.Add(new Force(UnitType.Rocketeer, By(0, 1, 2), Wall + Forward * 8f));
        }

        // Down the lift, by turns: Troopers, Rocketeers.
        static readonly (int troopers, int rockets)[] Down = { (5, 1), (4, 2), (6, 0), (3, 3), (5, 1), (4, 1) };

        public override void Run(MissionRun m)
        {
            Company.Lark(m);
            m.Staff?.OrderGuard(Wall + Forward * 5f, float.MaxValue);
            float star = m.SkyTime(SkyHour.FirstStar);
            bool waits = Setting == CampaignDifficulty.Story, bell = false;
            var wall = m.Goal("obj.wall");
            var vespers = m.Extra("opt.vespers", until: waits ? 0f : star);

            m.After("go", 3f, () => Company.Maud(m, "maud.go"));
            m.After("pim", 14f, () =>
            {
                m.Say("pim", "pim.pitch");
                m.Hint("hint.pitch", HintAt.Card, CardKind.BuildMenu, menu: View.BuildMenu.Advanced);
                float until = m.Time + 40f;
                m.When("pitched", () => m.Time > until || Pitched(m), () =>
                {
                    m.Hint("hint.rockets", Wall + Forward * 6f, 9f);
                    m.After("read", 20f, m.HintOff);
                });
            });
            m.On("wounded", GameEventKind.Wounded, e => e.unit != null && e.unit.team == MissionRun.Us, _ => Company.Maud(m, "maud.wounded"));
            m.OnFall("tower.a", () => Tower(m));
            m.OnFall("tower.b", () => Tower(m));
            Lifts(m, 0, FirstLift);

            m.AtSky("bell", SkyHour.FirstStar, () =>
            {
                bell = true;
                m.Say("gisa", "gisa.bell");
                if (!wall.Open) return;
                m.Missed(vespers);
                m.Say("cerdic", "cerdic.bell");
                // The same wall, in the dark: the line on the screen changes, the field goes on.
                m.Met(wall);
                wall = m.Goal("obj.dark");
            });
            m.When("taken", () => !m.Stands("tower.a") && !m.Stands("tower.b") && m.AnyNear(MissionRun.Us, Wall + Forward * 3f, 9f) && !m.AnyNear(MissionRun.Across, Wall + Forward * 4f, 16f), () =>
            {
                m.Met(wall);
                if (bell) m.Say("cerdic", "cerdic.late");
                else
                {
                    m.Met(vespers);
                    m.World.RingVespers();
                    Lamps(m);
                    Company.Maud(m, "maud.kept");
                    m.Say("cerdic", "cerdic.kept");
                }
                m.WinIn(bell ? 6f : 12f);
            });
            m.When("too few", () => m.Time > 5f && m.Standing(MissionRun.Us) < Squad, () => m.Lose("loss.company"));
        }

        // The closing shot: the view goes to the wall and the flame along it, a lamp for each squad.
        static void Lamps(MissionRun m)
        {
            var at = new Vector2[4];
            for (int i = 0; i < 4; i++) at[i] = Wall + Along * ((i - 1.5f) * 9f);
            WallLamps.Make(m.World, MissionRun.Us, at).PassAlong(1.6f);
            if (m.Player == null) return;
            m.Player.rig.CenterOn(Wall);
            m.Player.rig.ZoomTo(30f);
        }

        void Tower(MissionRun m) { if (m.Stands("tower.a") || m.Stands("tower.b")) Company.Maud(m, "maud.tower"); }

        static bool Pitched(MissionRun m)
        {
            foreach (var p in m.World.Plans) if (p.team == MissionRun.Us) return true;
            return Company.Work(m, MissionRun.Us, UnitType.FieldHospital, false) != null;
        }

        void Lifts(MissionRun m, int n, float at) => m.At("lift", at, () =>
        {
            var (t, k) = Down[n % Down.Length];
            if (Setting == CampaignDifficulty.Story) t++;
            m.Arrive(MissionRun.Us, new Force(UnitType.Trooper, t, Lift));
            if (k > 0) m.Arrive(MissionRun.Us, new Force(UnitType.Rocketeer, k, Lift - Forward * 5f));
            string came = Company.Count((UnitType.Trooper, t), (UnitType.Rocketeer, k));
            if (n == 0) m.Say("cerdic", "cerdic.lift", false, ("came", came));
            m.Net("net.lift", Lift, ("came", came));
            Lifts(m, n + 1, at + LiftEvery);
        });
    }
}
