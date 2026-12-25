// MapPrint.cs -- one line a seed that says whether the 1 v 1 field came out the same: a hash each of the ground, the splat, the
// ore, rocks and scenery, the plants, the NavMesh, and what a match adds (the kept house, ditches, walls). Take it before a
// change to the generator and after it, and compare the two answers as text (backlog 32: a 1 v 1 plays as before).
// Play mode, at the menu: Tools/editor.sh call StarForge.EditorTools.MapPrint.Pair
using System;
using System.Collections.Generic;
using System.Text;
using StarForge.Game;
using StarForge.View;
using StarForge.World;
using UnityEditor;
using UnityEngine;
using UnityEngine.AI;

namespace StarForge.EditorTools
{
    public static class MapPrint
    {
        const int Seeds = 24;

        static ulong Mix(ulong h, int v) => (h ^ (uint)v) * 1099511628211UL;
        static ulong Mix(ulong h, float v) => Mix(h, BitConverter.SingleToInt32Bits(v));
        static ulong Mix(ulong h, Vector3 v) => Mix(Mix(Mix(h, v.x), v.y), v.z);
        const ulong Start = 14695981039346656037UL;

        static ulong Of(Transform root)
        {
            ulong h = Start;
            if (root != null)
                foreach (Transform t in root)
                    if (t.gameObject.activeInHierarchy) { h = Mix(Mix(Mix(h, t.position), t.eulerAngles), t.localScale); foreach (char c in t.name) h = Mix(h, c); }
            return h;
        }

        public static string Pair()
        {
            if (!EditorApplication.isPlaying) return "not playing";
            var info = MapInfo.Instance;
            var rt = info != null ? info.GetComponent<MapRuntime>() : null;
            if (rt == null || rt.kit == null) return "no map runtime";
            if (GameBootstrap.Instance == null || GameBootstrap.Instance.State != MatchState.Menu) return "a match is running: call it from the menu";
            var sb = new StringBuilder();
            var rng = new System.Random(20261223);
            var surface = info.GetComponent<Unity.AI.Navigation.NavMeshSurface>();
            var walls = new List<CoverWall>();
            var ditches = new List<(Vector2 a, Vector2 b)>();
            for (int k = 0; k < Seeds; k++)
            {
                uint seed = k == 0 ? 1000u : (uint)rng.Next(1, int.MaxValue);
                MapGenerator.CoverRoot(info, true);
                var r = MapGenerator.Generate(info, rt.kit, seed, bakeNavMesh: true, sharedMaterials: false);
                var td = info.terrain.terrainData;
                ulong ground = Start, splat = Start, plants = Start, nav = Start, field = Start;
                foreach (float h in td.GetHeights(0, 0, td.heightmapResolution, td.heightmapResolution)) ground = Mix(ground, h);
                foreach (float w in td.GetAlphamaps(0, 0, td.alphamapResolution, td.alphamapResolution)) splat = Mix(splat, w);
                foreach (var p in info.vegetation.plants) plants = Mix(Mix(Mix(Mix(plants, p.pos), p.scale), p.kind), p.volume);
                ulong turns = Start;
                foreach (var p in info.vegetation.plants) turns = Mix(Mix(turns, p.yaw), p.stretch);
                var mesh = NavMesh.CalculateTriangulation();
                foreach (var v in mesh.vertices) nav = Mix(nav, v);
                foreach (int a in mesh.areas) nav = Mix(nav, a);
                GroundDeformer.Instance?.Init(info);
                var house = MapGenerator.PlaceSanctuary(info, rt.kit, seed, walls);
                if (house != null) field = Mix(Mix(field, house.centre.x), house.centre.y);
                MapGenerator.DigDitches(info, GroundDeformer.Instance, seed, ditches, tell: false);
                foreach (var d in ditches) field = Mix(Mix(Mix(Mix(field, d.a.x), d.a.y), d.b.x), d.b.y);
                MapGenerator.PlaceCover(info, rt.kit, seed, walls, ditches, 2, house != null ? house.piece : null);
                MapGenerator.ClearSanctuaryReserve();
                foreach (var w in walls) field = Mix(Mix(Mix(Mix(Mix(field, w.a.x), w.a.y), w.b.x), w.b.y), w.height);
                MapGenerator.Rebuild(surface);
                int dropped = MapGenerator.OpenCutWays(info, surface, walls);
                sb.Append($"\n{seed}: size {info.mapSize:0} ground {ground:x16} splat {splat:x16} ore {Of(info.oreRoot):x16} rocks {Of(info.boulderRoot):x16} scenery {Of(info.sceneryRoot):x16} plants {r.plants}/{r.blockingPlants} {plants:x16} "
                          + $"nav {nav:x16} field {field:x16} (house {(house != null ? 1 : 0)}, {ditches.Count} ditches, {walls.Count} walls, {dropped} dropped) starts {info.StartPos(0)} {info.StartPos(1)} corridors {r.corridors} turns {turns:x16}");
                if (house != null) MapGenerator.RemoveSanctuary(house);
            }
            MapGenerator.CoverRoot(info, true);
            UnityEngine.SceneManagement.SceneManager.LoadScene(UnityEngine.SceneManagement.SceneManager.GetActiveScene().buildIndex);
            return $"{Seeds} maps" + sb;
        }

