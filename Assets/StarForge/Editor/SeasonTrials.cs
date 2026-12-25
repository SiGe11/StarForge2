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
//   Carry (play, at the menu; polled, wrapped as Run): a season on file at engagement 2 with four caped veterans (and a
//     fifth, a Mech, filtered out) deployed: both sides field the four at their ranks, full hull, caped, by their own base;
//     supply counts them; the player's keep their irons' names (one painted over); 90 game-s at 4x with the Commanders on
//     (the opposing staff's veterans read and how far they went); one of ours struck down, then surrender: the three
//     standing are carried on with their names. Good: "0 failed".
//   SaveFile also covers the veterans' sanitising and Survivors' filter in edit mode.
//   Ore (edit mode, ~1 s): the rich/lean rule on 4,000 area seeds (about a quarter each, the rest usual; the same every time),
//     Traits names it, the CPU previews of two areas (drawn, water and land both there, a dot at each base, cached, the
//     time of the first one printed). Good: "0 failed".
//   OreMatch (play, at the menu; polled): four matches at the menu's own map: TestOreScale 1.35 and 0.65 (every outcrop at
//     2025 / 975, as many a side, each with its twin), none (every outcrop 1500, whatever the map's trait), and
//     Season.InMatch (every outcrop at the area's own factor). Statics cleared at the end. Good: "0 failed".
//   Restore: puts the real file back if a run was cut short.
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Text;
using UnityEngine;
using UnityEngine.UIElements;
using StarForge.AI;
using StarForge.Sim;
using StarForge.Game;
using StarForge.UI;
using StarForge.World;
using Unity.Scripting.LifecycleManagement;

namespace StarForge.EditorTools
{
    [NoAutoStaticsCleanup]
    public static class SeasonTrials
    {
        static string Aside => Season.FilePath + ".trial-aside";

        // 41 names with one empty at index 3: 40 kept, trimmed to the newest 32 (n9..n40); a paint mark at 30 is 29 after the empty, 21 after the trim.
        static string[] Long()
        {
            var a = new string[41];
            for (int i = 0; i < a.Length; i++) a[i] = i == 3 ? "" : "n" + (i < 3 ? i + 1 : i);
            return a;
        }

        static void PutAside()
        {
            if (File.Exists(Aside)) return;   // a cut-short run's copy is the real one
            SaveSeal.ForgetSealed("season");   // the real file may be legacy: Restore reconciles the flag
            if (File.Exists(Season.FilePath)) File.Move(Season.FilePath, Aside);
            else File.WriteAllText(Aside, "");   // marks "there was none"
        }

        public static string Restore()
        {
            if (!File.Exists(Aside)) return "nothing aside";
            if (File.Exists(Season.FilePath)) File.Delete(Season.FilePath);
            if (new FileInfo(Aside).Length > 0) { SaveSeal.Reconcile("season", File.ReadAllText(Aside)); File.Move(Aside, Season.FilePath); }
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
                json = json.Substring(0, json.LastIndexOf("\n#seal:"));   // the payload: the raw edits below test the sanity rules, not the seal
                SaveSeal.ForgetSealed("season");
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

                var vd = new SeasonData();
                Season.Begin(vd, Wings.Blue, Wings.Red, 14u);
                Season.Record(vd, 1);
                vd.veterans = new[]
                {
                    new SeasonVeteran { type = (int)UnitType.Trooper, rank = 2, kills = 6, names = new[] { "Odo", "Ilse" } },
                    new SeasonVeteran { type = (int)UnitType.Mech, rank = 3, kills = 40, names = new[] { "Bram" } },
                    new SeasonVeteran { type = (int)UnitType.Marksman, rank = 1, kills = 3 },
                    new SeasonVeteran { type = (int)UnitType.Worker, rank = 2 },
                    new SeasonVeteran { type = 9999, rank = 2 },
                    new SeasonVeteran { type = -1, rank = 2 },
                    new SeasonVeteran { type = (int)UnitType.Count, rank = 3 },
                    new SeasonVeteran { type = (int)UnitType.Gunner, rank = 3, kills = -4, names = new[] { "Wend", "", "Tam" }, paintedAt = 9 },
                    new SeasonVeteran { type = (int)UnitType.Rocketeer, rank = 2, names = Long(), paintedAt = 30 },
                };
                Season.Save(vd);
                var vr = Season.Load();
                C(vr.active && vr.veterans[0].type == (int)UnitType.Trooper && vr.veterans[0].names.Length == 2
                  && vr.veterans[1].kills == 0 && vr.veterans[1].names.Length == 2 && vr.veterans[1].paintedAt == -1
                  && vr.veterans.Length == 3 && vr.veterans[2].names.Length == 32 && vr.veterans[2].names[0] == "n9" && vr.veterans[2].paintedAt == 21,
                  $"veterans filtered on load: {vr.veterans.Length} of 9 kept (a Mech, a rank-1, a Digger, three bad types out; names and paint mended, 41 names trimmed to 32 with the paint mark moved 30 -> 21)");
                // Deployed and left unfinished: the file holds none, so nobody is carried on from a field nobody walked off.
                var un = new SeasonData();
                Season.Begin(un, Wings.Blue, Wings.Red, 15u);
                un.veterans = new[] { new SeasonVeteran { type = (int)UnitType.Trooper, rank = 2, names = new[] { "Odo" } } };
                Season.Pending = un.veterans; un.veterans = new SeasonVeteran[0]; un.inProgress = true;   // as Deploy does
                Season.Save(un);
                Season.Pending = null;
                var unr = Season.Load();
                C(unr.losses == 1 && unr.veterans.Length == 0, "an engagement left unfinished: lost, and nobody carried on");
                Season.Record(vr, 0); Season.Record(vr, 0); Season.Record(vr, 0);
                C(!vr.active && vr.veterans.Length == 0, "a closed run carries no one");
            }
            finally { Restore(); }
            sb.Insert(0, $"{failed} failed\n");
            return sb.ToString();
        }

