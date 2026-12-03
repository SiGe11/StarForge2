// AdaptiveResolution.cs — trades render scale for frame rate under sustained
// load (thermal throttling on a fanless laptop), with FSR upscaling keeping the
// Retina panel sharp.
//
// Two lessons from the original's controller, kept here: a step up multiplies
// the pixel count by (new/old)^2, so the test is whether the *target* scale
// fits the budget; and against something bursty sharing the GPU, a naive
// controller climbs in every quiet spell and drops in every busy one forever,
// so each undone climb doubles the clean run the next one must see.
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace StarForge.View
{
    public sealed class AdaptiveResolution : MonoBehaviour
    {
        /// <summary>The frame time the length rule (vsync off) holds: the frame budget
        /// (DisplaySettings.FrameBudgetMs) plus a margin, 16.9 ms at 60 Hz as every preset had.</summary>
        public float TargetMs => DisplaySettings.FrameBudgetMs(out _) + 0.2333f;
        public float minScale = 0.7f;
        public float maxScale = 1f;
        public float step = 0.1f;

        UniversalRenderPipelineAsset urp;
        float originalScale = 1f;
        float scale = 1f;
        float avgMs = 16f;
        float overTime, cleanTime;
        float requiredClean = 4f;
        float lastClimbT = -100f;
        float clock;   // seconds of frames fed (Tick)

        public float Scale => scale;
        /// <summary>For the benchmark's report: how often the resolution changed (each one
        /// can be seen) and how long a clean spell the next climb must now wait for.</summary>
        public int Changes { get; private set; }
        public float RequiredClean => requiredClean;

        void OnEnable()
        {
            urp = GraphicsSettings.currentRenderPipeline as UniversalRenderPipelineAsset;
            if (urp != null)
            {
                originalScale = urp.renderScale;
                // Inside the preset's bounds from the start: QualityController (order -60) set them
                // in its Awake, before this, and the asset comes back at 1.0 after every scene load,
                // so a saved Battery (max 0.85) ran at 1.0 under light load, never stepping down.
                scale = Mathf.Clamp(urp.renderScale, minScale, maxScale);
                urp.renderScale = scale;
            }
        }

        void OnDisable()
        {
            // The pipeline asset is shared with the editor; leave it as we found it.
            if (urp != null) urp.renderScale = originalScale;
        }

        void Update() => Tick(Time.unscaledDeltaTime);

        /// <summary>One frame of <paramref name="dt"/> seconds. Update feeds the real frame; a trial
        /// (ResolutionTrials.AdaptiveClimb) feeds made-up ones, so the rules run on their own clock.</summary>
        public void Tick(float dt)
        {
            clock += dt;
            if (urp == null) return;
            float ms = dt * 1000f;
            if (ms > 250f) return;   // hitches (loading, focus changes) are not load
            // A frame limiter holds frames at its interval however light the load, as vsync does, so
            // the length rule below never saw room to climb under one (vsync off with a cap, or a cap
            // that is no fraction of the refresh): one fight left the scale at its floor for the match.
            if (QualitySettings.vSyncCount > 0 || Application.targetFrameRate > 0) { SyncedUpdate(ms, dt); return; }
            avgMs = Mathf.Lerp(avgMs, ms, 0.05f);
            float targetMs = TargetMs;

            if (avgMs > targetMs + 1.5f)
            {
                overTime += dt;
                cleanTime = 0f;
                if (overTime > 1.5f && scale > minScale + 1e-3f)
                {
                    // Dropping soon after a climb means the climb did not fit: back off harder.
                    if (clock - lastClimbT < 6f) requiredClean = Mathf.Min(120f, requiredClean * 2f);
                    Set(scale - step);
                    overTime = 0f;
                }
            }
            else
            {
                overTime = 0f;
                float next = Mathf.Min(maxScale, scale + step);
                float predicted = avgMs * (next * next) / (scale * scale);
                if (next > scale + 1e-3f && predicted < targetMs - 1f)
                {
                    cleanTime += dt;
                    if (cleanTime > requiredClean)
                    {
                        Set(next);
                        lastClimbT = clock;
                        cleanTime = 0f;
                    }
                }
                else cleanTime = 0f;
            }
        }

        /// <summary>Forgets the load seen so far and starts again at the top scale (a trial between its runs).</summary>
        public void ResetState()
        {
            scale = maxScale;
            if (urp != null) urp.renderScale = scale;
            avgMs = 16f;
            overTime = cleanTime = 0f;
            requiredClean = 4f;
            lastClimbT = -100f;
            missRate = 0f;
            Changes = 0;
        }

        // With vsync or a frame limiter (a match always has one) a frame's length
        // cannot fall below 16.7 ms at 60 Hz however light the load, so the rule above
        // could never see room to climb, and one heavy fight left the picture at the
        // floor for the rest of the match. Here the load is how often a frame runs past one
        // and a half frame budgets (DisplaySettings.MissThresholdMs: the budget is the vsync
        // interval or the frame cap, whichever is longer, so a 120 Hz panel capped at 60 judges
        // as the Neo's 60 Hz one does; against one 120 Hz refresh nearly every frame missed),
        // 25 ms at 60 Hz: past missHigh (at 60 Hz, a share m missed is 60/(1+m) fps, so 60% is 37.5
        // and 71% is 35) the scale comes down; after a clean spell under missLow it tries a
        // step up, and a climb that is undone soon after makes the next one wait twice as
        // long, as above. The share settles well under missHigh (near 44% at 0.60), and the
        // scale can climb in a fight only if missLow is above that fight's share. The preset
        // sets both (QualityController).
        public float missHigh = 0.15f, missLow = 0.04f;
        float missRate;

        void SyncedUpdate(float ms, float dt)
        {
            float budget = DisplaySettings.FrameBudgetMs(out float refresh);
            float missed = ms > DisplaySettings.MissThresholdMs(budget, refresh) ? 1f : 0f;
            missRate = Mathf.Lerp(missRate, missed, 0.03f);
            if (missRate > missHigh)
            {
                overTime += dt;
                cleanTime = 0f;
                if (overTime > 1.5f && scale > minScale + 1e-3f)
                {
                    if (clock - lastClimbT < 6f) requiredClean = Mathf.Min(120f, requiredClean * 2f);
                    Set(scale - step);
                    overTime = 0f;
                    // Judge the new scale on its own frames. On High this start, 0.30, is under
                    // missLow, so the clean timer runs at once: a real share above missLow
                    // crosses back in about a second, against the 4 s a climb needs.
                    missRate = missHigh * 0.5f;
                }
            }
            else
            {
                overTime = 0f;
                if (missRate < missLow && scale < maxScale - 1e-3f)
                {
                    cleanTime += dt;
                    if (cleanTime > requiredClean)
                    {
                        Set(scale + step);
                        lastClimbT = clock;
                        cleanTime = 0f;
                    }
                }
                else cleanTime = 0f;
            }
        }

        /// <summary>Brings the scale inside new bounds at once: a preset picked mid-match changes
        /// them, and the scale was clamped only at its next step, which light load never takes
        /// (Battery picked at scale 1.0 stayed over its 0.85 cap).</summary>
        public void Reclamp()
        {
            if (isActiveAndEnabled && urp != null && (scale < minScale - 1e-4f || scale > maxScale + 1e-4f)) Set(scale);
        }

        void Set(float s)
        {
            float next = Mathf.Clamp(Mathf.Round(s * 100f) / 100f, minScale, maxScale);
            if (!Mathf.Approximately(next, scale)) Changes++;
            scale = next;
            urp.renderScale = scale;
        }
    }
}
