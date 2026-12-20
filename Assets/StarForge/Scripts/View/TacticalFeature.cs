// TacticalFeature: the tactical view's one draw (held key; FXDirector.Tactical). After the fog
// pass has muted the picture (SF_FogOfWar reads _SF_Tactical), it draws again, over it, the
// renderers that carry TacticalLayer.Flag in their rendering layers: opaque ones with the
// SF_Tactical override (flat side colour, the code in bits 25-28), transparent ones (health bars,
// far-zoom markers) with their own material. Not held, AddRenderPasses enqueues nothing: no cost.
// Toggled by a static, never by SetActive (in the Editor that writes the renderer asset).
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.RenderGraphModule;
using UnityEngine.Rendering.Universal;
using Unity.Scripting.LifecycleManagement;

namespace StarForge.View
{
    /// <summary>The rendering-layer bits the tactical view uses (24-31; 0-7 are light layers).</summary>
    [NoAutoStaticsCleanup]
    public static class TacticalLayer
    {
        public const uint Flag = 1u << 24;
        public const int CodeShift = 25;
        public const uint Mask = 0xFF000000u;

        public static uint With(uint layers, int code) => (layers & ~Mask) | Flag | ((uint)(code & 15) << CodeShift);
        public static uint Without(uint layers) => layers & ~Mask;

        /// <summary>The ease in and out, 0..1 (FXDirector.Tactical writes it). Above 0 the pass runs.</summary>
        public static float Strength;
    }

    public sealed class TacticalFeature : ScriptableRendererFeature
    {
        public Material overrideMaterial;
        TacticalPass pass;

        public override void Create()
        {
            pass = new TacticalPass { renderPassEvent = RenderPassEvent.BeforeRenderingPostProcessing + 1 };
        }

        public override void AddRenderPasses(ScriptableRenderer renderer, ref RenderingData renderingData)
        {
            if (TacticalLayer.Strength <= 0f || overrideMaterial == null) return;
            var type = renderingData.cameraData.cameraType;
            if (type != CameraType.Game) return;
            pass.overrideMaterial = overrideMaterial;
            renderer.EnqueuePass(pass);
        }

        [NoAutoStaticsCleanup]
        sealed class TacticalPass : ScriptableRenderPass
        {
            public Material overrideMaterial;
            static readonly List<ShaderTagId> Tags = new List<ShaderTagId>
            {
                new ShaderTagId("UniversalForward"), new ShaderTagId("UniversalForwardOnly"), new ShaderTagId("SRPDefaultUnlit"),
            };

            sealed class PassData
            {
                public RendererListHandle opaque, transparent;
            }

            public override void RecordRenderGraph(RenderGraph renderGraph, ContextContainer frameData)
            {
                var resources = frameData.Get<UniversalResourceData>();
                var rendering = frameData.Get<UniversalRenderingData>();
                var cameraData = frameData.Get<UniversalCameraData>();
                var lights = frameData.Get<UniversalLightData>();
                if (!resources.activeColorTexture.IsValid()) return;

                var opaqueDraw = RenderingUtils.CreateDrawingSettings(Tags, rendering, cameraData, lights, SortingCriteria.CommonOpaque);
                opaqueDraw.overrideMaterial = overrideMaterial;
                opaqueDraw.overrideMaterialPassIndex = 0;
                var opaqueFilter = new FilteringSettings(RenderQueueRange.opaque) { renderingLayerMask = TacticalLayer.Flag };
                var transparentDraw = RenderingUtils.CreateDrawingSettings(Tags, rendering, cameraData, lights, SortingCriteria.CommonTransparent);
                var transparentFilter = new FilteringSettings(RenderQueueRange.transparent) { renderingLayerMask = TacticalLayer.Flag };

                using (var builder = renderGraph.AddRasterRenderPass<PassData>("SF Tactical", out var data))
                {
                    data.opaque = renderGraph.CreateRendererList(new RendererListParams(rendering.cullResults, opaqueDraw, opaqueFilter));
                    data.transparent = renderGraph.CreateRendererList(new RendererListParams(rendering.cullResults, transparentDraw, transparentFilter));
                    builder.UseRendererList(data.opaque);
                    builder.UseRendererList(data.transparent);
                    builder.SetRenderAttachment(resources.activeColorTexture, 0, AccessFlags.Write);
                    if (resources.activeDepthTexture.IsValid())
                        builder.SetRenderAttachmentDepth(resources.activeDepthTexture, AccessFlags.Read);
                    builder.AllowGlobalStateModification(true);
                    builder.SetRenderFunc(static (PassData d, RasterGraphContext ctx) =>
                    {
                        ctx.cmd.DrawRendererList(d.opaque);
                        ctx.cmd.DrawRendererList(d.transparent);
                    });
                }
            }
        }
    }
}
