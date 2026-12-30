using System.Collections.Generic;
using UnityEngine;

public abstract class Usable : MonoBehaviour
{
    public static readonly List<Usable> All = new List<Usable>();
    public abstract string Prompt(Survivor s);
    public abstract void Use(Survivor s);
    protected virtual void OnEnable() => All.Add(this);
    protected virtual void OnDisable() => All.Remove(this);
    public virtual Vector3 Point => transform.position + Vector3.up * 0.1f;

    public static Usable Looked(Survivor s)
    {
        Usable best = null;
        float score = 0;
        foreach (var u in All)
        {
            Vector3 d = u.Point - s.Eye;
            float m = d.magnitude;
            if (m > 3.2f) continue;
            float along = Vector3.Dot(d, s.AimDir), off = Mathf.Sqrt(Mathf.Max(0, m * m - along * along));
            if (along < 0.15f || off > 0.85f + (m < 1.7f ? 0.35f : 0)) continue;
            float k = 2 - off + (3.2f - m) * 0.15f;
            if (k > score && u.Prompt(s) != null) { score = k; best = u; }
        }
        if (best != null) return best;
        float close = 1.5f;
        foreach (var u in All)
        {
            Vector3 d = u.Point - s.Position;
            float up = d.y;
            d.y = 0;
            if (d.magnitude < close && up > -0.6f && up < 2 && u.Prompt(s) != null) { close = d.magnitude; best = u; }
        }
        return best;
    }

    public static void Try(Survivor s)
    {
        var u = Looked(s);
        if (u == null) return;
        var old = s.primary;
        u.Use(s);
        Net.Used(u, s, old);
    }
}
