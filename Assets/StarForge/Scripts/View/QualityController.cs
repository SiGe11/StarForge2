// QualityController.cs — graphics presets, and the options under them, picked in Settings
// and remembered between runs.
//
// The MacBook Neo is fanless: the same settings that hold 60 Hz plugged in run
// hot and drain the battery on a long match. The presets trade what actually costs:
// how far shadows are drawn, how much ground clutter is grown, and how far the
// adaptive resolution controller is allowed to drop before it gives frames back.
// Each preset fills every option (GraphicsOptions); changing any one option makes the
// settings Custom, which starts from the preset that was in force and is saved whole.
//
// High's values are the measured baselines' (Scripts/Game/CLAUDE.md): do not move them.
// Ultra is for machines stronger than the Neo (other Macs, Windows PCs) and is unmeasured
// on one. Every option here is a runtime value with no shader keyword of its own (shadow
// distance and map size, MSAA, the upscaling filter, SSAO applied after opaques, texture
// mip limit, anisotropic filtering, grass), so none needs a variant the build lacks.
using System;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using Unity.Scripting.LifecycleManagement;

namespace StarForge.View
{
    // Saved as ints: High 0, Balanced 1, Battery 2 predate the others; keep their numbers.
    public enum SFQuality { High, Balanced, Battery, Ultra, Custom }

    /// <summary>Everything a preset sets. Custom keeps its own copy in PlayerPrefs (JSON).</summary>
    [Serializable]
    public struct GraphicsOptions
    {
        public float renderScale;      // the scale drawn at when the load allows, 0.5-1
        public float minScale;         // the lowest dynamic resolution may go; = renderScale holds it fixed
        public bool sharpAim;          // dynamic resolution spends the margin over 35 fps on pixels (High) or on frames
        public bool fsr;               // FSR 1 (URP runs its sharpening at 100% too, on purpose), else bilinear
        public int msaa;               // 1, 2, 4
        public float shadowDistance;   // metres
        public int shadowResolution;   // 1024, 2048, 4096
        public bool ambientOcclusion;
        public int textureLimit;       // mip levels left out: 0 full, 1 half, 2 quarter
        public bool anisotropic;       // the project's own anisotropic filtering, else none
        public float grassDensity;     // 0.1-1
        public float grassDistance;    // metres

        public bool SameAs(GraphicsOptions o) =>
            Mathf.Abs(renderScale - o.renderScale) < 0.001f && Mathf.Abs(minScale - o.minScale) < 0.001f &&
            sharpAim == o.sharpAim && fsr == o.fsr && msaa == o.msaa &&
            Mathf.Abs(shadowDistance - o.shadowDistance) < 0.01f && shadowResolution == o.shadowResolution &&
            ambientOcclusion == o.ambientOcclusion && textureLimit == o.textureLimit && anisotropic == o.anisotropic &&
            Mathf.Abs(grassDensity - o.grassDensity) < 0.001f && Mathf.Abs(grassDistance - o.grassDistance) < 0.01f;
    }

    [DefaultExecutionOrder(-60)]
    [NoAutoStaticsCleanup]
    public sealed class QualityController : MonoBehaviour
    {
        const string Key = "sf_quality", CustomKey = "sf_gfx_custom";

        public static QualityController Instance { get; private set; }

        /// <summary>A preset for this run only (benchmark -sfquality); never saved.</summary>
        public static SFQuality? Override;
        /// <summary>Benchmark experiments only (-sfshadows, -sfdensity): replace the
        /// preset's shadow distance or ground-cover density for this run.</summary>
        public static float ShadowOverride = -1f, DensityOverride = -1f, MinScaleOverride = -1f;
        /// <summary>Benchmark experiments only (-sfmisshigh, -sfmisslow): replace the preset's
        /// frame-rate aim for this run (AdaptiveResolution.SyncedUpdate).</summary>
        public static float MissHighOverride = -1f, MissLowOverride = -1f;
        /// <summary>Test runs only (-sfupscaler, View/RenderTune): an upscaler id drawn in FSR 1's place for
        /// this run, e.g. MetalFX Spatial (backlog 70); bilinear stays bilinear. Null in every other run.</summary>
        public static string UpscalerOverride;
        /// <summary>Test runs only (-sfmsaa, View/RenderTune): MSAA samples for this run in place of the preset's
        /// (URP 17.7's MetalFX Spatial draws a black checkerboard over a 2x MSAA target). -1 in every other run.</summary>
        public static int MsaaOverride = -1;

