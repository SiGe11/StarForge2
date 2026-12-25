// MapGenerator.cs — builds a whole battlefield from a seed, into the scene's Map.
//
// Every match starts on a new map (MapRuntime calls this before anything else
// in the scene wakes up), and the editor's map builder runs the same code once
// for the map the scene is saved with. Everything here is generated, not
// authored: the heightfield and its terrain, the splat weights (moss in broad
// patches, bare gravel between them, rock on the steep faces and high ground,
// sand along the water), relief occlusion, the water surface and the deep
// water units cannot wade, the land beyond the rim, the start plateaus, ore
// fields turned round the centre, boulders, scenery, groves and bushes, and the
// NavMesh over all of it.
//
// How big it is and where its sides stand is a MapLayout; every count and distance here holds on the 1 v 1
// field as it stood, and grows with the area on a bigger one.
//
// The per-texel work (heights, splat, occlusion, the surround) runs on worker
// threads from the generator's own arrays; the Unity calls stay on the main
// thread. A new map takes a second or two on the MacBook Neo, most of it the
// NavMesh bake.
using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Unity.AI.Navigation;
using UnityEngine;
using UnityEngine.Rendering;
using static StarForge.SFMath;

namespace StarForge.World
{
    public static partial class MapGenerator
    {
        public const uint DefaultSeed = 1000;
        public const float TerrainHeight = 40f;
        public const int HeightRes = 513, SplatRes = 512, AORes = 256;
        /// <summary>Deeper than this, water stops units; shallower, they wade in.</summary>
        public const float WadeDepth = 1.0f;
        /// <summary>NavMesh area under boulders and tree trunks (named "Rubble" in the project's areas).</summary>
        public const int RubbleArea = 3;

        /// <summary>Corridors carved at most between the first place and each other (JoinPlaces).</summary>
        public const int CorridorsAPlace = 4;
        /// <summary>The fair draw (a random seed with three or four bases): the poorest base has at least this share of
        /// the richest's ore within reach, else the map is drawn again, FairDraws times at most.</summary>
        public const float FairShare = 0.6f;
        public const int FairDraws = 5;

        /// <summary>How prefabs are placed; the editor swaps in PrefabUtility so the saved
        /// scene keeps its prefab links.</summary>
        public static Func<GameObject, Transform, GameObject> Instantiate = (prefab, parent) => UnityEngine.Object.Instantiate(prefab, parent);

        public sealed class Result
        {
            /// <summary>The seed the map was made from: not the one asked for if the fair draw drew again.</summary>
            public uint seed;
            public MapLayout layout;
            /// <summary>Maps the fair draw turned down before this one.</summary>
            public int redraws;
            /// <summary>The poorest base's ore within reach against the richest's (OreShare); worked out with three
            /// bases or more, -1 on a Pair.</summary>
            public float oreShare = -1f;
            public HeightfieldGenerator gen;
            public TerrainData terrainData;
            public float[,,] splat;
            public Texture2D ao;
            public Material terrainMaterial;
            public Mesh water, backdrop;
            public int plants, blockingPlants, ore, boulders, scenery, grovesDropped;
            /// <summary>The ore: outcrops in the home chunks and scattered (both turned round the map
            /// centre, MapLayout.ring); deposits of three or more (Foundry sites); whether the home layout took its
            /// last try with an outcrop moved or out of reach.</summary>
            public int homeOre, scatteredOre, oreSites;
            /// <summary>Less ore than the layout asks for: Foundry sites or scattered outcrops short, or the home seams forced.</summary>
            public bool OreShort => oreSites < layout.ring * layout.bigRings || homeForced || scatteredOre < layout.scattered;
            /// <summary>Of the scattered, those laid in whole rings (the rest are plain twins that made up the number).</summary>
            public int scatteredRings;
            public bool homeForced;
            /// <summary>Passes the grove check took from the NavMesh because its grid could not
            /// resolve them (Blockage.Link).</summary>
            public int navLinks;
            /// <summary>Corridors carved between the bases because the ground joined them only
            /// through a pass too narrow for a unit (Generate). Usually 0.</summary>
            public int corridors;
            /// <summary>Whether some place took all of its CorridorsAPlace: it may still not be joined.</summary>
            public bool corridorsUsedUp;
            /// <summary>Bases, expansions and ore fields no ground unit can reach from base A
            /// even before a tree grows. Should be empty.</summary>
            public readonly List<Vector2> unreachable = new List<Vector2>();
            public long heightsMs, splatMs, objectsMs, navMs;
        }

        /// <summary>Builds the map from <paramref name="seed"/> into <paramref name="info"/>'s
        /// hierarchy, replacing what was there. <paramref name="sharedMaterials"/> writes the
        /// occlusion texture into the kit's terrain material itself (the editor, which saves
        /// it) rather than into a copy (a match). <paramref name="layout"/>: how big the field is and
        /// where its sides stand (none given: the 1 v 1 field). <paramref name="fairDraw"/>: the seed was
        /// drawn at random, so a map of three or four bases with one much poorer than another may be
        /// drawn again (Result.seed says which it was; a chosen seed is never changed).</summary>
        public static Result Generate(MapInfo info, MapKit kit, uint seed, bool bakeNavMesh, bool sharedMaterials,
                                      MapLayout layout = null, bool fairDraw = false)
        {
            var on = layout ?? MapLayout.Pair;
            var r = new Result { layout = on };
            var clock = System.Diagnostics.Stopwatch.StartNew();
            HeightfieldGenerator gen;
            float[,] heights;
            bool[] walk;
            OrePlan ore;
            bool drawing = fairDraw && on.starts > 2;
            uint best = seed;
            float bestShare = float.MinValue;
            while (true)
            {
                gen = new HeightfieldGenerator(on);
                gen.Generate(seed);
                heights = BuildHeights(gen);
                walk = Passable(on, WalkableGround(info, on.size, heights));
                JoinPlaces(info, gen, ref heights, ref walk, r);
                // The ore is settled before anything is built: it alone decides whether the map is fair.
                ore = PlanOre(gen, walk, seed, r);
                if (on.starts > 2) r.oreShare = OreShare(on, walk, ore.spots);
                if (!drawing || (r.oreShare >= FairShare && !r.corridorsUsedUp)) break;
                float share = r.oreShare - (r.corridorsUsedUp ? 1f : 0f);   // a base that may be cut off is worse than any share
                if (share > bestShare) { bestShare = share; best = seed; }
                if (r.redraws >= FairDraws)
                {
                    // None was fair: the best of them stands.
                    if (best == seed) break;
                    seed = best; drawing = false;
                    continue;
                }
                r.redraws++;
                seed = NightRules.Hash(seed);
                if (seed == 0) seed = DefaultSeed;   // 0 means "none chosen" everywhere
            }
            r.seed = seed;
            r.gen = gen;
            Wind.Set(seed);                 // this match's weather: heading, strength, gust rhythm

            info.Layout = on;
            info.mapSize = on.size;
            info.waterLevel = HeightfieldGenerator.WATER;
            info.seed = seed;
            r.terrainData = BuildTerrainData(on, heights, kit);
            r.heightsMs = clock.ElapsedMilliseconds;

            r.splat = BuildSplat(on, heights);
            r.terrainData.SetAlphamaps(0, 0, r.splat);
            r.ao = BuildAOTexture(gen);
            r.terrainMaterial = sharedMaterials ? kit.terrainMaterial : new Material(kit.terrainMaterial) { name = kit.terrainMaterial.name + " (match)" };
            r.terrainMaterial.SetTexture("_AOTex", r.ao);
            SetupTerrain(info, r.terrainData, r.terrainMaterial);
            r.splatMs = clock.ElapsedMilliseconds - r.heightsMs;

            long t0 = clock.ElapsedMilliseconds;
            r.water = BuildWater(info, heights, kit);
            BuildDeepWater(info, heights);
            r.backdrop = BuildBackdrop(info, gen, heights, kit);
            PlaceMapObjects(info, kit, gen, ore, seed, r);
            r.objectsMs = clock.ElapsedMilliseconds - t0;

            if (bakeNavMesh)
            {
                t0 = clock.ElapsedMilliseconds;
                var surface = info.GetComponent<NavMeshSurface>();
                if (surface != null)
                {
                    surface.RemoveData();
                    surface.navMeshData = null;
                    surface.BuildNavMesh();
                }
                r.navMs = clock.ElapsedMilliseconds - t0;
            }
            return r;
        }

        /// <summary>The walkable ground a way may be counted on. With more than two places, a pass under three cells wide joins
        /// nothing: a 1 m strip along the rim joined a base on this grid and not on the NavMesh (1 of 200 maps of four), and ore
        /// behind such a pass was reached by nobody (2 of 200 of three). Ways are judged from middle to middle, a middle being a
        /// cell with its four neighbours walkable; those neighbours are kept as its rim, but where the rims of two grounds touch,
        /// or a cell would be in both, it is closed. The 1 v 1 field keeps every cell, or its maps would change.</summary>
        static bool[] Passable(MapLayout on, bool[] walk)
        {
            if (on.places.Length <= 2) return walk;
            int n = (int)on.size;
            bool Middle(int i) => walk[i] && walk[i - 1] && walk[i + 1] && walk[i - n] && walk[i + n];
            var ground = new int[walk.Length];   // which ground a cell is of, from 1; 0 closed
            var middle = new bool[walk.Length];
            for (int z = 1; z < n - 1; z++)
                for (int x = 1; x < n - 1; x++) middle[z * n + x] = Middle(z * n + x);
            var step = new[] { 1, -1, n, -n };
            var queue = new Queue<int>();
            int grounds = 0;
            for (int s = 0; s < walk.Length; s++)
            {
                if (!middle[s] || ground[s] != 0) continue;
                ground[s] = ++grounds;
                queue.Enqueue(s);
                while (queue.Count > 0)
                {
                    int i = queue.Dequeue();   // a middle is never on the map's edge, so i + d is a cell of the next row or column
                    foreach (int d in step)
                        if (middle[i + d] && ground[i + d] == 0) { ground[i + d] = grounds; queue.Enqueue(i + d); }
                }
            }
            for (int i = 0; i < walk.Length; i++)
            {
                if (!middle[i]) continue;
                foreach (int d in step)
                {
                    int r = i + d;
                    if (!middle[r]) ground[r] = ground[r] == 0 || ground[r] == ground[i] ? ground[i] : -1;   // -1: of two grounds
                }
            }
            var open = new bool[walk.Length];
            for (int z = 0; z < n; z++)
                for (int x = 0; x < n; x++)
                {
                    int i = z * n + x, g = ground[i];
                    if (g <= 0) continue;
                    bool Other(int j) => ground[j] > 0 && ground[j] != g;
                    open[i] = middle[i] || !(x > 0 && Other(i - 1) || x + 1 < n && Other(i + 1) || z > 0 && Other(i - n) || z + 1 < n && Other(i + n));
                }
            return open;
        }

        /// <summary>A way on the NavMesh from a to b. With more than two places it goes on from where a partial path ends: the
        /// engine's search gives up on a way of some 440 m with many corners, a few metres short of an open goal. A way that is
        /// really cut ends twice at the same spot. `path` holds the last leg. One search on the 1 v 1 field, as it was.</summary>
        public static bool WayThere(MapLayout on, UnityEngine.AI.NavMeshPath path, Vector3 a, Vector3 b, int mask, Action<Vector3[]> leg = null)
        {
            for (int legs = on.places.Length > 2 ? 4 : 1; legs > 0; legs--)
            {
                UnityEngine.AI.NavMesh.CalculatePath(a, b, mask, path);
                var c = path.corners;
                if (c.Length > 0) leg?.Invoke(c);
                if (path.status == UnityEngine.AI.NavMeshPathStatus.PathComplete) return true;
                if (c.Length == 0 || (c[c.Length - 1] - a).sqrMagnitude < 1f) return false;
                a = c[c.Length - 1];
            }
            return false;
        }

