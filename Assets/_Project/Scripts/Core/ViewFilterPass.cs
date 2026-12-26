using UnityEngine;
using UnityEngine.Rendering.RenderGraphModule;
using UnityEngine.Rendering.RenderGraphModule.Util;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace VrBaseline.Core
{
    // Draws the finished picture once more through a material. Costs a full-screen pass, so it is only added to the
    // frames that need it instead of being a part of the renderer.
    public sealed class ViewFilterPass : ScriptableRenderPass
    {
        readonly Material _material;

        public ViewFilterPass(Material material)
        {
            _material = material;
            renderPassEvent = RenderPassEvent.BeforeRenderingPostProcessing;
            requiresIntermediateTexture = true;
        }

        public override void RecordRenderGraph(RenderGraph renderGraph, ContextContainer frameData)
        {
            var resources = frameData.Get<UniversalResourceData>();
            if (resources.isActiveTargetBackBuffer)
                return;
            TextureHandle source = resources.activeColorTexture;
            TextureDesc description = renderGraph.GetTextureDesc(source);
            description.name = "View Filter";
            description.clearBuffer = false;
            description.msaaSamples = MSAASamples.None;
            TextureHandle filtered = renderGraph.CreateTexture(description);
            renderGraph.AddBlitPass(new RenderGraphUtils.BlitMaterialParameters(source, filtered, _material, 0), "View Filter");
            resources.cameraColor = filtered;
        }
    }
}
