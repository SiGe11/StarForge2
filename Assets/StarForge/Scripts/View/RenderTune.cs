// RenderTune.cs — try one of Unity 6.7's rendering options for one run of the player (backlog 70).
//
//   -sfupscaler apple.metalfx-spatial   that upscaler in FSR 1's place (any id URP registered; MetalFX needs the
//                                       com.unity.modules.metalfx module and macOS: elsewhere FSR 1 is drawn)
//   -sfao gtao[,minpx]                  AO by GTAO, which adds a depth-normals prepass over every opaque; minpx its
//                                       floor in pixels (URP's 40 unless given)
//   -sfao ssaonormals                   today's SSAO reading that prepass's normals: the prepass's price alone
//   -sfmsaa 1|2|4                       MSAA samples in place of the preset's: URP 17.7's MetalFX Spatial draws a
//                                       black checkerboard over a 2x MSAA target, so its arm runs at 1
//   (AgX: -sfgrade agx, GradeTune)
//
// Judged by gallery and fps pairs from one build, as GradeTune: a global volume over the scene's for one run,
// below the night's (priority 10). It overrides only what the flag names; every other AO value stays the default
// profile's (RenderSetup.SetAmbientOcclusion). Nothing here runs without its flag, and nothing is saved.
using System;
using System.Globalization;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace StarForge.View
{
    public static class RenderTune
    {
        public const string MetalFXSpatialId = "apple.metalfx-spatial";

        static string Arg(string flag)
        {
            var args = Environment.GetCommandLineArgs();
            int at = Array.IndexOf(args, flag);
            return at >= 0 && at + 1 < args.Length ? args[at + 1] : null;
        }

        // Before the first scene, so QualityController.Awake already picks it; null in every run without the flag
        // (statics outlive an Editor play session).
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void ReadOverrides()
        {
            QualityController.UpscalerOverride = Arg("-sfupscaler");
            if (QualityController.UpscalerOverride != null) Debug.Log($"[StarForge] -sfupscaler {QualityController.UpscalerOverride}");
            string msaa = Arg("-sfmsaa");
            QualityController.MsaaOverride = msaa == "1" || msaa == "2" || msaa == "4" ? int.Parse(msaa, CultureInfo.InvariantCulture) : -1;
            if (msaa != null) Debug.Log($"[StarForge] -sfmsaa {msaa}" + (QualityController.MsaaOverride < 0 ? ": want 1, 2 or 4, ignored" : ""));
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void ApplyAO()
        {
            string arg = Arg("-sfao");
            if (arg == null) return;
            var parts = arg.Split(',');
            bool gtao = parts[0].Equals("gtao", StringComparison.OrdinalIgnoreCase);
            if (!gtao && !parts[0].Equals("ssaonormals", StringComparison.OrdinalIgnoreCase))
            {
                Debug.LogWarning($"[StarForge] -sfao {arg}: want gtao[,minpx] | ssaonormals");
                return;
            }
            int minPx = -1;
            if (parts.Length > (gtao ? 2 : 1) || gtao && parts.Length == 2 &&
                (!int.TryParse(parts[1], NumberStyles.Integer, CultureInfo.InvariantCulture, out minPx) || minPx < 1 || minPx > 256))
            {
                Debug.LogWarning($"[StarForge] -sfao {arg}: want gtao[,minpx 1-256] | ssaonormals");
                return;
            }

            var profile = ScriptableObject.CreateInstance<VolumeProfile>();
            var ao = profile.Add<ScreenSpaceAmbientOcclusionVolumeOverride>(false);
            // The override's properties set a value but not its override flag, and the parameters are private:
            // find them by type (one parameter each of these enums) or, for the int, by the value the property moved.
            foreach (var p in ao.parameters)
            {
                if (gtao && p is VolumeParameter<ScreenSpaceAmbientOcclusionMode> mode) mode.Override(ScreenSpaceAmbientOcclusionMode.GTAO);
                if (!gtao && p is VolumeParameter<ScreenSpaceAmbientOcclusionDepthSource> src) src.Override(ScreenSpaceAmbientOcclusionDepthSource.DepthNormals);
            }
            if (minPx > 0)
            {
                var before = new int[ao.parameters.Count];
                for (int i = 0; i < before.Length; i++)
                    if (ao.parameters[i] is VolumeParameter<int> n) before[i] = n.value;
                ao.minimumRadiusInPixels = minPx;
                for (int i = 0; i < before.Length; i++)
                    if (ao.parameters[i] is VolumeParameter<int> n && n.value != before[i]) n.overrideState = true;
            }

            var go = new GameObject("RenderTune Volume");
            UnityEngine.Object.DontDestroyOnLoad(go);
            var vol = go.AddComponent<Volume>();
            vol.isGlobal = true;
            vol.priority = 4f;   // under GradeTune's 5 and the night's 10; neither carries an AO override
            vol.sharedProfile = profile;
            Debug.Log($"[StarForge] -sfao {(gtao ? "GTAO" : "SSAO from depth-normals")}" + (minPx > 0 ? $", minimum radius {minPx} px" : ""));
        }
    }
}
