// RenderSetup.cs — URP configuration tuned for the MacBook Neo (A18 Pro, 5-core
// GPU, 8 GB unified memory, 2408x1506 panel).
//
// Choices, and why:
//  * Forward+ -- explosions and muzzle flashes spawn short-lived point lights;
//    clustered lighting keeps many of them cheap.
//  * 2x MSAA -- on a tile-based GPU the MSAA attachment stays in tile memory;
//    the original measured 2x as no slower than 1x on this chip.
//  * B10G11R11 HDR -- half the bytes of RGBA16F for the bloom chain; nothing
//    reads destination alpha.
//  * Two shadow cascades at 2048 over 150 m -- the RTS camera never sees
//    farther than that at useful detail.
//  * FSR upscaling -- AdaptiveResolution lowers render scale under sustained
//    thermal load and FSR keeps the result sharp on the Retina panel.
//  * Depth texture on for fog of war and water; opaque texture on, full size,
//    for the water, which bends and absorbs the lake bed it shows.
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace StarForge.EditorTools
{
    public static class RenderSetup
    {
        public const string SettingsDir = "Assets/StarForge/Settings";
        public const string PipelinePath = SettingsDir + "/SF_URP_Neo.asset";
        public const string RendererPath = SettingsDir + "/SF_Renderer_Neo.asset";

        static void SetAmbientOcclusion()
        {
            var profile = GraphicsSettings.GetRenderPipelineSettings<URPDefaultVolumeProfileSettings>()?.volumeProfile;
            if (profile == null) { Debug.LogError("[StarForge] no default volume profile: ambient occlusion keeps URP's defaults"); return; }
            if (!profile.TryGet(out ScreenSpaceAmbientOcclusionVolumeOverride ao))
            {
                ao = profile.Add<ScreenSpaceAmbientOcclusionVolumeOverride>(true);
                if (EditorUtility.IsPersistent(profile)) AssetDatabase.AddObjectToAsset(ao, profile);
            }
            ao.SetAllOverridesTo(true);
            ao.mode = ScreenSpaceAmbientOcclusionMode.SSAO;                     // GTAO needs a depth-normals pass over everything
            ao.quality = ScreenSpaceAmbientOcclusionQuality.Custom;             // else the next five come from a preset
            ao.sampleCount = ScreenSpaceAmbientOcclusionSampleCount.Medium;     // 8
            ao.downsample = true;
            ao.blurQuality = ScreenSpaceAmbientOcclusionBlurQuality.Medium;     // gaussian
            ao.depthSource = ScreenSpaceAmbientOcclusionDepthSource.Depth;
            ao.normalQuality = ScreenSpaceAmbientOcclusionNormalQuality.Medium;
            ao.method = ScreenSpaceAmbientOcclusionNoiseMethod.InterleavedGradient;
            ao.afterOpaque = true;
            ao.intensity = 1.6f;
            ao.directLightingStrength = 0.35f;
            ao.radius = 0.9f;
            ao.falloffDistance = 260f;
            EditorUtility.SetDirty(ao);
            EditorUtility.SetDirty(profile);
        }

        [MenuItem("StarForge/Build/0 Render Pipeline (MacBook Neo)", priority = 0)]
        public static void Build()
        {
            SFEditorUtil.EnsureFolder(SettingsDir);
            if (AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(PipelinePath) == null)
                AssetDatabase.CopyAsset("Assets/Settings/PC_RPAsset.asset", PipelinePath);
            if (AssetDatabase.LoadAssetAtPath<UniversalRendererData>(RendererPath) == null)
                AssetDatabase.CopyAsset("Assets/Settings/PC_Renderer.asset", RendererPath);

            var rp = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(PipelinePath);
            var rd = AssetDatabase.LoadAssetAtPath<UniversalRendererData>(RendererPath);

            var so = new SerializedObject(rp);
            var list = so.FindProperty("m_RendererDataList");
            list.arraySize = 1;
            list.GetArrayElementAtIndex(0).objectReferenceValue = rd;
            so.FindProperty("m_DefaultRendererIndex").intValue = 0;
            so.FindProperty("m_MainLightShadowmapResolution").intValue = 2048;
            var softQ = so.FindProperty("m_SoftShadowQuality");
            if (softQ != null) softQ.intValue = 2; // medium
            so.ApplyModifiedPropertiesWithoutUndo();

            rp.supportsHDR = true;
            rp.hdrColorBufferPrecision = HDRColorBufferPrecision._32Bits;
            rp.msaaSampleCount = 2;
            rp.renderScale = 1f;
            // URP 17.7 reads only the priority list, once, when the pipeline is made (the old
            // upscalingFilter is serialized and ignored); the list has no public setter.
            var upSo = new SerializedObject(rp);
            upSo.FindProperty("m_ScalingMode").intValue = 1;   // Upscaling
            var ups = upSo.FindProperty("m_UpscalerPriority");
            ups.arraySize = 1;
            ups.GetArrayElementAtIndex(0).FindPropertyRelative("upscalerId").stringValue = StarForge.View.QualityController.FsrId;
            ups.GetArrayElementAtIndex(0).FindPropertyRelative("upscalerName").stringValue = "FidelityFX Super Resolution 1.0";
            upSo.ApplyModifiedPropertiesWithoutUndo();
            rp.supportsCameraDepthTexture = true;
            // The water refracts and absorbs the lake bed from the opaque colour copy.
            rp.supportsCameraOpaqueTexture = true;
            var opaqueSo = new SerializedObject(rp);
            var down = opaqueSo.FindProperty("m_OpaqueDownsampling");   // read-only property
            if (down != null) { down.intValue = (int)Downsampling.None; opaqueSo.ApplyModifiedPropertiesWithoutUndo(); }
            rp.shadowDistance = 150f;
            rp.shadowCascadeCount = 2;
            rp.cascade2Split = 0.28f;
            rp.useSRPBatcher = true;
            EditorUtility.SetDirty(rp);

            rd.renderingMode = RenderingMode.ForwardPlus;
            rd.copyDepthMode = CopyDepthMode.AfterOpaques;

            var fowMat = SFEditorUtil.CreateOrLoadMaterial(SFMaterialLibrary.MaterialDir + "/SF_FogOfWar.mat",
                                                           Shader.Find("StarForge/FogOfWar"));
            // The survey grid drawn over ground the player has never seen.
            fowMat.SetTexture("_UnknownTex", AssetDatabase.LoadAssetAtPath<Texture2D>(SFAssetPostprocessor.TextureDir + "fog_unknown.png"));
            EditorUtility.SetDirty(fowMat);
            var fow = EnsureFeature<FullScreenPassRendererFeature>(rd, "FogOfWar");
            fow.injectionPoint = FullScreenPassRendererFeature.InjectionPoint.BeforeRenderingPostProcessing;
            fow.fetchColorBuffer = true;
            fow.requirements = ScriptableRenderPassInput.Depth;
            fow.passMaterial = fowMat;
            fow.passIndex = 0;
            EditorUtility.SetDirty(fow);
            EnsureTactical(rd);

            // Selection rings, scorch marks and footprints are drawn by one
            // instanced depth-decal shader (SF_GroundDecal), so URP's decal
            // feature and its extra passes are not needed.

            // Screen-space ambient occlusion: contact shading where units meet the
            // ground and in every crevice. Normals are reconstructed from the depth
            // texture the fog pass already needs (no extra depth-normals pass over
            // the terrain), it runs at half resolution, and it is applied after
            // opaques as a single multiply, which suits a tile-based GPU. Radius is
            // in metres, sized for the RTS camera distance.
            //
            // Interleaved-gradient noise, not blue noise: URP re-rolls the blue
            // noise every frame for TAA to average away, and without TAA that
            // leftover noise boiled on the grass, where every blade edge is a
            // depth step. Interleaved-gradient noise is fixed per pixel.
            var ssao = EnsureFeature<ScreenSpaceAmbientOcclusion>(rd, "SSAO");
            // URP 17.7: the feature only switches the effect on and off; its values are read from the volume
            // stack alone (the feature's own m_Settings are inert), so they go into the default profile.
            SetAmbientOcclusion();
            EditorUtility.SetDirty(ssao);
            EditorUtility.SetDirty(rd);

            GraphicsSettings.defaultRenderPipeline = rp;
            int current = QualitySettings.GetQualityLevel();
            for (int i = 0; i < QualitySettings.names.Length; i++)
            {
                QualitySettings.SetQualityLevel(i, false);
                QualitySettings.renderPipeline = rp;
                QualitySettings.vSyncCount = 1;
            }
            QualitySettings.SetQualityLevel(current, false);

            PlayerSettings.colorSpace = ColorSpace.Linear;
            PlayerSettings.runInBackground = true;
            PlayerSettings.fullScreenMode = FullScreenMode.FullScreenWindow;
            // The HUD and camera work at any shape, so a window can be resized freely.
            PlayerSettings.resizableWindow = true;
            // The game's title since 2026-12-04 (StarForge before). It names the save folder (persistentDataPath is
            // <company>/<product>) and the player's executable: SaveFolder copies the old folder once, so leave both alone.
            PlayerSettings.productName = "Quenchstone";
            PlayerSettings.companyName = "StarForge";

            AssetDatabase.SaveAssets();
            Debug.Log("[StarForge] URP configured for MacBook Neo: " + PipelinePath);
        }

        /// <summary>The tactical view's feature (View/TacticalFeature) and its override material, alone:
        /// a change to them needs no full Build step 0 (call StarForge.EditorTools.RenderSetup.EnsureTacticalFeature).</summary>
        public static string EnsureTacticalFeature()
        {
            var rd = AssetDatabase.LoadAssetAtPath<UniversalRendererData>(RendererPath);
            if (rd == null) return "no renderer at " + RendererPath + ": run Build step 0";
            var f = EnsureTactical(rd);
            AssetDatabase.SaveAssets();
            return $"tactical feature '{f.name}' on {RendererPath}, material {(f.overrideMaterial != null ? f.overrideMaterial.name + " (" + (f.overrideMaterial.shader != null ? f.overrideMaterial.shader.name : "no shader") + ")" : "none")}";
        }

        // Held-key tactical view: draws nothing unless TacticalLayer.Strength > 0 (no cost otherwise).
        static StarForge.View.TacticalFeature EnsureTactical(UniversalRendererData rd)
        {
            var mat = SFEditorUtil.CreateOrLoadMaterial(SFMaterialLibrary.MaterialDir + "/SF_Tactical.mat",
                                                        Shader.Find("StarForge/Tactical"));
            EditorUtility.SetDirty(mat);
            var f = EnsureFeature<StarForge.View.TacticalFeature>(rd, "Tactical");
            f.overrideMaterial = mat;
            EditorUtility.SetDirty(f);
            EditorUtility.SetDirty(rd);
            return f;
        }

        static T EnsureFeature<T>(UniversalRendererData rd, string name) where T : ScriptableRendererFeature
        {
            foreach (var f in rd.rendererFeatures)
                if (f is T existing) return existing;

            var feat = ScriptableObject.CreateInstance<T>();
            feat.name = name;
            AssetDatabase.AddObjectToAsset(feat, rd);
            rd.rendererFeatures.Add(feat);
            AssetDatabase.SaveAssets();

            var so = new SerializedObject(rd);
            var map = so.FindProperty("m_RendererFeatureMap");
            if (map != null && AssetDatabase.TryGetGUIDAndLocalFileIdentifier(feat, out string _, out long id))
            {
                map.arraySize++;
                map.GetArrayElementAtIndex(map.arraySize - 1).longValue = id;
                so.ApplyModifiedPropertiesWithoutUndo();
            }
            return feat;
        }
    }
}
