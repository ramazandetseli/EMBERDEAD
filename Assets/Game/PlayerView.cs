using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

public class PlayerView : MonoBehaviour
{
    public static Camera Cam;
    public static Light Torch;
    public static Vector3 MuzzlePoint, PortPoint;
    static float kick, punch, side, dip, tilt;
    Light fill;
    struct Spring
    {
        public Vector3 x, v;
        public void Tick(Vector3 to, float k, float c, float dt)
        {
            int n = Mathf.Max(1, Mathf.CeilToInt(dt / 0.008f));
            float h = dt / n;
            for (int i = 0; i < n; i++) { v += ((to - x) * k - v * c) * h; x += v * h; }
        }
    }
    Spring heft, twist, thump;
    static Vector3 jarTurn, jarPush;
    float foot, wasSpeed, fidget = 5, was;
    Transform hold, gun;
    Gun parts;
    Hands hands;
    Rig arms;
    WeaponDef shown;
    float thrust, swap, lowered, runBlend, air, eyeY, wall = 1, near = 1;
    Vector2 sway, lagV;
    float lastYaw, lastPitch, roll;
    int watch;

    void Awake()
    {
        kick = punch = dip = tilt = 0;
        jarTurn = jarPush = Vector3.zero;
        var g = new GameObject("PlayerCamera") { tag = "MainCamera" };
        Cam = g.AddComponent<Camera>();
        g.AddComponent<AudioListener>();
        g.AddComponent<Limiter>();
        Cam.nearClipPlane = 0.03f;
        Cam.farClipPlane = 260;
        Cam.fieldOfView = Game.Fov;
        Cam.clearFlags = CameraClearFlags.SolidColor;
        Cam.backgroundColor = new Color(0.012f, 0.016f, 0.024f);
        var d = Cam.GetUniversalAdditionalCameraData();
        d.renderPostProcessing = true;
        d.antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing;
        d.dithering = true;
        Torch = new GameObject("Torch").AddComponent<Light>();
        Torch.transform.SetParent(g.transform, false);
        Torch.type = LightType.Spot;
        Torch.range = 26;
        Torch.spotAngle = 58;
        Torch.innerSpotAngle = 16;
        Torch.intensity = 7;
        Torch.color = new Color(1, 0.975f, 0.93f);
        Torch.shadows = LightShadows.Soft;
        Torch.shadowNearPlane = 0.7f;
        Torch.enabled = false;
        fill = new GameObject("dolgu").AddComponent<Light>();
        fill.transform.SetParent(g.transform, false);
        fill.transform.localPosition = new Vector3(-0.22f, 0.3f, 0.2f);
        fill.type = LightType.Point;
        fill.range = 1.3f;
        fill.color = new Color(1, 0.95f, 0.88f);
        fill.intensity = 0;
        Pose(Game.Map.outside + new Vector3(1.5f, 1.7f, -14), Quaternion.Euler(-3, 3, 0));
    }

    static void Pose(Vector3 p, Quaternion r) => Cam.transform.SetPositionAndRotation(p, r);

    public static void Kick(Weapon w)
    {
        kick = Mathf.Min(kick + w.def.up * (w.def.auto ? 1.25f : 0.8f), 6.5f);
        tilt = Mathf.Clamp(tilt + Random.Range(-1f, 1f) * (0.6f + w.def.side), -4, 4);
    }

    public static void Jar(Vector3 turn, Vector3 push) { jarTurn += turn; jarPush += push; }
    public static void Dip(float k) => dip = Mathf.Min(1.2f, dip + k);
    public static void Punch(float d) { punch = Mathf.Min(1, punch + d * 0.04f); side = Random.value < 0.5f ? -1 : 1; }

