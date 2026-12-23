// CampaignTrials.cs -- the campaign's foundations (Scripts/Campaign, Game/MatchRules; backlog 31 phase 1 and 11).
// Call as StarForge.EditorTools.CampaignTrials.<Name>. The missions here are samples of the trials' own: they are in the
// Editor's assembly, on no menu, and their lines are laid over the text table only while a trial runs.
//   Save      (edit mode) the sealed file: round trip, cut short, unsealed, a newer version, nonsense. Good: "0 failed".
//   Text      (edit mode) the shipped table: form, slots, wings, words the lore forbids, names. Good: "0 failed".
//   Rules     (edit mode) MatchRules by itself: a default bars nothing, each switch bars its own. Good: "0 failed".
//   Loads     (play, ~1 min) both samples deployed through the real scene reload: forces, tech, sky, house, ore, walls,
//             wings, grade, the cheat gate, the menu's clearing. Good: "0 failed".
//   Triggers  (play, ~1 min) every kind of trigger once and only once, a phase's going with it, the objectives panel, the
//             dialogue strip and its hold, the named, the roll and its record. Pictures: Temp/campaign_*.png. "0 failed".
//   Orders    (play, ~2 min) the staff across told to hold, to guard, to strike. Good: "0 failed".
//   Winnable  (play, ~2 min) a staff plays the player's side of each sample to its end. Good: each won, 0 errors.
//   Idle      (play, ~1 min) nobody plays the player's side: not won in 8 game minutes. Good: "0 failed".
//   AllowList (play, ~2 min) a staff with a base that may make seven things and no second Foundry, against one with all, to
//             900 s: only those made, the ore spent, no wait for what is barred. Good: "0 failed".
//   NoMechs   (play, 1-3 min) an observed match with Operation setup's MECHS at NONE, both staffs, to its end:
//             0 bays, 0 Mechs, a winner, 0 errors. Good: "0 failed".
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using StarForge.AI;
using StarForge.Campaign;
using StarForge.Game;
using StarForge.Sim;
using StarForge.UI;
using StarForge.View;
using StarForge.World;
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;
using Object = UnityEngine.Object;

namespace StarForge.EditorTools
{
    public static partial class CampaignTrials
    {
        static string Stage<T>(string what) where T : BugTrial
        {
            if (!EditorApplication.isPlaying) return "not playing";
            var old = Object.FindAnyObjectByType<T>();
            if (old != null) Object.DestroyImmediate(old.gameObject);
            new GameObject(typeof(T).Name).AddComponent<T>();
            return "staging; wait StarForge.EditorTools.CampaignTrials." + what + "Report";
        }

        static string Report<T>() where T : BugTrial
        {
            var r = Object.FindAnyObjectByType<T>();
            return r == null ? "no trial running" : r.report;
        }

        public static string Loads() => Stage<SampleLoads>("Loads");
        public static string LoadsReport() => Report<SampleLoads>();
        public static string Triggers() => Stage<SampleTriggers>("Triggers");
        public static string TriggersReport() => Report<SampleTriggers>();
        public static string Orders() => Stage<SampleOrders>("Orders");
        public static string OrdersReport() => Report<SampleOrders>();
        public static string Winnable() => Stage<SampleWinnable>("Winnable");
        public static string WinnableReport() => Report<SampleWinnable>();
        public static string Idle() => Stage<SampleIdle>("Idle");
        public static string IdleReport() => Report<SampleIdle>();
        public static string AllowList() => Stage<AllowListMatch>("AllowList");
        public static string AllowListReport() => Report<AllowListMatch>();
        public static string NoMechs() => Stage<NoMechsMatch>("NoMechs");
        public static string NoMechsReport() => Report<NoMechsMatch>();
        /// <summary>The same with Ironclads put down for side 0: does the staff across still answer with the lance, no bay needed?</summary>
        public static string NoMechsIronclads() => Stage<NoMechsIroncladMatch>("NoMechsIronclads");
        public static string NoMechsIroncladsReport() => Report<NoMechsIroncladMatch>();
        /// <summary>And with 1,500 ore given to the staff across at the same moment: what it does when it can pay.</summary>
        public static string NoMechsIroncladsRich() => Stage<NoMechsIroncladRich>("NoMechsIroncladsRich");
        public static string NoMechsIroncladsRichReport() => Report<NoMechsIroncladRich>();
        /// <summary>What the saving costs the staff that answers: the same four match seeds with it and without (LegacyLance).</summary>
        public static string IroncladPairNew() { IroncladPairs.Old = false; return Stage<IroncladPairs>("IroncladPair"); }
        public static string IroncladPairOld() { IroncladPairs.Old = true; return Stage<IroncladPairs>("IroncladPair"); }
        public static string IroncladPairReport() => Report<IroncladPairs>();

