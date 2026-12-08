// SeasonTrials.cs -- A Season (Game/Season.cs, UI/MenuController's season mode).
//   SaveFile (edit mode, ~1 s): the file aside, then round trip, truncated / garbage / nonsensical files start fresh,
//     an engagement left in progress counted lost once, grades by thirds, the calendar's areas (night 3 and 6,
//     the Quenching 7, two different seeds, the same every time), three defeats break the run, nine close it,
//     Abandon; the file put back. Good: "0 failed".
//   Run (play, at the menu; polled: `wait StarForge.EditorTools.SeasonTrials.Run "" 240`; wrap it in
//     LoreTrials.MemoryAside/MemoryBack and MenuTrials.SaveRecord/RestoreRecord, it plays a match with memory on):
//     the file aside, a season opened (its area's map loaded), engagement 1 deployed at Recruit on the season's
//     wings, surrendered, the report's season line and NEXT ENGAGEMENT read, Rematch, and setup found again on
//     engagement 2 with 1 lost on the next area's map; the file put back. Good: "0 failed".
//   Restore: puts the real file back if a run was cut short.
using System.IO;
using System.Reflection;
using System.Text;
using UnityEngine;
using UnityEngine.UIElements;
using StarForge.AI;
using StarForge.Game;
using StarForge.UI;
using StarForge.World;

namespace StarForge.EditorTools
{
    public static class SeasonTrials
    {
        static string Aside => Season.FilePath + ".trial-aside";

        static void PutAside()
        {
            if (File.Exists(Aside)) return;   // a cut-short run's copy is the real one
            if (File.Exists(Season.FilePath)) File.Move(Season.FilePath, Aside);
            else File.WriteAllText(Aside, "");   // marks "there was none"
        }

        public static string Restore()
        {
            if (!File.Exists(Aside)) return "nothing aside";
            if (File.Exists(Season.FilePath)) File.Delete(Season.FilePath);
            if (new FileInfo(Aside).Length > 0) File.Move(Aside, Season.FilePath);
            else File.Delete(Aside);
            return "season file put back";
        }

