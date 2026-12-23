// AIMemory.cs — what the AI remembers about the player between matches.
//
// The original README listed this as a limitation: "the strategy weights adapt
// online within a single match and are not persisted between games". Here the
// learned bandit weights, the long-run picture of the player's style and the
// match record survive, which is the cross-game learning loop hardware.md
// section 11 describes. It stays a *prior*: every match still starts by
// scouting and updating on what is actually seen.
using System;
using System.IO;
using UnityEngine;

namespace StarForge.AI
{
    [Serializable]
    public sealed class AIMemoryData
    {
        public int version = 1;
        public int games;
        public int aiWins;
        public float[] weights = new float[0];
        public float[] styleHistogram = new float[(int)PlayerStrat.Count];
        public float aggression = 0.45f, expansion = 0.3f, defensive = 0.4f, harass = 0.25f, teching = 0.35f;
        public float[] strategySeconds = new float[(int)Strategy.Count];
        public string lastRead = "";
        // The last few matches, newest last: how the AI opened, the plan it spent
        // longest on, and whether it won. It steers away from repeating them.
        public int[] recentOpenings = new int[0];
        public int[] recentPlans = new int[0];
        public int[] recentWins = new int[0];
        /// <summary>The plan doctrine the weights were learned under (StrategySelector.DoctrineVersion; 0 in files
        /// from before it was kept). Learned under another doctrine they are dropped at load: blended in at up to
        /// 0.7 a match they would have hidden a changed doctrine for several matches.</summary>
        public int doctrine;
        /// <summary>The opposing officer before wings were chosen (one for every match): read once into Red's
        /// place in the arrays below (Sanitize), then kept empty.</summary>
        public string officerGiven = "", officerHouse = "", officerStar = "";
        /// <summary>The officer each wing sends across the field (index World/Wings), drawn the first time Operation
        /// setup shows that wing and kept (lore section 3, Names: "Ilse of House Varen, under the Wren"; each house
        /// serves one wing, section 2). The read of the player is the Annalists' and shared by all four.</summary>
        public string[] wingGiven = new string[0], wingHouse = new string[0], wingStar = new string[0];
        /// <summary>The player's opening as the staff read it (the style it held most over the first
        /// AIMemory.OpeningWindow seconds; PlayerStrat), newest last; and whether the plan it ran longest paid (1/0).</summary>
        public int[] playerOpenings = new int[0];
        public int[] recentPaid = new int[0];
    }

    public static class AIMemory
    {
        public static string FilePath => Path.Combine(Application.persistentDataPath, "starforge_ai_memory.json");

        /// <summary>The file read (no officer drawn: see LoadKeepingOfficer).</summary>
        public static AIMemoryData Load() => Load(-1, out _);

        /// <summary>keep: wing's officer was drawn into a file that was absent or read cleanly (a corrupt,
        /// half-written or other-version file is never overwritten from the menu: only a finished match saves it).</summary>
        static AIMemoryData Load(int wing, out bool keep)
        {
            AIMemoryData d = null;
            bool exists = false, readOk = false;
            try
            {
                exists = File.Exists(FilePath);
                if (exists)
                {
                    // Sealed (Game/SaveSeal): a hand-edited or unsealed-after-sealing file is read as unreadable (fresh, kept on disk until a match saves).
                    bool trusted = StarForge.Game.SaveSeal.Open("memory", File.ReadAllText(FilePath), out string json) != StarForge.Game.SaveSeal.Verdict.Untrusted;
                    var raw = trusted ? JsonUtility.FromJson<AIMemoryData>(json) : null;
                    readOk = raw != null && raw.version == 1;
                    d = readOk ? Sanitize(raw) : null;
                }
            }
            catch (Exception e) { Debug.LogWarning("[StarForge] AI memory unreadable, starting fresh: " + e.Message); }
            d ??= new AIMemoryData { doctrine = StrategySelector.DoctrineVersion };
            bool drawn = wing >= 0 && EnsureOfficer(d, wing, (uint)DateTime.UtcNow.Ticks ^ (uint)(DateTime.UtcNow.Ticks >> 32));
            keep = drawn && (!exists || readOk);
            return d;
        }

