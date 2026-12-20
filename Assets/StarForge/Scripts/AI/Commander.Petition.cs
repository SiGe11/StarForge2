// Commander.Petition.cs -- the staff petitions its own knight (backlog 52; the author's cards, 2026-12-09), as the player may:
// through the public GameWorld.CmdMechPetition his right-click uses, paid from its ActionBudget (select the Mech and right-click:
// 2), from what its side sees only. Three moments: Home when its base is attacked (enemy men seen there, or a finished structure
// of its own there struck: its own alert, as the player's; never a site) and its Mech is away from it; Strike on what
// its wave goes for; Hold by an outlying line of its own under a raid (ground it means to keep). The knight judges the ask as
// he judges the player's (MechBrain.Petition): a request, never an order. His answer comes back as an outcome alone
// (HearPetition: granted, refused, too soon, closed), never his reasons, which read the whole field; it paces the asks as a good
// player's would be paced and nothing else here reads it. Its pacing keeps within the knight's own limits as docs/mechs.md tells
// them to any commander (a rest between asks, ears closed by too many): no more than two judged asks in his 90 s window, the
// second kept for Home, so asking never closes his ears; it waits out "too soon" and closed ears. Nothing here reads MechBrain. Every grade asks alike: grades part
// only by reaction time (Perception.Reactable) and APM (the budget). No random draw, so LegacyPetition (never ask) plays the
// match it played before.
using UnityEngine;
using StarForge.Sim;
using StarForge.World;
using Unity.Scripting.LifecycleManagement;

namespace StarForge.AI
{
    /// <summary>A knight's answer to a petition as his staff hears it: the outcome alone (his reasons read the whole field).</summary>
    public enum PetitionHeard : byte { Granted, Refused, TooSoon, Closed }

    [NoAutoStaticsCleanup]
    public sealed partial class Commander
    {
        /// <summary>A/B (backlog 52): the staff never petitions its knight, the rule before. Reset at play stop (AgentInbox)
        /// and per evaluation game (AIEvalRunner; held for one run by HoldPetitionLegacy, PetitionTrials.EvalOld).</summary>
        public static bool LegacyPetition;

        const int PetitionKey = 9301;      // the budget line's key ("Petition:9301")
        const float AskRest = 10f;         // s after an ask: he wants a rest between petitions (docs/mechs.md)
        const float TooSoonRest = 15f;     // told it was too soon
        const float ClosedRest = 120f;     // "no more requests for a while" (a minute or two)
        const float GoalSpan = 60f;        // s after a granted Home or Hold before the same is asked again ("for a while")
        const float StrikeSpan = 90f;      // the same for a granted Strike at the same mark
        const float EpisodeQuiet = 15f;    // s with nothing seen there ends a raid: a new one is asked afresh
        const float HomeAskWorth = 100f;   // seen worth at its base that calls him home (two Troopers)
        const float StructHitFor = 6f;     // s a struck structure keeps its base attacked (the alert comes again every 4 s while hit)
        const float StructHitSustain = 3.5f; // s from the episode's first alert to a later one: two alerts, fire kept up (one stray round,
                                           // shell, ore burst or downed plane is no attack, or a plinked rear wall pulled him off every wave)
        const float AwayFrom = 60f;        // m from its start, its bay and the raid: he is away (his post stands 20-24 m out from the bay)
        const float StrikeNear = 20f;      // m round the wave's point a mark may stand
        const float StrikeReach = 120f;    // m from its Mech: further is "too far" by any knight's lights
        const float LineFrom = 40f;        // m from its start: an outlying Foundry
        const float LineRadius = 35f;      // m round it a raid is the line's
        const float HoldRaidWorth = 100f;  // seen worth there that asks a hold
        const float HoldOut = 8f;          // m from the Foundry toward the raid: where it asks him to hold
        const float HomeRetry = 30f;       // s after a refused Home before it is asked again (his only Home refusal, a duel, passes)
        const float AskWindow = 90f;       // the knight's ask window: a commander who asks more than twice in it may find his ears closed
        const float FitHull = 0.5f;        // its Mech's hull share (the bar its side sees) below which it asks only Home
        const float TheirMechClose = 60f;  // their Mech seen this near its own: no Strike or Hold (he is busy with it)

