// MatchRules.cs -- what one match may differ in (docs/campaign/campaign-design.md, section 8.2): start forces, the tech
// each side may raise, the Mechs, the lance, morale, capes, wounds, celebrants, the sky, the kept house, ore, structures
// put down beforehand, and how a side falls. A plain object, made new for every match by GameBootstrap.StartMatch and
// kept by the world (GameWorld.Rules): nothing of it is static, so nothing of one match's reaches the next. The default
// is Skirmish as it always was: every field below at its default changes no rule and draws no random number.
// Who fills it: Operation setup's MECHS row (backlog 11) and a campaign mission's Setup (Campaign/Mission).
// Who fights whom is here too (backlog 32): two to four sides (AddSide), each alone or in a pact (SideRules.pact).
// The world answers for it (World/GameWorld.Sides): nothing else reads a side's pact from here.
using System.Collections.Generic;
using StarForge.AI;
using StarForge.Sim;
using StarForge.World;
using UnityEngine;

namespace StarForge.Game
{
    /// <summary>What a match's sky is: the map's own draw, or named (with NightPlan's own times, in match seconds).</summary>
    public enum SkyRule { Drawn, Day, Night, Quenching, Liturgy }
    public enum HouseRule { Drawn, Never, Always }

    /// <summary>What keeps a side in the match.</summary>
    public enum SideStands
    {
        /// <summary>A structure or a Digger (every ordinary match).</summary>
        Works,
        /// <summary>Anyone at all still up: for a side that starts with soldiers and no base.</summary>
        Anyone,
        /// <summary>The mission says (MissionRun.Win and Lose): nothing that falls decides it by itself.</summary>
        Mission
    }

    /// <summary>Units or a structure put on the field at the start, or sent later (MissionRun.Arrive).</summary>
    public sealed class Force
    {
        public UnitType type;
        public int count = 1;
        public int rank;
        /// <summary>Where, on the map; null: before the side's start, toward the enemy.</summary>
        public Vector2? at;
        /// <summary>A name the mission knows the first of them by (MissionRun.Named); null for none.</summary>
        public string role;
        public Force() { }
        public Force(UnitType type, int count = 1, Vector2? at = null, int rank = 0, string role = null)
        { this.type = type; this.count = count; this.at = at; this.rank = rank; this.role = role; }
    }

    public sealed class SideRules
    {
        /// <summary>The side it fights beside, by number; -1: alone. Said by either of the two. Sides 0 and 1 are always at war.</summary>
        public int pact = -1;
        /// <summary>The usual start is one Foundry and five Diggers; false and 0 is a side with no base.</summary>
        public bool foundry = true;
        public int diggers = 5;
        /// <summary>Ore at the start; -1 the usual.</summary>
        public int ore = -1;
        public SideStands stands = SideStands.Works;
        /// <summary>The most supply this side ever has, however many Bunkhouses it raises: how large it can grow.</summary>
        public int supply = StarForge.World.GameWorld.MaxSupply;
        /// <summary>False: nobody commands this side (the one across only): its people stand where the mission puts them and
        /// defend themselves.</summary>
        public bool staff = true;
        /// <summary>The knight who answers this side's gantry, by name; null: drawn, as in any match.</summary>
        public (string pilot, string callsign, string order)? knight;
        public readonly List<Force> forces = new List<Force>();
        HashSet<UnitType> allowed;   // null: the whole roster

        /// <summary>Only these may be raised or trained (added to what was allowed before). The start forces may be
        /// anything: the list is about what can be made, not what stands there.</summary>
        public SideRules Allow(params UnitType[] types)
        {
            allowed ??= new HashSet<UnitType>();
            foreach (var t in types) allowed.Add(t);
            return this;
        }

        public bool Allows(UnitType t) => allowed == null || allowed.Contains(t);

        HashSet<SurveySheet> sheets;   // null: all four
        /// <summary>Only these sheets may be drawn at this side's Survey Post (added to what was allowed before; none named: none).</summary>
        public SideRules Sheets(params SurveySheet[] which)
        {
            sheets ??= new HashSet<SurveySheet>();
            foreach (var s in which) sheets.Add(s);
            return this;
        }

        public bool Allows(SurveySheet s) => sheets == null || sheets.Contains(s);

        /// <summary>Soldiers and no base: nothing to build, nothing to build with, and the side stands while anyone does.</summary>
        public SideRules UnitsOnly()
        {
            foundry = false;
            diggers = 0;
            ore = 0;
            stands = SideStands.Anyone;
            return Allow();
        }
    }

