using System.Collections.Generic;
using UnityEngine;

public class Mall : MonoBehaviour
{
    static readonly float[,] Lamps =
    {
        { 10.8f, 2.9f, -145.0f, 1.6f, 7f },
        { 10.8f, 2.9f, -135.0f, 1.6f, 7f },
        { 10.8f, 2.9f, -125.0f, 1.6f, 7f },
        { 10.8f, 2.9f, -115.0f, 1.6f, 7f },
        { 10.8f, 7.1f, -145.0f, 1.6f, 7f },
        { 10.8f, 7.1f, -135.0f, 1.6f, 7f },
        { 10.8f, 7.1f, -125.0f, 1.6f, 7f },
        { 10.8f, 7.1f, -115.0f, 1.6f, 7f },
        { -10.8f, 2.9f, -145.0f, 1.6f, 7f },
        { -10.8f, 2.9f, -135.0f, 1.6f, 7f },
        { -10.8f, 2.9f, -125.0f, 1.6f, 7f },
        { -10.8f, 2.9f, -115.0f, 1.6f, 7f },
        { -10.8f, 7.1f, -145.0f, 1.6f, 7f },
        { -10.8f, 7.1f, -135.0f, 1.6f, 7f },
        { -10.8f, 7.1f, -125.0f, 1.6f, 7f },
        { -10.8f, 7.1f, -115.0f, 1.6f, 7f },
        { 18.4f, 2.4f, -148f, 2.6f, 6.5f },
        { 15.4f, 2.4f, -144.6f, 2.6f, 6.5f },
        { 18f, 2.4f, -142.4f, 2.6f, 6.5f },
        { 10f, 3.7f, -148.0f, 1.5f, 7f },
        { 10f, 8.1f, -146.0f, 1.3f, 7.5f },
        { -10f, 3.7f, -148.0f, 1.5f, 7f },
        { -10f, 8.1f, -146.0f, 1.3f, 7.5f },
        { 10f, 3.7f, -142.0f, 1.5f, 7f },
        { 10f, 8.1f, -140.0f, 1.3f, 7.5f },
        { -10f, 3.7f, -142.0f, 1.5f, 7f },
        { -10f, 8.1f, -140.0f, 1.3f, 7.5f },
        { 10f, 3.7f, -136.0f, 1.5f, 7f },
        { -10f, 3.7f, -136.0f, 1.5f, 7f },
        { 10f, 3.7f, -130.0f, 1.5f, 7f },
        { 10f, 8.1f, -128.0f, 1.3f, 7.5f },
        { -10f, 3.7f, -130.0f, 1.5f, 7f },
        { 10f, 3.7f, -124.0f, 1.5f, 7f },
        { -10f, 3.7f, -124.0f, 1.5f, 7f },
        { 10f, 3.7f, -118.0f, 1.5f, 7f },
        { 10f, 8.1f, -116.0f, 1.3f, 7.5f },
        { -10f, 3.7f, -118.0f, 1.5f, 7f },
        { -10f, 8.1f, -116.0f, 1.3f, 7.5f },
        { 10f, 3.7f, -112.0f, 1.5f, 7f },
        { 10f, 8.1f, -110.0f, 1.3f, 7.5f },
        { -10f, 3.7f, -112.0f, 1.5f, 7f },
        { 0f, 8.2f, -130f, 2.0f, 17f },
        { 0f, 8.2f, -143f, 1.8f, 16f },
        { -9.3f, 6.6f, -111f, 1.4f, 5f },
        { 10f, 7f, -108.5f, 1.5f, 7f },
        { 2f, 7f, -108.5f, 0.5f, 7f },
        { -6f, 7f, -108.5f, 1.5f, 7f },
        { 19f, 6.4f, -108.5f, 1.6f, 8f },
        { 23f, 2.8f, -108.6f, 1.6f, 6f },
        { 20f, 4.1f, -100f, 1.9f, 9f },
        { 4f, 4.1f, -100f, 0.5f, 9f },
        { -4f, 4.1f, -104f, 1.9f, 9f },
        { -12f, 4.1f, -100f, 1.9f, 9f },
        { -20f, 4.1f, -97f, 0.5f, 9f },
        { 2.9f, 2.9f, -88.0f, 2.2f, 8.5f },
        { 2.9f, 2.9f, -72.0f, 2.2f, 8.5f },
        { -2.9f, 2.9f, -64.0f, 2.2f, 8.5f },
        { 2.9f, 2.9f, -40.0f, 2.2f, 8.5f }
    };
    static readonly string[] Tint = { "ffd9a8", "cfe4ff", "cfe4ff", "cfe4ff", "cfe4ff", "ffd9a8", "cfe4ff", "cfe4ff", "ffd9a8", "cfe4ff", "ffd9a8", "cfe4ff", "ffd9a8", "cfe4ff", "cfe4ff", "cfe4ff", "ffb36a", "ffb36a", "ffb36a", "cfe4ff", "bcd4ff", "cfe4ff", "bcd4ff", "cfe4ff", "bcd4ff", "cfe4ff", "bcd4ff", "cfe4ff", "cfe4ff", "cfe4ff", "bcd4ff", "cfe4ff", "cfe4ff", "cfe4ff", "cfe4ff", "bcd4ff", "cfe4ff", "bcd4ff", "cfe4ff", "bcd4ff", "cfe4ff", "8fb0e0", "8fb0e0", "40ff90", "d8e8ff", "d8e8ff", "d8e8ff", "ffc88a", "ff5040", "e0ecff", "e0ecff", "e0ecff", "e0ecff", "e0ecff", "ff9a4a", "ff9a4a", "ff9a4a", "ff9a4a" };
    static readonly Vector3[] Way =
    {
        new Vector3(18, 0, -145), new Vector3(9, 0, -145), new Vector3(3.2f, 0, -139.6f), new Vector3(0, 0, -137.5f), new Vector3(0, 4.2f, -127), new Vector3(-9.3f, 4.2f, -125),
        new Vector3(-9.3f, 4.2f, -108.5f), new Vector3(14, 4.2f, -108.5f), new Vector3(22.6f, 0, -108.5f), new Vector3(22.6f, 0, -103), new Vector3(0, 0, -98)
    };
    static readonly Vector3[] Seats = { new Vector3(16.6f, 0.06f, -146.6f), new Vector3(14.2f, 0.06f, -146.4f), new Vector3(16.4f, 0.06f, -143.4f), new Vector3(14, 0.06f, -142.8f) };
    public static bool On { get; private set; }
    public static float Extra { get; private set; }
    public static int First = 9999;
    float call = 9, told;
    int next;