        /// <summary>In the order Settings shows them, lightest first.</summary>
        public static readonly SFQuality[] Order = { SFQuality.Battery, SFQuality.Balanced, SFQuality.High, SFQuality.Ultra, SFQuality.Custom };
        public static readonly string[] OrderNames = { "BATTERY", "BALANCED", "HIGH", "ULTRA", "CUSTOM" };

        public static SFQuality Current
        {
            get => Override ?? (SFQuality)Mathf.Clamp(PlayerPrefs.GetInt(Key, (int)SFQuality.High), 0, (int)SFQuality.Custom);
            set
            {
                Override = null;
                PlayerPrefs.SetInt(Key, (int)value);
                PlayerPrefs.Save();
                if (Instance != null) Instance.Apply();
            }
        }

        /// <summary>The options in force: the preset's, or Custom's saved set.</summary>
        public static GraphicsOptions Options => Current == SFQuality.Custom ? LoadCustom() : Preset(Current);

        public static GraphicsOptions Preset(SFQuality q)
        {
            // What every preset shares: the project's shadow map, FSR, SSAO, full textures, its anisotropic filtering.
            var o = new GraphicsOptions
            {
                renderScale = 1f, fsr = true, msaa = 2, shadowResolution = 2048,
                ambientOcclusion = true, textureLimit = 0, anisotropic = true,
            };
            switch (q)
            {
                case SFQuality.Balanced:
                    o.minScale = 0.6f; o.shadowDistance = 95f; o.grassDensity = 0.6f; o.grassDistance = 140f; break;
                case SFQuality.Battery:
                    o.renderScale = 0.85f; o.minScale = 0.5f; o.msaa = 1; o.shadowDistance = 90f; o.grassDensity = 0.45f; o.grassDistance = 110f; break;
                case SFQuality.Ultra:
                    // Beyond the Neo: never under 75% resolution, longer and sharper shadows, 4x MSAA, grass further out.
                    o.minScale = 0.75f; o.sharpAim = true; o.msaa = 4; o.shadowDistance = 200f; o.shadowResolution = 4096;
                    o.grassDensity = 1f; o.grassDistance = 240f; break;
                default:
                    // The shadow and grass High had before the Mechs (150 m, full), with the
                    // resolution allowed down to 0.55 in the heaviest fights. The floor was 0.60 until
                    // the Mechs were fitted out for the fight at the drop: rotary cannons and
                    // missile racks against the benchmark's armies brought the frames with a Mech
                    // in view to 43.4-46.0 fps, with the render scale at that floor.
                    // High's aim 0.60/0.35 settles near 44% missed, about 42 fps, and spends the
                    // rest on pixels (the user's call once 35 fps was enough: 1.45x those of 0.28/0.10,
                    // which ran at 51); Balanced's 0.15/0.04 holds ~52 fps.
                    o.minScale = 0.55f; o.sharpAim = true; o.shadowDistance = 150f; o.grassDensity = 1f; o.grassDistance = 185f; break;
            }
            return o;
        }

        static GraphicsOptions LoadCustom()
        {
            var o = Preset(SFQuality.High);
            string json = PlayerPrefs.GetString(CustomKey, "");
            if (!string.IsNullOrEmpty(json))
            {
                // ToJson writes every field, so a saved set is whole.
                try { o = JsonUtility.FromJson<GraphicsOptions>(json); }
                catch (Exception) { o = Preset(SFQuality.High); }
            }
            return Normalise(o);
        }

