// CampaignSeeds.cs -- finds maps for missions (docs/campaign/campaign-design.md, R7): runs the game's own generator on one
// seed after another and says what each field is, so a mission's seed is picked, never a map edited. The bases are where
// they always are and every outcrop keeps its twin: only what lies between them differs.
//   Survey (play; a second or two a map): the seeds in Temp/campaign_seeds.txt (one a line, or "random <count> <start>"),
//          else 24 drawn from a fixed start. A line a map: water, the straight way's height and how much of it is wood or
//          water, the kept house's place if one fits, groves, ore, what the seed's own weather is. Loads the scene anew after.
using System.Collections.Generic;
using System.IO;
using System.Text;
using StarForge.Game;
using StarForge.View;
using StarForge.World;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace StarForge.EditorTools
{
    public static class CampaignSeeds
    {
        const string List = "Temp/campaign_seeds.txt";

        static List<uint> Wanted()
        {
            var seeds = new List<uint>();
            int count = 24, start = 20261223;
            if (File.Exists(List))
                foreach (var raw in File.ReadAllLines(List))
                {
                    var p = raw.Trim().Split(' ');
                    if (p[0] == "random") { count = p.Length > 1 && int.TryParse(p[1], out int c) ? Mathf.Clamp(c, 1, 400) : count; if (p.Length > 2) int.TryParse(p[2], out start); }
                    else if (uint.TryParse(p[0], out uint s) && s != 0) seeds.Add(s);
                }
            if (seeds.Count > 0) return seeds;
            var rng = new System.Random(start);
            while (seeds.Count < count) seeds.Add((uint)rng.Next(1, int.MaxValue));
            return seeds;
        }

        public static string Survey()
        {
            if (!EditorApplication.isPlaying) return "not playing";
            var info = MapInfo.Instance;
            var rt = info != null ? info.GetComponent<MapRuntime>() : null;
            if (rt == null || rt.kit == null) return "no map runtime";
            var boot = GameBootstrap.Instance;
            if (boot != null && boot.State != MatchState.Menu) return "needs the menu: a match is on this map";
            var sb = new StringBuilder();
            var clock = System.Diagnostics.Stopwatch.StartNew();
            var seeds = Wanted();
            foreach (var seed in seeds)
            {
                var r = MapGenerator.Generate(info, rt.kit, seed, bakeNavMesh: true, sharedMaterials: false);
                Vector2 a = info.StartPos(0), b = info.StartPos(1);
                int wet = 0, all = 0, wetWay = 0, way = 0;
                for (float x = 6f; x < info.mapSize; x += 6f)
                    for (float y = 6f; y < info.mapSize; y += 6f) { all++; if (info.WaterDepth(new Vector2(x, y)) > 0f) wet++; }
                float low = 1e9f, high = -1e9f;
                for (float t = 0f; t <= 1f; t += 0.01f)
                {
                    var p = Vector2.Lerp(a, b, t);
                    float h = info.Ground(p).y;
                    low = Mathf.Min(low, h); high = Mathf.Max(high, h);
                    way++; if (info.WaterDepth(p) > 0f) wetWay++;
                }
                var walls = new List<CoverWall>();
                var house = MapGenerator.PlaceSanctuary(info, rt.kit, seed, walls);
                sb.Append($"\n{seed}: water {100 * wet / Mathf.Max(1, all)}% (the straight way {100 * wetWay / way}%), the way rises {high - low:0} m, {r.plants} plants in groves ({r.blockingPlants} block), "
                          + $"ore {r.homeOre} + {r.scatteredOre}, {r.oreSites} Foundry sites, house {(house != null ? $"at {house.centre.x:0},{house.centre.y:0} ({(house.centre - a).magnitude:0} m from ours, {(house.centre - b).magnitude:0} from theirs)" : "fits nowhere")}, "
                          + $"{(FXDirector.IsRainDay(seed) ? "showers" : "dry")}{(r.unreachable.Count > 0 ? $", {r.unreachable.Count} PLACES CUT OFF" : "")}");
                if (house != null && house.piece != null) Object.DestroyImmediate(house.piece);
            }
            SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
            return $"{seeds.Count} maps in {clock.Elapsed.TotalSeconds:0} s" + sb;
        }
    }
}
