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
        /// <summary>The opposing officer, drawn once and kept (lore section 3, Names): "Ilse of House Varen,
        /// under the Wren". Empty in files from before it was kept: drawn at the next Load.</summary>
        public string officerGiven = "", officerHouse = "", officerStar = "";
        /// <summary>The player's opening as the staff read it (the style it held most over the first
        /// AIMemory.OpeningWindow seconds; PlayerStrat), newest last; and whether the plan it ran longest paid (1/0).</summary>
        public int[] playerOpenings = new int[0];
        public int[] recentPaid = new int[0];
    }

    public static class AIMemory
    {
        public static string FilePath => Path.Combine(Application.persistentDataPath, "starforge_ai_memory.json");

        /// <summary>The file read, with the opposing officer drawn if it has none (not saved: see LoadKeepingOfficer).</summary>
        public static AIMemoryData Load() => Load(out _);

        /// <summary>keep: an officer was drawn into a file that was absent or read cleanly (a corrupt,
        /// half-written or other-version file is never overwritten from the menu: only a finished match saves it).</summary>
        static AIMemoryData Load(out bool keep)
        {
            AIMemoryData d = null;
            bool exists = false, readOk = false;
            try
            {
                exists = File.Exists(FilePath);
                if (exists)
                {
                    var raw = JsonUtility.FromJson<AIMemoryData>(File.ReadAllText(FilePath));
                    readOk = raw != null && raw.version == 1;
                    d = readOk ? Sanitize(raw) : null;
                }
            }
            catch (Exception e) { Debug.LogWarning("[StarForge] AI memory unreadable, starting fresh: " + e.Message); }
            d ??= new AIMemoryData { doctrine = StrategySelector.DoctrineVersion };
            bool drawn = EnsureOfficer(d, (uint)DateTime.UtcNow.Ticks ^ (uint)(DateTime.UtcNow.Ticks >> 32));
            keep = drawn && (!exists || readOk);
            return d;
        }

        /// <summary>Load, saving at once an officer drawn just now, so the name the menu shows is the one the
        /// next match's Commander loads and saves again. Operation setup's (menu trials that open setup with memory
        /// on reach it too: they may write an officer into the player's file, nothing else; evaluations never do).</summary>
        public static AIMemoryData LoadKeepingOfficer()
        {
            var d = Load(out bool keep);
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
        // Houses of the Muster (lore section 3; Varen is the lore's own example, so not drawn).
        static readonly string[] OfficerHouse =
        {
            "Ostrel", "Dunmere", "Kessel", "Corvel", "Ashby", "Merrow", "Hollin", "Lowick",
            "Brann", "Elsmere", "Garth", "Ravell", "Sedley", "Torrin", "Wystan", "Aubrey",
        };
        // Birth-stars: the field net's names (World/GameWorld.Squads.cs CallSigns; kept in step by hand).
        static readonly string[] OfficerStar =
        {
            "Wren", "Lark", "Heron", "Crane", "Tern", "Hart", "Hound", "Otter", "Badger", "Ram", "Plough", "Sickle",
            "Scythe", "Harp", "Bell", "Spindle", "Mill", "Weaver", "Wheel", "Key", "Quill", "Cup", "Comb", "Flint", "Rowan", "Thorn",
        };

        /// <summary>Draws the officer if any part is missing; true if it drew. No match stream is touched.</summary>
        public static bool EnsureOfficer(AIMemoryData d, uint seed)
        {
            if (d == null) return false;
            if (d.officerGiven.Length > 0 && d.officerHouse.Length > 0 && d.officerStar.Length > 0) return false;
            uint h = seed * 2654435761u + 0x9E3779B9u;
            uint Next() { h ^= h << 13; h ^= h >> 17; h ^= h << 5; return h; }
            d.officerGiven = OfficerGiven[Next() % (uint)OfficerGiven.Length];
            d.officerHouse = OfficerHouse[Next() % (uint)OfficerHouse.Length];
            d.officerStar = OfficerStar[Next() % (uint)OfficerStar.Length];
            return true;
        }

        /// <summary>"Ilse of House Varen, under the Wren"; empty if none is drawn.</summary>
        public static string OfficerName(AIMemoryData d) =>
            d == null || d.officerGiven.Length == 0 ? "" : $"{d.officerGiven} of House {d.officerHouse}, under the {d.officerStar}";

        // A hand-edited name must not carry rich-text markup into the menu, nor run off the card.
        static string NamePart(string s) =>
            string.IsNullOrEmpty(s) || s.Length > 24 || s.IndexOfAny(new[] { '<', '>', '\n', '\r', '{', '}' }) >= 0 ? "" : s.Trim();

        /// <summary>The file's text read as memory (Load; AuditTrials.MemoryDoctrine reads strings, never the file).</summary>
        public static AIMemoryData FromJson(string json)
        {
            var d = JsonUtility.FromJson<AIMemoryData>(json);
            return d != null && d.version == 1 ? Sanitize(d) : new AIMemoryData { doctrine = StrategySelector.DoctrineVersion };
        }

        public static void Save(AIMemoryData d)
        {
            try { File.WriteAllText(FilePath, JsonUtility.ToJson(d, true)); }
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
            // The officer: all three parts or none (EnsureOfficer then draws a whole new one).
            d.officerGiven = NamePart(d.officerGiven);
            d.officerHouse = NamePart(d.officerHouse);
            d.officerStar = NamePart(d.officerStar);
            if (d.officerGiven.Length == 0 || d.officerHouse.Length == 0 || d.officerStar.Length == 0)
                d.officerGiven = d.officerHouse = d.officerStar = "";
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