        static GraphicsOptions Normalise(GraphicsOptions o)
        {
            o.renderScale = Mathf.Clamp(o.renderScale, 0.5f, 1f);
            o.minScale = Mathf.Clamp(o.minScale, 0.5f, o.renderScale);
            o.msaa = o.msaa >= 4 ? 4 : o.msaa >= 2 ? 2 : 1;
            o.shadowDistance = Mathf.Clamp(o.shadowDistance, 40f, 300f);
            o.shadowResolution = o.shadowResolution >= 4096 ? 4096 : o.shadowResolution >= 2048 ? 2048 : 1024;
            o.textureLimit = Mathf.Clamp(o.textureLimit, 0, 2);
            o.grassDensity = Mathf.Clamp(o.grassDensity, 0.1f, 1f);
            o.grassDistance = Mathf.Clamp(o.grassDistance, 60f, 300f);
            return o;
        }

        /// <summary>Changes one option (Settings). The result is saved as Custom, or as the preset it
        /// now matches exactly (an option changed and changed back is High again, not Custom).</summary>
        public static void SetOption(Func<GraphicsOptions, GraphicsOptions> change)
        {
            var o = Normalise(change(Options));
            var now = SFQuality.Custom;
            foreach (var q in Order)
                if (q != SFQuality.Custom && o.SameAs(Preset(q))) { now = q; break; }
            if (now == SFQuality.Custom) PlayerPrefs.SetString(CustomKey, JsonUtility.ToJson(o));
            // Not saved to disk here: a slider reports every step of a drag; the menu flushes the
            // preferences when its page closes (GameSettings.Flush).
            Override = null;
            PlayerPrefs.SetInt(Key, (int)now);
            if (Instance != null) Instance.Apply(true);
        }

        /// <summary>Forgets the Custom set (Settings' reset).</summary>
        public static void ResetCustom() => PlayerPrefs.DeleteKey(CustomKey);

        public static string Blurb(SFQuality q)
        {
            switch (q)
            {
                case SFQuality.High: return "Full shadow distance and ground cover at the sharpest resolution it can hold above 35 fps, even in the heaviest Mech fights. Best plugged in.";
                case SFQuality.Balanced: return "Shorter shadows, thinner grass and a softer picture for smoother motion than High, and a little cooler.";
                case SFQuality.Ultra: return "For machines stronger than the MacBook Neo: longer, sharper shadows, 4x anti-aliasing, grass further out, and the resolution never below 75%.";
                case SFQuality.Custom: return "Your own mix of the options below. Picking a preset puts every option back to its values.";
                default: return "Shadows close in, clutter thins out, resolution drops sooner. Coolest and longest on battery.";
            }
        }

        /// <summary>The options in force, for a benchmark's report, with the command line's overrides
        /// (-sfshadows, -sfdensity, -sfminscale, -sfmisshigh/low) in place of the preset's values;
        /// -sfholdscale is in the report's run: line.</summary>
        public static string Describe()
        {
            var o = Options;
            float shadows = ShadowOverride > 0f ? ShadowOverride : o.shadowDistance;
            float density = DensityOverride > 0f ? DensityOverride : o.grassDensity;
            float minScale = MinScaleOverride > 0f ? MinScaleOverride : Mathf.Min(o.minScale, o.renderScale);
            float missHigh = MissHighOverride > 0f ? MissHighOverride : o.sharpAim ? 0.60f : 0.15f;
            float missLow = MissLowOverride > 0f ? MissLowOverride : o.sharpAim ? 0.35f : 0.04f;
            bool flags = ShadowOverride > 0f || DensityOverride > 0f || MinScaleOverride > 0f || MissHighOverride > 0f || MissLowOverride > 0f ||
                         MsaaOverride > 0 || UpscalerOverride != null;
            return $"scale {minScale:0.00}-{Mathf.Max(minScale, o.renderScale):0.00} aim {missHigh:0.00}/{missLow:0.00}, {(o.fsr ? UpscalerOverride ?? "FSR" : "bilinear")}, " +
                   $"MSAA {(MsaaOverride > 0 ? MsaaOverride : o.msaa)}x, shadows {shadows:0} m at {o.shadowResolution}, AO {(o.ambientOcclusion ? "on" : "off")}, " +
                   $"textures 1/{1 << o.textureLimit}, aniso {(o.anisotropic ? "on" : "off")}, grass {density:0.00} to {o.grassDistance:0} m" +
                   (flags ? " (command-line overrides in)" : "");
        }