        // ---------------------------------------------------------------- the ore rule
        public static string Ore()
        {
            log.Clear(); fails = 0;
            int rich = 0, lean = 0, usual = 0, bad = 0, n = 4000;
            for (uint i = 1; i <= n; i++)
            {
                uint s = NightRules.Hash(i * 2654435761u + 17u);
                float f = Season.OreScaleOf(s);
                if (f != Season.OreScaleOf(s)) bad++;
                if (f == Season.RichScale) rich++; else if (f == Season.LeanScale) lean++; else if (f == 1f) usual++; else bad++;
                bool r = Season.Traits(s).Contains("RICH SEAMS"), l = Season.Traits(s).Contains("LEAN SEAMS");
                if (r != (f > 1f) || l != (f < 1f)) bad++;
            }
            C(bad == 0, $"rule is pure, three values only, Traits agrees ({bad} off)");
            C(rich > n * 0.21f && rich < n * 0.29f && lean > n * 0.21f && lean < n * 0.29f, $"4,000 seeds: {rich} rich, {lean} lean, {usual} usual");
            // The two areas of a run, as setup draws them.
            uint a = Season.AreaSeed(777u, 0, 0), b = Season.AreaSeed(777u, 0, 1);
            var sw = System.Diagnostics.Stopwatch.StartNew();
            var ta = Season.AreaPreview(a);
            double first = sw.Elapsed.TotalMilliseconds;
            var tb = Season.AreaPreview(b);
            sw.Restart();
            var again = Season.AreaPreview(a);
            C(ta != null && tb != null && ta != tb && ReferenceEquals(again, ta), "two pictures, the repeat from the cache");
            C(sw.Elapsed.TotalMilliseconds < 1.0, $"cached ask {sw.Elapsed.TotalMilliseconds:0.000} ms");
            log.AppendLine($"     first preview (generate + draw) {first:0} ms");
            C(first < 400.0, $"first preview under 400 ms ({first:0})");
            foreach (var (tex, name) in new[] { (ta, "first"), (tb, "second") })
            {
                int water = 0, land = 0, dots = 0;
                foreach (var c in tex.GetPixels32())
                {
                    if (c.r > 230 && c.g > 220) dots++;
                    else if (c.b > c.r + 10 && c.b > c.g - 5 && c.r < 60) water++;
                    else land++;
                }
                C(dots >= 6 && land > tex.width * tex.height / 4, $"{name}: {land} land, {water} water pixels, {dots} base-dot pixels");
            }
            return $"{fails} failed\n{log}";
        }

