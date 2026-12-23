// CampaignTrials.Play.cs -- the slice's fields fought and ended (Scripts/Campaign/Missions; backlog 31 phase 2). All in play, muted.
//   PlayT       (~1.5 min) the prologue as a player's hand does it, step by step through PlayerController and the Cmd* the
//               mouse uses: every step opens on its deed, every hint names its control, won, written, the next field open.
//   Play1..4    (~2 min each) the field fought to its end at 8x by a staff in the player's place, with the mission's own
//               deeds (the bay, the asking, the march on a wall) given by the trial. Prints how and when it ended; the target
//               is "won" on Standard with 0 faults, and nothing written of a field nobody commanded.
//   Ends12, Ends34 (~1.5 min each) every ending of missions 1-4 made to happen: won, won late, the optionals kept and
//               missed, each loss; what the save holds after it, read back from the disk (a folder of the trial's own).
//   Idle1..4    the field left alone: never won.
// CampTrial (play, at the menu, ~1.5 min) the camp's pages, the opening, the first start's offer, the prologue skipped, a refused
//               save, the gift, a field deployed from the table, its report and the way back. Pictures: Temp/camp_<n>_<what>.png.
// Good for all: "0 failed".
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using StarForge.AI;
using StarForge.Campaign;
using StarForge.Game;
using StarForge.Sim;
using StarForge.UI;
using StarForge.View;
using StarForge.World;
using UnityEngine;
using UnityEngine.UIElements;

namespace StarForge.EditorTools
{
    public static partial class CampaignTrials
    {
        public static string PlayT() => Stage<SlicePrologue>("PlayT");
        public static string PlayTReport() => Report<SlicePrologue>();
        public static string Play1() { SliceFought.Id = "01"; return Stage<SliceFought>("Play"); }
        public static string Play2() { SliceFought.Id = "02"; return Stage<SliceFought>("Play"); }
        public static string Play3() { SliceFought.Id = "03"; return Stage<SliceFought>("Play"); }
        public static string Play4() { SliceFought.Id = "04"; return Stage<SliceFought>("Play"); }
        public static string PlayReport() => Report<SliceFought>();
        public static string Idle1() { SliceIdle.Id = "01"; return Stage<SliceIdle>("SliceIdle"); }
        public static string Idle2() { SliceIdle.Id = "02"; return Stage<SliceIdle>("SliceIdle"); }
        public static string Idle3() { SliceIdle.Id = "03"; return Stage<SliceIdle>("SliceIdle"); }
        public static string Idle4() { SliceIdle.Id = "04"; return Stage<SliceIdle>("SliceIdle"); }
        public static string SliceIdleReport() => Report<SliceIdle>();
        public static string Ends12() { SliceEnds.Second = false; return Stage<SliceEnds>("Ends"); }
        public static string Ends34() { SliceEnds.Second = true; return Stage<SliceEnds>("Ends"); }
        public static string EndsReport() => Report<SliceEnds>();
        public static string Camp() => Stage<CampTrial>("Camp");
        public static string CampReport() => Report<CampTrial>();
    }

    /// <summary>A trial with a save of its own on the disk, never the player's.</summary>
    public abstract class SliceSaved : CampaignTrial
    {
        protected string folder;
        protected void OwnFolder(string name)
        {
            folder = Path.Combine(Directory.GetCurrentDirectory(), "Temp", name);
            Directory.CreateDirectory(folder);
            foreach (var f in Directory.GetFiles(folder)) File.Delete(f);
            CampaignStore.TestFolder = folder;
        }
        protected void DropFolder()
        {
            CampaignStore.TestFolder = null;
            if (folder != null && Directory.Exists(folder)) Directory.Delete(folder, true);
            folder = null;
        }
        protected override void OnDestroy() { DropFolder(); base.OnDestroy(); }

        protected List<Unit> Army(int team = 0) => world.units.Where(u => Unit.Live(u) && u.team == team && u.def.IsArmy && !u.def.building && !u.wounded && !u.deserted).ToList();
        protected bool Ended => world == null || world.winner >= 0;
        protected Objective Of(string key) => Dir?.Run.Objectives.LastOrDefault(o => o.key == key);
        protected IEnumerator Until(System.Func<bool> done, float real)
        {
            float t0 = Time.realtimeSinceStartup;
            while (!done() && Time.realtimeSinceStartup - t0 < real) yield return null;
        }
        protected void Kill(Unit u) { if (u != null && Unit.Live(u)) world.Damage(u, 99999f, u.pos + Vector2.one, null); }
    }

    // ==================================================================== the prologue, by hand
    public sealed class SlicePrologue : SliceSaved
    {
        readonly List<string> hints = new List<string>();
        void Note()
        {
            var l = Object.FindAnyObjectByType<HUDController>()?.GetComponent<UIDocument>()?.rootVisualElement?.Q("missionHint")?.Q<Label>();
            if (l != null && l.resolvedStyle.display != DisplayStyle.None && !string.IsNullOrEmpty(l.text) && !hints.Contains(l.text)) hints.Add(l.text);
        }

