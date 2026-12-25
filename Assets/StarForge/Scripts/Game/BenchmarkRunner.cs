// BenchmarkRunner.cs — command-line benchmark for the built player, the
// counterpart of the original's `--bench`:
//
//     Quenchstone.app/Contents/MacOS/Quenchstone -sfbench 120 [-sfbenchout /tmp/bench.txt] [-sfshot /tmp/shot.png] [-sfshotat 90]
//         [-sfquality high|balanced|battery] [-sfburst /tmp/burst.raw] [-sfburstat 20] [-sfburstframes 60] [-sfburstzoom 150]
//         [-sfburstbase]
//
// Plays an AI-vs-AI match with vsync off, the camera tracking the fighting,
// and after a warm-up records frame times, then writes average / percentile
// frame times, entity counts and the adaptive render scale, and quits.
//
// -sfburst holds the camera still and records consecutive final frames (the
// centre 1408x880 pixels, after upscaling) for shimmer analysis: a 12-byte
// header of width, height and frame count (int32), then RGB rows bottom-up per
// frame. The first full frame is saved alongside as a PNG. -sfburstbase holds it on
// the player's base as the gallery's base close-up frames it (the Diggers' tread
// marks, which the fighting the camera follows never shows).
//
// -sfgallery <dir> takes the same set of screenshots every run, for comparing
// art changes: the player's base close and mid, an ore field, a shore with
// plants, a grove before, during and after it is set alight, and the whole map
// early on (on the fixed seed), then the first big fire-fight close and mid.
// -sfgalleryquick stops after the early set.
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using StarForge.Sim;
using StarForge.View;
using StarForge.World;

namespace StarForge.Game
{
    [DefaultExecutionOrder(-70)]
    public sealed class BenchmarkRunner : MonoBehaviour
    {
        const float Warmup = 8f;

        bool active;
        float seconds = 120f;
        string outPath, shotPath;
        float shotAt = -1f;   // seconds after warm-up; default is the middle of the run
        bool shotTaken;
        string burstPath;
        float burstAt = -1f;
        int burstFrames = 60;
        float burstZoom = -1f;
        bool burstBase;
        bool burstStarted, burstRunning, holdCamera;
        string catchStallPath;
        bool warmed;
        double sight0, lines0;   // the tactical costs at the warm-up's end: they are summed from the match's start
        // -sfvegprobe [zoom]: the camera held on the densest wood for the whole run (grass,
        // trees and their shadows filling the view), for costing vegetation changes.
        float vegProbe;
        // -sflook x,z[,zoom]: the camera held on that spot of the map for the whole run,
        // so -sfshot or -sfburst photographs any place on a seed (a gallery log line
        // gives a shot's "focus"). Without a gallery; after -sfvegprobe it wins.
        bool lookSet;
        Vector2 lookAt;
        float lookZoom = 40f;
        int rigProbe = -1;
        bool rigProbeRigid, rigProbePoses, rigProbeFollow, rigProbeFreeze;
        SoldierRigProbe rigProbeOn;
        // -sfmechdeath [stand]: a Mech of team 0 killed in view every 45 s (MechDeathProbe); stand = no kill.
        int mechDeath;
        MechDeathProbe mechDeathOn;
        string galleryDir;
        bool galleryQuick;
        // -sfskipto mech|<match s>: the match's start played as an evaluation plays (8x, pinned step, nothing drawn),
        // the warm-up and the measuring only from there. mech: once each side's Mech is down (or lost), 900 s at most.
        const float SkipCap = 900f;
        const float SkipSettle = 12f;   // added to the warm-up after it: the resolution controller starts at full scale under a late match's load
        float skipTo = -1f, skipFrom;
        bool skipMech, skipping;
        string skipNote;
        readonly List<(Camera cam, int mask)> skipMasks = new List<(Camera, int)>();
        AdaptiveResolution skipAdaptive;
        // -sfab <switch>[,<block s>]: a live switch turned on and off through the run in blocks (on off off on ...), so
        // both arms share the match and the heat. "none" switches nothing: the method's own noise.
        // The render scale is held (-sfholdscale, else AbScale): the controller answers over seconds, so a cost would move
        // to the scale and leak into the other arm's blocks, and the ms line read 0 for it.
        const float AbSettle = 1f;   // of each block, not counted: frames in flight and the switch's own cost
        const float AbScale = 0.75f;
        const int AbMinPairs = 8;
        string abName;
        string quiet;   // -sfquiet <switch|none|build>: QuietCost measures with no window; this run only sets the match up
        float abBlock = 10f;
        int abNow = -1;
        readonly List<double> abMs = new List<double>(), abScale = new List<double>();
        readonly List<int> abFrames = new List<int>();
        Dictionary<string, Action<bool>> abSwitches;
        Dictionary<string, Action<bool>> AbSwitches => abSwitches ??= new Dictionary<string, Action<bool>>
        {
            ["none"] = _ => { },
            // A cost that must show, the method's other control: the held scale against 0.8 of it (0.64 of the pixels).
            ["scale"] = on => { if (GraphicsSettings.currentRenderPipeline is UniversalRenderPipelineAsset u) u.renderScale = holdScale * (on ? 1f : 0.8f); },
            ["markers"] = on => FXDirector.MarkersForce = on ? -1 : 0,
            // A small cost and a middling one with a known truth, for the windowless check's own controls (QuietCost).
            ["scale3"] = on => { if (GraphicsSettings.currentRenderPipeline is UniversalRenderPipelineAsset u) u.renderScale = holdScale * (on ? 1f : 0.97f); },
            ["shadows"] = on => { if (GraphicsSettings.currentRenderPipeline is UniversalRenderPipelineAsset u) u.shadowDistance = on ? 150f : 75f; },
            // The soldiers' aim and arms over the walk, and the rigged falls (backlog 25, 26), against the look before them.
            ["soldiers"] = on => SoldierRigView.OldLook = !on,
        };
        float start;
        readonly List<float> frames = new List<float>(20000);
        int maxEntities, maxProjectiles, maxCapes, maxClothCapes;
        float minScale = 1f;
        Vector3 musicSum;
        int musicFrames;
        float combatMusicTime;
        AudioDirector audioDirector;
        GameWorld world;
        RTSCamera rig;

