// The wings' own companies, a unit's side (backlog 51c, docs/wing-doctrines.md section 3); the world's side is
// GameWorld.Companies.
using UnityEngine;
using StarForge.Sim;

namespace StarForge.World
{
    public sealed partial class Unit
    {
        // ------------------------------------------------------------ the Keepers' Douser
        [System.NonSerialized] float shellAt = -99f;      // the mortar is ready again
        [System.NonSerialized] float screenLookAt = -99f;
        [System.NonSerialized] int shellsOrdered;         // F: shells still to put at shellOrderAt
        [System.NonSerialized] Vector2 shellOrderAt;

        /// <summary>Can shell now and is free to (no salvo of the player's under way): a man by him keeps his grenade.</summary>
        public bool ShellReady => Live(this) && !deserted && !wounded && !noMind && mode != SoldierMode.Panic &&
                                  shellsOrdered == 0 && world != null && world.time >= shellAt;

        /// <summary>Pinned, or caught in the open under fire: the smoke grenade's trigger (TryThrow), which a Douser answers.</summary>
        public bool WantsScreen => suppression > 0.3f &&
            (mode == SoldierMode.Pinned || (mode == SoldierMode.Free && noCoverLast && (TacticalRules.LegacySmoke || suppression >= TacticalRules.SmokeFreeSuppression)));

        /// <summary>The player's F on a Douser (GameWorld.Shells): a salvo at the point as the mortar allows.</summary>
        public void OrderShells(Vector2 at)
        {
            shellsOrdered = TacticalRules.DouseSalvo;
            shellOrderAt = at;
        }

        /// <summary>From Think, four times a second. A salvo ordered goes first (DouseGap apart, then the full reload);
        /// otherwise once a DouseLook he screens a man of his side who needs it (GameWorld.ScreenAim).</summary>
        void TickDouser()
        {
            if (deserted || wounded || noMind || mode == SoldierMode.Panic || world.time < shellAt) return;
            if (shellsOrdered > 0)
            {
                if (world.DouseShell(this, shellOrderAt))
                {
                    shellsOrdered--;
                    shellAt = world.time + (shellsOrdered > 0 ? TacticalRules.DouseGap : TacticalRules.DouseReload);
                }
                else if (!world.SmokeFull) shellsOrdered = 0;   // out of reach now, the truce or the kept house: it lapses
                return;                                          // the reserve full: it waits for a cloud to thin
            }
            if (world.time < screenLookAt) return;
            screenLookAt = world.time + TacticalRules.DouseLook;
            if (world.Truce || inGrounds || hurry) return;
            if (world.ScreenAim(this, out var at) && world.DouseShell(this, at)) shellAt = world.time + TacticalRules.DouseReload;
        }
    }
}