        float askNotBefore;
        int answerNow = -1;
        // Home and Hold: a raid episode is asked once, again a GoalSpan after a yes; Home again HomeRetry after a no, Hold never.
        float homeSeenAt = -1e9f, homeAskedAt = -1e9f, holdSeenAt = -1e9f, holdAskedAt = -1e9f;
        bool holdRefused;
        // Its own last two judged asks (granted or refused: the ones he counts), for AskWindow.
        float judgedAt1 = -1e9f, judgedAt2 = -1e9f;
        Unit holdLine;
        // Strike: the wave's mark, once a mark; none more this wave after a no.
        Unit strikeMark;
        float strikeAskedAt = -1e9f, strikeWave = -1f;
        bool strikeRefused;
        // Home defence's seen threat this pass, before its Mech's own Defend call is folded in (RunTactics).
        float knightThreat;
        Vector2 knightThreatAt;
        // A finished structure of its own at its base struck (UnderAttack, its own alert): first and last of the episode, where.
        float structHitFirst = -1e9f, structHitLast = -1e9f;
        Vector2 structHitAt;

        /// <summary>For the evaluation line and trials: asks by kind (index MechPetition), the answers heard.</summary>
        public readonly int[] KnightAsks = new int[3];
        public int KnightGranted, KnightRefused, KnightTooSoon, KnightClosed, KnightHeard;
        public PetitionHeard LastHeard { get; private set; }
        public MechPetition LastHeardKind { get; private set; }

        /// <summary>RunTactics' home defence, before its Mech's call is folded in (else the knight's own call, read off the whole
        /// field, would ask him home): what its side has seen at its base this pass.</summary>
        void NoteHomeThreat(float threat, Vector2 at) { knightThreat = threat; knightThreatAt = at; }

        /// <summary>OnWorldEvent: its own unit struck (the alert its side gets). A finished structure within 55 m of its start, as home
        /// defence reads its base, keeps the base attacked StructHitFor s once kept up StructHitSustain (a second alert).</summary>
        void NoteStructureHit(Unit u)
        {
            if (w == null || !u.def.building || !u.Complete || (u.pos - w.Map.StartPos(team)).magnitude >= 55f) return;
            if (w.time - structHitLast > StructHitFor) structHitFirst = w.time;
            structHitLast = w.time;
            structHitAt = u.pos;
        }

