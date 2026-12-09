// The wings' own companies, a unit's side (backlog 51c, docs/wing-doctrines.md section 3); the world's side is
// GameWorld.Companies.
using UnityEngine;
using StarForge.Sim;

namespace StarForge.World
{
    public sealed partial class Unit
    {
        // ------------------------------------------------------------ the Douser's mortar, the Pathfinder's flare gun
        [System.NonSerialized] float shellAt = -99f;      // the gun is ready again
        [System.NonSerialized] float screenLookAt = -99f;
        [System.NonSerialized] int shellsOrdered;         // F: charges still to put at shellOrderAt
        [System.NonSerialized] Vector2 shellOrderAt;

        bool Douses => def.type == UnitType.Douser;

        /// <summary>A Yeoman from his side's knight's landing to his fall: the knight's, not the commander's
        /// (TakesOrders; led by MechBrain.Escort). A deserter or a man struck down is no one's.</summary>
        public bool KnightsMan => def.type == UnitType.Yeoman && !deserted && !wounded && world != null &&
                                  world.MechOf(team) is Unit k && k.mech.Landed;

        /// <summary>Can fire his company's gun now and is free to (no salvo of the player's under way): a man by a Douser
        /// keeps his grenade.</summary>
        public bool ShellReady => Live(this) && !deserted && !wounded && !noMind && mode != SoldierMode.Panic &&
                                  shellsOrdered == 0 && world != null && world.time >= shellAt;

        /// <summary>Pinned, or caught in the open under fire: the smoke grenade's trigger (TryThrow), which a Douser answers.</summary>
        public bool WantsScreen => suppression > 0.3f &&
            (mode == SoldierMode.Pinned || (mode == SoldierMode.Free && noCoverLast && (TacticalRules.LegacySmoke || suppression >= TacticalRules.SmokeFreeSuppression)));

        /// <summary>Has just lost, in a fight, an armed man he was firing at (a fog-fire episode begun in the last 1.5 s):
        /// where he was last seen. The Pathfinder's trigger (GameWorld.FlareAim).</summary>
        public bool JustLostInFog(out Vector2 at)
        {
            at = blindAt;
            return blindFog && world.time < blindFireUntil && world.time - (blindFireUntil - FogFireFor) < 1.5f;
        }

        /// <summary>The player's F on a Douser or a Pathfinder (GameWorld.Shells): a salvo at the point as the gun allows.</summary>
        public void OrderShells(Vector2 at)
        {
            shellsOrdered = Douses ? TacticalRules.DouseSalvo : TacticalRules.FlareSalvo;
            shellOrderAt = at;
        }

        bool FireCharge(Vector2 at, bool own) => Douses ? world.DouseShell(this, at) : world.SendFlare(this, at, own);
        bool ChargesFull => Douses ? world.SmokeFull : world.FlaresFull(team);
        float Gap => Douses ? TacticalRules.DouseGap : TacticalRules.FlareGap;
        float Reload => Douses ? TacticalRules.DouseReload : TacticalRules.FlareReload;

        /// <summary>From Think, four times a second. A salvo ordered goes first (Gap apart, then the full reload);
        /// otherwise once a second he answers his own trigger: a Douser screens a man of his side who needs it
        /// (GameWorld.ScreenAim), a Pathfinder lights where his squad has just lost a man (GameWorld.FlareAim).</summary>
        void TickCompany()
        {
            if (deserted || wounded || noMind || mode == SoldierMode.Panic || world.time < shellAt) return;
            if (shellsOrdered > 0)
            {
                if (FireCharge(shellOrderAt, false))
                {
                    shellsOrdered--;
                    shellAt = world.time + (shellsOrdered > 0 ? Gap : Reload);
                }
                else if (!ChargesFull) shellsOrdered = 0;   // out of reach now, the truce or the kept house: it lapses
                return;                                      // full: it waits for a cloud to thin, a flare to die
            }
            if (world.time < screenLookAt) return;
            screenLookAt = world.time + (Douses ? TacticalRules.DouseLook : 0.5f);
            if (world.Truce || inGrounds || hurry) return;
            Vector2 at;
            if (Douses ? world.ScreenAim(this, out at) : world.FlareAim(this, out at))
                if (FireCharge(at, true)) shellAt = world.time + Reload;
        }
    }
}
