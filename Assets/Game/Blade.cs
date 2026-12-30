using UnityEngine;

public static class Blade
{
    public const float Out = 0.3f, Through = 0.56f, Rest = 0.62f;

    public static float Arc(float swing)
    {
        float u = Mathf.InverseLerp(Out, Through, swing);
        return u * u * (2.1f - 1.1f * u);
    }

    public static void Tick(Survivor s, Weapon w, int want, float dt)
    {
        var d = w.def;
        w.rest += dt;
        if (w.swing >= 0)
        {
            w.rest = 0;
            if (w.bite > 0) { Bite(s, w, dt); return; }
            if (w.yank > 0) { w.yank -= dt; w.hold = Mathf.MoveTowards(w.hold, 0, dt * 7); return; }
            w.hold = Mathf.MoveTowards(w.hold, w.drag > 0 ? 0.55f : 0, dt * (w.drag > 0 ? 14 : 8));
            float rate = w.drag > 0 ? 0.3f : 1;
            w.drag -= dt;
            float before = w.swing, len = (w.heavy ? d.heavyTime : d.interval) * Mathf.Lerp(1.45f, 1, Mathf.InverseLerp(0, 0.35f, s.stamina));
            w.swing += dt / len * rate;
            if (before < 0.2f && w.swing >= 0.2f) Lunge(s, d);
            if (before < 0.27f && w.swing >= 0.27f)
            {
                Sfx.Own(s, w.heavy || d.weight > 0.8f ? "heavy_swing" : "blade_swing", w.heavy ? 0.9f : 0.75f, 16, d.weight > 0.8f ? 0.88f : 1);
                Sfx.Own(s, "step_cloth", 0.25f, 7);
                Director.Noise(s.Position, w.heavy ? 8 : 5, s);
            }
            if (w.swing > Out && before < Through) Cut(s, w, Arc(before), Arc(w.swing));
            if (w.bite > 0) return;
            if (w.swing < 1 && (want == 0 || w.swing < 0.82f)) return;
            w.swing = -1;
        }
        w.hold = 0;
        if (want == 0 || w.ready > 0) return;
        w.combo = w.rest > 0.9f ? 0 : w.combo + 1;
        w.heavy = want == 2;
        w.swing = 0;
        w.end = 1;
        w.bite = w.yank = w.drag = 0;
        w.blocked = false;
        w.victim = null;
        w.struck.Clear();
        s.Tire(d.tire * (w.heavy ? 1.7f : 1));
    }

    static void Lunge(Survivor s, WeaponDef d)
    {
        if (s.Airborne || s.cmd.move.y < -0.2f || s.holder != null) return;
        Vector3 fwd = Quaternion.Euler(0, s.yaw, 0) * Vector3.forward;
        foreach (var z in Zombie.All)
        {
            Vector3 to = z.transform.position - s.Position;
            to.y = 0;
            float far = to.magnitude;
            if (z.dead || far < 1.15f || far > d.reach + 0.9f || Vector3.Angle(fwd, to) > 28) continue;
            s.Step(to / far * 1.7f);
            return;
        }
    }

    static void Bite(Survivor s, Weapon w, float dt)
    {
        var z = w.victim;
        w.bite -= dt;
        w.hold = Mathf.MoveTowards(w.hold, 1, dt * 18);
        if (z != null) z.Pin(0.22f);
        if (w.bite > 0) return;
        w.yank = 0.15f;
        w.swing = Rest;
        if (z == null) return;
        Vector3 back = s.Position - z.transform.position;
        back.y = 0;
        z.Tug(back.normalized * (1.1f + w.def.weight));
        Fx.Blood(z.Nick, back.normalized + Vector3.up * 0.5f, false, 34);
        Sfx.Play("body_flesh", z.Nick, 0.55f, 18, 1.15f, 1);
        if (s.isPlayer) PlayerView.Jar(new Vector3(-22, Side(w) * 9, 0), new Vector3(0, 0.02f, -0.14f));
    }

    public static int Side(Weapon w) => w.combo % 2 == 0 ? 1 : -1;
    public static float Roll(Weapon w) => w.heavy ? w.def.heavyRoll : w.def.roll * -Side(w);

    static void Cut(Survivor s, Weapon w, float from, float to)
    {
        var d = w.def;
        float side = Side(w), arc = w.heavy ? d.heavyArc : d.arc;
        bool wide = Mathf.Abs(Roll(w)) > 20;
        Vector3 fwd = Quaternion.Euler(0, s.yaw, 0) * Vector3.forward, right = Quaternion.Euler(0, s.yaw, 0) * Vector3.right;
        for (int i = Zombie.All.Count - 1; i >= 0 && w.struck.Count < d.targets && w.bite <= 0; i--)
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
        if (s.isPlayer) Vision.Swipe(s, d.reach + 0.4f);
        if (w.blocked || w.struck.Count > 0 || to < 0.5f) return;
        if (!Physics.Raycast(s.Eye, s.AimDir, out var h, d.reach - 0.35f, Layers.WorldMask, QueryTriggerInteraction.Ignore)) return;
        w.blocked = true;
        w.end = Arc(w.swing);
        w.swing = Rest;
        string kind = Surface.Of(h);
        Sfx.Play(Surface.Hit(kind), h.point, 0.8f, 30, 0.95f, 2);
        if (kind == "metal" || kind == "concrete" || kind == "asphalt") Fx.Clang(h.point, h.normal);
        if (s.isPlayer) { PlayerView.Dip(0.1f); PlayerView.Jar(Spin(w, -1) * (0.7f + 0.6f * d.weight), new Vector3(0, 0.05f, -0.3f)); }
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
        bool dead = z.dead, more = w.struck.Count < d.targets && !w.heavy && Others(s, w, d);
        float bite = d.stab ? w.heavy ? d.bite : 0 : dead && !w.heavy ? 0 : more && d.weight < 0.8f ? 0 : d.bite * (dead ? 0.55f : 1);
        w.victim = z;
        if (bite > 0)
        {
            w.bite = bite * (w.heavy ? 1.25f : 1);
            w.end = Mathf.Max(0.35f, Arc(w.swing));
        }
        else w.drag = Mathf.Max(w.drag, (dead ? 0.05f : 0.075f) * (0.8f + d.weight * 0.7f));
        if (!s.isPlayer) return;
        PlayerView.Dip(w.heavy ? 0.16f : 0.06f);
        float k = (0.55f + d.weight * 0.6f) * (w.heavy ? 1.35f : 1);
        PlayerView.Jar(Spin(w, bite > 0 ? 1 : 0.5f) * k, new Vector3(0, 0, 0.12f) * k);
    }

    static bool Others(Survivor s, Weapon w, WeaponDef d)
    {
        foreach (var z in Zombie.All) if (!z.dead && !w.struck.Contains(z) && (z.transform.position - s.Position).sqrMagnitude < d.reach * d.reach) return true;
        return false;
    }

    static Vector3 Spin(Weapon w, float k)
    {
        float roll = Roll(w) * Mathf.Deg2Rad;
        return new Vector3(Mathf.Cos(roll) * 34, Mathf.Sin(roll) * 40, -Mathf.Sin(roll) * 26) * k;
    }
}
