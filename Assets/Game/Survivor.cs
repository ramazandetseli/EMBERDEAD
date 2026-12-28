using System.Collections.Generic;
using UnityEngine;

public enum Life { Up, Down, Dead }

public class Survivor : MonoBehaviour
{
    public static readonly List<Survivor> All = new List<Survivor>();
    public static readonly string[] Models = { "wade", "nora", "eli", "june" };
    public static readonly string[] Names = { "Wade", "Nora", "Eli", "June" };
    public static readonly Color[] Tints = { new Color(1f, 0.55f, 0.2f), new Color(0.75f, 0.95f, 0.25f), new Color(0.45f, 0.75f, 1f), new Color(1f, 0.4f, 0.4f) };

    static readonly float[] Tall = { 0.985f, 1, 1.09f, 0.96f };

    public int id;
    public bool isPlayer;
    public Life life = Life.Up;
    public float hp = 100, temp, down = 300;
    public int downs;
    public const float Push = 0.42f;
    public Weapon pistol, primary, blade;
    public bool usePistol, useBlade;
    public bool medkit;
    public int dynamite;
    public float yaw, pitch;
    public bool moving, crouching, sprinting, aiming, lightOn = true;
    public float stamina = 1, unsteady, sprint, aimT;
    public float speed, healing, reviving, revived, dust, tar, hurtFlash, lastHurt = -99, lastShot = -99, shoveTime = -9;
    public Vector3 hurtFrom;
    public Cmd cmd;
    public CharacterController body;
    public BotBrain bot;
    public Survivor reviver;
    public Hook holder;
    public Vector3 Moving => planar;
    Rig rig;
    GameObject model;
    Transform gun;
    Gun parts;
    string gunName;
    Vector3 velocity, planar;
    float eyeHeight = 1.66f, lastPhase, downBlend, deadTime, noSprint, tiredT, airT, fall, landT, trigger, swayT, painT = -9;
    Vector2 drift;
    int painId;
    public static System.Action<Survivor, bool> OnStep;
    Light torch;

    public Weapon Active => life == Life.Down ? pistol : useBlade && blade != null ? blade : primary == null || usePistol ? pistol : primary;
    public Vector3 Position => transform.position;
    public Vector3 Eye => transform.position + Vector3.up * eyeHeight;
    public Vector3 Chest => transform.position + Vector3.up * (life == Life.Up ? 1.15f : 0.4f);
    public Vector3 AimDir => Quaternion.Euler(pitch, yaw, 0) * Vector3.forward;
    public Vector3 Muzzle => isPlayer ? PlayerView.MuzzlePoint : gun != null ? gun.TransformPoint(Active.def.muzzle) : Eye + AimDir * 0.5f;
    public Vector3 PortPoint => isPlayer ? PlayerView.PortPoint : gun != null ? gun.TransformPoint(Active.def.port) : Eye + AimDir * 0.4f;
    public Vector3 AimRight => Quaternion.Euler(pitch, yaw, 0) * Vector3.right;
    public bool Airborne => airT > 0.11f;
    public float Gait => rig.phase;
    public float ActiveJolt => Active.jolt;
    public Stance Stance => new Stance { speed = speed, unsteady = unsteady, heat = Active.heat, stamina = stamina, aim = aimT, crouch = crouching, air = Airborne, down = life == Life.Down };
    public string Name => Names[id];
    public Color Tint => Tints[id];
    public float Total => Mathf.Min(100, hp + temp);
    public bool Alive => life != Life.Dead;

    public static Survivor Spawn(int id, Vector3 at, float yaw, bool player)
    {
        var g = new GameObject(Names[id]);
        g.transform.position = at;
        var s = g.AddComponent<Survivor>();
        s.id = id;
        s.isPlayer = player;
        s.yaw = yaw;
        s.Setup();
        return s;
    }

