// QuietCost.cs — what a frame costs, measured with no window and beside anybody's work: -batchmode -sfquiet.
//
//     Quenchstone -batchmode -sfquiet <switch|none|build|look> -sfquietout <abs csv> [-sfholdscale 0.75] [-sfquietfights]
//         [-sfquietside 0|1 -sfquietturn <abs file>] [-sfquietviews wood,home,field,far] [-sflook x,z,zoom]
//         [-sfquietshots <dir>] [-sfquietburst <abs raw>]
//
// A -batchmode player draws nothing by itself, so nothing shows and nothing waits for a display: the frames are asked for,
// into a texture of the display's size, all at one frozen moment of the match. Time is not what is compared, because other
// programs take it: the process's own instructions and its own GPU time are (kept by macOS per process).
// The GPU's clock moves with what else the Mac does, so the two arms alternate in blocks of a fifth of a second: a switch
// on and off, or two builds running at once ("build"), which take turns through a file holding the turn's number. A
// reference drawn in each run does not do (tried: an empty frame, a row of copies): the clock slows it by another share.
// Tools/quiet_cost.py runs it and reads the csv; it leaves out the HUD, pacing, stutters and heat, which the monthly
// full-screen run is for.
#if !QUENCHSTONE_RELEASE
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using StarForge.View;
using StarForge.World;

namespace StarForge.Game
{
    [DefaultExecutionOrder(32000)]   // after everything that queues its draws in LateUpdate
    sealed class QuietCost : MonoBehaviour
    {
        const int Width = 2408, Height = 1506;                 // the MacBook Neo's display, as every fps record
        const int Draws = 6, Warm = 2, FirstWarm = 8;          // counted and uncounted frames a block; uncounted before a sample's first
        const int Blocks = 8;
        const int PlayedBlock = 10, PlayedLead = 3, SettleFrames = 4;
        const float From = 40f, To = 160f, Every = 40f;        // repeated runs of a build play alike this long, then the crowd parts them
        const float FightsFrom = 300f, FightsTo = 480f;

        struct Look { public string name; public Vector2 at; public float zoom; public bool army; }

        GameWorld world;
        RTSCamera rig;
        Action<bool> set;                // null: nothing switched
        string name, outPath, shotDir, burstPath;
        bool build;                      // two builds at once: this one is the arm `side`, 1 "on" (after), 0 "off" (before)
        int side, turn, block;
        FileStream turns;
        readonly List<Look> looks = new List<Look>();
        readonly List<float> times = new List<float>();
        readonly StringBuilder csv = new StringBuilder("t,view,block,what,n,instructions,cycles,gpu_ns,wall_ns\n");
        RenderTexture target;
        Texture2D one, frame;
        int at, look = -1, settle, played, samples, burstFrame = -1;
        FileStream burst;
        readonly long[] before = new long[4], after = new long[4];

