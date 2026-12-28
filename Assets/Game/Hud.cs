using UnityEngine;

public class Hud : MonoBehaviour
{
    static float mark, markKill;
    public static float TorchTime;
    struct Spot { public float x, y, size, turn, life; }
    static readonly Spot[] spots = new Spot[5];
    static int spot;
    readonly System.Collections.Generic.Dictionary<string, Texture2D> pics = new System.Collections.Generic.Dictionary<string, Texture2D>();
    readonly float[] shown = { 100, 100, 100, 100 };
    static bool markHead;
    GUIStyle label, big, small, button, center, tiny, tinyRight, smallRight, middle, count;
    Texture2D white, vignette, grad;
    float w, gap = 12;
    const float H = 1080;

    public static void HitMark(bool kill, bool head) { mark = 0.16f; markHead = head; if (kill) markKill = 0.28f; }

    public static void Splash(float k)
    {
        int n = k > 1.5f ? 2 : Random.value < 0.4f + k * 0.2f ? 1 : 0;
        for (int i = 0; i < n; i++)
        {
            float a = Random.Range(0, Mathf.PI * 2), d = Random.Range(0.86f, 1.06f);
            spots[spot = (spot + 1) % spots.Length] = new Spot { x = 0.5f + Mathf.Cos(a) * d * 0.52f, y = 0.5f + Mathf.Sin(a) * d * 0.52f, size = Random.Range(260, 440), turn = Random.Range(0, 360), life = 1 };
        }
    }

    Texture2D Pic(string n)
    {
        if (!pics.TryGetValue(n, out var t)) pics[n] = t = Resources.Load<Texture2D>("Ui/" + n);
        return t;
    }

    void Image(float x, float y, float a, float b, string n, Color c)
    {
        var t = Pic(n);
        if (t == null) return;
        GUI.color = c;
        GUI.DrawTexture(new Rect(x, y, a, b), t, ScaleMode.ScaleToFit, true);
        GUI.color = Color.white;
    }

    void Round(float x, float y, float a, float b, Color c, float radius, float border = 0) => GUI.DrawTexture(new Rect(x, y, a, b), white, ScaleMode.StretchToFill, true, 0, c, border, radius);