    void Setup()
    {
        gameObject.layer = Layers.Survivor;
        body = gameObject.AddComponent<CharacterController>();
        body.height = 1.72f;
        body.radius = 0.25f;
        body.center = new Vector3(0, 0.89f, 0);
        body.stepOffset = 0.35f;
        body.slopeLimit = 48;
        body.skinWidth = 0.03f;
        pistol = new Weapon(WeaponDef.Pistol);
        if (Bank.Has("bicak")) blade = new Weapon(WeaponDef.Bicak);
        model = Bank.Make(Models[id], transform);
        Layers.Set(model, Layers.Survivor);
        rig = new Rig(model.transform);
        model.transform.localScale = Vector3.one * Tall[id];
        cmd.yaw = yaw;
        if (isPlayer)
        {
            foreach (var r in model.GetComponentsInChildren<Renderer>()) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.ShadowsOnly;
        }
        else
        {
            bot = new BotBrain(this);
            torch = new GameObject("torch").AddComponent<Light>();
            torch.transform.SetParent(transform, false);
            torch.type = LightType.Spot;
            torch.range = 14;
            torch.spotAngle = 52;
            torch.innerSpotAngle = 14;
            torch.intensity = 3.6f;
            torch.color = new Color(1, 0.94f, 0.82f);
        }
        All.Add(this);
    }

    void OnDestroy() => All.Remove(this);

    void Update()
    {
        float dt = Time.deltaTime;
        if (Game.State != GameState.Playing || dt <= 0) return;
        if (life == Life.Dead)
        {
            deadTime += dt;
            Pose(dt);
            return;
        }
#if UNITY_EDITOR
        if (isPlayer && Gosteri.On != null) Gosteri.On.Drive(ref cmd);
        else if (isPlayer && Pilot.Drive(this, ref cmd, dt)) { }
        else
#endif
        if (isPlayer) GameInput.Read(ref cmd);
        else bot.Think(ref cmd, dt);
        Step(cmd, dt);
        Pose(dt);
        Feet();
    }

    public void Step(Cmd c, float dt)
    {
        var w = Active;
        Vector2 keep = w.recoil.Tick(w.def, dt);
        cmd.pitch = c.pitch -= keep.x;
        cmd.yaw = c.yaw += keep.y;
        swayT += dt * Handling.SwayRate(Stance);
        drift = Vector2.Lerp(drift, isPlayer ? Handling.Sway(swayT, Stance) * (1 - sprint) : Vector2.zero, 1 - Mathf.Exp(-8 * dt));
        yaw = c.yaw + w.recoil.view.y + drift.y;
        pitch = Mathf.Clamp(c.pitch - w.recoil.view.x + drift.x, -85, 85);
        hurtFlash = Mathf.MoveTowards(hurtFlash, 0, dt * 1.8f);
        dust = Mathf.MoveTowards(dust, 0, dt * 0.45f);
        tar = Mathf.MoveTowards(tar, 0, dt / 7.5f);
        temp = Mathf.Max(0, temp - dt * 0.27f);
        shoveTime -= dt;
        unsteady = Mathf.MoveTowards(unsteady, 0, dt * (0.5f + unsteady * 1.6f));
        if (c.light) { lightOn = !lightOn; Sfx.Own(this, "ui_click", 0.35f, 8); }

        if (life == Life.Down)
        {
            down -= dt * (reviver != null ? 0 : 3);
            if (down <= 0) { Die(); return; }
            if (reviver == null) revived = Mathf.MoveTowards(revived, 0, dt * 0.5f);
        }
        bool busy = healing > 0 || reviving > 0;
        Move(c, dt, busy, w);
        Hands(c, dt, busy);
        Interact(c, dt);
        if (torch != null)
        {
            torch.enabled = lightOn;
            torch.transform.SetPositionAndRotation(Eye + AimDir * 0.35f - transform.up * 0.2f, Quaternion.Euler(pitch, yaw, 0));
        }
    }

