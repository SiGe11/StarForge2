// SkyTrials.cs -- the day sky as the Battlefield scene has it, against what Tools/blender/pack_sky.py
// says it made (Tools/blender/sky_day.json). Edit mode, a second or two, nothing saved.
//
//   Tools/editor.sh call StarForge.EditorTools.SkyTrials.Import        reimport the picture by its rule, read it back
//   Tools/editor.sh call StarForge.EditorTools.SkyTrials.Check         after Build step 3
//   Tools/editor.sh call StarForge.EditorTools.SkyTrials.CheckPlanted  the control: against Temp/sky_planted.json
//                                                                      (pack_sky.py ... --plant-roll 20), must read 20 off
//
// What it can tell: the ambient probe Unity baked from the sky (what lights the shade) lights the six
// axes as the packer's own order-2 projection of the picture says, and leans the same way: a sky turned,
// mirrored, wrongly exposed or imported in the wrong colour space fails. The scene's sun stands where
// the packer rolled the photographed one to. The night's probe is the engine's own three-colour ambient.
// What it cannot: how the reflection reads on steel or water (pictures: the gallery).
using System.Collections.Generic;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using StarForge.View;

namespace StarForge.EditorTools
{
    public static class SkyTrials
    {
        public const string RecordPath = "Tools/blender/sky_day.json";
        public const string PlantedPath = "Temp/sky_planted.json";
        const float ProbeTolerance = 0.015f, LeanTolerance = 3f, SunTolerance = 0.5f;

        [System.Serializable]
        class Record
        {
            public float[] probe_px, probe_nx, probe_py, probe_ny, probe_pz, probe_nz;
            public float probe_lean_azimuth_deg, probe_lean_elevation_deg, sun_game_azimuth_deg, sun_game_elevation_deg;
            public float planted_roll_deg, sun_photo_over_game, scale;
            public float[] sun_game_e_over_pi;
            public string source, exr_md5, fill, balance;
            public int[] size;
        }

        static readonly Vector3[] Axes = { Vector3.right, Vector3.left, Vector3.up, Vector3.down, Vector3.forward, Vector3.back };
        static readonly string[] AxisNames = { "+x", "-x", "+y", "-y", "+z", "-z" };
        static float Luma(Color c) => 0.2126f * c.r + 0.7152f * c.g + 0.0722f * c.b;

        /// <summary>The up-facing light a dusk ramp has over the old three-colour ramp's, as a share of what it
        /// has at level 0: null when it falls by at least 0.02 at each quarter and ends within 0.002 of 0.</summary>
        static string FadeFault(System.Func<float, SphericalHarmonicsL2> ramp, out string shares)
        {
            var up = new[] { Vector3.up }; var a = new Color[1]; var b = new Color[1];
            float Excess(float k) { ramp(k).Evaluate(up, a); FXDirector.OldRamp(k).Evaluate(up, b); return Luma(a[0]) - Luma(b[0]); }
            float e0 = Excess(0f), prev = 1f;
            string fault = e0 > 1e-4f ? null : "the doubled day has no excess at night level 0";
            var sb = new StringBuilder();
            foreach (float k in new[] { 0.25f, 0.5f, 0.75f, 1f })
            {
                float share = Excess(k) / Mathf.Max(1e-6f, e0);
                sb.Append($"{(sb.Length > 0 ? " " : "")}{share:0.000}");
                if (fault == null && share > prev - 0.02f) fault = $"the day's excess does not fade at night level {k:0.00} ({share:0.000} after {prev:0.000})";
                prev = share;
            }
            if (fault == null && Mathf.Abs(prev) > 0.002f) fault = $"the day's excess is not gone at night level 1 ({prev:0.000})";
            shares = sb.ToString();
            return fault;
        }
        static float Wrap(float deg) => Mathf.Repeat(deg + 180f, 360f) - 180f;

