using System.Collections.Generic;
using UnityEngine;

public class Hud : MonoBehaviour
{
    public static float TorchTime;
    struct Spot { public float x, y, size, turn, life; }
    static readonly Spot[] spots = new Spot[5];
    static int spot;
    static string subWho, subText;
    static Color subTint;
    static float subTime;
    readonly Dictionary<string, Texture2D> pics = new Dictionary<string, Texture2D>();
    readonly float[] shown = { 100, 100, 100, 100 };
    readonly float[] seen = new float[4];
    GUIStyle text, hand, title;
    Texture2D white, vignette, top, disk, lens;
    float w, gap = 12, ammoT, swapT, itemT, promptA;
    int lastAmmo, lastItems, page;
    string address;
    List<string> addresses;
    float addressT;
    GUIStyle box;
    Weapon lastGun;
    Usable last;
    const float H = 1080, Edge = 56;
    static readonly Color Bone = new Color(0.90f, 0.87f, 0.79f), InkC = new Color(0.13f, 0.12f, 0.15f), Rust = new Color(0.66f, 0.10f, 0.05f);

    public static void Subtitle(Survivor s, string line, float time = 2.4f)
    {
        subWho = Talk.Name(s);
        subText = line;
        subTint = Color.Lerp(s.Tint, Bone, 0.45f);
        subTime = time;
    }

    static readonly Vector4[] tar = new Vector4[11];
    static readonly float[] tarTurn = new float[11];

    public static void Tar()
    {
        for (int i = 0; i < tar.Length; i++)
        {
            float a = i * 2.4f + Random.Range(-0.3f, 0.3f), r = i < 2 ? 0.08f : 0.2f + 0.028f * i;
            tar[i] = new Vector4(0.5f + Mathf.Cos(a) * r * 1.25f, 0.44f + Mathf.Sin(a) * r, Random.Range(0.5f, 0.92f), Random.Range(0.2f, 1));
            tarTurn[i] = Random.Range(-16f, 16f);
        }
    }

    void Smear(float k)
    {
        for (int i = 0; i < tar.Length; i++)
        {
            float left = Mathf.Clamp01((k - (1 - tar[i].w) * 0.55f) / 0.35f), run = (1 - k) * (1 - k) * 0.55f, size = tar[i].z * H * 1.15f;
            if (left > 0) Draw("katran" + i % 3, tar[i].x * w - size / 2, (tar[i].y + run) * H - size * 0.42f, size, size * (1 + run), new Color(1, 1, 1, left), tarTurn[i]);
        }
    }

    public static void Splash(float k)
    {
        int n = k > 1.5f ? 2 : Random.value < 0.4f + k * 0.2f ? 1 : 0;
        for (int i = 0; i < n; i++)
        {
            float a = Random.Range(0, Mathf.PI * 2), d = Random.Range(0.86f, 1.06f);
            spots[spot = (spot + 1) % spots.Length] = new Spot { x = 0.5f + Mathf.Cos(a) * d * 0.52f, y = 0.5f + Mathf.Sin(a) * d * 0.52f, size = Random.Range(260, 440), turn = Random.Range(0, 360), life = 1 };
        }
    }

