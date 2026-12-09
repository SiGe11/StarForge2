// Unit.Guild.cs -- a guild worker's side of GameWorld.Guild: who answers to the guild rather than to orders, the plan a
// Digger walks to, and when it next judges its own work.
using UnityEngine;

namespace StarForge.World
{
    public sealed partial class Unit
    {
        /// <summary>A Digger, Hauler or Prospector under the guild's rule: its side's unit, but it takes no orders
        /// (GameWorld.Guild; `GameWorld.LegacyGuild` gives them back).</summary>
        public bool Guild => def.harvester && !GameWorld.LegacyGuild;

        /// <summary>Whether its side's orders reach it: not the Mech (its own AI), a deserter, a man struck down, or a
        /// guild worker, a Yeoman while his knight stands (Unit.Companies). Every Cmd* that moves or arms a unit asks this.</summary>
        public bool TakesOrders => !def.Autonomous && !deserted && !wounded && !Guild && !KnightsMan;

        /// <summary>The site plan this Digger is walking to (GameWorld.Guild), or null.</summary>
        [System.NonSerialized] public BuildPlan plan;
        /// <summary>Ore nodes: how many of each side's guild workers work this seam (the guild's pass, GameWorld.GuildOre).</summary>
        [System.NonSerialized] public int guildLoad0, guildLoad1;
        /// <summary>When the guild last walked it clear of a gun or to its Foundry (it is not handed a plan for 8 s after).</summary>
        [System.NonSerialized] public float guildClearedAt = -99f;
        [System.NonSerialized] float guildLookAt;
        /// <summary>A walk's destination as the guild last saw it, and since when (GuildJudge lets one go after 25 s).</summary>
        [System.NonSerialized] public Vector2 guildWalkTo = new Vector2(-1e6f, -1e6f);
        [System.NonSerialized] public float guildWalkFrom;

        /// <summary>Running from an armed enemy (WorkerFlees).</summary>
        public bool WorkerRunning => world != null && world.time < workerFleeUntil;

        /// <summary>Judged at the next tick rather than in up to 1.5 s (its plan was struck, its order dropped).</summary>
        public void GuildLookSoon() => guildLookAt = 0f;

        /// <summary>Its own judgement every 1.2-1.8 s, the period by id so a side's workers drift apart rather than all
        /// look in one frame.</summary>
        void TickGuildLook()
        {
            if (!Guild || world.time < guildLookAt || WorkerRunning) return;
            guildLookAt = world.time + 1.2f + (id % 7) * 0.1f;
            world.GuildJudge(this);
        }
    }
}
