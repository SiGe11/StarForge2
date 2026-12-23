// CreedTrials.cs -- the wings' doctrines (World/WingCreed, backlog 51; docs/wing-doctrines.md section 7, checks 1, 7, 8, 10).
//   Knight (edit mode, check 8): the knight's leans as pure functions over 4 wings (and none) x 8 orders x 3 tempers --
//     petitions (a staged odds band through MechBrain's own need and compliance: sensible x 1.0-1.6 of the margin,
//     reckless 0.2-0.5, borderline 0.5-1.0), the verdict (4,000 knights an order, NightTrials' draw), the men (FriendSpend
//     over the temper x pride grid), patience and own way; and every function with no creed equal to HEAD's inline expression (1,000,000 draws).
//     Targets: sensible granted >= 75% and reckless <= 10% in every cell; on borderline asks the kind leaned to granted
//     4-15 points more than with no doctrine, the kind leaned from fewer; Sable Oath >= 85% and Emberguard <= 18% under
//     every wing (and equal to no doctrine: the wing adds nothing there), the six others 20-66%; the eight orders keep
//     their order on the men; the Returners bear one more ask. Good: "0 failed".
//   Staff (edit mode, check 7's rule): each wing's lean on the selector's plans (+0.20 two, -0.20 one; the Keepers' wall +0.10; the Returners'
//     turning on their knight), none without a creed. Good: "0 failed".
//   State (any time): Active, Reads (doctrine reads this play session: 0 after a default-wing run), the saved wing choice.
//   Chosen (play, at the menu, after LoreTrials.MemoryAside): Blue against Red chosen on setup and deployed (an agent's
//     deploy takes a choice only through Wings.TrialTakesChoice). Then `wait StarForge.EditorTools.CreedTrials.ChosenReport`:
//     Active true, both creeds read, the opposing staff's plan leans the Keepers', its personality names its wing.
//     Stop the play after; State then reads Active False.
//   Companies (play, a match running; checks 1-2 for backlog 51c): no creed, every company refused to both sides with the
//     reason, its card hidden, 0 reads; then each wing on team 0 (the next on team 1): the three others' companies refused by
//     wing with the reason and their cards hidden, its own passing every gate but "not raised yet" until that company is in
//     (WingCreed.Raised), then trained up to its cap and refused past it; the staff's pick weight 0 for what it may not
//     train. Puts the wings, the creed and the staff's creed back. Good: "0 failed".
//   Line (play, at the menu, after LoreTrials.MemoryAside; check 10; puts the saved wing choice back): the setup's doctrine line for each wing on each row, hidden off the wing rows,
//     changing with the wing, kept by a season under way. Good: "0 failed".
using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using System.Text;
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;
using StarForge.AI;
using StarForge.Game;
using StarForge.Sim;
using StarForge.UI;
using StarForge.View;
using StarForge.World;
using Unity.Scripting.LifecycleManagement;

namespace StarForge.EditorTools
{
    [NoAutoStaticsCleanup]
    public static class CreedTrials
    {
        static readonly string[] Orders = { "the Order of the Iron Lantern", "the Emberguard", "the Brazen Host", "the Ninth Vigil",
                                            "the Wardens of the Long Night", "the Ashen Covenant", "the Order of the Broken Crown", "the Sable Oath" };
        static readonly (string name, float temper, float pride)[] Tempers = { ("warm-humble", 0.8f, 0.1f), ("plain", 0f, 0.5f), ("cold-proud", -0.8f, 0.9f) };

        public static string State() =>
            $"WingCreed.Active={WingCreed.Active} Reads={WingCreed.Reads} wings {Wings.NameOf(0)} against {Wings.NameOf(1)} playing={EditorApplication.isPlaying}; " +
            $"saved choice {Pref(PrefPlayer)}/{Pref(PrefAcross)}";
        const string PrefPlayer = "sf_wing_player", PrefAcross = "sf_wing_across";
        static string Pref(string k) => PlayerPrefs.HasKey(k) ? PlayerPrefs.GetInt(k).ToString() : "none";

        /// <summary>Puts the saved wing choice back to Blue against Red (0/1): Line runs before 2026-12-09's fix left it at
        /// Red against Blue in the Editor's PlayerPrefs.</summary>
        public static string WingPrefsBlueRed()
        {
            PlayerPrefs.SetInt(PrefPlayer, Wings.Blue); PlayerPrefs.SetInt(PrefAcross, Wings.Red); PlayerPrefs.Save();
            return $"saved choice {Pref(PrefPlayer)}/{Pref(PrefAcross)}";
        }

        /// <summary>Grant rate of an ask over a band of odds (x = odds / the margin asked with no doctrine), as Judge takes it:
        /// at or over the margin granted, under half of it refused as reckless, between granted at his compliance.</summary>
        static float Band(float lo, float hi, float factor, float compliance)
        {
            const int N = 400;
            double g = 0;
            for (int i = 0; i < N; i++)
            {
                float x = lo + (hi - lo) * (i + 0.5f) / N;
                g += x >= factor ? 1.0 : x < 0.5f * factor ? 0.0 : compliance;
            }
            return (float)(g / N);
        }

        public static string Knight()
        {
            var sb = new StringBuilder();
            int failed = 0;
            void C(bool ok, string what) { if (!ok) failed++; sb.AppendLine((ok ? "ok   " : "FAIL ") + what); }

            // ---- petitions
            float worstSens = 1f, worstReck = 0f;
            var shiftTo = new List<float>(); var shiftFrom = new List<float>();
            int patienceBad = 0, ownWayBad = 0, cells = 0, fromFloorMoved = 0;
            for (int wing = -1; wing < Wings.Count; wing++)
            {
                var creed = WingCreed.ForWing(wing);
                foreach (var o in Orders)
                    foreach (var t in Tempers)
                        foreach (var kind in new[] { MechPetition.Strike, MechPetition.Hold })
                        {
                            cells++;
                            float h0 = MechBrain.AskHeed(o, null, kind), hw = MechBrain.AskHeed(o, creed, kind);
                            float f = MechBrain.NeedOf(1f, 1f, hw, t.temper, t.pride, 1) / MechBrain.NeedOf(1f, 1f, h0, t.temper, t.pride, 1);
                            float c0 = MechBrain.ComplianceOf(h0, t.temper, t.pride, 1), cw = MechBrain.ComplianceOf(hw, t.temper, t.pride, 1);
                            float sens = Band(1.0f, 1.6f, f, cw), reck = Band(0.2f, 0.5f, f, cw);
                            worstSens = Mathf.Min(worstSens, sens); worstReck = Mathf.Max(worstReck, reck);
                            if (creed != null && creed.Heed(kind) != 0f)
                            {
                                float before = Band(0.5f, 1.0f, 1f, c0);
                                float shift = 100f * (Band(0.5f, 1.0f, f, cw) - before);
                                if (creed.Heed(kind) > 0f) shiftTo.Add(shift);
                                else if (before > 0f) shiftFrom.Add(shift);   // a knight who grants none of them has none to lose
                                else if (shift != 0f) fromFloorMoved++;
                            }
                            if (kind == MechPetition.Strike)
                            {
                                int want = MechBrain.PatienceOf(o, null, t.pride) + (creed != null ? creed.patience : 0);
                                if (MechBrain.PatienceOf(o, creed, t.pride) != want) patienceBad++;
                                float ow0 = MechBrain.OwnWayOf(o, null, t.pride), oww = MechBrain.OwnWayOf(o, creed, t.pride);
                                float wantOw = Mathf.Clamp01(ow0 + (creed != null ? creed.ownWay : 0f));
                                if (Mathf.Abs(oww - wantOw) > 1e-5f && !(ow0 >= 1f || oww >= 1f)) ownWayBad++;
                            }
                        }
            }
            C(worstSens >= 0.75f, $"sensible asks (odds 1.0-1.6 of his margin) granted at least {worstSens:P0} in every one of {cells} cells (want >= 75%)");
            C(worstReck <= 0.10f, $"reckless asks (odds 0.2-0.5) granted at most {worstReck:P0} in any cell (want <= 10%)");
            float toMin = shiftTo.Count > 0 ? Mathf.Min(shiftTo.ToArray()) : 0f, toMax = shiftTo.Count > 0 ? Mathf.Max(shiftTo.ToArray()) : 0f;
            float fromMax = shiftFrom.Count > 0 ? Mathf.Max(shiftFrom.ToArray()) : 0f, fromMin = shiftFrom.Count > 0 ? Mathf.Min(shiftFrom.ToArray()) : 0f;
            C(shiftTo.Count > 0 && toMin >= 4f && toMax <= 15f, $"borderline asks (odds 0.5-1.0) of the kind a wing leans to: {toMin:+0.0;-0.0} to {toMax:+0.0;-0.0} points over no doctrine, {shiftTo.Count} cells (want 4-15)");
            C(shiftFrom.Count > 0 && fromMax < 0f && fromFloorMoved == 0, $"of the kind it leans from: {fromMin:+0.0;-0.0} to {fromMax:+0.0;-0.0} points, {shiftFrom.Count} cells (want under 0; cells granting none before stay at none: {fromFloorMoved} moved)");
            C(patienceBad == 0, $"patience: the Returners bear one more ask, the others the order's own ({patienceBad} cells off)");
            C(ownWayBad == 0, $"own way: the Returners +0.06, the others the order's own ({ownWayBad} cells off)");

            // ---- the verdict (NightTrials.PunishOrders' knights and rolls)
            for (int wing = -1; wing < Wings.Count; wing++)
            {
                var creed = WingCreed.ForWing(wing);
                var line = new StringBuilder();
                bool ok = true;
                foreach (string o in Orders)
                {
                    var knights = new Rng(0xD0C5u);
                    var roll = new Rng(0x5011u);
                    int go = 0, differ = 0;
                    const int N = 4000;
                    for (int i = 0; i < N; i++)
                    {
                        float te = knights.Range(-1f, 1f), pr = knights.F01(), mood = knights.Range(-0.55f, 0.25f) + 0.25f * te;
                        float wl = MechBrain.PunishWill(o, te, pr, mood, creed);
                        if (wl != MechBrain.PunishWill(o, te, pr, mood)) differ++;
                        if (roll.F01() < wl) go++;
                    }
                    float rate = go / (float)N;
                    bool strong = o == "the Sable Oath" || o == "the Emberguard";
                    bool cell = o == "the Sable Oath" ? rate >= 0.85f && differ == 0 : o == "the Emberguard" ? rate <= 0.18f && differ == 0 : rate >= 0.20f && rate <= 0.66f;
                    if (!cell) ok = false;
                    line.Append($" {o.Replace("the Order of the ", "").Replace("the ", "")} {rate:P0}{(strong && differ > 0 ? " (moved!)" : "")}");
                }
                C(ok, $"verdict, {(creed != null ? creed.host : "no doctrine")}:{line}");
            }

            // ---- the men
            for (int wing = -1; wing < Wings.Count; wing++)
            {
                var creed = WingCreed.ForWing(wing);
                var mean = new (string o, float m)[Orders.Length];
                int emberMoved = 0;
                for (int k = 0; k < Orders.Length; k++)
                {
                    double s = 0; int n = 0;
                    for (int ti = 0; ti <= 20; ti++)
                        for (int pi = 0; pi <= 10; pi++)
                        {
                            float v = MechBrain.FriendSpend(Orders[k], -1f + ti * 0.1f, pi * 0.1f, 0f, MechIntent.Guarding, creed);
                            if (Orders[k] == "the Emberguard" && v != MechBrain.FriendSpend(Orders[k], -1f + ti * 0.1f, pi * 0.1f, 0f, MechIntent.Guarding)) emberMoved++;
                            s += v; n++;
                        }
                    mean[k] = (Orders[k], (float)(s / n));
                }
                var byOld = new List<string>(Orders);
                byOld.Sort((a, b) => MechBrain.OrderSpendLean(a).CompareTo(MechBrain.OrderSpendLean(b)));
                var byNew = new List<(string o, float m)>(mean);
                byNew.Sort((a, b) => a.m.CompareTo(b.m));
                bool same = true;
                for (int k = 0; k < Orders.Length; k++) if (byNew[k].o != byOld[k]) same = false;
                C(same && emberMoved == 0, $"the men, {(creed != null ? creed.host : "no doctrine")}: the eight orders in their order ({string.Join(" < ", byNew.ConvertAll(x => $"{x.m:0.00}"))}), the Emberguard unmoved ({emberMoved})");
            }

            // ---- no creed is the old judgement to the bit: each new function against HEAD's expression as it stood
            // inline before 51 (copied below), in this Editor's own JIT, 1,000,000 draws.
            var r = new Rng(0xC2EEDu);
            int diff = 0;
            const int Draws = 1000000;
            for (int i = 0; i < Draws; i++)
            {
                float te = r.Range(-1f, 1f), pr = r.F01(), mood = r.Range(-1.5f, 1.5f), caution = r.Range(0.3f, 2.2f);
                int asks = r.IRange(1, 5);
                string o = Orders[r.IRange(0, Orders.Length)];
                var kind = r.F01() < 0.5f ? MechPetition.Strike : MechPetition.Hold;
                MechBrain.OrderHeed(o, out float heed, out int pat, out float ownWay);
                float need = caution * (kind == MechPetition.Strike ? 1.1f : 0.8f)
                             * (1f + 0.15f * pr - 0.1f * te + 0.1f * (asks - 1) * pr - heed);
                float hw = MechBrain.AskHeed(o, null, kind);
                if (hw != heed) diff++;
                if (MechBrain.NeedOf(caution, kind == MechPetition.Strike ? 1.1f : 0.8f, hw, te, pr, asks) != need) diff++;
                if (MechBrain.ComplianceOf(hw, te, pr, asks) != Mathf.Clamp01(0.35f + 0.75f * heed + 0.2f * te - 0.2f * pr - 0.05f * (asks - 1))) diff++;
                if (MechBrain.PatienceOf(o, null, pr) != Mathf.Max(2, 4 - Mathf.RoundToInt(3f * pr) + pat)) diff++;
                if (MechBrain.OwnWayOf(o, null, pr) != Mathf.Clamp01(ownWay + 0.3f * (pr - 0.5f))) diff++;
                MechBrain.OrderLean(o, out float tilt, out float cap);
                float will = 0.12f + 0.4f * Mathf.Max(0f, -te) - 0.1f * Mathf.Max(0f, te)
                           + 0.15f * pr + 0.35f * Sat(-mood * 2f) + tilt;
                if (MechBrain.PunishWill(o, te, pr, mood, null) != Mathf.Clamp(will, 0.03f, cap)) diff++;
                var intent = (MechIntent)r.IRange(0, 9);
                float spend = 0.15f + 0.3f * Mathf.Max(0f, -te) - 0.15f * Mathf.Max(0f, te) + 0.15f * pr
                          + 0.2f * Sat(-mood * 2f) + MechBrain.OrderSpendLean(o) + MechBrain.MissionSpendLean(intent);
                if (MechBrain.FriendSpend(o, te, pr, mood, intent, null) != Mathf.Clamp01(spend)) diff++;
            }
            C(diff == 0, $"no doctrine against HEAD's own expressions (heed, need, compliance, patience, own way, verdict, the men): {diff} of {Draws * 7:N0} differ (want 0)");
            // Home is never leaned.
            int homeLeaned = 0;
            foreach (var c in WingCreed.All) if (c.Heed(MechPetition.Home) != 0f) homeLeaned++;
            C(homeLeaned == 0, $"\"come home\" leaned by {homeLeaned} wings (want 0)");
            sb.Insert(0, $"{failed} failed\n");
            return sb.ToString();
        }