    public static bool Inside(Vector3 p) => On && p.z < -93;
    public static bool Hidden(Vector3 p) => On && p.z < -26;

    public static float Town(Vector3 at)
    {
        if (!On) return Director.Progress(at);
        float all = Director.Length(Game.Map.path);
        return (Director.Progress(at) * all - Extra) / (all - Extra);
    }

    public static void Build(MapInfo map)
    {
        On = false;
        Extra = 0;
        First = 9999;
        if (!Bank.Has("avm") || !Bank.Has("avm_sus")) return;
        On = true;
        var root = new GameObject("AVM").transform;
        root.gameObject.AddComponent<Mall>();
        Bank.Make("avm", root);
        Bank.Make("avm_sus", root);
        Cut(map);
        var old = map.path;
        var path = new List<Vector3>(Way);
        path.Add(new Vector3(0, 0, -24));
        Extra = Director.Length(path.ToArray());
        for (int i = 1; i < old.Length; i++) path.Add(old[i]);
        map.path = path.ToArray();
        map.start = (Vector3[])Seats.Clone();
        map.outside = new Vector3(0, 0.1f, -146.5f);
        Lights(root, map);
        Goods(map);
        Wrecks(map, root);
    }

    static void Cut(MapInfo map)
    {
        foreach (var c in map.GetComponentsInChildren<MeshCollider>())
        {
            var m = c.sharedMesh;
            if (m == null || !m.isReadable || c.bounds.min.z > -25 || c.bounds.max.z < -36 || c.bounds.min.x > 4 || c.bounds.max.x < -4 || c.bounds.size.x < 20) continue;
            var r = c.GetComponent<MeshRenderer>();
            var v = m.vertices;
            var into = Instantiate(m);
            bool any = false;
            for (int s = 0; s < m.subMeshCount; s++)
            {
                var t = m.GetTriangles(s);
                var keep = new List<int>(t.Length);
                for (int i = 0; i < t.Length; i += 3)
                {
                    Vector3 p = c.transform.TransformPoint((v[t[i]] + v[t[i + 1]] + v[t[i + 2]]) / 3);
                    if (Mathf.Abs(p.x) < 4.1f && p.z < -25.9f && p.z > -36.1f) { any = true; continue; }
                    keep.Add(t[i]); keep.Add(t[i + 1]); keep.Add(t[i + 2]);
                }
                into.SetTriangles(keep, s);
            }
            if (!any || r != null && r.sharedMaterials.Length == 1 && r.sharedMaterials[0].name.StartsWith("asphalt")) continue;
            c.sharedMesh = into;
            var f = c.GetComponent<MeshFilter>();
            if (f != null) f.sharedMesh = into;
        }
    }