        static int ostep = -1;
        static float ostepAt;
        static readonly float[] oreCases = { 1.35f, 0.65f, 0f, -1f, -2f };   // -1, -2: the season's own rule (InMatch) on a lean / a rich area

        // The seal (Game/SaveSeal): a tampered byte, a truncation, a legacy file, a file moved to another store; for the Season
        // file, the service record and the AI memory. The real files and flags are put back.
        public static string Seal()
        {
            log.Clear(); fails = 0;
            string recKey = "sf_service_record", recWas = PlayerPrefs.GetString(recKey, ""), memPath = StarForge.AI.AIMemory.FilePath;
            string memWas = File.Exists(memPath) ? File.ReadAllText(memPath) : null, memBak = memPath + ".sealbak";
            if (memWas != null) File.WriteAllText(memBak, memWas);   // on disk too: a killed Editor must not lose the real memory
            PutAside();
            try
            {
                // the helper itself
                string good = SaveSeal.Seal("season", "{\"a\":1}");
                SaveSeal.MarkSealed("season");
                string p;
                C(SaveSeal.Open("season", good, out p) == SaveSeal.Verdict.Sealed && p == "{\"a\":1}", "a sealed text opens");
                C(SaveSeal.Open("season", good.Replace("\"a\":1", "\"a\":2"), out p) == SaveSeal.Verdict.Untrusted && p == null, "one changed byte of the payload: untrusted");
                int m = good.LastIndexOf('#') + 8;
                string badMac = good.Substring(0, m) + (good[m] == 'A' ? 'B' : 'A') + good.Substring(m + 1);
                C(SaveSeal.Open("season", badMac, out p) == SaveSeal.Verdict.Untrusted, "one changed byte of the seal: untrusted");
                C(SaveSeal.Open("season", good.Substring(0, good.Length / 2), out p) == SaveSeal.Verdict.Untrusted, "truncated: untrusted");
                C(SaveSeal.Open("season", good.Substring(0, good.Length - 6), out p) == SaveSeal.Verdict.Untrusted, "truncated inside the seal: untrusted");
                C(SaveSeal.Open("record", good, out p) == SaveSeal.Verdict.Untrusted, "another store's sealed text: untrusted");
                C(SaveSeal.Open("season", "{\"a\":1}", out p) == SaveSeal.Verdict.Untrusted, "unsealed once the store sealed: untrusted");
                SaveSeal.ForgetSealed("season");
                C(SaveSeal.Open("season", "{\"a\":1}", out p) == SaveSeal.Verdict.Legacy && p == "{\"a\":1}", "a legacy text loads before the first seal");

                // the Season file
                var d = new SeasonData();
                Season.Begin(d, Wings.Blue, Wings.Red, 31337u);
                Season.Record(d, 1);
                File.Delete(Season.FilePath);
                SaveSeal.ForgetSealed("season");
                File.WriteAllText(Season.FilePath, JsonUtility.ToJson(d, true));   // a legacy file as the old build wrote it
                C(Season.Load(false).active && Season.Load(false).wins == 1, "legacy Season file loads once");
                Season.Save(Season.Load(false));
                string text = File.ReadAllText(Season.FilePath);
                C(text.Contains("\n#seal:") && Season.Load(false).wins == 1, "...and is sealed on the next save");
                string edited = text.Replace("\"served\": 0", "\"served\": 3");
                C(edited != text, "(the edit changed the text)");
                File.WriteAllText(Season.FilePath, edited);
                C(!Season.Load(false).active, "Season file with a changed value Sane would accept starts fresh");
                File.WriteAllText(Season.FilePath, text.Substring(0, text.LastIndexOf("\n#seal:")));
                C(!Season.Load(false).active, "Season file with its seal removed starts fresh");
                File.WriteAllText(Season.FilePath, text.Substring(0, text.Length / 2));
                C(!Season.Load(false).active, "Season file truncated starts fresh");
                File.WriteAllText(Season.FilePath, SaveSeal.Seal("record", JsonUtility.ToJson(d, true)));
                C(!Season.Load(false).active, "a sealed file of another store starts fresh");
                File.WriteAllText(Season.FilePath, text);
                C(Season.Load(false).wins == 1, "the untouched sealed file loads");

                // the service record (PlayerPrefs)
                SaveSeal.ForgetSealed("record");
                PlayerPrefs.SetString(recKey, "{\"matches\":9,\"wins\":4}");
                C(StarForge.UI.ServiceRecord.Load().matches == 9, "legacy service record loads once");
                var rec = StarForge.UI.ServiceRecord.Load();
                rec.Save();
                string rt = PlayerPrefs.GetString(recKey);
                C(rt.Contains("#seal:") && StarForge.UI.ServiceRecord.Load().matches == 9, "...and is sealed on the next save");
                PlayerPrefs.SetString(recKey, rt.Replace("\"matches\":9", "\"matches\":99"));
                C(StarForge.UI.ServiceRecord.Load().matches == 0, "service record with a changed count starts fresh");
                PlayerPrefs.SetString(recKey, rt.Substring(0, rt.Length / 2));
                C(StarForge.UI.ServiceRecord.Load().matches == 0, "service record truncated starts fresh");

                // the AI memory file
                SaveSeal.ForgetSealed("memory");
                File.WriteAllText(memPath, "{\"version\":1,\"games\":7}");
                C(StarForge.AI.AIMemory.Load().games == 7, "legacy AI memory loads once");
                StarForge.AI.AIMemory.Save(StarForge.AI.AIMemory.Load());
                string mt = File.ReadAllText(memPath);
                C(mt.Contains("\n#seal:") && StarForge.AI.AIMemory.Load().games == 7, "...and is sealed on the next save");
                File.WriteAllText(memPath, mt.Replace("\"games\": 7", "\"games\": 700"));
                C(StarForge.AI.AIMemory.Load().games == 0, "AI memory with a changed count starts fresh");
                File.WriteAllText(memPath, mt.Substring(0, mt.LastIndexOf("\n#seal:")));
                C(StarForge.AI.AIMemory.Load().games == 0, "AI memory with its seal removed starts fresh");
                File.WriteAllText(memPath, text);
                C(StarForge.AI.AIMemory.Load().games == 0, "the Season file in the memory's place starts fresh");
            }
            finally
            {
                if (memWas != null) File.WriteAllText(memPath, memWas); else if (File.Exists(memPath)) File.Delete(memPath);
                if (recWas.Length > 0) PlayerPrefs.SetString(recKey, recWas); else PlayerPrefs.DeleteKey(recKey);
                if (File.Exists(memBak)) File.Delete(memBak);
                SaveSeal.Reconcile("record", recWas); SaveSeal.Reconcile("memory", memWas);
                PlayerPrefs.Save();
                Restore();
            }
            return $"{fails} failed\n{log}";
        }