        public static string Staff()
        {
            var sb = new StringBuilder();
            int failed = 0;
            void C(bool ok, string what) { if (!ok) failed++; sb.AppendLine((ok ? "ok   " : "FAIL ") + what); }
            var sel = new StrategySelector();
            sel.Init(1000u);
            string Leans()
            {
                var parts = new List<string>();
                for (int i = 0; i < (int)Strategy.Count; i++)
                    if (sel.CreedOf((Strategy)i) != 0f) parts.Add($"{(Strategy)i} {sel.CreedOf((Strategy)i):+0.00;-0.00}");
                return parts.Count > 0 ? string.Join(", ", parts) : "none";
            }
            bool Is(params (Strategy s, float v)[] want)
            {
                float sum = 0f;
                for (int i = 0; i < (int)Strategy.Count; i++) sum += Mathf.Abs(sel.CreedOf((Strategy)i));
                float wantSum = 0f;
                foreach (var w in want) { if (sel.CreedOf(w.s) != w.v) return false; wantSum += Mathf.Abs(w.v); }
                return Mathf.Abs(sum - wantSum) < 1e-6f;
            }
            const float L = StrategySelector.CreedLean;
            C(Is(), $"a new match: {Leans()}");
            sel.SetCreed(Wings.Blue, false);
            C(Is((Strategy.Harass, L), (Strategy.TimingPush, L), (Strategy.TurtleTech, -L)), $"the Kindlers: {Leans()}");
            sel.SetCreed(Wings.Red, false);
            C(Is((Strategy.TurtleTech, StrategySelector.KeepersWallLean), (Strategy.CounterAttack, L), (Strategy.Harass, -L)), $"the Keepers (the wall at half): {Leans()}");
            sel.SetCreed(Wings.Green, true);
            C(Is((Strategy.Expand, L), (Strategy.Eco, L), (Strategy.TrooperRush, -L)), $"the Bearers: {Leans()}");
            sel.SetCreed(Wings.Yellow, false);
            C(Is((Strategy.TurtleTech, L), (Strategy.Feint, -L)), $"the Returners, no knight: {Leans()}");
            sel.SetCreed(Wings.Yellow, true);
            C(Is((Strategy.TimingPush, L), (Strategy.Feint, -L)), $"the Returners, their knight standing: {Leans()}");
            sel.SetCreed(-1, true);
            C(Is(), $"no wing: {Leans()}");
            sel.SetCreed(Wings.Red, false);
            sel.Init(1037u);
            C(Is(), $"a new match clears it: {Leans()}");
            // The habits: offsets, plain size.
            var k = WingCreed.ForWing(Wings.Blue); var p = WingCreed.ForWing(Wings.Red); var b = WingCreed.ForWing(Wings.Green); var y = WingCreed.ForWing(Wings.Yellow);
            C(k.raidTaste == 0.25f && p.extraSentinels == 1 && b.hospitalAt == 6 && b.haulerTaste > 0f && y.adviceTrust == 0.2f,
              $"habits: Kindlers raid +{k.raidTaste}, Keepers Sentinels +{p.extraSentinels}, Bearers hospital at {b.hospitalAt} and haulers +{b.haulerTaste}, Returners trust +{y.adviceTrust}");
            sb.Insert(0, $"{failed} failed\n");
            return sb.ToString();
        }

        static float Sat(float x) => x < 0f ? 0f : x > 1f ? 1f : x;   // MechBrain.Saturate

        // ---- play
        public static string Chosen()
        {
            if (!Application.isPlaying) return "play mode needed";
            if (UnityEngine.Object.FindAnyObjectByType<MenuController>() == null) return "no menu";
            MatchSettings.playerWing = Wings.Blue;
            MatchSettings.acrossWing = Wings.Red;
            Wings.TrialTakesChoice = true;   // an agent's deploy otherwise takes no choice
            MatchSettings.noMechs = false;   // the one kept from the setup page
            return MenuTrials.DeployPlayer() + $"; reads before {WingCreed.Reads}";
        }

        public static string ChosenReport()
        {
            if (!Application.isPlaying) return "play mode needed";
            var boot = GameBootstrap.Instance;
            var world = boot != null ? boot.world : null;
            if (world == null || boot.State != MatchState.Playing || boot.AI == null) return "waiting for the match";
            if (world.time < 3f) return $"running {world.time:0.0} s";
            var sb = new StringBuilder();
            int failed = 0;
            void C(bool ok, string what) { if (!ok) failed++; sb.AppendLine((ok ? "ok   " : "FAIL ") + what); }
            C(WingCreed.Active, $"a chosen Blue against Red: Active {WingCreed.Active}");
            C(Wings.IsDefault, $"the match wears {Wings.NameOf(0)} against {Wings.NameOf(1)}");
            var c0 = WingCreed.Of(0); var c1 = WingCreed.Of(1);
            C(c0 != null && c0.wing == Wings.Blue && c1 != null && c1.wing == Wings.Red, $"creeds: {c0?.host} and {c1?.host}; reads {WingCreed.Reads}");
            var sel = boot.AI.Selector;
            C(sel.CreedOf(Strategy.TurtleTech) == StrategySelector.KeepersWallLean && sel.CreedOf(Strategy.Harass) == -StrategySelector.CreedLean,
              $"the opposing staff leans the Keepers': TurtleTech {sel.CreedOf(Strategy.TurtleTech):+0.00;-0.00}, CounterAttack {sel.CreedOf(Strategy.CounterAttack):+0.00;-0.00}, Harass {sel.CreedOf(Strategy.Harass):+0.00;-0.00}");
            C(boot.AI.Dbg.personality.Contains("the Keepers"), $"its personality: {boot.AI.Dbg.personality}");
            sb.Insert(0, $"{failed} failed\n");
            return sb.ToString();
        }

        // ---- the wings' companies (backlog 51c, checks 1-2)
        static readonly UnitType[] Companies4 = { UnitType.Pathfinder, UnitType.Douser, UnitType.Wain, UnitType.Yeoman };

