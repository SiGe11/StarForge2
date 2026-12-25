// DisplaySettings.cs — the Display tab's choices, kept in PlayerPrefs: full-screen resolution,
// window size, full screen or window, frame-rate limit, vsync and interface size. Unity saves
// full screen or window too, but also a test run's forced full screen at its quit, so the
// player's own choice is kept here and put back at launch (DisplayModes).
//
// The game runs on Macs and PCs other than the Neo, so nothing here may assume its 60 Hz,
// 16:10 panel: the resolution lists come from the display in use, and the frame budget
// (AdaptiveResolution) from the refresh and the cap actually in force. On a 120 Hz panel the
// budget used to be one refresh, 8.3 ms, so nearly every frame counted as missed and the
// render scale sat at its floor all match.
//
// A test run of the built player (-sfbench, -sfgallery, -sfburst, -sfshot, -sfscreentest)
// ignores everything saved here, as the benchmark ignores a saved quality preset: a frame
// cap or interface size picked in Settings must never reach a measurement.
using System;
using System.Collections.Generic;
using Unity.Scripting.LifecycleManagement;
using UnityEngine;

namespace StarForge.View
{
    // Statics reset at every play entry and exit (domain reload off).
    [AutoStaticsCleanup]
    public static partial class DisplaySettings
    {
        const string CapKey = "sf_fps_cap", VsyncKey = "sf_vsync", UiKey = "sf_ui_size",
                     FsWKey = "sf_fs_w", FsHKey = "sf_fs_h", WinWKey = "sf_win_w", WinHKey = "sf_win_h",
                     ModeKey = "sf_mode";

        public enum FrameCap { Fps30, Fps60, Display, Unlimited }

        public static readonly float[] UiSizes = { 0.8f, 0.9f, 1f };
        public static readonly string[] UiSizeNames = { "80%", "90%", "100%" };

        static readonly string[] TestFlags = { "-sfbench", "-sfgallery", "-sfgalleryquick", "-sfburst", "-sfshot", "-sfscreentest", "-sfeval", "-sfleague", "-sfquiet", "-sflab" };
        [NoAutoStaticsCleanup] static int testRun = -1;

        /// <summary>A built player's test run: saved display choices are ignored (defaults instead).</summary>
        public static bool TestRun
        {
            get
            {
                if (testRun < 0)
                {
                    testRun = 0;
                    if (!Application.isEditor)
                    {
                        var args = StarForge.Game.DevFlags.Args;
                        foreach (var f in TestFlags) if (Array.IndexOf(args, f) >= 0) testRun = 1;
                    }
                }
                return testRun == 1;
            }
        }

        /// <summary>The command line set the window itself (-screen-width, -screen-height,
        /// -screen-fullscreen): a windowed gallery or shot run keeps what it asked for.</summary>
        public static bool ScreenFromCommandLine
        {
            get
            {
                foreach (var a in Environment.GetCommandLineArgs())
                    if (a == "-screen-width" || a == "-screen-height" || a == "-screen-fullscreen") return true;
                return false;
            }
        }

        public static FrameCap Cap
        {
            get => TestRun ? FrameCap.Fps60 : (FrameCap)Mathf.Clamp(PlayerPrefs.GetInt(CapKey, (int)FrameCap.Fps60), 0, 3);
            set { PlayerPrefs.SetInt(CapKey, (int)value); ApplyFrameRate(); }
        }

        public static bool VSync
        {
            get => TestRun || PlayerPrefs.GetInt(VsyncKey, 1) != 0;
            set { PlayerPrefs.SetInt(VsyncKey, value ? 1 : 0); ApplyFrameRate(); }
        }

        /// <summary>Multiplies the interface's size. 1 is the largest that fits every screen shape
        /// (the panel keeps at least its 1820x1080 reference in view: SF_PanelSettings, Expand).</summary>
        public static float UiSize
        {
            get => TestRun ? 1f : Mathf.Clamp(PlayerPrefs.GetFloat(UiKey, 1f), UiSizes[0], 1f);
            set { PlayerPrefs.SetFloat(UiKey, Mathf.Clamp(value, UiSizes[0], 1f)); DisplayModes.ApplyUiSize(); }
        }

        public static double RefreshHz
        {
            get
            {
                if (TestRefreshHz > 1.0) return TestRefreshHz;
                double hz = Screen.currentResolution.refreshRateRatio.value;
                return hz > 1.0 ? hz : 60.0;
            }
        }

        /// <summary>A trial's stand-in display rate (0 = the real one): ResolutionTrials.AdaptiveClimb feeds the
        /// controller a 144 or 75 Hz panel's frames. Cleared by the trial and at every play entry.</summary>
        public static double TestRefreshHz;


        public static string CapName(FrameCap c) => c switch
        {
            FrameCap.Fps30 => "30",
            FrameCap.Fps60 => "60",
            FrameCap.Display => $"DISPLAY ({RefreshHz:0} HZ)",
            _ => "UNLIMITED",
        };

