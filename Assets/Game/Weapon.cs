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

public enum Sort { Gun, Bolt, Long, Nail, Flame, Drill }

public class WeaponDef
{
    public Sort sort;
    public bool scope, hip;
    public string model, title, audio;
    public int mag, pellets = 1, reserve;
    public float damage, interval, reload, spread, range = 90;
    public bool auto, perShell, dot, blade, two, stab;
    public string hit;
    public int targets;
    public float reach, arc, roll, heavyTime, heavyHit, heavyArc, heavyRoll, armor, sever, tire, bite;
    public Vector3 gripR, gripL, muzzle, view, port, well, bolt;
    public float travel;
    public float loud = 1, noise, bloom, aimSpread, up, side, bias, settle, settleDelay, draw, raise, aimTime, aimMove, weight, aimFov, sightY, sightZ;
    public Cue[] cues;

    static WeaponDef Edge(string model, string title, string hit) => new WeaponDef
    {
        blade = true, model = model, title = title, audio = "blade", hit = hit, mag = 1, reserve = 1, cues = new Cue[0], muzzle = new Vector3(0, 0, 0.4f),
        settle = 8, settleDelay = 0.05f, raise = 0.14f, aimTime = 0.2f, aimMove = 1, aimFov = 54, aimSpread = 1, spread = 1, reload = 1
    };

    static WeaponDef Tune(WeaponDef d, System.Action<WeaponDef> f) { f(d); return d; }

    public static readonly WeaponDef Bicak = Tune(Edge("bicak", "BIÇAK", "blade_hit"), d =>
    {
        d.damage = 46; d.interval = 0.46f; d.reach = 1.7f; d.arc = 38; d.roll = 52; d.targets = 1; d.stab = true;
        d.heavyTime = 0.8f; d.heavyHit = 2; d.heavyArc = 24; d.armor = 0.1f; d.sever = 0.1f; d.bite = 0.17f; d.tire = 0.025f; d.weight = 0.15f; d.draw = 0.34f;
        d.muzzle = new Vector3(0, 0, 0.17f); d.gripR = new Vector3(0, 0, -0.012f); d.view = new Vector3(0.17f, -0.2f, 0.4f);
    });
    public static readonly WeaponDef Pala = Tune(Edge("pala", "PALA", "blade_hit"), d =>
    {
        d.damage = 74; d.interval = 0.6f; d.reach = 2; d.arc = 55; d.roll = 62; d.targets = 3;
        d.heavyTime = 0.98f; d.heavyHit = 1.8f; d.heavyArc = 30; d.heavyRoll = -10; d.armor = 0.3f; d.sever = 0.45f; d.bite = 0.11f; d.tire = 0.05f; d.weight = 0.45f; d.draw = 0.45f;
        d.gripR = new Vector3(0, 0, -0.012f); d.view = new Vector3(0.19f, -0.24f, 0.4f);
    });
    public static readonly WeaponDef Katana = Tune(Edge("katana", "KATANA", "blade_hit"), d =>
    {
        d.damage = 96; d.interval = 0.64f; d.reach = 2.3f; d.arc = 68; d.roll = 70; d.targets = 4; d.two = true;
        d.heavyTime = 1.02f; d.heavyHit = 1.7f; d.heavyArc = 60; d.heavyRoll = -38; d.armor = 0.35f; d.sever = 0.8f; d.tire = 0.06f; d.weight = 0.5f; d.draw = 0.6f;
        d.muzzle = new Vector3(0, 0, 0.5f); d.gripR = new Vector3(0, 0, 0.035f); d.gripL = new Vector3(0, 0, -0.105f); d.view = new Vector3(0.13f, -0.24f, 0.38f);
    });
    public static readonly WeaponDef Balta = Tune(Edge("balta", "YANGIN BALTASI", "axe_hit"), d =>
    {
        d.damage = 125; d.interval = 0.95f; d.reach = 2.15f; d.arc = 46; d.roll = 56; d.targets = 2; d.two = true;
        d.heavyTime = 1.3f; d.heavyHit = 1.9f; d.heavyArc = 28; d.heavyRoll = -6; d.armor = 1; d.sever = 0.6f; d.bite = 0.2f; d.tire = 0.09f; d.weight = 1; d.draw = 0.7f;
        d.muzzle = new Vector3(0, -0.12f, 0.47f); d.gripR = new Vector3(0, -0.004f, 0.04f); d.gripL = new Vector3(0, -0.012f, -0.2f); d.view = new Vector3(0.14f, -0.27f, 0.36f);
    });

