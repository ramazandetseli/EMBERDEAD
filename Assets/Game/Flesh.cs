using System.Collections.Generic;
using UnityEngine;

public class Flesh
{
    public class Piece
    {
        public Mesh mesh;
        public Material[] skin;
        public Vector3 cut, middle, size;
        public Quaternion turn;
        public float radius;
    }

    public class Skin
    {
        public Mesh mesh;
        public Matrix4x4 fix;
        public Vector3[] v, n;
        public Vector4[] t;
        public Vector2[] uv;
        public BoneWeight[] w;
        public int[][] tris;
        public int[] owner, map;
        public Vector3[][] mid;
        public readonly Dictionary<int, bool[][]> beyond = new Dictionary<int, bool[][]>();
    }

    static readonly Dictionary<string, Flesh> known = new Dictionary<string, Flesh>();
    static readonly int[] Parent = { -1, 0, 1, 2, 3, 4, 3, 6, 7, 8, 3, 10, 11, 12, 0, 14, 15, 16, 0, 18, 19, 20 };
    public Skin[] skins;
    readonly Dictionary<int, Piece> pieces = new Dictionary<int, Piece>();
    readonly Vector3[] bind = new Vector3[Rig.N];

    public static Flesh Of(string model, Rig rig, GameObject g)
    {
        if (known.TryGetValue(model, out var f) && (f == null || f.skins[0].mesh != null)) return f;
        f = null;
        var rs = Bodies(g);
        if (rs.Count > 0 && rs.TrueForAll(r => r.sharedMesh != null && r.sharedMesh.isReadable)) f = new Flesh(rig, rs);
        known[model] = f;
        return f;
    }

    public static List<SkinnedMeshRenderer> Bodies(GameObject g)
    {
        var rs = new List<SkinnedMeshRenderer>(g.GetComponentsInChildren<SkinnedMeshRenderer>(true));
        rs.Sort((a, b) => string.CompareOrdinal(a.name, b.name));
        return rs;
    }

    Flesh(Rig rig, List<SkinnedMeshRenderer> rs)
    {
        for (int i = 0; i < Rig.N; i++) bind[i] = rig.Bind((B)i);
        skins = new Skin[rs.Count];
        for (int k = 0; k < rs.Count; k++) skins[k] = Read(rig.root, rs[k]);
    }

    static Skin Read(Transform root, SkinnedMeshRenderer r)
    {
        var m = r.sharedMesh;
        var s = new Skin { mesh = m, v = m.vertices, n = m.normals, t = m.tangents, uv = m.uv, w = m.boneWeights };
        var bones = r.bones;
        s.map = new int[bones.Length];
        for (int i = 0; i < bones.Length; i++) s.map[i] = bones[i] != null && System.Enum.TryParse(bones[i].name, out B b) ? (int)b : -1;
        int any = System.Array.FindIndex(s.map, q => q == 0);
        s.fix = root.worldToLocalMatrix * bones[any].localToWorldMatrix * m.bindposes[any];
        s.owner = new int[s.v.Length];
        for (int i = 0; i < s.v.Length; i++)
        {
            s.v[i] = s.fix.MultiplyPoint3x4(s.v[i]);
            s.n[i] = s.fix.MultiplyVector(s.n[i]).normalized;
            Vector3 q = s.fix.MultiplyVector(s.t[i]).normalized;
            s.t[i] = new Vector4(q.x, q.y, q.z, s.t[i].w);
            s.owner[i] = s.map[s.w[i].boneIndex0];
        }
        s.tris = new int[m.subMeshCount][];
        s.mid = new Vector3[m.subMeshCount][];
        for (int k = 0; k < s.tris.Length; k++)
        {
            var t = s.tris[k] = m.GetTriangles(k);
            var c = s.mid[k] = new Vector3[t.Length / 3];
            for (int i = 0; i < c.Length; i++) c[i] = (s.v[t[i * 3]] + s.v[t[i * 3 + 1]] + s.v[t[i * 3 + 2]]) / 3;
        }
        return s;
    }

    static bool Under(int b, int top)
    {
        while (b > top) b = Parent[b];
        return b == top;
    }

    static float Share(Skin s, int i, int top)
    {
        var w = s.w[i];
        return (Under(s.map[w.boneIndex0], top) ? w.weight0 : 0) + (Under(s.map[w.boneIndex1], top) ? w.weight1 : 0) + (Under(s.map[w.boneIndex2], top) ? w.weight2 : 0) + (Under(s.map[w.boneIndex3], top) ? w.weight3 : 0);
    }

    static int Key(B b, float t) => (int)b * 100 + Mathf.RoundToInt(t * 99);
    Vector3 Axis(B b) => bind[(int)b + 1] - bind[(int)b];
    Vector3 Spot(B b, float t) => bind[(int)b] + Axis(b) * t;