        public static string SaveFile()
        {
            var sb = new StringBuilder();
            int failed = 0;
            void C(bool ok, string what) { if (!ok) failed++; sb.AppendLine((ok ? "ok   " : "FAIL ") + what); }
            PutAside();
            try
            {
                C(!Season.Load().active, "no file: no run");
                var d = new SeasonData();
                Season.Begin(d, Wings.Green, Wings.Yellow, 12345u);
                Season.Record(d, 1);
                d.area = 1;
                Season.Save(d);
                var r = Season.Load();
                C(r.active && r.engagement == 1 && r.wins == 1 && r.results == "W" && r.area == 1 && r.runSeed == 12345u
                  && r.playerWing == Wings.Green && r.acrossWing == Wings.Yellow, "round trip keeps the run");

                string json = File.ReadAllText(Season.FilePath);
                File.WriteAllText(Season.FilePath, json.Substring(0, json.Length / 2));
                C(!Season.Load().active, "a truncated file starts fresh");
                File.WriteAllText(Season.FilePath, "\u0000ÿ not json at all {{{");
                C(!Season.Load().active, "a garbage file starts fresh");
                File.WriteAllText(Season.FilePath, json.Replace("\"wins\": 1", "\"wins\": 4"));
                C(!Season.Load().active, "a nonsensical tally starts fresh");
                File.WriteAllText(Season.FilePath, json.Replace("\"acrossWing\": 3", "\"acrossWing\": 2"));
                C(!Season.Load().active, "one wing twice starts fresh");

                r.inProgress = true;
                Season.Save(r);
                var left = Season.Load(false);
                C(left.inProgress && left.engagement == 1, "the match's own read leaves it in progress");
                var settled = Season.Load();
                var again = Season.Load();
                C(!settled.inProgress && settled.engagement == 2 && settled.losses == 1 && again.losses == 1, "left unfinished: lost, once");

                C(Season.GradeOf(0) == AIDifficulty.Recruit && Season.GradeOf(2) == AIDifficulty.Recruit && Season.GradeOf(3) == AIDifficulty.Veteran
                  && Season.GradeOf(5) == AIDifficulty.Veteran && Season.GradeOf(6) == AIDifficulty.Commander && Season.GradeOf(8) == AIDifficulty.Commander,
                  "grades: Recruit 1-3, Veteran 4-6, Commander 7-9");

                int skyBad = 0, same = 0, unstable = 0;
                var sw = System.Diagnostics.Stopwatch.StartNew();
                for (uint run = 1; run <= 20; run++)
                    for (int e = 0; e < Season.Engagements; e++)
                    {
                        uint a = Season.AreaSeed(run * 7919u, e, 0), b = Season.AreaSeed(run * 7919u, e, 1);
                        if (a == b) same++;
                        if (Season.AreaSeed(run * 7919u, e, 1) != b) unstable++;
                        foreach (uint s in new[] { a, b })
                        {
                            var p = NightRules.ForMatch(s, true);
                            var want = Season.SkyOf(e);
                            bool fits = want == Season.Sky.Quenching ? p.quenching : want == Season.Sky.Night ? p.night && !p.quenching : !p.night;
                            if (!fits) skyBad++;
                        }
                    }
                C(skyBad == 0 && same == 0 && unstable == 0,
                  $"20 runs x 9 engagements: {skyBad} areas off the calendar, {same} pairs the same, {unstable} unstable ({sw.ElapsedMilliseconds} ms)");
                var cal = new string[Season.Engagements];
                for (int e = 0; e < cal.Length; e++) cal[e] = Season.Traits(Season.AreaSeed(7919u, e, 0));
                sb.AppendLine("     run 1: " + string.Join(" | ", cal));

                var b3 = new SeasonData();
                Season.Begin(b3, Wings.Blue, Wings.Red, 9u);
                Season.Record(b3, 0); Season.Record(b3, 1); Season.Record(b3, 0);
                bool openAfter2 = b3.active;
                Season.Record(b3, 0);
                C(openAfter2 && !b3.active && b3.served == 1 && b3.engagement == 4 && b3.lastSummary.StartsWith("Season broken after 4"),
                  "the third defeat breaks the run: " + b3.lastSummary);
                var full = new SeasonData();
                Season.Begin(full, Wings.Blue, Wings.Red, 10u);
                for (int i = 0; i < Season.Engagements; i++) Season.Record(full, i == 0 || i == 4 ? 0 : i == 1 ? 2 : 1);
                C(!full.active && full.engagement == 9 && full.losses == 2 && full.served == 1 && full.bestWins == 6
                  && full.lastSummary.StartsWith("Season served, all 9"), "nine fought close it: " + full.lastSummary);
                var last = new SeasonData();
                Season.Begin(last, Wings.Blue, Wings.Red, 13u);
                for (int i = 0; i < Season.Engagements; i++) Season.Record(last, i == 0 || i == 4 || i == 8 ? 0 : 1);
                C(!last.active && last.engagement == 9 && last.lastSummary.StartsWith("Season broken after 9"), "a third defeat on the ninth breaks it: " + last.lastSummary);
                var keep = new SeasonData();
                Season.Begin(keep, Wings.Blue, Wings.Red, 11u);
                Season.Record(keep, 1); Season.Record(keep, 1);
                Season.Abandon(keep);
                C(!keep.active && keep.served == 1 && keep.bestWins == 2 && keep.lastSummary.StartsWith("Season broken after 2"), "Abandon closes it as broken");
                Season.Begin(keep, Wings.Blue, Wings.Red, 12u);
                C(keep.active && keep.served == 1 && keep.engagement == 0, "a new run keeps the history");
            }
            finally { Restore(); }
            sb.Insert(0, $"{failed} failed\n");
            return sb.ToString();
        }

