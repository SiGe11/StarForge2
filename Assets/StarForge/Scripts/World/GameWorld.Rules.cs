// GameWorld.Rules.cs -- the match's own rules (Game/MatchRules) as the world keeps and answers for them: what a side may
// not raise or train here, and putting a force on the field. Set by GameBootstrap before BeginMatch, new every match.
using System.Collections.Generic;
using StarForge.Game;
using StarForge.Sim;
using UnityEngine;

namespace StarForge.World
{
    public sealed partial class GameWorld
    {
        MatchRules rules = new MatchRules();
        public MatchRules Rules => rules;

        /// <summary>The next match's rules; null puts Skirmish's back (GameBootstrap, before BeginMatch and at the end).</summary>
        public void SetRules(MatchRules r) => rules = r ?? new MatchRules();

        /// <summary>Not to be raised or trained by this side in this match. The cards leave it out, CmdBuild, CmdTrain and
        /// the Armory refuse it, and the opposing staff never plans on it.</summary>
        public bool TechBarred(int team, UnitType type) => rules.Bars(team, type);
        public const string BarredHere = "Not available on this field";

        /// <summary>Puts a force down for a side: soldiers and vehicles in rows on ground they can walk from, a structure on
        /// the nearest footprint that fits. They bring their own quarters (the supply cap rises by their cost), as a
        /// season's veterans do. No random number of the match is drawn (every spawn passes its yaw). Returns how many
        /// found no room.</summary>
        public int Field(int team, Force f, List<Unit> into = null)
        {
            if (f == null || team < 0 || team > 1 || f.type <= UnitType.None || f.type >= UnitType.Count) return 1;
            var def = Defs.Get(f.type);
            if (def == null || def.neutral || f.type == UnitType.Mech || (f.type == UnitType.MechBay && !rules.mechs)) return f.count;
            Vector2 start = map.StartPos(team), out1 = (map.StartPos(1 - team) - start).normalized;
            Vector2 at = f.at ?? start + out1 * 14f;
            float yaw = team == 0 ? 0f : Mathf.PI;
            int missed = 0;
            if (def.building)
            {
                for (int i = 0; i < f.count; i++)
                {
                    if (!Footprint(f.type, at, out var spot)) { missed++; continue; }
                    var b = Spawn(f.type, team, spot, true, yaw);
                    if (f.type == UnitType.MechBay)
                    {
                        var F = factions[team];
                        F.bayPlaced = true;
                        F.bay = b;
                        if (!F.mechDropped && F.mechDropAt < 0f) F.mechDropAt = time + MechDropDelay;
                    }
                    into?.Add(b);
                }
                return missed;
            }
            const int PerRow = 5;
            float apart = def.radius * 2f + 1.6f;
            Vector2 side = new Vector2(-out1.y, out1.x);
            for (int i = 0; i < f.count; i++)
            {
                int row = i / PerRow, inRow = Mathf.Min(PerRow, f.count - row * PerRow);
                Vector2 p = at + side * ((i % PerRow - (inRow - 1) * 0.5f) * apart) - out1 * (row * apart);
                var u = Spawn(f.type, team, def.fixedWing ? p : NearestReachable(start, p), true, yaw);
                if (f.rank > u.rank) { u.rank = Mathf.Min(3, f.rank); u.hp = u.MaxHp; }
                factions[team].supplyCap += def.supplyCost;
                into?.Add(u);
            }
            return missed;
        }

        /// <summary>The nearest place to <paramref name="at"/>, out to 30 m, where this structure may stand.</summary>
        bool Footprint(UnitType type, Vector2 at, out Vector2 spot)
        {
            spot = at;
            if (CanPlace(type, at)) return true;
            for (float r = 2f; r <= 30f; r += 2f)
                for (int k = 0; k < 16; k++)
                {
                    float a = k * Mathf.PI / 8f;
                    spot = at + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * r;
                    if (CanPlace(type, spot)) return true;
                }
            return false;
        }
    }
}
