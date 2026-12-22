// AIEvalRunner.Journal.cs — an evaluation stopped part-way resumes at the next whole game.
//
// Every finished game is written to a journal folder beside the report (<report>.journal/: head.json, one record and
// one trace part a game, each written to a .tmp and renamed). A resume request (Editor: AIEvalMenu.Resume, i.e.
// `editor.sh eval resume`; player: -sfevalresume with the run's own flags and -sfevalout) adds the journal's games up
// as if they had just been played and goes on at the first game it lacks, from that game's start: a match in progress
// is not saved (Unity's crowd and NavMesh state cannot be), and games are independent (seed by game, rolls by opponent).
// Resume is explicit, never automatic: a plain Play or a fresh run never takes a cut-short run up (ClearOnPlay), and a
// fresh run empties the journal. A resume is refused when the code differs (Assembly-CSharp's module id, deterministic
// compiles: same sources, same id; in the Editor also the unit data and the scene's file stamps; in a player its build
// GUID) or the asked-for games, cap or flags differ: one report never mixes two builds.
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEngine;
using StarForge.AI;
using StarForge.World;
using Unity.Scripting.LifecycleManagement;

namespace StarForge.Game
{
    [NoAutoStaticsCleanup]
    public sealed partial class AIEvalRunner
    {
        /// <summary>Editor: the next run takes up the journal (set by AIEvalMenu.Resume with the run keys).</summary>
        public const string PrefResume = "sf_eval_resume";
        /// <summary>Editor: the next run keeps a journal (set by AIEvalMenu for a plain Quick, Full, QuickUnpinned and Resume;
        /// a trial's run sets statics a journal cannot carry, so it keeps none and leaves a stopped run's journal alone).</summary>
        public const string PrefJournal = "sf_eval_journal";
        /// <summary>A player's exit when a resume is refused (no journal, other code or settings): nothing was played.</summary>
        public const int ResumeRefusedExit = 5;

        static bool argResume;      // -sfevalresume
        static int resumedGames;    // games the report took from the journal
        static float priorWall;     // wall seconds of the earlier segments
        static bool journalOn;      // this run writes the journal (FreshJournal/ResumeJournal); off: trials, league games
        static int runExceptions;   // exceptions logged while a run is active (Editor.log rotates with a restart; a resume adds the journal's)
        static bool logHooked;

        [System.Serializable]
        sealed class JournalHead
        {
            public int version = 1;
            public string stamp;
            public int gamesPerKind, onlyKind, firstGame, auditMask, difficulty, loose, detail;
            public float maxSeconds;
            public bool probe, fog, guild, guildMech, rubble, guildProbe, petition, unpinned, drawn;
            // Statics a step before `eval` may set that the runner does not own (AgentInbox clears both at play stop):
            // a resume must find them set as the run had them, or it would mix two arms of an A/B.
            public float testOreScale;
            public bool stickyTargets;
        }

        [System.Serializable]
        sealed class GameRecord
        {
            public int kind, game;
            public bool won, deserted;
            public float length, beliefAcc, flow, flowPeak, firstCorrect, apm, peakApm, switches;
            public long actions, denied;
            public float[] stratUse, labelUse;
            public string line, sums;
            public int desertedAI, desertedOpp, crisesAI, crisesOpp, executed;
            // The run's own counters as they stood after this game (restored from the last record on a resume).
            public float wall, inflMs, navNowMsMax;
            public string capSeen, inflBackend;
            public int[] landedIn, waitedAt;
            public int landings, waits, navStarted, navNow, islandBuilds, exceptions;
        }

        /// <summary>The journal folder of the run this process would write (Editor: beside the default report).</summary>
        public static string JournalDir =>
            (FromArgs && argOut != null ? Path.ChangeExtension(argOut, null)
                                        : Path.Combine(Application.persistentDataPath, "starforge_ai_eval")) + ".journal";

        static string RecordPath(int k, int g) => Path.Combine(JournalDir, $"game_{k}_{g:00}.json");
        static string TracePath(int k, int g) => Path.Combine(JournalDir, $"trace_{k}_{g:00}.txt");
        static string HeadPath => Path.Combine(JournalDir, "head.json");
        static string TraceHeadPath => Path.Combine(JournalDir, "trace_head.txt");

        /// <summary>Editor menu: the journal's run as AIEvalMenu.Run wants it (null: none), and how many games it holds.</summary>
        public static bool JournalRun(out int gamesPerOpponent, out float cap, out int only, out int first, out int done, out int total)
        {
            gamesPerOpponent = 0; cap = 0f; only = -1; first = 0; done = 0; total = 0;
            var h = ReadHead();
            if (h == null) return false;
            gamesPerOpponent = h.gamesPerKind; cap = h.maxSeconds; only = h.onlyKind; first = h.firstGame;
            foreach (var (k, g) in Order(h)) { total++; if (File.Exists(RecordPath(k, g))) done++; }
            return true;
        }

