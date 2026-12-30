using System.Collections.Generic;
using UnityEngine;

public static class Talk
{
    public struct Slot { public string key, label; public Survivor to; }
    class Line { public string tr, en, clip; }
    class Turn { public float at; public Survivor who; public string what; }

    public const int Count = 8;
    const float Dead = 0.35f;
    static readonly string[] Who = { "wade", "hank", "eli", "june" };
    static readonly Dictionary<string, List<Line>> lines = new Dictionary<string, List<Line>>();
    static readonly Dictionary<string, List<KeyValuePair<int, Line>>> scenes = new Dictionary<string, List<KeyValuePair<int, Line>>>();
    static readonly Dictionary<string, int> last = new Dictionary<string, int>();
    static readonly HashSet<string> told = new HashSet<string>();
    static readonly Queue<List<KeyValuePair<int, Line>>> story = new Queue<List<KeyValuePair<int, Line>>>();
    static List<KeyValuePair<int, Line>> scene;
    static int step;
    static Slot want;
    static float until;
    static readonly List<Turn> replies = new List<Turn>();
    static readonly bool[] known = new bool[4];
    static readonly Vector3[] posts = new Vector3[4];
    static readonly int[] Marks = { 27, 45, 60, 82 };
    static float busy, calm, shy;

    public static readonly Slot[] Slots = new Slot[Count];
    public static bool Open { get; private set; }
    public static bool Stay { get; private set; }
    public static Vector2 Aim { get; private set; }
    public static int Pick { get; private set; } = -1;
    public static bool Busy => Time.time < busy;
    public static string Name(Survivor s) => Net.Human(s.id) && !s.isPlayer ? Net.Seats[s.id].name : s.isPlayer || known[s.id] ? s.Name : Lang.T("Yabancı");
    public static Vector3 Post(Survivor s) => posts[s.id];

    public static void Reset()
    {
        Close();
        Stay = false;
        busy = calm = 0;
        shy = 25;
        story.Clear();
        scene = null;
        until = 0;
        replies.Clear();
        told.Clear();
        last.Clear();
        for (int i = 0; i < 4; i++) known[i] = false;
        lines.Clear();
        scenes.Clear();
        foreach (var p in Lang.Rows("replikler", 4))
        {
            string k = p[0] + "_" + p[1];
            if (!lines.TryGetValue(k, out var l)) lines[k] = l = new List<Line>();
            l.Add(new Line { tr = p[2], en = p[3], clip = k + "_" + (char)('a' + l.Count) });
        }
        foreach (var p in Lang.Rows("hikaye", 4))
        {
            if (!scenes.TryGetValue(p[0], out var l)) scenes[p[0]] = l = new List<KeyValuePair<int, Line>>();
            int id = System.Array.IndexOf(Who, p[1]);
            if (id < 0) { Debug.LogWarning("Hikâyede bilinmeyen karakter: " + p[1]); continue; }
            l.Add(new KeyValuePair<int, Line>(id, new Line { tr = p[2], en = p[3], clip = "hikaye_" + p[0] + "_" + (char)('a' + l.Count) }));
        }
    }

    public static void Close()
    {
        Open = false;
        Aim = Vector2.zero;
        Pick = -1;
    }

    public static void Input(Survivor me, bool held, Vector2 by, bool stick)
    {
        if (held && !Open)
        {
            Close();
            Fill(me);
            Open = true;
        }
        if (!Open) return;
        if (!held)
        {
            int k = Pick;
            Close();
            if (k >= 0) Choose(me, Slots[k]);
            return;
        }
        Aim = Vector2.ClampMagnitude(stick ? by : Aim + by, 1);
        Pick = Sector(Aim);
    }

    public static int Sector(Vector2 v)
    {
        if (v.magnitude < Dead) return -1;
        float a = Mathf.Atan2(v.x, v.y) * Mathf.Rad2Deg;
        return (Mathf.RoundToInt(a / (360f / Count)) + Count) % Count;
    }

    static void Fill(Survivor me)
    {
        Slots[0] = Seen(me);
        Slots[1] = new Slot { key = "yes", label = "Evet" };
        Slots[2] = new Slot { key = "thanks", label = "Teşekkürler" };
        Slots[3] = new Slot { key = "follow", label = "Beni takip edin" };
        Slots[4] = new Slot { key = "help", label = "Yardım" };
        Slots[5] = new Slot { key = "wait", label = "Bekleyin" };
        Slots[6] = new Slot { key = "no", label = "Hayır" };
        Slots[7] = new Slot { key = "joke", label = "Şaka yap" };
    }

    static Slot Seen(Survivor me)
    {
        Zombie z = null;
        float best = 1e9f;
        foreach (var o in Zombie.All)
        {
            if (o.dead || (o.Basic && !o.awake)) continue;
            Vector3 d = o.AimPoint - me.Eye;
            float score = d.magnitude + Vector3.Angle(me.AimDir, d) * 2 - (o.Basic ? 0 : 60);
            if (d.magnitude > 45 || Vector3.Angle(me.AimDir, d) > 16 || score >= best || !Layers.Clear(me.Eye, o.AimPoint)) continue;
            best = score;
            z = o;
        }
        if (z != null)
        {
            string key = z.kind == Kind.Kanca ? "kanca" : z.kind == Kind.Katran ? "katran" : z.kind == Kind.Grizu ? "grizu" : z.kind == Kind.Ciglik ? "ciglik" : z.kind == Kind.Ciger ? "ciger" : z.kind == Kind.Kazici ? "kazici" : "zombie";
            string label = z.kind == Kind.Kanca ? "Kancacı!" : z.kind == Kind.Katran ? "Katrancı!" : z.kind == Kind.Grizu ? "Grizu!" : z.kind == Kind.Ciglik ? "Çığlık!" : z.kind == Kind.Ciger ? "Kömür Ciğer!" : z.kind == Kind.Kazici ? "Kazıcı!" : "Zombi!";
            return new Slot { key = key, label = label };
        }
        foreach (var o in Survivor.All)
        {
            if (o == me || !o.Alive) continue;
            Vector3 d = o.Chest - me.Eye;
            if (d.magnitude < 10 && Vector3.Angle(me.AimDir, d) < 14 && Layers.Clear(me.Eye, o.Chest)) return new Slot { key = known[o.id] ? "howru" : "meet", label = known[o.id] ? "İyi misin?" : "Tanış", to = o };
        }
        var u = Usable.Looked(me);
        if (u is SafeDoor) return new Slot { key = "door", label = "Kapı" };
        if (u is Pickup) return new Slot { key = "item", label = "Burada eşya var" };
        return new Slot { key = "where", label = "Şimdi nereye?" };
    }

