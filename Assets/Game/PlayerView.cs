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
    Spring heft, twist;
    float foot, wasSpeed, fidget = 5, was;
    Transform mag;
    Transform hold, gun;
    Rig arms;
    WeaponDef shown;
    float swap, lowered, runBlend, air, eyeY, wall = 1, near = 1;
    Transform can;
    Vector2 sway, lagV;
    float lastYaw, lastPitch, roll;
    int watch;

    void Awake()
    {
        kick = punch = dip = tilt = 0;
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
        Torch.color = new Color(1, 0.95f, 0.85f);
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
        float lash = blade.swing >= 0 ? Mathf.Sin(Mathf.InverseLerp(0.22f, 0.85f, blade.swing) * Mathf.PI) * Game.Bob * 2 * (blade.heavy ? 1.5f : 1) : 0, turn = blade.def.blade ? Mathf.Sin(Blade.Roll(blade) * Mathf.Deg2Rad) : 0;
        roll = Mathf.Lerp(roll, s.life == Life.Down ? 13 : -s.cmd.move.x * 1.1f, dt * 6);
        float hurt = s.Total < 35 && s.life == Life.Up ? (1 - s.Total / 35) * Mathf.Sin(t * 1.3f) : 0;
        Vector3 eye = new Vector3(s.Eye.x, eyeY, s.Eye.z) + Vector3.up * (down * 0.0105f * view - Mathf.Sin(Mathf.Min(dip, 1) * Mathf.PI * 0.5f) * 0.11f) + Quaternion.Euler(0, s.yaw, 0) * Vector3.right * (-sideways * 0.008f * view);
        Pose(eye + n * 0.25f, Quaternion.Euler(s.pitch + punch * 5 + n.x * 9 + lash * 1.1f * (1 - Mathf.Abs(turn)), s.yaw + punch * side * 3 + n.y * 9 + lash * turn * 1.5f, roll - lash * turn * 1.3f + n.z * 14 + punch * side * 5 + tilt * 0.35f - sideways * 0.16f * view + hurt * 1.6f));
        float fov = Mathf.Lerp(Game.Fov - (s.crouching ? 3 : 0) + s.sprint * 3, Mathf.Min(Game.Fov, s.Active.def.aimFov), aim);
        Cam.fieldOfView = Mathf.Lerp(Cam.fieldOfView, fov, 1 - Mathf.Exp(-dt * 9));
        GameInput.zoom = Mathf.Lerp(1, Mathf.Tan(s.Active.def.aimFov * 0.5f * Mathf.Deg2Rad) / Mathf.Tan(Game.Fov * 0.5f * Mathf.Deg2Rad), aim);
        Torch.enabled = s.lightOn && Game.State != GameState.Lost;
        float ahead = Physics.Raycast(Cam.transform.position, Cam.transform.forward, out var hit, 6, Layers.WorldMask, QueryTriggerInteraction.Ignore) ? hit.distance : 6;
        float body = Physics.Raycast(Cam.transform.position, Cam.transform.forward, out var hz, 6, 1 << Layers.Body, QueryTriggerInteraction.Collide) ? hz.distance : 6;
        near = Mathf.Lerp(near, Mathf.Lerp(0.16f, 1, body / 6), 1 - Mathf.Exp(-dt * 6));
        wall = Mathf.Lerp(wall, Mathf.Lerp(0.22f, 1, ahead / 6), 1 - Mathf.Exp(-dt * 7));
        Torch.intensity = (3 + 66 * Game.Torch * Game.Torch) * wall * near;
        Torch.range = Mathf.Lerp(18, 40, Game.Torch);
        Torch.transform.localPosition = new Vector3(-0.13f, 0.19f, Mathf.Min(0.28f, Mathf.Max(0, ahead - 0.2f)));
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
        hold = Bank.Make(Survivor.Models[s.id] + "_fp", Cam.transform).transform;
        foreach (var r in hold.GetComponentsInChildren<SkinnedMeshRenderer>()) { r.shadowCastingMode = ShadowCastingMode.Off; r.updateWhenOffscreen = true; }
        Layers.Set(hold.gameObject, Layers.Survivor);
        arms = new Rig(hold);
        lastYaw = s.yaw;
        lastPitch = s.pitch;
    }

    void Hold(Survivor s, float dt, float sp, float t, float aim, float beat, float sideways)
    {
        var w = s.Active;
        if (shown != w.def)
        {
            if (gun != null) Destroy(gun.gameObject);
            if (mag != null) Destroy(mag.gameObject);
            shown = w.def;
            gun = Bank.Make(shown.model, Cam.transform).transform;
            Layers.Set(gun.gameObject, Layers.Survivor);
            foreach (var r in gun.GetComponentsInChildren<Renderer>()) r.shadowCastingMode = ShadowCastingMode.Off;
            can = mag = null;
            swap = 1;
        }
        Mute(w);
        swap = Mathf.MoveTowards(swap, 0, dt / shown.draw);
        Vector2 d = new Vector2(Mathf.DeltaAngle(lastYaw, s.yaw), s.pitch - lastPitch) / Mathf.Max(dt, 0.001f) * 0.012f;
        lastYaw = s.yaw;
        lastPitch = s.pitch;
        Inertia(s, dt, aim);
        Vector2 want = Vector2.ClampMagnitude(d * (0.7f + shown.weight * 0.6f), 7) * Mathf.Lerp(1, 0.3f, aim);
        lagV += ((want - sway) * Mathf.Lerp(150, 85, shown.weight) - lagV * Mathf.Lerp(17, 11.5f, shown.weight)) * Mathf.Min(dt, 0.03f);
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
        at += (shown == WeaponDef.Pistol ? new Vector3(-0.02f, -0.012f, -0.03f) : new Vector3(-0.05f, 0.012f, 0.02f)) * runBlend;
        at += new Vector3(0, -0.035f * Mathf.Min(dip, 1) - 0.012f * jolt, 0.012f * jolt);
        if (s.Airborne) at.y += 0.012f;
        at += new Vector3(-sway.x * 0.0035f, sway.y * 0.0035f + (Mathf.PerlinNoise(t * 0.42f, 2) - 0.5f + 0.35f * Mathf.Sin(t * 1.25f + Mathf.PerlinNoise(t * 0.2f, 5) * 4)) * 0.0052f * breath, -kick * Mathf.Lerp(0.013f, 0.009f, aim) + push * 0.2f);
        at += new Vector3(-0.055f * rl - push * 0.07f, 0.045f * rl - down * 0.34f + kick * 0.0015f * hip, 0.05f * rl);
        if (s.crouching) at += new Vector3(-0.02f, 0.012f, 0) * hip;
        Quaternion g = Quaternion.Euler(-kick * Mathf.Lerp(1.35f, 0.3f, aim) + rl * -13 + down * 42 + sway.y * 0.7f + runBlend * (shown == WeaponDef.Pistol ? 16 : 7) + beat * move * 0.5f - jolt * 3.5f, -sway.x * 0.8f + rl * (shown.perShell ? -9 : 6) - push * 32 - runBlend * (shown == WeaponDef.Pistol ? 14 : 36) + tilt * 0.5f * hip, rl * (shown.perShell ? 17 : -30) + sway.x * 0.9f * hip + push * 20 + runBlend * 14 - sideways * move * 1.1f + tilt * hip + jolt * 3);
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
        bool pis = shown == WeaponDef.Pistol;
        if (shown.blade) { BladeArms(at - off, g, push, runBlend, dip, down); return; }
        if (!pis) arms.Turn(B.clavicle_l, Quaternion.Euler(0, 42, 0));
        arms.Spine();
        Vector3 origin = at - off;
        arms.Grip(false, origin + g * shown.gripR, g * new Vector3(-0.08f, 0.12f, 1), g * new Vector3(-0.1f, 1, 0), new Vector3(0.7f, -1, -0.1f), 1);
        Vector3 lg = shown.gripL;
        if (rl > 0.01f)
        {
            if (shown.perShell) lg = Vector3.Lerp(lg, new Vector3(-0.03f, -0.13f - 0.13f * Mathf.Sin(w.reloading / shown.reload * Mathf.PI), 0.04f), rl);
            else lg = MagHand(1 - w.reloading / shown.reload, lg, w.dry);
        }
        Mag(w, origin, g, lg);
        lg.z -= Survivor.Pump(w);
        if (push > 0) lg += new Vector3(-0.08f, 0.02f, 0.1f) * push;
        arms.Grip(true, origin + g * lg, g * (pis ? new Vector3(0.3f, 0.12f, 0.9f) : new Vector3(0.38f, 0.16f, 0.9f)), g * (pis ? new Vector3(0.1f, 1, 0.1f) : new Vector3(-0.85f, 0.4f, 0.2f)), new Vector3(-0.75f, -1, 0), 1);
        arms.Apply();
        bool vis = lowered < 0.95f;
        if (gun.gameObject.activeSelf != vis) gun.gameObject.SetActive(vis);
        if (hold.gameObject.activeSelf != vis) hold.gameObject.SetActive(vis);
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
        bool pis = shown == WeaponDef.Pistol;
        float a = shown.cues[0].at, b = shown.cues[1].at, c = shown.cues[2].at, d = shown.cues[3].at;
        Vector3 well = pis ? new Vector3(-0.012f, -0.12f, -0.055f) : new Vector3(-0.01f, -0.13f, 0.075f), belt = new Vector3(-0.16f, -0.36f, -0.05f), bolt = pis ? new Vector3(-0.02f, 0.028f, -0.02f) : new Vector3(-0.035f, 0.02f, 0.03f);
        return Path(k, new[] { 0, a * 0.8f, a, b, c - 0.07f, c, d - 0.03f, d + 0.03f, 1 }, new[] { rest, well, well + Vector3.down * 0.05f, belt, well + Vector3.down * 0.07f, well + Vector3.up * 0.012f, dry ? bolt : well + new Vector3(-0.03f, -0.02f, 0), dry ? bolt + Vector3.back * 0.05f : rest, rest });
    }

    void Mag(Weapon w, Vector3 origin, Quaternion g, Vector3 lg)
    {
        bool on = w.reloading > 0 && !shown.perShell;
        float k = on ? 1 - w.reloading / shown.reload : 0;
        on &= k > shown.cues[0].at && k < shown.cues[2].at;
        if (mag == null)
        {
            if (!on) return;
            var o = GameObject.CreatePrimitive(PrimitiveType.Cube);
            Destroy(o.GetComponent<Collider>());
            mag = o.transform;
            mag.SetParent(Cam.transform, false);
            mag.localScale = shown == WeaponDef.Pistol ? new Vector3(0.018f, 0.1f, 0.028f) : new Vector3(0.02f, 0.15f, 0.052f);
            o.layer = Layers.Survivor;
            var r = o.GetComponent<MeshRenderer>();
            r.sharedMaterial = Dark();
            r.shadowCastingMode = ShadowCastingMode.Off;
        }
        if (mag.gameObject.activeSelf != on) mag.gameObject.SetActive(on);
        if (!on) return;
        mag.localPosition = gun.localPosition + g * (lg + new Vector3(0.006f, 0.035f, 0.004f));
        mag.localRotation = g * Quaternion.Euler(shown == WeaponDef.Pistol ? 12 : 8, 0, 0);
    }

    Material Dark()
    {
        Material any = null;
        foreach (var r in gun.GetComponentsInChildren<MeshRenderer>())
            foreach (var m in r.sharedMaterials)
            {
                if (m == null) continue;
                if (m.name.StartsWith("rubber") || m.name.StartsWith("paintmetal_2")) return m;
                if (any == null && !m.name.StartsWith("lamp")) any = m;
            }
        return any;
    }

    static void Slash(Weapon w, ref Vector3 at, ref Quaternion g)
    {
        var d = w.def;
        float k = w.swing, ready = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(0, 0.28f, k)), cut = Mathf.InverseLerp(0.29f, 0.6f, k), back = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(0.64f, 1, k));
        cut = cut * (1.55f - 0.55f * cut);
        if (d.stab && w.heavy)
        {
            Vector3 cock = new Vector3(0.2f, -0.15f, 0.24f), end = new Vector3(0.1f, -0.16f, 0.58f);
            Vector3 p = Vector3.Lerp(Vector3.Lerp(at, cock, ready), end, cut);
            Quaternion q = Quaternion.Slerp(Quaternion.Slerp(g, Quaternion.Euler(-34, -22, 60), ready), Quaternion.Euler(-19, -26, 74), cut);
            at = Vector3.Lerp(p, at, back);
            g = Quaternion.Slerp(q, g, back);
            return;
        }
        float roll = Blade.Roll(w), hand = Mathf.Lerp(-64, 34, cut), tip = Mathf.Lerp(-112, 66, cut), lift = Mathf.Abs(roll) > 20 ? 40 * Mathf.Sign(roll) : -16;
        Quaternion plane = Quaternion.Euler(0, 0, roll);
        Vector3 pivot = new Vector3(0.05f, -0.25f, 0.12f);
        Vector3 to = pivot + plane * Quaternion.Euler(hand, 0, 0) * Vector3.forward * (d.two ? 0.36f : 0.42f);
        Quaternion turn = plane * Quaternion.Euler(tip, 0, 0) * Quaternion.Euler(0, lift, 0);
        at = Vector3.Lerp(Vector3.Lerp(at, to, ready), at, back);
        g = Quaternion.Slerp(Quaternion.Slerp(g, turn, ready), g, back);
    }

    void BladeArms(Vector3 origin, Quaternion g, float push, float run, float dip, float down)
    {
        Vector3 along = g * new Vector3(0, -1, 0.3f), thumb = g * new Vector3(0, 0.3f, 1);
        arms.Grip(false, origin + g * shown.gripR, along, thumb, new Vector3(0.7f, -1, -0.1f), 1);
        if (shown.two) arms.Grip(true, origin + g * shown.gripL, along, thumb, new Vector3(-0.75f, -1, 0), 1);
        else
        {
            Vector3 guard = origin - gun.localPosition + new Vector3(-0.19f + push * 0.08f, -0.3f - down * 0.3f - 0.04f * run, 0.34f + push * 0.24f);
            arms.Grip(true, guard, new Vector3(0.35f, 0.35f, 0.85f), new Vector3(0.45f, 0.9f, -0.2f), new Vector3(-0.8f, -1, 0), 1);
        }
        arms.Apply();
        bool vis = lowered < 0.95f;
        if (gun.gameObject.activeSelf != vis) gun.gameObject.SetActive(vis);
        if (hold.gameObject.activeSelf != vis) hold.gameObject.SetActive(vis);
    }

    void Mute(Weapon w)
    {
        if (can == null)
        {
            if (!w.quiet) return;
            var g = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            Destroy(g.GetComponent<Collider>());
            can = g.transform;
            can.SetParent(gun, false);
            can.localRotation = Quaternion.Euler(90, 0, 0);
            can.localScale = new Vector3(0.03f, 0.07f, 0.03f);
            can.localPosition = shown.muzzle + new Vector3(0, 0, 0.065f);
            g.layer = Layers.Survivor;
            var r = g.GetComponent<MeshRenderer>();
            r.sharedMaterial = gun.GetComponentInChildren<MeshRenderer>().sharedMaterial;
            r.shadowCastingMode = ShadowCastingMode.Off;
        }
        if (can.gameObject.activeSelf != w.quiet) can.gameObject.SetActive(w.quiet);
    }
}