    void LateUpdate()
    {
        float dt = Time.deltaTime, t = Time.time;
        if (Game.State == GameState.Menu)
        {
            Vector3 p = Game.Map.outside + new Vector3(1.5f + Mathf.Sin(t * 0.07f) * 1.6f, 1.75f + Mathf.Sin(t * 0.31f) * 0.05f, -14 + Mathf.PingPong(t * 0.35f, 16));
            Pose(p, Quaternion.Euler(-3 + Mathf.Sin(t * 0.23f), 2 + Mathf.Sin(t * 0.11f) * 9, 0));
            return;
        }
        var s = Game.Player;
        if (s == null) return;
        if (!s.Alive) { Spectate(s, dt); return; }
        if (arms == null) Build(s);
        kick = Mathf.Lerp(kick, 0, 1 - Mathf.Exp(-dt * (s.Active.def.auto ? 15 : 9)));
        tilt = Mathf.Lerp(tilt, 0, 1 - Mathf.Exp(-dt * 10));
        dip = Mathf.MoveTowards(dip, 0, dt * (1 + dip * 3.2f));
        punch = Mathf.MoveTowards(punch, 0, dt * 2.4f);
        float aim = Mathf.SmoothStep(0, 1, s.aimT), sp = Mathf.Clamp01(s.speed / 5);
        air = Mathf.MoveTowards(air, s.Airborne ? 1 : 0, dt * 5);
        sp *= 1 - 0.8f * air;
        float gait = s.Gait * Mathf.PI * 2, down = -Mathf.Cos(gait * 2 - 0.7f), sideways = Mathf.Sin(gait);
        float view = sp * Mathf.Lerp(1, 0.3f, aim) * (1 + s.sprint * 0.3f) * Game.Bob * 2;
        float height = s.Eye.y;
        if (Mathf.Abs(height - eyeY) > 0.9f) eyeY = height;
        eyeY = s.Airborne ? height : Mathf.Lerp(eyeY, height, 1 - Mathf.Exp(-dt * 16));
        float shake = Director.Shake * Director.Shake;
        var n = new Vector3(Mathf.PerlinNoise(t * 24, 1) - 0.5f, Mathf.PerlinNoise(t * 24, 7) - 0.5f, Mathf.PerlinNoise(t * 24, 13) - 0.5f) * shake;
        var blade = s.Active;
        thump.v += jarTurn * (1.5f * Game.Bob + 0.35f);
        heft.v += jarPush;
        twist.v += jarTurn * 2.2f;
        jarTurn = jarPush = Vector3.zero;
        thump.Tick(Vector3.zero, 210, 17, dt);
        float coil = blade.swing >= 0 ? Mathf.Sin(Mathf.InverseLerp(0, 0.42f, blade.swing) * Mathf.PI) * Game.Bob * (blade.heavy ? 2.4f : 1.3f) : 0;
        float lash = blade.swing >= 0 ? Mathf.Sin(Mathf.InverseLerp(0.22f, 0.85f, blade.swing) * Mathf.PI) * Game.Bob * 2 * (blade.heavy ? 1.5f : 1) : 0, turn = blade.def.blade ? Mathf.Sin(Blade.Roll(blade) * Mathf.Deg2Rad) : 0;
        roll = Mathf.Lerp(roll, s.life == Life.Down ? 13 : -s.cmd.move.x * 0.35f, dt * 6);
        float hurt = s.Total < 35 && s.life == Life.Up ? (1 - s.Total / 35) * Mathf.Sin(t * 1.3f) : 0;
        Vector3 eye = new Vector3(s.Eye.x, eyeY, s.Eye.z) + Vector3.up * (down * 0.0105f * view - Mathf.Sin(Mathf.Min(dip, 1) * Mathf.PI * 0.5f) * 0.11f) + Quaternion.Euler(0, s.yaw, 0) * Vector3.right * (-sideways * 0.008f * view);
        Pose(eye + n * 0.25f, Quaternion.Euler(s.pitch + punch * 5 + n.x * 9 + (lash * 1.1f - coil * 0.7f) * (1 - Mathf.Abs(turn)) + thump.x.x, s.yaw + punch * side * 3 + n.y * 9 + (lash * 1.5f - coil) * turn + thump.x.y, roll - (lash * 1.3f - coil * 0.8f) * turn + thump.x.z + n.z * 14 + punch * side * 5 + tilt * 0.35f - sideways * 0.16f * view + hurt * 1.6f));
        float fov = Mathf.Lerp(Game.Fov - (s.crouching ? 3 : 0) + s.sprint * 3, Mathf.Min(Game.Fov, s.Active.def.aimFov), aim);
        Cam.fieldOfView = Mathf.Lerp(Cam.fieldOfView, fov, 1 - Mathf.Exp(-dt * 9));
        GameInput.zoom = Mathf.Lerp(1, Mathf.Tan(s.Active.def.aimFov * 0.5f * Mathf.Deg2Rad) / Mathf.Tan(Game.Fov * 0.5f * Mathf.Deg2Rad), aim);
        Torch.enabled = s.lightOn && Game.State != GameState.Lost;
        float ahead = Physics.Raycast(Cam.transform.position, Cam.transform.forward, out var hit, 6, Layers.WorldMask, QueryTriggerInteraction.Ignore) ? hit.distance : 6;
        float body = Physics.Raycast(Cam.transform.position, Cam.transform.forward, out var hz, 6, 1 << Layers.Body, QueryTriggerInteraction.Collide) ? hz.distance : 6;
        float ahead2 = ahead;
        near = Mathf.Lerp(near, Mathf.Lerp(0.08f, 1, body / 6), 1 - Mathf.Exp(-dt * 6));
        for (int i = -1; i < 2; i += 2)
            if (Physics.Raycast(Cam.transform.position, Quaternion.AngleAxis(i * 24, Cam.transform.up) * Cam.transform.forward, out var beside, 6, Layers.WorldMask, QueryTriggerInteraction.Ignore)) ahead2 = Mathf.Min(ahead2, beside.distance * 1.35f);
        wall = Mathf.Lerp(wall, Mathf.Lerp(0.14f, 1, ahead2 / 6), 1 - Mathf.Exp(-dt * 7));
        Torch.intensity = (3 + 66 * Game.Torch * Game.Torch) * wall * near;
        Torch.range = Mathf.Lerp(18, 40, Game.Torch);
        Torch.transform.localPosition = new Vector3(-0.13f, 0.17f, Mathf.Min(0.66f, Mathf.Max(0, ahead - 0.2f)));
        fill.intensity = Torch.enabled ? 0.05f + 0.16f * Game.Torch : 0.02f;
        Torch.transform.localRotation = Quaternion.Euler(-sway.y * 0.6f + 1.2f, sway.x * 0.6f + 0.6f, 0);
        Hold(s, dt, sp, t, aim, down, sideways);
    }

