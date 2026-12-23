// LoreTrials.cs -- checks for the lore's additions to the game (docs/lore/starforge-lore.md):
//   Iron      the iron ledger's rules on ids alone (UI/IronLedger): edit or play mode, answers at once.
//   Orders    the Field Manual's Orders page: its data against the standards' atlas and the mottos
//             (edit mode), and in play the page as built.
//   IronField (play, staged) soldiers of both sides die on the field and recruits are raised: whose
//             iron the recruits wear, read through the HUD's own ledger and the world's own events.
//   Slice     (edit mode) the campaign's words against the lore's writing rules: who says what and how long, the ore's three
//             names, the Commander without a pronoun, British spelling, briefings under 150 words; and against the mission
//             classes: every key they ask for is in the table, every line in it is asked for. Good: "0 failed".
//   Halved    (play, staged) both sides' Mechs of one order: the knight's lines for a halved oath.
// Targets are in each summary. Call as StarForge.EditorTools.LoreTrials.<Name>.
using System.Collections;
using System.Collections.Generic;
using System.Text;
using UnityEngine;
using UnityEngine.UIElements;
using StarForge.Game;
using StarForge.Sim;
using StarForge.UI;
using StarForge.View;
using StarForge.World;

namespace StarForge.EditorTools
{
    public static class LoreTrials
    {
        public static string Slice()
        {
            var sb = new StringBuilder();
            int failed = 0;
            void C(bool ok, string what) { if (!ok) failed++; sb.AppendLine((ok ? "ok   " : "FAIL ") + what); }
            string Some(List<string> l) => l.Count == 0 ? "" : ": " + string.Join("; ", l.GetRange(0, Mathf.Min(6, l.Count)));
            const System.Text.RegularExpressions.RegexOptions IC = System.Text.RegularExpressions.RegexOptions.IgnoreCase;
            bool Has(string text, string words) => System.Text.RegularExpressions.Regex.IsMatch(text, @"\b(" + words + @")\b", IC);
            int Words(string text) => text.Split(new[] { ' ', '\n' }, System.StringSplitOptions.RemoveEmptyEntries).Length;
            var t = StarForge.Campaign.CampaignText.Table;
            List<string> chatty = new List<string>(), learned = new List<string>(), ore = new List<string>(), sex = new List<string>(), spelt = new List<string>(), brief = new List<string>(), cold = new List<string>();
            int soldiers = 0;
            foreach (var kv in t)
            {
                string k = kv.Key, v = kv.Value;
                if (System.Text.RegularExpressions.Regex.IsMatch(k, @"\.(maud|cade|godwin|gisa|mender|kell|sefa)\."))
                {
                    soldiers++;
                    if (Words(v) > 26) chatty.Add($"{k} ({Words(v)} words)");
                    if (Has(v, "quenchstone|Makers|Starforge|Empire|Matriarch|Khan|Compact|Quenching")) learned.Add(k);
                }
                if (k.StartsWith("ui.") && Has(v, "quenchstone|teal")) ore.Add(k);
                if (k.Contains(".cerdic.") && Has(v, "teal|ore")) ore.Add(k);
                // The officer is the Commander: no pronoun, whoever writes.
                if (Has(v, "the officer|Commander") && Has(v, "he|she|his|hers|her|him|himself|herself")) sex.Add(k);
                if (Has(v, "color|gray|armor|honor|center|defense|favor|harbor|traveled|canceled|meters?")) spelt.Add(k);
                if (k.Contains(".cerdic.brief") && Words(v) > 150) brief.Add($"{k} ({Words(v)})");
                if (k.Contains(".cerdic.") && v.Contains("!")) cold.Add(k);
            }
            C(chatty.Count == 0, $"soldiers: who, where, what, in 26 words at most ({soldiers} lines)" + Some(chatty));
            C(learned.Count == 0, "soldiers speak no lore" + Some(learned));
            C(ore.Count == 0, "ore for the interface, quenchstone for the Annalist, teal for soldiers" + Some(ore));
            C(sex.Count == 0, "the Commander has no pronoun" + Some(sex));
            C(spelt.Count == 0, "British spelling" + Some(spelt));
            C(brief.Count == 0, "briefings of 150 words at most" + Some(brief));
            C(cold.Count == 0, "the Annalist does not exclaim" + Some(cold));

            // What the mission classes ask for, against the table.
            string dir = "Assets/StarForge/Scripts/Campaign/Missions/";
            var ids = new Dictionary<string, string> { { "SinceTheLift", "t" }, { "FirstWalk", "t" }, { "TwinSeams", "01" }, { "TheWall", "02" }, { "LongVespers", "03" }, { "SevenMinutes", "04" } };
            var asked = new HashSet<string>();
            var gone = new List<string>();
            var key = new System.Text.RegularExpressions.Regex("\"((?:obj|opt|hint|net|loss|maud|cade|cerdic|gisa|godwin|gervase|mender|pim|walk|touch|note|title)\\.[a-z0-9.]+)\"");
            foreach (var kv in ids)
                foreach (System.Text.RegularExpressions.Match m in key.Matches(System.IO.File.ReadAllText(dir + kv.Key + ".cs")))
                {
                    string g = m.Groups[1].Value;
                    if (g.StartsWith("note.habit")) continue;   // every mission's
                    string full = "m" + kv.Value + "." + g;
                    asked.Add(full);
                    if (!t.ContainsKey(full) && !gone.Contains(full)) gone.Add(full);
                }
            C(asked.Count > 60 && gone.Count == 0, $"every key the missions ask for ({asked.Count}) is in the table" + Some(gone));
            var idle = new List<string>();
            foreach (var k in t.Keys)
                if (System.Text.RegularExpressions.Regex.IsMatch(k, @"^m(t|0[1-4])\.") && k.IndexOf('@') < 0 && !k.EndsWith(".title") && !k.Contains(".cerdic.brief") && !asked.Contains(k)) idle.Add(k);
            C(idle.Count == 0, "every line of theirs is asked for" + Some(idle));
            return $"{failed} failed\n" + sb;
        }

