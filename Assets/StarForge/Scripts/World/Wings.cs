// Wings.cs -- which of the Host's four wings each side wears this match (lore section 2: Blue, Red, Green,
// Yellow; same roster, same iron), and every side colour the views draw, by wing. A chosen wing also brings its
// doctrine (WingCreed: the staff's lean, its habits, the knight's lean), on only when the choice is taken.
// Wing 0/1 entries are the old team 0/1 literals exactly: Blue against Red (the default, and always so for
// the benchmark, the evaluation and trials) draws byte for byte as before.
// Only a match deployed from Operation setup takes the player's choice (GameBootstrap.StartMatch).
using UnityEngine;
using Unity.Scripting.LifecycleManagement;

namespace StarForge.World
{
    [NoAutoStaticsCleanup]
    public static class Wings
    {
        public const int Blue = 0, Red = 1, Green = 2, Yellow = 3, Count = 4;
        public static readonly string[] Names = { "Blue", "Red", "Green", "Yellow" };

        static readonly int[] current = { Blue, Red };

        /// <summary>The wing team 0/1 wears this match; -1 for anything else (ore, fauna).</summary>
        public static int Of(int team) => team == 0 || team == 1 ? current[team] : -1;
        public static bool IsDefault => current[0] == Blue && current[1] == Red;
        public static string NameOf(int team) { int w = Of(team); return w >= 0 ? Names[w] : ""; }

        public static bool Valid(int player, int across) =>
            player >= 0 && player < Count && across >= 0 && across < Count && player != across;

        /// <summary>Sets this match's wings; an invalid pair (the same wing twice, out of range) gives Blue against Red.</summary>
        public static void Set(int player, int across)
        {
            if (!Valid(player, across)) { player = Blue; across = Red; }
            current[0] = player;
            current[1] = across;
        }

        public static void Reset() => Set(Blue, Red);

        /// <summary>WingTrials only: the next match takes MatchSettings' wings although an agent deployed it.
        /// GameBootstrap clears it at the match start.</summary>
        public static bool TrialTakesChoice;

        /// <summary>Whether this match takes the player's choice: deployed from the menu by a person (never the
        /// benchmark, evaluation, a fixed-seed run or an agent's menu walk, whose Editor prefs may hold any wing).</summary>
        public static bool TakesChoice(bool fromMenu, bool fixedSeed) =>
            fromMenu && !fixedSeed && (TrialTakesChoice || (!NightRules.TestRun() && !NightRules.AgentPlay()));

        // Statics survive play sessions (domain reload off): a new run starts Blue against Red.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { Reset(); TrialTakesChoice = false; }

        /// <summary>table[wing of team], or fallback for a team that wears none.</summary>
        public static Color Pick(Color[] table, int team, Color fallback)
        {
            int w = Of(team);
            return w >= 0 ? table[w] : fallback;
        }

        // ---- colours, index = wing (Blue, Red, Green, Yellow). Green keeps clear of the moss and the teal ore
        // (hue ~130 against ~85 and ~165), Yellow of fire's orange (hue ~45 against ~25).

        /// <summary>FX and markers (FXDirector.PlayerColor/EnemyColor/TeamColor, capes, the Mech's cloth).</summary>
        public static readonly Color[] Fx =
        {
            new Color(0.22f, 0.68f, 1f), new Color(1f, 0.28f, 0.16f), new Color(0.30f, 0.92f, 0.38f), new Color(1f, 0.84f, 0.22f),
        };
        /// <summary>Hull glow strips (UnitView/MechView _TeamGlow, x1.5) and the creatures' glands (x2.4).</summary>
        public static readonly Color[] Glow =
        {
            new Color(0.15f, 0.55f, 1f), new Color(1f, 0.25f, 0.12f), new Color(0.20f, 0.85f, 0.30f), new Color(1f, 0.75f, 0.10f),
        };
        /// <summary>The Mech's own glow light.</summary>
        public static readonly Color[] Light =
        {
            new Color(0.45f, 0.75f, 1f), new Color(1f, 0.55f, 0.35f), new Color(0.55f, 1f, 0.60f), new Color(1f, 0.88f, 0.50f),
        };
        /// <summary>The HUD's minimap dots.</summary>
        public static readonly Color[] Map =
        {
            new Color(0.35f, 0.75f, 1f), new Color(1f, 0.32f, 0.25f), new Color(0.40f, 0.95f, 0.45f), new Color(1f, 0.85f, 0.30f),
        };
        /// <summary>Machine-gun tracers (HDR).</summary>
        public static readonly Color[] MGTracer =
        {
            new Color(1.5f, 2.6f, 3.6f), new Color(3.9f, 1.9f, 0.7f), new Color(1.6f, 3.6f, 1.6f), new Color(3.8f, 3.0f, 0.8f),
        };
        /// <summary>Heavy rounds' streaks (HDR).</summary>
        public static readonly Color[] Streak =
        {
            new Color(0.6f, 1.8f, 2.8f), new Color(2.8f, 0.9f, 0.45f), new Color(0.7f, 2.8f, 0.9f), new Color(2.8f, 2.2f, 0.5f),
        };
        /// <summary>Rifle tracers (HDR).</summary>
        public static readonly Color[] Tracer =
        {
            new Color(0.9f, 1.8f, 2.6f), new Color(2.6f, 1.2f, 0.5f), new Color(1.0f, 2.6f, 1.1f), new Color(2.6f, 2.1f, 0.6f),
        };

        // Generators only (Editor/SFMaterialLibrary, Editor/PrefabBuilder): material T<n> is wing n.
        /// <summary>Linear paint of the team slots.</summary>
        public static readonly Color[] PaintLinear =
        {
            new Color(0.03f, 0.28f, 1.00f), new Color(0.95f, 0.07f, 0.03f), new Color(0.04f, 0.55f, 0.07f), new Color(1.00f, 0.66f, 0.02f),
        };
        public static readonly Color[] CreatureMark =
        {
            new Color(0.16f, 0.42f, 0.78f), new Color(0.80f, 0.28f, 0.10f), new Color(0.18f, 0.60f, 0.22f), new Color(0.82f, 0.64f, 0.12f),
        };
        public static readonly Color[] CreaturePlate =
        {
            new Color(0.08f, 0.10f, 0.20f), new Color(0.20f, 0.08f, 0.07f), new Color(0.07f, 0.16f, 0.08f), new Color(0.18f, 0.15f, 0.05f),
        };
        public static readonly Color[] SkitterSkin =
        {
            new Color(0.05f, 0.06f, 0.10f), new Color(0.10f, 0.05f, 0.05f), new Color(0.05f, 0.09f, 0.05f), new Color(0.10f, 0.08f, 0.04f),
        };
        public static readonly Color[] SpitterSkin =
        {
            new Color(0.10f, 0.16f, 0.17f), new Color(0.20f, 0.13f, 0.09f), new Color(0.11f, 0.17f, 0.10f), new Color(0.19f, 0.16f, 0.08f),
        };
        public static readonly Color[] GorehornSkin =
        {
            new Color(0.13f, 0.12f, 0.15f), new Color(0.17f, 0.12f, 0.11f), new Color(0.12f, 0.14f, 0.12f), new Color(0.16f, 0.14f, 0.10f),
        };
    }
}