        /// <summary>Each tactics pass, after its own tactics orders (micro runs after it, at two actions an ask): at most one ask.
        /// Team 1 only: the player's knight (team 0, a spectated match's or the league's Commander) answers aloud on the comms
        /// and has no way back to it.</summary>
        void AskKnight()
        {
            if (LegacyPetition || team != 1 || w.Truce || w.winner >= 0) return;
            var m = w.MechOf(team);
            if (m == null || m.dying || m.mech == null || !m.mech.Landed) return;
            var s = Perception.Snap;
            float t = w.time;
            Vector2 start = w.Map.StartPos(team);

            // The occasions, followed every pass whether it may ask now or not.
            bool men = knightThreat > Mathf.Max(Mathf.Max(45f, s.armyValue * 0.14f), HomeAskWorth);
            bool struck = t - structHitLast < StructHitFor && structHitLast - structHitFirst >= StructHitSustain;
            bool raid = men || struck;
            Vector2 raidHome = men ? knightThreatAt : structHitAt;
            if (raid) homeSeenAt = t;
            else if (t - homeSeenAt > EpisodeQuiet) homeAskedAt = -1e9f;
            Vector2 raidAt = default;
            Unit line = waveOn ? null : OutlyingRaid(start, out raidAt);   // no Hold off a wave it counted him into
            if (line != null) { holdLine = line; holdSeenAt = t; }   // one episode for all its lines: a refusal holds for both of two
            else if (t - holdSeenAt > EpisodeQuiet) { holdRefused = false; holdAskedAt = -1e9f; holdLine = null; }
            if (waveOn && strikeWave != waveStart) { strikeWave = waveStart; strikeRefused = false; strikeMark = null; strikeAskedAt = -1e9f; }

            if (t < askNotBefore) return;
            int judged = (t - judgedAt1 < AskWindow ? 1 : 0) + (t - judgedAt2 < AskWindow ? 1 : 0);
            float hp = m.hp / Mathf.Max(1f, m.MaxHp);
            // Their Mech seen close to its own (the snapshot's sighting): he has his hands full; it asks him nothing but Home.
            bool busy = s.eMech && s.eMechSeenAgo < 4f && (s.eMechPos - m.pos).magnitude < TheirMechClose;

            // Home: its base attacked and him away from it.
            // Away from home, not only from the raid: at his post a struck rear wall can stand 60-79 m off him.
            var bay = w.BayOf(team);
            bool away = (m.pos - start).magnitude > AwayFrom && (bay == null || (m.pos - bay.pos).magnitude > AwayFrom)
                        && (m.pos - raidHome).magnitude > AwayFrom;
            if (raid && judged < 2 && t - homeAskedAt > GoalSpan && away)
            {
                TrialHomeBy = men ? (struck ? "men and struck" : "men") : "struck";
                var foundry = NearestOwnFoundry(start);
                // A refusal has booked its own, shorter wait inside the call (HearPetition, HomeRetry): stamped over, it waited the whole GoalSpan.
                int a = AskRaw(MechPetition.Home, foundry != null ? foundry.pos : start, foundry);
                if (a == -1 || a == (int)PetitionHeard.Granted) homeAskedAt = t;
                return;
            }
            // Strike and Hold: only with its base quiet (an episode not yet over is still its base attacked), its Mech fit and free,
            // and his window empty (the second ask is kept for Home).
            if (t - homeSeenAt <= EpisodeQuiet || hp < FitHull || busy || judged > 0) return;
            // Hold (no wave out): by its outlying line under a raid, between the Foundry and the raid; within StrikeReach of him.
            if (line != null && !holdRefused && t - holdAskedAt > GoalSpan && (m.pos - line.pos).magnitude > 30f)
            {
                Vector2 dir = raidAt - line.pos;
                Vector2 at = w.NearestReachable(m, line.pos + (dir.sqrMagnitude > 0.01f ? dir.normalized : Vector2.zero) * HoldOut);
                if ((at - start).magnitude > 22f && (at - m.pos).magnitude <= StrikeReach)   // within 20 m of its start the call reads Home
                {
                    if (Ask(MechPetition.Hold, at, null)) holdAskedAt = t;
                    return;
                }
            }
            // Strike: what its wave goes for, once it is on its way.
            if (waveOn && !staging && !strikeRefused)
            {
                var mark = StrikeMark(m);
                if (mark != null && t - strikeAskedAt > StrikeSpan && Ask(MechPetition.Strike, mark.pos, mark))   // once a span, whichever mark
                {
                    strikeMark = mark;
                    strikeAskedAt = t;
                }
            }
        }

        /// <summary>The mark of its wave, as its side sees it: an enemy within StrikeNear of the wave's point, in sight and seen
        /// for its reaction time (as focus fire picks: GameWorld.Sees, Perception.Reactable), a structure first unless the wave
        /// goes for their workers (then a worker first); never their Mech (the knight's own to judge), an aircraft, a man struck
        /// down or one in the kept house's grounds; none further than StrikeReach from its Mech.</summary>
        Unit StrikeMark(Unit m)
        {
            Unit best = null;
            float bestScore = 1e30f;
            bool workers = waveTarget == WaveTarget.Workers;
            foreach (var e in w.units)
            {
                if (e == null || e.dying || e.team == team || e.team > 1 || e.mech != null || e.def.flying || e.inGrounds || e.wounded ||
                    e.deserted || e.Untargetable) continue;
                float d = (e.pos - waveAt).magnitude;
                if (d > StrikeNear || (e.pos - m.pos).magnitude > StrikeReach) continue;
                if (!w.Sees(team, e) || !Perception.Reactable(e, reactionDelay)) continue;
                bool kind = workers ? e.def.harvester : e.def.building;
                float score = d + (kind ? 0f : 40f);
                if (score < bestScore) { bestScore = score; best = e; }
            }
            return best;
        }