        // ---------------------------------------------------------------- edit mode
        public static string Save()
        {
            var sb = new StringBuilder();
            int failed = 0;
            void C(bool ok, string what) { if (!ok) failed++; sb.AppendLine((ok ? "ok   " : "FAIL ") + what); }
            string dir = Path.Combine(Directory.GetCurrentDirectory(), "Temp", "campaign_save_trial");
            Directory.CreateDirectory(dir);
            CampaignStore.TestFolder = dir;
            string path = CampaignData.FilePath, aside = path + ".refused";
            void Fresh() { File.Delete(path); foreach (var f in Directory.GetFiles(dir)) File.Delete(f); CampaignStore.Refused = null; }
            void Write(string json, bool seal = true) { Fresh(); File.WriteAllText(path, seal ? SaveSeal.Seal("campaign", json) : json); }
            try
            {
                Fresh();
                C(!CampaignData.Load().active && CampaignStore.Refused == null, "no file: no campaign, nothing refused");
                var d = CampaignData.New(Wings.Green, Wings.Blue, CampaignDifficulty.Hard);
                var e = d.Entry("01");
                e.plays = 3; e.won = true; e.bestTime = 412.5f; e.optionals = new[] { "obj.cade" };
                d.roll = new[]
                {
                    new CampaignSoldier { type = (int)UnitType.Trooper, rank = 3, kills = 9, names = new[] { "Ilse", "Odo" }, paintedAt = 1, fields = 2, wounds = 1, squad = "Lark", capeAt = "01" },
                    new CampaignSoldier { type = (int)UnitType.Trooper, rank = 0, role = "cade", names = new[] { "Cade" } },
                };
                e.roll = d.roll;
                d.named = new[] { "lark" }; d.gifts = new[] { "a" }; d.requisitions = new[] { "b" };
                d.Set("spared"); d.Set("spared");
                d.quenchstoneFed = 1200; d.soldiersLost = 7; d.fieldsDecided = 1;
                d.fallen = new[] { new CampaignFallen { name = "Wend", mission = "01", rank = 2, kills = 4, type = (int)UnitType.Trooper } };
                d.rival = StarForge.AI.AIMemory.Checked(d.rival);   // as a load leaves it: a fresh one has its arrays still empty
                C(d.Save() && File.Exists(path) && !File.Exists(path + ".tmp"), "saved, no .tmp left");
                var r = CampaignData.Load();
                C(CampaignStore.Refused == null && JsonUtility.ToJson(r) == JsonUtility.ToJson(d), "round trip: every field the same");
                C(r.roll.Length == 2 && r.roll[1].role == "cade" && r.roll[0].names.Length == 2 && r.flags.Length == 1 && r.Won("01") && !r.Won("02"), "roll, names, flags, result read back");

                string text = File.ReadAllText(path), json = JsonUtility.ToJson(d);
                Fresh(); File.WriteAllText(path, text.Substring(0, text.Length / 2));
                C(!CampaignData.Load().active && CampaignStore.Refused != null, "cut short: refused (" + CampaignStore.Refused + ")");
                Fresh(); File.WriteAllText(path, text.Replace("\"soldiersLost\": 7", "\"soldiersLost\": 0"));
                C(!CampaignData.Load().active && CampaignStore.Refused != null, "edited by hand: refused (" + CampaignStore.Refused + ")");
                string refusedText = File.ReadAllText(path);
                C(CampaignData.New(0, 1, CampaignDifficulty.Story).Save() && File.Exists(aside) && File.ReadAllText(aside) == refusedText && CampaignData.Load().active, "saving over a refused file keeps it beside the new one");
                Fresh(); File.WriteAllText(path, SaveSeal.Seal("campaign", json.Replace("\"version\":2", "\"version\":3")));
                string newer = File.ReadAllText(path);
                CampaignData.New(0, 1, CampaignDifficulty.Story).Save();   // nobody loaded it first
                C(File.Exists(aside) && File.ReadAllText(aside) == newer, "saving without a load first keeps a file it could not have read");
                File.WriteAllText(path, "second"); CampaignData.Load(); CampaignData.New(0, 1, CampaignDifficulty.Story).Save();
                C(File.Exists(aside + "2") && File.ReadAllText(aside + "2") == "second" && File.ReadAllText(aside) == newer, "a second refused file stands beside the first");
                Fresh(); var good = CampaignData.New(0, 1, CampaignDifficulty.Story); good.Save(); CampaignData.Load(); good.Save();
                C(!File.Exists(aside), "a good file is saved over with no copy left");
                Write(json, false);
                C(!CampaignData.Load().active && CampaignStore.Refused != null, "no seal: refused (" + CampaignStore.Refused + ")");
                Write(json.Replace("\"version\":2", "\"version\":3"));
                C(!CampaignData.Load().active && CampaignStore.Refused.Contains("newer"), "a newer version: refused whole (" + CampaignStore.Refused + ")");
                Write(json.Replace("\"version\":2", "\"version\":0"));
                C(!CampaignData.Load().active && CampaignStore.Refused != null, "no version: refused (" + CampaignStore.Refused + ")");
                // A file of phase 1: no notes and no file of the rival's in it.
                var old = JsonUtility.FromJson<CampaignData>(json);
                old.notes = null; old.rival = null;
                Write(JsonUtility.ToJson(old).Replace("\"version\":2", "\"version\":1"));
                var up = CampaignData.Load();
                C(up.active && CampaignStore.Refused == null && up.version == CampaignData.Version && up.Won("01") && up.notes.Length == 0 && up.rival != null && up.NoteOf("01") == null, "a version 1 file: read, brought up, nothing lost (" + CampaignStore.Refused + ")");
                Fresh();
                up.AddNote("01", "Four times."); up.AddNote("01", "twice"); up.rival.games = 3; up.Save();
                var back = CampaignData.Load();
                C(back.NoteOf("01") != null && back.notes.Length == 1 && back.rival.games == 3, $"a note and her file: written and read back (\"{back.NoteOf("01")}\")");
                Write(json.Replace("\"playerWing\":2", "\"playerWing\":0"));
                C(!CampaignData.Load().active && CampaignStore.Refused != null, "one wing twice: refused");
                Write("not json {{{");
                C(!CampaignData.Load().active && CampaignStore.Refused != null, "not json: refused (" + CampaignStore.Refused + ")");

                // Sealed but wrong: what cannot stand is dropped, the rest kept.
                var w = CampaignData.New(Wings.Blue, Wings.Red, CampaignDifficulty.Standard);
                w.roll = Enumerable.Range(0, 9).Select(i => new CampaignSoldier { type = (int)UnitType.Trooper, rank = 2, kills = -i }).ToArray();
                w.roll[0].type = 999; w.roll[1].type = (int)UnitType.Mech; w.roll[1].role = "knight"; w.roll[2].rank = 0; w.roll[3].rank = 9;
                w.roll[4].names = new[] { "a", "", null, "b" }; w.roll[4].paintedAt = 40;
                w.named = new[] { "1", "2", "3", "4" };
                w.fallen = new[] { new CampaignFallen { type = -5 }, new CampaignFallen { name = "<b>x</b>", type = (int)UnitType.Trooper } };
                w.Save();
                var k = CampaignData.Load();
                C(k.active && k.roll.Length == 5 && k.roll.All(s => s.type == (int)UnitType.Trooper && s.rank == 2 && s.kills == 0), $"nonsense soldiers dropped, the rest kept ({k.roll.Length} of 9)");
                C(k.roll.Length > 0 && k.roll[0].names.Length == 2 && k.roll[0].paintedAt == -1 && k.named.Length == 3 && k.fallen.Length == 1, "empty names, a wild paint mark, a fourth named thing and a nobody dropped");
                w.results = new[] { new MissionResult { id = "01" }, new MissionResult { id = "01" } };
                Write(JsonUtility.ToJson(w));
                C(!CampaignData.Load().active && CampaignStore.Refused != null, "one mission twice: refused");
                var t = CampaignData.New(0, 1, CampaignDifficulty.Story);
                t.transient = true;
                Fresh();
                C(!t.Save() && !File.Exists(path), "a trial's campaign writes nothing");
                C(Path.GetDirectoryName(path) == dir, "all of it away from the player's own file");

                // The grades (campaign-design.md, section 7).
                string G(CampaignDifficulty x) => string.Join(" ", Enumerable.Range(1, 5).Select(a => StarForge.Campaign.Campaign.GradeOf(x, a).ToString().Substring(0, 1)));
                C(G(CampaignDifficulty.Story) == "R R R R R" && G(CampaignDifficulty.Standard) == "R V V V C" && G(CampaignDifficulty.Hard) == "V V C C C",
                  $"grades by act: {G(CampaignDifficulty.Story)} / {G(CampaignDifficulty.Standard)} / {G(CampaignDifficulty.Hard)}");
            }
            catch (Exception x) { C(false, "threw " + x); }
            finally
            {
                Fresh();
                CampaignStore.TestFolder = null;
                try { Directory.Delete(dir); } catch (IOException) { }
            }
            return $"{failed} failed\n" + sb;
        }

        // Words the lore keeps out of any text (starforge-lore.md, section 13), and a wing's colour as a slip of the pen.
        static readonly string[] Forbidden = { "magic", "magical", "spell", "sorcery", "sorcerer", "wizard", "god", "gods", "robot", "robots", "programmed",
            "rebel", "rebels", "traitor", "traitors", "heretic", "heretics", "alien", "aliens", "enemy scum", "earth" };

        public static string Text()
        {
            var sb = new StringBuilder();
            int failed = 0;
            void C(bool ok, string what) { if (!ok) failed++; sb.AppendLine((ok ? "ok   " : "FAIL ") + what); }
            CampaignText.Reload();
            var asset = Resources.Load<TextAsset>(CampaignText.Resource);
            if (asset == null) return "1 failed\nFAIL no table at Resources/" + CampaignText.Resource;
            var faults = new List<string>();
            var t = CampaignText.Parse(asset.text, faults);
            C(faults.Count == 0, $"{t.Count} lines, {faults.Count} faults" + (faults.Count > 0 ? ": " + string.Join("; ", faults.Take(5)) : ""));
            C(new[] { "ui.objective", "ui.optional", "ui.continue" }.All(t.ContainsKey), "the panels' own words are there");
            var kinds = new Regex(@"^(ui|who|intro|note|m[0-9a-z]+)\.[a-z0-9_.]+(@(blue|red|green|yellow))?$");
            var odd = t.Keys.Where(k => !kinds.IsMatch(k)).ToList();
            C(odd.Count == 0, "keys as ui.*, who.*, intro.*, note.*, m<id>.*" + (odd.Count > 0 ? ": not " + string.Join(", ", odd.Take(5)) : ""));
            // A line one wing says its own way: the other three have theirs, or a plain one stands behind it; and the same slots.
            var lone = new List<string>(); var slotted = new List<string>();
            var slot = new Regex(@"\{([a-z]+)\}");
            string Slots(string s) => string.Join(",", slot.Matches(s).Select(m => m.Value).Distinct().OrderBy(x => x));
            foreach (var g in t.Keys.Where(k => k.Contains('@')).GroupBy(k => k.Substring(0, k.IndexOf('@'))))
            {
                if (!t.ContainsKey(g.Key) && g.Count() < 4) lone.Add(g.Key);
                if (g.Concat(t.ContainsKey(g.Key) ? new[] { g.Key } : new string[0]).Select(k => Slots(t[k])).Distinct().Count() > 1) slotted.Add(g.Key);
            }
            C(lone.Count == 0, "every wing has every line" + (lone.Count > 0 ? ": not " + string.Join(", ", lone.Take(5)) : ""));
            C(slotted.Count == 0, "a line's wings fill the same slots" + (slotted.Count > 0 ? ": not " + string.Join(", ", slotted.Take(5)) : ""));
            C(t.All(kv => kv.Value.Count(c => c == '{') == slot.Matches(kv.Value).Count && kv.Value.Count(c => c == '}') == slot.Matches(kv.Value).Count), "no broken slot");
            var bad = new List<string>();
            foreach (var kv in t)
                foreach (var w in Forbidden) if (Regex.IsMatch(kv.Value, $@"\b{w}\b", RegexOptions.IgnoreCase)) bad.Add($"{kv.Key} \"{w}\"");
            C(bad.Count == 0, "no word the lore forbids" + (bad.Count > 0 ? ": " + string.Join(", ", bad.Take(5)) : ""));
            // The Annalist never says which wing the listener serves (his lines are *.cerdic.*).
            var told = t.Where(kv => kv.Key.Contains(".cerdic.") && Regex.IsMatch(kv.Value, @"\b(blue|red|green|yellow)\b", RegexOptions.IgnoreCase)).Select(kv => kv.Key).ToList();
            C(told.Count == 0, "the Annalist names no colour" + (told.Count > 0 ? ": " + string.Join(", ", told) : ""));
            // The cast's given names are outside the pools the game draws from.
            var pool = new HashSet<string>(AIMemory.GivenPool);
            foreach (var (type, field) in new[] { (typeof(IronLedger), "Given"), (typeof(MechParts), "Given") })
                if (type.GetField(field, System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static)?.GetValue(null) is string[] names) foreach (var n in names) pool.Add(n);
                else C(false, $"{type.Name}.{field} not found: its names are unchecked");
            var clash = t.Where(kv => kv.Key.StartsWith("who.")).SelectMany(kv => Regex.Matches(kv.Value, @"\b[A-Z][a-z]+\b").Select(m => m.Value)).Where(pool.Contains).Distinct().ToList();
            C(clash.Count == 0, $"no speaker shares a name with the {pool.Count} the game draws" + (clash.Count > 0 ? ": " + string.Join(", ", clash) : ""));
            C(CampaignText.Get("no.such.key") == "[no.such.key]" && CampaignText.Missing.Count == 1, "a missing key shows itself and is counted (one warning above is this line's)");
            CampaignText.Overlay("x.y = {n} men\nx.y@red = {n} of ours");
            C(CampaignText.Get("x.y", Wings.Red, ("n", 3)) == "3 of ours" && CampaignText.Get("x.y", Wings.Blue, ("n", 3)) == "3 men", "slots and a wing's own line");
            CampaignText.Reload();
            return $"{failed} failed\n" + sb;
        }