    void Awake()
    {
        mark = markKill = TorchTime = 0;
        for (int i = 0; i < spots.Length; i++) spots[i].life = 0;
        white = Texture2D.whiteTexture;
        vignette = new Texture2D(128, 128, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
        for (int y = 0; y < 128; y++)
            for (int x = 0; x < 128; x++)
            {
                float d = new Vector2(x / 63.5f - 1, y / 63.5f - 1).magnitude;
                vignette.SetPixel(x, y, new Color(1, 1, 1, Mathf.SmoothStep(0, 1, Mathf.InverseLerp(0.55f, 1.35f, d))));
            }
        vignette.Apply();
        grad = new Texture2D(64, 1, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
        for (int x = 0; x < 64; x++) grad.SetPixel(x, 0, new Color(1, 1, 1, 1 - x / 63f));
        grad.Apply();
    }

    void Update()
    {
        mark -= Time.deltaTime;
        markKill -= Time.deltaTime;
        TorchTime -= Time.deltaTime;
        for (int i = 0; i < spots.Length; i++) spots[i].life -= Time.deltaTime / 1.7f;
        foreach (var s in Survivor.All) shown[s.id] = Mathf.MoveTowards(shown[s.id], s.life == Life.Down ? s.down / 3 : s.Total, Time.deltaTime * 45);
    }

    void Styles()
    {
        if (label != null) return;
        label = new GUIStyle(GUI.skin.label) { font = Bank.Font, fontSize = 24, alignment = TextAnchor.MiddleLeft, wordWrap = false };
        label.normal.textColor = Color.white;
        center = new GUIStyle(label) { alignment = TextAnchor.MiddleCenter };
        big = new GUIStyle(label) { fontSize = 104 };
        small = new GUIStyle(label) { fontSize = 19 };
        tiny = new GUIStyle(label) { fontSize = 15 };
        tinyRight = new GUIStyle(tiny) { alignment = TextAnchor.MiddleRight };
        smallRight = new GUIStyle(small) { alignment = TextAnchor.MiddleRight };
        middle = new GUIStyle(small) { alignment = TextAnchor.MiddleCenter };
        count = new GUIStyle(label) { fontSize = 46, alignment = TextAnchor.MiddleRight };
        button = new GUIStyle(label) { fontSize = 32 };
        button.hover.textColor = new Color(1, 0.55f, 0.2f);
        button.hover.background = null;
    }

    void Box(float x, float y, float a, float b, Color c)
    {
        GUI.color = c;
        GUI.DrawTexture(new Rect(x, y, a, b), white);
        GUI.color = Color.white;
    }

    void Text(float x, float y, float a, float b, string s, GUIStyle st, Color c)
    {
        GUI.color = new Color(0, 0, 0, c.a * 0.75f);
        GUI.Label(new Rect(x + 2, y + 2, a, b), s, st);
        GUI.color = c;
        GUI.Label(new Rect(x, y, a, b), s, st);
        GUI.color = Color.white;
    }

    void OnGUI()
    {
        Styles();
        float k = Screen.height / H;
        w = Screen.width / k;
        GUI.matrix = Matrix4x4.TRS(Vector3.zero, Quaternion.identity, new Vector3(k, k, 1));
        if (Game.State == GameState.Menu) { Menu(); return; }
        var p = Game.Player;
        if (p == null) return;
        Damage(p);
        if (Game.State == GameState.Won || Game.State == GameState.Lost) { Ending(); return; }
        if (p.Alive)
        {
            Cross(p);
            Ammo(p);
            Prompts(p);
        }
        else Text(0, 920, w, 40, "Öldün. Arkadaşların hâlâ savaşıyor.", center, new Color(1, 0.5f, 0.4f));
        Team(p);
        if (Director.MessageTime > 0) Text(0, 190, w, 50, Director.Message, center, new Color(1, 0.86f, 0.62f, Mathf.Clamp01(Director.MessageTime)));
        if (Game.ElevatorCalled && !Game.Boarding)
        {
            int t = Mathf.CeilToInt(Game.ElevatorTime);
            Text(0, 70, w, 50, "ASANSÖR  " + t / 60 + ":" + (t % 60).ToString("00"), center, new Color(1, 0.72f, 0.3f));
        }
        if (Game.State == GameState.Paused) Paused();
    }

    void Damage(Survivor p)
    {
        float low = p.Alive ? Mathf.Clamp01((35 - p.Total) / 35) * (0.35f + 0.12f * Mathf.Sin(Time.time * 5)) : 0.5f;
        if (p.life == Life.Down) low = 0.6f;
        foreach (var q in spots)
        {
            var t = Pic("splash");
            if (q.life <= 0 || t == null) continue;
            var m = GUI.matrix;
            Vector2 c = new Vector2(q.x * w, q.y * H + (1 - q.life) * 26);
            GUIUtility.RotateAroundPivot(q.turn, c * (Screen.height / H));
            GUI.color = new Color(0.2f, 0.006f, 0.006f, Mathf.SmoothStep(0, 1, q.life * 1.3f) * 0.42f);
            GUI.DrawTexture(new Rect(c.x - q.size / 2, c.y - q.size / 2, q.size, q.size), t);
            GUI.matrix = m;
        }
        GUI.color = new Color(0.45f, 0.02f, 0.01f, Mathf.Clamp01(low + p.hurtFlash * 0.7f));
        GUI.DrawTexture(new Rect(0, 0, w, H), vignette);
        if (p.dust > 0)
        {
            GUI.color = new Color(0.02f, 0.02f, 0.02f, Mathf.Clamp01(p.dust * 0.8f));
            GUI.DrawTexture(new Rect(-w * 0.15f, -H * 0.15f, w * 1.3f, H * 1.3f), vignette);
            GUI.color = new Color(0.02f, 0.02f, 0.02f, Mathf.Clamp01(p.dust * 0.42f));
            GUI.DrawTexture(new Rect(0, 0, w, H), white);
        }
        GUI.color = Color.white;
        if (Time.time - p.lastHurt < 1 && p.Alive)
        {
            Vector3 d = p.hurtFrom - p.Position;
            float a = Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg - p.yaw;
            var m = GUI.matrix;
            GUIUtility.RotateAroundPivot(a, new Vector2(w / 2, H / 2) * (Screen.height / H));
            Box(w / 2 - 55, H / 2 - 190, 110, 7, new Color(0.9f, 0.12f, 0.05f, 1 - (Time.time - p.lastHurt)));
            GUI.matrix = m;
        }
    }

    void Cross(Survivor p)
    {
        float x = w / 2, y = H / 2, fov = PlayerView.Cam != null ? PlayerView.Cam.fieldOfView : 55;
        if (p.Active.def.blade)
        {
            float a = 0.6f * (1 - p.sprint);
            Box(x - 2, y - 2, 4, 4, new Color(0.95f, 0.93f, 0.85f, a));
            Marks(x, y);
            return;
        }
        float real = Mathf.Tan(Handling.Spread(p.Active.def, p.Stance) * Mathf.Deg2Rad) / Mathf.Tan(fov * 0.5f * Mathf.Deg2Rad) * H * 0.5f;
        gap = Mathf.Lerp(gap, 4 + real * 0.8f, 1 - Mathf.Exp(-22 * Time.deltaTime));
        float g = gap, show = (1 - p.aimT) * (1 - p.sprint);
        if (p.aimT > 0.8f && p.Active.def.dot)
        {
            Box(x - 3, y - 3, 6, 6, new Color(1, 0.12f, 0.08f, 0.35f));
            Box(x - 1.5f, y - 1.5f, 3, 3, new Color(1, 0.25f, 0.18f, 1));
        }
        var c = new Color(0.95f, 0.93f, 0.85f, 0.85f * show);
        Box(x - g - 11, y - 1, 11, 2, c);
        Box(x + g, y - 1, 11, 2, c);
        Box(x - 1, y - g - 11, 2, 11, c);
        Box(x - 1, y + g, 2, 11, c);
        Marks(x, y);
    }

    void Marks(float x, float y)
    {
        if (mark > 0 || markKill > 0)
        {
            var h = markKill > 0 ? new Color(1, 0.25f, 0.12f) : markHead ? new Color(1, 0.75f, 0.3f) : Color.white;
            var m = GUI.matrix;
            GUIUtility.RotateAroundPivot(45, new Vector2(x, y) * (Screen.height / H));
            float r = markKill > 0 ? 16 : 11;
            Box(x - r - 9, y - 1.5f, 9, 3, h);
            Box(x + r, y - 1.5f, 9, 3, h);
            Box(x - 1.5f, y - r - 9, 3, 9, h);
            Box(x - 1.5f, y + r, 3, 9, h);
            GUI.matrix = m;
        }
    }

    static readonly Color Ink = new Color(0.03f, 0.035f, 0.045f, 0.62f), Soft = new Color(0.86f, 0.84f, 0.78f), Amber = new Color(1, 0.66f, 0.3f);
    const float Edge = 34, Base = H - 34;

    void Ammo(Survivor p)
    {
        var a = p.Active;
        float x = w - Edge - 292, y = Base - 92;
        Round(x, y, 292, 92, Ink, 12);
        Image(x + 14, y + 12, 118, 44, "i_" + a.def.model, new Color(1, 1, 1, 0.92f));
        Text(x + 14, y + 60, 160, 24, a.reloading > 0 ? "Dolduruluyor" : a.def.title + (a.quiet ? " · susturucu" : ""), tiny, a.reloading > 0 ? Amber : new Color(1, 1, 1, 0.6f));
        if (a.def.blade) Text(x + 120, y + 22, 158, 34, a.def.stab ? "Sağ tık: sapla" : "Sağ tık: ağır", tinyRight, new Color(1, 1, 1, 0.5f));
        bool few = a.ammo <= a.def.mag / 4;
        if (!a.def.blade) Text(x + 120, y + 8, 100, 54, a.ammo.ToString(), count, few ? new Color(1, 0.36f, 0.24f) : Color.white);
        if (!a.def.blade) Text(x + 226, y + 20, 60, 34, a.Infinite ? "∞" : a.reserve.ToString(), small, new Color(1, 1, 1, 0.62f));
        if (a.reloading > 0 && !a.def.perShell) Bar(x + 14, y + 85, 264, 3, a.Progress, Amber);
        float ix = x + 292;
        ix = Item(ix, y - 46, "i_dynamite", "3", p.dynamite > 0);
        ix = Item(ix, y - 46, "i_medkit", "H", p.medkit);
        for (int i = 2; i >= 0; i--)
        {
            var o = i == 0 ? p.primary : i == 1 ? p.pistol : p.blade;
            if (o == null || o == a) continue;
            Round(ix - 104, y - 46, 98, 38, new Color(Ink.r, Ink.g, Ink.b, 0.45f), 9);
            Image(ix - 98, y - 41, 64, 28, "i_" + o.def.model, new Color(1, 1, 1, 0.6f));
            Text(ix - 32, y - 46, 24, 38, i == 0 ? "1" : i == 1 ? "2" : "4", tiny, new Color(1, 1, 1, 0.5f));
            ix -= 104;
        }
        if (TorchTime > 0)
        {
            float k = Mathf.Clamp01(TorchTime * 2);
            Round(w / 2 - 110, H - 190, 220, 40, new Color(Ink.r, Ink.g, Ink.b, 0.62f * k), 10);
            Text(w / 2 - 98, H - 190, 60, 40, "Fener", tiny, new Color(1, 1, 1, 0.8f * k));
            Bar(w / 2 - 40, H - 173, 136, 6, Game.Torch, new Color(1, 0.93f, 0.75f, k));
        }
    }

    float Item(float right, float y, string pic, string key, bool has)
    {
        Round(right - 66, y, 60, 38, new Color(Ink.r, Ink.g, Ink.b, has ? 0.62f : 0.28f), 9);
        Image(right - 61, y + 5, 28, 28, pic, new Color(1, 1, 1, has ? 0.95f : 0.18f));
        Text(right - 28, y, 20, 38, key, tiny, has ? Amber : new Color(1, 1, 1, 0.2f));
        return right - 66;
    }

    void Bar(float x, float y, float a, float b, float t, Color c)
    {
        Round(x, y, a, b, new Color(1, 1, 1, 0.13f * c.a), b / 2);
        if (t > 0.01f) Round(x, y, Mathf.Max(b, a * Mathf.Clamp01(t)), b, c, b / 2);
    }

    static Color Health(float t) => t > 0.4f ? new Color(0.45f, 0.78f, 0.42f) : t > 0.25f ? new Color(0.95f, 0.7f, 0.22f) : new Color(0.93f, 0.26f, 0.16f);

    void Team(Survivor p)
    {
        float y = Base - 62;
        Row(p, Edge, y, 212, 62, true);
        y -= 8;
        foreach (var s in Survivor.All)
        {
            if (s == p) continue;
            y -= 38;
            Row(s, Edge, y, 158, 34, false);
            y -= 4;
            if (!s.Alive || PlayerView.Cam == null) continue;
            Vector3 v = PlayerView.Cam.WorldToScreenPoint(s.Position + Vector3.up * (s.life == Life.Up ? 2 : 0.9f));
            if (v.z < 1 || (v.z < 18 && s.life == Life.Up)) continue;
            float q = Screen.height / H;
            bool help = s.life == Life.Down;
            Text(v.x / q - 100, (Screen.height - v.y) / q - 40, 200, 30, help ? "YARDIM: " + s.Name : s.Name, middle, help ? new Color(1, 0.3f, 0.15f) : new Color(s.Tint.r, s.Tint.g, s.Tint.b, 0.7f));
        }
    }

    void Row(Survivor s, float x, float y, float a, float b, bool main)
    {
        bool dead = s.life == Life.Dead, down = s.life == Life.Down;
        float t = Mathf.Clamp01(shown[s.id] / 100), real = down ? Mathf.Clamp01(s.down / 300) : s.Total / 100, ph = b - 8;
        Round(x, y, a, b, down ? new Color(0.35f, 0.04f, 0.03f, 0.72f) : Ink, main ? 12 : 9);
        Round(x + 4, y + 4, ph, ph, new Color(s.Tint.r * 0.35f, s.Tint.g * 0.35f, s.Tint.b * 0.35f, 0.8f), main ? 9 : 6);
        Image(x + 4, y + 4, ph, ph, "p_" + Survivor.Models[s.id], dead ? new Color(0.3f, 0.3f, 0.3f, 0.7f) : Color.white);
        float lx = x + b + 6, lw = a - b - 16;
        string num = dead ? "öldü" : down ? "yerde" : Mathf.CeilToInt(s.Total).ToString();
        Text(lx, y + (main ? 7 : 3), lw, main ? 24 : 16, s.Name, main ? small : tiny, dead ? new Color(1, 1, 1, 0.35f) : new Color(1, 1, 1, main ? 0.95f : 0.8f));
        Text(lx, y + (main ? 7 : 3), lw, main ? 24 : 16, num, main ? smallRight : tinyRight, dead ? new Color(1, 1, 1, 0.35f) : down ? new Color(1, 0.6f, 0.5f) : Health(real));
        float by = y + (main ? 38 : 22), bh = main ? 8 : 5;
        Round(lx, by, lw, bh, new Color(1, 1, 1, 0.12f), bh / 2);
        if (dead) return;
        if (t > real + 0.01f) Round(lx, by, lw * t, bh, new Color(1, 1, 1, 0.55f), bh / 2);
        Color c = down ? new Color(0.93f, 0.26f, 0.16f) : Health(real);
        if (real > 0.02f) Round(lx, by, Mathf.Max(bh, lw * real), bh, new Color(c.r, c.g, c.b, down ? 1 : 0.45f), bh / 2);
        if (!down && s.hp > 2) Round(lx, by, Mathf.Max(bh, lw * s.hp / 100), bh, c, bh / 2);
        if (down && s.revived > 0) Round(lx, by, lw * Mathf.Clamp01(s.revived), bh, Color.white, bh / 2);
        if (main) Bar(lx, y + 51, lw, 3, s.stamina, s.stamina < 0.25f ? Amber : new Color(0.75f, 0.85f, 1, 0.75f));
        else if (s.medkit) Image(x + a - 16, y + b - 10, 9, 9, "i_medkit", new Color(1, 1, 1, 0));
    }

    void Ask(string key, string text, string pic)
    {
        float tw = middle.CalcSize(new GUIContent(text)).x, a = tw + 70 + (pic != null ? 56 : 0), x = w / 2 - a / 2, y = 646;
        Round(x, y, a, 48, Ink, 12);
        Round(x + 9, y + 9, 30, 30, new Color(1, 1, 1, 0.92f), 7);
        GUI.color = new Color(0.08f, 0.08f, 0.1f);
        GUI.Label(new Rect(x + 9, y + 9, 30, 30), key, middle);
        GUI.color = Color.white;
        if (pic != null) Image(x + 48, y + 9, 48, 30, pic, Color.white);
        Text(x + (pic != null ? 104 : 48), y, tw + 12, 48, text, small, Soft);
    }

    void Markers(Survivor p, Usable looked)
    {
        if (PlayerView.Cam == null) return;
        float q = Screen.height / H;
        foreach (var u in Usable.All)
        {
            if (u == looked || !(u is Pickup k)) continue;
            float d = Vector3.Distance(u.Point, p.Eye);
            if (d > 7 || u.Prompt(p) == null) continue;
            Vector3 v = PlayerView.Cam.WorldToScreenPoint(u.Point + Vector3.up * 0.18f);
            if (v.z < 0.3f || !Layers.Clear(p.Eye, u.Point + Vector3.up * 0.1f)) continue;
            float f = Mathf.Clamp01((7 - d) / 2.5f), x = v.x / q, y = (Screen.height - v.y) / q;
            Round(x - 22, y - 34, 44, 30, new Color(Ink.r, Ink.g, Ink.b, 0.55f * f), 8);
            Image(x - 18, y - 31, 36, 24, "i_" + (k.kind == "ammo" ? "ammo" : k.kind), new Color(1, 1, 1, 0.9f * f));
        }
    }

    void Prompts(Survivor p)
    {
        if (p.life == Life.Down)
        {
            Text(0, 640, w, 50, p.reviver != null ? p.reviver.Name + " seni kaldırıyor" : "YERDESİN. Yardım bekle, ateş etmeye devam et.", center, new Color(1, 0.55f, 0.4f));
            if (p.revived > 0) Bar(p.revived);
            return;
        }
        if (p.healing > 0) { Text(0, 640, w, 40, "Yaraların sarılıyor", center, Color.white); Bar(p.healing / 3.6f); return; }
        if (p.reviving > 0) { Text(0, 640, w, 40, "Arkadaşını kaldırıyorsun", center, Color.white); Bar(p.reviving / 4); return; }
        foreach (var s in Survivor.All)
            if (s != p && s.life == Life.Down && Vector3.Distance(s.Position, p.Position) < 1.9f) { Ask("E", "Basılı tut, " + s.Name + " adlı arkadaşını kaldır", null); return; }
        var u = Usable.Looked(p);
        Markers(p, u);
        if (u != null) Ask("E", u.Prompt(p), u is Pickup k ? "i_" + k.kind : null);
        else if (p.medkit && p.Total < 40 && !Director.Danger) Ask("H", "Basılı tut, iyileş", "i_medkit");
    }

    void Bar(float t) => Bar(w / 2 - 130, 692, 260, 8, t, Amber);

    bool Button(float x, float y, float a, string s)
    {
        var r = new Rect(x, y, a, 54);
        bool on = r.Contains(Event.current.mousePosition);
        GUI.color = on ? new Color(1, 0.45f, 0.12f, 0.55f) : new Color(0, 0, 0, 0.35f);
        GUI.DrawTexture(r, grad);
        GUI.color = Color.white;
        bool hit = GUI.Button(new Rect(x + 18, y, a, 54), s, button);
        if (hit) Sfx.Ui("ui_click");
        return hit;
    }

    void Menu()
    {
        GUI.color = new Color(0, 0, 0, 0.82f);
        GUI.DrawTexture(new Rect(0, 0, 1150, H), grad);
        GUI.color = Color.white;
        Text(110, 130, 1000, 130, "EMBERDEAD", big, new Color(1, 0.93f, 0.82f));
        Text(116, 248, 900, 40, "Harlow Creek, Batı Virginia. Maden yandı, damar uyandı.", label, new Color(1, 0.66f, 0.36f));
        Text(116, 350, 500, 36, "Karakterini seç", small, new Color(0.8f, 0.77f, 0.7f));
        string[] job = { "Maden kurtarma şefi", "Acil tıp teknisyeni", "Kamyon tamircisi", "Şerif yardımcısı" };
        for (int i = 0; i < 4; i++)
        {
            var r = new Rect(116, 396 + i * 72, 520, 62);
            bool sel = Game.Chosen == i;
            GUI.color = sel ? new Color(1, 0.45f, 0.12f, 0.5f) : new Color(1, 1, 1, r.Contains(Event.current.mousePosition) ? 0.14f : 0.06f);
            GUI.DrawTexture(r, grad);
            GUI.color = Color.white;
            Box(r.x, r.y, 5, r.height, Survivor.Tints[i]);
            Text(r.x + 24, r.y, 200, 62, Survivor.Names[i], new GUIStyle(label) { fontSize = 30 }, Color.white);
            Text(r.x + 160, r.y, 340, 62, job[i], small, new Color(0.85f, 0.82f, 0.76f));
            if (GUI.Button(r, GUIContent.none, GUIStyle.none)) { Game.Chosen = i; Sfx.Ui("ui_click"); }
        }
        if (Button(116, 720, 420, "OYNA")) Game.Begin();
        Sliders(116, 784);
        Text(116, 1000, 1600, 30, Keys, small, new Color(0.75f, 0.73f, 0.68f));
        Text(116, 1030, 1600, 30, More, small, new Color(0.75f, 0.73f, 0.68f));
        if (!Application.isEditor && Button(660, 720, 240, "ÇIKIŞ")) Application.Quit();
    }

    static string Keys => "WASD hareket   Shift koş   Alt sessiz yürü   Ctrl eğil   " + (GameInput.shoveOnRight ? "Sağ tık / V it   Orta tık nişan" : "Sağ tık nişan   V / orta tık it") + "   R doldur   E kullan   H iyileş";
    const string More = "1 ana silah   2 tabanca   3 dinamit   4 kesici alet (sol tık savur, sağ tık ağır vuruş)   Q değiştir   T susturucu   F fener (F + tekerlek: ışık)";

    void Sliders(float x, float y)
    {
        string[] n = { "Efektler", "Zombi sesleri", "Ortam", "Müzik" };
        for (int i = 0; i < 4; i++)
        {
            Text(x + 560, y + i * 36, 200, 34, n[i], small, Color.white);
            float q = GUI.HorizontalSlider(new Rect(x + 730, y + i * 36 + 11, 220, 20), Sfx.Levels[i], 0, 1);
            if (!Mathf.Approximately(q, Sfx.Levels[i])) { Sfx.Levels[i] = q; PlayerPrefs.SetFloat("bus" + i, q); }
        }
        Text(x + 560, y + 144, 200, 34, "Görüş açısı", small, Color.white);
        float v0 = GUI.HorizontalSlider(new Rect(x + 730, y + 155, 220, 20), Game.Fov, 45, 75);
        if (!Mathf.Approximately(v0, Game.Fov)) { Game.Fov = v0; PlayerPrefs.SetFloat("fov", v0); }
        Text(x, y + 72, 260, 34, "Fener ışığı", small, Color.white);
        float f = GUI.HorizontalSlider(new Rect(x + 240, y + 83, 260, 20), Game.Torch, 0.05f, 1);
        Text(x, y + 108, 260, 34, "Kamera sallantısı", small, Color.white);
        float b = GUI.HorizontalSlider(new Rect(x + 240, y + 119, 260, 20), Game.Bob, 0, 1);
        if (!Mathf.Approximately(f, Game.Torch)) { Game.Torch = f; PlayerPrefs.SetFloat("torch", f); }
        if (!Mathf.Approximately(b, Game.Bob)) { Game.Bob = b; PlayerPrefs.SetFloat("bob", b); }
        if (Button(x - 6, y + 152, 520, GameInput.shoveOnRight ? "Sağ tık: itme" : "Sağ tık: nişan")) { GameInput.shoveOnRight = !GameInput.shoveOnRight; PlayerPrefs.SetInt("shoveRight", GameInput.shoveOnRight ? 1 : 0); }
        Text(x, y, 260, 34, "Fare hassasiyeti", small, Color.white);
        float s = GUI.HorizontalSlider(new Rect(x + 240, y + 11, 260, 20), GameInput.sensitivity, 0.02f, 0.3f);
        Text(x, y + 36, 260, 34, "Ses", small, Color.white);
        float v = GUI.HorizontalSlider(new Rect(x + 240, y + 47, 260, 20), AudioListener.volume, 0, 1);
        if (!Mathf.Approximately(s, GameInput.sensitivity)) { GameInput.sensitivity = s; PlayerPrefs.SetFloat("sens", s); }
        if (!Mathf.Approximately(v, AudioListener.volume)) { AudioListener.volume = v; PlayerPrefs.SetFloat("volume", v); }
    }

    void Paused()
    {
        Box(0, 0, w, H, new Color(0, 0, 0, 0.66f));
        Text(110, 280, 800, 120, "DURDU", big, Color.white);
        if (Button(116, 440, 420, "DEVAM ET")) Game.Pause(false);
        if (Button(116, 510, 420, "BAŞTAN BAŞLA")) Game.Restart();
        Sliders(116, 610);
    }

    void Ending()
    {
        bool win = Game.State == GameState.Won;
        Box(0, 0, w, H, new Color(0, 0, 0, 0.62f));
        Text(110, 170, 1300, 130, win ? "KURTULDUNUZ" : "EKİP YOK OLDU", big, win ? new Color(1, 0.86f, 0.6f) : new Color(0.9f, 0.18f, 0.1f));
        int t = (int)Game.Clock;
        Text(116, 300, 900, 40, "Süre  " + t / 60 + ":" + (t % 60).ToString("00"), label, Color.white);
        for (int i = 0; i < Survivor.All.Count; i++)
        {
            var s = Survivor.All[i];
            Box(116, 372 + i * 58, 5, 44, s.Tint);
            Text(140, 372 + i * 58, 220, 44, s.Name, label, Color.white);
            Text(330, 372 + i * 58, 300, 44, Game.Kills[s.id] + " enfekte", label, new Color(1, 0.72f, 0.4f));
            Text(600, 372 + i * 58, 300, 44, s.Alive ? "Hayatta" : "Öldü", label, s.Alive ? new Color(0.5f, 0.85f, 0.45f) : new Color(0.85f, 0.3f, 0.2f));
        }
        if (Button(116, 660, 420, "TEKRAR OYNA")) Game.Restart();
    }
}
