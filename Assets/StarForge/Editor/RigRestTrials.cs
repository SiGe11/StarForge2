// RigRestTrials.cs -- the skinned soldiers' rest channel (SFAssetPostprocessor.OnPostprocessModel,
// SF_Unit's restOS), checked. SF_Unit is handed posed positions, so detail anchored there slid over
// every moving limb; the channel carries the bind pose instead. Edit mode:
//   Tools/editor.sh call StarForge.EditorTools.RigRestTrials.Reimport   (after a change to the import rule)
//   ... .Check          every rig, posed in several clips: the channel is there and is a rigid image of
//                       the posed surface (mesh data), and through the shader's own check view it arrives
//                       at every pixel, as long as the posed surface, its normal turned into the pose
//                       landing on the posed normal (so a bump is turned with its part, twist included)
//   ... .CheckPlanted   the same with the channel 1% long and its normal turned 0.01: must read 0.0100
//                       back twice and FAIL
//   ... .Look           Temp/rigrest_look.png: a Trooper at four moments of his walk, posed anchoring above, rest below
//   ... .LookTypes      Temp/rigrest_types.png: the six types mid-walk, front and back
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using Unity.Scripting.LifecycleManagement;

namespace StarForge.EditorTools
{
    [NoAutoStaticsCleanup]
    public static class RigRestTrials
    {
        const string Dir = "Assets/StarForge/Resources/";
        // One bone a vertex: every part moves rigid, so the channel must be an exact image.
        static readonly string[] Rigs = { "SoldierRig_T0", "SoldierRig_Marksman_T0", "SoldierRig_Thumper_T0", "SoldierRig_Scorcher_T0", "SoldierRig_Rocketeer_T0", "SoldierRig_Gunner_T1" };
        // Two bones a vertex (cloth over joints): a seam stretches, so these only have to carry the channel.
        static readonly string[] Blended = { "CelebrantRig", "CelebrantRig_B", "CelebrantRig_C", "CelebrantRig_D", "SisterRig" };
        static readonly (string clip, float at)[] Poses = { ("Walk", 0f), ("Walk", 0.25f), ("Walk", 0.5f), ("Walk", 0.75f), ("Crawl", 0.3f), ("Aim", 0.5f), ("Throw", 0.4f), ("Kneel", 0.8f), ("Comfort", 0.5f) };
        static readonly int TuneId = Shader.PropertyToID("_SF_UnitTune");
        const float EdgeTolerance = 0.002f;     // relative, on edges over a centimetre
        const float NormalTolerance = 0.004f;   // radians, the mean over a figure's pixels
        const float HeightTolerance = 0.03f;    // metres, the mean over a figure's pixels

        public static string Reimport()
        {
            int n = 0;
            foreach (var file in Directory.GetFiles(SFAssetPostprocessor.ModelDir, "*" + SFAssetPostprocessor.RigSuffix))
            {
                AssetDatabase.ImportAsset(file.Replace('\\', '/'), ImportAssetOptions.ForceUpdate);
                n++;
            }
            return $"reimported {n} rigs";
        }

        public static string Check() => Run(0f);
        public static string CheckPlanted() => Run(0.01f);

        static GameObject Stand(string rig, Transform stage, out Animator anim, out SkinnedMeshRenderer smr)
        {
            anim = null; smr = null;
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(Dir + rig + ".prefab");
            if (prefab == null) return null;
            var go = Object.Instantiate(prefab, stage);
            go.hideFlags = HideFlags.DontSave;
            anim = go.GetComponentInChildren<Animator>();
            smr = go.GetComponentInChildren<SkinnedMeshRenderer>();
            if (anim != null) { anim.cullingMode = AnimatorCullingMode.AlwaysAnimate; anim.Rebind(); }
            return go;
        }

        static void Pose(Animator anim, string clip, float at)
        {
            anim.Play(Animator.StringToHash(clip), 0, at);
            anim.Update(0f);
        }

