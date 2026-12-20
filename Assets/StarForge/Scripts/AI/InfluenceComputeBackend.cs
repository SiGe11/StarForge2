// InfluenceComputeBackend.cs — the influence field as a Metal compute kernel.
//
// The dispatch is asynchronous: results come back through AsyncGPUReadback a
// frame or two later and the AI uses the latest completed field. At 6 thinks
// per second that latency is well inside the AI's own reaction delay, and it
// keeps the render thread from ever stalling on a synchronous readback.
// An evaluation run (GameWorld.RepeatField) waits at the next think for a field
// not yet back: how many frames a readback takes is the wall clock's, and it
// decided which field a think read, so two runs of one seed played two games.
using System.Diagnostics;
using Unity.Collections;
using UnityEngine;
using UnityEngine.Rendering;
using StarForge.World;
using Unity.Scripting.LifecycleManagement;

namespace StarForge.AI
{
    [NoAutoStaticsCleanup]
    public sealed class InfluenceComputeBackend : IInfluenceBackend, System.IDisposable
    {
        readonly ComputeShader shader;
        readonly int kernel;
        ComputeBuffer unitBuffer;
        ComputeBuffer fieldBuffer;
        float[] latest;
        bool pending, hasLatest;
        readonly Stopwatch sw = new Stopwatch();
        AsyncGPUReadbackRequest request;
        bool waiting;
        int dispatchFrame;

        /// <summary>Readback delays in frames over a run, for the evaluation report (AIEvalRunner resets them;
        /// measurement only). <see cref="LandedIn"/>: fields whose callback came before the next think, by frames
        /// from dispatch to callback; <see cref="WaitedAt"/>: fields still out at the next think and waited for there
        /// (RepeatField), by frames from dispatch to that think. The last bin holds every delay from DelayBins - 1 on.</summary>
        public const int DelayBins = 257;
        public static readonly int[] LandedIn = new int[DelayBins], WaitedAt = new int[DelayBins];
        /// <summary>The same, counted (the trace marks the steps they change on).</summary>
        public static int Landings, Waits;
        public static void ResetDelays()
        {
            System.Array.Clear(LandedIn, 0, DelayBins);
            System.Array.Clear(WaitedAt, 0, DelayBins);
            Landings = Waits = 0;
        }

        // Built once: Commander.Think reads it every pass (a new concatenated string each time).
        string name;
        public string Name => name ??= "GPU compute (" + SystemInfo.graphicsDeviceType + ")";
        public float LastMs { get; private set; }

        InfluenceComputeBackend(ComputeShader cs)
        {
            shader = cs;
            kernel = cs.FindKernel("CSMain");
        }

        public static InfluenceComputeBackend TryCreate()
        {
            if (!SystemInfo.supportsComputeShaders || !SystemInfo.supportsAsyncGPUReadback) return null;
            var cs = Resources.Load<ComputeShader>("InfluenceField");
            return cs != null ? new InfluenceComputeBackend(cs) : null;
        }

        public bool Compute(InfluenceUnit[] units, int count, int gridN, float cellSize, float[] field)
        {
            int cells = gridN * gridN * InfluenceMap.CHANNELS;
            if (fieldBuffer == null || fieldBuffer.count != cells)
            {
                fieldBuffer?.Release();
                fieldBuffer = new ComputeBuffer(cells, sizeof(float));
                latest = new float[cells];
                hasLatest = false;
            }
            if (unitBuffer == null || unitBuffer.count < Mathf.Max(1, count))
            {
                unitBuffer?.Release();
                unitBuffer = new ComputeBuffer(Mathf.NextPowerOfTwo(Mathf.Max(64, count)), 32);
            }

            // The last think's field, waited for if still out (evaluation runs only): this think reads it as one at
            // 1x does, where it is back a frame or two after the dispatch.
            if (pending && (GameWorld.Repeatable & GameWorld.RepeatField) != 0)
            {
                WaitedAt[Mathf.Clamp(Time.frameCount - dispatchFrame, 0, DelayBins - 1)]++;
                Waits++;
                waiting = true;   // a callback the wait runs is this think's, not a landing of its own
                request.WaitForCompletion();
                waiting = false;
                if (pending) Land(request);   // the wait did not run the callback: take the data now (OnReadback drops it later)
            }

            if (!pending)
            {
                unitBuffer.SetData(units, 0, 0, count);
                shader.SetInt("_Count", count);
                shader.SetInt("_N", gridN);
                shader.SetFloat("_Cell", cellSize);
                shader.SetBuffer(kernel, "_Units", unitBuffer);
                shader.SetBuffer(kernel, "_Field", fieldBuffer);
                int groups = (gridN + 7) / 8;
                sw.Restart();
                shader.Dispatch(kernel, groups, groups, 1);
                pending = true;
                dispatchFrame = Time.frameCount;
                request = AsyncGPUReadback.Request(fieldBuffer, OnReadback);
            }

            if (!hasLatest) return false;
            System.Array.Copy(latest, field, cells);
            return true;
        }

        void OnReadback(AsyncGPUReadbackRequest req)
        {
            // Under RepeatField a field taken at a think is not this one: its callback may come after the next
            // dispatch, even after two (thinks on consecutive frames), and must not land as the new field.
            if ((GameWorld.Repeatable & GameWorld.RepeatField) != 0 && !req.Equals(request)) return;
            if (!pending || fieldBuffer == null) return;   // disposed with one out (play stopped, the next game began): not a landing
            if (!waiting) { LandedIn[Mathf.Clamp(Time.frameCount - dispatchFrame, 0, DelayBins - 1)]++; Landings++; }
            Land(req);
        }

        void Land(AsyncGPUReadbackRequest req)
        {
            pending = false;
            if (req.hasError || latest == null) return;
            NativeArray<float> data = req.GetData<float>();
            if (data.Length != latest.Length) return;
            data.CopyTo(latest);
            hasLatest = true;
            LastMs = (float)sw.Elapsed.TotalMilliseconds;
        }

        public void Dispose()
        {
            unitBuffer?.Release();
            fieldBuffer?.Release();
            unitBuffer = fieldBuffer = null;
        }
    }
}
