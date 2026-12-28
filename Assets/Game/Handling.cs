using UnityEngine;

public struct Stance
{
    public float speed, unsteady, heat, stamina, aim;
    public bool crouch, air, down;
}

public static class Handling
{
    public const float Sneak = 1.5f, Crouch = 1.9f, Jog = 3.9f, Sprint = 5.9f;

    public static float Move(float speed) => speed < 0.25f ? 1 : 1 + 0.42f * Mathf.Min(speed, Jog) + Mathf.Max(0, speed - Jog) * 1.7f;

    public static float Spread(WeaponDef d, Stance s)
    {
        float a = d.spread * Move(s.speed) * (s.crouch ? 0.68f : 1) * (s.down ? 1.7f : 1);
        a += (1 - s.stamina) * 0.7f;
        a += s.heat * d.bloom * (s.crouch ? 0.75f : 1);
        a *= Mathf.Lerp(1, d.aimSpread, s.aim);
        a += s.unsteady * Mathf.Lerp(3.4f, 1.6f, s.aim);
        if (s.air) a += 5.5f;
        return Mathf.Min(a, 13);
    }

    public static float Kick(Stance s) => (s.crouch ? 0.76f : 1) * Mathf.Lerp(1, 0.82f, s.aim) * (1 + Mathf.Clamp01(s.speed / Jog) * 0.35f) * (s.air ? 1.5f : 1) * (s.down ? 1.25f : 1);

    public static Vector2 Sway(float t, Stance s)
    {
        float a = Mathf.Lerp(0.34f, 0.13f, s.aim) * (s.crouch ? 0.6f : 1) * (1 + (1 - s.stamina) * 2.6f + s.unsteady * 1.5f + Mathf.Clamp01(s.speed / Jog) * 0.8f);
        float rate = 1 + (1 - s.stamina) * 0.9f;
        return new Vector2(Mathf.Sin(t * 1.55f * rate) * 0.8f + Mathf.Sin(t * 0.61f) * 0.4f, Mathf.Sin(t * 0.83f * rate + 1) + Mathf.Sin(t * 0.37f) * 0.5f) * a;
    }
}

public class Recoil
{
    public Vector2 target, view;
    float drift, wait;

    public void Shot(WeaponDef d, float scale)
    {
        drift = Mathf.Clamp(drift + Random.Range(-0.55f, 0.55f) + d.bias * 0.12f, -1, 1);
        target.x += d.up * Random.Range(0.86f, 1.14f) * scale;
        target.y += d.side * (drift * 0.75f + Random.Range(-0.35f, 0.35f)) * scale;
        target.x = Mathf.Min(target.x, d.up * 7);
        wait = d.settleDelay;
    }

    public Vector2 Tick(WeaponDef d, float dt)
    {
        wait -= dt;
        Vector2 keep = Vector2.zero;
        if (wait <= 0)
        {
            Vector2 next = target * Mathf.Exp(-d.settle * dt);
            keep = (target - next) * 0.2f;
            target = next;
            drift = Mathf.MoveTowards(drift, 0, dt * 2);
        }
        view = Vector2.Lerp(view, target, 1 - Mathf.Exp(-32 * dt));
        return keep;
    }
}
