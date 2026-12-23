// GameWorld.Sides.cs -- who is on the field and who fights whom (docs/alliances-design.md, section 2; backlog 32).
// `team` is a side, 0 to 3: side 0 the local player's, side 1 always at war with it. A pact is the sides fighting
// together, named by the lowest side in it, so in a 1 v 1 a pact and its side have one number. Neutrals (ore) are no side.
// Every question of friend or foe is asked here, never by `team ==`, `1 - team` or `team > 1`: `AtWar` for whom to shoot,
// `Allied` for whom to spare. `team == team` stays for what is a side's own (ore, supply, orders, the guild, capes).
using System;
using System.Collections.Generic;
using StarForge.Game;
using UnityEngine;

namespace StarForge.World
{
    /// <summary>One value for each side or pact, held in place: a unit carries several and an array apiece would be garbage.</summary>
    public struct PerSide<T>
    {
        T a, b, c, d;
        public T this[int i]
        {
            readonly get => i switch { 0 => a, 1 => b, 2 => c, _ => d };
            set
            {
                switch (i) { case 0: a = value; break; case 1: b = value; break; case 2: c = value; break; default: d = value; break; }
            }
        }
    }

    public sealed partial class GameWorld
    {
        public const int MaxSides = 4;
        /// <summary>The `team` of what belongs to nobody. Outside every side's number, and set when a unit enters the world
        /// (<see cref="SideFor"/>): the ore prefabs still carry the 2 they were built with.</summary>
        public const int Neutral = 9;
        /// <summary><see cref="winner"/> when no pact is left standing.</summary>
        public const int Draw = 8;

        /// <summary>The side of whoever is looking at this screen.</summary>
        public static int LocalSide => 0;

        int sideCount = 2;
        int[] pactOf = { 0, 1 };
        int[] pacts = { 0, 1 };
        int[][] foesOf = { new[] { 1 }, new[] { 0 } };
        int[][] alliesOf = { Array.Empty<int>(), Array.Empty<int>() };
        readonly int[] truceWith = new int[MaxSides];   // a bit for each side it has a truce with

        /// <summary>How many sides this match has, 2 to 4 (MatchRules).</summary>
        public int SideCount => sideCount;
        /// <summary>False for neutrals and for a side not in this match.</summary>
        public bool IsSide(int t) => (uint)t < (uint)sideCount;
        /// <summary>The number of the pact it fights in: the lowest side in it.</summary>
        public int PactOf(int side) => (uint)side < (uint)sideCount ? pactOf[side] : side;
        /// <summary>One side, or two of one pact.</summary>
        public bool Allied(int a, int b) => a == b || ((uint)a < (uint)sideCount && (uint)b < (uint)sideCount && pactOf[a] == pactOf[b]);
        /// <summary>Two sides of different pacts with no truce between them. The match's own truce (Night of the Quenching)
        /// and deserters are <see cref="Hostile"/>'s.</summary>
        public bool AtWar(int a, int b) =>
            (uint)a < (uint)sideCount && (uint)b < (uint)sideCount && pactOf[a] != pactOf[b] && (truceWith[a] >> b & 1) == 0;

        /// <summary>The match's pacts, by number. This array and the two below are shared: read only.</summary>
        public int[] Pacts => pacts;
        /// <summary>The sides of other pacts, in order, a truce or not; in a 1 v 1 the other side.</summary>
        public int[] Foes(int side) => (uint)side < (uint)sideCount ? foesOf[side] : Array.Empty<int>();
        /// <summary>The other sides of its pact; none in a 1 v 1.</summary>
        public int[] Allies(int side) => (uint)side < (uint)sideCount ? alliesOf[side] : Array.Empty<int>();

        /// <summary>A mission's truce between two sides (never within a pact): guns quiet and targets dropped at once. Each
        /// still sees only what its own pact sees. The rounds in the air land.</summary>
        public void SetTruce(int a, int b, bool on)
        {
            if (!IsSide(a) || !IsSide(b) || pactOf[a] == pactOf[b]) return;
            if (on) { truceWith[a] |= 1 << b; truceWith[b] |= 1 << a; }
            else { truceWith[a] &= ~(1 << b); truceWith[b] &= ~(1 << a); return; }
            foreach (var u in units)
                if (Unit.Live(u) && (u.team == a || u.team == b)) u.LetGoForTruce(u.team == a ? b : a);
        }

        /// <summary>Whose men these are (a selection is one side's); -1 for nobody left in it.</summary>
        static int SideOf(IReadOnlyList<Unit> sel)
        {
            for (int i = 0; i < sel.Count; i++) if (Unit.Live(sel[i])) return sel[i].team;
            return -1;
        }

        /// <summary>Its pact won the match.</summary>
        public bool Won(int side) => winner >= 0 && winner == PactOf(side);
        public bool Drawn => winner == Draw;

