using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using Object = UnityEngine.Object;

[InitializeOnLoad]
public static class Setup
{
    const string Art = "Assets/Art/", Mats = "Assets/Art/Materials/", Fabs = "Assets/Prefabs/", ScenePath = "Assets/Scenes/HarlowCreek.unity", Cfg = "Assets/Settings/";
    static readonly StringBuilder log = new StringBuilder();
    static readonly string[] Flat = { "grass_a", "grass_b", "fern", "wires", "pistol", "shotgun", "rifle", "dynamite", "medkit", "ammobox", "pine_a", "pine_b", "pine_c", "helmet", "gib_a", "gib_b", "gib_c", "stump", "bicak", "pala", "balta", "katana", "m4", "m1911", "m870", "kovan", "kovan45", "kartus", "kesik", "kafatasi_a", "kafatasi_b", "beyin", "bagirsak", "kaburga", "zincir", "kanca", "arbalet", "alev", "civi", "matkap", "tufek", "ok", "avm_sus" };
    static readonly string[] People = { "wade", "nora", "eli", "june", "inf_miner", "inf_plaid", "inf_heavy", "inf_woman", "inf_suit", "sp_kazici", "sp_ciglik", "sp_ciger" };
    const string LiveFabs = "Assets/Resources/Fab/", LiveMats = "Assets/Resources/Mat/";
    static readonly string[] NewPeople = { "inf_kosucu", "inf_zirhli", "inf_kor", "sp_kancaci", "sp_katranci", "sp_grizu" }, NewProps = { "helmet", "gib_a", "gib_b", "gib_c", "stump", "bicak", "pala", "balta", "katana", "m4", "m1911", "m870", "kovan", "kovan45", "kartus", "kesik", "kafatasi_a", "kafatasi_b", "beyin", "bagirsak", "kaburga", "zincir", "kanca", "arbalet", "alev", "civi", "matkap", "tufek", "ok", "avm", "avm_sus" }, NewArms = { "wade_eller", "nora_eller", "eli_eller", "june_eller" }, NewFx = { "fx_drop", "fx_spray", "fx_pool", "fx_akan", "fx_fiskiye", "yara" };
    static bool fresh;

    [Serializable] class MapData { public string name, state; public string[] statics; public PropData[] props; public LightData[] lights; public ItemData[] items; public V[] start, path; public InstData[] instances; }
    [Serializable] class PropData { public string m; public float[] p; public float yaw, s; }
    [Serializable] class LightData { public float[] p, f; public string c, k, src; public float i, r; }
    [Serializable] class ItemData { public string k; public float[] p; public float yaw; }
    [Serializable] class InstData { public string m; public float[] d; }
    [Serializable] class V { public float x, y, z; public static implicit operator Vector3(V v) => new Vector3(v.x, v.y, v.z); }

    static Setup() => EditorApplication.delayCall += Check;