        void Awake()
        {
            var args = DevFlags.Args;
            for (int i = 0; i < args.Length; i++)
            {
                if (args[i] == "-sfbench")
                {
                    active = true;
                    if (i + 1 < args.Length && float.TryParse(args[i + 1], System.Globalization.NumberStyles.Float,
                            System.Globalization.CultureInfo.InvariantCulture, out float s)) seconds = s;
                }
                else if (args[i] == "-sfbenchout" && i + 1 < args.Length) outPath = args[i + 1];
                else if (args[i] == "-sfshot" && i + 1 < args.Length) shotPath = args[i + 1];
                else if (args[i] == "-sfshotat" && i + 1 < args.Length &&
                         float.TryParse(args[i + 1], System.Globalization.NumberStyles.Float,
                             System.Globalization.CultureInfo.InvariantCulture, out float at)) shotAt = at;
                else if (args[i] == "-sfshadows" && i + 1 < args.Length && float.TryParse(args[i + 1], System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out float sd)) QualityController.ShadowOverride = sd;
                else if (args[i] == "-sfminscale" && i + 1 < args.Length && float.TryParse(args[i + 1], System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out float ms)) QualityController.MinScaleOverride = ms;
                else if (args[i] == "-sfmisshigh" && i + 1 < args.Length && float.TryParse(args[i + 1], System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out float mh)) QualityController.MissHighOverride = mh;
                else if (args[i] == "-sfmisslow" && i + 1 < args.Length && float.TryParse(args[i + 1], System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out float ml)) QualityController.MissLowOverride = ml;
                else if (args[i] == "-sfholdscale" && i + 1 < args.Length && float.TryParse(args[i + 1], System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out float hs)) holdScale = hs;
                else if (args[i] == "-sfdensity" && i + 1 < args.Length && float.TryParse(args[i + 1], System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out float dn)) QualityController.DensityOverride = dn;
                else if (args[i] == "-sfquality" && i + 1 < args.Length &&
                         Enum.TryParse(args[i + 1], true, out SFQuality q)) QualityController.Override = q;
                else if (args[i] == "-sfburst" && i + 1 < args.Length) burstPath = args[i + 1];
                else if (args[i] == "-sfburstat" && i + 1 < args.Length &&
                         float.TryParse(args[i + 1], System.Globalization.NumberStyles.Float,
                             System.Globalization.CultureInfo.InvariantCulture, out float bat)) burstAt = bat;
                else if (args[i] == "-sfburstframes" && i + 1 < args.Length &&
                         int.TryParse(args[i + 1], out int bf)) burstFrames = Mathf.Max(3, bf);
                else if (args[i] == "-sfgallery" && i + 1 < args.Length) { galleryDir = args[i + 1]; active = true; }
                else if (args[i] == "-sfgalleryquick") galleryQuick = true;
                else if (args[i] == "-sfskipto" && i + 1 < args.Length)
                {
                    skipMech = args[i + 1] == "mech";
                    if (skipMech) skipTo = SkipCap;
                    else if (!float.TryParse(args[i + 1], System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out skipTo) || skipTo <= 0f)
                    {
                        skipTo = -1f;
                        Debug.LogError($"[Benchmark] -sfskipto {args[i + 1]}: neither mech nor seconds; nothing skipped");
                    }
                }
                else if (args[i] == "-sfab" && i + 1 < args.Length)
                {
                    string[] ab = args[i + 1].Split(',');
                    abName = ab[0];
                    if (ab.Length > 1 && float.TryParse(ab[1], System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out float abS))
                        abBlock = Mathf.Max(3f * AbSettle, abS);
                    if (AbSwitches.ContainsKey(abName)) { if (holdScale <= 0f) holdScale = AbScale; }
                    else Debug.LogError($"[Benchmark] -sfab {abName}: no such switch ({string.Join(", ", AbSwitches.Keys)})");
                }
                else if (args[i] == "-sfquiet" && i + 1 < args.Length)
                {
                    quiet = args[i + 1];
                    active = true;
                    if (holdScale <= 0f) holdScale = AbScale;
                }
                else if (args[i] == "-sfburstbase") burstBase = true;
                else if (args[i] == "-sfvegprobe")
                {
                    vegProbe = 55f;
                    if (i + 1 < args.Length && float.TryParse(args[i + 1], System.Globalization.NumberStyles.Float,
                                                              System.Globalization.CultureInfo.InvariantCulture, out float vz) && vz > 5f) vegProbe = vz;
                }
                else if (args[i] == "-sflook" && i + 1 < args.Length)
                {
                    string[] lp = args[i + 1].Split(',');
                    var inv = System.Globalization.CultureInfo.InvariantCulture;
                    var num = System.Globalization.NumberStyles.Float;
                    if (lp.Length >= 2 && float.TryParse(lp[0], num, inv, out float lx) && float.TryParse(lp[1], num, inv, out float lz))
                    {
                        lookSet = true;
                        lookAt = new Vector2(lx, lz);
                        if (lp.Length >= 3 && float.TryParse(lp[2], num, inv, out float lzoom) && lzoom > 5f) lookZoom = lzoom;
                    }
                    else Debug.LogWarning($"[StarForge] -sflook {args[i + 1]}: not x,z[,zoom]");
                }
                else if (args[i] == "-sfrigprobe" && i + 1 < args.Length && int.TryParse(args[i + 1], out int rp)) rigProbe = rp;
                else if (args[i] == "-sfmechdeath") mechDeath = i + 1 < args.Length && args[i + 1] == "stand" ? 2 : 1;
                else if (args[i] == "-sfrigrigid") rigProbeRigid = true;
                else if (args[i] == "-sfrigfollow") rigProbeFollow = true;
                else if (args[i] == "-sfrigfreeze") rigProbeFreeze = true;
                else if (args[i] == "-sflogshaders") GraphicsSettings.logWhenShaderIsCompiled = true;
                else if (args[i] == "-sfrigposes") rigProbePoses = true;
                else if (args[i] == "-sfcatchstall" && i + 1 < args.Length) catchStallPath = args[i + 1];
                else if (args[i] == "-sfnoresident" && GraphicsSettings.currentRenderPipeline is UniversalRenderPipelineAsset noRd)
                    noRd.gpuResidentDrawerMode = GPUResidentDrawerMode.Disabled;
                else if (args[i] == "-sfburstzoom" && i + 1 < args.Length &&
                         float.TryParse(args[i + 1], System.Globalization.NumberStyles.Float,
                             System.Globalization.CultureInfo.InvariantCulture, out float bz)) burstZoom = bz;
            }
            if (!active)
            {
                if (catchStallPath != null) Debug.LogWarning("[Benchmark] -sfcatchstall needs -sfbench (or -sfgallery): nothing will be sampled");
                enabled = false;
                return;
            }
            if (catchStallPath != null) StallCatcher.Start(catchStallPath);
            // Room for every frame of the run up front: eight lists that all regrew on one frame (~333 s)
            // copied ~1.3 MB and could add a GC and a long frame to the measurement itself.
            int cap = Mathf.Clamp((int)(seconds * 125f), 1024, 200000);
            foreach (var l in new[] { frames, simFrames, tickFrames, brainFrames, cpuMain, cpuRender, gpu, presentWait }) l.Capacity = cap;
            // A test run measures High unless -sfquality says otherwise: a preset saved in Settings
            // (Balanced, Battery) would otherwise carry into every later benchmark and gallery.
            if (QualityController.Override == null) QualityController.Override = SFQuality.High;
            AI.Commander.Suspended = false;   // never a trial's leftover
            AI.Commander.MechGateInBase = false;
            World.MechCore.LegacyBalance = false;
            World.GameWorld.LegacyBreakPick = false;   // the morale trials' A/B switch
            AI.Commander.IgnoreSites = false;
            AI.Commander.RepositionOff = false;   // the blocked-shot trial's A/B switch
            // ...and every other A/B switch of the AI's, as the evaluation runner clears them.
            AI.Perception.LegacyMechMemory = false;
            AI.OpponentModel.LegacyRead = false;
            AI.MechBrain.LegacyHunt = false;
            AI.MechBrain.LegacyCommit = false;
            AI.Commander.LegacyNoMaxOut = false;
            AI.Commander.LegacySweep = false;
            AI.Commander.LegacyLance = false;
            AI.Commander.LegacyDiggerSafety = false;
            AI.Commander.LegacyWayHome = false;
            AI.Commander.LegacyPetition = false;
            AIEvalRunner.SetAuditSwitches(0);
            AI.EvalOverrides.Clear();   // a league's sides (the benchmark spectates: its proxy would take them)
            MatchSettings.skipMenu = true;
            MatchSettings.spectate = true;
            MatchSettings.fixedSeed = true;
            MatchSettings.aiMemory = false;
            MatchSettings.difficulty = AI.AIDifficulty.Commander;
            QualitySettings.vSyncCount = 0;
            Application.targetFrameRate = -1;
            // A gallery's report goes beside its shots: on the default path it overwrote the last benchmark's.
            outPath ??= galleryDir != null ? Path.Combine(galleryDir, "starforge_bench.txt")
                                           : Path.Combine(Application.persistentDataPath, "starforge_bench.txt");
        }