    static void Lights(Transform root, MapInfo map)
    {
        First = map.lamps.Length;
        var all = new List<Light>(map.lamps);
        var kinds = new List<string>(map.lampKinds);
        for (int i = 0; i < Tint.Length; i++)
        {
            var l = new GameObject("lamba").AddComponent<Light>();
            l.transform.SetParent(root, false);
            l.transform.position = new Vector3(Lamps[i, 0], Lamps[i, 1], Lamps[i, 2]);
            ColorUtility.TryParseHtmlString("#" + Tint[i], out var c);
            l.type = LightType.Point;
            l.color = c;
            l.intensity = Lamps[i, 3] * 1.5f;
            l.range = Lamps[i, 4] * 1.25f;
            all.Add(l);
            kinds.Add("point");
        }
        map.lamps = all.ToArray();
        map.lampKinds = kinds.ToArray();
    }

    static Transform Find(MapInfo map, string name)
    {
        foreach (Transform g in map.transform)
            foreach (Transform t in g) if (t.name.Split(' ')[0] == name) return t;
        return null;
    }

    static Transform Copy(MapInfo map, string name, Vector3 at, float yaw, float roll = 0)
    {
        var t = Find(map, name);
        if (t == null) return null;
        var g = Instantiate(t.gameObject, t.parent, false).transform;
        g.name = name;
        g.SetPositionAndRotation(at, Quaternion.Euler(0, yaw, roll));
        return g;
    }

    static void Goods(MapInfo map)
    {
        Copy(map, "medkit", new Vector3(23, 1.12f, -135.6f), 90);
        Copy(map, "medkit", new Vector3(23, 1.12f, -134.4f), 80);
        Copy(map, "medkit", new Vector3(-15.6f, 1.09f, -135.1f), 10);
        Copy(map, "ammobox", new Vector3(-17, 1.08f, -135.1f), 5);
        Copy(map, "ammobox", new Vector3(23, 5.32f, -134), 85);
        Copy(map, "dynamite", new Vector3(23, 5.32f, -136), 0);
        Copy(map, "shotgun", new Vector3(23, 5.35f, -137.6f), 70, 90);
        Copy(map, "rifle", new Vector3(23, 5.35f, -132.4f), 110, 90);
        Copy(map, "ammobox", new Vector3(-9.6f, 1.82f, -95.2f), 20);
        Game.Rack("arbalet", -18.6f, 1.1f, -135.1f, 80, true);
        Game.Rack("civi", -13.6f, 1.12f, -128.2f, 10, true);
        Game.Rack("balta", -13.6f, 1.12f, -127.1f, 5);
        Game.Rack("pala", -18, 1.09f, -134.8f, 95);
    }