    void Spectate(Survivor me, float dt)
    {
        if (hold != null) hold.gameObject.SetActive(false);
        Torch.enabled = false;
        Survivor o = null;
        for (int i = 0; i < 4 && o == null; i++) { var q = Survivor.All[(watch + i) % Survivor.All.Count]; if (q.Alive) { o = q; watch = Survivor.All.IndexOf(q); } }
        if (o == null) return;
        Vector3 want = o.Eye + Vector3.up * 0.35f - Quaternion.Euler(12, o.yaw, 0) * Vector3.forward * 2.6f;
        if (Physics.Linecast(o.Eye, want, out var h, Layers.WorldMask, QueryTriggerInteraction.Ignore)) want = h.point + h.normal * 0.15f;
        Pose(Vector3.Lerp(Cam.transform.position, want, dt * 6), Quaternion.Slerp(Cam.transform.rotation, Quaternion.Euler(12, o.yaw, 0), dt * 5));
    }

    void Build(Survivor s)
    {
        string own = Survivor.Models[s.id];
        hold = Bank.Make(own + (Bank.Has(own + "_eller") ? "_eller" : "_fp"), Cam.transform).transform;
        foreach (var r in hold.GetComponentsInChildren<SkinnedMeshRenderer>()) { r.shadowCastingMode = ShadowCastingMode.Off; r.updateWhenOffscreen = true; }
        Layers.Set(hold.gameObject, Layers.Survivor);
        arms = new Rig(hold);
        hands = new Hands(hold);
        lastYaw = s.yaw;
        lastPitch = s.pitch;
    }