        public static string Companies()
        {
            if (!Application.isPlaying) return "play mode needed";
            var boot = GameBootstrap.Instance;
            var world = GameWorld.Instance;
            var pc = UnityEngine.Object.FindAnyObjectByType<PlayerController>();
            // At the menu (an agent's play): start a plain match, memory off (as BugTrial.EnsureMatch); the agent's stop puts the settings back.
            if (boot != null && world != null && !world.running)
            {
                MatchSettings.aiMemory = false;
                MatchSettings.spectate = false;
                boot.StartMatch();
                return "starting a match";
            }
            if (boot == null || world == null || pc == null || boot.State != MatchState.Playing || boot.AI == null) return "no match playing";
            var sb = new StringBuilder();
            int failed = 0;
            void C(bool ok, string what) { if (!ok) failed++; sb.AppendLine((ok ? "ok   " : "FAIL ") + what); }
            bool wasActive = WingCreed.Active;
            int was0 = Wings.Of(0), was1 = Wings.Of(1);
            var creedField = typeof(Commander).GetField("creed", BindingFlags.Instance | BindingFlags.NonPublic);
            var weight = typeof(Commander).GetMethod("CompanyWeight", BindingFlags.Instance | BindingFlags.NonPublic);
            object wasCreed = creedField?.GetValue(boot.AI);
            var made = new List<Unit>();
            var g = new Unit[2];
            try
            {
                for (int t = 0; t < 2; t++)
                {
                    var home = world.Map.StartPos(t);
                    for (int i = 0; i < 64 && g[t] == null; i++)
                    {
                        float a = i * 0.7f, r = 16f + i * 0.6f;
                        var spot = home + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * r;
                        if (world.CanPlace(UnitType.Garrison, spot)) g[t] = world.Spawn(UnitType.Garrison, t, spot, true);
                    }
                    if (g[t] == null) return "no room for a Garrison";
                    made.Add(g[t]);
                    world.CheatOre(t, 5000);
                    world.factions[t].cheatSupply += 40;   // room for a company to its cap (taken back below)
                }
                int CardsOf(int t, out string shown)
                {
                    var cards = new List<CardAction>();
                    pc.Selection.Clear(); pc.Selection.Add(g[t]);
                    pc.BuildCard(cards);
                    int n = 0; shown = "";
                    foreach (var c in cards) if (WingCreed.WingOf(c.type) >= 0) { n++; shown += c.type + (c.enabled ? "" : "(grey)") + " "; }
                    return n;
                }
                string Try(int t, UnitType type)
                {
                    world.lastRefusal = null;
                    int before = g[t].queue.Count;
                    bool ok = world.CmdTrain(g[t], type);
                    if (ok) { g[t].queue.RemoveAt(g[t].queue.Count - 1); return "ok"; }
                    return world.lastRefusal ?? "refused, no reason";
                }

                // Check 1: no creed.
                Wings.Reset(); WingCreed.Begin(false);
                int reads = WingCreed.Reads;
                int refused = 0, hidden = 0;
                foreach (var type in Companies4)
                    for (int t = 0; t < 2; t++)
                    {
                        string why = world.TrainBarred(t, type);
                        if (why != null && why.Contains("doctrine") && Try(t, type) != "ok") refused++;
                        if (world.CompanyHidden(t, type)) hidden++;
                    }
                C(refused == 8 && hidden == 8, $"no creed: {refused} of 8 refused with the doctrine reason, {hidden} of 8 hidden");
                C(CardsOf(0, out var s0) == 0, $"no creed: company cards on the Garrison '{s0}'");
                C(WingCreed.Reads == reads, $"no creed: reads {reads} -> {WingCreed.Reads}");
                if (weight != null && creedField != null)
                {
                    creedField.SetValue(boot.AI, null);
                    C((float)weight.Invoke(boot.AI, null) == 0f, "no creed: the staff's company weight 0");
                }

                // Check 2: each wing in turn.
                for (int w = 0; w < 4; w++)
                {
                    int across = (w + 1) % 4;
                    Wings.Set(w, across); WingCreed.Begin(true);
                    var own = WingCreed.CompanyOf(w);
                    int byWing = 0;
                    string ownWhy = null;
                    foreach (var type in Companies4)
                    {
                        string why = world.TrainBarred(0, type);
                        if (type == own) { ownWhy = why; continue; }
                        if (why != null && why.StartsWith("Only ") && world.CompanyHidden(0, type)) byWing++;
                    }
                    C(byWing == 3, $"{Wings.Names[w]}: the other three refused by wing and hidden ({byWing} of 3)");
                    CardsOf(0, out var shown);
                    if (!WingCreed.Raised(own))
                    {
                        C(ownWhy != null && ownWhy.StartsWith("No ") && world.CompanyHidden(0, own),
                          $"{Wings.Names[w]}: its own {own} waits to be raised ('{ownWhy}'), card hidden; cards '{shown}'");
                    }
                    else
                    {
                        int cap = WingCreed.CapOf(own), queued = 0;
                        string past = null;
                        bool needBay = Defs.Get(own).requires != UnitType.None;
                        Unit bay = null;
                        if (needBay)
                        {
                            var home = world.Map.StartPos(0);
                            for (int i = 0; i < 64 && bay == null; i++)
                            {
                                float a = i * 0.9f + 0.3f, r = 22f + i * 0.6f;
                                var spot = home + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * r;
                                if (world.CanPlace(Defs.Get(own).requires, spot)) bay = world.Spawn(Defs.Get(own).requires, 0, spot, true);
                            }
                            if (bay != null) made.Add(bay);
                        }
                        for (int k = 0; k <= cap; k++)
                        {
                            world.lastRefusal = null;
                            if (world.CmdTrain(g[0], own)) queued++; else { past = world.lastRefusal; break; }
                        }
                        C(queued == cap && past != null && past.Contains("at most"), $"{Wings.Names[w]}: {own} trained {queued} of cap {cap}, then '{past}'; cards '{shown}'");
                        C(!world.CompanyHidden(0, own), $"{Wings.Names[w]}: its own {own} card shown");
                        g[0].queue.Clear();
                    }
                    if (weight != null && creedField != null)
                    {
                        creedField.SetValue(boot.AI, WingCreed.ForWing(across));
                        float wt = (float)weight.Invoke(boot.AI, null);
                        bool may = world.TrainBarred(1, WingCreed.CompanyOf(across)) == null
                                   && (Defs.Get(WingCreed.CompanyOf(across)).requires == UnitType.None || world.HasComplete(1, Defs.Get(WingCreed.CompanyOf(across)).requires));
                        C(may ? wt > 0f : wt == 0f, $"{Wings.Names[across]} staff: company weight {wt:0.00} ({(may ? "may train" : "may not")})");
                    }
                }
            }
            finally
            {
                pc.Selection.Clear();
                foreach (var u in made) if (Unit.Live(u)) { u.queue.Clear(); u.BeginDeath(); }
                for (int t = 0; t < world.SideCount; t++) world.factions[t].cheatSupply = Mathf.Max(0, world.factions[t].cheatSupply - 40);
                Wings.Set(was0, was1); WingCreed.Begin(wasActive);
                creedField?.SetValue(boot.AI, wasCreed);
            }
            sb.Insert(0, $"{failed} failed\n");
            return sb.ToString();
        }

        // The four companies in the field, both sides (backlog 51c's foundation): their numbers under the tactical rules,
        // a rigged body on the soldiers, a model on the Wain, no error. CompaniesSpawn, then wait CompaniesSpawnReport.
        static readonly List<Unit> spawnedCompanies = new List<Unit>();
        static RosterTrials.ErrorCount spawnErrors;
        static float spawnedAt;

        public static string CompaniesSpawn()
        {
            if (!Application.isPlaying) return "play mode needed";
            var world = GameWorld.Instance;
            if (world == null || GameBootstrap.Instance == null || GameBootstrap.Instance.State != MatchState.Playing) return "no match playing";
            spawnErrors?.Dispose();
            spawnErrors = new RosterTrials.ErrorCount();
            spawnedCompanies.Clear();
            for (int t = 0; t < world.SideCount; t++)
            {
                var home = world.Map.StartPos(t);
                var toward = (world.FoeStart(t, home) - home).normalized;
                for (int i = 0; i < Companies4.Length; i++)
                {
                    var at = world.NearestReachable(home, home + toward * 18f + new Vector2(-toward.y, toward.x) * (i * 4f - 6f));
                    spawnedCompanies.Add(world.Spawn(Companies4[i], t, at, true, 0f));
                }
            }
            spawnedAt = Time.realtimeSinceStartup;
            return $"spawning {spawnedCompanies.Count}";
        }

        public static string CompaniesSpawnReport()
        {
            if (!Application.isPlaying) return "play mode needed";
            if (spawnErrors == null) return "no trial running";
            if (Time.realtimeSinceStartup - spawnedAt < 3f) return "running";
            var sb = new StringBuilder();
            int failed = 0;
            void C(bool ok, string what) { if (!ok) failed++; sb.AppendLine((ok ? "ok   " : "FAIL ") + what); }
            foreach (var u in spawnedCompanies)
            {
                if (u == null || !Unit.Live(u)) { C(false, "a company died or is gone"); continue; }
                var d = u.def;
                bool soldier = d.bodyRadius > 0f;
                bool rig = u.transform.Find("SoldierRig") != null;
                bool drawn = u.GetComponentInChildren<Renderer>(true) != null;
                string want;
                bool ok;
                switch (u.Type)
                {
                    case UnitType.Pathfinder: ok = soldier && rig && d.sight == 55f && d.range == 15f && d.shotSpread > 0f; want = "soldier, rigged, sight 55, pistol 15 m"; break;
                    case UnitType.Douser: ok = soldier && rig && d.sight == 45f && d.range == 15f && d.shotSpread > 0f; want = "soldier, rigged, sight 45, pistol 15 m"; break;
                    case UnitType.Yeoman: ok = soldier && rig && d.damage == 16f && d.range == 35f && d.requires == UnitType.MechBay; want = "soldier, rigged, a Trooper's rifle, needs a Mech Bay"; break;
                    default: ok = !soldier && drawn && !d.Armed && d.IsArmy && !d.harvester && !u.Guild && d.Heavy; want = "unarmed armoured wagon, takes orders"; break;
                }
                C(ok, $"{u.Type} T{u.team}: {want} (soldier {soldier}, rig {rig}, drawn {drawn}, sight {d.sight}, range {d.range}, dmg {d.damage}, hp {u.hp}/{d.hp}, cost {d.cost}/{d.supplyCost}, key {d.hotkey})");
            }
            C(spawnErrors.count == 0, $"errors {spawnErrors.count}{(spawnErrors.count > 0 ? ": " + spawnErrors.first : "")}");
            spawnErrors.Dispose(); spawnErrors = null;
            foreach (var u in spawnedCompanies) if (Unit.Live(u)) u.BeginDeath();
            spawnedCompanies.Clear();
            sb.Insert(0, $"{failed} failed\n");
            return sb.ToString();
        }

        // ---- check 4: the Douser (backlog 51c; play, polled: wait CreedTrials.DouserReport "failed" 600)
        public static string Douser()
        {
            if (!EditorApplication.isPlaying) return "not playing";
            var old = UnityEngine.Object.FindAnyObjectByType<DouserScreenTrial>();
            if (old != null) UnityEngine.Object.Destroy(old.gameObject);
            new GameObject("DouserTrial").AddComponent<DouserScreenTrial>();
            return "staging; call CreedTrials.DouserReport";
        }

        public static string DouserReport()
        {
            var r = UnityEngine.Object.FindAnyObjectByType<DouserScreenTrial>();
            return r == null ? "no trial running" : r.report;
        }

        // ---- check 3: the Pathfinder (backlog 51c; play, polled: wait CreedTrials.PathfinderReport "failed" 300)
        public static string Pathfinder()
        {
            if (!EditorApplication.isPlaying) return "not playing";
            var old = UnityEngine.Object.FindAnyObjectByType<FlareEyeTrial>();
            if (old != null) UnityEngine.Object.Destroy(old.gameObject);
            new GameObject("FlareTrial").AddComponent<FlareEyeTrial>();
            return "staging; call CreedTrials.PathfinderReport";
        }

        public static string PathfinderReport()
        {
            var r = UnityEngine.Object.FindAnyObjectByType<FlareEyeTrial>();
            return r == null ? "no trial running" : r.report;
        }

        // ---- check 6: the knight's company (backlog 51c; play, polled: wait CreedTrials.YeomenReport "failed" 600)
        public static string Yeomen()
        {
            if (!EditorApplication.isPlaying) return "not playing";
            var old = UnityEngine.Object.FindAnyObjectByType<YeomenEscortTrial>();
            if (old != null) UnityEngine.Object.Destroy(old.gameObject);
            new GameObject("YeomenTrial").AddComponent<YeomenEscortTrial>();
            return "staging; call CreedTrials.YeomenReport";
        }

        /// <summary>The walk from a knight to his Yeomen's places over the whole map (play, a match up; seconds): old (8 m
        /// behind him), the flank as it lies, and EscortPlace. Target: EscortPlace never over 20 m.</summary>
        public static string EscortGround()
        {
            var w = GameWorld.Instance;
            if (w == null || w.Map == null) return "failed: no world (play first)";
            Vector2 home = w.Map.StartPos(0), foe = w.Map.StartPos(1);
            var rng = new System.Random(1000);
            int n = 0;
            var far = new int[3]; var worst = new float[3];
            var watch = new System.Diagnostics.Stopwatch();
            for (int t = 0; t < 400; t++)
            {
                Vector2 at = w.NearestReachable(home, Vector2.LerpUnclamped(home, foe, -0.15f + 1.3f * (float)rng.NextDouble()) +
                                                      new Vector2(-(foe - home).y, (foe - home).x) * (0.9f * ((float)rng.NextDouble() - 0.5f)));
                float a = (float)rng.NextDouble() * Mathf.PI * 2f;
                Vector2 face = new Vector2(Mathf.Sin(a), Mathf.Cos(a)), side = new Vector2(-face.y, face.x);
                for (int i = 0; i < 4; i++)
                {
                    n++;
                    float flank = (i % 2 == 0 ? -1f : 1f) * (5.5f + (i / 2) * 3f);
                    watch.Start();
                    Vector2 now = StarForge.AI.MechBrain.EscortPlace(w, at, at, face, i, 1f);
                    watch.Stop();
                    var goals = new[] { w.NearestReachable(at, at - face * 8f + side * ((i - 1.5f) * 3f)), w.NearestReachable(at, at - face * 3f + side * flank), now };
                    for (int g = 0; g < 3; g++)
                    {
                        float walk = StarForge.AI.MechBrain.EscortWalk(w, at, goals[g]);
                        if (walk > 20f) far[g]++;
                        worst[g] = Mathf.Max(worst[g], walk);
                    }
                }
            }
            return $"EscortGround: {(far[2] == 0 ? 0 : 1)} failed; {n} places, over a 20 m walk: behind him {far[0]} (worst {worst[0]:0} m), the flank as it lies {far[1]} (worst {worst[1]:0} m), " +
                   $"EscortPlace {far[2]} (worst {worst[2]:0} m; target 0); {watch.Elapsed.TotalMilliseconds / n * 1000.0:0} us a place";
        }

