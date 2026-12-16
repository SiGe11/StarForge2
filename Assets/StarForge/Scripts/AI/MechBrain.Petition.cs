// MechBrain.Petition.cs -- the player may petition the knight (audit proposal 4, 2026-12-04): with his Mech selected a
// right-click asks for one thing at a place (GameWorld.CmdMechPetition): hold the ground there, strike an enemy, come home.
// A request, never an order: he weighs it by what he already weighs (hull, repairs, their Mech, the base, the odds there,
// his temper and pride, his order's repute as a small lean) and answers at once, yes or no and why. Granted, it is a goal
// for a bounded time below his own calls (repair, their Mech, the base): called away, he drops it and says so once.
// Orders heed petitions differently (OrderHeed: lore section 7's repute as a lean); asked too often he closes his ears
// for a while, or now and then relents; granted, he may do it his own way (a better mark near the one asked, ground
// nearer his lines). Its draws come from its own stream (petRng), so a match without petitions is the same match.
// The opposing staff petitions its own knight too (Commander.Petition, backlog 52) and hears the outcome alone (Heard).
using UnityEngine;
using StarForge.Sim;
using StarForge.World;
using static StarForge.SFMath;

namespace StarForge.AI
{
    public sealed partial class MechBrain
    {
        /// <summary>Repairs go on: under the repaired line or a shield still under 90%, and a bay to mend at (Think and Judge share it).</summary>
        bool StillMending(float hpFrac, MechCore core, bool bayOk) =>
            bayOk && (hpFrac < RepairedAt || (core.HasShield && core.shield <= core.ShieldMax * 0.9f));

        const float PetitionRest = 8f;      // s between petitions he hears, before pride lengthens it
        const float PetitionHoldFor = 60f;  // s a granted hold or homecoming lasts
        const float PetitionStrikeFor = 90f;
        const float PetitionAskWindow = 90f;

        MechPetition petKind;
        bool petActive, petDropSaid;
        Vector2 petAt;
        Unit petTarget;
        float petUntil, petServedAt = -1f, petNextOk, petLastAsk = -99f, petTooSoonSaid = -99f;
        int petAsks;
        Rng petRng;
        float petClosedUntil = -1f, petMargin;
        bool petPartial;
        readonly System.Collections.Generic.List<float> petAskTimes = new System.Collections.Generic.List<float>(8);
        readonly System.Collections.Generic.List<Unit> petCands = new System.Collections.Generic.List<Unit>(32);
        /// <summary>For trials: petitions done his own way, closings, relentings.</summary>
        public int PetitionsPartial { get; private set; }
        public int PetitionsClosed { get; private set; }
        public int PetitionsRelented { get; private set; }

        /// <summary>How an order's knights heed a petition (lore section 7's repute, a lean: temper and pride still decide):
        /// <c>heed</c> lowers the margin he asks of the odds, <c>patience</c> adds to the asks he bears in a short while,
        /// <c>ownWay</c> is the chance a granted petition is done his own way.</summary>
        public static void OrderHeed(string order, out float heed, out int patience, out float ownWay)
        {
            switch (order)
            {
                case "the Order of the Iron Lantern": heed = 0.05f; patience = 1; ownWay = 0.28f; break;   // wayfinders: they choose the way
                case "the Emberguard": heed = 0.10f; patience = 1; ownWay = 0.14f; break;                  // warm
                case "the Brazen Host": heed = 0.08f; patience = 0; ownWay = 0.18f; break;                 // the work is the offering
                case "the Ninth Vigil": heed = 0f; patience = 1; ownWay = 0.28f; break;                    // assumed to know most
                case "the Wardens of the Long Night": heed = 0f; patience = 1; ownWay = 0.22f; break;      // stoic
                case "the Ashen Covenant": heed = -0.06f; patience = 0; ownWay = 0.26f; break;             // never hurried
                case "the Order of the Broken Crown": heed = -0.12f; patience = -1; ownWay = 0.28f; break; // serves no crowned head
                case "the Sable Oath": heed = -0.05f; patience = 0; ownWay = 0.22f; break;                 // hard on the oathbroken, not on asking
                default: heed = 0f; patience = 0; ownWay = 0.2f; break;                                    // no design
            }
        }