        IEnumerator Step(string phase, float real)
        {
            float t0 = Time.realtimeSinceStartup;
            while (!Ended && Dir.Run.Phase != phase && Time.realtimeSinceStartup - t0 < real) { Note(); yield return null; }
            C(Dir.Run.Phase == phase, $"\"{phase}\" at {world.time:0} s" + (Dir.Run.Phase == phase ? "" : $": still \"{Dir.Run.Phase}\" after {real:0} s"));
        }

        bool Peg(UnitType what)
        {
            var home = world.Map.StartPos(0);
            for (float r = 9f; r < 30f; r += 2f)
                for (int a = 0; a < 12; a++)
                {
                    float w = (45f + a * 30f) * Mathf.Deg2Rad;
                    var p = home + new Vector2(Mathf.Cos(w), Mathf.Sin(w)) * r;
                    if (world.CanPlace(what, p, 0) && world.CmdBuild(0, what, p)) return true;
                }
            return false;
        }

        IEnumerator Start()
        {
            Prepare();
            OwnFolder("campaign_play_t");
            report = "running: the prologue";
            var d = CampaignData.New(Wings.Green, Wings.Yellow, CampaignDifficulty.Standard);
            yield return Field(new SinceTheLift(), d);
            if (incomplete != null) { Finish(); yield break; }
            yield return new WaitForSecondsRealtime(0.8f);
            Dir.OnFoot?.Skip();
            yield return Step("look", 6f);
            var pc = Object.FindAnyObjectByType<PlayerController>();
            yield return new WaitForSecondsRealtime(0.6f); Note();
            ScreenCapture.CaptureScreenshot("Temp/play_t_look.png", 2);
            yield return null;
            pc.rig.JumpTo(world.Map.StartPos(0) + new Vector2(16f, 16f));
            yield return Step("select", 6f);
            var maud = Dir.Run.Role("maud");
            yield return new WaitForSecondsRealtime(0.5f); Note();
            ScreenCapture.CaptureScreenshot("Temp/play_t_select.png", 2);
            yield return null;
            var squad = Army();
            pc.SelectUnits(squad);
            yield return Step("move", 4f);
            yield return new WaitForSecondsRealtime(0.4f); Note();
            Time.timeScale = 5f;
            var behind = SinceTheLift.LowWall - new Vector2(0.707f, 0.707f) * 3f;
            world.CmdMove(squad, behind, false);
            yield return Step("picket", 40f);
            // Whoever is up, those sent down after a lost squad too: ordered once, the relief stood at the lift for good.
            int led = Army().Count, low = led;
            float p0 = Time.realtimeSinceStartup, again = 0f;
            while (Dir.Run.Phase == "picket" && Time.realtimeSinceStartup - p0 < 60f)
            {
                low = Mathf.Min(low, Army().Count);
                if (Time.realtimeSinceStartup > again) { again = Time.realtimeSinceStartup + 3f; world.CmdMove(Army(), SinceTheLift.Picket, true); }
                Note();
                yield return null;
            }
            sb.AppendLine($"     the picket: {led} went, never fewer than {low} up");
            foreach (var u in world.units) if (Unit.Live(u) && u.team == 1) sb.AppendLine($"     still there: #{u.id} at {u.pos.x:0}, {u.pos.y:0}, {u.mode}, {(world.Sees(0, u) ? "seen" : "unseen")}");
            yield return Step("bunkhouse", 5f);
            yield return new WaitForSecondsRealtime(0.4f); Note();
            pc.SelectUnits(new List<Unit>());
            yield return new WaitForSecondsRealtime(0.4f); Note();
            ScreenCapture.CaptureScreenshot("Temp/play_t_build.png", 2);
            yield return null;
            C(Peg(UnitType.Bunkhouse), "a Bunkhouse can be pegged by the base");
            yield return Step("raise", 6f);
            yield return Step("garrison", 40f);
            float ore0 = Time.realtimeSinceStartup;
            while (!Peg(UnitType.Garrison) && Time.realtimeSinceStartup - ore0 < 40f) { Note(); yield return null; }
            yield return Step("train", 60f);
            var g = world.units.FirstOrDefault(u => Unit.Live(u) && u.team == 0 && u.Type == UnitType.Garrison && u.Complete);
            pc.SelectOnly(g);
            yield return new WaitForSecondsRealtime(0.4f); Note();
            int asked = 0;
            float t1 = Time.realtimeSinceStartup;
            while (asked < 5 && Time.realtimeSinceStartup - t1 < 60f) { if (world.CmdTrain(g, UnitType.Trooper)) asked++; yield return new WaitForSecondsRealtime(0.15f); }
            C(asked == 5, $"five Troopers asked for: {asked}, ore {world.factions[0].ore:0}");
            yield return Step("ford", 60f);
            C(Up(1, UnitType.Trooper) == 5, $"five on the far bank: {Up(1, UnitType.Trooper)}");
            float t2 = Time.realtimeSinceStartup, order = 0f;
            while (!Ended && Time.realtimeSinceStartup - t2 < 90f)
            {
                if (Time.realtimeSinceStartup > order) { order = Time.realtimeSinceStartup + 4f; world.CmdMove(Army(), SinceTheLift.FarBank, true); }
                yield return null;
            }
            C(world.winner == 0, $"won at {world.time:0} s, ours {Army().Count}");
            yield return new WaitForSecondsRealtime(0.4f);
            C(Dir.Recorded && Dir.Faults.Count == 0, $"recorded {Dir.Recorded}, {Dir.Faults.Count} faults" + (Dir.Faults.Count > 0 ? ": " + Dir.Faults[0] : ""));
            var r = CampaignData.Load();
            C(r.active && r.Won("t") && MissionList.Open(r, "01") && !MissionList.Open(r, "02"), "read back: the prologue won, mission 1 open and no more");
            bool Lives(string who) { var u = Dir.Run.Role(who); return u != null && Unit.Live(u) && !u.deserted; }
            C(new[] { "cade", "maud" }.All(who => r.roll.Any(s => s.role == who) == Lives(who)), $"on the roll whoever lives of the two (Cade {(Lives("cade") ? "lives" : "fell")}, Maud {(Lives("maud") ? "lives" : "fell")}): {string.Join(", ", r.roll.Select(s => s.role + " " + (UnitType)s.type))}");
            C(hints.Count >= 6 && hints.All(h => !h.Contains("[") || h.Contains("] ")), $"{hints.Count} hints seen");
            foreach (var h in hints) sb.AppendLine("     hint: " + h);
            Finish();
        }
    }