        static string Run(float plant)
        {
            if (EditorApplication.isPlaying) return "edit mode only";
            var stage = new GameObject("__RigRest") { hideFlags = HideFlags.DontSave };
            stage.transform.position = new Vector3(5000f, 0f, 5000f);
            var sb = new System.Text.StringBuilder();
            bool fail = false;
            long edgesAll = 0;
            float worstAll = 0f;
            try
            {
                var all = new List<string>(Rigs);
                all.AddRange(Blended);
                foreach (string rig in all)
                {
                    bool rigid = System.Array.IndexOf(Rigs, rig) >= 0;
                    var go = Stand(rig, stage.transform, out var anim, out var smr);
                    if (go == null || anim == null || smr == null) { sb.AppendLine($"{rig}: no prefab, animator or skinned mesh"); fail = true; continue; }
                    var mesh = smr.sharedMesh;
                    var rest = new List<Vector4>();
                    var restNormal = new List<Vector3>();
                    mesh.GetUVs(1, rest);
                    mesh.GetUVs(2, restNormal);
                    bool there = mesh.HasVertexAttribute(VertexAttribute.TexCoord1) && mesh.GetVertexAttributeDimension(VertexAttribute.TexCoord1) == 4
                              && mesh.HasVertexAttribute(VertexAttribute.TexCoord2) && mesh.GetVertexAttributeDimension(VertexAttribute.TexCoord2) == 3;
                    string format = there ? mesh.GetVertexAttributeFormat(VertexAttribute.TexCoord1).ToString() : "-";
                    if (!there || rest.Count != mesh.vertexCount || restNormal.Count != mesh.vertexCount)
                    {
                        sb.AppendLine($"{rig}: NO rest channel ({rest.Count} / {restNormal.Count} of {mesh.vertexCount} vertices read): reimport the rigs");
                        fail = true;
                        Object.DestroyImmediate(go);
                        continue;
                    }
                    int flagged = 0, unit = 0;
                    float low = float.MaxValue, high = float.MinValue;
                    for (int i = 0; i < rest.Count; i++)
                    {
                        if (Mathf.Abs(rest[i].w - SFAssetPostprocessor.RestFlag) < 1e-4f) flagged++;
                        if (Mathf.Abs(restNormal[i].magnitude - 1f) < 0.01f) unit++;
                        low = Mathf.Min(low, rest[i].y);
                        high = Mathf.Max(high, rest[i].y);
                    }
                    // Upright as the game draws him: standing (Idle), each point is about as high in the world as
                    // in the rest channel (the arms apart). In the mesh's own axes, which lie, the same reading is
                    // some half a metre. Heights, since which way a rig's own node faces differs between the kinds.
                    float standing = -1f, lying = -1f;
                    if (anim.HasState(0, Animator.StringToHash("Idle")))
                    {
                        Pose(anim, "Idle", 0f);
                        var idle = new Mesh { hideFlags = HideFlags.DontSave };
                        smr.BakeMesh(idle);
                        var at = idle.vertices;
                        var own = mesh.vertices;
                        var toWorld = Matrix4x4.TRS(smr.transform.position, smr.transform.rotation, Vector3.one);
                        float floor = stage.transform.position.y;
                        if (at.Length == rest.Count)
                        {
                            var a = new List<float>(at.Length);
                            var b = new List<float>(at.Length);
                            for (int i = 0; i < at.Length; i++)
                            {
                                float h = toWorld.MultiplyPoint3x4(at[i]).y - floor;
                                a.Add(Mathf.Abs(h - rest[i].y));
                                b.Add(Mathf.Abs(h - own[i].y));
                            }
                            a.Sort(); b.Sort();
                            standing = a[a.Count / 2];
                            lying = b[b.Count / 2];
                        }
                        Object.DestroyImmediate(idle);
                    }
                    bool upright = standing >= 0f && standing < 0.08f && low > -0.1f && high > 1.2f && high < 2.6f;
                    var tris = mesh.triangles;
                    var baked = new Mesh { hideFlags = HideFlags.DontSave };
                    Vector3[] first = null;
                    float worst = 0f, moved = 0f, movedMean = 0f, walked = 0f, walkedMean = 0f;
                    long edges = 0;
                    int poses = 0;
                    foreach (var (clip, at) in Poses)
                    {
                        if (!anim.HasState(0, Animator.StringToHash(clip))) continue;
                        Pose(anim, clip, at);
                        smr.BakeMesh(baked);
                        var posed = baked.vertices;
                        if (posed.Length != rest.Count) { sb.AppendLine($"{rig}: baked {posed.Length} vertices for {rest.Count}"); fail = true; break; }
                        poses++;
                        if (first == null) first = posed;
                        else
                        {
                            // How far each point of the surface is from where the walk's first moment had it:
                            // that far the plating and the chips slid over it while they were anchored to the pose.
                            float sum = 0f, far = 0f;
                            for (int i = 0; i < posed.Length; i++)
                            {
                                float d = Vector3.Distance(posed[i], first[i]);
                                sum += d;
                                if (d > far) far = d;
                            }
                            moved = Mathf.Max(moved, far);
                            movedMean = Mathf.Max(movedMean, sum / posed.Length);
                            if (clip == "Walk") { walked = Mathf.Max(walked, far); walkedMean = Mathf.Max(walkedMean, sum / posed.Length); }
                        }
                        for (int t = 0; t + 2 < tris.Length; t += 3)
                            for (int e = 0; e < 3; e++)
                            {
                                int a = tris[t + e], b = tris[t + (e + 1) % 3];
                                float lp = Vector3.Distance(posed[a], posed[b]);
                                if (lp < 0.01f) continue;
                                float lr = Vector3.Distance(rest[a], rest[b]) * (1f + plant);
                                worst = Mathf.Max(worst, Mathf.Abs(lr - lp) / lp);
                                edges++;
                            }
                    }
                    Object.DestroyImmediate(baked);
                    Object.DestroyImmediate(go);
                    if (rigid) { edgesAll += edges; worstAll = Mathf.Max(worstAll, worst); }
                    bool ok = flagged == rest.Count && unit == rest.Count && edges > 0 && moved > 0.05f && upright && (!rigid || worst <= EdgeTolerance);
                    if (!ok) fail = true;
                    sb.AppendLine($"{rig}: {rest.Count} vertices ({format}), flagged {flagged}, unit normals {unit}; rest stands {low:0.00}..{high:0.00} m, the idle pose's heights a median {standing:0.000} m from it ({lying:0.000} in the mesh's own axes){(upright ? "" : " NOT UPRIGHT")}; "
                                + $"{edges} edges over {poses} poses, worst relative edge difference {worst:0.0000}{(rigid ? "" : " (blended: not held to the tolerance)")}; "
                                + $"surface moved up to {moved:0.000} m against the first pose (mean {movedMean:0.000}), within the walk {walked:0.000} m (mean {walkedMean:0.000}){(moved > 0.05f ? "" : " UNMEASURED: the poses did not move")}");
                }
                // A soldier's rest channel lies on his static model, so his trunk, head and legs carry its plating and chips.
                for (int i = 0; i < Rigs.Length; i++)
                {
                    bool measured = OnModel(Rigs[i], Models[i], stage.transform, out float median, out float far);
                    bool on = measured && median <= 0.002f;
                    if (!on) fail = true;
                    sb.AppendLine($"{Rigs[i]} on {Models[i]}: a rest point's nearest model vertex is a median {median:0.0000} m off, 95% under {far:0.000} (the arms){(measured ? (on ? "" : " NOT ON THE MODEL") : " UNMEASURED")}");
                }
                // Through the shader's check view, as the game draws them: the channel arrives at every pixel, as long
                // as the posed surface, and its normal turned into the pose is the posed normal. A static model has no
                // channel, so no flag.
                foreach (string rig in all)
                {
                    bool rigid = System.Array.IndexOf(Rigs, rig) >= 0;
                    sb.AppendLine(Through(rig, true, rigid, "Walk", 0.25f, plant, stage.transform, ref fail));
                    sb.AppendLine(Through(rig, true, rigid, rigid ? "Crawl" : "Kneel", rigid ? 0.3f : 0.8f, plant, stage.transform, ref fail));
                }
                sb.AppendLine(Through("TROOPER", false, true, "", 0f, plant, stage.transform, ref fail));
                foreach (string rig in all)
                    sb.AppendLine(Heights(rig, System.Array.IndexOf(Rigs, rig) >= 0, plant, stage.transform, ref fail));
            }
            finally
            {
                Shader.SetGlobalVector(TuneId, Vector4.zero);
                Object.DestroyImmediate(stage);
            }
            if (edgesAll == 0) { sb.AppendLine("UNMEASURED: no edge compared"); fail = true; }
            sb.Insert(0, $"{(fail ? "FAIL" : "PASS")} rig rest channel{(plant > 0f ? $" (planted {plant:0.0000})" : "")}: {edgesAll} edges, worst relative difference {worstAll:0.0000} (tolerance {EdgeTolerance})\n");
            return sb.ToString();
        }

