using System.Collections.Generic;
using UnityEngine;

[DefaultExecutionOrder(-100)]
public class Bank : MonoBehaviour
{
    public GameObject[] prefabs;
    public Material[] materials;
    public Font font;
    static Bank I;
    readonly Dictionary<string, GameObject> made = new Dictionary<string, GameObject>();
    static readonly Dictionary<string, AudioClip[]> sounds = new Dictionary<string, AudioClip[]>();
    static byte[] puddles;
    readonly Dictionary<string, Material> mats = new Dictionary<string, Material>();

    void Awake()
    {
        I = this;
        foreach (var p in Resources.LoadAll<GameObject>("Fab")) made[p.name] = p;
        foreach (var p in prefabs) if (p != null) made[p.name] = p;
        Load();
        foreach (var m in Resources.LoadAll<Material>("Mat")) mats[m.name] = Clear(m);
        foreach (var m in materials) if (m != null) mats[m.name] = Clear(m);
    }

    static Material Clear(Material from)
    {
        bool blood = from.name == "fx_splat" || from.name == "fx_pool" || from.name == "fx_akan";
        if (!blood && from.name != "fx_hole" && from.name != "fx_scorch" && from.name != "yara") return from;
        var m = new Material(from);
        m.name = from.name;
        m.SetFloat("_BlendModePreserveSpecular", 0);
        m.DisableKeyword("_ALPHAPREMULTIPLY_ON");
        m.SetFloat("_SrcBlend", 5);
        m.SetFloat("_DstBlend", 10);
        m.SetFloat("_ZWrite", 0);
        m.renderQueue = from.name == "yara" ? 2480 : 2490;
        foreach (var pass in new[] { "DepthOnly", "DepthNormals", "DepthNormalsOnly", "ShadowCaster", "MotionVectors" }) m.SetShaderPassEnabled(pass, false);
        if (blood) m.SetColor("_BaseColor", from.name == "fx_pool" ? new Color(2.1f, 1.2f, 1.2f, 1) : new Color(1.8f, 1.2f, 1.2f, 1));
        if (from.name == "yara") m.SetFloat("_Smoothness", 0.62f);
        return m;
    }

    static void Load()
    {
        if (sounds.Count > 0) return;
        var groups = new Dictionary<string, List<AudioClip>>();
        foreach (var c in Resources.LoadAll<AudioClip>("Ses"))
        {
            string n = c.name;
            int k = n.LastIndexOf('_');
            if (k > 0 && int.TryParse(n.Substring(k + 1), out _)) n = n.Substring(0, k);
            if (!groups.TryGetValue(n, out var l)) groups[n] = l = new List<AudioClip>();
            l.Add(c);
        }
        foreach (var g in groups) sounds[g.Key] = g.Value.ToArray();
        var t = Resources.Load<TextAsset>("puddle");
        puddles = t != null ? t.bytes : null;
    }

    public static float Puddle(Vector2 uv)
    {
        if (puddles == null) return 0;
        int x = (int)(Mathf.Repeat(uv.x, 1) * 127.9f), y = (int)(Mathf.Repeat(uv.y, 1) * 127.9f);
        return puddles[y * 128 + x] / 255f;
    }

    public static Font Font => I.font;
    public static AudioClip[] Set(string n) => sounds.TryGetValue(n, out var c) ? c : null;
    public static Material Mat(string n) => I.mats.TryGetValue(n, out var m) ? m : null;

    public static bool Has(string n) => I.made.ContainsKey(n);

    public static GameObject Make(string n, Transform parent)
    {
        if (!I.made.TryGetValue(n, out var p))
        {
            Debug.LogError("Model bulunamadı: " + n);
            return new GameObject(n);
        }
        var g = Instantiate(p, parent, false);
        g.name = n;
        return g;
    }
}
