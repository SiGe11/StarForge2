// ResolutionTrials.cs — screen sizes and the graphics options, checked in the Editor.
//
// The game ships for Macs and PCs whose screens the Neo does not have, and a window on the Neo
// cannot be larger than its panel. The Game view renders at any fixed size, so the sweep puts it
// at each size in turn (PlayModeWindow.SetCustomRenderingResolution) and reads the layout:
//   Sweep / SweepReport   (a fresh Play at the menu, ~2 min): main menu, Settings' Display and
//                         Graphics tabs and Operation setup at every size; elements past the panel, one-line labels wider
//                         than their box (MenuWalkTrial.Inspect), the panel's logical size; shots at a few.
//   SweepHud / SweepReport (in a match: MenuTrials.DeployPlayer first): the HUD at every size, also
//                         the HUD's blocks overlapping one another.
//   SweepSmallUi / SweepReport (fresh Play at the menu): the menu sweep at 80% interface size.
//   AdaptiveClimb         (play mode): the adaptive controller fed made-up frames under seven frame
//                         plans (two on a stand-in 144 and 75 Hz panel); the scale must drop in a fight
//                         and climb back to its top after it.
//   Options               (play mode): every preset and a Custom set applied and read back from the
//                         pipeline asset, the adaptive controller, the grass and QualitySettings;
//                         High against its measured baseline values; the frame-budget rule's table.
// Shots: Temp/res_<what>_<w>x<h>.png. The Game view's size and every pref touched are put back.
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Text;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.UIElements;
using StarForge.Game;
using StarForge.UI;
using StarForge.View;
using Unity.Scripting.LifecycleManagement;

namespace StarForge.EditorTools
{
    [NoAutoStaticsCleanup]
    public static class ResolutionTrials
    {
        /// <summary>Screens the game should meet: laptops and desktops, Mac and PC, every common shape.</summary>
        public static readonly Vector2Int[] Sizes =
        {
            new Vector2Int(1024, 768), new Vector2Int(1280, 720), new Vector2Int(1280, 1024), new Vector2Int(1366, 768),
            new Vector2Int(1600, 1200), new Vector2Int(1920, 1080), new Vector2Int(1920, 1200), new Vector2Int(2256, 1504),
            new Vector2Int(2560, 1080), new Vector2Int(2560, 1440), new Vector2Int(2560, 1600), new Vector2Int(2816, 1762),
            new Vector2Int(2880, 1864), new Vector2Int(3024, 1964), new Vector2Int(3440, 1440), new Vector2Int(3456, 2234),
            new Vector2Int(3840, 1600), new Vector2Int(3840, 2160), new Vector2Int(4480, 2520), new Vector2Int(5120, 1440),
            new Vector2Int(5120, 2880),
        };

        public static readonly HashSet<Vector2Int> ShotAt = new HashSet<Vector2Int>
        {
            new Vector2Int(1024, 768), new Vector2Int(1280, 720), new Vector2Int(1920, 1080), new Vector2Int(2816, 1762),
            new Vector2Int(3440, 1440), new Vector2Int(5120, 1440),
        };

        public static string Sweep() => Start(false);
        public static string SweepHud() => Start(true);
        /// <summary>The menu sweep at 80% interface size (a larger logical panel, smaller on screen).</summary>
        public static string SweepSmallUi() => Start(false, 0.8f);

        static string Start(bool hud, float uiSize = 1f)
        {
            if (!EditorApplication.isPlaying) return "not playing";
            var old = Object.FindAnyObjectByType<ResolutionSweep>();
            if (old != null) Object.Destroy(old.gameObject);
            var t = new GameObject("ResolutionSweep").AddComponent<ResolutionSweep>();
            t.hud = hud;
            t.uiSize = uiSize;
            return $"staging; call ResolutionTrials.SweepReport in about {(hud ? 60 : 110)} s";
        }

        public static string SweepReport()
        {
            var t = Object.FindAnyObjectByType<ResolutionSweep>();
            return t == null ? "no trial running" : t.report;
        }

        // ------------------------------------------------------------ the Game view's size
        static readonly System.Type GameViewType = typeof(Editor).Assembly.GetType("UnityEditor.GameView");

        static EditorWindow GameView()
        {
            var all = Resources.FindObjectsOfTypeAll(GameViewType);
            return all.Length > 0 ? (EditorWindow)all[0] : null;
        }

