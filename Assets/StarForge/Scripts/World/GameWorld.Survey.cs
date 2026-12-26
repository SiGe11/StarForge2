// GameWorld.Survey.cs -- research (backlog 34, docs/research-design.md): Surveyors read outcrops, a bearing each, and the
// Survey Post draws bearings and ore into sheets. Two steps, one of two each; the other is gone for the match.
// Watch: outcrops read see round them. Depth: they hold a fifth more. Gun: an enemy long gun that fires at the side shows.
// Stake: a man long in one place shoots truer. Every side reads and draws for itself; an ally shares only what is seen.
// A match with no Surveyor and no sheet draws no random number and changes nothing here. What a Surveyor does: Unit.Survey.
using System.Collections.Generic;
using UnityEngine;
using StarForge.Sim;

namespace StarForge.World
{
    public enum SurveySheet { Watch = 0, Depth, Gun, Stake, Count }

    public readonly struct SheetInfo
    {
        public readonly string name, blurb;
        /// <summary>0 or 1: the two of a step rule each other out.</summary>
        public readonly int step;
        public readonly int bearings, cost;
        public readonly float time;
        public readonly char hotkey;
        public SheetInfo(string name, int step, int bearings, int cost, float time, char hotkey, string blurb)
        { this.name = name; this.step = step; this.bearings = bearings; this.cost = cost; this.time = time; this.hotkey = hotkey; this.blurb = blurb; }
    }

    public sealed partial class GameWorld
    {
        public const int SurveyorsMax = 2;
        /// <summary>Seconds a Surveyor stands at an outcrop for its bearing; a mission may set its own (MatchRules.readTime).</summary>
        public const float SurveyReadTime = 15f;
        public float ReadTime => rules.readTime > 0f ? rules.readTime : SurveyReadTime;

        public const float WatchReach = 16f, WatchEye = 1.7f;
        public const float DepthShare = 0.2f;
        public const float GunShowsFor = 5f;
        /// <summary>A gun firing at a point and at nobody it knows of fires at the sides with a man this near the point.</summary>
        const float GunAtPoint = 10f;
        public const float StakeAfter = 15f, StakeSpread = 0.8f, StakeLeash = 0.6f;

        static readonly SheetInfo[] sheetInfo =
        {
            new SheetInfo("Watch Sheet", 0, 5, 100, 40f, 'T',
                "Every outcrop you have read keeps watch: it sees 16 m round it, as a man standing there would, until it is gone. Walls, ridges and smoke block it, and lying low hides from it."),
            new SheetInfo("Depth Sheet", 0, 5, 100, 40f, 'H',
                "Every outcrop you have read, now or later, holds a fifth more ore, for whoever digs it. An outcrop gives it once."),
            new SheetInfo("Gun Sheet", 1, 8, 175, 50f, 'G',
                "An enemy Marksman, Thumper, Gunner or Mauler that fires at your side shows for 5 s, wherever it stands. No other gun, no tower and no Mech."),
            new SheetInfo("Stake Sheet", 1, 8, 175, 50f, 'K',
                "A soldier who has stood 15 s in one place, not under fire, sets aiming stakes and shoots a fifth truer until he leaves it."),
        };
        public static SheetInfo SheetOf(SurveySheet s) => sheetInfo[(int)s];
        /// <summary>The other sheet of its step.</summary>
        public static SurveySheet OtherOf(SurveySheet s) => (SurveySheet)((int)s ^ 1);

        // Which sides have each sheet, a bit a side: what the hot paths ask first (0 in a match without research).
        readonly int[] sheetSides = new int[(int)SurveySheet.Count];
        /// <summary>The read outcrops of the sides with the Watch Sheet.</summary>
        readonly List<Unit> watching = new List<Unit>(64);
        float stakesNext;

        void BeginSurvey()
        {
            System.Array.Clear(sheetSides, 0, sheetSides.Length);
            watching.Clear();
            stakesNext = 0f;
            // A match begun again in the same world (trials) keeps its units and its Factions.
            foreach (var F in factions) F.bearings = F.bearingsTaken = F.sheetsDrawn = F.surveyOreSpent = 0;
            foreach (var u in units) if (u != null) u.ClearSurvey();
        }

        // ------------------------------------------------------------ bearings
        public static bool HasRead(int team, Unit node) => (node.readBy & (1 << team)) != 0;

        /// <summary>An outcrop this side could still read.</summary>
        public bool Unread(int team, Unit node) => node != null && !node.dying && node.Type == UnitType.Ore && node.oreLeft > 0 && !HasRead(team, node);