        void Start()
        {
            world = FindAnyObjectByType<GameWorld>();
            rig = FindAnyObjectByType<RTSCamera>();
            audioDirector = FindAnyObjectByType<AudioDirector>();
            ApplyRates();
            if (skipTo > 0f && (galleryDir != null || mechDeath > 0 || rigProbe >= 0 || rigProbePoses))
            {
                Debug.LogWarning("[Benchmark] -sfskipto ignored: a gallery, -sfmechdeath and the rig probes run on the match's start");
                skipTo = -1f;
            }
            StartRun();
        }

        /// <summary>The run's frame-rate plan, by its flags; again after -sfskipto, which runs uncapped.</summary>
        void ApplyRates()
        {
            // Again here: GameBootstrap.Awake, which runs after this one's, caps the
            // frame rate at 60 for play, and on Unity 6000.6.1 the capped frames come
            // out quantised to whole display refreshes (16.7 / 33.3 ms).
            // -sfcap60 keeps the play cap instead, to compare with builds from before
            // this was done (they ran capped without meaning to).
            // -sfplay runs exactly as a match does -- vsync on and the 60 cap -- which is the
            // frame rate a player sees.
            var args = DevFlags.Args;
            if (active && System.Array.IndexOf(args, "-sfplay") >= 0)
            {
                // A test run's plan is the default one (60 with vsync) for this display: vsync 1 at 60 Hz,
                // as always; vsync 2 on a 120 Hz panel, as a match there runs (vsync 1 there drew 120).
                DisplaySettings.ApplyFrameRate();
            }
            else if (active && System.Array.IndexOf(args, "-sfcap60") < 0)
            {
                QualitySettings.vSyncCount = 0;
                Application.targetFrameRate = -1;
            }
            else if (active)
            {
                // -sfcap60 as those builds ran: vsync off (this Awake's) under the 60 cap. GameBootstrap
                // now puts Settings' vsync back on at scene start, so say both.
                QualitySettings.vSyncCount = 0;
                Application.targetFrameRate = 60;
            }
        }

        /// <summary>One frame of -sfskipto. True once the match stands where the measuring begins.</summary>
        bool Skip()
        {
            if (world == null) { skipTo = -1f; return true; }
            if (!skipping)
            {
                if (!world.running) return false;
                skipping = true;
                skipFrom = Time.realtimeSinceStartup;
                skipAdaptive = FindAnyObjectByType<AdaptiveResolution>();
                if (skipAdaptive != null && skipAdaptive.enabled) skipAdaptive.enabled = false;   // nothing drawn is no light load
                else skipAdaptive = null;
                foreach (var cam in FindObjectsByType<Camera>()) { skipMasks.Add((cam, cam.cullingMask)); cam.cullingMask = 0; }
                QualitySettings.vSyncCount = 0;
                Application.targetFrameRate = -1;
                AIEvalRunner.Pin();
                Time.timeScale = AIEvalRunner.Speed;
                return false;
            }
            string Mech(int t) { var m = world.MechOf(t); return world.factions[t].mechLost ? "lost" : m != null && m.mech.Landed ? "down" : "not down"; }
            if (world.winner < 0 && world.time < skipTo && !(skipMech && Mech(0) != "not down" && Mech(1) != "not down")) return false;
            AIEvalRunner.Unpin();
            Time.timeScale = 1f;
            foreach (var (cam, mask) in skipMasks) if (cam != null) cam.cullingMask = mask;
            if (skipAdaptive != null) skipAdaptive.enabled = true;
            ApplyRates();
            skipNote = $"skipped to {world.time:0} s of the match in {Time.realtimeSinceStartup - skipFrom:0} s (Mechs {Mech(0)}, {Mech(1)}{(world.winner >= 0 ? "; THE MATCH WAS OVER" : "")}): " +
                       "compare only with runs that skipped alike";
            Debug.Log("[Benchmark] " + skipNote);
            skipTo = -1f;
            start = Time.realtimeSinceStartup + SkipSettle;   // the warm-up begins here
            return true;
        }

        /// <summary>One measured frame of -sfab, <paramref name="t"/> seconds after the warm-up.</summary>
        void AbFrame(float t, float ms)
        {
            int block = (int)(t / abBlock);
            while (abMs.Count <= block) { abMs.Add(0); abScale.Add(0); abFrames.Add(0); }
            if (block != abNow) { abNow = block; AbSwitches[abName](AbOn(block)); }
            if (t - block * abBlock < AbSettle) return;
            abMs[block] += ms;
            abFrames[block]++;
            if (GraphicsSettings.currentRenderPipeline is UniversalRenderPipelineAsset urp) abScale[block] += urp.renderScale;
        }

        static bool AbOn(int block) => (block & 3) == 0 || (block & 3) == 3;

        string AbReport()
        {
            if (!AbSwitches.ContainsKey(abName)) return $"A/B: NOT RUN, no switch \"{abName}\" ({string.Join(", ", AbSwitches.Keys)}); a plain run";
            int pairs = Mathf.Min(abMs.Count, (int)(seconds / abBlock)) / 2;   // whole blocks only
            double[] ms = new double[2], scale = new double[2];
            var n = new int[2];
            var cost = new List<double>();
            for (int p = 0; p < pairs; p++)
            {
                int a = AbOn(2 * p) ? 2 * p : 2 * p + 1, b = AbOn(2 * p) ? 2 * p + 1 : 2 * p;
                if (abFrames[a] == 0 || abFrames[b] == 0) continue;
                cost.Add(abMs[a] / abFrames[a] - abMs[b] / abFrames[b]);
                ms[0] += abMs[a]; ms[1] += abMs[b]; scale[0] += abScale[a]; scale[1] += abScale[b]; n[0] += abFrames[a]; n[1] += abFrames[b];
            }
            if (cost.Count < AbMinPairs) return $"A/B {abName}: NOT READ, {cost.Count} pairs of {abBlock:0.#} s blocks, {AbMinPairs} needed";
            double mean = 0, var = 0;
            foreach (var c in cost) mean += c / cost.Count;
            foreach (var c in cost) var += (c - mean) * (c - mean) / (cost.Count - 1);
            int df = cost.Count - 1;
            double t = 1.96 + 2.4 / df + 3.0 / (df * df);   // Student's t at 95%, within 1% from 7 up
            bool capped = 1000.0 * n[1] / ms[1] > 58.0;     // -sfplay: spare time under the cap hides a cost
            string Arm(int k) => $"{ms[k] / n[k]:0.00} ms ({1000.0 * n[k] / ms[k]:0.0} fps, scale {scale[k] / n[k]:0.00})";
            return $"A/B {abName}: on {Arm(0)}, off {Arm(1)}; on costs {mean:+0.00;-0.00} ms, 95% +-{t * System.Math.Sqrt(var / cost.Count):0.00} ({cost.Count} pairs of {abBlock:0.#} s blocks{(capped ? "; AT THE FRAME CAP, a cost is hidden: hold a higher scale" : "")})\n" +
                   $"A/B frames each second: {string.Join(" ", perSecond)}";
        }