        /// <summary>The ledger's rules, on ids alone. Good: "0 failed". A line names the wearer, then
        /// the names before them, newest first; a seed repeats; a fallen soldier's iron goes to the
        /// next recruit of the side that took it, never to one raised before it came back; iron
        /// taken by the other wing reads "painted-over"; a side's stores hold 48 at most.</summary>
        public static string Iron()
        {
            var sb = new StringBuilder();
            int failed = 0;
            void Check(bool ok, string what) { if (!ok) failed++; sb.AppendLine((ok ? "ok   " : "FAIL ") + what); }

            var a = new IronLedger(); a.Begin(1000u);
            var b = new IronLedger(); b.Begin(1000u);
            var c = new IronLedger(); c.Begin(1037u);
            string l1 = a.Line(1, 0);
            Check(l1.Contains(" · in this iron before: "), "a fresh iron names its wearer and those before: " + l1);
            int same = 0, differ = 0;
            for (int id = 1; id <= 20; id++)
            {
                if (a.Line(id, 0) == b.Line(id, 0)) same++;
                if (a.Line(id, 0) != c.Line(id, 0)) differ++;
            }
            Check(same == 20, $"one seed repeats: {same} of 20 lines alike");
            Check(differ >= 15, $"another seed differs: {differ} of 20 lines");

            // Soldier 2 falls among friends (newest unit alive: 20). Recruit 21 wears it; 2's name comes first.
            string own2 = Own(a.Line(2, 0));
            a.Fallen(2, 0, 0, 20);
            Check(a.Waiting(0) == 1, $"own side keeps the iron: {a.Waiting(0)} waiting");
            string l21 = a.Line(21, 0);
            Check(l21.Contains("before: " + own2), $"the next recruit wears it, the fallen's name first ({own2}): {l21}");
            Check(a.Waiting(0) == 0, "and it has left the stores");

            // Soldier 3 falls when unit 30 is the newest alive: 25, raised before that, must not get it; 31 does.
            string own3 = Own(a.Line(3, 0));
            a.Fallen(3, 0, 0, 30);
            string l25 = a.Line(25, 0);
            Check(a.Waiting(0) == 1, $"one raised before it came back does not wear it (still {a.Waiting(0)} waiting): {l25}");
            string l31 = a.Line(31, 0);
            Check(l31.Contains("before: " + own3), $"one raised after does ({own3}): {l31}");

            // Soldier 4 falls among the other wing: team 1's next recruit wears it painted over, names unread.
            a.Fallen(4, 0, 1, 31);
            Check(a.Waiting(1) == 1 && a.Waiting(0) == 0, $"the other wing took it: {a.Waiting(1)} in its stores");
            string l32 = a.Line(32, 1);
            Check(l32.Contains("painted-over iron") && !l32.Contains("before:"), "its recruit's iron is painted over, the names not read out: " + l32);
            // That iron lost again on its new side stays painted.
            a.Fallen(32, 1, 1, 32);
            string l33 = a.Line(33, 1);
            Check(l33.Contains("painted-over iron"), "and stays painted when handed on: " + l33);
            // Handed on within its new wing, the other wing's names keep their count and its own wearer is read out.
            int Inside(string line)
            {
                int at = line.IndexOf("painted-over iron: ", System.StringComparison.Ordinal);
                if (at < 0) return -1;
                at += "painted-over iron: ".Length;
                int end = line.IndexOf(' ', at);
                return int.TryParse(line.Substring(at, end - at), out int n) ? n : -1;
            }
            Check(Inside(l33) == Inside(l32) && Inside(l32) > 0, $"the other wing's names counted as when painted: {Inside(l32)} then {Inside(l33)}");
            Check(l33.Contains("before: " + Own(l32)), $"and its own wing's wearer since then read out ({Own(l32)}): {l33}");

            for (int id = 100; id < 160; id++) a.Fallen(id, 0, 0, 200);
            Check(a.Waiting(0) == 48, $"a side's stores hold 48 at most: {a.Waiting(0)} after 60 fell");
            sb.Insert(0, $"{failed} failed (issued {a.Issued}, reissued {a.Reissued}, painted {a.Painted}, returned {a.Returned})\n");
            return sb.ToString();
        }