        static JournalHead ReadHead()
        {
            try { return File.Exists(HeadPath) ? JsonUtility.FromJson<JournalHead>(File.ReadAllText(HeadPath)) : null; }
            catch (System.Exception) { return null; }
        }

        /// <summary>The run's games in play order (Finish's).</summary>
        static IEnumerable<(int, int)> Order(JournalHead h)
        {
            for (int k = h.onlyKind >= 0 ? h.onlyKind : 0; k < (int)ScriptedOpponent.Kind.Count && (h.onlyKind < 0 || k == h.onlyKind); k++)
                for (int g = h.firstGame; g < h.firstGame + h.gamesPerKind; g++) yield return (k, g);
        }

        /// <summary>What the results depend on besides the settings: the scripts, and in the Editor the data the scene
        /// loads; in a player its build.</summary>
        static string CodeStamp()
        {
            string mvid;
            try { mvid = typeof(AIEvalRunner).Assembly.ManifestModule.ModuleVersionId.ToString("N"); }
            catch (System.Exception) { mvid = "?"; }
            if (!Application.isEditor) return $"player {mvid} {Application.buildGUID}";
            uint h = 2166136261u;
            void Mix(string s) { foreach (char c in s) h = Fnv(h, c); }
            // What a match loads besides the scripts: unit data, map assets, Resources (the influence compute shader,
            // MechKit, UnitCatalog), prefabs, the scene, and the project's nav, time and physics settings.
            string root = Path.Combine(Application.dataPath, "StarForge");
            string settings = Path.Combine(Path.GetDirectoryName(Application.dataPath), "ProjectSettings");
            var files = new List<string>();
            foreach (var dir in new[] { "Data", "Map", "Resources", "Prefabs" })
                if (Directory.Exists(Path.Combine(root, dir)))
                    files.AddRange(Directory.GetFiles(Path.Combine(root, dir), "*", SearchOption.AllDirectories));
            files.Add(Path.Combine(root, "Scenes", "Battlefield.unity"));
            foreach (var f in new[] { "NavMeshAreas.asset", "TimeManager.asset", "DynamicsManager.asset", "TagManager.asset" })
                files.Add(Path.Combine(settings, f));
            files.Sort(System.StringComparer.Ordinal);
            foreach (var f in files)
            {
                if (f.EndsWith(".meta") || Path.GetFileName(f).StartsWith(".") || !File.Exists(f)) continue;   // .DS_Store: Finder's, not the game's
                var fi = new FileInfo(f);
                Mix(f.StartsWith(root) ? f.Substring(root.Length) : Path.GetFileName(f)); Mix(fi.Length.ToString()); Mix(fi.LastWriteTimeUtc.Ticks.ToString());
            }
            return $"editor {mvid} data {h:x8}";
        }

        JournalHead CurrentHead() => new JournalHead
        {
            stamp = CodeStamp(), gamesPerKind = gamesPerKind, onlyKind = onlyKind, firstGame = firstGame, auditMask = auditMask,
            difficulty = (int)EvalDifficulty, loose = argLoose, detail = argDetail, probe = argProbe, maxSeconds = maxSeconds,
            fog = HoldFogLegacy, guild = HoldGuildLegacy, guildMech = HoldGuildMechLegacy, rubble = HoldRubbleLegacy,
            guildProbe = HoldGuildProbe, petition = HoldPetitionLegacy, unpinned = HoldUnpinned, drawn = Undrawn.Keep,
            testOreScale = Season.TestOreScale, stickyTargets = Unit.StickyTargets,
        };

        /// <summary>Exceptions logged while a run is active, journalled per game (Editor.log does not outlive a restart).</summary>
        static void HookLog()
        {
            if (logHooked) return;
            logHooked = true;
            Application.logMessageReceived += (_, __, type) => { if (active && type == LogType.Exception) runExceptions++; };
        }

        /// <summary>A run without a journal (a trial's, a league game): the journal on disk, if any, stays as it is.</summary>
        static string NoJournal()
        {
            resumedGames = 0; priorWall = 0f; resumeDone = false; journalOn = false; runExceptions = 0;
            HookLog();
            return null;
        }