    // ==================================================================== fought
    public sealed class SliceFought : SliceSaved
    {
        [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup] public static string Id = "01";

        IEnumerator Start()
        {
            Prepare();
            OwnFolder("campaign_play");
            string id = Id;
            report = "running: " + id;
            var d = Sheet();
            d.Set(MissionList.Skipped);
            yield return Field(MissionList.Make(id), d, true);
            if (incomplete != null) { Finish(); yield break; }
            Fast();
            float next = 0f, cap = id == "04" ? 1100f : 1300f;
            bool asked = false;
            int most = 0;
            float lastNote = 0f;
            while (!Ended && world.time < cap)
            {
                if (world.time >= next)
                {
                    next = world.time + 6f;
                    most = Mathf.Max(most, Army().Count);
                    Drive(id, ref asked);
                    if (world.time - lastNote >= 120f)
                    {
                        lastNote = world.time;
                        sb.AppendLine($"     {world.time:0} s: ours {Army().Count}, theirs {Army(1).Count}, ore {world.factions[0].ore:0}, " +
                                      string.Join(" ", Dir.Run.Objectives.Where(o => o.Open || o.Done).Select(o => $"{o.key}{(o.need > 0 ? $" {o.have}/{o.need}" : "")}{(o.Done ? "+" : "")}")));
                        report = $"running: {id}, {world.time:0} s";
                    }
                }
                yield return null;
            }
            Slow();
            yield return new WaitForSecondsRealtime(0.4f);
            C(world.winner == 0, $"{id}: {(world.winner == 0 ? "won" : world.winner < 0 ? "not done" : "lost")} at {world.time:0} s, ours up {Army().Count} (most {most}), theirs {Army(1).Count}");
            foreach (var o in Dir.Run.Objectives) sb.AppendLine($"     {(o.Optional ? "extra " : "")}{o.key}: {(o.Done ? "met" : o.Failed ? "missed" : "open")}{(o.need > 0 ? $" {o.have}/{o.need}" : "")}");
            C(Dir.Faults.Count == 0, $"{id}: {Dir.Faults.Count} faults" + (Dir.Faults.Count > 0 ? ": " + Dir.Faults[0] : ""));
            C(!Dir.Recorded && d.results.Length == 0 && d.notes.Length == 0 && d.rival.games == 0, $"{id}: nothing written of a field nobody commanded");
            Finish();
        }

