using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.RenderGraphModule;
using UnityEngine.Rendering.RenderGraphModule.Util;
using UnityEngine.Rendering.Universal;

public sealed class CasinoRouteBackdropFeature : ScriptableRendererFeature
{
    [SerializeField] Material material;
    BackdropPass pass;

    public override void Create() => pass = new BackdropPass
    {
        renderPassEvent = RenderPassEvent.BeforeRenderingPostProcessing,
        requiresIntermediateTexture = true
    };

    public override void AddRenderPasses(ScriptableRenderer renderer, ref RenderingData renderingData)
    {
        Camera camera = renderingData.cameraData.camera;
        if (!material || material.passCount < 2 || camera.cameraType != CameraType.Game ||
            !camera.TryGetComponent(out CasinoCameraFraming framing) || !framing.RouteBackdropActive)
            return;
        pass.Material = material;
        renderer.EnqueuePass(pass);
    }

    sealed class BackdropPass : ScriptableRenderPass
    {
        public Material Material { private get; set; }

        public override void RecordRenderGraph(RenderGraph graph, ContextContainer frameData)
        {
            var resources = frameData.Get<UniversalResourceData>();
            if (resources.isActiveTargetBackBuffer) return;

            TextureHandle source = resources.activeColorTexture;
            var desc = graph.GetTextureDesc(source);
            desc.clearBuffer = false;
            desc.msaaSamples = MSAASamples.None;
            desc.bindTextureMS = false;
            desc.name = "Route Blur Horizontal";
            TextureHandle horizontal = graph.CreateTexture(desc);
            desc.name = "Route Blur and Dim";
            TextureHandle result = graph.CreateTexture(desc);
            graph.AddBlitPass(new RenderGraphUtils.BlitMaterialParameters(source, horizontal, Material, 0),
                passName: "Route Blur Horizontal");
            graph.AddBlitPass(new RenderGraphUtils.BlitMaterialParameters(horizontal, result, Material, 1),
                passName: "Route Blur Vertical and Dim");
            resources.cameraColor = result;
        }
    }
}