        /// <summary>Puts the frame-rate limit and vsync in force. GameBootstrap calls it at every scene
        /// start; a benchmark or evaluation sets its own afterwards. At 60 Hz with the default 60 cap this
        /// is exactly what a match always ran with (vsync 1, targetFrameRate 60).</summary>
        public static void ApplyFrameRate()
        {
            Plan(RefreshHz, Cap, VSync, out int vsync, out int target);
            // The Editor keeps its own vsync: a QualitySettings value set in play is saved into the
            // project's quality settings.
            if (!Application.isEditor) QualitySettings.vSyncCount = vsync;
            Application.targetFrameRate = target;
        }

        /// <summary>What a cap means on a display of <paramref name="hz"/>. With vsync the picture never
        /// tears: frames show every n-th refresh, n the slowest whole fraction of the refresh still at or
        /// above the cap (at most every fourth): 60 on 120 Hz is every second refresh; on 144 Hz no
        /// fraction makes 60, so 72; on 75 or 90 Hz every refresh. targetFrameRate stays at the cap: Unity
        /// ignores it while vSyncCount is set, but FrameBudgetMs reads it, so dynamic resolution aims at the
        /// cap on any panel, as on the Neo (aimed at 90 Hz's 11 ms it gave up pixels the Neo keeps; the
        /// user's design: 35 fps is enough, the rest goes into pixels). Unity's Metal player is reported to pace vsync 2
        /// a little unevenly (unmeasured here). Vsync off: the limiter at the cap, the display's rate, or none.
        /// (A limiter under vsync off with a cap on a 144 Hz panel tore while the row read ON.)</summary>
        public static void Plan(double hz, FrameCap capChoice, bool vsyncOn, out int vsync, out int target)
        {
            int cap = capChoice switch { FrameCap.Fps30 => 30, FrameCap.Fps60 => 60, FrameCap.Display => 0, _ => -1 };
            if (vsyncOn)
            {
                if (cap <= 0 || cap >= hz - 0.5) { vsync = 1; target = cap > 0 ? cap : -1; return; }
                int n = 1;
                while (n < 4 && hz / (n + 1) >= cap * 0.95) n++;
                vsync = n;
                target = cap;   // ignored by Unity under vsync, but the frame budget (the resolution's aim) is the cap's
                return;
            }
            vsync = 0;
            target = cap > 0 ? cap : cap == 0 ? Mathf.RoundToInt((float)hz) : -1;
        }

        /// <summary>The frame interval a match aims at, in ms: the vsync interval or the cap, whichever is
        /// longer; <paramref name="refreshMs"/> is one display refresh.</summary>
        public static float FrameBudgetMs(out float refreshMs)
        {
            refreshMs = (float)(1000.0 / RefreshHz);
            return Budget(refreshMs, QualitySettings.vSyncCount, Application.targetFrameRate);
        }

        public static float Budget(float refreshMs, int vsyncCount, int targetFps)
        {
            float b = refreshMs * Mathf.Max(1, vsyncCount);
            if (targetFps > 0) b = Mathf.Max(b, 1000f / targetFps);
            return b;
        }

        /// <summary>How long a vsynced frame may run before it counts as missed: one and a half budgets
        /// (25 ms at 60 Hz, as always), moved to the nearest half refresh where that lands within a
        /// quarter of a whole number of refreshes, a frame length the display shows often (120 Hz with a
        /// 60 cap: 25 ms is three refreshes, so noise would split those frames; 29.2 counts a frame shown
        /// for two 60 Hz refreshes, as at 60 Hz). Nearest, not up: on 75 Hz 25 ms is 1.875 refreshes, and
        /// rounding up to 2.5 let 26.7 ms frames (37.5 fps) through as on time; 20 ms counts them, as a
        /// 60 Hz panel counts a frame that missed one refresh.</summary>
        public static float MissThresholdMs(float budgetMs, float refreshMs)
        {
            float t = budgetMs * 1.5f;
            float steps = t / refreshMs;
            float r = Mathf.Round(steps);
            if (Mathf.Abs(steps - r) < 0.25f) t = (steps > r - 0.01f ? r + 0.5f : r - 0.5f) * refreshMs;   // on a whole number: up
            return t;
        }

        // ------------------------------------------------------------ resolutions
        /// <summary>The display the window is on, in pixels.</summary>
        public static Vector2Int DisplaySize()
        {
            var d = Screen.mainWindowDisplayInfo;
            return d.width > 0 && d.height > 0 ? new Vector2Int(d.width, d.height)
                                               : new Vector2Int(Screen.currentResolution.width, Screen.currentResolution.height);
        }