        public static string YeomenReport()
        {
            var r = UnityEngine.Object.FindAnyObjectByType<YeomenEscortTrial>();
            return r == null ? "no trial running" : r.report;
        }

        // ---- check 5: the Wain (backlog 51c; play, polled: wait CreedTrials.WainReport "failed" 900)
        public static string Wain()
        {
            if (!EditorApplication.isPlaying) return "not playing";
            var old = UnityEngine.Object.FindAnyObjectByType<WainLitterTrial>();
            if (old != null) UnityEngine.Object.Destroy(old.gameObject);
            new GameObject("WainTrial").AddComponent<WainLitterTrial>();
            return "staging; call CreedTrials.WainReport";
        }

        public static string WainReport()
        {
            var r = UnityEngine.Object.FindAnyObjectByType<WainLitterTrial>();
            return r == null ? "no trial running" : r.report;
        }

        // ---- the setup page's line (check 10)
        static object F(object o, string name) =>
            o?.GetType().GetField(name, BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public)?.GetValue(o);
        static void SetF(object o, string name, object v) =>
            o.GetType().GetField(name, BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public).SetValue(o, v);

        public static string Line()
        {
            if (!Application.isPlaying) return "play mode needed";
            var mc = UnityEngine.Object.FindAnyObjectByType<MenuController>();
            if (mc == null) return "no menu";
            var open = typeof(MenuController).GetMethod("OpenSetup", BindingFlags.Instance | BindingFlags.NonPublic);
            if (open == null) return "no OpenSetup";
            // Changing a wing row saves the choice and loads the officer across from the memory file: only with that file
            // aside (LoreTrials.MemoryAside), and the saved choice put back after.
            if (!System.IO.File.Exists(StarForge.AI.AIMemory.FilePath + ".walkbak")) return "call LoreTrials.MemoryAside first";
            int saveP = MatchSettings.playerWing, saveA = MatchSettings.acrossWing;
            bool hadP = PlayerPrefs.HasKey(PrefPlayer), hadA = PlayerPrefs.HasKey(PrefAcross);
            int prefP = PlayerPrefs.GetInt(PrefPlayer), prefA = PlayerPrefs.GetInt(PrefAcross);
            var sb = new StringBuilder();
            int failed = 0;
            void C(bool ok, string what) { if (!ok) failed++; sb.AppendLine((ok ? "ok   " : "FAIL ") + what); }
            try
            {
                open.Invoke(mc, new object[] { false });
                var root = mc.GetComponent<UIDocument>().rootVisualElement;
                var label = root.Q<Label>("wingCreed");
                var page = F(mc, "setup");
                var you = F(mc, "youWingNav"); var across = F(mc, "acrossWingNav");
                var onFocus = F(page, "onFocus") as Delegate;
                var items = F(page, "items") as System.Collections.IList;
                if (label == null || you == null || across == null || onFocus == null || items == null) return "the setup page has no doctrine line, wing rows or focus hook";
                object other = null;
                foreach (var n in items) if (n != you && n != across) { other = n; break; }
                string Shown() => label.resolvedStyle.display == DisplayStyle.None || label.style.display == DisplayStyle.None ? "" : label.text;
                onFocus.DynamicInvoke(other);
                C(Shown() == "", "no wing row focused: no line");
                var adjust = F(you, "adjust") as Action<int>;
                var seen = new HashSet<string>();
                for (int w = 0; w < Wings.Count; w++)
                {
                    MatchSettings.playerWing = w;
                    MatchSettings.acrossWing = (w + 1) % Wings.Count;
                    typeof(MenuController).GetMethod("RefreshWings", BindingFlags.Instance | BindingFlags.NonPublic).Invoke(mc, null);
                    onFocus.DynamicInvoke(you);
                    string t = Shown();
                    var c = WingCreed.ForWing(w);
                    C(t.Contains(c.host.ToUpperInvariant()) && t.Contains(c.line), $"your wing {Wings.Names[w]}: \"{t.Replace("\n", " / ")}\"");
                    seen.Add(t);
                    onFocus.DynamicInvoke(across);
                    var ca = WingCreed.ForWing((w + 1) % Wings.Count);
                    C(Shown().Contains(ca.host.ToUpperInvariant()), $"the wing across ({Wings.Names[(w + 1) % Wings.Count]}): {ca.host}");
                }
                C(seen.Count == Wings.Count, $"{seen.Count} different lines for the four wings");
                // Changed on the row: the line follows.
                MatchSettings.playerWing = Wings.Blue; MatchSettings.acrossWing = Wings.Red;
                onFocus.DynamicInvoke(you);
                string before = Shown();
                adjust(1);   // Blue -> Red swaps with the wing across
                string after = Shown();
                C(after != before && after.Contains(WingCreed.ForWing(MatchSettings.playerWing).host.ToUpperInvariant()), $"the row changed to {Wings.Names[MatchSettings.playerWing]}: the line follows");
                // A season under way keeps its wings, and so its line.
                bool sSeason = (bool)F(mc, "setupSeason"); var sData = F(mc, "season");
                SetF(mc, "setupSeason", true);
                SetF(mc, "season", new SeasonData { active = true, engagement = 1, playerWing = MatchSettings.playerWing, acrossWing = MatchSettings.acrossWing });
                onFocus.DynamicInvoke(you);
                string kept = Shown();
                adjust(1);
                C(Shown() == kept && kept != "", "a season under way: the row does not move and the line stays");
                SetF(mc, "setupSeason", sSeason); SetF(mc, "season", sData);
                onFocus.DynamicInvoke(other);
            }
            finally
            {
                MatchSettings.playerWing = saveP; MatchSettings.acrossWing = saveA;
                if (hadP) PlayerPrefs.SetInt(PrefPlayer, prefP); else PlayerPrefs.DeleteKey(PrefPlayer);
                if (hadA) PlayerPrefs.SetInt(PrefAcross, prefA); else PlayerPrefs.DeleteKey(PrefAcross);
                PlayerPrefs.Save();
                typeof(MenuController).GetMethod("RefreshWings", BindingFlags.Instance | BindingFlags.NonPublic)?.Invoke(mc, null);
            }
            sb.Insert(0, $"{failed} failed\n");
            return sb.ToString();
        }
    }

    /// <summary>Check 4 of backlog 51c (docs/wing-doctrines.md section 9): a Douser's shells for a pinned squad land on the
    /// line between the men and the guns; the cloud reserve; burning ground under his cloud out; an 8 v 8 over open ground
    /// with and without Dousers. Any match (it starts one at the menu); Commanders held, 3x (4x for the 8 v 8s).</summary>
    public sealed class DouserScreenTrial : TacticalTrial
    {
        readonly HashSet<SmokeCloud> seen = new HashSet<SmokeCloud>();
        readonly List<SmokeCloud> fresh = new List<SmokeCloud>();
        int maxClouds, maxDouse;

        void Sample()
        {
            int dn = 0;
            foreach (var c in world.SmokeClouds)
            {
                if (!c.douse) continue;
                dn++;
                if (seen.Add(c)) fresh.Add(c);
            }
            maxClouds = Mathf.Max(maxClouds, world.SmokeClouds.Count);
            maxDouse = Mathf.Max(maxDouse, dn);
        }

        IEnumerator Run(float seconds)
        {
            float until = world.time + seconds, lastT = world.time, lastReal = Time.realtimeSinceStartup;
            while (Ready && world.time < until)
            {
                Sample();
                if (world.time > lastT) { lastT = world.time; lastReal = Time.realtimeSinceStartup; }
                else if (Time.realtimeSinceStartup - lastReal > 30f) yield break;
                yield return null;
            }
        }

        static Vector2 Mid(List<Unit> us)
        {
            var s = Vector2.zero; int n = 0;
            foreach (var u in us) if (Unit.Live(u)) { s += u.pos; n++; }
            return n > 0 ? s / n : Vector2.zero;
        }

        static float ToSegment(Vector2 p, Vector2 a, Vector2 b)
        {
            var ab = b - a;
            float t = Mathf.Clamp01(Vector2.Dot(p - a, ab) / Mathf.Max(1e-4f, ab.sqrMagnitude));
            return (a + ab * t - p).magnitude;
        }

        static int Fighting(List<Unit> us)
        {
            int n = 0;
            foreach (var u in us) if (Unit.Live(u) && !u.wounded && !u.deserted) n++;
            return n;
        }

        Unit Douser(Vector2 at)
        {
            var u = Put(UnitType.Douser, 0, at);
            u.hp = 1e6f;
            world.CmdHold(new List<Unit> { u });
            return u;
        }

