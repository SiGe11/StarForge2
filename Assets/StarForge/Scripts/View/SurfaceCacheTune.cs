// SurfaceCacheTune.cs — Unity 6.7's Surface Cache GI for one run of the player (backlog 71, a trial).
//
//   -sfscgi [low|medium|high|ultra][,intensity]   the main camera draws with the renderer that carries the Surface Cache GI
//                                                 feature, under a global volume with its override at that preset (medium
//                                                 if none; intensity 0-4, 1 if none)
//
// Only a player built by EditorTools.SurfaceCacheTrial.BuildArms has such a renderer (it lists a copy of SF_Renderer_Neo
// with the feature, sets Default Mesh Buffer Target to Raw and static batching off for that build alone, then puts all
// three back): in any other build the flag logs that and does nothing. Nothing runs without the flag, nothing is saved.
// The SF shaders read the cache only where they opt in (SF_Unit, SF_Terrain under _SF_SCGI): without that the feature
// is pure cost, which is what the trial's first arm measures.
using System;
using System.Globalization;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using Unity.Scripting.LifecycleManagement;

namespace StarForge.View
{
    [NoAutoStaticsCleanup]   // Apply resets rendererIndex itself at every scene load of a run
    public static class SurfaceCacheTune
    {
        static readonly int SFSCGI = Shader.PropertyToID("_SF_SCGI");
        static int rendererIndex = -1;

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

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Apply()
        {
            rendererIndex = -1;
            Shader.SetGlobalFloat(SFSCGI, 0f);   // statics and globals outlive an Editor play session
            string arg = Arg("-sfscgi", out bool present);
            if (!present || Application.isEditor) return;

            var quality = SurfaceCacheGIVolumeOverride.PresetQuality.Medium;
            float intensity = 1f;
            if (arg != null)
            {
                var parts = arg.Split(',');
                if (!Enum.TryParse(parts[0], true, out quality) || quality == SurfaceCacheGIVolumeOverride.PresetQuality.Custom ||
                    parts.Length > 2 || parts.Length == 2 &&
                    !float.TryParse(parts[1], NumberStyles.Float, CultureInfo.InvariantCulture, out intensity))
                {
                    Debug.LogWarning($"[StarForge] -sfscgi {arg}: want low|medium|high|ultra[,intensity]; ignored");
                    return;
                }
                intensity = Mathf.Clamp(intensity, 0f, 4f);
            }

            rendererIndex = FindRenderer();
            if (rendererIndex < 0)
            {
                Debug.LogWarning("[StarForge] -sfscgi: this build has no renderer with Surface Cache GI (only SurfaceCacheTrial.BuildArms makes one); ignored");
                return;
            }

            var profile = ScriptableObject.CreateInstance<VolumeProfile>();
            var ov = profile.Add<SurfaceCacheGIVolumeOverride>(false);
            ov.ApplyPreset(quality);          // sets the preset's values and their override flags
            ov.enabled.Override(true);
            ov.intensity.Override(intensity);
            var go = new GameObject("SurfaceCacheTune Volume");
            UnityEngine.Object.DontDestroyOnLoad(go);
            var vol = go.AddComponent<Volume>();
            vol.isGlobal = true;
            vol.priority = 4f;                // under GradeTune's 5 and the night's 10; neither carries this override
            vol.sharedProfile = profile;

            Shader.SetGlobalFloat(SFSCGI, 1f);
            SceneManager.sceneLoaded += (s, m) => UseRenderer();
            UseRenderer();
            Debug.Log($"[StarForge] -sfscgi {quality}, intensity {intensity.ToString("0.##", CultureInfo.InvariantCulture)}: renderer {rendererIndex}, " +
                      $"{SystemInfo.graphicsDeviceType}, compute {SystemInfo.supportsComputeShaders}, ray tracing {SystemInfo.supportsRayTracing}, " +
                      $"ray tracing shaders {SystemInfo.supportsRayTracingShaders}, inline ray tracing {SystemInfo.supportsInlineRayTracing}");
        }

        static void UseRenderer()
        {
            if (rendererIndex < 0) return;
            var cam = Camera.main;
            if (cam == null) { Debug.LogWarning("[StarForge] -sfscgi: no main camera in this scene"); return; }
            cam.GetUniversalAdditionalCameraData().SetRenderer(rendererIndex);
        }
    }
}