        void StartRun()
        {
            // -sfholdscale pins the render scale (sharpness shots at a scale a series measured):
            // the controller is switched off first, as its OnDisable puts the asset's scale back.
            if (active && holdScale > 0f && GraphicsSettings.currentRenderPipeline is UniversalRenderPipelineAsset holdUrp)
            {
                var adaptive = FindAnyObjectByType<AdaptiveResolution>();
                if (adaptive != null) adaptive.enabled = false;
                holdUrp.renderScale = holdScale;
            }
            // A pointer resting at a screen edge would scroll the view away.
            if (active && rig != null) rig.scripted = true;
            start = Time.realtimeSinceStartup;
            if (active && (rigProbe >= 0 || rigProbePoses) && rig != null && MapInfo.Instance != null)
            {
                holdCamera = !rigProbeFollow;
                rigProbeOn = gameObject.AddComponent<SoldierRigProbe>();
                rigProbeOn.Begin(MapInfo.Instance, rig, rigProbe, rigProbeRigid, rigProbePoses, rigProbeFollow, rigProbeFreeze);
            }
            // Each of these holds the camera somewhere else: the probe would fight it for the view.
            if (active && mechDeath > 0 && (galleryDir != null || lookSet || vegProbe > 0f || burstPath != null || rigProbe >= 0 || rigProbePoses))
            {
                Debug.LogWarning("[StarForge] -sfmechdeath ignored: it does not combine with a gallery, -sflook, -sfvegprobe, -sfburst or -sfrigprobe");
                mechDeath = 0;
            }
            if (active && mechDeath > 0 && rig != null && world != null)
            {
                holdCamera = true;
                mechDeathOn = gameObject.AddComponent<MechDeathProbe>();
                mechDeathOn.Begin(world, rig, mechDeath == 1, start);
            }
            if (active && vegProbe > 0f && galleryDir == null && rig != null && MapInfo.Instance != null)
            {
                holdCamera = true;
                StartCoroutine(VegProbe());
            }
            if (active && lookSet && galleryDir == null && quiet == null && rig != null)
            {
                holdCamera = true;
                StartCoroutine(LookAt());
            }
#if !QUENCHSTONE_RELEASE
            if (active && quiet != null)
            {
                Action<bool> onOff = null;
                bool known = quiet == "build" || quiet == "none" || quiet == "look" || AbSwitches.TryGetValue(quiet, out onOff);
                if (!known) { Debug.LogError($"[Quiet] no such switch: {quiet} (build, look, {string.Join(", ", AbSwitches.Keys)})"); Application.Quit(2); }
                else gameObject.AddComponent<QuietCost>().Begin(world, rig, quiet, onOff, lookSet ? new Vector3(lookAt.x, lookAt.y, lookZoom) : (Vector3?)null);
                enabled = false;
                return;
            }
#endif
            if (active && galleryDir != null)
            {
                Directory.CreateDirectory(galleryDir);
                seconds = 1e6f;   // the gallery ends the run
                StartCoroutine(Gallery());
            }
        }

        void Update()
        {
            StallCatcher.Beat();
            if (skipTo > 0f && !Skip()) return;
            float elapsed = Time.realtimeSinceStartup - start;
            if (!holdCamera) TrackAction();
            if (elapsed < Warmup) return;
            if (!warmed)
            {
                warmed = true;
                if (world != null) { sight0 = world.SightMs; lines0 = world.LinesMs; }
            }

            frames.Add(Time.unscaledDeltaTime * 1000f);
            int second = (int)(elapsed - Warmup);
            while (perSecond.Count <= second) perSecond.Add(0);
            perSecond[second]++;
            if (abName != null && AbSwitches.ContainsKey(abName)) AbFrame(elapsed - Warmup, Time.unscaledDeltaTime * 1000f);
            mechInView = false;
            // What the frame that just ended spent where (sampled in its LateUpdate), and
            // whether a long one had a slow simulation step, a GC or a NavMesh island build.
            simFrames.Add(lastSim);
            // What the frame cost the CPU and the GPU, and how long it waited to be shown. The
            // timings come back a few frames late, so the split of the long frames is approximate;
            // the averages are not.
            FrameTimingManager.CaptureFrameTimings();
            if (FrameTimingManager.GetLatestTimings(1, timing) > 0)
            {
                var t = timing[0];
                cpuMain.Add((float)t.cpuMainThreadFrameTime);
                cpuRender.Add((float)t.cpuRenderThreadFrameTime);
                // Metal leaves the GPU time at zero on frames it could not time: count
                // only the ones it did, or the average means nothing.
                if (t.gpuFrameTime > 0.01) gpu.Add((float)t.gpuFrameTime);
                presentWait.Add((float)t.cpuMainThreadPresentWaitTime);
                timed++;
                if (Time.unscaledDeltaTime > 0.040f) { longWait += t.cpuMainThreadPresentWaitTime; longGpu += t.gpuFrameTime; longTimed++; }
            }
            tickFrames.Add(lastTicked);
            brainFrames.Add(lastBrain);
            if (Time.unscaledDeltaTime > 0.040f)
            {
                longFrames++;
                if (lastSim > 12f) longSim++;
                if (lastTicked > 12f) longTicked++;
                if (lastGc) longGc++;
                if (lastIsland) longIsland++;
            }
            // Frames with a Mech in the view, measured apart: they are the heaviest.
            if (world != null && rig != null)
                foreach (var v in StarForge.View.MechView.Active)
                    if (v != null && v.Unit != null && !v.Unit.dying && v.Core != null && v.Core.Landed &&
                        (v.Unit.pos - rig.Focus).sqrMagnitude < 60f * 60f) { mechFrames.Add(Time.unscaledDeltaTime * 1000f); mechInView = true; break; }
            if (mechInView && Time.unscaledDeltaTime > 0.040f) mechLong++;
            // Name the hitches, so a stall can be matched to what happened then.
            if (Time.unscaledDeltaTime > 0.25f)
                Debug.Log($"[Benchmark] {Time.unscaledDeltaTime * 1000f:0} ms frame at {elapsed:0.0} s (game {(world != null ? world.time : 0f):0.0} s)");
            if (world != null)
            {
                maxEntities = Mathf.Max(maxEntities, world.units.Count);
                maxProjectiles = Mathf.Max(maxProjectiles, world.projectiles.Count);
                maxCapes = Mathf.Max(maxCapes, StarForge.View.InfantryCape.Worn);
                maxClothCapes = Mathf.Max(maxClothCapes, StarForge.View.InfantryCape.Simulating);
            }
            if (GraphicsSettings.currentRenderPipeline is UniversalRenderPipelineAsset urp)
            {
                minScale = Mathf.Min(minScale, urp.renderScale);
                scaleSum += urp.renderScale;
                scaleFrames++;
                if (mechInView) mechScaleSum += urp.renderScale;
                int scaleSlot = Mathf.Clamp(Mathf.RoundToInt(urp.renderScale * 100f), 0, 100);
                scaleTime[scaleSlot] += Time.unscaledDeltaTime;
                if (mechInView) mechScaleTime[scaleSlot] += Time.unscaledDeltaTime;
            }
            if (audioDirector != null)
            {
                var m = audioDirector.MusicLevels;
                musicSum += m;
                musicFrames++;
                if (m.z > 0.5f) combatMusicTime += Time.unscaledDeltaTime;
            }

            if (!shotTaken && shotPath != null && elapsed > Warmup + (shotAt >= 0f ? shotAt : seconds * 0.5f))
            {
                ScreenCapture.CaptureScreenshot(shotPath);
                shotTaken = true;
            }
            if (!burstStarted && burstPath != null && elapsed > Warmup + (burstAt >= 0f ? burstAt : seconds * 0.5f))
            {
                burstStarted = true;
                StartCoroutine(Burst());
            }
            // A burst in progress finishes its frames first (at most 30 s more: one that failed before its try left the flag on).
            if (elapsed >= Warmup + seconds && (!burstRunning || elapsed >= Warmup + seconds + 30f)) Finish();
        }

        readonly List<float> simFrames = new List<float>(20000), tickFrames = new List<float>(20000), brainFrames = new List<float>(20000);
        float lastSim, lastTicked, lastBrain;
        bool mechInView;
        double scaleSum, mechScaleSum;
        readonly float[] scaleTime = new float[101], mechScaleTime = new float[101];
        readonly List<int> perSecond = new List<int>(1024);
        int mechLong;
        float holdScale = -1f;
        int scaleFrames;
        readonly FrameTiming[] timing = new FrameTiming[1];
        readonly List<float> cpuMain = new List<float>(20000), cpuRender = new List<float>(20000), gpu = new List<float>(20000), presentWait = new List<float>(20000);
        double longWait, longGpu;
        int longTimed, timed;
        bool lastGc, lastIsland;
        int gcCount, islandBuilds, longFrames, longSim, longTicked, longGc, longIsland, gcTotal, islandTotal;