        /// <summary>An outlying Foundry of its own (LineFrom out) with a raid it has seen by it -- armed enemies, fresh and
        /// reacted to, as home defence reads its base -- worth HoldRaidWorth or more: the worst such line, and the raid's
        /// nearest man. Null when none.</summary>
        Unit OutlyingRaid(Vector2 start, out Vector2 raidAt)
        {
            raidAt = default;
            Unit bestLine = null;
            float bestWorth = 0f;
            foreach (var f in w.units)
            {
                if (f == null || f.dying || f.team != team || f.Type != UnitType.Foundry || !f.Complete) continue;
                if ((f.pos - start).magnitude < LineFrom) continue;
                float worth = 0f, nearest = 1e30f;
                Vector2 near = f.pos;
                foreach (var r in Perception.Enemies)
                {
                    var def = Defs.Get(r.type);
                    if (def == null || def.building || !def.Armed || w.time - r.lastSeen > 10f || !Perception.Reactable(r, reactionDelay)) continue;
                    float d = (r.pos - f.pos).magnitude;
                    if (d > LineRadius) continue;
                    worth += Defs.IsWorkerType(r.type) ? 15f : Defs.ArmyValue(r.type);
                    if (d < nearest) { nearest = d; near = r.pos; }
                }
                if (worth >= HoldRaidWorth && worth > bestWorth) { bestWorth = worth; bestLine = f; raidAt = near; }
            }
            return bestLine;
        }

        Unit NearestOwnFoundry(Vector2 at)
        {
            Unit best = null;
            float bestD = 1e30f;
            foreach (var f in w.units)
            {
                if (f == null || f.dying || f.team != team || f.Type != UnitType.Foundry || !f.Complete) continue;
                float d = (f.pos - at).sqrMagnitude;
                if (d < bestD) { bestD = d; best = f; }
            }
            return best;
        }

        /// <summary>One petition, through the call the mouse uses. -2: not asked (no budget, or the call refused it), -1: asked
        /// and no answer came, else the PetitionHeard (it comes back at once, inside the call).</summary>
        int AskRaw(MechPetition kind, Vector2 at, Unit target)
        {
            if (!Budget.Can(2) || !Pay(2, "Petition", PetitionKey)) return -2;
            Budget.Note(w.time);
            lastSelHash = -1f;   // its Mech selected: the army's next order pays for its own selection again
            askNotBefore = Mathf.Max(askNotBefore, w.time + AskRest);
            answerNow = -1;
            if (!w.CmdMechPetition(team, at, target)) return -2;
            KnightAsks[(int)kind]++;
            return answerNow;
        }

        /// <summary>True when it was heard out (granted, refused, or no answer): "too soon" and "closed" leave the occasion open.</summary>
        bool Ask(MechPetition kind, Vector2 at, Unit target)
        {
            int a = AskRaw(kind, at, target);
            return a != -2 && a != (int)PetitionHeard.TooSoon && a != (int)PetitionHeard.Closed;
        }

        /// <summary>Its knight's answer (MechBrain.Petition; team 1's says nothing aloud): an outcome alone. It paces the asks and
        /// nothing else; no wave, defence or plan reads it, so his reasons, read off the whole field, reach nothing here.</summary>
        public void HearPetition(MechPetition kind, PetitionHeard heard)
        {
            if (w == null) return;
            KnightHeard++;
            LastHeard = heard;
            LastHeardKind = kind;
            answerNow = (int)heard;
            float t = w.time;
            switch (heard)
            {
                case PetitionHeard.Granted:
                    KnightGranted++;
                    judgedAt2 = judgedAt1; judgedAt1 = t;
                    break;
                case PetitionHeard.Refused:
                    KnightRefused++;
                    judgedAt2 = judgedAt1; judgedAt1 = t;
                    if (kind == MechPetition.Home) homeAskedAt = t - GoalSpan + HomeRetry;
                    else if (kind == MechPetition.Strike) strikeRefused = true;
                    else holdRefused = true;
                    break;
                case PetitionHeard.TooSoon:
                    KnightTooSoon++;
                    askNotBefore = Mathf.Max(askNotBefore, t + TooSoonRest);
                    break;
                default:
                    KnightClosed++;
                    askNotBefore = Mathf.Max(askNotBefore, t + ClosedRest);
                    break;
            }
        }

