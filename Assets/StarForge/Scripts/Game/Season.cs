// Season.cs -- "A Season" (the user's design and card, 2026-12-08): nine engagements on one posting, on the player's
// wing against one wing across (so one officer, AI/AIMemory), the opposing staff's grade rising Recruit -> Veteran ->
// Commander by thirds, two areas of operations offered before each, night on the 3rd and 6th, the Night of the Quenching
// on the 7th, the run broken on the third defeat. Saved between engagements (persistentDataPath, one run at a time);
// a missing, truncated or garbage file starts fresh. An engagement deployed and never ended (quit, crash, the main
// menu) counts as lost the next time the file is read: a season's field is fought once.
// Menu side: UI/MenuController (Operation setup in season mode). Nothing here touches a match: the grade reaches the
// AI through MatchSettings.difficulty for the length of StartMatch only, the area through MatchSettings.mapSeed.
using System;
using System.IO;
using UnityEngine;
using StarForge.AI;
using StarForge.View;
using StarForge.World;

namespace StarForge.Game
{
    [Serializable]
    public sealed class SeasonData
    {
        public int version = 1;
        public bool active;           // a run under way
        public uint runSeed;          // every area of the run comes from it
        public int playerWing = Wings.Blue, acrossWing = Wings.Red;
        public int engagement;        // engagements fought (the next one's index)
        public int wins, losses, draws;
        public string results = "";   // one letter an engagement fought: W, L, D
        public bool inProgress;       // deployed, not yet ended
        public int area;              // the area chosen for the next engagement (0 or 1)
        // kept across runs (the service record's tile)
        public int served;            // runs finished, whole or broken
        public int bestWins;
        public string lastSummary = "";
    }

    public static class Season
    {
        public const int Engagements = 9, BreakingDefeats = 3, Areas = 2;
        public enum Sky { Day, Night, Quenching }

        public static string FilePath => Path.Combine(Application.persistentDataPath, "starforge_season.json");

        /// <summary>The match running is a season engagement (the cheat is off, Restart is hidden, Rematch goes on to the
        /// next engagement). Set by the menu's Deploy, cleared when the menu comes back.</summary>
        public static bool InMatch;

        /// <summary>Set by Load when it counted an unfinished engagement lost (the menu tells the player once).</summary>
        public static bool Settled;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => InMatch = Settled = false;

        // ---------------------------------------------------------------- rules
        /// <summary>Recruit for engagements 1-3, Veteran 4-6, Commander 7-9 (index 0-based).</summary>
        public static AIDifficulty GradeOf(int engagement) =>
            engagement < 3 ? AIDifficulty.Recruit : engagement < 6 ? AIDifficulty.Veteran : AIDifficulty.Commander;

        /// <summary>The calendar: night on the 3rd and 6th, the Night of the Quenching on the 7th, the rest by day.</summary>
        public static Sky SkyOf(int engagement) => engagement == 2 || engagement == 5 ? Sky.Night : engagement == 6 ? Sky.Quenching : Sky.Day;

        public static bool Over(SeasonData d) => d != null && (d.losses >= BreakingDefeats || d.engagement >= Engagements);
        public static bool Broken(SeasonData d) => d != null && d.losses >= BreakingDefeats;

        /// <summary>The map seed of area <paramref name="area"/> before engagement <paramref name="engagement"/>: drawn from the
        /// run's seed until its own night plan (NightRules.ForMatch, as a real match reads it) fits the calendar; the two
        /// areas are never the same seed. Pure: the same run always offers the same areas.</summary>
        public static uint AreaSeed(uint runSeed, int engagement, int area)
        {
            var want = SkyOf(engagement);
            uint other = area == 1 ? AreaSeed(runSeed, engagement, 0) : 0u;
            uint fallback = 0u;
            for (uint k = 0; k < 6000u; k++)
            {
                uint s = NightRules.Hash(runSeed ^ ((uint)engagement * 0x9E3779B9u) ^ ((uint)area * 0x85EBCA6Bu) ^ (k * 0xC2B2AE35u));
                if (s == 0u || s == other) continue;
                if (fallback == 0u) fallback = s;
                if (SkyFits(NightRules.ForMatch(s, true), want)) return s;
            }
            return fallback;   // not reached: a Quenching is 4% of maps
        }

        static bool SkyFits(NightPlan p, Sky want) =>
            want == Sky.Quenching ? p.quenching : want == Sky.Night ? p.night && !p.quenching : !p.night;

        /// <summary>"BY NIGHT · RAIN DAY" and the like: what an area is, read from its seed as the match will.</summary>
        public static string Traits(uint seed)
        {
            var p = NightRules.ForMatch(seed, true);
            string sky = p.quenching ? "NIGHT OF THE QUENCHING" : p.night ? "BY NIGHT" : "BY DAY";
            return FXDirector.IsRainDay(seed) ? sky + "  ·  SHOWERS" : sky;
        }

