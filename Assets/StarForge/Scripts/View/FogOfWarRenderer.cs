// FogOfWarRenderer.cs — uploads the player's visibility grid for the full-screen
// fog pass. The simulation grid is 64x64 (on the 1 v 1 field) and flips in discrete steps on its own
// timer, so each texel is eased toward its target rather than copied (a straight
// copy pops open four metres at a time) and upsampled to twice that for softer edges.
//
// The upsampled targets change only when a cell of the grid does (a few times a
// second at most), so they are kept, and worked out again only for the texels
// round a cell that changed: resampling all 128x128 of them twice a frame cost
// thirty times what the easing does. The easing still runs every frame, and the
// texture goes up only when a byte of it changed.
using Unity.Scripting.LifecycleManagement;
using UnityEngine;
using StarForge.World;

namespace StarForge.View
{
    // Statics reset at every play entry and exit (domain reload off).
    [AutoStaticsCleanup]
    public sealed partial class FogOfWarRenderer : MonoBehaviour
    {
        public GameWorld world;
        public int team;
        public bool fogEnabled = true;

        [System.NonSerialized] int N, R;   // cells a side of the grid (GameWorld.VIS), texels a side: two a cell
        Texture2D tex;
        float[] seen, known;
        Color32[] pixels;
        bool uploaded;

        // The grid the targets were worked out from, and the targets: the grid
        // bilinearly upsampled to R x R.
        [System.NonSerialized] byte[] visAt, exploredAt;
        [System.NonSerialized] int[] changedCells;
        [System.NonSerialized] float[] seenTarget, knownTarget;
        [System.NonSerialized] bool targetsValid;
        [System.NonSerialized] int targetsTeam, targetsVersion;
        [System.NonSerialized] GameWorld targetsWorld;

        // Where a texel samples the grid along either axis: the two cells and the
        // weight between them. And the other way round: the texels, lo..hi, that
        // read a cell, so a changed cell resamples only those.
        [System.NonSerialized] int[] tap0, tap1, texLo, texHi;
        [System.NonSerialized] float[] tapW;

        // A death the player saw keeps its ground in sight a while (presentation only): a Mech that dies alone
        // takes its own sight with it, and its throes, core and fire were drawn under the fog's cooled memory.
        // Only the ground's darkening is lifted, never a unit (enemies hide by their own visibility), and only
        // over ground the side has explored.
        struct GlareSpot { public Vector2 at; public float radius, strength, born, full, until; }
        static readonly GlareSpot[] glares = new GlareSpot[4];
        static int glareCount;
        /// <summary>Hold the fog off the ground within <paramref name="radius"/> of <paramref name="at"/> until
        /// <paramref name="full"/> (match clock, Time.time), fading out by <paramref name="until"/>.</summary>
        public static void Glare(Vector3 at, float radius, float full, float until, float strength = 1f)
        {
            if (glareCount == glares.Length) { System.Array.Copy(glares, 1, glares, 0, glares.Length - 1); glareCount--; }
            glares[glareCount++] = new GlareSpot { at = new Vector2(at.x, at.z), radius = radius, strength = strength, born = Time.time, full = full, until = until };
        }

        /// <summary>The player's -sfmechdeath probe only (Game/MechDeathProbe): draw team 0's fog in a spectated
        /// benchmark, so a death alone closes the fog as it would in a played match.</summary>
        public static bool DrawWhileSpectating;

        static readonly int FogTexId = Shader.PropertyToID("_SF_FogTex");
        static readonly int ParamsId = Shader.PropertyToID("_SF_FogParams");

        /// <summary>How much of the fog is drawn, 0..1: a walk on foot (PuppetWalk) has none. What a side sees is not touched.</summary>
        [System.NonSerialized] public float strength = 1f;

        void Awake()
        {
            if (world == null) world = FindAnyObjectByType<GameWorld>();
            N = world != null ? world.VIS : 64;   // GameWorld wakes before this
            R = N * 2;
            glareCount = 0;   // a rematch reloads the scene with the clock running on
            tex = new Texture2D(R, R, TextureFormat.RGBA32, false, true)
            {
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear,
                name = "SF_FogOfWar"
            };
            seen = new float[R * R];
            known = new float[R * R];
            pixels = new Color32[R * R];
            for (int i = 0; i < pixels.Length; i++) pixels[i] = new Color32(0, 0, 0, 255);
            visAt = new byte[N * N];
            exploredAt = new byte[N * N];
            changedCells = new int[N * N];
            seenTarget = new float[R * R];
            knownTarget = new float[R * R];
            BuildTaps();
            Shader.SetGlobalTexture(FogTexId, tex);
            Shader.SetGlobalVector(ParamsId, Vector4.zero);
        }

        void BuildTaps()
        {
            tap0 = new int[R]; tap1 = new int[R]; tapW = new float[R];
            texLo = new int[N]; texHi = new int[N];
            int n = N;
            float scale = (float)n / R;
            for (int c = 0; c < n; c++) { texLo[c] = R; texHi[c] = -1; }
            for (int t = 0; t < R; t++)
            {
                float g = (t + 0.5f) * scale - 0.5f;
                g = Mathf.Clamp(g, 0f, n - 1.001f);
                int g0 = (int)g;
                tap0[t] = g0;
                tapW[t] = g - g0;
                tap1[t] = Mathf.Min(n - 1, g0 + 1);
                texLo[g0] = Mathf.Min(texLo[g0], t); texHi[g0] = Mathf.Max(texHi[g0], t);
                texLo[tap1[t]] = Mathf.Min(texLo[tap1[t]], t); texHi[tap1[t]] = Mathf.Max(texHi[tap1[t]], t);
            }
        }