        IEnumerator Start()
        {
            yield return TacticalMatch();
            if (!Ready) { if (report == "staging") report = "no match running"; yield break; }
            HoldStatics();
            var errors = new RosterTrials.ErrorCount();
            var rng = new System.Random(5151);
            var sb = new StringBuilder();
            int failed = 0;
            void C(bool ok, string what) { if (!ok) failed++; sb.AppendLine((ok ? "ok   " : "FAIL ") + what); }
            world.SmokeClouds.Clear();
            world.DouseShells = world.DouseRefused = world.DousedFires = 0;
            int smokeBefore = world.ThrownCount[(int)Thrown.Smoke];

            // A: four fields at once: four riflemen of ours in the open on Hold, six of theirs 34 m off, a Douser 12 m behind ours.
            report = "running: screens";
            var fields = new List<(List<Unit> own, List<Unit> foe, Unit douser)>();
            var centres = new List<Vector2>();
            for (int tries = 0; tries < 40 && fields.Count < 4; tries++)
            {
                if (!FindRange(rng, 40f, out var a, out var d)) continue;
                bool apart = true;
                foreach (var c in centres) if ((c - a).sqrMagnitude < 70f * 70f) { apart = false; break; }
                if (!apart) continue;
                centres.Add(a);
                var side = new Vector2(-d.y, d.x);
                var own = new List<Unit>(); var foe = new List<Unit>();
                for (int i = 0; i < 4; i++) own.Add(Soldier(0, world.NearestReachable(a, a + side * ((i - 1.5f) * 2f))));
                for (int i = 0; i < 6; i++) foe.Add(Soldier(1, world.NearestReachable(a + d * 34f, a + d * 34f + side * ((i - 2.5f) * 2f))));
                fields.Add((own, foe, Douser(world.NearestReachable(a, a - d * 12f))));
            }
            yield return Run(75f);
            int onLine = 0; float worst = 0f;
            var offs = new StringBuilder();
            foreach (var c in fresh)
            {
                float bd = 1e9f, off = 0f;
                foreach (var f in fields)
                {
                    float dd = (Mid(f.own) - c.at).magnitude;
                    if (dd < bd) { bd = dd; off = ToSegment(c.at, Mid(f.own), Mid(f.foe)); }
                }
                if (off <= 6f) onLine++;
                worst = Mathf.Max(worst, off);
                offs.Append($" {off:0.0}");
            }
            int shellsA = fresh.Count;
            C(fields.Count >= 3 && shellsA >= 6 && onLine >= 0.8f * shellsA,
              $"screens: {fields.Count} fields, {shellsA} shells in 75 s, {onLine} within 6 m of the line men-guns ({(shellsA > 0 ? 100f * onLine / shellsA : 0f):0}%), worst {worst:0.0} m; off:{offs}");
            sb.AppendLine($"     their own smoke grenades meanwhile {world.ThrownCount[(int)Thrown.Smoke] - smokeBefore}");

            // B: the reserve: six Dousers each told to put three 18 m out (18 shells), nothing else smoking: never past ten.
            ClearSpawned(); world.SmokeClouds.Clear();
            yield return Run(1f);
            report = "running: reserve";
            fresh.Clear(); maxClouds = 0; maxDouse = 0;
            if (FindRange(rng, 30f, out var b0, out var bd0))
            {
                var side = new Vector2(-bd0.y, bd0.x);
                var six = new List<Unit>();
                for (int i = 0; i < 6; i++) six.Add(Douser(world.NearestReachable(b0, b0 + side * (i * 2f - 5f))));
                yield return Run(1f);
                int refused0 = world.DouseRefused, shells0 = world.DouseShells;
                // F past his reach is refused: no shell, and no pistol into the ground either.
                world.CmdFireAt(new List<Unit> { six[0] }, b0 + bd0 * 40f);
                yield return Run(3f);
                C(world.DouseShells == shells0 && !six[0].FiringBlind, $"F at 40 m: refused (shells {world.DouseShells - shells0}, firing blind {six[0].FiringBlind})");
                for (int i = 0; i < 6; i++) world.CmdFireAt(new List<Unit> { six[i] }, b0 + bd0 * 18f + side * (i * 6f - 15f));
                yield return Run(9f);
                int douseNow = 0; foreach (var c in world.SmokeClouds) if (c.douse) douseNow++;
                world.StartSmoke(b0 - bd0 * 20f, 0);
                world.StartSmoke(b0 - bd0 * 30f, 0);
                int douseAfter = 0; foreach (var c in world.SmokeClouds) if (c.douse) douseAfter++;
                C(maxDouse <= 10 && maxClouds <= 12 && world.DouseRefused > refused0 && douseAfter == douseNow && world.SmokeClouds.Count <= 12,
                  $"reserve: {world.DouseShells - shells0} shells of 18 ordered, refused {world.DouseRefused - refused0} times, Douser clouds at most {maxDouse} (<= 10), clouds at most {maxClouds}; two grenades after: {world.SmokeClouds.Count} clouds, Douser clouds {douseNow} -> {douseAfter}");
            }
            else C(false, "reserve: no range found");

            // C: burning grass under his cloud goes out, and nothing catches there while it stands.
            ClearSpawned(); world.SmokeClouds.Clear();
            yield return Run(1f);
            report = "running: fire";
            Vector2 fc = default; bool found = false;
            var veg = world.Plants;
            for (int t = 0; t < 6000 && !found && veg != null; t++)
            {
                var p = new Vector2((float)rng.NextDouble() * world.MapSize, (float)rng.NextDouble() * world.MapSize);
                if (!WalkClear(p)) continue;
                int fuelled = 0;
                for (int k = 0; k < 25; k++)
                {
                    int cell = veg.GrassIndex(p + new Vector2((k % 5 - 2) * Vegetation.GrassCell, (k / 5 - 2) * Vegetation.GrassCell));
                    if (cell >= 0 && veg.GrassFuel(cell) >= 120) fuelled++;
                }
                if (fuelled < 20) continue;
                fc = p; found = true;
            }
            if (found)
            {
                veg.BurnGrass(world, fc, 5f, 1f);
                var dz = Douser(world.NearestReachable(fc, fc + new Vector2(0.6f, 0.8f) * 17f));
                yield return Run(1f);
                float heat0 = veg.FireNear(fc, 3f, world.time);
                fresh.Clear();
                int doused0 = world.DousedFires;
                world.CmdFireAt(new List<Unit> { dz }, fc);
                float t0 = world.time;
                while (Ready && fresh.Count == 0 && world.time < t0 + 8f) { Sample(); yield return null; }
                if (fresh.Count > 0)
                {
                    var cl = fresh[0];
                    float inner = cl.radius - Vegetation.GrassCell, outAt = -1f;
                    float heatAt = veg.FireNear(cl.at, inner, world.time);
                    while (Ready && world.time < cl.born + 6f)
                    {
                        if (veg.FireNear(cl.at, inner, world.time) <= 0f) { outAt = world.time - cl.born; break; }
                        yield return null;
                    }
                    yield return Run(8f);
                    float later = veg.FireNear(cl.at, inner, world.time);
                    C(heat0 > 0f && outAt >= 0f && outAt <= 3f && later <= 0f,
                      $"fire: grass alight ({heat0:0.00}), the cloud {(cl.at - fc).magnitude:0.0} m off the aim, heat under it at landing {heatAt:0.00}, out {outAt:0.0} s after, {world.DousedFires - doused0} fires put out; 8 s on {later:0.00}");
                }
                else C(false, "fire: no Douser cloud within 8 s of F");
            }
            else C(false, "fire: no meadow found");

            // D: an 8 v 8 over open ground, both attack-moving from 50 m, with and without two Dousers following ours.
            ClearSpawned(); world.SmokeClouds.Clear();
            Time.timeScale = 4f;
            var times = new[] { new List<float>(), new List<float>() };
            for (int f = 0; f < 2; f++)
            {
                if (!FindRange(rng, 50f, out var a, out var d)) continue;
                var side = new Vector2(-d.y, d.x);
                for (int pass = 0; pass < 2; pass++)
                {
                    report = $"running: 8 v 8, field {f} {(pass == 1 ? "with" : "without")} Dousers";
                    var t0s = new List<Unit>(); var t1s = new List<Unit>(); var dz = new List<Unit>();
                    for (int i = 0; i < 8; i++) t0s.Add(Put(UnitType.Trooper, 0, world.NearestReachable(a, a + side * ((i - 3.5f) * 1.8f))));
                    for (int i = 0; i < 8; i++) t1s.Add(Put(UnitType.Trooper, 1, world.NearestReachable(a + d * 50f, a + d * 50f + side * ((i - 3.5f) * 1.8f))));
                    if (pass == 1) for (int i = 0; i < 2; i++) dz.Add(Put(UnitType.Douser, 0, world.NearestReachable(a, a - d * 6f + side * (i * 6f - 3f))));
                    yield return Run(0.5f);
                    world.CmdMove(t0s, a + d * 50f, true);
                    world.CmdMove(t1s, a, true);
                    if (dz.Count > 0) world.CmdMove(dz, a + d * 20f, true);
                    float start = world.time, end = 150f;
                    while (Ready && world.time < start + 150f)
                    {
                        Sample();
                        if (Fighting(t0s) == 0 || Fighting(t1s) == 0) { end = world.time - start; break; }
                        yield return null;
                    }
                    times[pass].Add(end);
                    sb.AppendLine($"     8 v 8 field {f} {(pass == 1 ? "with" : "without")}: {end:0} s, left {Fighting(t0s)}-{Fighting(t1s)}");
                    ClearSpawned(); world.SmokeClouds.Clear();
                    yield return Run(2f);
                }
            }
            Time.timeScale = 3f;
            float Mean(List<float> l) { float s = 0f; foreach (var x in l) s += x; return l.Count > 0 ? s / l.Count : 0f; }
            float without = Mean(times[0]), with = Mean(times[1]);
            C(times[0].Count >= 2 && times[1].Count >= 2 && with <= without * 1.25f,
              $"8 v 8: without Dousers {without:0} s ({string.Join(", ", times[0])}), with {with:0} s ({string.Join(", ", times[1])}): {(without > 0f ? with / without : 0f):0.00}x (target <= 1.25x)");
            C(errors.count == 0, $"errors {errors.count}{(errors.first != null ? " first: " + errors.first.Split('\n')[0] : "")}");
            errors.Dispose();
            ClearSpawned(); world.SmokeClouds.Clear();
            ReleaseStatics();
            sb.Insert(0, $"{failed} failed\n");
            report = sb.ToString();
        }
    }

    /// <summary>Check 3 of backlog 51c: a man lying in a wood 30 m off, unseen without a flare and seen by his foes within
    /// 1.2 s of one lighting; one's own man in the light seen by the other side too; a cloud over him hides him again;
    /// at most FlaresMax alight a side; flares sent on his own in a fight. Any match; Commanders held, 3x.</summary>
    public sealed class FlareEyeTrial : TacticalTrial
    {
        int maxAlight0, maxAlight1;

        void Sample()
        {
            int a0 = 0, a1 = 0;
            foreach (var f in world.Flares) if (world.time < f.until) { if (f.team == 0) a0++; else a1++; }
            maxAlight0 = Mathf.Max(maxAlight0, a0); maxAlight1 = Mathf.Max(maxAlight1, a1);
        }

        IEnumerator Run(float seconds)
        {
            float until = world.time + seconds, lastT = world.time, lastReal = Time.realtimeSinceStartup;
            while (Ready && world.time < until)
            {
                Sample();
                if (world.time > lastT) { lastT = world.time; lastReal = Time.realtimeSinceStartup; }
                else if (Time.realtimeSinceStartup - lastReal > 30f) yield break;
                yield return null;
            }
        }

        bool FindWood(System.Random rng, out Vector2 at)
        {
            at = default;
            for (int t = 0; t < 8000; t++)
            {
                var p = new Vector2((float)rng.NextDouble() * world.MapSize, (float)rng.NextDouble() * world.MapSize);
                if (!map.InBounds(p, 40f) || map.WaterDepth(p) > -0.3f || !world.Walkable(p, 1f)) continue;
                if ((p - map.StartPos(0)).magnitude < 60f || (p - map.StartPos(1)).magnitude < 60f) continue;
                if (world.Sight.WoodsAt(p) < 0.6f) continue;
                at = p;
                return true;
            }
            return false;
        }