        /// <summary>A fresh run: an empty journal with this run's head and the trace's header.</summary>
        string FreshJournal()
        {
            resumedGames = 0; priorWall = 0f; resumeDone = false; journalOn = false; runExceptions = 0;
            HookLog();
            try
            {
                if (JournalRun(out _, out _, out _, out _, out int had, out int of) && had > 0)
                    Debug.LogWarning($"[AIEval] dropped a resumable journal of {had} of {of} games: a fresh run replaces it");
                DropJournal();
                Directory.CreateDirectory(JournalDir);
                WriteAtomic(HeadPath, JsonUtility.ToJson(CurrentHead()));
                WriteAtomic(TraceHeadPath, trace.ToString());
                trace = new StringBuilder();
                journalOn = true;
            }
            // Without a journal the run still runs (and its trace stays in memory): it only cannot be resumed.
            catch (System.Exception e) { Debug.LogWarning($"[AIEval] no journal at {JournalDir} ({e.Message}): this run cannot be resumed"); }
            return null;
        }

        /// <summary>Takes the journal's games up; null when the run goes on, else why not.</summary>
        string ResumeJournal()
        {
            resumedGames = 0; priorWall = 0f; resumeDone = false; journalOn = false; runExceptions = 0;
            HookLog();
            var h = ReadHead();
            if (h == null) return $"no journal at {JournalDir}";
            string stamp = CodeStamp();
            if (h.stamp != stamp) return $"the code or data changed since the journal was started ({h.stamp} then, {stamp} now): run it fresh";
            // The run's settings come from the journal (an Editor request carries them; a player's flags must match).
            if (h.gamesPerKind != gamesPerKind || Mathf.Abs(h.maxSeconds - maxSeconds) > 0.01f)
                return $"the journal is a run of {h.gamesPerKind} games per opponent at {h.maxSeconds:0} s, not {gamesPerKind} at {maxSeconds:0} s";
            if (FromArgs && (h.loose != argLoose || h.detail != argDetail || h.probe != argProbe || h.drawn != Undrawn.Keep))
                return "-sfevalloose/-sfevaldetail/-sfevaldrawn differ from the journal's run";
            if (Mathf.Abs(h.testOreScale - Season.TestOreScale) > 1e-6f || h.stickyTargets != Unit.StickyTargets)
                return $"the run had Season.TestOreScale {h.testOreScale}, Unit.StickyTargets {h.stickyTargets}; now {Season.TestOreScale}, {Unit.StickyTargets}: set them as the run had them (the trial's step) before the resume";
            onlyKind = h.onlyKind; firstGame = h.firstGame;
            auditMask = h.auditMask;
            EvalDifficulty = (AIDifficulty)h.difficulty;
            HoldFogLegacy = h.fog; HoldGuildLegacy = h.guild; HoldGuildMechLegacy = h.guildMech; HoldRubbleLegacy = h.rubble;
            HoldGuildProbe = h.guildProbe; HoldPetitionLegacy = h.petition; HoldUnpinned = h.unpinned; Undrawn.Keep = h.drawn;
            kind = onlyKind >= 0 ? onlyKind : 0;
            game = firstGame;
            resumedGames = 0;
            GameRecord last = null;
            foreach (var (k, g) in Order(h))
            {
                GameRecord r = null;
                try { if (File.Exists(RecordPath(k, g))) r = JsonUtility.FromJson<GameRecord>(File.ReadAllText(RecordPath(k, g))); }
                catch (System.Exception) { r = null; }
                if (r == null || r.kind != k || r.game != g || r.stratUse == null || r.labelUse == null || r.line == null)
                {
                    kind = k; game = g;
                    break;
                }
                Accumulate(r);
                last = r;
                resumedGames++;
                kind = k; game = g + 1;   // past the end of the order: Start reports at once
            }
            if (last != null)
            {
                priorWall = last.wall;
                // JsonUtility writes a null string as "": the report reads capSeen non-null as capped frames.
                capSeen = string.IsNullOrEmpty(last.capSeen) ? null : last.capSeen;
                inflBackend = string.IsNullOrEmpty(last.inflBackend) ? null : last.inflBackend;
                inflMs = last.inflMs;
                if (last.landedIn != null) System.Array.Copy(last.landedIn, InfluenceComputeBackend.LandedIn, Mathf.Min(last.landedIn.Length, InfluenceComputeBackend.LandedIn.Length));
                if (last.waitedAt != null) System.Array.Copy(last.waitedAt, InfluenceComputeBackend.WaitedAt, Mathf.Min(last.waitedAt.Length, InfluenceComputeBackend.WaitedAt.Length));
                InfluenceComputeBackend.Landings = last.landings; InfluenceComputeBackend.Waits = last.waits;
                GameWorld.NavRebuildsStarted = last.navStarted; GameWorld.NavRebuildsNow = last.navNow; GameWorld.NavRebuildNowMsMax = last.navNowMsMax;
                islandBuilds = last.islandBuilds;
                runExceptions = last.exceptions;
            }
            resumeDone = resumedGames == Count(h);
            trace = new StringBuilder();   // the header is the journal's, written when the run began
            journalOn = true;
            return null;
        }