        void LateUpdate()
        {
            lastSim = GameWorld.SimMs;
            lastTicked = GameWorld.TickedMs;
            lastBrain = GameBootstrap.MechBrainMs;
            GameWorld.SimMs = GameWorld.TickedMs = GameBootstrap.MechBrainMs = 0f;
            int gc = System.GC.CollectionCount(0);
            lastGc = gc != gcCount;
            bool measuring = skipTo <= 0f && Time.realtimeSinceStartup - start > Warmup;
            if (lastGc && measuring) gcTotal++;
            gcCount = gc;
            int ib = world != null && world.Islands != null ? world.Islands.Builds : 0;
            lastIsland = ib != islandBuilds;
            if (lastIsland && measuring) islandTotal++;
            islandBuilds = ib;
        }

        static float Pct(List<float> v, float q)
        {
            if (v.Count == 0) return 0f;
            var c = new List<float>(v);
            c.Sort();
            return c[Mathf.Clamp(Mathf.RoundToInt(q * (c.Count - 1)), 0, c.Count - 1)];
        }

        IEnumerator LookAt()
        {
            // After VegProbe's second, so this one has the last word when both are given.
            yield return new WaitForSecondsRealtime(1.2f);
            rig.JumpTo(lookAt);
            rig.ZoomTo(lookZoom);
            Debug.Log($"[StarForge] -sflook: camera held on ({lookAt.x:0.00}, {lookAt.y:0.00}) at zoom {lookZoom:0}");
        }

        IEnumerator VegProbe()
        {
            yield return new WaitForSecondsRealtime(1f);
            rig.JumpTo(Grove(MapInfo.Instance));
            rig.ZoomTo(vegProbe);
        }

        IEnumerator Burst()
        {
            holdCamera = true;
            burstRunning = true;
            if (burstBase && rig != null && MapInfo.Instance != null)
            {
                Vector2 home = MapInfo.Instance.StartPos(0);
                foreach (var u in world.units)
                    if (u != null && u.team == 0 && u.Type == UnitType.Foundry) { home = u.pos; break; }
                rig.JumpTo(home + new Vector2(4f, -4f));
                rig.ZoomTo(burstZoom > 0f ? burstZoom : 30f);
            }
            else if (burstZoom > 0f && rig != null) rig.ZoomTo(burstZoom);
            yield return new WaitForSecondsRealtime(1.5f);   // let the camera settle
            const int CropW = 1408, CropH = 880;
            FileStream file = null;
            try
            {
                for (int f = 0; f < burstFrames; f++)
                {
                    yield return new WaitForEndOfFrame();
                    var tex = ScreenCapture.CaptureScreenshotAsTexture();
                    int w = Mathf.Min(CropW, tex.width), h = Mathf.Min(CropH, tex.height);
                    if (file == null)
                    {
                        File.WriteAllBytes(Path.ChangeExtension(burstPath, ".png"), tex.EncodeToPNG());
                        file = new FileStream(burstPath, FileMode.Create, FileAccess.Write);
                        file.Write(BitConverter.GetBytes(w), 0, 4);
                        file.Write(BitConverter.GetBytes(h), 0, 4);
                        file.Write(BitConverter.GetBytes(burstFrames), 0, 4);
                    }
                    var px = tex.GetPixels32();
                    int x0 = (tex.width - w) / 2, y0 = (tex.height - h) / 2;
                    var rgb = new byte[w * h * 3];
                    for (int y = 0; y < h; y++)
                        for (int x = 0; x < w; x++)
                        {
                            var c = px[(y0 + y) * tex.width + x0 + x];
                            int o = (y * w + x) * 3;
                            rgb[o] = c.r; rgb[o + 1] = c.g; rgb[o + 2] = c.b;
                        }
                    file.Write(rgb, 0, rgb.Length);
                    Destroy(tex);
                }
            }
            finally
            {
                file?.Dispose();
                holdCamera = false;
                burstRunning = false;
            }
        }

