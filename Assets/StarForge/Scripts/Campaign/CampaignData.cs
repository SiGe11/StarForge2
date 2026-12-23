// CampaignData.cs -- the campaign's own save, between missions (docs/campaign/campaign-design.md, sections 6 and 8.2):
// persistentDataPath/starforge_campaign.json, sealed (Game/SaveSeal, tag "campaign") and written aside then moved over, as
// a season's is. It was sealed from its first version, so an unsealed file is refused, never taken as an old one.
// The game is updated under half-played campaigns: a file from an older version is brought up step by step (Upgrade) or
// refused whole, and one from a newer version is refused; nothing is ever half-read. A refused file is copied beside
// itself before anything is written over it.
using System;
using System.Collections.Generic;
using System.IO;
using StarForge.Game;
using StarForge.Sim;
using StarForge.World;
using Unity.Scripting.LifecycleManagement;
using UnityEngine;

namespace StarForge.Campaign
{
    /// <summary>One of the company's roll: a season's veteran and what the letters of a death need.</summary>
    [Serializable]
    public sealed class CampaignSoldier : SeasonVeteran
    {
        public string role = "";      // the name a mission knows them by ("cade"); empty for a soldier of the ranks
        public int fields;            // missions fought
        public int wounds;            // times struck down and mended
        public string squad = "";     // the callsign they last stood under
        public string capeAt = "";    // the mission the cape was taken in
    }

    [Serializable]
    public sealed class MissionResult
    {
        public string id = "";
        public int plays;
        public bool won;
        public float bestTime;        // match seconds of the quickest win
        public string[] optionals = new string[0];   // every optional objective met, over all wins
        public CampaignSoldier[] roll = new CampaignSoldier[0];   // who stood on the roll when it was first won: a replay brings these
    }

    [Serializable]
    public sealed class CampaignFallen
    {
        public string name = "", role = "", squad = "", mission = "", capeAt = "";
        public int type, rank, kills, fields, wounds;
    }

    [Serializable]
    public sealed class CampaignNote { public string mission = "", text = ""; }

    [Serializable]
    public sealed class CampaignData
    {
        public const int Version = 2;   // 2: the rival's file and the notes (2026-12-23)
        public const int NotesMax = 32, NoteLength = 700;
        public const int RollMax = 6, NamedMax = 3, GiftsMax = 3, RequisitionsMax = 2, FlagsMax = 128, FallenMax = 256, MissionsMax = 64;

        public int version = Version;
        public bool active;           // a campaign under way
        public int playerWing = Wings.Blue, acrossWing = Wings.Red;
        public int difficulty = (int)CampaignDifficulty.Standard;
        public MissionResult[] results = new MissionResult[0];
        public CampaignSoldier[] roll = new CampaignSoldier[0];
        public string[] named = new string[0];          // Lark squad, Long Vespers, the elder's Ironclad: those still with us
        public string[] gifts = new string[0];          // to the knight, one of two after missions 4, 9 and 12
        public string[] requisitions = new string[0];   // from the wing, after 15 and 18
        public string[] flags = new string[0];          // what was decided
        public int quenchstoneFed, soldiersLost, fieldsDecided;
        public CampaignFallen[] fallen = new CampaignFallen[0];
        public CampaignNote[] notes = new CampaignNote[0];   // what was intercepted, a field each
        public StarForge.AI.AIMemoryData rival = new StarForge.AI.AIMemoryData();   // the rival staff's read of the player: goes with the campaign

        /// <summary>A trial's campaign: Save writes nothing.</summary>
        [NonSerialized] public bool transient;

        // ---------------------------------------------------------------- reading it
        public MissionResult ResultOf(string mission)
        {
            foreach (var r in results) if (r.id == mission) return r;
            return null;
        }
        public bool Won(string mission) => ResultOf(mission)?.won ?? false;
        public bool Has(string flag) => Array.IndexOf(flags, flag) >= 0;
        public void Set(string flag) { if (!Has(flag) && flags.Length < FlagsMax) flags = With(flags, flag); }