        /// <summary>A bearing: once an outcrop a side. It counts at once, wherever the post is, or without one.</summary>
        public bool TakeBearing(int team, Unit node, Unit by = null)
        {
            if (!IsSide(team) || !Unread(team, node)) return false;
            node.readBy |= 1 << team;
            var F = factions[team];
            F.bearings++;
            F.bearingsTaken++;
            if (HasSheet(team, SurveySheet.Depth)) Deepen(node);
            if (HasSheet(team, SurveySheet.Watch) && !watching.Contains(node)) watching.Add(node);
            Raise(new GameEvent { kind = GameEventKind.BearingTaken, unit = by, type = UnitType.Surveyor, team = team, pos = node.Ground, index = F.bearings });
            return true;
        }

        /// <summary>Nearer this side's start than any foe's: where its Surveyors go unasked.</summary>
        public bool OwnHalf(int team, Vector2 p) => (p - map.StartPos(team)).sqrMagnitude <= (p - FoeStart(team, p)).sqrMagnitude;

        /// <summary>The outcrop a Surveyor goes to by himself: the nearest unread one on his own half that no other of his side
        /// is reading, clear of the guns his side has seen, by a clear way he can walk. Null if none.</summary>
        public Unit NextToRead(Unit s)
        {
            Unit best = null;
            float bestD = float.MaxValue;
            foreach (var n in OreNodes)
            {
                if (!Unread(s.team, n)) continue;
                float d = (n.pos - s.pos).sqrMagnitude;
                if (d >= bestD || !OwnHalf(s.team, n.pos) || !MayRead(s, n)) continue;
                bestD = d;
                best = n;
            }
            return best;
        }

        bool MayRead(Unit s, Unit n) =>
            !s.Shuns(n) && !ReadByAnother(s, n) && !GuildDanger(s.team, n.pos, 2f) && !WayInDanger(s.team, s.pos, n.pos, true) && Reaches(s, n.pos);

        /// <summary>The next of the seam he was sent to: he reads it out before he goes home.</summary>
        public Unit NextOfSeam(Unit s, Vector2 at)
        {
            Unit best = null;
            float bestD = SeamReach * SeamReach;
            foreach (var n in OreNodes)
            {
                float d = (n.pos - at).sqrMagnitude;
                if (d >= bestD || !Unread(s.team, n) || !MayRead(s, n)) continue;
                bestD = d;
                best = n;
            }
            return best;
        }
        internal const float SeamReach = 12f;

        bool ReadByAnother(Unit s, Unit n)
        {
            foreach (var o in units)
                if (o != null && o != s && !o.dying && o.team == s.team && o.Type == UnitType.Surveyor && o.order == Order.Survey && o.surveyNode == n) return true;
            return false;
        }

        /// <summary>Sends Surveyors to read an outcrop, anywhere on the map (the player's right-click). One reads it; the others
        /// take the rest of its seam.</summary>
        public void CmdSurvey(IReadOnlyList<Unit> sel, Unit node)
        {
            if (!Unit.Live(node) || node.Type != UnitType.Ore) return;
            List<Unit> idle = null;
            foreach (var u in sel)
            {
                if (!Unit.Live(u) || u.Type != UnitType.Surveyor || !u.TakesOrders) continue;
                var n = Unread(u.team, node) && !ReadByAnother(u, node) ? node : NextOfSeam(u, node.pos);
                if (n != null) u.OrderSurvey(n, true);
                else (idle ??= new List<Unit>()).Add(u);
            }
            if (idle == null) return;
            if (!Unread(idle[0].team, node)) Refuse(idle[0].team, "We have a bearing on that outcrop already");
            CmdMove(idle, node.pos, false);
        }

        /// <summary>Living and on order; one struck down counts till he is mended or dead.</summary>
        public int SurveyorsOf(int team)
        {
            int n = 0;
            foreach (var u in units)
            {
                if (u == null || u.dying || u.team != team) continue;
                if (u.Type == UnitType.Surveyor) n++;
                if (u.Type == UnitType.SurveyPost) foreach (var q in u.queue) if (q == UnitType.Surveyor) n++;
            }
            return n;
        }

        // ------------------------------------------------------------ the post and its sheets
        /// <summary>Survey Posts standing, going up or pegged out: one at a time.</summary>
        public int PostsOf(int team)
        {
            int n = 0;
            foreach (var u in units) if (u != null && !u.dying && u.team == team && u.Type == UnitType.SurveyPost) n++;
            return n + PlansOf(team, UnitType.SurveyPost);
        }
        public const string OnePost = "One Survey Post at a time";

        public bool HasSheet(int team, SurveySheet s) => (sheetSides[(int)s] & (1 << team)) != 0;

        /// <summary>Not to be drawn by this side in this match (SideRules.Sheets), as TechBarred is for a type.</summary>
        public bool SheetBarred(int team, SurveySheet s) => rules.Bars(team, s);

