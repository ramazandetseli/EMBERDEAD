using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

public class PlayerView : MonoBehaviour
{
    public static Camera Cam;
    public static Light Torch;
    public static Vector3 MuzzlePoint, PortPoint;
    static float kick, punch, side, dip, tilt;
    Transform hold, gun;
    Rig arms;
    WeaponDef shown;
    float swap, lowered, runBlend, air, eyeY, wall = 1;
    Transform can;
    Vector2 sway;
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
        Cam.fieldOfView = 62;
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
        roll = Mathf.Lerp(roll, s.life == Life.Down ? 13 : -s.cmd.move.x * 1.1f, dt * 6);
        float hurt = s.Total < 35 && s.life == Life.Up ? (1 - s.Total / 35) * Mathf.Sin(t * 1.3f) : 0;
        Vector3 eye = new Vector3(s.Eye.x, eyeY, s.Eye.z) + Vector3.up * (down * 0.0105f * view - Mathf.Sin(Mathf.Min(dip, 1) * Mathf.PI * 0.5f) * 0.11f) + Quaternion.Euler(0, s.yaw, 0) * Vector3.right * (-sideways * 0.008f * view);
        Pose(eye + n * 0.25f, Quaternion.Euler(s.pitch + punch * 5 + n.x * 9, s.yaw + punch * side * 3 + n.y * 9, roll + n.z * 14 + punch * side * 5 + tilt * 0.35f - sideways * 0.16f * view + hurt * 1.6f));
        float fov = Mathf.Lerp(62 - (s.crouching ? 4 : 0) + s.sprint * 4, s.Active.def.aimFov, aim);
        Cam.fieldOfView = Mathf.Lerp(Cam.fieldOfView, fov, 1 - Mathf.Exp(-dt * 14));
        GameInput.zoom = Mathf.Lerp(1, Mathf.Tan(s.Active.def.aimFov * 0.5f * Mathf.Deg2Rad) / Mathf.Tan(31 * Mathf.Deg2Rad), aim);
        Torch.enabled = s.lightOn && Game.State != GameState.Lost;
        float ahead = Physics.Raycast(Cam.transform.position, Cam.transform.forward, out var hit, 6, Layers.WorldMask, QueryTriggerInteraction.Ignore) ? hit.distance : 6;
        wall = Mathf.Lerp(wall, Mathf.Lerp(0.22f, 1, ahead / 6), 1 - Mathf.Exp(-dt * 7));
        Torch.intensity = (1 + 19 * Game.Torch * Game.Torch) * wall;
        Torch.range = Mathf.Lerp(16, 32, Game.Torch);
        Torch.transform.localPosition = new Vector3(0.16f, -0.1f, 0.1f);
        Torch.transform.localRotation = Quaternion.Euler(-sway.y * 0.6f, sway.x * 0.6f, 0);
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
            shown = w.def;
            gun = Bank.Make(shown.model, Cam.transform).transform;
            Layers.Set(gun.gameObject, Layers.Survivor);
            foreach (var r in gun.GetComponentsInChildren<Renderer>()) r.shadowCastingMode = ShadowCastingMode.Off;
            can = null;
            swap = 1;
        }
        Mute(w);
        swap = Mathf.MoveTowards(swap, 0, dt / shown.draw);
        Vector2 d = new Vector2(Mathf.DeltaAngle(lastYaw, s.yaw), s.pitch - lastPitch) / Mathf.Max(dt, 0.001f) * 0.012f;
        lastYaw = s.yaw;
        lastPitch = s.pitch;
        sway = Vector2.Lerp(sway, Vector2.ClampMagnitude(d * (0.7f + shown.weight * 0.6f), 7) * Mathf.Lerp(1, 0.3f, aim), dt * Mathf.Lerp(12, 7, shown.weight));
        float busy = s.healing > 0 || s.reviving > 0 ? 1 : 0;
        lowered = Mathf.MoveTowards(lowered, busy, dt * 4);
        float down = Mathf.Max(swap * swap, lowered);
        float rl = 0;
        if (w.reloading > 0) rl = shown.perShell ? 0.75f : Mathf.Clamp01(Mathf.Min((shown.reload - w.reloading) * 5, w.reloading * 5));
        float push = s.shoveTime > 0 ? Mathf.Sin(s.shoveTime / 0.32f * Mathf.PI) : 0;
        runBlend = Mathf.SmoothStep(0, 1, s.sprint);
        float hip = 1 - aim, move = sp * Mathf.Lerp(1, 0.12f, aim), breath = (1 + (1 - s.stamina) * 2.5f) * Mathf.Lerp(1, 0.2f, aim), jolt = w.jolt * w.jolt;
        Vector3 at = Vector3.Lerp(shown.view, new Vector3(0, -shown.sightY, shown.sightZ), aim);
        at += new Vector3(-sideways * 0.012f, beat * 0.008f, 0) * (move * (1 + runBlend * 0.7f) * (0.4f + Game.Bob * 1.2f));
        at += (shown == WeaponDef.Pistol ? new Vector3(-0.02f, -0.012f, -0.03f) : new Vector3(-0.05f, 0.012f, 0.02f)) * runBlend;
        at += new Vector3(0, -0.035f * Mathf.Min(dip, 1) - 0.012f * jolt, 0.012f * jolt);
        if (s.Airborne) at.y += 0.012f;
        at += new Vector3(-sway.x * 0.0035f, sway.y * 0.0035f + Mathf.Sin(t * 1.4f) * 0.0024f * breath, -kick * Mathf.Lerp(0.013f, 0.009f, aim) + push * 0.2f);
        at += new Vector3(-0.03f * rl - push * 0.07f, -0.05f * rl - down * 0.34f + kick * 0.0015f * hip, -0.02f * rl);
        if (s.crouching) at += new Vector3(-0.02f, 0.012f, 0) * hip;
        Quaternion g = Quaternion.Euler(-kick * Mathf.Lerp(1.35f, 0.3f, aim) + rl * -13 + down * 42 + sway.y * 0.7f + runBlend * (shown == WeaponDef.Pistol ? 16 : 7) + beat * move * 0.5f - jolt * 3.5f, -sway.x * 0.8f + rl * -9 - push * 32 - runBlend * (shown == WeaponDef.Pistol ? 14 : 36) + tilt * 0.5f * hip, rl * 17 + sway.x * 0.9f * hip + push * 20 + runBlend * 14 - sideways * move * 1.1f + tilt * hip + jolt * 3);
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
        if (!pis) arms.Turn(B.clavicle_l, Quaternion.Euler(0, 42, 0));
        arms.Spine();
        Vector3 origin = at - off;
        arms.Grip(false, origin + g * shown.gripR, g * new Vector3(-0.08f, 0.12f, 1), g * new Vector3(-0.1f, 1, 0), new Vector3(0.7f, -1, -0.1f), 1);
        Vector3 lg = shown.gripL;
        if (rl > 0.01f)
        {
            float k = shown.perShell ? Mathf.Sin(w.reloading / shown.reload * Mathf.PI) : Mathf.Sin((1 - w.reloading / shown.reload) * Mathf.PI);
            lg = Vector3.Lerp(lg, new Vector3(-0.03f, -0.13f - 0.13f * k, 0.04f), rl);
        }
        lg.z -= Survivor.Pump(w);
        if (push > 0) lg += new Vector3(-0.08f, 0.02f, 0.1f) * push;
        arms.Grip(true, origin + g * lg, g * (pis ? new Vector3(0.3f, 0.12f, 0.9f) : new Vector3(0.38f, 0.16f, 0.9f)), g * (pis ? new Vector3(0.1f, 1, 0.1f) : new Vector3(-0.85f, 0.4f, 0.2f)), new Vector3(-0.75f, -1, 0), 1);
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