        // What the staff in the player's place cannot know of: the mission's own deed.
        void Drive(string id, ref bool asked)
        {
            if (id == "02")
            {
                var all = Army();
                Vector2 wall = TheWall.Wall + new Vector2(0.707f, 0.707f) * 3f;
                // Two lifts waited for, then the whole company at once, and whoever comes down after it.
                bool go = all.Count >= 22 || world.time > 260f;
                if (go) boot.PlayerProxy?.OrderStrike(wall, float.MaxValue); else boot.PlayerProxy?.OrderGuard(TheWall.Lift, float.MaxValue);
                if (go) world.CmdMove(all, wall, true);
                return;
            }
            if (id == "03" && world.time > 200f)
            {
                var all = Army().Where(u => u.Type != UnitType.Trooper || u.squad == null).ToList();
                if (all.Count >= 14) world.CmdMove(all, LongVespers.Line, true);
                return;
            }
            if (id != "04") return;
            var F = world.factions[0];
            if (F.bay == null && F.mechDropAt < 0f && !world.Plans.Any(p => p.team == 0 && p.type == UnitType.MechBay))
            {
                var home = world.Map.StartPos(0);
                for (float r = 10f; r < 34f; r += 3f)
                    for (int a = 0; a < 12; a++)
                    {
                        float w = a * 30f * Mathf.Deg2Rad;
                        var p = home + new Vector2(Mathf.Cos(w), Mathf.Sin(w)) * r;
                        if (world.CanPlace(UnitType.MechBay, p, 0) && world.CmdBuild(0, UnitType.MechBay, p)) return;
                    }
            }
            if (F.mech != null && !asked) asked = world.CmdMechPetition(0, Vector2.Lerp(world.Map.StartPos(0), world.Map.StartPos(1), 0.35f));
        }
    }

    public sealed class SliceIdle : SliceSaved
    {
        [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup] public static string Id = "01";

        IEnumerator Start()
        {
            Prepare();
            string id = Id;
            report = "running: " + id + " left alone";
            yield return Field(MissionList.Make(id), Sheet());
            if (incomplete != null) { Finish(); yield break; }
            Fast();
            while (!Ended && world.time < 720f) { report = $"running: {id} left alone, {world.time:0} s"; yield return null; }
            Slow();
            C(world.winner != 0, $"{id} left alone: {(world.winner < 0 ? "undecided" : "lost")} at {world.time:0} s, ours {Army().Count}, theirs {Army(1).Count}, {Dir.Faults.Count} faults");
            Finish();
        }
    }

    // ==================================================================== every ending
    public sealed class SliceEnds : SliceSaved
    {
        [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup] public static bool Second;

        // A field, what makes it end, and what is then written.
        IEnumerator End(string id, string name, System.Func<IEnumerator> doIt, int winner, params string[] kept)
        {
            if (incomplete != null) yield break;
            report = $"running: {id}, {name}";
            foreach (var f in Directory.GetFiles(folder)) File.Delete(f);
            var d = CampaignData.New(Wings.Green, Wings.Yellow, CampaignDifficulty.Standard);
            d.Set(MissionList.Skipped);
            yield return Field(MissionList.Make(id), d);
            if (incomplete != null) yield break;
            Time.timeScale = 4f;
            yield return Until(() => world.time > 1.5f, 5f);
            yield return doIt();
            yield return Until(() => Ended, 25f);
            Time.timeScale = 1f;
            yield return new WaitForSecondsRealtime(0.3f);
            C(world.winner == winner, $"{id}, {name}: {(world.winner == 0 ? "won" : world.winner == 1 ? "lost" : "nothing happened")} at {world.time:0} s" + (Dir.Faults.Count > 0 ? ", FAULT " + Dir.Faults[0] : ""));
            if (Dir.Faults.Count > 0) failed++;
            string open = string.Join(" ", Dir.Run.Objectives.Where(o => !o.Optional && o.Open).Select(o => o.key));
            C(open.Length == 0, $"{id}, {name}: no goal left open" + (open.Length > 0 ? ": " + open : ""));
            var r = CampaignData.Load();
            var e = r.ResultOf(id);
            C(r.active && e != null && e.plays == 1 && e.won == (winner == 0) && MissionList.Open(r, MissionList.After(id) ?? id) == (winner == 0 || id == "t"),
              $"{id}, {name}: on the disk: plays {e?.plays}, won {e?.won}, extras [{string.Join(" ", e?.optionals ?? new string[0])}]");
            if (name == "before the first star")
            {
                yield return new WaitForSecondsRealtime(0.5f);
                var lamps = Object.FindAnyObjectByType<WallLamps>();
                C(lamps != null && lamps.Count == 4 && lamps.Lit == 4, $"02: the flame went along the wall ({lamps?.Lit} of {lamps?.Count})");
            }
            if (winner != 0)
            {
                C(r.notes.Length == 0 && r.roll.Length == 0, $"{id}, {name}: no note and no roll of a lost field");
                // Fought again: nothing of the lost try is left in it, and it can be lost again.
                var old = world;
                boot.Restart();
                yield return Loaded(old);
                if (incomplete != null) yield break;
                Time.timeScale = 4f;
                yield return Until(() => world.time > 6f, 8f);
                string shut = string.Join(" ", Dir.Run.Objectives.Where(o => !o.Open).Select(o => o.key));
                C(shut.Length == 0 && world.winner < 0 && Dir.Run.Objectives.Count > 0, $"{id}, {name}: fought again, all of it open" + (shut.Length > 0 ? ", but: " + shut : ""));
                yield return doIt();
                yield return Until(() => Ended, 25f);
                Time.timeScale = 1f;
                C(world.winner == 1, $"{id}, {name}: and lost again");
                yield break;
            }
            if (e == null) { failed++; yield break; }
            C(kept.OrderBy(x => x).SequenceEqual(e.optionals.OrderBy(x => x)), $"{id}, {name}: the extras asked for are the extras kept ({string.Join(" ", kept)})");
            bool hers = id == "01" || id == "04";
            C((r.NoteOf(id) != null) == hers && (r.rival.games > 0) == hers, $"{id}, {name}: her file {r.rival.games} games, note: {r.NoteOf(id) ?? "none"}");
        }