        /// <summary>The other sheet of its step was drawn: this one is gone for the match.</summary>
        public bool SheetGone(int team, SurveySheet s) => HasSheet(team, OtherOf(s));

        /// <summary>Whether a step may be drawn: the first always, the second once the first is done (or barred whole).</summary>
        public bool StepOpen(int team, int step) => step == 0 || HasSheet(team, SurveySheet.Watch) || HasSheet(team, SurveySheet.Depth)
            || (SheetBarred(team, SurveySheet.Watch) && SheetBarred(team, SurveySheet.Depth));

        /// <summary>Why this side cannot draw this sheet, its price aside (null: it may).</summary>
        public string SheetRefusal(int team, SurveySheet s)
        {
            if (SheetBarred(team, s)) return BarredHere;
            if (HasSheet(team, s)) return "That sheet is drawn";
            if (SheetGone(team, s)) return $"You drew the {SheetOf(OtherOf(s)).name} instead";
            return StepOpen(team, SheetOf(s).step) ? null : "Draw a sheet of the first step before it";
        }

        public bool CmdDrawSheet(Unit post, SurveySheet s)
        {
            if (!Unit.Live(post) || post.Type != UnitType.SurveyPost || !post.Complete || !IsSide(post.team)) return false;
            if (s < 0 || s >= SurveySheet.Count) return false;
            int team = post.team;
            string why = SheetRefusal(team, s);
            if (why != null) return Refuse(team, why);
            if (post.sheetDrawing >= 0) return Refuse(team, "The Survey Post is drawing another sheet");
            var F = factions[team];
            var info = SheetOf(s);
            if (F.bearings < info.bearings) return Refuse(team, $"Not enough bearings: {info.bearings} needed");
            if (F.ore < info.cost) return Refuse(team, "Not enough ore");
            F.bearings -= info.bearings;
            F.ore -= info.cost;
            F.surveyOreSpent += info.cost;
            post.sheetDrawing = (int)s;
            post.sheetLeft = post.sheetTotal = info.time;
            return true;
        }

        /// <summary>Called off: bearings and ore back. (The post lost while drawing: its price is lost.)</summary>
        public bool CmdCancelSheet(Unit post)
        {
            if (!Unit.Live(post) || post.sheetDrawing < 0 || !IsSide(post.team)) return false;
            var info = SheetOf((SurveySheet)post.sheetDrawing);
            var F = factions[post.team];
            F.bearings += info.bearings;
            F.ore += info.cost;
            F.surveyOreSpent -= info.cost;
            post.sheetDrawing = -1;
            post.sheetLeft = post.sheetTotal = 0f;
            return true;
        }

        /// <summary>From Unit.Tick, while the post draws.</summary>
        public void TickSheet(Unit post, float dt)
        {
            post.sheetLeft -= dt;
            if (post.sheetLeft > 0f) return;
            var s = (SurveySheet)post.sheetDrawing;
            post.sheetDrawing = -1;
            post.sheetLeft = post.sheetTotal = 0f;
            GiveSheet(post.team, s, post);
        }

        /// <summary>The sheet is the side's from now to the match's end.</summary>
        public void GiveSheet(int team, SurveySheet s, Unit post = null)
        {
            if (!IsSide(team) || HasSheet(team, s)) return;
            sheetSides[(int)s] |= 1 << team;
            factions[team].sheetsDrawn++;
            if (s == SurveySheet.Depth)
                foreach (var n in OreNodes) if (n != null && !n.dying && n.oreLeft > 0 && HasRead(team, n)) Deepen(n);
            if (s == SurveySheet.Watch)
                foreach (var n in OreNodes) if (n != null && !n.dying && HasRead(team, n) && !watching.Contains(n)) watching.Add(n);
            Raise(new GameEvent
            {
                kind = GameEventKind.SheetDrawn, unit = post, type = UnitType.SurveyPost, team = team, pos = post != null ? post.Ground : default,
                index = (int)s, text = $"{SheetOf(s).name} drawn"
            });
        }

        // ------------------------------------------------------------ Depth
        /// <summary>A fifth of what this field's outcrops hold fresh, once an outcrop, whoever's sheet it is.</summary>
        void Deepen(Unit n)
        {
            if (n.deepened) return;
            n.deepened = true;
            n.oreLeft += Mathf.RoundToInt(OreCapacity * DepthShare);
        }

        // ------------------------------------------------------------ Watch
        const int WatchSweepsPerPass = 4;

        bool WatchedBy(Unit n, int pact)
        {
            int sides = n.readBy & sheetSides[(int)SurveySheet.Watch];
            for (int t = 0; sides != 0; t++, sides >>= 1) if ((sides & 1) != 0 && pactOf[t] == pact) return true;
            return false;
        }