        static string Own(string line)
        {
            int cut = line.IndexOf(" · ", System.StringComparison.Ordinal);
            return cut < 0 ? line : line.Substring(0, cut);
        }

        /// <summary>The opposing staff's read in the world's words (UI/StaffRead, AIMemory's officer). Edit mode,
        /// strings only (the player's memory file is never touched). Good: "0 failed": every setup line and note
        /// over every read style, opening, plan, paid or not, result and leaning has no debug term, no empty slot,
        /// ends each sentence and runs to 3-4 sentences; an old file (no officer, no new histories) loads with its
        /// record kept and gets a whole officer; a marked-up or partial officer is redrawn; bad indices are dropped.</summary>
        public static string StaffReadCheck()
        {
            var sb = new StringBuilder();
            int failed = 0, notes = 0, lines = 0;
            void Check(bool ok, string what) { if (!ok) { failed++; if (failed <= 20) sb.AppendLine("FAIL " + what); } }
            bool Clean(string t)
            {
                if (string.IsNullOrEmpty(t) || t.Trim() != t || !t.EndsWith(".")) return false;
                foreach (var f in StaffRead.Forbidden) if (t.Contains(f)) return false;
                if (t.Contains(" of House ") && t.Contains("'s")) return false;   // the full name is for law and vespers, never a possessive
                // "you" takes the plain verb: "you never stay", never "you never stays".
                if (System.Text.RegularExpressions.Regex.IsMatch(t, @"\byou (seldom |never |always )?(?!as\b)[a-z]+s\b")) return false;
                return !t.Contains(" ,") && !t.Contains("..") && !t.Contains(" .");
            }
            int Sentences(string t) { int n = 0; for (int i = 0; i < t.Length; i++) if (t[i] == '.' && (i == t.Length - 1 || t[i + 1] == ' ')) n++; return n; }

            var mems = new System.Collections.Generic.List<StarForge.AI.AIMemoryData>();
            for (int lean = -1; lean < 5; lean++)
                foreach (int games in new[] { 0, 1, 3 })
                    foreach (bool officer in new[] { true, false })
                    {
                        var m = new StarForge.AI.AIMemoryData { games = games, aggression = 0.3f, expansion = 0.3f, defensive = 0.3f, harass = 0.2f, teching = 0.3f };
                        if (lean == 0) m.aggression = 0.8f; else if (lean == 1) m.expansion = 0.8f; else if (lean == 2) m.defensive = 0.8f;
                        else if (lean == 3) m.harass = 0.8f; else if (lean == 4) m.teching = 0.8f;
                        if (officer) StarForge.AI.AIMemory.EnsureOfficer(m, 1, (uint)(lean * 7 + games + 11));
                        Check(StaffRead.Lean(m) == lean, $"leaning {lean} read as {StaffRead.Lean(m)}");
                        mems.Add(m);
                    }
            int K = (int)StarForge.AI.PlayerStrat.Count, S = (int)StarForge.AI.Strategy.Count;
            foreach (var m in mems)
            {
                for (int top = -1; top < K; top++)
                    for (int last = -1; last < K; last++)
                    {
                        m.styleHistogram = new float[K];
                        if (top >= 0) m.styleHistogram[top] = 0.6f;
                        m.playerOpenings = last >= 0 ? new[] { last } : new int[0];
                        string l = StaffRead.SetupLine(m, 1); lines++;
                        Check(Clean(l) && Sentences(l) >= 1 && Sentences(l) <= 2, $"setup line ({m.games} games, top {top}, last {last}): {l}");
                    }
                for (int style = -1; style < K; style++)
                    for (int open = -1; open < K; open++)
                        for (int plan = 0; plan < S; plan++)
                            for (int res = 0; res < 3; res++)
                                foreach (bool paid in new[] { true, false })
                                {
                                    var f = new StaffRead.Facts { style = style, opening = open, plan = plan, planPaid = paid, result = res, onFile = System.Math.Max(1, m.games) };
                                    string n = StaffRead.Note(m, f, 1); notes++;
                                    int c = Sentences(n);
                                    Check(Clean(n) && c >= 2 && c <= 4, $"note (style {style}, opening {open}, plan {plan}, paid {paid}, result {res}): {c} sentences: {n}");
                                }
            }

            // An old file: the fields of 2026-12-03, nothing of the officer or the new histories.
            var old = StarForge.AI.AIMemory.FromJson("{\"version\":1,\"games\":4,\"aiWins\":2,\"lastRead\":\"macro\",\"recentPlans\":[3,3],\"recentWins\":[1,0]}");
            Check(old.games == 4 && old.aiWins == 2 && old.recentPlans.Length == 2, "an old file keeps its record");
            Check(old.officerGiven == "" && old.playerOpenings.Length == 0 && old.recentPaid.Length == 0, "an old file reads no officer and empty new histories");
            Check(StarForge.AI.AIMemory.OfficerName(old, 1) == "", "an old file has no officer for Red yet");
            Check(StarForge.AI.AIMemory.EnsureOfficer(old, 1, 5u) && StarForge.AI.AIMemory.OfficerName(old, 1).Contains(" of House ") && StarForge.AI.AIMemory.OfficerName(old, 1).Contains(", under the "),
                  "an old file gets a whole officer: " + StarForge.AI.AIMemory.OfficerName(old, 1));
            Check(!StarForge.AI.AIMemory.EnsureOfficer(old, 1, 99u), "a drawn officer is kept");
            Check(StarForge.AI.AIMemory.OfficerName(old, 2) == "", "drawing Red's draws no other wing's");
            // A file of 2026-12-08 (one officer for every match): it becomes Red's, the old fields emptied.
            var single = StarForge.AI.AIMemory.FromJson("{\"version\":1,\"games\":3,\"officerGiven\":\"Piet\",\"officerHouse\":\"Ostrel\",\"officerStar\":\"Wren\"}");
            Check(StarForge.AI.AIMemory.OfficerName(single, 1) == "Piet of House Ostrel, under the Wren" && single.officerGiven == "" && StarForge.AI.AIMemory.OfficerName(single, 0) == "",
                  "a one-officer file keeps its officer as Red's: " + StarForge.AI.AIMemory.OfficerName(single, 1));
            var bad = StarForge.AI.AIMemory.FromJson("{\"version\":1,\"games\":2,\"officerGiven\":\"<b>Odo</b>\",\"officerHouse\":\"Ostrel\",\"officerStar\":\"Wren\",\"wingGiven\":[\"Piet\",\"\",\"{x}\",\"Runa\"],\"wingHouse\":[\"Ostrel\",\"\",\"Brann\",\"\"],\"wingStar\":[\"Wren\",\"\",\"Lark\",\"Key\"],\"playerOpenings\":[9,-1,2],\"recentPaid\":[5,0]}");
            Check(StarForge.AI.AIMemory.OfficerName(bad, 1) == "" && bad.officerGiven == "", "a marked-up officer is dropped whole");
            Check(StarForge.AI.AIMemory.OfficerName(bad, 0) == "Piet of House Ostrel, under the Wren" && StarForge.AI.AIMemory.OfficerName(bad, 2) == "" && StarForge.AI.AIMemory.OfficerName(bad, 3) == "",
                  "per wing: a whole officer kept, a marked-up and a partial one dropped");
            Check(bad.playerOpenings.Length == 1 && bad.playerOpenings[0] == 2 && bad.recentPaid[0] == 1 && bad.recentPaid[1] == 0, "bad opening indices dropped, paid flags 0/1");
            var partial = StarForge.AI.AIMemory.FromJson("{\"version\":1,\"officerGiven\":\"Odo\"}");
            Check(StarForge.AI.AIMemory.OfficerName(partial, 1) == "", "a partial officer is dropped whole");
            var names = new System.Collections.Generic.HashSet<string>();
            int wrongHouse = 0, sameGiven = 0;
            for (uint seed = 0; seed < 64; seed++)
            {
                var d = new StarForge.AI.AIMemoryData();
                for (int w = 0; w < 4; w++)
                {
                    StarForge.AI.AIMemory.EnsureOfficer(d, w, seed * 977u);
                    if (System.Array.IndexOf(StarForge.AI.AIMemory.HousesOf(w), d.wingHouse[w]) < 0) wrongHouse++;
                }
                names.Add(StarForge.AI.AIMemory.OfficerName(d, 1));
                if (new System.Collections.Generic.HashSet<string>(d.wingGiven).Count < 4) sameGiven++;
            }
            Check(names.Count >= 40, $"64 draws give {names.Count} different officers for Red");
            Check(wrongHouse == 0, $"every officer of a house of his own wing: {wrongHouse} of 256 not");
            Check(sameGiven <= 2, $"four wings' officers share a given name in {sameGiven} of 64 files");
            var rt = StarForge.AI.AIMemory.FromJson(JsonUtility.ToJson(old));
            Check(StarForge.AI.AIMemory.OfficerName(rt, 1) == StarForge.AI.AIMemory.OfficerName(old, 1), "the officer survives a save and load");

            // The pools hold none of the lore's or the novella's people, nor a house that is a name there.
            var lore = new StringBuilder();
            foreach (var f in System.IO.Directory.GetFiles(System.IO.Path.Combine(Application.dataPath, "../docs/lore"), "*.md", System.IO.SearchOption.AllDirectories))
                lore.Append(System.IO.File.ReadAllText(f)).Append('\n');
            string loreText = lore.ToString();
            foreach (var n in StarForge.AI.AIMemory.GivenPool)
                Check(!System.Text.RegularExpressions.Regex.IsMatch(loreText, @"\b" + n + @"\b"), $"given name {n} is someone in docs/lore");
            foreach (var n in StarForge.AI.AIMemory.HousePool)
                Check(!System.Text.RegularExpressions.Regex.IsMatch(loreText, @"\b" + n + @"\b"), $"house {n} is a name in docs/lore");

            var sample = mems[14];
            sb.Insert(0, $"{failed} failed · {lines} setup lines, {notes} notes\nsample: {StarForge.AI.AIMemory.OfficerName(sample, 1)}\n  setup: {StaffRead.SetupLine(sample, 1)}\n  note: " +
                StaffRead.Note(sample, new StaffRead.Facts { style = 1, opening = 0, plan = 3, planPaid = true, result = 1, onFile = 2 }, 1) + "\n");
            return sb.ToString();
        }