        IEnumerator Gallery()
        {
            yield return new WaitForSecondsRealtime(Warmup + 22f);
            holdCamera = true;
            var map = MapInfo.Instance;
            Vector2 centre = new Vector2(world.MapSize * 0.5f, world.MapSize * 0.5f);
            Vector2 home = map.StartPos(0);
            foreach (var u in world.units)
                if (u != null && u.team == 0 && u.Type == UnitType.Foundry) { home = u.pos; break; }
            Vector2 ore = home;
            float best = float.MaxValue;
            foreach (var u in world.units)
                if (u != null && u.Type == UnitType.Ore && (u.pos - home).sqrMagnitude < best)
                { best = (u.pos - home).sqrMagnitude; ore = u.pos; }

            yield return Shot("1_base_close", home + new Vector2(4f, -4f), 30f);
            yield return Shot("2_base_mid", home, 62f);
            yield return Shot("3_ore", ore, 30f);
            yield return Shot("4_shore", Shore(map, centre), 42f);
            var grove = Grove(map);
            yield return Shot("5_trees", grove, 36f);
            // Set the grove alight and look again once it has caught.
            if (map.vegetation != null)
            {
                var veg = map.vegetation;
                for (int i = 0; i < veg.plants.Length; i++)
                    if ((new Vector2(veg.plants[i].pos.x, veg.plants[i].pos.z) - grove).sqrMagnitude < 5f * 5f)
                        veg.Ignite(world, i, 0);
                yield return new WaitForSecondsRealtime(7f);
                yield return Shot("5b_fire", grove, 30f, 0.8f);
                yield return new WaitForSecondsRealtime(25f);
                yield return Shot("5c_burnt", grove, 30f, 0.8f);
            }
            var fauna = FindAnyObjectByType<Fauna>();
            if (fauna != null && fauna.TryGetAnimal(false, out var pack)) yield return Shot("5d_animals", new Vector2(pack.x, pack.z), 22f, 1.2f);
            if (fauna != null && fauna.TryGetSongbirds(out var flock, out _))
            {
                // A flock feeding, then put up and photographed on the wing.
                yield return Shot("5e_birds", new Vector2(flock.x, flock.z), 26f, 1.2f);
                fauna.FlushSongbirds();
                yield return new WaitForSecondsRealtime(1.4f);
                if (fauna.TryGetSongbirds(out flock, out _, true))
                {
                    // Aim at the ground behind the bird along the view, so it sits mid-frame.
                    float h = flock.y - map.HeightAt(new Vector2(flock.x, flock.z));
                    float pitch = RTSCamera.PitchFor(30f) * Mathf.Deg2Rad, yaw = rig.yaw * Mathf.Deg2Rad;
                    var behind = new Vector2(Mathf.Sin(yaw), Mathf.Cos(yaw)) * (h / Mathf.Tan(pitch));
                    yield return Shot("5f_flight", new Vector2(flock.x, flock.z) + behind, 30f, 0.3f);
                }
                Debug.Log("[Gallery] " + fauna.FlightReport());
            }
            yield return Shot("6_overview", centre, rig.maxDistance);
            // The home base alight: every building of ours near the Foundry, photographed as
            // it catches, at its height from close and from further off, and once it is out.
            // Last of the early set: the fire costs every building 6-12% of its health and
            // draws from the fire's stream, so nothing after it compares with older galleries.
            {
                var lit = new List<Unit>();
                foreach (var u in world.units)
                    if (u != null && !u.dying && u.team == 0 && u.def.building && u.Complete && (u.pos - home).sqrMagnitude < 34f * 34f) lit.Add(u);
                if (lit.Count > 0)
                {
                    rig.JumpTo(home + new Vector2(4f, -4f));
                    rig.ZoomTo(30f);
                    yield return new WaitForSecondsRealtime(1.5f);
                    foreach (var u in lit) world.Ignite(u);
                    yield return Shot("5g_house_catching", home + new Vector2(4f, -4f), 30f, 1.6f);
                    yield return new WaitForSecondsRealtime(4f);
                    yield return Shot("5h_house_fire", home + new Vector2(4f, -4f), 30f, 0.8f);
                    yield return Shot("5i_house_fire_mid", home, 62f, 1.2f);
                    yield return new WaitForSecondsRealtime(12f);
                    yield return Shot("5j_house_after", home + new Vector2(4f, -4f), 30f, 0.8f);
                }
            }
            holdCamera = false;
            if (galleryQuick) { Finish(); yield break; }

            // The first fire-fight: wait until enough rounds are in the air.
            float deadline = Time.realtimeSinceStartup + 360f;
            Vector2 fight = centre;
            while (Time.realtimeSinceStartup < deadline)
            {
                int n = 0;
                Vector2 sum = Vector2.zero;
                foreach (var p in world.projectiles)
                    if (p.alive) { sum += new Vector2(p.pos.x, p.pos.z); n++; }
                if (n >= 6) { fight = sum / n; break; }
                yield return null;
            }
            holdCamera = true;
            yield return Shot("7_battle_close", fight, 32f, 0.6f);
            yield return Shot("8_battle_mid", fight, 72f, 0.6f);
            // A Mech, once one is down: it lands MechDropDelay (seven minutes) after a bay stands,
            // at about nine minutes in, and the gallery runs at 1x, so wait that long on top.
            deadline = Time.realtimeSinceStartup + 300f + GameWorld.MechDropDelay;
            while (Time.realtimeSinceStartup < deadline)
            {
                StarForge.View.MechView mv = null;
                foreach (var v in StarForge.View.MechView.Active)
                    if (v != null && v.Unit != null && !v.Unit.dying && v.Core != null && v.Core.Landed) { mv = v; break; }
                if (mv != null)
                {
                    yield return Shot("9_mech_close", mv.Unit.pos, 34f, 1.2f);
                    yield return Shot("9b_mech_mid", mv.Unit.pos, 60f, 0.8f);
                    break;
                }
                yield return null;
            }
            // The other side's, once it is down too.
            deadline = Time.realtimeSinceStartup + 200f;
            while (Time.realtimeSinceStartup < deadline)
            {
                StarForge.View.MechView other = null;
                int firstTeam = -1;
                foreach (var v in StarForge.View.MechView.Active)
                    if (v != null && v.Unit != null && !v.Unit.dying && v.Core != null && v.Core.Landed)
                    {
                        if (firstTeam < 0) firstTeam = v.Unit.team;
                        else if (v.Unit.team != firstTeam) { other = v; break; }
                    }
                if (other != null) { yield return Shot("9c_mech_other", other.Unit.pos, 30f, 1.2f); break; }
                yield return null;
            }
            // A Mech in a fight: framed between it and what it is shooting, three frames a
            // quarter of a second apart to catch the beams, the muzzle blasts and the hits.
            deadline = Time.realtimeSinceStartup + 240f;
            while (Time.realtimeSinceStartup < deadline)
            {
                StarForge.View.MechView shooter = null;
                Vector2 aim = default;
                foreach (var v in StarForge.View.MechView.Active)
                {
                    if (v == null || v.Unit == null || v.Unit.dying || v.Core == null || !v.Core.Landed) continue;
                    foreach (var g in v.Core.guns)
                        if (g.target != null && world.time - g.lastShot < 0.3f && (g.target.pos - v.Unit.pos).magnitude < 40f)
                        { shooter = v; aim = g.target.pos; break; }
                    if (shooter != null) break;
                }
                if (shooter != null)
                {
                    rig.JumpTo(Vector2.Lerp(shooter.Unit.pos, aim, 0.35f));
                    rig.ZoomTo(40f);
                    yield return new WaitForSecondsRealtime(0.7f);
                    for (int k = 0; k < 3; k++)
                    {
                        Debug.Log($"[Gallery] 9d_mech_fight_{k}: render scale {CurrentScale:0.00}");
                        ScreenCapture.CaptureScreenshot(Path.Combine(galleryDir, $"9d_mech_fight_{k}.png"));
                        yield return new WaitForSecondsRealtime(0.25f);
                    }
                    break;
                }
                yield return null;
            }
            // Its bay.
            var shownBay = world.BayOf(0) ?? world.BayOf(1);
            if (shownBay != null) yield return Shot("9e_mech_bay", shownBay.pos, 30f, 1.2f);
            Finish();
        }

        static float CurrentScale => GraphicsSettings.currentRenderPipeline is UniversalRenderPipelineAsset u ? u.renderScale : 0f;

        /// <summary>Which aim the run had and what it did with it: under vsync the frame rate
        /// falls toward 30 as the miss share rises, so the floor and the resolution matter as
        /// much as the average.</summary>
        string AimReport()
        {
            var ar = FindAnyObjectByType<AdaptiveResolution>();
            var s = new StringBuilder();
            if (holdScale > 0f) s.AppendLine($"adaptive resolution: off, render scale held at {holdScale:0.00}");
            else if (ar != null) s.AppendLine($"adaptive resolution: missHigh {ar.missHigh:0.00}, missLow {ar.missLow:0.00} · {ar.Changes} scale changes · next climb wants {ar.RequiredClean:0} s clean" +
                                         (QualitySettings.vSyncCount == 0 ? " (vsync off: the length rule ran, not these)" : ""));
            string Shares(float[] t)
            {
                float total = 0f;
                foreach (var x in t) total += x;
                var line = new StringBuilder();
                for (int i = 0; i < t.Length; i++)
                    if (total > 0f && t[i] / total >= 0.005f) line.Append(line.Length > 0 ? ", " : "").Append($"{i / 100f:0.00} {100f * t[i] / total:0}%");
                return line.ToString();
            }
            s.AppendLine($"time at scale: {Shares(scaleTime)}");
            if (mechFrames.Count > 0) s.AppendLine($"time at scale with a Mech in view: {Shares(mechScaleTime)}");
            int hit = 0, missed = 0, more = 0;
            var lengths = new int[45];   // whole milliseconds, the last slot all that is longer
            foreach (var f in frames)
            {
                if (f <= 25f) hit++; else if (f <= 41.7f) missed++; else more++;
                lengths[Mathf.Clamp((int)f, 0, lengths.Length - 1)]++;
            }
            float all = Mathf.Max(1, frames.Count);
            // 25 ms is AdaptiveResolution's test at 60 Hz. What is timed is the time between frames
            // on the CPU's side, which need not be whole refreshes.
            s.AppendLine($"frames by length: 25 ms or less {100f * hit / all:0.0}%, to 41.7 ms {100f * missed / all:0.0}%, longer {100f * more / all:0.00}% ({more} frames)");
            var histogram = new StringBuilder();
            for (int i = 0; i < lengths.Length; i++)
                if (lengths[i] / all >= 0.005f)
                    histogram.Append(histogram.Length > 0 ? ", " : "").Append($"{i}{(i == lengths.Length - 1 ? "+" : "")} {100f * lengths[i] / all:0.0}%");
            s.AppendLine($"frame lengths in whole ms: {histogram}");
            string Worst(int window)
            {
                int complete = perSecond.Count - 1, sum = 0, worst = int.MaxValue;
                for (int i = 0; i < complete; i++)
                {
                    sum += perSecond[i];
                    if (i >= window) sum -= perSecond[i - window];
                    if (i >= window - 1 && sum < worst) worst = sum;
                }
                return worst == int.MaxValue ? "n/a" : $"{(float)worst / window:0.0} fps";   // too short a run: not a 0, which means a stop
            }
            s.Append($"frame-rate floor: worst 5 s {Worst(5)}, worst 30 s {Worst(30)}");
            return s.ToString();
        }

