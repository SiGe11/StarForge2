// DisplayModes.cs — switching between full screen and a window without
// wrecking the aspect ratio, the resolution picked in Settings, and the interface size.
//
// Setting Screen.fullScreenMode on its own keeps whatever resolution was last
// in force. Leaving full screen asked for a window the size of the display,
// which macOS shrank to fit under the menu bar (2816x1526 on the Neo's
// 2816x1762 panel); going back to full screen then stretched that buffer over
// the whole display, and Unity saved the stretched size, so the next launch
// started stretched too. So a switch always names the resolution as well: the
// one picked for full screen (the display's own unless Settings chose a smaller
// one of the same shape), and for a window the last window size (or 80% of the
// display, same shape). The guard also checks at launch, and after switches made
// another way (the window's green button, the system shortcut), that full screen
// has the display's shape, and puts it right if not.
//
// A test run (DisplaySettings.TestRun) that did not set the window on its command line
// starts at the display's own full screen: a window or resolution saved by Settings or an
// earlier windowed run would otherwise measure a different picture. Unity saves that full
// screen at the run's quit, so a normal launch puts back the mode the player chose
// (DisplaySettings.ChosenMode).
//
// -sfscreentest runs the switch a few times, logs what the player reports and quits.
using System.Collections;
using UnityEngine;
using UnityEngine.UIElements;
using Unity.Scripting.LifecycleManagement;

namespace StarForge.View
{
    [NoAutoStaticsCleanup]
    public sealed class DisplayModes : MonoBehaviour
    {
        FullScreenMode lastMode;
        int settleFrames;
        Vector2Int lastSize;
        float sizeStableT;
        double lastHz;

        // A request from Settings, applied once the arrows have rested (each step through a list
        // of resolutions would resize the window otherwise).
        static bool pending, pendingFull;
        static Vector2Int pendingSize;
        static float pendingAt;
        // The mode asked for until Unity has switched to it: SetResolution takes effect at the end of
        // the frame (later on macOS, where the switch animates), so the Display tab rebuilt straight
        // after a switch read the old mode and offered the old mode's sizes.
        static int wantFull = -1;
        static float wantUntil;

        public static bool IsFullScreen => Screen.fullScreenMode != FullScreenMode.Windowed;

        /// <summary>What the player last chose, before Unity has applied it.</summary>
        public static bool FullScreenChoice =>
            pending ? pendingFull : wantFull >= 0 && Time.unscaledTime < wantUntil ? wantFull == 1 : IsFullScreen;

        public static void Toggle() => Set(!IsFullScreen);

        /// <summary>Full screen or a window at its remembered size. <paramref name="rememberWindow"/>
        /// false: the window's size is not saved on the way to full screen (Reset has just forgotten it).</summary>
        public static void Set(bool fullScreen, bool rememberWindow = true)
        {
            if (fullScreen && !IsFullScreen && rememberWindow) DisplaySettings.RememberWindow(new Vector2Int(Screen.width, Screen.height));
            Request(fullScreen, fullScreen ? DisplaySettings.FullScreenTarget() : DisplaySettings.WindowTarget(), 0f);
        }

        /// <summary>A size picked in Settings for the given mode; applied after 0.6 s of rest.</summary>
        public static void Choose(bool fullScreen, Vector2Int size)
        {
            if (fullScreen) DisplaySettings.RememberFullScreen(size);
            else DisplaySettings.RememberWindow(size);
            Request(fullScreen, size, 0.6f);
        }

        static void Request(bool fullScreen, Vector2Int size, float delay)
        {
            DisplaySettings.RememberMode(fullScreen);
            pending = true;
            pendingFull = fullScreen;
            pendingSize = size;
            pendingAt = Time.unscaledTime + delay;
            wantFull = fullScreen ? 1 : 0;
            wantUntil = pendingAt + 3f;   // a switch the system refuses is forgotten after 3 s
            if (delay <= 0f) ApplyPending();
        }

        static void ApplyPending()
        {
            pending = false;
            Screen.SetResolution(pendingSize.x, pendingSize.y, pendingFull ? FullScreenMode.FullScreenWindow : FullScreenMode.Windowed);
        }

        // ------------------------------------------------------------ interface size
        static PanelSettings panelSettings;
        static float baseScale = -1f;

        /// <summary>Puts DisplaySettings.UiSize on the HUD's panel. The PanelSettings asset is shared
        /// with the Editor, so its own scale is put back when this goes (OnDestroy).</summary>
        public static void ApplyUiSize()
        {
            if (panelSettings == null)
            {
                var doc = FindAnyObjectByType<UIDocument>();
                if (doc == null || doc.panelSettings == null) return;
                panelSettings = doc.panelSettings;
                baseScale = panelSettings.scale;
            }
            float s = baseScale * DisplaySettings.UiSize;
            if (!Mathf.Approximately(panelSettings.scale, s)) panelSettings.scale = s;
        }