        /// <summary>Play, at the menu: Operation setup opened as the player does. Good: "0 failed": the officer's
        /// name and the staff's line shown, the debug-only rows absent outside the debug view. The player's memory
        /// file is copied aside first and put back (opening setup draws and saves an officer when it has none).</summary>
        public static string StaffReadMenu()
        {
            if (!Application.isPlaying) return "play mode needed";
            var mc = Object.FindAnyObjectByType<MenuController>();
            if (mc == null) return "no menu";
            string path = StarForge.AI.AIMemory.FilePath, backup = path + ".trialbak";
            bool had = System.IO.File.Exists(path);
            var sb = new StringBuilder();
            int failed = 0;
            void Check(bool ok, string what) { if (!ok) failed++; sb.AppendLine((ok ? "ok   " : "FAIL ") + what); }
            bool mem = MatchSettings.aiMemory;
            try
            {
                if (had) System.IO.File.Copy(path, backup, true);
                MatchSettings.aiMemory = true;
                typeof(MenuController).GetMethod("OpenSetup", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).Invoke(mc, new object[] { false });
                var root = mc.GetComponent<UIDocument>().rootVisualElement;
                var off = root.Q<Label>("oppOfficer");
                var line = root.Q<Label>("oppRead");
                Check(off != null && off.text.Contains(" of House ") && off.resolvedStyle.display == DisplayStyle.Flex, "officer shown: " + off?.text);
                Check(line != null && line.text.Length > 20 && line.resolvedStyle.display == DisplayStyle.Flex, "staff line shown: " + line?.text);
                Check(StarForge.AI.AIMemory.OfficerName(StarForge.AI.AIMemory.Load(), MatchSettings.acrossWing) == off?.text, "the name shown is the one saved");
                bool debugRow = false;
                root.Query<Label>().ForEach(l => { if (l.text != null && l.text.Contains("FORGET ME")) debugRow = true; });
                Check(MatchSettings.debugAI || !debugRow, "no debug memory rows outside the debug view");
            }
            finally
            {
                MatchSettings.aiMemory = mem;
                if (had) { System.IO.File.Copy(backup, path, true); StarForge.Game.SaveSeal.Reconcile("memory", System.IO.File.ReadAllText(path)); } else if (System.IO.File.Exists(path)) System.IO.File.Delete(path);
                if (System.IO.File.Exists(backup)) System.IO.File.Delete(backup);
            }
            sb.Insert(0, $"{failed} failed (memory file {(had ? "put back" : "absent before, removed")})\n");
            return sb.ToString();
        }

