// GameWorld.Guild.cs -- the Diggers answer to the guild, not to the war (lore section 6: "sworn to the Foundry and not
// to the war"; the user's design, 2026-12-03). Diggers, Haulers and Prospectors are their side's units (they count, they
// can be shot, the Prospector shoots back) but take no orders from it, the player's or the AI's: they mine and build by
// their own judgement (`GuildJudge`, asked from Unit.Tick). A side asks for a structure by pegging out a site plan
// (`BuildPlan`, CmdBuild): paid when pegged, not a unit (nothing walks round it, nothing can aim at it, only its own side
// sees it), claimed by the nearest free Digger (two for the big four when hands are spare) and raised as the real site
// when that Digger gets there. Their judgement reads only what their side knows (`Sees`): towers and bays it has seen,
// their Mech seen in the last 4 s and where it was for 30 s more; a Digger it drives off goes to ore nearest home, never
// past it (`MechDrives`, `LegacyGuildMech` its A/B). `LegacyGuild` is the A/B: Diggers ordered as before and sites raised
// the moment they are ordered (both reset at play stop by AgentInbox and per game by AIEvalRunner).
using System.Collections.Generic;
using UnityEngine;
using StarForge.Sim;
using static StarForge.SFMath;

namespace StarForge.World
{
    /// <summary>A structure a side has asked for and paid for, waiting for a Digger to raise it (GameWorld.Guild).</summary>
    public sealed class BuildPlan
    {
        public int id, team;
        public UnitType type;
        public Vector2 pos;
        public float yaw, placedAt;
        public int paid;
        /// <summary>The Diggers on their way to it (one; two for the big four when hands are spare).</summary>
        public readonly List<Unit> claimers = new List<Unit>(2);
        /// <summary>Since when its Digger has found men standing on the footprint (-1: not), when it last asked its own to
        /// step off, and until when it is left unclaimed after giving up on a footprint that never cleared.</summary>
        public float blockedSince = -1f, nudgedAt = -99f, restUntil;
        /// <summary>When its first Digger took it (a claim that never reaches it is let go after `PlanClaimFor`).</summary>
        public float claimedAt;
        public UnitDef Def => Defs.Get(type);
    }

    public sealed partial class GameWorld
    {
        /// <summary>Editor A/B only: Diggers take orders and sites go up the moment they are ordered, as before 2026-12-03.
        /// Cleared at play stop (AgentInbox) and per evaluation game (AIEvalRunner).</summary>
        public static bool LegacyGuild;

        /// <summary>Both sides' site plans, oldest first. Only their own side may read a side's plans.</summary>
        public readonly List<BuildPlan> Plans = new List<BuildPlan>(16);
        int nextPlanId;

        /// <summary>How far a seam may lie from a Foundry for the guild to call it a worked line.</summary>
        public const float GuildLineReach = 30f;
        /// <summary>Their Mech: its reach as the guild reads it (its guns are not known), how long a sighting is a gun and
        /// how long its last spot stays a danger (the Commander's `MechReach`/`MechLingers` before it).</summary>
        public const float GuildMechReach = 40f, GuildMechGun = 4f, GuildMechLinger = 30f;
        /// <summary>Their Mech when it drives a Digger off its seam (the Commander's old 5b and `MechLingers`, 2026-12-09):
        /// a seam over `GuildMechHome` from the side's start is judged `GuildMechOutlying` further out, and a Digger within
        /// `GuildMechNear` of its last spot picks the safe seam nearest home, by a walk that never takes it nearer the Mech
        /// inside its reach (picked nearest itself, it hopped to the next seam just outside the ring and the Mech followed).</summary>
        public const float GuildMechHome = 40f, GuildMechOutlying = 20f, GuildMechNear = 80f;
        /// <summary>Seams their Mech drove workers off stay barred within `GuildLineReach` while it was seen in the last
        /// `GuildMechBack` s within `GuildMechNear` of them (the Commander's old 5c: none back while it is seen): its last spot
        /// moves on as it hunts, and the line it left read safe at once (chase trial: 7 of 10 lost had gone back).</summary>
        public const float GuildMechBack = 10f;
        /// <summary>How far a worker off its work keeps from their Mech's last spot (standing clear, walking clear, a load
        /// walking in, a walk to a seam): its guns reach 39-48 m bare and 58-70 m with Targeting or Sensors (`MechCore.Reach`),
        /// and it walks on; cleared to the 40 m ring + 6 workers died 43-45 m from it (the evaluation's probe, 2026-12-09).
        /// A fixed, fog-fair ring: it does not cover an upgraded mortar. Which seam is worked keeps the rings above.</summary>
        public const float GuildMechKeep = 60f;
        /// <summary>Editor A/B only: the guild's first answer to their Mech (seams just outside its 40 m, nearest the Digger).
        /// Cleared at play stop (AgentInbox) and per evaluation game (AIEvalRunner).</summary>
        public static bool LegacyGuildMech;
        /// <summary>A plan is left unclaimed while a known gun reaches within this of it (the user's card: wait it out).</summary>
        public const float PlanDangerMargin = 4f;
        /// <summary>Men on the footprint this long: its Digger gives it up for `PlanRest` and goes back to work.</summary>
        public const float PlanBlockedFor = 20f, PlanRest = 10f;
        /// <summary>A claim this old with the site not up (its Digger stuck on the way): let go, the plan rests `PlanRest`.</summary>
        public const float PlanClaimFor = 90f;

        struct GuildGun { public Unit u; public Vector2 pos; public float reach; }
        readonly List<GuildGun>[] guildGuns = { new List<GuildGun>(4), new List<GuildGun>(4), new List<GuildGun>(4), new List<GuildGun>(4) };
        /// <summary>Where and when each side last saw each foe's Mech: at `side + MaxSides * k` for the k-th of its Foes, so a
        /// 1 v 1 reads by side alone (BugTrials does). An ally's Mech is never noted.</summary>
        readonly Vector2[] guildMechAt = new Vector2[MaxSides * (MaxSides - 1)];
        readonly float[] guildMechSeen = new float[MaxSides * (MaxSides - 1)];
        readonly List<Vector2>[] guildFled = { new List<Vector2>(8), new List<Vector2>(8), new List<Vector2>(8), new List<Vector2>(8) };
        readonly Unit[] guildCore = new Unit[MaxSides];
        readonly bool[] guildCoreCovered = new bool[MaxSides];
        float guildNext;
        /// <summary>Counters for trials and the evaluation line: plans claimed, raised, struck for want of room, given up
        /// for men on the footprint; Diggers cleared from a gun; seams changed for a gun.</summary>
        [System.NonSerialized] public int GuildClaims, GuildRaised, GuildStruck, GuildGaveUp, GuildCleared, GuildMoved;

