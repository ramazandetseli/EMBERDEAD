using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;
#endif

public enum Act { Fwd, Back, Left, Right, Run, Crouch, Walk, Jump, Fire, Aim, Slash, Heavy, Shove, Reload, Use, Heal, Gun, Pistol, Bomb, Blade, Next, Mute, Torch, Talk }

public static class Keys
{
    public const int N = 24, Mouse0 = 1000, Wheel = 1010;
    public static readonly string[] Titles =
    {
        "İleri", "Geri", "Sola", "Sağa", "Koş", "Eğil", "Sessiz yürü", "Zıpla", "Ateş et", "Nişan al", "Kesici: savur", "Kesici: ağır vuruş", "Zombiyi it", "Doldur", "Al, aç, kaldır", "Yaranı sar",
        "Uzun silah", "Tabanca", "Dinamit at", "Kesici silah", "Silah değiştir", "Susturucu", "Fener", "Konuşma çarkı"
    };
    public static bool holdCrouch = true, holdRun = true, holdAim = true;
    static readonly int[,] code = new int[N, 2];
    static int waitAct = -1, waitSlot, since;
    static float quiet = -9;
    public static bool Listening => waitAct >= 0;
    public static bool Quiet => Listening || Time.unscaledTime - quiet < 0.2f;
    public static bool Waiting(int act, int slot) => waitAct == act && waitSlot == slot;

    static bool Sharing(int a, int b)
    {
        bool gunA = a == (int)Act.Fire || a == (int)Act.Aim, gunB = b == (int)Act.Fire || b == (int)Act.Aim, edgeA = a == (int)Act.Slash || a == (int)Act.Heavy, edgeB = b == (int)Act.Slash || b == (int)Act.Heavy;
        return gunA && edgeB || edgeA && gunB;
    }

    static string Slot(int act, int slot) => "tus_" + (Act)act + slot;

    public static void Load()
    {
        Defaults();
        if (PlayerPrefs.GetInt("shoveRight", 0) == 1)
        {
            code[(int)Act.Shove, 1] = Mouse0 + 1;
            code[(int)Act.Aim, 0] = code[(int)Act.Heavy, 0] = Mouse0 + 2;
        }
        for (int i = 0; i < N; i++)
            for (int j = 0; j < 2; j++) code[i, j] = PlayerPrefs.GetInt(Slot(i, j), code[i, j]);
        holdCrouch = PlayerPrefs.GetInt("tus_egil_bas", 1) == 1;
        holdRun = PlayerPrefs.GetInt("tus_kos_bas", 1) == 1;
        holdAim = PlayerPrefs.GetInt("tus_nisan_bas", 1) == 1;
        waitAct = -1;
    }

    static void Save()
    {
        for (int i = 0; i < N; i++)
            for (int j = 0; j < 2; j++) PlayerPrefs.SetInt(Slot(i, j), code[i, j]);
        PlayerPrefs.SetInt("tus_egil_bas", holdCrouch ? 1 : 0);
        PlayerPrefs.SetInt("tus_kos_bas", holdRun ? 1 : 0);
        PlayerPrefs.SetInt("tus_nisan_bas", holdAim ? 1 : 0);
        PlayerPrefs.SetInt("shoveRight", 0);
        PlayerPrefs.Save();
    }

    public static void Reset()
    {
        Defaults();
        holdCrouch = holdRun = holdAim = true;
        Save();
    }

    public static void Flip(int which)
    {
        if (which == 0) holdCrouch = !holdCrouch;
        else if (which == 1) holdRun = !holdRun;
        else holdAim = !holdAim;
        Save();
    }

    public static void Ask(int act, int slot)
    {
        waitAct = act;
        waitSlot = slot;
        since = Time.frameCount;
    }

    public static void Drop()
    {
        waitAct = -1;
        quiet = Time.unscaledTime;
    }

    public static void Set(int act, int slot, int to)
    {
        int old = code[act, slot];
        if (to != 0)
            for (int i = 0; i < N; i++)
                for (int j = 0; j < 2; j++)
                    if ((i != act || j != slot) && code[i, j] == to && !Sharing(i, act)) code[i, j] = i == act ? 0 : old;
        code[act, slot] = to;
        Save();
    }

    public static int Code(Act a, int slot) => code[(int)a, slot];
    public static string Name(Act a) => Label(code[(int)a, 0] != 0 ? code[(int)a, 0] : code[(int)a, 1]);