        public static string Rules()
        {
            var sb = new StringBuilder();
            int failed = 0;
            void C(bool ok, string what) { if (!ok) failed++; sb.AppendLine((ok ? "ok   " : "FAIL ") + what); }
            string Barred(MatchRules r, int team) =>
                string.Join(" ", Enumerable.Range(0, (int)UnitType.Count).Where(i => r.Bars(team, (UnitType)i)).Select(i => ((UnitType)i).ToString()));
            var d = new MatchRules();
            C(Barred(d, 0) == "" && Barred(d, 1) == "" && !d.TrySky(out _) && d.grade == null && d.wings == null && d.oreScale == 1f && d.fieldWalls.Count == 0
              && d.house == HouseRule.Drawn && d.cloisters == -1 && d.morale && d.capes && d.celebrants, "a default bars nothing and names nothing");
            C(d.Side(0).foundry && d.Side(0).diggers == 5 && d.Side(0).ore < 0 && d.Side(0).stands == SideStands.Works && d.Side(0).forces.Count == 0, "the usual start");
            C(Barred(new MatchRules { mechs = false }, 0) == "MechBay" && Barred(new MatchRules { mechs = false }, 1) == "MechBay", "no Mechs: the bay, and the Mech-Hunter stays");
            C(Barred(new MatchRules { lance = false }, 1) == "MechHunter", "no lance: the Mech-Hunter alone");
            C(Barred(new MatchRules { wounds = false }, 0) == "FieldHospital", "no wounds: the field hospital alone");
            var a = new MatchRules();
            a.Side(0).Allow(UnitType.Garrison, UnitType.Trooper);
            C(!a.Bars(0, UnitType.Trooper) && a.Bars(0, UnitType.Mauler) && Barred(a, 1) == "", "a side's list is that side's only");
            a.Side(1).UnitsOnly();
            C(!a.Side(1).foundry && a.Side(1).diggers == 0 && a.Side(1).stands == SideStands.Anyone && a.Bars(1, UnitType.Foundry) && a.Bars(1, UnitType.Trooper), "units only: no base, nothing to make, it stands while anyone does");
            bool was = MatchSettings.noMechs, season = Season.InMatch;
            MatchSettings.noMechs = true;
            C(!MatchRules.ForMatch(true).mechs && MatchRules.ForMatch(false).mechs, "Operation setup's NONE: a deployed match's only");
            Season.InMatch = true;
            C(MatchRules.ForMatch(true).mechs, "and never a season's");
            Season.InMatch = season;
            MatchSettings.noMechs = was;
            return $"{failed} failed\n" + sb;
        }
    }

    // ==================================================================== the samples
    /// <summary>Soldiers only: a squad and its recruit hold a kept house on the Night of the Quenching; help comes; they
    /// hold to a time. The staff across has a base, no Mechs and four things it may train.</summary>
    public sealed class SampleHold : Mission
    {
        public override string Id => "t1";
        public override uint MapSeed => 1000u;
        public override int Act => 1;
        public const float HoldTo = 260f;

        public override void Setup(MatchRules r)
        {
            r.mechs = false;
            r.lance = false;
            r.morale = false;
            r.sky = SkyRule.Quenching;
            r.skyAt = 60f;
            r.house = HouseRule.Always;
            r.cloisters = 0;
            r.oreScale = 0.5f;
            r.fieldWalls.Add(new Vector3(MapInfo.Instance.StartPos(0).x + 22f, MapInfo.Instance.StartPos(0).y + 18f, 45f));
            var us = r.Side(MissionRun.Us).UnitsOnly();
            us.stands = SideStands.Mission;
            us.forces.Add(new Force(UnitType.Trooper, 1, role: "cade"));
            us.forces.Add(new Force(UnitType.Trooper, 7));
            us.forces.Add(new Force(UnitType.Mauler, 1, rank: 1, role: "vespers"));
            r.Side(MissionRun.Across).Allow(UnitType.Foundry, UnitType.Bunkhouse, UnitType.Garrison, UnitType.Worker, UnitType.Trooper);
        }

        public override void Run(MissionRun m)
        {
            m.Keep("cade");
            var hold = m.Goal("obj.hold", until: HoldTo);
            var cade = m.Extra("obj.cade");
            m.Say("maud", "maud.start");
            m.At("help", 40f, () => { m.Arrive(MissionRun.Us, new Force(UnitType.Mauler, 5)); m.Net("net.help", m.World.Map.StartPos(0)); });
            m.OnFall("cade", () => m.Missed(cade));
            m.When("all gone", () => m.Standing(MissionRun.Us) == 0, () => m.Lose("lost.all"));
            m.At("held", HoldTo, () => { if (m.Stands("cade")) m.Met(cade); m.Met(hold); m.Win(); });
        }
    }

    /// <summary>A base against a walled outpost: one side's structures and guards put down beforehand, no base behind them.</summary>
    public sealed class SampleTake : Mission
    {
        public override string Id => "t2";
        public override uint MapSeed => 1000u;
        public override int Act => 2;
        public override void Setup(MatchRules r)
        {
            r.sky = SkyRule.Day;
            r.house = HouseRule.Never;
            var us = r.Side(MissionRun.Us);
            us.ore = 600;
            us.forces.Add(new Force(UnitType.Garrison));
            us.forces.Add(new Force(UnitType.Trooper, 8));
            us.forces.Add(new Force(UnitType.Mauler, 3));
            var them = r.Side(MissionRun.Across).UnitsOnly();
            them.stands = SideStands.Works;
            them.forces.Add(new Force(UnitType.Garrison));
            them.forces.Add(new Force(UnitType.Sentinel, 2));
            them.forces.Add(new Force(UnitType.Trooper, 6));
        }

        public override void Run(MissionRun m)
        {
            m.Goal("obj.take", need: 3);
            var o = m.Objectives[0];
            m.On("first", GameEventKind.Death, e => e.unit != null && e.unit.team == MissionRun.Across && e.unit.def.building, _ => o.have++);
            m.When("no guard", () => m.Standing(MissionRun.Across) == 0, () => m.Net("net.clear"));
        }
    }

    /// <summary>Every kind of trigger, quickly.</summary>
    public sealed class SampleBells : Mission
    {
        public override string Id => "t3";
        public override uint MapSeed => 1000u;
        public override int Act => 5;
        public readonly List<string> log = new List<string>();
        public Objective goal, extra, late;
        public bool holdLine = true;

