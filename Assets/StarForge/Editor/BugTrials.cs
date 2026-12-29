// BugTrials.cs — staged checks for fixes to the rules, run in play mode:
//   Tools/editor.sh call StarForge.EditorTools.BugTrials.Targeting   (then TargetingReport)
//   Tools/editor.sh call StarForge.EditorTools.BugTrials.Harvest     (then HarvestReport)
//   Tools/editor.sh call StarForge.EditorTools.BugTrials.RoadGun     (then RoadGunReport; the opponent AI must run)
//   Tools/editor.sh call StarForge.EditorTools.BugTrials.HudAlloc    (then HudAllocReport)
//   Tools/editor.sh call StarForge.EditorTools.BugTrials.HoldPause   (then HoldPauseReport)
//   Tools/editor.sh call StarForge.EditorTools.BugTrials.Deserters   (then DesertersReport)
//   Tools/editor.sh call StarForge.EditorTools.BugTrials.MineSound   (then MineSoundReport)
//   Tools/editor.sh call StarForge.EditorTools.BugTrials.PunishSeeds (answers at once)
//   Tools/editor.sh call StarForge.EditorTools.BugTrials.PurgeEnd    (then PurgeEndReport; ends the match)
//   Tools/editor.sh call StarForge.EditorTools.BugTrials.DeserterJam (then DeserterJamReport)
//   Tools/editor.sh call StarForge.EditorTools.BugTrials.CampDrift   (then CampDriftReport)
//   Tools/editor.sh call StarForge.EditorTools.BugTrials.PlaceTwice  (answers at once)
//   Tools/editor.sh call StarForge.EditorTools.BugTrials.EvalAbortState (answers at once, in or out of play)
//   Tools/editor.sh call StarForge.EditorTools.BugTrials.MinedOut    (then MinedOutReport)
//   Tools/editor.sh call StarForge.EditorTools.BugTrials.HardpointFit (answers at once)
//   Tools/editor.sh call StarForge.EditorTools.BugTrials.ProngHome   (then ProngHomeReport; may end the match)
//   Tools/editor.sh call StarForge.EditorTools.BugTrials.BayPing     (then BayPingReport)
//   Tools/editor.sh call StarForge.EditorTools.BugTrials.MechWreckMat (then MechWreckMatReport; run in two play sessions)
//   Tools/editor.sh call StarForge.EditorTools.BugTrials.CardAlloc   (answers at once)
//   Tools/editor.sh call StarForge.EditorTools.BugTrials.PenJam      (then PenJamReport)
//   Tools/editor.sh call StarForge.EditorTools.BugTrials.FleeTrace   (then FleeTraceReport)
//   Tools/editor.sh call StarForge.EditorTools.BugTrials.Fuzz        (then FuzzReport; FuzzNextSeed for another run)
//   Tools/editor.sh call StarForge.EditorTools.BugTrials.LongMatch   (then LongMatchReport; LongMatchNextMap for another map; reloads the scene)
//   Tools/editor.sh call StarForge.EditorTools.BugTrials.HiddenLast  (then HiddenLastReport; ends the match)
//   Tools/editor.sh call StarForge.EditorTools.BugTrials.HiddenLastFar (then HiddenLastReport; ends the match)
//   Tools/editor.sh call StarForge.EditorTools.BugTrials.PauseSpeed  (answers at once)
//   Tools/editor.sh call StarForge.EditorTools.BugTrials.Cards       (answers at once)
//   Tools/editor.sh call StarForge.EditorTools.BugTrials.Quality     (answers at once; title screen)
//   Tools/editor.sh call StarForge.EditorTools.BugTrials.Sight       (then SightReport)
//   Tools/editor.sh call StarForge.EditorTools.BugTrials.GiveWayRifle (then GiveWayRifleReport)
//   Tools/editor.sh call StarForge.EditorTools.BugTrials.TowerLines  (then TowerLinesReport; from the title screen)
//   Tools/editor.sh call StarForge.EditorTools.BugTrials.Statics     (answers at once, in or out of play)
// Targeting and Harvest silence the opponent AI (Commander.Suspended) and run at 3x while
// they run, through a hold count shared by the trials here: saved on the first HoldStatics,
// put back on the last ReleaseStatics -- OnDestroy included, because Unity skips a
// coroutine's finally when its object goes (play stopped, a trial staged again). MoraleTrials'
// Hold/Release go through the same count, and a subclass's own OnDestroy overrides this one
// and calls it (a private one hid it: Unity calls only the most derived). Unit.StickyTargets,
// the Targeting A/B, is also cleared on every entry into play mode: these statics survive
// play sessions (domain reload off), and left on it would undo the fix in every later
// match, evaluations included. Each leaves the match running.
using System.Collections;
using System.Collections.Generic;
using System.Text;
using UnityEditor;
using UnityEngine;
using StarForge.AI;
using StarForge.Game;
using StarForge.Sim;
using StarForge.View;
using StarForge.World;
using Unity.Scripting.LifecycleManagement;

namespace StarForge.EditorTools
{
    public static class BugTrials
    {
        /// <summary>A Sentinel and a holding Trooper of team 1 pick up a Skimmer of team 0
        /// parked in their sight but out of their reach; then a Trooper of team 0 walks up
        /// and shoots the tower. On the same fields twice: auto-acquired targets kept until they
        /// die (as before) and let go for an enemy in reach. Reports how long each gun with a clear
        /// shot at him took to turn on him and to fire. Compare on a held map (TacticalTrials.UseSeed1000,
        /// WoundTrials.Seed1001 before play; ClearSeed after).</summary>
        public static string Targeting() => Stage<TargetingTrial>("Targeting");
        public static string TargetingReport() => Report<TargetingTrial>();

        /// <summary>Team 0's Foundry is destroyed with its Diggers at work: how much ore they
        /// take from the nodes with nowhere to bring it, and whether they bring it in once a
        /// Foundry stands again.</summary>
        public static string Harvest() => Stage<HarvestTrial>("Harvest");
        public static string HarvestReport() => Report<HarvestTrial>();

        /// <summary>The AI's last Foundry falls with a Digger's load on the road and a tower of
        /// ours in reach of it but not of its seam: whether the AI moves it (step 5b judged a
        /// Digger by its seam, so one stopped on the road under a gun stood there). Needs the
        /// opponent AI running; the Digger is made hard to kill so the answer is the order.</summary>
        public static string RoadGun() => Stage<RoadGunTrial>("RoadGun");
        public static string RoadGunReport() => Report<RoadGunTrial>();

        /// <summary>Managed memory the HUD's Update allocates a call with nothing selected, a
        /// Digger, an idle Foundry and one with a queue: the selection panel rebuilt its queue
        /// row and formatted its text every frame.</summary>
        public static string HudAlloc() => Stage<HudAllocTrial>("HudAlloc");
        public static string HudAllocReport() => Report<HudAllocTrial>();

        /// <summary>The trials' hold puts back the speed the match's state calls for: paused during
        /// a hold, the match stays paused; resumed during one, it runs (a saved speed froze it).</summary>
        public static string HoldPause() => Stage<HoldPauseTrial>("HoldPause");
        public static string HoldPauseReport() => Report<HoldPauseTrial>();

        /// <summary>Deserters, four ways: theirs in sight of the AI (Perception should not remember
        /// them as army); ours taken off outright (the morale prune should mark them gone); four
        /// breaking from the middle of a knot of 24 at 8x (where they settle); and one settled
        /// whose spot is made unreachable (it should take a new spot, not re-ask all match).</summary>
        public static string Deserters() => Stage<DesertersTrial>("Deserters");
        public static string DesertersReport() => Report<DesertersTrial>();

        /// <summary>The mining sound while our Diggers mine with an empty load, then with a part
        /// load kept in their packs: the share of frames a mining take is playing.</summary>
        public static string MineSound() => Stage<MineSoundTrial>("MineSound");
        public static string MineSoundReport() => Report<MineSoundTrial>();

        /// <summary>MoraleTrials.Punish staged, and the match surrendered once the purge is on:
        /// whether the purge and the pursuit stop with the match. Ends the match: restart play after.</summary>
        public static string PurgeEnd() => Stage<PurgeEndTrial>("PurgeEnd");
        public static string PurgeEndReport() => Report<PurgeEndTrial>();