        public static bool BigSite(UnitType t) =>
            t == UnitType.Foundry || t == UnitType.Airfield || t == UnitType.MechBay || t == UnitType.Armory;

        void BeginGuild()
        {
            Plans.Clear();
            nextPlanId = 0;
            guildNext = 0f;
            System.Array.Fill(guildMechSeen, -1e9f);
            for (int t = 0; t < MaxSides; t++)
            {
                guildGuns[t].Clear();
                guildFled[t].Clear();
                guildCore[t] = null;
                guildCoreCovered[t] = false;
            }
            GuildClaims = GuildRaised = GuildStruck = GuildGaveUp = GuildCleared = GuildMoved = 0;
        }

        /// <summary>A side's plan at a point (within its footprint), or null. Its own side's only.</summary>
        public BuildPlan PlanAt(int team, Vector2 p)
        {
            BuildPlan best = null;
            float bestD = float.MaxValue;
            foreach (var q in Plans)
            {
                if (q.team != team) continue;
                float d = (q.pos - p).sqrMagnitude, r = q.Def.radius;
                if (d < r * r && d < bestD) { bestD = d; best = q; }
            }
            return best;
        }

        /// <summary>A plan of its side or an ally's whose footprint a unit of radius r standing at p would block.</summary>
        bool PlanNear(int team, Vector2 p, float r)
        {
            foreach (var q in Plans)
            {
                if (!Allied(q.team, team)) continue;
                float need = q.Def.radius + r;
                if ((q.pos - p).sqrMagnitude < need * need) return true;
            }
            return false;
        }

        /// <summary>How many plans of this type a side has pegged out (the bay's once-only rule, the hospitals' cap).</summary>
        public int PlansOf(int team, UnitType t)
        {
            int n = 0;
            foreach (var q in Plans) if (q.team == team && q.type == t) n++;
            return n;
        }

        // ------------------------------------------------------------ pegging and striking
        /// <summary>CmdBuild under the guild's rule: the same checks as a site, paid now, a plan pegged out; men standing
        /// there do not stop it (they step off when the Digger comes).</summary>
        bool PegPlan(int team, UnitType what, Vector2 where)
        {
            var D = Defs.Get(what);
            if (!D.building || D.neutral) return Refuse(team, "Cannot build that");
            if (TechBarred(team, what)) return Refuse(team, BarredHere);
            if (what == UnitType.MechBay && factions[team].bayPlaced)
                return Refuse(team, factions[team].bayLost ? "The Mech Bay is lost and cannot be raised again" : "Only one Mech Bay can be raised");
            if (D.requires != UnitType.None && !HasComplete(team, D.requires))
                return Refuse(team, $"Requires a {Defs.Get(D.requires).displayName}");
            if (factions[team].ore < D.cost) return Refuse(team, "Not enough ore");
            if (!CanPlace(what, where, team, true)) return Refuse(team, "Cannot build there");
            if (what == UnitType.FieldHospital && !NearOwnWorks(team, where)) return Refuse(team, "A field hospital must stand near your own structures");
            if (what == UnitType.FieldHospital && HospitalsOf(team) >= HospitalsMax) return Refuse(team, "Two field hospitals stand already: dismantle one first");
            if (what == UnitType.SurveyPost && PostsOf(team) > 0) return Refuse(team, OnePost);

            factions[team].ore -= D.cost;
            // Drawn here, as CmdBuild drew it when the site went up at the order: the match's stream keeps its order.
            float yaw = Mathf.Round(rng.Range(-PI, PI) / (PI * 0.5f)) * (PI * 0.5f);
            Plans.Add(new BuildPlan { id = nextPlanId++, team = team, type = what, pos = where, yaw = yaw, placedAt = time, paid = D.cost });
            if (what == UnitType.MechBay) factions[team].bayPlaced = true;
            guildNext = 0f;   // claimed on this tick's pass, not up to half a second later
            return true;
        }

        /// <summary>Strikes a plan of its own side (the player's card, the Commander's stale plans): all its ore back, its
        /// Diggers back to work. A plan is not a site: nothing has been built, nothing is lost.</summary>
        public bool CmdCancelPlan(BuildPlan p)
        {
            if (p == null || !Plans.Contains(p)) return false;
            StrikePlan(p, true);
            return true;
        }

        void StrikePlan(BuildPlan p, bool refund)
        {
            Plans.Remove(p);
            if (refund && IsSide(p.team)) factions[p.team].ore += p.paid;
            // A bay never raised: another may be pegged (the lore row: a bay site no Digger has started on).
            if (p.type == UnitType.MechBay && IsSide(p.team) && factions[p.team].bay == null && PlansOf(p.team, UnitType.MechBay) == 0)
                factions[p.team].bayPlaced = false;
            ReleaseClaimers(p);
        }

        void ReleaseClaimers(BuildPlan p)
        {
            foreach (var c in p.claimers)
                if (Unit.Live(c) && c.plan == p) { c.plan = null; c.order = Order.Idle; c.Halt(); c.GuildLookSoon(); }
            p.claimers.Clear();
        }

        /// <summary>Its Digger is at the plan: the site goes up (a unit now: it carves, it can be shot) unless the ground was
        /// taken since (struck, ore back) or men stand on the footprint (its own idle men are asked to step off; after
        /// `PlanBlockedFor` it gives up for `PlanRest`). Returns the site, or null while it waits.</summary>
        public Unit RaisePlan(Unit digger, BuildPlan p)
        {
            if (!Plans.Contains(p)) return null;
            var D = p.Def;
            if (!CanPlace(p.type, p.pos, p.team, true, p))
            {
                GuildStruck++;
                StrikePlan(p, true);
                Refuse(p.team, $"No room left for the {D.displayName}: its site plan is struck and the ore returned");
                return null;
            }
            if (!FootprintClear(p))
            {
                if (p.blockedSince < 0f) p.blockedSince = time;
                if (time - p.nudgedAt > 2f) { p.nudgedAt = time; NudgeOff(p); }
                if (time - p.blockedSince > PlanBlockedFor)
                {
                    GuildGaveUp++;
                    p.blockedSince = -1f;
                    p.restUntil = time + PlanRest;
                    ReleaseClaimers(p);
                }
                return null;
            }
            var b = Spawn(p.type, p.team, p.pos, false, p.yaw);
            if (p.type == UnitType.MechBay) { factions[p.team].bayPlaced = true; factions[p.team].bay = b; }
            Plans.Remove(p);
            GuildRaised++;
            foreach (var c in p.claimers)
                if (Unit.Live(c) && c.plan == p) { c.plan = null; c.order = Order.Build; c.buildTarget = b; }
            if (digger.plan == p) { digger.plan = null; digger.order = Order.Build; digger.buildTarget = b; }
            p.claimers.Clear();
            Raise(new GameEvent { kind = GameEventKind.StructurePlaced, unit = b, type = p.type, team = p.team, pos = b.Ground });
            return b;
        }