    static void Wrecks(MapInfo map, Transform root)
    {
        Copy(map, "sedan_a", new Vector3(-20.5f, 0, -103.6f), 2);
        Copy(map, "pickup_a", new Vector3(-11.4f, 0, -103.4f), -5);
        Copy(map, "sedan_b", new Vector3(5, 0, -103.8f), 184);
        Copy(map, "sedan_a", new Vector3(14, 0, -96.4f), 118);
        Copy(map, "pickup_b", new Vector3(-13.6f, 0, -96.6f), 80);
        Copy(map, "sedan_b", new Vector3(1.7f, 0, -71), 24);
        Copy(map, "policecar", new Vector3(-1.6f, 0, -52), 158);
        Blaze.Make(new Vector3(1.9f, 0.95f, -69.3f), 1.1f);
        Blaze.Make(new Vector3(15.6f, 0.95f, -95.8f), 1);
        int n = 0;
        foreach (Transform g in map.transform)
            foreach (Transform t in g)
            {
                string k = t.name.Split(' ')[0];
                if (k == "barrel" && t.position.z > -24) Blaze.Make(t.position + Vector3.up * 0.95f, 0.75f);
                else if ((k == "sedan_a" || k == "sedan_b" || k == "pickup_a") && t.position.z > 0 && n++ % 3 == 1) Blaze.Make(t.position + t.forward * 1.5f + Vector3.up, 1.15f);
            }
    }

    void Start()
    {
        for (int i = 0; i < 16; i++)
        {
            Vector3 p = Director.Along(Game.Map.path, Random.Range(4, Extra));
            Fx.Pool(p + new Vector3(Random.Range(-2.5f, 2.5f), 0.4f, Random.Range(-1.6f, 1.6f)), Random.Range(0.7f, 1.7f));
        }
    }

    void Update()
    {
        var me = Game.Player;
        if (me == null || Game.State != GameState.Playing) return;
        float dt = Time.deltaTime;
        if (!Game.LeftSafeRoom && (told += dt) > 3)
            foreach (var s in Survivor.All)
                if (Vector3.Distance(s.Position, Seats[0]) > 11 || told > 75) { Game.LeaveSafeRoom(); break; }
        if (me.Position.z > -132 && me.Position.y > 3.4f) Talk.Scene("ustkat");
        if (me.Position.z > -91 && me.Position.z < -60) Talk.Scene("tunel");
        if (!Inside(me.Position)) return;
        if ((call -= dt) > 0 || Director.Danger) return;
        call = Random.Range(38f, 65f);
        Sfx.Play(Lang.Code + "_anons_" + (char)('a' + next++ % 4), new Vector3(0, 7.5f, -130), 0.9f, 110, 1, 2);
    }
}

public class Blaze : MonoBehaviour
{
    Light glow;
    AudioSource loud;
    float size, phase;

    public static void Make(Vector3 at, float size)
    {
        var b = new GameObject("ates").AddComponent<Blaze>();
        b.transform.position = at;
        b.size = size;
        b.phase = at.x * 3.1f + at.z;
        b.glow = b.gameObject.AddComponent<Light>();
        b.glow.type = LightType.Point;
        b.glow.color = new Color(1, 0.5f, 0.18f);
        b.glow.range = 11 * size;
        b.glow.intensity = 0;
    }

    void Update()
    {
        if (PlayerView.Cam == null) return;
        float d = Vector3.Distance(PlayerView.Cam.transform.position, transform.position);
        bool near = d < 55;
        if (glow.enabled != near) glow.enabled = near;
        if (near && loud == null && d < 24) loud = Sfx.Loop("loop_ates", transform.position, 0.75f, 20);
        else if (loud != null && d > 30) { Sfx.End(loud); loud = null; }
        if (!near) return;
        glow.intensity = size * (4.6f + 2.6f * Mathf.PerlinNoise(Time.time * 7, phase) + 0.9f * Mathf.PerlinNoise(Time.time * 23, phase));
        if (Random.value < Time.deltaTime * (d < 25 ? 17 : 7)) Fx.Flame(transform.position + Random.insideUnitSphere * 0.25f * size, 1, 1.9f * size);
        if (Game.State != GameState.Playing) return;
        if (!Net.Guest) foreach (var z in Zombie.All) if (!z.dead && (z.transform.position + Vector3.up * 0.9f - transform.position).sqrMagnitude < 0.5f * size) z.Ignite(1.5f);
    }
}
