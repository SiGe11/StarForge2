// CampaignSeeds.cs -- finds maps for missions (docs/campaign/campaign-design.md, R7): runs the game's own generator on one
// seed after another and says what each field is, so a mission's seed is picked, never a map edited. The bases are where
// they always are and every outcrop keeps its twin: only what lies between them differs.
//   Survey (play; a second or two a map): the seeds in Temp/campaign_seeds.txt (one a line, or "random <count> <start>"),
//          else 24 drawn from a fixed start. A line a map: water, the straight way's height and how much of it is wood or
//          water, the kept house's place if one fits, groves, ore, what the seed's own weather is. Loads the scene anew after.
//   Pictures (play): the same seeds from above, for placing a mission's things: Temp/campaign_map_<seed>.png (north up, 4 px
//          a metre), .txt beside it (bases, ore) and .walk (a char a 2 m cell, south row first: '.' walkable, '~' water, '#' not).
using System.Collections.Generic;
using System.IO;
using System.Text;
using StarForge.Game;
using StarForge.View;
using StarForge.World;
using UnityEditor;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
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

        public static string Pictures()
        {
            if (!EditorApplication.isPlaying) return "not playing";
            var info = MapInfo.Instance;
            var rt = info != null ? info.GetComponent<MapRuntime>() : null;
            if (rt == null || rt.kit == null) return "no map runtime";
            var boot = GameBootstrap.Instance;
            if (boot != null && boot.State != MatchState.Menu) return "needs the menu: a match is on this map";
            var seeds = Wanted();
            foreach (var seed in seeds)
            {
                MapGenerator.Generate(info, rt.kit, seed, bakeNavMesh: true, sharedMaterials: false);
                string stem = "Temp/campaign_map_" + seed;
                File.WriteAllBytes(stem + ".png", FromAbove(info, 1024));
                var sb = new StringBuilder();
                for (int t = 0; t < info.startLocations.Length; t++) { var p = info.StartPos(t); sb.AppendLine($"base {p.x:0.0} {p.y:0.0} {info.Ground(p).y:0.0}"); }
                foreach (Transform o in info.oreRoot)
                    if (o.gameObject.activeInHierarchy) sb.AppendLine($"ore {o.position.x:0.0} {o.position.z:0.0} {o.position.y:0.0}");
                File.WriteAllText(stem + ".txt", sb.ToString());
                sb.Clear();
                for (float y = 1f; y < info.mapSize; y += 2f)
                {
                    for (float x = 1f; x < info.mapSize; x += 2f)
                    {
                        var g = info.Ground(new Vector2(x, y));
                        bool on = NavMesh.SamplePosition(g, out var hit, 1.2f, NavMesh.AllAreas) && new Vector2(hit.position.x - x, hit.position.z - y).sqrMagnitude < 0.25f;
                        sb.Append(!on ? '#' : info.WaterDepth(new Vector2(x, y)) > 0f ? '~' : '.');
                    }
                    sb.Append('\n');
                }
                File.WriteAllText(stem + ".walk", sb.ToString());
            }
            SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
            return $"{seeds.Count} pictures in Temp/campaign_map_*.png";
        }

        static byte[] FromAbove(MapInfo map, int res)
        {
            float size = map.mapSize;
            var go = new GameObject("SeedPicture");
            var cam = go.AddComponent<Camera>();
            cam.orthographic = true;
            cam.orthographicSize = size * 0.5f;
            cam.transform.SetPositionAndRotation(new Vector3(size * 0.5f, 300f, size * 0.5f), Quaternion.Euler(90f, 0f, 0f));
            cam.nearClipPlane = 1f;
            cam.farClipPlane = 600f;
            cam.enabled = false;
            go.AddComponent<UniversalAdditionalCameraData>().renderPostProcessing = false;
            var rt = RenderTexture.GetTemporary(res, res, 24, RenderTextureFormat.ARGB32);
            bool fog = RenderSettings.fog;
            RenderSettings.fog = false;
            var req = new RenderPipeline.StandardRequest { destination = rt };
            if (RenderPipeline.SupportsRenderRequest(cam, req)) RenderPipeline.SubmitRenderRequest(cam, req);
            RenderSettings.fog = fog;
            var prev = RenderTexture.active;
            RenderTexture.active = rt;
            var tex = new Texture2D(res, res, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, res, res), 0, 0);
            tex.Apply();
            RenderTexture.active = prev;
            RenderTexture.ReleaseTemporary(rt);
            byte[] png = tex.EncodeToPNG();
            Object.DestroyImmediate(tex);
            Object.DestroyImmediate(go);
            return png;
        }
    }
}