    void Move(Cmd c, float dt, bool busy, Weapon w)
    {
        bool ground = body.isGrounded;
        crouching = c.crouch && life == Life.Up;
        if (c.fire || c.fireDown || c.aim || c.shove) noSprint = 0.3f;
        noSprint -= dt;
        bool want = c.sprint && c.move.y > 0.45f && !crouching && !busy && life == Life.Up && noSprint <= 0 && w.reloading <= 0 && Total > 15;
        bool was = sprinting;
        sprinting = want && speed > 1 && (was ? stamina > 0 : stamina > 0.22f);
        if (sprinting) { stamina = Mathf.Max(0, stamina - dt / 11f); tiredT = 0.9f; }
        else if ((tiredT -= dt) <= 0) stamina = Mathf.Min(1, stamina + dt / (moving ? 9f : 5.5f));
        if (sprinting != was && speed > 1.5f)
        {
            Sfx.Own(this, sprinting ? "sprint_in" : "sprint_out", 0.4f, 9);
            if (!sprinting) unsteady = Mathf.Max(unsteady, 0.55f);
        }
        sprint = Mathf.MoveTowards(sprint, sprinting ? 1 : 0, dt / (sprinting ? 0.3f : w.def.raise));

        float top = life == Life.Down ? 0 : crouching ? Handling.Crouch : sprinting ? Handling.Sprint * (1.02f - w.def.weight * 0.05f) : c.walk ? Handling.Sneak : Handling.Jog;
        if (aimT > 0.05f) top = Mathf.Min(top, Mathf.Lerp(top, 2.3f * w.def.aimMove, aimT));
        if (c.move.y < -0.3f) top = Mathf.Min(top, 2.4f);
        if (Total < 40) top *= Mathf.Lerp(0.62f, 1, Total / 40);
        if (busy) top = 0;
        if (w.swing >= 0) top = Mathf.Min(top, w.heavy ? 2 : 2.7f);
        if (dust > 0) top *= 0.75f;
        if (tar > 0.3f) top *= 0.85f;
        if (landT > 0) { landT -= dt; top *= 0.55f; }
        Vector3 goal = Quaternion.Euler(0, c.yaw, 0) * new Vector3(c.move.x, 0, c.move.y) * top;
        if (holder != null)
        {
            goal = holder.Pull(this);
            unsteady = Mathf.Max(unsteady, 0.55f);
            sprinting = false;
        }
        float rate = holder != null ? 16 : !ground ? 3 : goal.sqrMagnitude < planar.sqrMagnitude * 0.8f ? 14 : sprinting ? 6 : 10.5f;
        planar = Vector3.MoveTowards(planar, goal, dt * rate);
        if (ground)
        {
            if (airT > 0.22f && fall > 2.2f) Land(fall);
            airT = 0;
            fall = 0;
            velocity.y = -2;
            if (c.jump && holder == null && life == Life.Up && !busy && !crouching && landT <= 0)
            {
                velocity.y = 4.4f;
                airT = 0.12f;
                stamina = Mathf.Max(0, stamina - 0.07f);
                tiredT = 0.9f;
                Sfx.Own(this, "jump", 0.5f, 14);
                Sfx.Own(this, "step_cloth", 0.4f, 8);
            }
        }
        else
        {
            airT += dt;
            velocity.y -= 13.5f * dt;
            fall = Mathf.Max(fall, -velocity.y);
        }
        if (body.enabled) body.Move((planar + Vector3.up * velocity.y) * dt);
        if (transform.position.y < -30) transform.position = Game.Map.start[id];
        speed = planar.magnitude;
        moving = speed > 0.6f;
        eyeHeight = Mathf.Lerp(eyeHeight, life == Life.Down ? 0.55f : crouching ? 1.08f : 1.66f, dt * 8);
        body.height = Mathf.Lerp(body.height, life == Life.Down ? 0.8f : crouching ? 1.2f : 1.72f, dt * 8);
        body.center = Vector3.up * (body.height * 0.5f + 0.03f);
    }