        // The project's anisotropic filtering, read once a session. Read at every scene start, a
        // Custom "off" was taken for the project's own after a scene load in the player (where it is
        // not put back, as in the Editor), and High then kept it off until the game was restarted.
        static AnisotropicFiltering? projectAniso;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetSessionStatics() => projectAniso = null;

        UniversalRenderPipelineAsset urp;
        ScreenSpaceAmbientOcclusion ssao;
        float shadowDistance;
        int msaa, shadowResolution;
        RenderPipeline upscalerSetOn;   // the pipeline instance SetUpscaler last reached
        bool ssaoActive;
        AnisotropicFiltering aniso;
        int textureLimit;
        float regrowAt = -1f;

        void Awake()
        {
            Instance = this;
            urp = GraphicsSettings.currentRenderPipeline as UniversalRenderPipelineAsset;
            if (urp != null)
            {
                shadowDistance = urp.shadowDistance;
                msaa = urp.msaaSampleCount;
                shadowResolution = urp.mainLightShadowmapResolution;
                foreach (var data in urp.rendererDataList)
                    if (data is UniversalRendererData rd)
                        foreach (var f in rd.rendererFeatures)
                            if (f is ScreenSpaceAmbientOcclusion s) ssao = s;
                if (ssao != null) ssaoActive = ssao.isActive;
            }
            projectAniso ??= QualitySettings.anisotropicFiltering;
            aniso = projectAniso.Value;
            textureLimit = QualitySettings.globalTextureMipmapLimit;
            Apply();
        }

        void OnDestroy()
        {
            // The pipeline asset and its renderer are shared with the editor; leave them as we found them.
            if (urp != null)
            {
                urp.shadowDistance = shadowDistance;
                urp.msaaSampleCount = msaa;
                urp.mainLightShadowmapResolution = shadowResolution;
            }
            // The project's own choice (RenderSetup lists FSR alone).
            if (RenderPipelineManager.currentPipeline is UniversalRenderPipeline p) p.SetUpscaler(FsrId);
            if (ssao != null) ssao.SetActive(ssaoActive);
#if UNITY_EDITOR
            // Set in play, these would be saved into the project's quality settings. The player keeps
            // them across a scene load (putting the mip limit back re-uploads every texture twice).
            QualitySettings.anisotropicFiltering = aniso;
            if (QualitySettings.globalTextureMipmapLimit != textureLimit) QualitySettings.globalTextureMipmapLimit = textureLimit;
#endif
            if (Instance == this) Instance = null;
        }

        /// <summary>URP's ids for the two upscalers the game offers (internal there). Since URP 17.7 the
        /// asset's upscalingFilter is read by nothing: the pipeline picks from the asset's priority list when
        /// it is made, and only SetUpscaler changes it after that.</summary>
        public const string FsrId = "amd.fsr1", BilinearId = "unity.bilinear";

        void ApplyUpscaler(bool fsr)
        {
            upscalerSetOn = RenderPipelineManager.currentPipeline;   // null until the first frame is drawn
            string id = fsr ? UpscalerOverride ?? FsrId : BilinearId;
            if (upscalerSetOn is UniversalRenderPipeline p && !p.SetUpscaler(id))
            {
                Debug.LogWarning($"URP has no upscaler '{id}': {string.Join(", ", p.availableUpscalerIds)}");
                if (id != FsrId && fsr) p.SetUpscaler(FsrId);   // a run asking for one this build lacks draws today's
            }
        }