        /// <summary>Full-screen sizes at the display's own shape, smallest first, the display's own last.
        /// Other shapes are left out: full screen fills the display, and DisplayModes puts a stretched
        /// shape back. Several refresh rates of one size count once.</summary>
        public static List<Vector2Int> FullScreenSizes()
        {
            var d = DisplaySize();
            float aspect = (float)d.x / d.y;
            var list = new List<Vector2Int>();
            foreach (var r in Screen.resolutions)
            {
                if (r.width < 1024 || r.height < 576 || r.width > d.x || r.height > d.y) continue;
                if (Mathf.Abs((float)r.width / r.height - aspect) > aspect * 0.02f) continue;
                var v = new Vector2Int(r.width, r.height);
                if (!list.Contains(v)) list.Add(v);
            }
            if (!list.Contains(d)) list.Add(d);
            list.Sort((a, b) => (a.x * a.y).CompareTo(b.x * b.y));
            return list;
        }

        // Common window sizes, several shapes on purpose: a window is how another Mac's or a PC's
        // screen is tried on the Neo (4:3, 5:4, 16:9, 16:10, 21:9).
        static readonly Vector2Int[] CommonWindows =
        {
            new Vector2Int(1024, 768), new Vector2Int(1280, 720), new Vector2Int(1280, 800), new Vector2Int(1280, 1024),
            new Vector2Int(1366, 768), new Vector2Int(1440, 900), new Vector2Int(1600, 900), new Vector2Int(1680, 1050),
            new Vector2Int(1920, 1080), new Vector2Int(1920, 1200), new Vector2Int(2048, 1152), new Vector2Int(2560, 1080),
            new Vector2Int(2560, 1440), new Vector2Int(2560, 1600), new Vector2Int(2880, 1800), new Vector2Int(3200, 1800),
            new Vector2Int(3440, 1440), new Vector2Int(3840, 2160),
        };

        /// <summary>Window sizes that fit the display's work area with room for a title bar.</summary>
        public static List<Vector2Int> WindowSizes()
        {
            var d = DisplaySize();
            var wa = Screen.mainWindowDisplayInfo.workArea;
            int maxW = wa.width > 0 ? wa.width : d.x;
            int maxH = wa.height > 0 ? wa.height : d.y;
            maxH -= Mathf.RoundToInt(maxH * 0.035f);   // the title bar
            var list = new List<Vector2Int>();
            foreach (var s in CommonWindows) if (s.x <= maxW && s.y <= maxH) list.Add(s);
            if (list.Count == 0) list.Add(new Vector2Int(Mathf.Min(1280, maxW), Mathf.Min(720, maxH)));
            return list;
        }

        /// <summary>The full-screen size to use: the one picked, if this display still offers it, else the display's own.</summary>
        public static Vector2Int FullScreenTarget()
        {
            var d = DisplaySize();
            if (TestRun) return d;
            var want = new Vector2Int(PlayerPrefs.GetInt(FsWKey, 0), PlayerPrefs.GetInt(FsHKey, 0));
            return want.x > 0 && FullScreenSizes().Contains(want) ? want : d;
        }

        /// <summary>The window size to use: the last one picked or dragged, if it fits, else 80% of the display.</summary>
        public static Vector2Int WindowTarget()
        {
            var d = DisplaySize();
            var w = new Vector2Int(PlayerPrefs.GetInt(WinWKey, 0), PlayerPrefs.GetInt(WinHKey, 0));
            if (w.x < 640 || w.y < 400 || w.x > d.x || w.y > d.y)
                w = new Vector2Int(Mathf.RoundToInt(d.x * 0.8f), Mathf.RoundToInt(d.y * 0.8f));
            return w;
        }

        public static void RememberFullScreen(Vector2Int s)
        {
            PlayerPrefs.SetInt(FsWKey, s.x);
            PlayerPrefs.SetInt(FsHKey, s.y);
        }

        /// <summary>Full screen (1) or a window (0) as the player last chose it, -1 if never; ignored in a test run.</summary>
        public static int ChosenMode => TestRun ? -1 : PlayerPrefs.GetInt(ModeKey, -1);

        public static void RememberMode(bool fullScreen)
        {
            if (!TestRun) PlayerPrefs.SetInt(ModeKey, fullScreen ? 1 : 0);
        }

        public static void RememberWindow(Vector2Int s)
        {
            if (TestRun) return;   // a windowed gallery must not become the player's window
            PlayerPrefs.SetInt(WinWKey, s.x);
            PlayerPrefs.SetInt(WinHKey, s.y);
        }

        /// <summary>Everything back to how the game came: native full screen, 60 fps with vsync, full-size interface.</summary>
        public static void ResetAll()
        {
            foreach (var k in new[] { CapKey, VsyncKey, UiKey, FsWKey, FsHKey, WinWKey, WinHKey, ModeKey }) PlayerPrefs.DeleteKey(k);
            PlayerPrefs.Save();
            ApplyFrameRate();
            DisplayModes.ApplyUiSize();
        }
    }
}