        /// <summary>How far a rig's rest points lie from its static model's vertices (the model the icons and the
        /// sheet show): the median, and the 95th percentile (the arms: bound held out, modelled on the rifle).</summary>
        static bool OnModel(string rig, string model, Transform stage, out float median, out float far)
        {
            median = far = -1f;
            var go = Stand(rig, stage, out _, out var smr);
            if (go == null || smr == null) return false;
            var rest = new List<Vector4>();
            smr.sharedMesh.GetUVs(1, rest);
            var still = ModelFactory.Create(model, 0, stage);
            var pts = new List<Vector3>();
            foreach (var mf in still.GetComponentsInChildren<MeshFilter>())
                foreach (var v in mf.sharedMesh.vertices)
                    pts.Add(still.transform.InverseTransformPoint(mf.transform.TransformPoint(v)));
            var d = new List<float>();
            for (int i = 0; i < rest.Count; i += 5)
            {
                Vector3 r = rest[i];
                float best = float.MaxValue;
                for (int k = 0; k < pts.Count; k++)
                {
                    float dd = (pts[k] - r).sqrMagnitude;
                    if (dd < best) best = dd;
                }
                d.Add(Mathf.Sqrt(best));
            }
            Object.DestroyImmediate(go);
            Object.DestroyImmediate(still);
            if (d.Count == 0 || pts.Count == 0) return false;
            d.Sort();
            median = d[d.Count / 2];
            far = d[(int)(d.Count * 0.95f)];
            return true;
        }

