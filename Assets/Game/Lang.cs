using System.Collections.Generic;
using UnityEngine;

public static class Lang
{
    static Dictionary<string, string> words;
    static bool en;

    public static bool En
    {
        get => en;
        set { en = value; PlayerPrefs.SetInt("english", value ? 1 : 0); }
    }

    public static string Code => en ? "en" : "tr";

    public static void Load()
    {
        en = PlayerPrefs.GetInt("english", 0) == 1;
        words = new Dictionary<string, string>();
        foreach (var p in Rows("arayuz", 2)) words[p[0]] = p[1];
    }

    public static string T(string s) => en && s != null && words != null && words.TryGetValue(s, out var t) ? t : s;
    public static string F(string s, params object[] a) => string.Format(T(s), a);

    public static List<string[]> Rows(string file, int columns)
    {
        var rows = new List<string[]>();
        var t = Resources.Load<TextAsset>("Metin/" + file);
        if (t == null) { Debug.LogWarning("Metin bulunamadı: " + file); return rows; }
        foreach (var raw in t.text.Split('\n'))
        {
            var l = raw.Trim().TrimStart('\uFEFF');
            if (l.Length == 0 || l[0] == '#') continue;
            var p = l.Split('|');
            if (p.Length != columns) { Debug.LogWarning(file + " satırı bozuk: " + l); continue; }
            for (int i = 0; i < p.Length; i++) p[i] = p[i].Trim();
            rows.Add(p);
        }
        return rows;
    }
}
