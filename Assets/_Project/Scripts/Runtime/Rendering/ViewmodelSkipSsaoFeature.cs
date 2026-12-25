using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.RenderGraphModule;
using UnityEngine.Rendering.Universal;

namespace AllOfTheLights
{
    /// <summary>
    /// URP Renderer Feature that disables _SCREEN_SPACE_OCCLUSION strictly on Overlay cameras (ViewmodelCamera)
    /// while keeping Base + Overlay on the same shared Forward+ Renderer 0.
    /// Eliminates close-range SSAO sandpaper grain on the first-person hand & flashlight with zero camera-stacking artifacts.
    /// </summary>
    public class ViewmodelSkipSsaoFeature : ScriptableRendererFeature
    {
        private sealed class SkipSsaoOverlayPass : ScriptableRenderPass
        {
            private static readonly GlobalKeyword SsaoKeyword = GlobalKeyword.Create("_SCREEN_SPACE_OCCLUSION");

            private class PassData { }

            public SkipSsaoOverlayPass()
            {
                renderPassEvent = RenderPassEvent.BeforeRenderingOpaques;
            }

            public override void RecordRenderGraph(RenderGraph renderGraph, ContextContainer frameData)
            {
                var camData = frameData.Get<UniversalCameraData>();
                if (camData.renderType != CameraRenderType.Overlay)
                    return;

                using (var builder = renderGraph.AddUnsafePass<PassData>("ViewmodelSkipSSAO", out _))
                {
                    builder.AllowPassCulling(false);
                    builder.SetRenderFunc((PassData _, UnsafeGraphContext ctx) =>
                    {
                        var cmd = CommandBufferHelpers.GetNativeCommandBuffer(ctx.cmd);
                        cmd.SetKeyword(SsaoKeyword, false);
                        cmd.SetGlobalTexture("_ScreenSpaceOcclusionTexture", Texture2D.whiteTexture);
                    });
                }
            }
        }

        private SkipSsaoOverlayPass _pass;

        public override void Create()
        {
            _pass = new SkipSsaoOverlayPass();
        }

        public override void AddRenderPasses(ScriptableRenderer renderer, ref RenderingData renderingData)
        {
            if (_pass != null && renderingData.cameraData.renderType == CameraRenderType.Overlay)
                renderer.EnqueuePass(_pass);
        }
    }
}