        public void Begin(GameWorld w, RTSCamera r, string switchName, Action<bool> onOff, Vector3? spot)
        {
            world = w; rig = r; name = switchName; set = onOff; build = switchName == "build";
            var args = DevFlags.Args;
            string Value(string flag) { int i = Array.IndexOf(args, flag); return i >= 0 && i + 1 < args.Length ? args[i + 1] : null; }
            outPath = Value("-sfquietout"); shotDir = Value("-sfquietshots"); burstPath = Value("-sfquietburst");
            var urp = GraphicsSettings.currentRenderPipeline as UniversalRenderPipelineAsset;
            if (build)
            {
                side = Value("-sfquietside") == "1" ? 1 : 0;
                string file = Value("-sfquietturn");
                if (File.Exists(file)) turns = new FileStream(file, FileMode.Open, FileAccess.ReadWrite, FileShare.ReadWrite, 1);
                else outPath = null;     // refused below
            }
            if (world == null || rig == null || urp == null || !Path.IsPathRooted(outPath ?? "") || !Application.isBatchMode)
            {
                Debug.LogError("[Quiet] needs -batchmode, a match, URP, an absolute -sfquietout and for \"build\" a -sfquietturn file: nothing measured");
                Application.Quit(2);
                enabled = false;
                return;
            }
            // The multisampling of a camera that draws into a texture is the texture's, not the pipeline's.
            target = new RenderTexture(Width, Height, 24, RenderTextureFormat.ARGB32) { name = "Quiet", antiAliasing = Mathf.Max(1, urp.msaaSampleCount) };
            target.Create();
            rig.cam.targetTexture = target;   // what culls by the camera's pixels or shape gets the display's, not the 640x480 of no window

            Vector2 centre = new Vector2(world.MapSize * 0.5f, world.MapSize * 0.5f);
            string views = Value("-sfquietviews");
            void Add(string n, Vector2 p, float zoom) { if (views == null || Array.IndexOf(views.Split(','), n) >= 0) looks.Add(new Look { name = n, at = p, zoom = zoom }); }
            if (spot.HasValue) looks.Add(new Look { name = "spot", at = new Vector2(spot.Value.x, spot.Value.y), zoom = spot.Value.z });
            if (!spot.HasValue || views != null)
            {
                Add("wood", new Vector2(193f, 75f), 30f);   // map 1000's fir wood, the dearest still view on record
                Add("home", MapInfo.Instance.StartPos(0), 45f);
                Add("field", centre, 72f);
                Add("far", centre, 150f);
            }
            for (float t = From; t <= (name == "look" ? From : To); t += Every) times.Add(t);   // "look": pictures alone
            if (Array.IndexOf(args, "-sfquietfights") >= 0) for (float t = FightsFrom; t <= FightsTo; t += Every) times.Add(t);
            if (shotDir != null) Directory.CreateDirectory(shotDir);
            Debug.Log($"[Quiet] {name}: {looks.Count} views at {times.Count} times, {Width}x{Height}, MSAA {target.antiAliasing}x, scale {urp.renderScale:0.00}, preset {QualityController.Current}");
            Fast();
        }

        /// <summary>Before the first scene, as a player's evaluation: that scene's first frame is the match's first step.</summary>
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void PinFirst() { if (Array.IndexOf(DevFlags.Args, "-sfquiet") >= 0) AIEvalRunner.Pin(); }

        /// <summary>The way to the next sample: an evaluation's pinned step, so two runs of a build play alike for a while.</summary>
        static void Fast() { AIEvalRunner.Pin(); Time.timeScale = AIEvalRunner.Speed; }

        /// <summary>A played frame's length, for what is counted and just before a view is drawn.</summary>
        static void Played() { Time.captureDeltaTime = 1f / 60f; Time.timeScale = 1f; }

        void LateUpdate()
        {
            if (!world.running) return;
            if (burstPath != null) { Burst(); return; }
            if (world.winner >= 0) { Finish("the match was over"); return; }
            if (world.time < times[at]) { Fast(); return; }
            Played();
            if (look < 0)
            {
                if (played == 0 && block == 0) Alike();
                if (name != "look" && !PlayedDone()) return;
                look = 0;
                Aim();
                return;
            }
            if (--settle > 0) return;
            Sample(times[at] >= FightsFrom ? "fight" : looks[look].name);
            look++;
            if (look < (times[at] >= FightsFrom ? 1 : looks.Count)) { Aim(); return; }
            look = -1; at++;
            if (at >= times.Count) Finish(null);
            else Fast();
        }

        /// <summary>What the scripts, the animation and the HUD cost a played frame, nothing drawn: blocks of ten frames, the
        /// arms in the order a view's blocks go. True once they are done.</summary>
        bool PlayedDone()
        {
            while (true)
            {
                if (played == 0)
                {
                    while (block < Blocks && !Begin(OnFirst(block) == ((at & 1) == 0))) block++;
                    if (block == Blocks) { block = 0; set?.Invoke(true); return true; }
                }
                if (played == PlayedLead) Before(false);
                if (played < PlayedLead + PlayedBlock) { played++; return false; }
                After(false);
                Row("match", block, OnFirst(block) == ((at & 1) == 0) ? "on" : "off", PlayedBlock);
                End();
                played = 0; block++;
            }
        }

