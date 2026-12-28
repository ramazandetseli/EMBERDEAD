using System.Collections.Generic;
using UnityEngine;

[DefaultExecutionOrder(-100)]
public class Bank : MonoBehaviour
{
    public GameObject[] prefabs;
    public AudioClip[] clips;
    public Material[] materials;
    public Font font;
    static Bank I;
    readonly Dictionary<string, GameObject> made = new Dictionary<string, GameObject>();
    readonly Dictionary<string, AudioClip> sounds = new Dictionary<string, AudioClip>();
    readonly Dictionary<string, Material> mats = new Dictionary<string, Material>();

    void Awake()
    {
        I = this;
        foreach (var p in prefabs) if (p != null) made[p.name] = p;
        foreach (var c in clips) if (c != null) sounds[c.name] = c;
        foreach (var m in materials) if (m != null) mats[m.name] = m;
    }

    public static Font Font => I.font;
    public static AudioClip Clip(string n) => I.sounds.TryGetValue(n, out var c) ? c : null;
    public static Material Mat(string n) => I.mats.TryGetValue(n, out var m) ? m : null;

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
