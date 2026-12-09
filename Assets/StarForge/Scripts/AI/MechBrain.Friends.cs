// MechBrain.Friends.cs -- friendly fire (2026-11-25): how freely the knight spends his side's men round his guns'
// targets, by his order's repute, his own temper, pride and mood, and what he is about; and his one word on it.
// The guns ask it through MechCore.FriendsOk / FriendsAllowed; what a shot would catch is GameWorld.MechFriendsRisked.
using UnityEngine;
using StarForge.Sim;
using StarForge.World;
using static StarForge.SFMath;

namespace StarForge.AI
{
    public sealed partial class MechBrain
    {
        /// <summary>For trials: the knight's word on friendly fire is said outside real matches too. Cleared at every play entry.</summary>
        public static bool ForceFriendWords;
        /// <summary>For trials: the spend every knight uses instead of his own judgement (under 0: his own). Cleared at every play entry.</summary>
        public static float ForceFriendSpend = -1f;
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetFriendWords() { ForceFriendWords = false; ForceFriendSpend = -1f; }

        /// <summary>How an order's repute leans the spending of the Host's men round its knight's guns (docs/lore/
        /// starforge-lore.md section 7's table). Repute is hearsay and "a knight's own temper and pride decide, not the
        /// order", so the leans are small: the knights are allies of the Host, not its officers, and each order looks on
        /// its men in its own way.</summary>
        public static float OrderSpendLean(string order)
        {
            switch (order)
            {
                case "the Emberguard": return -0.25f;                  // warm: tend what is left
                case "the Order of the Iron Lantern": return -0.12f;    // wayfinders: men are led, not spent
                case "the Ashen Covenant": return -0.05f;              // never hurried: it waits for a clear line
                case "the Ninth Vigil": return 0f;                     // says least
                case "the Wardens of the Long Night": return 0.06f;    // stoic
                case "the Order of the Broken Crown": return 0.08f;    // proud
                case "the Brazen Host": return 0.10f;                  // the work is the offering
                case "the Sable Oath": return 0.18f;                   // hard
                default: return 0f;                                    // no design (evaluations, trials)
            }
        }

        /// <summary>What he is about leans it: face to face with their Mech, or holding his base and gantry, he spends
        /// more; going in beside his side's army, among the men he came to support, less.</summary>
        public static float MissionSpendLean(MechIntent intent)
        {
            switch (intent)
            {
                case MechIntent.Duelling: return 0.25f;
                case MechIntent.Defending: return 0.2f;
                case MechIntent.Withdrawing: case MechIntent.Repairing: return 0.1f;
                case MechIntent.Supporting: return -0.12f;
                case MechIntent.Hunting: return -0.05f;
                default: return 0f;   // guarding, holding, coming down
            }
        }

        /// <summary>How freely he spends his side's men, 0..1 (MechCore.FriendsAllowed: under 0.35 he risks none, to 0.6
        /// one, to 0.8 two, above it four). A cold, proud knight whose war goes badly spends more. Pure: no random number.</summary>
        public static float FriendSpend(string order, float temper, float pride, float mood, MechIntent intent) =>
            Mathf.Clamp01(SpendSum(order, temper, pride, mood, intent));
        static float SpendSum(string order, float temper, float pride, float mood, MechIntent intent) =>
            0.15f + 0.3f * Mathf.Max(0f, -temper) - 0.15f * Mathf.Max(0f, temper) + 0.15f * pride
            + 0.2f * Saturate(-mood * 2f) + OrderSpendLean(order) + MissionSpendLean(intent);

        /// <summary>The same, leaned by the wing that asks him (WingCreed.spendLean, backlog 51): nothing where the order's
        /// own lean on the men is WingCreed.OrderBound or more (the Emberguard). Without a creed exactly the above.</summary>
        public static float FriendSpend(string order, float temper, float pride, float mood, MechIntent intent, WingCreed creed)
        {
            if (creed == null) return FriendSpend(order, temper, pride, mood, intent);
            return Mathf.Clamp01(SpendSum(order, temper, pride, mood, intent) + WingCreed.Lean(creed.spendLean, OrderSpendLean(order)));
        }

        bool friendHeldSaid, friendFiredSaid;

        /// <summary>Each think: how freely he spends his men now (his order's lean only in real matches, as the verdict's,
        /// so evaluations and trials compare), and once a match his word on it: the first time he holds a gun for them,
        /// or the first time he fires with them by his target. Through Narrate: news, no call held back, team 1's kept
        /// to itself; the line is chosen by the Mech's id, so no random number is drawn.</summary>
        void JudgeFriends(Unit m, MechCore core)
        {
            if (TacticalRules.LegacyFriendlyFire) { core.friendSpend = 0f; return; }
            string order = MechSpeech.CounselAllowed && F.design != null ? F.design.order : null;
            core.friendSpend = ForceFriendSpend >= 0f ? ForceFriendSpend : FriendSpend(order, speech.Temper, speech.Pride, speech.Mood(m), core.intent, WingCreed.Of(team));
            if (!(MechSpeech.CounselAllowed || ForceFriendWords)) return;
            bool odd = (m.id & 1) != 0;
            if (!friendHeldSaid && core.heldForFriends > 0 && core.friendSpend < 0.35f)
            {
                friendHeldSaid = true;
                Narrate(m.pos, odd
                    ? "Your men are in my line of fire, Commander. I hold until they are clear. Keep them off what I am shooting at."
                    : "I will not fire through your soldiers, Commander. Give me a clear line and you will have my guns.", m);
            }
            else if (!friendFiredSaid && core.firedOverFriends > 0)
            {
                friendFiredSaid = true;
                Narrate(m.pos, core.friendSpend < 0.6f
                    ? (odd ? "One of yours was close to my target, Commander, and I fired. Keep them clear of what I am shooting at."
                           : "I fired with your men near the target, Commander. It could not wait. Pull them back from it.")
                    : (odd ? "Your soldiers are in my way, Commander. I will not hold for them. Pull them back if you want them whole."
                           : "I fire on the target, Commander, whoever stands by it. Keep your men out of my line."), m);
            }
        }
    }
}