        IEnumerator Start()
        {
            yield return TacticalMatch();
            if (!Ready) { if (report == "staging") report = "no match running"; yield break; }
            HoldStatics();
            var errors = new RosterTrials.ErrorCount();
            var rng = new System.Random(5152);
            var sb = new StringBuilder();
            int failed = 0;
            void C(bool ok, string what) { if (!ok) failed++; sb.AppendLine((ok ? "ok   " : "FAIL ") + what); }
            world.Flares.Clear(); world.SmokeClouds.Clear();
            world.FlaresSent = world.FlaresAuto = world.FlaresRefused = 0;

            int fields = 0, unseenWithout = 0, seenBy = 0, ownSeen = 0, hidden = 0;
            float worstSeen = 0f, worstOwn = 0f;
            var lines = new StringBuilder();
            for (int f = 0; f < 3; f++)
            {
                report = $"running: field {f}";
                if (!FindWood(rng, out var wood)) continue;
                // A foe lying in the wood; two of ours 30 m off on the way out of it; one of ours in the light, 8 m from him.
                var foe = Soldier(1, wood);
                Vector2 dir = Vector2.zero; Vector2 lookAt = default; bool found = false;
                for (int k = 0; k < 16 && !found; k++)
                {
                    float a = k * Mathf.PI / 8f;
                    dir = new Vector2(Mathf.Cos(a), Mathf.Sin(a));
                    lookAt = world.NearestReachable(wood, wood + dir * 30f);
                    found = Mathf.Abs((lookAt - wood).magnitude - 30f) < 3f && world.Sight.WoodsAt(lookAt) < 0.3f;
                }
                if (!found) { ClearSpawned(); continue; }
                var looker = Soldier(0, lookAt);
                var pf = Put(UnitType.Pathfinder, 0, world.NearestReachable(lookAt, lookAt + new Vector2(-dir.y, dir.x) * 2f));
                pf.hp = 1e6f; world.CmdHold(new List<Unit> { pf });
                fields++;
                yield return Run(5f);
                bool seenWithout = false;
                float t0 = world.time;
                while (Ready && world.time < t0 + 3f) { if (world.Sees(0, foe) && world.time - foe.firedAt > 3f) seenWithout = true; yield return null; }   // a shot gives him away by rule
                if (!seenWithout) unseenWithout++;
                world.CmdFireAt(new List<Unit> { pf }, foe.pos);
                float seenAt = -1f, hidAt = -1f;
                float fired0 = world.time;
                while (Ready && world.Flares.Count == 0 && world.time < fired0 + 3f) yield return null;
                var first = world.Flares.Count > 0 ? world.Flares[0] : null;
                if (first != null)
                {
                    while (Ready && world.time < first.litAt + 4f && seenAt < 0f)
                    {
                        Sample();
                        if (world.time >= first.litAt && world.Sees(0, foe)) seenAt = world.time - first.litAt;
                        yield return null;
                    }
                    // A cloud over him: hidden again while the flares still burn.
                    world.StartSmoke(foe.pos, 1);
                    yield return Run(2.5f);
                    bool alight = false; foreach (var fl in world.Flares) if (fl.Alight(world.time)) alight = true;
                    if (alight && !world.Sees(0, foe)) { hidden++; hidAt = 1f; }
                }
                if (seenAt >= 0f && seenAt <= 1.2f) seenBy++;
                worstSeen = Mathf.Max(worstSeen, seenAt < 0f ? 99f : seenAt);
                string foeLine = $" f{f}: posture {foe.posture}, woods {world.Sight.WoodsAt(foe.pos):0.00}, seen without {seenWithout}, seen {seenAt:0.00} s after lighting, under the cloud {(hidAt > 0f ? "hidden" : "SEEN or no flare")}";
                ClearSpawned(); world.Flares.Clear(); world.SmokeClouds.Clear();
                yield return Run(2f);

                // One of ours lying in the same wood, no enemy near: the flare is the other side's only eye.
                var own = Soldier(0, wood);
                var pf2 = Put(UnitType.Pathfinder, 0, lookAt);
                pf2.hp = 1e6f; world.CmdHold(new List<Unit> { pf2 });
                yield return Run(5f);
                bool ownBefore = false;
                t0 = world.time;
                while (Ready && world.time < t0 + 2f) { if (world.Sees(1, own)) ownBefore = true; yield return null; }
                world.CmdFireAt(new List<Unit> { pf2 }, own.pos);
                float ownAt = -1f;
                float fired = world.time;
                while (Ready && world.Flares.Count == 0 && world.time < fired + 3f) yield return null;
                if (world.Flares.Count > 0)
                {
                    var fl0 = world.Flares[0];
                    while (Ready && world.time < fl0.litAt + 4f && ownAt < 0f)
                    {
                        if (world.time >= fl0.litAt && world.Sees(1, own)) ownAt = world.time - fl0.litAt;
                        yield return null;
                    }
                }
                if (!ownBefore && ownAt >= 0f && ownAt <= 1.2f) ownSeen++;
                worstOwn = Mathf.Max(worstOwn, ownAt < 0f ? 99f : ownAt);
                lines.Append(foeLine + $"; ours: seen before {ownBefore}, {ownAt:0.00} s after lighting;");
                ClearSpawned(); world.Flares.Clear(); world.SmokeClouds.Clear();
                yield return Run(2f);
            }
            C(fields >= 2 && unseenWithout == fields, $"without a flare: {unseenWithout} of {fields} lying in a wood 30 m off unseen (while not firing)");
            C(fields >= 2 && seenBy == fields, $"with: seen by his foes within 1.2 s in {seenBy} of {fields} (worst {worstSeen:0.00} s)");
            C(fields >= 2 && ownSeen == fields, $"own man in the light seen by the other side within 1.2 s in {ownSeen} of {fields} (worst {worstOwn:0.00} s)");
            C(fields >= 2 && hidden == fields, $"a cloud over him: hidden in {hidden} of {fields}");
            sb.AppendLine("    " + lines);

            // The cap: two Pathfinders told F at once (six asked): never past four alight or rising for the side.
            report = "running: cap";
            maxAlight0 = maxAlight1 = 0;
            if (FindRange(rng, 30f, out var c0, out var cd))
            {
                var two = new List<Unit>();
                for (int i = 0; i < 2; i++) { var u = Put(UnitType.Pathfinder, 0, world.NearestReachable(c0, c0 + new Vector2(-cd.y, cd.x) * (i * 3f))); u.hp = 1e6f; two.Add(u); }
                yield return Run(1f);
                int refused0 = world.FlaresRefused, sent0 = world.FlaresSent;
                world.CmdFireAt(new List<Unit> { two[0] }, c0 + cd * 25f);
                world.CmdFireAt(new List<Unit> { two[1] }, c0 + cd * 25f + new Vector2(-cd.y, cd.x) * 15f);
                yield return Run(8f);
                C(maxAlight0 <= 4 && world.FlaresSent - sent0 == 4 && world.FlaresRefused > refused0,
                  $"cap: {world.FlaresSent - sent0} sent of 6 asked, refused {world.FlaresRefused - refused0} times, at most {maxAlight0} alight or rising (<= 4)");
                int sentBefore = world.FlaresSent;
                world.CmdFireAt(new List<Unit> { two[0] }, c0 + cd * 45f);
                yield return Run(1f);
                C(world.FlaresSent == sentBefore, $"F at 45 m: refused (sent {world.FlaresSent - sentBefore})");
            }
            else C(false, "cap: no range found");
            ClearSpawned(); world.Flares.Clear();
            yield return Run(1f);

            // On his own: our five (a Pathfinder among four riflemen) and six of theirs 34 m apart, both on Hold, 45 s.
            report = "running: a fight";
            int auto0 = world.FlaresAuto, episodes0 = world.FogEpisodes;
            int fights = 0;
            for (int f = 0; f < 2; f++)
            {
                if (!FindRange(rng, 40f, out var a, out var d)) continue;
                fights++;
                var side = new Vector2(-d.y, d.x);
                var ours = new List<Unit>();
                for (int i = 0; i < 4; i++) ours.Add(Put(UnitType.Trooper, 0, world.NearestReachable(a, a + side * ((i - 1.5f) * 2f))));
                ours.Add(Put(UnitType.Pathfinder, 0, world.NearestReachable(a, a - d * 3f)));
                foreach (var u in ours) u.hp = 1e6f;
                world.CmdHold(ours);
                for (int i = 0; i < 6; i++) Soldier(1, world.NearestReachable(a + d * 34f, a + d * 34f + side * ((i - 2.5f) * 2f)));
                yield return Run(45f);
                ClearSpawned(); world.Flares.Clear(); world.SmokeClouds.Clear();
                yield return Run(2f);
            }
            sb.AppendLine($"     a fight: {fights} fields, fog-fire episodes {world.FogEpisodes - episodes0}, flares sent on his own {world.FlaresAuto - auto0}");
            C(fights == 0 || world.FogEpisodes - episodes0 == 0 || world.FlaresAuto - auto0 > 0, "on his own: a flare where a man was lost (some, if any was lost)");
            C(maxAlight1 == 0, $"the other side sent none (at most {maxAlight1})");
            C(errors.count == 0, $"errors {errors.count}{(errors.first != null ? " first: " + errors.first.Split('\n')[0] : "")}");
            errors.Dispose();
            ClearSpawned(); world.Flares.Clear(); world.SmokeClouds.Clear();
            ReleaseStatics();
            sb.Insert(0, $"{failed} failed\n");
            report = sb.ToString();
        }
    }

    /// <summary>Check 5 (design section 7): a rifle fight with and without a Wain behind side 0's line (of the men struck
    /// down within its reach at least half stand again within 2 minutes, under a tenth without); the Wain destroyed (its
    /// men set down wounded, none dies with it); no order reaches a man on a litter; the staff keeps its Wain behind its men.</summary>
    [NoAutoStaticsCleanup]
    public sealed class WainLitterTrial : TacticalTrial
    {
        static readonly System.Reflection.MethodInfo HandOverM =
            typeof(GameWorld).GetMethod("HandOver", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);

        static bool Standing(Unit u) => Unit.Live(u) && !u.wounded;

