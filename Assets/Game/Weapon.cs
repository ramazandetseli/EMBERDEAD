using UnityEngine;

public class WeaponDef
{
    public string model, title, sound;
    public int mag, pellets = 1, reserve;
    public float damage, interval, reload, spread, kick, range = 90;
    public bool auto, perShell;
    public Vector3 gripR, gripL, muzzle, view;

    public static readonly WeaponDef Pistol = new WeaponDef
    {
        model = "pistol", title = "TABANCA", sound = "pistol", mag = 15, damage = 30, interval = 0.15f, reload = 1.6f, spread = 0.9f, kick = 1.3f,
        gripR = new Vector3(0, -0.055f, -0.045f), gripL = new Vector3(-0.02f, -0.07f, -0.02f), muzzle = new Vector3(0, 0.02f, 0.16f), view = new Vector3(0.075f, -0.125f, 0.36f)
    };
    public static readonly WeaponDef Shotgun = new WeaponDef
    {
        model = "shotgun", title = "POMPALI", sound = "shotgun", mag = 8, pellets = 10, reserve = 64, damage = 21, interval = 0.82f, reload = 0.55f, spread = 3.4f, kick = 4.5f, range = 45, perShell = true,
        gripR = new Vector3(0, -0.045f, -0.13f), gripL = new Vector3(0, -0.02f, 0.31f), muzzle = new Vector3(0, 0.028f, 0.78f), view = new Vector3(0.095f, -0.125f, 0.25f)
    };
    public static readonly WeaponDef Rifle = new WeaponDef
    {
        model = "rifle", title = "TÜFEK", sound = "rifle", mag = 40, reserve = 320, damage = 33, interval = 0.095f, reload = 2.1f, spread = 1.1f, kick = 0.9f, auto = true,
        gripR = new Vector3(0, -0.07f, -0.075f), gripL = new Vector3(0, -0.012f, 0.22f), muzzle = new Vector3(0, 0.016f, 0.7f), view = new Vector3(0.095f, -0.135f, 0.24f)
    };
}

public class Weapon
{
    public WeaponDef def;
    public int ammo, reserve;
    public float ready, reloading, recoil;

    public Weapon(WeaponDef d)
    {
        def = d;
        ammo = d.mag;
        reserve = d.reserve;
    }

    public bool Infinite => def.reserve == 0;

    public void StartReload(Survivor s)
    {
        if (reloading > 0 || ammo >= def.mag || (!Infinite && reserve <= 0)) return;
        reloading = def.reload;
        Sfx.Play(def.perShell ? "shell" : "mag_out", s.Eye, 0.7f);
    }

    public void Tick(Survivor s, float dt)
    {
        ready -= dt;
        recoil = Mathf.MoveTowards(recoil, 0, dt * 9);
        if (reloading <= 0) return;
        reloading -= dt;
        if (reloading > 0) return;
        if (def.perShell)
        {
            ammo++;
            reserve--;
            if (ammo < def.mag && reserve > 0) { reloading = def.reload; Sfx.Play("shell", s.Eye, 0.7f); }
            else { Sfx.Play("pump", s.Eye, 0.8f); ready = 0.4f; }
        }
        else
        {
            int n = Infinite ? def.mag - ammo : Mathf.Min(def.mag - ammo, reserve);
            ammo += n;
            if (!Infinite) reserve -= n;
            Sfx.Play("mag_in", s.Eye, 0.8f);
        }
    }

    public void Fire(Survivor s, bool down)
    {
        if (ready > 0 || (!def.auto && !down)) return;
        if (reloading > 0)
        {
            if (!def.perShell || ammo == 0) return;
            reloading = 0;
        }
        if (ammo <= 0)
        {
            if (down) Sfx.Play("empty", s.Eye, 0.7f);
            StartReload(s);
            return;
        }
        ammo--;
        ready = def.interval;
        recoil = Mathf.Min(recoil + 1, 3);
        Sfx.Play(def.sound, s.Eye, 1, 70);
        if (def.perShell) Sfx.Delayed("pump", s.Eye, 0.35f, 0.7f);
        float spread = def.spread * (s.moving ? 1.7f : 1) * (s.crouching ? 0.6f : 1) * (1 + recoil * 0.25f);
        Vector3 muzzle = s.Muzzle;
        for (int i = 0; i < def.pellets; i++)
        {
            Vector2 r = Random.insideUnitCircle * spread;
            Vector3 dir = Quaternion.Euler(s.pitch + r.y, s.yaw + r.x, 0) * Vector3.forward;
            Shoot(s, muzzle, dir, i);
        }
        s.OnShot();
        Fx.Muzzle(muzzle, s.AimDir, s.isPlayer);
        Director.Noise(s.Position, 32);
    }

    void Shoot(Survivor s, Vector3 muzzle, Vector3 dir, int index)
    {
        Vector3 from = s.Eye;
        float dmg = def.damage, left = def.range;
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
            Fx.Impact(hit.point, hit.normal, hit.collider);
            if (index == 0 || index % 3 == 0) Fx.Tracer(muzzle, hit.point);
            return;
        }
    }
}