        /// <summary>Joins every place to the first on the ground units get. The generator joins them on its own
        /// 2 m cells, but the ground is the smoothed surface through their corners, steeper at a single terrace
        /// step than the step's average: a seed could pass its test while the NavMesh joined the bases only
        /// through a crack between two 40-47 degree slopes. So test the ground itself, on the grid the grove
        /// check uses, and carve another corridor while a unit cannot cross it. In passes: a corridor for one
        /// place can close another's way (in one pass 2 of 840 four-base maps left a base out).</summary>
        static void JoinPlaces(MapInfo info, HeightfieldGenerator gen, ref float[,] heights, ref bool[] walk, Result r)
        {
            var on = gen.Layout;
            var carved = new int[on.places.Length];
            r.corridors = 0;
            r.corridorsUsedUp = false;
            Blockage ground = null;
            bool[] seen = null;
            for (bool again = true; again;)
            {
                again = false;
                for (int i = 1; i < on.places.Length; i++)
                    while (carved[i] < CorridorsAPlace)
                    {
                        if (ground == null) { ground = new Blockage(walk, on.size); seen = ground.Flood(on.places[0]); }
                        if (ground.Reached(seen, on.places[i])) break;
                        gen.Reconnect(on.places[0], on.places[i]);
                        heights = BuildHeights(gen);
                        walk = Passable(on, WalkableGround(info, on.size, heights));
                        ground = null;
                        carved[i]++;
                        r.corridors++;
                        again = true;
                    }
            }
            // The last corridor may have joined it.
            for (int i = 1; i < on.places.Length; i++)
            {
                if (carved[i] < CorridorsAPlace) continue;
                if (ground == null) { ground = new Blockage(walk, on.size); seen = ground.Flood(on.places[0]); }
                r.corridorsUsedUp |= !ground.Reached(seen, on.places[i]);
            }
        }

        // ------------------------------------------------------------ terrain
        /// <summary>Heights in metres, [z, x], one sample per heightmap texel: the
        /// Catmull-Rom surface through the generator's corners, plus a little fine
        /// noise away from the base plateaus so the terraces stop looking machined.</summary>
        static float[,] BuildHeights(HeightfieldGenerator gen)
        {
            var on = gen.Layout;
            var h = new float[HeightRes, HeightRes];
            float step = on.size / (HeightRes - 1);
            Parallel.For(0, HeightRes, z =>
            {
                for (int x = 0; x < HeightRes; x++)
                {
                    float wx = x * step, wz = z * step;
                    float v = gen.SmoothHeightAt(wx, wz);
                    float dBase = on.Nearest(new Vector2(wx, wz));
                    float rough = Smoothstep(20f, 34f, dBase);
                    v += (Noise.Fbm(wx * 0.21f + 13.1f, wz * 0.21f - 7.7f, 3) - 0.5f) * 0.45f * rough;
                    h[z, x] = Mathf.Clamp(v, 0f, TerrainHeight);
                }
            });
            return h;
        }

        /// <summary>Bilinear height in metres from the heights array.</summary>
        static float Sample(float[,] h, float size, float wx, float wz)
        {
            float step = size / (HeightRes - 1);
            float fx = Mathf.Clamp(wx / step, 0f, HeightRes - 1.001f), fz = Mathf.Clamp(wz / step, 0f, HeightRes - 1.001f);
            int x = (int)fx, z = (int)fz;
            float tx = fx - x, tz = fz - z;
            return Mathf.Lerp(Mathf.Lerp(h[z, x], h[z, x + 1], tx), Mathf.Lerp(h[z + 1, x], h[z + 1, x + 1], tx), tz);
        }

        static Vector3 SampleNormal(float[,] h, float size, float wx, float wz)
        {
            const float e = 0.5f;
            float hl = Sample(h, size, wx - e, wz), hr = Sample(h, size, wx + e, wz);
            float hd = Sample(h, size, wx, wz - e), hu = Sample(h, size, wx, wz + e);
            return new Vector3(hl - hr, 2f * e, hd - hu).normalized;
        }

        static TerrainData BuildTerrainData(MapLayout on, float[,] heights, MapKit kit)
        {
            var td = new TerrainData { heightmapResolution = HeightRes };
            td.size = new Vector3(on.size, TerrainHeight, on.size);
            var norm = new float[HeightRes, HeightRes];
            for (int z = 0; z < HeightRes; z++)
                for (int x = 0; x < HeightRes; x++)
                    norm[z, x] = heights[z, x] / TerrainHeight;
            td.SetHeights(0, 0, norm);
            td.alphamapResolution = SplatRes;
            td.baseMapResolution = 512;
            td.terrainLayers = kit.terrainLayers;
            return td;
        }

        static void SetupTerrain(MapInfo info, TerrainData td, Material mat)
        {
            Terrain t = info.terrain;
            if (t == null)
            {
                var go = Terrain.CreateTerrainGameObject(td);
                go.name = "Terrain";
                go.transform.SetParent(info.transform, false);
                t = info.terrain = go.GetComponent<Terrain>();
            }
            t.terrainData = td;
            var col = t.GetComponent<TerrainCollider>();
            if (col != null) col.terrainData = td;
            t.materialTemplate = mat;
            t.drawInstanced = false;
            t.heightmapPixelError = 4f;
            t.basemapDistance = 4000f;
            t.drawTreesAndFoliage = false;
            t.shadowCastingMode = ShadowCastingMode.On;
            t.allowAutoConnect = false;
        }

        static float[,,] BuildSplat(MapLayout on, float[,] heights)
        {
            var splat = new float[SplatRes, SplatRes, 4];
            float step = on.size / SplatRes;
            Parallel.For(0, SplatRes, z =>
            {
                for (int x = 0; x < SplatRes; x++)
                {
                    float wx = (x + 0.5f) * step, wz = (z + 0.5f) * step;
                    Vector4 w = SplatAt(on, wx, wz, Sample(heights, on.size, wx, wz), SampleNormal(heights, on.size, wx, wz));
                    for (int k = 0; k < 4; k++) splat[z, x, k] = w[k];
                }
            });
            return splat;
        }

        /// <summary>Splat weights (lichen, gravel, cliff, ash) at a point. The terrain's
        /// splatmap and the backdrop beyond the rim both use it, so the ground keeps
        /// its colours across the edge of the map.</summary>
        public static Vector4 SplatAt(MapLayout on, float wx, float wz, float h, Vector3 n)
        {
            // Rock wherever the terraces turn steep, and on high ground: the
            // mountains beyond the rim are bare stone rather than gravel.
            float cliffW = Mathf.Max(Smoothstep(0.90f, 0.66f, n.y), Smoothstep(32f, 52f, h) * 0.7f);
            // Sand along the waterline; a gentle beach carries it further up.
            float shoreTop = Mathf.Lerp(HeightfieldGenerator.WATER + 1.8f, HeightfieldGenerator.WATER + 3.2f, Smoothstep(0.9f, 0.97f, n.y));
            float shore = 1f - Smoothstep(HeightfieldGenerator.WATER + 0.4f, shoreTop, h);
            // Moss grows in broad patches with ragged edges. GroundScatter grows
            // its grass on this layer, so patches become meadows and the ground
            // between them stays bare gravel.
            float patch = Noise.Fbm(wx * 0.024f + 5.3f, wz * 0.024f + 1.9f, 4)
                        + (Noise.Fbm(wx * 0.11f - 3.1f, wz * 0.11f + 8.2f, 3) - 0.5f) * 0.22f;
            float lichen = Smoothstep(0.41f, 0.54f, patch);
            float dBase = on.Nearest(new Vector2(wx, wz));
            lichen *= Smoothstep(14f, 30f, dBase);                  // trampled base pads
            lichen *= 1f - Smoothstep(24f, 34f, h);                  // bare rim peaks
            // Scree: slopes just short of cliff gather loose gravel.
            float scree = Smoothstep(0.985f, 0.90f, n.y);
            lichen *= 1f - scree * 0.85f;
            float dry = Noise.Fbm(wx * 0.017f - 41f, wz * 0.017f + 17f, 3);
            float ash = shore + Smoothstep(0.58f, 0.70f, dry) * 0.55f;
            float rest = 1f - cliffW;
            float wl = lichen * (1f - Saturate(ash)) * rest;
            float wa = Saturate(ash) * rest;
            float wg = Mathf.Max(0f, rest - wl - wa);
            float sum = wl + wg + cliffW + wa;
            return new Vector4(wl / sum, wg / sum, cliffW / sum, wa / sum);
        }

        /// <summary>How likely a tuft of grass is to grow at a point, from the splat
        /// weights there (lichen, gravel, cliff, ash): lush grass across the lichen
        /// layer, and sparse dry tussocks gathered in clumps on gravel and ash (spread
        /// evenly they read from above as polka dots). GroundScatter grows its grass by
        /// this and the grass fire burns by it, so a fire only ever runs where there is
        /// grass to be seen. Water, slope and boulders are the callers' to rule out.</summary>
        public static void GrassChance(Vector4 w, float x, float z, out float lush, out float dry)
        {
            if (w.z > 0.25f) { lush = dry = 0f; return; }       // cliff faces grow nothing
            lush = Smoothstep(0.2f, 0.65f, w.x);
            float clump = Smoothstep(0.5f, 0.72f, Noise.Fbm(x * 0.07f + 3.7f, z * 0.07f - 9.1f, 3));
            dry = (w.y * 0.10f + w.w * 0.03f) * clump * 2.2f;
        }

        /// <summary>Grass needs level ground (a normal at least this upright).</summary>
        public const float GrassMinUp = 0.86f;

        // Relief occlusion, as the original baked into its terrain vertices: pits
        // and cliff bases darken, exposed ridges stay bright.
        static Texture2D BuildAOTexture(HeightfieldGenerator gen)
        {
            var px = new Color32[AORes * AORes];
            float cell = gen.Layout.size / AORes;
            Parallel.For(0, AORes, z =>
            {
                for (int x = 0; x < AORes; x++)
                {
                    float wx = (x + 0.5f) * cell, wz = (z + 0.5f) * cell;
                    px[z * AORes + x] = new Color32((byte)(ReliefAO(gen, wx, wz) * 255), (byte)(Variation(wx, wz) * 255),
                                                    (byte)(Moisture(gen, wx, wz) * 255), 255);
                }
            });
            var tex = new Texture2D(AORes, AORes, TextureFormat.RGBA32, true, true)
            {
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear,
                name = "Battlefield_TerrainAO"
            };
            tex.SetPixels32(px);
            tex.Apply(true);
            return tex;
        }

        static readonly int[] Dx8 = { 1, -1, 0, 0, 1, 1, -1, -1 };
        static readonly int[] Dz8 = { 0, 0, 1, -1, 1, -1, 1, -1 };

        static float ReliefAO(HeightfieldGenerator gen, float wx, float wz)
        {
            float hc = gen.HeightAt(wx, wz);
            float occ = 0f; int cnt = 0;
            for (int r = 1; r <= 4; r++)
                for (int i = 0; i < 8; i++)
                {
                    float hh = gen.HeightAt(wx + Dx8[i] * r * 2f, wz + Dz8[i] * r * 2f);
                    occ += Saturate((hh - hc) / (r * 2f * 1.15f));
                    cnt++;
                }
            return 1f - Saturate(occ / cnt * 1.75f);
        }

        /// <summary>How moist the ground is (the AO texture's B): hollows lower than the
        /// ground round them and the land near the water are wet, exposed heights dry.
        /// SF_Terrain darkens and greens the one and pales the other.</summary>
        static float Moisture(HeightfieldGenerator gen, float wx, float wz)
        {
            float hc = gen.HeightAt(wx, wz);
            float avg = 0f;
            for (int i = 0; i < 8; i++) avg += gen.HeightAt(wx + Dx8[i] * 12f, wz + Dz8[i] * 12f);
            avg /= 8f;
            float hollow = Saturate(0.5f + (avg - hc) * 0.15f);
            float nearWater = 1f - Smoothstep(HeightfieldGenerator.WATER + 0.5f, HeightfieldGenerator.WATER + 7f, hc);
            float high = Smoothstep(18f, 34f, hc);
            float n = Noise.Fbm(wx * 0.03f + 13f, wz * 0.03f - 7f, 3);
            return Saturate(hollow * 0.55f + nearWater * 0.45f - high * 0.35f + (n - 0.5f) * 0.4f);
        }