        /// <summary>No ground unit of either side stands on the plan's footprint (a structure carving over agents traps them).</summary>
        bool FootprintClear(BuildPlan p)
        {
            float r = p.Def.radius;
            foreach (var o in units)
            {
                if (o == null || o.dying || !o.def.IsMobile || o.def.flying) continue;
                float need = r + o.def.radius - 0.35f;
                if ((o.pos - p.pos).sqrMagnitude < need * need) return false;
            }
            return true;
        }

        /// <summary>Its own side's men standing idle or holding on the footprint walk just off it, and its guild workers
        /// idle or waiting with a load and no Foundry (by the world's own move: they take no orders); anyone else is
        /// waited for.</summary>
        void NudgeOff(BuildPlan p)
        {
            float r = p.Def.radius;
            foreach (var o in units)
            {
                if (o == null || o.dying || !Allied(o.team, p.team) || !o.def.IsMobile || o.def.flying || o.def.Autonomous) continue;
                if (o.deserted || o.wounded || o.aiding != null || o.plan != null) continue;
                bool waiting = o.order == Order.Idle || o.order == Order.Hold ||
                               (o.Guild && o.order == Order.Return && NearestOwnFoundry(o.team, o.pos) == null);
                if (!waiting) continue;
                Vector2 d = o.pos - p.pos;
                float dist = d.magnitude, need = r + o.def.radius - 0.35f;
                if (dist >= need) continue;
                Vector2 dir = dist > 0.05f ? d / dist : new Vector2(Mathf.Cos(o.id * 2.4f), Mathf.Sin(o.id * 2.4f));
                Vector2 to = NearestReachable(o, p.pos + dir * (r + o.def.radius + 1.5f));
                // Through the mouse's own move (squads, hurry and the rest kept right); a side's guard post may send him
                // back on: the give-up after `PlanBlockedFor` ends that (accepted, 2026-12-03 review).
                nudgeOne.Clear();
                nudgeOne.Add(o);
                CmdMove(nudgeOne, to, false, false, guildToo: true);
            }
        }
        readonly List<Unit> nudgeOne = new List<Unit>(1);

        /// <summary>A seam a claimed plan of its side or an ally's hugs (its miners would stand on the footprint): not worked while its Digger
        /// comes. An unclaimed plan (a gun near it, resting) leaves the seam worked: nobody is raising it. The ring is
        /// the worker's own: a miner stands about its body off the seam, so a Hauler's is wider than a Digger's.</summary>
        public bool SeamUnderPlan(int team, Unit n, Unit worker)
        {
            float body = 2f * worker.def.radius + 1.2f;
            foreach (var q in Plans)
            {
                if (!Allied(q.team, team) || q.claimers.Count == 0) continue;
                float r = q.Def.radius + n.def.radius + body;
                if ((q.pos - n.pos).sqrMagnitude < r * r) return true;
            }
            return false;
        }

        // ------------------------------------------------------------ the guild's picture and its pass
        /// <summary>Within a known gun's reach (+ margin): towers and bays its side has seen, their Mech seen in the last
        /// `GuildMechLinger` s. <paramref name="staticGuns"/> false: their Mech only.</summary>
        public bool GuildDanger(int team, Vector2 p, float margin = 0f, bool staticGuns = true)
        {
            if (!IsSide(team)) return false;
            if (staticGuns)
                foreach (var g in guildGuns[team])
                {
                    float r = g.reach + margin;
                    if ((p - g.pos).sqrMagnitude < r * r) return true;
                }
            return MechDanger(team, p, margin, GuildMechLinger);
        }

        /// <summary>A foe's Mech seen within `within` s, its last spot within its reach (+ margin) of p.</summary>
        public bool MechDanger(int team, Vector2 p, float margin, float within)
        {
            float r = GuildMechReach + margin;
            for (int k = 0, i = team; k < foesOf[team].Length; k++, i += MaxSides)
                if (time - guildMechSeen[i] < within && (p - guildMechAt[i]).sqrMagnitude < r * r) return true;
            return false;
        }

        /// <summary>When it last saw any foe's Mech.</summary>
        float MechLastSeen(int team)
        {
            float last = -1e9f;
            for (int k = 0, i = team; k < foesOf[team].Length; k++, i += MaxSides) last = Mathf.Max(last, guildMechSeen[i]);
            return last;
        }

        /// <summary>Whether the straight way a-b passes within reach of a known gun (their Mech: only while it is a gun).</summary>
        bool WayInDanger(int team, Vector2 a, Vector2 b, bool staticGuns)
        {
            if (staticGuns)
                foreach (var g in guildGuns[team])
                    if (DistToSegment(g.pos, a, b) < g.reach) return true;
            for (int k = 0, i = team; k < foesOf[team].Length; k++, i += MaxSides)
                if (time - guildMechSeen[i] < GuildMechGun && DistToSegment(guildMechAt[i], a, b) < GuildMechReach) return true;
            return false;
        }

        /// <summary>Their Mech is why a worker at p should leave or pick its seam homeward: its last spot, within the linger,
        /// lies within `GuildMechNear`. Never under `LegacyGuildMech`.</summary>
        public bool MechDrives(int team, Vector2 p) => !LegacyGuildMech && MechDanger(team, p, GuildMechNear - GuildMechReach, GuildMechLinger);

        /// <summary>A seam their Mech's last spot covers as the guild reads it for mining: `GuildMechOutlying` further out
        /// from the side's start than `GuildMechHome` (the Commander's `MechLingers` margin).</summary>
        bool MechOverSeam(int team, Vector2 p, float margin)
        {
            if (LegacyGuildMech) return false;
            float extra = OutlyingMargin(team, p);
            if (MechDanger(team, p, margin + extra, GuildMechLinger)) return true;
            // The fled bar holds outlying seams only: home seams are worked to 42 m of it (stood clear there, the base fell).
            if (extra <= 0f || !MechDanger(team, p, GuildMechNear - GuildMechReach, GuildMechBack)) return false;
            foreach (var q in guildFled[team])
                if ((p - q).sqrMagnitude < GuildLineReach * GuildLineReach) return true;
            return false;
        }