        public override void Setup(MatchRules r)
        {
            r.sky = SkyRule.Quenching;
            r.skyAt = 34f;
            r.house = HouseRule.Never;
            r.Side(0).forces.Add(new Force(UnitType.Trooper, 1, role: "cade"));
            r.Side(0).forces.Add(new Force(UnitType.Trooper, 1, role: "kin"));
            for (int t = 0; t < 2; t++) r.Side(t).stands = SideStands.Mission;
        }

        public override void Run(MissionRun m)
        {
            void Note(string s) => log.Add(s);
            m.Keep("cade");
            goal = m.Goal("obj.hold", need: 2);
            extra = m.Extra("obj.cade");
            late = m.Extra("obj.late", until: 12f);
            m.Say("maud", "maud.start");
            m.Say("gervase", "gervase.turn", hold: holdLine);
            m.Say("averil", "averil.end");
            m.At("at", 3f, () => { Note("at"); goal.have = 1; });
            m.After("after", 4f, () => { Note("after"); m.After("after2", 1f, () => Note("after2")); });
            int asked = 0;
            m.When("when", () => ++asked > 20, () => Note("when"));
            m.AtSky("star", SkyHour.FirstStar, () => Note("star"));
            m.AtSky("dark", SkyHour.Darkening, () => Note("dark"));
            m.OnFall("kin", () => { Note("fall"); m.Arrive(MissionRun.Us, new Force(UnitType.Trooper, 3, rank: 2)); });
            m.On("notice", GameEventKind.Notice, e => e.text == m.Text("net.help"), _ => Note("notice"));
            m.Enter("one", () =>
            {
                m.At("never", 9f, () => Note("never"));
                m.OnFall("cade", () => Note("cade fell"));   // and again in the next phase: the name is free by then
                m.At("one", 6f, () => { Note("one"); m.Enter("two", () => { m.OnFall("cade", () => Note("cade fell")); m.At("two", 8f, () => { Note("two"); m.Net("net.help"); }); }); });
                m.On("last", GameEventKind.Death, e => e.unit != null && e.unit.team == MissionRun.Us && e.unit.kills == 5, _ => { Note("last"); m.Met(extra); });
            });
        }
    }

    // ==================================================================== the trials
    public abstract class CampaignTrial : BugTrial
    {
        const string Lines =
            "mt1.obj.hold = Hold to the hour\nmt1.obj.cade = Bring Cade through\nmt1.maud.start = Lark here, on the wall. Nothing yet.\nmt1.net.help = Maulers down the road, five.\nmt1.lost.all = nobody was left on the field\n" +
            "mt2.obj.take = Take the outpost down\nmt2.net.clear = Nobody up over there.\n" +
            "mt3.obj.hold = Listen for the bells\nmt3.obj.cade = Bring Cade through\nmt3.obj.late = Be early\nmt3.maud.start = Lark here. Two of us, and the lamp lit.\nmt3.net.help = Field net, one word.\n" +
            "mt3.gervase.turn = I have the bridge, Commander. I will hold it while you bring the others over, and I will tell you when I cannot.\nmt3.averil.end = The first star is up.";

        protected GameBootstrap boot;
        protected readonly StringBuilder sb = new StringBuilder();
        protected int failed;
        internal RosterTrials.ErrorCount errors;
        bool pinned;

        protected void C(bool ok, string what) { if (!ok) failed++; sb.AppendLine((ok ? "ok   " : "FAIL ") + what); }
        protected MissionDirector Dir => boot != null ? boot.Mission : null;

        protected void Prepare()
        {
            DontDestroyOnLoad(gameObject);
            errors = new RosterTrials.ErrorCount();
            MatchSettings.aiMemory = false;
            CampaignText.Overlay(Lines);
        }

        protected static CampaignData Sheet() { var d = CampaignData.New(Wings.Green, Wings.Yellow, CampaignDifficulty.Standard); d.transient = true; return d; }

        /// <summary>The mission through the game's own way in: the scene anew, on its map.</summary>
        protected IEnumerator Field(Mission m, CampaignData d, bool proxy = false)
        {
            var old = GameWorld.Instance;
            StarForge.Campaign.Campaign.Deploy(m, d, proxy);
            yield return Loaded(old);
        }

        protected IEnumerator Loaded(GameWorld old)
        {
            float until = Time.realtimeSinceStartup + 40f;
            do
            {
                yield return null;
                world = GameWorld.Instance;
                boot = GameBootstrap.Instance;
                map = MapInfo.Instance;
            } while ((world == null || ReferenceEquals(world, old) || boot == null || boot.State != MatchState.Playing) && Time.realtimeSinceStartup < until);
            if (boot == null || boot.State != MatchState.Playing) incomplete = "no match after the reload";
            // The Mac's own pointer, resting at the Game view's edge, scrolled the view away and passed the first lesson.
            var rig = UnityEngine.Object.FindAnyObjectByType<StarForge.View.RTSCamera>();
            if (rig != null) rig.edgeBand = -1000f;
        }

        /// <summary>As an evaluation plays: the step pinned, 8x.</summary>
        protected void Fast() { AIEvalRunner.Pin(); pinned = true; Undrawn.Apply(); Time.timeScale = 8f; }
        protected void Slow()
        {
            if (!pinned) return;
            pinned = false;
            Undrawn.Restore();
            AIEvalRunner.Unpin();
            Time.timeScale = 1f;
        }

        protected int Up(int team, UnitType t) => world.units.Count(u => Unit.Live(u) && u.team == team && u.Type == t);

        protected void Finish()
        {
            C(errors.count == 0, $"{errors.count} errors" + (errors.first != null ? ", first: " + errors.first.Split('\n')[0] : ""));
            report = $"{failed} failed\n" + sb;
            Clear();
        }

        void Clear()
        {
            Slow();
            errors?.Dispose();
            StarForge.Campaign.Campaign.Clear();
            CampaignText.Reload();
            Wings.TrialTakesChoice = false;
            MatchSettings.noMechs = MatchSettings.spectate = false;
            MatchSettings.mapSeed = 0;
        }

        protected override void OnDestroy() { base.OnDestroy(); if (report.StartsWith("staging") || report.StartsWith("running")) Clear(); }
    }

