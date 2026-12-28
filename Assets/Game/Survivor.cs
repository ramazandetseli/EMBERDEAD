using System.Collections.Generic;
using UnityEngine;

public enum Life { Up, Down, Dead }

public class Survivor : MonoBehaviour
{
    public static readonly List<Survivor> All = new List<Survivor>();
    public static readonly string[] Models = { "wade", "nora", "eli", "june" };
    public static readonly string[] Names = { "Wade", "Nora", "Eli", "June" };
    public static readonly Color[] Tints = { new Color(1f, 0.55f, 0.2f), new Color(0.75f, 0.95f, 0.25f), new Color(0.45f, 0.75f, 1f), new Color(1f, 0.4f, 0.4f) };

    public int id;
    public bool isPlayer;
    public Life life = Life.Up;
    public float hp = 100, temp, down = 300;
    public int downs;
    public Weapon pistol, primary;
    public bool usePistol;
    public bool medkit;
    public int dynamite;
    public float yaw, pitch, viewKick;
    public bool moving, crouching, lightOn = true;
    public float speed, healing, reviving, revived, dust, hurtFlash, lastHurt = -99, lastShot = -99, shoveTime = -9;
    public Vector3 hurtFrom;
    public Cmd cmd;
    public CharacterController body;
    public BotBrain bot;
    public Survivor reviver;
    Rig rig;
    GameObject model;
    Transform gun;
    string gunName;
    Vector3 velocity, planar;
    float eyeHeight = 1.62f, stepPhase, lastPhase, downBlend, deadTime;
    Light torch;