        IEnumerator Start()
        {
            Prepare();
            OwnFolder("campaign_ends");
            if (!Second)
            {
                yield return End("01", "their camp struck", TakeCamp, 0, "opt.half");
                yield return End("01", "struck late", () => Late(TakeCamp), 0);
                yield return End("01", "won, then our Foundry down", () => After(TakeCamp, FoundryDown), 0, "opt.half");
                yield return End("01", "our Foundry down", () => After(HalfDrawn, FoundryDown), 1);
                yield return End("02", "before the first star", () => TakeWall(false), 0, "opt.vespers");
                yield return End("02", "after the bell", () => TakeWall(true), 0);
                yield return End("02", "won, then too few left", () => After(() => TakeWall(true), TooFew), 0);
                yield return End("02", "too few left", TooFew, 1);
            }
            else
            {
                yield return End("03", "the line down, Long Vespers up", () => Line(false), 0, "opt.vespers");
                yield return End("03", "the line down, Long Vespers lost", () => Line(true), 0);
                yield return End("03", "our Foundry down", FoundryDown, 1);
                yield return End("04", "the knight asked", () => Knight(false), 0, "opt.sentinels");
                yield return End("04", "a Sentinel lost", () => Knight(true), 0);
                yield return End("04", "the bay down", BayDown, 1);
                yield return End("04", "the bay down half raised", HalfBayDown, 1);
            }
            if (incomplete == null) C(CampaignStore.TestFolder == folder, "the trial's own folder to the end");
            Finish();
        }

        IEnumerator TakeCamp()
        {
            foreach (var w in new[] { "camp.garrison", "camp.bunkhouse", "camp.tower" }) { C(Dir.Run.Stands(w), $"01: {w} stands at the start"); Kill(Dir.Run.Role(w)); }
            yield return null;
        }

        // The second in the seconds between the last deed and the end.
        IEnumerator After(System.Func<IEnumerator> first, System.Func<IEnumerator> second)
        {
            yield return first();
            yield return Until(() => false, 0.4f);
            C(world.winner < 0, "not over yet when it falls");
            yield return second();
        }

        // The twin seam half drawn first.
        IEnumerator Late(System.Func<IEnumerator> then)
        {
            yield return HalfDrawn();
            yield return then();
        }

        IEnumerator HalfDrawn()
        {
            foreach (var n in world.OreNodes) if ((n.pos - TwinSeams.Twin).magnitude < 16f) n.oreLeft = n.oreLeft / 3;
            yield return Until(() => Of("opt.half")?.Failed == true, 6f);
            C(Of("opt.half")?.Failed == true, "01: the half drawn is seen");
        }

        IEnumerator FoundryDown()
        {
            foreach (var u in world.units.ToArray()) if (Unit.Live(u) && u.team == 0 && u.Type == UnitType.Foundry) Kill(u);
            yield return null;
        }

        IEnumerator TakeWall(bool late)
        {
            if (late)
            {
                world.Raise(new GameEvent { kind = GameEventKind.Quenching, index = (int)SkyHour.FirstStar, team = GameWorld.Neutral, pos = world.Map.Ground(TheWall.Wall) });
                yield return Until(() => Of("obj.dark") != null, 5f);
                C(Of("obj.dark") != null && Of("opt.vespers").Failed, "02: after the bell the line on the screen changes");
            }
            foreach (var u in world.units.ToArray()) if (Unit.Live(u) && u.team == 1) Kill(u);
            // One of ours walks up: put down there, as a lift's would be.
            Dir.Run.Arrive(0, new Force(UnitType.Trooper, 2, TheWall.Wall + new Vector2(0.707f, 0.707f) * 3f));
            yield return Until(() => world.time > 1e6f || Object.FindAnyObjectByType<WallLamps>()?.Lit == 4, late ? 0.1f : 8f);
            if (!late)
            {
                // The glide runs on the real clock: at the trial's speed the lamps are lit before the view is there.
                float speed = Time.timeScale;
                Time.timeScale = 1f;
                yield return new WaitForSecondsRealtime(3f);
                var rig = Object.FindAnyObjectByType<RTSCamera>();
                var at = rig != null ? rig.Capture().focus : Vector2.zero;
                C((at - TheWall.Wall).magnitude < 3f, $"02: the view is on the wall ({at.x:0}, {at.y:0})");
                Time.timeScale = speed;
                ScreenCapture.CaptureScreenshot("Temp/slice_02_vespers.png", 2); yield return null; }
        }