    public sealed class SampleLoads : CampaignTrial
    {
        IEnumerator Start()
        {
            Prepare();
            report = "running: the hold";
            yield return Field(new SampleHold(), Sheet());
            if (incomplete != null) { Finish(); yield break; }
            int Bodies(int t) => world.units.Count(u => Unit.Live(u) && u.team == t && !u.def.building && !u.def.neutral);
            C(world.Map.seed == 1000u && StarForge.Campaign.Campaign.InMatch && Dir != null && MatchSettings.mapSeed == 0, "on its own map, in the campaign, the seed handed back");
            C(Up(0, UnitType.Foundry) == 0 && Up(0, UnitType.Worker) == 0 && Up(0, UnitType.Trooper) == 8 && Up(0, UnitType.Mauler) == 1, $"soldiers only: {Bodies(0)} of ours, no Foundry, no Digger");
            C(Up(1, UnitType.Foundry) == 1 && Up(1, UnitType.Worker) >= 5, "the usual base across");
            C(Wings.Of(0) == Wings.Green && Wings.Of(1) == Wings.Yellow && boot.AI.Difficulty == AIDifficulty.Recruit && !boot.AI.Learns, $"the campaign's wings, {boot.AI.Difficulty} by act, no Skirmish memory");
            C(world.Night.night && world.Night.quenching && Mathf.Approximately(world.Night.darkeningAt, 60f), "the Night of the Quenching, dark at 60 s");
            C(world.Sanct != null, "the kept house stands");
            C(world.OreNodes.Where(n => n != null).All(n => n.oreLeft <= Mathf.RoundToInt(Unit.NodeCapacity * 0.5f)), "ore at half");
            C(!PlayerController.CheatAllowed, "no cheat key");
            var pc = Object.FindAnyObjectByType<PlayerController>();
            C(pc != null && Dir.Run.Stands("cade") && Dir.Run.Stands("vespers") && Dir.Run.Role("vespers").rank == 1, "the named stand, the Mauler at rank 1");
            var g = world.Spawn(UnitType.Garrison, 0, world.NearestWalkable(world.Map.StartPos(0), 12f), true);
            int ore = world.factions[0].ore = 1000;
            C(!world.CmdTrain(g, UnitType.Trooper) && !world.CmdTrain(g, UnitType.MechHunter) && world.factions[0].ore == ore, "a Garrison of ours trains nothing, and nothing is paid");
            C(!world.CmdBuild(0, UnitType.Bunkhouse, world.Map.StartPos(0) + Vector2.one * 14f), "no site is pegged");
            float cap = world.SupplyCap(0);
            C(world.factions[0].supplyUsed <= cap, $"they brought their quarters ({world.factions[0].supplyUsed} / {cap})");
            boot.SetSpeed(3f);
            yield return Wait(35f);
            C(world.winner < 0 && Dir != null && Dir.Faults.Count == 0, $"35 s on: still played, {Dir?.Faults.Count} faults" + (Dir != null && Dir.Faults.Count > 0 ? " " + Dir.Faults[0] : ""));
            C(world.units.Where(u => Unit.Live(u) && u.team == 1 && u.def.building).All(u => u.Type == UnitType.Foundry || u.Type == UnitType.Bunkhouse || u.Type == UnitType.Garrison), "the staff across raises only what it may");

            // A side of soldiers alone, all of them in the kept house's grounds past the turning out.
            var priv = System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic;
            var outAt = (float[])typeof(GameWorld).GetField("turnedOutAt", priv).GetValue(world);
            var keeps = typeof(GameWorld).GetMethod("KeepsAlive", priv);
            outAt[0] = world.time - GameWorld.TurnOutAfter - 1f;   // 0 or later: under it reads as never turned out
            int Kept(SideStands s) { world.Rules.Side(0).stands = s; return (int)keeps.Invoke(world, new object[] { 0, 0, 3 }); }
            C(Kept(SideStands.Anyone) == 3 && Kept(SideStands.Works) == 0, "soldiers alone are not lost for standing in the grounds; hiding Diggers are");
            outAt[0] = -1f;
            world.Rules.Side(0).stands = SideStands.Mission;

            // Back to the menu: nothing of it left.
            var old = world;
            boot.ReturnToMenu();
            float until = Time.realtimeSinceStartup + 40f;
            do { yield return null; boot = GameBootstrap.Instance; world = GameWorld.Instance; } while ((boot == null || world == null || ReferenceEquals(world, old)) && Time.realtimeSinceStartup < until);
            yield return new WaitForSecondsRealtime(1f);
            C(!StarForge.Campaign.Campaign.InMatch && !StarForge.Campaign.Campaign.Waiting && !StarForge.Campaign.Campaign.Again() && boot.Mission == null && world.Rules.mechs, "the menu clears it");
            C(PlayerController.CheatAllowed, "and the testing key is back");
            boot.StartMatch();
            yield return new WaitForSecondsRealtime(1f);
            C(boot.Mission == null && Up(0, UnitType.Foundry) == 1 && Up(0, UnitType.Worker) >= 5 && !world.TechBarred(0, UnitType.MechBay) && !world.TechBarred(1, UnitType.Mauler), "the next match is an ordinary one");

            report = "running: the outpost";
            yield return Field(new SampleTake(), Sheet());
            if (incomplete != null) { Finish(); yield break; }
            C(Up(1, UnitType.Foundry) == 0 && Up(1, UnitType.Garrison) == 1 && Up(1, UnitType.Sentinel) == 2 && Up(1, UnitType.Trooper) == 6, "the outpost and its guard stand");
            C(Up(0, UnitType.Foundry) == 1 && Up(0, UnitType.Garrison) == 1 && world.factions[0].ore <= 600 && world.factions[0].ore > 300, "our base, its Garrison and 600 ore");
            C(!world.Night.night && world.Sanct == null && !world.TechBarred(0, UnitType.MechBay), "by day, no house, our own Mech Bay open");
            C(boot.AI.Difficulty == AIDifficulty.Veteran, "Veteran in the second act");
            Finish();
        }
    }

    public sealed class SampleTriggers : CampaignTrial
    {
        IEnumerator Start()
        {
            Prepare();
            report = "running: the bells";
            var d = Sheet();
            d.roll = new[] { new CampaignSoldier { type = (int)UnitType.Trooper, rank = 2, kills = 5, names = new[] { "Quill", "Harrow" }, fields = 1, capeAt = "01" },
                             new CampaignSoldier { type = (int)UnitType.Trooper, rank = 1, kills = 2, role = "cade", names = new[] { "Ansel", "Cade" }, fields = 3, wounds = 1 } };
            var m = new SampleBells();
            yield return Field(m, d);
            if (incomplete != null) { Finish(); yield break; }
            Commander.Suspended = true;
            var hud = Object.FindAnyObjectByType<HUDController>();
            var root = Object.FindAnyObjectByType<UIDocument>().rootVisualElement;
            var run = Dir.Run;
            C(boot.AI.Difficulty == AIDifficulty.Commander, "Commander in the fifth act");
            var vet = world.units.FirstOrDefault(u => Unit.Live(u) && u.team == 0 && u.Type == UnitType.Trooper && u.kills == 5);
            C(vet != null && vet.rank == 2 && vet.carriedCape && string.Join(",", hud.Iron.Names(vet, world, out _)) == "Quill,Harrow", "the roll's soldier stands, caped, his iron's names in it");

            var brought = run.Role("cade");
            C(Up(0, UnitType.Trooper) == 3 && brought.rank == 1 && brought.kills == 2 && string.Join(",", hud.Iron.Names(brought, world, out _)) == "Ansel,Cade", "one Cade, not two: the one the mission put down is the one on the roll");

            // The strip: a line, then the one the game waits on.
            C(hud.Speaking && hud.SpeechText.StartsWith("Lark here"), "the first line is up: " + hud.SpeechText);
            yield return new WaitForSecondsRealtime(0.4f);
            ScreenCapture.CaptureScreenshot("Temp/campaign_line.png");
            yield return null; yield return null;
            hud.NextLine();
            float t0 = world.time;
            yield return new WaitForSecondsRealtime(0.6f);
            C(boot.Held && Time.timeScale == 0f && world.time == t0 && hud.SpeechText.StartsWith("I have the bridge"), "the game waits on the knight's line");
            boot.TogglePause(); boot.TogglePause(); boot.SetSpeed(3f);
            C(Time.timeScale == 0f && boot.Held, "a pause over it and a change of speed leave it waiting");
            var panel = root.Q("missionObjectives"); var strip = root.Q("missionSpeech");
            C(panel != null && strip != null && panel.worldBound.xMax <= root.worldBound.xMax + 0.5f && strip.worldBound.yMax <= root.Q("minimap").worldBound.yMin + 0.5f && !panel.worldBound.Overlaps(strip.worldBound),
              $"both panels inside the screen and clear of the bar (objectives {panel?.worldBound}, strip {strip?.worldBound})");
            ScreenCapture.CaptureScreenshot("Temp/campaign_hold.png");
            yield return null; yield return null;
            hud.NextLine();
            C(!boot.Held && Mathf.Approximately(Time.timeScale, 3f), "read, it goes on at the speed picked");
            string Texts() => string.Join(" | ", panel.Query<Label>().ToList().Select(l => l.text).Where(t => t.Length > 0));
            C(Texts().Contains("OBJECTIVE") && Texts().Contains("Listen for the bells") && Texts().Contains("Bring Cade through"), "the panel: " + Texts());

            yield return Wait(14f - world.time);
            C(Texts().Contains("1 / 2"), "the count moved: " + Texts());
            C(m.late.Failed && m.extra.Open, "an optional's time ran out, the other is open");
            world.Damage(run.Role("kin"), 1e6f, run.Role("kin").pos, null);
            yield return Wait(3f);
            int second = world.units.Count(u => Unit.Live(u) && u.team == 0 && u.Type == UnitType.Trooper && u.rank == 2);
            C(second >= 4, $"help came at rank 2 ({second})");
            yield return Wait(40f - world.time);
            // Every one once; the phase left behind took its own with it.
            foreach (var want in new[] { "at", "after", "after2", "when", "one", "two", "fall", "star", "dark", "notice" })
                C(m.log.Count(x => x == want) == 1, $"\"{want}\" fired {m.log.Count(x => x == want)} time(s)");
            C(run.Triggers.Count(t => t.Name == "fall.cade") == 2 && !m.log.Contains("cade fell"), "the same fall watched for in two phases");
            C(!m.log.Contains("never"), "a trigger of a phase gone by never fires");
            C(run.Triggers.All(t => t.Fired <= 1) && Dir.Faults.Count == 0, $"{run.Triggers.Count} triggers, none twice, {Dir.Faults.Count} faults" + (Dir.Faults.Count > 0 ? ": " + Dir.Faults[0] : ""));

            // What the director and the panels make a frame while nothing changes, as BugTrials.HudAlloc reads the HUD's.
            var update = typeof(HUDController).GetMethod("UpdateMission", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
            var arg = new object[] { 0.02f };
            double made = 0; int calls = 0;
            for (int i = 0; i < 120; i++)
            {
                yield return null;
                long was = UnityEngine.Profiling.Profiler.GetMonoUsedSizeLong();
                for (int k = 0; k < 50; k++) { Dir.Tick(); update.Invoke(hud, arg); }
                long got = UnityEngine.Profiling.Profiler.GetMonoUsedSizeLong() - was;
                if (got < 0 || got > 262144) continue;   // a collection, or another thread's
                made += got; calls += 50;
            }
            C(calls > 2000 && made / calls < 200, $"{made / Mathf.Max(1, calls):0} bytes a frame from the director and the panels ({calls} calls, reflection's own included)");

            // Lost first: a play counted and nothing else. Then again on the same field, and won.
            string before = JsonUtility.ToJson(new CampaignData { roll = d.roll, fallen = d.fallen, fieldsDecided = d.fieldsDecided, soldiersLost = d.soldiersLost });
            run.Lose("obj.hold");
            yield return new WaitForSecondsRealtime(1f);
            C(boot.State == MatchState.Ended && root.Q<Label>("endTitle").text == "DEFEAT" && root.Q<Label>("endSubtitle").text.Contains("Listen for the bells"), "lost, and why: " + root.Q<Label>("endSubtitle").text);
            C(d.ResultOf("t3").plays == 1 && !d.Won("t3") && before == JsonUtility.ToJson(new CampaignData { roll = d.roll, fallen = d.fallen, fieldsDecided = d.fieldsDecided, soldiersLost = d.soldiersLost }), "a loss counts a play and leaves the roll as it was");
            C(!StarForge.Campaign.Campaign.InMatch && !hud.Speaking, "the mission's mark is gone with the match");

            report = "running: fought again";
            var old = world;
            m.log.Clear(); m.holdLine = false;
            boot.Restart();
            yield return Loaded(old);
            if (incomplete != null) { Finish(); yield break; }
            hud = Object.FindAnyObjectByType<HUDController>();
            C(world.Map.seed == 1000u && Dir != null && StarForge.Campaign.Campaign.InMatch, "Restart fights the same field again");
            boot.SetSpeed(3f);
            yield return Wait(3f);
            var cade = Dir.Run.Role("cade");
            C(world.WoundForTrial(cade), "Cade is struck down");
            yield return Wait(1f);
            // The kill that meets the optional and the win in one tick: what it set off still counts.
            world.Damage(world.units.First(u => Unit.Live(u) && u.team == 0 && u.kills == 5), 1e6f, cade.pos, null);
            Dir.Run.Win();
            yield return new WaitForSecondsRealtime(1f);
            var res = d.ResultOf("t3");
            C(res.won && res.plays == 2 && res.bestTime > 0f && res.optionals.Length == 1 && res.optionals[0] == "obj.cade" && d.fieldsDecided == 1, $"won: {res.plays} plays, best {res.bestTime:0.0} s, optionals {string.Join(",", res.optionals)}");
            C(m.log.Count(x => x == "last") == 1 && Dir.Faults.Count == 0 && Dir.Recorded, "the trigger of the deciding tick acted, once");
            C(res.roll.Length == 2 && res.roll[0].kills == 5, "the roll as it stood is kept for a replay");
            C(d.fallen.Length == 1 && d.fallen[0].fields == 2 && d.fallen[0].capeAt == "01" && d.fallen[0].mission == "t3" && d.soldiersLost == 1, $"the fallen: {(d.fallen.Length > 0 ? JsonUtility.ToJson(d.fallen[0]) : "none")}");
            C(d.roll.Length >= 1 && d.roll[0].role == "cade" && d.roll[0].fields == 4 && d.roll[0].wounds == 2 && d.roll[0].kills == 2 && d.roll[0].names[0] == "Ansel" && d.roll[0].capeAt == "", $"Cade, wounded, is on the roll by name with all he had: {(d.roll.Length > 0 ? JsonUtility.ToJson(d.roll[0]) : "none")}");
            C(world.units.Count > 0 && File.Exists(AIMemory.FilePath) == memoryThere && (!memoryThere || File.GetLastWriteTimeUtc(AIMemory.FilePath) == memoryAt), "the Skirmish memory file untouched");
            Finish();
        }

        bool memoryThere; DateTime memoryAt;
        void Awake()
        {
            memoryThere = File.Exists(AIMemory.FilePath);
            if (memoryThere) memoryAt = File.GetLastWriteTimeUtc(AIMemory.FilePath);
        }

        bool suspendedWas = Commander.Suspended;
        protected override void OnDestroy() { base.OnDestroy(); Commander.Suspended = suspendedWas; }
    }