    static void Choose(Survivor me, Slot s)
    {
        if (!me.Alive) return;
        if (Busy)
        {
            want = s;
            until = Time.time + 6;
            return;
        }
        until = 0;
        float len = Say(me, s.key);
        if (len <= 0) return;
        Net.Talk(me.id, s.key);
        if (s.key == "wait")
        {
            Stay = true;
            foreach (var o in Survivor.All) posts[o.id] = o.Position;
        }
        if (s.key == "follow") Stay = false;
        var to = s.to != null ? s.to : Near(me);
        if (to == null) return;
        string back = s.key == "meet" ? "meet" : s.key == "howru" ? to.life == Life.Down || to.Total < 45 ? "hurt" : "fine" : s.key == "thanks" ? "welcome" : s.key == "follow" || s.key == "wait" ? "agree" : s.key == "help" ? "coming" : s.key == "joke" ? "laugh" : s.key == "where" ? "dunno" : null;
        if (back != null) replies.Add(new Turn { at = Time.time + len + 0.25f, who = to, what = back });
    }

    public static void Remark(string what, float delay, Survivor about = null)
    {
        var who = Near(about != null ? about : Game.Player);
        if (who != null) replies.Add(new Turn { at = Time.time + delay, who = who, what = what });
    }

    static Survivor Near(Survivor me)
    {
        Survivor best = null;
        float d = 20;
        foreach (var o in Survivor.All)
        {
            if (o == me || o.isPlayer || Net.Human(o.id) || o.life != Life.Up) continue;
            float m = Vector3.Distance(o.Position, me.Position);
            if (m < d) { d = m; best = o; }
        }
        return best;
    }

    public static float Say(Survivor who, string what)
    {
        string k = Who[who.id] + "_" + what;
        if (!who.Alive || !lines.TryGetValue(k, out var l)) return 0;
        int n = Random.Range(0, l.Count);
        if (l.Count > 1 && last.TryGetValue(k, out var was) && was == n) n = (n + 1) % l.Count;
        last[k] = n;
        if (what == "meet") known[who.id] = true;
        return Speak(who, l[n]);
    }

    static float Speak(Survivor who, Line line)
    {
        string text = Lang.En ? line.en : line.tr, set = Lang.Code + "_" + line.clip;
        float len = Mathf.Max(1.5f, 0.7f + text.Length * 0.058f);
        var c = Bank.Set(set);
        if (c != null)
        {
            len = c[0].length + 0.15f;
            if (who.isPlayer) Sfx.Play2D(set, 0.8f);
            else Sfx.Speak(set, who.transform, who.Eye, 1, 70, 1, 3);
        }
        busy = Time.time + len;
        Hud.Subtitle(who, text, len + 0.4f);
        return len;
    }

    public static void Scene(string name)
    {
        if (!scenes.TryGetValue(name, out var l) || !told.Add(name)) return;
        story.Enqueue(l);
    }

    public static void Tick(float dt)
    {
        var me = Game.Player;
        if (me == null || Game.State != GameState.Playing) return;
        if (Game.LeftSafeRoom)
        {
            float far = Mall.Town(me.Position) * 100;
            foreach (int m in Marks) if (far >= m) Scene("yol" + m);
        }
        if (Stay)
            foreach (var o in Survivor.All) if (!o.isPlayer && o.life == Life.Up && Vector3.Distance(o.Position, me.Position) > 30) Stay = false;
        calm = Director.Danger ? 0 : calm + dt;
        if (Busy) return;
        if (Time.time < until) { Choose(me, want); return; }
        for (int i = 0; i < replies.Count; i++)
        {
            var r = replies[i];
            if (Time.time < r.at) continue;
            replies.RemoveAt(i);
            if (r.who != null && Say(r.who, r.what) > 0) { busy += 0.2f; return; }
            i--;
        }
        if (replies.Count > 0 || Open) return;
        if (scene == null && story.Count > 0) { scene = story.Dequeue(); step = 0; }
        if (scene != null)
        {
            bool lost = false, down = false;
            for (int i = step; i < scene.Count; i++)
            {
                var o = Survivor.All.Find(q => q.id == scene[i].Key);
                lost |= o != null && !o.Alive;
                down |= o != null && o.life == Life.Down;
            }
            if (lost || step >= scene.Count) { scene = null; return; }
            if (down || (calm < 1.2f && !Game.ElevatorCalled)) return;
            var t = scene[step++];
            var teller = Survivor.All.Find(q => q.id == t.Key);
            if (teller == null) return;
            Speak(teller, t.Value);
            busy += 0.35f;
            return;
        }
        if (calm < 6 || (shy -= dt) > 0) return;
        var near = Near(me);
        if (near == null || known[near.id] || Vector3.Distance(near.Position, me.Position) > 6) return;
        shy = 18;
        Say(near, "meet");
    }
}
