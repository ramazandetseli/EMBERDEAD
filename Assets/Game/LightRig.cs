using UnityEngine;

public class LightRig : MonoBehaviour
{
    const int Max = 14;
    MapInfo map;
    float[] power, phase;
    readonly Vector4[] pos = new Vector4[Max], col = new Vector4[Max], dir = new Vector4[Max];
    readonly int[] order = new int[Max];
    static readonly int PosId = Shader.PropertyToID("_VLPos"), ColId = Shader.PropertyToID("_VLCol"), DirId = Shader.PropertyToID("_VLDir"), CountId = Shader.PropertyToID("_VLCount"), DustId = Shader.PropertyToID("_VLDust"), DustCount = Shader.PropertyToID("_VLDustCount");
    readonly Vector4[] dust = new Vector4[6];

    public void Build(MapInfo m)
    {
        map = m;
        power = new float[m.lamps.Length];
        phase = new float[m.lamps.Length];
        for (int i = 0; i < power.Length; i++) { power[i] = m.lamps[i].intensity; phase[i] = i * 7.31f; }
    }

    static bool Broken(int i) => i % 9 == 4;

    void LateUpdate()
    {
        var cam = PlayerView.Cam;
        if (cam == null || map == null) return;
        Vector3 at = cam.transform.position;
        float t = Time.time;
        int n = 0;
        var tl = PlayerView.Torch;
        if (tl != null && tl.enabled) Put(ref n, tl, 0.12f);
        int shadows = 0;
        for (int i = 0; i < map.lamps.Length; i++)
        {
            var l = map.lamps[i];
            if (l == null) continue;
            float d = Vector3.Distance(at, l.transform.position);
            float reach = i >= Mall.First ? 30 : 70;
            bool on = d < reach && (i >= Mall.First || !Mall.Inside(at));
            if (l.enabled != on) l.enabled = on;
            if (!on) continue;
            float f = 1;
            if (map.lampKinds[i] == "flash") f = Mathf.Sin(t * 9 + phase[i]) > 0 ? 1 : 0.05f;
            else if (Broken(i)) { float q = Mathf.PerlinNoise(t * 3.5f, phase[i]); f = q > 0.62f ? Mathf.PerlinNoise(t * 31, phase[i]) : 1; }
            f *= Mathf.Clamp01((reach - d) / (i >= Mall.First ? 6 : 12));
            l.intensity = power[i] * f;
            bool cast = l.type == LightType.Spot && d < 26 && shadows < 3;
            if (cast) shadows++;
            l.shadows = cast ? LightShadows.Soft : LightShadows.None;
            if (n < Max) Put(ref n, l, 1);
        }
        Shader.SetGlobalVectorArray(PosId, pos);
        Shader.SetGlobalVectorArray(ColId, col);
        Shader.SetGlobalVectorArray(DirId, dir);
        Shader.SetGlobalInt(CountId, n);
        int k = 0;
        foreach (var c in DustCloud.All)
        {
            if (k >= dust.Length) break;
            Vector3 p = c.transform.position;
            dust[k++] = new Vector4(p.x, p.y, p.z, c.radius * Mathf.Clamp01(c.life));
        }
        Shader.SetGlobalVectorArray(DustId, dust);
        Shader.SetGlobalInt(DustCount, k);
    }

    void Put(ref int n, Light l, float k)
    {
        Vector3 p = l.transform.position, f = l.transform.forward;
        Color c = l.color.linear * l.intensity * k;
        bool spot = l.type == LightType.Spot;
        pos[n] = new Vector4(p.x, p.y, p.z, l.range);
        col[n] = new Vector4(c.r, c.g, c.b, spot ? Mathf.Cos(l.spotAngle * 0.5f * Mathf.Deg2Rad) : -2);
        dir[n] = new Vector4(f.x, f.y, f.z, spot ? Mathf.Cos(l.innerSpotAngle * 0.5f * Mathf.Deg2Rad) : -1.9f);
        n++;
    }
}