        IEnumerator Shot(string name, Vector2 at, float dist, float settle = 2.2f)
        {
            rig.JumpTo(at);
            rig.ZoomTo(dist);
            yield return new WaitForSecondsRealtime(settle);
            Debug.Log($"[Gallery] {name}: render scale {CurrentScale:0.00}, asked {at}, focus {rig.Focus}, camera {rig.cam.transform.position}, rigs {FindObjectsByType<RTSCamera>().Length}");
            ScreenCapture.CaptureScreenshot(Path.Combine(galleryDir, name + ".png"));
            yield return new WaitForSecondsRealtime(0.4f);
        }

        /// <summary>Dry ground at the water's edge nearest the middle of the map.</summary>
        static Vector2 Shore(MapInfo map, Vector2 centre)
        {
            Vector2 best = centre;
            float bestD = float.MaxValue;
            for (float x = 20f; x < map.mapSize - 20f; x += 3f)
                for (float y = 20f; y < map.mapSize - 20f; y += 3f)
                {
                    var p = new Vector2(x, y);
                    float d = map.WaterDepth(p);
                    if (d > -0.1f || d < -0.8f) continue;
                    if (map.WaterDepth(p + new Vector2(8f, 0f)) < 0.4f && map.WaterDepth(p - new Vector2(8f, 0f)) < 0.4f &&
                        map.WaterDepth(p + new Vector2(0f, 8f)) < 0.4f && map.WaterDepth(p - new Vector2(0f, 8f)) < 0.4f) continue;
                    float dc = (p - centre).sqrMagnitude;
                    if (dc < bestD) { bestD = dc; best = p; }
                }
            return best;
        }

        /// <summary>The standing tree with the most trees round it.</summary>
        static Vector2 Grove(MapInfo map)
        {
            var plants = map.vegetation != null ? map.vegetation.plants : System.Array.Empty<Plant>();
            var kinds = map.vegetation != null ? map.vegetation.kinds : System.Array.Empty<PlantKind>();
            Vector2 best = new Vector2(map.mapSize * 0.5f, map.mapSize * 0.5f);
            int bestN = -1;
            for (int i = 0; i < plants.Length; i += 3)
            {
                if (kinds[plants[i].kind].bush) continue;
                int n = 0;
                for (int j = 0; j < plants.Length; j++)
                    if ((plants[j].pos - plants[i].pos).sqrMagnitude < 14f * 14f) n++;
                if (n > bestN) { bestN = n; best = new Vector2(plants[i].pos.x, plants[i].pos.z); }
            }
            return best;
        }

        void TrackAction()
        {
            if (world == null || rig == null) return;
            rig.CenterOn(ArmyCentre(world));
        }

        /// <summary>Where the fighting is: the middle of everybody's fighters, the map's with none.</summary>
        internal static Vector2 ArmyCentre(GameWorld world)
        {
            // Frame whichever army is largest, so the benchmark measures fights
            // rather than an empty corner of the map.
            // A Mech counts as a dozen units: where one walks, the fighting is.
            Vector2 sum = Vector2.zero;
            float n = 0f;
            foreach (var u in world.units)
                if (u != null && !u.dying && (u.def.IsArmy || (u.mech != null && u.mech.Landed)))
                {
                    float k = u.mech != null ? 12f : 1f;
                    sum += u.pos * k;
                    n += k;
                }
            return n > 0f ? sum / n : new Vector2(world.MapSize * 0.5f, world.MapSize * 0.5f);
        }

        readonly System.Collections.Generic.List<float> mechFrames = new System.Collections.Generic.List<float>(4096);

        /// <summary>The -sf flags of the run with their values: a report from an A/B flag run must not read as a plain one.</summary>
        static string RunFlags()
        {
            var args = DevFlags.Args;
            var sb = new StringBuilder();
            for (int i = 0; i < args.Length; i++)
            {
                if (!args[i].StartsWith("-sf", StringComparison.Ordinal)) continue;
                sb.Append(sb.Length > 0 ? " " : "").Append(args[i]);
                if (i + 1 < args.Length && !args[i + 1].StartsWith("-", StringComparison.Ordinal)) sb.Append(' ').Append(args[++i]);
            }
            return sb.Length > 0 ? sb.ToString() : "(no -sf flags)";
        }