        void Awake()
        {
            lastMode = Screen.fullScreenMode;
            lastSize = new Vector2Int(Screen.width, Screen.height);
            lastHz = DisplaySettings.RefreshHz;
            settleFrames = 5;   // a stretched size saved by an older build is corrected at launch
            pending = false;
            wantFull = -1;
            if (!Application.isEditor && !DisplaySettings.ScreenFromCommandLine)
            {
                if (DisplaySettings.TestRun)
                {
                    var d = DisplaySettings.DisplaySize();
                    if (!IsFullScreen || Screen.width != d.x || Screen.height != d.y)
                        Screen.SetResolution(d.x, d.y, FullScreenMode.FullScreenWindow);
                }
                else if (DisplaySettings.ChosenMode >= 0 && (DisplaySettings.ChosenMode == 1) != IsFullScreen)
                {
                    // Unity came back in another mode (a test run's full screen, saved at its quit).
                    bool full = DisplaySettings.ChosenMode == 1;
                    var s = full ? DisplaySettings.FullScreenTarget() : DisplaySettings.WindowTarget();
                    Screen.SetResolution(s.x, s.y, full ? FullScreenMode.FullScreenWindow : FullScreenMode.Windowed);
                }
            }
            foreach (var a in System.Environment.GetCommandLineArgs())
                if (a == "-sfscreentest") StartCoroutine(SelfTest());
        }

        void Start() => ApplyUiSize();   // the HUD's UIDocument is the scene's; it is there by Start

        void OnDestroy()
        {
            if (panelSettings != null && baseScale > 0f) panelSettings.scale = baseScale;
            panelSettings = null;
            baseScale = -1f;
        }

        void Update()
        {
            if (pending && Time.unscaledTime >= pendingAt) ApplyPending();
            if (wantFull >= 0 && !pending && (IsFullScreen == (wantFull == 1) || Time.unscaledTime >= wantUntil)) wantFull = -1;
            if (Application.isEditor) return;
            if (Screen.fullScreenMode != lastMode)
            {
                lastMode = Screen.fullScreenMode;
                settleFrames = 10;
                // A switch made another way (the green button, the system shortcut) is the player's choice too.
                if (!pending && wantFull < 0) DisplaySettings.RememberMode(IsFullScreen);
            }
            // Full screen must fill the display at its own shape. Checked a few
            // frames after a switch, once the window has finished animating.
            if (settleFrames > 0 && --settleFrames == 0 && IsFullScreen)
            {
                var d = Screen.mainWindowDisplayInfo;
                if (d.width > 0 && d.height > 0 &&
                    Mathf.Abs((float)Screen.width / Screen.height - (float)d.width / d.height) > 0.01f)
                    Screen.SetResolution(d.width, d.height, Screen.fullScreenMode);
            }
            // A window dragged to a new size is the size it comes back at.
            var size = new Vector2Int(Screen.width, Screen.height);
            if (size != lastSize) { lastSize = size; sizeStableT = Time.unscaledTime; }
            else if (sizeStableT > 0f && Time.unscaledTime - sizeStableT > 1f)
            {
                sizeStableT = 0f;
                if (!IsFullScreen && !pending) DisplaySettings.RememberWindow(size);
            }
            // Moved to a display with another refresh rate: plan the frame rate for it (a 120 Hz plan,
            // vsync 2, would run at 30 on a 60 Hz display). A test run keeps the benchmark's own.
            double hz = DisplaySettings.RefreshHz;
            if (System.Math.Abs(hz - lastHz) > 0.5)
            {
                lastHz = hz;
                if (!DisplaySettings.TestRun) DisplaySettings.ApplyFrameRate();
            }
        }

        static void Log(string when)
        {
            var d = Screen.mainWindowDisplayInfo;
            Debug.Log($"[StarForge] screen {when}: mode {Screen.fullScreenMode}, {Screen.width}x{Screen.height} " +
                      $"(aspect {(float)Screen.width / Mathf.Max(1, Screen.height):0.000}), display {d.width}x{d.height} " +
                      $"(aspect {(float)d.width / Mathf.Max(1, d.height):0.000}), current {Screen.currentResolution.width}x{Screen.currentResolution.height} " +
                      $"@{DisplaySettings.RefreshHz:0.##} Hz, work area {d.workArea}, rendering {Display.main.renderingWidth}x{Display.main.renderingHeight}, " +
                      $"safe area {Screen.safeArea}, vsync {QualitySettings.vSyncCount}, cap {Application.targetFrameRate}");
        }

        IEnumerator SelfTest()
        {
            yield return new WaitForSecondsRealtime(3f);
            Log("start");
            for (int i = 0; i < 4; i++)
            {
                Toggle();
                yield return new WaitForSecondsRealtime(3f);
                Log($"after toggle {i + 1}");
            }
            Application.Quit();
        }
    }
}
