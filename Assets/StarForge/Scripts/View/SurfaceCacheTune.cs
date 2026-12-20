// SurfaceCacheTune.cs — Unity 6.7's Surface Cache GI for one run of the player (backlog 71, a trial).
//
//   -sfscgi [low|medium|high|ultra][,intensity][,key=value...]
//       the main camera draws with the renderer that carries the Surface Cache GI feature, under a global volume with
//       its override at that preset (medium if none; intensity 0-4, 1 if none). Keys:
//       bounce=F       every point and spot light's bounceIntensity (what the cache takes of it; Unity's default 1)
//       units=none|static|all   which units' renderers enter the cache (default static: buildings and ore). Each
//                      unit draws with its own material copy, written on every hit, build step and ore load; with a
//                      Meta pass the cache bakes a copy again (a 256 x 256 texture) at every such write
//       terrain=0|1    whether the terrain enters the cache (default 1). Its heights change at every crater, and a
//                      player rebuilds the terrain's whole cache instance at once on each change
//       ground=r;g;b   the terrain's albedo in the cache (linear; Hidden/StarForge/TerrainBase's Meta pass)
//       pair           with -sfgallery: after each numbered shot, the same frame again with time stopped, once with
//                      the bounce and once without (<shot>_on.png, <shot>_off.png), to measure what it adds
//
// Only a player built by EditorTools.SurfaceCacheTrial.BuildArms has such a renderer (it lists a copy of SF_Renderer_Neo
// with the feature, sets Default Mesh Buffer Target to Raw and static batching off for that build alone, then puts all
// three back): in any other build the flag logs that and does nothing. Nothing runs without the flag, nothing is saved.
// The SF shaders read the cache only where they opt in (SF_Unit, SF_Terrain under _SF_SCGI x _SF_Night).
// What leaves the cache does so by rendering-layer bit 1 (OutBit), which the volume's light-transport mask leaves out;
// the tactical view's bits (24-31) are kept apart from it.
using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using Unity.Scripting.LifecycleManagement;
using StarForge.World;

namespace StarForge.View
{
    [NoAutoStaticsCleanup]   // Apply resets every field itself at the first scene load of a run
    public static class SurfaceCacheTune
    {
        public const uint OutBit = 1u << 1;
        static readonly int SFSCGI = Shader.PropertyToID("_SF_SCGI");
        static readonly int Ground = Shader.PropertyToID("_SF_SCGIGround");
        static int rendererIndex = -1;

        public enum Units { None, Static, All }
        internal static float bounce = -1f;
        internal static Units units = Units.Static;
        internal static bool terrainIn = true;
        internal static bool pair;
        internal static string galleryDir;

        static string Arg(string flag, out bool present)
        {
            var args = Environment.GetCommandLineArgs();
            int at = Array.IndexOf(args, flag);
            present = at >= 0;
            return present && at + 1 < args.Length && !args[at + 1].StartsWith("-", StringComparison.Ordinal) ? args[at + 1] : null;
        }

        /// <summary>Index of the first renderer in the pipeline's list with an active Surface Cache GI feature, or -1.</summary>
        public static int FindRenderer()
        {
            var asset = GraphicsSettings.currentRenderPipeline as UniversalRenderPipelineAsset;
            if (asset == null) return -1;
            var list = asset.rendererDataList;
            for (int i = 0; i < list.Length; i++)
                if (list[i] is UniversalRendererData rd)
                    foreach (var f in rd.rendererFeatures)
                        if (f is SurfaceCacheGIRendererFeature && f.isActive) return i;
            return -1;
        }

        static void Reset()
        {
            bounce = -1f; units = Units.Static; terrainIn = true; pair = false; galleryDir = null;
        }

        static bool Bad(string arg, string why)
        {
            Debug.LogWarning($"[StarForge] -sfscgi {arg}: {why}; want low|medium|high|ultra[,intensity][,bounce=F][,units=none|static|all][,terrain=0|1][,ground=r;g;b][,pair]; ignored");
            Reset();
            return false;
        }