    public Weapon Active => life == Life.Down || primary == null || usePistol ? pistol : primary;
    public Vector3 Position => transform.position;
    public Vector3 Eye => transform.position + Vector3.up * eyeHeight;
    public Vector3 Chest => transform.position + Vector3.up * (life == Life.Up ? 1.15f : 0.4f);
    public Vector3 AimDir => Quaternion.Euler(pitch, yaw, 0) * Vector3.forward;
    public Vector3 Muzzle => isPlayer ? PlayerView.MuzzlePoint : gun != null ? gun.TransformPoint(Active.def.muzzle) : Eye + AimDir * 0.5f;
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
        body.height = 1.75f;
        body.radius = 0.3f;
        body.center = new Vector3(0, 0.9f, 0);
        body.stepOffset = 0.4f;
        body.slopeLimit = 48;
        body.skinWidth = 0.03f;
        pistol = new Weapon(WeaponDef.Pistol);
        model = Bank.Make(Models[id], transform);
        Layers.Set(model, Layers.Survivor);
        rig = new Rig(model.transform);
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
            torch.range = 16;
            torch.spotAngle = 52;
            torch.innerSpotAngle = 14;
            torch.intensity = 9;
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
        if (isPlayer && Pilot.Drive(this, ref cmd, dt)) { }
        else
#endif
        if (isPlayer) GameInput.Read(ref cmd);
        else bot.Think(ref cmd, dt);
        Step(cmd, dt);
        Pose(dt);
    }

    public void Step(Cmd c, float dt)
    {
        yaw = c.yaw;
        pitch = Mathf.Clamp(c.pitch - viewKick, -85, 85);
        viewKick = Mathf.Lerp(viewKick, 0, dt * 7);
        hurtFlash = Mathf.MoveTowards(hurtFlash, 0, dt * 1.8f);
        dust = Mathf.MoveTowards(dust, 0, dt * 0.45f);
        temp = Mathf.Max(0, temp - dt * 0.27f);
        shoveTime -= dt;
        if (c.light) { lightOn = !lightOn; Sfx.Play("ui", Eye, 0.5f); }

        if (life == Life.Down)
        {
            down -= dt * (reviver != null ? 0 : 3);
            if (down <= 0) { Die(); return; }
            if (reviver == null) revived = Mathf.MoveTowards(revived, 0, dt * 0.5f);
        }
        bool busy = healing > 0 || reviving > 0;
        crouching = c.crouch && life == Life.Up;
        float top = life == Life.Down ? 0 : crouching ? 2.1f : c.walk ? 2.3f : 4.7f;
        if (Total < 40) top *= Mathf.Lerp(0.62f, 1, Total / 40);
        if (busy) top = 0;
        if (dust > 0) top *= 0.75f;
        Vector3 want = Quaternion.Euler(0, yaw, 0) * new Vector3(c.move.x, 0, c.move.y) * top;
        planar = Vector3.MoveTowards(planar, want, dt * (body.isGrounded ? 32 : 9));
        if (body.isGrounded)
        {
            velocity.y = -2;
            if (c.jump && life == Life.Up && !busy && !crouching) velocity.y = 4.6f;
        }
        else velocity.y -= 13.5f * dt;
        if (body.enabled) body.Move((planar + Vector3.up * velocity.y) * dt);
        if (transform.position.y < -30) transform.position = Game.Map.start[id];
        speed = planar.magnitude;
        moving = speed > 0.6f;
        eyeHeight = Mathf.Lerp(eyeHeight, life == Life.Down ? 0.55f : crouching ? 1.05f : 1.62f, dt * 11);
        body.height = Mathf.Lerp(body.height, life == Life.Down ? 0.8f : crouching ? 1.2f : 1.75f, dt * 11);
        body.center = Vector3.up * (body.height * 0.5f + 0.03f);

        var w = Active;
        w.Tick(this, dt);
        if (life == Life.Up)
        {
            if (c.next || c.slot == 1 || c.slot == 2)
            {
                bool p = c.slot == 0 ? !usePistol : c.slot == 2;
                if (primary != null && p != usePistol) { usePistol = p; Active.reloading = 0; Active.ready = 0.3f; Sfx.Play("pickup", Eye, 0.4f); }
            }
            if (c.slot == 3 && dynamite > 0 && !busy) Throw();
            if (c.shove && !busy) Shove();
        }
        if (!busy && shoveTime < 0)
        {
            if (c.reload) w.StartReload(this);
            if (c.fire) w.Fire(this, c.fireDown);
        }
        Interact(c, dt);

        float half = Mathf.Floor(rig.phase * 2);
        if (half != lastPhase && speed > 1 && body.isGrounded) Sfx.Play("step" + Random.Range(0, 4), Position, speed > 3 ? 0.35f : 0.12f, 16);
        lastPhase = half;
        if (torch != null)
        {
            torch.enabled = lightOn;
            torch.transform.SetPositionAndRotation(Eye + AimDir * 0.35f - transform.up * 0.2f, Quaternion.Euler(pitch, yaw, 0));
        }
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
            if (reviving >= 4) { mate.GetUp(); reviving = 0; mate.reviver = null; Director.Say(Name + ", " + mate.Name + " adlı arkadaşını kaldırdı"); }
        }
        else
        {
            if (reviving > 0) foreach (var o in All) if (o.reviver == this) o.reviver = null;
            reviving = 0;
        }
        if (mate == null && c.heal && medkit && hp < 95)
        {
            if (healing == 0) Sfx.Play("heal", Eye, 0.7f);
            healing += dt;
            if (healing >= 3.6f) { healing = 0; medkit = false; hp = Mathf.Max(hp, hp + (100 - hp) * 0.8f); temp = 0; downs = 0; }
        }
        else healing = 0;
        if (isPlayer && c.useDown && mate == null) Usable.Try(this);
    }

    void Shove()
    {
        if (shoveTime > -0.35f) return;
        shoveTime = 0.32f;
        Active.reloading = 0;
        Sfx.Play("shove", Eye, 0.8f);
        for (int i = Zombie.All.Count - 1; i >= 0; i--)
        {
            var z = Zombie.All[i];
            Vector3 d = z.transform.position - Position;
            d.y = 0;
            if (d.magnitude < 2.1f && Vector3.Angle(d, Quaternion.Euler(0, yaw, 0) * Vector3.forward) < 65) z.Stagger(d.normalized);
        }
    }

    void Throw()
    {
        dynamite--;
        Dynamite.Throw(Eye + AimDir * 0.5f, AimDir * 13 + Vector3.up * 3.2f, this);
    }

    public void OnShot()
    {
        lastShot = Time.time;
        viewKick += Active.def.kick * (crouching ? 0.6f : 1);
        if (isPlayer) PlayerView.Kick(Active.def.kick);
    }

    public void Hurt(float dmg, Vector3 from)
    {
        if (life == Life.Dead || Game.State != GameState.Playing) return;
        if (!isPlayer) dmg *= 0.6f;
        lastHurt = Time.time;
        hurtFlash = Mathf.Min(1, hurtFlash + 0.25f + dmg * 0.02f);
        hurtFrom = from;
        healing = 0;
        Director.Stress(this, dmg);
        if (isPlayer) { Sfx.Play("hurt", Eye, 0.6f); PlayerView.Punch(dmg); }
        if (life == Life.Down) { down -= dmg * 2; if (down <= 0) Die(); return; }
        float t = Mathf.Min(temp, dmg);
        temp -= t;
        hp -= dmg - t;
        if (hp > 0) return;
        if (downs >= 2) { Die(); return; }
        life = Life.Down;
        downs++;
        down = 300;
        hp = 0;
        temp = 0;
        revived = 0;
        usePistol = true;
        Active.reloading = 0;
        Director.Say(Name + " yere düştü!");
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
        Director.Say(Name + " öldü");
        Game.CheckLost();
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
        }
        model.transform.localPosition = Vector3.zero;
        model.transform.rotation = Quaternion.Euler(0, yaw, 0);
        downBlend = Mathf.MoveTowards(downBlend, life == Life.Up ? 0 : 1, dt * 3.2f);
        float s = rig.scale;
        Vector3 local = Quaternion.Euler(0, -yaw, 0) * planar;
        Vector3 dir = speed > 0.1f ? local / Mathf.Max(speed, 0.01f) : Vector3.forward;

        if (life != Life.Up || downBlend > 0.01f) { Fallen(dt); return; }

        float cr = crouching ? 1 : 0, lean = Mathf.Clamp(local.z, -2, 4.7f) * 2.2f;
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
        if (healing > 0 || reviving > 0) low = 1.4f;
        Quaternion g = aim * Quaternion.Euler(low * 26, low * -24, 0);
        Vector3 shoulder = (rig.pos[(int)B.upperarm_r] + rig.pos[(int)B.upperarm_l]) * 0.5f;
        bool pis = w.def == WeaponDef.Pistol;
        float push = shoveTime > 0 ? Mathf.Sin(shoveTime / 0.32f * Mathf.PI) * 0.22f : 0;
        Vector3 at = shoulder + g * (pis ? new Vector3(0.03f, 0.05f, 0.46f + push) : new Vector3(0.09f, 0.0f, 0.2f + push)) * s;
        at.z -= w.recoil * 0.025f;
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
        if (w.reloading > 0) lg += new Vector3(0, -0.12f - 0.08f * Mathf.Sin(w.reloading * 7), -0.1f);
        bool pis = w.def == WeaponDef.Pistol;
        rig.Grip(true, at + g * lg, g * (pis ? new Vector3(0.3f, 0.12f, 0.9f) : new Vector3(0.38f, 0.16f, 0.9f)), g * (pis ? new Vector3(0.1f, 1, 0.1f) : new Vector3(-0.85f, 0.4f, 0.2f)), new Vector3(-0.7f, -0.8f, -0.1f), s);
    }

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
