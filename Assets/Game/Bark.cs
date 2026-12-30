using System.Collections.Generic;
using UnityEngine;

public static class Bark
{
    static readonly Dictionary<string, string> Lines = new Dictionary<string, string>
    {
        { "reload_1", "Dolduruyorum!" }, { "contact_1", "Dikkat et!" }, { "contact_2", "Eğil!" }, { "cover_1", "Koru beni!" }, { "cover_2", "Arkamı kolla!" },
        { "medic_1", "Yardım edin!" }, { "go_1", "Hadi, hadi, hadi!" }, { "grenade_1", "Patlayacak, çekilin!" }, { "kill_1", "Bunu hallettim." }, { "backup_1", "Yardım çağırın!" }
    };
    static readonly Dictionary<string, float> last = new Dictionary<string, float>();
    static readonly float[] mouth = new float[4];
    static float any;
    struct Later { public float at; public string what; public Survivor who; }
    static readonly List<Later> queue = new List<Later>();

    public static void Reset()
    {
        last.Clear();
        queue.Clear();
        any = 0;
        for (int i = 0; i < 4; i++) mouth[i] = 0;
    }

    public static void Tick()
    {
        for (int i = queue.Count - 1; i >= 0; i--)
        {
            var q = queue[i];
            if (Time.time < q.at) continue;
            queue.RemoveAt(i);
            Say(q.who, q.what, 1);
        }
    }

    public static void Any(string what, float chance, float delay = 0)
    {
        if (Random.value > chance) return;
        Survivor who = null;
        int n = 0;
        foreach (var s in Survivor.All)
            if (!s.isPlayer && !Net.Human(s.id) && s.life == Life.Up && Bank.Set("vo" + s.id + "_" + what) != null && Random.Range(0, ++n) == 0) who = s;
        if (who != null) queue.Add(new Later { at = Time.time + delay, what = what, who = who });
    }

    public static void Say(Survivor s, string what, float chance)
    {
        if (s == null || !s.Alive || Random.value > chance) return;
        float t = Time.time;
        bool urgent = what == "medic";
        if (!urgent && Talk.Busy) return;
        if (t < any || (!urgent && t < mouth[s.id]) || (last.TryGetValue(what, out var l) && t < l)) return;
        string set = "vo" + s.id + "_" + what;
        if (Bank.Set(set) == null) return;
        float pitch = Random.Range(0.98f, 1.02f);
        int id = s.isPlayer ? Sfx.Play2D(set, 0.6f, pitch) : Sfx.Speak(set, s.transform, s.Eye, 1, 70, pitch, 3);
        if (id == 0) return;
        any = t + 1.7f;
        mouth[s.id] = t + 9;
        last[what] = t + (what == "reload" ? 14 : what == "medic" ? 5 : 11);
        int k = Sfx.Clip.IndexOf('_');
        if (k > 0 && Lines.TryGetValue(Sfx.Clip.Substring(k + 1), out var line)) Hud.Subtitle(s, s.id == 0 && what == "go" ? "Yanıma gelin!" : s.id == 0 && what == "medic" ? "Fena yaralandım!" : line);
    }
}
