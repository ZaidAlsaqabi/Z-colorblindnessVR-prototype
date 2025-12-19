using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

public class TestSimpleBlit : ScriptableRendererFeature
{
    public Shader testShader;
    private Material testMaterial;
    private TestPass testPass;

    public override void Create()
    {
        if (testShader != null)
        {
            testMaterial = new Material(testShader);
        }
        testPass = new TestPass();
        testPass.renderPassEvent = RenderPassEvent.BeforeRenderingPostProcessing;
    }

    public override void AddRenderPasses(ScriptableRenderer renderer, ref RenderingData renderingData)
    {
        if (testMaterial == null)
        {

            return;
        }

        testPass.Setup(testMaterial);
        renderer.EnqueuePass(testPass);

    }

    class TestPass : ScriptableRenderPass
    {
        private Material mat;
        private RTHandle tempRT;

        public void Setup(Material material)
        {
            mat = material;
        }

        public override void OnCameraSetup(CommandBuffer cmd, ref RenderingData renderingData)
        {
            var descriptor = renderingData.cameraData.cameraTargetDescriptor;
            descriptor.depthBufferBits = 0;
            RenderingUtils.ReAllocateIfNeeded(ref tempRT, descriptor, FilterMode.Bilinear, TextureWrapMode.Clamp, name: "_TestTempRT");
        }

        public override void Execute(ScriptableRenderContext context, ref RenderingData renderingData)
        {
            if (mat == null) return;

            if (Time.frameCount % 60 == 0)
            {

            }

            CommandBuffer cmd = CommandBufferPool.Get("Test");
            
            RTHandle source = renderingData.cameraData.renderer.cameraColorTargetHandle;
            
            Blitter.BlitCameraTexture(cmd, source, tempRT);
            Blitter.BlitCameraTexture(cmd, tempRT, source, mat, 0);

            context.ExecuteCommandBuffer(cmd);
            CommandBufferPool.Release(cmd);
        }

        public void Dispose()
        {
            tempRT?.Release();
        }
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing && testPass != null)
        {
            testPass.Dispose();
        }
        if (testMaterial != null)
        {
            Object.DestroyImmediate(testMaterial);
        }
        base.Dispose(disposing);
    }
}

