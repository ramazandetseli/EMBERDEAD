using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.RenderGraphModule;
using UnityEngine.Rendering.Universal;

public class FogFeature : ScriptableRendererFeature
{
    public Shader shader;
    [Range(0, 0.1f)] public float density = 0.021f;
    [Range(0, 0.2f)] public float groundDensity = 0.055f;
    public float groundHeight = 1.6f;
    public Color ambient = new Color(0.020f, 0.027f, 0.040f);
    [Range(0, 8)] public float lightScatter = 1.5f;
    [Range(8, 64)] public int steps = 28;
    Material mat;
    FogPass pass;

    public override void Create()
    {
        pass = new FogPass { renderPassEvent = RenderPassEvent.BeforeRenderingPostProcessing };
    }

    public override void AddRenderPasses(ScriptableRenderer renderer, ref RenderingData data)
    {
        var t = data.cameraData.cameraType;
        if (shader == null || (t != CameraType.Game && t != CameraType.SceneView)) return;
        if (mat == null) mat = CoreUtils.CreateEngineMaterial(shader);
        mat.SetFloat("_Density", density);
        mat.SetFloat("_GroundDensity", groundDensity);
        mat.SetFloat("_GroundHeight", groundHeight);
        mat.SetColor("_Ambient", ambient);
        mat.SetFloat("_Scatter", lightScatter);
        mat.SetInt("_Steps", steps);
        pass.mat = mat;
        pass.ConfigureInput(ScriptableRenderPassInput.Depth);
        renderer.EnqueuePass(pass);
    }

    protected override void Dispose(bool disposing) => CoreUtils.Destroy(mat);

    class FogPass : ScriptableRenderPass
    {
        public Material mat;
        static readonly int FogTex = Shader.PropertyToID("_FogTex");

        class Data
        {
            public Material mat;
            public TextureHandle source, fog;
        }

        public override void RecordRenderGraph(RenderGraph graph, ContextContainer frame)
        {
            var res = frame.Get<UniversalResourceData>();
            if (res.isActiveTargetBackBuffer) return;
            var color = res.activeColorTexture;
            var desc = graph.GetTextureDesc(color);
            desc.name = "FogComposite";
            desc.clearBuffer = false;
            desc.msaaSamples = MSAASamples.None;
            var output = graph.CreateTexture(desc);
            desc.name = "FogHalf";
            desc.width = Mathf.Max(1, desc.width / 2);
            desc.height = Mathf.Max(1, desc.height / 2);
            desc.colorFormat = UnityEngine.Experimental.Rendering.GraphicsFormat.R16G16B16A16_SFloat;
            desc.filterMode = FilterMode.Bilinear;
            var fog = graph.CreateTexture(desc);

            using (var b = graph.AddRasterRenderPass<Data>("Volumetric Fog March", out var d))
            {
                d.mat = mat;
                d.source = color;
                b.UseTexture(color);
                b.UseTexture(res.cameraDepthTexture);
                b.UseAllGlobalTextures(true);
                b.SetRenderAttachment(fog, 0);
                b.SetRenderFunc(static (Data q, RasterGraphContext c) => Blitter.BlitTexture(c.cmd, q.source, new Vector4(1, 1, 0, 0), q.mat, 0));
            }
            using (var b = graph.AddRasterRenderPass<Data>("Volumetric Fog Composite", out var d))
            {
                d.mat = mat;
                d.source = color;
                d.fog = fog;
                b.UseTexture(color);
                b.UseTexture(fog);
                b.UseTexture(res.cameraDepthTexture);
                b.UseAllGlobalTextures(true);
                b.SetRenderAttachment(output, 0);
                b.SetRenderFunc(static (Data q, RasterGraphContext c) =>
                {
                    q.mat.SetTexture(FogTex, q.fog);
                    Blitter.BlitTexture(c.cmd, q.source, new Vector4(1, 1, 0, 0), q.mat, 1);
                });
            }
            res.cameraColor = output;
        }
    }
}
