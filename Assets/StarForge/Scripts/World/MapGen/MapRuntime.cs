// MapRuntime.cs — a new battlefield every time the scene starts.
//
// Runs before anything else in the scene wakes up and rebuilds the Map from a
// fresh seed (MapGenerator), so everything that reads the terrain, the ore or
// the NavMesh at startup sees the new map. Restarting a match or going back to
// the title screen reloads the scene, which makes another.
//
// The seed: -sfseed N on the command line, or MatchSettings.mapSeed when a
// caller fixes it; the benchmark, the screenshot gallery and the AI evaluation stay on the default map
// so their numbers compare across builds; otherwise a random one, which on a map of
// three or four bases may be drawn again for a fairer one (MapGenerator.FairShare).
//
// How many bases: MatchSettings.mapLayout; the benchmark, gallery and evaluation stay on the 1 v 1 field.
using System;
using UnityEngine;
using StarForge.Game;
using Unity.Scripting.LifecycleManagement;

namespace StarForge.World
{
    [DefaultExecutionOrder(-1000)]
    [RequireComponent(typeof(MapInfo))]
    [NoAutoStaticsCleanup]
    public sealed class MapRuntime : MonoBehaviour
    {
        public MapKit kit;
        [Tooltip("Generate a new map whenever the scene starts playing. Off keeps the map saved in the scene.")]
        public bool newMapEveryMatch = true;

        public static uint LastSeed { get; private set; }

        void Awake()
        {
            var info = GetComponent<MapInfo>();
            LastSeed = info.seed;
            if (!newMapEveryMatch || kit == null) return;
            uint seed = ChooseSeed(out bool random);
            var r = MapGenerator.Generate(info, kit, seed, bakeNavMesh: true, sharedMaterials: false, FixedMap ? MapLayout.Pair : MatchSettings.mapLayout, fairDraw: random);
            LastSeed = r.seed;
            Debug.Log($"[StarForge] new map from seed {r.seed}{(r.layout == MapLayout.Pair ? "" : $" ({r.layout.name}, {r.layout.size:0} m, poorest base's ore {r.oreShare:0.00} of the richest's, {r.redraws} drawn again)")}: terrain {r.heightsMs} ms, textures {r.splatMs} ms, " +
                      $"objects {r.objectsMs} ms, NavMesh {r.navMs} ms; {r.ore} ore, {r.boulders} boulders, " +
                      $"{r.scenery} scenery, {r.plants} plants ({r.blockingPlants} blocking, {r.grovesDropped} groves dropped to keep paths open" +
                      (r.navLinks > 0 ? $", narrow passes kept clear: {r.navLinks}" : "") + ")" +
                      (r.corridors > 0 ? $"; {r.corridors} corridor(s) carved between the bases{(r.corridorsUsedUp ? ", the limit: one may not be joined" : "")}" : ""));
        }

        /// <summary>A benchmark, gallery, quiet cost check or evaluation: map 1000 on the 1 v 1 field, whatever a trial left in MatchSettings
        /// (statics that outlive play sessions: a stale UseSeed1000-style seed used to take the evaluation's first map).</summary>
        static bool FixedMap => AIEvalRunner.Pending || Array.IndexOf(DevFlags.Args, "-sfbench") >= 0 || Array.IndexOf(DevFlags.Args, "-sfgallery") >= 0 || Array.IndexOf(DevFlags.Args, "-sfquiet") >= 0;

        static uint ChooseSeed(out bool random)
        {
            random = false;
            var args = DevFlags.Args;
            for (int i = 0; i < args.Length; i++)
                if (args[i] == "-sfseed" && i + 1 < args.Length && uint.TryParse(args[i + 1], out uint s) && s != 0) return s;
            if (FixedMap) return MapGenerator.DefaultSeed;
            if (MatchSettings.mapSeed != 0) return MatchSettings.mapSeed;
            random = true;
            uint seed;
            do seed = (uint)UnityEngine.Random.Range(1, int.MaxValue) ^ (uint)DateTime.Now.Ticks; while (seed == 0);
            return seed;
        }
    }
}