        // Around a menu walk that deploys and surrenders (MenuTrials.Walk): the player's memory file copied aside
        // (and absent during the walk, so the setup line and the note read a first engagement), then put back.
        public static string MemoryAside()
        {
            string path = StarForge.AI.AIMemory.FilePath, backup = path + ".walkbak";
            if (System.IO.File.Exists(backup)) return "a copy is already aside: call MemoryBack first";
            if (!System.IO.File.Exists(path)) { System.IO.File.WriteAllText(backup, "<absent>"); return "no memory file; marked absent"; }
            System.IO.File.Move(path, backup);
            return "memory file aside";
        }
        public static string MemoryBack()
        {
            string path = StarForge.AI.AIMemory.FilePath, backup = path + ".walkbak";
            if (!System.IO.File.Exists(backup)) return "nothing aside";
            bool absent = System.IO.File.ReadAllText(backup) == "<absent>";
            if (System.IO.File.Exists(path)) System.IO.File.Delete(path);
            if (absent) System.IO.File.Delete(backup); else { StarForge.Game.SaveSeal.Reconcile("memory", System.IO.File.ReadAllText(backup)); System.IO.File.Move(backup, path); }
            return absent ? "memory file removed (absent before)" : "memory file put back";
        }
        /// <summary>Play, after a deployed match ended (the walk's surrender): what the after-action report's
        /// officer and note labels hold. Good: "0 failed": the name and a clean note, and a match of seconds reads
        /// "saw too little".</summary>
        public static string StaffReadDebrief()
        {
            if (!Application.isPlaying) return "play mode needed";
            var mc = Object.FindAnyObjectByType<MenuController>();
            if (mc == null) return "no menu";
            var root = mc.GetComponent<UIDocument>().rootVisualElement;
            var off = root.Q<Label>("endOppOfficer");
            var note = root.Q<Label>("endNote");
            var sb = new StringBuilder();
            int failed = 0;
            void Check(bool ok, string what) { if (!ok) failed++; sb.AppendLine((ok ? "ok   " : "FAIL ") + what); }
            Check(off != null && off.text.Contains(" of House "), "officer in the report: " + off?.text);
            Check(note != null && note.text.Length > 40, "note: " + note?.text);
            foreach (var f in StaffRead.Forbidden) Check(note == null || !note.text.Contains(f), $"no '{f}' in the note");
            sb.Insert(0, $"{failed} failed\n");
            return sb.ToString();
        }