        string PetOrder => ForcePetitionOrder ?? (F.design != null ? F.design.order : null);

        /// <summary>The order's heed on this kind of ask plus the asking wing's custom (WingCreed, backlog 51: none where the
        /// order's own heed is WingCreed.OrderBound or more; "come home" is never leaned). Pure.</summary>
        public static float AskHeed(string order, WingCreed creed, MechPetition kind)
        {
            OrderHeed(order, out float heed, out _, out _);
            return creed == null ? heed : heed + WingCreed.Lean(creed.Heed(kind), heed);
        }
        /// <summary>The odds he asks before he takes an ask (Judge): caution x the kind's own x his margin. Pure. One
        /// expression, as Judge had it inline (a factor returned apart would round once more).</summary>
        public static float NeedOf(float caution, float kindK, float heed, float temper, float pride, int asks) =>
            caution * kindK * (1f + 0.15f * pride - 0.1f * temper + 0.1f * (asks - 1) * pride - heed);
        /// <summary>The chance he takes a borderline ask (Compliance). Pure.</summary>
        public static float ComplianceOf(float heed, float temper, float pride, int asks) =>
            Mathf.Clamp01(0.35f + 0.75f * heed + 0.2f * temper - 0.2f * pride - 0.05f * (asks - 1));
        /// <summary>Asks he bears within PetitionAskWindow (PetPatience). Pure. The wing's ask is added past the
        /// floor: "one more ask" holds for the proudest knight too.</summary>
        public static int PatienceOf(string order, WingCreed creed, float pride)
        {
            OrderHeed(order, out _, out int pat, out _);
            return Mathf.Max(2, 4 - Mathf.RoundToInt(3f * pride) + pat) + (creed != null ? creed.patience : 0);
        }
        /// <summary>The chance a granted ask is done his own way, before the marginal rule (OwnWay). Pure.</summary>
        public static float OwnWayOf(string order, WingCreed creed, float pride)
        {
            OrderHeed(order, out _, out _, out float ownWay);
            if (creed != null) ownWay += WingCreed.Lean(creed.ownWay, ownWay - 0.2f);   // leaned against the no-design 0.2
            return Mathf.Clamp01(ownWay + 0.3f * (pride - 0.5f));   // his pride outweighs his order's lean (lore section 7)
        }
        /// <summary>For trials: the order every knight's petition judgement uses (null: his own). Cleared at play entry.</summary>
        public static string ForcePetitionOrder;
        /// <summary>For trials: temper and pride the petition judgement uses (NaN: his own), and no rest between petitions
        /// (the asks still count, so too many still close his ears). Cleared at play entry.</summary>
        public static float ForcePetitionTemper = float.NaN, ForcePetitionPride = float.NaN;
        public static bool PetitionNoRest;
        /// <summary>For trials: every petition judged as in a duel (refused; his only refusal of Home). Cleared at play entry.</summary>
        public static bool ForcePetitionDuel;
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetPetition() { ForcePetitionOrder = null; ForcePetitionTemper = ForcePetitionPride = float.NaN; PetitionNoRest = ForcePetitionDuel = false; }
        float PTemper => float.IsNaN(ForcePetitionTemper) ? speech.Temper : ForcePetitionTemper;
        float PPride => float.IsNaN(ForcePetitionPride) ? speech.Pride : ForcePetitionPride;

        /// <summary>For trials: forget every petition (asks, rest, closed ears, a goal in hand).</summary>
        public void ResetPetitions()
        {
            petActive = petPartial = false; petTarget = null; petAsks = 0; petAskTimes.Clear();
            petNextOk = petClosedUntil = -1f; petLastAsk = petTooSoonSaid = -99f;
        }