        // The file's text and size are not trusted; developer switches in a season (play: DevSwitch).
        public static string Hostile()
        {
            log.Clear(); fails = 0;
            PutAside();
            try
            {
                var d = new SeasonData();
                Season.Begin(d, Wings.Blue, Wings.Red, 99u);
                Season.Record(d, 1);
                d.lastSummary = "ok <b>x</b>";
                d.veterans = new[] { new SeasonVeteran { type = (int)UnitType.Trooper, rank = 2, names = new[] { "Odo", "<size=99>Big", "Line\nbreak", "{0}", new string('x', 25), " Maren ", "Ilse" } } };
                Season.Save(d);
                var back = Season.Load(false);
                C(back.lastSummary == "", $"a summary with tags is dropped ('{back.lastSummary}')");
                C(back.veterans.Length == 1 && string.Join("|", back.veterans[0].names) == "Odo|Maren|Ilse", $"names filtered: {string.Join("|", back.veterans[0].names)}");
                d.lastSummary = "Season: 3 of 9 engagements fought.";
                Season.Save(d);
                C(Season.Load(false).lastSummary == d.lastSummary, "an ordinary summary kept");
                File.WriteAllText(Season.FilePath, new string(' ', (int)Season.MaxFileBytes + 10) + JsonUtility.ToJson(d));
                C(!Season.Load(false).active, "a file over 1 MB starts fresh, unread");
                Season.Save(d);
                C(Season.Load(false).active, "the same run at normal size loads");
            }
            finally { Restore(); }
            return $"{fails} failed\n{log}";
        }