    public sealed class MatchRules
    {
        /// <summary>The Mech Bay may be raised and a Mech comes down to it (backlog 11).</summary>
        public bool mechs = true;
        /// <summary>The Mech-Hunter and its programme. Apart from <see cref="mechs"/> (the author's card, 2026-12-23: a match
        /// without Mechs keeps the Mech-Hunter against Ironclads).</summary>
        public bool lance = true;
        public bool morale = true;
        /// <summary>A soldier may earn a cape in this match; one brought in with him stays his.</summary>
        public bool capes = true;
        public bool wounds = true;
        public bool celebrants = true;

        public SkyRule sky = SkyRule.Drawn;
        /// <summary>The Quenching's darkening, or the Liturgy's Taking of the Light, in match seconds; 0 the usual (120).</summary>
        public float skyAt;
        /// <summary>A named night's evening (0: the usual for each): when the first star is, in match seconds; the light the
        /// match begins in, 0 day .. 1 full night; how long until full night. <see cref="rung"/>: the bell was before the match.</summary>
        public float firstStar, duskLevel, duskEnd;
        public bool rung;

        public HouseRule house = HouseRule.Drawn;
        /// <summary>With <see cref="HouseRule.Always"/>: near here (the ground's checks still hold); null: where it fits.</summary>
        public Vector2? houseAt;
        /// <summary>How many ruined cloisters; -1 the map's draw.</summary>
        public int cloisters = -1;
        /// <summary>Lines of field wall put down first: x, z and the way they run, in degrees.</summary>
        public readonly List<Vector3> fieldWalls = new List<Vector3>();

        /// <summary>Every outcrop's size against the usual, one factor for the whole field, so twins stay twins.</summary>
        public float oreScale = 1f;
        /// <summary>Seconds a Surveyor reads an outcrop; 0 the usual (GameWorld.SurveyReadTime).</summary>
        public float readTime;

        /// <summary>The opposing staff's grade; null: the setup's.</summary>
        public AIDifficulty? grade;
        /// <summary>The wings, the player's and the one across; null: as any match.</summary>
        public (int player, int across)? wings;

        readonly List<SideRules> sides = new List<SideRules>(GameWorld.MaxSides) { new SideRules(), new SideRules() };
        public SideRules Side(int team) => sides[team];
        public int SideCount => sides.Count;

        /// <summary>A third or fourth side, fighting beside <paramref name="pact"/> or (-1) alone; its number is the count
        /// before it. Only before the match begins: the world takes the sides in once.</summary>
        public SideRules AddSide(int pact = -1)
        {
            if (sides.Count >= GameWorld.MaxSides) throw new System.InvalidOperationException($"A match has {GameWorld.MaxSides} sides at most");
            var s = new SideRules { pact = pact };
            sides.Add(s);
            return s;
        }

        /// <summary>Whether a side may not raise or train this here (GameWorld.TechBarred: the cards, the orders and the
        /// opposing staff all ask that one question).</summary>
        public bool Bars(int team, UnitType t)
        {
            if (t == UnitType.MechBay && !mechs) return true;
            if (t == UnitType.MechHunter && !lance) return true;
            if (t == UnitType.FieldHospital && !wounds) return true;
            return team >= 0 && team < sides.Count && !sides[team].Allows(t);
        }

        /// <summary>The same for a sheet of the Survey Post (GameWorld.SheetBarred).</summary>
        public bool Bars(int team, SurveySheet s) => team >= 0 && team < sides.Count && !sides[team].Allows(s);

        /// <summary>The match's night, when the rules name one; false: the map and the gate decide (NightRules.ForMatch).</summary>
        public bool TrySky(out NightPlan plan)
        {
            float at = skyAt > 0f ? skyAt : 120f;
            plan = default;
            switch (sky)
            {
                case SkyRule.Day: return true;
                case SkyRule.Night: plan = Evening(); return true;
                case SkyRule.Quenching: plan = Evening(); plan.quenching = true; plan.darkeningAt = at; return true;
                case SkyRule.Liturgy: plan = Evening(); plan.liturgy = true; plan.liturgyAt = at; return true;
                default: return false;
            }
        }

        NightPlan Evening() => new NightPlan { night = true, firstStar = firstStar, duskLevel = duskLevel, duskEnd = duskEnd, rung = rung };

        /// <summary>A match with no mission: the default, and Operation setup's MECHS row for one deployed from the menu
        /// (played or observed; never a season engagement, a benchmark, an evaluation or a trial).</summary>
        public static MatchRules ForMatch(bool takesSetupChoice)
        {
            var r = new MatchRules();
            if (takesSetupChoice && !Season.InMatch) r.mechs = !MatchSettings.noMechs;
            return r;
        }
    }
}