    /// <summary>The staff across under orders, on its own usual base with an army given it.</summary>
    public sealed class SampleOrders : CampaignTrial
    {
        sealed class Ordered : Mission
        {
            public override string Id => "t1";
            public override uint MapSeed => 1000u;
            public override int Act => 5;
            public override void Setup(MatchRules r)
            {
                r.mechs = false; r.morale = false; r.sky = SkyRule.Day; r.house = HouseRule.Never;
                for (int t = 0; t < 2; t++) r.Side(t).stands = SideStands.Mission;
                r.Side(1).forces.Add(new Force(UnitType.Trooper, 12));
                r.Side(1).forces.Add(new Force(UnitType.Mauler, 4));
            }
            public override void Run(MissionRun m) { }
        }

        IEnumerator Start()
        {
            Prepare();
            report = "running: hold";
            yield return Field(new Ordered(), Sheet());
            if (incomplete != null) { Finish(); yield break; }
            var ai = boot.AI;
            Vector2 home = world.Map.StartPos(1), away = world.Map.StartPos(0), mid = world.NearestReachable(home, Vector2.Lerp(home, away, 0.5f));
            IEnumerable<Unit> Army() => world.units.Where(u => Unit.Live(u) && u.team == 1 && u.def.IsArmy && !u.def.building && !u.deserted && u.Type != UnitType.Skimmer);
            float Far(Vector2 p) { var a = Army().Select(u => (u.pos - p).magnitude).OrderBy(x => x).ToList(); return a.Count == 0 ? 999f : a[a.Count / 2]; }
            Fast();
            // The control: the same army with no word given.
            float free = 0f;
            while (world.time < 145f) { free = Mathf.Max(free, Far(home)); yield return null; }
            C(free > 60f, $"given no order the same army goes out: its middle {free:0} m from its base within 145 s");
            Slow();
            yield return Field(new Ordered(), Sheet());
            if (incomplete != null) { Finish(); yield break; }
            ai = boot.AI;
            Fast();
            ai.OrderHold(150f);
            float worst = 0f;
            while (world.time < 145f) { worst = Mathf.Max(worst, Far(home)); yield return null; }
            C(worst < 60f && Army().Count() >= 12, $"told to hold: the army's middle never past {worst:0} m of its base in 145 s ({Army().Count()} strong; the other base is {(away - home).magnitude:0} m off)");
            yield return Wait(8f);
            C(ai.Standing == StaffOrder.None, "at its time the order lapses");

            report = "running: guard";
            ai.OrderGuard(mid, world.time + 90f);
            float t0 = world.time, near = 999f, stood = 0f, seen = 0f;
            while (world.time - t0 < 85f)
            {
                float f = Far(mid);
                near = Mathf.Min(near, f);
                if (world.time - t0 > 50f) { seen++; if (f < 30f) stood++; }
                yield return null;
            }
            C(seen > 0 && stood / seen > 0.8f, $"told to guard a place midway: its middle within 30 m of it {100f * stood / Mathf.Max(1f, seen):0}% of the last 35 s (nearest {near:0} m)");

            report = "running: strike";
            ai.OrderFree();
            ai.OrderHold(world.time + 30f);
            yield return Wait(25f);
            var place = world.NearestReachable(home, away + (home - away).normalized * 25f);
            ai.OrderStrike(place, world.time + 200f);
            t0 = world.time;
            while (!ai.StrikeArrived && world.time - t0 < 180f && ai.Standing == StaffOrder.Strike) yield return null;
            C(ai.StrikeArrived, $"told to strike a place 25 m before our base: there after {world.time - t0:0} s (its middle {Far(place):0} m off)");
            C(Dir.Faults.Count == 0, $"{Dir.Faults.Count} faults");
            Finish();
        }
    }

