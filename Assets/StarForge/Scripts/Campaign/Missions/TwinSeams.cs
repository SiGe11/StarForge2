// TwinSeams.cs -- mission 1: a small base battle over one pair of facing seams. The counter at the top gives both sides'
// quenchstone drawn from the pair; the forward camp on the twin is what has to go. The staff across is the real one at its
// grade, under orders: it keeps its base first, then comes for our seam in turns.
using System.Collections.Generic;
using StarForge.Game;
using StarForge.Sim;
using StarForge.UI;
using StarForge.World;
using UnityEngine;

namespace StarForge.Campaign
{
    public sealed class TwinSeams : Mission
    {
        public override string Id => "01";
        public override uint MapSeed => 754241224u;
        public override int Act => 1;
        public override bool RivalCommands => true;

        public static readonly Vector2 OurSeam = new Vector2(100f, 133f), Twin = new Vector2(154f, 123f), Camp = new Vector2(165f, 133f);
        const float SeamReach = 14f;

        public override void Setup(MatchRules r)
        {
            r.mechs = r.lance = false;
            r.sky = SkyRule.Day;
            r.house = HouseRule.Never;
            r.cloisters = 0;
            r.oreScale = 0.6f;   // the pair is drawn within the field's time
            var us = r.Side(MissionRun.Us).Allow(UnitType.Worker, UnitType.Hauler, UnitType.Bunkhouse, UnitType.Garrison, UnitType.Sentinel, UnitType.Trooper);
            us.stands = SideStands.Mission;
            Company.Field(us, 4);
            var them = r.Side(MissionRun.Across).Allow(UnitType.Worker, UnitType.Hauler, UnitType.Bunkhouse, UnitType.Garrison, UnitType.Sentinel, UnitType.Trooper);
            them.stands = SideStands.Mission;
            them.supply = By(26, 40, 56);   // Diggers and all: left to grow, a Recruit staff with a second Garrison stands 40 strong at four minutes
            them.forces.Add(new Force(UnitType.Garrison, 1, Camp, role: "camp.garrison"));
            them.forces.Add(new Force(UnitType.Bunkhouse, 1, Camp + new Vector2(8f, 6f), role: "camp.bunkhouse"));
            them.forces.Add(new Force(UnitType.Sentinel, 1, Camp + new Vector2(-7f, 3f), role: "camp.tower"));
            them.forces.Add(new Force(UnitType.Worker, 3, Twin + new Vector2(5f, 7f)));
            them.forces.Add(new Force(UnitType.Trooper, By(2, 3, 5), Camp + new Vector2(-6f, 8f)));
        }

        // For the note: when one of ours first stood by their camp, and how many soldiers were ever on the field.
        float cameAt = -1f;
        readonly HashSet<int> fielded = new HashSet<int>();

        public override string Note(MissionRun m, StarForge.AI.Commander staff)
        {
            int style = staff != null ? staff.ReadStyle() : -1;
            string habit = m.CommonText(style >= 0 ? "note.habit." + style : "note.habit.none");
            return cameAt >= 0f ? m.Text("note.file", ("soldiers", fielded.Count), ("minute", Mathf.Max(1, Mathf.RoundToInt(cameAt / 60f))), ("habit", habit))
                                : m.Text("note.never", ("soldiers", fielded.Count), ("habit", habit));
        }

        static readonly string[] Works = { "camp.garrison", "camp.bunkhouse", "camp.tower" };
        readonly List<Unit> ours = new List<Unit>(6), twin = new List<Unit>(6);
        int oursAll, twinAll;
        /// <summary>Shares of the two seams drawn, 0..1.</summary>
        public float OursDrawn { get; private set; }
        public float TwinDrawn { get; private set; }

        static float Drawn(List<Unit> seam, int all)
        {
            int left = 0;
            for (int i = 0; i < seam.Count; i++) if (Unit.Live(seam[i])) left += Mathf.Max(0, seam[i].oreLeft);
            return all > 0 ? 1f - Mathf.Clamp01(left / (float)all) : 0f;
        }

