using System.Collections.Generic;
using UnityEngine;

public class Arrow : Usable
{
    static readonly List<Arrow> live = new List<Arrow>();
    const float Speed = 62, Drop = 6.5f;
    Survivor owner;
    Vector3 v;
    float left = 4, dmg;
    bool stuck;
    Zombie last;

    public static void Shoot(Survivor s, WeaponDef d, Vector3 muzzle)
    {
        var g = Bank.Has("ok") ? Bank.Make("ok", null) : new GameObject("ok");
        foreach (var r in g.GetComponentsInChildren<Renderer>()) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        Layers.Set(g, Layers.Item);
        var a = g.AddComponent<Arrow>();
        Vector2 off = Random.insideUnitCircle * Handling.Spread(d, s.Stance);
        a.owner = s;
        a.dmg = d.damage;
        a.v = Quaternion.Euler(s.pitch + off.y, s.yaw + off.x, 0) * Vector3.forward * Speed;
        a.transform.SetPositionAndRotation(s.Eye + a.v * 0.006f, Quaternion.LookRotation(a.v));
        live.Add(a);
        if (live.Count > 24 && live[0] != null) Destroy(live[0].gameObject);
    }

    void OnDestroy() => live.Remove(this);

    public override string Prompt(Survivor s) => stuck && last == null && s.primary != null && s.primary.def.sort == Sort.Bolt ? "Oku al" : null;

    public override void Use(Survivor s)
    {
        if (Prompt(s) == null) return;
        s.primary.reserve++;
        Sfx.Own(s, "pickup", 0.5f, 10, 1.2f);
        Destroy(gameObject);
    }

    void Update()
    {
        if (Game.State != GameState.Playing) return;
        float dt = Time.deltaTime;
        left -= dt;
        if (stuck)
        {
            if (left <= 0) { Destroy(gameObject); return; }
            if (last == null && owner != null && (owner.Position - transform.position).sqrMagnitude < 1.7f) Use(owner);
            return;
        }
        if (left <= 0) { Destroy(gameObject); return; }
        v += Vector3.down * Drop * dt;
        float go = v.magnitude * dt;
        Vector3 dir = v.normalized, from = transform.position;
        for (int pass = 0; pass < 3 && go > 0; pass++)
        {
            if (!Physics.Raycast(from, dir, out var hit, go, Layers.Shoot, QueryTriggerInteraction.Collide)) break;
            var zone = hit.collider.GetComponent<HitZone>();
            if (zone != null)
            {
                var z = zone.owner;
                if (z.fake) z.Vanish();
                else if (z != last)
                {
                    bool was = z.dead;
                    z.Hurt(dmg * zone.mult, hit.point, dir, owner, zone.mult > 1.5f);
                    if (!was) { z.Nail(1.2f); Stick(z, dir); return; }
                }
                from = hit.point + dir * 0.5f;
                go -= hit.distance + 0.5f;
                continue;
            }
            var barrel = hit.collider.GetComponentInParent<FuelBarrel>();
            if (barrel != null) barrel.Hurt(40);
            string kind = Surface.Of(hit);
            Sfx.Play(Surface.Hit(kind), hit.point, 0.7f, 26, 1.15f, 1);
            Director.Noise(hit.point, 5, null);
            if (kind == "metal" || kind == "concrete" || kind == "asphalt" || kind == "tile") { Fx.Clang(hit.point, hit.normal); if (Random.value < 0.35f) { Destroy(gameObject); return; } }
            transform.SetPositionAndRotation(hit.point + dir * 0.05f, Quaternion.LookRotation(dir));
            stuck = true;
            left = 90;
            return;
        }
        transform.position += v * dt;
        transform.rotation = Quaternion.LookRotation(v);
    }

    void Stick(Zombie z, Vector3 dir)
    {
        stuck = true;
        last = z;
        left = 30;
        transform.SetPositionAndRotation(z.Nick + dir * 0.16f, Quaternion.LookRotation(dir));
        transform.SetParent(z.NickBone, true);
    }
}

public class Flames : MonoBehaviour
{
    class Patch { public Vector3 at; public float life, tick, size; }
    static Flames I;
    readonly List<Patch> patches = new List<Patch>();
    Light glow;
    float hot;