    bool[][] Beyond(Skin s, B b, float t)
    {
        int key = Key(b, t);
        if (s.beyond.TryGetValue(key, out var r)) return r;
        var far = new bool[s.v.Length];
        for (int i = 0; i < far.Length; i++) far[i] = Share(s, i, (int)b) > 0.5f;
        Vector3 at = Spot(b, t), along = Axis(b).normalized;
        r = new bool[s.tris.Length][];
        for (int k = 0; k < r.Length; k++)
        {
            var q = s.tris[k];
            r[k] = new bool[q.Length / 3];
            for (int i = 0; i < r[k].Length; i++)
            {
                int n = (far[q[i * 3]] ? 1 : 0) + (far[q[i * 3 + 1]] ? 1 : 0) + (far[q[i * 3 + 2]] ? 1 : 0);
                r[k][i] = n > 1 && Vector3.Dot(s.mid[k][i] - at, along) > 0;
            }
        }
        s.beyond[key] = r;
        return r;
    }

    public Piece Cut(B b, float t, Material[] mats)
    {
        int key = Key(b, t);
        if (pieces.TryGetValue(key, out var p) && p.mesh != null) return p;
        var s = skins[0];
        var on = Beyond(s, b, t);
        var turn = Quaternion.FromToRotation(Axis(b), Vector3.up);
        Vector3 at = Spot(b, t);
        var side = new byte[s.v.Length];
        for (int i = 0; i < on[0].Length; i++) for (int j = 0; j < 3; j++) side[s.tris[0][i * 3 + j]] |= (byte)(on[0][i] ? 1 : 2);
        Vector3 rim = Vector3.zero;
        int n = 0;
        for (int i = 0; i < side.Length; i++) if (side[i] == 3 && (s.v[i] - at).sqrMagnitude < 0.05f) { rim += turn * (s.v[i] - at); n++; }
        rim = n > 0 ? rim / n : Vector3.zero;
        float r = 0;
        for (int i = 0; i < side.Length; i++) if (side[i] == 3 && (s.v[i] - at).sqrMagnitude < 0.05f) { Vector3 d = turn * (s.v[i] - at) - rim; d.y = 0; r += d.magnitude; }
        p = new Piece { turn = turn, cut = at + Quaternion.Inverse(turn) * rim, radius = n > 0 ? Mathf.Clamp(r / n * 1.04f, 0.03f, 0.13f) : 0.05f };

        var map = new int[s.v.Length];
        var v = new List<Vector3>();
        var nn = new List<Vector3>();
        var tt = new List<Vector4>();
        var uv = new List<Vector2>();
        var subs = new List<List<int>>();
        var skin = new List<Material>();
        for (int k = 0; k < on.Length; k++)
        {
            var list = new List<int>();
            for (int i = 0; i < on[k].Length; i++)
            {
                if (!on[k][i]) continue;
                for (int j = 0; j < 3; j++)
                {
                    int q = s.tris[k][i * 3 + j];
                    if (map[q] == 0)
                    {
                        v.Add(turn * (s.v[q] - p.cut));
                        nn.Add(turn * s.n[q]);
                        Vector3 a = turn * s.t[q];
                        tt.Add(new Vector4(a.x, a.y, a.z, s.t[q].w));
                        uv.Add(s.uv[q]);
                        map[q] = v.Count;
                    }
                    list.Add(map[q] - 1);
                }
            }
            if (list.Count == 0) continue;
            subs.Add(list);
            skin.Add(mats[Mathf.Min(k, mats.Length - 1)]);
        }
        var m = new Mesh { name = "uzuv" };
        m.SetVertices(v);
        m.SetNormals(nn);
        m.SetTangents(tt);
        m.SetUVs(0, uv);
        m.subMeshCount = subs.Count;
        for (int k = 0; k < subs.Count; k++) m.SetTriangles(subs[k], k);
        m.RecalculateBounds();
        m.UploadMeshData(false);
        p.mesh = m;
        p.skin = skin.ToArray();
        p.middle = m.bounds.center;
        p.size = m.bounds.size;
        pieces[key] = p;
        return p;
    }

    public void Strip(int lod, Mesh into, List<KeyValuePair<B, float>> cuts)
    {
        var s = skins[lod];
        for (int k = 0; k < s.tris.Length; k++)
        {
            var list = new List<int>(s.tris[k].Length);
            for (int i = 0; i < s.tris[k].Length / 3; i++)
            {
                bool gone = false;
                foreach (var c in cuts) gone |= Beyond(s, c.Key, c.Value)[k][i];
                if (gone) continue;
                list.Add(s.tris[k][i * 3]);
                list.Add(s.tris[k][i * 3 + 1]);
                list.Add(s.tris[k][i * 3 + 2]);
            }
            into.SetTriangles(list, k, false);
        }
    }

    public bool Lost(int i, B b, float t) => Beyond(skins[0], b, t)[0][i];