        static bool Parse(string arg, ref SurfaceCacheGIVolumeOverride.PresetQuality quality, ref float intensity, ref Vector4 ground)
        {
            if (arg == null) return true;
            var parts = arg.Split(',');
            if (!Enum.TryParse(parts[0], true, out quality) || quality == SurfaceCacheGIVolumeOverride.PresetQuality.Custom)
                return Bad(arg, "unknown preset");
            var inv = CultureInfo.InvariantCulture;
            for (int i = 1; i < parts.Length; i++)
            {
                string p = parts[i];
                int eq = p.IndexOf('=');
                string key = eq < 0 ? p : p.Substring(0, eq), val = eq < 0 ? null : p.Substring(eq + 1);
                if (i == 1 && eq < 0 && float.TryParse(p, NumberStyles.Float, inv, out float k))
                    intensity = Mathf.Clamp(k, 0f, 4f);
                else if (key == "bounce" && float.TryParse(val, NumberStyles.Float, inv, out float b))
                    bounce = Mathf.Max(0f, b);
                else if (key == "units" && Enum.TryParse(val, true, out Units u))
                    units = u;
                else if (key == "terrain" && (val == "0" || val == "1"))
                    terrainIn = val == "1";
                else if (key == "ground" && val != null && val.Split(';') is { Length: 3 } g &&
                         float.TryParse(g[0], NumberStyles.Float, inv, out float r) &&
                         float.TryParse(g[1], NumberStyles.Float, inv, out float gg) &&
                         float.TryParse(g[2], NumberStyles.Float, inv, out float bb))
                    ground = new Vector4(r, gg, bb, 1f);
                else if (key == "pair" && eq < 0)
                    pair = true;
                else
                    return Bad(arg, $"'{p}' not understood");
            }
            return true;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Apply()
        {
            rendererIndex = -1;
            Reset();
            Shader.SetGlobalFloat(SFSCGI, 0f);   // statics and globals outlive an Editor play session
            Shader.SetGlobalVector(Ground, Vector4.zero);
            string arg = Arg("-sfscgi", out bool present);
            if (!present || Application.isEditor) return;

            var quality = SurfaceCacheGIVolumeOverride.PresetQuality.Medium;
            float intensity = 1f;
            var ground = Vector4.zero;
            if (!Parse(arg, ref quality, ref intensity, ref ground)) return;

            rendererIndex = FindRenderer();
            if (rendererIndex < 0)
            {
                Debug.LogWarning("[StarForge] -sfscgi: this build has no renderer with Surface Cache GI (only SurfaceCacheTrial.BuildArms makes one); ignored");
                Reset();
                return;
            }

            var profile = ScriptableObject.CreateInstance<VolumeProfile>();
            var ov = profile.Add<SurfaceCacheGIVolumeOverride>(false);
            ov.ApplyPreset(quality);          // sets the preset's values and their override flags
            ov.enabled.Override(true);
            ov.intensity.Override(intensity);
            ov.lightTransportRenderingLayerMask.Override((RenderingLayerMask)(~OutBit));
            var go = new GameObject("SurfaceCacheTune");
            UnityEngine.Object.DontDestroyOnLoad(go);
            var vol = go.AddComponent<Volume>();
            vol.isGlobal = true;
            vol.priority = 4f;                // under GradeTune's 5 and the night's 10; neither carries this override
            vol.sharedProfile = profile;
            go.AddComponent<SurfaceCacheTuneRunner>();

            if (pair) galleryDir = Arg("-sfgallery", out _);
            Shader.SetGlobalFloat(SFSCGI, 1f);
            Shader.SetGlobalVector(Ground, ground);
            SceneManager.sceneLoaded += (s, m) => UseRenderer();
            UseRenderer();
            var inv = CultureInfo.InvariantCulture;
            Debug.Log($"[StarForge] -sfscgi {quality}, intensity {intensity.ToString("0.##", inv)}, " +
                      $"bounce {(bounce < 0f ? "as set" : bounce.ToString("0.##", inv))}, units {units}, terrain {terrainIn}, " +
                      $"ground {(ground.w > 0f ? ground.ToString() : "default")}, pair {(galleryDir ?? (pair ? "no -sfgallery" : "off"))}: " +
                      $"renderer {rendererIndex}, {SystemInfo.graphicsDeviceType}, compute {SystemInfo.supportsComputeShaders}, " +
                      $"ray tracing {SystemInfo.supportsRayTracing}, ray tracing shaders {SystemInfo.supportsRayTracingShaders}, " +
                      $"inline ray tracing {SystemInfo.supportsInlineRayTracing}");
        }

        static void UseRenderer()
        {
            if (rendererIndex < 0) return;
            var cam = Camera.main;
            if (cam == null) { Debug.LogWarning("[StarForge] -sfscgi: no main camera in this scene"); return; }
            cam.GetUniversalAdditionalCameraData().SetRenderer(rendererIndex);
        }

        internal static void SetBounce(bool on) => Shader.SetGlobalFloat(SFSCGI, on ? 1f : 0f);
    }