        public static int SelectedSize
        {
            get
            {
                var gv = GameView();
                var p = GameViewType?.GetProperty("selectedSizeIndex", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
                return gv != null && p != null ? (int)p.GetValue(gv) : -1;
            }
            set
            {
                var gv = GameView();
                var m = GameViewType?.GetMethod("SizeSelectionCallback", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
                if (gv != null && m != null && value >= 0) m.Invoke(gv, new object[] { value, null });
            }
        }

        public static void SetSize(Vector2Int s) => PlayModeWindow.SetCustomRenderingResolution((uint)s.x, (uint)s.y, "SF sweep");

        /// <summary>Removes the custom sizes the sweep added (all named "SF sweep").</summary>
        public static int RemoveSweepSizes()
        {
            var sizesType = typeof(Editor).Assembly.GetType("UnityEditor.GameViewSizes");
            if (sizesType == null) return -1;
            var inst = typeof(ScriptableSingleton<>).MakeGenericType(sizesType).GetProperty("instance").GetValue(null);
            var group = sizesType.GetMethod("GetGroup").Invoke(inst, new object[] { GameViewSizeGroupType.Standalone });
            var gt = group.GetType();
            int total = (int)gt.GetMethod("GetTotalCount").Invoke(group, null);
            int removed = 0;
            for (int i = total - 1; i >= 0; i--)
            {
                var size = gt.GetMethod("GetGameViewSize").Invoke(group, new object[] { i });
                var baseText = size.GetType().GetProperty("baseText")?.GetValue(size) as string;
                if (baseText != null && baseText.StartsWith("SF sweep"))
                {
                    gt.GetMethod("RemoveCustomSize").Invoke(group, new object[] { i });
                    removed++;
                }
            }
            sizesType.GetMethod("SaveToHDD")?.Invoke(inst, null);
            return removed;
        }

        // ------------------------------------------------------------ the options
        /// <summary>Every preset and one Custom set, applied and read back (play mode, a second).</summary>
        public static string Options()
        {
            if (!EditorApplication.isPlaying) return "not playing";
            var qc = QualityController.Instance;
            if (qc == null) return "no QualityController";
            var sb = new StringBuilder();
            int savedQ = PlayerPrefs.GetInt("sf_quality", -1);
            string savedCustom = PlayerPrefs.HasKey("sf_gfx_custom") ? PlayerPrefs.GetString("sf_gfx_custom") : null;
            var savedOverride = QualityController.Override;
            try
            {
                foreach (var q in QualityController.Order)
                {
                    if (q == SFQuality.Custom) continue;
                    QualityController.Current = q;
                    sb.AppendLine($"{q,-8} {ReadBack()}");
                }
                // High, as the baselines were measured.
                QualityController.Current = SFQuality.High;
                var urp = GraphicsSettings.currentRenderPipeline as UniversalRenderPipelineAsset;
                var ad = Object.FindAnyObjectByType<AdaptiveResolution>();
                var sc = Object.FindAnyObjectByType<GroundScatter>();
                ScreenSpaceAmbientOcclusion highAo = null;
                if (urp != null)
                    foreach (var d in urp.rendererDataList)
                        if (d is UniversalRendererData rd) foreach (var f in rd.rendererFeatures) if (f is ScreenSpaceAmbientOcclusion s) highAo = s;
                bool highFsr = ActiveUpscaler().StartsWith("FidelityFX");
                // The feature only switches AO on; its numbers come from the volume stack (URP 17.7).
                var highVol = VolumeManager.instance.stack?.GetComponent<ScreenSpaceAmbientOcclusionVolumeOverride>();
                bool aoOk = highVol != null && Mathf.Approximately(highVol.intensity, 1.6f) && Mathf.Approximately(highVol.radius, 0.9f);
                bool highOk = aoOk && urp != null && Mathf.Approximately(urp.shadowDistance, 150f) && urp.msaaSampleCount == 2 &&
                              urp.mainLightShadowmapResolution == 2048 && highFsr && highAo != null && highAo.isActive &&
                              QualitySettings.globalTextureMipmapLimit == 0 && QualitySettings.anisotropicFiltering != AnisotropicFiltering.Disable &&
                              ad != null && Mathf.Approximately(ad.minScale, 0.55f) && Mathf.Approximately(ad.maxScale, 1f) &&
                              Mathf.Approximately(ad.missHigh, 0.60f) && Mathf.Approximately(ad.missLow, 0.35f) &&
                              Mathf.Abs(ad.TargetMs - 16.9f) < 0.01f &&
                              sc != null && Mathf.Approximately(sc.density, 1f) && Mathf.Approximately(sc.drawDistance, 185f);
                sb.AppendLine($"High as measured (shadows 150 at 2048, MSAA 2, FSR, AO on, full textures, aniso on, scale 0.55-1, aim 0.60/0.35, target 16.9 ms, grass 1 to 185 m): {(highOk ? "yes" : "NO")}");
                // One option changed makes Custom; changed back it is High again.
                QualityController.SetOption(g => { g.ambientOcclusion = false; g.textureLimit = 1; g.fsr = false; g.msaa = 4; g.shadowResolution = 1024; g.anisotropic = false; return g; });
                sb.AppendLine($"custom   {QualityController.Current}: {ReadBack()}");
                QualityController.SetOption(g => QualityController.Preset(SFQuality.High));
                sb.AppendLine($"back to High's values reads {QualityController.Current}: {ReadBack()}");
            }
            finally
            {
                if (savedCustom == null) PlayerPrefs.DeleteKey("sf_gfx_custom"); else PlayerPrefs.SetString("sf_gfx_custom", savedCustom);
                if (savedQ < 0) PlayerPrefs.DeleteKey("sf_quality"); else PlayerPrefs.SetInt("sf_quality", savedQ);
                QualityController.Override = savedOverride;
                PlayerPrefs.Save();
                qc.Apply();
            }
            sb.AppendLine("frame plan (hz, cap, vsync -> vSyncCount, targetFrameRate, budget ms, miss threshold ms):");
            foreach (var (hz, cap, vs) in new[]
            {
                (60.0, DisplaySettings.FrameCap.Fps60, true), (59.94, DisplaySettings.FrameCap.Fps60, true),
                (120.0, DisplaySettings.FrameCap.Fps60, true), (120.0, DisplaySettings.FrameCap.Display, true),
                (144.0, DisplaySettings.FrameCap.Fps60, true), (144.0, DisplaySettings.FrameCap.Display, true),
                (60.0, DisplaySettings.FrameCap.Fps30, true), (120.0, DisplaySettings.FrameCap.Unlimited, false),
                (60.0, DisplaySettings.FrameCap.Fps60, false), (119.88, DisplaySettings.FrameCap.Fps60, true),
                (75.0, DisplaySettings.FrameCap.Fps60, true), (90.0, DisplaySettings.FrameCap.Fps60, true),
                (100.0, DisplaySettings.FrameCap.Fps60, true), (165.0, DisplaySettings.FrameCap.Fps60, true),
                (144.0, DisplaySettings.FrameCap.Fps30, true), (240.0, DisplaySettings.FrameCap.Fps30, true),
                (144.0, DisplaySettings.FrameCap.Fps60, false),
            })
            {
                DisplaySettings.Plan(hz, cap, vs, out int vsync, out int target);
                float refresh = (float)(1000.0 / hz);
                float budget = DisplaySettings.Budget(refresh, vsync, target);
                bool synced = vsync > 0 || target > 0;   // AdaptiveResolution's miss-share rule; else the length rule
                sb.AppendLine($"  {hz,6:0.##} Hz {cap,-9} vsync {(vs ? "on " : "off")} -> {vsync}, {target,4}, {budget:0.00}, " +
                              $"{(synced ? DisplaySettings.MissThresholdMs(budget, refresh).ToString("0.00") : "length rule " + (budget + 0.2333f).ToString("0.00"))}" +
                              $" (shows {(vsync > 0 ? hz / vsync : target > 0 ? System.Math.Min(target, vs ? hz : 1e9) : hz):0.#} fps, aims at {1000f / budget:0.#}{(vs && vsync == 0 ? ", TEARS" : "")})");
            }
            return sb.ToString();
        }

        /// <summary>The adaptive controller fed made-up frames (play mode, about a second): under each
        /// frame plan a light spell, a heavy fight, then five light minutes. Target: the scale comes down
        /// in the fight and is back at its top after it under every plan (under a limiter it once never
        /// climbed). The scene's controller is paused, fed, and put back with the vsync and cap.</summary>
        public static string AdaptiveClimb()
        {
            if (!EditorApplication.isPlaying) return "not playing";
            var ad = Object.FindAnyObjectByType<AdaptiveResolution>();
            var urp = GraphicsSettings.currentRenderPipeline as UniversalRenderPipelineAsset;
            if (ad == null || urp == null) return "no AdaptiveResolution or URP asset";
            int savedVsync = QualitySettings.vSyncCount, savedTarget = Application.targetFrameRate;
            bool wasEnabled = ad.enabled;
            var sb = new StringBuilder();
            sb.AppendLine($"preset {QualityController.Current}: scale {ad.minScale:0.00}-{ad.maxScale:0.00}, aim {ad.missHigh:0.00}/{ad.missLow:0.00}; " +
                          $"display {DisplaySettings.RefreshHz:0.##} Hz; work 8 ms light, 70 ms heavy at scale 1 (x scale squared, +-10%)");
            int bad = 0;
            ad.enabled = false;   // Update stops (OnDisable puts the asset's own scale back); Tick runs the rules
            float assetScale = urp.renderScale;
            try
            {
                // hz 0 = this display; 144 and 75 Hz are the plans DisplaySettings.Plan makes there for a 60 cap
                foreach (var (hz, vsync, target, name) in new[]
                {
                    (0.0, 1, 60, "vsync 1, cap 60 (a match)"), (0.0, 0, 60, "vsync off, limiter 60"), (0.0, 0, 30, "vsync off, limiter 30"),
                    (0.0, 2, -1, "vsync 2, no limiter"), (0.0, 0, -1, "uncapped (length rule)"),
                    (144.0, 2, 60, "144 Hz: vsync 2, cap 60"), (75.0, 1, 60, "75 Hz: vsync 1, cap 60"),
                })
                {
                    DisplaySettings.TestRefreshHz = hz;
                    float refresh = (float)(1000.0 / DisplaySettings.RefreshHz);
                    QualitySettings.vSyncCount = vsync;
                    Application.targetFrameRate = target;
                    ad.ResetState();
                    var rng = new System.Random(1);
                    float Run(float seconds, float workAtOne, out float lowest)
                    {
                        float t = 0f; lowest = ad.Scale;
                        float reachedTop = -1f;
                        while (t < seconds)
                        {
                            float work = workAtOne * ad.Scale * ad.Scale * (0.9f + 0.2f * (float)rng.NextDouble());
                            float frame = vsync > 0 ? Mathf.Max(1f, Mathf.Ceil(work / (refresh * vsync))) * refresh * vsync
                                        : target > 0 ? Mathf.Max(1000f / target, work) : work;
                            ad.Tick(frame / 1000f);
                            t += frame / 1000f;
                            lowest = Mathf.Min(lowest, ad.Scale);
                            if (reachedTop < 0f && ad.Scale >= ad.maxScale - 1e-3f) reachedTop = t;
                            else if (ad.Scale < ad.maxScale - 1e-3f) reachedTop = -1f;
                        }
                        return reachedTop;
                    }
                    Run(20f, 8f, out _);
                    float startScale = ad.Scale;
                    Run(60f, 70f, out float fightLow);
                    float fightEnd = ad.Scale;
                    float top = Run(300f, 8f, out _);
                    bool ok = fightLow < ad.maxScale - 1e-3f && ad.Scale >= ad.maxScale - 1e-3f;
                    if (!ok) bad++;
                    float budget = DisplaySettings.FrameBudgetMs(out _);
                    sb.AppendLine($"  {name,-28} budget {budget:0.00} ms, miss over {(vsync > 0 || target > 0 ? DisplaySettings.MissThresholdMs(budget, refresh).ToString("0.00") : "-")} ms; " +
                                  $"start {startScale:0.00}, fight low {fightLow:0.00} end {fightEnd:0.00}, after 300 s light {ad.Scale:0.00}" +
                                  $"{(top >= 0f ? $" (top again {top:0} s in)" : "")}, changes {ad.Changes}: {(ok ? "ok" : "STRANDED OR NO DROP")}");
                }
            }
            finally
            {
                DisplaySettings.TestRefreshHz = 0;
                QualitySettings.vSyncCount = savedVsync;
                Application.targetFrameRate = savedTarget;
                ad.ResetState();
                urp.renderScale = assetScale;
                ad.enabled = wasEnabled;   // OnEnable takes the asset's scale as its own again
            }
            sb.AppendLine($"plans failing: {bad} of 7");
            return sb.ToString();
        }

        // What the pipeline draws with, not the asset's field (URP 17.7 ignores that one).
        static string ActiveUpscaler() =>
            RenderPipelineManager.currentPipeline is UniversalRenderPipeline p ? p.activeUpscalerName : "no pipeline";

        static string ReadBack()
        {
            var urp = GraphicsSettings.currentRenderPipeline as UniversalRenderPipelineAsset;
            var ad = Object.FindAnyObjectByType<AdaptiveResolution>();
            var sc = Object.FindAnyObjectByType<GroundScatter>();
            ScreenSpaceAmbientOcclusion ao = null;
            if (urp != null)
                foreach (var d in urp.rendererDataList)
                    if (d is UniversalRendererData rd) foreach (var f in rd.rendererFeatures) if (f is ScreenSpaceAmbientOcclusion s) ao = s;
            string up = ActiveUpscaler();
            return urp == null ? "no URP asset" :
                $"shadows {urp.shadowDistance:0} m at {urp.mainLightShadowmapResolution}, MSAA {urp.msaaSampleCount}, {up}, AO {(ao != null ? ao.isActive.ToString() : "none")} (intensity {VolumeManager.instance.stack?.GetComponent<ScreenSpaceAmbientOcclusionVolumeOverride>()?.intensity:0.00}), " +
                $"mip limit {QualitySettings.globalTextureMipmapLimit}, aniso {QualitySettings.anisotropicFiltering}, " +
                $"scale {ad?.minScale:0.00}-{ad?.maxScale:0.00} (now {ad?.Scale:0.00}) aim {ad?.missHigh:0.00}/{ad?.missLow:0.00}, " +
                $"grass {sc?.density:0.00} to {sc?.drawDistance:0} m";
        }
    }

    public sealed class ResolutionSweep : MonoBehaviour
    {
        public bool hud;
        public float uiSize = 1f;
        public string report = "staging";
        float savedUi = -1f;
        readonly StringBuilder sb = new StringBuilder();
        MenuController menu;
        VisualElement root;
        int savedSize = -1;
        uint savedW, savedH;
        bool restored;

        static readonly string[] HudBlocks = { "topBar", "alerts", "comms", "mechStrip", "inspector", "minimapFrame", "selectionColumn", "commandCard" };

        object Call(string method, params object[] args)
        {
            var m = typeof(MenuController).GetMethod(method, BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
            return m?.Invoke(menu, args);
        }

        object Field(string name) =>
            typeof(MenuController).GetField(name, BindingFlags.Instance | BindingFlags.NonPublic)?.GetValue(menu);

        IEnumerator Start()
        {
            savedSize = ResolutionTrials.SelectedSize;
            PlayModeWindow.GetRenderingResolution(out savedW, out savedH);
            float wait = 0f;
            while ((menu = FindAnyObjectByType<MenuController>()) == null && wait < 10f) { wait += Time.unscaledDeltaTime; yield return null; }
            var boot = GameBootstrap.Instance;
            if (menu == null || boot == null) { report = "done: no MenuController or GameBootstrap"; yield break; }
            if (hud && boot.State != MatchState.Playing) { report = "done: not in a match (MenuTrials.DeployPlayer first)"; yield break; }
            if (!hud && boot.State != MatchState.Menu) { report = "done: not at the menu (start from a fresh Play)"; yield break; }
            root = menu.GetComponent<UIDocument>().rootVisualElement;
            Directory.CreateDirectory("Temp");
            if (uiSize < 0.999f)
            {
                savedUi = PlayerPrefs.HasKey("sf_ui_size") ? PlayerPrefs.GetFloat("sf_ui_size") : 0f;
                DisplaySettings.UiSize = uiSize;
                sb.AppendLine($"interface size {uiSize:0.00} (panel scale now {menu.GetComponent<UIDocument>().panelSettings.scale:0.00})");
                yield return Wait(0.5f);
            }
            var ps = menu.GetComponent<UIDocument>().panelSettings;
            sb.AppendLine($"panel settings: {ps.scaleMode} {ps.screenMatchMode} ref {ps.referenceResolution.x}x{ps.referenceResolution.y} match {ps.match} scale {ps.scale}; game view was {savedW}x{savedH} (index {savedSize})");
            if (!hud)
            {
                Call("DismissSplash");
                yield return Wait(1f);
            }
            int bad = 0;
            foreach (var s in ResolutionTrials.Sizes)
            {
                ResolutionTrials.SetSize(s);
                yield return Wait(0.6f);
                if (Screen.width != s.x || Screen.height != s.y) { yield return Wait(0.6f); }
                var panel = root.worldBound;
                sb.AppendLine($"{s.x}x{s.y} ({(float)s.x / s.y:0.00}:1): screen {Screen.width}x{Screen.height}, panel {panel.width:0}x{panel.height:0}");
                if (hud)
                {
                    bad += Check("hud", s);
                    Overlaps();
                }
                else
                {
                    bad += Check("main", s);
                    var settings = Field("settings");
                    Call("Push", settings);
                    foreach (int tab in new[] { 1, 2 })
                    {
                        Call("SetSettingsTab", tab);
                        yield return Wait(0.4f);
                        bad += Check(tab == 1 ? "display" : "graphics", s);
                    }
                    Call("Pop");
                    yield return Wait(0.3f);
                    Call("OpenSetup", false);
                    yield return Wait(0.4f);
                    bad += Check("setup", s);
                    if (ResolutionTrials.ShotAt.Contains(s))
                    {
                        ScreenCapture.CaptureScreenshot($"Temp/res_setup{(uiSize < 0.999f ? $"_ui{uiSize * 100f:0}" : "")}_{s.x}x{s.y}.png", 1);
                        yield return null;
                        yield return null;
                    }
                    Call("Pop");
                    yield return Wait(0.3f);
                }
                if (ResolutionTrials.ShotAt.Contains(s))
                {
                    string tag = (hud ? "hud" : "menu") + (uiSize < 0.999f ? $"_ui{uiSize * 100f:0}" : "");
                    if (hud)
                    {
                        ScreenCapture.CaptureScreenshot($"Temp/res_{tag}_{s.x}x{s.y}.png", 1);
                        yield return null;
                        yield return null;
                    }
                    else
                    {
                        // Graphics, the page with the most rows, and Display.
                        Call("Push", Field("settings"));
                        foreach (int tab in new[] { 2, 1 })
                        {
                            Call("SetSettingsTab", tab);
                            yield return Wait(0.5f);
                            ScreenCapture.CaptureScreenshot($"Temp/res_{tag}{(tab == 1 ? "_display" : "")}_{s.x}x{s.y}.png", 1);
                            yield return null;
                            yield return null;
                        }
                        Call("Pop");
                        yield return Wait(0.3f);
                    }
                }
            }
            sb.AppendLine($"sizes with a fault: {bad} of {ResolutionTrials.Sizes.Length}");
            Restore();
            report = "done\n" + sb;
        }


        int Check(string page, Vector2Int s)
        {
            var (outside, clipped, notes) = MenuWalkTrial.Inspect(root);
            if (outside == 0 && clipped == 0) return 0;
            sb.AppendLine($"  [{page}] outside {outside}, labels too wide {clipped}");
            foreach (var n in notes) sb.AppendLine("      " + n);
            return 1;
        }

        void Overlaps()
        {
            var shown = new List<VisualElement>();
            foreach (var name in HudBlocks)
            {
                var e = root.Q(name);
                if (e != null && e.resolvedStyle.display != DisplayStyle.None && e.resolvedStyle.visibility == Visibility.Visible &&
                    e.worldBound.width >= 1f && e.worldBound.height >= 1f) shown.Add(e);
            }
            for (int i = 0; i < shown.Count; i++)
                for (int j = i + 1; j < shown.Count; j++)
                {
                    var a = shown[i].worldBound; var b = shown[j].worldBound;
                    float w = Mathf.Min(a.xMax, b.xMax) - Mathf.Max(a.xMin, b.xMin), h = Mathf.Min(a.yMax, b.yMax) - Mathf.Max(a.yMin, b.yMin);
                    if (w > 2f && h > 2f) sb.AppendLine($"  overlap {shown[i].name} / {shown[j].name}: {w:0}x{h:0}");
                }
        }

        IEnumerator Wait(float s)
        {
            float t = 0f;
            while (t < s) { t += Time.unscaledDeltaTime; yield return null; }
        }

        void Restore()
        {
            if (restored) return;
            restored = true;
            if (savedUi >= 0f)
            {
                if (savedUi > 0f) DisplaySettings.UiSize = savedUi;
                else { PlayerPrefs.DeleteKey("sf_ui_size"); DisplayModes.ApplyUiSize(); }
                sb.AppendLine($"interface size put back ({DisplaySettings.UiSize:0.00})");
            }
            if (savedSize >= 0) ResolutionTrials.SelectedSize = savedSize;
            else if (savedW > 0) PlayModeWindow.SetCustomRenderingResolution(savedW, savedH, "SF restore");
            int removed = ResolutionTrials.RemoveSweepSizes();
            if (savedSize >= 0) ResolutionTrials.SelectedSize = savedSize;
            sb.AppendLine($"game view put back to index {savedSize}; sweep sizes removed {removed}");
        }

        void OnDestroy() => Restore();
    }
}