        static readonly string[] Models = { "TROOPER", "MARKSMAN", "THUMPER", "SCORCHER", "ROCKETEER", "GUNNER" };

        const int Res = 512;

        static Camera MakeCamera(Transform stage, RenderTexture rt)
        {
            var camGo = new GameObject("Cam");
            camGo.transform.SetParent(stage, false);
            var cam = camGo.AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0f, 0f, 0f, 0f);
            cam.fieldOfView = 26f;
            cam.nearClipPlane = 0.1f;
            cam.farClipPlane = 200f;
            cam.enabled = false;
            cam.allowMSAA = false;
            cam.targetTexture = rt;
            camGo.AddComponent<UniversalAdditionalCameraData>().renderPostProcessing = false;
            return cam;
        }

        static void Frame(Camera cam, GameObject go, float yaw, float fill)
        {
            go.transform.localRotation = Quaternion.Euler(0f, yaw, 0f);
            // A rig's own bounds are a 5 m box (SoldierRigBuilder): a man is framed as a man.
            var b = new Bounds(go.transform.position + Vector3.up * 1.0f, new Vector3(1.6f, 2.2f, 1.6f));
            float dist = b.extents.magnitude / Mathf.Tan(cam.fieldOfView * 0.5f * Mathf.Deg2Rad) * fill;
            cam.transform.rotation = Quaternion.Euler(24f, 0f, 0f);
            cam.transform.position = b.center - cam.transform.forward * dist;
        }

        /// <summary>The figure's SF_Unit ForwardLit passes alone, under a check view, into the target and read back.
        /// A camera's own render first: it skins the mesh. Then the renderers alone: the camera's picture also
        /// holds the pipeline's full-screen passes (the fog pass lifted every value of the check view).</summary>
        static int Draw(Camera cam, GameObject go, RenderTexture rt, Texture2D tex, Vector4 tune)
        {
            cam.Render();
            Shader.SetGlobalVector(TuneId, tune);
            var cmd = new CommandBuffer { name = "RigRest" };
            cmd.SetRenderTarget(rt);
            cmd.ClearRenderTarget(true, true, new Color(0f, 0f, 0f, 0f));
            cmd.SetViewProjectionMatrices(cam.worldToCameraMatrix, cam.projectionMatrix);
            int drawn = 0;
            foreach (var r in go.GetComponentsInChildren<Renderer>())
            {
                var mats = r.sharedMaterials;
                for (int m = 0; m < mats.Length; m++)
                {
                    int pass = mats[m] != null ? mats[m].FindPass("ForwardLit") : -1;
                    if (pass < 0) continue;
                    cmd.DrawRenderer(r, mats[m], m, pass);
                    drawn++;
                }
            }
            Graphics.ExecuteCommandBuffer(cmd);
            cmd.Release();
            var prev = RenderTexture.active;
            RenderTexture.active = rt;
            tex.ReadPixels(new Rect(0, 0, Res, Res), 0, 0);
            RenderTexture.active = prev;
            return drawn;
        }