        /// <summary>The evaluation line's part.</summary>
        public string PetitionLine() => LegacyPetition ? "off (LegacyPetition)" :
            $"asked {KnightAsks[0] + KnightAsks[1] + KnightAsks[2]} (home {KnightAsks[(int)MechPetition.Home]}, strike {KnightAsks[(int)MechPetition.Strike]}, " +
            $"hold {KnightAsks[(int)MechPetition.Hold]}), granted {KnightGranted}, refused {KnightRefused}, too soon {KnightTooSoon}, closed {KnightClosed}";

        // ------------------------------------------------------------ trials (PetitionTrials)
        /// <summary>For trials: one ask through the moments' own path (budget, the public call), without their occasions or pacing.</summary>
        public int TrialAsk(MechPetition kind, Vector2 at, Unit target) => AskRaw(kind, at, target);
        /// <summary>For trials: the home threat its last tactics pass saw (before its Mech's call).</summary>
        public float TrialHomeThreat => knightThreat;
        /// <summary>For trials: seconds since its base last read as attacked (the episode ends at EpisodeQuiet).</summary>
        public float TrialHomeSeenAgo => w.time - homeSeenAt;
        /// <summary>For trials: what read its base as attacked at the last Home asked.</summary>
        public string TrialHomeBy = "";
        /// <summary>For trials: what gates the moments now.</summary>
        public string TrialPetitionState()
        {
            float t = w.time;
            return $"wave {waveOn} staging {staging}, men threat {knightThreat:0}, struck {t - structHitLast:0.0} s ago, home seen {t - homeSeenAt:0.0} s ago, " +
                   $"judged {t - judgedAt1:0} / {t - judgedAt2:0} s ago, ask not before {askNotBefore - t:0.0} s, hold refused {holdRefused}, line {(holdLine != null)}" +
                   Gates();
            string Gates()
            {
                var m = w.MechOf(team);
                if (m == null || m.mech == null) return ", no Mech";
                var s = Perception.Snap;
                Vector2 start = w.Map.StartPos(team);
                string hold = "";
                var line = OutlyingRaid(start, out Vector2 raidAt);
                if (line != null)
                {
                    Vector2 dir = raidAt - line.pos;
                    Vector2 at = w.NearestReachable(m, line.pos + (dir.sqrMagnitude > 0.01f ? dir.normalized : Vector2.zero) * HoldOut);
                    hold = $", Mech to line {(m.pos - line.pos).magnitude:0} m (over 30), hold point to start {(at - start).magnitude:0} m (over 22), hold asked {t - holdAskedAt:0} s ago";
                }
                return $", Mech landed {m.mech.Landed} hull {m.hp / Mathf.Max(1f, m.MaxHp):0.00}, home asked {t - homeAskedAt:0} s ago, " +
                       $"Mech to its start {(m.pos - start).magnitude:0} m, struck for {structHitLast - structHitFirst:0.0} s, Mech to the men {(m.pos - knightThreatAt).magnitude:0} m, to the struck structure {(m.pos - structHitAt).magnitude:0} m (over 60), their Mech known {s.eMech} seen {s.eMechSeenAgo:0.0} s ago {(s.eMechPos - m.pos).magnitude:0} m off{hold}";
            }
        }
        /// <summary>For trials: one pass of the moments, as each tactics pass runs it.</summary>
        public void TrialAskKnight() => AskKnight();
        /// <summary>For trials: a wave out at a point, past staging (the Strike moment).</summary>
        public void TrialWave(Vector2 at)
        {
            waveOn = true; staging = false; committed = true;
            waveStart = w.time; waveAt = at; waveTarget = WaveTarget.Base;
        }
        /// <summary>For trials: the staged wave taken back (else it stands at a dead mark for the rest of the match).</summary>
        public void TrialWaveOff() { waveOn = false; committed = false; staging = false; }
        /// <summary>For trials: forget every ask and answer (the knight's side: MechBrain.ResetPetitions).</summary>
        public void TrialResetPetitions()
        {
            askNotBefore = 0f;
            homeSeenAt = homeAskedAt = holdSeenAt = holdAskedAt = strikeAskedAt = structHitFirst = structHitLast = -1e9f;
            strikeWave = -1f;
            holdRefused = strikeRefused = false;
            judgedAt1 = judgedAt2 = -1e9f;
            holdLine = strikeMark = null;
        }
    }
}
