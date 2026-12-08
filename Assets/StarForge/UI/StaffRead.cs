// StaffRead.cs -- the opposing staff's read of the player, in the world's own words (lore section 6,
// "The enemy who knows you"; section 13's rules): one line on Operation setup and the "intercepted
// Annalists' note" in the after-action report. Pure text over what the Commander really holds
// (AIMemoryData and this match's read): no probabilities, scores, plan names or the word "AI".
// The raw dossier stays behind MatchSettings.debugAI. Checked by LoreTrials.StaffRead (every template).
using System.Text;
using StarForge.AI;

namespace StarForge.UI
{
    public static class StaffRead
    {
        /// <summary>This match's facts for the note (built by the menu from the Commander after EndMatch).</summary>
        public struct Facts
        {
            public int style;        // PlayerStrat it read most this match
            public int opening;      // PlayerStrat it read most over the opening; -1 none
            public int plan;         // Strategy it ran longest
            public bool planPaid;
            public int result;       // the player's: 0 lost, 1 won, 2 draw
            public int onFile;       // engagements on file after this one
        }

        // What the staff says the player does, by PlayerStrat (Rushing, Macro, Turtling, Harassing, Expanding, Teching).
        static readonly string[] Does =
        {
            "comes at its lines early and in strength",
            "puts more Diggers on the seam before the guns",
            "holds behind towers and lets the field come",
            "sends small parties at its Diggers",
            "follows the seam to a second Foundry",
            "reaches for the heavier iron before the numbers",
        };
        static readonly string[] Opened =
        {
            "you came at its lines early",
            "you put more Diggers on the seam and kept your guns at home",
            "you dug in behind towers",
            "you sent raiders at its Diggers",
            "you went for a second seam",
            "you raised a Workshop before you raised numbers",
        };
        // What its staff did, by Strategy (Eco, TrooperRush, Harass, TimingPush, TurtleTech, Expand, CounterAttack, Feint).
        static readonly string[] Ran =
        {
            "raised Foundries and Diggers before its army",
            "pressed you early with riflemen",
            "kept raiders on your Diggers",
            "massed for one great push",
            "held its ground behind towers while it brought up armour",
            "followed the seam to a second Foundry",
            "struck at your base while your army was out",
            "showed force in one place and struck in another",
        };
        // The profile's leanings (AIMemoryData: aggression, expansion, defensive, harass, teching).
        static readonly string[] Leans =
        {
            "seldom wait at home",
            "never stay long on one seam",
            "keep your army close to the Foundry",
            "spend the early minutes on its Diggers' lines",
            "spend on the Workshop before the Garrison",
        };
        public const float LeanFrom = 0.55f;

        // The officer of the wing across (AIMemory keeps one per wing; World/Wings).
        static string Given(AIMemoryData m, int wing) =>
            AIMemory.OfficerGivenOf(m, wing) is var g && g.Length > 0 ? g : "the officer";
        static bool HasOfficer(AIMemoryData m, int wing) => AIMemory.OfficerGivenOf(m, wing).Length > 0;

        static int Top(float[] a)
        {
            if (a == null || a.Length != (int)PlayerStrat.Count) return -1;
            int best = -1;
            for (int i = 0; i < a.Length; i++) if (a[i] > 1e-4f && (best < 0 || a[i] > a[best])) best = i;
            return best;
        }

        /// <summary>The profile's strongest leaning over LeanFrom, or -1.</summary>
        public static int Lean(AIMemoryData m)
        {
            if (m == null) return -1;
            float[] p = { m.aggression, m.expansion, m.defensive, m.harass, m.teching };
            int best = -1;
            for (int i = 0; i < p.Length; i++) if (p[i] >= LeanFrom && (best < 0 || p[i] > p[best])) best = i;
            return best;
        }

        static string Engagements(int n) => n == 1 ? "one engagement" : $"{Words(n)} engagements";
        static string Words(int n)
        {
            string[] w = { "no", "one", "two", "three", "four", "five", "six", "seven", "eight", "nine", "ten", "eleven", "twelve" };
            return n >= 0 && n < w.Length ? w[n] : n.ToString();
        }

        /// <summary>One line for Operation setup, before a match against wing.</summary>
        public static string SetupLine(AIMemoryData m, int wing)
        {
            if (m == null || m.games <= 0)
                return HasOfficer(m, wing)
                    ? $"{Given(m, wing)}'s staff has your peacetime papers and no engagement with you on file yet."
                    : "The staff across the field has your peacetime papers and no engagement with you on file yet.";
            int style = Top(m.styleHistogram);
            int last = m.playerOpenings != null && m.playerOpenings.Length > 0 ? m.playerOpenings[m.playerOpenings.Length - 1] : -1;
            var sb = new StringBuilder();
            sb.Append(HasOfficer(m, wing) ? $"{Given(m, wing)}'s staff has" : "The staff across the field has");
            sb.Append($" {Engagements(m.games)} with you on file");
            if (style >= 0) sb.Append($" and expects an officer who {Does[style]}");
            sb.Append('.');
            if (last >= 0 && last != style) sb.Append($" Last time {Opened[last]}.");
            return Cap(sb.ToString());
        }

        static string Cap(string s) => string.IsNullOrEmpty(s) ? s : char.ToUpperInvariant(s[0]) + s.Substring(1);

        /// <summary>The intercepted note from wing's staff: three or four sentences.</summary>
        public static string Note(AIMemoryData m, Facts f, int wing)
        {
            var sb = new StringBuilder();
            string given = Given(m, wing);
            int style = f.style >= 0 && f.style < (int)PlayerStrat.Count ? f.style : -1;
            int opening = f.opening >= 0 && f.opening < (int)PlayerStrat.Count ? f.opening : -1;
            int plan = f.plan >= 0 && f.plan < (int)Strategy.Count ? f.plan : 0;

            // 1. The read of this engagement.
            string staff = HasOfficer(m, wing) ? $"{given}'s staff" : "The staff across the field";
            if (style >= 0) sb.Append($"{staff} reads you as an officer who {Does[style]}.");
            else sb.Append($"{staff} saw too little of you to say much.");
            // 2. The opening, when it differs from the whole.
            if (opening >= 0 && opening != style) sb.Append($" It marks that in the opening {Opened[opening]}.");
            // 3. What it did about it, and whether the file calls it worth repeating.
            string verdict = f.planPaid
                ? (f.result == 0 ? "the file calls it the right answer" : "the file says it paid for a while")
                : (f.result == 0 ? "the file says the field was won in spite of it" : "the file marks it as one to drop");
            sb.Append($" Against you the staff {Ran[plan]}, and {verdict}.");
            // 4. The file, and a leaning if the profile holds one.
            int lean = Lean(m);
            string file = $" The file now holds {Engagements(System.Math.Max(1, f.onFile))}";
            sb.Append(lean >= 0 ? $"{file}, and notes that you {Leans[lean]}." : $"{file}; the next one starts from it.");
            return sb.ToString();
        }

        /// <summary>Words a player must never see here (LoreTrials.StaffRead): debug terms and numbers of the read.</summary>
        public static readonly string[] Forbidden =
        {
            " AI", "AI ", "%", "probab", "score", "weight", "bandit", "belief", "posterior", "Timing Push", "Trooper Rush",
            "TurtleTech", "CounterAttack", "Counter-Attack", "Feint", "Eco", "Harass", "macro", "teching", "rushing", "turtling",
            "{", "}", "  ", "..", "NaN",
        };
    }
}