        /// <summary>The evaluation's probe (`AIEvalRunner.HoldGuildProbe`, debug only): what `u`'s side's guild knew of
        /// their Mech, for a worker lost near it.</summary>
        public string GuildMechProbe(Unit u, Unit mech)
        {
            int t = u.team, at = t;   // the foe's Mech it saw last
            for (int k = 1; k < foesOf[t].Length; k++) if (guildMechSeen[t + k * MaxSides] > guildMechSeen[at]) at = t + k * MaxSides;
            Vector2 last = guildMechAt[at];
            var sb = new System.Text.StringBuilder(200);
            sb.Append(u.order).Append(' ').Append(Mathf.RoundToInt(u.carrying)).Append('/').Append(u.def.carry)
              .Append(", Mech ").Append(mech != null ? (mech.pos - u.pos).magnitude.ToString("0") : "-")
              .Append(" m, its last spot ").Append((last - u.pos).magnitude.ToString("0"))
              .Append(" m seen ").Append((time - guildMechSeen[at]).ToString("0.0")).Append(" s ago, ")
              .Append((u.pos - map.StartPos(t)).magnitude.ToString("0")).Append(" m from home, drives ").Append(MechDrives(t, u.pos) ? 'y' : 'n')
              .Append(", running ").Append(u.WorkerRunning ? 'y' : 'n');
            var n = u.harvestNode;
            if (Unit.Live(n))
            {
                var dp = NearestOwnFoundry(t, n.pos);
                sb.Append("; seam ").Append((n.pos - last).magnitude.ToString("0")).Append(" m from the spot, ")
                  .Append((n.pos - map.StartPos(t)).magnitude.ToString("0")).Append(" from home, ")
                  .Append(dp != null ? (n.pos - dp.pos).magnitude.ToString("0") : "-").Append(" from a Foundry, over ").Append(MechOverSeam(t, n.pos, 2f) ? 'y' : 'n')
                  .Append(" unsafe ").Append(SeamUnsafe(t, n, dp) ? 'y' : 'n')
                  .Append(", the worker ").Append((n.pos - u.pos).magnitude.ToString("0")).Append(" m from it");
            }
            else sb.Append("; no seam");
            sb.Append("; cleared ").Append((time - u.guildClearedAt).ToString("0")).Append(" s ago, fled spots ").Append(guildFled[t].Count);
            return sb.ToString();
        }

        /// <summary>A walk inside the main base: its start within `GuildMechHome` + 5 of the side's start (a home seam is
        /// worked from up to ~4.4 m off), its end within `GuildMechHome`. Its loads go in, as home seams are worked.</summary>
        bool AtHome(int team, Vector2 a, Vector2 b)
        {
            Vector2 home = map.StartPos(team);
            float ha = GuildMechHome + 5f;
            return (a - home).sqrMagnitude < ha * ha && (b - home).sqrMagnitude < GuildMechHome * GuildMechHome;
        }

        /// <summary>A point a worker off its work keeps away from (within `GuildMechKeep` of their Mech's last spot, seen in
        /// the linger).</summary>
        bool OffWorkNearMech(int team, Vector2 p) => !LegacyGuildMech && MechDanger(team, p, GuildMechKeep - GuildMechReach, GuildMechLinger);

        /// <summary>`GuildMechOutlying` for a point over `GuildMechHome` from the side's start, else 0.</summary>
        float OutlyingMargin(int team, Vector2 p) => (p - map.StartPos(team)).sqrMagnitude > GuildMechHome * GuildMechHome ? GuildMechOutlying : 0f;

        /// <summary>A seam their Mech drove a worker off (see `GuildMechBack`); kept apart by 15 m, the newest 8.</summary>
        void NoteFled(int team, Vector2 p)
        {
            var L = guildFled[team];
            for (int i = 0; i < L.Count; i++) if ((L[i] - p).sqrMagnitude < 15f * 15f) return;
            if (L.Count >= 8) L.RemoveAt(0);
            L.Add(p);
        }

        /// <summary>The walk a-b takes a worker nearer their Mech's last spot (within the linger) than it stands at a, inside
        /// its reach: refused (the Commander's `WayBlocked`). Straight away or round it is allowed.</summary>
        bool WayNearsMech(int team, Vector2 a, Vector2 b)
        {
            if (LegacyGuildMech || time - MechLastSeen(team) >= GuildMechLinger) return false;
            // Within the main base a load still goes in (as home seams are worked): stood off there, the base starved.
            if (AtHome(team, a, b)) return false;
            for (int k = 0, i = team; k < foesOf[team].Length; k++, i += MaxSides)
            {
                if (time - guildMechSeen[i] >= GuildMechLinger) continue;
                Vector2 m = guildMechAt[i];
                float way = DistToSegment(m, a, b);
                if (way < GuildMechKeep && way < (a - m).magnitude - 1f) return true;
            }
            return false;
        }

        /// <summary>Its nearest finished Foundry to p (any distance), or null.</summary>
        public Unit NearestOwnFoundry(int team, Vector2 p)
        {
            Unit best = null;
            float bestD = float.MaxValue;
            foreach (var f in foundries)
            {
                if (f == null || f.dying || f.team != team || !f.Complete) continue;
                float d = (f.pos - p).sqrMagnitude;
                if (d < bestD) { bestD = d; best = f; }
            }
            return best;
        }

        /// <summary>A seam the guild will not work: it, its Foundry or the way between in a known gun's reach. Under a tower
        /// or bay over the side's main Foundry its lines are worked on at a loss (stood clear there, the army never grew and
        /// the base fell: the Commander's old rule), but never under their Mech.</summary>
        bool SeamUnsafe(int team, Unit n, Unit dropoff)
        {
            bool statics = !(guildCoreCovered[team] && dropoff != null && dropoff == guildCore[team]);
            if (GuildDanger(team, n.pos, 2f, statics) || MechOverSeam(team, n.pos, 2f)) return true;
            if (dropoff == null) return false;
            return GuildDanger(team, dropoff.pos, 0f, statics) || WayInDanger(team, n.pos, dropoff.pos, statics);
        }

        static int LoadOf(Unit n, int team) => n.guildLoad[team];
        static void AddLoad(Unit n, int team, int k)
        {
            if (n == null || n.Type != UnitType.Ore) return;
            n.guildLoad[team] = Mathf.Max(0, n.guildLoad[team] + k);
        }