    static void Check()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) return;
        bool scene = File.Exists(ScenePath), grown = NewPeople.Concat(NewProps).Concat(NewArms).All(n => File.Exists(LiveFabs + n + ".prefab")) && NewFx.All(n => File.Exists(LiveMats + n + ".mat"));
        if (scene && grown) return;
        if (EditorApplication.isCompiling || EditorApplication.isUpdating) { EditorApplication.delayCall += Check; return; }
        if (scene) Grow();
        else Build();
    }

    [MenuItem("EMBERDEAD/Yeni modelleri ekle (sahneye dokunmaz)")]
    public static void Grow()
    {
        log.Clear();
        fresh = true;
        try
        {
            Log("Yeni içerik ekleniyor");
            foreach (var d in new[] { Mats, LiveFabs, LiveMats }) Directory.CreateDirectory(d);
            AssetDatabase.Refresh();
            Step("Dokular", Textures);
            Step("Malzemeler", Additions);
            Step("Modeller", Models);
            Step("Prefablar", Prefabs);
            Log("TAMAM");
        }
        catch (Exception e)
        {
            Log("HATA " + e);
            Debug.LogException(e);
        }
        finally { fresh = false; EditorUtility.ClearProgressBar(); }
    }

    static bool Live(string n) => NewPeople.Contains(n) || NewProps.Contains(n) || NewArms.Contains(n);

    static void Additions()
    {
        foreach (var n in NewPeople) Lit(n, n, Color.white, false, n == "inf_kor" ? 9 : n == "sp_grizu" ? 2.6f : 6);
        if (Tex("inf_kosucu_hair_A") != null) Lit("inf_kosucu_hair", "inf_kosucu_hair", Color.white, true, 0);
        Lit("gore", "gore", Color.white, false, 0);
        Lit("celik", "celik", Color.white, false, 0);
        foreach (var n in new[] { "m4", "m1911", "m870", "reddot", "susturucu", "fisek", "kesik", "kafa", "bagir", "arbalet", "alev", "civi", "matkap", "tufek" }) Lit(n, n, Color.white, false, 0);
        Lit("avmtabela", "avmtabela", Color.white, false, 2.4f);
        foreach (var h in new[] { "7a1a16", "a8761a", "2b2d2f" })
        {
            ColorUtility.TryParseHtmlString("#" + h, out var c);
            c = (c.linear * 3.2f).gamma;
            c.a = 1;
            Lit("paintmetal_" + h, "paintmetal", c, false, 0);
        }
        if (Load<Material>(Mats + "rubber.mat") == null) Lit("rubber", "rubber", Color.white, false, 0);
        foreach (var n in NewFx)
        {
            bool pool = n == "fx_pool" || n == "fx_akan", hurt = n == "yara";
            var m = Asset(n, pool || hurt ? "Universal Render Pipeline/Lit" : "Universal Render Pipeline/Particles/Unlit", LiveMats);
            m.SetTexture("_BaseMap", Tex(hurt ? "yara_A" : n));
            m.SetColor("_BaseColor", Color.white);
            if (pool || hurt)
            {
                m.SetFloat("_Smoothness", pool ? 0.94f : 0.82f);
                m.SetTexture("_BumpMap", Tex(n + "_N"));
                m.EnableKeyword("_NORMALMAP");
            }
            Blend(m, false);
            if (hurt) m.renderQueue = (int)RenderQueue.Transparent - 120;
            if (pool) m.renderQueue = (int)RenderQueue.Transparent - 110;
        }
    }

    static void Log(string s)
    {
        log.AppendLine(s);
        File.WriteAllText("KurulumRaporu.txt", log.ToString());
    }

    [MenuItem("EMBERDEAD/Oyunu paketle (arkadaşlara gönder)")]
    public static void Package()
    {
        const string dir = "Build/EMBERDEAD/";
        Directory.CreateDirectory(dir);
        var r = BuildPipeline.BuildPlayer(new[] { ScenePath }, dir + "EMBERDEAD.exe", BuildTarget.StandaloneWindows64, BuildOptions.None);
        bool ok = r.summary.result == UnityEditor.Build.Reporting.BuildResult.Succeeded;
        EditorUtility.DisplayDialog("EMBERDEAD", ok ? "Oyun hazır. Build/EMBERDEAD klasörünü ziple, arkadaşlarına gönder." : "Paketlenemedi. Console'daki kırmızı hatalara bak.", "Tamam");
        if (ok) EditorUtility.RevealInFinder(dir + "EMBERDEAD.exe");
    }

    [MenuItem("EMBERDEAD/Projeyi baştan kur")]
    public static void Build()
    {
        log.Clear();
        var t = DateTime.Now;
        try
        {
            Log("Unity " + Application.unityVersion);
            foreach (var d in new[] { Mats, Fabs, LiveFabs, LiveMats, "Assets/Scenes/", Cfg }) Directory.CreateDirectory(d);
            AssetDatabase.Refresh();
            Step("Ayarlar", Project);
            Step("Dokular", Textures);
            Step("Grafik", Pipeline);
            Step("Malzemeler", Materials);
            Step("Yeni malzemeler", Additions);
            Step("Modeller", Models);
            Step("Prefablar", Prefabs);
            Step("Sahne", Scene);
            Log("TAMAM " + (int)(DateTime.Now - t).TotalSeconds + " sn");
        }
        catch (Exception e)
        {
            Log("HATA " + e);
            Debug.LogException(e);
        }
        finally { EditorUtility.ClearProgressBar(); }
    }

    static void Step(string n, Action a)
    {
        EditorUtility.DisplayProgressBar("EMBERDEAD kuruluyor", n, 0.5f);
        Log("> " + n);
        a();
        AssetDatabase.SaveAssets();
    }

    static void Project()
    {
        PlayerSettings.companyName = "Ramazan";
        PlayerSettings.productName = "EMBERDEAD";
        PlayerSettings.colorSpace = ColorSpace.Linear;
        PlayerSettings.runInBackground = true;
        var o = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TagManager.asset")[0]);
        var l = o.FindProperty("layers");
        string[] n = { "Enfekte", "Hayatta", "Esya" };
        for (int i = 0; i < 3; i++) l.GetArrayElementAtIndex(8 + i).stringValue = n[i];
        o.ApplyModifiedProperties();
    }

    static void Textures()
    {
        AssetDatabase.StartAssetEditing();
        try
        {
            foreach (var g in AssetDatabase.FindAssets("t:Texture2D", new[] { "Assets/Art/Textures" }))
            {
                var p = AssetDatabase.GUIDToAssetPath(g);
                var i = (TextureImporter)AssetImporter.GetAtPath(p);
                var n = Path.GetFileNameWithoutExtension(p);
                bool normal = n.EndsWith("_N"), mask = n.EndsWith("_M"), fx = n.StartsWith("fx_");
                i.textureType = normal ? TextureImporterType.NormalMap : TextureImporterType.Default;
                i.sRGBTexture = !mask && !normal;
                i.maxTextureSize = 2048;
                i.anisoLevel = fx ? 1 : 6;
                i.mipmapEnabled = true;
                i.wrapMode = fx ? TextureWrapMode.Clamp : TextureWrapMode.Repeat;
                if (n.EndsWith("_hair_A") || n == "pinebranch_A" || n == "grassblade_A")
                {
                    i.alphaIsTransparency = true;
                    i.mipMapsPreserveCoverage = true;
                    i.alphaTestReferenceValue = 0.45f;
                    i.wrapMode = TextureWrapMode.Clamp;
                }
                if ((fx && !normal) || n == "yara_A") i.alphaIsTransparency = true;
                AssetDatabase.WriteImportSettingsIfDirty(p);
            }
        }
        finally { AssetDatabase.StopAssetEditing(); }
        AssetDatabase.Refresh();
    }

    static void Set(SerializedObject o, string n, object v)
    {
        var p = o.FindProperty(n);
        if (p == null) { Log("  alan yok: " + n); return; }
        if (v is bool b) p.boolValue = b;
        else if (v is int i) p.intValue = i;
        else if (v is float f) p.floatValue = f;
        else p.objectReferenceValue = (Object)v;
    }

    static T Load<T>(string p) where T : Object => AssetDatabase.LoadAssetAtPath<T>(p);

    static void Pipeline()
    {
        var data = Load<UniversalRendererData>(Cfg + "Renderer.asset");
        if (data == null)
        {
            data = ScriptableObject.CreateInstance<UniversalRendererData>();
            AssetDatabase.CreateAsset(data, Cfg + "Renderer.asset");
            var o = new SerializedObject(data);
            Set(o, "postProcessData", Load<PostProcessData>("Packages/com.unity.render-pipelines.universal/Runtime/Data/PostProcessData.asset"));
            Set(o, "m_RenderingMode", 2);
            o.ApplyModifiedPropertiesWithoutUndo();
            var types = TypeCache.GetTypesDerivedFrom<ScriptableRendererFeature>();
            Feature(data, typeof(FogFeature), f => ((FogFeature)f).shader = Shader.Find("EMBERDEAD/VolFog"));
            foreach (var n in new[] { "ScreenSpaceReflection", "ScreenSpaceAmbientOcclusion" })
            {
                var ty = types.FirstOrDefault(x => !x.IsAbstract && x.Name.StartsWith(n));
                if (ty == null) Log("  özellik yok: " + n);
                else Feature(data, ty, null);
            }
        }
        var rp = Load<UniversalRenderPipelineAsset>(Cfg + "URP.asset");
        if (rp == null)
        {
            rp = UniversalRenderPipelineAsset.Create(data);
            AssetDatabase.CreateAsset(rp, Cfg + "URP.asset");
        }
        var s = new SerializedObject(rp);
        Set(s, "m_SupportsHDR", true);
        Set(s, "m_MSAA", 1);
        Set(s, "m_RequireDepthTexture", true);
        Set(s, "m_ShadowDistance", 46f);
        Set(s, "m_ShadowCascadeCount", 2);
        Set(s, "m_MainLightShadowmapResolution", 2048);
        Set(s, "m_AdditionalLightsRenderingMode", 1);
        Set(s, "m_AdditionalLightShadowsSupported", true);
        Set(s, "m_AdditionalLightsShadowmapResolution", 2048);
        Set(s, "m_SoftShadowsSupported", true);
        Set(s, "m_ReflectionProbeBlending", true);
        Set(s, "m_ReflectionProbeBoxProjection", true);
        s.ApplyModifiedPropertiesWithoutUndo();
        GraphicsSettings.defaultRenderPipeline = rp;
        int q = QualitySettings.GetQualityLevel();
        for (int i = 0; i < QualitySettings.names.Length; i++) { QualitySettings.SetQualityLevel(i, false); QualitySettings.renderPipeline = rp; }
        QualitySettings.SetQualityLevel(q, true);
    }

    static void Feature(UniversalRendererData data, Type t, Action<ScriptableRendererFeature> init)
    {
        var f = (ScriptableRendererFeature)ScriptableObject.CreateInstance(t);
        f.name = t.Name;
        init?.Invoke(f);
        AssetDatabase.AddObjectToAsset(f, data);
        data.rendererFeatures.Add(f);
        EditorUtility.SetDirty(data);
        Log("  özellik: " + t.Name);
    }

    static Texture2D Tex(string n)
    {
        foreach (var d in new[] { "Env/", "Char/", "Fx/" })
            foreach (var e in new[] { ".png", ".jpg" })
            {
                var t = Load<Texture2D>(Art + "Textures/" + d + n + e);
                if (t != null) return t;
            }
        return null;
    }

    static Material Asset(string n, string shader, string folder = Mats)
    {
        var p = folder + n + ".mat";
        var m = Load<Material>(p);
        var sh = Shader.Find(shader);
        if (sh == null) throw new Exception("Shader yok: " + shader);
        if (m == null) { m = new Material(sh); AssetDatabase.CreateAsset(m, p); }
        m.shader = sh;
        return m;
    }

    static Material Lit(string n, string tex, Color tint, bool cut, float emit)
    {
        var m = Asset(n, "Universal Render Pipeline/Lit");
        m.SetTexture("_BaseMap", Tex(tex + "_A"));
        m.SetColor("_BaseColor", tint);
        var b = Tex(tex + "_N");
        if (b != null) { m.SetTexture("_BumpMap", b); m.EnableKeyword("_NORMALMAP"); }
        var k = Tex(tex + "_M");
        if (k != null)
        {
            m.SetTexture("_MetallicGlossMap", k);
            m.SetTexture("_OcclusionMap", k);
            m.SetFloat("_Smoothness", 1);
            m.SetFloat("_OcclusionStrength", 1);
            m.EnableKeyword("_METALLICSPECGLOSSMAP");
            m.EnableKeyword("_OCCLUSIONMAP");
        }
        else { m.SetFloat("_Smoothness", 0.35f); m.SetFloat("_Metallic", 0); }
        var e = Tex(tex + "_E");
        if (e != null)
        {
            m.SetTexture("_EmissionMap", e);
            m.SetColor("_EmissionColor", Color.white * emit);
            m.EnableKeyword("_EMISSION");
            m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
        }
        if (cut)
        {
            m.SetFloat("_AlphaClip", 1);
            m.SetFloat("_Cutoff", 0.4f);
            m.SetFloat("_Cull", 0);
            m.EnableKeyword("_ALPHATEST_ON");
            m.renderQueue = (int)RenderQueue.AlphaTest;
            m.SetOverrideTag("RenderType", "TransparentCutout");
            m.doubleSidedGI = true;
        }
        m.enableInstancing = true;
        EditorUtility.SetDirty(m);
        return m;
    }

    static void Blend(Material m, bool add)
    {
        m.SetFloat("_Surface", 1);
        m.SetFloat("_Blend", add ? 2 : 0);
        m.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
        m.SetFloat("_DstBlend", (float)(add ? BlendMode.One : BlendMode.OneMinusSrcAlpha));
        m.SetFloat("_SrcBlendAlpha", 1);
        m.SetFloat("_DstBlendAlpha", (float)(add ? BlendMode.One : BlendMode.OneMinusSrcAlpha));
        m.SetFloat("_ZWrite", 0);
        m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
        m.SetOverrideTag("RenderType", "Transparent");
        m.renderQueue = (int)RenderQueue.Transparent;
        m.SetShaderPassEnabled("DepthOnly", false);
        m.SetShaderPassEnabled("ShadowCaster", false);
        EditorUtility.SetDirty(m);
    }

    static void Materials()
    {
        foreach (var raw in File.ReadAllText("Assets/Data/mats.json").Trim('[', ']').Split(','))
        {
            var n = raw.Trim().Trim('"');
            var a = n.Split(new[] { "_#" }, StringSplitOptions.None);
            var tint = Color.white;
            if (a.Length > 1)
            {
                ColorUtility.TryParseHtmlString("#" + a[1], out tint);
                tint = (tint.linear * (a[0] == "paintmetal" ? 3.2f : a[0] == "canvas" ? 9f : a[0] == "white" ? 1.1f : 1)).gamma;
                tint.a = 1;
            }
            Lit(n.Replace("#", ""), a[0], tint, a[0] == "pinebranch" || a[0] == "grassblade", a[0].StartsWith("lamp") ? 7 : a[0] == "glasslit" ? 1.5f : 3.5f);
        }
        foreach (var n in People)
        {
            Lit(n, n, Color.white, false, 6);
            if (Tex(n + "_hair_A") != null) Lit(n + "_hair", n + "_hair", Color.white, true, 0);
        }
        foreach (var n in new[] { "fx_blood", "fx_mist", "fx_smoke", "fx_dust", "fx_chip", "fx_ash", "fx_rain" })
        {
            var m = Asset(n, n == "fx_smoke" || n == "fx_ash" || n == "fx_rain" ? "Universal Render Pipeline/Particles/Simple Lit" : "Universal Render Pipeline/Particles/Unlit");
            m.SetTexture("_BaseMap", Tex(n));
            m.SetColor("_BaseColor", n == "fx_rain" ? new Color(0.7f, 0.8f, 1, 0.3f) : n == "fx_ash" ? new Color(0.5f, 0.48f, 0.45f, 0.8f) : Color.white);
            Blend(m, false);
        }
        foreach (var n in new[] { "fx_spark", "fx_fire", "fx_flash", "fx_tracer" })
        {
            var m = Asset(n, "Universal Render Pipeline/Particles/Unlit");
            m.SetTexture("_BaseMap", Tex(n));
            m.SetColor("_BaseColor", n == "fx_tracer" ? new Color(5, 3, 1.2f, 0.5f) : n == "fx_flash" ? new Color(6, 4.4f, 2.6f, 1) : Color.white);
            Blend(m, true);
        }
        foreach (var n in new[] { "fx_splat", "fx_hole", "fx_scorch" })
        {
            var m = Asset(n, "Universal Render Pipeline/Lit");
            m.SetTexture("_BaseMap", Tex(n));
            m.SetFloat("_Smoothness", n == "fx_splat" ? 0.82f : 0.1f);
            if (n == "fx_splat") { m.SetTexture("_BumpMap", Tex("fx_splat_N")); m.EnableKeyword("_NORMALMAP"); }
            Blend(m, false);
            m.renderQueue = (int)RenderQueue.Transparent - 100;
        }
    }

    static string[] FbxFiles() => Directory.GetFiles("Assets/Art/Models", "*.fbx", SearchOption.AllDirectories).Select(p => p.Replace('\\', '/')).ToArray();

    static void Models()
    {
        AssetDatabase.StartAssetEditing();
        try
        {
            foreach (var p in FbxFiles())
            {
                var i = (ModelImporter)AssetImporter.GetAtPath(p);
                bool person = p.Contains("/Characters/");
                i.isReadable = true;
                i.importAnimation = false;
                i.importBlendShapes = false;
                i.importCameras = false;
                i.importLights = false;
                i.animationType = person ? ModelImporterAnimationType.Generic : ModelImporterAnimationType.None;
                if (person) { i.avatarSetup = ModelImporterAvatarSetup.NoAvatar; i.optimizeGameObjects = false; }
                i.importNormals = ModelImporterNormals.Import;
                i.importTangents = ModelImporterTangents.CalculateMikk;
                i.materialImportMode = ModelImporterMaterialImportMode.ImportViaMaterialDescription;
                AssetDatabase.WriteImportSettingsIfDirty(p);
            }
        }
        finally { AssetDatabase.StopAssetEditing(); }
        AssetDatabase.Refresh();
    }

    static void Dress(GameObject g, string owner)
    {
        foreach (var r in g.GetComponentsInChildren<Renderer>(true))
        {
            var ms = r.sharedMaterials;
            for (int i = 0; i < ms.Length; i++)
            {
                var n = ms[i] == null ? "" : ms[i].name.Replace("#", "");
                var m = Load<Material>(Mats + n + ".mat");
                if (m == null && owner != null) m = Load<Material>(Mats + owner.Replace("_fp", "").Replace("_eller", "") + ".mat");
                if (m == null) Log("  malzeme yok: " + n + " (" + g.name + ")");
                else ms[i] = m;
            }
            r.sharedMaterials = ms;
        }
    }

    static void Prefabs()
    {
        int count = 0;
        foreach (var p in FbxFiles())
        {
            var n = Path.GetFileNameWithoutExtension(p);
            if (fresh && !Live(n)) continue;
            var src = Load<GameObject>(p);
            if (src == null) { Log("  okunamadı: " + p); continue; }
            bool person = p.Contains("/Characters/");
            var top = new GameObject(n);
            var g = Object.Instantiate(src, top.transform, false);
            g.name = "model";
            foreach (var a in g.GetComponentsInChildren<Animator>(true)) Object.DestroyImmediate(a);
            foreach (var a in g.GetComponentsInChildren<LODGroup>(true)) Object.DestroyImmediate(a);
            Dress(g, person ? n : null);
            if (person)
            {
                var rs = g.GetComponentsInChildren<Renderer>(true).Where(r => r.name.Contains("_LOD")).OrderBy(r => r.name).ToArray();
                foreach (var r in g.GetComponentsInChildren<SkinnedMeshRenderer>(true)) { r.updateWhenOffscreen = false; r.localBounds = new Bounds(r.localBounds.center, r.localBounds.size * 1.6f); }
                if (rs.Length > 1)
                {
                    var lg = top.AddComponent<LODGroup>();
                    float[] h = rs.Length == 3 ? new[] { 0.28f, 0.11f, 0.004f } : new[] { 0.25f, 0.004f };
                    lg.SetLODs(rs.Select((r, i) => new LOD(h[i], new[] { r })).ToArray());
                    lg.RecalculateBounds();
                }
                if (count++ == 0) Log("  kemik: " + string.Join(", ", g.GetComponentsInChildren<Transform>().Take(6).Select(t => t.name + t.localPosition.ToString("F2"))) + " ölçek " + g.transform.localScale);
            }
            else if (!Flat.Contains(n))
            {
                foreach (var f in g.GetComponentsInChildren<MeshFilter>()) f.gameObject.AddComponent<MeshCollider>().sharedMesh = f.sharedMesh;
            }
            PrefabUtility.SaveAsPrefabAsset(top, (Live(n) ? LiveFabs : Fabs) + n + ".prefab");
            Object.DestroyImmediate(top);
        }
    }

    static Vector3 Vec(float[] f) => new Vector3(f[0], f[1], f[2]);

    static GameObject Place(string n, Transform parent)
    {
        var f = Load<GameObject>(Fabs + n + ".prefab");
        if (f == null) throw new Exception("Prefab yok: " + n);
        return (GameObject)PrefabUtility.InstantiatePrefab(f, parent);
    }

    static Transform Child(string n, Transform p)
    {
        var t = new GameObject(n).transform;
        t.SetParent(p, false);
        return t;
    }

    static void Scene()
    {
        var d = JsonUtility.FromJson<MapData>(File.ReadAllText("Assets/Data/map01.json"));
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        var map = new GameObject("Harita").transform;
        var info = map.gameObject.AddComponent<MapInfo>();
        info.title = d.name;
        info.region = d.state;
        info.start = d.start.Select(v => (Vector3)v).ToArray();
        info.path = d.path.Select(v => (Vector3)v).ToArray();
        info.outside = new Vector3(0, 0.1f, 6);

        var ground = Child("Zemin", map);
        foreach (var s in d.statics) Place(s, ground);
        var props = Child("Nesneler", map);
        foreach (var p in d.props)
        {
            var g = Place(p.m, props);
            g.transform.SetPositionAndRotation(Vec(p.p), Quaternion.Euler(0, p.yaw, 0));
            g.transform.localScale = Vector3.one * p.s;
            if (p.m == "safedoor") g.AddComponent<SafeDoor>();
            if (p.m == "fuelbarrel") g.AddComponent<FuelBarrel>();
            if (p.m == "generator") g.AddComponent<Generator>();
            if (p.m == "cage") { info.lift = g.transform; info.cage = g.transform.position; }
        }

        var lamps = Child("Isiklar", map);
        var ls = new List<Light>();
        foreach (var l in d.lights)
        {
            var q = Child(l.src, l.src == "cage" ? info.lift : lamps).gameObject.AddComponent<Light>();
            ColorUtility.TryParseHtmlString("#" + l.c, out var c);
            Vector3 f = Vec(l.f);
            q.color = c;
            q.range = l.r;
            q.type = l.k == "spot" ? LightType.Spot : LightType.Point;
            q.intensity = l.i * (l.k == "spot" ? 2.2f : 1.2f);
            q.transform.position = Vec(l.p) + Vector3.down * 0.08f;
            if (l.k == "spot")
            {
                q.spotAngle = 118;
                q.innerSpotAngle = 40;
                q.transform.rotation = Quaternion.LookRotation(l.src == "floodlight" ? f + Vector3.down * 0.42f : f * 0.35f + Vector3.down);
            }
            ls.Add(q);
        }
        info.lamps = ls.ToArray();
        info.lampKinds = d.lights.Select(l => l.k).ToArray();

        var items = Child("Esyalar", map);
        foreach (var i in d.items)
        {
            var g = Place(i.k == "ammo" ? "ammobox" : i.k, items);
            g.transform.SetPositionAndRotation(Vec(i.p) + Vector3.up * (i.k == "shotgun" || i.k == "rifle" ? 0.03f : 0), Quaternion.Euler(0, i.yaw, i.k == "shotgun" || i.k == "rifle" ? 90 : 0));
            g.AddComponent<Pickup>().kind = i.k;
        }

        var batches = new List<MapInfo.Batch>();
        foreach (var i in d.instances)
        {
            var f = Load<GameObject>(Fabs + i.m + ".prefab");
            var r = f.GetComponentInChildren<MeshRenderer>();
            var fix = f.transform.worldToLocalMatrix * r.transform.localToWorldMatrix;
            var places = new List<Matrix4x4>();
            for (int k = 0; k < i.d.Length; k += 5)
            {
                var at = new Vector3(i.d[k], i.d[k + 1], i.d[k + 2]);
                places.Add(Matrix4x4.TRS(at, Quaternion.Euler(0, i.d[k + 3], 0), Vector3.one * i.d[k + 4]) * fix);
                if (i.m == "deadtree" || i.m == "rock_a")
                {
                    var c = Child(i.m, props).gameObject;
                    c.transform.position = at;
                    var cc = c.AddComponent<CapsuleCollider>();
                    cc.radius = i.m == "rock_a" ? 0.75f * i.d[k + 4] : 0.24f;
                    cc.height = i.m == "rock_a" ? 1.4f : 5;
                    cc.center = Vector3.up * (i.m == "rock_a" ? 0.2f : 2.4f);
                }
            }
            bool tree = i.m.StartsWith("pine") || i.m == "deadtree";
            batches.Add(new MapInfo.Batch { mesh = r.GetComponent<MeshFilter>().sharedMesh, materials = r.sharedMaterials, places = places.ToArray(), distance = tree ? 95 : i.m.StartsWith("grass") ? 42 : 55, shadows = tree });
        }
        info.batches = batches.ToArray();

        var sun = new GameObject("Ay").AddComponent<Light>();
        sun.type = LightType.Directional;
        sun.color = new Color(0.52f, 0.66f, 1);
        sun.intensity = 0.32f;
        sun.shadows = LightShadows.Soft;
        sun.transform.rotation = Quaternion.Euler(42, 152, 0);
        RenderSettings.sun = sun;
        RenderSettings.skybox = null;
        RenderSettings.fog = false;
        RenderSettings.ambientMode = AmbientMode.Trilight;
        RenderSettings.ambientSkyColor = new Color(0.075f, 0.095f, 0.135f);
        RenderSettings.ambientEquatorColor = new Color(0.055f, 0.062f, 0.078f);
        RenderSettings.ambientGroundColor = new Color(0.030f, 0.028f, 0.026f);
        RenderSettings.reflectionIntensity = 0.8f;

        foreach (var p in new[] { new Vector3(0, 2.6f, 6), new Vector3(0, 2.6f, 42), new Vector3(0, 2.6f, 80), new Vector3(0, 2.6f, 116), new Vector3(60, 8, 214) })
        {
            var r = new GameObject("Yansima").AddComponent<ReflectionProbe>();
            r.transform.SetParent(map, false);
            r.transform.position = p;
            r.mode = ReflectionProbeMode.Realtime;
            r.refreshMode = ReflectionProbeRefreshMode.OnAwake;
            r.timeSlicingMode = ReflectionProbeTimeSlicingMode.AllFacesAtOnce;
            r.resolution = 128;
            r.hdr = true;
            r.farClipPlane = 60;
            r.size = p.x > 1 ? new Vector3(70, 24, 60) : new Vector3(44, 14, 40);
            r.blendDistance = 4;
            r.clearFlags = ReflectionProbeClearFlags.SolidColor;
            r.backgroundColor = new Color(0.03f, 0.04f, 0.06f);
        }

        AssetDatabase.DeleteAsset(Cfg + "Post.asset");
        var post = ScriptableObject.CreateInstance<VolumeProfile>();
        AssetDatabase.CreateAsset(post, Cfg + "Post.asset");
        Add<Bloom>(post, b => { b.threshold.Override(0.95f); b.intensity.Override(0.65f); b.scatter.Override(0.72f); });
        Add<Tonemapping>(post, b => b.mode.Override(TonemappingMode.ACES));
        Add<ColorAdjustments>(post, b => { b.postExposure.Override(0.55f); b.contrast.Override(8); b.saturation.Override(-14); });
        Add<Vignette>(post, b => { b.intensity.Override(0.3f); b.smoothness.Override(0.45f); });
        Add<FilmGrain>(post, b => { b.type.Override(FilmGrainLookup.Medium1); b.intensity.Override(0.28f); });
        Add<ChromaticAberration>(post, b => b.intensity.Override(0.06f));
        foreach (var t in TypeCache.GetTypesDerivedFrom<VolumeComponent>().Where(t => !t.IsAbstract && (t.Name.StartsWith("ScreenSpaceReflection") || t.Name.StartsWith("ScreenSpaceAmbientOcclusion"))))
        {
            var c = post.Add(t, true);
            foreach (var f in t.GetFields())
            {
                var v = f.GetValue(c);
                Log("  " + t.Name + "." + f.Name + " : " + v);
                if (v is VolumeParameter<bool> b && (f.Name.ToLower().Contains("enable") || f.Name == "active")) b.Override(true);
                else if (v != null && v.GetType().BaseType != null && f.Name.ToLower() == "mode")
                {
                    var val = v.GetType().GetProperty("value");
                    if (val != null && val.PropertyType.IsEnum) { var e = Enum.GetValues(val.PropertyType); val.SetValue(v, e.GetValue(Mathf.Min(1, e.Length - 1))); Log("    -> " + val.GetValue(v)); }
                }
            }
            c.name = t.Name;
            AssetDatabase.AddObjectToAsset(c, post);
        }
        EditorUtility.SetDirty(post);
        var vol = new GameObject("Kamera Efektleri").AddComponent<Volume>();
        vol.isGlobal = true;
        vol.sharedProfile = post;

        var game = new GameObject("Oyun");
        var bank = game.AddComponent<Bank>();
        bank.prefabs = People.Concat(People.Take(4).Select(n => n + "_fp")).Concat(new[] { "pistol", "shotgun", "rifle", "dynamite" }).Select(n => Load<GameObject>(Fabs + n + ".prefab")).ToArray();
        bank.materials = AssetDatabase.FindAssets("fx_ t:Material", new[] { "Assets/Art/Materials" }).Select(g => Load<Material>(AssetDatabase.GUIDToAssetPath(g))).ToArray();
        bank.font = Load<Font>("Assets/Art/Font/Poppins-Medium.ttf");
        game.AddComponent<Game>();
        Log("  nesne " + d.props.Length + ", ışık " + ls.Count + ", eşya " + d.items.Length + ", kopya " + batches.Sum(b => b.places.Length) + ", ses " + AssetDatabase.FindAssets("t:AudioClip", new[] { "Assets/Resources/Ses" }).Length);
        EditorSceneManager.SaveScene(scene, ScenePath);
        EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
    }

    static void Add<T>(VolumeProfile p, Action<T> f) where T : VolumeComponent
    {
        var c = p.Add<T>();
        c.name = typeof(T).Name;
        f(c);
        AssetDatabase.AddObjectToAsset(c, p);
    }
}