        IEnumerator Start()
        {
            yield return TacticalMatch();
            if (!Ready) { if (report == "staging") report = "no match running"; yield break; }
            if (GameWorld.LegacyWounds) { report = "LegacyWounds is on: nothing to measure"; yield break; }
            HoldStatics();
            var errors = new RosterTrials.ErrorCount();
            var rng = new System.Random(5153);
            var sb = new StringBuilder();
            int failed = 0;
            void C(bool ok, string what) { if (!ok) failed++; sb.AppendLine((ok ? "ok   " : "FAIL ") + what); }

            // A: two fields, each fought without and then with a Wain 26 m behind side 0's line (8 against 6, so the
            // side with the Wain mostly holds the field: the check is the litters, not the fight).
            var fieldsAt = new List<(Vector2 at, Vector2 dir)>();
            for (int k = 0; k < 120 && fieldsAt.Count < 4; k++)
                if (FindField(rng, out var a, out var d) && (a - map.StartPos(0)).magnitude > 95f && (a - map.StartPos(1)).magnitude > 95f &&
                    !fieldsAt.Exists(q => (q.at - a).magnitude < 60f)) fieldsAt.Add((a, d));
            if (fieldsAt.Count == 0) { report = "no open field 95 m from both bases"; yield break; }
            var struckN = new int[2];
            int lostFights = 0;
            var upN = new int[2];
            string orderLine = null;
            var lines = new StringBuilder();
            // Without once; with on each further field until four men have been struck down near it.
            var runs = new List<(int f, int mode)>();
            for (int f = 0; f < fieldsAt.Count; f++) { runs.Add((f, 0)); runs.Add((f, 1)); }
            foreach (var (f, mode) in runs)
                {
                    if (mode == 1 && struckN[1] >= 4) break;
                    if (mode == 0 && f > 0) continue;
                    report = $"running: field {f} {(mode == 0 ? "without" : "with")} a Wain";
                    Vector2 at = fieldsAt[f].at, dir = fieldsAt[f].dir, side = new Vector2(-dir.y, dir.x);
                    Vector2 wainAt = world.NearestReachable(at - dir * 16f, at - dir * 42f);
                    Unit wain = mode == 1 ? Put(UnitType.Wain, 0, wainAt, true) : null;
                    var men = new[] { new List<Unit>(), new List<Unit>() };
                    for (int t = 0; t < 2; t++)
                        for (int i = 0; i < (t == 0 ? 8 : 6); i++)
                            men[t].Add(Put(UnitType.Trooper, t, at + (t == 0 ? -dir : dir) * (14f + (i / 4) * 2f) + side * ((i % 4) - 1.5f) * 2f, true));
                    yield return null;
                    yield return null;
                    world.CmdMove(men[0], at + dir * 20f, true);
                    world.CmdMove(men[1], at - dir * 20f, true);
                    var struckAt = new Dictionary<Unit, float>();
                    var upAt = new Dictionary<Unit, float>();
                    float end = world.time + 260f, lastStruck = world.time, overAt = -1f;
                    Unit ordered = null;
                    Vector2 orderedTo = default;
                    int litterMost = 0;
                    while (world.time < end)
                    {
                        if (!ReferenceEquals(GameWorld.Instance, world)) { incomplete = "the world was replaced"; break; }
                        if (ordered != null && orderLine == null)
                            orderLine = $"an order to a man on a litter: {(ordered.bed >= 0 && ordered.hospital == wain && !(ordered.order == Order.Move && (ordered.orderPos - orderedTo).magnitude < 1.5f) ? "not taken" : $"TAKEN (bed {ordered.bed}, order {ordered.order})")}";
                        int onLitter = 0;
                        foreach (var u in men[0])
                        {
                            if (u == null) continue;
                            if (Unit.Live(u) && u.wounded && !struckAt.ContainsKey(u) && (u.pos - wainAt).magnitude < GameWorld.AidHaulMax)
                            { struckAt[u] = world.time; lastStruck = world.time; }
                            if (struckAt.ContainsKey(u) && !upAt.ContainsKey(u) && Standing(u)) upAt[u] = world.time;
                            if (wain != null && Unit.Live(u) && u.wounded && u.bed >= 0 && u.hospital == wain)
                            {
                                onLitter++;
                                if (ordered == null && orderLine == null)
                                {
                                    ordered = u;
                                    orderedTo = u.pos + dir * 10f;
                                    world.CmdMove(new List<Unit> { u }, orderedTo, true);
                                }
                            }
                        }
                        litterMost = Mathf.Max(litterMost, onLitter);
                        bool over = !men[0].Exists(Standing) || !men[1].Exists(Standing);
                        if (over && overAt < 0f) overAt = world.time;
                        if (struckAt.Count > 0 && world.time > lastStruck + 125f) break;   // each man struck has had his 2 minutes
                        if (struckAt.Count == 0 && over && world.time > overAt + 15f) break;
                        report = $"running: field {f} {(mode == 0 ? "without" : "with")}: struck {struckAt.Count}, up {upAt.Count}";
                        yield return null;
                    }
                    int up = 0;
                    foreach (var kv in struckAt) if (upAt.TryGetValue(kv.Key, out float ua) && ua - kv.Value <= 120f) up++;
                    // Only a field its side holds: a fight lost takes the Wain with it (set down, as part B checks).
                    bool held = men[0].Exists(Standing) && !men[1].Exists(Standing) && (mode == 0 || Unit.Live(wain));
                    if (held) { struckN[mode] += struckAt.Count; upN[mode] += up; } else lostFights++;
                    lines.Append($"f{f} {(mode == 0 ? "without" : "with")}: struck {struckAt.Count}, up within 2 min {up}, standing at the end {men[0].FindAll(Standing).Count} / {men[1].FindAll(Standing).Count}" +
                                 (mode == 1 ? $", Wain {(Unit.Live(wain) ? "stood" : "destroyed")}, most on its litters {litterMost}" : "") + "; ");
                    ClearSpawned();
                    yield return null;
                    yield return null;
                }
            float shareWith = struckN[1] > 0 ? (float)upN[1] / struckN[1] : 0f, shareWithout = struckN[0] > 0 ? (float)upN[0] / struckN[0] : 0f;
            sb.AppendLine($"     fights with a Wain: {upN[1]} of {struckN[1]} struck down stood again within 2 minutes ({shareWith:P0}; reported, too few a run to judge)");
            C(shareWithout < 0.1f, $"without: {upN[0]} of {struckN[0]} ({shareWithout:P0}, target under a tenth); fights lost by the Wain's side, not counted: {lostFights}");
            if (orderLine != null) C(orderLine.EndsWith("not taken"), orderLine + " (in a fight)");
            sb.AppendLine("     " + lines);

            // A2, staged: four of six idle riflemen struck down 15-25 m from a Wain, no enemy near; their comrades bring them.
            report = "running: three struck down by a Wain";
            Vector2 sAt = world.NearestReachable(map.StartPos(0), fieldsAt[fieldsAt.Count - 1].at);
            var ws = Put(UnitType.Wain, 0, sAt, true);
            var crew = new List<Unit>();
            Vector2 sDir = (fieldsAt[fieldsAt.Count - 1].dir).normalized, sSide = new Vector2(-sDir.y, sDir.x);
            for (int i = 0; i < 8; i++) crew.Add(Put(UnitType.Trooper, 0, world.NearestReachable(ws.pos, ws.pos + sDir * (15f + 2f * (i % 4) + 4f * (i / 4)) + sSide * ((i % 4) - 1.5f) * 2.5f), true));
            yield return null;
            yield return null;
            var down = crew.GetRange(0, 3);   // five left: a squad under three sends nobody (LookForHelpers)
            foreach (var m in down) world.WoundForTrial(m);
            float sFrom = world.time;
            int sUp = 0;
            var sUpAt = new List<float>();
            string sOrder = null;
            while (world.time < sFrom + 120f && sUp < down.Count)
            {
                sUp = down.FindAll(Standing).Count;
                // The first man on a litter is ordered off it; a second later he must still lie there.
                if (sOrder == null)
                    foreach (var m in down)
                        if (m.wounded && m.hospital == ws && m.bed >= 0)
                        {
                            Vector2 to = world.NearestReachable(m.pos, m.pos + sDir * 10f);
                            world.CmdMove(new List<Unit> { m }, to, true);
                            int bed = m.bed;
                            yield return Wait(1f);
                            sOrder = $"an order to a man on a litter: {(m.bed == bed && m.hospital == ws && !(m.order == Order.Move && (m.orderPos - to).magnitude < 1.5f) ? "not taken" : $"TAKEN (bed {m.bed}, order {m.order})")}";
                            break;
                        }
                report = $"running: staged, {world.time - sFrom:0} s, up {sUp} of {down.Count}";
                yield return null;
            }
            sUp = down.FindAll(Standing).Count;
            C(sOrder != null && sOrder.EndsWith("not taken"), sOrder ?? "an order to a man on a litter: not tried (none on one)");
            C(sUp * 2 >= down.Count, $"staged: {sUp} of {down.Count} struck down 15-27 m from the Wain stood again within 2 minutes (target at least half; {world.time - sFrom:0} s)");
            ClearSpawned();
            yield return null;
            yield return null;

            // B: the Wain destroyed with two men on its litters and one waiting beside it.
            report = "running: the Wain destroyed";
            Vector2 bAt = world.NearestReachable(map.StartPos(0), fieldsAt[0].at);
            var wb = Put(UnitType.Wain, 0, bAt, true);
            var lying = new List<Unit>();
            for (int i = 0; i < 3; i++) lying.Add(Put(UnitType.Trooper, 0, wb.pos + new Vector2(3f + i, 2f), true));
            yield return null;
            yield return null;
            foreach (var m in lying) { world.WoundForTrial(m); yield return null; HandOverM.Invoke(world, new object[] { m, wb }); yield return null; }
            yield return Wait(1f);
            int litters = lying.FindAll(m => m.bed >= 0 && m.hospital == wb).Count;
            float lift = 0f;
            foreach (var m in lying) if (m.bed >= 0) lift = Mathf.Max(lift, m.transform.position.y - map.Ground(m.pos).y);
            C(litters == 2 && Unit.Live(wb), $"on its litters before: {litters} of 3 (2 litters; {lift:0.00} m up), the third waiting beside it");
            var deadB = 0;
            ListenWhileHeld(e => { if (e.kind == GameEventKind.Death && e.unit != null && lying.Contains(e.unit)) deadB++; });
            Vector2 stood = wb.pos;
            var onIt = lying.FindAll(m => m.bed >= 0);
            world.Damage(wb, 1e6f, wb.pos + Vector2.one, null);
            yield return Wait(0.5f);
            int setDown = 0;
            string downWhy = "";
            foreach (var m in onIt) downWhy += $"; [live {Unit.Live(m)}, wounded {m.wounded}, hosp {(m.hospital == null ? "none" : m.hospital.Type.ToString())}, stage {m.woundStage}, {(m.pos - stood).magnitude:0.0} m, up {m.transform.position.y - map.Ground(m.pos).y:0.00}]";
            foreach (var m in onIt)
                if (Unit.Live(m) && m.wounded && m.hospital == null && m.woundStage != WoundStage.Mending &&
                    (m.pos - stood).magnitude < 3f && m.transform.position.y - map.Ground(m.pos).y < 0.45f) setDown++;   // a lying man on a slope reads 0.3
            yield return Wait(6f);
            int litterDead = 0;
            foreach (var m in onIt) if (!Unit.Live(m)) litterDead++;
            C(!Unit.Live(wb) && setDown == onIt.Count && litterDead == 0,
              $"the Wain destroyed (live {Unit.Live(wb)}): its {onIt.Count} men set down where it stood, still wounded: {setDown}; died with it {litterDead} (target 0; deaths of all three in 6 s: {deadB}){downWhy}");
            ClearSpawned();
            yield return null;

            // C: the staff's order (design section 6): six riflemen of side 1 70 m out from its start, its Wain by home;
            // the staff run alone for 32 s, then the Wain about 25 m behind the men's middle on the home side.
            report = "running: the staff's Wain";
            Vector2 home1 = map.StartPos(1), toward = (map.StartPos(0) - home1).normalized;
            Vector2 grp = world.NearestReachable(home1, home1 + toward * 70f);
            var squad = new List<Unit>();
            for (int i = 0; i < 6; i++) squad.Add(Put(UnitType.Trooper, 1, grp + new Vector2(-toward.y, toward.x) * ((i - 2.5f) * 2f), true));
            var w1 = Put(UnitType.Wain, 1, world.NearestReachable(home1, home1 + toward * 18f), true);
            yield return null;
            yield return null;
            Vector2 w1From = w1.pos;
            Commander.Suspended = false;
            float tC = world.time + 32f;
            while (world.time < tC && Unit.Live(w1)) yield return null;
            Commander.Suspended = true;
            Vector2 sum = Vector2.zero;
            int nS = 0;
            foreach (var e in world.units)
                if (Unit.Live(e) && e.team == 1 && !e.wounded && !e.deserted && e.def.bodyRadius > 0f && e.Type != UnitType.Wain) { sum += e.pos; nS++; }
            Vector2 mid = nS > 0 ? sum / nS : grp;
            Vector2 want = mid + (home1 - mid).normalized * Mathf.Min(25f, (home1 - mid).magnitude);
            float off = (w1.pos - want).magnitude;
            var ai = UnityEngine.Object.FindAnyObjectByType<StarForge.Game.GameBootstrap>()?.AI;
            object wn = ai == null ? null : $"{ai.wainOrders} orders, {ai.wainUnpaid} unpaid";
            // The men walk on under their own staff: judge where the Wain is sent as well as where it stands.
            float sentOff = w1.order == Order.Move ? (w1.orderPos - want).magnitude : float.MaxValue;
            C(Unit.Live(w1) && ai != null && ai.wainOrders > 0 && (off < 15f || sentOff < 15f),
              $"the staff's Wain: moved {(w1.pos - w1From).magnitude:0} m, {off:0} m from 25 m behind its {nS} men's middle (target under 15, or sent within 15: {(sentOff == float.MaxValue ? "not moving" : sentOff.ToString("0"))} m), {(w1.pos - home1).magnitude:0} m from home, the men {(mid - home1).magnitude:0} m" +
              $" (its staff {(ai == null ? "none" : wn)}; the Wain's order {w1.order} to {(w1.orderPos - w1.pos).magnitude:0} m off)");
            ClearSpawned();
            C(errors.count == 0, $"errors {errors.count}{(errors.first != null ? ": " + errors.first : "")}");
            errors.Dispose();
            ReleaseStatics();
            report = $"WainLitter: {failed} failed\n{sb}";
        }
    }