    static void Bind(Act a, int first, int second = 0)
    {
        code[(int)a, 0] = first;
        code[(int)a, 1] = second;
    }

#if ENABLE_INPUT_SYSTEM
    static void Defaults()
    {
        Bind(Act.Fwd, (int)Key.W, (int)Key.UpArrow);
        Bind(Act.Back, (int)Key.S, (int)Key.DownArrow);
        Bind(Act.Left, (int)Key.A, (int)Key.LeftArrow);
        Bind(Act.Right, (int)Key.D, (int)Key.RightArrow);
        Bind(Act.Run, (int)Key.LeftShift);
        Bind(Act.Crouch, (int)Key.LeftCtrl, (int)Key.C);
        Bind(Act.Walk, (int)Key.LeftAlt);
        Bind(Act.Jump, (int)Key.Space);
        Bind(Act.Fire, Mouse0);
        Bind(Act.Aim, Mouse0 + 1);
        Bind(Act.Slash, Mouse0);
        Bind(Act.Heavy, Mouse0 + 1);
        Bind(Act.Shove, (int)Key.V, Mouse0 + 2);
        Bind(Act.Reload, (int)Key.R);
        Bind(Act.Use, (int)Key.E);
        Bind(Act.Heal, (int)Key.H);
        Bind(Act.Gun, (int)Key.Digit1);
        Bind(Act.Pistol, (int)Key.Digit2);
        Bind(Act.Bomb, (int)Key.Digit3);
        Bind(Act.Blade, (int)Key.Digit4);
        Bind(Act.Next, (int)Key.Q, Wheel);
        Bind(Act.Mute, (int)Key.T);
        Bind(Act.Torch, (int)Key.F);
        Bind(Act.Talk, (int)Key.X);
    }

    static ButtonControl Button(int c)
    {
        if (c <= 0 || c == Wheel) return null;
        if (c >= Mouse0)
        {
            var m = Mouse.current;
            if (m == null) return null;
            return c == Mouse0 ? m.leftButton : c == Mouse0 + 1 ? m.rightButton : c == Mouse0 + 2 ? m.middleButton : c == Mouse0 + 3 ? m.backButton : m.forwardButton;
        }
        return Keyboard.current != null ? Keyboard.current[(Key)c] : null;
    }

    static float Scroll => Mouse.current != null ? Mouse.current.scroll.ReadValue().y : 0;

    public static bool Held(Act a)
    {
        for (int j = 0; j < 2; j++)
        {
            var b = Button(code[(int)a, j]);
            if (b != null && b.isPressed) return true;
        }
        return false;
    }

    public static bool Down(Act a)
    {
        for (int j = 0; j < 2; j++)
        {
            int c = code[(int)a, j];
            if (c == Wheel && Mathf.Abs(Scroll) > 0.01f && !Held(Act.Torch)) return true;
            var b = Button(c);
            if (b != null && b.wasPressedThisFrame) return true;
        }
        return false;
    }

    public static bool Up(Act a)
    {
        for (int j = 0; j < 2; j++)
        {
            var b = Button(code[(int)a, j]);
            if (b != null && b.wasReleasedThisFrame) return true;
        }
        return false;
    }

    public static void Listen()
    {
        if (!Listening || Time.frameCount <= since) return;
        var k = Keyboard.current;
        if (k != null)
        {
            if (k.escapeKey.wasPressedThisFrame) { Drop(); return; }
            foreach (var b in k.allKeys)
            {
                if (b == null || !b.wasPressedThisFrame) continue;
                bool none = b.keyCode == Key.Backspace || b.keyCode == Key.Delete;
                Set(waitAct, waitSlot, none ? 0 : (int)b.keyCode);
                Drop();
                return;
            }
        }
        for (int i = 0; i < 5; i++)
            if (Button(Mouse0 + i) != null && Button(Mouse0 + i).wasPressedThisFrame) { Set(waitAct, waitSlot, Mouse0 + i); Drop(); return; }
        if (Mathf.Abs(Scroll) > 0.01f && (waitAct == (int)Act.Next || waitAct == (int)Act.Shove || waitAct == (int)Act.Jump || waitAct == (int)Act.Heavy || waitAct == (int)Act.Slash)) { Set(waitAct, waitSlot, Wheel); Drop(); }
    }

    public static string Label(int c)
    {
        if (c == 0) return "yok";
        if (c == Wheel) return "Tekerlek";
        if (c >= Mouse0) return c == Mouse0 ? "Sol tık" : c == Mouse0 + 1 ? "Sağ tık" : c == Mouse0 + 2 ? "Orta tık" : c == Mouse0 + 3 ? "Fare 4" : "Fare 5";
        switch ((Key)c)
        {
            case Key.Space: return "Boşluk";
            case Key.LeftShift: return "Shift";
            case Key.RightShift: return "Sağ Shift";
            case Key.LeftCtrl: return "Ctrl";
            case Key.RightCtrl: return "Sağ Ctrl";
            case Key.LeftAlt: return "Alt";
            case Key.RightAlt: return "Alt Gr";
            case Key.UpArrow: return "Yukarı ok";
            case Key.DownArrow: return "Aşağı ok";
            case Key.LeftArrow: return "Sol ok";
            case Key.RightArrow: return "Sağ ok";
            case Key.Enter: return "Enter";
            case Key.Tab: return "Tab";
        }
        var b = Button(c);
        string n = b != null ? b.displayName : null;
        return string.IsNullOrEmpty(n) ? ((Key)c).ToString().Replace("Digit", "") : n;
    }
#else
    static readonly string[] Old = { "W", "S", "A", "D", "Shift", "Ctrl", "Alt", "Boşluk", "Sol tık", "Sağ tık", "Sol tık", "Sağ tık", "V", "R", "E", "H", "1", "2", "3", "4", "Q", "T", "F", "X" };
    static void Defaults() { for (int i = 0; i < N; i++) code[i, 0] = i + 1; }
    public static void Listen() => Drop();
    public static string Label(int c) => c > 0 && c <= N ? Old[c - 1] : "yok";
#endif
}