    void Land(float hit)
    {
        float k = Mathf.InverseLerp(2, 9, hit);
        unsteady = Mathf.Max(unsteady, 0.55f + k);
        landT = 0.1f + 0.35f * k;
        string kind = Surface.Under(Position);
        Sfx.Own(this, "land", 0.4f + 0.5f * k, 22);
        Sfx.Own(this, Surface.Step(kind), 0.5f + 0.5f * k, 24, 0.92f);
        Sfx.Own(this, "step_gear", 0.25f + 0.3f * k, 12);
        if (isPlayer) PlayerView.Dip(0.25f + k);
        Director.Noise(Position, 6 + 8 * k, this);
    }

    void Hands(Cmd c, float dt, bool busy)
    {
        var w = Active;
        w.Tick(this, dt);
        bool aim = c.aim && !w.def.blade && life != Life.Dead && !busy && w.reloading <= 0 && sprint < 0.4f && shoveTime < 0 && w.ready < w.def.interval + 0.1f && !Airborne;
        if (aim != aiming) { aiming = aim; if (isPlayer) Sfx.Play2D(aim ? "ads_in" : "ads_out", 0.35f); }
        aimT = Mathf.MoveTowards(aimT, aim ? 1 : 0, dt / w.def.aimTime);
        trigger = c.fireDown ? 0.28f : trigger - dt;
        if (life == Life.Up)
        {
            Choose(c);
            if (c.slot == 3 && dynamite > 0 && !busy) Throw();
            if (c.shove && !busy) Shove();
            if (c.mute && Active == pistol && pistol.reloading <= 0 && pistol.ready <= 0 && !busy)
            {
                pistol.quiet = !pistol.quiet;
                pistol.ready = 0.7f;
                pistol.jolt = 0.7f;
                Sfx.Own(this, "pistol_charge", 0.45f, 8);
                Sfx.Own(this, "inspect_pistol", 0.5f, 8);
            }
        }
        w = Active;
        if (busy || shoveTime >= 0) return;
        if (w.def.blade)
        {
            Blade.Tick(this, w, sprint > 0.5f ? 0 : c.aim ? 2 : c.fire || trigger > 0 ? 1 : 0, dt);
            return;
        }
        if (c.reload) w.StartReload(this);
        if (!c.fire && trigger <= 0) return;
        if (sprint > 0.25f || w.pump > 0) return;
        if (w.Fire(this, trigger > 0)) trigger = 0;
    }

    public int Slot => Active == blade ? 4 : Active == primary ? 1 : 2;

    void Choose(Cmd c)
    {
        int now = Slot, to = c.slot;
        if (to == 0 && c.next) to = !isPlayer ? (now == 1 ? 2 : 1) : now == 1 ? 2 : now == 2 && blade != null ? 4 : 1;
        if (to == 1 && primary == null) to = c.next ? 2 : 0;
        if (to == 0 || to == 3 || to == now || (to == 4 && blade == null)) return;
        Switch(to);
    }

    public void Tire(float k)
    {
        stamina = Mathf.Max(0, stamina - k);
        tiredT = 0.7f;
    }

    void Switch(int to)
    {
        var old = Active;
        old.Cancel(this);
        old.pump = 0;
        old.swing = -1;
        useBlade = to == 4;
        if (to != 4) usePistol = to == 2;
        var w = Active;
        w.reloading = 0;
        w.pump = 0;
        w.ready = w.def.draw;
        aimT = 0;
        trigger = 0;
        unsteady = Mathf.Max(unsteady, 0.35f);
        Sfx.Own(this, "holster_" + old.def.audio, 0.5f, 10);
        Sfx.Own(this, "draw_" + w.def.audio, 0.75f, 12, 1, w.def.draw * 0.35f);
    }