    public bool Touch(Rig rig, Vector3 from, Vector3 dir, out Vector3 at, out int vertex)
    {
        var s = skins[skins.Length - 1];
        float best = 1e9f;
        vertex = -1;
        at = default;
        for (int i = 0; i < s.v.Length; i++)
        {
            int b = s.owner[i];
            if (b < 0 || rig.Gone((B)b)) continue;
            Vector3 p = rig.pos[b] + rig.acc[b] * (s.v[i] - bind[b]), d = p - from;
            float deep = Vector3.Dot(d, dir);
            if (deep < 0) continue;
            float off = (d - dir * deep).magnitude;
            if (off > 0.16f) continue;
            float score = off * 3.4f + deep;
            if (score >= best) continue;
            best = score;
            vertex = i;
            at = p;
        }
        return vertex >= 0;
    }
}

public class Wounds
{
    readonly Flesh flesh;
    readonly Transform root;
    readonly SkinnedMeshRenderer body;
    readonly List<Vector3> v = new List<Vector3>(), n = new List<Vector3>();
    readonly List<Vector4> t = new List<Vector4>();
    readonly List<Vector2> uv = new List<Vector2>();
    readonly List<BoneWeight> w = new List<BoneWeight>();
    readonly List<int> tris = new List<int>(), from = new List<int>();
    Mesh mesh;
    int count, frame, today;

    public Wounds(Flesh flesh, Transform root, SkinnedMeshRenderer body)
    {
        this.flesh = flesh;
        this.root = root;
        this.body = body;
    }

    public void Add(int vertex, float half, int cell, float spin)
    {
        if (Time.frameCount != frame) { frame = Time.frameCount; today = 0; }
        if (count >= 12 || ++today > 4) return;
        var low = flesh.skins[flesh.skins.Length - 1];
        var s = flesh.skins[0];
        Vector3 c = low.v[vertex], up = low.n[vertex], y = Vector3.ProjectOnPlane(Mathf.Abs(up.y) > 0.9f ? Vector3.forward : Vector3.up, up).normalized;
        y = Quaternion.AngleAxis(spin, up) * y;
        Vector3 x = Vector3.Cross(up, y);
        float far = half * 1.35f;
        far *= far;
        var inv = s.fix.inverse;
        var map = new Dictionary<int, int>();
        int had = tris.Count;
        for (int i = 0; i < s.mid[0].Length; i++)
        {
            if ((s.mid[0][i] - c).sqrMagnitude > far) continue;
            int a = s.tris[0][i * 3];
            if (Vector3.Dot(s.n[a], up) < 0.15f) continue;
            for (int j = 0; j < 3; j++)
            {
                int q = s.tris[0][i * 3 + j];
                if (!map.TryGetValue(q, out int k))
                {
                    k = map[q] = v.Count;
                    Vector3 d = s.v[q] - c;
                    v.Add(inv.MultiplyPoint3x4(s.v[q] + s.n[q] * (0.0022f + count * 0.00012f)));
                    n.Add(inv.MultiplyVector(s.n[q]).normalized);
                    Vector3 g = inv.MultiplyVector(x).normalized;
                    t.Add(new Vector4(g.x, g.y, g.z, -1));
                    uv.Add(new Vector2(Fit(Vector3.Dot(d, x) / half) + cell % 2 * 0.5f, Fit(Vector3.Dot(d, y) / half) + (cell < 2 ? 0.5f : 0)));
                    w.Add(s.w[q]);
                }
                tris.Add(k);
            }
            from.Add(i);
        }
        if (tris.Count == had) return;
        count++;
        Build();
    }

    static float Fit(float k) => Mathf.Clamp(0.25f + k * 0.25f, 0.002f, 0.498f);

    public void Trim(System.Func<int, bool> gone)
    {
        if (mesh == null) return;
        for (int i = from.Count - 1; i >= 0; i--)
        {
            if (!gone(from[i])) continue;
            from.RemoveAt(i);
            tris.RemoveRange(i * 3, 3);
        }
        Build();
    }

    void Build()
    {
        if (mesh == null)
        {
            var g = new GameObject("yaralar") { layer = body.gameObject.layer };
            g.transform.SetParent(body.transform.parent, false);
            g.transform.SetPositionAndRotation(body.transform.position, body.transform.rotation);
            g.transform.localScale = body.transform.localScale;
            var r = g.AddComponent<SkinnedMeshRenderer>();
            mesh = new Mesh { name = "yaralar" };
            r.bones = body.bones;
            r.rootBone = body.rootBone;
            r.sharedMaterial = Bank.Mat("yara");
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            r.localBounds = body.localBounds;
            r.sharedMesh = mesh;
            var lg = root.GetComponentInParent<LODGroup>();
            if (lg == null) lg = root.GetComponentInChildren<LODGroup>();
            if (lg != null)
            {
                var l = lg.GetLODs();
                l[0].renderers = new Renderer[] { body, r };
                lg.SetLODs(l);
            }
        }
        mesh.Clear();
        mesh.SetVertices(v);
        mesh.SetNormals(n);
        mesh.SetTangents(t);
        mesh.SetUVs(0, uv);
        mesh.boneWeights = w.ToArray();
        mesh.bindposes = flesh.skins[0].mesh.bindposes;
        mesh.SetTriangles(tris, 0);
    }

    public void Free()
    {
        if (mesh != null) Object.Destroy(mesh);
    }
}