        /// <summary>The seam a guild worker works next: on a line of its side (within `GuildLineReach` of a finished Foundry),
        /// safe by what its side knows, reachable, scored by the walk there and back and how many already work it (spreads
        /// a line, and sends hands to a new line once the old one is crowded); the seam it has is kept unless another is
        /// clearly better. None on a line: the nearest safe ore within `NextOreReach` not by a structure of theirs it has
        /// seen. <paramref name="homeward"/> (their Mech drives it, `MechDrives`): scored by the seam's distance from the
        /// side's start instead of the worker's, and never by a walk that takes it nearer the Mech (`WayNearsMech`).
        /// Keeps the per-seam counts current for the pass.</summary>
        public Unit GuildOre(Unit u, Unit keep = null, bool homeward = false)
        {
            int team = u.team;
            Vector2 home = map.StartPos(team);
            Unit best = null;
            float bestScore = float.MaxValue, keepScore = float.MaxValue;
            for (int pass = 0; pass < 2 && best == null; pass++)
                foreach (var n in OreNodes)
                {
                    if (n == null || n.dying || n.oreLeft <= 0) continue;
                    var dp = NearestOwnFoundry(team, n.pos);
                    float toDp = dp != null ? (dp.pos - n.pos).magnitude : float.MaxValue;
                    float dU = (n.pos - u.pos).magnitude;
                    if (pass == 0 ? toDp > GuildLineReach : dU > NextOreReach) continue;
                    if (SeamUnsafe(team, n, pass == 0 ? dp : null)) continue;
                    if (pass == 1 && NearTheirStructure(team, n.pos, 25f)) continue;
                    if (SeamUnderPlan(team, n, u)) continue;
                    if (WayNearsMech(team, u.pos, n.pos)) continue;   // at every pick, or a walk it turns comes straight back
                    int load = LoadOf(n, team) - (u.harvestNode == n ? 1 : 0);
                    float score = (homeward ? (n.pos - home).magnitude : dU) + (pass == 0 ? toDp : 0f) + 6f * load + 25f * Mathf.Max(0, load - 2);
                    // Kept only if still reachable: a seam pocketed since (a structure, a NavMesh rebuild) was kept for good.
                    if (n == keep && Reaches(u, n.pos)) keepScore = score;
                    if (score >= bestScore) continue;
                    if (!Reaches(u, n.pos)) continue;
                    bestScore = score;
                    best = n;
                }
            // A seam it already works stays its own unless another is clearly better (no swapping on every load).
            if (keep != null && keep != best && keepScore < float.MaxValue && keepScore <= bestScore + 10f) best = keep;
            if (best != u.harvestNode) { AddLoad(u.harvestNode, team, -1); AddLoad(best, team, 1); }
            return best;
        }

        /// <summary>A finished enemy structure its side has seen (Sees) within r of p.</summary>
        bool NearTheirStructure(int team, Vector2 p, float r)
        {
            CellRange(p, r, out int x0, out int x1, out int z0, out int z1);
            for (int z = z0; z <= z1; z++)
                for (int x = x0; x <= x1; x++)
                    for (int i = gridHead[z * GRID + x]; i >= 0; i = gridNext[i])
                    {
                        var o = i < units.Count ? units[i] : null;
                        if (o == null || o.dying || !o.def.building || !AtWar(team, o.team) || o.Spared) continue;
                        if ((o.pos - p).sqrMagnitude < r * r && Sees(team, o)) return true;
                    }
            return false;
        }

        /// <summary>The guild's pass, twice a second: what each side knows of the guns by its lines, the seams' counts,
        /// then plans and half-built sites given Diggers.</summary>
        void TickGuild()
        {
            if (LegacyGuild || time < guildNext) return;
            guildNext = time + 0.5f;
            foreach (var n in OreNodes) if (n != null) n.guildLoad = default;
            foreach (var u in units)
            {
                if (u == null || u.dying || !IsSide(u.team)) continue;
                if (u.def.harvester && !u.deserted && Unit.Live(u.harvestNode) && u.order != Order.Build) AddLoad(u.harvestNode, u.team, 1);
                // What each side knows of its foes' guns: towers and bays seen, finished; their Mechs seen.
                bool gun = u.def.building && u.Complete && (u.Type == UnitType.Sentinel || u.Type == UnitType.MechBay) && u.def.range > 0f;
                if (u.deserted || (u.mech == null && !gun)) continue;
                foreach (int foe in foesOf[u.team])
                {
                    if (!AtWar(foe, u.team) || !Sees(foe, u)) continue;
                    if (u.mech != null)
                    {
                        int at = foe + MaxSides * System.Array.IndexOf(foesOf[foe], u.team);
                        guildMechAt[at] = u.pos;
                        guildMechSeen[at] = time;
                    }
                    else NoteGun(foe, u);
                }
            }
            for (int t = 0; t < sideCount; t++)
            {
                if (time - MechLastSeen(t) >= GuildMechBack) guildFled[t].Clear();
                // A gun it saw is believed there until its side sees the spot without it, or makes a truce with its owner.
                var L = guildGuns[t];
                for (int i = L.Count - 1; i >= 0; i--)
                    if ((!Unit.Live(L[i].u) && Visible(t, L[i].pos)) || !AtWar(t, L[i].u.team)) L.RemoveAt(i);
                guildCore[t] = NearestOwnFoundry(t, map.StartPos(t));
                guildCoreCovered[t] = false;
                if (guildCore[t] != null)
                    foreach (var g in L)
                        if ((guildCore[t].pos - g.pos).sqrMagnitude < g.reach * g.reach) { guildCoreCovered[t] = true; break; }
                ClaimPlans(t);
                TendSites(t);
            }
        }

        void NoteGun(int team, Unit u)
        {
            var L = guildGuns[team];
            for (int i = 0; i < L.Count; i++) if (L[i].u == u) return;
            L.Add(new GuildGun { u = u, pos = u.pos, reach = u.def.range + 5f });
        }

        int freeDiggers, idleDiggers;

        /// <summary>A Digger free to take a plan or a site: at work on ore or idle, not running, not just cleared from a gun,
        /// not standing in danger, with a way there that passes no gun (<paramref name="staticGuns"/> false: their Mech's
        /// only, for a half-built site under a tower by its base).</summary>
        Unit FreeDigger(int team, Vector2 at, bool staticGuns = true)
        {
            Unit best = null;
            float bestD = float.MaxValue;
            foreach (var d in units)
            {
                if (!FreeHand(d, team)) continue;
                float dd = (d.pos - at).sqrMagnitude;
                if (dd >= bestD) continue;
                // At a main Foundry a tower covers its Diggers mine on at a loss (SeamUnsafe): one may walk off to a plan.
                bool statics = staticGuns && !AtCoveredCore(team, d.pos);
                if (GuildDanger(team, d.pos, 0f, statics) || WayInDanger(team, d.pos, at, statics) || !Reaches(d, at)) continue;
                bestD = dd;
                best = d;
            }
            return best;
        }