        float Sample(byte[] grid, int tx, int tz)
        {
            int x0 = tap0[tx], x1 = tap1[tx], z0 = tap0[tz], z1 = tap1[tz];
            float fx = tapW[tx], fz = tapW[tz];
            float a = grid[z0 * N + x0], b = grid[z0 * N + x1];
            float c = grid[z1 * N + x0], d = grid[z1 * N + x1];
            return Mathf.Lerp(Mathf.Lerp(a, b, fx), Mathf.Lerp(c, d, fx), fz);
        }

        void Resample(int tx0, int tx1, int tz0, int tz1)
        {
            for (int tz = tz0; tz <= tz1; tz++)
                for (int tx = tx0; tx <= tx1; tx++)
                {
                    int i = tz * R + tx;
                    seenTarget[i] = Sample(visAt, tx, tz);
                    knownTarget[i] = Sample(exploredAt, tx, tz);
                }
        }

        /// <summary>Bring the targets up to date with the grid: all of them for a new
        /// side or world, else only the texels that read a cell that changed.</summary>
        void UpdateTargets()
        {
            bool all = !targetsValid || team != targetsTeam || !ReferenceEquals(world, targetsWorld);
            // The grid is written only when the world works out what each side sees.
            if (!all && world.VisVersion == targetsVersion) return;
            targetsVersion = world.VisVersion;
            int count = 0;
            for (int z = 0; z < N; z++)
                for (int x = 0; x < N; x++)
                {
                    int i = z * N + x;
                    byte v = world.VisibleCell(team, x, z), e = world.ExploredCell(team, x, z);
                    if (v == visAt[i] && e == exploredAt[i]) continue;
                    visAt[i] = v;
                    exploredAt[i] = e;
                    changedCells[count++] = i;
                }
            // A cell is read by about 4 x 4 texels; past a sixteenth of the grid it is
            // cheaper to do them all.
            if (all || count * 16 >= R * R)
            {
                Resample(0, R - 1, 0, R - 1);
                targetsValid = true;
                targetsTeam = team;
                targetsWorld = world;
                return;
            }
            for (int n = 0; n < count; n++)
            {
                int x = changedCells[n] % N, z = changedCells[n] / N;
                Resample(texLo[x], texHi[x], texLo[z], texHi[z]);
            }
        }

        void LateUpdate()
        {
            // A spectator is not a side in the match, so there is nothing to fog.
            if (world == null || !world.running || !fogEnabled || (StarForge.Game.MatchSettings.spectate && !DrawWhileSpectating))
            {
                Shader.SetGlobalVector(ParamsId, Vector4.zero);
                return;
            }
            float k = 1f - Mathf.Exp(-Time.unscaledDeltaTime * 7f);
            UpdateTargets();
            bool changed = !uploaded;
            float now = Time.time, texel = world.MapSize / R;
            for (int gi = glareCount - 1; gi >= 0; gi--)
                if (now >= glares[gi].until || now < glares[gi].born) glares[gi] = glares[--glareCount];
            for (int i = 0; i < R * R; i++)
            {
                float target = seenTarget[i];
                int tx = i % R, tz = i / R;
                for (int gi = 0; gi < glareCount; gi++)
                {
                    ref var gl = ref glares[gi];
                    float rad = gl.radius;
                    float dx = (tx + 0.5f) * texel - gl.at.x;
                    if (dx > rad || dx < -rad) continue;   // a 22 m disc is a few hundred of the 16,384 texels
                    float dz = (tz + 0.5f) * texel - gl.at.y;
                    if (dz > rad || dz < -rad) continue;
                    float d2 = dx * dx + dz * dz;
                    if (d2 >= rad * rad) continue;
                    float fade = gl.strength * (now <= gl.full ? 1f : 1f - (now - gl.full) / Mathf.Max(0.01f, gl.until - gl.full));
                    target = Mathf.Max(target, Mathf.Min(knownTarget[i], fade * Mathf.Clamp01(1.6f * (1f - Mathf.Sqrt(d2) / rad))));
                }
                seen[i] = Mathf.Lerp(seen[i], target, k);
                known[i] = Mathf.Lerp(known[i], knownTarget[i], k);
                byte r = (byte)(seen[i] * 255f), g = (byte)(known[i] * 255f);
                if (r == pixels[i].r && g == pixels[i].g) continue;
                pixels[i] = new Color32(r, g, 0, 255);
                changed = true;
            }
            if (changed)
            {
                tex.SetPixels32(pixels);
                tex.Apply(false);
                uploaded = true;
            }
            Shader.SetGlobalVector(ParamsId, new Vector4(1f / world.MapSize, strength, Time.time, 0f));
        }

        void OnDisable() => Shader.SetGlobalVector(ParamsId, Vector4.zero);
    }
}