        /// <summary>The first verdict roll on deserters of each side's Mech, for the evaluation's five
        /// seeds against each opponent: from the seed alone (before) and reseeded per opponent as
        /// AIEvalRunner now does (MechBrain.ReseedPunish; the mix is AIEvalRunner's, repeated here).</summary>
        public static string PunishSeeds()
        {
            if (!EditorApplication.isPlaying || GameBootstrap.Instance == null) return "not playing";
            var brains = GameBootstrap.Instance.MechBrains;
            var field = typeof(MechBrain).GetField("punishRng", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
            var reseed = typeof(MechBrain).GetMethod("ReseedPunish");
            if (field == null || brains[1] == null) return "no MechBrain or no punishRng";
            var sb = new StringBuilder();
            for (int t = 0; t < brains.Length; t++)
            {
                sb.AppendLine($"team {t} (go roll; vs Rusher, Macro, Turtle, Harasser):");
                for (int g = 0; g < 5; g++)
                {
                    uint seed = 1000u + 37u * (uint)g;
                    var old = new Rng(seed ^ 0x9D1E5u ^ (uint)(t * 31337));
                    old.Range(4f, 9f);
                    var rolls = new List<string>();
                    for (uint k = 0; k < 4 && reseed != null; k++)
                    {
                        reseed.Invoke(brains[t], new object[] { seed ^ (k + 1u) * 0x85EBCA6Bu });
                        var r = (Rng)field.GetValue(brains[t]);
                        r.Range(4f, 9f);
                        rolls.Add(r.F01().ToString("0.00"));
                    }
                    sb.AppendLine($"  seed {seed}: from the seed alone {old.F01():0.00} against all four; reseeded per opponent {(reseed == null ? "(no ReseedPunish)" : string.Join(" ", rolls))}");
                }
                reseed?.Invoke(brains[t], new object[] { MatchSettings.seed });
            }
            return sb.ToString();
        }

        /// <summary>One soldier held still on a good path (its agent given no acceleration) far from the camp
        /// deserts, at 8x: it should settle where it is after its retries, not flee for ever.</summary>
        public static string DeserterJam() => Stage<DeserterJamTrial>("DeserterJam");
        public static string DeserterJamReport() => Report<DeserterJamTrial>();

        /// <summary>Three deserters settled in the camp, then raided every 4 s for 60 s (an enemy
        /// rifleman 22 m out hits one, and is taken off 1.5 s later): how far their spots drift.</summary>
        public static string CampDrift() => Stage<CampDriftTrial>("CampDrift");
        public static string CampDriftReport() => Report<CampDriftTrial>();

        /// <summary>A Bunkhouse site raised and, in the same frame, CanPlace asked about the same spot
        /// and one half a footprint over: both should be refused (the spatial hash is built once a
        /// tick, so a site raised this tick was missed and two AI sites in one pass could overlap).</summary>
        public static string PlaceTwice()
        {
            if (!EditorApplication.isPlaying) return "not playing";
            var w = GameWorld.Instance;
            if (w == null || !w.running) return "no match running";
            Vector2 home = w.Map.StartPos(0), p = home;
            bool found = false;
            for (int k = 0; k < 80 && !found; k++)
            {
                float a = k * 0.7f, r = 14f + (k % 5) * 4f;
                p = home + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * r;
                found = w.CanPlace(UnitType.Bunkhouse, p);
            }
            if (!found) return "no spot for a Bunkhouse near our base";
            var site = w.Spawn(UnitType.Bunkhouse, 0, p, false);
            float rad = site.def.radius;
            bool same = w.CanPlace(UnitType.Bunkhouse, p);
            bool half = w.CanPlace(UnitType.Bunkhouse, p + new Vector2(rad, 0f));
            site.BeginDeath();
            return $"site raised at {(p - home).magnitude:0} m; same frame, CanPlace on the same spot: {same}, half a footprint over: {half} (want False, False)";
        }

        /// <summary>The player's last structure hidden away from every ore field and base site, the
        /// rest of the side gone, and the AI (running) given an army: whether it finds it and the
        /// match ends. Ends the match: restart play after.</summary>
        public static string HiddenLast() { HiddenLastTrial.FarFromAI = false; return Stage<HiddenLastTrial>("HiddenLast"); }
        /// <summary>The same, hidden as far from the AI's base as it can be while 40 m or more from every ore field and base site.</summary>
        public static string HiddenLastFar() { HiddenLastTrial.FarFromAI = true; return Stage<HiddenLastTrial>("HiddenLast"); }
        public static string HiddenLastReport() => Report<HiddenLastTrial>();

        /// <summary>Whether an evaluation is pending or running and the match settings as they stand:
        /// for checking that one stopped part-way does not take over the next Play.</summary>
        public static string EvalAbortState()
        {
            var boot = GameBootstrap.Instance;
            var runner = Object.FindAnyObjectByType<AIEvalRunner>();
            return $"playing={EditorApplication.isPlaying} state={(boot != null ? boot.State.ToString() : "-")} timeScale={Time.timeScale:0.#} " +
                   $"evalPending={AIEvalRunner.Pending} runnerOn={(runner != null && runner.enabled)} fixedSeed={MatchSettings.fixedSeed} " +
                   $"aiMemory={MatchSettings.aiMemory} difficulty={MatchSettings.difficulty}";
        }

        /// <summary>Every ore node gone while our Diggers mine with part loads: they should bring the
        /// loads in, not stand idle holding them.</summary>
        public static string MinedOut() => Stage<MinedOutTrial>("MinedOut");
        public static string MinedOutReport() => Report<MinedOutTrial>();

        /// <summary>The Mech fitted out (MechArmoury.Compose at the drop call) while an Extra Hardpoint
        /// is still being researched, on 40 pilots: how many designs come out with no spare mount
        /// for it (its ore spent on nothing). Team 0's state is put back after.</summary>
        public static string HardpointFit()
        {
            if (!EditorApplication.isPlaying) return "not playing";
            var w = GameWorld.Instance;
            if (w == null || !w.running) return "no match running";
            var fit = typeof(GameWorld).GetMethod("FitOutMech", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
            if (fit == null) return "no FitOutMech";
            var F = w.factions[0];
            var design = F.design; bool chosen = F.designChosen; int researching = F.researching;
            int lvl = F.upgrades[(int)MechUpgrade.Hardpoint];
            string armoury = F.armouryNote;
            int none = 0, n = 0;
            for (uint k = 0; k < 40; k++)
            {
                F.design = MechParts.Generate(7919u * (k + 1) ^ 0x51ED27u);
                F.designChosen = false;
                F.researching = (int)MechUpgrade.Hardpoint;
                F.upgrades[(int)MechUpgrade.Hardpoint] = 0;
                fit.Invoke(w, new object[] { 0 });
                n++;
                if (F.design.reserve.Count == 0) none++;
            }
            F.design = design; F.designChosen = chosen; F.researching = researching;
            F.upgrades[(int)MechUpgrade.Hardpoint] = lvl; F.armouryNote = armoury;
            return $"fitted out with a hardpoint being researched, {n} pilots: {none} designs with no spare mount for it (want 0)";
        }

        /// <summary>The AI (running) splits a prong off a wave; then a raid on its base calls the army
        /// home: does the prong come home too? (Ordered before it was folded back in, it walked on.)
        /// May end the match: restart play after.</summary>
        public static string ProngHome() => Stage<ProngHomeTrial>("ProngHome");
        public static string ProngHomeReport() => Report<ProngHomeTrial>();

        /// <summary>Our Mech on the field; an enemy Mech Bay destroyed, then one of ours: how far each
        /// comms ping lands from its bay (the position went over as (x, height) and pinged the map's edge).</summary>
        public static string BayPing() => Stage<BayPingTrial>("BayPing");
        public static string BayPingReport() => Report<BayPingTrial>();

        /// <summary>A Mech of ours destroyed in sight, and the physics material on its wreck's box:
        /// run it in two play sessions running (the static material outlived the first session's native one).</summary>
        public static string MechWreckMat() => Stage<MechWreckMatTrial>("MechWreckMat");
        public static string MechWreckMatReport() => Report<MechWreckMatTrial>();

        /// <summary>Managed memory PlayerController.Update allocates a call with a Digger and the Foundry
        /// selected and no key down (it built the whole command card every frame to match hotkeys):
        /// 200 calls in one frame, Mono heap across them.</summary>
        public static string CardAlloc()
        {
            if (!EditorApplication.isPlaying) return "not playing";
            var w = GameWorld.Instance;
            var pc = Object.FindAnyObjectByType<PlayerController>();
            if (w == null || !w.running || pc == null) return "no match running";
            Unit digger = null, foundry = null;
            foreach (var u in w.units)
            {
                if (!Unit.Live(u) || u.team != pc.team) continue;
                if (digger == null && u.Type == UnitType.Worker) digger = u;
                if (foundry == null && u.Type == UnitType.Foundry) foundry = u;
            }
            pc.Selection.Clear();
            if (digger != null) pc.Selection.Add(digger);
            if (foundry != null) pc.Selection.Add(foundry);
            var update = typeof(PlayerController).GetMethod("Update", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
            update.Invoke(pc, null);
            long before = UnityEngine.Profiling.Profiler.GetMonoUsedSizeLong();
            for (int i = 0; i < 200; i++) update.Invoke(pc, null);
            long d = UnityEngine.Profiling.Profiler.GetMonoUsedSizeLong() - before;
            pc.Selection.Clear();
            return d < 0 ? "a collection ran during the measure: run it again" : $"PlayerController.Update with a Digger and the Foundry selected, no key down: {d / 200f:0} B a call (200 calls)";
        }

        /// <summary>A genuine jam: a soldier in a pen of carving walls whose one 3 m gap is filled by a
        /// holding Mauler (3 m across; a Trooper gives way to a Mauler), far from the camp, deserts:
        /// its path runs out through the gap, its body cannot. It should settle in the pen, not flee for ever.</summary>
        public static string PenJam() => Stage<PenJamTrial>("PenJam");
        public static string PenJamReport() => Report<PenJamTrial>();

        /// <summary>Deserters' flights from three fields at 8x, the second cut off mid-flight by a 40 m
        /// carving wall across its way (a detour): share of ticks the agent's way left reads Infinity, the
        /// largest stall a deserter built while free to walk, and where each ended (in the camp or not).</summary>
        public static string FleeTrace() => Stage<FleeTraceTrial>("FleeTrace");
        public static string FleeTraceReport() => Report<FleeTraceTrial>();

        /// <summary>Edge-case fuzz: five game minutes at 8x with both AIs playing, every public command
        /// fired with random and hostile input -- dead, dying, enemy, neutral and deserted units in the
        /// selection, points off the map and in the water, builds anywhere, trains and cancels on any
        /// building, Mech orders and upgrades, desertions, big damage -- while every exception is caught
        /// and invariants are read each second (ore and supply never negative, no NaN position, no unit
        /// off the NavMesh for long). FuzzSeed picks the run, so a failure replays.</summary>
        public static string Fuzz() => Stage<FuzzTrial>("Fuzz");
        public static string FuzzReport() => Report<FuzzTrial>();
        public static string FuzzNextSeed() { FuzzTrial.Seed++; return $"fuzz seed now {FuzzTrial.Seed}"; }
        /// <summary>The fuzz with the match's lifecycle thrown in: pause and resume, speed changes, and a
        /// surrender at 200 s with the commands going on behind the end screen. Ends the match.</summary>
        public static string FuzzLife() { FuzzTrial.Lifecycle = true; return Stage<FuzzTrial>("Fuzz"); }

        /// <summary>Meshes under the Map's NavMeshSurface that a runtime rebuild would read but cannot in a
        /// player (no Read/Write): every MeshFilter not under an active, enabled NavMeshModifier with
        /// ignoreFromBuild, whose mesh is not readable, grouped by mesh name and owner.</summary>
        public static string NavSources()
        {
            var surface = Object.FindAnyObjectByType<Unity.AI.Navigation.NavMeshSurface>();
            if (surface == null) return "no NavMeshSurface";
            var found = new Dictionary<string, int>();
            int total = 0, ignored = 0;
            foreach (var mf in surface.GetComponentsInChildren<MeshFilter>(false))
            {
                if (mf.sharedMesh == null) continue;
                total++;
                bool skip = false;
                for (var t = mf.transform; t != null && !skip; t = t.parent)
                    foreach (var m in t.GetComponents<Unity.AI.Navigation.NavMeshModifier>())
                        if (m.isActiveAndEnabled && m.ignoreFromBuild && (t == mf.transform || m.applyToChildren)) { skip = true; break; }
                if (skip) { ignored++; continue; }
                if (mf.sharedMesh.isReadable) continue;
                var owner = mf.GetComponentInParent<Unit>();
                string key = $"{mf.sharedMesh.name} on {mf.gameObject.name}" + (owner != null ? $" (unit {owner.def?.type}, dying {owner.dying}, modifiers {owner.GetComponents<Unity.AI.Navigation.NavMeshModifier>().Length}, enabled {(owner.GetComponent<Unity.AI.Navigation.NavMeshModifier>() is var mm && mm != null ? mm.enabled.ToString() : "-")})" : "");
                found.TryGetValue(key, out int c); found[key] = c + 1;
            }
            var lines = new List<string>();
            foreach (var kv in found) lines.Add($"{kv.Value} x {kv.Key}");
            return $"{total} meshes under the Map, {ignored} ignored by a modifier; unreadable and collected: {(lines.Count == 0 ? "none" : string.Join("; ", lines))}";
        }

        /// <summary>Forces what a runtime NavMesh rebuild now and then did on its own: one ore node's
        /// ignore modifier switched off, a rebuild asked for, and the "does not allow read access"
        /// errors counted (a player cannot read an unreadable mesh; the Editor can, so the two differed).</summary>
        public static string OreSourceRead() => Stage<OreSourceReadTrial>("OreSourceRead");
        public static string OreSourceReadReport() => Report<OreSourceReadTrial>();
        /// <summary>Reimports the ore model under the current import rules (it is kept readable).</summary>
        public static string ReimportOreModel()
        {
            if (EditorApplication.isPlaying) return "stop play first";
            const string path = "Assets/StarForge/Art/Models/SF_ORE.fbx";
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
            var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            return $"reimported {path}: mesh {(mesh != null ? mesh.name + (mesh.isReadable ? " readable" : " NOT readable") : "not found")}";
        }

        /// <summary>F10's probe: on a match against the AI, the match seconds its Commander's Think is told per second
        /// of match time, and how often it thinks: 30 s at 8x (the world's step clamps to 0.1 s, as in an evaluation),
        /// then 15 s at 1x. Target with the timers carrying their overshoot: 1.00 at both. Before: 0.83 at a 0.1 s step
        /// at every level, 0.91 (Commander) to 0.97 (Recruit) at 60 fps.</summary>
        public static string ThinkClock()
        {
            if (!EditorApplication.isPlaying) return "not playing";
            var old = Object.FindAnyObjectByType<ThinkClockTrial>();
            if (old != null) Object.Destroy(old.gameObject);
            new GameObject("ThinkClockTrial").AddComponent<ThinkClockTrial>();
            return "staging; call ThinkClockReport in about a minute";
        }

        public static string ThinkClockReport()
        {
            var t = Object.FindAnyObjectByType<ThinkClockTrial>();
            return t == null ? "no trial running" : t.report;
        }

        /// <summary>A long AI-vs-AI match (spectated: a Commander on each side) on the map of
        /// LongMatchMapSeed, played at 8x to a winner or LongMatchMinutes of game time, watched each game
        /// minute: per side structures, Diggers, army, ore and supply; ore left on the map; deaths;
        /// projectiles; the AIs' memory sizes; the managed heap; the worst simulation step; exceptions.
        /// The evaluations stop at 15 minutes on one map, so the late game (ore running out, the supply
        /// ceiling, lists and memory growing) was never played. Reloads the scene; restart play after.</summary>
        public static string LongMatch()
        {
            if (!EditorApplication.isPlaying) return "not playing";
            if (Object.FindAnyObjectByType<LongMatchTrial>() != null) return "a long match is already running";
            new GameObject("LongMatchTrial").AddComponent<LongMatchTrial>();
            return $"long match on map {LongMatchTrial.MapSeed} starting; LongMatchReport when it ends ([LongMatch] lines each game minute)";
        }
        public static string LongMatchReport() => LongMatchTrial.Last ?? "no long match run yet";
        public static string LongMatchNextMap() { LongMatchTrial.MapSeed = LongMatchTrial.MapSeed * 7919u + 104729u; return $"next map seed {LongMatchTrial.MapSeed}"; }
        /// <summary>The next LongMatch with every ore node cut to 15% at the start, so the map runs dry
        /// within minutes and the late game (no ore anywhere) is played.</summary>
        public static string LongMatchThinOre() { LongMatchTrial.ThinOre = true; return "next long match: ore cut to 15%"; }
        /// <summary>The next LongMatch replays the map and match seed of a stall the long matches found
        /// (map 1954835525: one side's Diggers wiped out twice in the late game, then both sides broke);
        /// frame timing differs at 8x, so it plays the same opening, not the same match.</summary>
        public static string LongMatchStallMap() { LongMatchTrial.MapSeed = 1954835525u; LongMatchTrial.FixedMatchSeed = 1020132137u; return "next long match: map 1954835525, match seed 1020132137"; }
        /// <summary>As LongMatchStallMap, the thin-ore stall (map 4096760149, ore cut to 15%).</summary>
        public static string LongMatchThinStallMap() { LongMatchTrial.MapSeed = 4096760149u; LongMatchTrial.FixedMatchSeed = 1742148745u; LongMatchTrial.ThinOre = true; return "next long match: map 4096760149 thin, match seed 1742148745"; }
        /// <summary>As LongMatchThinStallMap, and the ore still left is taken at 240 s: by itself that match is won with ore
        /// left in the far fields, so what follows the last ore was never played.</summary>
        public static string LongMatchDryStallMap() { LongMatchThinStallMap(); LongMatchTrial.DryAt = 240f; return "next long match: map 4096760149 thin, match seed 1742148745, every node depleted at 240 s"; }

        /// <summary>A dead economy on both sides: a spectated AI-vs-AI match, and at 60 s every Digger,
        /// Mech Bay and soldier of both sides gone and their ore set to 30 (a Digger costs 50); team 1
        /// then gets 8 riflemen, team 0 2. Can team 1, which can never grow, still attack? (In long
        /// matches two such sides stood 27 minutes, armies up, nobody moving.) Start it from the
        /// title screen (restart play first).</summary>
        public static string BrokeStall() { BrokeStallTrial.Tower = false; return Stage<BrokeStallTrial>("BrokeStall"); }
        /// <summary>As BrokeStall, with two Sentinels of ours beside our Foundry, so team 1's wave meets
        /// odds it retreats from: does it regroup (a wave every 25 s or slower), or walk back into the
        /// fight every 8 s?</summary>
        public static string BrokeStallTower() { BrokeStallTrial.Tower = true; return Stage<BrokeStallTrial>("BrokeStall"); }
        public static string BrokeStallReport() => Report<BrokeStallTrial>();

        /// <summary>The opponent AI (running) kept without an army -- every soldier it trains is removed
        /// at once -- against our base held by two Sentinels, from 60 s for four game minutes: how many of
        /// its Diggers came within 45 m of our base's middle and how many died there (it took a Digger as
        /// its scout whenever its picture of our base went stale, about 37 s after its last look, and it
        /// had no Skimmer and under six riflemen: 49 of one side's 80 Diggers in a long match died so).</summary>
        public static string DiggerScouts() => Stage<DiggerScoutTrial>("DiggerScouts");
        public static string DiggerScoutsReport() => Report<DiggerScoutTrial>();

        /// <summary>An enemy Mech standing in the AI's mining line, as ours does when it raids: at 240 s a
        /// Mech of ours (no AI drives it: it stands and shoots, and is kept from dying) is put halfway
        /// between the AI's main Foundry and the ore most of its Diggers mine, for two game minutes. How
        /// many Diggers does the AI lose and train meanwhile, and how many stand in the Mech's reach (in a
        /// 40-minute match one side trained Diggers into a Mech parked in its base, 111 lost, until it was
        /// broke).</summary>
        public static string MechInOre() => StageMechInOre(leave: false, walk: false, second: false, stand: 0f, outlying: false, tower: false);
        /// <summary>As MechInOre, but the Mech is taken away after 60 s: does the AI train Diggers again?</summary>
        public static string MechInOreLeave() => StageMechInOre(leave: true, walk: false, second: false, stand: 0f, outlying: false, tower: false);
        /// <summary>As MechInOreLeave, with a finished Foundry of the AI's raised by an ore field 45-100 m
        /// from its main one, out of the Mech's reach, before the Mech goes in: its Diggers are moved to that
        /// line; do they come home once the Mech has gone (step 5c)?</summary>
        public static string MechInOreLeave2() => StageMechInOre(leave: true, walk: false, second: true, stand: 0f, outlying: false, tower: false);
        /// <summary>As MechInOre, but the Mech is put 70 m out from the AI's main Foundry, on our side, and
        /// walks in to the same spot: how many Diggers die more than 3 s after the AI first had it in its
        /// memory (the only ones moving them could save; a Digger sees 22 m, a Foundry 32, the Mech reaches 34).</summary>
        public static string MechInOreWalk() => StageMechInOre(leave: false, walk: true, second: false, stand: 0f, outlying: false, tower: false);
        /// <summary>Our Mech stood 50 m from the AI's main Foundry (toward our base) for the two minutes,
        /// as one guarding a forward bay: past its reach of the seams, inside the 60 m the AI keeps away
        /// from at outlying lines. Reports idle Digger-seconds and ore mined, for its economy.</summary>
        public static string MechInOreStand() => StageMechInOre(leave: false, walk: false, second: false, stand: 50f, outlying: false, tower: false);
        /// <summary>A second Foundry of the AI's raised 45-100 m out, six of its Diggers sent to mine there, then our
        /// Mech put down by that field at 30% hull and left to die (no bay: our side is idle): the bayless,
        /// battered Mech that hunted outlying lines in the evaluation. Reports Diggers lost at that line, the
        /// most of the AI's army within 35 m of our Mech, and whether it was killed.</summary>
        public static string MechInOreOutlying() => StageMechInOre(leave: false, walk: false, second: true, stand: 0f, outlying: true, tower: false);
        /// <summary>The same with a Sentinel of ours (held standing) halfway between that line and the AI's main
        /// Foundry: Diggers fleeing our Mech must not be sent home through its reach. Reports Diggers it killed.</summary>
        public static string MechInOreOutlyingTower() => StageMechInOre(leave: false, walk: false, second: true, stand: 0f, outlying: true, tower: true);
        /// <summary>The outlying line again, with our Mech given to our side (its own MechBrain drives it; our side
        /// has no bay, so it is the bayless Mech that hunted on in the evaluation), held at 30% hull or under, 180 s.
        /// Reports Diggers lost anywhere and at that line, how far our Mech went, and whether it was killed.</summary>
        public static string MechInOreHunting() => StageMechInOre(leave: false, walk: false, second: true, stand: 0f, outlying: true, tower: false, hunting: true);
        /// <summary>The tower case with no safe ore anywhere (every node off the outlying line emptied once the
        /// Diggers are there), so 5b must clear them rather than move them: home, unless the way runs through the
        /// Sentinel. Pair with AIReview.WayHomeOld/New; reports Diggers lost in the Sentinel's reach.</summary>
        public static string MechInOreOutlyingTowerNoSafe() => StageMechInOre(leave: false, walk: false, second: true, stand: 0f, outlying: true, tower: true, noSafe: true);
        /// <summary>The plain outlying case with the AI's ore held at 2,500 or more through the window: whether its
        /// trains take step 5b's hands (5b runs after step 5 and stops at an empty budget or MaxPerPass).</summary>
        public static string MechInOreOutlyingRich() => StageMechInOre(leave: false, walk: false, second: true, stand: 0f, outlying: true, tower: false, rich: true);
        public static string MechInOreReport() => Report<MechInOreTrial>();
        /// <summary>Hunting at 80% hull: over the 40% at which the AI sends its hurt-Mech wave, as the bayless Mechs
        /// of the evaluation were at 23-91%. Reports what sent its army (waves started, hurt-Mech waves).</summary>
        public static string MechInOreHuntingWhole() => StageMechInOre(leave: false, walk: false, second: true, stand: 0f, outlying: true, tower: false, hunting: true, hull: 0.8f);
        /// <summary>HuntingWhole with our Mech held at 80% hull all through (it cannot be killed): a hunt the AI's army
        /// cannot end, as in the guild's capped Macro game (2026-12-03), where the Diggers' own judgement is all that
        /// saves them. For the guild's answer to their Mech: GuildTrials.MechOld or MechNew first, in the same play.</summary>
        public static string MechInOreHuntingUndying() => StageMechInOre(leave: false, walk: false, second: true, stand: 0f, outlying: true, tower: false, hunting: true, hull: 0.8f, undying: true);
        /// <summary>The outlying line with our Mech (80% hull, undying, no MechBrain) sent by the trial after the AI's
        /// nearest worker every 2.5 s: a Mech loose among the Diggers with nothing to stop it, the guild's capped Macro
        /// game (2026-12-03: 25 of 27 Diggers lost to it). GuildTrials.MechOld or MechNew first, in the same play.</summary>
        public static string MechInOreChase() => StageMechInOre(leave: false, walk: false, second: true, stand: 0f, outlying: true, tower: false, hull: 0.8f, undying: true, chase: true);

        /// <summary>Every MechInOre entry sets every switch (one left from a staging that never ran -- called out of
        /// play mode -- would otherwise carry into the next).</summary>
        static string StageMechInOre(bool leave, bool walk, bool second, float stand, bool outlying, bool tower,
                                     bool hunting = false, bool noSafe = false, bool rich = false, float hull = 0.3f, bool undying = false, bool chase = false)
        {
            MechInOreTrial.Leave = leave; MechInOreTrial.Walk = walk; MechInOreTrial.Second = second; MechInOreTrial.Stand = stand;
            MechInOreTrial.Outlying = outlying; MechInOreTrial.TowerOnWay = tower; MechInOreTrial.Hunting = hunting;
            MechInOreTrial.NoSafeOre = noSafe; MechInOreTrial.Rich = rich; MechInOreTrial.Hull = hull;
            MechInOreTrial.Undying = undying; MechInOreTrial.Chase = chase;
            return Stage<MechInOreTrial>("MechInOre");
        }

        /// <summary>The AI's first scouting trip, from the title screen (restart play first): a new match,
        /// our base kept standing (nobody plays our side), five game minutes at 8x. When does the AI first
        /// know our base and first remember our Foundry, how far off it believes our base is, and what
        /// becomes of the Digger that came nearest our base: how near, whether it came home and lived.
        /// (Stopped on the first building it saw, a Bunkhouse or tower out from the Foundry, the base was
        /// believed 10-26 m off.)</summary>
        public static string ScoutTrip() { ScoutTripTrial.Outer = false; return Stage<ScoutTripTrial>("ScoutTrip"); }
        /// <summary>As ScoutTrip, with a Bunkhouse of ours 22 m out from our Foundry toward theirs, so the
        /// scout sees it before the Foundry.</summary>
        public static string ScoutTripOuter() { ScoutTripTrial.Outer = true; return Stage<ScoutTripTrial>("ScoutTrip"); }
        public static string ScoutTripReport() => Report<ScoutTripTrial>();

        /// <summary>The AI's home ore running dry: at 240 s every seam within 25 m of its Foundries is cut
        /// to 300 (under the 4,500 at which it saves for a second ore line), our base kept standing. How
        /// long until its expansion Foundry goes up, and where its ore sat meanwhile (with the Diggers'
        /// reserve gating only the purchase, the saving ended at 400 and the build waited for 450: the ore
        /// went on soldiers in between and the line never went up).</summary>
        public static string DryExpand() { DryExpandTrial.CutAt = 240f; DryExpandTrial.Blind = false; return Stage<DryExpandTrial>("DryExpand"); }
        /// <summary>As DryExpand, with the seams cut at 450 s, about when home ore runs dry in a match.</summary>
        public static string DryExpandLate() { DryExpandTrial.CutAt = 450f; DryExpandTrial.Blind = false; return Stage<DryExpandTrial>("DryExpand"); }
        /// <summary>As DryExpand, and at the cut the AI forgets having seen anything more than 30 m from
        /// its Foundries, with every soldier it trains removed (only its Diggers see): with no field it
        /// has seen to go to, does it go and look?</summary>
        public static string DryExpandBlind() { DryExpandTrial.CutAt = 240f; DryExpandTrial.Blind = true; return Stage<DryExpandTrial>("DryExpand"); }
        public static string DryExpandReport() => Report<DryExpandTrial>();
        /// <summary>The next Play on map 157724249 (its site 33 m out was taken 78 s after the cut there, two other sites going
        /// up for 46 of them); TacticalTrials.ClearSeed after. Then DryExpandSeeded in play: DryExpand on match seed 1000, to compare trees.</summary>
        public static string DryExpandBusyMap() { AgentInbox.SetHeldMapSeed(157724249u); return "next Play on map 157724249 (TacticalTrials.ClearSeed frees it)"; }
        /// <summary>A map whose best second field has next to no room for a Foundry (1 of 120 ring spots, or none).</summary>
        public static string DryExpandTightMap() { AgentInbox.SetHeldMapSeed(3084258432u); return "next Play on map 3084258432 (TacticalTrials.ClearSeed frees it)"; }
        public static string DryExpandSeeded() { MatchSettings.fixedSeed = true; MatchSettings.seed = 1000u; return DryExpand(); }
        /// <summary>The AI's picture of the ore (backlog 81): what it has in sight reads as it is; an outcrop cut, then mined
        /// out in the fog reads as last seen, for a site too, until one of its men looks; the whole map mined out reads so
        /// only once it has looked at every outcrop. Empties the map's ore: on a fresh play.</summary>
        public static string OreMemory() => Stage<OreMemoryTrial>("OreMemory");
        public static string OreMemoryReport() => Report<OreMemoryTrial>();
        /// <summary>When the AI takes its income for gone (Commander.IncomeGone), staged on one match: their Mech passing its
        /// line; staying there, then killing every Digger; every Digger lost and none trainable for 60 s; the map mined out in
        /// the fog with 420 ore in hand; its last Foundry lost. Wrecks the match: on a fresh play.</summary>
        public static string IncomeGone() => Stage<IncomeGoneTrial>("IncomeGone");
        public static string IncomeGoneReport() => Report<IncomeGoneTrial>();

        /// <summary>The AI's memory file corrupted: NaN, Infinity and out-of-range values, a truncated file,
        /// garbage, an empty file, bad history indices. For each, what <c>AIMemory.Load</c> hands the next
        /// match (a NaN weight stays NaN through every update and save: the plan choice broken for good).
        /// Edit mode or play; the real file is copied aside first and put back after.</summary>
        public static string MemoryFile()
        {
            string path = AIMemory.FilePath, backup = path + ".trialbak";
            bool had = System.IO.File.Exists(path);
            var sb = new StringBuilder();
            int n = (int)Strategy.Count * StrategySelector.NFEAT;
            var w = new string[n];
            for (int i = 0; i < n; i++) w[i] = i == 3 ? "NaN" : "0.5";
            string weights = "[" + string.Join(",", w) + "]";
            var cases = new (string name, string json)[]
            {
                ("NaN weight, NaN histogram, NaN and huge profile, wins over games",
                 "{\"version\":1,\"doctrine\":" + StarForge.AI.StrategySelector.DoctrineVersion + ",\"games\":5,\"aiWins\":9,\"weights\":" + weights + ",\"styleHistogram\":[NaN,0,0,0,0,0],\"aggression\":NaN,\"expansion\":1e39,\"defensive\":-3}"),
                ("Infinity in the plan times", "{\"version\":1,\"games\":2,\"strategySeconds\":[Infinity,0,0,0,0,0,0,0]}"),
                ("bad history indices", "{\"version\":1,\"games\":3,\"recentPlans\":[99,-3],\"recentOpenings\":[42],\"recentWins\":[7]}"),
                ("truncated", "{\"version\":1,\"games\":"),
                ("garbage", "not json at all"),
                ("empty", ""),
            };
            try
            {
                StarForge.Game.SaveSeal.ForgetSealed("memory");   // raw cases below: read as legacy
                if (had) System.IO.File.Copy(path, backup, true);
                foreach (var c in cases)
                {
                    System.IO.File.WriteAllText(path, c.json);
                    AIMemoryData d;
                    try { d = AIMemory.Load(); } catch (System.Exception e) { sb.AppendLine($"{c.name}: Load threw {e.GetType().Name}"); continue; }
                    bool wFinite = true; foreach (var v in d.weights ?? new float[0]) if (float.IsNaN(v) || float.IsInfinity(v)) wFinite = false;
                    bool hFinite = true; foreach (var v in d.styleHistogram ?? new float[0]) if (float.IsNaN(v) || float.IsInfinity(v)) hFinite = false;
                    bool tFinite = true; foreach (var v in d.strategySeconds ?? new float[0]) if (float.IsNaN(v) || float.IsInfinity(v)) tFinite = false;
                    float[] prof = { d.aggression, d.expansion, d.defensive, d.harass, d.teching };
                    bool pOk = true; foreach (var v in prof) if (float.IsNaN(v) || float.IsInfinity(v) || v < 0f || v > 1f) pOk = false;
                    // What the learner would do with it: a selector built from these weights scores every plan.
                    var sel = new StrategySelector();
                    sel.Init(1000u, d.weights, AIMemory.Trust(d));
                    bool exported = true; foreach (var v in sel.ExportWeights()) if (float.IsNaN(v) || float.IsInfinity(v)) exported = false;
                    sb.AppendLine($"{c.name}: games {d.games}, wins {d.aiWins}; weights {d.weights?.Length ?? -1} {(wFinite ? "finite" : "NOT FINITE")}, histogram {(hFinite ? "finite" : "NOT FINITE")}, " +
                                  $"plan times {(tFinite ? "finite" : "NOT FINITE")}, profile {(pOk ? "in 0-1" : "OUT OF RANGE")}; the selector's weights {(exported ? "finite" : "NOT FINITE")}");
                }
            }
            finally
            {
                if (had) { System.IO.File.Copy(backup, path, true); StarForge.Game.SaveSeal.Reconcile("memory", System.IO.File.ReadAllText(path)); } else if (System.IO.File.Exists(path)) System.IO.File.Delete(path);
                if (System.IO.File.Exists(backup)) System.IO.File.Delete(backup);
            }
            sb.AppendLine($"real memory file {(had ? "put back" : "absent before, removed")}");
            return sb.ToString();
        }

        /// <summary>Map generation over many random seeds (every match draws a new one): per seed the
        /// generator's own report (places no unit reaches, corridors carved, its limit of four used up,
        /// expansions) and, on the baked NavMesh, a ground path from base A to base B and from a base to
        /// every ore seam. A seed failing any of these is a match a player could get that cannot be won,
        /// or an ore field nobody can mine. One seed a frame; the scene is reloaded at the end.</summary>
        public static string MapSweep() { MapSweepTrial.Count = 200; MapSweepTrial.Last = null; return Stage<MapSweepTrial>("MapSweep"); }
        /// <summary>The same on the field for three bases, and for four (backlog 32).</summary>
        public static string MapSweepThree() => On(MapLayout.Three, MapSweep);
        public static string MapSweepFour() => On(MapLayout.Four, MapSweep);
        public static string MapSweepCoverThree() => On(MapLayout.Three, MapSweepCover);
        public static string MapSweepCoverFour() => On(MapLayout.Four, MapSweepCover);
        static string On(MapLayout layout, System.Func<string> sweep)
        {
            MapSweepTrial.On = layout;
            var s = sweep();
            if (!s.StartsWith("staging")) MapSweepTrial.On = null;
            return s;
        }
        public static string MapSweepReport() => MapSweepTrial.Last ?? Report<MapSweepTrial>();
        /// <summary>The same 200 seeds with the new combat's walls on each (phase 5): placed, the NavMesh rebuilt,
        /// the cut ways reopened, then the same checks. Target: as without, and no wall a unit walks through.</summary>
        public static string MapSweepCover()
        {
            MapSweepTrial.Cover = true;
            var s = MapSweep();
            if (!s.StartsWith("staging")) MapSweepTrial.Cover = false;
            return s;
        }

        /// <summary>A map mined out: a spectated AI-vs-AI match, every ore node depleted at 300 s, then up to
        /// 480 s: each side's ore at the depletion and a minute later, waves each side started after it, and
        /// how the match ended (two sides with idle Diggers and armies under their thresholds stood to the
        /// cap). From the title screen (restart play first).</summary>
        public static string MinedOutStall() => Stage<MinedOutStallTrial>("MinedOutStall");
        public static string MinedOutStallReport() => Report<MinedOutStallTrial>();

        /// <summary>The next evaluation run plays the AI at Recruit / Veteran (every run had been at
        /// Commander, the level with the most actions a minute; players meet the others). Then start
        /// Evaluate AI from the menu; the runner puts Commander back when the run ends.</summary>
        public static string EvalAtRecruit() { StarForge.Game.AIEvalRunner.EvalDifficulty = AIDifficulty.Recruit; return "next evaluation at Recruit"; }
        public static string EvalAtVeteran() { StarForge.Game.AIEvalRunner.EvalDifficulty = AIDifficulty.Veteran; return "next evaluation at Veteran"; }

        /// <summary>The next evaluation leaves the display on (Undrawn's A/B); a step before `eval`, cleared at play stop.</summary>
        public static string EvalDrawn() { StarForge.Game.Undrawn.Keep = true; return "next evaluation with the display on"; }

        /// <summary>When a unit gives way to an enemy in reach (GiveWayTrial): old rule and current.</summary>
        public static string GiveWay() => Stage<GiveWayTrial>("GiveWay");
        public static string GiveWayReport() => Report<GiveWayTrial>();
        /// <summary>GiveWay's scenes of a tower and a bay gun on a wall, and of a tank behind a rise, alone (~2.5 min):
        /// the wall kept whoever shoots, as before, and the rule as it is.</summary>
        public static string GiveWayTower()
        {
            foreach (var t in Object.FindObjectsByType<GiveWayTrial>(FindObjectsSortMode.None)) Object.DestroyImmediate(t.gameObject);
            return Stage<GiveWayTowerTrial>("GiveWayTower");
        }
        public static string GiveWayTowerReport() => Report<GiveWayTowerTrial>();
        /// <summary>A rifleman on Hold firing at a Garrison's wall, and an enemy rifleman opens up on him from 14 and from
        /// 25 m over level ground, where a man lying down has his line too: three fields each, with the wall kept and as
        /// the rules are. How long from his first clear shot to being on him (0.6 s) and to his first round (2 s). Then what it
        /// may not cost, rounds fired against the wall kept: his wall blocked and another open, eight in two ranks with a
        /// man before them, a man stepping out from behind the wall. Five verdict lines, ~4 min.</summary>
        public static string GiveWayRifle() => Stage<GiveWayRifleTrial>("GiveWayRifle");
        public static string GiveWayRifleReport() => Report<GiveWayRifleTrial>();
        /// <summary>How often a tower or bay gun of a real match stands on a vehicle the ground hides from its gun, and a
        /// standing rifle on a wall with an armed enemy in his clear shot: a spectated AI-against-AI match of up to
        /// 1200 s, looked at every half second, nothing changed. From the title screen; hold a map first.</summary>
        public static string TowerLines() => Stage<TowerLinesTrial>("TowerLines");
        public static string TowerLinesReport() => Report<TowerLinesTrial>();

        /// <summary>The AI's eye: ten Troopers of team 0 parked in a clump in sight of a holding
        /// rifleman of team 1, and how many its Perception remembers there (one memory per
        /// sighting; it used to fold a clump into one or two); then, in sight of another, an
        /// enemy Mech Bay site and the same bay finished, and what each adds to the threat
        /// channel of its influence map (a site has no gun; a finished bay's gun counts).</summary>
        public static string Sight() => Stage<SightTrial>("Sight");
        public static string SightReport() => Report<SightTrial>();

        /// <summary>The Full evaluation's five games against one opponent (its seeds), on the
        /// current targeting rule; the OldRule twins play them with Unit.StickyTargets on for
        /// the whole run (set as play starts, cleared as it ends), for an A/B of the rule in
        /// real matches. Call out of play mode; read the [AIEval] lines when it stops.</summary>
        public static string EvalMacro() => EvalOne(ScriptedOpponent.Kind.Macro, false);
        public static string EvalMacroOldRule() => EvalOne(ScriptedOpponent.Kind.Macro, true);
        /// <summary>The fifth Macro game alone (seed 1148), where the current rule lost twice: one game a call.</summary>
        public static string EvalMacroGame5() => EvalOne(ScriptedOpponent.Kind.Macro, false, 4, 1);
        public static string EvalMacroGame5OldRule() => EvalOne(ScriptedOpponent.Kind.Macro, true, 4, 1);

        static string EvalOne(ScriptedOpponent.Kind kind, bool oldRule, int first = 0, int games = 5)
        {
            if (EditorApplication.isPlaying) return "stop play first";
            PlayerPrefs.SetInt(AIEvalRunner.PrefOnly, (int)kind);
            PlayerPrefs.SetInt(AIEvalRunner.PrefFirst, first);
            EditorApplication.playModeStateChanged -= StickyForEval;
            if (oldRule) EditorApplication.playModeStateChanged += StickyForEval;
            string refused = AIEvalMenu.Run(games, 900f);
            if (refused != null) { EditorApplication.playModeStateChanged -= StickyForEval; return refused; }
            return $"evaluating {kind} games {first + 1}-{first + games} with the {(oldRule ? "old" : "current")} targeting rule";
        }

        static void StickyForEval(PlayModeStateChange s)
        {
            if (s == PlayModeStateChange.EnteredPlayMode) Unit.StickyTargets = true;
            else if (s == PlayModeStateChange.ExitingPlayMode)
            {
                Unit.StickyTargets = false;
                EditorApplication.playModeStateChanged -= StickyForEval;
            }
        }

        /// <summary>The statics the trials here change, as they stand now (in or out of play):
        /// all should read off once no trial runs, however the last one ended.</summary>
        public static string Statics() =>
            $"Commander.Suspended={Commander.Suspended} Unit.StickyTargets={Unit.StickyTargets || Unit.KeepsToWalls}{(Unit.KeepsToWalls ? " (KeepsToWalls)" : "")} timeScale={Time.timeScale:0.##} " +
            $"captureDeltaTime={Time.captureDeltaTime:0.####} AIEvalRunner.HoldUnpinned={AIEvalRunner.HoldUnpinned} Undrawn.Keep={StarForge.Game.Undrawn.Keep} GameWorld.Repeatable={GameWorld.Repeatable} Season.TestOreScale={StarForge.Game.Season.TestOreScale} " +
            $"trials running {Object.FindObjectsByType<BugTrial>().Length} playing={EditorApplication.isPlaying}; " +
            $"match settings: {AgentInbox.HeldSettings()}; night force={StarForge.World.NightRules.Force} darkening at={StarForge.World.NightRules.ForceDarkeningAt:0.#}; " +
            $"noMechs={MatchSettings.noMechs} campaign waiting={StarForge.Campaign.Campaign.Waiting} in match={StarForge.Campaign.Campaign.InMatch} test folder={StarForge.Campaign.CampaignStore.TestFolder != null}";

        /// <summary>The game speed survives a pause: x2, pause, resume.</summary>
        public static string PauseSpeed()
        {
            if (!EditorApplication.isPlaying) return "not playing";
            var boot = GameBootstrap.Instance;
            if (boot == null || boot.State != MatchState.Playing) return "no match playing";
            float was = boot.Speed, scale = Time.timeScale;
            boot.SetSpeed(2f);
            boot.TogglePause();
            float paused = Time.timeScale;
            boot.TogglePause();
            float resumed = Time.timeScale;
            boot.SetSpeed(was);
            Time.timeScale = scale;   // a trial's 3x, or an evaluation's 8x, as it was
            return $"x2, paused {paused:0.##}, resumed {resumed:0.##} (want 0 and 2); back to x{Time.timeScale:0.##}";
        }

        /// <summary>The command card for Diggers with a finished Mech Bay, the bay alone,
        /// and a Digger ordered from the minimap and the card while the game is paused.</summary>
        public static string Cards()
        {
            if (!EditorApplication.isPlaying) return "not playing";
            var boot = GameBootstrap.Instance;
            var world = GameWorld.Instance;
            var pc = Object.FindAnyObjectByType<PlayerController>();
            if (boot == null || world == null || pc == null || boot.State != MatchState.Playing) return "no match playing";
            Unit digger = null;
            foreach (var u in world.units)
                if (Unit.Live(u) && u.team == pc.team && u.Type == UnitType.Worker) { digger = u; break; }
            if (digger == null) return "no Digger";
            var home = world.Map.StartPos(pc.team);
            Vector2 spot = home;
            bool found = false;
            for (int i = 0; i < 48 && !found; i++)
            {
                float a = i * 0.7f, r = 14f + i * 0.5f;
                spot = home + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * r;
                found = world.CanPlace(UnitType.MechBay, spot);
            }
            if (!found) return "no room for a bay";
            var bay = world.Spawn(UnitType.MechBay, pc.team, spot, true);
            var cards = new List<CardAction>();
            var sb = new StringBuilder();
            try
            {
                pc.Selection.Clear(); pc.Selection.Add(digger); pc.Selection.Add(bay);
                pc.BuildCard(cards);
                sb.AppendLine($"Digger + bay: {cards.Count} cards (12 slots): {Kinds(cards)}");
                pc.Selection.Clear(); pc.Selection.Add(bay);
                pc.BuildCard(cards);
                sb.AppendLine($"bay alone: {cards.Count} cards: {Kinds(cards)}");

                pc.Selection.Clear(); pc.Selection.Add(digger);
                var before = digger.order;
                var beforePos = digger.orderPos;
                boot.TogglePause();
                pc.MinimapCommand(digger.pos + new Vector2(20f, 0f));
                pc.Execute(new CardAction { kind = CardKind.Stop });
                bool changed = digger.order != before || digger.orderPos != beforePos;
                boot.TogglePause();
                sb.AppendLine($"paused: minimap move and Stop {(changed ? "CHANGED the Digger's order" : "were ignored")} ({before} kept)");
            }
            finally
            {
                if (boot.State == MatchState.Paused) boot.TogglePause();
                pc.Selection.Clear();
                bay.BeginDeath();
            }
            return sb.ToString();
        }

        /// <summary>A preset picked on the title screen changes the grass there and then:
        /// the instances grown under each preset, then the player's own put back.</summary>
        public static string Quality()
        {
            if (!EditorApplication.isPlaying) return "not playing";
            var scatter = Object.FindAnyObjectByType<GroundScatter>();
            if (scatter == null) return "no GroundScatter";
            var was = QualityController.Current;
            var sb = new StringBuilder();
            try
            {
                foreach (var q in new[] { SFQuality.High, SFQuality.Balanced, SFQuality.Battery })
                {
                    QualityController.Current = q;
                    sb.Append($"{q} {scatter.InstanceCount} instances (density {scatter.density:0.##}); ");
                }
            }
            finally { QualityController.Current = was; }
            sb.Append($"back to {was}: {scatter.InstanceCount}");
            return sb.ToString();
        }

        static string Kinds(List<CardAction> cards)
        {
            var parts = new List<string>();
            foreach (var c in cards) parts.Add(c.kind == CardKind.Build || c.kind == CardKind.Train ? $"{c.kind} {c.type}" : c.kind == CardKind.MechUpgrade ? $"{c.upgrade}" : c.kind.ToString());
            return string.Join(", ", parts);
        }

        static string Stage<T>(string name) where T : BugTrial
        {
            if (!EditorApplication.isPlaying) return "not playing";
            var old = Object.FindAnyObjectByType<T>();
            if (old != null) Object.Destroy(old.gameObject);
            new GameObject(name + "Trial").AddComponent<T>();
            return $"staging; call {name}Report in about a minute";
        }

        static string Report<T>() where T : BugTrial
        {
            var r = Object.FindAnyObjectByType<T>();
            return r == null ? "no trial running" : r.report;
        }
    }

    /// <summary>F10's probe (BugTrials.ThinkClock).</summary>
    public sealed class ThinkClockTrial : BugTrial
    {
        float restoreSpeed = -1f;

        IEnumerator Start()
        {
            yield return EnsureMatch();
            var boot = GameBootstrap.Instance;
            if (!Ready || boot == null || boot.AI == null) { report = "no match against the AI running"; yield break; }
            report = "running";
            var ai = boot.AI;
            restoreSpeed = boot.Speed;
            var sb = new StringBuilder();
            foreach (float speed in new[] { 8f, 1f })
            {
                // As the evaluation runner sets it: SetSpeed clamps to the player's 0.5-3x.
                Time.timeScale = speed;
                yield return null;
                yield return null;
                float t0 = world.time, s0 = ai.Dbg.thinkSeconds, span = speed > 1f ? 30f : 15f;
                int n0 = ai.Dbg.thinks, frames = 0;
                while (world.time - t0 < span && world.winner < 0) { frames++; yield return null; }
                float el = world.time - t0;
                if (el <= 0f) { sb.AppendLine($"  {speed:0}x: no match time passed"); continue; }
                sb.AppendLine($"  {Time.timeScale:0}x: {el:0.0} s of match in {frames} frames (a step of {el / Mathf.Max(1, frames):0.000} s): " +
                    $"Think told {(ai.Dbg.thinkSeconds - s0) / el:0.000} s a second, {(ai.Dbg.thinks - n0) / el:0.00} thinks a second");
            }
            boot.SetSpeed(restoreSpeed);
            restoreSpeed = -1f;
            report = $"ThinkClock, level {MatchSettings.difficulty}, Commander.Suspended {Commander.Suspended} (target with the timers' " +
                "overshoot kept: Think told 1.00 s a second at both speeds; before 0.83 at a 0.1 s step)\n" + sb;
        }

        protected override void OnDestroy()
        {
            base.OnDestroy();
            var boot = GameBootstrap.Instance;
            if (restoreSpeed > 0f && boot != null) boot.SetSpeed(restoreSpeed);
        }
    }

    [NoAutoStaticsCleanup]
    public abstract class BugTrial : MonoBehaviour
    {
        string reportText = "staging";
        /// <summary>Why a Wait could not run its span: the report then says so first, so editor.sh wait exits 1
        /// instead of reading a cut-short run as done.</summary>
        protected string incomplete;
        public string report
        {
            get => incomplete == null ? reportText : $"INCOMPLETE ({incomplete}): {reportText}";
            set => reportText = value;
        }

        protected GameWorld world;
        protected MapInfo map;

        static int holds;
        /// <summary>A BugTrial or MoraleTrial holds Commander.Suspended now (other trials leave it alone).</summary>
        public static bool Holding => holds > 0;
        static bool savedSuspended;
        static float savedScale = 1f;
        static bool scaleOwned;
        bool holding;
        System.Action<GameEvent> listening;

        /// <summary>Silence the opponent AI and run at 3x until <see cref="ReleaseStatics"/>.</summary>
        protected void HoldStatics()
        {
            if (holding) return;
            holding = true;
            if (holds++ == 0)
            {
                savedSuspended = Commander.Suspended;
                savedScale = Time.timeScale;
                // Not the speed the match's state calls for: someone else set it (an evaluation's
                // 8x, a duel's 6x), and that is what goes back.
                scaleOwned = !Mathf.Approximately(savedScale, StateScale());
            }
            Commander.Suspended = true;
            Time.timeScale = 3f;
        }

        protected void ReleaseStatics()
        {
            if (listening != null && world != null) world.Event -= listening;
            listening = null;
            if (!holding) return;
            holding = false;
            if (--holds > 0) return;
            Commander.Suspended = savedSuspended;
            Unit.StickyTargets = Unit.KeepsToWalls = false;
            TacticalRules.NoMistakes = false; TacticalRules.NoTankTactics = false;
            // The speed the match's own state calls for, not the one saved at the hold: paused or
            // resumed while a trial ran, the saved one froze a running match (0) or ran a paused one.
            Time.timeScale = scaleOwned || GameBootstrap.Instance == null ? savedScale : StateScale();
        }

        /// <summary>What GameBootstrap sets for its state (SetState, and EndMatch's 1 for the end screen).</summary>
        static float StateScale()
        {
            var boot = GameBootstrap.Instance;
            if (boot == null) return Time.timeScale;
            return boot.State == MatchState.Playing ? (boot.Held ? 0f : boot.Speed) : boot.State == MatchState.Paused ? 0f : 1f;
        }

        /// <summary>Listen to the world's events until <see cref="ReleaseStatics"/> (or ListenWhileHeld(null)).</summary>
        protected void ListenWhileHeld(System.Action<GameEvent> handler)
        {
            if (listening != null && world != null) world.Event -= listening;
            listening = handler;
            if (handler != null && world != null) world.Event += handler;
        }

        /// <summary>A subclass with cleanup of its own overrides this and calls base.OnDestroy().</summary>
        protected virtual void OnDestroy()
        {
            ClearSpawned();
            ReleaseStatics();
        }

        [InitializeOnEnterPlayMode]
        static void ClearOnPlay()
        {
            holds = 0;
            Unit.StickyTargets = Unit.KeepsToWalls = false;
            TacticalRules.NoMistakes = false; TacticalRules.NoTankTactics = false;
            UnitView.CutterSpin = UnitView.CutterSpinUsual;
            // A hold count left by a trial cut off mid-run (the morale trials share it since
            // 2026-11-23; with a count of their own, an overlap could put back a Suspended the
            // other had set). No trial runs at play entry, so whatever is left on goes here.
            Commander.Suspended = false;
            // Trials (these, MechTrials, FxLook, GroundLook) start their matches with the AI's memory
            // off and none put it back: the user's next match in the editor ran with no memory, and
            // outside the debug view there is no toggle to see it by. Players cannot turn it off.
            if (!MatchSettings.debugAI) MatchSettings.aiMemory = true;
        }

        protected IEnumerator EnsureMatch()
        {
            var boot = GameBootstrap.Instance;
            world = GameWorld.Instance;
            map = MapInfo.Instance;
            if (boot != null && world != null && !world.running)
            {
                MatchSettings.aiMemory = false;
                MatchSettings.spectate = false;
                boot.StartMatch();
                yield return new WaitForSecondsRealtime(1.5f);
                // A slow start (a busy Editor) reported "no match running" after the fixed wait.
                float until = Time.realtimeSinceStartup + 10f;
                while ((world == null || !world.running) && Time.realtimeSinceStartup < until)
                {
                    yield return null;
                    world = GameWorld.Instance;
                    map = MapInfo.Instance;
                }
            }
        }

        protected bool Ready => world != null && map != null && world.running;

        /// <summary>Wait this much match time. A world replaced by a reload or destroyed, or match time standing
        /// still for 30 s of real time (a slow Editor still counts: only a clock that does not move), ends it and
        /// marks the trial INCOMPLETE: before, the report sat on "staging" for editor.sh wait's whole 540 s.</summary>
        protected IEnumerator Wait(float seconds)
        {
            var w = world;
            float until = w.time + seconds, lastT = w.time, lastReal = Time.realtimeSinceStartup;
            while (true)
            {
                if (w == null || !ReferenceEquals(GameWorld.Instance, w))
                {
                    incomplete = $"the world was replaced during a Wait({seconds:0.#})";
                    yield break;
                }
                if (w.time >= until) yield break;
                if (w.time > lastT) { lastT = w.time; lastReal = Time.realtimeSinceStartup; }
                else if (Time.realtimeSinceStartup - lastReal > 30f)
                {
                    incomplete = $"match time stood still at {w.time:0.0} s for 30 s of a Wait({seconds:0.#})";
                    yield break;
                }
                yield return null;
            }
        }

        /// <summary>Dry, open ground away from both bases, with room for a Sentinel.</summary>
        protected bool FindField(System.Random rng, out Vector2 at, out Vector2 dir)
        {
            at = dir = default;
            for (int tries = 0; tries < 200; tries++)
            {
                var b = new Vector2((float)rng.NextDouble() * world.MapSize, (float)rng.NextDouble() * world.MapSize);
                if (!map.InBounds(b, 40f) || map.WaterDepth(b) > -0.3f) continue;
                if (map.BaseDistance(b) < 60f) continue;
                if (!world.CanPlace(UnitType.Sentinel, b)) continue;
                float a = (float)rng.NextDouble() * Mathf.PI * 2f;
                var d = new Vector2(Mathf.Cos(a), Mathf.Sin(a));
                bool open = true;
                foreach (float r in new[] { -34f, -12f, 4f, 25f })
                    if (!world.Walkable(b + d * r, 1f)) { open = false; break; }
                if (!open || !world.Walkable(b + new Vector2(-d.y, d.x) * 4f, 1f)) continue;
                at = b; dir = d;
                return true;
            }
            return false;
        }

        /// <summary>A tower's or bay gun's muzzle turned onto a point (GameWorld.StructureMuzzle's numbers).</summary>
        protected Vector3 TowerMuzzle(UnitType type, Vector2 from, Vector2 onto)
        {
            Vector2 to = (onto - from).normalized;
            (float up, float forward) = type == UnitType.MechBay ? (GameWorld.MechBayMuzzleHeight, 1.9f) : (1.78f, 1.75f);
            return map.Ground(from) + Vector3.up * up + new Vector3(to.x, 0f, to.y) * forward;
        }

        /// <summary>The longest stretch, in metres, a straight round from there is under the ground before it is within
        /// <paramref name="near"/> of its mark: the only thing that stops a tower's round at a vehicle. The trial's own
        /// walk, not the rule's.</summary>
        protected float UnderGround(Vector3 muzzle, Vector3 aim, float near)
        {
            float len = (aim - muzzle).magnitude, run = 0f, most = 0f;
            const float step = 0.25f;
            Vector3 d = (aim - muzzle) / Mathf.Max(len, 1e-3f);
            for (float x = step; x < len - near; x += step)
            {
                Vector3 p = muzzle + d * x;
                run = p.y <= map.HeightAt(new Vector2(p.x, p.z)) ? run + step : 0f;
                most = Mathf.Max(most, run);
            }
            return most;
        }

        /// <summary>One gun against the attacker, in match time.</summary>
        protected sealed class Gun
        {
            public Unit unit;
            public int atHim, atScout, atWall, blind;
            public float canAt = -1f, onAt = -1f, firedAt = -1f, silent, longestSilent;

            /// <summary>By the test its own rounds are judged by.</summary>
            bool Clear(GameWorld w, Unit him) => unit.def.building ? w.TowerOpen(unit, him) : w.LineOfFire(unit, him);

            public void Look(GameWorld w, Unit him, float dt)
            {
                bool can = Unit.Live(unit) && !Out(him) && w.Sees(unit.team, him) && !unit.Reloading &&
                           (him.pos - unit.pos).magnitude - him.def.radius <= unit.def.range && Clear(w, him);
                if (!can) { silent = 0f; return; }
                if (canAt < 0f) canAt = w.time;
                if (onAt < 0f && unit.target == him) onAt = w.time;
                silent += dt;
                longestSilent = Mathf.Max(longestSilent, silent);
            }

            public void Fired(GameWorld w, Unit him, Unit scout, Unit wall = null)
            {
                if (unit.target == him)
                {
                    atHim++; silent = 0f;
                    // Fired between two looks, if he really had the shot; a round into his cover is none.
                    if (canAt < 0f && Clear(w, him)) canAt = w.time;
                    if (canAt >= 0f && onAt < 0f) onAt = w.time;
                    if (canAt >= 0f && firedAt < 0f) firedAt = w.time;
                }
                else if (scout != null && unit.target == scout) atScout++;
                else if (wall != null && unit.target == wall) atWall++;
                else blind++;
            }

            public bool Prompt => onAt >= 0f && firedAt >= 0f && onAt - canAt <= OnHim && firedAt - canAt <= FirstRound;

            public string Say(string name) => $"{name} {atHim} rounds at him, {atScout} at the scout, {(atWall > 0 ? $"{atWall} at the wall, " : "")}{blind} blind; " +
                (canAt < 0f ? "never had a clear shot" :
                 $"on him {(onAt < 0f ? "never" : $"{onAt - canAt:0.0} s")} and firing {(firedAt < 0f ? "never" : $"{firedAt - canAt:0.0} s")} after its first clear shot, " +
                 $"longest silence with one {longestSilent:0.0} s");
        }

        /// <summary>From its first clear shot at him: on him within OnHim s, firing within FirstRound s.</summary>
        protected const float OnHim = 0.6f, FirstRound = 2f;

        /// <summary>Out of the fight: dead, or struck down (GameWorld.Wounds: hp 1, and nobody aims at him).</summary>
        protected static bool Out(Unit u) => !Unit.Live(u) || u.wounded;

        protected static void Remove(Unit u)
        {
            if (Unit.Live(u)) u.BeginDeath();
        }

        /// <summary>What the trial put on the field: taken off again when it ends, or when it is
        /// cut short (OnDestroy), so a re-staged trial does not find the last one's pieces.</summary>
        protected readonly List<Unit> spawned = new List<Unit>();

        protected Unit Put(UnitType type, int team, Vector2 at, bool complete = true)
        {
            var u = world.Spawn(type, team, at, complete);
            spawned.Add(u);
            return u;
        }

        protected void ClearSpawned()
        {
            foreach (var u in spawned) Remove(u);
            spawned.Clear();
        }
    }

    public sealed class TargetingTrial : BugTrial
    {
        const int Fields = 4;

        IEnumerator Start()
        {
            yield return EnsureMatch();
            if (!Ready) { report = "no match running"; yield break; }
            var sb = new StringBuilder();
            var rng = new System.Random(4711);
            HoldStatics();
            try
            {
                // Between the guns' reach and their sight, from their own numbers: parked at a fixed 25 m he came
                // into reach when the reaches grew (2026-11-20), and the trial tested nothing.
                var td = Defs.Get(UnitType.Sentinel); var hd = Defs.Get(UnitType.Trooper);
                float reach = Mathf.Max(td.range, hd.range) + Defs.Get(UnitType.Skimmer).radius, sight = Mathf.Min(td.sight, hd.sight);
                float scoutAt = (reach + sight) * 0.5f;
                if (sight - reach < 4f) { report = $"NOT JUDGED: no room for a scout between a reach of {reach:0.0} and a sight of {sight:0.0} m"; yield break; }
                sb.AppendLine($"map {map.seed}, scout parked {scoutAt:0.0} m off, reach {td.range:0}/{hd.range:0} m, sight {sight:0} m");

                int judged = 0, good = 0, oldRounds = 0, dropped = 0;
                for (int tries = 0; judged < Fields && tries < 40; tries++)
                {
                    if (!FindField(rng, out var b, out var d)) { sb.AppendLine("no open field found"); break; }
                    if (!map.InBounds(b + d * scoutAt, 4f) || !world.Walkable(b + d * scoutAt, 1f)) continue;
                    var lines = new StringBuilder();
                    bool staged = true, had = true, ok = false;
                    int old = 0;
                    foreach (bool sticky in new[] { true, false })
                    {
                        Unit.StickyTargets = sticky;
                        var tower = new Gun { unit = Put(UnitType.Sentinel, 1, b) };
                        var holder = new Gun { unit = Put(UnitType.Trooper, 1, b + new Vector2(-d.y, d.x) * 4f) };
                        world.CmdHold(new List<Unit> { holder.unit });
                        var scout = Put(UnitType.Skimmer, 0, b + d * scoutAt);
                        world.CmdHold(new List<Unit> { scout });
                        yield return Wait(3f);
                        if (incomplete != null) yield break;
                        staged = tower.unit.target == scout && holder.unit.target == scout;
                        if (!staged) { ClearSpawned(); yield return Wait(2f); break; }

                        var him = Put(UnitType.Trooper, 0, b - d * 34f);
                        world.CmdMove(new List<Unit> { him }, b - d * 12f, false);
                        ListenWhileHeld(e =>
                        {
                            if (e.kind != GameEventKind.Fire) return;
                            if (e.unit == tower.unit) tower.Fired(world, him, scout);
                            else if (e.unit == holder.unit) holder.Fired(world, him, scout);
                        });
                        float t0 = world.time, last = t0, towerHp = tower.unit.hp, outAt = -1f;
                        string how = "";
                        while (world.time - t0 < 20f)
                        {
                            yield return null;
                            if (world == null || !ReferenceEquals(GameWorld.Instance, world)) { incomplete = "the world was replaced"; yield break; }
                            float dt = world.time - last; last = world.time;
                            tower.Look(world, him, dt);
                            holder.Look(world, him, dt);
                            if (outAt < 0f && Out(him)) { outAt = world.time; how = Unit.Live(him) ? "struck down" : "dead"; }
                        }
                        ListenWhileHeld(null);
                        lines.AppendLine($"  {(sticky ? "old rule" : "current ")}: {tower.Say("tower")}");
                        lines.AppendLine($"            {holder.Say("holder")}");
                        lines.AppendLine($"            he: {(outAt >= 0f ? $"{how} after {outAt - t0:0.0} s" + (tower.canAt >= 0f ? $", {outAt - tower.canAt:0.0} s after the tower's first clear shot" : "") : $"{him.posture} at {him.hp:0}/{him.MaxHp:0} hp, {(him.pos - b).magnitude:0} m off")}; " +
                                         $"tower lost {towerHp - tower.unit.hp:0} hp");
                        if (tower.canAt < 0f) had = false;
                        if (sticky) old = tower.atHim;
                        else ok = tower.Prompt;
                        ClearSpawned();
                        yield return Wait(3f);
                        if (incomplete != null) yield break;
                    }
                    // Not both guns on the scout, or never a clear shot at the attacker: says nothing of the rule.
                    if (!staged || !had) { dropped++; if (staged) sb.Append($"field at {b.x:0},{b.y:0} not judged:\n{lines}"); continue; }
                    judged++; oldRounds += old; if (ok) good++;
                    sb.Append($"field {judged} at {b.x:0},{b.y:0}: {(ok ? "ok" : "SLOW")}\n{lines}");
                }
                bool control = judged > 0 && oldRounds == 0;
                sb.AppendLine($"{(judged < Fields ? "NOT JUDGED" : !control ? "VOID (the old rule fired at him too)" : good == judged ? "PASS" : "FAIL")}: " +
                              $"tower on him within {OnHim} s of a clear shot and firing within {FirstRound} s on {good} of {judged} fields; old rule {oldRounds} rounds at him (control: 0); {dropped} fields dropped");
            }
            finally { ReleaseStatics(); if (sb.Length > 0) report = sb.ToString(); }
        }
    }

    public sealed class SightTrial : BugTrial
    {
        IEnumerator Start()
        {
            yield return EnsureMatch();
            if (!Ready) { report = "no match running"; yield break; }
            var ai = GameBootstrap.Instance != null ? GameBootstrap.Instance.AI : null;
            if (ai == null) { report = "no opponent AI"; yield break; }
            var sb = new StringBuilder();
            var rng = new System.Random(9157);
            HoldStatics();
            try
            {
                // A clump: ten riflemen within a few metres, one of theirs 25 m off, on a field where he spots at least five
                // and sees the ground of five (else nothing could be dropped as gone). Spotted (Sees) is what Perception reads;
                // a man on ground in view may still be hidden there.
                Vector2 b = default, d = default;
                Unit eye = null;
                var clump = new List<Unit>();
                int spotted = 0, held = 0, inView = 0, fields = 0;
                float spread = 0f;
                while ((spotted < 5 || inView < 5) && fields < 20 && incomplete == null)
                {
                    if (fields++ > 0) { ClearSpawned(); yield return Wait(1f); }
                    if (!FindField(rng, out b, out d)) break;
                    eye = Put(UnitType.Trooper, 1, b + d * 25f);
                    eye.hp = 100000f;   // ten rifles on him: he must still be looking at the later passes
                    world.CmdHold(new List<Unit> { eye });
                    clump.Clear();
                    for (int i = 0; i < 10; i++)
                    {
                        float a = i * 2.39996f, r = 1.1f * Mathf.Sqrt(i + 0.5f);
                        clump.Add(Put(UnitType.Trooper, 0, b + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * r));
                    }
                    world.CmdHold(clump);
                    yield return Wait(1f);
                    ai.Perception.Update(0.1f);
                    spotted = Spotted(clump);
                    held = TroopersNear(ai, b);
                    inView = 0; spread = 0f;
                    foreach (var u in clump)
                    {
                        if (world.Visible(1, u.pos)) inView++;
                        spread = Mathf.Max(spread, (u.pos - b).magnitude);
                    }
                }
                sb.AppendLine($"clump (field {fields}): 10 Troopers within {spread:0.0} m of its middle, {spotted} spotted by team 1 " +
                              $"({inView} on ground in its view); Perception remembers {held} there");
                // A few passes more: nothing dropped as "looked, and it is gone".
                for (int k = 0; k < 5; k++) { yield return Wait(0.3f); ai.Perception.Update(0.3f); }
                int spotted5 = Spotted(clump), held5 = TroopersNear(ai, b);
                sb.AppendLine($"  five passes later: {spotted5} spotted, {held5} remembered, the spotter {(eye == null || Out(eye) ? "down" : "up")}");
                sb.AppendLine($"{(spotted < 5 || inView < 5 || eye == null || Out(eye) ? "NOT JUDGED" : held == spotted && held5 >= spotted5 && held5 <= 10 ? "PASS" : "FAIL")}: " +
                              "every spotted man remembered as one, and still so five passes later");
                ClearSpawned();
                yield return Wait(2f);

                // A Mech Bay 28 m from one of theirs: in its sight, out of the gun's 24 m, clear of what is remembered of the clump.
                Vector2 c = default, e = default;
                Unit bay = null;
                float bare = 0f;
                fields = 0;
                while ((bay == null || bare > 0.05f || !world.Sees(1, bay)) && fields < 20 && incomplete == null)
                {
                    if (fields++ > 0) { ClearSpawned(); bay = null; yield return Wait(1f); }
                    if (!FindField(rng, out c, out e)) break;
                    var eye2 = Put(UnitType.Trooper, 1, c + e * 28f);
                    world.CmdHold(new List<Unit> { eye2 });
                    yield return Wait(1f);
                    bare = ThreatAt(ai, c);
                    bay = Put(UnitType.MechBay, 0, c, false);
                    yield return Wait(1f);
                }
                if (bay == null || bare > 0.05f || !world.Sees(1, bay)) sb.AppendLine("NOT JUDGED: no quiet field where the bay was seen");
                else
                {
                    float atSite = ThreatAt(ai, c);
                    string siteSeen = BayMemory(ai, c);
                    // Finished in place (not through CompleteConstruction: that would start team 0's drop).
                    bay.buildProgress = 1f;
                    bay.hp = bay.MaxHp;
                    yield return Wait(1f);
                    float atBay = ThreatAt(ai, c);
                    string baySeen = BayMemory(ai, c);
                    sb.AppendLine($"threat channel at the bay's spot (field {fields}): nothing there {bare:0.00}, a site {atSite:0.00} ({siteSeen}), " +
                                  $"the finished bay {atBay:0.00} ({baySeen})");
                    sb.AppendLine($"{(atSite < 0.05f && atBay > 3f && siteSeen == "remembered as a site" && baySeen == "remembered finished" ? "PASS" : "FAIL")}: " +
                                  "a site is no threat, the finished bay about 4");
                }
            }
            finally
            {
                ClearSpawned();
                ReleaseStatics();
            }
            report = sb.ToString();
        }

        /// <summary>The men of the clump still in the fight whom team 1 knows of: whom Perception takes in.</summary>
        int Spotted(List<Unit> men)
        {
            int n = 0;
            foreach (var u in men) if (!Out(u) && world.Sees(1, u)) n++;
            return n;
        }

        static int TroopersNear(Commander ai, Vector2 at)
        {
            int n = 0;
            foreach (var r in ai.Perception.Enemies)
                if (r.type == UnitType.Trooper && (r.pos - at).magnitude < 8f) n++;
            return n;
        }

        float ThreatAt(Commander ai, Vector2 at)
        {
            ai.Perception.Update(0.1f);
            ai.Influence.Build(ai.Perception, world, 1);
            // The GPU backend answers a frame or two late (asynchronous readback): work this
            // field out now, from the same list Build put together, which is what is under test.
            ai.Influence.ComputeCPU();
            return ai.Influence.Sample(1, at);
        }

        static string BayMemory(Commander ai, Vector2 at)
        {
            foreach (var r in ai.Perception.Enemies)
                if (r.type == UnitType.MechBay && (r.pos - at).magnitude < 3f) return r.unfinished ? "remembered as a site" : "remembered finished";
            return "not remembered";
        }
    }

    /// <summary>When a unit gives way to an enemy in reach, each with the old rule
    /// (StickyTargets) and the current one: an attack-move on a Sentinel standing beside a
    /// Foundry (it should not trade the tower for the wall), a tower locked on a scout with
    /// an enemy Garrison whose edge is in its reach but whose middle is not, and a squad whose
    /// attack target dies, the next thing it sees a Skimmer making off and a rifleman in reach
    /// behind it.</summary>
    public sealed class GiveWayTowerTrial : GiveWayTrial { protected override bool TowerOnly => true; }

    public class GiveWayTrial : BugTrial
    {
        protected virtual bool TowerOnly => false;

        /// <summary>Out of the tower's reach, inside its sight (at 25 m, in reach since 2026-11-20, it was shot).</summary>
        static float ScoutAt(Unit tower) =>
            (tower.def.range + Defs.Get(UnitType.Skimmer).radius + tower.def.sight) * 0.5f;

        Unit tower, scout;
        Vector2 at, dir;

        /// <summary>A tower with a scout parked out of its reach that it has taken as its target, on the first
        /// field from this seed on where it does. None: tower is null.</summary>
        IEnumerator StageLocked(int seed)
        {
            for (int k = 0; k < 40 && incomplete == null; k++)
            {
                tower = null;
                if (!FindField(new System.Random(seed + 1000 * k), out at, out dir)) continue;
                tower = Put(UnitType.Sentinel, 1, at);
                Vector2 park = at + dir * ScoutAt(tower);
                if (map.InBounds(park, 4f) && world.Walkable(park, 1f))
                {
                    scout = Put(UnitType.Skimmer, 0, park);
                    world.CmdHold(new List<Unit> { scout });
                    yield return Wait(3f);
                    if (tower.target == scout) yield break;
                }
                ClearSpawned();
                yield return Wait(1f);
            }
            tower = null;
        }

        /// <summary>The first field from this seed on where a man 14 m off (nearer than he lies down at) stands in a tower's clear shot.</summary>
        IEnumerator OpenGround(int seed, UnitType type = UnitType.Sentinel)
        {
            for (int k = 0; k < 40 && incomplete == null; k++)
            {
                if (!FindField(new System.Random(seed + 1000 * k), out at, out dir) || !world.CanPlace(type, at) || !world.CanPlace(UnitType.Garrison, at + new Vector2(-dir.y, dir.x) * 19f)) continue;
                var gun = Put(type, 1, at);
                var man = Put(UnitType.Trooper, 0, at - dir * 14f);
                world.CmdHold(new List<Unit> { man });
                yield return Wait(0.3f);
                fieldFound = incomplete == null && world.TowerOpen(gun, man);
                ClearSpawned();
                yield return Wait(0.5f);
                if (fieldFound) yield break;
            }
            fieldFound = false;
        }
        bool fieldFound;

        /// <summary>A Sentinel, then a Mech Bay, on an enemy Garrison's wall, and a rifleman 14 m off opens up on it. Then a
        /// rifleman hidden behind the wall it shoots at, seen by others: its rounds go on into the wall, not into his
        /// cover. Each on one field twice: the wall kept whoever shoots (KeepsToWalls, the control), then the rule.</summary>
        IEnumerator StandGround(StringBuilder sb)
        {
            const int Pairs = 3;
            int judged = 0, good = 0, control = 0, dropped = 0;
            bool every = true;
            foreach (var type in new[] { UnitType.Sentinel, UnitType.MechBay })
            {
                // A field counts when under both rules the gun was on the wall first and then had a clear shot at him.
                int pairs = 0;
                for (int rep = 0; rep < 10 && pairs < Pairs; rep++)
                {
                    yield return OpenGround(3142 + rep, type);
                    if (incomplete != null) yield break;
                    if (!fieldFound) { dropped++; continue; }
                    bool whole = true, keptOnWall = false, prompt = false;
                    var lines = new StringBuilder();
                    foreach (bool keep in new[] { true, false })
                    {
                        Unit.KeepsToWalls = keep;
                        var u = Put(type, 1, at);
                        var wall = Put(UnitType.Garrison, 0, at + new Vector2(-dir.y, dir.x) * 19f);
                        float t0 = world.time;
                        while (u.target != wall && incomplete == null && world.time - t0 < 4f) yield return Wait(0.1f);
                        yield return Wait(1f);
                        if (incomplete != null) yield break;
                        if (u.target != wall) { whole = false; ClearSpawned(); yield return Wait(1f); break; }
                        var gun = new Gun { unit = u };
                        var rifle = Put(UnitType.Trooper, 0, at - dir * 14f);
                        world.CmdHold(new List<Unit> { rifle });
                        ListenWhileHeld(e => { if (e.kind == GameEventKind.Fire && e.unit == u) gun.Fired(world, rifle, null, wall); });
                        float last = t0 = world.time, hp = u.hp, outAt = -1f;
                        while (world.time - t0 < 8f)
                        {
                            yield return null;
                            if (world == null || !ReferenceEquals(GameWorld.Instance, world)) { incomplete = "the world was replaced"; yield break; }
                            gun.Look(world, rifle, world.time - last);
                            last = world.time;
                            if (outAt < 0f && Out(rifle)) outAt = last - t0;
                        }
                        ListenWhileHeld(null);
                        lines.AppendLine($"{(keep ? "wall kept" : "current  ")}: a {u.def.displayName} on a wall, then a rifleman (at {at.x:0},{at.y:0}): {gun.Say("it fired")}; " +
                                      $"he {(outAt >= 0f ? $"out after {outAt:0.0} s" : "standing")}, it lost {hp - u.hp:0} hp");
                        if (gun.canAt < 0f) whole = false;
                        if (keep) keptOnWall = !gun.Prompt; else prompt = gun.Prompt;
                        ClearSpawned();
                        yield return Wait(1.5f);
                        if (!whole) break;
                    }
                    if (incomplete != null) yield break;
                    if (!whole) { dropped++; continue; }
                    pairs++; judged++;
                    if (keptOnWall) control++;
                    if (prompt) good++;
                    sb.Append(lines);
                }
                if (pairs < Pairs) { every = false; sb.AppendLine($"a {Defs.Get(type).displayName} on a wall: only {pairs} of {Pairs} fields valid"); }
            }

            int before = 0, now = 0, stoppedNow = 0;
            bool staged = false;
            yield return OpenGround(3144);
            if (incomplete != null) yield break;
            if (!fieldFound) sb.AppendLine("a rifleman behind the wall: NOT JUDGED: no field");
            else foreach (bool keep in new[] { true, false })
            {
                Unit.KeepsToWalls = keep;
                var gun = new Gun { unit = Put(UnitType.Sentinel, 1, at) };
                float r = Defs.Get(UnitType.Garrison).radius;
                var wall = Put(UnitType.Garrison, 0, at - dir * (r + 5f));
                Vector2 behind = at - dir * (2f * r + 7f);
                Put(UnitType.Garrison, 1, behind + new Vector2(-dir.y, dir.x) * 16f);   // the eye that sees him
                var hidden = Put(UnitType.Trooper, 0, behind);
                hidden.hp = 400f;
                world.CmdHold(new List<Unit> { hidden });
                ListenWhileHeld(e => { if (e.kind == GameEventKind.Fire && e.unit == gun.unit) gun.Fired(world, hidden, null, wall); });
                int stopped0 = world.RoundsStoppedByCover, frames = 0, seen = 0, open = 0;
                float t0 = world.time, wallHp = wall.hp;
                while (world.time - t0 < 12f)
                {
                    yield return null;
                    if (world == null || !ReferenceEquals(GameWorld.Instance, world)) { incomplete = "the world was replaced"; yield break; }
                    frames++;
                    if (world.Sees(1, hidden)) seen++;
                    if (world.TowerOpen(gun.unit, hidden)) open++;
                }
                ListenWhileHeld(null);
                int stopped = world.RoundsStoppedByCover - stopped0, useful = gun.atWall + gun.atHim - stopped;
                bool ok = seen > 0.5f * frames && open < 0.25f * frames;
                if (keep) { before = useful; staged = ok && before >= 8; } else { now = useful; stoppedNow = stopped; staged &= ok; }
                sb.AppendLine($"{(keep ? "wall kept" : "current  ")}: a Sentinel, a rifleman behind the wall it shoots at (seen {100f * seen / Mathf.Max(1, frames):0}% of the time, open to it {100f * open / Mathf.Max(1, frames):0}%): " +
                              $"{useful} rounds at the wall or him in the open, {stopped} into his cover; the wall lost {wallHp - wall.hp:0} hp");
                ClearSpawned();
                yield return Wait(1.5f);
            }
            Unit.KeepsToWalls = false;
            bool pass = good == judged && stoppedNow <= 2 && now >= 0.8f * before;
            sb.AppendLine($"{(!every || control < judged || !staged ? "NOT JUDGED" : pass ? "PASS" : "FAIL")}: " +
                          $"on the rifleman within {OnHim} s of a clear shot and firing within {FirstRound} s {good} of {judged}; with the wall kept {judged - control} of {judged} (control: 0), {dropped} fields dropped; " +
                          $"him behind the wall: {now} useful rounds against {before}, {stoppedNow} into his cover");
        }

        /// <summary>Room for a tower, a tank in its reach with this much ground in the line between, a Garrison's wall in
        /// its clear shot, and a place an eye sees the tank from.</summary>
        bool FindRise(System.Random rng, out Vector2 tankAt, out Vector2 wallAt, out Vector2 eyeAt, out float under)
        {
            const float Solid = 6f;   // a round moves 3.5 m a step at 40 fps, and is looked at only where a step ends
            tankAt = wallAt = eyeAt = default;
            under = 0f;
            float tankR = Defs.Get(UnitType.Mauler).radius;
            Vector2 Off(float a, float r) => new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * r;
            for (int tries = 0; tries < 6000; tries++)
            {
                var b = new Vector2((float)rng.NextDouble() * world.MapSize, (float)rng.NextDouble() * world.MapSize);
                float a0 = (float)rng.NextDouble() * Mathf.PI * 2f, r = 18f + 12f * (float)rng.NextDouble();
                if (!map.InBounds(b, 40f) || map.WaterDepth(b) > -0.3f || map.BaseDistance(b) < 60f) continue;
                var c = b + Off(a0, r);
                if (map.WaterDepth(c) > -0.3f || !world.Walkable(c, 1f)) continue;
                under = UnderGround(TowerMuzzle(UnitType.Sentinel, b, c), map.Ground(c) + Vector3.up * tankR * 0.6f, tankR + 0.7f);
                if (under < Solid || !world.CanPlace(UnitType.Sentinel, b)) continue;
                bool wall = false, eye = false;
                for (int k = 0; k < 10 && !wall; k++)
                {
                    wallAt = b + Off(a0 + 1.4f + k * 0.35f, 19f);
                    wall = map.InBounds(wallAt, 6f) && world.CanPlace(UnitType.Garrison, wallAt) &&
                           UnderGround(TowerMuzzle(UnitType.Sentinel, b, wallAt), map.Ground(wallAt) + Vector3.up * 2f, 5f) <= 0f;
                }
                for (int k = 0; k < 16 && wall && !eye; k++)
                {
                    eyeAt = c + Off(a0 + k * 0.39f, 15f);
                    eye = map.InBounds(eyeAt, 6f) && (eyeAt - b).magnitude > 12f && (eyeAt - wallAt).magnitude > 12f &&
                          world.CanPlace(UnitType.Garrison, eyeAt) && world.Sight.Clear(map.Ground(eyeAt) + Vector3.up * 3f, map.Ground(c) + Vector3.up * 1.2f, 5f);
                }
                if (!eye) continue;
                at = b; tankAt = c;
                return true;
            }
            return false;
        }

        /// <summary>A Sentinel on a Garrison's wall, and a tank comes up behind a rise, seen by others. A round that strikes
        /// the ground on its way still hurts what it was fired at (UpdateProjectiles, as in the C++ game), so the tower
        /// may leave the wall for it: each round must do its damage, to the wall or to the tank. Should the ground ever
        /// stop them, this fails, and TowerOpen must ask about the ground for more than soldiers. With the wall kept,
        /// then as the rules are, at a player's step (40 fps): at the trials' 3x a round steps over a crest.</summary>
        IEnumerator BehindRise(StringBuilder sb)
        {
            const int Fields = 3;
            var rng = new System.Random(2723);
            int judged = 0, dropped = 0;
            int[] rounds = new int[2], useful = new int[2], atTank = new int[2];
            Time.timeScale = 1f;
            Time.captureDeltaTime = 1f / 40f;
            for (int tries = 0; tries < 12 && judged < Fields; tries++)
            {
                if (!FindRise(rng, out var tankAt, out var wallAt, out var eyeAt, out float under)) { sb.AppendLine("a tank behind a rise: no more fields"); break; }
                var lines = new StringBuilder();
                bool valid = true;
                int[] onWall = new int[2], onTank = new int[2], did = new int[2];
                for (int k = 0; k < 2 && valid; k++)
                {
                    Unit.KeepsToWalls = k == 0;
                    var gun = Put(UnitType.Sentinel, 1, at);
                    gun.hp = 1e6f;
                    var eye = Put(UnitType.Garrison, 1, eyeAt);
                    eye.hp = 1e6f;
                    var wall = Put(UnitType.Garrison, 0, wallAt);
                    yield return Wait(2f);
                    if (incomplete != null) yield break;
                    bool ready = gun.target == wall;
                    var tank = Put(UnitType.Mauler, 0, tankAt);
                    tank.hp = 1e6f;
                    world.CmdHold(new List<Unit> { tank });
                    int frames = 0, seen = 0, hidden = 0, side = k;
                    float left = -1f, t0 = world.time, wallHp = wall.hp, tankHp = tank.hp;
                    ListenWhileHeld(e =>
                    {
                        if (e.kind != GameEventKind.Fire || e.unit != gun) return;
                        if (gun.target == tank) onTank[side]++; else if (gun.target == wall) onWall[side]++;
                    });
                    while (ready && world.time - t0 < 8f)
                    {
                        yield return null;
                        if (world == null || !ReferenceEquals(GameWorld.Instance, world)) { incomplete = "the world was replaced"; yield break; }
                        frames++;
                        if (world.Sees(1, tank)) seen++;
                        if (UnderGround(TowerMuzzle(gun.Type, gun.pos, tank.pos), GameWorld.AimPoint(tank), tank.def.radius + 0.7f) >= 3.5f) hidden++;
                        if (left < 0f && gun.target == tank) left = world.time - t0;
                    }
                    ListenWhileHeld(null);
                    float lostWall = wallHp - wall.hp, lostTank = tankHp - tank.hp;
                    // Never more than were fired at each: the tank's own shells strike the wall too.
                    did[k] = Mathf.Min(onWall[k], Mathf.RoundToInt(lostWall / gun.def.damage)) + Mathf.Min(onTank[k], Mathf.RoundToInt(lostTank / gun.def.damage));
                    string rule = k == 0 ? "wall kept" : "current  ";
                    if (!ready) lines.AppendLine($"{rule}: the tower was not on the wall first");
                    else
                        lines.AppendLine($"{rule}: a Sentinel on a wall, then a tank behind {under:0} m of ground (at {at.x:0},{at.y:0}; {(tankAt - at).magnitude:0} m off, seen {100f * seen / Mathf.Max(1, frames):0}% of the time, the gun's line to it under the ground {100f * hidden / Mathf.Max(1, frames):0}%): " +
                                      $"{onWall[k]} rounds at the wall (it lost {lostWall:0} hp), {onTank[k]} at the tank (it lost {lostTank:0} hp); {(left < 0f ? "never left the wall" : $"on the tank after {left:0.0} s")}");
                    valid = ready && seen > 0.5f * frames && hidden > 0.9f * frames;
                    ClearSpawned();
                    yield return Wait(1.5f);
                    if (incomplete != null) yield break;
                }
                if (!valid) { dropped++; sb.Append($"field at {at.x:0},{at.y:0} dropped:\n{lines}"); continue; }
                judged++;
                for (int k = 0; k < 2; k++) { rounds[k] += onWall[k] + onTank[k]; useful[k] += did[k]; atTank[k] += onTank[k]; }
                sb.Append(lines);
            }
            Unit.KeepsToWalls = false;
            Time.captureDeltaTime = 0f;
            Time.timeScale = 3f;
            // Two rounds a field may still be in the air, or were when the look began.
            bool pass = useful[1] >= rounds[1] - 2 * judged && rounds[1] >= 0.8f * rounds[0];
            sb.AppendLine($"{(judged < Fields || atTank[1] == 0 ? "NOT JUDGED" : pass ? "PASS" : "FAIL")}: a tank behind a rise, {judged} fields ({dropped} dropped): {useful[1]} of {rounds[1]} rounds did their damage ({atTank[1]} fired at the tank), " +
                          $"with the wall kept {useful[0]} of {rounds[0]} ({atTank[0]} at the tank)");
        }

        protected override void OnDestroy() { Time.captureDeltaTime = 0f; base.OnDestroy(); }

        IEnumerator Start()
        {
            yield return EnsureMatch();
            if (!Ready) { report = "no match running"; yield break; }
            var sb = new StringBuilder();
            HoldStatics();
            try
            {
                yield return StandGround(sb);
                if (incomplete == null) yield return BehindRise(sb);
                if (TowerOnly || incomplete != null) { report = sb.ToString(); yield break; }
                int ontoWall = 0, wallFields = 0, unseenAt = 0;   // attack-movers, as the rules are
                int fledOld = -1, fledNow = -1;   // rounds at the rifleman behind, -1: not staged or never in a clear shot
                // Each scenario draws its ground from its own seed, so both rules fight on the same fields.
                foreach (bool sticky in new[] { true, false })
                {
                    Unit.StickyTargets = sticky;
                    string rule = sticky ? "old rule" : "current";
                    Vector2 b, d, p;

                    // 1. Attack-move on a Sentinel with a Foundry beside it, on three fields.
                    for (int rep = 0; rep < 3; rep++)
                    {
                        if (!FindField(new System.Random(2718 + rep), out b, out d)) { sb.AppendLine("no open field found"); break; }
                        p = new Vector2(-d.y, d.x);
                        tower = Put(UnitType.Sentinel, 1, b);
                        var wall = Put(UnitType.Foundry, 1, b + p * 7.5f);
                        var squad = new List<Unit>();
                        for (int i = 0; i < 6; i++) squad.Add(Put(UnitType.Trooper, 0, b - d * 34f + p * ((i - 2.5f) * 1.4f)));
                        world.CmdMove(squad, b + d * 4f, true);
                        int atTower = 0, atWall = 0, atWallAfter = 0, atOther = 0;
                        ListenWhileHeld(e =>
                        {
                            if (e.kind != GameEventKind.Fire || e.unit == null || !squad.Contains(e.unit)) return;
                            if (e.unit.target == tower) atTower++;
                            else if (e.unit.target == wall) { if (Unit.Live(tower)) atWall++; else atWallAfter++; }
                            else atOther++;
                        });
                        float towerHp = tower.hp, wallHp = wall.hp;
                        // How each one came to be on the wall while the tower stood: its first pick
                        // (the nearest when it first saw them, the same under either rule) or a switch.
                        var last = new Dictionary<Unit, Unit>();
                        int firstOnWall = 0, switchedToWall = 0, unseen = 0, smoked = 0;
                        float t1 = world.time;
                        while (world.time - t1 < 25f)
                        {
                            foreach (var u in squad)
                            {
                                if (!Unit.Live(u)) continue;
                                last.TryGetValue(u, out var was);
                                if (u.target == was) continue;
                                if (u.target == wall && Unit.Live(tower)) {
                                    if (was == null) firstOnWall++;
                                    else
                                    {
                                        switchedToWall++;
                                        if (!world.Sees(0, tower)) unseen++;
                                        if (world.SmokeScreens(u.pos, tower.pos, 0)) smoked++;
                                    }
                                }
                                last[u] = u.target;
                            }
                            yield return null;
                        }
                        ListenWhileHeld(null);
                        int alive = 0;
                        foreach (var u in squad) if (Unit.Live(u)) alive++;
                        sb.AppendLine($"{rule}: attack-move on a Sentinel beside a Foundry: shots at the tower {atTower}, the Foundry {atWall} while the tower stood and {atWallAfter} after, else {atOther}; " +
                                      $"onto the wall while the tower stood: {firstOnWall} first picks, {switchedToWall} switches ({unseen} with the tower out of their side's sight, {smoked} with smoke before it); tower {(Unit.Live(tower) ? "standing" : "destroyed")}, " +
                                      $"tower lost {towerHp - tower.hp:0}, Foundry {wallHp - wall.hp:0}; {alive}/6 alive");
                        if (!sticky && atTower > 0) { wallFields++; ontoWall += switchedToWall; unseenAt += unseen; }
                        ClearSpawned();
                        yield return Wait(3f);
                    }

                    // 2. A tower locked on a scout; an enemy Garrison's edge 2 m inside its reach.
                    yield return StageLocked(3141);
                    if (tower == null) { sb.AppendLine($"{rule}: NOT JUDGED: no field where the tower takes the parked scout"); continue; }
                    var tower2 = tower;
                    b = at; d = dir;
                    float edge = tower2.def.range - 2f;
                    var garrison = Put(UnitType.Garrison, 0, b - d * (edge + Defs.Get(UnitType.Garrison).radius));
                    int atGarrison = 0, atScout = 0;
                    ListenWhileHeld(e =>
                    {
                        if (e.kind != GameEventKind.Fire || e.unit != tower2) return;
                        if (tower2.target == garrison) atGarrison++; else if (tower2.target == scout) atScout++;
                    });
                    float gHp = garrison.hp;
                    yield return Wait(10f);
                    ListenWhileHeld(null);
                    sb.AppendLine($"{rule}: tower on a parked scout, a Garrison's edge {edge:0} m off: shots at the Garrison {atGarrison}, the scout {atScout}; Garrison lost {gHp - garrison.hp:0}");
                    ClearSpawned();
                    yield return Wait(3f);

                    // 3. The attack target dies; next a Skimmer 25 m off makes off, a rifleman stands 12 m behind.
                    if (!FindField(new System.Random(1618), out b, out d)) { sb.AppendLine("no open field found"); break; }
                    p = new Vector2(-d.y, d.x);
                    var shooters = new List<Unit>();
                    for (int i = 0; i < 3; i++) shooters.Add(Put(UnitType.Trooper, 0, b + p * ((i - 1) * 1.2f)));
                    var first = Put(UnitType.Trooper, 1, b + d * 4f);
                    first.hp = 1f;
                    world.CmdHold(new List<Unit> { first });
                    var runner = Put(UnitType.Skimmer, 1, b + d * 25f);
                    world.CmdHold(new List<Unit> { runner });
                    world.CmdAttack(shooters, first);
                    float until = world.time + 5f;
                    while (Unit.Live(first) && world.time < until) yield return null;
                    yield return null;   // a tick to pick the next one up
                    var behind = Put(UnitType.Trooper, 1, b - d * 12f);
                    world.CmdHold(new List<Unit> { behind });
                    world.CmdMove(new List<Unit> { runner }, b + d * 70f, false);
                    int atBehind = 0, atRunner = 0;
                    ListenWhileHeld(e =>
                    {
                        if (e.kind != GameEventKind.Fire || e.unit == null || !shooters.Contains(e.unit)) return;
                        if (e.unit.target == behind) atBehind++; else if (e.unit.target == runner) atRunner++;
                    });
                    float behindHp = behind.hp, t3 = world.time;
                    bool could = false;
                    while (world.time - t3 < 10f)
                    {
                        yield return Wait(0.2f);
                        if (incomplete != null) { report = sb.ToString(); yield break; }
                        foreach (var u in shooters)
                            if (!could && Unit.Live(u) && !Out(behind) && world.Sees(0, behind) && (behind.pos - u.pos).magnitude <= u.def.range && world.LineOfFire(u, behind)) could = true;
                    }
                    ListenWhileHeld(null);
                    int fled = could || atBehind > 0 ? atBehind : -1;
                    if (sticky) fledOld = fled; else fledNow = fled;
                    float moved = 0f;
                    foreach (var u in shooters) if (Unit.Live(u)) moved = Mathf.Max(moved, (u.pos - b).magnitude);
                    sb.AppendLine($"{rule}: attack target killed, a Skimmer making off, a rifleman 12 m behind: shots at the rifleman {atBehind}, the Skimmer {atRunner}; " +
                                  $"rifleman lost {behindHp - behind.hp:0}; squad went up to {moved:0} m");
                    ClearSpawned();
                    yield return Wait(3f);
                }
                sb.AppendLine($"{(wallFields < 3 ? "NOT JUDGED" : ontoWall == 0 ? "PASS" : "FAIL")}: attack-movers on a Sentinel beside a Foundry, {wallFields} fields where they fired at it: {ontoWall} switches onto the wall while it stood (target 0), {unseenAt} of them with the tower out of sight");
                string why = fledOld < 0 || fledNow < 0 ? "he was never in a clear shot under one of the rules" : fledOld > 0 ? "the old rule turns on him too: soldiers retarget by their own judgement" : null;
                sb.AppendLine($"{(why != null ? "NOT JUDGED" : fledNow > 0 ? "PASS" : "FAIL")}: the fleeing Skimmer, a rifleman behind: rounds at him, old rule {(fledOld < 0 ? "-" : fledOld.ToString())}, current {(fledNow < 0 ? "-" : fledNow.ToString())}{(why != null ? $" ({why})" : "")}");
            }
            finally { Time.captureDeltaTime = 0f; ReleaseStatics(); }
            report = sb.ToString();
        }
    }

    /// <summary>A rifle on Hold on a wall, and a man who shoots at him (BugTrials.GiveWayRifle). Then what the rule must
    /// not cost: his wall blocked, a friend before the man, the man in cover.</summary>
    public sealed class GiveWayRifleTrial : BugTrial
    {
        const int Pairs = 3;

        /// <summary>What men on Hold fired in a scene.</summary>
        sealed class Tally
        {
            public int onWall, onHim, other, changes;
            public readonly Dictionary<Unit, int> by = new Dictionary<Unit, int>();
            public int All => onWall + onHim + other;
        }

        /// <summary>Watch these men for so long: whose rounds went where, and how often one changed his target.</summary>
        IEnumerator Watch(List<Unit> men, Unit wall, Unit him, float seconds, Tally t, System.Action tick)
        {
            foreach (var u in men) t.by[u] = 0;
            ListenWhileHeld(e =>
            {
                if (e.kind != GameEventKind.Fire || e.unit == null || !t.by.ContainsKey(e.unit)) return;
                t.by[e.unit]++;
                if (e.unit.target == wall) t.onWall++; else if (him != null && e.unit.target == him) t.onHim++; else t.other++;
            });
            var last = new Dictionary<Unit, Unit>();
            foreach (var u in men) last[u] = u.target;
            float t0 = world.time;
            while (world.time - t0 < seconds)
            {
                yield return null;
                if (world == null || !ReferenceEquals(GameWorld.Instance, world)) { incomplete = "the world was replaced"; yield break; }
                foreach (var u in men)
                {
                    u.smokes = u.frags = u.flashes = 0;
                    if (u.target != last[u]) { last[u] = u.target; t.changes++; }
                }
                tick?.Invoke();
            }
            ListenWhileHeld(null);
        }

        /// <summary>He fires at a wall, his own side raises a structure in that line, and another wall stands open: he takes
        /// that one, nobody armed about. The look for a man must not use up the look for another wall.</summary>
        IEnumerator WallBlocked(StringBuilder sb)
        {
            var rng = new System.Random(6161);
            int pairs = 0, dropped = 0;
            var fired = new int[2];
            for (int tries = 0; tries < 12 && pairs < Pairs; tries++)
            {
                if (!FindLevel(rng, 24f, out var at, out var dir)) break;
                var p = new Vector2(-dir.y, dir.x);
                if (!world.CanPlace(UnitType.Garrison, at - dir * 24f)) { dropped++; continue; }
                var n = new int[2];
                bool valid = true;
                var lines = new StringBuilder();
                for (int k = 0; k < 2 && valid; k++)
                {
                    Unit.KeepsToWalls = k == 0;
                    var u = Put(UnitType.Trooper, 1, at);
                    world.CmdHold(new List<Unit> { u });
                    var near = Put(UnitType.Garrison, 0, at + p * 19f);
                    var open = Put(UnitType.Garrison, 0, at - dir * 24f);
                    yield return Wait(3f);
                    if (incomplete != null) yield break;
                    bool onNear = u.target == near;
                    Put(UnitType.Garrison, 1, at + p * 9f);
                    yield return Wait(0.5f);
                    if (incomplete != null) yield break;
                    int frames = 0, shut = 0, clear = 0;
                    var t = new Tally();
                    yield return Watch(new List<Unit> { u }, open, null, 12f, t, () =>
                    {
                        frames++;
                        if (!world.LineOfFire(u, near)) shut++;
                        if (world.LineOfFire(u, open)) clear++;
                    });
                    if (incomplete != null) yield break;
                    n[k] = t.onWall;
                    valid = onNear && shut > 0.9f * frames && clear > 0.9f * frames && (k == 1 || t.onWall >= 5);
                    lines.AppendLine($"  {(k == 0 ? "wall kept" : "current  ")} (at {at.x:0},{at.y:0}): his wall blocked {100f * shut / Mathf.Max(1, frames):0}% of 12 s, the other open {100f * clear / Mathf.Max(1, frames):0}%: {t.onWall} rounds at the open one, {t.other} elsewhere{(onNear ? "" : "; he was not on the near wall first")}");
                    ClearSpawned();
                    yield return Wait(2f);
                    if (incomplete != null) yield break;
                }
                if (!valid) { dropped++; sb.Append($" dropped:\n{lines}"); continue; }
                pairs++;
                for (int k = 0; k < 2; k++) fired[k] += n[k];
                sb.Append(lines);
            }
            Unit.KeepsToWalls = false;
            sb.AppendLine($"{(pairs < Pairs ? "NOT JUDGED" : fired[1] >= 0.8f * fired[0] ? "PASS" : "FAIL")}: a rifle on Hold whose wall is blocked, another open, {pairs} fields ({dropped} dropped): {fired[1]} rounds at the open one, {fired[0]} with the wall kept (at least 0.8 of it)");
        }

        /// <summary>Eight in two ranks on a wall to their front and side, and an enemy straight before the front rank: the
        /// back rank, with a friend before the man and none before the wall, fires on.</summary>
        IEnumerator TwoRanks(StringBuilder sb)
        {
            var rng = new System.Random(7272);
            int pairs = 0, dropped = 0;
            int[] fired = new int[2], silent = new int[2], him2 = new int[2];
            for (int tries = 0; tries < 16 && pairs < Pairs; tries++)
            {
                if (!FindLevel(rng, 22f, out var at, out var dir)) break;
                var p = new Vector2(-dir.y, dir.x);
                Vector2 wallAt = at + (p * 0.77f - dir * 0.64f) * 21f;
                if (!world.CanPlace(UnitType.Garrison, wallAt)) { dropped++; continue; }
                var ts = new Tally[2];
                var quiet = new int[2];
                bool valid = true;
                var lines = new StringBuilder();
                for (int k = 0; k < 2 && valid; k++)
                {
                    Unit.KeepsToWalls = k == 0;
                    var men = new List<Unit>();
                    for (int i = 0; i < 8; i++)
                    {
                        var u = Put(UnitType.Trooper, 1, at + p * ((i % 4 - 1.5f) * 2.4f) + dir * (i < 4 ? 0f : 3f));
                        u.hp = 1e6f; u.noMind = true;   // in their ranks: the lanes stay what they are
                        men.Add(u);
                    }
                    world.CmdHold(men);
                    var wall = Put(UnitType.Garrison, 0, wallAt);
                    wall.hp = 1e6f;
                    yield return Wait(3f);
                    if (incomplete != null) yield break;
                    int on = 0;
                    foreach (var u in men) if (u.target == wall) on++;
                    var him = Put(UnitType.Trooper, 0, at - dir * 22f);
                    him.hp = 1e6f; him.noMind = true;
                    world.CmdHold(new List<Unit> { him });
                    int looks = 0, shutToHim = 0;
                    var t = ts[k] = new Tally();
                    yield return Watch(men, wall, him, 12f, t, () =>
                    {
                        him.smokes = him.frags = him.flashes = 0;
                        for (int i = 4; i < 8; i++) { looks++; if (world.FriendInLane(men[i], him) != null) shutToHim++; }
                    });
                    if (incomplete != null) yield break;
                    foreach (var u in men) if (t.by[u] == 0) quiet[k]++;
                    valid = on >= 6 && shutToHim > 0.5f * looks && (k == 1 || t.onWall >= 30);
                    lines.AppendLine($"  {(k == 0 ? "wall kept" : "current  ")} (at {at.x:0},{at.y:0}): {on} of 8 on the wall first, a friend before the back rank {100f * shutToHim / Mathf.Max(1, looks):0}%: {t.onWall} rounds at the wall, {t.onHim} at him, {quiet[k]} men silent for 12 s, {t.changes} changes of target");
                    ClearSpawned();
                    yield return Wait(2f);
                    if (incomplete != null) yield break;
                }
                if (!valid) { dropped++; sb.Append($" dropped:\n{lines}"); continue; }
                pairs++;
                for (int k = 0; k < 2; k++) { fired[k] += ts[k].All; silent[k] += quiet[k]; him2[k] += ts[k].onHim; }
                sb.Append(lines);
            }
            Unit.KeepsToWalls = false;
            bool pass = fired[1] >= 0.8f * fired[0] && silent[1] <= silent[0] && him2[1] > 0;
            sb.AppendLine($"{(pairs < Pairs ? "NOT JUDGED" : pass ? "PASS" : "FAIL")}: eight on Hold in two ranks, a man before them, {pairs} fields ({dropped} dropped): {fired[1]} rounds in all ({him2[1]} at him), {fired[0]} with the wall kept (at least 0.8 of it); {silent[1]} men silent, {silent[0]} with the wall kept (no more)");
        }

        /// <summary>A rifleman at the corner of the wall he fires at, seen by others, who steps out and back every second:
        /// going from wall to man and back must not cost him his fire.</summary>
        IEnumerator BehindWall(StringBuilder sb)
        {
            var rng = new System.Random(8383);
            int judged = 0, dropped = 0;
            int[] fired = new int[2], atHim = new int[2], changes = new int[2];
            float r = Defs.Get(UnitType.Garrison).radius;
            foreach (float side in new[] { 1f, -1f, 1f })
            {
                bool done = false;
                for (int tries = 0; tries < 8 && !done; tries++)
                {
                    if (!FindLevel(rng, 25f, out var at, out var dir)) break;
                    var p = new Vector2(-dir.y, dir.x);
                    Vector2 wallAt = at - dir * (r + 5f), behind = at - dir * (2f * r + 7f) + p * (side * r * 0.8f), beside = behind + p * (side * r * 0.9f);
                    if (!world.CanPlace(UnitType.Garrison, wallAt) || !world.CanPlace(UnitType.Garrison, behind + p * 16f) || !world.Walkable(behind, 0.5f) || !world.Walkable(beside, 0.5f)) { dropped++; continue; }
                    var ts = new Tally[2];
                    var open = new float[2];
                    bool valid = true;
                    var lines = new StringBuilder();
                    for (int k = 0; k < 2 && valid; k++)
                    {
                        Unit.KeepsToWalls = k == 0;
                        var u = Put(UnitType.Trooper, 1, at);
                        u.hp = 1e6f;
                        world.CmdHold(new List<Unit> { u });
                        var wall = Put(UnitType.Garrison, 0, wallAt);
                        wall.hp = 1e6f;
                        Put(UnitType.Garrison, 1, behind + p * 16f).hp = 1e6f;   // the eye that sees him
                        yield return Wait(2f);
                        if (incomplete != null) yield break;
                        bool first = u.target == wall;
                        var him = Put(UnitType.Trooper, 0, behind);
                        him.hp = 1e6f; him.noMind = true;
                        int frames = 0, seen = 0, clear = 0;
                        float stepAt = world.time;
                        bool goOut = true;
                        var t = ts[k] = new Tally();
                        yield return Watch(new List<Unit> { u }, wall, him, 16f, t, () =>
                        {
                            him.smokes = him.frags = him.flashes = 0;
                            if (world.time >= stepAt)
                            {
                                stepAt = world.time + 1f;
                                world.CmdMove(new List<Unit> { him }, goOut ? beside : behind, false);
                                goOut = !goOut;
                            }
                            frames++;
                            if (world.Sees(1, him)) seen++;
                            if (world.LineOfFire(u, him)) clear++;
                        });
                        if (incomplete != null) yield break;
                        open[k] = 100f * clear / Mathf.Max(1, frames);
                        valid = first && seen > 0.5f * frames && open[k] > 10f && open[k] < 90f && (k == 1 || t.All >= 8);
                        lines.AppendLine($"  {(k == 0 ? "wall kept" : "current  ")} (at {at.x:0},{at.y:0}, he at its {(side > 0f ? "left" : "right")} corner): seen {100f * seen / Mathf.Max(1, frames):0}%, in clear shot {open[k]:0}%: {t.onWall} rounds at the wall, {t.onHim} at him, {t.other} else, {t.changes} changes of target");
                        ClearSpawned();
                        yield return Wait(2f);
                        if (incomplete != null) yield break;
                    }
                    if (!valid) { dropped++; sb.Append($" dropped:\n{lines}"); continue; }
                    done = true;
                    judged++;
                    for (int k = 0; k < 2; k++) { fired[k] += ts[k].All; atHim[k] += ts[k].onHim; changes[k] += ts[k].changes; }
                    sb.Append(lines);
                }
            }
            Unit.KeepsToWalls = false;
            string why = judged < 3 ? "too few fields where he was now in clear shot, now not" : atHim[1] == 0 ? "never a round at him" : null;
            sb.AppendLine($"{(why != null ? "NOT JUDGED" : fired[1] >= 0.8f * fired[0] ? "PASS" : "FAIL")}: a rifle on Hold, a man stepping out from behind his wall and back, {judged} fields ({dropped} dropped): {fired[1]} rounds ({atHim[1]} at him), {fired[0]} with the wall kept (at least 0.8 of it); {changes[1]} changes of target against {changes[0]}{(why != null ? $" ({why})" : "")}");
        }

        /// <summary>Level ground from here to there, no round stopped on it whether they stand or lie, and room for the wall.</summary>
        bool FindLevel(System.Random rng, float off, out Vector2 at, out Vector2 dir)
        {
            for (int k = 0; k < 200; k++)
            {
                if (!FindField(rng, out at, out dir)) break;
                Vector2 him = at - dir * off, wall = at + new Vector2(-dir.y, dir.x) * 19f;
                if (!map.InBounds(him, 6f) || !world.Walkable(him, 0.5f) || map.WaterDepth(him) > -0.3f || !world.CanPlace(UnitType.Garrison, wall)) continue;
                bool open = true;
                foreach (float h in new[] { 0.3f, 0.85f, 1.25f })
                    if (world.Sight.FirstStop(map.Ground(at) + Vector3.up * h, map.Ground(him) + Vector3.up * 0.9f, world.Plants, world.boulders) < 1f ||
                        world.Sight.FirstStop(map.Ground(him) + Vector3.up * 1.25f, map.Ground(at) + Vector3.up * h * 0.8f, world.Plants, world.boulders) < 1f) open = false;
                if (open && world.Sight.WoodsAt(at) < 0.01f && world.Sight.WoodsAt(him) < 0.01f) return true;
            }
            at = dir = default;
            return false;
        }

        IEnumerator Start()
        {
            yield return EnsureMatch();
            if (!Ready) { report = "no match running"; yield break; }
            var sb = new StringBuilder();
            HoldStatics();
            try
            {
                sb.AppendLine($"a rifle on Hold, map {map.seed}");
                foreach (float off in new[] { 14f, 25f })
                {
                    var rng = new System.Random(5150);
                    int pairs = 0, dropped = 0, good = 0, before = 0;
                    float[] lost = new float[2];
                    for (int tries = 0; tries < 12 && pairs < Pairs; tries++)
                    {
                        if (!FindLevel(rng, off, out var at, out var dir)) { sb.AppendLine("no more level fields"); break; }
                        var lines = new StringBuilder();
                        bool valid = true;
                        bool[] prompt = new bool[2];
                        float[] hurt = new float[2];
                        for (int k = 0; k < 2 && valid; k++)
                        {
                            Unit.KeepsToWalls = k == 0;
                            var u = Put(UnitType.Trooper, 1, at);
                            world.CmdHold(new List<Unit> { u });
                            var wall = Put(UnitType.Garrison, 0, at + new Vector2(-dir.y, dir.x) * 19f);
                            yield return Wait(2f);
                            if (incomplete != null) yield break;
                            if (u.target != wall) { valid = false; lines.AppendLine("  he was not on the wall first"); ClearSpawned(); yield return Wait(1f); break; }
                            u.hp = 1e6f;   // he lives through it, so what he does is seen to the end
                            // No grenades: pinned, he throws smoke before himself, and it lay over the next pass's line too.
                            u.smokes = u.frags = u.flashes = 0;
                            var him = Put(UnitType.Trooper, 0, at - dir * off);
                            him.noMind = true;   // stands and shoots, never ducks: the line stays open
                            world.CmdHold(new List<Unit> { him });
                            var gun = new Gun { unit = u };
                            ListenWhileHeld(e => { if (e.kind == GameEventKind.Fire && e.unit == u) gun.Fired(world, him, null, wall); });
                            float t0 = world.time, last = t0, open = 0f, all = 0f, flat = 0f, pinned = 0f, outAt = -1f;
                            while (world.time - t0 < 8f && outAt < 0f)
                            {
                                yield return null;
                                if (world == null || !ReferenceEquals(GameWorld.Instance, world)) { incomplete = "the world was replaced"; yield break; }
                                float dt = world.time - last; last = world.time;
                                gun.Look(world, him, dt);
                                u.smokes = u.frags = u.flashes = 0;
                                all += dt;
                                if (Out(him)) { outAt = world.time - t0; continue; }
                                if (world.Sees(1, him) && world.LineOfFire(u, him)) open += dt;
                                if (u.posture == Posture.Prone) flat += dt;
                                if (u.mode == SoldierMode.Pinned) pinned += dt;
                            }
                            ListenWhileHeld(null);
                            hurt[k] = 1e6f - u.hp;
                            valid &= gun.canAt >= 0f && open > 0.5f * all;
                            prompt[k] = gun.Prompt;
                            lines.AppendLine($"  {(k == 0 ? "wall kept" : "current  ")} (at {at.x:0},{at.y:0}): {gun.Say("he fired")}; line open {100f * open / Mathf.Max(all, 0.01f):0}% of the time, flat {flat:0.0} s, pinned {pinned:0.0} s; " +
                                             $"the other {(outAt >= 0f ? $"out after {outAt:0.0} s" : "standing")}, he lost {hurt[k]:0} hp");
                            ClearSpawned();
                            yield return Wait(2f);
                            if (incomplete != null) yield break;
                        }
                        if (!valid) { dropped++; sb.Append($" dropped:\n{lines}"); continue; }
                        pairs++;
                        if (prompt[0]) before++;
                        if (prompt[1]) good++;
                        lost[0] += hurt[0]; lost[1] += hurt[1];
                        sb.Append(lines);
                    }
                    sb.AppendLine($"{(pairs < Pairs || before > 0 ? "NOT JUDGED" : good == pairs ? "PASS" : "FAIL")}: a rifle on Hold on a wall, a rifleman at {off:0} m: on him within {OnHim} s of a clear shot and firing within {FirstRound} s on {good} of {pairs} fields " +
                                  $"(wall kept {before}), {dropped} dropped; hp lost {lost[1]:0} against {lost[0]:0}");
                }
                yield return WallBlocked(sb);
                if (incomplete == null) yield return TwoRanks(sb);
                if (incomplete == null) yield return BehindWall(sb);
            }
            finally { ReleaseStatics(); if (sb.Length > 0) report = sb.ToString(); }
        }
    }

    /// <summary>What the guns that stand on walls and hidden vehicles do in a real match (BugTrials.TowerLines).</summary>
    public sealed class TowerLinesTrial : BugTrial
    {
        const float Every = 0.5f, Cap = 1200f;

        IEnumerator Start()
        {
            world = GameWorld.Instance; map = MapInfo.Instance;
            var boot = GameBootstrap.Instance;
            if (boot == null || world == null) { report = "no world"; yield break; }
            if (boot.State == MatchState.Playing) { report = "a match is running: restart play and call it from the title screen"; yield break; }
            MatchSettings.spectate = true;
            MatchSettings.aiMemory = false;
            boot.StartMatch();
            yield return new WaitForSecondsRealtime(1f);
            AIEvalRunner.Pin();
            Time.timeScale = 8f;

            float standing = 0f, aimed = 0f, atWall = 0f, atVehicle = 0f, hiddenT = 0f, hiddenArmed = 0f, hiddenWall = 0f;
            float rifleWall = 0f, rifleHold = 0f, rifleArmed = 0f, rifleHoldArmed = 0f;
            int leftWall = 0, rounds = 0, roundsHidden = 0, guns = 0;
            var was = new Dictionary<Unit, Unit>();
            var hiddenNow = new HashSet<Unit>();
            var known = new HashSet<Unit>();
            System.Action<GameEvent> fired = e =>
            {
                if (e.kind != GameEventKind.Fire || e.unit == null || !Tower(e.unit)) return;
                rounds++;
                if (hiddenNow.Contains(e.unit)) roundsHidden++;
            };
            world.Event += fired;
            var w = world;
            while (world.time < Cap && world.winner < 0 && incomplete == null)
            {
                yield return Wait(Every);
                if (incomplete != null) break;
                hiddenNow.Clear();
                foreach (var u in world.units)
                {
                    if (!Unit.Live(u) || !u.Complete || !world.IsSide(u.team)) continue;
                    var t = u.target;
                    bool onWall = Unit.Live(t) && t.def.building && !GameWorld.FightsBack(t) && InReach(u, t);
                    if (Tower(u))
                    {
                        if (known.Add(u)) guns++;
                        standing += Every;
                        was.TryGetValue(u, out var before);
                        was[u] = t;
                        if (!Unit.Live(t) || !InReach(u, t)) continue;
                        aimed += Every;
                        if (onWall) atWall += Every;
                        if (t.def.building || t.def.flying || t.def.bodyRadius > 0f) continue;
                        atVehicle += Every;
                        if (!Hidden(u, t)) continue;
                        hiddenT += Every;
                        hiddenNow.Add(u);
                        if (before != t && Unit.Live(before) && before.def.building && !GameWorld.FightsBack(before)) leftWall++;
                        if (Other(u, true)) hiddenArmed += Every; else if (Other(u, false)) hiddenWall += Every;
                    }
                    else if (onWall && u.def.bodyRadius > 0f && u.def.DirectFire && (u.order == Order.Hold || u.order == Order.Idle))
                    {
                        bool hold = u.order == Order.Hold, armed = Other(u, true);
                        rifleWall += Every;
                        if (hold) rifleHold += Every;
                        if (armed) { rifleArmed += Every; if (hold) rifleHoldArmed += Every; }
                    }
                }
            }
            if (w != null) w.Event -= fired;
            AIEvalRunner.Unpin();
            Time.timeScale = 1f;
            MatchSettings.spectate = false;
            report = $"{(aimed < 60f ? "NOT JUDGED (under a minute of a tower with a target in reach): " : "")}map {map.seed}, {world.time:0} s, winner {world.winner}: {guns} towers and bays stood {standing:0} s, with a target in reach {aimed:0} s ({atWall:0} s a wall, {atVehicle:0} s a vehicle), {rounds} rounds\n" +
                     $"  on a vehicle the ground hides from the gun: {hiddenT:0.0} s, {roundsHidden} rounds, {leftWall} times after leaving a wall; of it with an armed enemy it could hit in reach {hiddenArmed:0.0} s, else a wall {hiddenWall:0.0} s\n" +
                     $"  rifles standing (Hold or idle) on a wall: {rifleWall:0} man-seconds ({rifleHold:0} on Hold), with an armed enemy in clear shot {rifleArmed:0.0} ({rifleHoldArmed:0.0} on Hold)\n" +
                     Lie();
        }

        static bool Tower(Unit u) => u.Type == UnitType.Sentinel || u.Type == UnitType.MechBay;
        static bool InReach(Unit u, Unit t) => (t.pos - u.pos).magnitude - t.def.radius <= u.def.range;
        bool Hidden(Unit u, Unit t) => UnderGround(TowerMuzzle(u.Type, u.pos, t.pos), GameWorld.AimPoint(t), t.def.radius + 0.7f) >= 2.5f;

        /// <summary>Another enemy in reach its rounds get to: an armed one, or any.</summary>
        bool Other(Unit u, bool armed)
        {
            foreach (var o in world.units)
            {
                if (!Unit.Live(o) || o == u.target || !world.AtWar(u.team, o.team) || o.Untargetable || (armed && !GameWorld.FightsBack(o)) || !GameWorld.CanHit(u, o) || !InReach(u, o) || !world.Sees(u.team, o)) continue;
                if (u.def.building ? (o.def.bodyRadius > 0f ? world.TowerOpen(u, o) : o.def.flying || !Hidden(u, o)) : world.LineOfFire(u, o)) return true;
            }
            return false;
        }

        /// <summary>The lie of the land: of random spots a Sentinel may stand on and ground in its reach a tank may, how many the ground hides.</summary>
        string Lie()
        {
            var rng = new System.Random(77);
            int n = 0, low = 0, high = 0;
            float r = Defs.Get(UnitType.Mauler).radius;
            for (int tries = 0; tries < 20000 && n < 2000; tries++)
            {
                var b = new Vector2((float)rng.NextDouble() * world.MapSize, (float)rng.NextDouble() * world.MapSize);
                float a = (float)rng.NextDouble() * Mathf.PI * 2f, d = 8f + 29f * (float)rng.NextDouble();
                var c = b + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * d;
                if (!map.InBounds(b, 8f) || !map.InBounds(c, 8f) || map.WaterDepth(c) > -0.3f || !world.Walkable(c, 0.5f) || !world.CanPlace(UnitType.Sentinel, b)) continue;
                n++;
                Vector3 aim = map.Ground(c) + Vector3.up * r * 0.6f;
                if (UnderGround(TowerMuzzle(UnitType.Sentinel, b, c), aim, r + 0.7f) >= 2.5f) low++;
                if (UnderGround(TowerMuzzle(UnitType.MechBay, b, c), aim, r + 0.7f) >= 2.5f) high++;
            }
            return $"  the land: of {n} spots for a tower with a tank 8-37 m off, the ground hides it from a Sentinel's gun on {100f * low / Mathf.Max(1, n):0.0}%, from a bay's on {100f * high / Mathf.Max(1, n):0.0}%";
        }

        protected override void OnDestroy() { base.OnDestroy(); AIEvalRunner.Unpin(); MatchSettings.spectate = false; Time.timeScale = 1f; }
    }

    public sealed class HarvestTrial : BugTrial
    {
        IEnumerator Start()
        {
            yield return EnsureMatch();
            if (!Ready) { report = "no match running"; yield break; }
            var sb = new StringBuilder();
            HoldStatics();
            try
            {
                if (world.time < 20f) yield return Wait(20f - world.time);
                Unit foundry = null;
                foreach (var u in world.units)
                    if (Unit.Live(u) && u.team == 0 && u.Type == UnitType.Foundry) { foundry = u; break; }
                if (foundry == null) { report = "team 0 has no Foundry"; yield break; }
                // Strike while loads are on the road: 2+ Diggers bringing ore in, 5+ m off their
                // seam and 3+ m off the Foundry's edge (the road is short: "off the seam" alone
                // was often a Digger at the door, delivering in the next second).
                for (float waited = 0f; waited < 90f && OnTheRoad(foundry) < 2; waited += 0.1f) yield return Wait(0.1f);
                Vector2 at = foundry.pos;
                float yaw = foundry.yaw;
                var F = world.factions[0];
                // One of them sent to its ore with the load while the Foundry stands: it brings
                // the load in first, and falling on the way, stops like the rest (kept from the
                // order, the flag sent it back to the ore after all).
                Unit sentFirst = null;
                float sentOut = 0f;
                foreach (var u in world.units)
                    if (OnRoad(u, foundry) && u.carrying >= Unit.OrePerTrip && u.Dist(foundry) > sentOut) { sentFirst = u; sentOut = u.Dist(foundry); }
                if (sentFirst != null)
                {
                    world.CmdHarvest(new List<Unit> { sentFirst }, sentFirst.harvestNode);
                    yield return Wait(0.15f);   // the order taken (Harvest, then Return), not delivered
                }
                var sentFrom = sentFirst != null ? sentFirst.pos : Vector2.zero;
                int sentLoad = sentFirst != null ? sentFirst.carrying : 0;
                var sentOrder = sentFirst != null ? sentFirst.order : Order.Idle;
                float sentToOre = sentFirst != null && Unit.Live(sentFirst.harvestNode) ? sentFirst.Dist(sentFirst.harvestNode) : 0f;
                sb.AppendLine($"t {world.time:0}s: Foundry destroyed; nodes near it hold {OreNear(at)}, {Diggers()}");
                // The loads on the road when it falls should stop where they are: turned back to
                // their ore, they walked into whatever had just taken the Foundry.
                var road = new List<(Unit u, Vector2 from, float toOre)>();
                foreach (var u in world.units)
                    if (Unit.Live(u) && u != sentFirst && u.team == 0 && u.Type == UnitType.Worker && u.order == Order.Return && Unit.Live(u.harvestNode))
                        road.Add((u, u.pos, u.Dist(u.harvestNode)));
                world.Damage(foundry, 1e7f, foundry.pos, null);
                int oreBefore = OreNear(at);
                for (int k = 0; k < 4; k++)
                {
                    yield return Wait(10f);
                    sb.AppendLine($"  +{10 * (k + 1)}s: nodes {OreNear(at)} ({oreBefore - OreNear(at)} taken), side's ore {F.ore}, {Diggers()}");
                    if (k == 0) sb.AppendLine("  " + RoadReport(road));
                    if (k == 0 && Unit.Live(sentFirst))
                        sb.AppendLine($"  sent to its ore with the load while the Foundry stood: 10 s after the fall moved {(sentFirst.pos - sentFrom).magnitude:0.0} m, " +
                                      $"m to its ore {sentToOre:0}->{(Unit.Live(sentFirst.harvestNode) ? sentFirst.Dist(sentFirst.harvestNode) : 0f):0}, waitAtOre {sentFirst.waitAtOre}; " +
                                      $"at the kill {sentOrder} carrying {sentLoad}, now {sentFirst.order} carrying {sentFirst.carrying}");
                }
                // A loaded Digger sent to ore with nowhere to bring it should go there and wait
                // (flipped to waiting, it stood where it was -- under a gun, say).
                Unit sent = null, node = null;
                float far = 0f;
                foreach (var u in world.units)
                    if (Unit.Live(u) && u.team == 0 && u.Type == UnitType.Worker && u.carrying > 0) { sent = u; break; }
                if (sent != null)
                    foreach (var n in world.units)
                        if (Unit.Live(n) && n.Type == UnitType.Ore && n.oreLeft > 0 && sent.Dist(n) > far && sent.Dist(n) < 45f) { far = sent.Dist(n); node = n; }
                if (sent != null && node != null)
                {
                    world.CmdHarvest(new List<Unit> { sent }, node);
                    yield return Wait(9f);
                    sb.AppendLine($"  a loaded Digger sent to ore {far:0} m off: {sent.Dist(node):0.0} m from it 9 s later, {sent.order}, carrying {sent.carrying}");
                }
                var rebuilt = world.Spawn(UnitType.Foundry, 0, at, true, yaw);
                int bankBefore = F.ore;
                yield return Wait(25f);
                sb.AppendLine($"Foundry back: {F.ore - bankBefore} ore brought in over 25 s, {Diggers()}");
                if (!Unit.Live(rebuilt)) sb.AppendLine("  (the rebuilt Foundry did not stand)");
            }
            finally { ReleaseStatics(); }
            report = sb.ToString();
        }

        int OnTheRoad(Unit foundry)
        {
            int n = 0;
            foreach (var u in world.units) if (OnRoad(u, foundry)) n++;
            return n;
        }

        static bool OnRoad(Unit u, Unit foundry) =>
            Unit.Live(u) && u.team == 0 && u.Type == UnitType.Worker && u.order == Order.Return && u.carrying > 0
            && Unit.Live(u.harvestNode) && u.Dist(u.harvestNode) > 5f && u.Dist(foundry) - foundry.def.radius > 3f;

        static string RoadReport(List<(Unit u, Vector2 from, float toOre)> road)
        {
            if (road.Count == 0) return "on the road at the kill: none";
            float minMoved = 1e9f, maxMoved = 0f;
            int closer = 0, alive = 0;
            var ore = new List<string>();
            foreach (var (u, from, toOre) in road)
            {
                if (!Unit.Live(u)) continue;
                alive++;
                float moved = (u.pos - from).magnitude;
                minMoved = Mathf.Min(minMoved, moved);
                maxMoved = Mathf.Max(maxMoved, moved);
                float now = Unit.Live(u.harvestNode) ? u.Dist(u.harvestNode) : toOre;
                if (now < toOre - 3f) closer++;
                ore.Add($"{toOre:0}->{now:0}");
            }
            if (alive == 0) return $"on the road at the kill: {road.Count}, none alive 10 s later";
            return $"on the road at the kill: {road.Count} in Return; 10 s later moved {minMoved:0.0}-{maxMoved:0.0} m, " +
                   $"{closer} of {alive} closed on their ore by 3+ m (m to it: {string.Join(", ", ore)})";
        }

        int OreNear(Vector2 at)
        {
            int sum = 0;
            foreach (var u in world.units)
                if (Unit.Live(u) && u.Type == UnitType.Ore && (u.pos - at).magnitude < 45f) sum += u.oreLeft;
            return sum;
        }

        string Diggers()
        {
            var counts = new Dictionary<string, int>();
            int carrying = 0, n = 0;
            foreach (var u in world.units)
            {
                if (!Unit.Live(u) || u.team != 0 || u.Type != UnitType.Worker) continue;
                n++;
                carrying += u.carrying;
                string k = u.order.ToString();
                counts.TryGetValue(k, out int c);
                counts[k] = c + 1;
            }
            var parts = new List<string>();
            foreach (var kv in counts) parts.Add($"{kv.Value} {kv.Key}");
            return $"{n} Diggers ({string.Join(", ", parts)}) carrying {carrying}";
        }
    }

    public sealed class RoadGunTrial : BugTrial
    {
        IEnumerator Start()
        {
            yield return EnsureMatch();
            if (!Ready) { report = "no match running"; yield break; }
            if (Commander.Suspended) { report = "the opponent AI is silenced: let the trial holding it finish first"; yield break; }
            var sb = new StringBuilder();
            if (world.time < 30f) yield return Wait(30f - world.time);
            Unit foundry = null, worker = null, node = null;
            foreach (var u in world.units)
            {
                if (!Unit.Live(u) || u.team != 1) continue;
                if (foundry == null && u.Type == UnitType.Foundry) foundry = u;
                if (worker == null && u.Type == UnitType.Worker) worker = u;
            }
            if (foundry == null || worker == null) { report = "team 1 has no Foundry or no Digger"; yield break; }
            float best = float.MaxValue;
            foreach (var n in world.units)
                if (Unit.Live(n) && n.Type == UnitType.Ore && n.oreLeft > 0 && (n.pos - foundry.pos).magnitude < best) { best = (n.pos - foundry.pos).magnitude; node = n; }
            if (node == null) { report = "no ore by their Foundry"; yield break; }
            // A spot 12-16 m out from the seam, a tower of ours 14 m beyond it: the tower reaches
            // the Digger (range 20) but not the seam (the AI keeps range + 5 = 25 m clear of it).
            Vector2 at = Vector2.zero, gunAt = Vector2.zero;
            bool found = false;
            for (int i = 0; i < 16 && !found; i++)
            {
                float a = i * Mathf.PI / 8f;
                at = world.NearestReachable(worker.pos, node.pos + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * 14f);
                float out1 = (at - node.pos).magnitude;
                if (out1 < 12f || out1 > 16f) continue;
                gunAt = at + (at - node.pos).normalized * 14f;
                if ((gunAt - node.pos).magnitude < 27f || (gunAt - foundry.pos).magnitude < 8f) continue;
                found = true;
            }
            if (!found) { report = "no spot 12-16 m off their seam with room for a tower beyond it"; yield break; }
            foreach (var u in world.units)
                if (Unit.Live(u) && u.team == 1 && u.Type == UnitType.Foundry) world.Damage(u, 1e7f, u.pos, null);
            yield return Wait(0.5f);
            // Stopped on the road with its load, as a Digger is when its last Foundry falls.
            var dig = Put(UnitType.Worker, 1, at);
            dig.carrying = Unit.OrePerTrip;
            dig.harvestNode = node;
            dig.order = Order.Return;
            dig.hp = 1e5f;
            var gun = Put(UnitType.Sentinel, 0, gunAt);
            var seam = node;
            sb.AppendLine($"t {world.time:0}s: their Foundry down; a loaded Digger of theirs {(at - node.pos).magnitude:0} m off its seam, " +
                          $"our tower {(gunAt - at).magnitude:0} m from it and {(gunAt - node.pos).magnitude:0} m from the seam");
            var orders = new List<string>();
            Order last = dig.order;
            float inReach = 0f;
            for (float t = 0f; t < 25f; t += 0.5f)
            {
                yield return Wait(0.5f);
                if (!Unit.Live(dig) || !Unit.Live(gun)) break;
                if (dig.order != last) { orders.Add($"{dig.order} at +{t + 0.5f:0.0}s"); last = dig.order; }
                if (dig.Dist(gun) <= gun.def.range + dig.def.radius) inReach += 0.5f;
            }
            if (!Unit.Live(dig)) sb.AppendLine("  the Digger died");
            else if (!Unit.Live(gun)) sb.AppendLine("  the tower fell first");
            else
                sb.AppendLine($"  25 s later: {(dig.pos - at).magnitude:0.0} m from where it stopped, {dig.Dist(gun):0} m from the tower, {inReach:0.0} s of 25 in its reach, " +
                              $"{1e5f - dig.hp:0} hp taken (a Digger has {dig.def.hp:0}); orders: {(orders.Count == 0 ? "none" : string.Join(", ", orders))}; " +
                              $"{dig.order}, {(Unit.Live(dig.harvestNode) ? dig.Dist(dig.harvestNode) : -1f):0} m from {(dig.harvestNode == seam ? "its own seam" : "another seam")}, waitAtOre {dig.waitAtOre}");
            // That Digger keeps team 1 from ever losing (no Foundry, a Digger 1e5 hp strong).
            ClearSpawned();
            report = sb.ToString();
        }
    }

    public sealed class HudAllocTrial : BugTrial
    {
        float avg, peak, trim; int dropped;

        IEnumerator Start()
        {
            yield return EnsureMatch();
            if (!Ready) { report = "no match running"; yield break; }
            var player = Object.FindAnyObjectByType<PlayerController>();
            if (player == null) { report = "no PlayerController"; yield break; }
            var sb = new StringBuilder();
            HoldStatics();
            try
            {
                Unit digger = null, foundry = null;
                foreach (var u in world.units)
                {
                    if (!Unit.Live(u) || u.team != player.team) continue;
                    if (digger == null && u.Type == UnitType.Worker) digger = u;
                    if (foundry == null && u.Type == UnitType.Foundry) foundry = u;
                }
                if (digger == null || foundry == null) { report = "no Digger or Foundry of ours"; yield break; }
                player.Selection.Clear();
                yield return Measure();
                sb.AppendLine($"nothing selected: {trim:0} B a call ({dropped} calls over 32 KB left out), {avg:0} with them, {peak:0} at most (the HUD's Update alone)");
                player.SelectOnly(digger);
                yield return Measure();
                sb.AppendLine($"a Digger: {trim:0} B ({dropped} left out), {avg:0} with them, {peak:0} at most");
                foundry.queue.Clear();
                player.SelectOnly(foundry);
                yield return Measure();
                sb.AppendLine($"a Foundry, nothing queued: {trim:0} B ({dropped} left out), {avg:0} with them, {peak:0} at most");
                world.factions[player.team].ore += 3000;
                for (int i = 0; i < 5; i++) world.CmdTrain(foundry, UnitType.Worker);
                int queued = foundry.queue.Count;
                yield return Measure();
                sb.AppendLine($"a Foundry, {queued} queued ({foundry.queue.Count} left after): {trim:0} B ({dropped} left out), {avg:0} with them, {peak:0} at most");
                // Still right: one slot per queued unit, the bar moving, rebuilt when one comes out.
                var hud = Object.FindAnyObjectByType<StarForge.UI.HUDController>();
                var row = typeof(StarForge.UI.HUDController).GetField("queue", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)
                    ?.GetValue(hud) as UnityEngine.UIElements.VisualElement;
                if (row != null)
                {
                    int c0 = row.childCount, q0 = foundry.queue.Count;
                    float v0 = UnityEngine.UIElements.UQueryExtensions.Q<StarForge.UI.BarElement>(row)?.Value ?? -1f;
                    yield return Wait(1.5f);
                    float v1 = UnityEngine.UIElements.UQueryExtensions.Q<StarForge.UI.BarElement>(row)?.Value ?? -1f;
                    sb.AppendLine($"  queue row: {c0} slots for {q0} queued, bar {v0:0.00} -> {v1:0.00} over 1.5 s");
                    for (float w = 0f; w < 40f && foundry.queue.Count >= q0; w += 0.25f) yield return Wait(0.25f);
                    yield return null;
                    yield return null;
                    sb.AppendLine($"  once one came out: {row.childCount} slots for {foundry.queue.Count} queued, bar " +
                                  $"{UnityEngine.UIElements.UQueryExtensions.Q<StarForge.UI.BarElement>(row)?.Value ?? -1f:0.00}");
                }
                foundry.queue.Clear();
                // A Mech Bay researching: the row is its bar and the upgrade's name.
                var bay = Put(UnitType.MechBay, player.team, foundry.pos + new Vector2(22f, 0f));
                world.CompleteConstruction(bay);   // registered as its side's bay, as a finished build is (research ticks only there)
                world.factions[player.team].ore += 5000;
                bool started = false;
                for (int u = 0; u < (int)MechUpgrade.Count && !started; u++)
                    if ((MechUpgrade)u != MechUpgrade.Hardpoint) started = world.CmdMechUpgrade(bay, (MechUpgrade)u);
                player.SelectOnly(bay);
                yield return Measure();
                sb.AppendLine($"a Mech Bay researching ({(started ? "started" : "refused")}): {trim:0} B ({dropped} left out), {avg:0} with them, {peak:0} at most");
                if (row != null && started)
                {
                    float r0 = UnityEngine.UIElements.UQueryExtensions.Q<StarForge.UI.BarElement>(row)?.Value ?? -1f;
                    int rc = row.childCount;
                    yield return Wait(2f);
                    float r1 = UnityEngine.UIElements.UQueryExtensions.Q<StarForge.UI.BarElement>(row)?.Value ?? -1f;
                    var F = world.factions[player.team];
                    F.researchLeft = 0.01f;
                    for (float w = 0f; w < 5f && F.researching >= 0; w += 0.1f) yield return Wait(0.1f);
                    yield return null;
                    yield return null;
                    sb.AppendLine($"  research row: {rc} row(s), bar {r0:0.00} -> {r1:0.00} over 2 s; once done: {row.childCount} row(s), researching {F.researching}");
                }
                player.Selection.Clear();
            }
            finally { ReleaseStatics(); }
            report = sb.ToString();
        }

        /// <summary>180 frames after 10 to settle. The whole frame's count is mostly the Editor's
        /// own (28-60 KB a frame, nothing selected above a Foundry), so the HUD is measured
        /// alone: its Update called once more each frame, the bytes this thread allocated
        /// across that call (the call itself, by reflection, is in the nothing-selected line).</summary>
        IEnumerator Measure()
        {
            var hud = Object.FindAnyObjectByType<StarForge.UI.HUDController>();
            var update = typeof(StarForge.UI.HUDController).GetMethod("Update",
                System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
            for (int i = 0; i < 10; i++) yield return null;
            double sum = 0; peak = 0f;
            int n = 0;
            var deltas = new System.Collections.Generic.List<long>(180);
            for (int i = 0; i < 180; i++)
            {
                yield return null;
                if (hud == null || update == null) continue;
                // Mono's heap in use across the call (GC.GetAllocatedBytesForCurrentThread reads
                // 0 on Mono); a collection inside the call shows as a drop and is skipped.
                long before = UnityEngine.Profiling.Profiler.GetMonoUsedSizeLong();
                update.Invoke(hud, null);
                long d = UnityEngine.Profiling.Profiler.GetMonoUsedSizeLong() - before;
                if (d < 0) continue;
                sum += d;
                n++;
                deltas.Add(d);
                peak = Mathf.Max(peak, d);
            }
            avg = n > 0 ? (float)(sum / n) : -1f;
            // The reading leaves out calls over 32 KB: the heap is the Editor's, and another thread's allocation
            // landing inside one call put 100-930 KB steps into single calls (2026-12-08), swamping the average.
            // Not a median: the heap moves in 4 KB blocks, so a call making a few hundred bytes mostly reads 0.
            // 32 KB keeps the old bug in view (a Foundry with five queued made ~5.8 KB a frame).
            double kept = 0; dropped = 0;
            foreach (var d in deltas) { if (d > 32768) dropped++; else kept += d; }
            trim = n > dropped ? (float)(kept / (n - dropped)) : -1f;
            if (hud == null || update == null) avg = peak = trim = -1f;
        }
    }

    public sealed class HoldPauseTrial : BugTrial
    {
        IEnumerator Start()
        {
            yield return EnsureMatch();
            if (!Ready) { report = "no match running"; yield break; }
            var boot = GameBootstrap.Instance;
            if (boot.State != MatchState.Playing) { report = $"match is {boot.State}, not Playing"; yield break; }
            var sb = new StringBuilder();
            HoldStatics();
            boot.TogglePause();
            yield return new WaitForSecondsRealtime(0.3f);
            ReleaseStatics();
            sb.AppendLine($"paused during a hold: {boot.State}, timeScale {Time.timeScale:0.##} after the release (want Paused, 0)");
            HoldStatics();
            boot.TogglePause();
            yield return new WaitForSecondsRealtime(0.3f);
            ReleaseStatics();
            sb.AppendLine($"resumed during a hold: {boot.State}, timeScale {Time.timeScale:0.##} after the release (want Playing, {boot.Speed:0.##})");
            Time.timeScale = 6f;   // someone else's speed (a duel's 6x) at the hold
            HoldStatics();
            yield return new WaitForSecondsRealtime(0.3f);
            ReleaseStatics();
            sb.AppendLine($"held at someone else's 6x: timeScale {Time.timeScale:0.##} after the release (want 6)");
            Time.timeScale = boot.Speed;
            HoldStatics();
            boot.Surrender();
            yield return new WaitForSecondsRealtime(0.3f);
            ReleaseStatics();
            sb.AppendLine($"match ended during a hold: {boot.State}, timeScale {Time.timeScale:0.##} after the release (want Ended, 1; restart play after this)");
            report = sb.ToString();
        }
    }

    public sealed class DesertersTrial : BugTrial
    {
        IEnumerator Start()
        {
            yield return EnsureMatch();
            if (!Ready) { report = "no match running"; yield break; }
            var ai = GameBootstrap.Instance.AI;
            if (ai == null) { report = "no opponent AI"; yield break; }
            var sb = new StringBuilder();
            var rng = new System.Random(4242);
            HoldStatics();
            try
            {
                // Theirs in sight of the AI.
                if (!FindField(rng, out var b, out var d)) { report = "no open field found"; yield break; }
                var group = new List<Unit>();
                for (int i = 0; i < 6; i++)
                {
                    float a = i * 2.39996f, r = 1.1f * Mathf.Sqrt(i + 0.5f);
                    group.Add(Put(UnitType.Trooper, 0, b + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * r));
                }
                int broke = world.Desert(0, b, group, 6);
                var eye = Put(UnitType.Trooper, 1, b + d * 12f);
                world.CmdHold(new List<Unit> { eye });
                yield return Wait(0.5f);
                ai.Perception.Update(0.1f);
                int seen = 0;
                foreach (var u in group) if (Unit.Live(u) && u.deserted && world.Visible(1, u.pos)) seen++;
                int remembered = 0;
                foreach (var r in ai.Perception.Enemies) if (r.type == UnitType.Trooper && (r.pos - b).magnitude < 15f) remembered++;
                sb.AppendLine($"their deserters in sight: {broke} broke, {seen} in team 1's sight; Perception remembers {remembered} Troopers there, enemy army {ai.Perception.Snap.eArmyValue:0}");

                // Ours taken off outright (no Kill): the prune is all that sees them go.
                var M = world.MoraleOf(0);
                float goneBefore = M.desertersGoneAt;
                foreach (var u in group) Remove(u);
                Remove(eye);
                yield return Wait(0.5f);
                sb.AppendLine($"  taken off outright: {M.deserters.Count} on the list, desertersGoneAt {(M.desertersGoneAt > goneBefore ? $"set at {M.desertersGoneAt:0} s" : $"unchanged ({M.desertersGoneAt:0})")}");

                // Four from the middle of a knot of 24 holding riflemen, at 8x.
                if (!FindField(rng, out var kb, out _)) { report = sb + "no second field"; yield break; }
                var knot = new List<Unit>();
                for (int i = 0; i < 24; i++)
                {
                    float a = i * 2.39996f, r = 0.9f * Mathf.Sqrt(i + 0.5f);
                    knot.Add(Put(UnitType.Trooper, 0, kb + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * r));
                }
                world.CmdHold(knot);
                yield return Wait(1f);
                var inner = knot.GetRange(0, 4);
                int ran = world.Desert(0, kb, inner, 4);
                Time.timeScale = 8f;
                var settled = new Dictionary<Unit, float>();
                float t0 = world.time;
                while (world.time - t0 < 60f && settled.Count < ran)
                {
                    yield return null;
                    foreach (var u in inner)
                        if (Unit.Live(u) && u.deserted && !u.fleeing && !settled.ContainsKey(u)) settled[u] = world.time - t0;
                }
                Vector2 camp = world.MoraleOf(0).camp;
                var where = new List<string>();
                int inCamp = 0;
                foreach (var u in inner)
                {
                    if (!Unit.Live(u)) { where.Add("dead"); continue; }
                    if (!settled.TryGetValue(u, out float at)) { where.Add($"still fleeing, {(u.pos - camp).magnitude:0} m from camp"); continue; }
                    float fromCamp = (u.pos - camp).magnitude;
                    if (fromCamp < 10f) inCamp++;
                    where.Add($"{at:0} s, {fromCamp:0} m from camp, {(u.pos - kb).magnitude:0} m from the knot");
                }
                sb.AppendLine($"knot of 24 at 8x, {ran} broke from its middle: {inCamp} settled in the camp; {string.Join("; ", where)}");

                // One settled whose spot cannot be reached: our Foundry's middle (inside its footprint).
                Unit foundry = null;
                foreach (var u in world.units) if (Unit.Live(u) && u.team == 0 && u.Type == UnitType.Foundry) { foundry = u; break; }
                Unit one = null;
                foreach (var u in inner) if (Unit.Live(u) && u.deserted && !u.fleeing) { one = u; break; }
                if (foundry != null && one != null)
                {
                    one.orderPos = foundry.pos;
                    float t1 = world.time;
                    yield return Wait(40f);
                    bool gaveUp = (one.orderPos - foundry.pos).sqrMagnitude > 0.01f;
                    sb.AppendLine($"settled one sent a spot inside our Foundry: 40 s later {(gaveUp ? $"took a new spot {(one.orderPos - one.pos).magnitude:0.0} m from where it stands, {(one.pos - foundry.pos).magnitude:0} m from the Foundry's middle" : $"still after the old one, {one.Dist(foundry):0} m from it")}");
                }
                ClearSpawned();
            }
            finally { ReleaseStatics(); }
            report = sb.ToString();
        }
    }

    public sealed class MineSoundTrial : BugTrial
    {
        IEnumerator Start()
        {
            yield return EnsureMatch();
            if (!Ready) { report = "no match running"; yield break; }
            var audio = Object.FindAnyObjectByType<AudioDirector>();
            if (audio == null || audio.bank.mine == null || audio.bank.mine.Length == 0) { report = "no AudioDirector or no mining takes"; yield break; }
            var takes = new HashSet<AudioClip>(audio.bank.mine);
            var sb = new StringBuilder();
            HoldStatics();
            try
            {
                if (world.time < 25f) yield return Wait(25f - world.time);
                for (int pass = 0; pass < 2; pass++)
                {
                    bool partLoad = pass == 1;
                    int frames = 0, audible = 0, mining = 0;
                    float t0 = world.time;
                    while (world.time - t0 < 20f)
                    {
                        yield return null;
                        frames++;
                        foreach (var u in world.units)
                        {
                            if (!Unit.Live(u) || u.team != 0 || u.Type != UnitType.Worker || u.order != Order.Harvest) continue;
                            if (partLoad && u.carrying < 4) u.carrying = 4;   // a part load in the pack while it mines
                            if (u.working) mining++;
                        }
                        foreach (var src in Object.FindObjectsByType<AudioSource>())
                            if (src.isPlaying && src.clip != null && takes.Contains(src.clip)) { audible++; break; }
                    }
                    sb.AppendLine($"{(partLoad ? "part load" : "empty load")}: a mining take playing in {100f * audible / Mathf.Max(1, frames):0}% of {frames} frames ({mining / Mathf.Max(1, frames):0.0} Diggers mining a frame)");
                }
            }
            finally { ReleaseStatics(); }
            report = sb.ToString();
        }
    }

    public sealed class PurgeEndTrial : BugTrial
    {
        IEnumerator Start()
        {
            yield return EnsureMatch();
            if (!Ready) { report = "no match running"; yield break; }
            var boot = GameBootstrap.Instance;
            report = "staging MoraleTrials.Punish: " + MoraleTrials.Punish();
            float waited = 0f;
            while (waited < 120f && !world.Purging(0)) { yield return new WaitForSecondsRealtime(0.25f); waited += 0.25f; }
            if (!world.Purging(0)) { report = "the purge never came on in 120 s"; yield break; }
            yield return new WaitForSecondsRealtime(0.5f);
            var brain = boot.MechBrains[0];
            string before = $"purge on, punishing {brain.Punishing}, {world.MoraleOf(0).deserters.Count} deserters";
            boot.Surrender();
            yield return new WaitForSecondsRealtime(2f);
            report = $"{before}; 2 s after the match ended: purge {(world.Purging(0) ? "on" : "off")}, punishing {brain.Punishing}, " +
                     $"{world.MoraleOf(0).deserters.Count} deserters, {boot.State} (restart play now)";
        }
    }

    public sealed class DeserterJamTrial : BugTrial
    {
        IEnumerator Start()
        {
            yield return EnsureMatch();
            if (!Ready) { report = "no match running"; yield break; }
            var sb = new StringBuilder();
            var rng = new System.Random(7311);
            HoldStatics();
            try
            {
                world.MoraleOf(0);
                Vector2 c = Vector2.zero;
                bool ok = false;
                for (int i = 0; i < 12 && !ok; i++)
                {
                    if (!FindField(rng, out c, out _)) break;
                    ok = (c - map.StartPos(0)).magnitude > 40f;
                }
                if (!ok) { report = "no open field 40+ m from our base"; yield break; }
                var d = Put(UnitType.Trooper, 0, c);
                world.CmdHold(new List<Unit> { d });
                yield return Wait(1.5f);
                int ran = world.Desert(0, c, new List<Unit> { d }, 1);
                // Held where it stands on a good path: its agent cannot pick up speed. Riflemen
                // round it gave way and non-carving posts let it through (Trooper avoidance steers
                // round), so neither staged a jam.
                if (d.agent != null) { d.agent.acceleration = 0f; d.agent.velocity = Vector3.zero; }
                Vector2 camp = world.MoraleOf(0).camp;
                Time.timeScale = 8f;
                float t0 = world.time, settledAt = -1f;
                int asks = 0;
                bool wasPending = false;
                while (world.time - t0 < 60f)
                {
                    yield return null;
                    if (!Unit.Live(d)) break;
                    bool pending = d.agent != null && d.agent.enabled && d.agent.pathPending;
                    if (pending && !wasPending) asks++;
                    wasPending = pending;
                    if (!d.fleeing) { settledAt = world.time - t0; break; }
                }

                sb.AppendLine($"held still on its path (no acceleration), {(c - camp).magnitude:0} m from the camp: {ran} deserted; " +
                              (settledAt >= 0f ? $"settled after {settledAt:0.0} s, {(d.pos - c).magnitude:0.0} m from where it stood" : $"still fleeing after 60 s, {(d.pos - c).magnitude:0.0} m from where it stood") +
                              $"; path requests seen {asks}");
                ClearSpawned();
            }
            finally { ReleaseStatics(); }
            report = sb.ToString();
        }
    }

    public sealed class CampDriftTrial : BugTrial
    {
        IEnumerator Start()
        {
            yield return EnsureMatch();
            if (!Ready) { report = "no match running"; yield break; }
            var sb = new StringBuilder();
            var rng = new System.Random(5519);
            HoldStatics();
            try
            {
                if (!FindField(rng, out var b, out _)) { report = "no open field found"; yield break; }
                var group = new List<Unit>();
                for (int i = 0; i < 3; i++) group.Add(Put(UnitType.Trooper, 0, b + new Vector2(i * 1.5f, 0f)));
                yield return Wait(0.5f);
                world.Desert(0, b, group, 3);
                foreach (var u in group) u.hp = 1e4f;
                Time.timeScale = 8f;
                float t0 = world.time;
                while (world.time - t0 < 90f)
                {
                    yield return null;
                    bool all = true;
                    foreach (var u in group) if (Unit.Live(u) && u.fleeing) all = false;
                    if (all) break;
                }
                Vector2 camp = world.MoraleOf(0).camp;
                var spot = new Dictionary<Unit, Vector2>();
                foreach (var u in group) if (Unit.Live(u) && !u.fleeing) spot[u] = u.orderPos;
                if (spot.Count == 0) { report = "none settled in 90 s"; yield break; }
                Time.timeScale = 3f;
                int raids = 0;
                for (float t = 0f; t < 60f; t += 4f)
                {
                    Vector2 dir = Random.insideUnitCircle.normalized;
                    var raider = Put(UnitType.Trooper, 1, world.NearestReachable(camp, camp + dir * 22f));
                    world.CmdHold(new List<Unit> { raider });
                    Unit hit = null;
                    foreach (var u in spot.Keys) if (Unit.Live(u)) { hit = u; break; }
                    if (hit != null) { world.Damage(hit, 1f, hit.Ground, raider); raids++; }
                    yield return Wait(1.5f);
                    Remove(raider);
                    yield return Wait(2.5f);
                }
                yield return Wait(10f);
                float drift = 0f, away = 0f;
                foreach (var kv in spot)
                {
                    if (!Unit.Live(kv.Key)) continue;
                    drift = Mathf.Max(drift, (kv.Key.orderPos - kv.Value).magnitude);
                    away = Mathf.Max(away, (kv.Key.pos - kv.Value).magnitude);
                }
                sb.AppendLine($"{spot.Count} settled in the camp, {raids} raids 4 s apart: spots moved at most {drift:0.0} m; 10 s after, at most {away:0.0} m from their first spots");
                ClearSpawned();
            }
            finally { ReleaseStatics(); }
            report = sb.ToString();
        }
    }

    [NoAutoStaticsCleanup]
    public sealed class HiddenLastTrial : BugTrial
    {
        public static bool FarFromAI;

        IEnumerator Start()
        {
            yield return EnsureMatch();
            if (!Ready) { report = "no match running"; yield break; }
            if (Commander.Suspended) { report = "the opponent AI is silenced: let the trial holding it finish first"; yield break; }
            // The spot furthest from every ore field and both base sites that takes a Bunkhouse.
            Vector2 a = map.StartPos(0), b = map.StartPos(1), hide = a;
            float best = -1f, size = world.MapSize;
            for (float x = 12f; x < size - 12f; x += 6f)
                for (float z = 12f; z < size - 12f; z += 6f)
                {
                    var p = new Vector2(x, z);
                    float d = Mathf.Min((p - a).magnitude, (p - b).magnitude);
                    foreach (var n in world.units)
                        if (Unit.Live(n) && n.Type == UnitType.Ore) d = Mathf.Min(d, (n.pos - p).magnitude);
                    if (FarFromAI) { if (d < 40f) continue; d = (p - b).magnitude; }
                    if (d <= best || !world.CanPlace(UnitType.Bunkhouse, p)) continue;
                    var q = world.NearestReachable(b, p);
                    if ((q - p).sqrMagnitude > 6f * 6f) continue;
                    best = d; hide = p;
                }
            if (best < 0f) { report = "no hiding place found"; yield break; }
            var hidden = world.Spawn(UnitType.Bunkhouse, 0, hide, true);
            foreach (var u in world.units)
                if (Unit.Live(u) && u.team == 0 && u != hidden && u.Type != UnitType.Ore) world.Damage(u, 1e7f, u.pos, null);
            for (int i = 0; i < 12; i++) world.Spawn(UnitType.Trooper, 1, b + new Vector2((i % 4) * 2f - 3f, (i / 4) * 2f + 8f), true);
            world.factions[1].ore += 3000;
            float t0 = world.time, seenAt = -1f;
            Time.timeScale = 8f;
            while (world.time - t0 < 900f && world.winner < 0)
            {
                yield return null;
                if (seenAt < 0f && world.Visible(1, hide)) seenAt = world.time - t0;
            }
            Time.timeScale = 1f;
            var ai = GameBootstrap.Instance.AI;
            report = $"hidden Bunkhouse {(FarFromAI ? $"{best:0} m from the AI's base" : $"{best:0} m from the nearest ore field or base site")}, ({hide.x:0},{hide.y:0}); " +
                     (seenAt >= 0f ? $"first seen by the AI after {seenAt:0} s; " : "never seen by the AI; ") +
                     (world.winner >= 0 ? $"match over after {world.time - t0:0} s, winner {world.winner}" : $"no winner after {world.time - t0:0} s (Bunkhouse {(Unit.Live(hidden) ? "standing" : "down")})") +
                     $"; AI waves {ai.Dbg.waves}, last {ai.Dbg.wave} (restart play now)";
        }
    }

    public sealed class MinedOutTrial : BugTrial
    {
        IEnumerator Start()
        {
            yield return EnsureMatch();
            if (!Ready) { report = "no match running"; yield break; }
            var sb = new StringBuilder();
            HoldStatics();
            try
            {
                if (world.time < 20f) yield return Wait(20f - world.time);
                var F = world.factions[0];
                var diggers = new List<Unit>();
                foreach (var u in world.units)
                    if (Unit.Live(u) && u.team == 0 && u.Type == UnitType.Worker) { diggers.Add(u); u.carrying = 4; if (u.order != Order.Harvest) world.CmdHarvest(new List<Unit> { u }, world.NearestFreeNode(u.pos, 0)); }
                int bank = F.ore;
                var ore = new List<Unit>();
                foreach (var n in world.units) if (Unit.Live(n) && n.Type == UnitType.Ore) ore.Add(n);
                foreach (var n in ore) world.Deplete(n);
                yield return Wait(30f);
                int held = 0, idleHolding = 0;
                foreach (var u in diggers) if (Unit.Live(u)) { held += u.carrying; if (u.order == Order.Idle && u.carrying > 0) idleHolding++; }
                sb.AppendLine($"{ore.Count} ore nodes gone with {diggers.Count} Diggers carrying 4 each: 30 s later {F.ore - bank} ore brought in, {held} still carried, {idleHolding} standing idle with a load");
            }
            finally { ReleaseStatics(); }
            report = sb.ToString();
        }
    }

    public sealed class ProngHomeTrial : BugTrial
    {
        IEnumerator Start()
        {
            yield return EnsureMatch();
            if (!Ready) { report = "no match running"; yield break; }
            if (Commander.Suspended) { report = "the opponent AI is silenced: let the trial holding it finish first"; yield break; }
            var ai = GameBootstrap.Instance.AI;
            var bf = System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic;
            var prongF = typeof(Commander).GetField("prong", bf);
            if (prongF == null) { report = "no prong field"; yield break; }
            var prong = (List<Unit>)prongF.GetValue(ai);
            bool eval = AIEvalRunner.Pending;   // inside an evaluation game: its speed is its own
            if (!eval)
            {
                // Out of an evaluation: make a prong likely -- one splits off a wave only with army to
                // spare (1.6x the push threshold) and then at 0.25 + 0.5 x its taste for raids.
                ai.Personality.raidTaste = 1f;
                Vector2 h = map.StartPos(1);
                for (int i = 0; i < 30; i++) world.Spawn(UnitType.Trooper, 1, world.NearestReachable(h, h + new Vector2((i % 6) * 2f - 5f, 10f + (i / 6) * 2f)), true);
                Time.timeScale = 8f;
            }
            world.factions[1].ore += 4000;
            float t0 = world.time;
            if (!eval)
            {
                // Splitting one needs two targets 25+ m apart, which a lone starting base does not
                // give (six tries, no prong): once a wave is on, four of it are made its prong, as
                // StartWave does (out of main, prongOn, prongAt 60 m off, ordered there). Their base
                // is made to hold, or the wave ended the match first.
                foreach (var u in world.units) if (Unit.Live(u) && u.team == 0 && u.def.building) u.hp = 1e6f;
                var waveOnF = typeof(Commander).GetField("waveOn", bf);
                while (world.time - t0 < 600f && world.winner < 0 && !(bool)waveOnF.GetValue(ai)) yield return null;
                var mainL = (List<Unit>)typeof(Commander).GetField("main", bf).GetValue(ai);
                // Away from home first: staging by its base, the army there beat the raid on the spot
                // and nothing was called home.
                Vector2 hm = map.StartPos(1);
                for (float w = 0f; w < 200f && world.winner < 0; w += 0.5f)
                {
                    Vector2 mc = Vector2.zero; int k = 0;
                    foreach (var u in mainL) if (Unit.Live(u)) { mc += u.pos; k++; }
                    if (k > 0 && (mc / k - hm).magnitude > 75f) break;
                    yield return Wait(0.5f);
                }
                var picked = new List<Unit>();
                for (int i = mainL.Count - 1; i >= 0 && picked.Count < 4; i--)
                    if (Unit.Live(mainL[i]) && mainL[i].Type != UnitType.Mauler) { picked.Add(mainL[i]); mainL.RemoveAt(i); }
                prong.Clear();
                prong.AddRange(picked);
                Vector2 c = Vector2.zero;
                foreach (var u in picked) c += u.pos;
                c /= Mathf.Max(1, picked.Count);
                Vector2 side = new Vector2(-(map.StartPos(0) - c).y, (map.StartPos(0) - c).x).normalized;
                Vector2 prongAt = world.NearestReachable(c, c + side * 60f);
                typeof(Commander).GetField("prongOn", bf).SetValue(ai, prong.Count >= 2);
                typeof(Commander).GetField("prongAt", bf).SetValue(ai, prongAt);
                world.CmdMove(picked, prongAt, true);
            }
            while (world.time - t0 < 1200f && world.winner < 0 && prong.Count < 2) yield return null;
            if (prong.Count < 2) { if (!eval) Time.timeScale = 1f; report = $"no prong of 2+ in {world.time - t0:0} s (winner {world.winner})"; yield break; }
            yield return Wait(3f);   // its order given and on its way
            if (prong.Count < 2) { if (!eval) Time.timeScale = 1f; report = "the prong was folded back within 3 s"; yield break; }
            var those = new List<Unit>(prong);
            var mainF = typeof(Commander).GetField("main", bf);
            var rest = new List<Unit>();
            if (mainF != null) foreach (var u in (List<Unit>)mainF.GetValue(ai)) if (Unit.Live(u) && !those.Contains(u)) rest.Add(u);
            Vector2 home = map.StartPos(1);
            Vector2 raidAt = world.NearestReachable(home, home + new Vector2(0f, -18f));
            var fromP = new Dictionary<Unit, float>();
            foreach (var u in those) fromP[u] = (u.pos - raidAt).magnitude;
            // A raid on its base, worth more than it lets pass.
            var raiders = new List<Unit>();
            for (int i = 0; i < 14; i++) raiders.Add(world.Spawn(UnitType.Trooper, 0, world.NearestReachable(home, raidAt + new Vector2((i % 5) * 2f - 4f, -(i / 5) * 2f)), true));
            // Standing where they are: a raid that walks about moves the point it is met at, and the
            // order goes out again on a later pass anyway (it reached the prong that way, 3 of 3 runs).
            world.CmdHold(raiders);
            // Ordered to the raid at any moment of the next 25 s (once it is beaten the army is sent
            // on, so a look at the end alone missed the call home).
            var sent = new HashSet<Unit>();
            var closest = new Dictionary<Unit, float>();
            for (float t = 0f; t < 25f; t += 0.25f)
            {
                yield return Wait(0.25f);
                foreach (var u in those) Sample(u);
                foreach (var u in rest) Sample(u);
            }
            void Sample(Unit u)
            {
                if (!Unit.Live(u)) return;
                if ((u.orderPos - raidAt).magnitude < 25f && (u.order == Order.AttackMove || u.order == Order.Move || u.order == Order.Attack)) sent.Add(u);
                float d = (u.pos - raidAt).magnitude;
                if (!closest.TryGetValue(u, out float c) || d < c) closest[u] = d;
            }
            if (!eval) Time.timeScale = 1f;
            report = $"prong of {those.Count} at {world.time - t0:0} s, {Avg(fromP):0} m from the raid on average when it came; in the next 25 s: prong {Toward(those, sent, closest, fromP)}; " +
                     $"rest of the army ({rest.Count}) {Toward(rest, sent, closest, null)}; prong list now {prong.Count}";
        }

        static string Toward(List<Unit> us, HashSet<Unit> sent, Dictionary<Unit, float> closest, Dictionary<Unit, float> from)
        {
            int n = 0, s = 0, closed = 0;
            foreach (var u in us)
            {
                if (!closest.ContainsKey(u)) continue;
                n++;
                if (sent.Contains(u)) s++;
                if (from != null && from.TryGetValue(u, out float f0) && closest[u] < f0 - 10f) closed++;
            }
            return from != null ? $"{s} of {n} ordered to the raid, {closed} closed 10+ m on it" : $"{s} of {n} ordered to the raid";
        }

        static float Avg(Dictionary<Unit, float> d) { float s = 0f; foreach (var v in d.Values) s += v; return d.Count > 0 ? s / d.Count : 0f; }
    }

    public sealed class BayPingTrial : BugTrial
    {
        IEnumerator Start()
        {
            yield return EnsureMatch();
            if (!Ready) { report = "no match running"; yield break; }
            var sb = new StringBuilder();
            var rng = new System.Random(2207);
            HoldStatics();
            Unit mech = null;
            try
            {
                if (!FindField(rng, out var b, out var d)) { report = "no open field found"; yield break; }
                mech = world.TrialMech(0, MechParts.Generate(4242u), b, 0f, false, true);
                yield return Wait(1f);
                var pings = new List<(string text, Vector3 pos)>();
                ListenWhileHeld(e => { if (e.kind == GameEventKind.MechAdvice && e.team == 0) pings.Add((e.text, e.pos)); });
                foreach (int side in new[] { 1, 0 })
                {
                    if (!FindField(rng, out var at, out _)) continue;
                    var bay = Put(UnitType.MechBay, side, at);
                    yield return Wait(0.5f);
                    int before = pings.Count;
                    Vector3 bayAt = bay.Ground;
                    world.Damage(bay, 1e7f, bay.pos, null);
                    yield return Wait(1f);
                    if (pings.Count == before) { sb.AppendLine($"{(side == 1 ? "their" : "our")} bay down: no comms line"); continue; }
                    var p = pings[pings.Count - 1];
                    var flat = new Vector2(p.pos.x - bayAt.x, p.pos.z - bayAt.z);
                    sb.AppendLine($"{(side == 1 ? "their" : "our")} bay down at ({bayAt.x:0},{bayAt.z:0}): \"{p.text.Substring(0, Mathf.Min(30, p.text.Length))}...\" pinged at ({p.pos.x:0},{p.pos.z:0}), {flat.magnitude:0} m from the bay");
                }
            }
            finally
            {
                if (Unit.Live(mech)) mech.BeginDeath();
                ReleaseStatics();
            }
            report = sb.ToString();
        }
    }

    public sealed class MechWreckMatTrial : BugTrial
    {
        IEnumerator Start()
        {
            yield return EnsureMatch();
            if (!Ready) { report = "no match running"; yield break; }
            HoldStatics();
            try
            {
                Vector2 at = world.NearestReachable(map.StartPos(0), map.StartPos(0) + new Vector2(14f, 14f));
                var mech = world.TrialMech(0, MechParts.Generate(777u), at, 0f, false);
                yield return Wait(2f);
                world.Damage(mech, 1e7f, mech.pos, null);
                yield return Wait(3f);
                var names = new List<string>();
                foreach (var wreck in Object.FindObjectsByType<MechWreck>())
                    foreach (var box in wreck.GetComponentsInChildren<BoxCollider>())
                        names.Add(box.sharedMaterial == null ? "none (destroyed or unset)" : box.sharedMaterial.name);
                report = names.Count == 0 ? "no Mech wreck found" : $"Mech wreck box material: {string.Join(", ", names)}";
            }
            finally { ReleaseStatics(); }
        }
    }

    public sealed class PenJamTrial : BugTrial
    {
        IEnumerator Start()
        {
            yield return EnsureMatch();
            if (!Ready) { report = "no match running"; yield break; }
            var sb = new StringBuilder();
            var rng = new System.Random(6151);
            HoldStatics();
            var walls = new List<GameObject>();
            try
            {
                Vector2 c = Vector2.zero, d = Vector2.right;
                bool ok = false;
                for (int i = 0; i < 12 && !ok; i++)
                {
                    if (!FindField(rng, out c, out _)) break;
                    ok = (c - map.StartPos(0)).magnitude > 45f;
                }
                if (!ok) { report = "no open field 45+ m from our base"; yield break; }
                // The gap is the pen's only way out, so whichever way it faces the path runs through it.
                d = (map.StartPos(0) - c).normalized;
                Vector2 side = new Vector2(-d.y, d.x);
                const float half = 4f, gap = 3f, thick = 0.6f;
                void Wall(Vector2 mid, Vector2 along, float len)
                {
                    var go = new GameObject("PenWall");
                    go.transform.position = map.Ground(mid) + Vector3.up * 1f;
                    go.transform.rotation = Quaternion.LookRotation(new Vector3(along.x, 0f, along.y));
                    var ob = go.AddComponent<UnityEngine.AI.NavMeshObstacle>();
                    ob.shape = UnityEngine.AI.NavMeshObstacleShape.Box;
                    ob.size = new Vector3(thick, 3f, len);
                    ob.carving = true;
                    ob.carveOnlyStationary = false;
                    walls.Add(go);
                }
                Wall(c - d * half, side, 2f * half + thick);                 // back
                Wall(c + side * half, d, 2f * half + thick);                 // sides
                Wall(c - side * half, d, 2f * half + thick);
                float seg = half - gap * 0.5f;                               // front, with the gap in its middle
                Wall(c + d * half + side * (gap * 0.5f + seg * 0.5f), side, seg + thick);
                Wall(c + d * half - side * (gap * 0.5f + seg * 0.5f), side, seg + thick);
                var plug = Put(UnitType.Mauler, 0, c + d * (half + 0.2f));
                world.CmdHold(new List<Unit> { plug });
                var t = Put(UnitType.Trooper, 0, c);
                world.CmdHold(new List<Unit> { t });
                yield return Wait(2f);
                int ran = world.Desert(0, c, new List<Unit> { t }, 1);
                Time.timeScale = 8f;
                float t0 = world.time, settledAt = -1f;
                int asks = 0; bool was = false; float maxMoved = 0f;
                // Corner changes while it stands still (moved under 1 m over the last 2 s): each one
                // restarts the stall's best, so a corner flickering in a jam could keep it fleeing.
                var cornerF = typeof(Unit).GetField("fleeCorner", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
                Vector2 lastCorner = (Vector2)cornerF.GetValue(t);
                var trail = new Queue<(float time, Vector2 pos)>();
                int stillRebases = 0; float stillTime = 0f;
                while (world.time - t0 < 90f)
                {
                    yield return null;
                    if (!Unit.Live(t)) break;
                    trail.Enqueue((world.time, t.pos));
                    while (trail.Count > 0 && world.time - trail.Peek().time > 2f) trail.Dequeue();
                    bool still = world.time - t0 > 2f && trail.Count > 0 && (t.pos - trail.Peek().pos).magnitude < 1f;
                    var corner = (Vector2)cornerF.GetValue(t);
                    if (still) stillTime += Time.deltaTime > 0f ? Mathf.Min(0.1f, Time.deltaTime * Time.timeScale) : 0f;
                    if ((corner - lastCorner).sqrMagnitude > 1f) { if (still) stillRebases++; lastCorner = corner; }
                    bool pending = t.agent != null && t.agent.enabled && t.agent.pathPending;
                    if (pending && !was) asks++;
                    was = pending;
                    maxMoved = Mathf.Max(maxMoved, (t.pos - c).magnitude);
                    if (!t.fleeing) { settledAt = world.time - t0; break; }
                }
                bool inPen = (t.pos - c).magnitude < half;
                Vector2 campAt = world.MoraleOf(0).camp;
                sb.AppendLine($"penned {(c - campAt).magnitude:0} m from the camp, its gap held by a Mauler ({(plug.pos - c).magnitude:0.0} m from the middle at the end): {ran} deserted; " +
                              (settledAt >= 0f ? $"settled after {settledAt:0.0} s" : "still fleeing after 90 s") +
                              $", {(inPen ? "in the pen" : "out of the pen")} ({(t.pos - c).magnitude:0.0} m from where it stood, at most {maxMoved:0.0}); path requests seen {asks}; corner changes while it stood still {stillRebases} in {stillTime:0.0} s");
                ClearSpawned();
            }
            finally
            {
                foreach (var w in walls) if (w != null) Object.Destroy(w);
                ReleaseStatics();
            }
            report = sb.ToString();
        }
    }

    public sealed class FleeTraceTrial : BugTrial
    {
        IEnumerator Start()
        {
            yield return EnsureMatch();
            if (!Ready) { report = "no match running"; yield break; }
            var sb = new StringBuilder();
            var rng = new System.Random(8821);
            var stallF = typeof(Unit).GetField("fleeStall", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
            HoldStatics();
            var walls = new List<GameObject>();
            try
            {
                for (int field = 0; field < 3; field++)
                {
                    Vector2 c = Vector2.zero; bool ok = false;
                    for (int i = 0; i < 12 && !ok; i++) { if (!FindField(rng, out c, out _)) break; ok = (c - map.StartPos(0)).magnitude > 60f; }
                    if (!ok) { sb.AppendLine($"field {field + 1}: none 60+ m from our base"); continue; }
                    var group = new List<Unit>();
                    var kinds = field == 2 ? new[] { UnitType.Trooper, UnitType.Mauler, UnitType.Skimmer } : new[] { UnitType.Trooper, UnitType.Trooper, UnitType.Trooper };
                    for (int i = 0; i < 3; i++) group.Add(Put(kinds[i], 0, c + new Vector2(i * 3f, 0f)));
                    yield return Wait(0.5f);
                    world.Desert(0, c, group, 3);
                    Vector2 camp = world.MoraleOf(0).camp;
                    Time.timeScale = 8f;
                    int ticks = 0, inf = 0; float maxStall = 0f, t0 = world.time; bool walled = false;
                    while (world.time - t0 < 120f)
                    {
                        yield return null;
                        bool any = false;
                        foreach (var u in group)
                        {
                            if (!Unit.Live(u) || !u.fleeing) continue;
                            any = true;
                            ticks++;
                            if (u.agent != null && u.agent.enabled && u.agent.hasPath && float.IsInfinity(u.agent.remainingDistance)) inf++;
                            maxStall = Mathf.Max(maxStall, (float)stallF.GetValue(u));
                        }
                        if (!any) break;
                        // The detour: a 40 m carving wall across their way, 20 m ahead of the first of them.
                        if (field == 1 && !walled && world.time - t0 > 3f)
                        {
                            walled = true;
                            Unit lead = null; foreach (var u in group) if (Unit.Live(u) && u.fleeing) { lead = u; break; }
                            if (lead != null)
                            {
                                Vector2 dir = (camp - lead.pos).normalized;
                                var go = new GameObject("DetourWall");
                                go.transform.position = map.Ground(lead.pos + dir * 20f) + Vector3.up;
                                go.transform.rotation = Quaternion.LookRotation(new Vector3(-dir.y, 0f, dir.x));
                                var ob = go.AddComponent<UnityEngine.AI.NavMeshObstacle>();
                                ob.shape = UnityEngine.AI.NavMeshObstacleShape.Box; ob.size = new Vector3(0.8f, 3f, 40f);
                                ob.carving = true; ob.carveOnlyStationary = false;
                                walls.Add(go);
                            }
                        }
                    }
                    Time.timeScale = 3f;
                    var ends = new List<string>();
                    foreach (var u in group)
                    {
                        if (!Unit.Live(u)) { ends.Add("dead"); continue; }
                        float fc = (u.pos - camp).magnitude;
                        string reach = "";
                        if (fc >= 12f)
                        {
                            var path = new UnityEngine.AI.NavMeshPath();
                            UnityEngine.AI.NavMesh.CalculatePath(u.Ground, map.Ground(camp), u.agent != null ? u.agent.areaMask : UnityEngine.AI.NavMesh.AllAreas, path);
                            reach = path.status == UnityEngine.AI.NavMeshPathStatus.PathComplete ? ", camp reachable" : ", camp NOT reachable";
                        }
                        ends.Add(u.fleeing ? $"still fleeing {fc:0} m out{reach}" : fc < 12f ? $"in camp ({fc:0} m)" : $"settled {fc:0} m out{reach}");
                    }
                    sb.AppendLine($"field {field + 1}{(field == 1 ? " (wall across its way at 3 s)" : field == 2 ? " (a Trooper, a Mauler, a Skimmer)" : "")}, {(c - camp).magnitude:0} m from the camp: way left unknown (Infinity) on {100f * inf / Mathf.Max(1, ticks):0}% of fleeing ticks; largest stall {maxStall:0.0} s; {string.Join(", ", ends)}");
                    foreach (var w in walls) if (w != null) Object.Destroy(w);
                    walls.Clear();
                    ClearSpawned();
                    yield return Wait(1f);
                }
            }
            finally
            {
                foreach (var w in walls) if (w != null) Object.Destroy(w);
                ReleaseStatics();
            }
            report = sb.ToString();
        }
    }

    [NoAutoStaticsCleanup]
    public sealed class FuzzTrial : BugTrial
    {
        public static int Seed = 1;
        public static bool Lifecycle;
        bool life;
        readonly List<string> errors = new List<string>();
        int exceptions, errorLogs;

        void OnLog(string cond, string stack, LogType type)
        {
            if (type != LogType.Exception && type != LogType.Error && type != LogType.Assert) return;
            if (type == LogType.Exception) exceptions++; else errorLogs++;
            string first = cond.Length > 160 ? cond.Substring(0, 160) : cond;
            string at = "";
            foreach (var line in stack.Split('\n')) if (line.Contains("StarForge")) { at = line.Trim(); break; }
            string key = first + " @ " + (at.Length > 140 ? at.Substring(0, 140) : at);
            if (errors.Count < 6 && !errors.Contains(key)) errors.Add(key);
        }

        void OnDisable() => Application.logMessageReceived -= OnLog;

        IEnumerator Start()
        {
            yield return EnsureMatch();
            if (!Ready) { report = "no match running"; yield break; }
            if (Commander.Suspended) { report = "the opponent AI is silenced: let the trial holding it finish first"; yield break; }
            Application.logMessageReceived += OnLog;
            life = Lifecycle; Lifecycle = false;
            var boot = GameBootstrap.Instance;
            int pauses = 0, speeds = 0; bool surrendered = false;
            var rng = new System.Random(Seed);
            var seen = new List<Unit>();
            var actions = new Dictionary<string, int>();
            var offMesh = new Dictionary<Unit, float>();
            int negOre = 0, negSupply = 0, nanPos = 0, stuckOff = 0, peakUnits = 0;
            float size = world.MapSize, t0 = world.time, nextCheck = 0f;
            Time.timeScale = 8f;
            void Count(string k) { actions.TryGetValue(k, out int c); actions[k] = c + 1; }
            Vector2 RandPoint()
            {
                switch (rng.Next(6))
                {
                    case 0: return new Vector2((float)rng.NextDouble() * size * 1.4f - size * 0.2f, (float)rng.NextDouble() * size * 1.4f - size * 0.2f);   // off the map too
                    case 1: return new Vector2(rng.Next(2) * size, (float)rng.NextDouble() * size);   // an edge
                    case 2: return Vector2.zero;
                    default: return new Vector2((float)rng.NextDouble() * size, (float)rng.NextDouble() * size);
                }
            }
            Unit RandUnit()
            {
                if (seen.Count == 0) return null;
                return rng.Next(12) == 0 ? null : seen[rng.Next(seen.Count)];
            }
            List<Unit> RandSel()
            {
                var sel = new List<Unit>();
                int n = 1 + rng.Next(8);
                for (int i = 0; i < n; i++) { var u = RandUnit(); if (u != null) sel.Add(u); }
                return sel;
            }
            var types = (UnitType[])System.Enum.GetValues(typeof(UnitType));
            while (world.time - t0 < 300f)
            {
                yield return Wait(0.2f);
                if (life && boot != null)
                {
                    // Pause and resume (real seconds: the match clock stands while paused), the speed
                    // keys, and a surrender at 200 s with the commands going on behind the end screen.
                    if (rng.Next(60) == 0 && boot.State == MatchState.Playing)
                    {
                        boot.TogglePause(); pauses++;
                        for (int f = 0; f < 3 + rng.Next(10); f++)
                        {
                            try { world.CmdMove(RandSel(), RandPoint(), false); world.CmdTrain(RandUnit(), types[rng.Next(types.Length)]); } catch (System.Exception ex) { exceptions++; if (errors.Count < 6) errors.Add("paused: " + ex.GetType().Name + ": " + ex.Message); }
                            yield return null;
                        }
                        boot.TogglePause();
                        Time.timeScale = 8f;
                    }
                    if (rng.Next(40) == 0) { boot.SetSpeed(0.5f + (float)rng.NextDouble() * 2.5f); speeds++; Time.timeScale = 8f; }
                    if (!surrendered && world.time - t0 > 200f) { surrendered = true; boot.Surrender(); Time.timeScale = 8f; }
                }
                foreach (var u in world.units) if (u != null && !seen.Contains(u)) seen.Add(u);
                if (seen.Count > 4000) seen.RemoveRange(0, 1000);
                for (int k = 0; k < 3; k++)
                {
                    int a = rng.Next(16);
                    try
                    {
                        switch (a)
                        {
                            case 0: world.CmdMove(RandSel(), RandPoint(), rng.Next(2) == 0); Count("move"); break;
                            case 1: world.CmdAttack(RandSel(), RandUnit()); Count("attack"); break;
                            case 2: world.CmdHarvest(RandSel(), RandUnit()); Count("harvest"); break;
                            case 3: world.CmdStop(RandSel()); Count("stop"); break;
                            case 4: world.CmdHold(RandSel()); Count("hold"); break;
                            case 5: world.CmdRally(RandSel(), RandPoint()); Count("rally"); break;
                            case 6: world.CmdBuild(RandSel(), types[rng.Next(types.Length)], RandPoint()); Count("build"); break;
                            case 7: { var b = RandUnit(); if (b != null) world.CmdTrain(b, types[rng.Next(types.Length)]); Count("train"); break; }
                            case 8: { var b = RandUnit(); if (b != null) { if (rng.Next(2) == 0) world.CmdCancelTrain(b); else world.CmdCancelConstruction(b); } Count("cancel"); break; }
                            case 9: world.CmdSmart(RandSel(), RandPoint(), RandUnit()); Count("smart"); break;
                            case 10: { var m = world.MechOf(rng.Next(2)); if (m != null) { int c = rng.Next(3); if (c == 0) world.CmdMechMove(m, RandPoint()); else if (c == 1) world.CmdMechFocus(m, RandUnit()); else world.CmdMechHalt(m); } Count("mech"); break; }
                            case 11: { var b = RandUnit(); if (b != null) { if (rng.Next(2) == 0) world.CmdMechUpgrade(b, (MechUpgrade)rng.Next((int)MechUpgrade.Count)); else world.CmdCancelMechUpgrade(b); } Count("upgrade"); break; }
                            case 12: { if (rng.Next(6) == 0) { var sel = RandSel(); if (sel.Count > 0) world.Desert(sel[0].team, sel[0].pos, sel, 1 + rng.Next(3)); Count("desert"); } break; }
                            case 13: { var u = RandUnit(); if (u != null && rng.Next(3) == 0) { world.Damage(u, rng.Next(2) == 0 ? 1e7f : (float)rng.NextDouble() * 200f, u.pos, RandUnit()); Count("damage"); } break; }
                            case 14: { if (rng.Next(20) == 0) { world.CheatOre(rng.Next(2), 3000); Count("ore"); } break; }
                            default: { var u = RandUnit(); if (u != null) world.CmdSmart(new List<Unit> { u }, u.pos, u); Count("self-smart"); break; }
                        }
                    }
                    catch (System.Exception ex)
                    {
                        exceptions++;
                        string key = $"{ex.GetType().Name}: {ex.Message} (action {a})";
                        if (errors.Count < 6 && !errors.Contains(key)) errors.Add(key + " @ " + ex.StackTrace?.Split('\n')[0]);
                    }
                }
                if (world.time >= nextCheck)
                {
                    nextCheck = world.time + 1f;
                    for (int t = 0; t < world.SideCount; t++)
                    {
                        if (world.factions[t].ore < 0) negOre++;
                        if (world.factions[t].supplyUsed < 0 || world.factions[t].supplyCap < 0) negSupply++;
                    }
                    int live = 0;
                    foreach (var u in world.units)
                    {
                        if (!Unit.Live(u)) continue;
                        live++;
                        if (float.IsNaN(u.pos.x) || float.IsNaN(u.pos.y) || float.IsInfinity(u.pos.x)) nanPos++;
                        bool off = u.agent != null && u.agent.enabled && !u.agent.isOnNavMesh;
                        if (off) { offMesh.TryGetValue(u, out float since); offMesh[u] = since + 1f; if (since + 1f == 6f) stuckOff++; }
                        else offMesh.Remove(u);
                    }
                    peakUnits = Mathf.Max(peakUnits, live);
                }
            }
            Time.timeScale = 1f;
            Application.logMessageReceived -= OnLog;
            var acts = new List<string>();
            int total = 0;
            foreach (var kv in actions) { acts.Add($"{kv.Key} {kv.Value}"); total += kv.Value; }
            report = $"fuzz seed {Seed}{(life ? $" with the lifecycle ({pauses} pauses, {speeds} speed changes, {(surrendered ? "surrendered at 200 s" : "no surrender")}, ended {boot?.State})" : "")}: {total} commands over {world.time - t0:0} s game time ({string.Join(", ", acts)}); peak {peakUnits} units, winner {world.winner}\n" +
                     $"  exceptions {exceptions}, error logs {errorLogs}; ore below 0 {negOre}, supply below 0 {negSupply}, NaN positions {nanPos}, units off the NavMesh 6 s+ {stuckOff}" +
                     (errors.Count > 0 ? "\n  " + string.Join("\n  ", errors) : "");
        }
    }

    public sealed class OreSourceReadTrial : BugTrial
    {
        int readErrors;
        void OnLog(string cond, string stack, LogType type) { if (cond.Contains("does not allow read access")) readErrors++; }
        void OnDisable() => Application.logMessageReceived -= OnLog;

        IEnumerator Start()
        {
            yield return EnsureMatch();
            if (!Ready) { report = "no match running"; yield break; }
            Unit ore = null;
            foreach (var u in world.units) if (Unit.Live(u) && u.Type == UnitType.Ore) { ore = u; break; }
            var mod = ore != null ? ore.GetComponent<Unity.AI.Navigation.NavMeshModifier>() : null;
            if (mod == null) { report = "no ore node with a modifier"; yield break; }
            Application.logMessageReceived += OnLog;
            mod.enabled = false;
            world.RequestNavRebuild();
            yield return new WaitForSecondsRealtime(3f);
            mod.enabled = true;
            Application.logMessageReceived -= OnLog;
            var mf = ore.GetComponentInChildren<MeshFilter>();
            report = $"ore node's ignore modifier off, a rebuild asked for: {readErrors} \"does not allow read access\" errors; its mesh {(mf != null && mf.sharedMesh != null ? (mf.sharedMesh.isReadable ? "readable" : "not readable") : "?")}";
        }
    }

    [NoAutoStaticsCleanup]
    public sealed class LongMatchTrial : MonoBehaviour
    {
        public static uint MapSeed = 2468u;
        public static bool ThinOre;
        public static uint FixedMatchSeed;
        /// <summary>Match time (s) at which every ore node left is depleted, 0 never; cleared by the match that takes it.</summary>
        public static float DryAt;
        public static float Minutes = 40f;
        public static string Last;
        int exceptions;
        readonly List<string> errors = new List<string>();
        int deathsThisMinute;

        void OnLog(string cond, string stack, LogType type)
        {
            if (type != LogType.Exception && type != LogType.Error && type != LogType.Assert) return;
            if (cond.Contains("NoSubscription")) return;   // Unity's AI-generator package, not the game
            exceptions++;
            string at = "";
            foreach (var line in stack.Split('\n')) if (line.Contains("StarForge")) { at = line.Trim(); break; }
            string key = (cond.Length > 140 ? cond.Substring(0, 140) : cond) + " @ " + (at.Length > 120 ? at.Substring(0, 120) : at);
            if (errors.Count < 6 && !errors.Contains(key)) errors.Add(key);
        }

        bool seedHeld; bool userFixed; uint userSeed;
        int diggerLines;

        void OnEvent(GameEvent e)
        {
            if (e.kind != GameEventKind.Death || !GameWorld.Instance.IsSide(e.team)) return;
            deathsThisMinute++;
            // Every Digger lost: what stood nearest that could have shot it, and how far it was from its
            // ore, its side's nearest Foundry and the enemy's start (ore under the enemy's guns, or a raid).
            var u = e.unit; var world = GameWorld.Instance; var map = MapInfo.Instance;
            if (u == null || e.type != UnitType.Worker || world == null || map == null || diggerLines >= 400) return;
            diggerLines++;
            Unit gun = null, tower = null; float gd = 1e9f, td = 1e9f;
            foreach (var o in world.units)
            {
                if (!Unit.Live(o) || o.team != 1 - u.team || !o.def.Armed) continue;
                float d = (o.pos - u.pos).magnitude - o.def.radius;
                if (o.def.building) { if (d < td) { td = d; tower = o; } }
                else if (d < gd) { gd = d; gun = o; }
            }
            var home = world.NearestDropoff(u);
            string node = Unit.Live(u.harvestNode) || u.harvestNode != null ? $"{(u.harvestNode.pos - u.pos).magnitude:0} m" : "none";
            Debug.Log($"[LongMatchDigger] {world.time / 60f:0.0} min team {u.team}: {u.order}{(u.waitAtOre ? " waiting" : "")}, its ore {node}, " +
                      $"Foundry {(home != null ? $"{(home.pos - u.pos).magnitude:0} m" : "none")}, enemy start {(map.StartPos(1 - u.team) - u.pos).magnitude:0} m; " +
                      $"nearest enemy gun {(gun != null ? $"{gun.Type} {gd:0} m{(gun.deserted ? " deserter" : "")}" : "none")}, tower {(tower != null ? $"{tower.Type} {td:0} m{(tower.Complete ? "" : " site")}" : "none")}");
        }

        void OnDestroy()
        {
            Application.logMessageReceived -= OnLog;
            MatchSettings.mapSeed = 0;
            MatchSettings.spectate = false;
            if (seedHeld) { MatchSettings.fixedSeed = userFixed; MatchSettings.seed = userSeed; seedHeld = false; }
        }

        IEnumerator Start()
        {
            DontDestroyOnLoad(gameObject);
            Application.logMessageReceived += OnLog;
            uint mapSeed = MapSeed;
            MatchSettings.mapSeed = mapSeed;
            if (FixedMatchSeed != 0)
            {
                seedHeld = true; userFixed = MatchSettings.fixedSeed; userSeed = MatchSettings.seed;
                MatchSettings.fixedSeed = true; MatchSettings.seed = FixedMatchSeed; FixedMatchSeed = 0;
            }
            MatchSettings.spectate = true;
            MatchSettings.aiMemory = false;
            MatchSettings.skipMenu = false;
            Last = $"map {mapSeed}: loading";
            UnityEngine.SceneManagement.SceneManager.LoadScene(UnityEngine.SceneManagement.SceneManager.GetActiveScene().buildIndex);
            yield return null; yield return null;
            GameBootstrap boot = null;
            for (int i = 0; i < 600 && (boot == null || GameWorld.Instance == null); i++) { yield return null; boot = GameBootstrap.Instance; }
            if (boot == null) { Last = $"map {mapSeed}: no GameBootstrap after the reload"; Destroy(gameObject); yield break; }
            yield return new WaitForSecondsRealtime(1f);
            if (boot.State != MatchState.Playing) boot.StartMatch();
            yield return new WaitForSecondsRealtime(1f);
            var world = GameWorld.Instance;
            bool thin = ThinOre; ThinOre = false;
            float dryAt = DryAt; DryAt = 0f;
            if (thin) foreach (var u in world.units) if (Unit.Live(u) && u.Type == UnitType.Ore) u.oreLeft = Mathf.Max(1, (int)(u.oreLeft * 0.15f));
            world.Event += OnEvent;
            Time.timeScale = 8f;
            float t0 = world.time, end = Minutes * 60f, nextMinute = 60f, worstSim = 0f, worstSimMinute = 0f;
            long heap0 = UnityEngine.Profiling.Profiler.GetMonoUsedSizeLong(), heapMax = heap0;
            int quiet = 0, quietMax = 0; float oreGoneAt = -1f; int minute = 0;
            var sb = new StringBuilder();
            sb.AppendLine($"map {mapSeed}, match seed {MatchSettings.MatchSeed()}: spectated AI vs AI at 8x, up to {Minutes:0} game minutes{(thin ? ", ore cut to 15%" : "")}{(dryAt > 0f ? $", every node depleted at {dryAt:0} s" : "")}");
            while (world.time - t0 < end && world.winner < 0)
            {
                yield return null;
                if (dryAt > 0f && oreGoneAt < 0f && world.time - t0 >= dryAt)
                {
                    int taken = 0;
                    foreach (var n in world.units.ToArray()) if (Unit.Live(n) && n.Type == UnitType.Ore) { taken += n.oreLeft; world.Deplete(n); }
                    oreGoneAt = world.time - t0;
                    sb.AppendLine($"  at {oreGoneAt:0} s the last {taken} ore taken; in hand {world.factions[0].ore}/{world.factions[1].ore}");
                }
                worstSimMinute = Mathf.Max(worstSimMinute, GameWorld.SimMs);
                if (world.time - t0 < nextMinute) continue;
                nextMinute += 60f; minute++;
                int[] structs = new int[world.SideCount], diggers = new int[world.SideCount], army = new int[world.SideCount];
                int oreLeft = 0, units = 0;
                foreach (var u in world.units)
                {
                    if (!Unit.Live(u)) continue;
                    units++;
                    if (u.Type == UnitType.Ore) { oreLeft += u.oreLeft; continue; }
                    if (!world.IsSide(u.team)) continue;
                    if (u.def.building) structs[u.team]++;
                    else if (u.Type == UnitType.Worker) diggers[u.team]++;
                    else if (!u.deserted) army[u.team]++;
                }
                if (oreLeft == 0 && oreGoneAt < 0f) oreGoneAt = world.time - t0;
                long heap = UnityEngine.Profiling.Profiler.GetMonoUsedSizeLong();
                heapMax = System.Math.Max(heapMax, heap);
                worstSim = Mathf.Max(worstSim, worstSimMinute);
                bool armies = army[0] > 0 && army[1] > 0;
                if (deathsThisMinute == 0 && armies) { quiet++; quietMax = Mathf.Max(quietMax, quiet); } else quiet = 0;
                var ai1 = boot.AI; var ai0 = boot.PlayerProxy;
                string line = $"{minute,2} min: structures {structs[0]}/{structs[1]}, Diggers {diggers[0]}/{diggers[1]}, army {army[0]}/{army[1]}, ore {world.factions[0].ore}/{world.factions[1].ore}, " +
                              $"supply {world.factions[0].supplyUsed}/{world.factions[0].supplyCap} {world.factions[1].supplyUsed}/{world.factions[1].supplyCap}, map ore {oreLeft}, deaths {deathsThisMinute}, " +
                              $"projectiles {world.projectiles.Count}, units {units}, AI memory {(ai0 != null ? ai0.Perception.Enemies.Count : -1)}/{(ai1 != null ? ai1.Perception.Enemies.Count : -1)}, " +
                              $"waves {(ai0 != null ? ai0.Dbg.waves : -1)}/{(ai1 != null ? ai1.Dbg.waves : -1)}, heap {heap / 1048576f:0} MB, worst sim step {worstSimMinute:0.0} ms";
                Debug.Log("[LongMatch] " + line);
                deathsThisMinute = 0; worstSimMinute = 0f;
            }
            world.Event -= OnEvent;
            Time.timeScale = 1f;
            Application.logMessageReceived -= OnLog;
            sb.AppendLine($"  ended at {world.time - t0:0} s game time, winner {world.winner}; exceptions/errors {exceptions}; worst sim step {worstSim:0.0} ms; heap {heap0 / 1048576f:0} -> {UnityEngine.Profiling.Profiler.GetMonoUsedSizeLong() / 1048576f:0} MB (max {heapMax / 1048576f:0}); " +
                          $"longest stretch with both armies standing and no death: {quietMax} min; map ore gone {(oreGoneAt >= 0f ? $"at {oreGoneAt:0} s{(world.winner >= 0 ? $", the winner {world.time - t0 - oreGoneAt:0} s after" : "")}" : "never")}");
            foreach (var e in errors) sb.AppendLine("  " + e);
            Last = sb.ToString();
            Debug.Log("[LongMatch] " + Last);
            MatchSettings.mapSeed = 0;
            MatchSettings.spectate = false;
            if (seedHeld) { MatchSettings.fixedSeed = userFixed; MatchSettings.seed = userSeed; seedHeld = false; }
            Destroy(gameObject);
        }
    }

    [NoAutoStaticsCleanup]
    public sealed class BrokeStallTrial : BugTrial
    {
        public static bool Tower;
        int deaths;
        void OnEvent(GameEvent e) { if (e.kind == GameEventKind.Death && world.IsSide(e.team)) deaths++; }

        IEnumerator Start()
        {
            world = GameWorld.Instance; map = MapInfo.Instance;
            var boot = GameBootstrap.Instance;
            if (boot == null || world == null) { report = "no world"; yield break; }
            if (boot.State == MatchState.Playing) { report = "a match is running: restart play and call it from the title screen"; yield break; }
            MatchSettings.spectate = true;
            MatchSettings.aiMemory = false;
            try { boot.StartMatch(); } finally { }
            yield return new WaitForSecondsRealtime(1f);
            Time.timeScale = 8f;
            yield return Wait(60f);
            foreach (var u in world.units)
                if (Unit.Live(u) && world.IsSide(u.team) && (!u.def.building || u.Type == UnitType.MechBay))
                    world.Damage(u, 1e7f, u.pos, null);
            // Nothing left in a queue either, and the ore cut at once: a Digger coming out later
            // restarted an economy (queued in the second the old ore was still there).
            world.factions[0].ore = 30; world.factions[1].ore = 30;
            foreach (var u in world.units)
                if (Unit.Live(u) && world.IsSide(u.team) && u.def.building && u.queue.Count > 0) u.queue.Clear();
            yield return Wait(1f);
            foreach (var u in world.units)
                if (Unit.Live(u) && world.IsSide(u.team) && u.def.building && u.queue.Count > 0) u.queue.Clear();
            world.factions[0].ore = 30; world.factions[1].ore = 30;
            int diggersAfter = 0; foreach (var u in world.units) if (Unit.Live(u) && world.IsSide(u.team) && u.Type == UnitType.Worker) diggersAfter++;
            Vector2 h0 = map.StartPos(0), h1 = map.StartPos(1);
            for (int i = 0; i < 8; i++) world.Spawn(UnitType.Trooper, 1, world.NearestReachable(h1, h1 + (h0 - h1).normalized * 14f + new Vector2((i % 4) * 2f, (i / 4) * 2f)), true);
            for (int i = 0; i < 2; i++) world.Spawn(UnitType.Trooper, 0, world.NearestReachable(h0, h0 + (h1 - h0).normalized * 14f + new Vector2(i * 2f, 0f)), true);
            bool tower = Tower;
            int towers = 0;
            if (tower)
            {
                Unit f0 = null; foreach (var u in world.units) if (Unit.Live(u) && u.team == 0 && u.Type == UnitType.Foundry) { f0 = u; break; }
                if (f0 != null)
                    for (int k = 0; k < 36 && towers < 2; k++)
                    {
                        float a = k * 0.6f, r = 9f + (k % 4) * 2f;
                        var at = f0.pos + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * r;
                        if (((at - h1).magnitude < (f0.pos - h1).magnitude) && world.CanPlace(UnitType.Sentinel, at)) { world.Spawn(UnitType.Sentinel, 0, at, true); towers++; }
                    }
            }
            int retreats0 = boot.AI.Retreats;
            int structs0 = 0; foreach (var u in world.units) if (Unit.Live(u) && u.team == 0 && u.def.building) structs0++;
            int waves0 = boot.AI.Dbg.waves;
            world.Event += OnEvent;
            float t0 = world.time, maxAway = 0f, nextLog = 0f;
            var trace = new StringBuilder();
            while (world.time - t0 < 480f && world.winner < 0)
            {
                yield return Wait(0.5f);
                if (world.time - t0 >= nextLog && nextLog <= 120f)
                {
                    nextLog += 10f;
                    int d0 = 0, d1 = 0;
                    foreach (var u in world.units) if (Unit.Live(u) && u.Type == UnitType.Worker) { if (u.team == 0) d0++; else if (u.team == 1) d1++; }
                    trace.Append($" | {world.time - t0:0}s ore {world.factions[0].ore}/{world.factions[1].ore} mined {world.factions[0].oreMined}/{world.factions[1].oreMined} Diggers {d0}/{d1}");
                }
                Vector2 c = Vector2.zero; int n = 0;
                foreach (var u in world.units) if (Unit.Live(u) && u.team == 1 && u.Type == UnitType.Trooper) { c += u.pos; n++; }
                if (n > 0) maxAway = Mathf.Max(maxAway, (c / n - h1).magnitude);
            }
            world.Event -= OnEvent;
            int structs = 0; foreach (var u in world.units) if (Unit.Live(u) && u.team == 0 && u.def.building) structs++;
            Time.timeScale = 1f;
            MatchSettings.spectate = false;
            int diggersEnd = 0; foreach (var u in world.units) if (Unit.Live(u) && world.IsSide(u.team) && u.Type == UnitType.Worker) diggersEnd++;
            report = (tower ? $"{towers} Sentinels of ours by our Foundry; team 1 retreated {boot.AI.Retreats - retreats0} times; " : "") + $"(Diggers on the field after the purge {diggersAfter}, at the end {diggersEnd}) both economies dead at 60 s (no Diggers, 30 ore), team 1 given 8 riflemen and team 0 2: over {world.time - t0:0} s team 1 started {boot.AI.Dbg.waves - waves0} waves, " +
                     $"its riflemen got at most {maxAway:0} m from home (their base {(h0 - h1).magnitude:0} m off); team 0 structures {structs0} -> {structs}; deaths {deaths}; winner {world.winner}; trace" + trace;
        }

        // Cut off mid-run it left 8x on for the rest of the session.
        protected override void OnDestroy() { base.OnDestroy(); MatchSettings.spectate = false; Time.timeScale = 1f; }
    }

    public sealed class DiggerScoutTrial : BugTrial
    {
        int diedThere;
        Vector2 baseAt;

        void OnEvent(GameEvent e)
        {
            if (e.kind == GameEventKind.Death && e.team == 1 && e.type == UnitType.Worker && e.unit != null && (e.unit.pos - baseAt).magnitude < 45f) diedThere++;
        }

        void OnDisable() { if (world != null) world.Event -= OnEvent; }

        IEnumerator Start()
        {
            yield return EnsureMatch();
            if (!Ready) { report = "no match running"; yield break; }
            if (Commander.Suspended) { report = "the opponent AI is silenced"; yield break; }
            Time.timeScale = 8f;
            baseAt = map.StartPos(0);
            if (world.time < 60f) yield return Wait(60f - world.time);
            int towers = 0;
            for (int ring = 0; ring < 6 && towers < 2; ring++)
                for (int k = 0; k < 12 && towers < 2; k++)
                {
                    float a = k * Mathf.PI / 6f + ring * 0.3f;
                    var at = baseAt + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * (10f + ring * 3f);
                    if (towers == 1 && spawned.Count > 0 && (spawned[0].pos - at).magnitude < 12f) continue;
                    if (world.CanPlace(UnitType.Sentinel, at)) { Put(UnitType.Sentinel, 0, at); towers++; }
                }
            world.Event += OnEvent;
            var came = new HashSet<Unit>();
            float t0 = world.time; int removed = 0, diggersLeast = 99;
            while (world.time - t0 < 240f && world.winner < 0)
            {
                yield return null;
                int d = 0;
                foreach (var u in world.units)
                {
                    if (!Unit.Live(u) || u.team != 1 || u.def.building) continue;
                    if (u.Type == UnitType.Worker)
                    {
                        d++;
                        if ((u.pos - baseAt).magnitude < 45f) came.Add(u);
                    }
                    else if (u.Type != UnitType.Mech) { world.Damage(u, 1e7f, u.pos, null); removed++; }
                }
                diggersLeast = Mathf.Min(diggersLeast, d);
            }
            world.Event -= OnEvent;
            int end = 0; foreach (var u in world.units) if (Unit.Live(u) && u.team == 1 && u.Type == UnitType.Worker) end++;
            var snap = GameBootstrap.Instance != null && GameBootstrap.Instance.AI != null ? GameBootstrap.Instance.AI.Perception.Snap : null;
            Time.timeScale = 1f;
            report = $"AI kept without an army ({removed} soldiers removed) against {towers} Sentinels in our base, {world.time - t0:0} s from {t0:0} s: " +
                     $"{came.Count} of its Diggers came within 45 m of our base, {diedThere} died there; Diggers {diggersLeast} at the least, {end} at the end; " +
                     $"our base known {(snap != null ? snap.enemyBaseKnown.ToString() : "?")}, its picture {(snap != null ? snap.scoutConfidence.ToString("0.00") : "?")}";
        }
    }

    [NoAutoStaticsCleanup]
    public sealed class MechInOreTrial : BugTrial
    {
        public static bool Leave, Walk, Second;
        public static float Stand;
        public static bool Outlying, TowerOnWay;
        public static bool Hunting, NoSafeOre, Rich, Undying, Chase;
        /// <summary>The outlying variants' hull cap for our Mech (share of its full hull).</summary>
        public static float Hull = 0.3f;
        Unit outlyingLine, wayTower;
        bool towerKnown;
        // Diggers sent home from far out (a move order ending by the main Foundry, given 35+ m from it).
        readonly HashSet<Unit> sentHome = new HashSet<Unit>();
        int lostAtLine, lostToTower;
        // Diggers whose ore changed from the outlying line's to ore 20+ m from it (5b's moves, and any other
        // re-pick: step 6, a seam run dry), where they were sent, and how they died.
        readonly Dictionary<Unit, Vector2> movedTo = new Dictionary<Unit, Vector2>();
        readonly Dictionary<Unit, Unit> lastNode = new Dictionary<Unit, Unit>();
        int movedDiedOnWay, movedDiedAtNode, movedDiedBack;
        float moveNodeFromMech, moveWayNearest = 1e9f, moveWayNearestSum, moveSentDist;
        int diggersLost, soldiersLost, lostAfterSeen;
        float firstSeen = -1f;

        void OnEvent(GameEvent e)
        {
            if (e.kind != GameEventKind.Death || e.team != 1) return;
            if (e.type == UnitType.Worker)
            {
                diggersLost++;
                if (firstSeen >= 0f && world.time - firstSeen > 3f) lostAfterSeen++;
                if (outlyingLine != null && (new Vector2(e.pos.x, e.pos.z) - outlyingLine.pos).magnitude < 35f) lostAtLine++;
                if (wayTower != null && (new Vector2(e.pos.x, e.pos.z) - wayTower.pos).magnitude < wayTower.def.range + 3f) lostToTower++;
                // A Digger 5b moved off the line: where it died -- on its walk, at the ore it was sent to, or
                // back at the line.
                if (e.unit != null && movedTo.TryGetValue(e.unit, out var mv))
                {
                    var at = new Vector2(e.pos.x, e.pos.z);
                    if ((at - mv).magnitude < 8f) movedDiedAtNode++;
                    else if (outlyingLine != null && (at - outlyingLine.pos).magnitude < 35f && e.unit.harvestNode != null && (e.unit.harvestNode.pos - mv).sqrMagnitude > 1f) movedDiedBack++;
                    else movedDiedOnWay++;
                }
            }
            else if (e.unit != null && !e.unit.def.building) soldiersLost++;
        }

        void OnDisable() { if (world != null) world.Event -= OnEvent; }

        IEnumerator Start()
        {
            bool hunting = Hunting, noSafe = NoSafeOre, rich = Rich;
            float hullCap = Hull;
            bool undying = Undying, chase = Chase;
            float nextChase = 0f;
            yield return EnsureMatch();
            if (!Ready) { report = "no match running"; yield break; }
            if (Commander.Suspended) { report = "the opponent AI is silenced"; yield break; }
            Time.timeScale = 8f;
            // Nobody plays our side in a trial: its structures are kept standing, or the AI won first.
            while (world.time < 240f && world.winner < 0) { yield return null; HoldOurBase(); }
            if (world.winner >= 0) { report = $"the match ended at {world.time:0} s (winner {world.winner}) before the Mech went in"; yield break; }
            Vector2 home = map.StartPos(1);
            Unit foundry = null; float fd = 1e9f;
            foreach (var u in world.units)
                if (Unit.Live(u) && u.team == 1 && u.Type == UnitType.Foundry && u.Complete)
                {
                    float d = (u.pos - home).magnitude;
                    if (d < fd) { fd = d; foundry = u; }
                }
            if (foundry == null) { report = "the AI has no Foundry"; yield break; }
            var mining = new Dictionary<Unit, int>();
            foreach (var u in world.units)
                if (Unit.Live(u) && u.team == 1 && u.Type == UnitType.Worker && Unit.Live(u.harvestNode))
                {
                    mining.TryGetValue(u.harvestNode, out int c);
                    mining[u.harvestNode] = c + 1;
                }
            Unit node = null; int most = 0;
            foreach (var kv in mining)
                if (kv.Value > most && (kv.Key.pos - foundry.pos).magnitude < 45f) { most = kv.Value; node = kv.Key; }
            if (node == null) { report = "none of its Diggers mine by its main Foundry"; yield break; }
            Vector2 at = world.NearestReachable(foundry.pos, Vector2.Lerp(foundry.pos, node.pos, 0.5f));
            if (Stand > 0f) at = world.NearestReachable(foundry.pos, foundry.pos + (map.StartPos(0) - foundry.pos).normalized * Stand);
            bool walk = Walk, second = Second;
            string secondNote = "";
            Unit line2 = null;
            if (second)
            {
                // An ore field 45-100 m out and 60+ m from where the Mech will stand, a finished Foundry by it.
                Unit far = null; float best = float.MaxValue;
                foreach (var n in world.units)
                {
                    if (!Unit.Live(n) || n.Type != UnitType.Ore || n.oreLeft < 200) continue;
                    float d = (n.pos - foundry.pos).magnitude;
                    if (d < 45f || d > 100f || (n.pos - at).magnitude < 60f) continue;
                    if (d < best) { best = d; far = n; }
                }
                if (far != null)
                    for (int k = 0; k < 40 && line2 == null; k++)
                    {
                        float a = k * 0.5f, r = 8f + (k % 5) * 2f;
                        var p2 = far.pos + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * r;
                        if (world.CanPlace(UnitType.Foundry, p2)) line2 = world.Spawn(UnitType.Foundry, 1, p2, true);
                    }
                if (line2 == null) { report = "no room for a second Foundry 45-100 m out"; yield break; }
                secondNote = $"a second Foundry of theirs {(line2.pos - foundry.pos).magnitude:0} m from the main one; ";
                yield return Hold(2f);
                if (Outlying)
                {
                    // Its home seams emptied, so its own step 6 sends its miners to that line (sent there by
                    // the trial, the Commander took them straight back home); then our Mech beside it.
                    int emptied = 0;
                    foreach (var n in world.units)
                        if (Unit.Live(n) && n.Type == UnitType.Ore && (n.pos - foundry.pos).magnitude < 30f) { n.oreLeft = 0; emptied++; }
                    // Our base held through this too: let go, the AI's army took it and the match was over before the Mech went in.
                    yield return Hold(40f);
                    if (world.winner >= 0) { report = $"the match ended at {world.time:0} s (winner {world.winner}) before the Mech went in"; yield break; }
                    outlyingLine = line2;
                    at = world.NearestReachable(line2.pos, far.pos + (far.pos - line2.pos).normalized * 6f);
                    if (TowerOnWay)
                    {
                        // On the way home, a little nearer the line than halfway, and never with home in its reach
                        // (5b's guns list it at range + 5 m: covering home, both rules turn the home-first clear down).
                        Vector2 mid = Vector2.Lerp(line2.pos, foundry.pos, 0.42f);
                        float homeClear = Defs.Get(UnitType.Sentinel).range + 5f + 4f;
                        for (int k = 0; k < 24 && wayTower == null; k++)
                        {
                            var p3 = mid + new Vector2(Mathf.Cos(k * 0.8f), Mathf.Sin(k * 0.8f)) * (k / 6) * 3f;
                            if ((p3 - foundry.pos).magnitude > homeClear && world.CanPlace(UnitType.Sentinel, p3)) wayTower = world.Spawn(UnitType.Sentinel, 0, p3, true);
                        }
                        if (wayTower == null) { report = "no room for a Sentinel on the way home clear of home"; yield break; }
                        spawned.Add(wayTower);
                        // The AI must have seen it for any rule to weigh it: one of its riflemen walks up to it (it
                        // sees 20+ m; the tower shoots it), as a Digger or soldier passing by would.
                        var looker = world.Spawn(UnitType.Trooper, 1, world.NearestReachable(foundry.pos, Vector2.MoveTowards(wayTower.pos, foundry.pos, 14f)), true);
                        spawned.Add(looker);
                        yield return Hold(4f);
                        var aiS = GameBootstrap.Instance != null ? GameBootstrap.Instance.AI : null;
                        if (aiS != null)
                            foreach (var r in aiS.Perception.Enemies)
                                if (r.type == UnitType.Sentinel && (r.pos - wayTower.pos).magnitude < 3f) towerKnown = true;
                        secondNote += $"a Sentinel of ours {(wayTower.pos - foundry.pos).magnitude:0} m from its main Foundry, {(wayTower.pos - line2.pos).magnitude:0} m from that line's, " +
                                      $"{(towerKnown ? "seen by the AI" : "NOT seen by the AI")}; ";
                    }
                    secondNote += $"its {emptied} home seams emptied, {MinersBy(line2)} of its Diggers mining at that line 40 s later; ";
                    if (noSafe)
                    {
                        int others = 0;
                        foreach (var n in world.units)
                            if (Unit.Live(n) && n.Type == UnitType.Ore && n.oreLeft > 0 && (n.pos - line2.pos).magnitude > 25f) { n.oreLeft = 0; others++; }
                        secondNote += $"every other node emptied ({others}): no safe ore; way home {(Commander.LegacyWayHome ? "old rule" : "new rule")}; ";
                    }
                }
            }
            Vector2 from = at;
            if (walk)
            {
                Vector2 toUs = (map.StartPos(0) - foundry.pos).normalized;
                from = world.NearestReachable(foundry.pos, foundry.pos + toUs * 70f);
            }
            if (Outlying) from = at;
            var mech = world.TrialMech(0, MechParts.Generate(777u), from, 0f, false, hunting);
            float travelled = 0f; Vector2 lastPos = mech.pos;
            spawned.Add(mech);
            bool outlying = Outlying, hullSet = false;
            Vector2 homeSpot = world.NearestReachable(foundry.pos, foundry.pos);
            float nearestMiner = -1f;
            int armyNearMost = 0, armyAtOursMost = 0; float mechDiedAt = -1f;
            float reach = mech.mech != null ? mech.mech.MaxRange : 25f;
            var known = new HashSet<Unit>();
            int diggers0 = 0;
            foreach (var u in world.units)
            {
                if (u != null) known.Add(u);
                if (Unit.Live(u) && u.team == 1 && u.Type == UnitType.Worker) diggers0++;
            }
            int HomeMiners() { int m = 0; foreach (var u in world.units) if (Unit.Live(u) && u.team == 1 && u.Type == UnitType.Worker && Unit.Live(u.harvestNode) && (u.harvestNode.pos - foundry.pos).magnitude < 25f) m++; return m; }
            int homeBefore = HomeMiners(), homeWhileThere = -1;
            int ore0 = world.factions[1].ore, trained = 0, samples = 0, inReach = 0, inReachMost = 0, trainedAfter = 0;
            int mined0 = world.factions[1].oreMined, idleSeconds = 0;
            // Digger-seconds by what it was doing (where the guild's ore goes while their Mech hunts).
            int secMine = 0, secToSeam = 0, secReturn = 0, secMove = 0, secIdleLoaded = 0, secIdleEmpty = 0, secOther = 0;
            // Idle loaded seconds whose nearest Foundry lies in their Mech's reach of its last spot (the Idle case's
            // MechDanger gate on the Foundry: unlike WayNearsMech it has no AtHome exemption).
            int secHeldAtFoundry = 0;
            bool leave = Leave; float firstAfter = -1f;
            world.Event += OnEvent;
            float t0 = world.time, nextSample = 0f;
            var aiC = GameBootstrap.Instance != null ? GameBootstrap.Instance.AI : null;
            int guildCleared0 = world.GuildCleared, guildMoved0 = world.GuildMoved;
            int cleared0 = aiC != null ? aiC.Dbg.diggersCleared : 0, moved0 = aiC != null ? aiC.Dbg.diggersMoved : 0, denied0 = aiC != null ? aiC.Budget.denied : 0;
            // What its actions went on in the window, by the step that asked (the evaluation line's
            // tally is the whole match's), and how often 5b could have run at all.
            var spent0 = BudgetTally(aiC, "spentBy"); var refused0 = BudgetTally(aiC, "refusedBy");
            int waves0 = aiC != null ? aiC.Dbg.waves : 0, away0 = aiC != null ? aiC.Dbg.mechWindows : 0, hurt0 = aiC != null ? aiC.Dbg.hurtWindows : 0;
            var waveTexts = new List<string>();
            int seenSeconds = 0, lowBudgetSeconds = 0;
            if (walk) world.CmdMechMove(mech, at);
            while (world.time - t0 < (hunting ? 180f : 120f) && world.winner < 0)
            {
                yield return null;
                HoldOurBase();
                if (Unit.Live(mech)) { travelled += (mech.pos - lastPos).magnitude; lastPos = mech.pos; }
                // Rich all through: its production has ore for every idle building, every pass.
                if (rich && world.factions[1].ore < 2500) world.factions[1].ore = 2500;
                if (firstSeen < 0f && aiC != null)
                    foreach (var r in aiC.Perception.Enemies) if (r.type == UnitType.Mech) { firstSeen = r.firstSeen; break; }
                if (walk && Unit.Live(mech) && mech.order != Order.Move && (mech.pos - at).magnitude > 4f) world.CmdMechMove(mech, at);
                // The chase: after the AI's nearest worker, wherever it goes (the trial is the hunter, not the AI's picture).
                if (chase && Unit.Live(mech) && world.time >= nextChase)
                {
                    nextChase = world.time + 2.5f;
                    Unit prey = null; float pd = float.MaxValue;
                    foreach (var u in world.units)
                    {
                        if (!Unit.Live(u) || u.team != 1 || !Defs.IsWorkerType(u.Type)) continue;
                        float d = (u.pos - mech.pos).sqrMagnitude;
                        if (d < pd) { pd = d; prey = u; }
                    }
                    if (prey != null) world.CmdMechMove(mech, prey.pos);
                }
                if (walk)
                    foreach (var u in world.units)
                        if (Unit.Live(u) && u.team == 1 && u.Type == UnitType.Foundry && u.Complete) u.hp = u.def.hp;
                if (leave && Unit.Live(mech) && world.time - t0 >= 60f) { homeWhileThere = HomeMiners(); ClearSpawned(); }
                // Leaving, it is a raid on the Diggers: their Foundries are kept standing, or nothing could be trained after.
                if (leave && Unit.Live(mech))
                    foreach (var u in world.units)
                        if (Unit.Live(u) && u.team == 1 && u.Type == UnitType.Foundry && u.Complete) u.hp = u.def.hp;
                if (Unit.Live(mech) && mech.mech != null && !outlying) mech.hp = mech.mech.MaxHp;
                if (outlying)
                {
                    // Battered and kept so (its design's nanites mended it back to full in two minutes); it can
                    // still be killed. Read once its core is up: set at the spawn, MaxHp read 0 and it was gone.
                    if (Unit.Live(mech) && mech.mech != null && mech.mech.MaxHp > 0f)
                    {
                        if (!hullSet) { hullSet = true; nearestMiner = NearestMiner(mech.pos); }
                        mech.hp = undying ? mech.mech.MaxHp * hullCap : Mathf.Min(mech.hp, mech.mech.MaxHp * hullCap);
                    }
                    if (hullSet && !Unit.Live(mech) && mechDiedAt < 0f) mechDiedAt = world.time - t0;
                    // Each Digger whose ore changes from the line's to another: where it was sent, how near
                    // the straight way passes our Mech, how far that ore is from it.
                    if (outlyingLine != null)
                        foreach (var u in world.units)
                        {
                            if (!Unit.Live(u) || u.team != 1 || u.Type != UnitType.Worker) continue;
                            if (u.order == Order.Move && (u.orderPos - homeSpot).magnitude < 6f && (u.pos - homeSpot).magnitude > 35f) sentHome.Add(u);
                            var nodeNow = Unit.Live(u.harvestNode) ? u.harvestNode : null;
                            lastNode.TryGetValue(u, out var was);
                            if (nodeNow != null && was != null && nodeNow != was && (was.pos - outlyingLine.pos).magnitude < 35f &&
                                (nodeNow.pos - outlyingLine.pos).magnitude > 20f && Unit.Live(mech) && !movedTo.ContainsKey(u))
                            {
                                movedTo[u] = nodeNow.pos;
                                Vector2 a = u.pos, ab = nodeNow.pos - u.pos;
                                float t = Mathf.Clamp01(Vector2.Dot(mech.pos - a, ab) / Mathf.Max(0.01f, ab.sqrMagnitude));
                                float closest = (a + ab * t - mech.pos).magnitude;
                                moveWayNearest = Mathf.Min(moveWayNearest, closest);
                                moveWayNearestSum += closest;
                                moveNodeFromMech += (nodeNow.pos - mech.pos).magnitude;
                                moveSentDist += ab.magnitude;
                            }
                            if (nodeNow != null) lastNode[u] = nodeNow;
                        }
                    if (Unit.Live(mech))
                    {
                        int near = 0;
                        foreach (var u in world.UnitsNear(mech.pos, 35f))
                            if (Unit.Live(u) && u.team == 1 && !u.def.building && u.Type != UnitType.Worker) near++;
                        armyNearMost = Mathf.Max(armyNearMost, near);
                        int atOurs = 0;
                        foreach (var u in world.UnitsNear(map.StartPos(0), 40f))
                            if (Unit.Live(u) && u.team == 1 && !u.def.building && u.Type != UnitType.Worker) atOurs++;
                        armyAtOursMost = Mathf.Max(armyAtOursMost, atOurs);
                    }
                }
                bool sample = world.time - t0 >= nextSample;
                if (sample) { nextSample += 1f; samples++; }
                int n = 0;
                foreach (var u in world.units)
                {
                    if (!Unit.Live(u) || u.team != 1 || u.Type != UnitType.Worker) continue;
                    if (known.Add(u))
                    {
                        trained++;
                        if (leave && world.time - t0 >= 60f) { trainedAfter++; if (firstAfter < 0f) firstAfter = world.time - t0 - 60f; }
                    }
                    if (sample && Unit.Live(mech) && (u.pos - mech.pos).magnitude < reach) n++;
                    if (sample && u.order == Order.Idle) idleSeconds++;
                    if (sample)
                    {
                        if (u.order == Order.Harvest)
                        {
                            bool atSeam = Unit.Live(u.harvestNode) && (u.pos - u.harvestNode.pos).magnitude < u.harvestNode.def.radius + 3f;
                            if (atSeam) secMine++; else secToSeam++;
                        }
                        else if (u.order == Order.Return) secReturn++;
                        else if (u.order == Order.Move) secMove++;
                        else if (u.order == Order.Idle)
                        {
                            if (u.carrying > 0)
                            {
                                secIdleLoaded++;
                                var f = world.NearestOwnFoundry(1, u.pos);
                                if (f != null && world.MechDanger(1, f.pos, 0f, GameWorld.GuildMechLinger)) secHeldAtFoundry++;
                            }
                            else secIdleEmpty++;
                        }
                        else secOther++;
                    }
                }
                if (sample) { inReach += n; inReachMost = Mathf.Max(inReachMost, n); }
                if (aiC != null && aiC.Dbg.waves > waves0 + waveTexts.Count && waveTexts.Count < 6) waveTexts.Add($"{world.time - t0:0}s {aiC.Dbg.wave}");
                if (sample && aiC != null)
                {
                    var sn = aiC.Perception.Snap;
                    if (sn != null && sn.eMech && sn.eMechSeenAgo < 4f) seenSeconds++;
                    if (!aiC.Budget.Can(2)) lowBudgetSeconds++;
                }
            }
            world.Event -= OnEvent;
            // Read before the spawned units are cleared below.
            string mechEnd = !outlying ? "" : mechDiedAt >= 0f ? $"killed {mechDiedAt:0} s in" : Unit.Live(mech) && mech.mech != null ? $"alive at {mech.hp / mech.mech.MaxHp * 100f:0}%" : "gone";
            int end = 0;
            foreach (var u in world.units) if (Unit.Live(u) && u.team == 1 && u.Type == UnitType.Worker) end++;
            int homeAfter = HomeMiners();
            bool alive = Unit.Live(mech) || leave;
            int foundries = 0; foreach (var u in world.units) if (Unit.Live(u) && u.team == 1 && u.Type == UnitType.Foundry && u.Complete) foundries++;
            var snapEnd = GameBootstrap.Instance != null && GameBootstrap.Instance.AI != null ? GameBootstrap.Instance.AI.Perception.Snap : null;
            string after = $"; its main Foundry {(Unit.Live(foundry) ? "standing" : "destroyed")}, {foundries} Foundries" +
                           (snapEnd != null ? $", their Mech {(snapEnd.eMech ? $"remembered, seen {snapEnd.eMechSeenAgo:0} s ago" : "not remembered")}" : "");
            ClearSpawned();
            Time.timeScale = 1f;
            string economy = $"; idle Digger-seconds {idleSeconds}, ore mined {world.factions[1].oreMined - mined0}" +
                             $"; Digger-seconds mining {secMine}, to a seam {secToSeam}, returning {secReturn}, moved off {secMove}, " +
                             $"idle loaded {secIdleLoaded} (its Foundry in their Mech's reach {secHeldAtFoundry}), idle empty {secIdleEmpty}, other {secOther}";
            string orders = economy + (aiC != null ? $"; step 5b cleared {aiC.Dbg.diggersCleared - cleared0} and moved {aiC.Dbg.diggersMoved - moved0} Diggers, {aiC.Budget.denied - denied0} actions refused for the APM cap" +
                                                     $"; their Mech seen in the last 4 s at {seenSeconds} of {samples} samples, budget under 2 at {lowBudgetSeconds}" +
                                                     $"; waves started {aiC.Dbg.waves - waves0} (their Mech away {aiC.Dbg.mechWindows - away0}, hurt {aiC.Dbg.hurtWindows - hurt0}){(waveTexts.Count > 0 ? ": " + string.Join(" | ", waveTexts) : "")}" +
                                                     $"; actions in the window: spent {TallyDelta(aiC, "spentBy", spent0)}; refused {TallyDelta(aiC, "refusedBy", refused0)}" : "");
            string lineNote = line2 != null ? $"; mining at the second line at the end {MinersBy(line2)}" : "";
            if (outlying)
                lineNote += (wayTower != null ? $"; {lostToTower} Diggers lost in the Sentinel's reach, {sentHome.Count} sent home from far out" : "") + $"; our Mech put down {(at - outlyingLine.pos).magnitude:0} m from that line's Foundry, the nearest of its Diggers {nearestMiner:0} m off, reach {reach:0} m" +
                            $"; at that line {lostAtLine} Diggers lost, the AI's army within 35 m of our Mech {armyNearMost} at most (within 40 m of our base, held standing, {armyAtOursMost}), our Mech {mechEnd}" +
                            (rich ? "; the AI's ore held at 2,500 or more" : "") +
                            (hunting ? $"; our Mech hunting on its own (no bay){(undying ? ", held at its hull cap (undying)" : "")}, travelled {travelled:0} m, Diggers lost anywhere {diggersLost}" : "") +
                            (chase ? $"; our Mech sent after the AI's nearest worker every 2.5 s (undying), travelled {travelled:0} m, Diggers lost anywhere {diggersLost}" : "") +
                            (GameWorld.LegacyGuild ? "" : $"; the guild ({(GameWorld.LegacyGuildMech ? "first answer to their Mech, LegacyGuildMech" : "homeward answer to their Mech")}; both sides' counters): workers cleared {world.GuildCleared - guildCleared0}, seams changed {world.GuildMoved - guildMoved0}") +
                            (movedTo.Count > 0 ? $"; moved off the line {movedTo.Count}: sent {moveSentDist / movedTo.Count:0} m on average to ore {moveNodeFromMech / movedTo.Count:0} m from our Mech, the straight way passing it at {moveWayNearestSum / movedTo.Count:0} m on average ({moveWayNearest:0} at the nearest); of them lost on the way {movedDiedOnWay}, at that ore {movedDiedAtNode}, back at the line {movedDiedBack}" : "; moved off the line 0");
            string seen = secondNote + (walk ? $"walked in from {(from - foundry.pos).magnitude:0} m (the AI first had it in memory {(firstSeen >= 0f ? $"{firstSeen - t0:0} s in" : "never")}; Diggers lost more than 3 s after that {lostAfterSeen}), " : "");
            report = seen + $"our Mech ({reach:0} m reach{(alive ? "" : ", killed")}) stood {(at - foundry.pos).magnitude:0} m from the AI's main Foundry, {(at - node.pos).magnitude:0} m from the ore {most} of its Diggers mined, " +
                     $"{world.time - t0:0} s from {t0:0} s: the AI lost {diggersLost} Diggers and trained {trained} (Diggers {diggers0} -> {end}), lost {soldiersLost} soldiers; " +
                     $"Diggers in the Mech's reach {(samples > 0 ? (float)inReach / samples : 0f):0.0} on average, {inReachMost} at most; ore {ore0} -> {world.factions[1].ore}; winner {world.winner}" +
                     orders + lineNote + (leave ? $"; the Mech taken away at 60 s: {trainedAfter} Diggers trained in the 60 s after, the first {(firstAfter >= 0f ? $"{firstAfter:0} s after" : "never")}; Diggers mining by the main Foundry {homeBefore} before, {homeWhileThere} when it left, {homeAfter} at the end" : "") + after;
        }

        void HoldOurBase()
        {
            foreach (var u in world.units)
                if (Unit.Live(u) && u.team == 0 && u.def.building && u.Complete) u.hp = u.def.hp;
        }

        const System.Reflection.BindingFlags Priv = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance;

        static Dictionary<int, int> BudgetTally(Commander c, string field)
        {
            if (c == null) return new Dictionary<int, int>();
            return new Dictionary<int, int>((Dictionary<int, int>)typeof(Commander).GetField(field, Priv).GetValue(c));
        }

        static string TallyDelta(Commander c, string field, Dictionary<int, int> before)
        {
            var now = BudgetTally(c, field);
            var names = (Dictionary<int, string>)typeof(Commander).GetField("siteNames", Priv).GetValue(c);
            var l = new List<KeyValuePair<int, int>>();
            foreach (var kv in now)
            {
                before.TryGetValue(kv.Key, out int had);
                if (kv.Value > had) l.Add(new KeyValuePair<int, int>(kv.Key, kv.Value - had));
            }
            l.Sort((a, b) => b.Value.CompareTo(a.Value));
            var parts = new List<string>();
            for (int i = 0; i < l.Count && i < 6; i++) parts.Add($"{(names.TryGetValue(l[i].Key, out var nm) ? nm : l[i].Key.ToString())} {l[i].Value}");
            return parts.Count > 0 ? string.Join(", ", parts) : "none";
        }

        IEnumerator Hold(float seconds)
        {
            float until = world.time + seconds;
            while (world.time < until && world.winner < 0) { yield return null; HoldOurBase(); }
        }

        float NearestMiner(Vector2 p)
        {
            float best = 1e9f;
            foreach (var u in world.units)
                if (Unit.Live(u) && u.team == 1 && u.Type == UnitType.Worker) best = Mathf.Min(best, (u.pos - p).magnitude);
            return best;
        }

        int MinersBy(Unit f)
        {
            int m = 0;
            foreach (var u in world.units)
                if (Unit.Live(u) && u.team == 1 && u.Type == UnitType.Worker && Unit.Live(u.harvestNode) && (u.harvestNode.pos - f.pos).magnitude < 25f) m++;
            return m;
        }
    }

    [NoAutoStaticsCleanup]
    public sealed class ScoutTripTrial : BugTrial
    {
        public static bool Outer;

        IEnumerator Start()
        {
            yield return EnsureMatch();
            if (!Ready) { report = "no match running"; yield break; }
            if (Commander.Suspended) { report = "the opponent AI is silenced"; yield break; }
            if (world.time > 5f) { report = $"the match is {world.time:0} s old: restart play and call it from the title screen"; yield break; }
            var ai = GameBootstrap.Instance != null ? GameBootstrap.Instance.AI : null;
            if (ai == null) { report = "no opponent Commander"; yield break; }
            Time.timeScale = 8f;
            Vector2 ours = map.StartPos(0), theirs = map.StartPos(1);
            string outer = "";
            if (Outer)
            {
                Vector2 toward = (theirs - ours).normalized;
                for (int k = 0; k < 24 && outer.Length == 0; k++)
                {
                    float a = (k % 2 == 0 ? 1 : -1) * (k / 2) * 0.12f;
                    var at = ours + new Vector2(toward.x * Mathf.Cos(a) - toward.y * Mathf.Sin(a), toward.x * Mathf.Sin(a) + toward.y * Mathf.Cos(a)) * 22f;
                    if (world.CanPlace(UnitType.Bunkhouse, at)) { Put(UnitType.Bunkhouse, 0, at); outer = $", a Bunkhouse of ours {(at - ours).magnitude:0} m out toward them"; }
                }
                if (outer.Length == 0) outer = ", no room for the Bunkhouse out front";
            }
            float tKnown = -1f, tFoundry = -1f, offAtFoundry = -1f, offAtKnown = -1f, nearest = 1e9f, tHome = -1f;
            Unit scout = null;
            var came = new HashSet<Unit>();
            while (world.time < 300f && world.winner < 0)
            {
                yield return null;
                foreach (var u in world.units)
                    if (Unit.Live(u) && u.team == 0 && u.def.building && u.Complete) u.hp = u.def.hp;
                var snap = ai.Perception.Snap;
                if (snap == null) continue;
                if (tKnown < 0f && snap.enemyBaseKnown) { tKnown = world.time; offAtKnown = (snap.enemyBase - ours).magnitude; }
                if (tFoundry < 0f && snap.eFoundries > 0) { tFoundry = world.time; offAtFoundry = (snap.enemyBase - ours).magnitude; }
                foreach (var u in world.units)
                {
                    if (!Unit.Live(u) || u.team != 1 || u.Type != UnitType.Worker) continue;
                    float d = (u.pos - ours).magnitude;
                    if (d < 45f) came.Add(u);
                    if (d < nearest) { nearest = d; scout = u; }
                }
                if (tFoundry >= 0f && tHome < 0f && scout != null && Unit.Live(scout) && (scout.pos - theirs).magnitude < 50f) tHome = world.time;
            }
            var end = ai.Perception.Snap;
            Time.timeScale = 1f;
            string fate = scout == null ? "no Digger left home" :
                          !Unit.Live(scout) ? "died" :
                          $"alive, {(scout.pos - ours).magnitude:0} m from our base and {(scout.pos - theirs).magnitude:0} m from its own, {scout.order}{(Unit.Live(scout.harvestNode) ? " (mining)" : "")}";
            report = $"{world.time:0} s{outer}: our base known at {(tKnown >= 0f ? $"{tKnown:0} s ({offAtKnown:0} m off)" : "never")}, our Foundry remembered at {(tFoundry >= 0f ? $"{tFoundry:0} s" : "never")} " +
                     $"(base then believed {offAtFoundry:0} m off, at the end {(end != null ? (end.enemyBase - ours).magnitude : -1f):0} m); " +
                     $"its nearest Digger came {nearest:0} m from our base's middle, {(tHome >= 0f ? $"home at {tHome:0} s" : "never home")}, {fate}; {came.Count} of its Diggers came within 45 m; winner {world.winner}";
        }
    }

    [NoAutoStaticsCleanup]
    public sealed class DryExpandTrial : BugTrial
    {
        public static float CutAt = 240f;
        public static bool Blind;

        IEnumerator Start()
        {
            yield return EnsureMatch();
            if (!Ready) { report = "no match running"; yield break; }
            if (Commander.Suspended) { report = "the opponent AI is silenced"; yield break; }
            Time.timeScale = 8f;
            float cutAt = CutAt;
            while (world.time < cutAt && world.winner < 0) { yield return null; HoldOurBase(); }
            var before = new HashSet<Unit>();
            foreach (var u in world.units) if (Unit.Live(u) && u.team == 1 && u.Type == UnitType.Foundry) before.Add(u);
            if (before.Count == 0) { report = "the AI has no Foundry"; yield break; }
            int cut = 0, left = 0;
            foreach (var n in world.units)
            {
                if (!Unit.Live(n) || n.Type != UnitType.Ore || n.oreLeft <= 0) continue;
                bool near = false;
                foreach (var f in before) if ((n.pos - f.pos).magnitude < 25f) near = true;
                if (!near) continue;
                if (n.oreLeft > 300) { n.oreLeft = 300; cut++; }
                left += n.oreLeft;
            }
            bool blind = Blind;
            int forgot = 0;
            if (blind)
            {
                var grid = typeof(GameWorld).GetField("explored", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)?.GetValue(world) as byte[][];
                if (grid == null) { report = "could not reach the explored grid"; yield break; }
                float cell = world.VisCell;
                for (int z = 0; z < world.VIS; z++)
                    for (int x = 0; x < world.VIS; x++)
                    {
                        var c = new Vector2((x + 0.5f) * cell, (z + 0.5f) * cell);
                        bool near = false;
                        foreach (var f in before) if ((c - f.pos).magnitude < 30f) near = true;
                        if (!near && grid[1][z * world.VIS + x] != 0) { grid[1][z * world.VIS + x] = 0; forgot++; }
                    }
            }
            var F = world.factions[1];
            var ai = GameBootstrap.Instance != null ? GameBootstrap.Instance.AI : null;
            var siteTest = typeof(Commander).GetMethod("ExpansionSite", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
            float t0 = world.time, rich = -1f, placed = -1f, nextSample = 0f;
            int oreMin = int.MaxValue, oreMax = 0, richPasses = 0, samples = 0, noSite = 0, busy = 0, able = 0, ableRich = 0, unplaceable = 0, noBuilder = 0;
            Vector2 lastSite = default; int lastRing = -1;
            var line = new StringBuilder(); string planWas = ""; float lineAt = 0f; int struck0 = ai != null ? ai.Dbg.plansStruck : 0, gave0 = world.GuildGaveUp;
            int apart = 0; long busyOre = 0; var busyOn = new Dictionary<UnitType, int>();
            while (world.time - t0 < 240f && world.winner < 0)
            {
                yield return null;
                HoldOurBase();
                if (blind)
                    foreach (var u in world.units)
                        if (Unit.Live(u) && u.team == 1 && !u.def.building && u.Type != UnitType.Worker && u.Type != UnitType.Mech) world.Damage(u, 1e7f, u.pos, null);
                if (ai != null && placed < 0f)
                {
                    string now = "none";
                    foreach (var q in world.Plans) if (q.team == 1 && q.type == UnitType.Foundry) now = $"at {q.pos.x:0},{q.pos.y:0} hands {q.claimers.Count} walkable {world.Reaches(ai.Perception.Home, q.pos)}";
                    if (now != planWas || world.time - t0 >= lineAt)
                    {
                        planWas = now; lineAt = world.time - t0 + 5f;
                        var sn = ai.Perception.Snap;
                        int free = 0, run = 0; foreach (var u in world.units) if (Unit.Live(u) && u.team == 1 && u.Type == UnitType.Worker) { if (u.order == Order.Build) free++; if (u.WorkerRunning) run++; }
                        line.Append($"\n  +{world.time - t0:0.0} s: ore {F.ore}, Foundry plan {now}, sites {(sn != null ? sn.pending : -1)}, last attacked {(sn != null ? sn.sinceAggression : -1f):0} s ago, building {free}, fleeing {run}, struck {ai.Dbg.plansStruck - struck0}, given up {world.GuildGaveUp - gave0}");
                    }
                }
                oreMin = Mathf.Min(oreMin, F.ore); oreMax = Mathf.Max(oreMax, F.ore);
                if (F.ore >= 400) { richPasses++; if (rich < 0f) rich = world.time - t0; }
                // Once a second, before it is placed: could it expand (an explored site, under two
                // buildings going up), and did it hold the price of a Foundry and a Digger's reserve?
                if (placed < 0f && ai != null && siteTest != null && world.time - t0 >= nextSample)
                {
                    nextSample += 1f; samples++;
                    var args = new object[] { ai.Perception.Home, null };
                    bool site = (bool)siteTest.Invoke(ai, args);
                    // Its picture against the ore itself: apart nowhere, reading ore as last seen decided nothing here.
                    foreach (var o in ai.Perception.Ore)
                    {
                        if (!world.Explored(1, o.pos)) continue;
                        int holds = 0;
                        foreach (var u in world.units) if (Unit.Live(u) && u.Type == UnitType.Ore && (u.pos - o.pos).sqrMagnitude < 0.01f) { holds = u.oreLeft; break; }
                        if (Mathf.Abs(holds - o.left) > 60) { apart++; break; }
                    }
                    var snap = ai.Perception.Snap;
                    if (!site) noSite++;
                    else if (snap != null && snap.pending >= 2 && snap.pendingType[(int)UnitType.Foundry] > 0)   // the rest hold nothing back
                    {
                        busy++; busyOre += F.ore;
                        for (int k = 0; k < snap.pendingType.Length; k++) if (snap.pendingType[k] > 0) busyOn[(UnitType)k] = busyOn.TryGetValue((UnitType)k, out int had) ? had + 1 : 1;
                    }
                    else
                    {
                        able++; if (F.ore >= Defs.Get(UnitType.Foundry).cost + 100) ableRich++;
                        // Can a Foundry go up round that site at all (the 8-16 m ring step 3 tries at random)?
                        var siteAt = (Vector2)args[1];
                        int ring = 0;
                        for (int ri = 0; ri < 5; ri++)
                            for (int ai2 = 0; ai2 < 24; ai2++)
                            {
                                float rr = 8f + ri * 2f, aa = ai2 * Mathf.PI / 12f;
                                var at = siteAt + new Vector2(Mathf.Cos(aa), Mathf.Sin(aa)) * rr;
                                if (world.CanPlace(UnitType.Foundry, at) && world.Reaches(ai.Perception.Home, at)) ring++;
                            }
                        if (ring == 0) unplaceable++;
                        lastSite = siteAt; lastRing = ring;
                        int free = 0;
                        foreach (var u in world.units) if (Unit.Live(u) && u.team == 1 && u.Type == UnitType.Worker && u.order != Order.Build) free++;
                        if (free == 0) noBuilder++;
                    }
                }
                if (placed < 0f)
                    foreach (var u in world.units)
                        if (Unit.Live(u) && u.team == 1 && u.Type == UnitType.Foundry && !before.Contains(u)) { placed = world.time - t0; break; }
                if (placed >= 0f && world.time - t0 > placed + 5f) break;
            }
            int diggers = 0; foreach (var u in world.units) if (Unit.Live(u) && u.team == 1 && u.Type == UnitType.Worker) diggers++;
            Time.timeScale = 1f;
            report = (blind ? $"blind ({forgot} cells forgotten, its soldiers removed): " : "") + $"AI's home seams cut at {t0:0} s ({cut} seams, {left} ore left by its {before.Count} Foundries): its ore first reached 400 {(rich >= 0f ? $"{rich:0} s after" : "never")}, " +
                     $"its expansion Foundry {(placed >= 0f ? $"placed {placed:0} s after" : $"not placed in {world.time - t0:0} s")}; ore between {oreMin} and {oreMax} meanwhile; Diggers {diggers}; winner {world.winner}; " +
                     $"before it went up, of {samples} seconds: no explored site {noSite}, held by sites going up, a Foundry among them {busy}{(busy > 0 ? $" ({string.Join(", ", busyOn)}; mean ore {busyOre / busy})" : "")}, able {able} (holding {Defs.Get(UnitType.Foundry).cost + 100}+ ore in {ableRich}; its site had no spot a Foundry fits in {unplaceable}, no free Digger {noBuilder}; " +
                     $"last site {lastSite.x:0},{lastSite.y:0}, {(lastSite - map.StartPos(1)).magnitude:0} m from its base, {lastRing} of 120 ring spots free); ore it has explored read other than it is in {apart}{(placed < 0f || placed > 20f ? line.ToString() : "")}";
        }

        void HoldOurBase()
        {
            foreach (var u in world.units)
                if (Unit.Live(u) && u.team == 0 && u.def.building && u.Complete) u.hp = u.def.hp;
        }
    }

    public sealed class OreMemoryTrial : BugTrial
    {
        IEnumerator Start()
        {
            yield return EnsureMatch();
            if (!Ready) { report = "no match running"; yield break; }
            var ai = GameBootstrap.Instance != null ? GameBootstrap.Instance.AI : null;
            if (ai == null || Commander.Suspended) { report = "no opponent AI thinking"; yield break; }
            const System.Reflection.BindingFlags Priv = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance;
            var oreAt = typeof(Commander).GetMethod("ExploredOre", Priv);
            var minedOut = typeof(Commander).GetMethod("MapMinedOut", Priv);
            var siteTest = typeof(Commander).GetMethod("ExpansionSite", Priv);
            var bars = typeof(Commander).GetField("barredSites", Priv)?.GetValue(ai) as List<Vector3>;
            if (oreAt == null || minedOut == null || siteTest == null || bars == null) { report = "FAIL: a method it reads was not found"; yield break; }
            // Its scouts can win the match here, and a Commander that has won looks at nothing any more: our base is held.
            // `poor`, for the site check: with the other fields barred it would put its Foundry at the deposit and keep it in sight.
            // `alone`, while a field must stay in the fog: its own army and scouts walking past are taken away.
            bool poor = false, alone = false, over = false;
            IEnumerator Keep()
            {
                while (!over && world != null)
                {
                    foreach (var u in world.units) if (Unit.Live(u) && u.team == 0 && u.def.building && u.Complete) u.hp = u.def.hp;
                    if (poor) world.factions[1].ore = Mathf.Min(world.factions[1].ore, 150);
                    if (alone) foreach (var u in world.units.ToArray()) if (Unit.Live(u) && u.team == 1 && !u.def.building && u.Type != UnitType.Worker) world.Damage(u, 1e7f, u.pos, null);
                    yield return null;
                }
            }
            StartCoroutine(Keep());
            yield return Wait(20f);
            var picture = ai.Perception.Ore;
            int fails = 0;
            var sb = new StringBuilder();
            void C(bool ok, string what) { if (!ok) fails++; sb.Append($"\n  {(ok ? "ok" : "FAIL")}: {what}"); }
            var nodeOf = new Dictionary<Outcrop, Unit>();
            foreach (var o in picture)
                foreach (var u in world.units)
                    if (u != null && u.Type == UnitType.Ore && (u.pos - o.pos).sqrMagnitude < 0.01f) { nodeOf[o] = u; break; }
            int Live(Outcrop o) => nodeOf.TryGetValue(o, out var n) && Unit.Live(n) ? n.oreLeft : 0;
            int Wrong(out int seen)
            {
                int bad = 0; seen = 0;
                foreach (var o in picture) if (world.Visible(1, o.pos)) { seen++; if (Mathf.Abs(o.left - Live(o)) > 60) bad++; }   // a load or two since it looked
                return bad;
            }
            int nodes = 0;
            foreach (var u in world.units) if (Unit.Live(u) && u.Type == UnitType.Ore) nodes++;
            int wrong = Wrong(out int inSight);
            C(picture.Count >= nodes && nodes > 0, $"{picture.Count} outcrops in its picture, {nodes} on the map");
            C(inSight > 0 && wrong == 0, $"{inSight} outcrops in its sight, {wrong} read wrong");

            // One of its fields, looked at and left: a man of its walks up, is taken away, and the field is cut and mined out.
            Outcrop far = null;
            Vector2 home = map.StartPos(1), theirs = map.StartPos(0);
            // First the deposit the site check below needs: three outcrops within 16 m (SiteOreMin), in the fog, nearest home.
            Outcrop mid = null; var deposit = new List<Outcrop>();
            foreach (var o in picture)
            {
                float d = (o.pos - home).magnitude;
                if (d < 30f || d > 108f || (o.pos - theirs).magnitude < 35f || world.Visible(1, o.pos)) continue;
                int near = 0; foreach (var q in picture) if ((q.pos - o.pos).magnitude < 15.5f) near++;
                if (near >= 3 && (mid == null || d < (mid.pos - home).magnitude)) mid = o;
            }
            if (mid == null) { report = "FAIL: no deposit in the fog to try" + sb; yield break; }
            foreach (var o in picture)
                if (!world.Visible(1, o.pos) && (o.pos - mid.pos).magnitude > 30f && (o.pos - home).magnitude > 45f && (o.pos - theirs).magnitude > 45f && (far == null || (o.pos - home).magnitude < (far.pos - home).magnitude)) far = o;
            if (far == null) { report = "FAIL: no outcrop in the fog to try" + sb; yield break; }
            Unit Look(Vector2 at) => world.Spawn(UnitType.Skimmer, 1, world.NearestReachable(home, at + (home - at).normalized * 4f), true);
            IEnumerator InSight(Vector2 at, bool want, float most)
            {
                float t0 = world.time;
                while (world.Visible(1, at) != want && world.time - t0 < most) yield return Wait(0.2f);
                yield return Wait(0.3f);
            }
            var man = Look(far.pos);
            yield return InSight(far.pos, true, 5f);
            C(world.Visible(1, far.pos) && far.left == Live(far), $"looked at: reads {far.left}, holds {Live(far)}");
            alone = true;
            if (Unit.Live(man)) world.Damage(man, 1e7f, man.pos, null);
            yield return InSight(far.pos, false, 15f);
            C(!world.Visible(1, far.pos), "back in the fog");
            int was = far.left, siteWas = (int)oreAt.Invoke(ai, new object[] { far.pos, 1f });
            nodeOf[far].oreLeft = 100;
            yield return Wait(1f);
            C(far.left == was, $"cut to 100 in the fog: reads {far.left} (was {was})");
            world.Deplete(nodeOf[far]);
            yield return Wait(8f);   // past its fall, when the outcrop is gone from the world
            int siteNow = (int)oreAt.Invoke(ai, new object[] { far.pos, 1f });
            C(!world.Visible(1, far.pos) && far.left == was && siteNow == siteWas && siteNow > 0, $"mined out in the fog: reads {far.left}, a site there {siteNow} (was {siteWas})");
            alone = false;
            man = Look(far.pos);
            yield return InSight(far.pos, true, 5f);
            siteNow = (int)oreAt.Invoke(ai, new object[] { far.pos, 1f });
            C(world.Visible(1, far.pos) && far.left == 0 && siteNow == 0, $"looked at again: reads {far.left}, a site there {siteNow}");

            // The site it would expand to: the deposit looked at and left, mined out in the fog, still its pick until looked at again.
            foreach (var o in picture) if ((o.pos - mid.pos).magnitude < 28f) deposit.Add(o);
            foreach (var o in picture) if ((o.pos - mid.pos).magnitude >= 28f) bars.Add(new Vector3(o.pos.x, o.pos.y, world.time + 300f));   // no other field to pick
            IEnumerator LookOver()
            {
                alone = false;
                var men = new List<Unit>();
                foreach (var o in deposit) men.Add(Look(o.pos));
                foreach (var o in deposit) yield return InSight(o.pos, true, 5f);
                alone = true;
                foreach (var m in men) if (Unit.Live(m)) world.Damage(m, 1e7f, m.pos, null);
                foreach (var o in deposit) yield return InSight(o.pos, false, 15f);
            }
            bool Pick(out Vector2 at) { var args = new object[] { home, null }; bool ok = (bool)siteTest.Invoke(ai, args); at = (Vector2)args[1]; return ok; }
            poor = true;
            yield return LookOver();
            bool had = Pick(out var first);
            C(had && (first - mid.pos).magnitude < 28f, $"a deposit of {deposit.Count} looked at, {(mid.pos - home).magnitude:0} m out: its site {had}, {(first - mid.pos).magnitude:0} m off");
            foreach (var o in deposit) if (Unit.Live(nodeOf[o])) world.Deplete(nodeOf[o]);
            yield return Wait(8f);
            int seenNow = 0; foreach (var o in deposit) if (world.Visible(1, o.pos)) seenNow++;
            bool still = Pick(out var second);
            C(seenNow == 0 && still && (second - first).magnitude < 0.01f, $"mined out in the fog ({seenNow} in sight): its site {still}, moved {(second - first).magnitude:0} m");
            yield return LookOver();
            C(!Pick(out _), "looked at again: no site there");

            // The whole map mined out: known only once every outcrop has been looked at.
            alone = false;
            foreach (var u in world.units.ToArray()) if (Unit.Live(u) && u.Type == UnitType.Ore) world.Deplete(u);
            yield return Wait(6f);   // MapMinedOut holds its answer 5 s
            int unseen = 0;
            foreach (var o in picture) if (o.left > 0) unseen++;
            bool says = (bool)minedOut.Invoke(ai, null);
            C(unseen > 0 && !says, $"every outcrop gone, {unseen} not looked at since: mined out reads {says}");
            var eyes = new List<Unit>();
            for (int k = 0; k < 4; k++)   // what died on the way is sent again
            {
                foreach (var o in picture) if (o.left > 0) eyes.Add(Look(o.pos));
                yield return Wait(3f);
            }
            yield return Wait(6f);
            unseen = 0;
            foreach (var o in picture) if (o.left > 0) unseen++;
            says = (bool)minedOut.Invoke(ai, null);
            C(unseen == 0 && says, $"every outcrop looked at ({unseen} left): mined out reads {says}");
            over = true;
            report = (world.winner >= 0 ? "NOT JUDGED, the match ended first: " : "") + $"ore as last seen, {fails} failed (match {world.time:0} s, winner {world.winner})" + sb;
        }
    }

    public sealed class IncomeGoneTrial : BugTrial
    {
        IEnumerator Start()
        {
            yield return EnsureMatch();
            if (!Ready) { report = "no match running"; yield break; }
            var ai = GameBootstrap.Instance != null ? GameBootstrap.Instance.AI : null;
            if (ai == null || Commander.Suspended) { report = "no opponent AI thinking"; yield break; }
            const System.Reflection.BindingFlags Priv = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance;
            var over = typeof(Commander).GetMethod("OreOver", Priv);
            var dead = typeof(Commander).GetMethod("EconomyDead", Priv);
            if (over == null || dead == null) { report = "FAIL: a method it reads was not found"; yield break; }
            bool Over() => (bool)over.Invoke(ai, null);
            var F = world.factions[1];
            Vector2 home = map.StartPos(1);
            int fails = 0;
            var sb = new StringBuilder();
            void C(bool ok, string what) { if (!ok) fails++; sb.Append($"\n  {(ok ? "ok" : "FAIL")}: {what}"); }
            var mine = new List<Unit>();
            List<Unit> Mine(UnitType t) { mine.Clear(); foreach (var u in world.units) if (Unit.Live(u) && u.team == 1 && u.Type == t) mine.Add(u); return mine; }
            int Working() { int k = 0; foreach (var u in world.units) if (Unit.Live(u) && u.team == 1 && u.def.harvester && (u.order == Order.Harvest || u.order == Order.Return)) k++; return k; }
            int Count(System.Func<Unit, bool> on) { int k = 0; foreach (var u in world.units) if (Unit.Live(u) && u.team == 1 && u.def.harvester && on(u)) k++; return k; }
            // Every frame for some seconds; true at the first one `stop` holds.
            bool hit = false;
            IEnumerator Hold(float secs, System.Action each, System.Func<bool> stop)
            {
                hit = false;
                float t = world.time;
                while (world.time - t < secs && world.winner < 0)
                {
                    yield return null;
                    foreach (var u in world.units) if (Unit.Live(u) && u.team == 0 && u.def.building && u.Complete) u.hp = u.def.hp;
                    each?.Invoke();
                    if (stop != null && stop()) { hit = true; yield break; }
                }
            }
            void StrikeFoundryPlans() { foreach (var q in world.Plans.ToArray()) if (q.team == 1 && q.type == UnitType.Foundry) world.CmdCancelPlan(q); }
            Time.timeScale = 8f;
            yield return Hold(200f, null, null);

            // Down to its main Foundry, home dry, the nearest deposit out still full; the rest set aside until their Mech has
            // passed it (a line out of its ring mined on, and nobody was off work).
            Unit main = null;
            foreach (var f in Mine(UnitType.Foundry)) if (main == null || (f.pos - home).magnitude < (main.pos - home).magnitude) main = f;
            foreach (var f in Mine(UnitType.Foundry).ToArray()) if (f != main) world.Damage(f, 1e7f, f.pos, null);
            int left = 0;
            var aside = new List<KeyValuePair<Unit, int>>();
            bool AtMain(Unit u) => (u.pos - home).magnitude < 27f || (main != null && (u.pos - main.pos).magnitude < 27f);
            Unit field = null;
            foreach (var u in world.units)
                if (Unit.Live(u) && u.Type == UnitType.Ore && u.oreLeft > 0 && !AtMain(u) && (field == null || (u.pos - home).magnitude < (field.pos - home).magnitude)) field = u;
            if (field == null) { report = "FAIL: no ore away from its base"; yield break; }
            Vector2 line = field.pos;
            foreach (var u in world.units.ToArray())
            {
                if (!Unit.Live(u) || u.Type != UnitType.Ore) continue;
                if (AtMain(u)) world.Deplete(u);
                else if ((u.pos - line).magnitude < 25f) left++;
                else { aside.Add(new KeyValuePair<Unit, int>(u, u.oreLeft)); u.oreLeft = 0; }
            }
            C(left > 0, $"home seams gone at {world.time:0} s, {left} outcrops left, {(line - home).magnitude:0} m out");
            F.ore = 300;
            yield return Hold(20f, StrikeFoundryPlans, null);   // its Diggers walk out to them

            // Each case starts with the income counted afresh: what one leaves decided the next before it began.
            var since = typeof(Commander).GetField("incomeGoneSince", Priv);
            var seen = typeof(GameWorld).GetField("guildMechSeen", Priv)?.GetValue(world) as float[];
            var at = typeof(GameWorld).GetField("guildMechAt", Priv)?.GetValue(world) as Vector2[];
            if (since == null || seen == null || at == null) { report = "FAIL: a field it reads was not found"; yield break; }
            void Afresh() => since.SetValue(ai, -1f);
            void Mech() { seen[1] = world.time; at[1] = line; }   // the guild's own sighting of it
            void EmptyHanded() { foreach (var u in world.units) if (Unit.Live(u) && u.team == 1 && u.def.harvester) u.carrying = 0; }

            // Their Mech passes: seen at that line for 5 s, then what the guild's keep-off does. Empty hands and no ore to build with.
            Afresh();
            float t0 = world.time, offSince = -1f, offMost = 0f, workAgain = -1f;
            yield return Hold(60f, () =>
            {
                StrikeFoundryPlans(); F.ore = 45;
                if (world.time - t0 < 5f) Mech();
                if (world.time - t0 < 30f) EmptyHanded();
                if (Working() > 0) { offSince = -1f; if (offMost > 0f && workAgain < 0f) workAgain = world.time - t0; }
                else { if (offSince < 0f) offSince = world.time; offMost = Mathf.Max(offMost, world.time - offSince); }
            }, Over);
            C(!hit && offMost > 15f && workAgain > 0f, $"their Mech seen at that line for 5 s: nobody mining for {offMost:0} s (over 15 to judge), {(workAgain >= 0f ? $"mining again {workAgain:0} s after it came" : "not mining again")}; income taken for gone {(hit ? $"after {world.time - t0:0} s" : "never in 60 s")}");

            // Their Mech stays until the income is taken for gone, its savings may go, then it kills every Digger and leaves.
            F.ore = 300;
            Afresh();
            t0 = world.time;
            float goneAt = -1f;
            yield return Hold(120f, () => { StrikeFoundryPlans(); Mech(); EmptyHanded(); if (goneAt < 0f && Over()) goneAt = world.time; }, () => goneAt >= 0f && world.time - goneAt > 12f);
            bool parked = hit;
            float parkedFor = goneAt - t0;
            int kept = F.ore;
            seen[1] = -1e9f;
            foreach (var u in world.units.ToArray()) if (Unit.Live(u) && u.team == 1 && u.def.harvester) world.Damage(u, 1e7f, u.pos, null);
            t0 = world.time;
            yield return Hold(1f, null, null);
            yield return Hold(90f, null, () => Working() > 0);
            C(parked && kept >= 50 && hit, $"their Mech stays, income taken for gone {(parked ? $"after {parkedFor:0} s" : "never in 120 s")}: {kept} ore kept of 300 (50 or more), every Digger then killed, one mining again {(hit ? $"{world.time - t0:0} s after" : "never in 90 s")}");
            foreach (var kv in aside) if (Unit.Live(kv.Key)) { kv.Key.oreLeft = kv.Value; if (!world.OreNodes.Contains(kv.Key)) world.OreNodes.Add(kv.Key); }

            // Every Digger lost, none trained for 60 s (their Mech by the Foundry), then left alone.
            Afresh();
            yield return Hold(60f, () =>
            {
                StrikeFoundryPlans(); F.ore = 300;
                foreach (var u in world.units.ToArray()) if (Unit.Live(u) && u.team == 1 && u.def.harvester) world.Damage(u, 1e7f, u.pos, null);
                foreach (var f in Mine(UnitType.Foundry)) f.queue.Clear();
            }, null);
            bool gone = Over();
            t0 = world.time;
            yield return Hold(90f, null, () => Working() > 0);
            C(hit, $"every Digger lost, none trainable 60 s (income gone then: {gone}): one mining again {(hit ? $"{world.time - t0:0} s after" : "never in 90 s")}, ore {F.ore}");

            // The map mined out, fields out in the fog still full in its picture (written there: what a scout had seen
            // differed from map to map); Diggers at plan, 420 ore.
            void Phantom() { foreach (var o in ai.Perception.Ore) if ((o.pos - home).magnitude > 45f && !world.Visible(1, o.pos)) o.left = 1500; }
            for (int k = Mine(UnitType.Worker).Count; k < 24; k++) world.Spawn(UnitType.Worker, 1, world.NearestReachable(home, home + new Vector2(Mathf.Cos(k), Mathf.Sin(k)) * 9f), true);
            foreach (var u in world.units.ToArray()) if (Unit.Live(u) && u.Type == UnitType.Ore) world.Deplete(u);
            yield return Hold(90f, () => { StrikeFoundryPlans(); Phantom(); F.ore = 420; }, () => Working() == 0);
            yield return Hold(6f, () => { StrikeFoundryPlans(); Phantom(); F.ore = 420; }, null);   // MapMinedOut holds its answer 5 s
            foreach (var f in Mine(UnitType.Foundry)) f.queue.Clear();
            F.ore = 420;
            Afresh();
            bool early = Over();
            t0 = world.time;
            // Held at 420 until the rule speaks: let go, a side whose picture a scout had put right spent it whatever the rule.
            yield return Hold(75f, () => { StrikeFoundryPlans(); Phantom(); F.ore = 420; }, Over);
            bool spoke = hit;
            float after = world.time - t0;
            t0 = world.time;
            yield return Hold(60f, Phantom, () => F.ore < 400);
            C(!early && spoke && hit, $"mined out in the fog, fields there still full in its picture, 420 ore, {Mine(UnitType.Worker).Count} Diggers (income gone at the start: {early}): income taken for gone {(spoke ? $"after {after:0} s" : "never in 75 s")}, {(hit ? $"spent {world.time - t0:0} s later (ore {F.ore})" : $"still holding {F.ore} 60 s later")}");

            // Its last Foundry lost, Diggers alive, less than another costs.
            yield return Hold(6f, () => { StrikeFoundryPlans(); Phantom(); F.ore = 30; foreach (var f in Mine(UnitType.Foundry).ToArray()) world.Damage(f, 1e7f, f.pos, null); }, null);
            Afresh();
            early = Over();
            t0 = world.time;
            yield return Hold(90f, () => { StrikeFoundryPlans(); Phantom(); F.ore = 30; },
                () => (bool)dead.Invoke(ai, new object[] { ai.Perception.Snap }));
            C(!early && hit && Mine(UnitType.Worker).Count > 0 && Mine(UnitType.Foundry).Count == 0, $"no Foundry, 30 ore, {Mine(UnitType.Worker).Count} Diggers (income gone at the start: {early}): sends what it has {(hit ? $"{world.time - t0:0} s after" : "never in 90 s")}; winner {world.winner}");
            Time.timeScale = 1f;
            report = $"income gone, {fails} failed" + sb;
        }

        protected override void OnDestroy() { base.OnDestroy(); Time.timeScale = 1f; }
    }

    [NoAutoStaticsCleanup]
    public sealed class MapSweepTrial : BugTrial
    {
        public static int Count = 200;
        /// <summary>With the new combat's walls placed on each map and the NavMesh rebuilt (phase 5).</summary>
        public static bool Cover;
        /// <summary>The layout of the next sweep; the 1 v 1 field if none is set.</summary>
        public static MapLayout On;
        /// <summary>The finished report: the scene reload at the end takes this trial with it.</summary>
        public static string Last;

        /// <summary>Where the NavMesh is by each place of this map; places it is not by are left out.</summary>
        internal static List<Vector3> PlacesOn(MapInfo info, int mask)
        {
            var at = new List<Vector3>();
            foreach (var p in info.Layout.places)
                if (UnityEngine.AI.NavMesh.SamplePosition(info.Ground(p), out var hit, 8f, mask)) at.Add(hit.position);
            return at;
        }

        IEnumerator Start()
        {
            var info = MapInfo.Instance;
            bool cover = Cover;
            Cover = false;
            var on = On ?? MapLayout.Pair;
            On = null;
            var walks = new List<float>();   // on foot from each base to the nearest other
            long bakeMs = 0, allMs = 0;
            var rt = info != null ? info.GetComponent<MapRuntime>() : null;
            if (rt == null || rt.kit == null) { report = "no map runtime"; yield break; }
            int count = Count, mask = GameWorld.GroundAreas;
            var rng = new System.Random(20261021);
            int notJoined = 0, unreachable = 0, oreCut = 0, orePocketed = 0, corridorsMaxed = 0, fewExp = 0, done = 0, offMesh = 0;
            int clusters = 0, pieces = 0, runs = 0, dropped = 0, fewCover = 0, centresOpen = 0, ditchCount = 0, footCut = 0, ditchRound = 0, ditchUnsampled = 0;
            var walls = new List<CoverWall>();
            var ditches = new List<(Vector2 a, Vector2 b)>();
            var surface = info.GetComponent<Unity.AI.Navigation.NavMeshSurface>();
            var bad = new StringBuilder();
            var path = new UnityEngine.AI.NavMeshPath();
            float t0 = Time.realtimeSinceStartup;
            for (int k = 0; k < count; k++)
            {
                uint seed = (uint)rng.Next(1, int.MaxValue);
                MapGenerator.Result r = null;
                string threw = null;
                try { r = MapGenerator.Generate(info, rt.kit, seed, bakeNavMesh: true, sharedMaterials: false, on); }
                catch (System.Exception e) { threw = $"{e.GetType().Name}: {e.Message}"; }
                done++;
                if (threw != null) { bad.Append($"\n{seed}: Generate threw {threw}"); notJoined++; yield return null; continue; }
                bakeMs += r.navMs; allMs += r.heightsMs + r.splatMs + r.objectsMs + r.navMs;
                var problems = new List<string>();
                if (cover && surface != null)
                {
                    // Generate made new terrain data: the deformer must dig that, as a match's would.
                    GroundDeformer.Instance?.Init(info);
                    MapGenerator.DigDitches(info, GroundDeformer.Instance, seed, ditches, tell: false);
                    ditchCount += ditches.Count;
                    var cr = MapGenerator.PlaceCover(info, rt.kit, seed, walls, ditches);
                    if (walls.Count > 0 || ditches.Count > 0) MapGenerator.Rebuild(surface);
                    cr.dropped = MapGenerator.OpenCutWays(info, surface, walls);
                    // A ditch is no wall: a ground unit walks down one side and up the other, not round its end.
                    foreach (var dt in ditches)
                    {
                        Vector2 mid = (dt.a + dt.b) * 0.5f, ab = (dt.b - dt.a).normalized, nn = new Vector2(-ab.y, ab.x);
                        float o = MapGenerator.DitchOuter + 1.5f;
                        if (!UnityEngine.AI.NavMesh.SamplePosition(info.Ground(mid + nn * o), out var h1, 1f, mask) ||
                            !UnityEngine.AI.NavMesh.SamplePosition(info.Ground(mid - nn * o), out var h2, 1f, mask)) { ditchUnsampled++; continue; }
                        UnityEngine.AI.NavMesh.CalculatePath(h1.position, h2.position, mask, path);
                        float plen = 0f;
                        for (int i = 1; i < path.corners.Length; i++) plen += (path.corners[i] - path.corners[i - 1]).magnitude;
                        if (path.status != UnityEngine.AI.NavMeshPathStatus.PathComplete || plen > 2f * o * 1.6f)
                        { ditchRound++; problems.Add($"a ditch at {mid} a ground unit goes round ({path.status}, {plen:0} m)"); }
                    }
                    clusters += cr.clusters; pieces += cr.pieces; runs += walls.Count; dropped += cr.dropped;
                    if (cr.clusters < 8) { fewCover++; problems.Add($"only {cr.clusters} cover clusters"); }
                    // Nothing walks through a wall but a Mauler.
                    foreach (var w in walls)
                    {
                        var mid = info.Ground(w.Mid);
                        if (UnityEngine.AI.NavMesh.SamplePosition(mid, out var hm, 0.2f, mask) && new Vector2(hm.position.x - w.Mid.x, hm.position.z - w.Mid.y).magnitude < 0.2f) centresOpen++;
                    }
                }
                if (r.unreachable.Count > 0) { unreachable++; problems.Add($"{r.unreachable.Count} places the generator could not join"); }
                if (r.corridorsUsedUp) { corridorsMaxed++; problems.Add($"{r.corridors} corridors carved (the limit)"); }
                if (r.OreShort)
                { fewExp++; problems.Add($"ore short: {r.oreSites} Foundry sites, {r.scatteredOre} scattered{(r.homeForced ? ", home layout forced" : "")}"); }
                var bases = PlacesOn(info, mask);
                if (bases.Count < on.places.Length) { offMesh++; problems.Add($"{on.places.Length - bases.Count} places off the NavMesh"); }
                else
                {
                    int apart = 0, footApart = 0;
                    for (int i = 1; i < bases.Count; i++)
                    {
                        if (!MapGenerator.WayThere(on, path, bases[0], bases[i], mask)) apart++;
                        if (!cover) continue;
                        if (!MapGenerator.WayThere(on, path, bases[0], bases[i], GameWorld.FootAreas)) footApart++;
                    }
                    if (apart > 0) { notJoined++; problems.Add($"no ground path from the first place to {apart} of the others"); }
                    if (footApart > 0) { footCut++; problems.Add($"no soldier's path from the first place to {footApart} of the others"); }
                    for (int i = 0; i < on.starts; i++)
                    {
                        float least = float.MaxValue;
                        for (int j = 0; j < on.starts; j++)
                        {
                            if (i == j) continue;
                            UnityEngine.AI.NavMesh.CalculatePath(bases[i], bases[j], mask, path);
                            if (path.status != UnityEngine.AI.NavMeshPathStatus.PathComplete) continue;
                            float len = 0f;
                            for (int c = 1; c < path.corners.Length; c++) len += (path.corners[c] - path.corners[c - 1]).magnitude;
                            least = Mathf.Min(least, len);
                        }
                        if (least < float.MaxValue) walks.Add(least);
                    }
                    int cut = 0, pocketed = 0;
                    bool Joined(Vector3 to)
                    {
                        foreach (var from in bases) if (MapGenerator.WayThere(on, path, from, to, mask)) return true;
                        return false;
                    }
                    foreach (Transform o in info.oreRoot)
                    {
                        var g = new Vector2(o.position.x, o.position.z);
                        if (UnityEngine.AI.NavMesh.SamplePosition(info.Ground(g), out var ho, 8f, mask) && Joined(ho.position)) continue;
                        // Its seam's carves can close a pocket on one side: reached is a place within a Digger's reach
                        // joined to a base, on any side (MapGenerator.OreReached; Unit.MoveToOre goes there).
                        if (MapGenerator.OreReached(info, g, Joined)) pocketed++; else cut++;
                    }
                    if (cut > 0) { oreCut++; problems.Add($"{cut} ore seams no base reaches"); }
                    if (pocketed > 0) orePocketed++;
                }
                if (problems.Count > 0) bad.Append($"\n{seed}: {string.Join("; ", problems)}");
                report = $"staging ({done}/{count})";
                if (k % 20 == 19) yield return Resources.UnloadUnusedAssets();   // the old maps' terrain, textures and meshes
                yield return null;
            }
            if (cover)
            {
                MapGenerator.CoverRoot(info, true);
                bad.Insert(0, $"\nwith cover: {clusters} clusters, {pieces} pieces, {runs} runs of wall, {ditchCount} ditches in all ({clusters / Mathf.Max(1f, done):0.0} clusters and {ditchCount / Mathf.Max(1f, done):0.0} ditches a map); {dropped} clusters dropped to keep a way open; seeds with fewer than 8 clusters {fewCover}; wall middles a ground unit stands on {centresOpen}; seeds with no soldier's path between the bases {footCut}; ditches a ground unit goes round {ditchRound} ({ditchUnsampled} with no ground NavMesh beside them to try)");
            }
            walks.Sort();
            string far = walks.Count > 0 ? $"{walks[walks.Count / 2]:0} m on foot from a base to the nearest other (median; {walks[0]:0}-{walks[walks.Count - 1]:0})" : "no walks";
            report = $"{done} random map seeds, {on.name}, in {Time.realtimeSinceStartup - t0:0} s ({allMs / Mathf.Max(1, done)} ms a map, {bakeMs / Mathf.Max(1, done)} of it the NavMesh; {far}): bases not joined by ground {notJoined}, a start position off the NavMesh {offMesh}, " +
                     $"seeds with ore seams no base reaches {oreCut} (with an outcrop's nearest ground a pocket, reached from another side: {orePocketed}), places the generator could not join {unreachable}, corridor limit used up {corridorsMaxed}, ore short (under {on.ring * on.bigRings} Foundry sites, scattered short or home forced) {fewExp}" + bad;
            Last = report;
            Debug.Log("[MapSweep] " + report);
            UnityEngine.SceneManagement.SceneManager.LoadScene(UnityEngine.SceneManagement.SceneManager.GetActiveScene().buildIndex);
        }
    }

    public sealed class MinedOutStallTrial : BugTrial
    {
        IEnumerator Start()
        {
            world = GameWorld.Instance; map = MapInfo.Instance;
            var boot = GameBootstrap.Instance;
            if (boot == null || world == null) { report = "no world"; yield break; }
            if (boot.State == MatchState.Playing) { report = "a match is running: restart play and call it from the title screen"; yield break; }
            MatchSettings.spectate = true;
            MatchSettings.aiMemory = false;
            boot.StartMatch();
            yield return new WaitForSecondsRealtime(1f);
            Time.timeScale = 8f;
            yield return Wait(300f);
            int nodes = 0;
            foreach (var n in world.units.ToArray()) if (Unit.Live(n) && n.Type == UnitType.Ore) { world.Deplete(n); nodes++; }
            var a0 = boot.PlayerProxy; var a1 = boot.AI;
            int w0 = a0 != null ? a0.Dbg.waves : 0, w1 = a1 != null ? a1.Dbg.waves : 0;
            string oreAt = $"{world.factions[0].ore}/{world.factions[1].ore}", oreLater = "";
            float t0 = world.time, firstWave = -1f;
            while (world.time - t0 < 480f && world.winner < 0)
            {
                yield return Wait(1f);
                if (oreLater.Length == 0 && world.time - t0 >= 60f) oreLater = $"{world.factions[0].ore}/{world.factions[1].ore}";
                if (firstWave < 0f && ((a0 != null && a0.Dbg.waves > w0) || (a1 != null && a1.Dbg.waves > w1))) firstWave = world.time - t0;
            }
            int[] army = new int[world.SideCount], structs = new int[world.SideCount];
            foreach (var u in world.units)
            {
                if (!Unit.Live(u) || !world.IsSide(u.team)) continue;
                if (u.def.building) structs[u.team]++;
                else if (u.Type != UnitType.Worker && !u.deserted) army[u.team]++;
            }
            Time.timeScale = 1f;
            MatchSettings.spectate = false;
            report = $"{nodes} ore nodes depleted at {t0:0} s; ore {oreAt} then, {oreLater} a minute later; waves after it {(a0 != null ? a0.Dbg.waves - w0 : -1)}/{(a1 != null ? a1.Dbg.waves - w1 : -1)}, " +
                     $"the first {(firstWave >= 0f ? $"{firstWave:0} s after" : "never")}; {world.time - t0:0} s watched, winner {world.winner}; at the end army {army[0]}/{army[1]}, structures {structs[0]}/{structs[1]}";
        }

        // Cut off mid-run it left 8x on for the rest of the session.
        protected override void OnDestroy() { base.OnDestroy(); MatchSettings.spectate = false; Time.timeScale = 1f; }
    }
}