    public void Equip()
    {
        Active.ready = Active.def.draw;
        unsteady = Mathf.Max(unsteady, 0.35f);
        Sfx.Own(this, "draw_" + Active.def.audio, 0.75f, 12, 1, 0.12f);
        if (!Active.def.perShell && !Active.def.blade) Sfx.Own(this, Active.def.audio + "_charge", 0.7f, 14, 1, Active.def.draw * 0.8f);
    }

    void Feet()
    {
        float half = Mathf.Floor(rig.phase * 2);
        if (half == lastPhase) return;
        lastPhase = half;
        if (speed < 0.6f || Airborne || life != Life.Up || !body.enabled) return;
        Vector3 at = isPlayer ? Position + Quaternion.Euler(0, yaw, 0) * new Vector3(half > 0 ? 0.12f : -0.12f, 0, 0.2f) : rig.World(half > 0 ? B.foot_r : B.foot_l);
        Steps.Foot(at, speed, crouching, isPlayer, 1);
        float loud = Steps.Loudness(speed, crouching);
        if (!isPlayer) loud *= 0.6f;
        if (loud > 1.5f) Director.Noise(Position, loud, this);
        OnStep?.Invoke(this, half > 0);
    }

    void Interact(Cmd c, float dt)
    {
        if (life != Life.Up) { healing = reviving = 0; return; }
        Survivor mate = null;
        foreach (var o in All)
            if (o != this && o.life == Life.Down && Vector3.Distance(o.Position, Position) < 1.9f && (o.reviver == null || o.reviver == this)) mate = o;
        if (mate != null && c.use)
        {
            reviving += dt;
            mate.reviver = this;
            mate.revived = reviving / 4f;
            if (reviving >= 4) { mate.GetUp(); reviving = 0; mate.reviver = null; Bark.Say(this, "go", 0.7f); }
        }
        else
        {
            if (reviving > 0) foreach (var o in All) if (o.reviver == this) o.reviver = null;
            reviving = 0;
        }
        if (mate == null && c.heal && medkit && hp < 95)
        {
            if (healing == 0) Sfx.Own(this, "heal", 0.8f, 14);
            healing += dt;
            if (healing >= 3.6f) { healing = 0; medkit = false; hp = Mathf.Max(hp, hp + (100 - hp) * 0.8f); temp = 0; downs = 0; }
        }
        else healing = 0;
        if (isPlayer && c.useDown && mate == null) Usable.Try(this);
    }

    void Shove()
    {
        if (shoveTime > -0.45f) return;
        shoveTime = Push;
        Active.Cancel(this);
        Active.swing = -1;
        bool any = false;
        for (int i = Zombie.All.Count - 1; i >= 0; i--)
        {
            var z = Zombie.All[i];
            Vector3 d = z.transform.position - Position;
            d.y = 0;
            if (d.magnitude < 2.1f && Vector3.Angle(d, Quaternion.Euler(0, yaw, 0) * Vector3.forward) < (d.magnitude < 1.1f ? 100 : 65)) { z.Stagger(d.normalized); any = true; }
        }
        foreach (var o in All)
            if (o != this && o.holder != null && (o.Position - Position).sqrMagnitude < 5) { o.holder.Release(); any = true; }
        Sfx.Own(this, "swing", 0.6f, 14);
        Sfx.Own(this, "step_gear", 0.4f, 10);
        if (any) Sfx.Own(this, "shove", 0.8f, 22);
    }

    void Throw()
    {
        dynamite--;
        Bark.Say(this, "grenade", 1);
        Sfx.Own(this, "pin", 0.7f, 12);
        Sfx.Own(this, "swing", 0.5f, 12, 1, 0.1f);
        Dynamite.Throw(Eye + AimDir * 0.5f, AimDir * 13 + Vector3.up * 3.2f, this);
    }

    public void OnShot()
    {
        lastShot = Time.time;
        if (isPlayer) PlayerView.Kick(Active);
    }