        /// <summary>What goes by height in SF_Unit (the dust from the ground) reads the posed position's y. Here that
        /// y against the figure's real height over its feet, pixel by pixel through the shader (check view 3), in
        /// two poses. It also proves the pose reaches the draw: the two poses must stand differently high (drawn
        /// unskinned, a mesh would pass every test of the rest channel as an exact image of itself). A planted run
        /// lifts the ground by five times its plant and must read that back.</summary>
        static string Heights(string rig, bool rigid, float plant, Transform stage, ref bool fail)
        {
            var poses = new[] { (clip: "Walk", at: 0.25f), rigid ? (clip: "Crawl", at: 0.3f) : (clip: "Kneel", at: 0.8f) };
            var rt = new RenderTexture(Res, Res, 24, RenderTextureFormat.ARGBFloat, RenderTextureReadWrite.Linear);
            var tex = new Texture2D(Res, Res, TextureFormat.RGBAFloat, false, true);
            var cam = MakeCamera(stage, rt);
            GameObject go = null;
            var text = new System.Text.StringBuilder($"heights, {rig}:");
            var high = new float[poses.Length];
            try
            {
                for (int k = 0; k < poses.Length; k++)
                {
                    // A figure of its own for each pose: one posed again is not skinned again for a second
                    // render in the same Editor frame (it drew the first pose twice, to the pixel).
                    if (go != null) Object.DestroyImmediate(go);
                    go = Stand(rig, stage, out var anim, out _);
                    if (go == null || anim == null) { fail = true; return $"heights, {rig}: no prefab or animator"; }
                    if (!anim.HasState(0, Animator.StringToHash(poses[k].clip))) { fail = true; return $"heights, {rig}: no state {poses[k].clip}"; }
                    Pose(anim, poses[k].clip, poses[k].at);
                    Frame(cam, go, 205f, 1.15f);
                    if (Draw(cam, go, rt, tex, new Vector4(0f, 0f, 3f, go.transform.position.y - plant * 5f)) == 0) { fail = true; return $"heights, {rig}: no SF_Unit ForwardLit pass on its materials"; }
                    int covered = 0;
                    double sum = 0, posed = 0, rest = 0;
                    foreach (var c in tex.GetPixels())
                    {
                        if (c.a < 0.5f) continue;
                        covered++;
                        sum += c.g;
                        posed += Mathf.Abs(c.r - c.g);
                        rest += Mathf.Abs(c.b - c.g);
                    }
                    if (covered <= 2000) { fail = true; return $"heights, {rig} {poses[k].clip}: UNMEASURED, {covered} pixels"; }
                    high[k] = (float)(sum / covered);
                    float off = (float)(posed / covered);
                    if (off > HeightTolerance) fail = true;
                    text.Append($" {poses[k].clip} {poses[k].at:0.00} a mean {high[k]:0.00} m over the feet on {covered} pixels, the posed y off it by a mean {off:0.000} m{(off > HeightTolerance ? " (OVER: the dust goes by another axis)" : "")}, the rest y by {rest / covered:0.000};");
                }
                if (Mathf.Abs(high[0] - high[1]) < 0.1f * Mathf.Abs(high[0]))
                {
                    fail = true;
                    text.Append(" BOTH POSES STAND AS HIGH: the pose did not reach the draw");
                }
                return text.ToString();
            }
            finally
            {
                Shader.SetGlobalVector(TuneId, Vector4.zero);
                cam.targetTexture = null;
                if (go != null) Object.DestroyImmediate(go);
                Object.DestroyImmediate(cam.gameObject);
                Object.DestroyImmediate(rt);
                Object.DestroyImmediate(tex);
            }
        }