        /// <summary>The picture imported again by its rule (a file that arrived before the rule compiled
        /// keeps the old settings), and what the importer made of it.</summary>
        public static string Import()
        {
            string path = MapBuilder.SkyTexturePath;
            if (!File.Exists(path)) return $"FAILED: {path} is missing";
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
            var tex = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
            if (tex == null) return $"FAILED: {path} did not import as a texture";
            bool ok = tex.width == 1024 && tex.height == 512 && tex.wrapModeU == TextureWrapMode.Repeat && tex.wrapModeV == TextureWrapMode.Clamp &&
                      tex.mipmapCount > 1 && GraphicsFormatUtilityIsHdr(tex);
            return $"{(ok ? "PASS" : "FAIL")} SkyImport: {tex.width} x {tex.height}, {tex.graphicsFormat}, {tex.mipmapCount} mips, wrap {tex.wrapModeU}/{tex.wrapModeV} " +
                   "(want 1024 x 512, a float format, mips, Repeat/Clamp)";
        }

        static bool GraphicsFormatUtilityIsHdr(Texture2D tex) =>
            UnityEngine.Experimental.Rendering.GraphicsFormatUtility.IsHDRFormat(tex.graphicsFormat);

        /// <summary>The engine's own three-colour ambient as a probe, a colour at a time: red is the sky
        /// colour's nine coefficients, green the equator's, blue the ground's (the map is linear, and 0 and 1
        /// are the same in sRGB and linear). FXDirector.ThreeColourProbe carries these numbers, so a night's
        /// ambient is the engine's without the mode ever being switched in a match.</summary>
        public static string TrilightBasis()
        {
            if (EditorApplication.isPlaying) return "FAILED: edit mode only";
            var keepMode = RenderSettings.ambientMode;
            var keepProbe = RenderSettings.ambientProbe;
            Color keepSky = RenderSettings.ambientSkyColor, keepEq = RenderSettings.ambientEquatorColor, keepGround = RenderSettings.ambientGroundColor;
            var sb = new StringBuilder("TrilightBasis:");
            try
            {
                RenderSettings.ambientMode = AmbientMode.Trilight;
                RenderSettings.ambientSkyColor = new Color(1f, 0f, 0f); RenderSettings.ambientEquatorColor = new Color(0f, 1f, 0f); RenderSettings.ambientGroundColor = new Color(0f, 0f, 1f);
                var p = RenderSettings.ambientProbe;
                string[] names = { "sky", "equator", "ground" };
                for (int ch = 0; ch < 3; ch++)
                {
                    sb.Append($" {names[ch]} {{");
                    for (int c = 0; c < 9; c++) sb.Append($"{(c > 0 ? ", " : " ")}{p[ch, c].ToString("R", System.Globalization.CultureInfo.InvariantCulture)}f");
                    sb.Append(" }");
                }
                var six = new Color[3];
                p.Evaluate(new[] { Vector3.up, Vector3.forward, Vector3.down }, six);
                sb.Append($"; lit up {six[0].r:0.0000} {six[0].g:0.0000} {six[0].b:0.0000}, sideways {six[1].r:0.0000} {six[1].g:0.0000} {six[1].b:0.0000}, down {six[2].r:0.0000} {six[2].g:0.0000} {six[2].b:0.0000}");
            }
            finally
            {
                RenderSettings.ambientSkyColor = keepSky; RenderSettings.ambientEquatorColor = keepEq; RenderSettings.ambientGroundColor = keepGround;
                RenderSettings.ambientMode = AmbientMode.Custom;
                RenderSettings.ambientProbe = keepProbe;
                RenderSettings.ambientMode = keepMode;
            }
            return sb.ToString();
        }

        public static string Check() => Run(RecordPath, false);
        public static string CheckPlanted() => Run(PlantedPath, true);