        /// <summary>Are these all this side's own to order? Asked where a staff's orders come in
        /// (Commander.Issue; the mouse selects its own side's men only), not in every Cmd*: an ally's men take none of ours.</summary>
        public bool Owns(int side, IReadOnlyList<Unit> sel)
        {
            for (int i = 0; i < sel.Count; i++)
                if (sel[i] != null && sel[i].team != side) return false;
            return true;
        }

        /// <summary>The nearest foe's start to a point: whom it faces. In a 1 v 1 the other side's.</summary>
        public Vector2 FoeStart(int side, Vector2 from)
        {
            var foes = Foes(side);
            Vector2 best = foes.Length > 0 ? map.StartPos(foes[0]) : from;
            for (int i = 1; i < foes.Length; i++)
            {
                Vector2 at = map.StartPos(foes[i]);
                if ((at - from).sqrMagnitude < (best - from).sqrMagnitude) best = at;
            }
            return best;
        }

        /// <summary>Whose kill a loss is. No hand behind it (ore, a wreck coming down, his wounds): in a 1 v 1 the other side's, as
        /// it always was; among several foes whoever of them hurt him last, or nobody's (-1).</summary>
        int KillerOf(Unit u, Unit source)
        {
            if (source != null && IsSide(source.team) && !Allied(source.team, u.team)) return source.team;
            var foes = foesOf[u.team];
            return foes.Length == 1 ? foes[0] : IsSide(u.hurtBy) ? u.hurtBy : -1;
        }

        // ------------------------------------------------------------ falling, and the end
        readonly int[] outsideNow = new int[MaxSides], insideNow = new int[MaxSides];
        readonly bool[] sideUp = { true, true, true, true };
        /// <summary>The pact that went down last: who a cheater's win goes to.</summary>
        int lastFallenPact = -1, reckoningFor = -1;

        /// <summary>No structure and no Digger left (or what its rules ask: SideStands). With an ally still standing its
        /// soldiers fight on and see for the pact.</summary>
        public bool Fallen(int side) => IsSide(side) && !sideUp[side];

        void ResetStanding()
        {
            for (int t = 0; t < MaxSides; t++) sideUp[t] = true;
            lastFallenPact = reckoningFor = -1;
        }

        /// <summary>The win check: over when one pact at most has a side standing.</summary>
        void CheckStanding()
        {
            Array.Clear(outsideNow, 0, MaxSides);
            Array.Clear(insideNow, 0, MaxSides);
            foreach (var u in units)
            {
                // A Digger gone over to the camp (only the cheat's reckoning takes one) builds no more.
                if (u.dying || !IsSide(u.team) || u.deserted) continue;
                if (Sanct != null) KeepTurnedOut(u);
                // A field hospital keeps no side alive: nobody may aim at it (GameWorld.Wounds).
                if (u.Spared) continue;
                // A structure or a Digger; for a side that came with no base (MatchRules), anyone still up.
                if (!u.def.building && !u.def.builder && (u.wounded || rules.Side(u.team).stands != SideStands.Anyone)) continue;
                // A Digger in the kept twin house's grounds counts apart: a side with nothing else is turned out.
                bool inside = Sanct != null && !u.def.building && Sanct.Contains(u.pos);
                (inside ? insideNow : outsideNow)[u.team]++;
            }
            int up = 0, last = -1;
            foreach (int p in pacts)
            {
                bool any = false, before = false;
                for (int t = p; t < sideCount; t++)
                {
                    if (pactOf[t] != p) continue;
                    // Where the mission says when it is over (Campaign/MissionRun), nothing that falls does.
                    bool stands = KeepsAlive(t, outsideNow[t], insideNow[t]) > 0 || rules.Side(t).stands == SideStands.Mission;
                    before |= sideUp[t];
                    sideUp[t] = stands;
                    any |= stands;
                }
                if (any) { up++; last = p; }
                else if (before) lastFallenPact = p;
            }
            if (Reckoning) { if (!sideUp[ReckoningTeam]) winner = reckoningFor; }   // BeginReckoning is given a side still up
            // The last structure and Digger of all that were left gone in the same moment is a draw: left at -1, the match
            // never ended.
            else if (up == 0) winner = Draw;
            else if (up == 1)
            {
                int cheat = CheaterIn(last);
                if (cheat < 0) { winner = last; return; }
                // Taken away: the win goes to the last foe pact that fell.
                reckoningFor = lastFallenPact >= 0 && lastFallenPact != last ? lastFallenPact : pactOf[foesOf[last][0]];
                BeginReckoning(cheat);
            }
        }

        /// <summary>Whom a pact's reckoning comes for: its first standing side that used the cheat, or, the cheater fallen
        /// already, its first side still up; -1 if nobody in it cheated.</summary>
        int CheaterIn(int pact)
        {
            int up = -1;
            bool cheated = false;
            for (int t = pact; t < sideCount; t++)
            {
                if (pactOf[t] != pact) continue;
                if (factions[t].cheater && sideUp[t]) return t;
                cheated |= factions[t].cheater;
                if (up < 0 && sideUp[t]) up = t;
            }
            return cheated ? up : -1;
        }

