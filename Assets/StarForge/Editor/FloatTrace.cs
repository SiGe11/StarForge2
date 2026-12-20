// Read-only probe beside an evaluation's Macro games (the AI's ore float, AI/CLAUDE.md "Open (2026-12-03)"): why step 2
// holds a wanted Garrison or Workshop "no spot" while ore piles up. Every 30 s of match time from 240 s it counts step 2's
// held reasons since the last sample and sorts team 1's placing ring (PlaceNear's 12-28 m round Perception.Home, a polar grid
// 1 m x 5 degrees) by the first rule that refuses each point, in PlaceNear's and CanPlace's order; at the last sample
// whether the carved NavMesh still joins the bases (MapChecks) and which structures stand past the ring. Nothing writes to the match.
using System.Text;
using UnityEditor;
using UnityEngine;
using StarForge.AI;
using StarForge.Game;
using StarForge.Sim;
using StarForge.World;
using Unity.Scripting.LifecycleManagement;

namespace StarForge.EditorTools
{
    [InitializeOnLoad]
    [NoAutoStaticsCleanup]
    public static class FloatTrace
    {
        const string Out = "Temp/float_trace.txt";
        static bool armed;
        static GameWorld seen;
        static float nextAt;
        static int[] heldAt;
        static int game;
        static readonly StringBuilder sb = new StringBuilder();

        static FloatTrace() { EditorApplication.update += Tick; }

        /// <summary>Two Macro games (seeds 1000 and 1037, 460 s cap) with the probe on. Not in play mode.</summary>
        public static string Macro()
        {
            PlayerPrefs.SetInt(AIEvalRunner.PrefOnly, (int)ScriptedOpponent.Kind.Macro);
            PlayerPrefs.SetInt(AIEvalRunner.PrefFirst, 0);
            string refused = AIEvalMenu.Run(2, 460f);
            if (refused != null) return refused;
            armed = true; seen = null; game = 0; sb.Clear();
            System.IO.File.WriteAllText(Out, "");
            return "started: Macro x2, 460 s, float probe on";
        }

        /// <summary>BugTrials.DryExpandLate under the old rule (it orders Diggers, so the World notes run it with
        /// LegacyGuild; AgentInbox clears that at play stop). Play first.</summary>
        public static string DryExpandLateLegacy()
        {
            if (!EditorApplication.isPlaying) return "not playing";
            GameWorld.LegacyGuild = true;
            return BugTrials.DryExpandLate();
        }

        /// <summary>"running" while the evaluation plays, then the probe's lines (and the probe off).</summary>
        public static string Report()
        {
            if (AIEvalRunner.Pending) return $"running: {(EditorApplication.isPlaying ? "playing" : "starting")}";
            armed = false;
            return "FloatTrace\n" + (System.IO.File.Exists(Out) ? System.IO.File.ReadAllText(Out) : "no lines");
        }

        static void Tick()
        {
            if (!armed || !EditorApplication.isPlaying) return;
            var w = GameWorld.Instance;
            var ai = GameBootstrap.Instance != null ? GameBootstrap.Instance.AI : null;
            if (w == null || ai == null || MapInfo.Instance == null) return;
            if (w != seen)
            {
                seen = w; game++; nextAt = 240f; heldAt = (int[])ai.Dbg.prodHeld.Clone();
                Write($"game {game}: home {ai.Perception.Home}, team 0 start {MapInfo.Instance.StartPos(0)}");
            }
            if (w.time < nextAt || w.winner >= 0) return;
            nextAt += 30f;
            var s = ai.Perception.Snap;
            var line = new StringBuilder();
            line.Append($"{w.time:0}s ore {w.factions[1].ore} G {s.garrisons}+{s.pendingType[(int)UnitType.Garrison]} W {s.workshops}+{s.pendingType[(int)UnitType.Workshop]} pending {s.pending}; held");
            for (int row = 0; row < 2; row++)
            {
                line.Append(row == 0 ? " G:" : " W:");
                for (int k = 0; k < Commander.ProdKinds; k++)
                {
                    int i = row * Commander.ProdKinds + k, d = ai.Dbg.prodHeld[i] - heldAt[i];
                    if (d > 0) line.Append($" {Commander.ProdNames[k]} {d},");
                }
            }
            heldAt = (int[])ai.Dbg.prodHeld.Clone();
            Write(line.ToString());
            Write("  G ring " + Ring(w, ai.Perception.Home, UnitType.Garrison, 12f, 28f));
            Write("  W ring " + Ring(w, ai.Perception.Home, UnitType.Workshop, 13f, 29f));
            if (nextAt > 460f)
            {
                // The live NavMesh with every structure carved: still joined base to base, and exits moved off a pocket.
                string m = MapChecks.Report();
                int i = m.IndexOf("bases ", System.StringComparison.Ordinal);
                if (i < 0) i = m.IndexOf("BASES ", System.StringComparison.Ordinal);
                Write($"  map: {(i >= 0 ? m.Substring(i, Mathf.Min(40, m.Length - i)) : "no connectivity line")}; exits moved off a pocket {w.ExitsMovedOffPocket}; " +
                      $"team 1 structures over 28 m from home {Far(w, ai.Perception.Home)}");
            }
        }