        /// <summary>Load, drawing wing's officer if it has none and saving it at once, so the name the menu shows is
        /// the one the next match's Commander loads and saves again. Operation setup's (menu trials that open setup
        /// with memory on reach it too: they may write an officer into the player's file, nothing else; evaluations never do).</summary>
        public static AIMemoryData LoadKeepingOfficer(int wing)
        {
            var d = Load(wing, out bool keep);
            if (keep) Save(d);
            return d;
        }

        /// <summary>The draw pools, for LoreTrials.StaffReadCheck.</summary>
        public static string[] GivenPool => (string[])OfficerGiven.Clone();
        public static string[] HousePool => (string[])OfficerHouse.Clone();

        /// <summary>Seconds from the start over which the staff's read of the player counts as his opening.</summary>
        public const float OpeningWindow = 240f;

        // Given names: none of the lore's, the novella's or the iron ledger's people (StaffReadCheck greps docs/lore).
        static readonly string[] OfficerGiven =
        {
            "Alric", "Berit", "Cuthbert", "Dagny", "Eadric", "Frida", "Hamund", "Ingram", "Jutta", "Kolbe", "Linnea",
            "Nolwenn", "Orla", "Piet", "Quenby", "Runa", "Sigrun", "Torvald", "Ulla", "Valdis", "Wilmot", "Yrsa",
            "Aldo", "Benno", "Cilla", "Dorit", "Emmerich", "Falk", "Gunhild", "Hedda",
        };
        // Houses of the Muster (lore section 3; Varen is the lore's own example, so not drawn), four to a wing in
        // wing order (Blue, Red, Green, Yellow): each house's companies serve one wing (section 2).
        static readonly string[] OfficerHouse =
        {
            "Ostrel", "Dunmere", "Kessel", "Corvel", "Ashby", "Merrow", "Hollin", "Lowick",
            "Brann", "Elsmere", "Garth", "Ravell", "Sedley", "Torrin", "Wystan", "Aubrey",
        };
        const int HousesPerWing = 4;

        /// <summary>The houses that serve wing (LoreTrials.StaffReadCheck).</summary>
        public static string[] HousesOf(int wing)
        {
            var r = new string[HousesPerWing];
            Array.Copy(OfficerHouse, Mathf.Clamp(wing, 0, 3) * HousesPerWing, r, 0, HousesPerWing);
            return r;
        }
        // Birth-stars: the field net's names (World/GameWorld.Squads.cs CallSigns; kept in step by hand).
        static readonly string[] OfficerStar =
        {
            "Wren", "Lark", "Heron", "Crane", "Tern", "Hart", "Hound", "Otter", "Badger", "Ram", "Plough", "Sickle",
            "Scythe", "Harp", "Bell", "Spindle", "Mill", "Weaver", "Wheel", "Key", "Quill", "Cup", "Comb", "Flint", "Rowan", "Thorn",
        };

        const int WingCount = 4;   // World/Wings.Count (AI does not reference World's view tables)

