// AIEvalMenu.cs — starts the play-mode AI evaluation (see AIEvalRunner).
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using StarForge.Game;
using Unity.Scripting.LifecycleManagement;

namespace StarForge.EditorTools
{
    [NoAutoStaticsCleanup]
    public static class AIEvalMenu
    {
        // Matches run longer since the Mechs (they landed at four or five minutes, and hold
        // a base for a long while), so the caps did too: 420 and 600 s ended every
        // match undecided. Since 2026-11-04 a Mech lands about nine minutes in (seven after
        // its bay stands), so the 720 and 900 s caps leave it 3 and 6 minutes.
        [MenuItem("StarForge/Evaluate AI/Quick (1 game per opponent, 720 s)", priority = 50)]
        public static void Quick() { ClearReplay(); Started(Journalled(AIEvalRunner.QuickGames, AIEvalRunner.QuickCap)); }

        [MenuItem("StarForge/Evaluate AI/Full (5 games per opponent, 900 s)", priority = 51)]
        public static void Full() { ClearReplay(); Started(Journalled(AIEvalRunner.FullGames, AIEvalRunner.FullCap)); }

        // Only these runs keep a journal (AIEvalRunner.Journal.cs): a trial's own Run sets statics a journal cannot carry.
        static bool journalAsk, resumeAsk;
        static string Journalled(int games, float cap, bool resume = false)
        {
            journalAsk = true; resumeAsk = resume;
            try { return Run(games, cap); }
            finally { journalAsk = resumeAsk = false; }
        }

        /// <summary>The step pin's A/B (2026-12-03): a Quick on the frame clock, as every run before the pin
        /// (`editor.sh eval quick-unpinned`).</summary>
        public static void QuickUnpinned()
        {
            ClearReplay();
            AIEvalRunner.HoldUnpinned = true;
            string refused = Journalled(AIEvalRunner.QuickGames, AIEvalRunner.QuickCap);
            if (refused != null) AIEvalRunner.HoldUnpinned = false;
            Started(refused);
        }

        /// <summary>Takes up a run stopped part-way (`editor.sh eval resume`): its journal's games count as played and
        /// the run goes on at the first one missing, from that game's start, with the run's own settings and holds
        /// (AIEvalRunner.Journal.cs). Refused (an error answer) with no journal; the runner refuses other code.</summary>
        [MenuItem("StarForge/Evaluate AI/Resume a stopped run", priority = 52)]
        public static void Resume()
        {
            if (!AIEvalRunner.JournalRun(out int games, out float cap, out int only, out int first, out int done, out int total))
                throw new System.InvalidOperationException($"nothing to resume: no journal at {AIEvalRunner.JournalDir}");
            PlayerPrefs.SetInt(AIEvalRunner.PrefOnly, only);
            PlayerPrefs.SetInt(AIEvalRunner.PrefFirst, first);
            Debug.Log($"[AIEval] resuming: {done} of {total} games in the journal ({games} per opponent, {cap:0} s cap)");
            Started(Journalled(games, cap, resume: true));
        }

        // A replay's opponent and first game: a plain Quick or Full plays them all (left over, a Full
        // played one opponent from game N under a normal header).
        static void ClearReplay()
        {
            // A plain Quick or Full runs the game as it is: an A/B hold left by a run that never started goes too.
            AIEvalRunner.HoldGuildLegacy = false;
            AIEvalRunner.HoldGuildMechLegacy = false;
            AIEvalRunner.HoldGuildProbe = false;
            AIEvalRunner.HoldFogLegacy = false;
            AIEvalRunner.HoldPetitionLegacy = false;
            AIEvalRunner.HoldUnpinned = false;
            PlayerPrefs.DeleteKey(AIEvalRunner.PrefOnly);
            PlayerPrefs.DeleteKey(AIEvalRunner.PrefFirst);
        }

        // The menu items and editor.sh's eval: a refused run is an error answer, not a silent "called".
        static void Started(string refused)
        {
            if (refused == null) return;
            StarForge.Game.Undrawn.Keep = false;   // set for a run that never started
            throw new System.InvalidOperationException(refused);
        }

        /// <summary>Replay one game of the full run (its opponent and its seed), traced:
        /// set <see cref="ReplayKind"/> and <see cref="ReplayGame"/> first.</summary>
        public static int ReplayKind = 3, ReplayGame = 2;
        public static void Replay()
        {
            PlayerPrefs.SetInt(AIEvalRunner.PrefOnly, ReplayKind);
            PlayerPrefs.SetInt(AIEvalRunner.PrefFirst, ReplayGame);
            Started(Run(1, 900f));
        }

        /// <summary>Starts a run; null when started, else why not (the caller's own state is its to put back:
        /// a run that cannot start takes the eval keys its caller set with it, a replay's or the audit's mask).</summary>
        public static string Run(int gamesPerOpponent, float secondsCap)
        {
            if (EditorApplication.isPlaying)
            {
                AIEvalRunner.ClearRequest();
                return "already playing: stop first";
            }
            var scene = EditorSceneManager.GetActiveScene();
            if (scene.path != MapBuilder.ScenePath)
            {
                if (scene.isDirty)
                {
                    AIEvalRunner.ClearRequest();
                    return $"the open scene '{scene.name}' has unsaved changes: save or close it first";
                }
                EditorSceneManager.OpenScene(MapBuilder.ScenePath);
            }
            PlayerPrefs.SetInt(AIEvalRunner.PrefGames, gamesPerOpponent);
            PlayerPrefs.SetFloat(AIEvalRunner.PrefSeconds, secondsCap);
            PlayerPrefs.SetString(AIEvalRunner.PrefGamesAt, System.DateTime.UtcNow.Ticks.ToString());   // expires in 3 min
            // Set or cleared on every request: a key left by a resume whose play never started must not turn the next run into one.
            if (journalAsk) PlayerPrefs.SetInt(AIEvalRunner.PrefJournal, 1); else PlayerPrefs.DeleteKey(AIEvalRunner.PrefJournal);
            if (resumeAsk) PlayerPrefs.SetInt(AIEvalRunner.PrefResume, 1); else PlayerPrefs.DeleteKey(AIEvalRunner.PrefResume);
            PlayerPrefs.Save();
            EditorApplication.isPlaying = true;
            return null;
        }
    }
}