        public string NoteOf(string mission)
        {
            foreach (var n in notes) if (n.mission == mission) return n.text;
            return null;
        }
        public void AddNote(string mission, string text)
        {
            if (string.IsNullOrEmpty(text) || NoteOf(mission) != null || notes.Length >= NotesMax) return;
            var all = new CampaignNote[notes.Length + 1];
            notes.CopyTo(all, 0);
            all[notes.Length] = new CampaignNote { mission = mission, text = text };
            notes = all;
        }

        internal static string[] With(string[] a, string s)
        {
            var b = new string[a.Length + 1];
            a.CopyTo(b, 0);
            b[a.Length] = s;
            return b;
        }

        public MissionResult Entry(string mission)
        {
            var r = ResultOf(mission);
            if (r != null) return r;
            r = new MissionResult { id = mission };
            var all = new MissionResult[results.Length + 1];
            results.CopyTo(all, 0);
            all[results.Length] = r;
            results = all;
            return r;
        }

        public static CampaignData New(int playerWing, int acrossWing, CampaignDifficulty difficulty)
        {
            if (!Wings.Valid(playerWing, acrossWing)) { playerWing = Wings.Blue; acrossWing = Wings.Red; }
            return new CampaignData { active = true, playerWing = playerWing, acrossWing = acrossWing, difficulty = (int)difficulty };
        }

        // ---------------------------------------------------------------- the file
        public static string FilePath => Path.Combine(CampaignStore.TestFolder ?? Application.persistentDataPath, "starforge_campaign.json");

        /// <summary>The campaign on file, or a fresh inactive one when there is none or it was refused
        /// (<see cref="CampaignStore.Refused"/> says why, null for neither).</summary>
        public static CampaignData Load()
        {
            var d = Read(out string why);
            CampaignStore.Refused = why;
            if (why != null) Debug.LogWarning($"[StarForge] campaign file refused ({why}): a fresh one; the old is kept beside it when the new is saved");
            return d ?? new CampaignData();
        }

        // Null and no reason: there is no file.
        static CampaignData Read(out string why)
        {
            why = null;
            try
            {
                if (!File.Exists(FilePath)) return null;
                if (new FileInfo(FilePath).Length > Season.MaxFileBytes) { why = "too large"; return null; }
                if (SaveSeal.Open("campaign", File.ReadAllText(FilePath), out string json) != SaveSeal.Verdict.Sealed) { why = "not sealed by the game"; return null; }
                // The version alone first: a newer file's fields are not read as this version's.
                int v = JsonUtility.FromJson<VersionOnly>(json)?.version ?? 0;
                if (v > Version) why = $"written by a newer version of the game ({v} against {Version})";
                else if (v < 1) why = "no version";
                if (why != null) return null;
                var d = JsonUtility.FromJson<CampaignData>(json);
                if (d != null && Upgrade(d) && d.Sane()) return d;
                why = "does not add up";
            }
            catch (Exception e) { why = "unreadable: " + e.GetType().Name; }
            return null;
        }

        [Serializable] sealed class VersionOnly { public int version; }

        /// <summary>Brings an older version up to this one, a step a version. None is older than 1.</summary>
        static bool Upgrade(CampaignData d)
        {
            if (d.version == 1) { d.notes = new CampaignNote[0]; d.rival = null; d.version = 2; }   // Sane makes the fresh file
            return d.version == Version;
        }

        public bool Save()
        {
            if (transient) return false;
            string path = FilePath, tmp = path + ".tmp";
            try
            {
                // A file the game would not read is never written over, whether or not anyone tried to load it first.
                if (File.Exists(path) && (CampaignStore.Refused != null || (Read(out string why) == null && why != null))) File.Copy(path, Aside(path), true);
                version = Version;
                File.WriteAllText(tmp, SaveSeal.Seal("campaign", JsonUtility.ToJson(this, true)));
                if (File.Exists(path)) File.Replace(tmp, path, null);
                else File.Move(tmp, path);
                CampaignStore.Refused = null;
                return true;
            }
            catch (Exception e) { Debug.LogWarning("[StarForge] campaign file not saved: " + e.Message); return false; }
        }

        // .refused, .refused2 ... .refused9 (then the last one again).
        static string Aside(string path)
        {
            string p = path + ".refused";
            for (int i = 2; i <= 9 && File.Exists(p); i++) p = path + ".refused" + i;
            return p;
        }

