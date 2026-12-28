using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.RenderGraphModule;
using UnityEngine.Rendering.Universal;

public class FogFeature : ScriptableRendererFeature
{
    public Shader shader;
    [Range(0, 0.1f)] public float haze = 0.011f;
    [Range(0, 0.2f)] public float mist = 0.042f;
    public float mistHeight = 1.25f;
    public Color murk = new Color(0.0075f, 0.0092f, 0.0125f);
    [Range(0, 8)] public float glow = 0.95f;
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
        mat.SetFloat("_Density", haze);
        mat.SetFloat("_GroundDensity", mist);
        mat.SetFloat("_GroundHeight", mistHeight);
        mat.SetColor("_Ambient", murk);
        mat.SetFloat("_Scatter", glow);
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