        /// <summary>Draws wing's officer (a house of that wing no other officer holds, a given name no other wing's officer has) if it has
        /// none; true if it drew. No match stream is touched.</summary>
        public static bool EnsureOfficer(AIMemoryData d, int wing, uint seed)
        {
            if (d == null || wing < 0 || wing >= WingCount) return false;
            Fit(d);
            if (d.wingGiven[wing].Length > 0) return false;
            uint h = seed * 2654435761u + 0x9E3779B9u + (uint)wing * 0x85EBCA6Bu;
            uint Next() { h ^= h << 13; h ^= h >> 17; h ^= h << 5; return h; }
            string given = OfficerGiven[Next() % (uint)OfficerGiven.Length];
            for (int tries = 0; tries < 8 && Array.IndexOf(d.wingGiven, given) >= 0; tries++)
                given = OfficerGiven[Next() % (uint)OfficerGiven.Length];
            d.wingGiven[wing] = given;
            // A house no other wing's officer holds (a migrated one-officer file keeps its old house, maybe this wing's).
            int hi = (int)(Next() % HousesPerWing);
            for (int tries = 0; tries < HousesPerWing && Array.IndexOf(d.wingHouse, OfficerHouse[wing * HousesPerWing + hi]) >= 0; tries++)
                hi = (hi + 1) % HousesPerWing;
            d.wingHouse[wing] = OfficerHouse[wing * HousesPerWing + hi];
            d.wingStar[wing] = OfficerStar[Next() % (uint)OfficerStar.Length];
            return true;
        }

        /// <summary>wing's officer's given name; empty if none is drawn.</summary>
        public static string OfficerGivenOf(AIMemoryData d, int wing) =>
            d != null && wing >= 0 && wing < WingCount && d.wingGiven != null && d.wingGiven.Length == WingCount ? d.wingGiven[wing] : "";

        /// <summary>"Ilse of House Varen, under the Wren"; empty if none is drawn for wing.</summary>
        public static string OfficerName(AIMemoryData d, int wing) =>
            OfficerGivenOf(d, wing).Length == 0 ? "" : $"{d.wingGiven[wing]} of House {d.wingHouse[wing]}, under the {d.wingStar[wing]}";

        // The three arrays at WingCount entries, none null.
        static void Fit(AIMemoryData d)
        {
            string[] F(string[] a) { var r = new string[WingCount]; for (int i = 0; i < WingCount; i++) r[i] = a != null && i < a.Length && a[i] != null ? a[i] : ""; return r; }
            d.wingGiven = F(d.wingGiven); d.wingHouse = F(d.wingHouse); d.wingStar = F(d.wingStar);
        }

        // A hand-edited name must not carry rich-text markup into the menu, nor run off the card.
        static string NamePart(string s) =>
            string.IsNullOrEmpty(s) || s.Length > 24 || s.IndexOfAny(new[] { '<', '>', '\n', '\r', '{', '}' }) >= 0 ? "" : s.Trim();

        /// <summary>The file's text read as memory (Load; AuditTrials.MemoryDoctrine reads strings, never the file).</summary>
        public static AIMemoryData FromJson(string json)
        {
            var d = JsonUtility.FromJson<AIMemoryData>(json);
            return d != null && d.version == 1 ? Sanitize(d) : new AIMemoryData { doctrine = StrategySelector.DoctrineVersion };
        }

        /// <summary>A file kept inside another save (the campaign's): its values made safe, never null.</summary>
        public static AIMemoryData Checked(AIMemoryData d) => d != null && d.version == 1 ? Sanitize(d) : new AIMemoryData { doctrine = StrategySelector.DoctrineVersion };

        public static void Save(AIMemoryData d)
        {
            try { File.WriteAllText(FilePath, StarForge.Game.SaveSeal.Seal("memory", JsonUtility.ToJson(d, true))); StarForge.Game.SaveSeal.MarkSealed("memory"); }
            catch (Exception e) { Debug.LogWarning("[StarForge] could not save AI memory: " + e.Message); }
        }

        public static void Reset()
        {
            try { if (File.Exists(FilePath)) File.Delete(FilePath); }
            catch (Exception e) { Debug.LogWarning("[StarForge] could not reset AI memory: " + e.Message); }
        }

        /// <summary>How much to trust the memory: grows with games played, capped so the
        /// hand-authored doctrine always keeps a say.</summary>
        public static float Trust(AIMemoryData d) => Mathf.Clamp01(d.games * 0.18f) * 0.7f;

        static bool Finite(float v) => !float.IsNaN(v) && !float.IsInfinity(v);
        static bool AllFinite(float[] a) { if (a == null) return false; foreach (var v in a) if (!Finite(v)) return false; return true; }
        static float Unit01(float v, float fallback) => Finite(v) ? Mathf.Clamp01(v) : fallback;