    public sealed class SampleWinnable : CampaignTrial
    {
        IEnumerator Start()
        {
            Prepare();
            foreach (var m in new Mission[] { new SampleHold(), new SampleTake() })
            {
                report = $"running: {m.Id}";
                var d = Sheet();
                yield return Field(m, d, true);
                if (incomplete != null) { Finish(); yield break; }
                Fast();
                while (world.winner < 0 && world.time < 900f) yield return null;
                Slow();
                yield return new WaitForSecondsRealtime(0.5f);
                C(world.winner == 0, $"{m.Id}: a staff in the player's place {(world.winner == 0 ? "won" : world.winner < 0 ? "was not done" : "lost")} at {world.time:0} s, ours up {world.units.Count(u => Unit.Live(u) && u.team == 0 && u.def.IsArmy)}, {Dir.Faults.Count} faults");
                C(Dir.Faults.Count == 0 && !Dir.Recorded && d.results.Length == 0, $"{m.Id}: nothing recorded of a field nobody commanded");
            }
            Finish();
        }
    }

    public sealed class SampleIdle : CampaignTrial
    {
        IEnumerator Start()
        {
            Prepare();
            report = "running: t2, nobody commanding";
            yield return Field(new SampleTake(), Sheet());
            if (incomplete != null) { Finish(); yield break; }
            Fast();
            while (world.winner < 0 && world.time < 480f) yield return null;
            Slow();
            C(world.winner != 0, $"t2 left alone: {(world.winner < 0 ? "undecided" : "lost")} at {world.time:0} s");
            Finish();
        }
    }

    /// <summary>A staff on a short list for a whole match: nothing it plans may wait for what it cannot have.</summary>
    public sealed class AllowListMatch : CampaignTrial
    {
        static readonly UnitType[] May = { UnitType.Bunkhouse, UnitType.Garrison, UnitType.Workshop, UnitType.Worker, UnitType.Trooper, UnitType.Mauler, UnitType.Sentinel };

        sealed class Short : Mission
        {
            public override string Id => "t1";
            public override uint MapSeed => 1000u;
            public override int Act => 5;
            public override void Setup(MatchRules r)
            {
                r.sky = SkyRule.Day; r.house = HouseRule.Never; r.cloisters = 0;
                r.Side(1).Allow(May);
                for (int t = 0; t < 2; t++) r.Side(t).stands = SideStands.Mission;   // to the clock, whoever is ahead
            }
            public override void Run(MissionRun m) { }
        }

        IEnumerator Start()
        {
            Prepare();
            report = "running: loading";
            yield return Field(new Short(), Sheet(), true);
            if (incomplete != null) { Finish(); yield break; }
            Fast();
            var odd = new HashSet<UnitType>();
            var ore = new List<int>();
            float next = 0f;
            while (world.time < 900f)
            {
                if (world.time >= next)
                {
                    next = world.time + 1f;
                    foreach (var u in world.units) if (Unit.Live(u) && u.team == 1 && !u.def.neutral && u.Type != UnitType.Foundry && Array.IndexOf(May, u.Type) < 0) odd.Add(u.Type);
                    if (world.time > 120f && Up(1, UnitType.Garrison) > 0) ore.Add(world.factions[1].ore);
                    report = $"running: {world.time:0} s";
                }
                yield return null;
            }
            Slow();
            ore.Sort();
            var F = world.factions[1];
            C(odd.Count == 0, "nothing but its list" + (odd.Count > 0 ? ": " + string.Join(", ", odd) : ""));
            C(ore.Count > 60 && ore[ore.Count / 2] < 700, $"its ore is spent: {(ore.Count > 0 ? ore[ore.Count / 2] : -1)} in hand on the median of {ore.Count} s with a Garrison up, {(ore.Count > 0 ? ore[ore.Count - 1] : -1)} at most");
            C(F.unitsProduced > 30, $"{F.unitsProduced} units and {F.structuresBuilt} structures of {F.oreMined} ore mined; the other side {world.factions[0].unitsProduced} and {world.factions[0].structuresBuilt} of {world.factions[0].oreMined}");
            C(Dir.Faults.Count == 0, $"{Dir.Faults.Count} faults");
            Finish();
        }
    }

    /// <summary>As Observe deploys it: the setup's choice, both staffs, to the end.</summary>
    public sealed class NoMechsMatch : CampaignTrial
    {
        IEnumerator Start()
        {
            Prepare();
            report = "running: loading";
            var old = GameWorld.Instance;
            if (GameBootstrap.Instance == null) { report = "needs the match scene"; yield break; }
            MatchSettings.mapSeed = 1000u;
            MatchSettings.spectate = true;
            MatchSettings.noMechs = true;
            MenuController.DeployedFromMenu = true;
            Wings.TrialTakesChoice = true;
            GameBootstrap.Instance.LoadForMatch();
            yield return Loaded(old);
            if (incomplete != null) { MenuController.DeployedFromMenu = false; Finish(); yield break; }
            C(world.TechBarred(0, UnitType.MechBay) && world.TechBarred(1, UnitType.MechBay) && !world.TechBarred(0, UnitType.MechHunter), "no bay for either side, the Mech-Hunter for both");
            C(!world.CmdBuild(0, UnitType.MechBay, world.Map.StartPos(0) + Vector2.one * 16f), "a bay is refused");
            Fast();
            int bays = 0, mechs = 0, hunters = 0, programmes = 0;
            world.Event += Watch;
            void Watch(GameEvent e) { if (e.kind == GameEventKind.UnitReady && e.unit != null && e.unit.Type == UnitType.MechHunter) hunters++; }
            float next = 0f;
            var waves = new int[2];
            while (world.winner < 0 && world.time < 1800f)
            {
                if (world.time >= next)
                {
                    next = world.time + 1f;
                    foreach (var u in world.units) if (Unit.Live(u)) { if (u.Type == UnitType.MechBay) bays++; if (u.Type == UnitType.Mech) mechs++; }
                    report = $"running: {world.time:0} s";
                }
                yield return null;
            }
            for (int t = 0; t < 2; t++) if (world.factions[t].armyUpgrades[(int)ArmyUpgrade.MechHunterProgramme] > 0) programmes++;
            world.Event -= Watch;
            Slow();
            var F = world.factions;
            C(bays == 0 && mechs == 0 && !F[0].bayPlaced && !F[1].bayPlaced && F[0].mechDropAt < 0f && F[1].mechDropAt < 0f, $"{bays} bays and {mechs} Mechs seen, none on order");
            C(world.winner >= 0, $"played to its end: winner {world.winner} at {world.time:0} s");
            C(F[0].unitsProduced > 30 && F[1].unitsProduced > 30, $"units {F[0].unitsProduced}/{F[1].unitsProduced}, structures {F[0].structuresBuilt}/{F[1].structuresBuilt}, destroyed {F[0].killed}/{F[1].killed}, Mech-Hunters {hunters}, programmes {programmes}, ore left {F[0].ore}/{F[1].ore}");
            MenuController.DeployedFromMenu = false;
            Finish();
        }
        protected override void OnDestroy() { base.OnDestroy(); MenuController.DeployedFromMenu = false; }
    }

    /// <summary>A match without Mechs in which side 0 is given Ironclads (three at 300 s, three more at 480): side 1's staff
    /// must buy the Mech-Hunter Programme once it has seen one, and field Mech-Hunters. To 660 s or the end.</summary>
    public sealed class NoMechsIroncladRich : NoMechsIroncladMatch { protected override int Gift => 1500; }

    public class NoMechsIroncladMatch : CampaignTrial
    {
        protected virtual int Gift => 0;
        /// <summary>The programme's price (what the staff keeps back besides: Commander.BuyResearch, by its temper).</summary>
        const int Price = 200, Chance = 45;