        static string Through(string what, bool rig, bool rigid, string clip, float at, float plant, Transform stage, ref bool fail)
        {
            var rt = new RenderTexture(Res, Res, 24, RenderTextureFormat.ARGBFloat, RenderTextureReadWrite.Linear);
            var tex = new Texture2D(Res, Res, TextureFormat.RGBAFloat, false, true);
            var cam = MakeCamera(stage, rt);
            GameObject go = null;
            try
            {
                if (rig)
                {
                    go = Stand(what, stage, out var anim, out _);
                    if (go != null && anim != null)
                    {
                        if (!anim.HasState(0, Animator.StringToHash(clip))) { fail = true; return $"shader view, {what}: no state {clip}"; }
                        Pose(anim, clip, at);
                    }
                }
                else go = ModelFactory.Create(what, 0, stage);
                if (go == null) { fail = true; return $"shader view, {what}: nothing to draw"; }
                Frame(cam, go, 205f, 1.15f);
                int drawn = Draw(cam, go, rt, tex, new Vector4(0f, 0f, 1f, plant));
                if (drawn == 0) { fail = true; return $"shader view, {what}: no SF_Unit ForwardLit pass on its materials"; }
                int covered = 0, flagged = 0, turned = 0, over = 0;
                float worst = 0f;
                double sum = 0, normalSum = 0;
                var offs = new List<float>();
                foreach (var c in tex.GetPixels())
                {
                    if (c.a < 0.5f) continue;
                    covered++;
                    if (c.g > 0.5f) flagged++;
                    worst = Mathf.Max(worst, c.r * 0.1f);
                    sum += c.r * 0.1f;
                    if (c.b < 0f) continue;   // steps in line: the shader falls back to the plain normal there
                    turned++;
                    float off = c.b * 0.1f;
                    normalSum += off;
                    offs.Add(off);
                    if (off > 0.02f) over++;
                }
                float mean = covered > 0 ? (float)(sum / covered) : 0f;
                float normalMean = turned > 0 ? (float)(normalSum / turned) : 0f;
                offs.Sort();
                float normalHigh = offs.Count > 0 ? offs[Mathf.Min(offs.Count - 1, (int)(offs.Count * 0.999f))] : 0f;
                bool measured = covered > 2000 && (!rig || turned > covered * 0.98f);
                bool ok = measured && (rig ? flagged == covered && (!rigid || (mean <= EdgeTolerance && normalMean <= NormalTolerance)) : flagged == 0 && mean <= EdgeTolerance && normalMean <= NormalTolerance);
                if (!ok) fail = true;
                return $"shader view, {what}{(rig ? $" {clip} {at:0.00}" : "")}: {covered} pixels, {flagged} with the channel, length difference mean {mean:0.0000} worst {worst:0.0000}; "
                     + $"normal turned on {turned}, off by mean {normalMean:0.0000} rad, 99.9% under {normalHigh:0.0000}, {over} over 0.02{(rigid ? "" : " (blended: not held to the tolerances)")}{(measured ? "" : " UNMEASURED: too few pixels")}";
            }
            finally
            {
                Shader.SetGlobalVector(TuneId, Vector4.zero);
                cam.targetTexture = null;
                if (go != null) Object.DestroyImmediate(go);
                Object.DestroyImmediate(cam.gameObject);
                Object.DestroyImmediate(rt);
                Object.DestroyImmediate(tex);
            }
        }

        /// <summary>A Trooper at four moments of his walk from one side, posed anchoring in the upper row and the
        /// rest channel in the lower: above, the plating and the chips differ from moment to moment on the limbs.</summary>
        public static string Look()
        {
            if (EditorApplication.isPlaying) return "edit mode only";
            var stage = new GameObject("__RigRest") { hideFlags = HideFlags.DontSave };
            stage.transform.position = new Vector3(5000f, 0f, 5000f);
            var rt = new RenderTexture(Res, Res, 24, RenderTextureFormat.ARGB32) { antiAliasing = 4 };
            var tex = new Texture2D(Res, Res, TextureFormat.RGBA32, false);
            var sheet = new Texture2D(Res * 4, Res * 2, TextureFormat.RGBA32, false);
            var cam = MakeCamera(stage.transform, rt);
            cam.allowMSAA = true;
            cam.backgroundColor = new Color(0.16f, 0.17f, 0.19f, 1f);
            var lights = new List<Light>();
            foreach (var l in Object.FindObjectsByType<Light>())
                if (l.enabled) { l.enabled = false; lights.Add(l); }
            AddLight(stage, 1.0f, new Color(1f, 0.92f, 0.82f), Quaternion.Euler(40f, -35f, 0f));
            AddLight(stage, 0.35f, new Color(0.55f, 0.7f, 1f), Quaternion.Euler(20f, 150f, 0f));
            try
            {
                for (int row = 0; row < 2; row++)
                    for (int k = 0; k < 4; k++)
                    {
                        // A figure of its own for each moment (see Heights): one figure posed four times
                        // came out as its first pose four times.
                        var go = Stand("SoldierRig_T0", stage.transform, out var anim, out _);
                        if (go == null || anim == null) return "no SoldierRig_T0";
                        Pose(anim, "Walk", k * 0.25f);
                        Frame(cam, go, 115f, 0.7f);
                        Shader.SetGlobalVector(TuneId, new Vector4(0f, row == 0 ? 1f : 0f, 0f, 0f));
                        cam.Render();
                        var prev = RenderTexture.active;
                        RenderTexture.active = rt;
                        tex.ReadPixels(new Rect(0, 0, Res, Res), 0, 0);
                        RenderTexture.active = prev;
                        sheet.SetPixels(k * Res, (1 - row) * Res, Res, Res, tex.GetPixels());
                        Object.DestroyImmediate(go);
                    }
                sheet.Apply();
                Directory.CreateDirectory("Temp");
                File.WriteAllBytes("Temp/rigrest_look.png", sheet.EncodeToPNG());
                return "Temp/rigrest_look.png: walk at 0, 0.25, 0.5, 0.75; upper row posed anchoring, lower row the rest channel";
            }
            finally
            {
                Shader.SetGlobalVector(TuneId, Vector4.zero);
                foreach (var l in lights) if (l != null) l.enabled = true;
                cam.targetTexture = null;
                Object.DestroyImmediate(rt);
                Object.DestroyImmediate(tex);
                Object.DestroyImmediate(sheet);
                Object.DestroyImmediate(stage);
            }
        }