    static Flames Get()
    {
        if (I != null) return I;
        I = new GameObject("alevler").AddComponent<Flames>();
        I.glow = I.gameObject.AddComponent<Light>();
        I.glow.type = LightType.Point;
        I.glow.range = 13;
        I.glow.color = new Color(1, 0.52f, 0.17f);
        I.glow.intensity = 0;
        return I;
    }

    public static void Spray(Survivor s, Weapon w, Vector3 muzzle)
    {
        var me = Get();
        float range = w.def.range, far = Physics.Raycast(s.Eye, s.AimDir, out var hit, range, Layers.WorldMask, QueryTriggerInteraction.Ignore) ? hit.distance : range;
        Vector3 to = (s.Eye + s.AimDir * Mathf.Max(1.2f, far) - muzzle).normalized;
        Fx.Stream(muzzle, to, far, s.Moving);
        me.hot = 1;
        me.transform.position = muzzle + to * Mathf.Min(2.4f, far * 0.6f) + Vector3.up * 0.3f;
        if (s.isPlayer) Vision.Swipe(s, range);
        for (int i = Zombie.All.Count - 1; i >= 0; i--)
        {
            var z = Zombie.All[i];
            Vector3 d = z.AimPoint - s.Eye;
            float m = d.magnitude;
            if (m > far + 0.8f || Vector3.Angle(d, s.AimDir) > (m < 1.6f ? 42 : m < 3.5f ? 22 : 13) || !Layers.Clear(s.Eye, z.AimPoint)) continue;
            z.Scorch(w.def.damage * Mathf.Lerp(1, 0.55f, m / range), d / Mathf.Max(0.01f, m), s);
        }
        if (far >= range || Random.value > 0.4f) return;
        var barrel = hit.collider.GetComponentInParent<FuelBarrel>();
        if (barrel != null) barrel.Hurt(12);
        me.Spot(hit.point + hit.normal * 0.05f, hit.normal.y > 0.5f ? 1 : 0.55f);
    }

    public static void Echo(Vector3 muzzle, Vector3 dir, float range)
    {
        var me = Get();
        float far = Physics.Raycast(muzzle - dir * 0.4f, dir, out var hit, range, Layers.WorldMask, QueryTriggerInteraction.Ignore) ? hit.distance : range;
        Fx.Stream(muzzle, dir, far, Vector3.zero);
        me.hot = 1;
        me.transform.position = muzzle + dir * Mathf.Min(2.4f, far * 0.6f) + Vector3.up * 0.3f;
        if (far < range && Random.value < 0.4f) me.Spot(hit.point + hit.normal * 0.05f, hit.normal.y > 0.5f ? 1 : 0.55f);
    }

    void Spot(Vector3 at, float size)
    {
        foreach (var p in patches)
            if ((p.at - at).sqrMagnitude < 0.36f) { p.life = Mathf.Min(6, p.life + 0.7f); return; }
        if (patches.Count > 15) patches.RemoveAt(0);
        patches.Add(new Patch { at = at, life = 3.5f * size, size = size });
    }

    void Update()
    {
        float dt = Time.deltaTime;
        if (Game.State != GameState.Playing) return;
        hot = Mathf.MoveTowards(hot, 0, dt * 5);
        glow.intensity = hot * (7 + 4 * Mathf.PerlinNoise(Time.time * 17, 3));
        glow.enabled = hot > 0.01f;
        for (int i = patches.Count - 1; i >= 0; i--)
        {
            var p = patches[i];
            p.life -= dt;
            if (p.life <= 0) { patches.RemoveAt(i); continue; }
            if (Random.value < dt * 13) Fx.Flame(p.at + Random.insideUnitSphere * 0.25f * p.size, 1, 1.3f * p.size * Mathf.Clamp01(p.life));
            p.tick -= dt;
            if (p.tick > 0) continue;
            p.tick = 0.4f;
            if (!Net.Guest) foreach (var z in Zombie.All) if (!z.dead && (z.transform.position - p.at).sqrMagnitude < 1.1f) z.Ignite(2.5f);
            foreach (var s in Survivor.All) if (s.Alive && !s.remote && (s.Position - p.at).sqrMagnitude < 0.55f) s.Hurt(3, p.at);
        }
    }
}

