using UnityEngine;

public class Hud : MonoBehaviour
{
    static float mark, markKill;
    static bool markHead;
    GUIStyle label, big, small, button, center;
    Texture2D white, vignette, grad;
    float w, gap = 12;
    const float H = 1080;

    public static void HitMark(bool kill, bool head) { mark = 0.16f; markHead = head; if (kill) markKill = 0.28f; }

    void Awake()
    {
        mark = markKill = 0;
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
    }

    void Styles()
    {
        if (label != null) return;
        label = new GUIStyle(GUI.skin.label) { font = Bank.Font, fontSize = 24, alignment = TextAnchor.MiddleLeft, wordWrap = false };
        label.normal.textColor = Color.white;
        center = new GUIStyle(label) { alignment = TextAnchor.MiddleCenter };
        big = new GUIStyle(label) { fontSize = 104 };
        small = new GUIStyle(label) { fontSize = 19 };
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
        float x = w / 2, y = H / 2, fov = PlayerView.Cam != null ? PlayerView.Cam.fieldOfView : 62;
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

    void Ammo(Survivor p)
    {
        var a = p.Active;
        float x = w - 400;
        GUI.color = new Color(0, 0, 0, 0.5f);
        GUI.DrawTexture(new Rect(w, 915, -430, 112), grad);
        GUI.color = Color.white;
        var right = new GUIStyle(big) { fontSize = 72, alignment = TextAnchor.MiddleRight };
        Text(x, 918, 190, 80, a.ammo.ToString(), right, a.ammo <= a.def.mag / 4 ? new Color(1, 0.35f, 0.2f) : Color.white);
        Text(x + 205, 936, 160, 50, a.Infinite ? "/ ∞" : "/ " + a.reserve, new GUIStyle(label) { fontSize = 34 }, new Color(0.8f, 0.78f, 0.72f));
        Text(x + 60, 988, 330, 32, a.reloading > 0 ? "DOLDURULUYOR" : a.def.title + (a.quiet ? "  (susturuculu)" : ""), small, new Color(1, 0.72f, 0.4f));
        if (p.stamina < 0.98f) Box(x + 60, 1026, 280 * p.stamina, 4, p.stamina < 0.25f ? new Color(1, 0.35f, 0.2f, 0.9f) : new Color(0.9f, 0.88f, 0.8f, 0.6f));
        float iy = 860;
        Item(w - 200, iy, "Çanta", "H", p.medkit);
        Item(w - 370, iy, "Dinamit", "3", p.dynamite > 0);
    }

    void Item(float x, float y, string n, string key, bool has)
    {
        Box(x, y, 150, 38, new Color(0, 0, 0, has ? 0.55f : 0.25f));
        Box(x, y, 4, 38, has ? new Color(1, 0.55f, 0.2f) : new Color(1, 1, 1, 0.12f));
        Text(x + 14, y, 100, 38, n, small, new Color(1, 1, 1, has ? 1 : 0.3f));
        Text(x + 118, y, 30, 38, key, small, new Color(1, 0.75f, 0.45f, has ? 1 : 0.25f));
    }

    void Team(Survivor p)
    {
        float y = 985;
        Row(48, y - 24, 330, p, true);
        float x = 420;
        foreach (var s in Survivor.All)
        {
            if (s == p) continue;
            Row(x, y, 210, s, false);
            x += 240;
            if (!s.Alive || PlayerView.Cam == null) continue;
            Vector3 v = PlayerView.Cam.WorldToScreenPoint(s.Position + Vector3.up * (s.life == Life.Up ? 2 : 0.9f));
            if (v.z < 1 || (v.z < 18 && s.life == Life.Up)) continue;
            float q = Screen.height / H;
            bool help = s.life == Life.Down;
            Text(v.x / q - 100, (Screen.height - v.y) / q - 40, 200, 30, help ? "YARDIM: " + s.Name : s.Name, new GUIStyle(small) { alignment = TextAnchor.MiddleCenter }, help ? new Color(1, 0.3f, 0.15f) : new Color(s.Tint.r, s.Tint.g, s.Tint.b, 0.7f));
        }
    }

    void Row(float x, float y, float width, Survivor s, bool main)
    {
        float h = main ? 22 : 12;
        Text(x, y - 32, width, 30, s.Name, main ? label : small, s.Tint);
        Text(x, y - 32, width, 30, s.life == Life.Dead ? "ÖLÜ" : s.life == Life.Down ? "YERDE" : Mathf.CeilToInt(s.Total).ToString(), new GUIStyle(main ? label : small) { alignment = TextAnchor.MiddleRight }, Color.white);
        Box(x - 2, y - 2, width + 4, h + 4, new Color(0, 0, 0, 0.6f));
        if (s.life == Life.Down) { Box(x, y, width * s.down / 300, h, new Color(0.75f, 0.1f, 0.05f)); if (s.revived > 0) Box(x, y, width * s.revived, h, Color.white); return; }
        float t = s.Total / 100;
        Color c = t > 0.4f ? new Color(0.36f, 0.72f, 0.32f) : t > 0.25f ? new Color(0.9f, 0.68f, 0.15f) : new Color(0.85f, 0.16f, 0.08f);
        Box(x, y, width * t, h, new Color(c.r, c.g, c.b, 0.42f));
        Box(x, y, width * s.hp / 100, h, c);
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
            if (s != p && s.life == Life.Down && Vector3.Distance(s.Position, p.Position) < 1.9f) { Text(0, 640, w, 40, "[E] basılı tut: " + s.Name + " adlı arkadaşını kaldır", center, Color.white); return; }
        var u = Usable.Looked(p);
        if (u != null) Text(0, 640, w, 40, "[E]  " + u.Prompt(p), center, Color.white);
        else if (p.medkit && p.Total < 40 && !Director.Danger) Text(0, 640, w, 40, "[H] basılı tut: iyileş", center, new Color(1, 1, 1, 0.7f));
    }

    void Bar(float t)
    {
        Box(w / 2 - 162, 690, 324, 14, new Color(0, 0, 0, 0.6f));
        Box(w / 2 - 160, 692, 320 * Mathf.Clamp01(t), 10, new Color(1, 0.62f, 0.25f));
    }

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
        Sliders(116, 786);
        Text(116, 972, 1500, 30, Keys, small, new Color(0.75f, 0.73f, 0.68f));
        if (!Application.isEditor && Button(116, 1010, 200, "ÇIKIŞ")) Application.Quit();
    }