        /// <summary>The next block's arm is up: a switch is set; the other build's block is left to it (false), one's own waited for.</summary>
        bool Begin(bool on)
        {
            if (!build) { set?.Invoke(on); return true; }
            if (on != (side == 1)) { turn++; return false; }
            for (int naps = 0; Turn() != turn; naps++)
            {
                if (naps > 20000) { Debug.LogError("[Quiet] the other build does not take its turn"); Application.Quit(3); enabled = false; throw new TimeoutException("[Quiet] no turn"); }
                Thread.Sleep(1);
            }
            return true;
        }

        void End()
        {
            if (!build) return;
            turns.Position = 0;
            turns.Write(BitConverter.GetBytes(++turn), 0, 4);
            turns.Flush();
        }

        readonly byte[] turnBytes = new byte[4];
        int Turn() { turns.Position = 0; return turns.Read(turnBytes, 0, 4) == 4 ? BitConverter.ToInt32(turnBytes, 0) : -1; }

        /// <summary>What the match is at this moment: two builds whose lines differ no longer play the same one.</summary>
        void Alike()
        {
            double sum = 0;
            foreach (var u in world.units) sum += Math.Round(u.pos.x * 10f) + Math.Round(u.pos.y * 10f) * 3 + Math.Round(u.hp) * 7;
            csv.Append(string.Format(CultureInfo.InvariantCulture, "# at {0:0}: {1} units, {2:0}\n", times[at], world.units.Count, sum));
        }

        /// <summary>a b b a b a a b: whatever creeps up falls on both arms.</summary>
        static bool OnFirst(int block) => block == 0 || block == 3 || block == 5 || block == 6;

        void Aim()
        {
            settle = SettleFrames;
            if (times[at] >= FightsFrom) rig.Snap(BenchmarkRunner.ArmyCentre(world), 45f, 72f);
            else rig.Snap(looks[look].at, 45f, looks[look].zoom);
        }

        void Sample(string view)
        {
            // The next sample and the next moment's same view begin with the other arm.
            bool first = ((at + look) & 1) == 0, warm = false;
            if (name == "look") for (int i = 0; i < FirstWarm; i++) Draw();
            else for (int b = 0; b < Blocks; b++)
            {
                bool on = OnFirst(b) == first;
                if (!Begin(on)) continue;
                if (!warm) for (int i = 0; i < FirstWarm; i++) Draw();
                warm = true;
                Block(view, b, on ? "on" : "off");
                End();
            }
            set?.Invoke(true);
            samples++;
            if (shotDir != null && (at == 0 || view == "fight")) Shot(Path.Combine(shotDir, $"{view}_{times[at]:0}.png"));
        }

        void Block(string view, int block, string what)
        {
            for (int i = 0; i < Warm; i++) Draw();
            Sync(); Before(true);
            for (int i = 0; i < Draws; i++) Draw();
            Sync(); After(true);
            Row(view, block, what, Draws);
        }

        void Row(string view, int block, string what, int n) => csv.Append(string.Format(CultureInfo.InvariantCulture,
            "{0:0},{1},{2},{3},{4},{5},{6},{7},{8}\n", times[at], view, block, what, n, after[0] - before[0], after[1] - before[1], after[2] - before[2], after[3] - before[3]));

        void Draw() => RenderPipeline.SubmitRenderRequest(rig.cam, new UniversalRenderPipeline.SingleCameraRequest { destination = target });

        /// <summary>Waits until the GPU has drawn everything asked for: a read of one pixel.</summary>
        void Sync()
        {
            if (one == null) one = new Texture2D(1, 1, TextureFormat.RGB24, false);
            var was = RenderTexture.active;
            RenderTexture.active = target;
            one.ReadPixels(new Rect(0, 0, 1, 1), 0, 0, false);
            RenderTexture.active = was;
        }

        void Grab(Rect from)
        {
            if (frame == null || frame.width != (int)from.width || frame.height != (int)from.height) frame = new Texture2D((int)from.width, (int)from.height, TextureFormat.RGB24, false);
            var was = RenderTexture.active;
            RenderTexture.active = target;
            frame.ReadPixels(from, 0, 0, false);
            RenderTexture.active = was;
        }