        /// <summary>By its side's main Foundry (its lines' reach) while a known tower or bay covers that Foundry.</summary>
        bool AtCoveredCore(int team, Vector2 p)
        {
            var c = guildCore[team];
            if (!guildCoreCovered[team] || c == null) return false;
            float r = GuildLineReach + 10f;
            return (p - c.pos).sqrMagnitude < r * r;
        }

        bool FreeHand(Unit d, int team) =>
            d != null && !d.dying && d.team == team && d.Type == UnitType.Worker && d.Complete && !d.deserted && !d.wounded &&
            d.aiding == null && d.plan == null && d.mech == null &&
            (d.order == Order.Idle || d.order == Order.Harvest || d.order == Order.Return || d.order == Order.Move) &&
            !d.WorkerRunning && time - d.guildClearedAt > 8f;

        void CountHands(int team)
        {
            freeDiggers = idleDiggers = 0;
            foreach (var d in units)
                if (FreeHand(d, team)) { freeDiggers++; if (d.order == Order.Idle) idleDiggers++; }
        }

        /// <summary>Two Diggers on a big site only while hands are spare: one idle, or six free.</summary>
        int HandsFor(UnitType t) => BigSite(t) && (idleDiggers > 0 || freeDiggers >= 6) ? 2 : 1;

        void ClaimPlans(int team)
        {
            CountHands(team);
            foreach (var p in Plans)
            {
                if (p.team != team) continue;
                for (int i = p.claimers.Count - 1; i >= 0; i--)   // no lambda: this pass runs twice a second
                {
                    var c = p.claimers[i];
                    if (!Unit.Live(c) || c.plan != p || c.deserted || c.wounded || c.order != Order.Build)
                    {
                        // Moved off its errand (the house turning a side out): no longer its plan.
                        if (Unit.Live(c) && c.plan == p) c.plan = null;
                        p.claimers.RemoveAt(i);
                    }
                }
                if (p.claimers.Count == 0) p.blockedSince = -1f;   // a new Digger's wait starts afresh
                else if (time - p.claimedAt > PlanClaimFor)
                {
                    // Claimed this long and not raised: its Digger is stuck on the way or blocked. Let go; another may take it
                    // after the rest.
                    GuildGaveUp++;
                    p.blockedSince = -1f;
                    p.restUntil = time + PlanRest;
                    ReleaseClaimers(p);
                }
                if (time < p.restUntil) continue;
                // A plan a gun of theirs covers is waited out, not walked into (the user's card).
                if (GuildDanger(team, p.pos, PlanDangerMargin))
                {
                    SayWhy(team, WhyCause.PlanUnderGun, p.pos, null, p.type);
                    continue;
                }
                int want = HandsFor(p.type);
                while (p.claimers.Count < want)
                {
                    var d = FreeDigger(team, p.pos);
                    if (d == null) break;
                    AddLoad(d.harvestNode, team, -1);
                    d.plan = p;
                    d.order = Order.Build;
                    d.buildTarget = null;
                    d.target = null;
                    d.MoveTo(NearestReachable(d, p.pos));
                    if (p.claimers.Count == 0) p.claimedAt = time;
                    p.claimers.Add(d);
                    GuildClaims++;
                    freeDiggers--;
                    if (idleDiggers > 0) idleDiggers--;
                }
            }
        }

        /// <summary>A site of its side going up with fewer Diggers than it wants (its Digger killed, run off or never come)
        /// gets the nearest free one: the Commander's step 1a, now the guild's, both sides alike.</summary>
        void TendSites(int team)
        {
            foreach (var s in units)
            {
                if (s == null || s.dying || s.team != team || !s.def.building || s.Complete) continue;
                int have = 0;
                foreach (var h in units)
                    if (h != null && !h.dying && h.team == team && h.Type == UnitType.Worker && h.order == Order.Build && h.buildTarget == s) have++;
                if (have >= HandsFor(s.Type)) continue;
                // Not into their Mech's reach or where it was seen these 30 s (a site under a tower is the side's to judge:
                // under one by its base it may be all there is, so a tower does not stop the tending).
                if (MechDanger(team, s.pos, PlanDangerMargin, GuildMechLinger)) continue;
                var d = FreeDigger(team, s.pos, false);
                if (d == null) continue;
                AddLoad(d.harvestNode, team, -1);
                d.order = Order.Build;
                d.buildTarget = s;
                d.target = null;
                d.MoveTo(s.pos);
                GuildClaims++;
                freeDiggers--;
                if (idleDiggers > 0) idleDiggers--;
            }
        }