    public static WeaponDef Named(string n) => n == "pala" ? Pala : n == "katana" ? Katana : n == "balta" ? Balta : n == "bicak" ? Bicak : null;

    public static readonly WeaponDef Pistol = new WeaponDef
    {
        model = "m1911", title = "M1911", audio = "pistol", mag = 8, damage = 44, interval = 0.19f, reload = 1.95f, spread = 0.95f,
        gripR = new Vector3(0, -0.078f, -0.012f), gripL = new Vector3(-0.02f, -0.092f, 0.012f), muzzle = new Vector3(0, -0.0143f, 0.18f), view = new Vector3(0.072f, -0.074f, 0.31f), port = new Vector3(0.0102f, -0.0131f, 0.0425f),
        well = new Vector3(-0.01f, -0.15f, -0.012f), bolt = new Vector3(-0.022f, -0.012f, 0.01f), travel = 0.045f,
        loud = 0.88f, noise = 42, bloom = 0.4f, aimSpread = 0.4f, up = 1.55f, side = 0.5f, bias = 0.15f, settle = 9, settleDelay = 0.07f, draw = 0.45f, raise = 0.2f, aimTime = 0.22f, aimMove = 0.82f, weight = 0.35f, aimFov = 47, sightY = 0.003f, sightZ = 0.42f,
        cues = new[] { new Cue(0.16f, "pistol_mag_out"), new Cue(0.4f, "pouch_pistol", 0.5f), new Cue(0.64f, "pistol_mag_in", 0.85f), new Cue(0.85f, "pistol_bolt_release", 0.85f, true) }
    };
    public static readonly WeaponDef Shotgun = new WeaponDef
    {
        model = "m870", title = "REMINGTON 870", audio = "shotgun", mag = 8, pellets = 10, reserve = 80, damage = 21, interval = 0.95f, reload = 0.64f, spread = 3.1f, range = 45, perShell = true,
        gripR = new Vector3(0, -0.09f, -0.13f), gripL = new Vector3(0, -0.052f, 0.275f), muzzle = new Vector3(0, -0.0147f, 0.64f), view = new Vector3(0.086f, -0.066f, 0.275f), port = new Vector3(0.0148f, -0.0313f, 0.07f),
        well = new Vector3(-0.006f, -0.115f, 0.05f),
        loud = 1, noise = 60, bloom = 0.35f, aimSpread = 0.84f, up = 6.2f, side = 1.5f, bias = 0.3f, settle = 5.2f, settleDelay = 0.12f, draw = 0.72f, raise = 0.33f, aimTime = 0.35f, aimMove = 0.68f, weight = 1, aimFov = 47, sightY = 0.004f, sightZ = 0.34f,
        cues = new[] { new Cue(0.5f, "shotgun_shell_in", 0.8f) }
    };
    public static readonly WeaponDef Rifle = new WeaponDef
    {
        model = "m4", title = "M4A1", audio = "rifle", mag = 30, reserve = 330, damage = 33, interval = 0.1f, reload = 2.55f, spread = 1.05f, auto = true, dot = true,
        gripR = new Vector3(0, -0.135f, -0.022f), gripL = new Vector3(0, -0.082f, 0.24f), muzzle = new Vector3(0, -0.0628f, 0.59f), view = new Vector3(0.086f, -0.056f, 0.205f), port = new Vector3(0.0164f, -0.0511f, 0.1f),
        well = new Vector3(-0.008f, -0.2f, 0.128f), bolt = new Vector3(-0.026f, -0.06f, 0.09f), travel = 0.052f,
        loud = 0.95f, noise = 54, bloom = 0.27f, aimSpread = 0.26f, up = 0.82f, side = 0.46f, bias = 0.5f, settle = 6.5f, settleDelay = 0.11f, draw = 0.66f, raise = 0.29f, aimTime = 0.3f, aimMove = 0.7f, weight = 0.8f, aimFov = 41, sightY = 0.012f, sightZ = 0.22f,
        cues = new[] { new Cue(0.13f, "rifle_mag_out"), new Cue(0.36f, "pouch_rifle", 0.5f), new Cue(0.62f, "rifle_mag_in", 0.85f), new Cue(0.83f, "rifle_bolt_release", 0.9f, true) }
    };