        IEnumerator Start()
        {
            Prepare();
            report = "running: loading";
            var old = GameWorld.Instance;
            if (GameBootstrap.Instance == null) { report = "needs the match scene"; yield break; }
            MatchSettings.mapSeed = 1000u;
            MatchSettings.spectate = true;
            MatchSettings.noMechs = true;
            MenuController.DeployedFromMenu = true;
            Wings.TrialTakesChoice = true;
            GameBootstrap.Instance.LoadForMatch();
            yield return Loaded(old);
            if (incomplete != null) { MenuController.DeployedFromMenu = false; Finish(); yield break; }
            Fast();
            var given = new List<Unit>();
            float seenAt = -1f, armoryAt = -1f, boughtAt = -1f, firstAt = -1f, next = 0f;
            int hunters = 0, wave = 0, mechs = 0, asked = 0, busy = 0, knows = 0, pays = 0, both = 0, free = 0, raided = 0, able = 0;
            int keep = 0;
            var purse = new List<int>();
            void Watch(GameEvent e)
            {
                if (e.kind != GameEventKind.UnitReady || e.unit == null || e.unit.team != 1 || e.unit.Type != UnitType.MechHunter) return;
                hunters++;
                if (firstAt < 0f) firstAt = world.time;
            }
            world.Event += Watch;
            while (world.winner < 0 && world.time < 660f)
            {
                if (wave == 0 && world.time >= 300f) world.factions[1].ore += Gift;
                if (wave < 2 && world.time >= 300f + 180f * wave)
                {
                    wave++;
                    var from = world.Map.StartPos(0);
                    var way = (world.Map.StartPos(1) - from).normalized;
                    for (int i = 0; i < 3; i++) given.Add(world.Spawn(UnitType.Ironclad, 0, world.NearestReachable(from + way * 24f, from + way * 24f + new Vector2(-way.y, way.x) * (i - 1) * 6f)));
                }
                if (world.time >= next)
                {
                    next = world.time + 1f;
                    foreach (var u in world.units) if (Unit.Live(u) && (u.Type == UnitType.MechBay || u.Type == UnitType.Mech)) mechs++;
                    if (seenAt < 0f && given.Any(u => Unit.Live(u) && world.Sees(1, u))) seenAt = world.time;
                    if (armoryAt < 0f && world.HasComplete(1, UnitType.Armory)) armoryAt = world.time;
                    if (boughtAt < 0f && world.factions[1].armyUpgrades[(int)ArmyUpgrade.MechHunterProgramme] > 0) boughtAt = world.time;
                    if (seenAt >= 0f && GameBootstrap.Instance.AI.Perception.Snap.eArmyNearOurBase >= 150f) raided++;
                    if (boughtAt >= 0f && hunters == 0 && world.HasComplete(1, UnitType.Workshop) && world.HunterBarred(1) == null &&
                        GameBootstrap.Instance.AI.Perception.Snap.seen[(int)UnitType.Ironclad] > 0 && GameBootstrap.Instance.AI.Perception.Snap.eArmyNearOurBase < 150f) able++;
                    if (seenAt >= 0f && boughtAt < 0f && world.HasComplete(1, UnitType.Armory) && world.ResearchingAt(1, ArmyUpgrade.MechHunterProgramme) == null)
                    {
                        int ore = world.factions[1].ore;
                        asked++; purse.Add(ore);
                        var ai = GameBootstrap.Instance.AI;
                        keep = (int)Mathf.Lerp(450f, 200f, ai.Personality.researchTaste);
                        bool idle = !world.units.Any(u => Unit.Live(u) && u.team == 1 && u.Type == UnitType.Armory && u.researchLine >= 0);
                        bool known = ai.Perception.Snap.seen[(int)UnitType.Ironclad] > 0, rich = ore >= Price + keep;
                        if (!idle) busy++;
                        if (known) knows++;
                        if (rich) pays++;
                        if (known && rich) both++;
                        if (known && rich && idle) free++;
                    }
                    report = $"running: {world.time:0} s";
                }
                yield return null;
            }
            world.Event -= Watch;
            Slow();
            purse.Sort();
            C(true, $"{asked} s with an Armory, an Ironclad once seen and no programme: ore {(purse.Count > 0 ? purse[purse.Count / 2] : 0)} on the median, {(purse.Count > 0 ? purse[purse.Count - 1] : 0)} at most; it remembered an Ironclad for {knows} s, had the {Price + keep} ore its other research wants for {pays} s, both for {both} s, both with the Armory free for {free} s (Armory at other research {busy} s, research orders {GameBootstrap.Instance.AI.Dbg.researchBought})");
            var D = GameBootstrap.Instance.AI.Dbg;
            int Up(UnitType t) => world.units.Count(u => Unit.Live(u) && u.team == 1 && u.Type == t && u.Complete);
            C(true, $"side 1: {D.personality}; {Up(UnitType.Workshop)} Workshops, {Up(UnitType.Airfield)} Airfields, {Up(UnitType.Biolab)} Biolabs; {world.factions[1].unitsProduced} units made against {world.factions[0].unitsProduced}; {D.lanceSavePasses} passes saving for its answer, {raided} s with their army at its base");
            C(mechs == 0, "no bay and no Mech");
            C(seenAt >= 0f, $"side 1 saw an Ironclad at {seenAt:0} s (its Armory up at {armoryAt:0})");
            C(boughtAt >= 0f, $"it had the Mech-Hunter Programme at {boughtAt:0} s");
            // Not a fault with no fair chance: a Workshop up, an Ironclad known, their army away, for one saving window (40 s).
            C(hunters > 0 || able < Chance, $"{hunters} Mech-Hunters fielded, the first at {firstAt:0} s; it could have ordered one for {able} s" + (hunters == 0 && able < Chance ? $": NOT TESTED (under {Chance} s)" : ""));
            C(world.time > 0f, $"Ironclads given {given.Count}, down {given.Count(u => !Unit.Live(u))}; winner {world.winner} at {world.time:0} s");
            MenuController.DeployedFromMenu = false;
            Finish();
        }
        protected override void OnDestroy() { base.OnDestroy(); MenuController.DeployedFromMenu = false; }
    }

    /// <summary>Side 0 given three Ironclads at 300 s and three at 480, on four fixed match seeds, to 600 s or the end: a line a
    /// match with side 1's answer and what it made and lost. Read as a pair, new against old.</summary>
    public sealed class IroncladPairs : CampaignTrial
    {
        [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup] public static bool Old;
        static readonly uint[] Seeds = { 1000u, 1074u, 1111u, 1185u };

        IEnumerator Start()
        {
            Prepare();
            report = "running: loading";
            if (GameBootstrap.Instance == null) { report = "needs the match scene"; yield break; }
            foreach (uint seed in Seeds)
            {
                var old = GameWorld.Instance;
                MatchSettings.mapSeed = 1000u;
                MatchSettings.fixedSeed = true;
                MatchSettings.seed = seed;
                MatchSettings.spectate = true;
                MatchSettings.noMechs = true;
                MenuController.DeployedFromMenu = true;
                Wings.TrialTakesChoice = true;
                StarForge.AI.Commander.LegacyLance = Old;
                GameBootstrap.Instance.LoadForMatch();
                yield return Loaded(old);
                if (incomplete != null) break;
                Fast();
                int wave = 0, hunters = 0, down = 0;
                float bought = -1f, first = -1f;
                var given = new List<Unit>();
                void Watch(GameEvent e)
                {
                    if (e.kind != GameEventKind.UnitReady || e.unit == null || e.unit.team != 1 || e.unit.Type != UnitType.MechHunter) return;
                    hunters++;
                    if (first < 0f) first = world.time;
                }
                world.Event += Watch;
                while (world.winner < 0 && world.time < 600f)
                {
                    if (wave < 2 && world.time >= 300f + 180f * wave)
                    {
                        wave++;
                        var from = world.Map.StartPos(0);
                        var way = (world.Map.StartPos(1) - from).normalized;
                        for (int i = 0; i < 3; i++) given.Add(world.Spawn(UnitType.Ironclad, 0, world.NearestReachable(from + way * 24f, from + way * 24f + new Vector2(-way.y, way.x) * (i - 1) * 6f)));
                    }
                    if (bought < 0f && world.factions[1].armyUpgrades[(int)ArmyUpgrade.MechHunterProgramme] > 0) bought = world.time;
                    report = $"running: seed {seed}, {world.time:0} s";
                    yield return null;
                }
                world.Event -= Watch;
                Slow();
                foreach (var u in given) if (!Unit.Live(u)) down++;
                int army = world.units.Where(u => Unit.Live(u) && u.team == 1 && u.def.IsArmy).Sum(u => u.def.cost);
                int shops = world.units.Count(u => Unit.Live(u) && u.team == 1 && u.Type == UnitType.Workshop);
                var M = world.factions[1]; var T = world.factions[0];
                C(true, $"{(Old ? "old" : "new")} seed {seed}: winner {world.winner} at {world.time:0} s; programme {bought:0}, Mech-Hunters {hunters} (first {first:0}), Ironclads down {down} of {given.Count}; side 1 made {M.unitsProduced}, killed {M.killed}, lost {M.lost}, army standing {army}, Workshops {shops}, mined {M.oreMined}; side 0 made {T.unitsProduced}, mined {T.oreMined}; saving passes {GameBootstrap.Instance.AI.Dbg.lanceSavePasses}");
            }
            Drop();
            Finish();
        }
        static void Drop() { MenuController.DeployedFromMenu = false; StarForge.AI.Commander.LegacyLance = false; }
        protected override void OnDestroy() { base.OnDestroy(); Drop(); }
    }
}