        // ------------------------------------------------------------ one worker's judgement
        /// <summary>A guild worker's own look, every 1.5 s (Unit.Tick; not while it runs from a gun): off a plan or site their
        /// Mech covers, off a seam a known gun covers (to a safe one, else clear of the guns), idle to work, a load home.</summary>
        public void GuildJudge(Unit u)
        {
            int team = u.team;
            if (!IsSide(team)) return;
            switch (u.order)
            {
                case Order.Build:
                {
                    // On its way to a plan a gun now covers: left for later (claimed again once it is quiet). At a site:
                    // only their Mech takes it off (under a tower by its base the site may be all there is).
                    if (u.plan != null)
                    {
                        if (!Plans.Contains(u.plan)) { u.plan = null; u.order = Order.Idle; break; }
                        if (GuildDanger(team, u.plan.pos, PlanDangerMargin))
                        {
                            u.plan.claimers.Remove(u);
                            u.plan = null;
                            u.order = Order.Idle;
                            u.Halt();
                            GuildClear(u);
                        }
                    }
                    else if (Unit.Live(u.buildTarget) && MechDanger(team, u.buildTarget.pos, 0f, GuildMechGun))
                    {
                        u.buildTarget = null;
                        u.order = Order.Idle;
                        u.Halt();
                        GuildClear(u);
                    }
                    break;
                }
                case Order.Harvest:
                case Order.Return:
                {
                    // A load with no Foundry left waits where it stands (Unit.UpdateHarvest): never in a known gun's reach.
                    // With the Foundry fallen under a gun its Diggers stood by the ruin until shot (BayEdgeCases case 0: 6 of
                    // its 13 lost so, none walked clear; only the seam was judged).
                    if (u.order == Order.Return && !LegacyGuildMech && NearestDropoff(u) == null && GuildDanger(team, u.pos))
                    { u.Halt(); GuildClear(u); break; }
                    // A load walking in to a Foundry their Mech covers (Return takes the nearest) is turned away first.
                    if (u.order == Order.Return && !LegacyGuildMech && LoadPastMech(u)) break;
                    var n = u.harvestNode;
                    if (!Unit.Live(n) || n.oreLeft <= 0) break;   // its own rules find the next (UpdateHarvest)
                    var dp = NearestOwnFoundry(team, n.pos);
                    bool underPlan = SeamUnderPlan(team, n, u);
                    // A walk to its seam is judged too: one that would take it nearer their Mech is turned (picked at
                    // a Foundry out of the Mech's 80 m, it went straight past it).
                    bool walkNears = !LegacyGuildMech && u.order == Order.Harvest && (u.pos - n.pos).sqrMagnitude > 9f * 9f && WayNearsMech(team, u.pos, n.pos);
                    if (!underPlan && !walkNears && !SeamUnsafe(team, n, dp)) break;
                    // Noted only for an outlying seam their Mech, seen within 4 s, put in its ring (not one left for a tower or a plan).
                    if (!LegacyGuildMech && OutlyingMargin(team, n.pos) > 0f && MechDanger(team, n.pos, 2f + GuildMechOutlying, GuildMechGun)) NoteFled(team, n.pos);
                    var safe = GuildOre(u, null, MechDrives(team, u.pos));
                    if (underPlan && !walkNears && safe == null) break;   // nothing else to work: kept on (the give-up after 20 s frees the plan)
                    if (safe != null && safe != n)
                    {
                        u.harvestNode = safe;
                        if (u.order == Order.Harvest) u.MoveToOre(safe);
                        else if (!LegacyGuildMech) LoadPastMech(u);
                        if (!underPlan) GuildMoved++;
                    }
                    else if (safe == null)
                    {
                        // Nowhere safe to work: a load is brought in if the way home is clear, else it stands clear of the guns.
                        // (GuildOre has already taken it off the seam's count.)
                        u.harvestNode = null;
                        var home = NearestOwnFoundry(team, u.pos);
                        if (u.carrying > 0 && home != null && !GuildDanger(team, home.pos) && !WayInDanger(team, u.pos, home.pos, true) &&
                            !WayNearsMech(team, u.pos, home.pos))
                        { u.order = Order.Return; u.MoveTo(home.pos); }
                        else { u.order = Order.Idle; if (!LegacyGuildMech) u.Halt(); GuildClear(u); }   // halted: Idle alone left a turned walk going
                    }
                    break;
                }
                case Order.Idle:
                {
                    var home = NearestOwnFoundry(team, u.pos);
                    // Beside the main Foundry a tower covers (FoundryClearOfMech walks a full load there: mined on at a loss)
                    // the load goes in, the towers not counted on the way (their Mech still is); the way-in test refused it, and
                    // the Digger stood there for good (GuildTrials.Loads A). Radius + 8: WalkToFoundry aims at radius + 3 and a
                    // Move ends within 4 m of its goal (a queue of loads stops behind the first). Only this case was kept narrow
                    // after broader ones read worse in Macro x5 (15 of 30 against 19 of 25; likely noise: Macro may never cover
                    // a main Foundry).
                    bool besideCore = !LegacyGuildMech && u.carrying >= u.def.carry && home != null && guildCoreCovered[team] &&
                                      home == guildCore[team] && (u.pos - home.pos).sqrMagnitude < (home.def.radius + 8f) * (home.def.radius + 8f);
                    if (u.carrying > 0 && home != null && !WayInDanger(team, u.pos, home.pos, !besideCore) && !WayNearsMech(team, u.pos, home.pos) &&
                        (LegacyGuildMech || !MechDanger(team, home.pos, 0f, GuildMechLinger)))
                    {
                        u.order = Order.Return;
                        u.MoveTo(home.pos);
                        break;
                    }
                    // A full load is not sent to a seam (it turns straight back to Return, to the Foundry just refused): it
                    // is walked to a Foundry clear of the guns and their Mech, else it waits.
                    bool full = !LegacyGuildMech && u.carrying >= u.def.carry;
                    if (full)
                    {
                        var clear = FoundryClearOfMech(u);
                        if (clear != null) { WalkToFoundry(u, clear); break; }
                    }
                    var n = full ? null : GuildOre(u, null, MechDrives(team, u.pos));
                    if (n != null)
                    {
                        u.order = Order.Harvest;
                        u.harvestNode = n;
                        u.MoveToOre(n);
                        break;
                    }
                    // Nothing to work: it waits out of danger, by its Foundry rather than out on a dead line.
                    if (GuildDanger(team, u.pos) || OffWorkNearMech(team, u.pos)) GuildClear(u);
                    else if (home != null && u.Dist(home) > 18f && !GuildDanger(team, home.pos) && time - u.guildClearedAt > 20f)
                    {
                        Vector2 to = NearestReachable(u, home.pos + (u.pos - home.pos).normalized * (home.def.radius + 5f));
                        if (PlanNear(team, to, u.def.radius) || WayNearsMech(team, u.pos, to) || OffWorkNearMech(team, to)) break;   // not onto a pegged site, nor past or near their Mech
                        u.order = Order.Move;
                        u.orderPos = to;
                        if (!LegacyGuildMech) u.target = null;   // a Move ends by arrival only with no target
                        u.MoveTo(to);
                        u.guildClearedAt = time;
                    }
                    break;
                }
                case Order.Move:
                    // A walk (its own clearing, a nudge off a footprint, the sanctuary's turn-out) ends by arrival (Unit.Tick);
                    // one that never ends is let go after 25 s, timed from the first look at that destination.
                    if ((u.orderPos - u.guildWalkTo).sqrMagnitude > 0.01f) { u.guildWalkTo = u.orderPos; u.guildWalkFrom = time; }
                    else if (time - u.guildWalkFrom > 25f) u.order = Order.Idle;
                    // Walking to a spot their Mech, in sight now, has come within reach of: cleared afresh, further off.
                    else if (!LegacyGuildMech && OffWorkNearMech(team, u.orderPos) && MechDanger(team, u.pos, GuildMechKeep - GuildMechReach, GuildMechGun) &&
                             !AtHome(team, u.pos, u.orderPos)) GuildClear(u);
                    break;
                default:
                    // Hold, Attack, AttackMove: never the guild's (an order from before the rule): back to its own work.
                    u.order = Order.Idle;
                    u.target = null;
                    break;
            }
        }