    public bool small => this == Pistol || sort == Sort.Nail;
    static Cue[] Four(string a, string b, string c, string d) => new[] { new Cue(0.13f, a), new Cue(0.36f, b, 0.5f), new Cue(0.64f, c, 0.85f), new Cue(0.84f, d, 0.85f) };

    public static readonly WeaponDef Arbalet = new WeaponDef
    {
        sort = Sort.Bolt, model = "arbalet", title = "ARBALET", audio = "rifle", mag = 1, reserve = 18, damage = 240, interval = 0.4f, reload = 2.15f, spread = 0.7f, range = 90, scope = true,
        gripR = new Vector3(0, -0.165f, -0.02f), gripL = new Vector3(0, -0.075f, 0.225f), muzzle = new Vector3(0, -0.018f, 0.55f), view = new Vector3(0.11f, -0.12f, 0.31f), port = new Vector3(0, 0, 0.1f),
        well = new Vector3(0, 0, 0.13f), bolt = new Vector3(0, -0.01f, 0.09f), travel = 0,
        loud = 0.5f, noise = 9, bloom = 0.1f, aimSpread = 0.08f, up = 1.9f, side = 0.5f, bias = 0.1f, settle = 7, settleDelay = 0.08f, draw = 0.75f, raise = 0.33f, aimTime = 0.36f, aimMove = 0.6f, weight = 0.8f, aimFov = 22, sightY = 0.038f, sightZ = 0.3f,
        cues = Four("rifle_charge", "pouch_rifle", "rifle_mag_in", "rifle_bolt_release")
    };
    public static readonly WeaponDef Tufek = new WeaponDef
    {
        sort = Sort.Long, model = "tufek", title = "AV TÜFEĞİ", audio = "rifle", mag = 5, reserve = 35, damage = 185, interval = 1.35f, reload = 0.72f, spread = 1.3f, range = 140, perShell = true, scope = true,
        gripR = new Vector3(0, -0.098f, -0.105f), gripL = new Vector3(0, -0.08f, 0.205f), muzzle = new Vector3(0, -0.032f, 0.757f), view = new Vector3(0.1f, -0.1f, 0.35f), port = new Vector3(0.015f, -0.02f, 0.06f),
        well = new Vector3(0, -0.012f, 0.05f), bolt = new Vector3(0.066f, -0.08f, -0.074f), travel = 0.085f,
        loud = 1, noise = 72, bloom = 0.2f, aimSpread = 0.03f, up = 5.2f, side = 1.2f, bias = 0.25f, settle = 4.6f, settleDelay = 0.12f, draw = 0.8f, raise = 0.36f, aimTime = 0.38f, aimMove = 0.55f, weight = 1, aimFov = 15, sightY = 0.018f, sightZ = 0.3f,
        cues = new[] { new Cue(0.5f, "av_shell", 0.8f) }
    };
    public static readonly WeaponDef Civi = new WeaponDef
    {
        sort = Sort.Nail, model = "civi", title = "ÇİVİ TABANCASI", audio = "pistol", mag = 40, reserve = 240, damage = 27, interval = 0.12f, reload = 1.9f, spread = 1.5f, range = 30, auto = true,
        gripR = new Vector3(0, -0.14f, -0.022f), gripL = new Vector3(-0.005f, -0.15f, 0.11f), muzzle = new Vector3(0, -0.031f, 0.38f), view = new Vector3(0.105f, -0.09f, 0.37f), port = new Vector3(0.03f, 0, 0.05f),
        well = new Vector3(0, -0.17f, 0.12f), bolt = new Vector3(-0.03f, 0, 0.02f), travel = 0,
        loud = 0.6f, noise = 17, bloom = 0.22f, aimSpread = 0.5f, up = 0.5f, side = 0.35f, bias = 0.2f, settle = 9, settleDelay = 0.07f, draw = 0.5f, raise = 0.22f, aimTime = 0.24f, aimMove = 0.8f, weight = 0.5f, aimFov = 47, sightY = 0.042f, sightZ = 0.36f,
        cues = Four("pistol_mag_out", "pouch_pistol", "pistol_mag_in", "pistol_bolt_release")
    };
    public static readonly WeaponDef Alev = new WeaponDef
    {
        sort = Sort.Flame, model = "alev", title = "ALEV PÜSKÜRTÜCÜ", audio = "rifle", mag = 100, reserve = 200, damage = 6.5f, interval = 0.055f, reload = 3.1f, spread = 5, range = 8.5f, auto = true, hip = true,
        gripR = new Vector3(0, -0.12f, -0.02f), gripL = new Vector3(0, -0.13f, 0.35f), muzzle = new Vector3(0, -0.03f, 0.69f), view = new Vector3(0.135f, -0.145f, 0.23f), port = new Vector3(0, 0, 0.1f),
        well = new Vector3(0.034f, -0.16f, 0.16f), bolt = new Vector3(0.034f, -0.12f, 0.31f), travel = 0,
        loud = 0.8f, noise = 38, bloom = 0, aimSpread = 1, up = 0.04f, side = 0.05f, settle = 9, settleDelay = 0.05f, draw = 0.9f, raise = 0.36f, aimTime = 0.3f, aimMove = 0.7f, weight = 1.1f, aimFov = 55, sightY = 0.05f, sightZ = 0.26f,
        cues = Four("rifle_mag_out", "pouch_rifle", "rifle_mag_in", "rifle_bolt_release")
    };
    public static readonly WeaponDef Matkap = new WeaponDef
    {
        sort = Sort.Drill, model = "matkap", title = "KAYA MATKABI", audio = "rifle", mag = 90, reserve = 180, damage = 21, interval = 0.1f, reload = 2.8f, spread = 1, range = 1.65f, auto = true, hip = true, stab = true, hit = "body_flesh", armor = 1, sever = 0.8f,
        gripR = new Vector3(0, -0.03f, -0.18f), gripL = new Vector3(0, -0.165f, 0.225f), muzzle = new Vector3(0, -0.03f, 0.77f), view = new Vector3(0.15f, -0.19f, 0.34f), port = new Vector3(0, 0, 0.1f),
        well = new Vector3(0.06f, -0.12f, -0.02f), bolt = new Vector3(0.06f, -0.1f, 0), travel = 0,
        loud = 0.8f, noise = 48, bloom = 0, aimSpread = 1, up = 0.05f, side = 0.1f, settle = 9, settleDelay = 0.05f, draw = 0.95f, raise = 0.4f, aimTime = 0.3f, aimMove = 0.7f, weight = 1.3f, aimFov = 55, sightY = 0.05f, sightZ = 0.26f,
        cues = Four("rifle_mag_out", "gear_up", "rifle_mag_in", "rifle_charge")
    };