public static class Special
{
    public static void Sound(Survivor s, Weapon w, Vector3 muzzle)
    {
        switch (w.def.sort)
        {
            case Sort.Bolt:
                Sfx.Own(s, "blade_swing", 0.9f, 20, 1.55f);
                Sfx.Own(s, "hit_wood", 0.5f, 16, 1.5f);
                Sfx.Own(s, "rifle_bolt_release", 0.6f, 14, 0.85f);
                break;
            case Sort.Nail:
                Sfx.Own(s, "pistol_quiet", 0.85f, 26, 1.28f);
                Sfx.Own(s, "hit_metal", 0.22f, 14, 1.5f);
                break;
            case Sort.Long:
                if (s.isPlayer) { Sfx.Play2D("av_shot", 1); Sfx.Play2D("rifle_tail_" + Sfx.Room.ToString().ToLower(), 0.4f, 0.85f); }
                else Sfx.Play(Vector3.Distance(muzzle, PlayerView.Cam.transform.position) < 40 ? "av_shot" : "av_far", muzzle, 1, 320, 1, 3);
                break;
            case Sort.Flame:
                if (w.loop == null) { w.loop = Sfx.Loop("loop_alev", muzzle, 0.9f, s.isPlayer ? 0 : 34, Bus.Effect, s.transform); Sfx.Own(s, "alev_ates", 0.8f, 26); }
                break;
            case Sort.Drill:
                if (w.loop == null) { w.loop = Sfx.Loop("loop_generator", muzzle, 0.8f, s.isPlayer ? 0 : 34, Bus.Effect, s.transform); if (w.loop != null) w.loop.pitch = 1.75f; Sfx.Own(s, "rifle_charge", 0.6f, 14, 0.7f); }
                break;
        }
    }

    public static void Hush(Weapon w)
    {
        if (w == null || w.loop == null) return;
        Sfx.End(w.loop);
        w.loop = null;
    }

    public static void Grind(Survivor s, Weapon w)
    {
        var d = w.def;
        Vector3 fwd = Quaternion.Euler(0, s.yaw, 0) * Vector3.forward;
        Zombie best = null;
        float near = d.range;
        foreach (var z in Zombie.All)
        {
            Vector3 to = z.transform.position - s.Position;
            float up = Mathf.Abs(to.y);
            to.y = 0;
            if (z.dead || up > 1.6f || to.magnitude > near || Vector3.Angle(fwd, to) > (to.magnitude < 0.9f ? 50 : 24) || !Layers.Clear(s.Eye, z.AimPoint)) continue;
            near = to.magnitude;
            best = z;
        }
        w.press = 0.2f;
        w.victim = best;
        if (s.isPlayer) { Vision.Swipe(s, d.range); PlayerView.Jar(new Vector3(Random.Range(-9f, 9f), Random.Range(-9f, 9f), Random.Range(-5f, 5f)) * (best != null ? 1.5f : 0.6f), Vector3.zero); }
        if (best != null)
        {
            Vector3 dir = (best.transform.position - s.Position).normalized;
            float y = Mathf.Clamp(s.Eye.y - Mathf.Tan(s.pitch * Mathf.Deg2Rad) * near - 0.12f, best.transform.position.y + 0.3f, best.HeadPoint.y);
            Vector3 at = new Vector3(best.transform.position.x, y, best.transform.position.z) - dir * 0.15f;
            best.Pin(0.3f);
            best.Hurt(d.damage, at, (dir + Random.insideUnitSphere * 0.7f).normalized, s, y > best.AimPoint.y + 0.05f, d);
            if (!best.dead) best.Pin(0.3f);
            return;
        }
        if (!Physics.Raycast(s.Eye, s.AimDir, out var hit, d.range - 0.2f, Layers.WorldMask, QueryTriggerInteraction.Ignore)) return;
        string kind = Surface.Of(hit);
        Fx.Clang(hit.point, hit.normal);
        Fx.Impact(hit, s.AimDir, kind, false);
        Sfx.Play(Surface.Hit(kind), hit.point, 0.5f, 30, Random.Range(1.1f, 1.4f), 1);
    }
}
