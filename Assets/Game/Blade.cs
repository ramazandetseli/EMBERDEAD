using UnityEngine;

public static class Blade
{
    const float Out = 0.3f, Through = 0.55f;

    public static void Tick(Survivor s, Weapon w, int want, float dt)
    {
        var d = w.def;
        w.rest += dt;
        if (w.swing >= 0)
        {
            w.rest = 0;
            if (w.stick > 0) { w.stick -= dt; return; }
            float before = w.swing, len = (w.heavy ? d.heavyTime : d.interval) * Mathf.Lerp(1.45f, 1, Mathf.InverseLerp(0, 0.35f, s.stamina));
            w.swing += dt / len;
            if (before < 0.24f && w.swing >= 0.24f)
            {
                Sfx.Own(s, w.heavy || d.weight > 0.8f ? "heavy_swing" : "blade_swing", w.heavy ? 0.9f : 0.75f, 16, d.weight > 0.8f ? 0.88f : 1);
                Sfx.Own(s, "step_cloth", 0.25f, 7);
                Director.Noise(s.Position, w.heavy ? 8 : 5, s);
            }
            if (w.swing > Out && before < Through) Cut(s, w, Mathf.InverseLerp(Out, Through, before), Mathf.InverseLerp(Out, Through, w.swing));
            if (w.swing < 1 && (want == 0 || w.swing < 0.8f)) return;
            w.swing = -1;
        }
        if (want == 0 || w.ready > 0) return;
        w.combo = w.rest > 0.9f ? 0 : w.combo + 1;
        w.heavy = want == 2;
        w.swing = 0;
        w.stick = 0;
        w.blocked = false;
        w.struck.Clear();
        s.Tire(d.tire * (w.heavy ? 1.7f : 1));
    }

    public static int Side(Weapon w) => w.combo % 2 == 0 ? 1 : -1;
    public static float Roll(Weapon w) => w.heavy ? w.def.heavyRoll : w.def.roll * -Side(w);

    static void Cut(Survivor s, Weapon w, float from, float to)
    {
        var d = w.def;
        float side = Side(w), arc = w.heavy ? d.heavyArc : d.arc;
        bool wide = Mathf.Abs(Roll(w)) > 20;
        Vector3 fwd = Quaternion.Euler(0, s.yaw, 0) * Vector3.forward, right = Quaternion.Euler(0, s.yaw, 0) * Vector3.right;
        for (int i = Zombie.All.Count - 1; i >= 0 && w.struck.Count < d.targets; i--)
        {
            var z = Zombie.All[i];
            if (z.dead || w.struck.Contains(z)) continue;
            Vector3 to3 = z.transform.position - s.Position;
            float up = to3.y;
            to3.y = 0;
            float far = to3.magnitude;
            if (far > d.reach + 0.25f || Mathf.Abs(up) > 1.7f) continue;
            float turn = Vector3.SignedAngle(fwd, to3, Vector3.up), at = Mathf.InverseLerp(arc, -arc, turn * side);
            if (Mathf.Abs(turn) > arc + (far < 0.9f ? 25 : 8) || (wide ? at > to : to < 0.45f)) continue;
            if (!Layers.Clear(s.Eye, z.AimPoint)) continue;
            w.struck.Add(z);
            Land(s, w, z, to3 / Mathf.Max(0.01f, far), far, side, wide, right);
        }
        if (w.blocked || w.struck.Count > 0 || to < 0.5f) return;
        if (!Physics.Raycast(s.Eye, s.AimDir, out var h, d.reach - 0.35f, Layers.WorldMask, QueryTriggerInteraction.Ignore)) return;
        w.blocked = true;
        w.stick = 0.07f;
        string kind = Surface.Of(h);
        Sfx.Play(Surface.Hit(kind), h.point, 0.8f, 30, 0.95f, 2);
        if (kind == "metal" || kind == "concrete" || kind == "asphalt") Fx.Clang(h.point, h.normal);
        if (s.isPlayer) PlayerView.Dip(0.14f);
    }

    static void Land(Survivor s, Weapon w, Zombie z, Vector3 dir, float far, float side, bool wide, Vector3 right)
    {
        var d = w.def;
        float y = s.Eye.y - Mathf.Tan(s.pitch * Mathf.Deg2Rad) * far - (wide ? 0.25f : 0.06f);
        y = Mathf.Clamp(y, z.transform.position.y + 0.12f, z.HeadPoint.y + 0.05f);
        Vector3 at = new Vector3(z.transform.position.x, y, z.transform.position.z) - dir * 0.17f + right * (wide ? side * 0.15f : 0);
        bool head = y > z.AimPoint.y + 0.02f && Vector3.Distance(new Vector3(z.HeadPoint.x, y, z.HeadPoint.z), z.transform.position + Vector3.up * (y - z.transform.position.y)) < 0.8f;
        Vector3 blow = wide ? (dir * 0.55f - right * side * 0.8f).normalized : (dir * 0.8f + Vector3.down * 0.45f).normalized;
        float dmg = d.damage * (w.heavy ? d.heavyHit : 1) * (head ? 1.9f : 1) * Mathf.Lerp(0.7f, 1, Mathf.InverseLerp(0, 0.2f, s.stamina)) * (w.struck.Count > 1 ? 0.8f : 1);
        z.Hurt(dmg, at, blow, s, head, d);
        w.stick = Mathf.Max(w.stick, z.dead ? 0.075f : 0.055f) * (w.heavy ? 1.3f : 1);
        if (s.isPlayer) PlayerView.Dip(w.heavy ? 0.2f : 0.1f);
    }
}