        void Shot(string path) { Draw(); Grab(new Rect(0, 0, Width, Height)); File.WriteAllBytes(path, frame.EncodeToPNG()); }

        /// <summary>-sfquietburst: sixty consecutive played frames of the first view, the camera still, in -sfburst's format
        /// (Tools/analyse_burst.py): its middle 1408x880 after upscaling.</summary>
        void Burst()
        {
            const int w = 1408, h = 880, frames = 60;
            if (world.time < From) { Fast(); return; }
            Played();
            if (burstFrame < 0) { if (settle == 0) { settle = 90; rig.Snap(looks[0].at, 45f, looks[0].zoom); } if (--settle > 1) return; }
            Draw();
            if (++burstFrame == 0) { Shot(Path.ChangeExtension(burstPath, ".png")); burst = new FileStream(burstPath, FileMode.Create); foreach (int v in new[] { w, h, frames }) burst.Write(BitConverter.GetBytes(v), 0, 4); }
            Grab(new Rect((Width - w) / 2, (Height - h) / 2, w, h));
            var rgb = frame.GetRawTextureData();
            burst.Write(rgb, 0, w * h * 3);
            if (burstFrame < frames - 1) return;
            burst.Dispose();
            Finish(null);
        }

        void Finish(string early)
        {
            enabled = false;
            turns?.Dispose();
            var urp = GraphicsSettings.currentRenderPipeline as UniversalRenderPipelineAsset;
            string head = string.Format(CultureInfo.InvariantCulture, "# {0}; {1} samples; {2}; build {3}; map {4}; {5}x{6}, MSAA {7}x, scale {8:0.00}, preset {9}; {10}\n",
                name, samples, early ?? "complete", Application.buildGUID, MapRuntimeSeed(), Width, Height, target.antiAliasing, urp.renderScale, QualityController.Current, SystemInfo.graphicsDeviceName);
            File.WriteAllText(outPath, head + csv);
            Debug.Log("[Quiet] " + head.Trim());
            Application.Quit(0);
        }

        static string MapRuntimeSeed() => MatchSettings.mapSeed.ToString(CultureInfo.InvariantCulture);

        static long Now() => (long)(System.Diagnostics.Stopwatch.GetTimestamp() * (1e9 / System.Diagnostics.Stopwatch.Frequency));

        // The wait for the GPU's books costs instructions of its own: it stays outside what is counted.
        void Before(bool gpu) { before[2] = gpu ? GpuSettled() : 0; Counters(before); before[3] = Now(); }
        void After(bool gpu) { after[3] = Now(); Counters(after); after[2] = gpu ? GpuSettled() : 0; }

#if UNITY_STANDALONE_OSX
        const string IOKit = "/System/Library/Frameworks/IOKit.framework/IOKit", CF = "/System/Library/Frameworks/CoreFoundation.framework/CoreFoundation";
        [DllImport("/usr/lib/libSystem.B.dylib")] static extern int proc_pid_rusage(int pid, int flavor, ulong[] info);
        [DllImport("/usr/lib/libSystem.B.dylib")] static extern int getpid();
        [DllImport(IOKit)] static extern IntPtr IOServiceMatching(string name);
        [DllImport(IOKit)] static extern uint IOServiceGetMatchingService(uint port, IntPtr matching);
        [DllImport(IOKit)] static extern int IORegistryEntryGetChildIterator(uint entry, string plane, out uint iterator);
        [DllImport(IOKit)] static extern uint IOIteratorNext(uint iterator);
        [DllImport(IOKit)] static extern int IOObjectRelease(uint o);
        [DllImport(IOKit)] static extern IntPtr IORegistryEntryCreateCFProperty(uint entry, IntPtr key, IntPtr allocator, uint options);
        [DllImport(CF)] static extern IntPtr CFStringCreateWithCString(IntPtr allocator, string s, uint encoding);
        [DllImport(CF)] [return: MarshalAs(UnmanagedType.I1)] static extern bool CFStringGetCString(IntPtr s, byte[] into, IntPtr size, uint encoding);
        [DllImport(CF)] static extern IntPtr CFArrayGetCount(IntPtr array);
        [DllImport(CF)] static extern IntPtr CFArrayGetValueAtIndex(IntPtr array, IntPtr i);
        [DllImport(CF)] static extern IntPtr CFDictionaryGetValue(IntPtr dictionary, IntPtr key);
        [DllImport(CF)] [return: MarshalAs(UnmanagedType.I1)] static extern bool CFNumberGetValue(IntPtr number, IntPtr type, out long value);
        [DllImport(CF)] static extern void CFRelease(IntPtr o);
        const uint Utf8 = 0x08000100;