        public override void Run(MissionRun m)
        {
            Company.Lark(m);
            foreach (var n in m.World.OreNodes)
            {
                if ((n.pos - OurSeam).magnitude < SeamReach) { ours.Add(n); oursAll += n.oreLeft; }
                else if ((n.pos - Twin).magnitude < SeamReach) { twin.Add(n); twinAll += n.oreLeft; }
            }
            float next = 0f;
            m.Each(() =>
            {
                if (m.Time < next) return;
                next = m.Time + 0.5f;
                OursDrawn = Drawn(ours, oursAll);
                TwinDrawn = Drawn(twin, twinAll);
                m.Seams(OursDrawn, TwinDrawn);
                foreach (var u in m.World.units) if (Unit.Live(u) && u.team == MissionRun.Us && !u.def.building && !u.def.harvester && !u.def.neutral) fielded.Add(u.id);
                if (cameAt < 0f && m.AnyNear(MissionRun.Us, Camp, 40f)) cameAt = m.Time;
            });

            var half = m.Extra("opt.half");
            m.When("a quarter", () => TwinDrawn >= 0.25f, () => m.Say("cerdic", "cerdic.quarter", false, ("ours", Mathf.RoundToInt(OursDrawn * 100f))));
            m.When("half", () => TwinDrawn >= 0.5f, () => { if (!half.Open) return; m.Missed(half); m.Say("cerdic", "cerdic.half"); });
            m.When("no foundry", () => Company.Work(m, MissionRun.Us, UnitType.Foundry) == null, () => m.Lose("loss.foundry"));

            // The way there: a Garrison, then their camp. The camp may fall first.
            var garrison = m.Goal("obj.garrison");
            Objective camp = null;
            m.Hint("hint.hauler", m.World.Map.StartPos(0), 6f);
            m.When("hauler", () => m.Time > 45f || Queued(m, UnitType.Hauler) || m.Standing(MissionRun.Us, UnitType.Hauler) > 0, m.HintOff);
            m.When("garrison", () => Company.Work(m, MissionRun.Us, UnitType.Garrison) != null, () => { m.Met(garrison); camp ??= m.Goal("obj.camp", need: Works.Length); });
            m.When("camp seen", () => m.AnyNear(MissionRun.Us, Camp, 38f), () => { Company.Maud(m, "maud.camp"); camp ??= m.Goal("obj.camp", need: Works.Length); });
            m.On("contact", GameEventKind.Fire, e => e.unit != null && e.unit.team == MissionRun.Across && !e.unit.def.building && (e.unit.pos - m.World.Map.StartPos(0)).magnitude < 75f,
                 _ => Company.Maud(m, "maud.contact"));
            m.When("struck", () =>
            {
                int down = 0;
                foreach (var w in Works) if (!m.Stands(w)) down++;
                if (camp != null) camp.have = down;
                return down == Works.Length;
            }, () =>
            {
                if (camp != null) m.Met(camp);
                if (TwinDrawn < 0.5f) m.Met(half);
                m.Say("cerdic", "cerdic.won");
                m.WinIn(6f);
            });

            // The staff's orders: its base first, then our seam by turns with time to gather between.
            if (m.Staff == null) return;
            float first = By(330f, 240f, 170f), apart = By(210f, 160f, 120f);
            m.Staff.OrderHold(first);
            Strikes(m, first, apart);
        }

        static void Strikes(MissionRun m, float at, float apart) => m.At("strike", at, () =>
        {
            m.Staff.OrderStrike(OurSeam, at + apart * 0.6f);
            m.At("gather", at + apart * 0.6f, () => m.Staff.OrderHold(at + apart));
            Strikes(m, at + apart, apart);
        });

        static bool Queued(MissionRun m, UnitType type)
        {
            foreach (var u in m.World.units) if (Unit.Live(u) && u.team == MissionRun.Us && u.queue.Contains(type)) return true;
            return false;
        }
    }
}