        // A file holding NaN or Infinity (hand-edited, or written by a match whose learning had
        // gone wrong) loaded as it was, and a NaN weight stays NaN through every update and save
        // (Mathf.Clamp passes it): the AI's choice of plan would be broken in every match after.
        static AIMemoryData Sanitize(AIMemoryData d)
        {
            if (!AllFinite(d.styleHistogram)) d.styleHistogram = null;
            if (!AllFinite(d.strategySeconds)) d.strategySeconds = null;
            if (!AllFinite(d.weights)) d.weights = null;
            var fresh = new AIMemoryData();
            d.aggression = Unit01(d.aggression, fresh.aggression);
            d.expansion = Unit01(d.expansion, fresh.expansion);
            d.defensive = Unit01(d.defensive, fresh.defensive);
            d.harass = Unit01(d.harass, fresh.harass);
            d.teching = Unit01(d.teching, fresh.teching);
            if (d.games < 0) d.games = 0;
            if (d.aiWins < 0 || d.aiWins > d.games) d.aiWins = Mathf.Clamp(d.aiWins, 0, d.games);
            d.lastRead ??= "";
            if (d.styleHistogram == null || d.styleHistogram.Length != (int)PlayerStrat.Count)
                d.styleHistogram = new float[(int)PlayerStrat.Count];
            if (d.strategySeconds == null || d.strategySeconds.Length != (int)Strategy.Count)
                d.strategySeconds = new float[(int)Strategy.Count];
            if (d.weights == null || d.weights.Length != (int)Strategy.Count * StrategySelector.NFEAT)
                d.weights = new float[0];
            // Plan weights learned under another doctrine: dropped, once (the profile, the read of the player
            // and the match history stay); the next save is stamped with the doctrine in force.
            if (d.doctrine != StrategySelector.DoctrineVersion) { d.weights = new float[0]; d.doctrine = StrategySelector.DoctrineVersion; }
            d.recentOpenings ??= new int[0];
            d.recentPlans ??= new int[0];
            d.recentWins ??= new int[0];
            // The officers: all three parts or none (EnsureOfficer then draws a whole new one). A file from before
            // the wings keeps its one officer as Red's (the wing that always stood across).
            Fit(d);
            string g = NamePart(d.officerGiven), ho = NamePart(d.officerHouse), st = NamePart(d.officerStar);
            if (g.Length > 0 && ho.Length > 0 && st.Length > 0 && d.wingGiven[1].Length == 0)
            { d.wingGiven[1] = g; d.wingHouse[1] = ho; d.wingStar[1] = st; }
            d.officerGiven = d.officerHouse = d.officerStar = "";
            for (int w = 0; w < WingCount; w++)
            {
                d.wingGiven[w] = NamePart(d.wingGiven[w]);
                d.wingHouse[w] = NamePart(d.wingHouse[w]);
                d.wingStar[w] = NamePart(d.wingStar[w]);
                if (d.wingGiven[w].Length == 0 || d.wingHouse[w].Length == 0 || d.wingStar[w].Length == 0)
                    d.wingGiven[w] = d.wingHouse[w] = d.wingStar[w] = "";
            }
            d.playerOpenings = Array.FindAll(d.playerOpenings ?? new int[0], v => v >= 0 && v < (int)PlayerStrat.Count);
            d.recentPaid = Array.ConvertAll(d.recentPaid ?? new int[0], v => v != 0 ? 1 : 0);
            return d;
        }

        /// <summary>Append to a short history, keeping the newest `keep` entries.</summary>
        public static int[] Push(int[] history, int value, int keep = 4)
        {
            var list = new System.Collections.Generic.List<int>(history ?? new int[0]) { value };
            while (list.Count > keep) list.RemoveAt(0);
            return list.ToArray();
        }
    }
}