        void Update()
        {
            // Not made yet in Awake, or made again (the editor does after an edit of the asset).
            if (!ReferenceEquals(RenderPipelineManager.currentPipeline, upscalerSetOn)) ApplyUpscaler(Options.fsr);
            if (regrowAt > 0f && Time.unscaledTime >= regrowAt)
            {
                regrowAt = -1f;
                var scatter = FindAnyObjectByType<GroundScatter>();
                if (scatter != null) scatter.Regrow();
            }
        }

        /// <summary>Puts the options in force. <paramref name="settling"/>: Settings is changing them
        /// step by step, so the grass is regrown only once they rest.</summary>
        public void Apply(bool settling = false)
        {
            var o = Options;
            // targetMs, the frame time the adaptive controller holds, is one display refresh or the
            // frame cap, whichever is longer (AdaptiveResolution.TargetMs), not a frame rate in between:
            // a match runs with vsync on, so a frame that misses 16.7 ms waits for 33.3. High once aimed
            // at 21.5 ms ("about 46 fps", measured uncapped); in play that pinned the render scale at its
            // floor with every other frame at 30 fps, averaging 39. Missing a refresh now
            // lowers the resolution instead.
            // How many frames may miss before the resolution comes down, and how few before it
            // tries a step up: Preset() says why High's are 0.60/0.35.
            float missHigh = o.sharpAim ? 0.60f : 0.15f, missLow = o.sharpAim ? 0.35f : 0.04f;
            float shadows = o.shadowDistance, density = o.grassDensity, minScale = Mathf.Min(o.minScale, o.renderScale);
            if (ShadowOverride > 0f) shadows = ShadowOverride;
            if (DensityOverride > 0f) density = DensityOverride;
            if (MinScaleOverride > 0f) minScale = MinScaleOverride;
            if (MissHighOverride > 0f) missHigh = MissHighOverride;
            if (MissLowOverride > 0f) missLow = MissLowOverride;
            if (urp != null)
            {
                urp.shadowDistance = shadows;
                urp.msaaSampleCount = MsaaOverride > 0 ? MsaaOverride : o.msaa;
                urp.mainLightShadowmapResolution = o.shadowResolution;
            }
            ApplyUpscaler(o.fsr);
            if (o.fsr && UpscalerOverride == RenderTune.MetalFXSpatialId && urp != null && urp.msaaSampleCount > 1)
                Debug.LogWarning($"[StarForge] MetalFX Spatial over MSAA {urp.msaaSampleCount}x draws a black checkerboard (URP 17.7): add -sfmsaa 1");
            if (ssao != null && ssao.isActive != o.ambientOcclusion) ssao.SetActive(o.ambientOcclusion);
            var wantAniso = o.anisotropic ? aniso : AnisotropicFiltering.Disable;
            if (QualitySettings.anisotropicFiltering != wantAniso) QualitySettings.anisotropicFiltering = wantAniso;
            // Only on a change: setting it re-uploads every mipmapped texture.
            if (QualitySettings.globalTextureMipmapLimit != o.textureLimit) QualitySettings.globalTextureMipmapLimit = o.textureLimit;
            var adaptive = FindAnyObjectByType<AdaptiveResolution>();
            if (adaptive != null)
            {
                adaptive.minScale = minScale;
                adaptive.maxScale = Mathf.Max(minScale, o.renderScale);
                adaptive.missHigh = missHigh;
                adaptive.missLow = missLow;
                adaptive.Reclamp();
            }
            // Grass is grown in GroundScatter.Start, after this component's Awake has set
            // the saved preset's density. A preset picked on the title screen comes later,
            // so the cover is grown again: set and left, the new density waited for the
            // next scene load, and the match played on the old preset's grass. Settings' slider
            // reports every step of a drag, so the regrow waits until it has rested.
            var scatter = FindAnyObjectByType<GroundScatter>();
            if (scatter != null)
            {
                bool regrow = !Mathf.Approximately(scatter.density, density);
                scatter.density = density;
                scatter.drawDistance = o.grassDistance;
                if (regrow)
                {
                    if (settling) regrowAt = Time.unscaledTime + 0.3f;
                    else { regrowAt = -1f; scatter.Regrow(); }
                }
            }
        }
    }
}
