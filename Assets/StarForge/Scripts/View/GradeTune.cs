// GradeTune.cs — try a colour grade for one run of the player.
//
//   -sfgrade neutral            the tonemapper alone (neutral | aces | agx | none)
//   -sfgrade neutral,0.45,20,8  and post exposure (EV), contrast, saturation
//
// A grade is judged by pictures from the built player (the gallery), and the scene's own
// grade is a generated asset (MapBuilder.BuildPostProcessing): this lays a global volume
// over it for one run so two grades can be photographed from one build. Below the night's
// volume (priority 10), so a night still grades itself. Nothing here runs without the
// flag, and nothing is saved.
using System;
using System.Globalization;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace StarForge.View
{
    public static class GradeTune
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Apply()
        {
            var args = Environment.GetCommandLineArgs();
            int at = Array.IndexOf(args, "-sfgrade");
            if (at < 0 || at + 1 >= args.Length) return;
            var parts = args[at + 1].Split(',');
            TonemappingMode mode;
            switch (parts[0].ToLowerInvariant())
            {
                case "neutral": mode = TonemappingMode.Neutral; break;
                case "aces": mode = TonemappingMode.ACES; break;
                case "agx": mode = TonemappingMode.AgX; break;      // backlog 70: URP 17.7's AgX at its own contrast and mid-grey
                case "none": mode = TonemappingMode.None; break;
                default: Debug.LogWarning($"[StarForge] -sfgrade {args[at + 1]}: want neutral|aces|agx|none[,exposure,contrast,saturation]"); return;
            }
            var v = new float[3];
            bool numbers = parts.Length == 4;
            for (int k = 0; numbers && k < 3; k++)
                numbers = float.TryParse(parts[k + 1], NumberStyles.Float, CultureInfo.InvariantCulture, out v[k]);
            if (parts.Length != 1 && !numbers) { Debug.LogWarning($"[StarForge] -sfgrade {args[at + 1]}: want neutral|aces|agx|none[,exposure,contrast,saturation]"); return; }

            var go = new GameObject("GradeTune Volume");
            UnityEngine.Object.DontDestroyOnLoad(go);
            var vol = go.AddComponent<Volume>();
            vol.isGlobal = true;
            vol.priority = 5f;
            var profile = ScriptableObject.CreateInstance<VolumeProfile>();
            profile.Add<Tonemapping>(true).mode.Override(mode);
            if (numbers)
            {
                var ca = profile.Add<ColorAdjustments>(false);   // only the three below: the scene's filter and hue stay
                ca.postExposure.Override(v[0]);
                ca.contrast.Override(v[1]);
                ca.saturation.Override(v[2]);
            }
            vol.sharedProfile = profile;
            Debug.Log($"[StarForge] -sfgrade {mode}" + (numbers ? $", exposure {v[0]}, contrast {v[1]}, saturation {v[2]}" : ""));
        }
    }
}