        IEnumerator TooFew()
        {
            yield return Until(() => world.time > 6f, 6f);
            foreach (var u in Army().Skip(3)) Kill(u);
            yield return null;
        }

        IEnumerator Line(bool lost)
        {
            if (lost)
            {
                Kill(Dir.Run.Role("long_vespers"));
                yield return Until(() => Of("opt.vespers").Failed, 6f);
                Time.timeScale = 8f;
                yield return Until(() => Dir.Run.Stands("second_vespers"), 15f);
                C(Dir.Run.Stands("second_vespers"), "03: a second Long Vespers comes");
            }
            for (int i = 0; i < LongVespers.Towers; i++) { C(Dir.Run.Stands("line." + i), $"03: Sentinel {i} stands"); Kill(Dir.Run.Role("line." + i)); yield return null; }
        }

        IEnumerator HalfBayDown()
        {
            yield return Bay(false);
            var site = world.factions[0].bay;
            C(site != null && !site.Complete, "04: a bay half raised stands");
            if (site == null) yield break;
            Kill(site);
        }

        IEnumerator Bay(bool whole = true)
        {
            var home = world.Map.StartPos(0);
            Vector2 at = home;
            for (float r = 10f; r < 34f && at == home; r += 3f)
                for (int a = 0; a < 12; a++)
                {
                    float w = a * 30f * Mathf.Deg2Rad;
                    var p = home + new Vector2(Mathf.Cos(w), Mathf.Sin(w)) * r;
                    if (world.CanPlace(UnitType.MechBay, p, 0)) { at = p; break; }
                }
            var bay = world.Spawn(UnitType.MechBay, 0, at, whole);
            if (!whole) { bay.buildProgress = 0.5f; world.factions[0].bay = bay; world.factions[0].bayPlaced = true; yield return null; yield break; }
            world.CompleteConstruction(bay);   // as a Digger's last blow would
            yield return Until(() => Of("obj.hold") != null, 8f);
            C(Of("obj.hold") != null, "04: the bay lit, the hold begins");
        }

        IEnumerator Knight(bool sentinelLost)
        {
            yield return Bay();
            float was = world.factions[0].mechDropAt;
            C(was - world.time > 400f, $"04: he is {was - world.time:0} s away");
            if (sentinelLost)
            {
                Kill(world.units.First(u => Unit.Live(u) && u.team == 0 && u.Type == UnitType.Sentinel));
                yield return Until(() => Of("opt.sentinels").Failed, 5f);
            }
            world.factions[0].mechDropAt = world.time + 1f;
            Time.timeScale = 6f;
            yield return Until(() => Of("obj.petition") != null, 25f);
            C(Of("obj.petition") != null, "04: he is down, the asking is asked for");
            var mech = world.factions[0].mech;
            C(world.factions[0].design != null && world.factions[0].design.pilot.Contains("Gervase"), $"04: his name is {world.factions[0].design?.pilot}, {world.factions[0].design?.callsign}");
            foreach (var u in world.units.ToArray()) if (Unit.Live(u) && u.team == 1 && u.def.IsArmy && !u.def.building) Kill(u);
            Time.timeScale = 3f;
            C(mech != null && world.CmdMechPetition(0, mech.pos + new Vector2(14f, 14f)), "04: he can be asked");
            yield return Until(() => Of("obj.clear") != null, 5f);
            // His hour was brought forward, so their waves still come, which end before it in the game: each is met.
            Time.timeScale = 6f;
            yield return Until(() =>
            {
                foreach (var u in world.units.ToArray()) if (Unit.Live(u) && u.team == 1 && u.def.IsArmy && !u.def.building) Kill(u);
                return Ended;
            }, 20f);
        }

        IEnumerator BayDown()
        {
            yield return Bay();
            Kill(world.units.First(u => Unit.Live(u) && u.team == 0 && u.Type == UnitType.MechBay));
        }
    }

    // ==================================================================== the camp
    public sealed class CampTrial : SliceSaved
    {
        MenuController menu;
        VisualElement root;
        int shots;