        /// <summary>The Orders page. Good: "0 failed". Edit mode: all eight orders of the atlas have an
        /// entry, a motto and a standard, and no entry names an order the atlas lacks. In play also:
        /// the manual has five tabs and the page holds eight rows with a standard each.</summary>
        public static string Orders()
        {
            var sb = new StringBuilder();
            int failed = 0;
            void Check(bool ok, string what) { if (!ok) failed++; sb.AppendLine((ok ? "ok   " : "FAIL ") + what); }

            Check(LoreText.Orders.Length == OrderStandards.Count, $"{LoreText.Orders.Length} entries for {OrderStandards.Count} orders");
            for (int i = 0; i < OrderStandards.Count; i++)
            {
                string name = OrderStandards.NameOf(i);
                bool has = false;
                foreach (var o in LoreText.Orders) if (o.name == name) has = true;
                Check(has && LoreText.Motto(name) != null, $"{name}: entry {(has ? "yes" : "NO")}, motto {(LoreText.Motto(name) != null ? "yes" : "NO")}");
            }
            foreach (var o in LoreText.Orders)
                if (OrderStandards.IndexOf(o.name) < 0) Check(false, $"'{o.name}' is no order of the atlas");

            if (UnityEditor.EditorApplication.isPlaying)
            {
                ScrollView page = null;
                VisualElement tabs = null;
                foreach (var doc in Object.FindObjectsByType<UIDocument>())
                {
                    if (doc.rootVisualElement == null) continue;
                    page = page ?? doc.rootVisualElement.Q<ScrollView>("ordersScroll");
                    tabs = tabs ?? doc.rootVisualElement.Q("manualTabs");
                }
                Check(page != null, "the manual has an Orders page");
                int tabCount = tabs != null ? tabs.Query<Label>(className: "m-tab").ToList().Count : 0;   // the Q and E key caps are m-tab-key
                Check(tabCount == 5, $"the manual has five tabs: {tabCount}");
                if (page != null)
                {
                    int rows = 0, standards = 0, mottos = 0;
                    foreach (var row in page.Query<VisualElement>(className: "m-prose-entry").ToList())
                    {
                        rows++;
                        var img = row.Q<Image>();
                        if (img != null && img.sprite != null) standards++;
                        foreach (var l in row.Query<Label>().ToList()) if (l.text.StartsWith("<i>")) { mottos++; break; }
                    }
                    Check(rows == 8 && standards == 8 && mottos == 8, $"rows {rows}, with a standard {standards}, with a motto {mottos} (8 each)");
                }
            }
            else sb.AppendLine("     (edit mode: the page itself is checked in play)");
            sb.Insert(0, $"{failed} failed\n");
            return sb.ToString();
        }

        public static string IronField() => Stage(LoreStage.Kind.Iron, "IronFieldReport");
        public static string IronFieldReport() => StageReport();
        public static string Halved() => Stage(LoreStage.Kind.Halved, "HalvedReport");
        public static string HalvedReport() => StageReport();
        /// <summary>The control pair: the same staging with their knight of another order. Good: "0 failed".</summary>
        public static string HalvedControl() => Stage(LoreStage.Kind.HalvedControl, "HalvedReport");

        static string Stage(LoreStage.Kind kind, string report)
        {
            if (!UnityEditor.EditorApplication.isPlaying) return "not playing";
            foreach (var old in Object.FindObjectsByType<LoreStage>()) Object.Destroy(old.gameObject);
            new GameObject("LoreStage").AddComponent<LoreStage>().kind = kind;
            return $"staging; wait StarForge.EditorTools.LoreTrials.{report} \"done|failed\" (under a minute)";
        }

        static string StageReport()
        {
            LoreStage newest = null;
            foreach (var s in Object.FindObjectsByType<LoreStage>()) if (newest == null || s.born > newest.born) newest = s;
            return newest == null ? "no trial running" : newest.report;
        }
    }

    // Not named after its file: Unity refuses to add a MonoBehaviour whose script lies in an Editor folder.
    public sealed class LoreStage : MonoBehaviour
    {
        public enum Kind { Iron, Halved, HalvedControl }
        public Kind kind;
        public string report = "staging";
        public float born;
        bool memoryWas, spectateWas, saved;
        float scaleWas = 1f;
        GameWorld hooked;
        readonly List<string> said = new List<string>();