    void Hold(Survivor s, float dt, float sp, float t, float aim, float beat, float sideways)
    {
        var w = s.Active;
        if (shown != w.def)
        {
            if (gun != null) Destroy(gun.gameObject);
            shown = w.def;
            gun = Bank.Make(shown.model, Cam.transform).transform;
            Layers.Set(gun.gameObject, Layers.Survivor);
            foreach (var r in gun.GetComponentsInChildren<Renderer>()) r.shadowCastingMode = ShadowCastingMode.Off;
            parts = new Gun(gun);
            swap = 1;
        }
        swap = Mathf.MoveTowards(swap, 0, dt / shown.draw);
        Vector2 d = new Vector2(Mathf.DeltaAngle(lastYaw, s.yaw), s.pitch - lastPitch) / Mathf.Max(dt, 0.001f) * 0.012f;
        lastYaw = s.yaw;
        lastPitch = s.pitch;
        Inertia(s, dt, aim);
        Vector2 want = Vector2.ClampMagnitude(d * (0.35f + shown.weight * 0.3f), 3.2f) * Mathf.Lerp(1, 0.3f, aim);
        lagV += ((want - sway) * Mathf.Lerp(230, 150, shown.weight) - lagV * Mathf.Lerp(26, 20, shown.weight)) * Mathf.Min(dt, 0.03f);
        sway += lagV * Mathf.Min(dt, 0.03f);
        float busy = s.healing > 0 || s.reviving > 0 ? 1 : 0;
        lowered = Mathf.MoveTowards(lowered, busy, dt * 4);
        float down = Mathf.Max(swap * swap, lowered);
        float rl = 0;
        if (w.reloading > 0) rl = shown.perShell ? 0.75f : Mathf.Clamp01(Mathf.Min((shown.reload - w.reloading) * 5, w.reloading * 5));
        float push = s.shoveTime > 0 ? Mathf.Sin(s.shoveTime / Survivor.Push * Mathf.PI) : 0;
        runBlend = Mathf.SmoothStep(0, 1, s.sprint);
        float hip = 1 - aim, move = sp * Mathf.Lerp(1, 0.12f, aim), breath = (1 + (1 - s.stamina) * 2.5f) * Mathf.Lerp(1, 0.2f, aim), jolt = w.jolt * w.jolt;
        Vector3 at = Vector3.Lerp(shown.view, new Vector3(0, -shown.sightY, shown.sightZ), aim);
        at += new Vector3(-sideways * 0.006f, beat * 0.003f, 0) * (move * (1 + runBlend * 0.7f) * (0.4f + Game.Bob * 1.2f)) + heft.x * Mathf.Lerp(1, 0.25f, aim);
        at += (shown.small ? new Vector3(-0.02f, -0.012f, -0.03f) : new Vector3(-0.05f, 0.012f, 0.02f)) * runBlend;
        at += new Vector3(0, -0.035f * Mathf.Min(dip, 1) - 0.012f * jolt, 0.012f * jolt);
        if (s.Airborne) at.y += 0.012f;
        at += new Vector3(-sway.x * 0.0035f, sway.y * 0.0035f + (Mathf.PerlinNoise(t * 0.42f, 2) - 0.5f + 0.35f * Mathf.Sin(t * 1.25f + Mathf.PerlinNoise(t * 0.2f, 5) * 4)) * 0.0052f * breath, -kick * Mathf.Lerp(0.013f, 0.009f, aim) + push * 0.2f);
        at += new Vector3(-0.055f * rl - push * 0.07f, 0.045f * rl - down * 0.34f + kick * 0.0015f * hip, 0.05f * rl);
        if (s.crouching) at += new Vector3(-0.02f, 0.012f, 0) * hip;
        thrust = Mathf.MoveTowards(thrust, w.press > 0 && w.victim != null ? 1 : 0, dt * 7);
        if (shown.sort == Sort.Drill) at += new Vector3(-0.05f, 0.03f, 0.13f) * thrust + Random.insideUnitSphere * (w.press > 0 ? 0.0035f : 0);
        Quaternion g = Quaternion.Euler(-kick * Mathf.Lerp(1.35f, 0.3f, aim) + rl * -13 + down * 42 + sway.y * 0.7f + runBlend * (shown.small ? 16 : 7) + beat * move * 0.5f - jolt * 3.5f, -sway.x * 0.8f + rl * (shown.perShell ? -9 : 6) - push * 32 - runBlend * (shown.small ? 14 : 36) + tilt * 0.5f * hip, rl * (shown.perShell ? 17 : -30) + sway.x * 0.9f * hip + push * 20 + runBlend * 14 - sideways * move * 1.1f + tilt * hip + jolt * 3);
        if (shown.blade)
        {
            float bob = move * (0.4f + Game.Bob * 1.2f);
            at = shown.view + new Vector3(-sideways * 0.014f * bob - sway.x * 0.004f, beat * 0.01f * bob + sway.y * 0.004f + Mathf.Sin(t * 1.4f) * 0.003f * breath - down * 0.4f - 0.03f * Mathf.Min(dip, 1), push * 0.12f);
            at += new Vector3(0.03f, -0.07f, -0.02f) * runBlend;
            g = Quaternion.Euler(-56 + down * 40 + sway.y + beat * bob * 0.8f, -24 - sway.x * 0.9f, 6 - sideways * bob * 1.4f + runBlend * 22);
            if (w.swing >= 0) Slash(w, ref at, ref g);
        }
        g *= Quaternion.Euler(twist.x * Mathf.Lerp(1, 0.3f, aim) + new Vector3((Mathf.PerlinNoise(t * 0.36f, 9) - 0.5f) * 1.6f, (Mathf.PerlinNoise(t * 0.31f, 13) - 0.5f) * 1.9f, 0) * (breath * hip));
        Vector3 neck = arms.Bind(B.neck_01);
        Vector3 off = -neck + new Vector3(0, -0.055f, 0.0f);
        hold.localPosition = off;
        hold.localRotation = Quaternion.identity;
        gun.localPosition = at;
        gun.localRotation = g;
        MuzzlePoint = gun.TransformPoint(shown.muzzle);
        PortPoint = gun.TransformPoint(shown.port);

        arms.Begin(Vector3.zero, Quaternion.identity);
        bool pis = shown.small;
        if (shown.blade) { BladeArms(at - off, g, push, runBlend, dip, down); return; }
        if (!pis) arms.Turn(B.clavicle_l, Quaternion.Euler(0, 42, 0));
        arms.Spine();
        Vector3 origin = at - off;
        Vector3 rg = shown.gripR;
        if (shown.sort == Sort.Long && w.pump > 0)
        {
            float on = Mathf.Clamp01(Mathf.Min((0.6f - w.pump) / 0.13f, w.pump / 0.12f));
            rg = Vector3.Lerp(rg, shown.bolt + Vector3.back * (Survivor.Pump(w) / 0.1f * shown.travel), Mathf.SmoothStep(0, 1, on));
        }
        arms.Grip(false, origin + g * rg, g * new Vector3(-0.08f, 0.12f, 1), g * new Vector3(-0.1f, 1, 0), new Vector3(0.7f, -1, -0.1f), 1);
        Vector3 lg = shown.gripL;
        if (rl > 0.01f) lg = shown.perShell ? ShellHand(1 - w.reloading / shown.reload, lg) : MagHand(1 - w.reloading / shown.reload, lg, w.dry);
        parts.Tick(w, lg);
        lg.z -= Survivor.Rack(w);
        if (push > 0) lg += new Vector3(-0.08f, 0.02f, 0.1f) * push;
        arms.Grip(true, origin + g * lg, g * (pis ? new Vector3(0.3f, 0.12f, 0.9f) : new Vector3(0.38f, 0.16f, 0.9f)), g * (pis ? new Vector3(0.1f, 1, 0.1f) : new Vector3(-0.85f, 0.4f, 0.2f)), new Vector3(-0.75f, -1, 0), 1);
        arms.Apply();
        Fingers(w, pis, rl, dt);
        bool vis = lowered < 0.95f && !(shown.scope && s.aimT > 0.9f);
        if (gun.gameObject.activeSelf != vis) gun.gameObject.SetActive(vis);
        if (hold.gameObject.activeSelf != vis) hold.gameObject.SetActive(vis);
    }