    public static readonly WeaponDef[] Rare = { Arbalet, Tufek, Civi, Alev, Matkap };
    public static WeaponDef Long(string kind)
    {
        if (kind == "shotgun") return Shotgun;
        if (kind == "rifle") return Rifle;
        foreach (var d in Rare) if (d.model == kind) return d;
        return null;
    }
}

public class Weapon
{
    public AudioSource loop;
    public float press, spin;
    public WeaponDef def;
    public int ammo, reserve;
    public float ready, reloading, heat, pump, jolt, fired = -9;
    public bool quiet, dry;
    public readonly Recoil recoil = new Recoil();
    public float swing = -1, rest = 9, bite, yank, drag, hold, end = 1;
    public Zombie victim;
    public bool heavy, blocked;
    public int combo;
    public readonly System.Collections.Generic.List<Zombie> struck = new System.Collections.Generic.List<Zombie>();
    int cue;
    float whirl;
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
        if (def.blade || reloading > 0 || ready > 0.05f || ammo >= def.mag || (!Infinite && reserve <= 0)) return;
        dry = ammo == 0;
        reloading = def.reload;
        cue = 0;
        if (Director.Danger && !s.isPlayer) Bark.Say(s, "reload", 0.5f);
        if (s.isPlayer) Sfx.Own(s, def.perShell ? "pouch_rifle" : "inspect_" + def.audio, 0.4f, 10);
    }

    public void Cancel(Survivor s)
    {
        if (reloading <= 0) return;
        reloading = 0;
        ready = Mathf.Max(ready, 0.12f);
        if (s.isPlayer) Sfx.Own(s, "inspect_" + def.audio, 0.45f, 10);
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
        press = Mathf.MoveTowards(press, 0, dt);
        if (def.sort == Sort.Drill) { whirl = Mathf.MoveTowards(whirl, Time.time - fired < 0.2f ? 1 : 0, dt * 4); spin = Mathf.Repeat(spin + dt * whirl * 2400, 360); }
        if (loop != null && Time.time - fired > 0.16f) Special.Hush(this);
        jolt = Mathf.MoveTowards(jolt, 0, dt * 6);
        heat = Mathf.MoveTowards(heat, 0, dt * (ready > -0.1f ? 3.5f : 8));
        if (pump > 0)
        {
            float before = pump;
            pump -= dt;
            bool turn = def.sort == Sort.Long;
            if (before > 0.38f && pump <= 0.38f) { Sfx.Own(s, turn ? "av_bolt_back" : "shotgun_pump_back", 0.8f, s.isPlayer ? 26 : 9); if (!pumped) Fx.Casing(s.PortPoint, s.AimRight, s.Position, !turn); }
            if (before > 0.2f && pump <= 0.2f) { Sfx.Own(s, turn ? "av_bolt_fwd" : "shotgun_pump_forward", 0.85f, s.isPlayer ? 26 : 9); jolt = 0.6f; }
        }
        if (def.sort == Sort.Bolt && ammo == 0 && reserve > 0 && reloading <= 0 && ready <= 0 && s.isPlayer && s.sprint < 0.2f) StartReload(s);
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
        fired = Time.time;
        heat = Mathf.Min(heat + 1, 8);
        Vector3 muzzle = s.Muzzle;
        Net.Fire(s, this, muzzle);
        if (def.sort != Sort.Gun)
        {
            Special.Sound(s, this, muzzle);
            if (def.sort == Sort.Flame || def.sort == Sort.Drill)
            {
                if (def.sort == Sort.Flame) Flames.Spray(s, this, muzzle);
                else Special.Grind(s, this);
                recoil.Shot(def, 1);
                s.OnShot();
                if (ammo % 6 == 0) Director.Noise(s.Position, Noise, s);
                return true;
            }
        }
        else Sfx.Shot(s, this, muzzle);
        if (def.perShell) { pump = 0.46f + 0.14f; pumped = false; }
        else if (def.sort == Sort.Gun) Fx.Casing(s.PortPoint, s.AimRight, s.Position, false);
        if (def.sort == Sort.Bolt) Arrow.Shoot(s, def, muzzle);
        else for (int i = 0; i < def.pellets; i++)
        {
            Vector2 r = Random.insideUnitCircle * spread;
            Vector3 dir = Quaternion.Euler(s.pitch + r.y, s.yaw + r.x, 0) * Vector3.forward;
            Shoot(s, muzzle, dir, i);
        }
        recoil.Shot(def, Handling.Kick(stance) * (quiet ? 0.8f : 1));
        s.OnShot();
        if (def.sort != Sort.Bolt) Fx.Muzzle(muzzle, s.AimDir, s.isPlayer, quiet || def.sort == Sort.Nail);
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
            if (zone != null && zone.owner.fake)
            {
                if (s.isPlayer) zone.owner.Vanish();
                left -= hit.distance + 0.55f;
                from = hit.point + dir * 0.55f;
                if (left <= 0) return;
                pass--;
                continue;
            }
            if (zone != null)
            {
                float fall = Mathf.Lerp(1, def.pellets > 1 ? 0.25f : def.sort == Sort.Long ? 0.9f : 0.6f, Mathf.Clamp01(hit.distance / def.range * 1.6f));
                Zombie.Caliber = def.sort == Sort.Long ? 1.5f : def.pellets > 1 && hit.distance < 6 && index == 0 ? 0.8f : 0;
                zone.owner.Hurt(dmg * zone.mult * fall, hit.point, dir, s, zone.mult > 1.5f);
                Zombie.Caliber = 0;
                if (def.sort == Sort.Nail && !zone.owner.dead) zone.owner.Nail(0.8f);
                dmg *= def.sort == Sort.Long ? 0.8f : 0.55f;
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
