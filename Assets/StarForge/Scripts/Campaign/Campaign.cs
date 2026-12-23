// Campaign.cs -- which campaign mission is waiting, which is on the field, and how the three settings grade the staff
// across (docs/campaign/campaign-design.md, section 8.2). A mission is a real match on a chosen map seed, deployed by a
// scene reload the way a season's engagement is; it never runs under MatchSettings.fixedSeed (the benchmark's switch).
// Reset points, all three: the match's end (GameBootstrap.EndMatch), the return to the menu (MenuController) and every
// play-mode entry (ResetStatics). Two hooks reach up into this folder from below: GameBootstrap and the cheat key.
using StarForge.AI;
using StarForge.Game;
using Unity.Scripting.LifecycleManagement;
using UnityEngine;

namespace StarForge.Campaign
{
    public enum CampaignDifficulty { Story = 0, Standard = 1, Hard = 2 }

    [NoAutoStaticsCleanup]
    public static class Campaign
    {
        /// <summary>The match on the field is a mission: no cheat key, no developer switches.</summary>
        public static bool InMatch { get; private set; }

        static Mission pending, last;
        static CampaignData pendingData, lastData;
        public static bool Waiting => pending != null;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => Clear();

        /// <summary>Everything a mission left behind (the return to the menu, a new play session).</summary>
        public static void Clear()
        {
            InMatch = false;
            pending = last = null;
            pendingData = lastData = null;
        }

        /// <summary>Queues a mission for the next StartMatch and loads its map. <paramref name="data"/> is the campaign it
        /// belongs to and the one its result goes into (CampaignData.Load, or a trial's own with <c>transient</c> set).
        /// <paramref name="proxy"/>: a staff plays the player's side (trials; nothing is recorded).</summary>
        public static void Deploy(Mission mission, CampaignData data, bool proxy = false)
        {
            if (!Queue(mission, data) || GameBootstrap.Instance == null) return;
            MatchSettings.spectate = proxy;
            GameBootstrap.Instance.LoadForMatch();
        }

        static bool Queue(Mission mission, CampaignData data)
        {
            if (mission == null || data == null) return false;
            pending = mission;
            pendingData = data;
            MatchSettings.fixedSeed = false;
            MatchSettings.mapSeed = mission.MapSeed;   // read by MapRuntime as the scene loads, cleared by Take
            return true;
        }

        /// <summary>A mission may be fought again from its start (unlike a season's engagement): GameBootstrap.Restart.</summary>
        public static bool Again() => last != null && Queue(MissionList.Make(last.Id) ?? last, lastData);   // a new object: a mission's fields are of one play

        /// <summary>GameBootstrap.StartMatch takes the waiting mission, once; null in every other match.</summary>
        public static Mission Take(out CampaignData data)
        {
            var m = pending;
            data = pendingData;
            pending = null;
            pendingData = null;
            if (m == null) { Clear(); return null; }
            MatchSettings.mapSeed = 0;
            last = m;
            lastData = data;
            InMatch = true;
            return m;
        }

        /// <summary>The match is over: the mission may still be fought again, nothing else of it stays.</summary>
        public static void MatchOver() => InMatch = false;

        /// <summary>The staff across by act (1-5): Story is Recruit throughout; Standard Recruit, then Veteran from the second
        /// act and Commander in the fifth; Hard Veteran from the start and Commander from the third.</summary>
        public static AIDifficulty GradeOf(CampaignDifficulty d, int act)
        {
            switch (d)
            {
                case CampaignDifficulty.Story: return AIDifficulty.Recruit;
                case CampaignDifficulty.Hard: return act >= 3 ? AIDifficulty.Commander : AIDifficulty.Veteran;
                default: return act >= 5 ? AIDifficulty.Commander : act >= 2 ? AIDifficulty.Veteran : AIDifficulty.Recruit;
            }
        }
    }

    /// <summary>One mission: a class, not data. Its text is in the table (CampaignText), under its <see cref="Id"/>.</summary>
    public abstract class Mission
    {
        /// <summary>The mission's key in the save and the text table: "01", "21a", "b2".</summary>
        public abstract string Id { get; }
        /// <summary>The map, hand-picked (Editor/CampaignSeeds); 0 draws a new one.</summary>
        public abstract uint MapSeed { get; }
        /// <summary>1-5: what the settings grade the staff across by.</summary>
        public abstract int Act { get; }
        /// <summary>Whether the company's roll stands on this field.</summary>
        public virtual bool BringsRoll => true;

        /// <summary>The staff across is the rival's own, fighting freely enough to be worth a file (CampaignData.rival).</summary>
        public virtual bool RivalCommands => false;
        /// <summary>What was intercepted after this field, won for the first time; null for nothing.</summary>
        public virtual string Note(MissionRun run, StarForge.AI.Commander staff) => null;

        /// <summary>The campaign's setting for this play: how thick the attacks come, whether the bell waits.</summary>
        protected CampaignDifficulty Setting { get; private set; } = CampaignDifficulty.Standard;
        /// <summary>One of three by the setting.</summary>
        protected T By<T>(T story, T standard, T hard) => Setting == CampaignDifficulty.Story ? story : Setting == CampaignDifficulty.Hard ? hard : standard;

        /// <summary>What this field differs in, before anything is placed. The grade and the wings are set already.</summary>
        public abstract void Setup(MatchRules rules);
        /// <summary>Objectives and triggers, laid down once as the match begins.</summary>
        public abstract void Run(MissionRun run);

        public MatchRules RulesFor(CampaignData data)
        {
            var r = new MatchRules
            {
                grade = Campaign.GradeOf((CampaignDifficulty)data.difficulty, Act),
                wings = (data.playerWing, data.acrossWing)
            };
            Setting = (CampaignDifficulty)data.difficulty;
            Setup(r);
            return r;
        }
    }
}