        void Awake() { born = Time.realtimeSinceStartup; }

        // The match statics outlive the play session: put back what this set, also when play stops part-way.
        void OnDestroy()
        {
            if (hooked != null) hooked.Event -= OnEvent;
            if (!saved) return;
            MatchSettings.aiMemory = memoryWas;
            MatchSettings.spectate = spectateWas;
            Time.timeScale = scaleWas;
        }

        void OnEvent(GameEvent e)
        {
            if (e.kind == GameEventKind.MechAdvice && e.text != null) said.Add($"team {e.team}: {e.text}");
        }

        IEnumerator Start()
        {
            var boot = GameBootstrap.Instance;
            if (boot == null) { report = "failed: no GameBootstrap"; yield break; }
            memoryWas = MatchSettings.aiMemory;
            spectateWas = MatchSettings.spectate;
            scaleWas = Time.timeScale;
            saved = true;
            if (GameWorld.Instance == null || !GameWorld.Instance.running)
            {
                MatchSettings.aiMemory = false;
                MatchSettings.spectate = true;   // both sides' cards and calls are the trial's to read
                boot.StartMatch();
                yield return new WaitForSecondsRealtime(1.5f);
            }
            var world = GameWorld.Instance;
            if (world == null || !world.running) { report = "failed: no match running"; yield break; }
            Time.timeScale = 1f;
            Vector2 mid = new Vector2(world.MapSize * 0.5f, world.MapSize * 0.5f);
            if (kind == Kind.Iron) yield return IronField(world, mid);
            else yield return Halved(world, boot, mid, kind == Kind.HalvedControl);
        }

        /// <summary>Good: "0 failed". Three of ours beside five of theirs and one of ours falls: the
        /// other wing takes the iron (1 in its stores) and its next recruit's card reads "painted-over".
        /// Four of ours 60 m off and one falls: our stores keep it and our next recruit's card names the
        /// fallen first. Read through the HUD's ledger, fed by the world's own Death events.</summary>
        IEnumerator IronField(GameWorld world, Vector2 mid)
        {
            var hud = FindAnyObjectByType<HUDController>();
            if (hud == null) { report = "failed: no HUD"; yield break; }
            var iron = hud.Iron;
            var sb = new StringBuilder();
            int failed = 0;
            void Check(bool ok, string what) { if (!ok) failed++; sb.AppendLine((ok ? "ok   " : "FAIL ") + what); }

            Vector2 p = world.NearestWalkable(mid), q = world.NearestWalkable(mid + new Vector2(0f, 60f));
            var mixedOurs = new List<Unit>();
            var apart = new List<Unit>();
            for (int i = 0; i < 3; i++) mixedOurs.Add(world.Spawn(UnitType.Trooper, 0, world.NearestWalkable(p + new Vector2(i * 1.5f, 0f))));
            for (int i = 0; i < 5; i++) world.Spawn(UnitType.Trooper, 1, world.NearestWalkable(p + new Vector2(i * 1.5f, 6f)));
            for (int i = 0; i < 4; i++) apart.Add(world.Spawn(UnitType.Trooper, 0, world.NearestWalkable(q + new Vector2(i * 1.5f, 0f))));
            int w0 = iron.Waiting(0), w1 = iron.Waiting(1);
            if (w0 != 0 || w1 != 0) { report = $"failed: irons already wait in the stores ({w0}, {w1}): run it from a fresh play, before any soldier has fallen"; yield break; }
            string takenOwn = Own(iron.Line(mixedOurs[0], world)), keptOwn = Own(iron.Line(apart[0], world));
            sb.AppendLine($"     a card before: {iron.Line(apart[1], world)}");
            // Same frame as the spawn: nobody has fired yet.
            world.Damage(mixedOurs[0], 1e7f, mixedOurs[0].pos, null);
            world.Damage(apart[0], 1e7f, apart[0].pos, null);
            report = "running: the fallen";
            yield return null;
            yield return null;
            yield return new WaitForSecondsRealtime(0.3f);
            Check(iron.Waiting(1) - w1 >= 1, $"beside five of theirs, the other wing took the iron: its stores {w1} -> {iron.Waiting(1)}");
            Check(iron.Waiting(0) - w0 >= 1, $"among friends, ours kept the iron: our stores {w0} -> {iron.Waiting(0)}");
            var recruit1 = world.Spawn(UnitType.Trooper, 1, world.NearestWalkable(p + new Vector2(-20f, 30f)));
            var recruit0 = world.Spawn(UnitType.Trooper, 0, world.NearestWalkable(q + new Vector2(0f, 20f)));
            yield return null;
            string l1 = iron.Line(recruit1, world), l0 = iron.Line(recruit0, world);
            Check(l1 != null && l1.Contains("painted-over iron"), $"their recruit wears it painted over (it was {takenOwn}'s): {l1}");
            Check(l0 != null && l0.Contains("before: " + keptOwn), $"our recruit wears the fallen's, {keptOwn} named first: {l0}");
            sb.Insert(0, $"done: {failed} failed (issued {iron.Issued}, reissued {iron.Reissued}, painted {iron.Painted}, returned {iron.Returned})\n");
            report = sb.ToString();
        }