        // ---------------------------------------------------------------- the file
        /// <summary>The run on file; a missing, unreadable or nonsensical file gives a fresh one (no run). An engagement
        /// deployed and not ended is counted lost here, once, and the file saved (unless <paramref name="settleUnfinished"/> is false:
        /// the match's own end reads it so).</summary>
        public static SeasonData Load(bool settleUnfinished = true)
        {
            SeasonData d = null;
            try
            {
                if (File.Exists(FilePath)) d = JsonUtility.FromJson<SeasonData>(File.ReadAllText(FilePath));
            }
            catch (Exception e) { Debug.LogWarning($"[StarForge] season file unreadable ({e.GetType().Name}): a fresh one"); d = null; }
            if (d == null || !Sane(d)) return new SeasonData();
            if (settleUnfinished && d.active && d.inProgress)
            {
                d.inProgress = false;
                Record(d, 0);   // left unfinished: lost
                Save(d);
                Settled = true;
            }
            return d;
        }

        static bool Sane(SeasonData d)
        {
            d.results ??= "";
            d.lastSummary ??= "";
            if (d.version != 1) return false;
            if (!d.active) return d.served >= 0 && d.bestWins >= 0 && d.bestWins <= Engagements;
            if (Over(d)) return false;   // Record closes a finished run: an open one past its end is not ours
            return d.engagement >= 0 && d.engagement <= Engagements && d.wins >= 0 && d.losses >= 0 && d.draws >= 0
                && d.wins + d.losses + d.draws == d.engagement && d.results.Length == d.engagement
                && Wings.Valid(d.playerWing, d.acrossWing) && (d.area == 0 || d.area == 1) && d.runSeed != 0u
                && d.served >= 0 && d.bestWins >= 0 && d.bestWins <= Engagements;
        }

        public static void Save(SeasonData d)
        {
            // Written aside and moved over, so a crash mid-write leaves the old file, not half a new one.
            string tmp = FilePath + ".tmp";
            try
            {
                File.WriteAllText(tmp, JsonUtility.ToJson(d, true));
                if (File.Exists(FilePath)) File.Replace(tmp, FilePath, null);
                else File.Move(tmp, FilePath);
            }
            catch (Exception e) { Debug.LogWarning($"[StarForge] season file not saved: {e.Message}"); }
        }

        /// <summary>A new run on the given wings (history kept).</summary>
        public static void Begin(SeasonData d, int playerWing, int acrossWing, uint runSeed)
        {
            if (!Wings.Valid(playerWing, acrossWing)) { playerWing = Wings.Blue; acrossWing = Wings.Red; }
            d.active = true;
            d.runSeed = runSeed != 0u ? runSeed : 1u;
            d.playerWing = playerWing;
            d.acrossWing = acrossWing;
            d.engagement = d.wins = d.losses = d.draws = d.area = 0;
            d.results = "";
            d.inProgress = false;
        }

        /// <summary>Ends the run where it stands (the player's Abandon): served, broken, once anything was fought.</summary>
        public static void Abandon(SeasonData d)
        {
            if (!d.active) return;
            if (d.engagement == 0 && !d.inProgress) { d.active = false; return; }   // nothing fought: dropped, not served
            Close(d, true);
        }

        /// <summary>An engagement's result (0 lost, 1 won, 2 drawn) into the run; closes the run when it is over.</summary>
        public static void Record(SeasonData d, int result)
        {
            if (!d.active || d.engagement >= Engagements) return;
            if (result == 1) d.wins++; else if (result == 0) d.losses++; else d.draws++;
            d.results += result == 1 ? "W" : result == 0 ? "L" : "D";
            d.engagement++;
            d.area = 0;
            if (Over(d)) Close(d, Broken(d));
        }

        static void Close(SeasonData d, bool broken)
        {
            d.served++;
            d.bestWins = Mathf.Max(d.bestWins, d.wins);
            d.lastSummary = Summary(d, broken);
            d.active = d.inProgress = false;
        }

        /// <summary>The run told in a line (the after-action report, the record).</summary>
        public static string Tally(SeasonData d) => $"{d.wins} won, {d.losses} lost" + (d.draws > 0 ? $", {d.draws} drawn" : "");

        public static string Summary(SeasonData d, bool broken)
        {
            string tally = Tally(d);
            if (broken) return $"Season broken after {d.engagement} engagement{(d.engagement == 1 ? "" : "s")}: {tally}.";
            return $"Season served, all {Engagements} engagements: {tally}.";
        }

        /// <summary>The service record's erase: the history goes, a run under way stays.</summary>
        public static void EraseHistory()
        {
            var d = Load(false);
            d.served = d.bestWins = 0;
            d.lastSummary = "";
            Save(d);
        }
    }
}
