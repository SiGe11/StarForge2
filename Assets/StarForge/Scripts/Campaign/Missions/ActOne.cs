// ActOne.cs -- what the first act's missions share: the order they come in, and the company's named people as they stand on
// a field (docs/campaign/campaign-missions.md). All words are in the text table.
using System.Collections.Generic;
using StarForge.Game;
using StarForge.Sim;
using StarForge.World;
using UnityEngine;

namespace StarForge.Campaign
{
    /// <summary>The missions there are, in order. Each deploys as a new object.</summary>
    public static class MissionList
    {
        public static readonly string[] Ids = { "t", "01", "02", "03", "04" };

        public static Mission Make(string id)
        {
            switch (id)
            {
                case "t": return new SinceTheLift();
                case "01": return new TwinSeams();
                case "02": return new TheWall();
                case "03": return new LongVespers();
                case "04": return new SevenMinutes();
                default: return null;
            }
        }

        /// <summary>The one after; null after the last there is.</summary>
        public static string After(string id)
        {
            int i = System.Array.IndexOf(Ids, id);
            return i >= 0 && i + 1 < Ids.Length ? Ids[i + 1] : null;
        }

        /// <summary>Whether a mission may be fought: the first always, the next once the one before is won; the prologue may
        /// be passed over (<see cref="Skipped"/>).</summary>
        public static bool Open(CampaignData d, string id)
        {
            int i = System.Array.IndexOf(Ids, id);
            if (i <= 0) return i == 0;
            return d.Won(Ids[i - 1]) || d.Won(id) || (i == 1 && d.Has(Skipped));
        }

        /// <summary>The flag set when the player leaves the prologue out.</summary>
        public const string Skipped = "prologue.skipped";
    }

    static class Company
    {
        /// <summary>Maud and Cade, and as many more as make the squad: Lark. They are the roll's own when it has them.</summary>
        public static void Field(SideRules side, int more, Vector2? at = null)
        {
            side.forces.Add(new Force(UnitType.Trooper, 1, at, 2, "maud"));
            side.forces.Add(new Force(UnitType.Trooper, 1, at.HasValue ? at + new Vector2(2.2f, -1f) : null, 0, "cade"));
            if (more > 0) side.forces.Add(new Force(UnitType.Trooper, more, at.HasValue ? at + new Vector2(-1.5f, -3.5f) : null));
        }

        /// <summary>The squad Maud leads answers to Lark; a squad the world named so by chance takes hers.</summary>
        public static void Lark(MissionRun m)
        {
            m.Keep("maud");
            m.Keep("cade");
            m.Each(() =>
            {
                var maud = m.Role("maud");
                if (maud == null || maud.squad == null || maud.squad.callsign == Name) return;
                var all = m.World.Squads;
                for (int i = 0; i < all.Count; i++)
                    if (all[i].team == MissionRun.Us && all[i].callsign == Name) all[i].callsign = maud.squad.callsign;
                maud.squad.callsign = Name;
            });
        }
        const string Name = "Lark";

        /// <summary>Maud's line, if she is up to say it.</summary>
        public static void Maud(MissionRun m, string key, params (string, object)[] slots) { if (m.Stands("maud")) m.Say("maud", key, false, slots); }

        /// <summary>"4 Troopers, 2 Rocketeers": what came, in the interface's plain numbers.</summary>
        public static string Count(params (UnitType type, int n)[] of)
        {
            var parts = new List<string>();
            foreach (var (type, n) in of) if (n > 0) parts.Add(n + " " + Defs.Get(type).displayName + (n == 1 ? "" : "s"));
            return string.Join(", ", parts);
        }

        public static bool Shows(MissionRun m, UnitType type)
        {
            foreach (var u in m.World.units)
                if (Unit.Live(u) && u.team == MissionRun.Across && u.Type == type && m.World.Sees(MissionRun.Us, u)) return true;
            return false;
        }

        public static Unit Work(MissionRun m, int team, UnitType type, bool complete = true)
        {
            var units = m.World.units;
            for (int i = 0; i < units.Count; i++)
            {
                var u = units[i];
                if (u != null && Unit.Live(u) && u.team == team && u.Type == type && (!complete || u.Complete)) return u;
            }
            return null;
        }
    }
}