    void Fingers(Weapon w, bool pis, float rl, float dt)
    {
        float pull = Time.time - w.fired < 0.07f ? 0.62f : 0.4f;
        hands.Curl(false, pis ? 0.62f : 0.75f, pull, pis ? 0.86f : shown.perShell ? 0.8f : 0.84f);
        float k = w.Progress;
        if (rl < 0.01f) hands.Curl(true, pis ? 0.3f : 0.35f, pis ? 0.72f : 0.55f, pis ? 0.78f : 0.6f);
        else if (shown.perShell) hands.Curl(true, 0.75f, 0.62f, k < 0.12f || k > 0.62f ? 0.4f : 0.72f);
        else
        {
            bool grab = k > shown.cues[0].at * 0.75f && k < shown.cues[2].at + 0.02f;
            hands.Curl(true, grab ? 0.5f : 0.2f, grab ? 0.72f : 0.35f, grab ? 0.78f : 0.4f);
        }
        hands.Tick(dt);
    }

    void Inertia(Survivor s, float dt, float aim)
    {
        float half = Mathf.Floor(s.Gait * 2), run = Mathf.InverseLerp(1, 5, s.speed), k = (0.35f + Game.Bob * 1.3f) * Mathf.Lerp(0.8f, 1.25f, shown.weight);
        if (half != foot && s.speed > 0.7f && !s.Airborne)
        {
            float hard = Mathf.Lerp(0.35f, 1, run) * Random.Range(0.7f, 1.25f) * k, side = half > 0 ? 1 : -1;
            heft.v += new Vector3(side * 0.05f * Random.Range(0.6f, 1.3f), -0.16f, Random.Range(-0.03f, 0.02f)) * hard;
            twist.v += new Vector3(Random.Range(9f, 17f), side * Random.Range(3f, 10f), side * -Random.Range(7f, 15f)) * hard;
        }
        foot = half;
        float push = (s.speed - wasSpeed) / Mathf.Max(dt, 0.001f);
        wasSpeed = s.speed;
        heft.v += new Vector3(0, 0, Mathf.Clamp(-push, -14, 14) * 0.012f * k) * Mathf.Min(1, dt * 60);
        if (s.ActiveJolt > was + 0.2f)
        {
            heft.v += new Vector3(Random.Range(-0.04f, 0.02f), -0.13f, 0.06f);
            twist.v += new Vector3(Random.Range(20f, 34f), Random.Range(-14f, 6f), Random.Range(12f, 30f));
        }
        was = s.ActiveJolt;
        if ((fidget -= dt) < 0)
        {
            fidget = Random.Range(3.5f, 9f);
            if (s.speed < 0.3f && aim < 0.1f && !Director.Danger) { heft.v += new Vector3(Random.Range(-0.05f, 0.05f), Random.Range(-0.07f, 0.03f), 0); twist.v += Random.insideUnitSphere * 26; }
        }
        heft.Tick(Vector3.zero, Mathf.Lerp(130, 80, shown.weight), Mathf.Lerp(13, 9.5f, shown.weight), dt);
        twist.Tick(Vector3.zero, Mathf.Lerp(120, 75, shown.weight), Mathf.Lerp(12, 9, shown.weight), dt);
    }