        readonly ulong[] usage = new ulong[96];
        readonly byte[] creator = new byte[128];
        uint accelerator;
        IntPtr creatorKey, usageKey, timeKey;
        string mine;

        /// <summary>rusage_info_v6 (sys/resource.h): the uuid is two words, ri_instructions word 31, ri_cycles word 32.</summary>
        void Counters(long[] into)
        {
            if (proc_pid_rusage(getpid(), 6, usage) != 0) throw new InvalidOperationException("proc_pid_rusage failed");
            into[0] = (long)usage[31];
            into[1] = (long)usage[32];
        }

        /// <summary>The GPU time macOS has booked to this process, in ns: the sum over its connections to the GPU's driver.</summary>
        long Gpu()
        {
            if (accelerator == 0)
            {
                accelerator = IOServiceGetMatchingService(0, IOServiceMatching("IOAccelerator"));
                creatorKey = CFStringCreateWithCString(IntPtr.Zero, "IOUserClientCreator", Utf8);
                usageKey = CFStringCreateWithCString(IntPtr.Zero, "AppUsage", Utf8);
                timeKey = CFStringCreateWithCString(IntPtr.Zero, "accumulatedGPUTime", Utf8);
                mine = $"pid {getpid()},";
            }
            long sum = 0;
            if (IORegistryEntryGetChildIterator(accelerator, "IOService", out uint clients) != 0) return 0;
            for (uint c = IOIteratorNext(clients); c != 0; c = IOIteratorNext(clients))
            {
                IntPtr who = IORegistryEntryCreateCFProperty(c, creatorKey, IntPtr.Zero, 0);
                bool ours = who != IntPtr.Zero && CFStringGetCString(who, creator, (IntPtr)creator.Length, Utf8) && Encoding.UTF8.GetString(creator, 0, mine.Length) == mine;
                if (who != IntPtr.Zero) CFRelease(who);
                IntPtr used = ours ? IORegistryEntryCreateCFProperty(c, usageKey, IntPtr.Zero, 0) : IntPtr.Zero;
                if (used != IntPtr.Zero)
                {
                    for (long i = 0; i < (long)CFArrayGetCount(used); i++)
                    {
                        IntPtr n = CFDictionaryGetValue(CFArrayGetValueAtIndex(used, (IntPtr)i), timeKey);
                        if (n != IntPtr.Zero && CFNumberGetValue(n, (IntPtr)4, out long ns)) sum += ns;
                    }
                    CFRelease(used);
                }
                IOObjectRelease(c);
            }
            IOObjectRelease(clients);
            return sum;
        }
#else
        void Counters(long[] into) => throw new PlatformNotSupportedException("-sfquiet reads macOS's own counters");
        long Gpu() => 0;
#endif

        /// <summary>The driver books the time some command buffers late: read until it has stood still for 3 ms (40 at most).
        /// Not by sleeping: at low priority a 1 ms sleep takes many, and an idle GPU lowers its clock.</summary>
        long GpuSettled()
        {
            long was = Gpu(), start = Now(), since = start;
            while (Now() - since < 3000000 && Now() - start < 40000000)
            {
                Thread.SpinWait(2000);
                long now = Gpu();
                if (now == was) continue;
                was = now; since = Now();
            }
            return was;
        }
    }
}
#endif