        object Call(string method, params object[] args)
        {
            var m = typeof(MenuController).GetMethods(BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public).FirstOrDefault(x => x.Name == method && x.GetParameters().Length >= args.Length);
            if (m == null) { C(false, "no method " + method); return null; }
            var ps = m.GetParameters();
            var all = new object[ps.Length];
            for (int i = 0; i < ps.Length; i++) all[i] = i < args.Length ? (ps[i].ParameterType.IsEnum ? System.Enum.ToObject(ps[i].ParameterType, args[i]) : args[i]) : ps[i].DefaultValue;
            return m.Invoke(menu, all);
        }
        object Get(string name) => typeof(MenuController).GetField(name, BindingFlags.Instance | BindingFlags.Static | BindingFlags.NonPublic)?.GetValue(menu);
        string TopName()
        {
            var stack = Get("stack") as System.Collections.IList;
            var top = stack != null && stack.Count > 0 ? stack[stack.Count - 1] : null;
            return top == null ? "none" : ReferenceEquals(top, Get("camp")) ? "camp" : ReferenceEquals(top, Get("opening")) ? "opening" : ReferenceEquals(top, Get("main")) ? "main" : "other";
        }
        string Text(string name) => root.Q<Label>(name)?.text ?? "";
        bool Modal => (bool)Get("modalOpen");

        IEnumerator Shot(string name)
        {
            yield return new WaitForSecondsRealtime(0.7f);
            var (outside, clipped, notes) = MenuWalkTrial.Inspect(root);
            // The title's own letters stand 3 px over their box at this window size, campaign or not.
            clipped -= notes.RemoveAll(n => n.Contains("m-logo"));
            string gaps = "";
            var card = root.Q("confirmDialog")?.Q(className: "m-modal-card");
            if (Modal && card != null) card.Query<VisualElement>(className: "m-btn").ForEach(b => { if (b.worldBound.xMin < card.worldBound.xMin + 8f || b.worldBound.xMax > card.worldBound.xMax - 8f) gaps += " a button over the dialog's edge"; });
            root.Query<Label>().ForEach(l => { if (l.resolvedStyle.display != DisplayStyle.None && l.text != null && l.text.StartsWith("[") && l.text.Contains('.')) gaps += " " + l.text; });
            int lit = 0;   // the field picked and the highlight are one row wherever the table is opened
            root.Query<VisualElement>(className: "m-camp-row").ForEach(r => { if (r.worldBound.width > 0f && (r.ClassListContains("m-focus") || r.ClassListContains("m-camp-row--on"))) lit++; });
            if (name == "table" || name == "table_on" || name == "back") C(lit == 1, $"{name}: one field lit ({lit})");
            C(outside == 0 && clipped == 0 && gaps == "", $"{name}: {outside} outside, {clipped} too wide{(notes.Count > 0 ? " (" + string.Join("; ", notes) + ")" : "")}{(gaps != "" ? ", missing text" + gaps : "")}");
            ScreenCapture.CaptureScreenshot($"Temp/camp_{shots++:00}_{name}.png", 2);
            yield return null; yield return null;
        }

        void Menu()
        {
            menu = Object.FindAnyObjectByType<MenuController>();
            root = menu != null ? menu.GetComponent<UIDocument>().rootVisualElement : null;
        }