        static int dstep = -1;
        static float dstepAt;
        public static string DevSwitch()
        {
            if (!Application.isPlaying) return "play mode needed";
            var boot = GameBootstrap.Instance;
            if (dstep < 0)
            {
                if (boot == null || boot.State != MatchState.Menu) return "waiting for the menu";
                log.Clear(); fails = 0; dstep = 0; dstepAt = Time.realtimeSinceStartup;
            }
            if (Time.realtimeSinceStartup - dstepAt > 60f) { MatchSettings.debugAI = false; Season.InMatch = false; dstep = -1; return $"{fails + 1} failed · timed out\n{log}"; }
            int ci = dstep / 2;
            if (ci >= 3) { dstep = -1; return $"{fails} failed\n{log}"; }
            // 0: season + debug switch -> cheated; 1: season, no switch -> clean; 2: no season + debug -> clean (a benchmark keeps its flags)
            bool inSeason = ci != 2, debug = ci != 1;
            if (dstep % 2 == 0)
            {
                if (boot.State != MatchState.Menu) return "running: waiting for the menu";
                Season.InMatch = inSeason; MatchSettings.debugAI = debug;
                boot.StartMatch();
                dstep++; dstepAt = Time.realtimeSinceStartup;
                return $"running: case {ci} started";
            }
            if (boot.State != MatchState.Playing || boot.world == null) return "running: waiting for the match";
            bool want = ci == 0;
            C(boot.world.cheated == want, $"case {ci} (season {inSeason}, debug {debug}): cheated {boot.world.cheated}, wanted {want}");
            Season.InMatch = false; MatchSettings.debugAI = false;
            boot.ReturnToMenu();
            dstep++; dstepAt = Time.realtimeSinceStartup;
            return $"running: case {ci} read";
        }

        // For an evaluation at a changed ore size (the eval is no season): set, `eval quick`, clear. Statics survive play.
        public static string OreLean() { Season.TestOreScale = Season.LeanScale; return "TestOreScale " + Season.TestOreScale; }
        public static string OreRich() { Season.TestOreScale = Season.RichScale; return "TestOreScale " + Season.TestOreScale; }
        public static string OreUnset() { Season.TestOreScale = 0f; return "TestOreScale " + Season.TestOreScale; }

        static void OreClear() { Season.TestOreScale = 0f; Season.InMatch = false; }