        /// <summary>A load walking in (Return takes the nearest Foundry) to one their Mech's last spot covers: with room,
        /// topped up at its own seam if that is safe; else walked to the nearest Foundry clear of the guns and their Mech;
        /// none: it stands clear with the load (Idle, judged again). True when it changed the order.</summary>
        bool LoadPastMech(Unit u)
        {
            int team = u.team;
            var inTo = NearestDropoff(u);
            if (inTo == null || !(MechDanger(team, inTo.pos, 0f, GuildMechLinger) || WayNearsMech(team, u.pos, inTo.pos))) return false;
            var n = u.harvestNode;
            if (u.carrying < u.def.carry && Unit.Live(n) && n.oreLeft > 0 && !SeamUnsafe(team, n, NearestOwnFoundry(team, n.pos)) && !WayNearsMech(team, u.pos, n.pos))
            {
                u.order = Order.Harvest;
                u.MoveToOre(n);
                return true;
            }
            var f = FoundryClearOfMech(u);
            if (f != null) { WalkToFoundry(u, f); return true; }
            u.order = Order.Idle;
            u.Halt();
            GuildClear(u);
            return true;
        }

        /// <summary>Its side's nearest finished Foundry that no known gun covers (the main one under a tower counts, as for
        /// seams), by a way past no gun and never nearer their Mech; null if none.</summary>
        Unit FoundryClearOfMech(Unit u)
        {
            int team = u.team;
            Unit best = null;
            float bestD = float.MaxValue;
            foreach (var f in foundries)
            {
                if (f == null || f.dying || f.team != team || !f.Complete) continue;
                float d = (f.pos - u.pos).sqrMagnitude;
                if (d >= bestD) continue;
                bool statics = !(guildCoreCovered[team] && f == guildCore[team]);
                // Not the 60 m keep ring here: a Foundry in it skipped for the 30 s linger left full loads standing at their
                // seams with nowhere to go (Macro probe 2026-12-09: 34 lost to their Mech, 12 of them so; skipped only while
                // it was in sight, 19). A walk in to one it is then seen near is cleared from the next judge, only with it
                // seen in the last 4 s, the worker within the keep and not inside the main base (the Move case).
                if (GuildDanger(team, f.pos, 0f, statics) || WayInDanger(team, u.pos, f.pos, statics) || WayNearsMech(team, u.pos, f.pos)) continue;
                bestD = d;
                best = f;
            }
            return best;
        }

        /// <summary>A walk to beside a Foundry; on arrival it is Idle and brings its load in there (the nearest).</summary>
        void WalkToFoundry(Unit u, Unit f)
        {
            Vector2 to = NearestReachable(u, f.pos + (u.pos - f.pos).normalized * (f.def.radius + 3f));
            u.order = Order.Move;
            u.orderPos = to;
            u.target = null;   // a Move ends by arrival only with no target (an armed Prospector kept one)
            u.MoveTo(to);
        }

        /// <summary>Walks a worker out of every known gun's reach: to its nearest Foundry no gun covers, else straight away
        /// from the danger, else 60 or 120 degrees round (straight away from a Mech between its Foundry and its ore ran into
        /// the corner, still in reach); none found: it stays (judged again in 1.5 s).</summary>
        void GuildClear(Unit u)
        {
            int team = u.team;
            if (!GuildDanger(team, u.pos) && !OffWorkNearMech(team, u.pos)) return;
            Vector2 to = default;
            bool clear = false;
            Unit safeHome = null;
            float bestD = float.MaxValue;
            foreach (var f in foundries)
            {
                if (f == null || f.dying || f.team != team || !f.Complete || GuildDanger(team, f.pos) || OffWorkNearMech(team, f.pos)) continue;
                float d = (f.pos - u.pos).sqrMagnitude;
                if (d < bestD && !WayInDanger(team, u.pos, f.pos, false) && !WayNearsMech(team, u.pos, f.pos)) { bestD = d; safeHome = f; }
            }
            // A spot merely out of every gun's reach (inside the keep ring) is kept as a fallback for a worker in reach:
            // stranded there, it stayed under the guns where the old rule walked it out.
            Vector2 outOfReach = default;
            bool haveOut = false;
            if (safeHome != null)
            {
                to = NearestReachable(u, safeHome.pos + (u.pos - safeHome.pos).normalized * (safeHome.def.radius + 4f));
                clear = !GuildDanger(team, to) && !OffWorkNearMech(team, to);
                if (!clear && !GuildDanger(team, to)) { outOfReach = to; haveOut = true; }
            }
            if (!clear)
            {
                Vector2 g = NearestDanger(team, u.pos, out float reach);
                Vector2 dv = u.pos - g;
                Vector2 dir = dv.sqrMagnitude > 0.01f ? dv.normalized : Vector2.right;
                for (int k = 0; k < 5 && !clear; k++)
                {
                    float ang = (k == 0 ? 0f : ((k & 1) == 1 ? 1f : -1f) * ((k + 1) / 2) * 60f) * Mathf.Deg2Rad;
                    var v = new Vector2(dir.x * Mathf.Cos(ang) - dir.y * Mathf.Sin(ang), dir.x * Mathf.Sin(ang) + dir.y * Mathf.Cos(ang));
                    to = NearestReachable(u, g + v * (reach + 6f));
                    clear = !GuildDanger(team, to) && !OffWorkNearMech(team, to);
                    if (!clear && !haveOut && !GuildDanger(team, to)) { outOfReach = to; haveOut = true; }
                }
            }
            if (!clear && haveOut && GuildDanger(team, u.pos)) { to = outOfReach; clear = true; }
            if (!clear) return;
            u.order = Order.Move;
            u.orderPos = to;
            u.target = null;
            u.MoveTo(to);
            u.guildClearedAt = time;
            GuildCleared++;
        }

        Vector2 NearestDanger(int team, Vector2 p, out float reach)
        {
            Vector2 best = p;
            reach = 0f;
            float bestD = float.MaxValue;
            foreach (var g in guildGuns[team])
            {
                float d = (g.pos - p).sqrMagnitude;
                if (d < g.reach * g.reach && d < bestD) { bestD = d; best = g.pos; reach = g.reach; }
            }
            for (int k = 0, i = team; k < foesOf[team].Length; k++, i += MaxSides)
            {
                if (time - guildMechSeen[i] >= GuildMechLinger) continue;
                float r = LegacyGuildMech ? GuildMechReach : GuildMechKeep;
                float d = (guildMechAt[i] - p).sqrMagnitude;
                if (d < r * r && d < bestD) { bestD = d; best = guildMechAt[i]; reach = r; }
            }
            return best;
        }
    }
}