    void Awake()
    {
        TorchTime = subTime = 0;
        for (int i = 0; i < spots.Length; i++) spots[i].life = 0;
        white = Texture2D.whiteTexture;
        vignette = new Texture2D(128, 128, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
        top = new Texture2D(128, 128, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
        for (int y = 0; y < 128; y++)
            for (int x = 0; x < 128; x++)
            {
                float u = x / 63.5f - 1, v = y / 63.5f - 1;
                vignette.SetPixel(x, y, new Color(1, 1, 1, Mathf.SmoothStep(0, 1, Mathf.InverseLerp(0.55f, 1.35f, new Vector2(u, v).magnitude))));
                top.SetPixel(x, y, new Color(1, 1, 1, Mathf.SmoothStep(0, 1, Mathf.InverseLerp(0.75f, 1.5f, new Vector2(u, Mathf.Max(0, v)).magnitude))));
            }
        disk = new Texture2D(256, 256, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
        for (int y = 0; y < 256; y++)
            for (int x = 0; x < 256; x++) disk.SetPixel(x, y, new Color(1, 1, 1, Mathf.SmoothStep(1, 0, Mathf.InverseLerp(0.35f, 1, new Vector2(x / 127.5f - 1, y / 127.5f - 1).magnitude))));
        disk.Apply();
        vignette.Apply();
        top.Apply();
    }

    void Update()
    {
        float dt = Time.unscaledDeltaTime;
        TorchTime -= dt;
        subTime -= dt;
        ammoT -= dt;
        swapT -= dt;
        itemT -= dt;
        for (int i = 0; i < spots.Length; i++) spots[i].life -= Time.deltaTime / 1.7f;
        foreach (var s in Survivor.All)
        {
            float now = s.life == Life.Down ? s.down / 3 : s.Total;
            if (now < shown[s.id] - 0.5f) seen[s.id] = 5;
            shown[s.id] = Mathf.MoveTowards(shown[s.id], now, dt * 40);
            bool matter = Director.Danger || s.life != Life.Up || s.Total < 45;
            seen[s.id] = matter ? Mathf.Max(seen[s.id], 2.5f) : seen[s.id] - dt;
        }
        var p = Game.Player;
        if (p == null || Game.State != GameState.Playing) return;
        var a = p.Active;
        int items = (p.medkit ? 1 : 0) + p.dynamite * 2;
        if (a != lastGun) { swapT = 2.6f; ammoT = 4; }
        if (a.ammo != lastAmmo || a.reloading > 0 || p.aimT > 0.1f || (!a.def.blade && a.ammo <= a.def.mag / 4)) ammoT = 3.2f;
        if (items != lastItems) itemT = 4;
        lastGun = a;
        lastAmmo = a.ammo;
        lastItems = items;
    }

    Texture2D Pic(string n)
    {
        if (!pics.TryGetValue(n, out var t)) pics[n] = t = Resources.Load<Texture2D>("Ui/" + n);
        return t;
    }

    static Color A(Color c, float a) => new Color(c.r, c.g, c.b, c.a * a);

    void Draw(string n, float x, float y, float a, float b, Color c, float turn = 0)
    {
        var t = Pic(n);
        if (t == null || c.a < 0.01f) return;
        var m = GUI.matrix;
        if (turn != 0) GUIUtility.RotateAroundPivot(turn, new Vector2(x + a / 2, y + b / 2) * (Screen.height / H));
        GUI.color = c;
        GUI.DrawTexture(new Rect(x, y, a, b), t, ScaleMode.StretchToFill, true);
        GUI.color = Color.white;
        GUI.matrix = m;
    }

    void Icon(string n, float x, float y, float a, float b, Color c)
    {
        var t = Pic(n);
        if (t == null || c.a < 0.01f) return;
        GUI.color = c;
        GUI.DrawTexture(new Rect(x, y, a, b), t, ScaleMode.ScaleToFit, true);
        GUI.color = Color.white;
    }

    void Stroke(string n, float x, float y, float a, float b, float t, Color c)
    {
        var p = Pic(n);
        t = Mathf.Clamp01(t);
        if (p == null || t <= 0.004f || c.a < 0.01f) return;
        GUI.color = c;
        GUI.DrawTextureWithTexCoords(new Rect(x, y, a * t, b), p, new Rect(0, 0, t, 1), true);
        GUI.color = Color.white;
    }

    void Styles()
    {
        if (text != null) return;
        var f = Resources.Load<Font>("Yazi/BarlowCondensed-Medium");
        var g = Resources.Load<Font>("Yazi/CaveatBrush-Regular");
        text = new GUIStyle { font = f != null ? f : Bank.Font, fontSize = 28, alignment = TextAnchor.MiddleLeft, wordWrap = false, clipping = TextClipping.Overflow };
        text.normal.textColor = Color.white;
        hand = new GUIStyle(text) { font = g != null ? g : Bank.Font };
        title = new GUIStyle(text) { font = Heavy() };
    }

    void Write(float x, float y, float a, float b, string s, GUIStyle st, int size, Color c, TextAnchor at = TextAnchor.MiddleLeft, float turn = 0, bool shade = true)
    {
        if (c.a < 0.01f || string.IsNullOrEmpty(s)) return;
        s = Lang.T(s);
        st.fontSize = size;
        st.alignment = at;
        var m = GUI.matrix;
        if (turn != 0) GUIUtility.RotateAroundPivot(turn, new Vector2(x + a / 2, y + b / 2) * (Screen.height / H));
        if (shade)
        {
            GUI.color = new Color(0, 0, 0, c.a * 0.55f);
            GUI.Label(new Rect(x + 1.5f, y + 2, a, b), s, st);
        }
        GUI.color = c;
        GUI.Label(new Rect(x, y, a, b), s, st);
        GUI.color = Color.white;
        GUI.matrix = m;
    }

    Font Heavy()
    {
        var f = Resources.Load<Font>("Yazi/BarlowCondensed-SemiBold");
        return f != null ? f : text.font;
    }

    float Width(string s, GUIStyle st, int size)
    {
        st.fontSize = size;
        return st.CalcSize(new GUIContent(Lang.T(s))).x;
    }

    void Fill(float x, float y, float a, float b, Color c)
    {
        GUI.color = c;
        GUI.DrawTexture(new Rect(x, y, a, b), white);
        GUI.color = Color.white;
    }

    void OnGUI()
    {
        Styles();
        float k = Screen.height / H;
        w = Screen.width / k;
        GUI.matrix = Matrix4x4.TRS(Vector3.zero, Quaternion.identity, new Vector3(k, k, 1));
        GUI.color = new Color(0, 0, 0, 0.62f);
        GUI.DrawTexture(new Rect(0, 0, w, H), top);
        GUI.color = Color.white;
        if (Game.State == GameState.Menu) { Menu(); return; }
        var p = Game.Player;
        if (p == null) return;
        Damage(p);
        if (Game.State == GameState.Won || Game.State == GameState.Lost) { Ending(); return; }
        if ((Game.State == GameState.Paused || Game.Overlay)) { Paused(); return; }
        if (p.Alive)
        {
            if (Talk.Open) Wheel();
            else { Cross(p); Prompts(p); }
            Gun(p);
            Map(p);
        }
        Team(p);
        Lines(p);
    }

    void Damage(Survivor p)
    {
        foreach (var q in spots)
            if (q.life > 0) Draw("splash", q.x * w - q.size / 2, q.y * H + (1 - q.life) * 26 - q.size / 2, q.size, q.size, new Color(0.2f, 0.006f, 0.006f, Mathf.SmoothStep(0, 1, q.life * 1.3f) * 0.42f), q.turn);
        float low = p.Alive ? Mathf.Clamp01((30 - p.Total) / 30) * 0.4f : 0.5f;
        if (p.life == Life.Down) low = 0.5f;
        GUI.color = new Color(0.20f, 0.008f, 0.006f, Mathf.Clamp01(low + p.hurtFlash * 0.35f));
        GUI.DrawTexture(new Rect(0, 0, w, H), vignette);
        if (p.tar > 0) Smear(p.tar);
        if (p.dust > 0)
        {
            GUI.color = new Color(0.02f, 0.02f, 0.02f, Mathf.Clamp01(p.dust * 0.8f));
            GUI.DrawTexture(new Rect(-w * 0.15f, -H * 0.15f, w * 1.3f, H * 1.3f), vignette);
            GUI.color = new Color(0.02f, 0.02f, 0.02f, Mathf.Clamp01(p.dust * 0.42f));
            GUI.DrawTexture(new Rect(0, 0, w, H), white);
        }
        GUI.color = Color.white;
        float ago = Time.time - p.lastHurt;
        if (ago > 0.9f || !p.Alive) return;
        Vector3 d = p.hurtFrom - p.Position;
        Draw("yon", w / 2 - 520, H / 2 - 520, 1040, 1040, new Color(0.42f, 0.015f, 0.01f, 0.8f * (1 - ago / 0.9f)), Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg - p.yaw + 0.01f);
    }

    void Cross(Survivor p)
    {
        float x = w / 2, y = H / 2, fov = PlayerView.Cam != null ? PlayerView.Cam.fieldOfView : 55, show = (1 - p.aimT) * (1 - p.sprint);
        if (p.Active.def.blade) { Fill(x - 1.5f, y - 1.5f, 3, 3, A(Bone, 0.55f * (1 - p.sprint))); return; }
        float real = Mathf.Tan(Handling.Spread(p.Active.def, p.Stance) * Mathf.Deg2Rad) / Mathf.Tan(fov * 0.5f * Mathf.Deg2Rad) * H * 0.5f;
        gap = Mathf.Lerp(gap, 4 + real * 0.8f, 1 - Mathf.Exp(-22 * Time.deltaTime));
        if (p.Active.def.scope && p.aimT > 0.6f) Scope(p);
        if (p.aimT > 0.8f && p.Active.def.dot) Fill(x - 1.5f, y - 1.5f, 3, 3, new Color(1, 0.22f, 0.15f, 1));
        var c = A(Bone, 0.62f * show);
        Fill(x - gap - 8, y - 0.75f, 8, 1.5f, c);
        Fill(x + gap, y - 0.75f, 8, 1.5f, c);
        Fill(x - 0.75f, y + gap, 1.5f, 8, c);
    }

    void Scope(Survivor p)
    {
        float k = p.aimT > 0.9f ? 1 : Mathf.InverseLerp(0.6f, 0.9f, p.aimT), x = w / 2, y = H / 2, r = H * 0.43f;
        if (k < 1) { Fill(0, 0, w, H, new Color(0, 0, 0, k)); return; }
        if (lens == null)
        {
            const int n = 256;
            lens = new Texture2D(n, n, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            var c = new Color32[n * n];
            for (int i = 0; i < n * n; i++)
            {
                float d = new Vector2(i % n - 127.5f, i / n - 127.5f).magnitude / 126;
                c[i] = new Color32(0, 0, 0, (byte)(255 * Mathf.Max(Mathf.SmoothStep(0, 1, Mathf.InverseLerp(0.965f, 1, d)), 0.55f * Mathf.SmoothStep(0, 1, Mathf.InverseLerp(0.72f, 1, d)))));
            }
            lens.SetPixels32(c);
            lens.Apply();
        }
        GUI.color = Color.white;
        GUI.DrawTexture(new Rect(x - r, y - r, r * 2, r * 2), lens);
        var dark = new Color(0, 0, 0, 1);
        Fill(0, 0, x - r + 1, H, dark);
        Fill(x + r - 1, 0, w - x - r + 1, H, dark);
        Fill(0, 0, w, y - r + 1, dark);
        Fill(0, y + r - 1, w, H - y - r + 1, dark);
        var line = new Color(0, 0, 0, 0.85f);
        Fill(x - r, y - 0.8f, r - 14, 1.6f, line);
        Fill(x + 14, y - 0.8f, r - 14, 1.6f, line);
        Fill(x - 0.8f, y + 14, 1.6f, r - 14, line);
        Fill(x - r, y - 2.5f, r * 0.55f, 5, line);
        Fill(x + r * 0.45f, y - 2.5f, r * 0.55f, 5, line);
        Fill(x - 2.5f, y + r * 0.45f, 5, r * 0.55f, line);
        Fill(x - 1.5f, y - 1.5f, 3, 3, new Color(0.9f, 0.1f, 0.05f, 0.9f));
        for (int i = 1; i < 4; i++) Fill(x - 7, y + i * r * 0.12f, 14, 1.4f, line);
    }

    void Gun(Survivor p)
    {
        var a = p.Active;
        float right = w - Edge - (Radar.Show ? 236 : 0), y = H - 116, on = Mathf.Clamp01(ammoT * 1.4f), swap = Mathf.Clamp01(swapT * 1.6f), items = Mathf.Max(swap, Mathf.Clamp01(itemT * 1.6f));
        if (!a.def.blade)
        {
            bool few = a.ammo <= a.def.mag / 4;
            string left = a.Infinite ? "" : a.reserve.ToString();
            float rw = left == "" ? 0 : Width(left, text, 32) + 14;
            Write(right - 300, y, 300 - rw, 72, a.ammo.ToString(), title, 74, A(few ? new Color(0.93f, 0.33f, 0.2f) : Bone, on * (a.reloading > 0 ? 0.45f : 0.95f)), TextAnchor.LowerRight);
            Write(right - rw, y - 6, rw, 72, left, text, 32, A(Bone, on * 0.55f), TextAnchor.LowerRight);
        }
        if (swap > 0)
        {
            float ly = y - 46;
            for (int i = 2; i >= 0; i--)
            {
                var o = i == 0 ? p.primary : i == 1 ? p.pistol : p.blade;
                if (o == null) continue;
                bool me = o == a;
                Write(right - 300, ly, 270, 34, o.def.title, text, me ? 30 : 25, A(Bone, swap * (me ? 1 : 0.42f)), TextAnchor.MiddleRight);
                Write(right - 22, ly, 22, 34, i == 0 ? "1" : i == 1 ? "2" : "4", text, 22, A(Bone, swap * 0.38f), TextAnchor.MiddleRight);
                ly -= 34;
            }
        }
        float ix = right - 40;
        float iy = a.def.blade || on < 0.05f ? H - 92 : H - 92, off = a.def.blade ? 0 : 230 * on;
        float keep = Mathf.Max(items, 0.3f);
        if (p.dynamite > 0) { Icon("g_dynamite", ix - off, iy, 40, 40, A(Bone, keep)); Write(ix - off - 27, iy - 22, 94, 22, Keys.Name(Act.Bomb), text, 19, A(Bone, items * 0.6f), TextAnchor.MiddleCenter); ix -= 54; }
        if (p.medkit) { Icon("g_medkit", ix - off, iy, 40, 40, A(Bone, keep)); Write(ix - off - 27, iy - 22, 94, 22, Keys.Name(Act.Heal), text, 19, A(Bone, items * 0.6f), TextAnchor.MiddleCenter); }
        if (TorchTime > 0)
        {
            float k = Mathf.Clamp01(TorchTime * 2);
            Stroke("firca2", w / 2 - 110, H - 170, 220, 12, 1, A(Bone, 0.16f * k));
            Stroke("firca2", w / 2 - 110, H - 170, 220, 12, Game.Torch, A(new Color(1, 0.93f, 0.75f), k));
        }
    }

    void Map(Survivor p)
    {
        if (!Radar.Show || Radar.Picture == null) return;
        const float S = 212;
        float x = w - Edge - S + 14, y = H - S - 34;
        GUI.color = Color.white;
        GUI.DrawTexture(new Rect(x, y, S, S), Radar.Picture, ScaleMode.StretchToFill, true);
        foreach (var s in Survivor.All)
        {
            float seen = Radar.Sight(s);
            if (s == p || !s.Alive || seen <= 0 || !Radar.Spot(p, s, out var at)) continue;
            GUI.color = s.life == Life.Down ? new Color(1, 0.25f, 0.15f, seen) : A(s.Tint, seen);
            float dx = x + S / 2 + at.x * S / 2, dy = y + S / 2 - at.y * S / 2;
            GUI.DrawTexture(new Rect(dx - 10, dy - 10, 20, 20), disk);
        }
        GUI.color = Color.white;
    }

    static Color Health(float t) => t > 0.45f ? new Color(0.80f, 0.79f, 0.70f) : t > 0.25f ? new Color(0.86f, 0.58f, 0.20f) : new Color(0.80f, 0.17f, 0.09f);

    void Team(Survivor p)
    {
        float a = Mathf.Lerp(0.62f, 1, Mathf.Clamp01(seen[p.id]));
        bool down = p.life == Life.Down;
        float x = Edge, y = H - 128, t = shown[p.id] / 100, real = down ? p.down / 300 : p.Total / 100;
        Draw("bant" + p.id, x - 6, y, 168, 40, A(Color.white, a * 0.94f), -1.6f);
        Write(x + 10, y + 1, 140, 38, p.Name, hand, 32, A(InkC, Mathf.Sqrt(a)), TextAnchor.MiddleLeft, -1.6f, false);
        Write(x + 176, y, 80, 42, p.Alive ? Mathf.CeilToInt(down ? p.down / 3 : p.Total).ToString() : "", title, 40, A(Health(down ? 0 : real), a), TextAnchor.MiddleLeft);
        Stroke("firca", x, y + 48, 262, 20, 1, new Color(0, 0, 0, 0.5f * a));
        Stroke("firca", x, y + 48, 262, 20, t, A(new Color(0.75f, 0.72f, 0.66f), a * 0.45f));
        Stroke("firca", x, y + 48, 262, 20, real, A(Health(down ? 0 : real), a * (p.temp > 0 ? 0.55f : 1)));
        if (p.temp > 0) Stroke("firca", x, y + 48, 262, 20, p.hp / 100, A(Health(real), a));
        if (p.stamina < 0.4f) Fill(x + 2, y + 73, 256 * p.stamina, 1.5f, A(Bone, 0.5f));
        x += 312;
        foreach (var s in Survivor.All)
        {
            if (s == p) continue;
            float b = Mathf.Lerp(0.48f, 1, Mathf.Clamp01(seen[s.id]));
            bool dead = !s.Alive, fell = s.life == Life.Down;
            float r = fell ? s.down / 300 : s.Total / 100;
            if (dead) b = 0.3f;
            b *= Radar.Link(s);
            if (b < 0.01f) { x += 176; continue; }
            Draw("bant" + s.id, x - 4, y + 16, 104, 27, A(Color.white, b * 0.9f), s.id % 2 == 0 ? 1.8f : -1.2f);
            Write(x + 6, y + 16, 90, 27, Talk.Name(s), hand, 23, A(InkC, Mathf.Sqrt(b)), TextAnchor.MiddleLeft, s.id % 2 == 0 ? 1.8f : -1.2f, false);
            if (dead) Stroke("firca2", x - 8, y + 24, 112, 9, 1, A(Rust, 0.9f));
            else
            {
                Stroke("firca2", x, y + 52, 122, 11, 1, new Color(0, 0, 0, 0.5f * b));
                Stroke("firca2", x, y + 52, 122, 11, r, A(Health(fell ? 0 : r), b));
                if (fell) Write(x + 106, y + 14, 60, 30, "yerde", text, 22, A(new Color(0.93f, 0.33f, 0.2f), 0.7f + 0.3f * Mathf.Sin(Time.time * 4)), TextAnchor.MiddleLeft);
                if (fell && s.revived > 0) Stroke("firca2", x, y + 52, 122, 11, s.revived, Bone);
            }
            x += 176;
            if (dead || PlayerView.Cam == null) continue;
            Vector3 v = PlayerView.Cam.WorldToScreenPoint(s.Position + Vector3.up * (fell ? 0.9f : 2.05f));
            float clear = Radar.Sight(s);
            if (v.z < 1 || (v.z < 13 && !fell) || clear <= 0) continue;
            float q = Screen.height / H;
            Write(v.x / q - 100, (Screen.height - v.y) / q - 32, 200, 26, Talk.Name(s), text, 22, fell ? new Color(0.95f, 0.36f, 0.22f, 0.95f * clear) : A(Bone, 0.4f * clear), TextAnchor.MiddleCenter);
        }
    }

    void Lines(Survivor p)
    {
        if (subTime > 0)
        {
            float k = Mathf.Clamp01(subTime * 3), a = Width(subWho + ":  ", text, 30), b = Width(subText, text, 30), x = w / 2 - (a + b) / 2;
            Write(x, H - 236, a, 40, subWho + ":", text, 30, A(subTint, k));
            Write(x + a, H - 236, b + 10, 40, subText, text, 30, A(Bone, k));
        }
        if (Time.time < Zombie.WordsTime && Zombie.Speaker != null && !Zombie.Speaker.dead)
        {
            float k = Mathf.Clamp01((Zombie.WordsTime - Time.time) * 2) * Mathf.Clamp01((20 - Vector3.Distance(Zombie.Speaker.transform.position, p.Position)) / 6), j = Mathf.PerlinNoise(Time.time * 14, 2) * 3;
            Write(0, H - 282 + j, w, 40, Zombie.Words, hand, 34, new Color(0.78f, 0.24f, 0.16f, k * 0.95f), TextAnchor.MiddleCenter);
        }
        if (Director.MessageTime > 0) Write(Edge, 64, 900, 54, Director.Message, hand, 42, A(Bone, Mathf.Clamp01(Director.MessageTime) * Mathf.Clamp01((5 - Director.MessageTime) * 2)), TextAnchor.MiddleLeft, -0.8f);
        if (!p.Alive) Write(0, 880, w, 40, "Öldün. Diğerleri hâlâ savaşıyor.", text, 30, A(Bone, 0.8f), TextAnchor.MiddleCenter);
        if (!Game.ElevatorCalled || Game.Boarding) return;
        int t = Mathf.CeilToInt(Game.ElevatorTime);
        Write(0, 56, w - Edge, 50, t / 60 + ":" + (t % 60).ToString("00"), title, 50, A(t < 20 ? new Color(0.93f, 0.33f, 0.2f) : Bone, 0.9f), TextAnchor.MiddleRight);
        Write(0, 104, w - Edge, 28, "asansör", text, 24, A(Bone, 0.5f), TextAnchor.MiddleRight);
    }

    void Wheel()
    {
        float x = w / 2, y = H / 2;
        GUI.color = new Color(0, 0, 0, 0.72f);
        GUI.DrawTexture(new Rect(x - 460, y - 400, 920, 800), disk);
        GUI.color = Color.white;
        for (int i = 0; i < Talk.Count; i++)
        {
            float a = i * Mathf.PI * 2 / Talk.Count, tx = x + Mathf.Sin(a) * 270, ty = y - Mathf.Cos(a) * 190;
            bool on = i == Talk.Pick;
            float size = Width(Talk.Slots[i].label, title, on ? 38 : 32);
            if (on) Stroke("serit", tx - size / 2 - 18, ty - 24, size + 36, 48, 1, A(Rust, 0.95f));
            Write(tx - size / 2 - 5, ty - 24, size + 10, 48, Talk.Slots[i].label, title, on ? 38 : 32, on ? Color.white : A(Bone, 0.72f), TextAnchor.MiddleCenter);
        }
        Fill(x + Talk.Aim.x * 95 - 4, y - Talk.Aim.y * 95 - 4, 8, 8, Talk.Pick < 0 ? A(Bone, 0.6f) : Color.white);
    }

    void Ask(string key, string what, float x, float y, float k)
    {
        key = Lang.T(key);
        float a = Width(what, text, 27), b = Mathf.Max(27, Width(key, title, 25) + 14);
        x = Mathf.Clamp(x - (a + b + 13) / 2, w * 0.2f, w * 0.8f - a);
        y = Mathf.Clamp(y, H * 0.3f, H * 0.68f);
        Fill(x, y + 4, b, 29, A(Bone, 0.92f * k));
        Write(x, y + 3, b, 29, key, title, 25, new Color(0.08f, 0.08f, 0.09f, k), TextAnchor.MiddleCenter, 0, false);
        Write(x + b + 11, y, a + 10, 36, what, text, 27, A(Bone, k));
    }

    void Prompts(Survivor p)
    {
        if (p.life == Life.Down)
        {
            Write(0, 640, w, 40, p.reviver != null ? Lang.F("{0} seni kaldırıyor", Talk.Name(p.reviver)) : p.Alone ? "Yerdesin. Dayan, kalkıyorsun." : "Yerdesin. Ateş etmeye devam et.", text, 30, A(Bone, 0.9f), TextAnchor.MiddleCenter);
            if (p.revived > 0) Work(p.revived);
            return;
        }
        if (p.healing > 0) { Work(p.healing / 3.6f); return; }
        if (p.reviving > 0) { Work(p.reviving / 4); return; }
        foreach (var s in Survivor.All)
            if (s != p && s.life == Life.Down && Vector3.Distance(s.Position, p.Position) < 1.9f) { Ask(Keys.Name(Act.Use), Lang.F("{0} (basılı tut)", Talk.Name(s)), w / 2, 640, 1); return; }
        var u = Usable.Looked(p);
        promptA = u == null ? 0 : u == last ? Mathf.MoveTowards(promptA, 1, Time.unscaledDeltaTime * 4) : 0;
        last = u;
        if (PlayerView.Cam == null) return;
        float q = Screen.height / H;
        foreach (var o in Usable.All)
        {
            if (o == u || !(o is Pickup)) continue;
            float d = Vector3.Distance(o.Point, p.Eye);
            if (d > 5.5f || o.Prompt(p) == null) continue;
            Vector3 v = PlayerView.Cam.WorldToScreenPoint(o.Point + Vector3.up * 0.14f);
            if (v.z < 0.3f || !Layers.Clear(p.Eye, o.Point + Vector3.up * 0.1f)) continue;
            Fill(v.x / q - 2, (Screen.height - v.y) / q - 2, 4, 4, A(Bone, 0.6f * Mathf.Clamp01((5.5f - d) / 2)));
        }
        if (u != null)
        {
            Vector3 v = PlayerView.Cam.WorldToScreenPoint(u.Point + Vector3.up * 0.2f);
            Ask(Keys.Name(Act.Use), u.Prompt(p), v.z > 0.2f ? v.x / q : w / 2, v.z > 0.2f ? (Screen.height - v.y) / q - 46 : 640, promptA);
        }
        else if (p.medkit && p.Total < 40 && !Director.Danger) Ask(Keys.Name(Act.Heal), "yaranı sar (basılı tut)", w / 2, 660, 0.9f);
    }

    void Work(float t)
    {
        Stroke("firca", w / 2 - 150, 676, 300, 16, 1, new Color(0, 0, 0, 0.5f));
        Stroke("firca", w / 2 - 150, 676, 300, 16, t, Bone);
    }

    bool Item(float x, float y, string s, int size = 50)
    {
        float a = Width(s, title, size) + 60, b = size * 1.24f;
        var r = new Rect(x - 20, y, a, b);
        bool on = r.Contains(Event.current.mousePosition);
        if (on) Stroke("serit", x - 26, y + b * 0.08f, a + 10, b * 0.92f, 1, A(Rust, 0.95f));
        Write(x, y, a, b, s, title, size, on ? Color.white : A(Bone, 0.86f), TextAnchor.MiddleLeft, 0, !on);
        if (!GUI.Button(r, GUIContent.none, GUIStyle.none) || Keys.Quiet) return false;
        Sfx.Ui("ui_click");
        return true;
    }

    float Slide(float x, float y, string n, float v, float a, float b, string key)
    {
        const float L = 340;
        Write(x, y, 260, 40, n, text, 30, A(Bone, 0.86f));
        float t = Mathf.InverseLerp(a, b, v), lx = x + 280;
        Fill(lx, y + 19, L, 2, A(Bone, 0.25f));
        Fill(lx, y + 19, L * t, 2, A(Bone, 0.85f));
        Fill(lx + L * t - 2, y + 9, 4, 22, Bone);
        var e = Event.current;
        if ((e.type == EventType.MouseDown || e.type == EventType.MouseDrag) && new Rect(lx - 12, y - 2, L + 24, 44).Contains(e.mousePosition))
        {
            v = Mathf.Lerp(a, b, Mathf.Clamp01((e.mousePosition.x - lx) / L));
            PlayerPrefs.SetFloat(key, v);
            e.Use();
        }
        return v;
    }

    void Bindings(float x, float y)
    {
        const float row = 33;
        Vector2 at = Event.current.mousePosition;
        for (int i = 0; i < Keys.N; i++)
        {
            float ky = y + i * row;
            if (i == 8 || i == 13 || i == 20) Fill(x, ky - 1, 730, 1, A(Bone, 0.16f));
            Write(x, ky, 290, row, Keys.Titles[i], text, 27, A(Bone, 0.86f));
            for (int j = 0; j < 2; j++)
            {
                var r = new Rect(x + 300 + j * 216, ky + 2, 208, row - 4);
                bool on = r.Contains(at) && !Keys.Listening, ask = Keys.Waiting(i, j);
                int c = Keys.Code((Act)i, j);
                Fill(r.x, r.y, r.width, r.height, ask ? A(Rust, 0.95f) : A(Bone, on ? 0.24f : 0.09f));
                Write(r.x, ky, r.width, row, ask ? "tuşa bas..." : c == 0 ? j == 0 ? "yok" : "" : Keys.Label(c), title, 25, ask ? Color.white : c == 0 ? A(Rust, 1) : A(Bone, 0.95f), TextAnchor.MiddleCenter);
                if (GUI.Button(r, GUIContent.none, GUIStyle.none) && !Keys.Quiet) { Keys.Ask(i, j); Sfx.Ui("ui_click"); }
            }
        }
        float ty = y + Keys.N * row + 12;
        string[] what = { "Eğil", "Koş", "Nişan al" };
        bool[] hold = { Keys.holdCrouch, Keys.holdRun, Keys.holdAim };
        for (int i = 0; i < 3; i++)
        {
            Write(x + i * 246, ty, 230, 30, what[i], text, 25, A(Bone, 0.6f));
            if (Item(x + i * 246, ty + 26, hold[i] ? "basılı tut" : "bas, aç kapa", 27)) Keys.Flip(i);
        }
        Write(x, ty + 70, 560, 30, "Esc: vazgeç     Backspace: tuşu kaldır", text, 23, A(Bone, 0.5f));
        if (Item(x + 516, ty + 62, "Varsayılana dön", 27)) Keys.Reset();
    }

    void Page(float x, float y)
    {
        if (page == 1)
        {
            GameInput.sensitivity = Slide(x, y, "Fare hassasiyeti", GameInput.sensitivity, 0.02f, 0.3f, "sens");
            Game.Fov = Slide(x, y + 48, "Görüş açısı", Game.Fov, 45, 75, "fov");
            Game.Bob = Slide(x, y + 96, "Kamera sallantısı", Game.Bob, 0, 1, "bob");
            Game.Torch = Slide(x, y + 144, "Fener ışığı", Game.Torch, 0.05f, 1, "torch");
            AudioListener.volume = Slide(x, y + 216, "Ses", AudioListener.volume, 0, 1, "volume");
            string[] n = { "Efektler", "Zombiler", "Ortam", "Müzik" };
            for (int i = 0; i < 4; i++) Sfx.Levels[i] = Slide(x, y + 264 + i * 48, n[i], Sfx.Levels[i], 0, 1, "bus" + i);
        }
        if (page == 1)
        {
            Write(x, y + 482, 260, 40, "Dil", text, 30, A(Bone, 0.86f));
            if (Item(x + 280, y + 480, Lang.En ? "English" : "Türkçe", 32)) Lang.En = !Lang.En;
        }
        if (page == 1)
        {
            Write(x, y + 532, 260, 40, "Mini harita", text, 30, A(Bone, 0.86f));
            if (Item(x + 280, y + 530, Radar.Show ? "açık" : "kapalı", 32)) { Radar.Show = !Radar.Show; PlayerPrefs.SetInt("radar", Radar.Show ? 1 : 0); }
        }
        if (page == 2) Bindings(x, y);
    }

    void Menu()
    {
        GUI.color = new Color(0, 0, 0, 0.55f);
        GUI.DrawTexture(new Rect(-w * 0.2f, -H * 0.1f, w * 1.4f, H * 1.2f), vignette);
        GUI.color = Color.white;
        var logo = Pic("baslik");
        float lw = logo != null ? 190f * logo.width / logo.height : 700;
        Draw("baslik", 104, 92, lw, 190, Color.white);
        float y = 372;
        if (Net.On) { Lobby(y); if (!Net.On || Game.State != GameState.Menu) return; }
        else
        {
            if (Item(112, y, "Tek başına oyna", 58)) { Net.Listen(false); Game.Begin(); return; }
            if (Item(112, y + 82, "Arkadaşlarla oyna", 50)) { page = page == 3 ? 0 : 3; Keys.Drop(); Net.Listen(page == 3); }
            if (Item(112, y + 158, "Ayarlar", 44)) { page = page == 1 ? 0 : 1; Keys.Drop(); }
            if (Item(112, y + 216, "Tuşlar", 44)) { page = page == 2 ? 0 : 2; Keys.Drop(); }
            bool bots = PlayerPrefs.GetInt("bots", 1) == 1;
            if (Item(112, y + 274, bots ? "Bot arkadaşlar: açık" : "Bot arkadaşlar: kapalı", 34)) PlayerPrefs.SetInt("bots", bots ? 0 : 1);
            if (!Application.isEditor && Item(112, y + 326, "Çık", 40)) Application.Quit();
            if (page == 3) { Friends(w - 820, 300); return; }
        }
        if (page != 0) { Page(w - 790, page == 1 ? 300 : 96); return; }
        string[] job = { "eski dolandırıcı", "antrenör", "çiftçi", "öğrenci" };
        float[] tilt = { -4, 2.5f, -1.5f, 5 };
        float px = w - 4 * 236 - 60;
        for (int i = 0; i < 4; i++)
        {
            bool me = Game.Chosen == i;
            float x = px + i * 236, top0 = 632 + (i % 2) * 22 - (me ? 34 : 0), a = me ? 268 : 236, b = a * 1.2f;
            var r = new Rect(x, top0, a, b);
            bool on = r.Contains(Event.current.mousePosition);
            float l = me ? 1 : on ? 0.82f : 0.46f;
            Draw("k_" + Survivor.Models[i], x - (me ? 16 : 0), top0, a, b, new Color(l, l, l, 1), me ? tilt[i] * 0.3f : tilt[i]);
            if (Net.On)
            {
                bool full = Net.Seats[i].owner >= 0;
                Write(x, top0 + b + 2, a, 34, full ? Net.Seats[i].name : Net.Bots ? "bot" : "boş", text, 26, full ? A(Survivor.Tints[i], 0.95f) : A(Bone, 0.35f), TextAnchor.MiddleCenter);
                if (GUI.Button(r, GUIContent.none, GUIStyle.none) && !full) { Net.Choose(i); Sfx.Ui("ui_click"); }
            }
            else if (GUI.Button(r, GUIContent.none, GUIStyle.none)) { Game.Chosen = i; Sfx.Ui("ui_click"); }
        }
        if (!Net.On) Write(px + Game.Chosen * 236 - 16, 954, 268, 34, job[Game.Chosen], text, 27, A(Bone, 0.62f), TextAnchor.MiddleCenter);
    }

    void Lobby(float y)
    {
        if (page == 3) page = 0;
        if (Net.Host)
        {
            if (Item(112, y, "Oyunu başlat", 60)) { Net.StartGame(); return; }
            if (Item(112, y + 90, Net.Bots ? "Boş yerler: bot" : "Boş yerler: boş kalsın", 34)) Net.SetBots(!Net.Bots);
            Write(116, y + 160, 700, 34, "Arkadaşların bu adreslerden birini yazsın:", text, 27, A(Bone, 0.6f));
            if (addresses == null || Time.unscaledTime > addressT) { addresses = Net.Addresses(); addressT = Time.unscaledTime + 5; }
            for (int i = 0; i < Mathf.Min(5, addresses.Count); i++) Write(116, y + 196 + i * 36, 760, 36, addresses[i], text, 30, A(Bone, 0.92f));
            if (Item(112, y + 196 + Mathf.Min(5, addresses.Count) * 36 + 24, "Odayı kapat", 36)) Net.Leave();
            return;
        }
        Write(112, y, 800, 60, Net.Me < 0 ? Net.Status : "Odadasın", title, 54, Bone);
        Write(116, y + 66, 800, 40, Net.Me < 0 ? "" : "Oda sahibi başlatınca oyun açılacak. Karakterini seç.", text, 28, A(Bone, 0.62f));
        if (Item(112, y + 130, "Odadan çık", 40)) Net.Leave();
    }

    string Field(float x, float y, float wide, string v, int most)
    {
        Fill(x, y, wide, 44, A(Bone, 0.12f));
        if (box == null) box = new GUIStyle(GUI.skin.textField) { font = text.font, fontSize = 28, alignment = TextAnchor.MiddleLeft };
        box.normal.textColor = box.focused.textColor = box.hover.textColor = Bone;
        GUI.color = Color.white;
        return GUI.TextField(new Rect(x, y, wide, 44), v ?? "", most, box);
    }

    void Friends(float x, float y)
    {
        Write(x, y, 200, 44, "Adın", text, 30, A(Bone, 0.8f));
        string nick = Field(x + 220, y, 360, Net.Nick, 18);
        if (nick != Net.Nick) { Net.Nick = nick; PlayerPrefs.SetString("nick", nick); }
        if (Item(x, y + 76, "Oda kur", 50)) { Net.Open(); if (Net.Host) { Net.Listen(false); return; } }
        Write(x, y + 172, 200, 44, "Adres", text, 30, A(Bone, 0.8f));
        if (address == null) address = PlayerPrefs.GetString("adres", "");
        address = Field(x + 220, y + 172, 360, address, 60);
        if (Item(x + 610, y + 168, "Katıl", 40)) { Net.Listen(false); Net.Join(address); return; }
        if (Net.Status != "") Write(x, y + 228, 760, 40, Net.Status, text, 28, new Color(0.93f, 0.4f, 0.25f), TextAnchor.MiddleLeft);
        Write(x, y + 284, 700, 36, "Aynı ağdaki odalar", text, 28, A(Bone, 0.6f));
        if (Net.Rooms.Count == 0) Write(x, y + 322, 700, 36, "aranıyor...", text, 27, A(Bone, 0.4f));
        for (int i = 0; i < Mathf.Min(4, Net.Rooms.Count); i++)
        {
            var r = Net.Rooms[i];
            if (Item(x, y + 322 + i * 52, r.name + "  " + r.players + "/4", 36)) { Net.Listen(false); Net.Join(r.address); return; }
        }
        Write(x, y + 540, 780, 76, "Uzaktaysanız hepiniz ücretsiz Radmin VPN ya da Hamachi kurup aynı ağa girin, sonra oda sahibinin oradaki adresini yazın.", text, 24, A(Bone, 0.5f), TextAnchor.UpperLeft, 0, false);
    }

    void Paused()
    {
        Fill(0, 0, w, H, new Color(0, 0, 0, 0.72f));
        if (Item(112, 372, "Devam", 64)) { Keys.Drop(); Game.Pause(false); }
        if (Item(112, 470, "Ayarlar", 44)) { page = page == 1 ? 0 : 1; Keys.Drop(); }
        if (Item(112, 530, "Tuşlar", 44)) { page = page == 2 ? 0 : 2; Keys.Drop(); }
        if (!Net.Guest && Item(112, 590, "Baştan başla", 44)) Game.Restart();
        if (Game.Player != null && Game.Player.life == Life.Up && Item(112, 710, "Sıkıştım, beni yola çıkar", 36)) { Game.Player.Rescue(); Keys.Drop(); Game.Pause(false); return; }
        if (Net.On && Item(112, 650, "Odadan çık", 44)) { Net.Leave(); Game.Restart(); return; }
        Page(w - 790, page == 1 ? 300 : 96);
    }

    void Ending()
    {
        bool win = Game.State == GameState.Won;
        Fill(0, 0, w, H, new Color(0, 0, 0, 0.7f));
        int alive = 0;
        foreach (var s in Survivor.All) if (s.Alive) alive++;
        Write(112, 150, 1200, 110, win ? alive == 4 ? "Dördü de çıktı." : Lang.F("{0} kişi çıkabildi.", alive) : "Kimse çıkamadı.", hand, 96, win ? Bone : new Color(0.75f, 0.15f, 0.09f), TextAnchor.MiddleLeft, -1);
        int t = (int)Game.Clock;
        Write(116, 268, 900, 40, Lang.F("Harlow Creek, {0} dakika {1} saniye", t / 60, t % 60), text, 32, A(Bone, 0.6f));
        for (int i = 0; i < Survivor.All.Count; i++)
        {
            var s = Survivor.All[i];
            float x = 112 + i * 270;
            Draw("k_" + Survivor.Models[s.id], x, 360, 236, 283, s.Alive ? Color.white : new Color(0.32f, 0.32f, 0.32f), i % 2 == 0 ? -2 : 3);
            if (!s.Alive) Stroke("firca2", x + 20, 490, 200, 22, 1, A(Rust, 0.95f));
            Write(x, 660, 236, 36, Lang.F("{0} enfekte", Game.Kills[s.id]), text, 28, A(Bone, 0.75f), TextAnchor.MiddleCenter);
        }
        if (Net.Guest) Write(112, 780, 900, 50, "Oda sahibi yeniden başlatabilir", text, 32, A(Bone, 0.6f));
        else if (Item(112, 780, "Yeniden", 56)) Game.Restart();
    }
}
