using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.Experimental.Rendering;

public class ColorBlindnessFeature : ScriptableRendererFeature
{
    public Material filterMaterial;

    [Header("UI Exclusion")]
    [Tooltip("Skip color blindness effect on cameras that only render UI layer")]
    public bool excludeUICameras = true;

    private ColorBlindnessPass renderPass;

    public override void Create()
    {
        renderPass = new ColorBlindnessPass();
        renderPass.renderPassEvent = RenderPassEvent.BeforeRenderingTransparents;
    }

    public override void AddRenderPasses(ScriptableRenderer renderer, ref RenderingData renderingData)
    {
        if (filterMaterial == null)
        {

            return;
        }

        renderPass.Setup(filterMaterial, excludeUICameras);
        renderer.EnqueuePass(renderPass);
    }

    class ColorBlindnessPass : ScriptableRenderPass
    {
        private Material material;
        private RTHandle tempRT;
        private RTHandle sourceRT;
        private bool excludeUICameras;

        public void Setup(Material mat, bool excludeUI)
        {
            material = mat;
            excludeUICameras = excludeUI;
        }

        public override void OnCameraSetup(CommandBuffer cmd, ref RenderingData renderingData)
        {
            var descriptor = renderingData.cameraData.cameraTargetDescriptor;
            descriptor.depthBufferBits = 0;
            
            RenderingUtils.ReAllocateIfNeeded(ref tempRT, descriptor, FilterMode.Bilinear, TextureWrapMode.Clamp, name: "_TempColorBlindRT");
            
            if (tempRT == null)
            {

            }
        }

        public override void Execute(ScriptableRenderContext context, ref RenderingData renderingData)
        {
            if (material == null)
            {

                return;
            }

            if (renderingData.cameraData.cameraType == CameraType.SceneView)
                return;

            if (excludeUICameras)
            {
                Camera camera = renderingData.cameraData.camera;
                if (camera != null)
                {
                    int uiLayer = LayerMask.NameToLayer("UI");
                    if (uiLayer != -1)
                    {
                        int uiLayerMask = 1 << uiLayer;
                        if ((camera.cullingMask & ~uiLayerMask) == 0 && (camera.cullingMask & uiLayerMask) != 0)
                        {
                            return;
                        }
                    }
                }
            }

            RTHandle source = renderingData.cameraData.renderer.cameraColorTargetHandle;
            
            if (source == null || source.rt == null || tempRT == null || tempRT.rt == null)
            {
                return;
            }

            int filterType = 0;
            float intensity = 1.0f;
            
            if (ColorBlindnessManager.Instance != null)
            {
                filterType = ColorBlindnessManager.Instance.GetFilterTypeAsInt();
                intensity = ColorBlindnessManager.Instance.filterIntensity;
            }

            material.SetFloat("_FilterType", filterType);
            material.SetFloat("_Intensity", intensity);

            CommandBuffer cmd = CommandBufferPool.Get("ColorBlindness Effect");

            Blitter.BlitCameraTexture(cmd, source, tempRT);
            Blitter.BlitCameraTexture(cmd, tempRT, source, material, 0);

            context.ExecuteCommandBuffer(cmd);
            CommandBufferPool.Release(cmd);
        }

        public override void OnCameraCleanup(CommandBuffer cmd)
        {
        }

        public void Dispose()
        {
            tempRT?.Release();
        }
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing && renderPass != null)
        {
            renderPass.Dispose();
        }
        base.Dispose(disposing);
    }
}