        /// <summary>Broad albedo mottling (the AO texture's G), continued past the rim.</summary>
        static float Variation(float wx, float wz) => Saturate(Noise.Fbm(wx * 0.055f + 91f, wz * 0.055f - 44f, 4));

        // ------------------------------------------------------------ water
        static Mesh BuildWater(MapInfo info, float[,] heights, MapKit kit)
        {
            // The surface covers every 1 m cell where the terrain itself dips below
            // the water line (and a little way up the shore, for the foam line and the
            // fade at the waterline), one quad per run of cells along a row.
            var verts = new List<Vector3>();
            var tris = new List<int>();
            const float W = HeightfieldGenerator.WATER;
            int R = (int)info.mapSize;
            var low = new float[(R + 1) * (R + 1)];
            for (int z = 0; z <= R; z++)
                for (int x = 0; x <= R; x++)
                    low[z * (R + 1) + x] = Sample(heights, info.mapSize, x, z);
            bool Wet(int x, int z) =>
                Mathf.Min(Mathf.Min(low[z * (R + 1) + x], low[z * (R + 1) + x + 1]),
                          Mathf.Min(low[(z + 1) * (R + 1) + x], low[(z + 1) * (R + 1) + x + 1])) < W + 0.35f;
            for (int z = 0; z < R; z++)
                for (int x = 0; x < R;)
                {
                    if (!Wet(x, z)) { x++; continue; }
                    int x0 = x;
                    while (x < R && Wet(x, z)) x++;
                    int b = verts.Count;
                    verts.Add(new Vector3(x0, W, z));
                    verts.Add(new Vector3(x, W, z));
                    verts.Add(new Vector3(x, W, z + 1));
                    verts.Add(new Vector3(x0, W, z + 1));
                    tris.AddRange(new[] { b, b + 2, b + 1, b, b + 3, b + 2 });
                }

            var mesh = new Mesh { name = "Water", indexFormat = IndexFormat.UInt32 };
            mesh.SetVertices(verts);
            mesh.SetTriangles(tris, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();

            if (info.water == null)
            {
                var go = new GameObject("Water");
                go.transform.SetParent(info.transform, false);
                info.water = go.AddComponent<MeshFilter>();
                var mr = go.AddComponent<MeshRenderer>();
                mr.shadowCastingMode = ShadowCastingMode.Off;
                // The surface is not ground: the bake sees the lake bed under it, so
                // units can wade into the shallows.
                go.AddComponent<NavMeshModifier>().ignoreFromBuild = true;
            }
            info.water.sharedMesh = mesh;
            info.water.GetComponent<MeshRenderer>().sharedMaterial = kit.waterMaterial;
            info.water.gameObject.SetActive(verts.Count > 0);
            return mesh;
        }

        /// <summary>Whether the 1 m cell at (x, z) is too deep to wade: only if every sample
        /// in it is, so the edge of the walkable shallows follows the shallow side.</summary>
        static bool Deep(float[,] heights, float size, int x, int z)
        {
            float hi = float.MinValue;
            for (int k = 0; k < 5; k++)
            {
                float sx = x + (k == 4 ? 0.5f : (k & 1)), sz = z + (k == 4 ? 0.5f : (k >> 1));
                hi = Mathf.Max(hi, Sample(heights, size, sx, sz));
            }
            return hi < HeightfieldGenerator.WATER - WadeDepth;
        }

        /// <summary>The 1 m cells a ground unit's centre may stand on, by the rules the
        /// NavMesh bake applies to the same heights: no heightmap triangle within the
        /// agent's radius of the cell's centre steeper than its slope limit (either
        /// diagonal, so this errs strict), and not deep water (BuildDeepWater; a marked
        /// area, which the bake does not erode). The height field's own 2 m cells
        /// (PassableCell) are far stricter -- a corner spread of 1.6 m allows 39 degrees
        /// along an axis but only 29 on a diagonal -- and cut a base plateau's rim off
        /// where units drive over it.</summary>
        static bool[] WalkableGround(MapInfo info, float size, float[,] heights)
        {
            int R = (int)size;
            float step = size / (HeightRes - 1);
            var surface = info.GetComponent<NavMeshSurface>();
            var agent = UnityEngine.AI.NavMesh.GetSettingsByID(surface != null ? surface.agentTypeID : 0);
            float maxRise = Mathf.Tan(Mathf.Clamp(agent.agentSlope, 5f, 60f) * Mathf.Deg2Rad) * step;
            float reach = Mathf.Max(0f, agent.agentRadius);
            var walk = new bool[R * R];
            Parallel.For(0, R, z =>
            {
                int qz0 = Mathf.Max(0, Mathf.FloorToInt((z + 0.5f - reach) / step));
                int qz1 = Mathf.Min(HeightRes - 2, Mathf.FloorToInt((z + 0.5f + reach) / step));
                for (int x = 0; x < R; x++)
                {
                    bool ok = !Deep(heights, size, x, z);
                    int qx0 = Mathf.Max(0, Mathf.FloorToInt((x + 0.5f - reach) / step));
                    int qx1 = Mathf.Min(HeightRes - 2, Mathf.FloorToInt((x + 0.5f + reach) / step));
                    for (int qz = qz0; ok && qz <= qz1; qz++)
                        for (int qx = qx0; ok && qx <= qx1; qx++)
                        {
                            float ex = Mathf.Max(0f, Mathf.Max(qx * step - (x + 0.5f), x + 0.5f - (qx + 1) * step));
                            float ez = Mathf.Max(0f, Mathf.Max(qz * step - (z + 0.5f), z + 0.5f - (qz + 1) * step));
                            if (ex * ex + ez * ez >= reach * reach && (ex > 0f || ez > 0f)) continue;   // beyond a unit's radius
                            float h00 = heights[qz, qx], h10 = heights[qz, qx + 1];
                            float h01 = heights[qz + 1, qx], h11 = heights[qz + 1, qx + 1];
                            // The four right triangles of the quad's two splittings.
                            if (Rise(h10 - h00, h01 - h00) > maxRise || Rise(h11 - h01, h11 - h10) > maxRise ||
                                Rise(h10 - h00, h11 - h10) > maxRise || Rise(h11 - h01, h01 - h00) > maxRise) ok = false;
                        }
                    walk[z * R + x] = ok;
                }
            });
            return walk;
        }

        static float Rise(float dx, float dz) => Mathf.Sqrt(dx * dx + dz * dz);

        /// <summary>Where the water is deeper than WadeDepth, the lake bed is marked
        /// Not Walkable with box volumes: runs of 1 m cells merged row by row, then
        /// stacked while the next row has the same run.</summary>
        static void BuildDeepWater(MapInfo info, float[,] heights)
        {
            float size = info.mapSize;
            int R = (int)size;
            float W = HeightfieldGenerator.WATER;
            var deep = new bool[R * R];
            Parallel.For(0, R, z =>
            {
                for (int x = 0; x < R; x++) deep[z * R + x] = Deep(heights, size, x, z);
            });

            if (info.deepWater == null)
            {
                info.deepWater = new GameObject("DeepWater");
                info.deepWater.transform.SetParent(info.transform, false);
            }
            foreach (var old in info.deepWater.GetComponents<NavMeshModifierVolume>()) Remove(old);
            var go = info.deepWater;
            var open = new Dictionary<(int x0, int x1), (int z0, NavMeshModifierVolume v)>();
            var seen = new HashSet<(int, int)>();
            for (int z = 0; z <= R; z++)
            {
                seen.Clear();
                for (int x = 0; z < R && x < R;)
                {
                    if (!deep[z * R + x]) { x++; continue; }
                    int x0 = x;
                    while (x < R && deep[z * R + x]) x++;
                    seen.Add((x0, x));
                }
                var closing = new List<(int, int)>();
                foreach (var kv in open) if (!seen.Contains(kv.Key)) closing.Add(kv.Key);
                foreach (var key in closing)
                {
                    var (z0, v) = open[key];
                    v.center = new Vector3((key.Item1 + key.Item2) * 0.5f, W - 3f, (z0 + z) * 0.5f);
                    v.size = new Vector3(key.Item2 - key.Item1, 6.4f, z - z0);
                    open.Remove(key);
                }
                foreach (var key in seen)
                {
                    if (open.ContainsKey(key)) continue;
                    var v = go.AddComponent<NavMeshModifierVolume>();
                    v.area = 1;   // Not Walkable
                    open[key] = (z, v);
                }
            }
        }

        // ------------------------------------------------------------ backdrop
        // The land beyond the rim, so a camera at the map edge sees mountains
        // fading into haze instead of the end of the world. A ring of rows round
        // the map, one vertex per metre along the edge: the first row tucks under
        // the terrain's edge (so its level-of-detail cracks never open onto sky),
        // the next starts exactly at the terrain's edge height, and further out the
        // ground keeps climbing into ridges. It is textured by the terrain's own
        // splat rules and relief shading, so nothing changes colour at the border.
        static readonly float[] BackdropRows =
            { -2f, 0f, 1f, 2.5f, 4.5f, 7f, 10f, 14f, 19f, 25f, 33f, 43f, 56f, 72f, 92f, 118f, 150f, 190f, 240f, 300f };

        static Mesh BuildBackdrop(MapInfo info, HeightfieldGenerator gen, float[,] heights, MapKit kit)
        {
            var on = gen.Layout;
            float size = on.size;
            int edge = (int)size;
            const int Corner = 16;
            int perRow = 4 * (edge + Corner), rows = BackdropRows.Length;

            // Samples round the square: each side from its first corner, then a
            // fan of outward normals turning round the next corner.
            Vector2[] start = { new Vector2(0f, 0f), new Vector2(size, 0f), new Vector2(size, size), new Vector2(0f, size) };
            Vector2[] along = { Vector2.right, Vector2.up, Vector2.left, Vector2.down };
            Vector2[] outward = { Vector2.down, Vector2.right, Vector2.up, Vector2.left };
            var edgePoint = new Vector2[perRow];
            var normal = new Vector2[perRow];
            int k = 0;
            for (int side = 0; side < 4; side++)
            {
                for (int i = 0; i < edge; i++, k++)
                {
                    edgePoint[k] = start[side] + along[side] * (i * size / edge);
                    normal[k] = outward[side];
                }
                for (int j = 0; j < Corner; j++, k++)
                {
                    float a = (j + 0.5f) / Corner * Mathf.PI * 0.5f;
                    edgePoint[k] = start[(side + 1) % 4];
                    normal[k] = (outward[side] * Mathf.Cos(a) + outward[(side + 1) % 4] * Mathf.Sin(a)).normalized;
                }
            }

            float EdgeHeight(Vector2 p) => Sample(heights, size, Mathf.Clamp(p.x, 0f, size), Mathf.Clamp(p.y, 0f, size));
            var edgeH = new float[perRow];
            var prefix = new double[perRow * 3 + 1];
            for (int i = 0; i < perRow; i++) edgeH[i] = EdgeHeight(edgePoint[i]);
            for (int i = 0; i < perRow * 3; i++) prefix[i + 1] = prefix[i] + edgeH[i % perRow];
            // The rim's small bumps would run outward as ribs; further out the edge
            // profile they grow from is smoothed along the rim.
            float Smoothed(int i, float d)
            {
                int half = Mathf.Clamp(Mathf.RoundToInt(d * 0.6f), 0, 80);
                if (half == 0) return edgeH[i];
                int a = i + perRow - half, b = i + perRow + half + 1;
                return (float)((prefix[b] - prefix[a]) / (b - a));
            }

            var verts = new Vector3[rows * perRow];
            var uvs = new Vector2[verts.Length];
            var uv2 = new Vector2[verts.Length];
            Parallel.For(0, rows, r =>
            {
                float d = BackdropRows[r];
                for (int i = 0; i < perRow; i++)
                {
                    Vector2 p = edgePoint[i] + normal[i] * d;
                    float h;
                    if (d < 0f) h = EdgeHeight(p) - 0.35f;
                    else if (d == 0f) h = edgeH[i] - 0.05f;
                    else
                    {
                        float ridge = Noise.Ridge(p.x * 0.010f + 7.1f, p.y * 0.010f - 3.3f, 5);
                        h = Smoothed(i, d) + d * 0.12f
                            + Smoothstep(8f, 170f, d) * (ridge * 80f - 6f)
                            + (Noise.Fbm(p.x * 0.05f, p.y * 0.05f, 3) - 0.5f) * 10f * Smoothstep(2f, 45f, d);
                    }
                    int v = r * perRow + i;
                    verts[v] = new Vector3(p.x, h, p.y);
                    uvs[v] = new Vector2(p.x / size, p.y / size);
                    Vector2 inside = new Vector2(Mathf.Clamp(p.x, 0f, size), Mathf.Clamp(p.y, 0f, size));
                    float ao = Mathf.Lerp(ReliefAO(gen, inside.x, inside.y), 1f, Smoothstep(0f, 20f, d));
                    uv2[v] = new Vector2(ao, Variation(p.x, p.y));
                }
            });

            var tris = new int[(rows - 1) * perRow * 6];
            int t = 0;
            for (int r = 0; r < rows - 1; r++)
                for (int i = 0; i < perRow; i++)
                {
                    int i1 = (i + 1) % perRow;
                    int a = r * perRow + i, b = r * perRow + i1, c = (r + 1) * perRow + i, e = (r + 1) * perRow + i1;
                    tris[t++] = a; tris[t++] = c; tris[t++] = b;
                    tris[t++] = b; tris[t++] = c; tris[t++] = e;
                }

            var mesh = new Mesh { name = "Backdrop" };
            mesh.vertices = verts;
            mesh.uv = uvs;
            mesh.uv2 = uv2;
            mesh.triangles = tris;
            mesh.RecalculateNormals();
            // Wound so the ground faces up.
            var ns = mesh.normals;
            float up = 0f;
            foreach (var n in ns) up += n.y;
            if (up < 0f)
            {
                for (int i = 0; i < tris.Length; i += 3) (tris[i + 1], tris[i + 2]) = (tris[i + 2], tris[i + 1]);
                mesh.triangles = tris;
                mesh.RecalculateNormals();
                ns = mesh.normals;
            }
            var colors = new Color[verts.Length];
            Parallel.For(0, verts.Length, v =>
            {
                var w = SplatAt(on, verts[v].x, verts[v].z, verts[v].y, ns[v]);
                colors[v] = new Color(w.x, w.y, w.z, w.w);
            });
            mesh.colors = colors;
            mesh.RecalculateBounds();

            // Outside the Map root on purpose: the NavMesh bake collects the Map's
            // children, and must not grow walkable ground beyond the rim.
            if (info.backdrop == null)
            {
                var go = new GameObject("Backdrop");
                info.backdrop = go.AddComponent<MeshFilter>();
                var mr = go.AddComponent<MeshRenderer>();
                mr.shadowCastingMode = ShadowCastingMode.Off;
            }
            info.backdrop.sharedMesh = mesh;
            info.backdrop.GetComponent<MeshRenderer>().sharedMaterial = kit.backdropMaterial;
            return mesh;
        }

        // ------------------------------------------------------------ map objects
        /// <summary>A unit's radius, near enough for all but the Mauler (which crushes
        /// trees and boulders anyway): Rubble is an area, not an obstacle, so the
        /// NavMesh lets an agent's centre right up to its edge, and without this pad
        /// units walked with half their body inside the trunk.</summary>
        const float UnitPad = 0.75f;

        /// <summary>How near a unit's centre must come to a place for it to count as reached:
        /// a Digger harvests from about 3.8 m of an ore field's centre (Unit.UpdateHarvest).</summary>
        const float ReachSlack = 3f;

        /// <summary>Set by the editor (AgentPlay.GroveGrid): the next map keeps the grove
        /// check's grid as it stood before the first grove in groveGrid, one Cell* byte a
        /// 1 m cell, row by row from the south-west corner.</summary>
        public static bool recordGroveGrid;
        public static byte[] groveGrid;
        public const byte CellSteep = 0, CellObject = 1, CellOpen = 2, CellReached = 3, CellLink = 4;

        /// <summary>A 1 m grid of where a ground unit's centre can go -- the terrain the
        /// NavMesh walks (WalkableGround), less scenery, boulders and blocking trees -- for
        /// placing expansions only where units can get to, and checking that a grove does
        /// not wall anything off.</summary>
        sealed class Blockage
        {
            readonly bool[] walk;   // terrain a unit's centre may stand on
            readonly int[] count;   // objects closing the cell, each padded by a unit's radius
            bool[] link;            // on a NavMesh path the grid cannot resolve (Link)
            int[] linkBase;         // count on and round a link cell when it was laid
            readonly int n;

            public Blockage(bool[] walk, float size)
            {
                n = (int)size;
                this.walk = walk;
                count = new int[n * n];
            }

            public void Disc(Vector2 c, float r, int d = 1)
            {
                for (int z = Mathf.Max(0, (int)(c.y - r)); z <= Mathf.Min(n - 1, (int)(c.y + r)); z++)
                    for (int x = Mathf.Max(0, (int)(c.x - r)); x <= Mathf.Min(n - 1, (int)(c.x + r)); x++)
                        if ((new Vector2(x + 0.5f, z + 0.5f) - c).sqrMagnitude <= r * r) count[z * n + x] += d;
            }

            /// <summary>The half-width of the square MayCut looks in round a disc of radius r.</summary>
            public static int CutReach(float r) => Mathf.CeilToInt(r) + 3;

            /// <summary>Whether a disc of radius r just stamped at c may have cut a way the flood
            /// `seen` took. It cannot when every cell the flood reached on the rim of a square round
            /// the disc (CutReach, beyond the disc and the cell of room Fits wants) still joins every
            /// other inside the square: a way through the disc goes round it. Then `shut` gets the
            /// cells inside the square the flood reached that nothing joins to the rim any more, so
            /// clearing them from `seen` leaves it as a new flood would find it.</summary>
            public bool MayCut(bool[] seen, Vector2 c, float r, List<int> shut)
            {
                shut.Clear();
                int h = CutReach(r), x0 = (int)c.x - h, z0 = (int)c.y - h, w = 2 * h + 1;
                if (x0 < 1 || z0 < 1 || x0 + w > n - 1 || z0 + w > n - 1) return true;
                int Cell(int i) => (z0 + i / w) * n + x0 + i % w;
                bool Rim(int i) => i % w == 0 || i % w == w - 1 || i / w == 0 || i / w == w - 1;
                bool Pass(int i) => Fits(x0 + i % w, z0 + i / w);
                int rim = 0, first = -1;
                for (int i = 0; i < w * w; i++)
                    if (Rim(i) && seen[Cell(i)] && Pass(i)) { rim++; if (first < 0) first = i; }
                var mark = new bool[w * w];
                if (first >= 0)
                {
                    var stack = new Stack<int>();
                    mark[first] = true;
                    stack.Push(first);
                    while (stack.Count > 0)
                    {
                        int i = stack.Pop(), x = i % w;
                        if (Rim(i) && seen[Cell(i)]) rim--;
                        if (x + 1 < w && !mark[i + 1] && Pass(i + 1)) { mark[i + 1] = true; stack.Push(i + 1); }
                        if (x > 0 && !mark[i - 1] && Pass(i - 1)) { mark[i - 1] = true; stack.Push(i - 1); }
                        if (i + w < w * w && !mark[i + w] && Pass(i + w)) { mark[i + w] = true; stack.Push(i + w); }
                        if (i >= w && !mark[i - w] && Pass(i - w)) { mark[i - w] = true; stack.Push(i - w); }
                    }
                    if (rim > 0) return true;
                }
                for (int i = 0; i < w * w; i++)
                    if (seen[Cell(i)] && !mark[i]) shut.Add(Cell(i));
                return false;
            }

            public void Stamp(Vector2 c, float half, int d)
            {
                for (int z = Mathf.Max(0, (int)(c.y - half)); z <= Mathf.Min(n - 1, (int)(c.y + half)); z++)
                    for (int x = Mathf.Max(0, (int)(c.x - half)); x <= Mathf.Min(n - 1, (int)(c.x + half)); x++)
                        count[z * n + x] += d;
            }

            bool In(int x, int z) => x >= 0 && z >= 0 && x < n && z < n;
            bool Clear(int x, int z) => In(x, z) && count[z * n + x] <= 0;
            bool Free(int x, int z) => Clear(x, z) && walk[z * n + x];
            bool Unchanged(int x, int z) => !In(x, z) || count[z * n + x] <= linkBase[z * n + x];

            /// <summary>A unit passes: its centre may stand here, and no object is within a
            /// cell of it. The terrain needs no margin (WalkableGround already keeps a
            /// unit's radius off the slopes, as the bake does), so a pass as narrow as the
            /// NavMesh's counts; objects keep a cell clear on every side (two stamps need
            /// about 3 m between them), so a grove never leaves only a gap to file through.
            /// On a link (a NavMesh path the grid is too coarse to see, Link) a unit passes
            /// while nothing placed since has closed the cell or its neighbours.</summary>
            bool Fits(int x, int z)
            {
                if (link != null && In(x, z) && link[z * n + x])
                    return Unchanged(x, z) && Unchanged(x + 1, z) && Unchanged(x - 1, z) && Unchanged(x, z + 1) && Unchanged(x, z - 1);
                return Free(x, z) && Clear(x + 1, z) && Clear(x - 1, z) && Clear(x, z + 1) && Clear(x, z - 1);
            }

            public bool Open(Vector2 c, float r)
            {
                for (int z = (int)(c.y - r); z <= (int)(c.y + r); z++)
                    for (int x = (int)(c.x - r); x <= (int)(c.x + r); x++)
                        if (!Free(x, z)) return false;
                return true;
            }

            /// <summary>Marks a path the NavMesh takes as passable, cell by cell (4-connected),
            /// where the grid's terrain or objects closed it: a pass between two slopes can be
            /// a sliver of NavMesh the 1 m cells cannot resolve. A tree placed later still
            /// closes it (Fits).</summary>
            public void Link(Vector3[] corners)
            {
                if (link == null)
                {
                    link = new bool[n * n];
                    linkBase = new int[n * n];
                    for (int i = 0; i < linkBase.Length; i++) linkBase[i] = -1;
                }
                void Mark(int x, int z)
                {
                    if (!In(x, z)) return;
                    link[z * n + x] = true;
                    for (int k = 0; k < 5; k++)
                    {
                        int ax = x + (k == 1 ? 1 : k == 2 ? -1 : 0), az = z + (k == 3 ? 1 : k == 4 ? -1 : 0);
                        if (In(ax, az) && linkBase[az * n + ax] < 0) linkBase[az * n + ax] = count[az * n + ax];
                    }
                }
                for (int k = 0; k + 1 < corners.Length; k++)
                {
                    Vector2 a = new Vector2(corners[k].x, corners[k].z), b = new Vector2(corners[k + 1].x, corners[k + 1].z);
                    int steps = Mathf.CeilToInt((b - a).magnitude / 0.25f), px = (int)a.x, pz = (int)a.y;
                    Mark(px, pz);
                    for (int s = 1; s <= steps; s++)
                    {
                        var q = Vector2.Lerp(a, b, s / (float)steps);
                        int qx = (int)q.x, qz = (int)q.y;
                        if (qx != px && qz != pz) Mark(qx, pz);   // no diagonal steps
                        Mark(qx, qz);
                        px = qx; pz = qz;
                    }
                }
            }

            /// <summary>Every cell a unit could walk to from any of `from`.</summary>
            public bool[] Flood(params Vector2[] from)
            {
                var seen = new bool[n * n];
                var queue = new Queue<int>();
                foreach (var f in from)
                {
                    // Start on the nearest open cell round the start point.
                    bool found = false;
                    for (int r = 0; r < 12 && !found; r++)
                        for (int dz = -r; dz <= r && !found; dz++)
                            for (int dx = -r; dx <= r && !found; dx++)
                            {
                                int x = (int)f.x + dx, z = (int)f.y + dz;
                                if (!Fits(x, z)) continue;
                                found = true;
                                if (!seen[z * n + x]) { queue.Enqueue(z * n + x); seen[z * n + x] = true; }
                            }
                }
                while (queue.Count > 0)
                {
                    int i = queue.Dequeue(), x = i % n, z = i / n;
                    if (x + 1 < n && !seen[i + 1] && Fits(x + 1, z)) { seen[i + 1] = true; queue.Enqueue(i + 1); }
                    if (x > 0 && !seen[i - 1] && Fits(x - 1, z)) { seen[i - 1] = true; queue.Enqueue(i - 1); }
                    if (z + 1 < n && !seen[i + n] && Fits(x, z + 1)) { seen[i + n] = true; queue.Enqueue(i + n); }
                    if (z > 0 && !seen[i - n] && Fits(x, z - 1)) { seen[i - n] = true; queue.Enqueue(i - n); }
                }
                return seen;
            }

            /// <summary>Whether the flood came within ReachSlack of `t`: close enough for a
            /// Digger to harvest an ore field there. (A 7 m square used to count ore at the
            /// foot of a slope as reached from the terrace above it.)</summary>
            public bool Reached(bool[] seen, Vector2 t) => Reached(seen, t, ReachSlack);

            /// <summary>The same within `slack`: an ore outcrop is laid only where it stands by reached ground
            /// (`OreSlack`), so the NavMesh's nearest ground to it is ground a unit walks to.</summary>
            public bool Reached(bool[] seen, Vector2 t, float slack)
            {
                int r = Mathf.CeilToInt(slack);
                for (int dz = -r; dz <= r; dz++)
                    for (int dx = -r; dx <= r; dx++)
                    {
                        int x = (int)t.x + dx, z = (int)t.y + dz;
                        if (In(x, z) && seen[z * n + x] &&
                            (new Vector2(x + 0.5f, z + 0.5f) - t).sqrMagnitude <= slack * slack) return true;
                    }
                return false;
            }

            /// <summary>Whether a unit could walk from `from` to every target.</summary>
            public bool Connected(Vector2 from, List<Vector2> targets)
            {
                var seen = Flood(from);
                foreach (var t in targets) if (!Reached(seen, t)) return false;
                return true;
            }

            /// <summary>The grid for groveGrid: what closes each cell, or that the flood
            /// `seen` reached it.</summary>
            public byte[] Snapshot(bool[] seen)
            {
                var cells = new byte[n * n];
                for (int i = 0; i < cells.Length; i++)
                    cells[i] = seen[i] ? (link != null && link[i] ? CellLink : CellReached)
                             : !walk[i] ? CellSteep : count[i] > 0 ? CellObject : CellOpen;
                return cells;
            }
        }

        sealed class Placer
        {
            readonly HeightfieldGenerator gen;
            readonly List<(Vector2 p, float r)> taken = new List<(Vector2, float)>();
            public Placer(HeightfieldGenerator g) { gen = g; }
            public void Take(Vector2 p, float r) => taken.Add((p, r));
            public int Mark => taken.Count;
            public void Rollback(int mark) => taken.RemoveRange(mark, taken.Count - mark);

            public bool Walkable(Vector2 p)
            {
                if (!gen.PassableCell((int)(p.x / HeightfieldGenerator.CELL), (int)(p.y / HeightfieldGenerator.CELL))) return false;
                foreach (var t in taken) if ((t.p - p).magnitude < t.r) return false;
                return true;
            }

            public bool Clear(Vector2 p, float r)
            {
                for (int i = 0; i < 8; i++)
                {
                    float a = i * TAU / 8f;
                    if (!Walkable(p + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * r)) return false;
                }
                return Walkable(p);
            }

            public Vector2 NearestWalkable(Vector2 p)
            {
                if (Walkable(p)) return p;
                for (float r = 1f; r < 30f; r += 1f)
                    for (int i = 0; i < 16; i++)
                    {
                        float a = i * TAU / 16f;
                        var q = p + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * r;
                        if (Walkable(q)) return q;
                    }
                return p;
            }
        }

        /// <summary>Removes a component or object built by an earlier map. Destroy waits for
        /// the end of the frame, and the rest of the scene wakes up (and finds things) in
        /// this frame, so objects are taken out of the hierarchy and switched off first.</summary>
        static void Remove(UnityEngine.Object o)
        {
            if (o == null) return;
            if (!Application.isPlaying) { UnityEngine.Object.DestroyImmediate(o); return; }
            if (o is Behaviour b) b.enabled = false;
            if (o is GameObject go)
            {
                go.SetActive(false);
                go.transform.SetParent(null, false);
            }
            UnityEngine.Object.Destroy(o);
        }

        // Unity's missing-component placeholder is not null to ??, so test explicitly.
        static T Get<T>(GameObject go) where T : Component
        {
            var c = go.GetComponent<T>();
            return c != null ? c : go.AddComponent<T>();
        }

        static Transform Container(MapInfo info, ref Transform field, string name)
        {
            if (field == null)
            {
                field = new GameObject(name).transform;
                field.SetParent(info.transform, false);
            }
            var list = new List<GameObject>();
            foreach (Transform c in field) list.Add(c.gameObject);
            foreach (var go in list) Remove(go);
            return field;
        }

        /// <summary>Where the ore goes, worked out before anything is built, and the grids that worked it out: the
        /// places and outcrops taken, and the ground, for the rocks and plants after it.</summary>
        sealed class OrePlan
        {
            public Placer placer;
            public Blockage ground;
            public readonly List<OreSpot> spots = new List<OreSpot>();
            /// <summary>The deposits of three or more: sites a Foundry may want.</summary>
            public List<Vector2> sites;
        }

        struct OreSpot { public Vector2 at; public float yaw, scale; }

        /// <summary>Ore (2026-11-25, the user's call: "a big chunk next to the base, not in this perfect
        /// circle, but not much; others sprinkled around the map"). Its own stream, so the rocks after it no
        /// longer move with it.</summary>
        static OrePlan PlanOre(HeightfieldGenerator gen, bool[] walk, uint seed, Result result)
        {
            var on = gen.Layout;
            var plan = new OrePlan { placer = new Placer(gen), ground = new Blockage(walk, on.size) };
            foreach (var at in on.places) plan.placer.Take(at, 7.5f);
            var rng = new Rng(seed ^ 0x0E5EAu);
            // From every place: JoinPlaces has tested that they join (Result.corridorsUsedUp where one may not).
            var reach = plan.ground.Flood(on.places);
            PlaceHomeSeams(on, plan, reach, rng, result);
            PlaceScatteredOre(on, plan, reach, rng, result);
            return plan;
        }

        static void PlaceMapObjects(MapInfo info, MapKit kit, HeightfieldGenerator gen, OrePlan oreLaid, uint seed, Result result)
        {
            var on = gen.Layout;
            float size = on.size;
            var rng = new Rng(seed ^ 0x51F0u);
            var placer = oreLaid.placer;
            var ground = oreLaid.ground;
            var expansions = oreLaid.sites;
            var oreRoot = Container(info, ref info.oreRoot, "Ore");
            var boulderRoot = Container(info, ref info.boulderRoot, "Boulders");

            Vector3 Ground(Vector2 p) => new Vector3(p.x, info.terrain.SampleHeight(new Vector3(p.x, 0, p.y)), p.y);

            // A start for every side; an earlier map's with more sides go.
            for (int t = on.starts; t < info.startLocations.Length; t++)
                if (info.startLocations[t] != null) Remove(info.startLocations[t].gameObject);
            if (info.startLocations.Length != on.starts) Array.Resize(ref info.startLocations, on.starts);
            for (int t = 0; t < on.starts; t++)
            {
                if (info.startLocations[t] == null)
                {
                    info.startLocations[t] = new GameObject($"Start_{t}").transform;
                    info.startLocations[t].SetParent(info.transform, false);
                }
                info.startLocations[t].position = Ground(on.places[t]);
            }

            foreach (var o in oreLaid.spots) SpawnOre(kit, o, oreRoot, Ground);

            // A boulder must not close a pass: in the mouth of a narrow one its Rubble left ground
            // units a gap of a metre or two beside a 40-degree slope (map 1217350130), which the
            // grove check then had to take from the NavMesh. One that cuts the grid's way from base
            // A to anything reached before -- another base, an expansion, an ore field -- goes
            // elsewhere. MayCut settles most rocks without a flood and keeps `seen` exact.
            var targets = OtherPlaces(on);
            targets.AddRange(expansions);
            foreach (Transform o in oreRoot) targets.Add(new Vector2(o.position.x, o.position.z));
            var seen = ground.Flood(on.places[0]);
            targets.RemoveAll(t => !ground.Reached(seen, t));
            var shut = new List<int>();
            bool Cuts(Vector2 p, float r)
            {
                var now = seen;
                if (ground.MayCut(seen, p, r, shut)) now = ground.Flood(on.places[0]);
                else foreach (int k in shut) seen[k] = false;
                if (targets.Exists(t => !ground.Reached(now, t)))
                {
                    foreach (int k in shut) seen[k] = true;
                    return true;
                }
                seen = now;
                return false;
            }

            for (int i = 0, rocks = on.Count(55); i < rocks; i++)
                for (int tries = 0; tries < 30; tries++)
                {
                    var p = new Vector2(rng.Range(10f, size - 10f), rng.Range(10f, size - 10f));
                    if (on.Nearest(p) < 30f) continue;
                    if (!placer.Clear(p, 2.5f)) continue;
                    float yaw = rng.Range(0f, 360f), scale = rng.Range(0.8f, 1.6f);
                    float disc = 1.15f * scale + 0.3f;
                    ground.Disc(p, disc);
                    if (Cuts(p, disc)) { ground.Disc(p, disc, -1); continue; }
                    // The variant comes from the position, not the generator's random
                    // stream, so a seed lays out the same map whatever the rock kit holds.
                    int variant = (int)(((uint)(p.x * 7919f) * 2654435761u ^ (uint)(p.y * 104729f)) % (uint)kit.boulderPrefabs.Length);
                    var b = Instantiate(kit.boulderPrefabs[variant], boulderRoot);
                    b.name = "Boulder";
                    b.transform.position = Ground(p) + Vector3.down * 0.15f;
                    b.transform.rotation = Quaternion.Euler(0f, yaw, 0f);
                    b.transform.localScale = Vector3.one * scale;
                    // Maulers crush boulders, and the rock is not baked as an obstacle:
                    // the ground under it is Rubble, which only a Mauler's path may cross
                    // (Boulder.cs).
                    Get<NavMeshModifier>(b).ignoreFromBuild = true;
                    var rubble = Get<NavMeshModifierVolume>(b);
                    rubble.area = RubbleArea;
                    rubble.center = new Vector3(0f, 1f, 0f);
                    // The rock's radius and a unit's (UnitPad), in the rock's own scale.
                    float half = 1.15f + UnitPad / scale;
                    rubble.size = new Vector3(half * 2f, 4f, half * 2f);
                    placer.Take(p, 3f);
                    result.boulders++;
                    break;
                }

            var scenery = PlaceScenery(info, kit, gen, seed, result);
            foreach (var sc in scenery) ground.Disc(sc.p, sc.r * 0.85f);
            var ore = new List<Vector2>();
            foreach (Transform o in oreRoot) ore.Add(new Vector2(o.position.x, o.position.z));
            result.ore = ore.Count;
            PlaceVegetation(info, kit, gen, ground, seed, placer, ore, expansions, scenery, result);
        }

        /// <summary>Every place but the first, which the checks start from.</summary>
        static List<Vector2> OtherPlaces(MapLayout on)
        {
            var list = new List<Vector2>(on.places);
            list.RemoveAt(0);
            return list;
        }

        /// <summary>Set dressing -- rock spires and shelves, a crashed dropship, ruined
        /// pylons -- only where most of the footprint is ground no unit can use (cliffs,
        /// the rim), and left out of the NavMesh bake, so the map looks richer without a
        /// single path changing. The part of a piece that does stand on usable ground is
        /// Not Walkable (a volume over the model's footprint), so no unit walks through
        /// the edge of a crag or a wreck; the bake itself never sees the model.</summary>
        static List<(Vector2 p, float r)> PlaceScenery(MapInfo info, MapKit kit, HeightfieldGenerator gen, uint seed, Result result)
        {
            var on = gen.Layout;
            float size = on.size;
            var rng = new Rng(seed ^ 0xC3A7u);
            var parent = Container(info, ref info.sceneryRoot, "Scenery");
            var placed = new List<(Vector2 p, float r)>();
            const float C = HeightfieldGenerator.CELL;

            bool Fits(Vector2 p, float r)
            {
                if (p.x < 4f || p.y < 4f || p.x > size - 4f || p.y > size - 4f) return false;
                if (on.Nearest(p) < 34f) return false;
                if (gen.HeightAt(p.x, p.y) < HeightfieldGenerator.WATER + 2f) return false;   // not in the shallows
                foreach (var q in placed) if ((q.p - p).magnitude < q.r + r + 6f) return false;
                int blocked = 0, total = 0;
                for (int ring = 0; ring <= 2; ring++)
                {
                    int n = ring == 0 ? 1 : 8;
                    for (int i = 0; i < n; i++)
                    {
                        float a = i * TAU / n, d = r * ring * 0.45f;
                        var s = p + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * d;
                        total++;
                        if (!gen.PassableCell((int)(s.x / C), (int)(s.y / C)) && gen.HeightAt(s.x, s.y) > HeightfieldGenerator.WATER + 1f)
                            blocked++;
                    }
                }
                return blocked >= total * 0.8f;
            }

            foreach (var piece in kit.scenery)
            {
                if (piece.prefab == null) continue;
                int done = 0, wanted = on.Count(piece.count), most = on.Count(900);
                for (int tries = 0; tries < most && done < wanted; tries++)
                {
                    float scale = rng.Range(piece.minScale, piece.maxScale);
                    var p = new Vector2(rng.Range(6f, size - 6f), rng.Range(6f, size - 6f));
                    if (!Fits(p, piece.radius * scale)) continue;
                    var go = Instantiate(piece.prefab, parent);
                    go.name = piece.name;
                    float low = float.MaxValue;
                    for (int i = 0; i < 6; i++)
                    {
                        float a = i * TAU / 6f;
                        low = Mathf.Min(low, info.terrain.SampleHeight(new Vector3(p.x + Mathf.Cos(a) * piece.radius * scale * 0.5f, 0f,
                                                                                   p.y + Mathf.Sin(a) * piece.radius * scale * 0.5f)));
                    }
                    go.transform.position = new Vector3(p.x, low - 0.3f * scale, p.y);
                    go.transform.rotation = Quaternion.Euler(0f, rng.Range(0f, 360f), 0f);
                    go.transform.localScale = Vector3.one * scale;
                    Get<NavMeshModifier>(go).ignoreFromBuild = true;
                    BlockFootprint(go);
                    placed.Add((p, piece.radius * scale));
                    done++;
                    result.scenery++;
                }
            }
            return placed;
        }

        /// <summary>A Not Walkable volume over the model's footprint, in its own frame.</summary>
        static void BlockFootprint(GameObject go)
        {
            var inv = go.transform.worldToLocalMatrix;
            Bounds b = default;
            bool any = false;
            foreach (var mf in go.GetComponentsInChildren<MeshFilter>())
            {
                if (mf.sharedMesh == null) continue;
                var mb = mf.sharedMesh.bounds;
                var m = inv * mf.transform.localToWorldMatrix;
                for (int c = 0; c < 8; c++)
                {
                    var corner = mb.center + Vector3.Scale(mb.extents, new Vector3((c & 1) == 0 ? -1 : 1, (c & 2) == 0 ? -1 : 1, (c & 4) == 0 ? -1 : 1));
                    var q = m.MultiplyPoint3x4(corner);
                    if (!any) { b = new Bounds(q, Vector3.zero); any = true; }
                    else b.Encapsulate(q);
                }
            }
            if (!any) return;
            var v = Get<NavMeshModifierVolume>(go);
            v.area = 1;   // Not Walkable
            // A scan's bounding box is wider than the rock at ground level; 85% of it
            // keeps paths from being pushed out into the open for nothing. Tall, because
            // a piece set into a slope has ground above its own top on the uphill side.
            float tall = 40f / Mathf.Max(0.1f, go.transform.lossyScale.y);
            v.center = new Vector3(b.center.x, 0f, b.center.z);
            v.size = new Vector3(b.size.x * 0.85f, tall, b.size.z * 0.85f);
        }

        // ------------------------------------------------------------ vegetation
        // Indices into MapKit.plantKinds (MapBuilder.PlantKinds).
        const byte Pine = 0, Broad = 1, Tall = 2, Dead = 3, Bush = 4, Birch = 5, Fern = 6, Reeds = 7, Blossom = 8;

        /// <summary>Groves in the meadows, a few dead trees on the bare ground, conifers on
        /// the heights no unit reaches, and bushes everywhere green. Trees on ground units
        /// use mark the ground under their trunks Rubble (Vegetation.cs), and stay out of
        /// the bases, the ore fields, the expansions and narrow passages, so a grove is
        /// something to go round or crash through, never a wall across the map.</summary>
        static void PlaceVegetation(MapInfo info, MapKit kit, HeightfieldGenerator gen, Blockage ground, uint seed, Placer placer,
                                    List<Vector2> ore, List<Vector2> expansions, List<(Vector2 p, float r)> scenery, Result result)
        {
            var on = gen.Layout;
            float size = on.size;
            var rng = new Rng(seed ^ 0x7EE5u);
            var td = info.terrain.terrainData;
            if (info.vegetation == null)
            {
                var vgo = new GameObject("Vegetation");
                vgo.SetActive(false);            // wake it once it has its plants
                vgo.transform.SetParent(info.transform, false);
                info.vegetation = vgo.AddComponent<Vegetation>();
            }
            var veg = info.vegetation;
            var go = veg.gameObject;
            foreach (var old in go.GetComponents<NavMeshModifierVolume>()) Remove(old);
            veg.kinds = kit.plantKinds;
            var plants = new List<Plant>();
            var volumes = new List<NavMeshModifierVolume>();
            const float C = HeightfieldGenerator.CELL;

            float H(Vector2 p) => info.terrain.SampleHeight(new Vector3(p.x, 0f, p.y));
            Vector3 Nrm(Vector2 p) => td.GetInterpolatedNormal(p.x / size, p.y / size);
            Vector4 W(Vector2 p) => SplatAt(on, p.x, p.y, H(p), Nrm(p));
            float DBase(Vector2 p) => on.Nearest(p);
            float Nearest(List<Vector2> list, Vector2 p) { float m = 1e9f; foreach (var q in list) m = Mathf.Min(m, (q - p).magnitude); return m; }
            bool ClearOfScenery(Vector2 p, float pad) { foreach (var q in scenery) if ((q.p - p).magnitude < q.r * 0.8f + pad) return false; return true; }
            bool Spaced(Vector2 p, float gapTrees, float gapBushes)
            {
                foreach (var q in plants)
                {
                    float gap = veg.kinds[q.kind].bush ? gapBushes : gapTrees;
                    if ((new Vector2(q.pos.x, q.pos.z) - p).sqrMagnitude < gap * gap) return false;
                }
                return true;
            }
            bool Unreachable(Vector2 p, float r)
            {
                if (gen.PassableCell((int)(p.x / C), (int)(p.y / C))) return false;
                int open = 0;
                for (int i = 0; i < 8; i++)
                {
                    float a = i * TAU / 8f;
                    var q = p + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * r;
                    if (gen.PassableCell((int)(q.x / C), (int)(q.y / C))) open++;
                }
                return open <= 2;
            }
            var highTrees = new List<Vector2>();

            // Which plants close ground to units, and how much (half-width); the
            // Rubble volumes are made at the end, once every grove has passed the
            // connectivity check below.
            var blockHalf = new List<float>();

            float BlockHalf(byte kind, float scale)
            {
                var k = veg.kinds[kind];
                return Mathf.Max(k.trunkRadius * scale + UnitPad, k.blockRadius * scale);
            }

            void Add(Vector2 p, byte kind, bool blocks, float scale = -1f)
            {
                if (scale < 0f) scale = kind == Bush ? rng.Range(0.7f, 1.25f) : rng.Range(0.78f, 1.22f);
                var plant = new Plant
                {
                    pos = new Vector3(p.x, H(p) - 0.05f, p.y),
                    yaw = rng.Range(0f, 360f),
                    scale = scale,
                    stretch = rng.Range(0.9f, 1.15f),
                    kind = kind,
                    volume = -1
                };
                float half = blocks ? BlockHalf(kind, scale) : 0f;
                if (half > 0f) ground.Stamp(p, half, +1);
                plants.Add(plant);
                blockHalf.Add(half);
            }

            // The places every ground unit must still be able to reach.
            var mustReach = OtherPlaces(on);
            mustReach.AddRange(expansions);
            foreach (var o in ore) mustReach.Add(o);

            bool GroveGround(Vector2 p, float lichenMin)
            {
                if (p.x < 8f || p.y < 8f || p.x > size - 8f || p.y > size - 8f) return false;
                if (DBase(p) < 38f || Nearest(ore, p) < 8f || Nearest(expansions, p) < 15f) return false;
                if (H(p) < HeightfieldGenerator.WATER + 1.2f || Nrm(p).y < 0.9f) return false;
                return W(p).x >= lichenMin && ClearOfScenery(p, 3f);
            }

            // Before any tree, whatever the grid cannot reach from base A is put to the
            // NavMesh, baked once without trees. A pass it threads between two slopes,
            // too narrow for the grid's cells, is written into the grid as a link the
            // groves must keep clear of; a place it cannot reach either is no grove's
            // doing and is left out of the check (and logged), or every grove would be
            // turned away.
            var seen = ground.Flood(on.places[0]);
            if (mustReach.Exists(t => !ground.Reached(seen, t)))
            {
                var surface = info.GetComponent<NavMeshSurface>();
                if (surface != null)
                {
                    surface.BuildNavMesh();   // replaced by the final bake (or the editor's)
                    // Before the scene has woken, the surface has not added its data yet.
                    var inst = surface.isActiveAndEnabled ? default
                             : UnityEngine.AI.NavMesh.AddNavMeshData(surface.navMeshData, surface.transform.position, surface.transform.rotation);
                    int mask = GameWorld.GroundAreas;
                    var path = new UnityEngine.AI.NavMeshPath();
                    var way = new List<Vector3>();
                    Vector3 At(Vector2 p) => new Vector3(p.x, H(p), p.y);
                    if (UnityEngine.AI.NavMesh.SamplePosition(At(on.places[0]), out var a, 8f, mask))
                        foreach (var t in mustReach)
                        {
                            if (ground.Reached(seen, t)) continue;
                            way.Clear();
                            if (!UnityEngine.AI.NavMesh.SamplePosition(At(t), out var b, ReachSlack, mask) ||
                                !WayThere(on, path, a.position, b.position, mask, way.AddRange)) continue;
                            ground.Link(way.ToArray());
                            result.navLinks++;
                            seen = ground.Flood(on.places[0]);
                        }
                    inst.Remove();
                }
                foreach (var t in mustReach) if (!ground.Reached(seen, t)) result.unreachable.Add(t);
                if (result.unreachable.Count > 0)
                {
                    mustReach.RemoveAll(t => result.unreachable.Contains(t));
                    Debug.LogWarning($"[StarForge] map {seed}: no ground unit can reach {result.unreachable.Count} of the bases, " +
                                     $"expansions and ore fields from base A: {string.Join(" ", result.unreachable)}");
                }
            }
            if (recordGroveGrid) { groveGrid = ground.Snapshot(seen); recordGroveGrid = false; }

            // Groves on open meadow: every trunk needs walkable ground all round it,
            // which keeps them off ramps and out of narrow passes.
            var groves = new List<Vector2>();
            int wantGroves = on.Count(17), groveTries = on.Count(4000);
            for (int tries = 0; tries < groveTries && groves.Count < wantGroves; tries++)
            {
                var c = new Vector2(rng.Range(20f, size - 20f), rng.Range(20f, size - 20f));
                if (!GroveGround(c, 0.5f) || !placer.Clear(c, 7f)) continue;
                if (Nearest(groves, c) < 30f) continue;
                groves.Add(c);
                bool conifer = rng.F01() < 0.45f;
                float radius = rng.Range(6f, 12f);
                int want = Mathf.RoundToInt(radius * rng.Range(0.9f, 1.4f));
                int placedHere = 0, first = plants.Count;
                for (int t = 0; t < want * 12 && placedHere < want; t++)
                {
                    float a = rng.Range(0f, TAU), r = radius * Mathf.Sqrt(rng.F01());
                    var q = c + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * r;
                    if (!GroveGround(q, 0.2f) || !placer.Clear(q, 3.2f) || !Spaced(q, 3.0f, 1.6f)) continue;
                    float roll = rng.F01();
                    byte kind = conifer ? (roll < 0.72f ? Pine : roll < 0.86f ? Birch : roll < 0.94f ? Tall : Broad)
                                        : (roll < 0.36f ? Broad : roll < 0.58f ? Birch : roll < 0.8f ? Tall : Pine);
                    Add(q, kind, true);
                    placedHere++;
                }
                // A grove is a solid wood now: if it cut a base, an expansion or an ore
                // field off from the rest of the map, it does not grow here after all.
                if (!ground.Connected(on.places[0], mustReach))
                {
                    for (int i = first; i < plants.Count; i++)
                        if (blockHalf[i] > 0f) ground.Stamp(new Vector2(plants[i].pos.x, plants[i].pos.z), blockHalf[i], -1);
                    plants.RemoveRange(first, plants.Count - first);
                    blockHalf.RemoveRange(first, blockHalf.Count - first);
                    groves.RemoveAt(groves.Count - 1);
                    result.grovesDropped++;
                }
            }

            // A few trees standing alone in the meadows, and dead snags on bare ground.
            int lone = 0, dead = 0, wantLone = on.Count(22), wantDead = on.Count(16), loneTries = on.Count(3000);
            for (int tries = 0; tries < loneTries && (lone < wantLone || dead < wantDead); tries++)
            {
                var p = new Vector2(rng.Range(12f, size - 12f), rng.Range(12f, size - 12f));
                if (!placer.Clear(p, 3.5f) || !Spaced(p, 12f, 2f)) continue;
                if (DBase(p) < 36f || Nearest(ore, p) < 8f || Nearest(expansions, p) < 15f || !ClearOfScenery(p, 3f)) continue;
                if (H(p) < HeightfieldGenerator.WATER + 1.2f || Nrm(p).y < 0.9f) continue;
                var w = W(p);
                // A lone tree stands in the open: nothing that closes ground within a
                // few metres of its footprint, so it never narrows a passage.
                if (w.x > 0.5f && lone < wantLone)
                {
                    float r = rng.F01();
                    byte kind = r < 0.4f ? Broad : r < 0.7f ? Tall : Birch;
                    float scale = rng.Range(0.78f, 1.22f);
                    if (!ground.Open(p, BlockHalf(kind, scale) + 3f)) continue;
                    Add(p, kind, true, scale);
                    lone++;
                }
                else if (w.y + w.w > 0.7f && dead < wantDead)
                {
                    float scale = rng.Range(0.78f, 1.22f);
                    if (!ground.Open(p, BlockHalf(Dead, scale) + 3f)) continue;
                    Add(p, Dead, true, scale);
                    dead++;
                }
            }

            // Conifers and snags on the heights: ground no unit can reach, so they
            // block nothing and simply make the high country wooded.
            int high = 0, wantHigh = on.Count(150), highTries = on.Count(5000);
            for (int tries = 0; tries < highTries && high < wantHigh; tries++)
            {
                var p = new Vector2(rng.Range(5f, size - 5f), rng.Range(5f, size - 5f));
                if (!Unreachable(p, 2.5f) || Nrm(p).y < 0.82f || H(p) < HeightfieldGenerator.WATER + 1.5f) continue;
                if (!ClearOfScenery(p, 2f) || !Spaced(p, 3.4f, 1.6f)) continue;
                // Clustered, not sprinkled: most tries only land near a tree already there.
                if (high > 8 && rng.F01() < 0.8f && Nearest(highTrees, p) > 7f) continue;
                Add(p, rng.F01() < 0.85f ? Pine : Dead, false);
                highTrees.Add(p);
                high++;
            }

            // Bushes in the green, thickest round the groves. They block nothing:
            // units push through them, and a Mauler flattens them.
            int bushes = 0, wantBushes = on.Count(320), bushTries = on.Count(9000);
            for (int tries = 0; tries < bushTries && bushes < wantBushes; tries++)
            {
                var p = new Vector2(rng.Range(6f, size - 6f), rng.Range(6f, size - 6f));
                if (DBase(p) < 22f || Nearest(ore, p) < 5f || !ClearOfScenery(p, 1.5f)) continue;
                if (H(p) < HeightfieldGenerator.WATER + 0.9f || Nrm(p).y < 0.85f) continue;
                float nearGrove = Nearest(groves, p);
                if (W(p).x < (nearGrove < 16f ? 0.15f : 0.55f)) continue;
                if (nearGrove > 16f && rng.F01() < 0.55f) continue;
                if (!Spaced(p, 2.4f, 2.6f)) continue;
                Add(p, Bush, false);
                bushes++;
            }

            // Undergrowth and the shore, from a stream of their own so the trees and
            // bushes above land where they did before these existed. None of it
            // blocks anything; all of it burns.
            var rng2 = new Rng(seed ^ 0xF10Au);
            int ferns = 0, wantFerns = on.Count(200), fernTries = on.Count(6000);
            for (int tries = 0; tries < fernTries && ferns < wantFerns && groves.Count > 0; tries++)
            {
                var c = groves[(int)(rng2.Next() % (uint)groves.Count)];
                float a = rng2.Range(0f, TAU), r = rng2.Range(2f, 15f);
                var p = c + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * r;
                if (p.x < 6f || p.y < 6f || p.x > size - 6f || p.y > size - 6f) continue;
                if (DBase(p) < 26f || Nearest(ore, p) < 5f || !ClearOfScenery(p, 1.5f)) continue;
                if (H(p) < HeightfieldGenerator.WATER + 0.9f || Nrm(p).y < 0.86f || W(p).x < 0.2f) continue;
                if (!Spaced(p, 1.6f, 1.1f)) continue;
                Add(p, Fern, false);
                ferns++;
            }
            // Reed beds: clumps along the waterline, in the shallows and on the wet
            // sand just above it.
            int reeds = 0, wantReeds = on.Count(150), reedTries = on.Count(20000);
            for (int tries = 0; tries < reedTries && reeds < wantReeds; tries++)
            {
                var p = new Vector2(rng2.Range(6f, size - 6f), rng2.Range(6f, size - 6f));
                float h = H(p);
                if (h < HeightfieldGenerator.WATER - 0.35f || h > HeightfieldGenerator.WATER + 0.5f || Nrm(p).y < 0.9f) continue;
                if (DBase(p) < 26f || Nearest(ore, p) < 5f || !ClearOfScenery(p, 1.5f)) continue;
                if (!Spaced(p, 1.4f, 1.0f)) continue;
                int n = 3 + (int)(rng2.Next() % 5u);
                for (int k = 0; k < n && reeds < wantReeds; k++)
                {
                    var q = p + new Vector2(rng2.Range(-2.2f, 2.2f), rng2.Range(-2.2f, 2.2f));
                    float hq = H(q);
                    if (hq < HeightfieldGenerator.WATER - 0.35f || hq > HeightfieldGenerator.WATER + 0.6f || !Spaced(q, 1.4f, 0.8f)) continue;
                    Add(q, Reeds, false);
                    reeds++;
                }
            }
            // Flowering shrubs in drifts across the meadows.
            int blossom = 0, wantBlossom = on.Count(70), blossomTries = on.Count(8000);
            for (int tries = 0; tries < blossomTries && blossom < wantBlossom; tries++)
            {
                var p = new Vector2(rng2.Range(10f, size - 10f), rng2.Range(10f, size - 10f));
                if (DBase(p) < 30f || Nearest(ore, p) < 6f || !ClearOfScenery(p, 2f)) continue;
                if (H(p) < HeightfieldGenerator.WATER + 1.2f || Nrm(p).y < 0.88f || W(p).x < 0.55f) continue;
                if (!Spaced(p, 2.4f, 2.2f)) continue;
                // A drift: a few more round the first.
                Add(p, Blossom, false);
                blossom++;
                for (int k = 0; k < 3 && blossom < wantBlossom; k++)
                {
                    var q = p + new Vector2(rng2.Range(-4f, 4f), rng2.Range(-4f, 4f));
                    if (W(q).x < 0.45f || Nrm(q).y < 0.88f || !Spaced(q, 2.4f, 2.0f) || !ClearOfScenery(q, 2f)) continue;
                    Add(q, Blossom, false);
                    blossom++;
                }
            }

            // The Rubble under every tree that closes ground: only a Mauler's path
            // crosses it (and knocks the tree down on the way).
            for (int i = 0; i < plants.Count; i++)
            {
                if (blockHalf[i] <= 0f) continue;
                var pl = plants[i];
                var v = go.AddComponent<NavMeshModifierVolume>();
                v.area = RubbleArea;
                v.center = new Vector3(pl.pos.x, pl.pos.y + 1.5f, pl.pos.z) - go.transform.position;
                v.size = new Vector3(blockHalf[i] * 2f, 6f, blockHalf[i] * 2f);
                pl.volume = (short)volumes.Count;
                plants[i] = pl;
                volumes.Add(v);
            }

            veg.plants = plants.ToArray();
            veg.volumes = volumes.ToArray();
            veg.PlantsReplaced();
            result.plants = plants.Count;
            result.blockingPlants = volumes.Count;
            if (!go.activeSelf) go.SetActive(true);
        }

        /// <summary>Each base's home ore: two short seams side by side, four outcrops and three, 10-24 m
        /// off to one side of the base, the side and bend drawn per map (the old ring's shape, not its
        /// twinning, is what went). Laid out once from base A and turned round the map centre to every
        /// other place (two bases: mirrored through it): quenchstone lies in facing pairs, and every
        /// outcrop has its twin (lore section 5). The terrain is not turned with it, so a layout is kept
        /// only if at every place each outcrop stands within 2.5 m of where it was drawn and a Digger
        /// reaches it; else it is drawn again (the last try stands).</summary>
        static void PlaceHomeSeams(MapLayout on, OrePlan plan, bool[] reach, Rng rng, Result result)
        {
            Vector2 first = on.places[0], away = Norm(first - on.Centre);
            result.homeForced = false;
            var offsets = new List<Vector2>();
            var spots = new List<Vector2>();
            const int Tries = 40;
            for (int attempt = 0; attempt < Tries; attempt++)
            {
                float ang = Mathf.Atan2(away.y, away.x) + rng.Range(-1.0f, 1.0f);
                var radial = new Vector2(Mathf.Cos(ang), Mathf.Sin(ang));
                float dist = rng.Range(15f, 17.5f);
                float runAng = ang + Mathf.PI * 0.5f + rng.Range(-0.35f, 0.35f);
                var run = new Vector2(Mathf.Cos(runAng), Mathf.Sin(runAng));
                var side = new Vector2(-run.y, run.x);
                if (Vector2.Dot(side, radial) < 0f) side = -side;
                // One bend for both, so the pair stays about 7 m apart: a lane of 3-4 m between the
                // carves. Uneven steps and a wander so the seams read as rock, not as a ruled line.
                float bend = rng.Range(-1.1f, 1.1f);
                offsets.Clear();
                foreach (int s in new[] { 0, 1 })
                {
                    int n = s == 0 ? 4 : 3;
                    var c = radial * dist + side * (s == 0 ? -3.5f : 3.5f) + run * rng.Range(-1.5f, 1.5f);
                    SeamRun(rng, first + c, run, side, n, bend, 0.35f, offsets);
                }
                int mark = plan.placer.Mark;
                bool ok = RingSpots(on, on.ring, plan, reach, offsets, spots);
                if (ok) break;
                if (attempt == Tries - 1) { result.homeForced = true; break; }
                plan.placer.Rollback(mark);
            }
            foreach (var p in spots) LayOre(plan, p, rng);
            result.homeOre = spots.Count;
        }

        /// <summary>How near reached ground an outcrop must stand (Blockage.Reached). The 3 m a Digger reaches let one
        /// stand at a slope's foot below a terrace, and the NavMesh's nearest ground to it was then an island: 8 of 200
        /// maps had an outcrop no base reached (BugTrials.MapSweep).</summary>
        const float OreSlack = 1.6f;

        /// <summary>n outcrops along a seam through c: steps of 2.7-3.7 m along `run` (not under 2.7, or
        /// two outcrops' crystals run into each other), bowed by `bend` over the run and wandering up to
        /// `wander` m to the side.</summary>
        static void SeamRun(Rng rng, Vector2 c, Vector2 run, Vector2 side, int n, float bend, float wander, List<Vector2> into)
        {
            int first = into.Count;
            float along = 0f;
            for (int i = 0; i < n; i++)
            {
                if (i > 0) along += rng.Range(2.7f, 3.7f);
                into.Add(new Vector2(along, rng.Range(-wander, wander)));
            }
            float mid = along * 0.5f, half = Mathf.Max(mid, 1f);
            for (int i = first; i < into.Count; i++)
            {
                float t = (into[i].x - mid) / half;   // -1..1 along the seam
                into[i] = c + run * (into[i].x - mid) + side * (into[i].y + bend * t * t);
            }
        }

        /// <summary>Puts each drawn spot, turned `copies` times round the map centre (the layout's ring, or 2: itself
        /// and its twin), on walkable ground (taking them in the placer), all of one turn before the next; true
        /// when every one of them stands within 2.5 m of where it was drawn and a Digger reaches it from a base.</summary>
        static bool RingSpots(MapLayout on, int copies, OrePlan plan, bool[] reach, List<Vector2> drawn, List<Vector2> spots)
        {
            spots.Clear();
            bool ok = true;
            for (int turn = 0; turn < copies; turn++)
                foreach (var d in drawn)
                {
                    var want = Turned(on, copies, d, turn);
                    var p = plan.placer.NearestWalkable(want);
                    ok &= (p - want).sqrMagnitude < 2.5f * 2.5f && plan.ground.Reached(reach, p, OreSlack);
                    spots.Add(p);
                    plan.placer.Take(p, 2.2f);
                }
            return ok;
        }

        /// <summary>A whole ring's turns, or a plain pair's: the point and its twin.</summary>
        static Vector2 Turned(MapLayout on, int copies, Vector2 p, int turn) =>
            copies == on.ring ? on.Turn(p, turn) : turn == 0 ? p : on.Twin(p);

        /// <summary>The rest of the ore, sprinkled over the map in deposits of one to four outcrops
        /// along a short seam, each turned round the map centre by the layout's ring (two bases: each with
        /// its twin; lore section 5: the seams lie in facing pairs; the user's call, 2026-11-25): the
        /// layout's big rings of three or four first, then mostly ones and twos. Where the ground does not
        /// take enough whole rings, plain twins make up the rest. In all as many as the old ring and mirrored
        /// expansions held, but most of it out on the map, so Diggers go out for it (the user's call,
        /// 2026-11-25).</summary>
        static void PlaceScatteredOre(MapLayout on, OrePlan plan, bool[] reach, Rng rng, Result result)
        {
            plan.sites = new List<Vector2>();
            var deposits = new List<Vector2>();
            result.scatteredOre = 0;
            ScatterRings(on, on.ring, on.bigRings, 4000, plan, reach, rng, deposits, result);
            result.scatteredRings = result.scatteredOre;
            // The Foundry sites the rings did not give come first among the pairs.
            int missing = Mathf.Max(0, on.ring * on.bigRings - plan.sites.Count);
            if (on.ring > 2 && result.scatteredOre < on.scattered) ScatterRings(on, 2, (missing + 1) / 2, 3000, plan, reach, rng, deposits, result);
            result.oreSites = plan.sites.Count;
        }

        /// <summary>Deposits in rings of `copies`: at least 36 m from every place, 14 m from any other and 16 m from
        /// their own copies. A ring is kept only if a Digger reaches every outcrop of it from a base, each within
        /// 2.5 m of where it was drawn (the terrain is not turned with it).</summary>
        static void ScatterRings(MapLayout on, int copies, int big, int most, OrePlan plan, bool[] reach, Rng rng, List<Vector2> deposits, Result result)
        {
            var drawn = new List<Vector2>();
            var spots = new List<Vector2>();
            var at = new Vector2[copies];
            float size = on.size;
            for (int tries = 0, rings = 0; tries < most && result.scatteredOre + copies <= on.scattered; tries++)
            {
                var p = new Vector2(rng.Range(22f, size - 22f), rng.Range(22f, size - 22f));
                // 14 m apart, 10 once the map has proved crowded (2 of 200 came 2-6 outcrops short at 14).
                float apart = tries < most * 5 / 8 ? 14f : 10f;
                bool bad = false;
                for (int i = 0; i < copies && !bad; i++)
                {
                    var q = at[i] = Turned(on, copies, p, i);
                    bad = q.x < 22f || q.y < 22f || q.x > size - 22f || q.y > size - 22f || on.Nearest(q) < 36f || (i > 0 && (p - q).magnitude < 16f);
                    for (int d = 0; d < deposits.Count && !bad; d++) bad = (deposits[d] - q).sqrMagnitude < apart * apart;
                }
                for (int i = 0; i < copies && !bad; i++) bad = !plan.placer.Clear(at[i], 3.5f);
                for (int i = 0; i < copies && !bad; i++) bad = !plan.ground.Reached(reach, at[i], OreSlack);
                if (bad) continue;
                float roll = rng.F01();
                // A ring of four or six big deposits may find no ground: from half the tries on smaller ones are laid.
                int k = rings < big && (copies == 2 || tries < most / 2) ? (roll < 0.5f ? 3 : 4) : (roll < 0.35f ? 1 : roll < 0.8f ? 2 : 3);
                k = Mathf.Min(k, (on.scattered - result.scatteredOre) / copies);
                float a = rng.Range(0f, TAU);
                var run = new Vector2(Mathf.Cos(a), Mathf.Sin(a));
                var side = new Vector2(-run.y, run.x);
                drawn.Clear();
                SeamRun(rng, p, run, side, k, rng.Range(-1.0f, 1.0f), 0.55f, drawn);
                int mark = plan.placer.Mark;
                if (!RingSpots(on, copies, plan, reach, drawn, spots)) { plan.placer.Rollback(mark); continue; }
                foreach (var q in at) plan.placer.Take(q, k >= 3 ? 4f : 2.5f);
                foreach (var o in spots) LayOre(plan, o, rng);
                deposits.AddRange(at);
                result.scatteredOre += copies * k;
                rings++;
                if (k >= 3) plan.sites.AddRange(at);
            }
        }

        /// <summary>How far on foot a base's ore is counted for the fair draw.</summary>
        const float FairWalk = 110f;

        /// <summary>The poorest base's outcrops within FairWalk on foot against the richest's: ways over the 1 m
        /// grid of walkable terrain (no rocks or trees yet), eight ways, no corner cut.</summary>
        static float OreShare(MapLayout on, bool[] walk, List<OreSpot> ore)
        {
            int n = (int)on.size;
            var dist = new float[n * n];
            int least = int.MaxValue, best = 0;
            for (int b = 0; b < on.starts; b++)
            {
                for (int i = 0; i < dist.Length; i++) dist[i] = float.MaxValue;
                var open = new MinHeap();
                int from = (int)on.places[b].y * n + (int)on.places[b].x;
                dist[from] = 0f;
                open.Push(0f, from);
                while (open.Count > 0)
                {
                    open.Pop(out float d, out int cur);
                    if (d > dist[cur]) continue;
                    int x = cur % n, z = cur / n;
                    for (int i = 0; i < 8; i++)
                    {
                        int nx = x + Dx8[i], nz = z + Dz8[i];
                        if (nx < 0 || nz < 0 || nx >= n || nz >= n || !walk[nz * n + nx]) continue;
                        if (i >= 4 && (!walk[z * n + nx] || !walk[nz * n + x])) continue;
                        float to = d + (i < 4 ? 1f : 1.41421f);
                        if (to >= FairWalk || to >= dist[nz * n + nx]) continue;
                        dist[nz * n + nx] = to;
                        open.Push(to, nz * n + nx);
                    }
                }
                int have = 0;
                foreach (var o in ore)
                {
                    // An outcrop may stand on a cell no centre fits: the ground round it counts.
                    bool near = false;
                    for (int dz = -2; dz <= 2 && !near; dz++)
                        for (int dx = -2; dx <= 2 && !near; dx++)
                        {
                            int x = (int)o.at.x + dx, z = (int)o.at.y + dz;
                            near = x >= 0 && z >= 0 && x < n && z < n && dist[z * n + x] < FairWalk;
                        }
                    if (near) have++;
                }
                least = Mathf.Min(least, have);
                best = Mathf.Max(best, have);
            }
            return best > 0 ? least / (float)best : 0f;
        }

        /// <summary>One outcrop into the plan, its turn and size drawn with it.</summary>
        static void LayOre(OrePlan plan, Vector2 p, Rng rng)
        {
            float yaw = rng.Range(0f, 360f);
            // Each outcrop its own size, so forty of one model do not read as copies. Kept within 8% over: the carve
            // scales with it, and a soldier's place behind one (GameWorld.FindCoverSpot) is 2.2 m out.
            plan.spots.Add(new OreSpot { at = p, yaw = yaw, scale = rng.Range(0.88f, 1.08f) });
        }

        static void SpawnOre(MapKit kit, OreSpot spot, Transform parent, Func<Vector2, Vector3> ground)
        {
            var o = Instantiate(kit.orePrefab, parent);
            o.name = "Ore";
            o.transform.position = ground(spot.at);
            o.transform.rotation = Quaternion.Euler(0f, spot.yaw, 0f);
            o.transform.localScale = Vector3.one * spot.scale;
            // Ore depletes at runtime, so it cuts its own hole in the NavMesh
            // instead of being baked into it.
            Get<NavMeshModifier>(o).ignoreFromBuild = true;
        }
    }
}