        // ---------------------------------------------------------------- play
        static int step = -1;
        static float stepAt;
        static readonly StringBuilder log = new StringBuilder();
        static int fails;
        static uint area2, areaA, areaB;

        static void Width(VisualElement root, string page)
        {
            var (outside, clipped, notes) = MenuWalkTrial.Inspect(root);
            C(outside == 0 && clipped == 0, $"{page}: outside {outside}, labels too wide {clipped}" + (notes.Count > 0 ? " (" + string.Join("; ", notes) + ")" : ""));
        }

        static object Call(MenuController m, string method, params object[] args)
        {
            var mi = typeof(MenuController).GetMethod(method, BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public, null,
                System.Array.ConvertAll(args, a => a.GetType()), null);
            return mi.Invoke(m, args);
        }
        static T Field<T>(MenuController m, string name) => (T)typeof(MenuController).GetField(name, BindingFlags.Instance | BindingFlags.NonPublic).GetValue(m);
        static void C(bool ok, string what) { if (!ok) fails++; log.AppendLine((ok ? "ok   " : "FAIL ") + what); }
        static void Next() { step++; stepAt = Time.realtimeSinceStartup; }

        public static string Run()
        {
            if (!Application.isPlaying) return "play mode needed";
            var m = Object.FindFirstObjectByType<MenuController>();
            var boot = GameBootstrap.Instance;
            if (step < 0)
            {
                if (m == null || boot == null || boot.State != MatchState.Menu) return "waiting for the menu";
                log.Clear(); fails = 0; area2 = 0u;
                PutAside();
                Call(m, "DismissSplash");
                Next();
            }
            if (Time.realtimeSinceStartup - stepAt > 90f) return Finish($"step {step} timed out");
            if (m == null || boot == null || Field<bool>(m, "deploying")) return $"running: step {step} (reload)";
            var root = m.GetComponent<UIDocument>().rootVisualElement;
            switch (step)
            {
                case 0:   // open a season: its area's map loads (a reload) and setup opens in season mode
                    Call(m, "OpenSeason");
                    Next();
                    return "running: opening the season";
                case 1:
                {
                    var d = Season.Load(false);
                    uint want = Season.AreaSeed(d.runSeed, 0, d.area);
                    // The old scene lingers a moment after the reload starts: wait for the area's map, not just the flag.
                    if (!Field<bool>(m, "setupSeason") || MapInfo.Instance == null || MapInfo.Instance.seed != want || boot.State != MatchState.Menu)
                        return "running: waiting for season setup on the first area";
                    C(d.active && d.engagement == 0, "a new run on file; the first area's map is loaded");
                    string title = root.Q<Label>("setupTitle")?.text ?? "";
                    C(title.Contains("ENGAGEMENT 1 OF 9"), $"title '{title}'");
                    C(root.Q("pageSetup") != null && Field<object>(m, "areaRow") != null, "the area row is there");
                    Width(root, "season setup, engagement 1");
                    Wings.TrialTakesChoice = true;   // an agent's deploy otherwise plays Blue against Red
                    Call(m, "Deploy");
                    Next();
                    return "running: deploying";
                }
                case 2:
                {
                    if (boot.State != MatchState.Playing || boot.AI == null) return "running: waiting for the match";
                    C(Season.InMatch, "the match is a season engagement");
                    C(boot.AI.Difficulty == AIDifficulty.Recruit, $"engagement 1 against {boot.AI.Difficulty}");
                    var d = Season.Load(false);
                    C(d.inProgress && Wings.Of(0) == d.playerWing && Wings.Of(1) == d.acrossWing, $"in progress on file; wings {Wings.NameOf(0)} v {Wings.NameOf(1)}");
                    boot.Surrender();
                    Next();
                    return "running: surrendered";
                }
                case 3:
                {
                    if (boot.State != MatchState.Ended) return "running: waiting for the report";
                    string rec = root.Q<Label>("endRecord")?.text ?? "";
                    string btn = (root.Q<Button>("rematchButton"))?.text ?? "";
                    var d = Season.Load(false);
                    C(rec.StartsWith("Season: 1 of 9 engagements fought, 0 won, 1 lost"), $"report '{rec.Split('\n')[0]}'");
                    C(btn == "NEXT ENGAGEMENT", $"button '{btn}'");
                    C(d.active && !d.inProgress && d.engagement == 1 && d.losses == 1 && d.results == "L", "the defeat on file, once");
                    area2 = Season.AreaSeed(d.runSeed, 1, d.area);
                    Call(m, "Rematch");
                    Next();
                    return "running: on to the next engagement";
                }
                case 4:
                {
                    if (boot.State != MatchState.Menu || !Field<bool>(m, "setupSeason") || MapInfo.Instance == null || MapInfo.Instance.seed != area2)
                        return "running: waiting for the next engagement on the next area";
                    string title = root.Q<Label>("setupTitle")?.text ?? "", crumb = root.Q<Label>("setupCrumb")?.text ?? "";
                    C(title.Contains("ENGAGEMENT 2 OF 9") && crumb.Contains("0 WON") && crumb.Contains("1 LOST"), $"'{title}' / '{crumb}'");
                    C(!Season.InMatch, "back at the menu: no longer in a season match");
                    Width(root, "season setup, engagement 2");
                    var d = Season.Load(false);
                    areaA = Season.AreaSeed(d.runSeed, d.engagement, 0);
                    areaB = Season.AreaSeed(d.runSeed, d.engagement, 1);
                    Call(m, "OpenSetup", false);   // Back to Skirmish with the season's area on the field
                    Next();
                    return "running: to Skirmish";
                }
                case 5:
                {
                    var map = MapInfo.Instance;
                    if (boot.State != MatchState.Menu || Field<bool>(m, "setupSeason") || map == null || map.seed == areaA || map.seed == areaB)
                        return "running: waiting for a Skirmish sector";
                    int pw = PlayerPrefs.GetInt("sf_wing_player", Wings.Blue), aw = PlayerPrefs.GetInt("sf_wing_across", Wings.Red);
                    C(MatchSettings.mapSeed == 0u, $"Skirmish on a new sector ({map.seed}), map seed unpinned");
                    C(!Wings.Valid(pw, aw) || (MatchSettings.playerWing == pw && MatchSettings.acrossWing == aw), "Skirmish has its own saved wings back");
                    // An engagement left unfinished: counted lost when the season is opened, and said so once.
                    var d = Season.Load(false);
                    d.inProgress = true;
                    Season.Save(d);
                    Call(m, "OpenSeason");
                    Next();
                    return "running: reopening the season";
                }
                case 6:
                {
                    var d = Season.Load(false);
                    uint want = Season.AreaSeed(d.runSeed, d.engagement, d.area);
                    if (boot.State != MatchState.Menu || !Field<bool>(m, "setupSeason") || MapInfo.Instance == null || MapInfo.Instance.seed != want
                        || Time.realtimeSinceStartup - stepAt < 2f)
                        return "running: waiting for the season again";
                    string crumb = root.Q<Label>("setupCrumb")?.text ?? "", body = root.Q<Label>("confirmBody")?.text ?? "";
                    C(d.engagement == 2 && d.losses == 2 && !d.inProgress && crumb.Contains("2 LOST"), $"the unfinished engagement lost: '{crumb}'");
                    C(Field<bool>(m, "modalOpen") && body.StartsWith("The engagement left unfinished counts as lost"), $"told once: '{body}'");
                    Call(m, "CloseModal", false);
                    return Finish(null);
                }
            }
            return Finish("bad step");
        }

        static string Finish(string why)
        {
            if (why != null) { fails++; log.AppendLine("FAIL " + why); }
            step = -1;
            string back = Restore();
            return $"{fails} failed · {back}\n{log}";
        }
    }
}
