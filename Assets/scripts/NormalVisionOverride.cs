using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using System.Collections.Generic;

public class NormalVisionOverride : ScriptableRendererFeature
{
    [System.Serializable]
    public class Settings
    {
        [Tooltip("Layer mask for objects that should show normal colors (exclude UI/Canvas)")]
        public LayerMask normalVisionLayers = 1 << 5;
        
        [Tooltip("Render queue range for objects to re-render")]
        public RenderQueueRange renderQueueRange = RenderQueueRange.all;
        
        [Tooltip("Exclude Canvas objects from re-rendering (prevents black overlay)")]
        public bool excludeCanvas = true;
    }

    public Settings settings = new Settings();
    private NormalVisionPass normalVisionPass;

    public override void Create()
    {
        normalVisionPass = new NormalVisionPass(settings);
        normalVisionPass.renderPassEvent = RenderPassEvent.AfterRenderingTransparents;
    }

    public override void AddRenderPasses(ScriptableRenderer renderer, ref RenderingData renderingData)
    {
        if (renderingData.cameraData.cameraType == CameraType.SceneView)
            return;
        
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

        renderer.EnqueuePass(normalVisionPass);
    }

    class NormalVisionPass : ScriptableRenderPass
    {
        private Settings settings;
        private List<ShaderTagId> shaderTagIdList = new List<ShaderTagId>();
        private FilteringSettings filteringSettings;

        public NormalVisionPass(Settings settings)
        {
            this.settings = settings;

            shaderTagIdList.Add(new ShaderTagId("UniversalForward"));
            shaderTagIdList.Add(new ShaderTagId("UniversalForwardOnly"));
            shaderTagIdList.Add(new ShaderTagId("SRPDefaultUnlit"));

            filteringSettings = new FilteringSettings(settings.renderQueueRange, settings.normalVisionLayers);
        }

        public override void Execute(ScriptableRenderContext context, ref RenderingData renderingData)
        {
            var drawingSettings = CreateDrawingSettings(shaderTagIdList, ref renderingData, SortingCriteria.CommonOpaque);
            
            FilteringSettings finalFiltering = filteringSettings;
            
            if (settings.excludeCanvas)
            {
                finalFiltering = new FilteringSettings(
                    RenderQueueRange.opaque,
                    settings.normalVisionLayers
                );
            }
            
            context.DrawRenderers(renderingData.cullResults, ref drawingSettings, ref finalFiltering);
        }
    }
}