        static string Far(GameWorld w, Vector2 home)
        {
            var sb2 = new StringBuilder();
            foreach (var u in w.units)
                if (u != null && !u.dying && u.team == 1 && u.def.building && (u.pos - home).magnitude > 28f)
                    sb2.Append($"{u.Type} {(u.pos - home).magnitude:0} m, ");
            return sb2.Length == 0 ? "none" : sb2.ToString();
        }

        // Each point of the ring by the first rule refusing it, in PlaceNear's then CanPlace's order.
        static string Ring(GameWorld w, Vector2 home, UnitType what, float rmin, float rmax)
        {
            var map = MapInfo.Instance;
            float r = Defs.Get(what).radius;
            int n = 0, ok = 0, danger = 0, plan = 0, bounds = 0, sanct = 0, ownB = 0, enemyB = 0, neutral = 0, ground = 0, other = 0;
            for (float rr = rmin; rr <= rmax + 0.01f; rr += 1f)
                for (int a = 0; a < 72; a++)
                {
                    n++;
                    float ang = a * 5f * Mathf.Deg2Rad;
                    var p = home + new Vector2(Mathf.Cos(ang), Mathf.Sin(ang)) * rr;
                    if (w.GuildDanger(1, p, GameWorld.PlanDangerMargin)) { danger++; continue; }
                    if (w.CanPlace(what, p, 1, true)) { ok++; continue; }
                    bool byPlan = false;
                    foreach (var q in w.Plans)
                        if (q.team == 1) { float nq = r + q.Def.radius + 1f; if ((q.pos - p).sqrMagnitude < nq * nq) { byPlan = true; break; } }
                    if (byPlan) { plan++; continue; }
                    if (!map.InBounds(p, r + 2f)) { bounds++; continue; }
                    if (w.Sanct != null && w.Sanct.DistanceToPlan(p) < r + 2f) { sanct++; continue; }
                    int by = 0;   // 1 own structure, 2 enemy structure, 3 neutral (ore, rock)
                    foreach (var o in w.units)
                    {
                        if (o == null || o.dying || o.def.flying || o.def.IsMobile) continue;
                        float need = r + o.def.radius + (o.def.building || o.def.neutral ? 1f : -0.35f);
                        if ((o.pos - p).sqrMagnitude >= need * need) continue;
                        by = o.def.neutral ? 3 : o.team == 1 ? 1 : 2;
                        if (by == 1) break;
                    }
                    if (by == 1) ownB++; else if (by == 2) enemyB++; else if (by == 3) neutral++;
                    else if (!w.Walkable(p, 0.6f)) ground++;
                    else other++;   // the footprint's ring: unwalkable, water or slope off the middle
                }
            return $"{n} points: placeable {ok}, under a known gun {danger}, own plans {plan}, map edge {bounds}, twin house {sanct}, own structures {ownB}, enemy structures {enemyB}, ore/rock {neutral}, middle unwalkable {ground}, footprint ground (edge unwalkable, water, slope) {other}";
        }

        static void Write(string s) { System.IO.File.AppendAllText(Out, s + "\n"); }
    }
}
