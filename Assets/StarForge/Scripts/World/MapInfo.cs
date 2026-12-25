// MapInfo.cs — what the game needs to know about the authored map scene.
using UnityEngine;
using Unity.Scripting.LifecycleManagement;

namespace StarForge.World
{
    [NoAutoStaticsCleanup]
    public sealed class MapInfo : MonoBehaviour
    {
        public Terrain terrain;
        [Tooltip("One for each side that starts on this map: 0 is the player.")]
        public Transform[] startLocations = new Transform[2];

        [Header("Built by MapGenerator")]
        public MeshFilter water;
        public GameObject deepWater;
        [Tooltip("The land beyond the rim; outside this object, so the NavMesh bake leaves it out.")]
        public MeshFilter backdrop;
        public Transform oreRoot, boulderRoot, sceneryRoot;
        public Vegetation vegetation;
        public float mapSize = 256f;
        public float waterLevel = 2.4f;
        public uint seed;

        /// <summary>Where this map's places are, bases and free ones. Set by MapGenerator; the scene's saved map is a Pair.</summary>
        public MapLayout Layout { get => layout ?? MapLayout.Pair; set => layout = value; }
        [System.NonSerialized] MapLayout layout;

        /// <summary>How far the nearest base (or free base ground) is.</summary>
        public float BaseDistance(Vector2 p) => Layout.Nearest(p);

        public static MapInfo Instance { get; private set; }

        void Awake() => Instance = this;

        /// <summary>Where a side starts. On a map of fewer bases than sides (trials on the 1 v 1 field) they share them in turn.</summary>
        public Vector2 StartPos(int team)
        {
            var at = startLocations[team < startLocations.Length ? team : team % startLocations.Length].position;
            return new Vector2(at.x, at.z);
        }

        public float HeightAt(Vector2 p) =>
            terrain.SampleHeight(new Vector3(p.x, 0f, p.y)) + TerrainTransform.position.y;

        // Heights are asked for thousands of times a frame, so the terrain's Transform
        // is kept rather than fetched from the engine on every call.
        [System.NonSerialized] Terrain transformOf;
        [System.NonSerialized] Transform terrainTransform;

        Transform TerrainTransform
        {
            get
            {
                if (!ReferenceEquals(transformOf, terrain)) { transformOf = terrain; terrainTransform = terrain.transform; }
                return terrainTransform;
            }
        }

        public Vector3 Ground(Vector2 p) => new Vector3(p.x, HeightAt(p), p.y);

        /// <summary>How deep the water stands over the ground here; negative on dry land.</summary>
        public float WaterDepth(Vector2 p) => waterLevel - HeightAt(p);

        public Vector3 NormalAt(Vector2 p)
        {
            var td = terrain.terrainData;
            return td.GetInterpolatedNormal(p.x / td.size.x, p.y / td.size.z);
        }

        public bool InBounds(Vector2 p, float margin = 0f) =>
            p.x >= margin && p.y >= margin && p.x <= mapSize - margin && p.y <= mapSize - margin;
    }
}
