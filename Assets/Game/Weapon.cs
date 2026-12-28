using UnityEngine;

public class Cue
{
    public float at;
    public string set;
    public bool dry;
    public float volume;

    public Cue(float at, string set, float volume = 0.75f, bool dry = false)
    {
        this.at = at;
        this.set = set;
        this.volume = volume;
        this.dry = dry;
    }
}

public class WeaponDef
{
    public string model, title, audio;
    public int mag, pellets = 1, reserve;
    public float damage, interval, reload, spread, range = 90;
    public bool auto, perShell, dot;
    public Vector3 gripR, gripL, muzzle, view, port;
    public float loud = 1, noise, bloom, aimSpread, up, side, bias, settle, settleDelay, draw, raise, aimTime, aimMove, weight, aimFov, sightY, sightZ;
    public Cue[] cues;

    public static readonly WeaponDef Pistol = new WeaponDef
    {
        model = "pistol", title = "TABANCA", audio = "pistol", mag = 15, damage = 30, interval = 0.15f, reload = 1.7f, spread = 0.95f,
        gripR = new Vector3(0, -0.055f, -0.045f), gripL = new Vector3(-0.02f, -0.07f, -0.02f), muzzle = new Vector3(0, 0.02f, 0.16f), view = new Vector3(0.075f, -0.125f, 0.36f), port = new Vector3(0.012f, 0.035f, 0.04f),
        loud = 0.88f, noise = 42, bloom = 0.4f, aimSpread = 0.4f, up = 1.55f, side = 0.5f, bias = 0.15f, settle = 9, settleDelay = 0.07f, draw = 0.34f, raise = 0.16f, aimTime = 0.16f, aimMove = 0.82f, weight = 0.35f, aimFov = 53, sightY = 0.046f, sightZ = 0.38f,
        cues = new[] { new Cue(0.16f, "pistol_mag_out"), new Cue(0.4f, "pouch_pistol", 0.5f), new Cue(0.64f, "pistol_mag_in", 0.85f), new Cue(0.85f, "pistol_bolt_release", 0.85f, true) }
    };
    public static readonly WeaponDef Shotgun = new WeaponDef
    {
        model = "shotgun", title = "POMPALI", audio = "shotgun", mag = 8, pellets = 10, reserve = 80, damage = 21, interval = 0.86f, reload = 0.56f, spread = 3.1f, range = 45, perShell = true,
        gripR = new Vector3(0, -0.045f, -0.13f), gripL = new Vector3(0, -0.02f, 0.31f), muzzle = new Vector3(0, 0.028f, 0.78f), view = new Vector3(0.095f, -0.125f, 0.25f), port = new Vector3(0.02f, 0.015f, 0.08f),
        loud = 1, noise = 60, bloom = 0.35f, aimSpread = 0.84f, up = 6.2f, side = 1.5f, bias = 0.3f, settle = 5.2f, settleDelay = 0.12f, draw = 0.55f, raise = 0.27f, aimTime = 0.27f, aimMove = 0.68f, weight = 1, aimFov = 54, sightY = 0.054f, sightZ = 0.24f,
        cues = new[] { new Cue(0.5f, "shotgun_shell_in", 0.8f) }
    };
    public static readonly WeaponDef Rifle = new WeaponDef
    {
        model = "rifle", title = "TÜFEK", audio = "rifle", mag = 40, reserve = 400, damage = 33, interval = 0.095f, reload = 2.25f, spread = 1.05f, auto = true, dot = true,
        gripR = new Vector3(0, -0.07f, -0.075f), gripL = new Vector3(0, -0.012f, 0.22f), muzzle = new Vector3(0, 0.016f, 0.7f), view = new Vector3(0.095f, -0.135f, 0.24f), port = new Vector3(0.02f, 0.02f, 0.06f),
        loud = 0.95f, noise = 54, bloom = 0.27f, aimSpread = 0.26f, up = 0.82f, side = 0.46f, bias = 0.5f, settle = 6.5f, settleDelay = 0.11f, draw = 0.5f, raise = 0.23f, aimTime = 0.22f, aimMove = 0.7f, weight = 0.8f, aimFov = 46, sightY = 0.08f, sightZ = 0.22f,
        cues = new[] { new Cue(0.13f, "rifle_mag_out"), new Cue(0.36f, "pouch_rifle", 0.5f), new Cue(0.62f, "rifle_mag_in", 0.85f), new Cue(0.83f, "rifle_bolt_release", 0.9f, true) }
    };
}

public class Weapon
{
    public WeaponDef def;
    public int ammo, reserve;
    public float ready, reloading, heat, pump, jolt;
    public bool quiet, dry;
    public readonly Recoil recoil = new Recoil();
    int cue;
    bool pumped;

    public Weapon(WeaponDef d)
    {
        def = d;
        ammo = d.mag;
        reserve = d.reserve;
    }

    public bool Infinite => def.reserve == 0;
    public float Progress => reloading > 0 ? 1 - reloading / def.reload : 0;
    public float Noise => quiet ? 13 : def.noise;

    public void StartReload(Survivor s)
    {
        if (reloading > 0 || ready > 0.05f || ammo >= def.mag || (!Infinite && reserve <= 0)) return;
        dry = ammo == 0;
        reloading = def.reload;
        cue = 0;
        Sfx.Own(s, def.perShell ? "pouch_rifle" : "inspect_" + def.audio, 0.4f, 10);
    }