        static string Run(string recordPath, bool control)
        {
            if (EditorApplication.isPlaying) return "FAILED: edit mode only";
            if (!File.Exists(recordPath)) return $"FAILED: {recordPath} is missing (Tools/blender/pack_sky.py)";
            var rec = JsonUtility.FromJson<Record>(File.ReadAllText(recordPath));
            if (rec == null || rec.probe_px == null || rec.probe_px.Length != 3) return $"FAILED: {recordPath} holds no probe";
            var scene = SceneManager.GetActiveScene();
            if (scene.path != MapBuilder.ScenePath)
            {
                if (scene.isDirty) return $"FAILED: the open scene ({scene.path}) has unsaved changes; open {MapBuilder.ScenePath}";
                scene = EditorSceneManager.OpenScene(MapBuilder.ScenePath, OpenSceneMode.Single);
            }
            var faults = new List<string>();
            var sb = new StringBuilder();
            bool dirtyBefore = scene.isDirty;

            // The picture and the scene's use of it.
            string texPath = MapBuilder.SkyTexturePath;
            var tex = AssetDatabase.LoadAssetAtPath<Texture2D>(texPath);
            string md5 = "";
            if (File.Exists(texPath))
                using (var h = MD5.Create()) md5 = System.BitConverter.ToString(h.ComputeHash(File.ReadAllBytes(texPath))).Replace("-", "").ToLowerInvariant();
            if (tex == null) faults.Add("no sky picture");
            if (md5 != rec.exr_md5) faults.Add("the picture is not the record's (pack again, copy both)");
            var sky = RenderSettings.skybox;
            bool skyOk = sky != null && sky.shader != null && sky.shader.name == "Skybox/Panoramic" && sky.GetTexture("_MainTex") == tex &&
                         Mathf.Abs(sky.GetFloat("_Rotation")) < 1e-4f && Mathf.Abs(sky.GetFloat("_Exposure") - MapBuilder.SkyExposure) < 1e-4f &&
                         !sky.IsKeywordEnabled("_MAPPING_6_FRAMES_LAYOUT");
            if (!skyOk) faults.Add("the scene's sky is not this picture, unturned, at its exposure");
            bool modeOk = RenderSettings.ambientMode == AmbientMode.Skybox && RenderSettings.defaultReflectionMode == DefaultReflectionMode.Skybox &&
                          Mathf.Abs(RenderSettings.ambientIntensity - 1f) < 1e-4f;
            if (!modeOk) faults.Add("ambient or reflection not from the sky");
            var refl = ReflectionProbe.defaultTexture;
            sb.Append($"sky {(sky != null && sky.shader != null ? sky.shader.name : "none")}, ambient {RenderSettings.ambientMode} x{RenderSettings.ambientIntensity:0.00}, " +
                      $"reflection {RenderSettings.defaultReflectionMode} {(refl != null ? refl.width : 0)} px x{RenderSettings.reflectionIntensity:0.00}; ");

            // The sun the packer rolled the sky to.
            var sun = RenderSettings.sun;
            if (sun == null) faults.Add("no sun");
            else
            {
                Vector3 toSun = -sun.transform.forward;
                float az = Mathf.Atan2(toSun.z, toSun.x) * Mathf.Rad2Deg, el = Mathf.Asin(Mathf.Clamp(toSun.y, -1f, 1f)) * Mathf.Rad2Deg;
                float dAz = Wrap(az - rec.sun_game_azimuth_deg), dEl = el - rec.sun_game_elevation_deg;
                Color lit = sun.color.linear * sun.intensity;
                float dSun = rec.sun_game_e_over_pi != null && rec.sun_game_e_over_pi.Length == 3
                    ? Mathf.Max(Mathf.Abs(lit.r - rec.sun_game_e_over_pi[0]), Mathf.Max(Mathf.Abs(lit.g - rec.sun_game_e_over_pi[1]), Mathf.Abs(lit.b - rec.sun_game_e_over_pi[2])))
                    : 99f;
                if (Mathf.Abs(dAz) > SunTolerance || Mathf.Abs(dEl) > SunTolerance) faults.Add("the sun has moved since the sky was packed");
                // Its light went into the pack only when the sky was tinted to it or filled by the photograph's own ratio.
                bool sunInPack = rec.balance == "sun" || rec.fill == "photo";
                if (dSun > 0.01f && sunInPack) faults.Add("the sun's light has changed since the sky was packed");
                sb.Append($"sun azimuth {az:0.0} elevation {el:0.0} ({dAz:+0.00;-0.00} / {dEl:+0.00;-0.00} deg off the record), light {lit.r:0.000} {lit.g:0.000} {lit.b:0.000} " +
                          $"({dSun:0.000} off{(sunInPack ? "" : ", not used by this pack")}; the photographed sun was {rec.sun_photo_over_game:0.00} of it); ");
            }

            // The baked ambient probe against the packer's projection of the picture.
            var probe = RenderSettings.ambientProbe;
            var got = new Color[6];
            probe.Evaluate(Axes, got);
            float[][] want = { rec.probe_px, rec.probe_nx, rec.probe_py, rec.probe_ny, rec.probe_pz, rec.probe_nz };
            float worst = 0f; string worstAt = "";
            var table = new StringBuilder();
            for (int i = 0; i < 6; i++)
            {
                var w = new Color(want[i][0], want[i][1], want[i][2]);
                float e = Mathf.Abs(Luma(got[i]) - Luma(w)) / Mathf.Max(1e-4f, Luma(w));
                for (int ch = 0; ch < 3; ch++) e = Mathf.Max(e, Mathf.Abs(got[i][ch] - w[ch]) / Mathf.Max(0.05f, w[ch]) * 0.667f);
                if (e > worst) { worst = e; worstAt = AxisNames[i]; }
                table.Append($" {AxisNames[i]} {got[i].r:0.000} {got[i].g:0.000} {got[i].b:0.000} (want {w.r:0.000} {w.g:0.000} {w.b:0.000})");
            }
            var lean = new Vector3(Luma(got[0]) - Luma(got[1]), Luma(got[2]) - Luma(got[3]), Luma(got[4]) - Luma(got[5]));
            float leanAz = Mathf.Atan2(lean.z, lean.x) * Mathf.Rad2Deg, leanEl = Mathf.Atan2(lean.y, new Vector2(lean.x, lean.z).magnitude) * Mathf.Rad2Deg;
            float dLeanAz = Wrap(leanAz - rec.probe_lean_azimuth_deg), dLeanEl = leanEl - rec.probe_lean_elevation_deg;
            if (worst > ProbeTolerance) faults.Add($"the baked ambient is {worst * 100f:0.0}% off at {worstAt}");
            if (Mathf.Abs(dLeanAz) > LeanTolerance || Mathf.Abs(dLeanEl) > LeanTolerance) faults.Add($"the ambient leans {dLeanAz:+0.0;-0.0} deg of azimuth and {dLeanEl:+0.0;-0.0} of elevation off");
            sb.Append($"ambient probe worst {worst * 100f:0.0}% off at {worstAt} (limit {ProbeTolerance * 100f:0}%), leaning to azimuth {leanAz:0.0} elevation {leanEl:0.0} " +
                      $"({dLeanAz:+0.00;-0.00} / {dLeanEl:+0.00;-0.00} deg off the record, limit {LeanTolerance:0});{table}; ");

            if (control)
            {
                bool read = Mathf.Abs(Mathf.Abs(dLeanAz) - Mathf.Abs(rec.planted_roll_deg)) <= LeanTolerance && Mathf.Abs(rec.planted_roll_deg) > LeanTolerance;
                bool red = Mathf.Abs(dLeanAz) > LeanTolerance || worst > ProbeTolerance;
                return $"{(read && red ? "CONTROL OK" : "CONTROL BROKEN")} SkyPlanted: a record turned {rec.planted_roll_deg:0.0} deg reads {dLeanAz:+0.0;-0.0} deg off " +
                       $"and {(red ? "fails" : "PASSES")} (probe worst {worst * 100f:0.0}% at {worstAt})";
            }

            // The night's probe: the engine's own three-colour ambient for the night's colours.
            FXDirector.NightAmbient(out Color nSky, out Color nEq, out Color nGround);
            var night = FXDirector.NightProbe();
            var three = new Color[3];
            night.Evaluate(new[] { Vector3.up, Vector3.forward, Vector3.down }, three);
            sb.Append($"night probe lights up {three[0].r:0.0000} {three[0].g:0.0000} {three[0].b:0.0000}, sideways {three[1].r:0.0000} {three[1].g:0.0000} {three[1].b:0.0000}, " +
                      $"down {three[2].r:0.0000} {three[2].g:0.0000} {three[2].b:0.0000}; ");
            sb.Append(EngineThreeColour(night, nSky, nEq, nGround, probe, faults));

            // Dusk and dawn: the light on a face looking up beside the old three-colour ramp's (a straight
            // blend of the day and night probes read 2.3 times it at the half-way point).
            sb.Append("dusk, up-facing light over the old ramp's");
            var upDir = new[] { Vector3.up }; var one = new Color[1]; var old = new Color[1];
            foreach (float k in new[] { 0.25f, 0.5f, 0.75f, 1f })
            {
                FXDirector.AmbientAt(probe, k).Evaluate(upDir, one);
                FXDirector.OldRamp(k).Evaluate(upDir, old);
                float ratio = Luma(one[0]) / Mathf.Max(1e-6f, Luma(old[0]));
                sb.Append($" k {k:0.00} x{ratio:0.000}");
                if (Mathf.Abs(ratio - 1f) > (k < 1f ? 0.05f : 0.0005f)) faults.Add($"at night level {k:0.00} the ambient is x{ratio:0.000} the old ramp's");
            }
            FXDirector.AmbientAt(probe, 0f).Evaluate(upDir, one);
            probe.Evaluate(upDir, old);
            if (Mathf.Abs(Luma(one[0]) - Luma(old[0])) > 1e-6f) faults.Add("at night level 0 the ambient is not the day's");
            sb.Append(" (limit 5%, at 1 exact; this day's up-facing light was packed equal to the old day's, so it proves the" +
                      " ramp is the old one, not the fade); ");

            // The fade itself, on a day twice the old one: there the day's excess is the old day's own light, so it
            // shows. It must be whole at level 0, less at every quarter and gone at 1. Control: a day whose
            // excess never fades must be refused by the same test.
            var twice = FXDirector.OldRamp(0f) * 2f;
            var old0 = FXDirector.OldRamp(0f);
            string fade = FadeFault(k => FXDirector.AmbientAt(twice, k), out string shares);
            string never = FadeFault(k => k <= 0f ? twice : FXDirector.OldRamp(k) + old0, out _);
            if (fade != null) faults.Add(fade);
            if (never == null) faults.Add("the fade test passed a day whose excess never fades (control)");
            sb.Append($"a doubled day's excess left at 0.25, 0.5, 0.75, 1: {shares} (falling to 0; control {(never != null ? "refused" : "NOT refused")}); ");
            sb.Append($"scene unsaved before {dirtyBefore}, after {SceneManager.GetActiveScene().isDirty}; ");

            return $"{(faults.Count == 0 ? "PASS" : "FAIL")} SkyCheck: {(faults.Count == 0 ? "" : string.Join("; ", faults) + ". ")}{sb}record {rec.source} x{rec.scale:0.000}";
        }