        /// <summary>A side gives the match up: it is over, and the win is a foe's, one still standing if there is one.</summary>
        public void GiveUp(int side)
        {
            var foes = Foes(side);
            if (foes.Length == 0) return;
            int to = foes[0];
            foreach (int f in foes) if (sideUp[f]) { to = f; break; }
            winner = pactOf[to];
        }

        /// <summary>The one place a unit's side is decided: a neutral kind is Neutral whatever its prefab or caller says.</summary>
        static int SideFor(StarForge.Sim.UnitDef def, int team) => def.neutral ? Neutral : team;

        // ------------------------------------------------------------ the match's start
        /// <summary>The sides and pacts of this match, and every table kept by side sized to them. First thing in BeginMatch:
        /// pacts never change afterwards, so nothing here changes shape during a match.</summary>
        void BeginSides()
        {
            sideCount = Mathf.Clamp(rules.SideCount, 2, MaxSides);
            Array.Clear(truceWith, 0, truceWith.Length);
            pactOf = new int[sideCount];
            for (int t = 0; t < sideCount; t++) pactOf[t] = t;
            for (int t = 0; t < sideCount; t++)
            {
                int with = rules.Side(t).pact;
                if (with < 0 || with >= sideCount) continue;
                int from = Mathf.Max(pactOf[t], pactOf[with]), to = Mathf.Min(pactOf[t], pactOf[with]);
                for (int k = 0; k < sideCount; k++) if (pactOf[k] == from) pactOf[k] = to;
            }
            if (pactOf[0] == pactOf[1])
            {
                Debug.LogError("MatchRules: sides 0 and 1 are always at war; every side stands alone");
                for (int t = 0; t < sideCount; t++) pactOf[t] = t;
            }
            var list = new List<int>();
            for (int t = 0; t < sideCount; t++) if (pactOf[t] == t) list.Add(t);
            pacts = list.ToArray();
            foesOf = new int[sideCount][];
            alliesOf = new int[sideCount][];
            for (int t = 0; t < sideCount; t++)
            {
                list.Clear();
                for (int k = 0; k < sideCount; k++) if (pactOf[k] != pactOf[t]) list.Add(k);
                foesOf[t] = list.ToArray();
                list.Clear();
                for (int k = 0; k < sideCount; k++) if (k != t && pactOf[k] == pactOf[t]) list.Add(k);
                alliesOf[t] = list.ToArray();
            }

            // Fewer sides than the match before starts in a fresh scene (the menu, a restart and the evaluation all load one).
            foreach (var u in units)
                if (Unit.Live(u) && !u.def.neutral && u.team >= sideCount) { Debug.LogError($"GameWorld: {u.Type} of side {u.team} is left from a match of more sides: load the scene again"); break; }
            // A side's own records: the two there always were are kept, as they were from match to match in one scene.
            int had = factions.Length;
            if (had != sideCount) Array.Resize(ref factions, sideCount);
            for (int t = had; t < sideCount; t++) factions[t] = new Faction { team = t };

            had = morale.Length;
            if (had != sideCount) Array.Resize(ref morale, sideCount);
            for (int t = had; t < sideCount; t++) morale[t] = new MoraleState();

            // Sight is a pact's: its sides share one grid, reached by any side's number. Two sides keep the grids there are.
            if (sideCount != 2 || vis.Length != 2)
            {
                vis = new byte[sideCount][];
                explored = new byte[sideCount][];
                lastSeen = new float[sideCount][];
                for (int t = 0; t < sideCount; t++)
                {
                    int p = pactOf[t];
                    vis[t] = p == t ? new byte[VIS * VIS] : vis[p];
                    explored[t] = p == t ? new byte[VIS * VIS] : explored[p];
                    lastSeen[t] = p == t ? new float[VIS * VIS] : lastSeen[p];
                    if (p == t) Array.Fill(lastSeen[t], -1f);
                }
            }
            SizeBySide();
        }

        /// <summary>The counters and memories kept by side, in the partials they belong to.</summary>
        void SizeBySide()
        {
            Size(ref RoundsAt, sideCount * 5);
            Size(ref StruckAt, sideCount * 5);
            Size(ref tanksAlive, sideCount);
            Size(ref OreBurstKills, sideCount);
            Size(ref OreBurstWorkerKills, sideCount);
            Size(ref OreBurstHarm, sideCount);
            Size(ref hidingSince, sideCount);
            Size(ref turnedOutAt, sideCount);
            Size(ref reportedSide, sideCount);
            Size(ref SquadsMade, sideCount);
            Size(ref ReportsMade, sideCount);
        }

        static void Size<T>(ref T[] a, int n) { if (a.Length != n) Array.Resize(ref a, n); }
    }
}