        void Finish()
        {
            enabled = false;
            frames.Sort();
            float avg = 0f;
            foreach (var f in frames) avg += f;
            avg /= Mathf.Max(1, frames.Count);
            float P(float q) => frames.Count == 0 ? 0f : frames[Mathf.Clamp((int)(q * (frames.Count - 1)), 0, frames.Count - 1)];

            var sb = new StringBuilder();
            sb.AppendLine($"StarForge benchmark — {SystemInfo.deviceModel}, {SystemInfo.processorType}, {SystemInfo.graphicsDeviceName} ({SystemInfo.graphicsDeviceType})");
            sb.AppendLine($"preset {QualityController.Current}, resolution {Screen.width}x{Screen.height}, {frames.Count} frames over {seconds:0}s after {Warmup:0}s warm-up; " +
                          $"vsync {QualitySettings.vSyncCount}, cap {(Application.targetFrameRate > 0 ? Application.targetFrameRate.ToString() : "none")}, " +
                          $"{Screen.fullScreenMode} at {DisplaySettings.RefreshHz:0.##} Hz, display {Screen.mainWindowDisplayInfo.width}x{Screen.mainWindowDisplayInfo.height}, " +
                          $"work area {Screen.mainWindowDisplayInfo.workArea.width}x{Screen.mainWindowDisplayInfo.workArea.height}");
            sb.AppendLine($"options: {QualityController.Describe()}");
            // What URP really runs: since 17.7 neither the asset's filter nor the SSAO feature's settings say it.
            var drawnAo = VolumeManager.instance.stack?.GetComponent<ScreenSpaceAmbientOcclusionVolumeOverride>();
            sb.AppendLine($"drawn with: {(RenderPipelineManager.currentPipeline is UniversalRenderPipeline drawn ? drawn.activeUpscalerName : "no URP")}, AO {(drawnAo == null || !QualityController.Options.ambientOcclusion ? "off" : drawnAo.mode == ScreenSpaceAmbientOcclusionMode.GTAO ? "GTAO (depth-normals)" : "SSAO from " + drawnAo.depthSource)} intensity {(drawnAo != null ? drawnAo.intensity : 0f):0.00} radius {(drawnAo != null ? drawnAo.radius : 0f):0.00}, " +
                          $"tonemapper {(VolumeManager.instance.stack?.GetComponent<Tonemapping>() is Tonemapping tm ? tm.mode.value.ToString() : "none")}");
            sb.AppendLine($"run: {RunFlags()} · match seed {MatchSettings.seed}, map {MapRuntime.LastSeed} · build {(string.IsNullOrEmpty(Application.buildGUID) ? "editor" : Application.buildGUID)}");
            sb.AppendLine($"avg {avg:0.00} ms ({1000f / Mathf.Max(0.01f, avg):0.0} fps) · p50 {P(0.5f):0.00} · p95 {P(0.95f):0.00} · p99 {P(0.99f):0.00} · worst {P(1f):0.00} ms");
            if (skipNote != null) sb.AppendLine(skipNote);
            if (abName != null)
            {
                sb.AppendLine(AbReport());
                sb.AppendLine("NOT COMPARABLE: the averages mix both arms of -sfab; read its line");
                if (AbSwitches.ContainsKey(abName)) AbSwitches[abName](true);
            }
            // Screenshots and burst readbacks are timed with the frames: such a run's fps is not a benchmark's.
            if (shotTaken || burstStarted || galleryDir != null)
                sb.AppendLine($"NOT COMPARABLE: the frames include {(galleryDir != null ? "the gallery's shots" : burstStarted ? "the burst's readbacks" : "the -sfshot capture")}; take fps from a run without them");
            if (burstPath != null && !burstStarted)
                sb.AppendLine($"burst: never started (asked for {(burstAt >= 0f ? burstAt : seconds * 0.5f):0} s after the warm-up, the run ended first)");
            if (rigProbeOn != null) sb.AppendLine(rigProbeOn.Report());
            if (mechDeathOn != null)
            {
                sb.AppendLine("NOT A BENCHMARK: -sfmechdeath held the camera on its own Mech and added units; read its lines, not this report's fps");
                sb.AppendLine(mechDeathOn.Report());
            }
            {
                var scatter = FindAnyObjectByType<GroundScatter>();
                var plantsDrawn = FindAnyObjectByType<VegetationRenderer>();
                if (scatter != null)
                    sb.AppendLine($"vegetation: {scatter.InstanceCount} ground instances grown, {scatter.FlowerCount} flower clumps; last frame {scatter.DrawnLastFrame} grass and flower clumps drawn" +
                                  $"{(scatter.legacyDraw ? " (old draw path)" : "")}, {(plantsDrawn != null ? plantsDrawn.DrawnLastFrame : 0)} plants" +
                                  (vegProbe > 0f ? $"; camera held on the wood at zoom {vegProbe:0}" : ""));
            }
            if (world != null)
                sb.AppendLine($"tactical: {world.ShotsFired} rounds, {world.ShotsHit} struck; sight rules {(world.SightMs - sight0) / Mathf.Max(1, frames.Count):0.000} ms a frame, shots' lines {(world.LinesMs - lines0) / Mathf.Max(1, frames.Count):0.000}");
            sb.AppendLine($"peak entities {maxEntities} · peak projectiles {maxProjectiles} · lowest render scale {minScale:0.00}, average {(scaleFrames > 0 ? scaleSum / scaleFrames : 1.0):0.00}" +
                          (mechFrames.Count > 0 ? $" ({mechScaleSum / mechFrames.Count:0.00} with a Mech in view)" : "") +
                          $" · shadows {(GraphicsSettings.currentRenderPipeline is UniversalRenderPipelineAsset ua ? ua.shadowDistance : 0f):0} m");
            sb.AppendLine(AimReport());
            sb.AppendLine($"game time {(world != null ? world.time : 0f):0}s · winner {(world == null ? -1 : world.winner)}{(world != null && world.Drawn ? " (a draw)" : "")}");
            sb.AppendLine($"capes: peak {maxCapes} worn, peak {maxClothCapes} as cloth at once" + (System.Array.IndexOf(DevFlags.Args, "-sfnocapes") >= 0 ? " (-sfnocapes)" : StarForge.View.InfantryCape.All ? " (-sfallcapes)" : ""));
            sb.AppendLine($"simulation p50 {Pct(simFrames, 0.5f):0.0} · p95 {Pct(simFrames, 0.95f):0.0} · p99 {Pct(simFrames, 0.99f):0.0} · max {Pct(simFrames, 1f):0.0} ms " +
                          $"(AIs p99 {Pct(tickFrames, 0.99f):0.0}, Mech brains p99 {Pct(brainFrames, 0.99f):0.0}, max {Pct(brainFrames, 1f):0.0} ms); " +
                          $"{gcTotal} GCs, {islandTotal} NavMesh island builds" +
                          (world != null && world.Islands != null ? $" (last {world.Islands.TriangulateMs + world.Islands.WalkMs + world.Islands.LabelMs:0} ms)" : ""));
            sb.AppendLine($"frames over 40 ms: {longFrames}; with the simulation over 12 ms {longSim} (AIs {longTicked}), with a GC {longGc}, with an island build {longIsland}");
            if (timed > 0)
            {
                // The game's own cost, apart from waiting on the display: the frame rate it could
                // hold is set by the slower of the main thread (less its wait), the render thread
                // and the GPU. The CPU split stands even when Metal timed no GPU frame.
                float Avg(List<float> v) { if (v.Count == 0) return 0f; double a = 0; foreach (var x in v) a += x; return (float)(a / v.Count); }
                float mainWork = Avg(cpuMain) - Avg(presentWait);
                float bound = Mathf.Max(mainWork, Mathf.Max(Avg(cpuRender), Avg(gpu)));
                string gpuPart = gpu.Count > 0 ? $"GPU {Avg(gpu):0.0} (p50 {Pct(gpu, 0.5f):0.0}, p95 {Pct(gpu, 0.95f):0.0})" : "GPU not timed";
                sb.AppendLine($"frame timing ({timed} frames, GPU timed on {gpu.Count}): main thread {Avg(cpuMain):0.0} ms (p50 {Pct(cpuMain, 0.5f):0.0}) of which waiting to present {Avg(presentWait):0.0} (p95 {Pct(presentWait, 0.95f):0.0}), " +
                              $"render thread {Avg(cpuRender):0.0} (p95 {Pct(cpuRender, 0.95f):0.0}), {gpuPart} ms -> the game's own cost allows ~{1000f / Mathf.Max(0.1f, bound):0} fps");
                if (longTimed > 0)
                    sb.AppendLine($"frames over 40 ms averaged {longWait / longTimed:0.0} ms waiting to present and {longGpu / longTimed:0.0} ms of GPU");
            }
            else sb.AppendLine("frame timing: no frame timed (a build without enableFrameTimingStats, or the Editor)");
            if (catchStallPath != null) sb.AppendLine("stall catcher: " + StallCatcher.Summary());
            if (mechFrames.Count > 0)
            {
                mechFrames.Sort();
                float mavg = 0f;
                foreach (var f in mechFrames) mavg += f;
                mavg /= mechFrames.Count;
                sb.AppendLine($"with a Mech in view: {mechFrames.Count} frames, avg {mavg:0.00} ms ({1000f / Mathf.Max(0.01f, mavg):0.0} fps) · p95 {mechFrames[(int)(0.95f * (mechFrames.Count - 1))]:0.00} ms · {mechLong} over 40 ms");
            }
            if (world != null)
                for (int t = 0; t < 2; t++)
                {
                    var F = world.factions[t];
                    var m = world.MechOf(t);
                    sb.AppendLine($"team {t} Mech: {(F.design != null ? F.design.ToString() : "-")}; bay {(F.bay != null ? "standing" : F.bayLost ? "lost" : F.bayPlaced ? "?" : "never raised")}, " +
                                  $"mech {(m != null ? $"alive {m.hp:0}/{m.MaxHp:0}, {m.kills} kills" : F.mechLost ? "lost" : F.mechDropped ? "?" : "not dropped")}, upgrades {string.Join("", F.upgrades)}");
                    // The wider roster that side fielded (both sides are the Commander in a benchmark).
                    var ai = GameBootstrap.Instance != null ? (t == 1 ? GameBootstrap.Instance.AI : GameBootstrap.Instance.PlayerProxy) : null;
                    if (ai != null)
                    {
                        var trained = new StringBuilder();
                        for (int i = (int)UnitType.Mech + 1; i < (int)UnitType.Count; i++)
                            if (ai.Dbg.trained[i] > 0) trained.Append(trained.Length > 0 ? ", " : "").Append($"{(UnitType)i} {ai.Dbg.trained[i]}");
                        sb.AppendLine($"team {t} wider roster trained: {(trained.Length > 0 ? trained.ToString() : "none")}");
                    }
                }
            if (musicFrames > 0)
            {
                var avgMusic = musicSum / musicFrames;
                sb.AppendLine($"music layers avg calm {avgMusic.x:0.00} · tension {avgMusic.y:0.00} · combat {avgMusic.z:0.00} · combat layer up {combatMusicTime:0}s");
            }
            string text = sb.ToString();
            Debug.Log("[Benchmark]\n" + text);
            try { File.WriteAllText(outPath, text); } catch { /* the log copy is enough */ }
            StallCatcher.Stop();
            Application.Quit();
        }
    }
}