    static Vector3 Path(float k, float[] at, Vector3[] p)
    {
        for (int i = 1; i < at.Length; i++)
        {
            if (k > at[i]) continue;
            float t = Mathf.InverseLerp(at[i - 1], at[i], k), e = t * t * (3 - 2 * t);
            Vector3 q = Vector3.Lerp(p[i - 1], p[i], e);
            q.x -= Mathf.Sin(e * Mathf.PI) * 0.035f * Mathf.Min(1, (p[i] - p[i - 1]).magnitude * 6);
            return q;
        }
        return p[p.Length - 1];
    }

    Vector3 MagHand(float k, Vector3 rest, bool dry)
    {
        float a = shown.cues[0].at, b = shown.cues[1].at, c = shown.cues[2].at, d = shown.cues[3].at;
        Vector3 well = shown.well, belt = new Vector3(-0.15f, -0.4f, 0.02f), bolt = shown.bolt;
        return Path(k, new[] { 0, a * 0.8f, a, b, c - 0.07f, c, d - 0.03f, d + 0.03f, 1 }, new[] { rest, well, well + Vector3.down * 0.05f, belt, well + Vector3.down * 0.07f, well, dry ? bolt : well + new Vector3(-0.03f, -0.02f, 0), dry ? bolt + Vector3.back * 0.05f : rest, rest });
    }

    Vector3 ShellHand(float k, Vector3 rest)
    {
        Vector3 port = shown.well, belt = new Vector3(-0.14f, -0.36f, 0.03f);
        return Path(k, new[] { 0, 0.14f, 0.36f, 0.5f, 0.64f, 1 }, new[] { belt, belt, port + new Vector3(0, -0.04f, -0.05f), port + new Vector3(0, 0.012f, 0.03f), port + new Vector3(-0.02f, -0.03f, -0.01f), belt });
    }