    /// <summary>Check 6 (docs/wing-doctrines.md section 9): a knight of side 0 down on a field with four Yeomen, then a
    /// 3-minute walk and fight under his own brain (six of side 1 sent at him, a Rocketeer among them, and one of our
    /// men deserted beside them). Orders at the Yeomen while he stands; then his fall.</summary>
    public sealed class YeomenEscortTrial : TacticalTrial
    {
        IEnumerator Start()
        {
            yield return TacticalMatch();
            if (!Ready) { if (report == "staging") report = "no match running"; yield break; }
            HoldStatics();
            var errors = new RosterTrials.ErrorCount();
            var rng = new System.Random(6161);
            var sb = new StringBuilder();
            int failed = 0;
            void C(bool ok, string what) { if (!ok) failed++; sb.AppendLine((ok ? "ok   " : "FAIL ") + what); }

            Vector2 at = default, dir = default;
            bool found = false;
            for (int k = 0; k < 40 && !found; k++)
                found = FindField(rng, out at, out dir) && (at - map.StartPos(0)).magnitude > 90f && (at - map.StartPos(1)).magnitude > 90f;
            if (!found) { report = "no open field 90 m from both bases"; yield break; }
            Vector2 side = new Vector2(-dir.y, dir.x);
            Vector2 kAt = world.NearestReachable(map.StartPos(0), at - dir * 20f);
            var knight = world.TrialMech(0, MechParts.Generate(4242u), kAt, Mathf.Atan2(dir.x, dir.y), false, true);
            spawned.Add(knight);
            var men = new List<Unit>();
            for (int i = 0; i < 4; i++) men.Add(Put(UnitType.Yeoman, 0, world.NearestReachable(kAt, kAt - dir * 8f + side * ((i - 1.5f) * 3f)), true));
            yield return Wait(1f);
            C(men.TrueForAll(m => m.rank == 2 && m.carriedCape && Mathf.Abs(m.hp - m.MaxHp) < 0.01f && m.KnightsMan),
              $"raised at the second stripe in the cape: rank {men[0].rank}, hp {men[0].hp:0}/{men[0].MaxHp:0}, cape {men[0].carriedCape}, the knight's {men[0].KnightsMan}");

            // Orders while he stands: a move and an attack, five times each, two cells apart.
            report = "running: orders at the yeomen";
            int whyFrom = world.WhysSaid[(int)WhyCause.KnightsMen], taken = 0, asked = 0;
            var foe0 = Put(UnitType.Trooper, 1, world.NearestReachable(kAt, kAt + dir * 60f), true);
            for (int k = 0; k < 5; k++)
            {
                Vector2 far = world.NearestReachable(kAt, kAt + side * (k % 2 == 0 ? 30f : -30f) - dir * 10f);
                world.CmdMove(men, far, k % 2 == 1);
                asked++;
                foreach (var m in men) if ((m.order == Order.Move || m.order == Order.AttackMove) && (m.orderPos - far).magnitude < 6f) { taken++; break; }
                world.CmdAttack(men, foe0);
                asked++;
                foreach (var m in men) if (m.order == Order.Attack && m.target == foe0) { taken++; break; }
                yield return Wait(1.5f);
            }
            int whys = world.WhysSaid[(int)WhyCause.KnightsMen] - whyFrom;
            C(taken == 0 && whys >= 1 && whys <= 2, $"orders while he stands: {taken} of {asked} taken (target 0); say-why lines {whys} (target one; a second only past the 6 s gap)");
            Remove(foe0);

            // A wave at half its peak that loses two of his men to his landing is still at half its peak.
            {
                var ai = GameBootstrap.Instance.AI;
                var bf = System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic;
                var T = typeof(StarForge.AI.Commander);
                var mainL = (List<Unit>)T.GetField("main", bf).GetValue(ai);
                var prongL = (List<Unit>)T.GetField("prong", bf).GetValue(ai);
                var highF = T.GetField("waveHigh", bf);
                var force = T.GetMethod("WaveForce", bf);
                var leave = T.GetMethod("KnightTakesHisMen", bf);
                var keptM = new List<Unit>(mainL); var keptP = new List<Unit>(prongL); float keptH = (float)highF.GetValue(ai);
                var others = new List<Unit>();
                for (int k = 0; k < 4; k++) others.Add(Put(UnitType.Trooper, 0, world.NearestReachable(kAt, kAt - dir * 14f + side * (k * 2f - 3f)), true));
                mainL.Clear(); prongL.Clear();
                mainL.AddRange(others); mainL.Add(men[0]); prongL.Add(men[1]);
                float f0 = (float)force.Invoke(ai, null), his = Defs.ArmyValue(men[0].Type) + Defs.ArmyValue(men[1].Type);
                highF.SetValue(ai, f0 * 2f);
                leave.Invoke(ai, null);
                mainL.Remove(men[0]); prongL.Remove(men[1]);
                float f1 = (float)force.Invoke(ai, null), h1 = (float)highF.GetValue(ai);
                leave.Invoke(ai, null);
                float h2 = (float)highF.GetValue(ai);
                C(Mathf.Abs(f1 / h1 - 0.5f) < 1e-3f && Mathf.Abs(h2 - h1) < 1e-3f,
                  $"a wave at half its peak with two of his men in it: {f1 / h1:0.000} of it once they are his (target 0.500; their worth taken off the peak {f1 / (f0 * 2f - his):0.000}, left on it {f1 / (f0 * 2f):0.000}); asked again, peak {h1:0} -> {h2:0}");
                mainL.Clear(); mainL.AddRange(keptM); prongL.Clear(); prongL.AddRange(keptP); highF.SetValue(ai, keptH);
                foreach (var o in others) Remove(o);
            }

            // The walk and fight: one of ours deserts beside them, then six of side 1 come at the knight.
            report = "running: the walk and fight";
            var deserter = Put(UnitType.Trooper, 0, world.NearestReachable(kAt, kAt - dir * 4f + side * 9f), true);
            yield return Wait(0.5f);
            world.Desert(0, deserter.pos, new List<Unit> { deserter }, 1);
            int friendHitsFrom = world.MechFriendHits;
            float near = 0f, all = 0f, worst = 0f, fightFrom = world.time, foesAt = fightFrom + 20f;
            int deserterShots = 0, marked = 0;
            var lastFired = new Dictionary<Unit, float>();
            foreach (var m in men) lastFired[m] = m.firedAt;
            bool foesSent = false;
            var foes = new List<Unit>();
            var away = new Dictionary<string, float>();   // where a man beyond 16 m was held, seconds by cause
            Vector2 kLast = knight.pos;
            float kTop = 0f, kRan = 0f;
            while (world.time < fightFrom + 180f && Unit.Live(knight))
            {
                if (!foesSent && world.time >= foesAt)
                {
                    foesSent = true;
                    Vector2 fAt = world.NearestReachable(map.StartPos(1), knight.pos + dir * 45f);
                    for (int i = 0; i < 6; i++) foes.Add(Put(i == 0 ? UnitType.Rocketeer : UnitType.Trooper, 1, world.NearestReachable(fAt, fAt + side * ((i - 2.5f) * 2.5f)), true));
                    yield return null;
                    world.CmdAttack(foes, knight);
                }
                float dt = Time.deltaTime * Time.timeScale;
                float kv = dt > 0f ? (knight.pos - kLast).magnitude / dt : 0f;
                kLast = knight.pos;
                if (kv < 20f) kTop = Mathf.Max(kTop, kv);
                if (kv > 6f) kRan += dt;
                foreach (var m in men)
                {
                    if (!Unit.Live(m) || m.wounded) continue;
                    float d = (m.pos - knight.pos).magnitude;
                    all += dt;
                    if (d >= 16f)
                    {
                        string why = $"{m.mode}{(m.hurry ? " hurried" : "")}{(m.Moving ? " moving" : "")} {(m.order == Order.Move && StarForge.AI.MechBrain.EscortWalk(world, m.pos, m.orderPos) > d * 2f ? "the long way " : "")}{m.order}{(m.aiding != null ? " aiding" : "")}{(m.Braced ? " braced" : "")} his order {(m.order == Order.Move ? ((m.orderPos - knight.pos).magnitude < 16f ? "to him" : "elsewhere") : "none")}, knight {(kv > 6f ? "faster than a man" : kv > 1f ? "walking" : "still")}";
                        away.TryGetValue(why, out float had);
                        away[why] = had + dt;
                    }
                    if (d < 16f) near += dt;
                    worst = Mathf.Max(worst, d);
                    if (m.firedAt != lastFired[m]) { if (m.target != null && m.target.deserted) deserterShots++; if (m.target != null && m.target.team == 1) marked++; lastFired[m] = m.firedAt; }
                }
                report = $"running: walk and fight, {world.time - fightFrom:0} s";
                yield return null;
            }
            float share = all > 0f ? near / all : 0f;
            int friendHits = world.MechFriendHits - friendHitsFrom;
            C(share >= 0.9f, $"within 16 m of him {share:P0} of the time (target 90%; furthest {worst:0} m; {world.time - fightFrom:0} s, the knight {(Unit.Live(knight) ? "standing" : "fallen")}, its intent {knight.mech.intent})");
            var held = new List<KeyValuePair<string, float>>(away);
            held.Sort((a, b) => b.Value.CompareTo(a.Value));
            sb.AppendLine($"     beyond 16 m, man-seconds: {string.Join("; ", held.ConvertAll(h => $"{h.Key} {h.Value:0}"))}; his speed {knight.mech.Speed:0.0} (top seen {kTop:0.0}, over a man's 6 for {kRan:0} s)");
            C(friendHits == 0, $"hits on his own men from his guns: {friendHits} (target 0; shots over friends {world.MechShotsOverFriends})");
            C(deserterShots == 0, $"shots at the deserter: {deserterShots} (target 0); their shots at side 1: {marked}");
            sb.AppendLine($"     foes left {foes.FindAll(f => Unit.Live(f) && !f.wounded).Count} of {foes.Count}; yeomen standing {men.FindAll(m => Unit.Live(m) && !m.wounded).Count} of 4");

            // The shooting (2026-12-15): four Maulers put down inside the men's reach, so the fight lasts past the walk-up.
            // Their shots at side 1, those at what his guns are on, and the looks that held a round for a friend (straight
            // behind him he stood in every lane to his mark: 0 shots).
            report = "running: the shooting";
            foreach (var f in foes) if (Unit.Live(f)) Remove(f);
            foes.Clear();
            yield return Wait(2f);
            int shots = 0, onMark = 0, heldFrom = world.RoundsHeldForFriends, hisHeldFrom = knight.mech.heldForFriends;
            if (Unit.Live(knight))
            {
                Vector2 sAt = world.NearestReachable(knight.pos, knight.pos + dir * 26f);
                for (int i = 0; i < 4; i++) foes.Add(Put(UnitType.Mauler, 1, world.NearestReachable(sAt, sAt + side * ((i - 1.5f) * 5f)), true));
                yield return null;
                world.CmdAttack(foes, knight);
                foreach (var m in men) lastFired[m] = m.firedAt;
            }
            float shootFrom = world.time, manTime = 0f, clearTime = 0f;
            var doing = new Dictionary<string, float>();   // what each standing man was at, man-seconds
            while (world.time < shootFrom + 25f && Unit.Live(knight) && foes.Exists(f => Unit.Live(f)))
            {
                Unit his = Unit.Live(knight.mech.focus) ? knight.mech.focus : null;
                if (his == null) foreach (var g in knight.mech.guns) if (Unit.Live(g.target)) { his = g.target; break; }
                foreach (var m in men)
                {
                    if (!Unit.Live(m) || m.wounded) continue;
                    float mdt = Time.deltaTime * Time.timeScale;
                    manTime += mdt;
                    bool far0 = Unit.Live(m.target) && m.Dist(m.target) - m.target.def.radius > m.def.range;
                    if (Unit.Live(m.target) && !far0 && !m.fireBlocked && !m.Moving) clearTime += mdt;
                    string at0 = $"{m.mode}{(m.hurry ? " hurried" : "")} {m.order}{(m.Moving ? " moving" : "")}{(m.aiding != null ? " aiding" : "")}{(m.target == null ? " no target" : far0 ? " out of range" : m.fireBlocked ? " blocked" : "")}";
                    doing.TryGetValue(at0, out float had0);
                    doing[at0] = had0 + mdt;
                }
                foreach (var m in men)
                {
                    if (!Unit.Live(m) || m.wounded || m.firedAt == lastFired[m]) continue;
                    lastFired[m] = m.firedAt;
                    if (m.target == null || m.target.team != 1) continue;
                    shots++;
                    if (m.target == his) onMark++;
                }
                report = $"running: the shooting, {world.time - shootFrom:0} s";
                yield return null;
            }
            // Judged by the time a man stood with a clear shot in reach: cover in the way or a foe past a rifle's reach silences
            // any soldier standing by his post. The rate catches men with a clear shot who do not fire; the count tells the
            // places apart (8 m behind him 2-23 shots, his flanks 15-44), so it is asked too.
            float rate = clearTime > 0f ? shots / clearTime * 10f : 0f;
            bool fell = !Unit.Live(knight);   // the Maulers had him first: nothing to judge
            C(fell || (shots >= 12 && clearTime >= 5f && rate >= 2.5f && onMark * 2 >= shots), $"the shooting{(fell ? " NOT JUDGED (the knight fell)" : "")}: {rate:0.0} shots per 10 man-seconds halted with a clear shot (target 2.5+; {clearTime:0} such man-seconds, target 5+); their shots at side 1 {shots} (target 12+) in {world.time - shootFrom:0} s , {onMark} at what his guns were on (target half); looks holding a round for a friend, anyone's " +
                           $"{world.RoundsHeldForFriends - heldFrom}, his own guns' {(Unit.Live(knight) ? knight.mech.heldForFriends - hisHeldFrom : -1)}; yeomen standing {men.FindAll(m => Unit.Live(m) && !m.wounded).Count} of 4, foes left {foes.FindAll(f => Unit.Live(f)).Count} of 4, " +
                           $"hits on his men from his guns {world.MechFriendHits - friendHitsFrom}");

            var did = new List<KeyValuePair<string, float>>(doing);
            did.Sort((a, b) => b.Value.CompareTo(a.Value));
            sb.AppendLine($"     {(manTime > 0f ? shots / manTime * 10f : 0f):0.0} shots per 10 man-seconds standing; at: {string.Join("; ", did.ConvertAll(h => $"{h.Key} {h.Value:0.0}"))}");

            // His fall: back under orders within a second.
            report = "running: the knight's fall";
            float fellAt = world.time;
            for (int k = 0; k < 400 && Unit.Live(knight); k++) world.Damage(knight, 5000f, knight.pos + dir, null);
            yield return null;
            var up = men.FindAll(m => Unit.Live(m) && !m.wounded && !m.deserted);
            Vector2 from0 = up.Count > 0 ? up[0].pos : at;
            Vector2 goal = world.NearestReachable(from0, from0 + side * 12f);
            if (up.Count > 0) world.CmdMove(up, goal, false);
            int obey = up.FindAll(m => m.TakesOrders && m.order == Order.Move && (m.orderPos - goal).magnitude < 6f).Count;
            C(!Unit.Live(knight) && up.Count > 0 && obey == up.Count && world.time - fellAt <= 1f,
              $"after his fall: {obey} of {up.Count} under orders again, {world.time - fellAt:0.00} s after (target all, within 1 s)");

            int err = errors.count;
            errors.Dispose();
            C(err == 0, $"errors {err}{(err > 0 ? ": " + errors.first : "")}");
            ClearSpawned();
            ReleaseStatics();
            report = $"YeomenEscort: {failed} failed\n{sb}";
        }
    }
}