    public void Hurt(float dmg, Vector3 from)
    {
        if (life == Life.Dead || Game.State != GameState.Playing) return;
        dmg *= isPlayer ? 0.85f : 0.52f;
        lastHurt = Time.time;
        hurtFlash = Mathf.Min(1, hurtFlash + 0.25f + dmg * 0.02f);
        hurtFrom = from;
        healing = 0;
        Director.Stress(this, dmg);
        unsteady = Mathf.Max(unsteady, Mathf.Min(1.1f, 0.3f + dmg * 0.05f));
        Active.recoil.target += new Vector2(Random.Range(-0.4f, 1.4f), Random.Range(-1.2f, 1.2f)) * Mathf.Min(1.6f, dmg * 0.2f);
        Pain(dmg);
        if (isPlayer) PlayerView.Punch(dmg);
        if (life == Life.Down) { down -= dmg * 2; if (down <= 0) Die(); return; }
        float t = Mathf.Min(temp, dmg);
        temp -= t;
        hp -= dmg - t;
        if (hp > 0) { if (Total < 35) Bark.Say(this, "medic", 0.5f); return; }
        if (downs >= 2) { Die(); return; }
        life = Life.Down;
        downs++;
        down = 300;
        hp = 0;
        temp = 0;
        revived = 0;
        usePistol = true;
        useBlade = false;
        pistol.reloading = 0;
        if (primary != null) primary.reloading = primary.pump = 0;
        Sfx.Own(this, "body_fall", 0.8f, 24);
        Score.Cue("cue_down", isPlayer ? 0.9f : 0.6f);
        Bark.Say(this, "medic", 1);
        Bark.Any("cover", 0.7f, 2.4f);
    }

    void Pain(float dmg)
    {
        Sfx.Own(this, "hit_taken", Mathf.Clamp(0.4f + dmg * 0.04f, 0.4f, 0.9f), 16);
        if (Time.time - painT < 0.55f || dmg < 2.5f) return;
        painT = Time.time;
        if (id == 0 || id == 2) { Sfx.Stop(painId); painId = Sfx.Own(this, "hurt_male", 0.7f, 30, id == 0 ? 0.94f : 1.04f); }
        else Sfx.Own(this, "breath_hurt_in", 0.7f, 20, 1.18f);
    }

    void GetUp()
    {
        life = Life.Up;
        hp = 1;
        temp = 30;
        revived = 0;
        usePistol = primary == null;
    }

    void Die()
    {
        life = Life.Dead;
        hp = temp = 0;
        body.enabled = false;
        if (torch != null) torch.enabled = false;
        foreach (var o in All) if (o.reviver == this) o.reviver = null;
        if (isPlayer) foreach (var r in model.GetComponentsInChildren<Renderer>()) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
        Game.CheckLost();
    }

    public void OnHooked()
    {
        healing = reviving = 0;
        Active.Cancel(this);
        if (isPlayer) PlayerView.Punch(18);
    }

    public void Smear(Vector3 from)
    {
        bool fresh = tar < 0.3f;
        tar = 1;
        unsteady = Mathf.Max(unsteady, 0.6f);
        if (!fresh) return;
        Hurt(4, from);
        if (isPlayer) { Hud.Tar(); PlayerView.Punch(6); Director.Say("Katran gözlerini kapattı! Sürü kokuna geliyor"); }
        else Bark.Say(this, "contact", 0.8f);
    }

    public void Knock(Vector3 v)
    {
        planar += new Vector3(v.x, 0, v.z);
        velocity.y = Mathf.Max(velocity.y, v.y);
        if (body.enabled) body.Move(Vector3.up * 0.06f);
    }