        static string Own(string line)
        {
            if (line == null) return "?";
            int cut = line.IndexOf(" · ", System.StringComparison.Ordinal);
            return cut < 0 ? line : line.Substring(0, cut);
        }

        /// <summary>Good: "0 failed". Both sides' Mechs of the Sable Oath: our knight says once that the
        /// other is of his order ("my own order" / "of my order"; team 1's Mech never talks, so one call
        /// is all there is to hear); then theirs is killed and ours speaks of it soberly ("He was of my
        /// order"), not "Their Mech is down!".</summary>
        IEnumerator Halved(GameWorld world, GameBootstrap boot, Vector2 mid, bool control)
        {
            var sb = new StringBuilder();
            int failed = 0;
            void Check(bool ok, string what) { if (!ok) failed++; sb.AppendLine((ok ? "ok   " : "FAIL ") + what); }

            hooked = world;
            world.Event += OnEvent;
            var mechs = new Unit[2];
            for (int team = 0; team < 2; team++)
            {
                var d = new MechDesign
                {
                    locomotion = MechLocomotion.Biped, frame = MechFrame.Medium, utility = MechUtility.Shield,
                    className = "Medium-Biped", pilot = team == 0 ? "Marshal Anselm Wrenstar" : "Paladin Osric Larkstar",
                    callsign = team == 0 ? "ANVIL" : "GREYWALL",
                    // The control: their knight of another order, so no halved oath.
                    order = control && team == 1 ? "the Ninth Vigil" : "the Sable Oath",
                };
                d.weapons.Add(MechWeapon.Autocannon);
                var at = world.NearestWalkable(Vector2.Lerp(world.Map.StartPos(team), mid, 0.35f));
                mechs[team] = world.TrialMech(team, d, at, 0f, false, true);   // its side's Mech
            }
            sb.AppendLine($"     brains {(boot.MechBrains[0] != null ? "0" : "-")}{(boot.MechBrains[1] != null ? "1" : "-")}, " +
                          $"side Mechs {(world.MechOf(0) != null ? "0" : "-")}{(world.MechOf(1) != null ? "1" : "-")}, " +
                          $"designs {(world.factions[0].design != null ? "0" : "-")}{(world.factions[1].design != null ? "1" : "-")}, " +
                          $"{(mechs[0].pos - mechs[1].pos).magnitude:0} m apart");
            Time.timeScale = 4f;
            report = "running: waiting for the knights";
            float until = Time.realtimeSinceStartup + 25f;
            while (Time.realtimeSinceStartup < until && Count("my own order", "of my order, Commander") < 1) yield return null;
            yield return new WaitForSecondsRealtime(3f);
            int halved = Count("my own order", "of my order, Commander");
            int warned = Count("Enemy Mech on the field");
            if (control)
            {
                Check(warned >= 1, $"control: our knight warned of their Mech: {warned} warning(s)");
                Check(halved == 0, $"control (their knight of the Ninth Vigil): no halved oath named: {halved} such call(s) heard");
            }
            else Check(halved == 1, $"our knight names the halved oath, once: {halved} such call(s) heard");

            if (Unit.Live(mechs[1]))
            {
                world.Damage(mechs[1], 1e7f, mechs[1].pos, null);
                report = "running: their Mech has fallen";
                until = Time.realtimeSinceStartup + 20f;
                while (Time.realtimeSinceStartup < until && Count("He was of my order") < 1 && Count("Their Mech is down!", "Their champion has fallen") < 1) yield return null;
                yield return new WaitForSecondsRealtime(1f);
                int own = Count("He was of my order"), other = Count("Their Mech is down!", "Their champion has fallen");
                if (control)
                {
                    Check(own == 0, $"control: no word of his order's fallen: {own}");
                    Check(other >= 1, $"control: the plain call for a fallen enemy Mech: {other}");
                }
                else
                {
                    Check(own >= 1, $"the survivor speaks of his order's fallen: {own}");
                    Check(other == 0, $"and not as of any other: {other}");
                }
            }
            else Check(false, "their Mech fell before the trial killed it");
            Time.timeScale = scaleWas;
            world.Event -= OnEvent;
            hooked = null;
            sb.AppendLine($"     every call heard ({said.Count}):");
            foreach (var s in said) sb.AppendLine("       " + s);
            sb.Insert(0, $"done: {failed} failed\n");
            report = sb.ToString();
        }

        int Count(params string[] parts)
        {
            int n = 0;
            foreach (var s in said)
                foreach (var p in parts)
                    if (s.Contains(p)) { n++; break; }
            return n;
        }
    }
}