        /// <summary>The chance he takes a borderline petition (odds short of his margin, not reckless): his order's heed,
        /// warmth up, pride and a commander who keeps asking down. Temper and pride outweigh the order's lean (lore section 7).</summary>
        public float Compliance(MechPetition kind = MechPetition.Hold) =>
            ComplianceOf(AskHeed(PetOrder, WingCreed.Of(team), kind), PTemper, PPride, petAsks);

        /// <summary>Asks he bears within PetitionAskWindow before closing his ears: fewer for a proud knight.</summary>
        int PetPatience() => PatienceOf(PetOrder, WingCreed.Of(team), PPride);
        /// <summary>For trials: petitions heard, granted, and the last answer's reason key.</summary>
        public int PetitionsHeard { get; private set; }
        public int PetitionsGranted { get; private set; }
        public string LastPetition { get; private set; } = "";
        public bool PetitionActive => petActive;

        void OnPetition(int t, MechPetition kind, Vector2 at, Unit target)
        {
            if (t != team || w.winner >= 0) return;
            if (w.Truce) { if (Mech is Unit tm && tm.mech.Landed) { Narrate(tm.pos, "My guns are cold until lauds, Commander. Ask me then.", tm); Heard(kind, PetitionHeard.Refused); } return; }
            var m = Mech;
            if (m == null || !m.mech.Landed) return;
            PetitionsHeard++;
            if (petRng == null) petRng = new Rng((uint)m.id * 2654435761u ^ 0x9E7110u);
            // His ears closed to petitions for a while (asked too often): not moved, said once in a while.
            if (w.time < petClosedUntil)
            {
                LastPetition = "closed";
                if (w.time - petTooSoonSaid > 15f) { petTooSoonSaid = w.time; Narrate(m.pos, "I said I would hear no more requests for now, Commander.", m); }
                Heard(kind, PetitionHeard.Closed);
                return;
            }
            // Asked again too soon: not moved, and a proud knight grows shorter with a commander who keeps asking.
            if (w.time < petNextOk && !PetitionNoRest)
            {
                LastPetition = "too soon";
                petNextOk += 2f * PPride;
                if (w.time - petTooSoonSaid > 6f)
                {
                    petTooSoonSaid = w.time;
                    Narrate(m.pos, PPride > 0.5f
                        ? "You have my answer, Commander. Asking again will not change it."
                        : "Give me a moment, Commander. I have only just answered you.", m);
                }
                Heard(kind, PetitionHeard.TooSoon);
                return;
            }
            // Asks within the last PetitionAskWindow s (a sliding window: polite asks a minute apart never add up).
            for (int i = petAskTimes.Count - 1; i >= 0; i--) if (w.time - petAskTimes[i] >= PetitionAskWindow) petAskTimes.RemoveAt(i);
            petAskTimes.Add(w.time);
            petAsks = petAskTimes.Count;
            petLastAsk = w.time;
            petNextOk = w.time + PetitionRest + 12f * PPride * Mathf.Min(3, petAsks - 1) * 0.5f;
            bool relent = false;
            if (petAsks > PetPatience())
            {
                // Too many: mostly he closes his ears for a while; now and then the asking wins him over (a warm, humble
                // knight of a heeding order more often) and the nagging no longer counts against it.
                OrderHeed(PetOrder, out float heed, out _, out _);
                float chance = Mathf.Clamp(0.08f + 0.06f * PTemper - 0.05f * PPride + 0.2f * heed, 0.02f, 0.2f);
                if (petRng.F01() >= chance)
                {
                    PetitionsClosed++;
                    petClosedUntil = w.time + 60f + 60f * PPride;
                    petAsks = 0;
                    petAskTimes.Clear();
                    LastPetition = "closed";
                    Narrate(m.pos, PPride > 0.5f
                        ? "Enough, Commander. I fight this war by my own judgement. No more requests for a while."
                        : "Commander, you ask too often. Let me work. I will hear you again later.", m);
                    Heard(kind, PetitionHeard.Closed);
                    return;
                }
                relent = true;
                PetitionsRelented++;
                petAsks = 1;
                petAskTimes.Clear();
                petAskTimes.Add(w.time);
            }
            petMargin = 9f;
            string why = Judge(m, kind, at, target, out bool grant);
            if (grant) grant = OwnWay(m, kind, ref at, ref target);
            LastPetition = (grant ? (petPartial ? "own way: " : "granted: ") : "refused: ") + why;
            if (petMargin < 9f) LastPetition += $" ({petMargin:0.00})";
            if (grant && kind == MechPetition.Hold && !petPartial) at = w.NearestReachable(m, at);
            if (grant) PetitionsGranted++;
            // Home while mending: his repairs already take him there (they come before any petition), so no goal is kept.
            if (grant && why != "mend")
            {
                petActive = true;
                petDropSaid = false;
                petKind = kind;
                petAt = kind == MechPetition.Home ? Guard(w.BayOf(team)) : at;
                petTarget = kind == MechPetition.Strike ? target : null;
                petUntil = w.time + (kind == MechPetition.Strike ? PetitionStrikeFor : PetitionHoldFor);
                petServedAt = w.time;
            }
            string answer = Answer(kind, grant, why, target);
            if (relent) answer = "You keep asking. " + answer;
            Narrate(kind == MechPetition.Home ? m.pos : at, answer, m);
            Heard(kind, grant ? PetitionHeard.Granted : PetitionHeard.Refused);
        }