        /// <summary>All six soldier types mid-walk, from the front left above and from the back right below, as the
        /// game draws them now: Temp/rigrest_types.png. For judging what the rest channel's chips do to each type.</summary>
        public static string LookTypes()
        {
            if (EditorApplication.isPlaying) return "edit mode only";
            var stage = new GameObject("__RigRest") { hideFlags = HideFlags.DontSave };
            stage.transform.position = new Vector3(5000f, 0f, 5000f);
            var rt = new RenderTexture(Res, Res, 24, RenderTextureFormat.ARGB32) { antiAliasing = 4 };
            var tex = new Texture2D(Res, Res, TextureFormat.RGBA32, false);
            var sheet = new Texture2D(Res * Rigs.Length, Res * 2, TextureFormat.RGBA32, false);
            var cam = MakeCamera(stage.transform, rt);
            cam.allowMSAA = true;
            cam.backgroundColor = new Color(0.16f, 0.17f, 0.19f, 1f);
            var lights = new List<Light>();
            foreach (var l in Object.FindObjectsByType<Light>())
                if (l.enabled) { l.enabled = false; lights.Add(l); }
            AddLight(stage, 1.0f, new Color(1f, 0.92f, 0.82f), Quaternion.Euler(40f, -35f, 0f));
            AddLight(stage, 0.35f, new Color(0.55f, 0.7f, 1f), Quaternion.Euler(20f, 150f, 0f));
            try
            {
                for (int k = 0; k < Rigs.Length; k++)
                {
                    var go = Stand(Rigs[k], stage.transform, out var anim, out _);
                    if (go == null || anim == null) return "no " + Rigs[k];
                    Pose(anim, "Walk", 0.25f);
                    for (int row = 0; row < 2; row++)
                    {
                        Frame(cam, go, row == 0 ? 145f : -35f, 0.7f);
                        cam.Render();
                        var prev = RenderTexture.active;
                        RenderTexture.active = rt;
                        tex.ReadPixels(new Rect(0, 0, Res, Res), 0, 0);
                        RenderTexture.active = prev;
                        sheet.SetPixels(k * Res, (1 - row) * Res, Res, Res, tex.GetPixels());
                    }
                    Object.DestroyImmediate(go);
                }
                sheet.Apply();
                Directory.CreateDirectory("Temp");
                File.WriteAllBytes("Temp/rigrest_types.png", sheet.EncodeToPNG());
                return "Temp/rigrest_types.png: " + string.Join(", ", Rigs);
            }
            finally
            {
                foreach (var l in lights) if (l != null) l.enabled = true;
                cam.targetTexture = null;
                Object.DestroyImmediate(rt);
                Object.DestroyImmediate(tex);
                Object.DestroyImmediate(sheet);
                Object.DestroyImmediate(stage);
            }
        }

        static void AddLight(GameObject stage, float intensity, Color colour, Quaternion turn)
        {
            var go = new GameObject("Light");
            go.transform.SetParent(stage.transform, false);
            go.transform.rotation = turn;
            var light = go.AddComponent<Light>();
            light.type = LightType.Directional;
            light.intensity = intensity;
            light.color = colour;
        }
    }
}