        public static string OreMatch()
        {
            if (!Application.isPlaying) return "play mode needed";
            var boot = GameBootstrap.Instance;
            if (ostep < 0)
            {
                if (boot == null || boot.State != MatchState.Menu) return "waiting for the menu";
                log.Clear(); fails = 0;
                ostep = 0; ostepAt = Time.realtimeSinceStartup;
            }
            if (Time.realtimeSinceStartup - ostepAt > 60f) { OreClear(); ostep = -1; return $"{fails + 1} failed · timed out at case {ostep}\n{log}"; }
            int ci = ostep / 2;
            if (ci >= oreCases.Length)
            {
                OreClear(); ostep = -1;
                return $"{fails} failed\n{log}";
            }
            float c = oreCases[ci];
            if (ostep % 2 == 0)
            {
                if (boot.State != MatchState.Menu) return "running: waiting for the menu";
                Season.TestOreScale = c > 0f ? c : 0f;
                Season.InMatch = c < 0f;
                if (c < 0f)   // an area of the wanted trait, so the scaling branch is not left to the menu's random map
                {
                    float wantScale = c == -1f ? Season.LeanScale : Season.RichScale;
                    uint pick = 1000u;
                    while (Season.OreScaleOf(pick) != wantScale) pick++;
                    MatchSettings.mapSeed = pick;
                }
                boot.StartMatch();
                ostep++; ostepAt = Time.realtimeSinceStartup;
                return $"running: case {ci} started";
            }
            if (boot.State != MatchState.Playing || boot.world == null || boot.world.OreNodes.Count == 0) return "running: waiting for the match";
            var w = boot.world;
            uint seed = w.Map.seed;
            float want = c > 0f ? c : c < 0f ? Season.OreScaleOf(seed) : 1f;
            int cap = Mathf.RoundToInt(Unit.NodeCapacity * want);
            int wrong = 0, atA = 0, atB = 0, sumA = 0, sumB = 0, unmatched = 0;
            Vector2 baseA = w.Map.StartPos(0), baseB = w.Map.StartPos(1);   // a season is played on the 1 v 1 field
            foreach (var nd in w.OreNodes)
            {
                if (nd.oreLeft > cap || nd.oreLeft < cap - 200) wrong++;   // the first Diggers have already taken a load
                if ((nd.pos - baseA).sqrMagnitude < (nd.pos - baseB).sqrMagnitude) { atA++; sumA += nd.oreLeft; } else { atB++; sumB += nd.oreLeft; }
                Vector2 twin = w.Map.Layout.Twin(nd.pos);
                bool found = false;
                foreach (var o in w.OreNodes) if (o != nd && (o.pos - twin).sqrMagnitude < 3f * 3f) { found = true; break; }
                if (!found) unmatched++;
            }
            string what = c > 0f ? $"override x{c}" : c < 0f ? $"season rule on map {seed} (x{want})" : "no override, no season";
            C(GameWorld.OreCapacity == cap && Mathf.Approximately(GameWorld.OreFactor, want), $"{what}: capacity {GameWorld.OreCapacity}, factor {GameWorld.OreFactor}");
            C(wrong == 0, $"{what}: {w.OreNodes.Count} outcrops, {wrong} not within 200 of {cap}");
            C(atA == atB && Mathf.Abs(sumA - sumB) <= 400, $"{what}: side A {atA} outcrops {sumA} ore, side B {atB} outcrops {sumB} ore");
            C(unmatched == 0, $"{what}: {unmatched} outcrops without a twin within 3 m");
            OreClear();
            MatchSettings.mapSeed = 0u;
            boot.ReturnToMenu();
            ostep++; ostepAt = Time.realtimeSinceStartup;
            return $"running: case {ci} read";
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
            var m = Object.FindAnyObjectByType<MenuController>();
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
                    var thumbs = Field<VisualElement>(m, "areaThumbs");
                    var pics = thumbs?.Query<VisualElement>().Where(e => e.resolvedStyle.backgroundImage.texture != null).ToList();
                    C(thumbs != null && thumbs.resolvedStyle.display == DisplayStyle.Flex && thumbs.childCount == 2, "the area pictures are shown, two of them");
                    C(pics != null && pics.Count == 2, $"each area has its picture ({(pics?.Count ?? -1)})");
                    string cap0 = thumbs?.Query<Label>().ToList()[0].text ?? "";
                    C(cap0.StartsWith("FIRST: BY DAY"), $"first area's caption '{cap0}'");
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

        // ---------------------------------------------------------------- carried veterans
        static int cstep = -1;
        static float cstepAt;
        static readonly UnitType[] CarryTypes = { UnitType.Marksman, UnitType.Scorcher, UnitType.Trooper, UnitType.Gunner };
        static readonly int[] CarryRanks = { 3, 3, 2, 2 };
        static readonly Dictionary<int, Vector2> carrySpawn = new Dictionary<int, Vector2>();
        static int struckId = -1;

        static bool troopersOnly;
        static float staffFurthest;
        static UnitType CarryType(int i) => troopersOnly ? UnitType.Trooper : CarryTypes[i];

        static SeasonVeteran[] CarryRoster() => new[]
        {
            new SeasonVeteran { type = (int)CarryType(0), rank = 3, kills = 12, names = new[] { "Odo", "Maren", "Ilse" } },
            new SeasonVeteran { type = (int)CarryType(1), rank = 3, kills = 10, names = new[] { "Hob", "Vesna", "Tilde", "Wend" }, paintedAt = 2 },
            new SeasonVeteran { type = (int)CarryType(2), rank = 2, kills = 6, names = new[] { "Kerra", "Joss" } },
            new SeasonVeteran { type = (int)CarryType(3), rank = 2, kills = 5, names = new[] { "Perrin", "Edda" } },
            new SeasonVeteran { type = (int)UnitType.Mech, rank = 3, kills = 30, names = new[] { "Bram" } },   // filtered out
        };

        static List<Unit> Carried(GameWorld w, int team)
        {
            var list = new List<Unit>();
            foreach (var u in w.units) if (u != null && u.team == team && u.carriedCape) list.Add(u);
            return list;
        }

        static void CNext() { cstep++; cstepAt = Time.realtimeSinceStartup; }

        /// <summary>Carry with four Troopers (the Commander's Trooper-count rules: scouting, a Trooper rush): polled the same way.</summary>
        public static string CarryTroopers()
        {
            if (cstep < 0) troopersOnly = true;
            return Carry(true);
        }

        public static string Carry() => Carry(false);

        static string Carry(bool keepVariant)
        {
            if (!keepVariant && cstep < 0) troopersOnly = false;
            if (!Application.isPlaying) return "play mode needed";
            var m = Object.FindAnyObjectByType<MenuController>();
            var boot = GameBootstrap.Instance;
            if (cstep < 0)
            {
                if (m == null || boot == null || boot.State != MatchState.Menu) return "waiting for the menu";
                log.Clear(); fails = 0; carrySpawn.Clear(); struckId = -1; staffFurthest = 0f;
                log.AppendLine(troopersOnly ? "     roster: four Troopers" : "     roster: Marksman, Scorcher, Trooper, Gunner");
                PutAside();
                var d = new SeasonData();
                Season.Begin(d, Wings.Blue, Wings.Red, 424242u);
                Season.Record(d, 1);
                d.veterans = CarryRoster();
                Season.Save(d);
                Call(m, "DismissSplash");
                Call(m, "OpenSeason");
                CNext();
                return "running: opening the season at engagement 2";
            }
            if (Time.realtimeSinceStartup - cstepAt > 120f) return CFinish($"step {cstep} timed out");
            if (m == null || boot == null || Field<bool>(m, "deploying")) return $"running: step {cstep} (reload)";
            var w = boot.world;
            switch (cstep)
            {
                case 0:
                {
                    var d = Season.Load(false);
                    uint want = Season.AreaSeed(d.runSeed, d.engagement, d.area);
                    if (!Field<bool>(m, "setupSeason") || MapInfo.Instance == null || MapInfo.Instance.seed != want || boot.State != MatchState.Menu)
                        return "running: waiting for season setup";
                    C(d.engagement == 1 && d.veterans.Length == 4, $"engagement 2 on file with {d.veterans.Length} veterans (the Mech filtered out)");
                    Wings.TrialTakesChoice = true;
                    Call(m, "Deploy");
                    CNext();
                    return "running: deploying";
                }
                case 1:
                {
                    if (boot.State != MatchState.Playing || boot.AI == null || w == null || w.time < 1f) return "running: waiting for the match";
                    C(Season.Pending == null, "the hand-over taken once");
                    var hud = Object.FindAnyObjectByType<HUDController>();
                    var roster = CarryRoster();
                    for (int t = 0; t < w.SideCount; t++)
                    {
                        var list = Carried(w, t);
                        var home = w.Map.StartPos(t);
                        int typeOk = 0, rankOk = 0, hpOk = 0, nearOk = 0, caped = 0;
                        for (int i = 0; i < list.Count; i++)
                        {
                            var u = list[i];
                            carrySpawn[u.id] = u.pos;
                            if (i < 4 && u.Type == CarryType(i)) typeOk++;
                            if (i < 4 && u.rank == CarryRanks[i] && u.kills == roster[i].kills) rankOk++;
                            if (Mathf.Abs(u.hp - u.MaxHp) < 0.01f && u.MaxHp > u.def.hp) hpOk++;
                            if (Vector2.Distance(u.pos, home) < 25f) nearOk++;
                            var view = u.GetComponent<UnitView>();
                            var cape = view != null ? typeof(UnitView).GetField("cape", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(view) : null;
                            if (cape != null && !cape.Equals(null)) caped++;
                        }
                        C(list.Count == 4 && typeOk == 4 && rankOk == 4 && hpOk == 4 && nearOk == 4,
                          $"team {t}: {list.Count} carried, types {typeOk}/4, ranks and kills {rankOk}/4, full hull {hpOk}/4, within 25 m of home {nearOk}/4");
                        C(caped == 4, $"team {t}: {caped}/4 caped");
                        int cost = 0;
                        foreach (var u in w.units) if (u != null && u.team == t && !u.dying && !u.deserted && !u.wounded) cost += u.def.supplyCost;
                        // supplyUsed also counts what is queued (the AI's first Digger may be): at least the units standing.
                        int vetCost = 0;
                        for (int i = 0; i < 4; i++) vetCost += Defs.Get(CarryType(i)).supplyCost;
                        C(w.factions[t].supplyUsed >= cost && cost < w.SupplyCap(t) && w.SupplyCap(t) == 10 + vetCost,
                          $"team {t}: supply {w.factions[t].supplyUsed} used (standing {cost}) of {w.SupplyCap(t)} (the Foundry's 10 + the veterans' {vetCost}): room to train");
                        if (t == 0 && hud != null)
                        {
                            int named = 0;
                            var lines = new List<string>();
                            for (int i = 0; i < list.Count && i < 4; i++)
                            {
                                string line = hud.Iron.Line(list[i], w) ?? "";
                                var names = roster[i].names;
                                bool ok = line.StartsWith(names[names.Length - 1]) && line.Contains(names[names.Length - 2]);
                                if (i == 1) ok &= line.Contains("painted-over iron: 2 names");
                                if (ok) named++;
                                lines.Add(line);
                            }
                            C(named == 4, $"irons kept {named}/4: " + string.Join(" | ", lines));
                        }
                        else if (t == 0) C(false, "no HUD to read the irons");
                    }
                    boot.SetSpeed(4f);
                    CNext();
                    return "running: 90 game-s with the Commanders on";
                }
                case 2:
                {
                    if (boot.State != MatchState.Playing) return CFinish($"the match ended early ({boot.State})");
                    foreach (var u in Carried(w, 1)) staffFurthest = Mathf.Max(staffFurthest, Vector2.Distance(u.pos, w.Map.StartPos(1)));
                    if (w.time < 90f) return $"running: {w.time:0} game-s";
                    boot.SetSpeed(1f);
                    var ai = Carried(w, 1);
                    float moved = 0f;
                    var orders = new List<string>();
                    foreach (var u in ai)
                    {
                        if (carrySpawn.TryGetValue(u.id, out var p)) moved = Mathf.Max(moved, Vector2.Distance(p, u.pos));
                        orders.Add($"{u.Type} {u.order} {Vector2.Distance(u.pos, w.Map.StartPos(1)):0} m from home");
                    }
                    log.AppendLine($"     the staff's veterans at 90 s: {ai.Count} up, furthest moved {moved:0} m, furthest from home over the 90 s {staffFurthest:0} m"
                                   + $" (bases {Vector2.Distance(w.Map.StartPos(0), w.Map.StartPos(1)):0} m apart); " + string.Join(", ", orders));
                    var mine = Carried(w, 0);
                    C(mine.Count == 4, $"ours all up at 90 s ({mine.Count})");
                    if (mine.Count == 4)
                    {
                        struckId = mine[3].id;   // struck down (the world's own path): not carried on
                        typeof(GameWorld).GetMethod("StrikeDown", BindingFlags.Instance | BindingFlags.NonPublic).Invoke(w, new object[] { mine[3], 150f, 5f, null });
                        C(mine[3].wounded, "the Gunner struck down");
                    }
                    boot.Surrender();
                    CNext();
                    return "running: surrendered";
                }
                case 3:
                {
                    if (boot.State != MatchState.Ended) return "running: waiting for the report";
                    var d = Season.Load(false);
                    var roster = CarryRoster();
                    int kept = 0;
                    var got = new List<string>();
                    foreach (var v in d.veterans)
                    {
                        got.Add($"{(UnitType)v.type} r{v.rank} k{v.kills} [{string.Join(",", v.names)}] p{v.paintedAt}");
                        for (int i = 0; i < 3; i++)
                            if (v.type == roster[i].type && v.rank == roster[i].rank && v.kills >= roster[i].kills
                                && string.Join(",", v.names) == string.Join(",", roster[i].names) && v.paintedAt == roster[i].paintedAt) kept++;
                    }
                    C(d.active && d.engagement == 2 && d.veterans.Length == 3 && kept == 3,
                      $"carried on: {d.veterans.Length} (the struck-down Gunner left out), as they came {kept}/3: " + string.Join("; ", got));
                    var root = m.GetComponent<UIDocument>().rootVisualElement;
                    string rec = root.Q<Label>("endRecord")?.text ?? "";
                    int at = rec.IndexOf("Going on with you:");
                    string going = at >= 0 ? rec.Substring(at) : "";
                    C(going.Contains("Ilse") && going.Contains("Wend") && going.Contains("Joss") && !going.Contains("Edda"), $"report: '{going}'");
                    return CFinish(null);
                }
            }
            return CFinish("bad step");
        }

        static string CFinish(string why)
        {
            cstep = -1;
            return Finish(why);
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