        /// <summary>The answer to its staff (backlog 52): team 1's knight says nothing aloud, so its Commander hears the outcome
        /// alone, never the reason, the place or a mark of his own choosing (his reasons read the whole field; the Commander may
        /// not). Last in each branch, after every change it makes.</summary>
        void Heard(MechPetition kind, PetitionHeard what)
        {
            if (!PlayersSide) Listener?.HearPetition(kind, what);
        }

        /// <summary>His judgement of a petition: the reason key, and whether he grants it. Pure but for what he reads.</summary>
        string Judge(Unit m, MechPetition kind, Vector2 at, Unit target, out bool grant)
        {
            grant = false;
            var core = m.mech;
            float hp = m.hp / Mathf.Max(1f, m.MaxHp);
            bool home = kind == MechPetition.Home;
            if (mode == MechIntent.Duelling || ForcePetitionDuel) return "duel";
            // Hurt: the gantry first; with no bay left he fights on, so only the odds speak (Think does the same).
            // The bay as Think judges it (unsafe or shunned is none: BaySafe); `repairing` read as Think's own test reads it.
            var bayNow = w.BayOf(team);
            bool bayUp = bayNow != null && BaySafe(bayNow, m);
            if (bayUp && (hp < RepairAt || (repairing && StillMending(hp, core, true)))) { grant = home; return home ? "mend" : "hurt"; }
            // Their Mech asked for: his own duel test, not a petition's margin (Think's Mech branch would judge it so anyway).
            if (kind == MechPetition.Strike && Unit.Live(target) && target.mech != null)
            {
                float rd = Ratio(target.pos, 30f, m, out _, out _);
                float cd = Doctrine.Caution(hp) + (core.HasShield && core.shield < 1f ? 0.25f : 0f);
                if (rd > cd * Doctrine.duel) { grant = true; return "duel ok"; }
                return "their knight";
            }
            var foe = w.MechOf(1 - team);
            if (!home && foe != null && foe.mech.Landed && m.Dist(foe) < 60f) return "their Mech";
            if (HomeThreat(out Vector2 threatAt, out float tv) && tv >= 120f && !home && (at - threatAt).magnitude > 40f) return "base";
            if (home) { grant = true; return "home"; }
            if (kind == MechPetition.Strike && (!Unit.Live(target) || target.Untargetable)) return "no target";
            if (kind == MechPetition.Strike && target.def.flying)
            {
                bool air = false;
                foreach (var g in core.guns) if (g.part.HitsAir) { air = true; break; }
                if (!air) return "no target";   // nothing of his reaches it (FindPrey's rule)
            }
            if ((at - m.pos).magnitude > Doctrine.huntReach) return "far";
            // The odds there, as he weighs a hunt; pride and a commander who keeps asking raise his margin, warmth lowers it,
            // his order's repute leans it a little.
            float r = Ratio(at, 30f, m, out float enemy, out _);
            float caution = Doctrine.Caution(hp) + (core.HasShield && core.shield < 1f ? 0.25f : 0f);
            float heed = AskHeed(PetOrder, WingCreed.Of(team), kind);
            float need = NeedOf(caution, kind == MechPetition.Strike ? 1.1f : 0.8f, heed, PTemper, PPride, petAsks);
            petMargin = enemy > 0f ? r / Mathf.Max(0.01f, need) : 9f;
            if (enemy > 0f && r < need * 0.5f) return "reckless";
            // Short of his margin but not reckless: whether he takes the risk for his commander is his order's and his own
            // (Compliance); a reckless one he never takes.
            if (enemy > 0f && r < need && petRng.F01() >= ComplianceOf(heed, PTemper, PPride, petAsks)) return "odds";
            if (enemy > 0f && r < need) { grant = true; return "risk"; }
            grant = true;
            return enemy > 0f ? "odds good" : "quiet";
        }

