// "Say why": when a layer that judges for itself (the guild, the custom of the field, a man's caution with his rounds)
// declines what the player asked, the field net tells him once: never again for the same cause and place, at most one
// line in WhyGap s. Team 0 only (the AI reads nothing from it). Inert until such a refusal happens.
using System.Collections.Generic;
using UnityEngine;

namespace StarForge.World
{
    public enum WhyCause : byte { PlanUnderGun, NoAimWounded, NoAimHospital, LaneHeld, KnightsMen, NoWayToOutcrop }

    public sealed partial class GameWorld
    {
        const float WhyCell = 30f, WhyGap = 6f;
        readonly Dictionary<long, float> whySaid = new Dictionary<long, float>();
        float whyLast = -999f;
        /// <summary>Lines told, by cause (trials read these).</summary>
        public readonly int[] WhysSaid = new int[6];

        /// <summary>Forget what was told (BeginMatch: a new match on this world).</summary>
        void ResetWhys() { whySaid.Clear(); whyLast = -999f; System.Array.Clear(WhysSaid, 0, WhysSaid.Length); }

        /// <summary>Tell the player once why. `planType` fills the plan line's name only when it is told
        /// (ClaimPlans asks every pass).</summary>
        public void SayWhy(int team, WhyCause cause, Vector2 at, string text, Sim.UnitType planType = Sim.UnitType.None)
        {
            if (team != LocalSide || Game.MatchSettings.spectate) return;   // the local side is the player's only when he plays it
            if (time < whyLast) ResetWhys();
            long key = ((long)cause << 40) ^ ((long)Mathf.FloorToInt(at.x / WhyCell) << 20) ^ (long)(Mathf.FloorToInt(at.y / WhyCell) & 0xFFFFF);
            if (whySaid.ContainsKey(key) || time - whyLast < WhyGap) return;
            whySaid[key] = time; whyLast = time;
            WhysSaid[(int)cause]++;
            if (text == null) text = $"An enemy gun covers the {Sim.Defs.Get(planType).displayName} site plan: the guild waits";
            Raise(new GameEvent { kind = GameEventKind.Why, team = team, text = text, pos = new Vector3(at.x, 0f, at.y), scale = (float)cause });
        }
    }
}
