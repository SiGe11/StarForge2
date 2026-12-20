// SurfaceCacheTrial.cs — backlog 71's two player arms from one tree (a trial, not a generator: it leaves nothing behind).
//
// BuildArms builds Builds/scgi/base/Quenchstone.app as today, then, for the second build only, lists a copy of
// SF_Renderer_Neo carrying the Surface Cache GI feature on SF_URP_Neo, sets Default Mesh Buffer Target to Raw and turns
// static batching off (both build-wide: Surface Cache GI refuses to run without them), builds
// Builds/scgi/trial/Quenchstone.app and puts all three back, deleting the copy. `-sfscgi` (View/SurfaceCacheTune) turns
// the feature on in the trial build; without it that build prices Raw and no batching alone. Neither app is hardened or
// signed (only BuildMac's release path is), so the two compare with each other, not with Builds/Quenchstone.app.
using System;
using System.Text;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEditor.Rendering;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace StarForge.EditorTools
{
    public static class SurfaceCacheTrial
    {
        public const string CopyPath = RenderSetup.SettingsDir + "/SF_Renderer_Neo_SCGI.asset";
        public const string BasePath = "Builds/scgi/base/Quenchstone.app";
        public const string TrialPath = "Builds/scgi/trial/Quenchstone.app";

        static string State()
        {
            var rp = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(RenderSetup.PipelinePath);
            return $"mesh buffer target {EditorGraphicsSettings.defaultMeshBufferTarget}, static batching " +
                   $"{PlayerSettings.GetStaticBatchingForPlatform(BuildTarget.StandaloneOSX)}, renderers {(rp != null ? rp.rendererDataList.Length : -1)}, " +
                   $"copy {(AssetDatabase.LoadAssetAtPath<UniversalRendererData>(CopyPath) != null ? "present" : "absent")}";
        }

        static string Line(string arm, BuildReport r)
        {
            var s = r.summary;
            return $"{arm}: {s.result} {s.outputPath} {s.totalSize / 1048576f:0.0} MB, {s.totalTime.TotalSeconds:0} s, errors {s.totalErrors}\n";
        }

        public static string BuildArms()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) return "error: in play mode (Default Mesh Buffer Target cannot change in play)";
            var sb = new StringBuilder("before: " + State() + "\n");
            var rp = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(RenderSetup.PipelinePath);
            if (rp == null || rp.rendererDataList.Length != 1) return "error: want SF_URP_Neo with one renderer; " + sb;

            sb.Append(Line("base", BuildMac.Build(false, BasePath)));

            var mbt = EditorGraphicsSettings.defaultMeshBufferTarget;
            bool batching = PlayerSettings.GetStaticBatchingForPlatform(BuildTarget.StandaloneOSX);
            var so = new SerializedObject(rp);
            var list = so.FindProperty("m_RendererDataList");
            try
            {
                AssetDatabase.DeleteAsset(CopyPath);
                if (!AssetDatabase.CopyAsset(RenderSetup.RendererPath, CopyPath)) return sb + "error: could not copy the renderer";
                var copy = AssetDatabase.LoadAssetAtPath<UniversalRendererData>(CopyPath);
                var feat = ScriptableObject.CreateInstance<SurfaceCacheGIRendererFeature>();
                feat.name = "SurfaceCacheGI";
                AssetDatabase.AddObjectToAsset(feat, copy);
                copy.rendererFeatures.Add(feat);
                var cso = new SerializedObject(copy);
                var map = cso.FindProperty("m_RendererFeatureMap");
                AssetDatabase.SaveAssets();
                if (map != null && AssetDatabase.TryGetGUIDAndLocalFileIdentifier(feat, out string _, out long id))
                {
                    map.arraySize++;
                    map.GetArrayElementAtIndex(map.arraySize - 1).longValue = id;
                    cso.ApplyModifiedPropertiesWithoutUndo();
                }
                EditorUtility.SetDirty(copy);

                list.arraySize = 2;
                list.GetArrayElementAtIndex(1).objectReferenceValue = copy;
                so.ApplyModifiedPropertiesWithoutUndo();
                EditorGraphicsSettings.defaultMeshBufferTarget = DefaultMeshBufferTarget.Raw;
                PlayerSettings.SetStaticBatchingForPlatform(BuildTarget.StandaloneOSX, false);
                AssetDatabase.SaveAssets();
                sb.Append("trial settings: " + State() + "\n");

                sb.Append(Line("trial", BuildMac.Build(false, TrialPath)));
            }
            catch (Exception e) { sb.Append("EXC " + e.Message + "\n"); }
            finally
            {
                so.Update();
                list.arraySize = 1;
                so.ApplyModifiedPropertiesWithoutUndo();
                EditorUtility.SetDirty(rp);
                EditorGraphicsSettings.defaultMeshBufferTarget = mbt;
                PlayerSettings.SetStaticBatchingForPlatform(BuildTarget.StandaloneOSX, batching);
                AssetDatabase.DeleteAsset(CopyPath);
                AssetDatabase.SaveAssets();
            }
            return sb + "after: " + State();
        }
    }
}