        /// <summary>Granted, he may do it his own way: by his order's chance (more for a proud knight), and always when the odds
        /// only just allow it: a strike at the best mark within 35 m of the one asked (by the odds there), a hold pulled a
        /// third of the way back to his guard post. Sets petPartial.</summary>
        bool OwnWay(Unit m, MechPetition kind, ref Vector2 at, ref Unit target)
        {
            petPartial = false;
            if (kind == MechPetition.Home) return true;
            float ownWay = OwnWayOf(PetOrder, WingCreed.Of(team), PPride);
            bool marginal = petMargin < 1.3f;
            if (petRng.F01() >= ownWay && !marginal) return true;
            if (kind == MechPetition.Strike)
            {
                Unit best = null;
                float bestR = Unit.Live(target) ? Ratio(target.pos, 30f, m, out _, out _) * 1.15f : 0f;   // the asked one wins a near tie
                // Copied first: Ratio reads UnitsNear's shared list, which would change under this loop.
                petCands.Clear();
                petCands.AddRange(w.UnitsNear(at, 35f));
                bool reachesAir = false;
                foreach (var g in m.mech.guns) if (g.part.HitsAir) { reachesAir = true; break; }
                foreach (var e in petCands)
                {
                    if (e == target || e.team == team || e.team > 1 || e.dying || e.Untargetable || e.deserted || e.Type == UnitType.Ore) continue;
                    if (!e.def.Armed && !e.def.building && !e.def.harvester) continue;
                    if (e.def.flying && !reachesAir) continue;   // as FindPrey: no mark his guns cannot reach
                    float r = Ratio(e.pos, 30f, m, out _, out _);
                    if (r > bestR) { bestR = r; best = e; }
                }
                if (best == null) return true;   // nothing better there: done as asked
                target = best;
                at = best.pos;
            }
            else at = w.NearestReachable(Home, Vector2.Lerp(at, Guard(w.BayOf(team)), 0.35f), true);
            petPartial = true;
            PetitionsPartial++;
            return true;
        }