        IEnumerator Start()
        {
            Prepare();
            OwnFolder("campaign_camp");
            report = "running: the camp";
            Menu();
            boot = GameBootstrap.Instance;
            if (menu == null || boot == null || boot.State != MatchState.Menu) { incomplete = "not at the menu (start from a fresh play)"; Finish(); yield break; }
            yield return new WaitForSecondsRealtime(1f);
            Call("DismissSplash");
            yield return new WaitForSecondsRealtime(1.2f);
            C(!Modal, "an agent's play is offered nothing by itself");
            yield return Shot("main");

            // ---- the first start's offer
            Call("OfferPrologue", true);
            C(Modal, "the offer is up");
            yield return Shot("offer");
            Call("CloseModal", false);
            C(!Modal && TopName() == "main" && !CampaignData.Load().active, "waved away: the main menu, no campaign begun");

            // ---- the table
            Call("OpenCamp");
            yield return Shot("table");
            C(TopName() == "camp" && Text("campTitle").Length > 0 && Text("campBrief").Length > 80, $"the table: \"{Text("campTitle")}\", a briefing of {Text("campBrief").Split(' ').Length} words");
            foreach (var id in MissionList.Ids)
            {
                Call("Pick", id);
                int words = Text("campBrief").Split(' ').Length;
                C(words <= 170 && !Text("campBrief").StartsWith("["), $"mission {id}: \"{Text("campTitle")}\", {words} words, button \"{((Button)root.Q("campDeploy")).text}\", {(((Button)root.Q("campDeploy")).enabledSelf ? "open" : "closed")}");
            }
            for (int p = 1; p < 4; p++) { Call("ShowPlace", p); yield return Shot("new_" + new[] { "", "awning", "wall", "gantry" }[p]); }
            Call("ShowPlace", 0);

            // ---- the prologue left out
            Call("Pick", "01");
            Call("CampGo");
            C(Modal, "mission 1 first: asks whether to leave the prologue out");
            yield return Shot("skip");
            Call("CloseModal", true);
            var d = CampaignData.Load();
            C(d.active && d.Has(MissionList.Skipped) && MissionList.Open(d, "01") && !d.Won("t"), "left out: written, mission 1 open");

            // ---- a campaign some way on
            var on = CampaignData.New(Wings.Green, Wings.Yellow, CampaignDifficulty.Standard);
            foreach (var id in MissionList.Ids) { var e = on.Entry(id); e.plays = 1; e.won = true; e.bestTime = 611f; }
            on.Entry("01").optionals = new[] { "opt.half" };
            on.roll = new[]
            {
                new CampaignSoldier { type = (int)UnitType.Trooper, rank = 2, kills = 11, role = "maud", names = new[] { "Osric", "Hild", "Maud" }, fields = 5, squad = "Lark" },
                new CampaignSoldier { type = (int)UnitType.Trooper, rank = 1, kills = 4, role = "cade", names = new[] { "Rolf", "Aldith", "Hob", "Cade" }, fields = 5, wounds = 1, squad = "Lark" },
            };
            on.fallen = new[] { new CampaignFallen { name = "Wend", mission = "01", squad = "Lark", type = (int)UnitType.Trooper, rank = 2, kills = 4 } };
            on.AddNote("01", CampaignText.Get("m01.note.file", Wings.Green, ("soldiers", 14), ("minute", 6), ("habit", CampaignText.Get("note.habit.0", Wings.Green))));
            C(on.Save(), "a later campaign written");
            Call("Pop");
            Call("OpenCamp");
            Call("Pick", "01");
            yield return Shot("table_on");
            C(root.Q("campNoteCard").resolvedStyle.display == DisplayStyle.Flex && Text("campNote").Length > 20, $"the note is on the table: \"{Text("campNote")}\"");
            Call("ShowPlace", 1); yield return Shot("awning");
            Call("ShowPlace", 2); yield return Shot("wall");
            Call("ShowPlace", 3); yield return Shot("gantry");
            var rows = root.Q<ScrollView>("campList").contentContainer.Children().Where(x => x.ClassListContains("m-item") || x.ClassListContains("m-row-item")).Count();
            var camp = Get("camp");
            var items = camp.GetType().GetField("items").GetValue(camp) as System.Collections.IList;
            ((System.Action)items[0].GetType().GetField("activate").GetValue(items[0]))();
            yield return Shot("gift");
            C(CampaignData.Load().gifts.Length == 1, $"a gift taken: {string.Join(" ", CampaignData.Load().gifts)}");

            // ---- a file it cannot read
            Call("Pop");
            File.WriteAllText(CampaignData.FilePath, "not a campaign");
            Call("OpenCamp");
            yield return Shot("refused");
            C(Text("campNotice").Length > 10, $"a refused file is said: \"{Text("campNotice")}\"");
            Call("CampNew");
            if (Modal) Call("CloseModal", true);

            // ---- the opening, a field from the table, its report, and the way back
            var fresh = CampaignData.New(Wings.Green, Wings.Yellow, CampaignDifficulty.Standard);
            fresh.Save();
            Call("Pop"); Call("OpenCamp");
            Call("Pick", "t");
            Call("CampGo");
            C(TopName() == "opening", "the Annalist opens the campaign once");
            yield return Shot("opening_1");
            for (int i = 1; i < 4; i++) { Call("OpeningTo", i); yield return new WaitForSecondsRealtime(0.2f); }
            yield return Shot("opening_4");
            var old = GameWorld.Instance;
            Call("Back");
            yield return Loaded(old);
            if (incomplete != null) { Finish(); yield break; }
            C(Dir != null && Dir.Mission.Id == "t" && !MatchSettings.spectate, "Esc in the opening goes to the field");
            Menu();
            yield return new WaitForSecondsRealtime(0.6f);
            Dir.OnFoot?.Skip();
            yield return new WaitForSecondsRealtime(1.5f);
            boot.TogglePause();
            yield return Shot("pause");
            C(root.Q("skipPrologueButton")?.resolvedStyle.display == DisplayStyle.Flex, "the pause menu offers to leave the prologue");
            boot.TogglePause();
            Dir.Run.Win();
            yield return Until(() => boot.State == MatchState.Ended, 5f);
            yield return new WaitForSecondsRealtime(1f);
            yield return Shot("report");
            old = GameWorld.Instance;
            Call("Rematch");
            float t0 = Time.realtimeSinceStartup;
            while (Time.realtimeSinceStartup - t0 < 25f && (GameWorld.Instance == null || ReferenceEquals(GameWorld.Instance, old) || GameBootstrap.Instance == null)) yield return null;
            yield return new WaitForSecondsRealtime(2f);
            Menu();
            boot = GameBootstrap.Instance;
            C(boot != null && boot.State == MatchState.Menu && TopName() == "camp" && Get("campPick") as string == "01", $"back in the camp, on mission {Get("campPick")} (top {TopName()}, {boot?.State})");
            yield return Shot("back");
            // The player's own campaign file is untouched: the folder was the trial's to the end.
            C(CampaignStore.TestFolder == folder, "the trial's own folder to the end");
            Finish();
        }
    }
}