        float WatchEyeY(Unit n) => n.Ground.y + WatchEye;

        /// <summary>From UpdateSight, after the units: the ground a watching outcrop sees, for the sides that read it. A view is
        /// worked out when it begins to watch and then in turn, a few a pass (what stands round it changes seldom).</summary>
        void StampWatch()
        {
            int budget = WatchSweepsPerPass;
            for (int i = watching.Count - 1; i >= 0; i--)
            {
                var n = watching[i];
                if (n == null || n.dying || n.oreLeft <= 0) { watching.RemoveAt(i); continue; }
                if (n.viewCount < 0 || (budget > 0 && time - n.viewAt >= StructureViewLasts))
                {
                    budget--;
                    n.viewAt = time;
                    n.viewCount = Sight.Sweep(n.pos, WatchEyeY(n), WatchReach, ViewOverGround, n.def.radius, ref n.viewCells);
                }
                int sides = n.readBy & sheetSides[(int)SurveySheet.Watch];
                for (int t = 0; sides != 0; t++, sides >>= 1)
                {
                    if ((sides & 1) == 0) continue;
                    var visT = vis[t]; var exploredT = explored[t]; var seenT = lastSeen[t];
                    var cells = n.viewCells;
                    for (int k = 0; k < n.viewCount; k++) { int c = cells[k]; visT[c] = 1; exploredT[c] = 1; seenT[c] = time; }
                }
            }
        }

        /// <summary>Seen from an outcrop that keeps watch for this pact: posture, woods, walls and smoke hide him as from a man
        /// there, standing still does not (WatchReach is what it sees of a man upright).</summary>
        bool Watched(Unit e, float conceal, int pact)
        {
            if (e.def.bodyRadius > 0f && time - e.firedAt >= FiredShows && e.Velocity.sqrMagnitude < 0.25f) conceal /= StillHides;
            float reach = Mathf.Max(WatchReach * conceal + e.def.radius, SpotAlways);
            for (int i = 0; i < watching.Count; i++)
            {
                var n = watching[i];
                if (n == null || n.dying || (n.pos - e.pos).sqrMagnitude > reach * reach || !WatchedBy(n, pact)) continue;
                spotLines++;
                if (Sight.Clear(new Vector3(n.pos.x, WatchEyeY(n), n.pos.y), TopOf(e), n.def.radius)) return true;
            }
            return false;
        }

        // ------------------------------------------------------------ Gun
        public static bool OnGunSheet(UnitType t) =>
            t == UnitType.Marksman || t == UnitType.Thumper || t == UnitType.Gunner || t == UnitType.Mauler;

        /// <summary>From RevealShooter, before its early way out for a gun already seen: the sides with the sheet that he fires at
        /// know where he is for GunShowsFor. <paramref name="at"/> whom he fires at; null: the point <paramref name="spot"/>.</summary>
        void GunSheetShows(Unit s, Unit at, Vector2 spot)
        {
            int sides = sheetSides[(int)SurveySheet.Gun];
            for (int t = 0; sides != 0; t++, sides >>= 1)
            {
                if ((sides & 1) == 0 || !AtWar(t, s.team)) continue;
                if (at != null ? at.team != t : !AnyNear(t, spot, GunAtPoint)) continue;
                int pact = pactOf[t];
                s.ShowGun(pact, time + GunShowsFor);
                if (pact == PactOf(LocalSide)) s.visibleToPlayer = Sees(LocalSide, s);
            }
        }

        bool AnyNear(int team, Vector2 p, float r)
        {
            CellRange(p, r, out int x0, out int x1, out int z0, out int z1);
            for (int z = z0; z <= z1; z++)
                for (int x = x0; x <= x1; x++)
                    for (int i = gridHead[z * GRID + x]; i >= 0; i = gridNext[i])
                    {
                        var o = i < units.Count ? units[i] : null;
                        if (o != null && !o.dying && !o.deserted && o.team == team && (o.pos - p).sqrMagnitude < r * r) return true;
                    }
            return false;
        }

        // ------------------------------------------------------------ Stake
        /// <summary>Four times a second, only once a side has the sheet: how long each of its soldiers has kept his place.</summary>
        void TickSurvey()
        {
            int sides = sheetSides[(int)SurveySheet.Stake];
            if (sides == 0 || time < stakesNext) return;
            stakesNext = time + 0.25f;
            foreach (var u in units)
                if (u != null && !u.dying && IsSide(u.team) && (sides & (1 << u.team)) != 0 && u.def.bodyRadius > 0f && u.def.IsArmy) u.TickStake(time);
        }
    }
}