        string Answer(MechPetition kind, bool grant, string why, Unit target)
        {
            if (grant && petPartial)
                return kind == MechPetition.Strike
                    ? $"I will strike there, Commander, but my mark is their {target.def.displayName} {Where(target.pos)}. It is the better one."
                    : $"I will hold, Commander, but nearer our lines: {Where(petAt)}.";
            string where = Where(kind == MechPetition.Home ? Home : petAt);
            string what = target != null && target.def != null ? "their " + target.def.displayName : "it";
            bool odd = (petAsks & 1) == 1;
            if (grant && why == "risk")
                return kind == MechPetition.Strike ? $"It is close, Commander, but I will go for {what}." : $"It is close, Commander, but I will hold {Where(petAt)}.";
            if (grant)
                switch (kind)
                {
                    case MechPetition.Home: return why == "mend" ? "Coming home, Commander. The gantry first." : $"Coming home, Commander. I will hold the approach {Where(petAt)}.";
                    case MechPetition.Strike: if (why == "duel ok") return "Their knight, then. I will meet him.";
                        return odd ? $"Agreed. I will take {what} {Where(target.pos)}." : $"A fair target, Commander. Going for {what}.";
                    default: return odd ? $"I will hold {where} for a while, Commander." : $"Agreed. Holding {where}.";
                }
            switch (why)
            {
                case "duel": return "Not now, Commander. Their knight is in front of me.";
                case "hurt": return $"No, Commander. Hull at {Mech.hp / Mathf.Max(1f, Mech.MaxHp) * 100f:0}%; the gantry comes first.";
                case "their knight": return "Their knight is mine to judge, Commander. Not yet.";
                case "their Mech": return "No, Commander. Their Mech is too close to turn my back on it.";
                case "base": return "No, Commander. The base is under attack and I am needed there.";
                case "no target": return "There is nothing there for my guns, Commander.";
                case "far": return "Too far, Commander. I will not walk across the field for that.";
                case "reckless": return "No, Commander. That would throw me away for nothing.";
                default: return "Not with those odds, Commander. Bring the army and ask me again.";
            }
        }

        /// <summary>A think's petition: true if serving it is what he does now. Called below his own calls (repair,
        /// their Mech, the base), so being called away shows as a think it was not served (PetitionLapse).</summary>
        bool Petitioned(Unit m, MechCore core, float caution)
        {
            if (!petActive) return false;
            petServedAt = w.time;
            switch (petKind)
            {
                case MechPetition.Strike:
                    if (!Unit.Live(petTarget) || petTarget.Untargetable) { EndPetition(m, "Your mark is down, Commander."); return false; }
                    petAt = petTarget.pos;
                    if (Ratio(petAt, 30f, m, out float e, out _) < caution * 0.7f && e > 0f) { EndPetition(m, "More of them there than I judged. Pulling back."); return false; }
                    SetIntent(core, MechIntent.Hunting, "Petitioned: striking their " + petTarget.def.displayName);
                    Focus(m, petTarget);
                    Engage(m, core, petAt, allowAdvance: true);
                    return true;
                case MechPetition.Home:
                    SetIntent(core, MechIntent.Guarding, "Petitioned: home " + Where(petAt));
                    Focus(m, null);
                    MoveTo(m, petAt, 4f);
                    return true;
                default:
                    if (Ratio(petAt, 30f, m, out float e2, out _) < caution * 0.6f && e2 > 0f) { EndPetition(m, "I cannot hold there against that. Falling back."); return false; }
                    SetIntent(core, MechIntent.Holding, "Petitioned: holding " + Where(petAt));
                    if (NearestThreat(m, core.FightRange + 4f) != null) Engage(m, core, petAt, allowAdvance: false);
                    else { Focus(m, null); MoveTo(m, petAt, 5f); }
                    return true;
            }
        }

        /// <summary>Each think, before Think: a petition his own judgement has not served for over a second was called away
        /// (repairs, their Mech, the base): dropped, said once.</summary>
        void PetitionLapse(Unit m)
        {
            if (!petActive || m == null) return;
            float unserved = w.time - petServedAt;
            // Its time is up. Said only of a hold he was still at a moment ago, never as he is called away.
            if (w.time > petUntil && unserved < 1.5f)
            {
                EndPetition(m, petKind == MechPetition.Hold && unserved < 0.5f ? "That is long enough there, Commander. Back to my post." : null);
                return;
            }
            if (unserved < 1.5f) return;
            string why = repairing ? "The gantry first." : mode == MechIntent.Duelling ? "Their knight has come for me."
                       : mode == MechIntent.Defending ? "The base needs me." : "I am needed elsewhere.";
            EndPetition(m, "I must leave what you asked, Commander. " + why);
        }

        void EndPetition(Unit m, string line)
        {
            petActive = false;
            petTarget = null;
            if (line != null && !petDropSaid && m != null) { petDropSaid = true; Narrate(m.pos, line, m); }
        }
    }
}