    /// <summary>The trial's sweep (every 2 s: lights' bounce, which renderers the cache takes) and the gallery pairs.
    /// A trial: the sweep's FindObjectsByType arrays are garbage, two every 2 s.</summary>
    public sealed class SurfaceCacheTuneRunner : MonoBehaviour
    {
        static readonly int EmissionColor = Shader.PropertyToID("_EmissionColor");
        readonly List<Renderer> rs = new();
        readonly HashSet<Material> flagged = new();
        float next;
        bool terrainLogged;
        int pairs;

        void OnEnable() => Application.logMessageReceived += OnLog;
        void OnDisable() => Application.logMessageReceived -= OnLog;

        void Update()
        {
            if (Time.unscaledTime < next) return;
            next = Time.unscaledTime + 2f;

            if (SurfaceCacheTune.bounce >= 0f)
                foreach (var l in FindObjectsByType<Light>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                    if ((l.type == LightType.Point || l.type == LightType.Spot) && l.bounceIntensity != SurfaceCacheTune.bounce)
                        l.bounceIntensity = SurfaceCacheTune.bounce;

            foreach (var t in Terrain.activeTerrains)
            {
                uint mask = t.renderingLayerMask;
                uint want = SurfaceCacheTune.terrainIn ? mask & ~SurfaceCacheTune.OutBit : mask | SurfaceCacheTune.OutBit;
                if (mask != want) t.renderingLayerMask = want;
                if (!terrainLogged)
                {
                    terrainLogged = true;
                    var bm = t.splatBaseMaterial;
                    Debug.Log($"[StarForge] -sfscgi terrain {t.name}: base material {(bm == null ? "none" : bm.shader.name)}, " +
                              $"Meta pass {(bm != null && bm.FindPass("Meta") >= 0)}, in the cache {SurfaceCacheTune.terrainIn}");
                }
            }

            foreach (var v in FindObjectsByType<UnitView>(FindObjectsSortMode.None))
            {
                var u = v.Unit;
                if (u == null) continue;
                bool inCache = SurfaceCacheTune.units switch
                {
                    SurfaceCacheTune.Units.All => true,
                    SurfaceCacheTune.Units.Static => u.def.building || u.Type == Sim.UnitType.Ore,
                    _ => false,
                };
                v.GetComponentsInChildren(true, rs);
                foreach (var r in rs)
                {
                    uint mask = r.renderingLayerMask;
                    uint want = inCache ? mask & ~SurfaceCacheTune.OutBit : mask | SurfaceCacheTune.OutBit;
                    if (mask != want) r.renderingLayerMask = want;
                    if (!inCache) continue;
                    // The cache takes a material's emission only when it is marked real-time emissive (crystal, ore glass).
                    foreach (var m in r.sharedMaterials)
                    {
                        if (m == null || flagged.Contains(m) || !m.HasColor(EmissionColor)) continue;
                        flagged.Add(m);
                        var e = m.GetColor(EmissionColor);
                        if (Mathf.Max(e.r, Mathf.Max(e.g, e.b)) > 0.01f) m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
                    }
                }
            }
        }

        void OnLog(string message, string stack, LogType type)
        {
            // BenchmarkRunner.Shot logs "[Gallery] <name>: ..." in the frame its own capture ends.
            if (SurfaceCacheTune.galleryDir == null || !message.StartsWith("[Gallery] ", StringComparison.Ordinal)) return;
            int colon = message.IndexOf(':');
            if (colon < 11 || !char.IsDigit(message[10])) return;
            StartCoroutine(Pair(message.Substring(10, colon - 10)));
        }

        IEnumerator Pair(string shot)
        {
            yield return null;
            float ts = Time.timeScale;
            Time.timeScale = 0f;
            yield return null;
            ScreenCapture.CaptureScreenshot(Path.Combine(SurfaceCacheTune.galleryDir, shot + "_on.png"));
            yield return null;
            SurfaceCacheTune.SetBounce(false);
            ScreenCapture.CaptureScreenshot(Path.Combine(SurfaceCacheTune.galleryDir, shot + "_off.png"));
            yield return null;
            SurfaceCacheTune.SetBounce(true);
            if (Time.timeScale == 0f) Time.timeScale = ts;
            pairs++;
            Debug.Log($"[StarForge] -sfscgi pair {pairs}: {shot}");
        }
    }
}