    void Pose(float dt)
    {
        var w = Active;
        if (!isPlayer && gunName != w.def.model)
        {
            if (gun != null) Destroy(gun.gameObject);
            gunName = w.def.model;
            gun = Bank.Make(gunName, transform).transform;
            Layers.Set(gun.gameObject, Layers.Survivor);
            gun.localScale = Vector3.one * Tall[id];
            parts = new Gun(gun);
        }
        model.transform.localPosition = Vector3.zero;
        model.transform.rotation = Quaternion.Euler(0, yaw, 0);
        downBlend = Mathf.MoveTowards(downBlend, life == Life.Up ? 0 : 1, dt * 3.2f);
        float s = rig.scale;
        Vector3 local = Quaternion.Euler(0, -yaw, 0) * planar;
        Vector3 dir = speed > 0.1f ? local / Mathf.Max(speed, 0.01f) : Vector3.forward;

        if (life != Life.Up || downBlend > 0.01f) { Fallen(dt); return; }

        float cr = crouching ? 1 : 0, lean = Mathf.Clamp(local.z, -2, 5.9f) * 2.2f;
        float bob = rig.Bob(speed), sway = Mathf.Sin(rig.phase * Mathf.PI * 2) * Mathf.Clamp01(speed);
        rig.Begin(new Vector3(sway * 0.02f, bob - cr * 0.36f - 0.02f, -cr * 0.08f) * s, Quaternion.Euler(lean * 0.6f + cr * 12, sway * 7, sway * -2));
        rig.Turn(B.spine_01, Quaternion.Euler(lean * 0.4f + cr * 8 + pitch * 0.12f, -sway * 5, 0));
        rig.Turn(B.spine_02, Quaternion.Euler(pitch * 0.14f, -sway * 4, 0));
        rig.Turn(B.spine_03, Quaternion.Euler(pitch * 0.14f, -sway * 3, 0));
        rig.Turn(B.neck_01, Quaternion.Euler(pitch * 0.25f - lean * 0.4f - cr * 8, 0, 0));
        rig.Turn(B.head, Quaternion.Euler(pitch * 0.3f - lean * 0.4f - cr * 8, 0, 0));
        if (w.def != WeaponDef.Pistol) rig.Turn(B.clavicle_l, Quaternion.Euler(0, 34, 0));
        rig.Spine();
        rig.Legs(speed, dir, cr, dt, Total < 40 ? 0.7f : 0);

        Quaternion aim = Quaternion.Euler(pitch, 0, 0);
        bool ready = Time.time - lastShot < 4 || Director.Danger;
        float low = ready ? 0 : 1;
        if (w.reloading > 0) low = 0.35f;
        low = Mathf.Max(low, sprint * 1.25f);
        if (healing > 0 || reviving > 0) low = 1.4f;
        Quaternion g = aim * Quaternion.Euler(low * 26, low * -24, 0);
        Vector3 shoulder = (rig.pos[(int)B.upperarm_r] + rig.pos[(int)B.upperarm_l]) * 0.5f;
        bool pis = w.def == WeaponDef.Pistol;
        float push = shoveTime > 0 ? Mathf.Sin(shoveTime / Push * Mathf.PI) * 0.22f : 0;
        Vector3 at = shoulder + g * (pis ? new Vector3(0.03f, 0.05f, 0.46f + push) : new Vector3(0.09f, 0.0f, 0.2f + push)) * s;
        at.z -= Mathf.Min(w.recoil.view.x, 5) * 0.02f;
        Arms(g, at, w, s);
        rig.Apply();
        if (gun != null)
        {
            gun.gameObject.SetActive(true);
            gun.SetPositionAndRotation(model.transform.TransformPoint(at), model.transform.rotation * g);
        }
    }