        /// <summary>The engine's own three-colour ambient for the night's colours beside ours (the look before
        /// the sky lit the scene), and whether the scene's ambient is as found after a mode change and back,
        /// which is what a night does. The scene is opened again from disk if it is not.</summary>
        static string EngineThreeColour(SphericalHarmonicsL2 ours, Color sky, Color eq, Color ground, SphericalHarmonicsL2 day, List<string> faults)
        {
            var dirs = new List<Vector3>();
            for (int el = -90; el <= 90; el += 30) for (int az = 0; az < 360; az += (el == -90 || el == 90) ? 360 : 60)
                dirs.Add(new Vector3(Mathf.Cos(el * Mathf.Deg2Rad) * Mathf.Cos(az * Mathf.Deg2Rad), Mathf.Sin(el * Mathf.Deg2Rad), Mathf.Cos(el * Mathf.Deg2Rad) * Mathf.Sin(az * Mathf.Deg2Rad)));
            var d = dirs.ToArray();
            var mine = new Color[d.Length]; var theirs = new Color[d.Length]; var back = new Color[d.Length]; var was = new Color[d.Length];
            ours.Evaluate(d, mine);
            day.Evaluate(d, was);
            var keepMode = RenderSettings.ambientMode;
            Color keepSky = RenderSettings.ambientSkyColor, keepEq = RenderSettings.ambientEquatorColor, keepGround = RenderSettings.ambientGroundColor;
            string text;
            try
            {
                RenderSettings.ambientMode = AmbientMode.Trilight;
                RenderSettings.ambientSkyColor = sky; RenderSettings.ambientEquatorColor = eq; RenderSettings.ambientGroundColor = ground;
                RenderSettings.ambientProbe.Evaluate(d, theirs);
                float off = 0f, taken = 0f; int at = 0;
                for (int i = 0; i < d.Length; i++)
                {
                    taken = Mathf.Max(taken, Mathf.Abs(Luma(theirs[i]) - Luma(was[i])));
                    float e = Mathf.Abs(Luma(mine[i]) - Luma(theirs[i]));
                    if (e > off) { off = e; at = i; }
                }
                if (taken < 1e-4f) { faults.Add("the engine's three-colour ambient could not be read"); text = "the engine's three-colour probe could not be read in edit mode; "; }
                else
                {
                    if (off > 2e-5f) faults.Add($"the night's probe is {off:0.00000} off the engine's three-colour ambient (FXDirector's Tri numbers: SkyTrials.TrilightBasis)");
                    text = $"against the engine's three-colour ambient the night's probe is at most {off:0.000000} off in luminance over {d.Length} directions (limit 0.00002; at elevation {Mathf.Asin(d[at].y) * Mathf.Rad2Deg:0}, where the engine gives {Luma(theirs[at]):0.0000}); ";
                }
            }
            finally
            {
                // As a night ends: the day's probe written, then the mode.
                RenderSettings.ambientSkyColor = keepSky; RenderSettings.ambientEquatorColor = keepEq; RenderSettings.ambientGroundColor = keepGround;
                RenderSettings.ambientMode = AmbientMode.Custom;
                RenderSettings.ambientProbe = day;
                RenderSettings.ambientMode = keepMode;
            }
            RenderSettings.ambientProbe.Evaluate(d, back);
            float lost = 0f;
            for (int i = 0; i < d.Length; i++) lost = Mathf.Max(lost, Mathf.Abs(Luma(back[i]) - Luma(was[i])));
            if (lost > 1e-4f)
            {
                faults.Add($"the day's ambient did not come back after a mode change ({lost:0.0000} off)");
                // From disk again, unless that would throw away someone's unsaved changes.
                if (!SceneManager.GetActiveScene().isDirty) EditorSceneManager.OpenScene(MapBuilder.ScenePath, OpenSceneMode.Single);
                else faults.Add("the open scene has unsaved changes and was left as it is: reopen it");
            }
            return text + $"day's ambient after a mode change and back {lost:0.00000} off; ";
        }
    }
}