    public void Cancel(Survivor s)
    {
        if (reloading <= 0) return;
        reloading = 0;
        ready = Mathf.Max(ready, 0.12f);
        Sfx.Own(s, "inspect_" + def.audio, 0.45f, 10);
        if (def.perShell && dry && ammo > 0) Rack(s);
    }

    void Rack(Survivor s)
    {
        pump = 0.46f;
        pumped = true;
        ready = Mathf.Max(ready, 0.46f);
    }

    public void Tick(Survivor s, float dt)
    {
        ready -= dt;
        jolt = Mathf.MoveTowards(jolt, 0, dt * 6);
        heat = Mathf.MoveTowards(heat, 0, dt * (ready > -0.1f ? 3.5f : 8));
        if (pump > 0)
        {
            float before = pump;
            pump -= dt;
            if (before > 0.38f && pump <= 0.38f) { Sfx.Own(s, "shotgun_pump_back", 0.8f, 26); if (!pumped) Fx.Casing(s.PortPoint, s.AimRight, s.Position, true); }
            if (before > 0.2f && pump <= 0.2f) { Sfx.Own(s, "shotgun_pump_forward", 0.85f, 26); jolt = 0.6f; }
        }
        if (reloading <= 0) return;
        reloading -= dt;
        float k = 1 - reloading / def.reload;
        while (cue < def.cues.Length && k >= def.cues[cue].at)
        {
            var c = def.cues[cue++];
            if (c.dry && !dry) continue;
            Sfx.Own(s, c.set, c.volume, 16);
            jolt = c.volume;
        }
        if (reloading > 0) return;
        cue = 0;
        if (def.perShell)
        {
            ammo++;
            if (s.isPlayer) reserve--;
            if (ammo < def.mag && reserve > 0) { reloading = def.reload; return; }
            if (dry) { pumped = true; pump = 0.46f; ready = 0.46f; }
            else ready = 0.2f;
        }
        else
        {
            int n = Infinite ? def.mag - ammo : Mathf.Min(def.mag - ammo, reserve);
            ammo += n;
            if (!Infinite && s.isPlayer) reserve -= n;
        }
    }

    public bool Fire(Survivor s, bool down)
    {
        if (ready > 0 || (!def.auto && !down)) return false;
        if (reloading > 0)
        {
            if (!def.perShell || ammo == 0) return false;
            Cancel(s);
            return false;
        }
        if (ammo <= 0)
        {
            if (down) Sfx.Own(s, def.audio + "_dry", 0.8f, 12);
            StartReload(s);
            ready = Mathf.Max(ready, 0.2f);
            return true;
        }
        var stance = s.Stance;
        float spread = Handling.Spread(def, stance);
        ammo--;
        ready = def.interval;
        heat = Mathf.Min(heat + 1, 8);
        Vector3 muzzle = s.Muzzle;
        Sfx.Shot(s, this, muzzle);
        if (def.perShell) { pump = 0.46f + 0.14f; pumped = false; }
        else Fx.Casing(s.PortPoint, s.AimRight, s.Position, false);
        for (int i = 0; i < def.pellets; i++)
        {
            Vector2 r = Random.insideUnitCircle * spread;
            Vector3 dir = Quaternion.Euler(s.pitch + r.y, s.yaw + r.x, 0) * Vector3.forward;
            Shoot(s, muzzle, dir, i);
        }
        recoil.Shot(def, Handling.Kick(stance) * (quiet ? 0.8f : 1));
        s.OnShot();
        Fx.Muzzle(muzzle, s.AimDir, s.isPlayer, quiet);
        Director.Noise(s.Position, Noise, s);
        return true;
    }

    void Shoot(Survivor s, Vector3 muzzle, Vector3 dir, int index)
    {
        Vector3 from = s.Eye;
        float dmg = def.damage * (quiet ? 0.9f : 1), left = def.range;
        for (int pass = 0; pass < 3; pass++)
        {
            if (!Physics.Raycast(from, dir, out var hit, left, Layers.Shoot, QueryTriggerInteraction.Collide))
            {
                if (index == 0) Fx.Tracer(muzzle, from + dir * left);
                return;
            }
            var zone = hit.collider.GetComponent<HitZone>();
            if (zone != null)
            {
                float fall = Mathf.Lerp(1, def.perShell ? 0.25f : 0.6f, Mathf.Clamp01(hit.distance / def.range * 1.6f));
                zone.owner.Hurt(dmg * zone.mult * fall, hit.point, dir, s, zone.mult > 1.5f);
                dmg *= 0.55f;
                left -= hit.distance;
                from = hit.point + dir * 0.55f;
                if (index == 0 && pass == 0) Fx.Tracer(muzzle, hit.point);
                if (left <= 0) return;
                continue;
            }
            var barrel = hit.collider.GetComponentInParent<FuelBarrel>();
            if (barrel != null) barrel.Hurt(dmg);
            Fx.Impact(hit, dir, Surface.Of(hit), index % 3 == 0);
            if (index == 0 || index % 3 == 0) Fx.Tracer(muzzle, hit.point);
            return;
        }
    }
}