    void Arms(Quaternion g, Vector3 at, Weapon w, float s)
    {
        rig.Grip(false, at + g * w.def.gripR, g * new Vector3(-0.1f, 0.12f, 1), g * new Vector3(-0.1f, 1, 0), new Vector3(0.75f, -0.8f, -0.2f), s);
        Vector3 lg = w.def.gripL;
        if (w.reloading > 0) lg = w.def.well + new Vector3(0, -0.06f - 0.08f * Mathf.Sin(w.reloading * 7), 0);
        parts?.Tick(w, lg);
        lg.z -= Pump(w);
        bool pis = w.def == WeaponDef.Pistol;
        rig.Grip(true, at + g * lg, g * (pis ? new Vector3(0.3f, 0.12f, 0.9f) : new Vector3(0.38f, 0.16f, 0.9f)), g * (pis ? new Vector3(0.1f, 1, 0.1f) : new Vector3(-0.85f, 0.4f, 0.2f)), new Vector3(-0.7f, -0.8f, -0.1f), s);
    }

    public static float Pump(Weapon w) => w.pump > 0 && w.pump < 0.44f ? Mathf.Sin(Mathf.Clamp01(1 - Mathf.Abs(w.pump - 0.29f) / 0.15f) * Mathf.PI * 0.5f) * 0.1f : 0;

    void Fallen(float dt)
    {
        float s = rig.scale, k = downBlend, d = life == Life.Dead ? Mathf.Clamp01(deadTime * 1.6f) : 0;
        float t = Time.time * 1.3f + id;
        float back = Mathf.Lerp(0, Mathf.Lerp(-52, -88, d), k);
        rig.Begin(new Vector3(0, Mathf.Lerp(0, Mathf.Lerp(0.2f, 0.13f, d) * s - rig.hip, k), 0), Quaternion.Euler(back, 0, 0));
        rig.Turn(B.spine_01, Quaternion.Euler(Mathf.Lerp(0, 16, k * (1 - d)), 0, Mathf.Sin(t) * 2 * (1 - d)));
        rig.Turn(B.spine_02, Quaternion.Euler(Mathf.Lerp(0, 12, k * (1 - d)), 0, 0));
        rig.Turn(B.neck_01, Quaternion.Euler(Mathf.Lerp(0, 18, k * (1 - d)), d * 24, 0));
        rig.Turn(B.head, Quaternion.Euler(Mathf.Lerp(0, 14, k * (1 - d)), d * 20, 0));
        rig.Spine();
        for (int i = 0; i < 2; i++)
        {
            bool left = i == 0;
            float x = left ? -0.17f : 0.2f;
            Vector3 foot = Vector3.Lerp(rig.Bind(left ? B.foot_l : B.foot_r), new Vector3(x * (1 + d), 0.09f, (left ? 0.62f : 0.42f) + d * 0.25f) * s, k);
            rig.Limb(left ? B.thigh_l : B.thigh_r, left ? B.calf_l : B.calf_r, left ? B.foot_l : B.foot_r, foot, new Vector3(left ? -0.2f : 0.25f, 1, 0.3f));
            rig.Foot(left, -40 * k, left ? -25 : 25);
        }
        var w = Active;
        if (d > 0)
        {
            rig.Limb(B.upperarm_r, B.lowerarm_r, B.hand_r, new Vector3(0.62f, 0.07f, -0.5f) * s, new Vector3(1, 0.3f, 0.4f));
            rig.Limb(B.upperarm_l, B.lowerarm_l, B.hand_l, new Vector3(-0.35f, 0.24f, -0.12f) * s, new Vector3(-1, 0.2f, 0.4f));
            rig.Apply();
            if (gun != null) gun.gameObject.SetActive(false);
            return;
        }
        Quaternion g = Quaternion.Euler(pitch, 0, 0);
        Vector3 sh = (rig.pos[(int)B.upperarm_r] + rig.pos[(int)B.upperarm_l]) * 0.5f;
        Vector3 at = sh + g * new Vector3(0.05f, 0.04f, 0.45f) * s;
        Arms(g, at, w, s);
        rig.Apply();
        if (gun != null)
        {
            gun.gameObject.SetActive(true);
            gun.SetPositionAndRotation(model.transform.TransformPoint(at), model.transform.rotation * g);
        }
    }
}