    static void Slash(Weapon w, ref Vector3 at, ref Quaternion g)
    {
        var d = w.def;
        float k = w.swing, ready = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(0, 0.27f, k)), cut = k < Blade.Rest ? Mathf.Min(Blade.Arc(k), w.bite > 0 ? w.end : 1) : w.end, back = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(Blade.Rest + 0.02f, 1, k));
        if (w.blocked && k >= Blade.Rest) cut -= 0.3f * Mathf.Sin(Mathf.Clamp01((k - Blade.Rest) / 0.16f) * Mathf.PI * 0.5f);
        Vector3 p, idle = at;
        Quaternion q;
        if (d.stab && w.heavy)
        {
            Vector3 cock = new Vector3(0.21f, -0.13f, 0.2f), end = new Vector3(0.07f, -0.14f, 0.6f);
            p = Vector3.Lerp(Vector3.Lerp(at, cock, ready), end, cut);
            q = Quaternion.Slerp(Quaternion.Slerp(g, Quaternion.Euler(-34, -22, 60), ready), Quaternion.Euler(-8, -16, 78), cut);
        }
        else
        {
            float roll = Blade.Roll(w), whip = Mathf.Lerp(cut * cut, cut, cut), hand = Mathf.Lerp(-72, 40, cut), tip = Mathf.Lerp(-124, 70, whip), lift = Mathf.Abs(roll) > 20 ? 40 * Mathf.Sign(roll) : -16;
            Quaternion plane = Quaternion.Euler(0, 0, roll);
            Vector3 pivot = new Vector3(0.05f, -0.25f, 0.1f + 0.05f * Mathf.Sin(cut * Mathf.PI));
            float arm = (d.two ? 0.33f : 0.36f) + 0.1f * Mathf.Sin(Mathf.Clamp01(cut * 1.25f) * Mathf.PI * 0.75f);
            Vector3 to = pivot + plane * Quaternion.Euler(hand, 0, 0) * Vector3.forward * arm;
            Quaternion turn = plane * Quaternion.Euler(tip, 0, 0) * Quaternion.Euler(0, lift * (1 - 0.35f * cut), 0);
            p = Vector3.Lerp(at, to, ready);
            q = Quaternion.Slerp(g, turn, ready);
        }
        if (w.hold > 0.01f && w.victim != null)
        {
            Vector3 wound = Cam.transform.InverseTransformPoint(w.victim.Nick), edge = p + q * d.muzzle;
            p += Vector3.ClampMagnitude(wound - edge, 0.34f) * w.hold;
        }
        if (w.yank > 0) p += new Vector3(0.02f, 0.03f, -0.13f) * Mathf.Sin(w.yank / 0.15f * Mathf.PI);
        at = Vector3.Lerp(p, idle, back);
        g = Quaternion.Slerp(q, g, back);
    }

    void BladeArms(Vector3 origin, Quaternion g, float push, float run, float dip, float down)
    {
        arms.Spine();
        Vector3 along = g * new Vector3(0, -1, 0.3f), thumb = g * new Vector3(0, 0.3f, 1);
        arms.Grip(false, origin + g * shown.gripR, along, thumb, new Vector3(0.7f, -1, -0.1f), 1);
        if (shown.two) arms.Grip(true, origin + g * shown.gripL, along, thumb, new Vector3(-0.75f, -1, 0), 1);
        else
        {
            Vector3 guard = origin - gun.localPosition + new Vector3(-0.19f + push * 0.08f, -0.3f - down * 0.3f - 0.04f * run, 0.34f + push * 0.24f);
            arms.Grip(true, guard, new Vector3(0.35f, 0.35f, 0.85f), new Vector3(0.45f, 0.9f, -0.2f), new Vector3(-0.8f, -1, 0), 1);
        }
        arms.Apply();
        hands.Curl(false, 0.72f, 0.88f, 0.92f);
        hands.Curl(true, shown.two ? 0.72f : 0.25f, shown.two ? 0.88f : 0.42f, shown.two ? 0.92f : 0.5f);
        hands.Tick(Time.deltaTime);
        bool vis = lowered < 0.95f;
        if (gun.gameObject.activeSelf != vis) gun.gameObject.SetActive(vis);
        if (hold.gameObject.activeSelf != vis) hold.gameObject.SetActive(vis);
    }
}