        /// <summary>Seeds a sweep found cut: what is not joined on the bare map, after the ditches and after the walls, and the
        /// grove check's grid against the NavMesh as a picture (AgentPlay.GroveGridReport). Write the seeds in here.</summary>
        public static string Cuts()
        {
            if (!EditorApplication.isPlaying) return "not playing";
            var info = MapInfo.Instance;
            var rt = info != null ? info.GetComponent<MapRuntime>() : null;
            if (rt == null || rt.kit == null) return "no map runtime";
            if (GameBootstrap.Instance == null || GameBootstrap.Instance.State != MatchState.Menu) return "a match is running: call it from the menu";
            var sb = new StringBuilder();
            var surface = info.GetComponent<Unity.AI.Navigation.NavMeshSurface>();
            var walls = new List<CoverWall>();
            var ditches = new List<(Vector2 a, Vector2 b)>();
            var path = new NavMeshPath();
            var islands = new NavIslands(() => false, surface.agentTypeID);
            string Open()
            {
                var o = new StringBuilder();
                islands.Build();
                var at = MapSweepTrial.PlacesOn(info, GameWorld.GroundAreas);
                if (at.Count < info.Layout.places.Length) o.Append($" {info.Layout.places.Length - at.Count} places off the NavMesh;");
                bool Way(Vector3 from, Vector3 to, bool say)
                {
                    NavMesh.CalculatePath(from, to, GameWorld.GroundAreas, path);
                    if (path.status == NavMeshPathStatus.PathComplete) return true;
                    if (say) o.Append($" {from:0} to {to:0} {path.status} ends {(path.corners.Length > 0 ? path.corners[path.corners.Length - 1].ToString("0.0") : "nowhere")}, {(islands.Connected(new Vector2(from.x, from.z), new Vector2(to.x, to.z), NavIslands.Ground) ? "ONE island" : "two islands")};");
                    return false;
                }
                for (int i = 0; i < at.Count; i++) for (int j = 0; j < at.Count; j++) if (i != j) Way(at[i], at[j], true);
                foreach (Transform t in info.oreRoot)
                {
                    if (!t.gameObject.activeInHierarchy) continue;
                    var g = new Vector2(t.position.x, t.position.z);
                    if (!MapGenerator.OreReached(info, g, to => at.Exists(b => Way(b, to, false)))) o.Append($" ore {g:0.0} not reached;");
                }
                return o.Length == 0 ? " all joined" : o.ToString();
            }
            foreach (var (on, seed) in new[] { (MapLayout.Four, 392068497u), (MapLayout.Three, 233578141u), (MapLayout.Three, 486158516u) })
            {
                MapGenerator.CoverRoot(info, true);
                MapGenerator.recordGroveGrid = true;
                var r = MapGenerator.Generate(info, rt.kit, seed, bakeNavMesh: true, sharedMaterials: false, on);
                Physics.SyncTransforms();
                sb.Append($"\n{on.name} {seed}: {r.corridors} corridors, {r.navLinks} links, {r.unreachable.Count} unreachable by the grid. Bare:{Open()}\n  {AgentPlay.GroveGridReport()}");
                GroundDeformer.Instance?.Init(info);
                MapGenerator.DigDitches(info, GroundDeformer.Instance, seed, ditches, tell: false);
                MapGenerator.Rebuild(surface);
                sb.Append($"\n  {ditches.Count} ditches{string.Concat(ditches.ConvertAll(d => $" {(d.a + d.b) * 0.5f:0}"))}:{Open()}");
                MapGenerator.PlaceCover(info, rt.kit, seed, walls, ditches);
                MapGenerator.Rebuild(surface);
                sb.Append($"\n  {walls.Count} walls:{Open()}");
            }
            MapGenerator.recordGroveGrid = false;
            MapGenerator.CoverRoot(info, true);
            UnityEngine.SceneManagement.SceneManager.LoadScene(UnityEngine.SceneManagement.SceneManager.GetActiveScene().buildIndex);
            return sb.ToString();
        }
    }
}