        // The seal keeps an honest file honest; this keeps a wrong one from reaching the field.
        bool Sane()
        {
            if (!Wings.Valid(playerWing, acrossWing) || difficulty < 0 || difficulty > (int)CampaignDifficulty.Hard) return false;
            if (quenchstoneFed < 0 || soldiersLost < 0 || fieldsDecided < 0) return false;
            results ??= new MissionResult[0];
            if (results.Length > MissionsMax) return false;
            var seen = new HashSet<string>();
            foreach (var r in results)
            {
                if (r == null || Clean(r.id, 16) == "" || !seen.Add(r.id) || r.plays < 0 || !(r.bestTime >= 0f) || float.IsInfinity(r.bestTime)) return false;
                r.optionals = CleanAll(r.optionals, 16);
                r.roll = CleanRoll(r.roll);
            }
            named = CleanAll(named, NamedMax);
            gifts = CleanAll(gifts, GiftsMax);
            requisitions = CleanAll(requisitions, RequisitionsMax);
            flags = CleanAll(flags, FlagsMax);
            roll = CleanRoll(roll);
            var dead = new List<CampaignFallen>();
            if (fallen != null)
                foreach (var f in fallen)
                {
                    if (f == null || dead.Count >= FallenMax || f.type < 0 || f.type >= (int)UnitType.Count) continue;
                    f.name = Clean(f.name, 24); f.role = Clean(f.role, 24); f.squad = Clean(f.squad, 24);
                    f.mission = Clean(f.mission, 16); f.capeAt = Clean(f.capeAt, 16);
                    dead.Add(f);
                }
            fallen = dead.ToArray();
            var kept = new List<CampaignNote>();
            if (notes != null)
                foreach (var n in notes)
                {
                    if (n == null || kept.Count >= NotesMax) continue;
                    n.mission = Clean(n.mission, 16);
                    n.text = Clean(n.text, NoteLength);
                    if (n.mission != "" && n.text != "") kept.Add(n);
                }
            notes = kept.ToArray();
            rival = StarForge.AI.AIMemory.Checked(rival);
            return true;
        }

        static CampaignSoldier[] CleanRoll(CampaignSoldier[] roll)
        {
            var keep = new List<CampaignSoldier>(RollMax);
            if (roll != null)
                foreach (var s in roll)
                {
                    if (s == null || keep.Count >= RollMax) continue;
                    s.role = Clean(s.role, 24);
                    s.squad = Clean(s.squad, 24);
                    s.capeAt = Clean(s.capeAt, 16);
                    if (!MayStand((UnitType)s.type, s.rank, s.role)) continue;
                    s.kills = Mathf.Max(0, s.kills);
                    s.fields = Mathf.Max(0, s.fields);
                    s.wounds = Mathf.Max(0, s.wounds);
                    s.names = CleanAll(s.names, 32);
                    if (s.paintedAt < -1 || s.paintedAt > s.names.Length) s.paintedAt = -1;
                    keep.Add(s);
                }
            return keep.ToArray();
        }

        /// <summary>Who may be on the roll: a caped veteran, as a season carries them, or one a mission names, whatever the rank.</summary>
        public static bool MayStand(UnitType type, int rank, string role)
        {
            if (type <= UnitType.None || type >= UnitType.Count || rank < 0 || rank > 3) return false;
            if (string.IsNullOrEmpty(role)) return Season.Carriable(type, rank);
            var d = Defs.Get(type);
            return d != null && d.IsMobile && !d.neutral && type != UnitType.Mech;
        }

        static string Clean(string s, int max) => Season.CleanText(s, max);

        static string[] CleanAll(string[] a, int max)
        {
            var keep = new List<string>();
            if (a != null)
                foreach (var s in a)
                {
                    string c = Clean(s, 48);
                    if (c != "" && keep.Count < max) keep.Add(c);
                }
            return keep.ToArray();
        }
    }

    [NoAutoStaticsCleanup]
    public static class CampaignStore
    {
        /// <summary>Why the last Load refused the file on disk; null if it did not.</summary>
        public static string Refused;
        /// <summary>A trial's folder in place of the player's own; null in every game. The trial clears it.</summary>
        public static string TestFolder;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { Refused = null; TestFolder = null; }
    }
}
