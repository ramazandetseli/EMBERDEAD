using UnityEngine;
using UnityEngine.AI;

[DefaultExecutionOrder(60)]
public class Radar : MonoBehaviour
{
    public const float Range = 34, Together = 25;
    const float Cell = 0.5f, X0 = -50, Z0 = -55;
    const int Wide = 340, Long = 640, Size = 120;
    public static bool Show = true;
    public static Texture2D Picture;
    static readonly float[] sight = new float[4], link = new float[4];
    readonly byte[] floor = new byte[Wide * Long];
    readonly bool[] been = new bool[Wide * Long];
    readonly Color32[] dots = new Color32[Size * Size];
    float draw, walk;

    public static float Sight(Survivor s) => Mathf.Clamp01(sight[s.id] / 0.4f);
    public static float Link(Survivor s) => s.isPlayer ? 1 : link[s.id];

    void Start()
    {
        Show = PlayerPrefs.GetInt("radar", 1) == 1;
        for (int i = 0; i < 4; i++) { sight[i] = 0; link[i] = 1; }
        Picture = new Texture2D(Size, Size, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
        Picture.SetPixels32(dots);
        Picture.Apply(false);
        Bake();
    }

    void OnDestroy()
    {
        if (Picture != null) Destroy(Picture);
    }

    void Bake()
    {
        var nav = NavMesh.CalculateTriangulation();
        var path = Game.Map.path;
        float total = Director.Length(path);
        for (int i = 0; i + 2 < nav.indices.Length; i += 3)
        {
            Vector3 a = nav.vertices[nav.indices[i]], b = nav.vertices[nav.indices[i + 1]], c = nav.vertices[nav.indices[i + 2]], mid = (a + b + c) / 3;
            if (mid.y - Director.Along(path, Director.Progress(new Vector3(mid.x, 0, mid.z)) * total).y > 2.4f) continue;
            Fill(a, b, c);
        }
    }

    static Vector2 At(Vector3 p) => new Vector2((p.x - X0) / Cell, (p.z - Z0) / Cell);

    void Fill(Vector3 pa, Vector3 pb, Vector3 pc)
    {
        Vector2 a = At(pa), b = At(pb), c = At(pc);
        float area = (b.x - a.x) * (c.y - a.y) - (b.y - a.y) * (c.x - a.x);
        if (Mathf.Abs(area) < 0.0001f) return;
        int x0 = Mathf.Max(0, Mathf.FloorToInt(Mathf.Min(a.x, Mathf.Min(b.x, c.x)))), x1 = Mathf.Min(Wide - 1, Mathf.CeilToInt(Mathf.Max(a.x, Mathf.Max(b.x, c.x))));
        int y0 = Mathf.Max(0, Mathf.FloorToInt(Mathf.Min(a.y, Mathf.Min(b.y, c.y)))), y1 = Mathf.Min(Long - 1, Mathf.CeilToInt(Mathf.Max(a.y, Mathf.Max(b.y, c.y))));
        for (int y = y0; y <= y1; y++)
            for (int x = x0; x <= x1; x++)
            {
                float px = x + 0.5f, py = y + 0.5f;
                float u = ((b.x - a.x) * (py - a.y) - (b.y - a.y) * (px - a.x)) / area, v = ((c.x - b.x) * (py - b.y) - (c.y - b.y) * (px - b.x)) / area, w = ((a.x - c.x) * (py - c.y) - (a.y - c.y) * (px - c.x)) / area;
                if (u >= 0 && v >= 0 && w >= 0) floor[y * Wide + x] = 1;
            }
    }

    void LateUpdate()
    {
        float dt = Time.deltaTime;
        var me = Game.Player;
        var cam = PlayerView.Cam;
        if (dt <= 0 || me == null || cam == null || Game.State != GameState.Playing) return;
        foreach (var s in Survivor.All)
        {
            if (s == me) continue;
            bool see = me.Alive && Visible(cam, s);
            sight[s.id] = see ? 0.8f : Mathf.Max(0, sight[s.id] - dt);
            bool close = !me.Alive || see || Vector3.Distance(s.Position, me.Position) < Together;
            link[s.id] = Mathf.MoveTowards(link[s.id], close ? 1 : 0, dt * (close ? 3 : 0.7f));
        }
        if (!Show || !me.Alive) return;
        if ((walk -= dt) <= 0) { walk = 0.3f; Visit(me.Position); }
        if ((draw -= dt) > 0) return;
        draw = 1 / 30f;
        Paint(me);
    }

    static bool Visible(Camera cam, Survivor s)
    {
        Vector3 at = s.Chest, v = cam.WorldToViewportPoint(at), eye = cam.transform.position;
        if (v.z < 0.2f || v.z > 70 || v.x < 0 || v.x > 1 || v.y < 0 || v.y > 1) return false;
        return Layers.Clear(eye, at) || Layers.Clear(eye, s.Eye);
    }

    void Visit(Vector3 p)
    {
        Vector2 c = At(p);
        int r = Mathf.RoundToInt(15 / Cell), cx = (int)c.x, cy = (int)c.y;
        for (int y = Mathf.Max(0, cy - r); y <= Mathf.Min(Long - 1, cy + r); y++)
            for (int x = Mathf.Max(0, cx - r); x <= Mathf.Min(Wide - 1, cx + r); x++)
                if ((x - cx) * (x - cx) + (y - cy) * (y - cy) <= r * r) been[y * Wide + x] = true;
    }

    void Paint(Survivor me)
    {
        float a = me.yaw * Mathf.Deg2Rad, sin = Mathf.Sin(a), cos = Mathf.Cos(a);
        Vector2 c = At(me.Position);
        float step = Range / Cell;
        for (int j = 0; j < Size; j++)
            for (int i = 0; i < Size; i++)
            {
                float u = (i + 0.5f) / Size * 2 - 1, v = (j + 0.5f) / Size * 2 - 1, r = Mathf.Sqrt(u * u + v * v);
                int k = j * Size + i;
                if (r > 1) { dots[k] = default; continue; }
                if (v > -0.07f && v < 0.1f && Mathf.Abs(u) < (0.1f - v) * 0.42f) { dots[k] = new Color32(255, 240, 210, 255); continue; }
                int x = Mathf.FloorToInt(c.x + (cos * u + sin * v) * step), y = Mathf.FloorToInt(c.y + (cos * v - sin * u) * step);
                bool inside = x >= 0 && y >= 0 && x < Wide && y < Long, open = inside && floor[y * Wide + x] > 0;
                byte g = !open ? (byte)14 : been[y * Wide + x] ? (byte)150 : (byte)52;
                float edge = Mathf.Clamp01((1 - r) * 9);
                dots[k] = new Color32(g, (byte)(g * 0.96f), (byte)(g * 0.88f), (byte)((open ? 205 : 150) * edge));
            }
        Picture.SetPixels32(dots);
        Picture.Apply(false);
    }

    public static bool Spot(Survivor me, Survivor s, out Vector2 at)
    {
        Vector3 d = s.Position - me.Position;
        float a = me.yaw * Mathf.Deg2Rad, sin = Mathf.Sin(a), cos = Mathf.Cos(a);
        at = new Vector2(d.x * cos - d.z * sin, d.x * sin + d.z * cos) / Range;
        return at.magnitude < 0.93f;
    }
}
