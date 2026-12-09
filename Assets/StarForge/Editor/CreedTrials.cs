// CreedTrials.cs -- the wings' doctrines (World/WingCreed, backlog 51; docs/wing-doctrines.md section 7, checks 1, 7, 8, 10).
//   Knight (edit mode, check 8): the knight's leans as pure functions over 4 wings (and none) x 8 orders x 3 tempers --
//     petitions (a staged odds band through MechBrain's own need and compliance: sensible x 1.0-1.6 of the margin,
//     reckless 0.2-0.5, borderline 0.5-1.0), the verdict (4,000 knights an order, NightTrials' draw), the men (FriendSpend
//     over the temper x pride grid), patience and own way; and every function with no creed equal to HEAD's inline expression (1,000,000 draws).
//     Targets: sensible granted >= 75% and reckless <= 10% in every cell; on borderline asks the kind leaned to granted
//     4-15 points more than with no doctrine, the kind leaned from fewer; Sable Oath >= 85% and Emberguard <= 18% under
//     every wing (and equal to no doctrine: the wing adds nothing there), the six others 20-66%; the eight orders keep
//     their order on the men; the Returners bear one more ask. Good: "0 failed".
//   Staff (edit mode, check 7's rule): each wing's lean on the selector's plans (+0.20 two, -0.20 one; the Returners'
//     turning on their knight), none without a creed. Good: "0 failed".
//   State (any time): Active, Reads (doctrine reads this play session: 0 after a default-wing run), the saved wing choice.
//   Chosen (play, at the menu, after LoreTrials.MemoryAside): Blue against Red chosen on setup and deployed (an agent's
//     deploy takes a choice only through Wings.TrialTakesChoice). Then `wait StarForge.EditorTools.CreedTrials.ChosenReport`:
//     Active true, both creeds read, the opposing staff's plan leans the Keepers', its personality names its wing.
//     Stop the play after; State then reads Active False.
//   Line (play, at the menu, after LoreTrials.MemoryAside; check 10; puts the saved wing choice back): the setup's doctrine line for each wing on each row, hidden off the wing rows,
//     changing with the wing, kept by a season under way. Good: "0 failed".
using System;
using System.Collections.Generic;
using System.Reflection;
using System.Text;
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;
using StarForge.AI;
using StarForge.Game;
using StarForge.UI;
using StarForge.World;

namespace StarForge.EditorTools
{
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
            C(Is((Strategy.TurtleTech, L), (Strategy.CounterAttack, L), (Strategy.Harass, -L)), $"the Keepers: {Leans()}");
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
            if (UnityEngine.Object.FindFirstObjectByType<MenuController>() == null) return "no menu";
            MatchSettings.playerWing = Wings.Blue;
            MatchSettings.acrossWing = Wings.Red;
            Wings.TrialTakesChoice = true;   // an agent's deploy otherwise takes no choice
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
            C(sel.CreedOf(Strategy.TurtleTech) == StrategySelector.CreedLean && sel.CreedOf(Strategy.Harass) == -StrategySelector.CreedLean,
              $"the opposing staff leans the Keepers': TurtleTech {sel.CreedOf(Strategy.TurtleTech):+0.00;-0.00}, CounterAttack {sel.CreedOf(Strategy.CounterAttack):+0.00;-0.00}, Harass {sel.CreedOf(Strategy.Harass):+0.00;-0.00}");
            C(boot.AI.Dbg.personality.Contains("the Keepers"), $"its personality: {boot.AI.Dbg.personality}");
            sb.Insert(0, $"{failed} failed\n");
            return sb.ToString();
        }

        // ---- the setup page's line (check 10)
        static object F(object o, string name) =>
            o?.GetType().GetField(name, BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public)?.GetValue(o);
        static void SetF(object o, string name, object v) =>
            o.GetType().GetField(name, BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public).SetValue(o, v);

        public static string Line()
        {
            if (!Application.isPlaying) return "play mode needed";
            var mc = UnityEngine.Object.FindFirstObjectByType<MenuController>();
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
}