        static int Count(JournalHead h) { int n = 0; foreach (var _ in Order(h)) n++; return n; }

        /// <summary>Every game was in the journal (killed between the last game and the report): Start only reports.</summary>
        static bool resumeDone;

        /// <summary>One game into the run's totals (Finish, and each journalled game on a resume).</summary>
        static void Accumulate(GameRecord r)
        {
            var s = stats[r.kind];
            s.games++;
            if (r.won) s.wins++;
            s.length += r.length;
            s.beliefAcc += r.beliefAcc;
            s.flow += r.flow;
            s.flowPeak += r.flowPeak;
            if (r.firstCorrect >= 0f) { s.firstIdent += r.firstCorrect; s.identN++; }
            s.apm += r.apm;
            s.peakApm = Mathf.Max(s.peakApm, r.peakApm);
            s.switches += r.switches;
            s.actions += r.actions;
            s.denied += r.denied;
            for (int i = 0; i < s.stratUse.Length && i < r.stratUse.Length; i++) s.stratUse[i] += r.stratUse[i];
            for (int i = 0; i < s.labelUse.Length && i < r.labelUse.Length; i++) s.labelUse[i] += r.labelUse[i];
            gameLines.Add(r.line);
            sumLines.Add(r.sums);
            gameSeconds += r.length;
            if (r.deserted) moraleGames++;
            desertedAI += r.desertedAI; desertedOpp += r.desertedOpp;
            crisesAI += r.crisesAI; crisesOpp += r.crisesOpp;
            executed += r.executed;
        }

        /// <summary>The finished game's record and trace part, with the run's counters as they stand now.</summary>
        static void SaveGame(GameRecord r)
        {
            r.wall = priorWall + Time.realtimeSinceStartup - wallStart;
            r.capSeen = capSeen; r.inflBackend = inflBackend; r.inflMs = inflMs;
            r.landedIn = (int[])InfluenceComputeBackend.LandedIn.Clone(); r.waitedAt = (int[])InfluenceComputeBackend.WaitedAt.Clone();
            r.landings = InfluenceComputeBackend.Landings; r.waits = InfluenceComputeBackend.Waits;
            r.navStarted = GameWorld.NavRebuildsStarted; r.navNow = GameWorld.NavRebuildsNow; r.navNowMsMax = GameWorld.NavRebuildNowMsMax;
            r.islandBuilds = islandBuilds;
            r.exceptions = runExceptions;
            if (!journalOn) return;   // no journal (a trial's run, or none could be written): the trace stays in memory
            try
            {
                WriteAtomic(TracePath(r.kind, r.game), trace.ToString());
                trace = new StringBuilder();   // replaced, not cleared (see trace)
                WriteAtomic(RecordPath(r.kind, r.game), JsonUtility.ToJson(r));   // last: a record means its trace is there
            }
            catch (System.Exception e) { Debug.LogWarning($"[AIEval] game not journalled ({e.Message}): a resume would play it again"); }
        }

        /// <summary>The report's trace: the journal's header and parts in play order, then what is still in memory.</summary>
        static void JoinTrace(string path)
        {
            var h = journalOn ? ReadHead() : null;   // a run without one has its whole trace in memory
            using (var w = new StreamWriter(path, false, new UTF8Encoding(false)))
            {
                if (h != null)
                {
                    if (File.Exists(TraceHeadPath)) w.Write(File.ReadAllText(TraceHeadPath));
                    foreach (var (k, g) in Order(h))
                        if (File.Exists(TracePath(k, g))) w.Write(File.ReadAllText(TracePath(k, g)));
                }
                w.Write(trace.ToString());
            }
        }

        /// <summary>The journal goes once its report is written, and when a fresh run starts.</summary>
        static void DropJournal()
        {
            try { if (Directory.Exists(JournalDir)) Directory.Delete(JournalDir, true); }
            catch (System.Exception e) { Debug.LogWarning($"[AIEval] the journal at {JournalDir} could not be removed: {e.Message}"); }
        }

        static void WriteAtomic(string path, string text)
        {
            string tmp = path + ".tmp";
            File.WriteAllText(tmp, text);
            if (File.Exists(path)) File.Delete(path);
            File.Move(tmp, path);
        }
    }
}