    static string Keys => "WASD hareket   Shift koş   Alt sessiz yürü   Ctrl eğil   " + (GameInput.shoveOnRight ? "Sağ tık / V it   Orta tık nişan" : "Sağ tık nişan   V / orta tık it") + "   R doldur   E kullan   H iyileş   T susturucu   3 dinamit   F fener";

    void Sliders(float x, float y)
    {
        string[] n = { "Efektler", "Zombi sesleri", "Ortam", "Müzik" };
        for (int i = 0; i < 4; i++)
        {
            Text(x + 560, y + i * 36, 200, 34, n[i], small, Color.white);
            float q = GUI.HorizontalSlider(new Rect(x + 730, y + i * 36 + 11, 220, 20), Sfx.Levels[i], 0, 1);
            if (!Mathf.Approximately(q, Sfx.Levels[i])) { Sfx.Levels[i] = q; PlayerPrefs.SetFloat("bus" + i, q); }
        }
        if (Button(x - 6, y + 84, 520, GameInput.shoveOnRight ? "Sağ tık: itme" : "Sağ tık: nişan")) { GameInput.shoveOnRight = !GameInput.shoveOnRight; PlayerPrefs.SetInt("shoveRight", GameInput.shoveOnRight ? 1 : 0); }
        Text(x, y, 260, 34, "Fare hassasiyeti", small, Color.white);
        float s = GUI.HorizontalSlider(new Rect(x + 240, y + 11, 260, 20), GameInput.sensitivity, 0.02f, 0.3f);
        Text(x, y + 42, 260, 34, "Ses", small, Color.white);
        float v = GUI.HorizontalSlider(new Rect(x + 240, y + 53, 260, 20), AudioListener.volume, 0, 1);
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
