// Takes the work only an eye needs off a run nobody watches: an evaluation, a pinned trial. Never a game or an fps run.
// These parts and the cameras were about a third of a pinned Editor Quick's step (docs/measurements.md, "Where an
// evaluation's step goes"). Nothing under World/ or AI/ reads them, the influence shader takes none of their globals,
// and they write nothing the rules read (Fauna's Enlist on a cheater's Reckoning aside, which still runs). The rules' own
// views (UnitView, MechView, the wrecks) and the HUD stay on. After a Restore the craters dug meanwhile stay unmarked, and
// a cape earned or a Mech built meanwhile has no cloth.
using System.Collections.Generic;
using StarForge.View;
using Unity.Scripting.LifecycleManagement;
using UnityEngine;

namespace StarForge.Game
{
    [NoAutoStaticsCleanup]
    public static class Undrawn
    {
        /// <summary>The A/B: true leaves the display on, as every evaluation before 2026-12-22 ran (<c>-sfevaldrawn</c>;
        /// in the Editor <c>BugTrials.EvalDrawn</c> before the run, cleared at play stop).</summary>
        public static bool Keep;
        static readonly List<Behaviour> off = new List<Behaviour>();

        /// <summary>For a header: whether a pinned run has its display off.</summary>
        public static string Name => Keep ? ", display on (Undrawn.Keep)" : ", display off";

        /// <summary>Once the scene's Start calls are over: a component switched off before its Start never runs it.
        /// Returns what was switched off, 0 under <see cref="Keep"/>.</summary>
        public static int Apply()
        {
            Restore();
            if (Keep) return 0;
            Off<FXDirector>();
            Off<GroundMask>();
            Off<FogOfWarRenderer>();
            Off<VegetationRenderer>();
            Off<GroundScatter>();
            Off<Fauna>();
            Off<Camera>();
            return off.Count;
        }

        /// <summary>Everything still there switched on again; a scene reload brings its own.</summary>
        public static void Restore()
        {
            foreach (var b in off) if (b != null) b.enabled = true;
            off.Clear();
        }

        static void Off<T>() where T : Behaviour
        {
            foreach (var b in Object.FindObjectsByType<T>())
                if (b.enabled) { b.enabled = false; off.Add(b); }
        }
    }
}
