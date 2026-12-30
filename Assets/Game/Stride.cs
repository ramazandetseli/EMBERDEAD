using UnityEngine;

public class Stride
{
    class Foot
    {
        public Vector3 at, from, to, ankle, shown;
        public float yaw, yawFrom, t, start, pitch, pitchFrom, lift, wide;
        public bool air, free, held;
    }

    readonly Rig rig;
    readonly Transform root;
    readonly Foot[] feet = { new Foot(), new Foot() };
    readonly float seed, leg;
    Vector3 last;
    bool set;
    float weight, drop, twist, reach = 1;

    public float limp, pace = 1, loose = 1, width = 1, kneel;
    public int weak = 1, knee = 1, landed = -1;
    public Vector3 vel, pull, pelvis;
    public float speed, yaw, roll, lurch;
    public float Swing(bool left) => left ? twist : -twist;
    public float Weight => weight;
    public float Yaw(bool left) => feet[left ? 0 : 1].yaw;
    public bool Planted(bool left) => !feet[left ? 0 : 1].air;
    public Vector3 Ground(bool left) => feet[left ? 0 : 1].at;

    public Stride(Rig rig, float seed)
    {
        this.rig = rig;
        this.seed = seed;
        root = rig.root;
        leg = Vector3.Distance(rig.Bind(B.thigh_l), rig.Bind(B.calf_l)) + Vector3.Distance(rig.Bind(B.calf_l), rig.Bind(B.foot_l));
        weak = seed % 2 < 1 ? 0 : 1;
    }

    static B Ankle(int i) => i == 0 ? B.foot_l : B.foot_r;
    float Size => root.lossyScale.x;

    Vector3 Home(int i, float ahead)
    {
        Vector3 b = rig.Bind(Ankle(i));
        return root.position + root.rotation * new Vector3(b.x * 0.62f * width + feet[i].wide, 0, (i == 0 ? 0.07f : -0.07f) * rig.scale * (1 - ahead) + b.z) * Size;
    }

    public void Reset()
    {
        set = true;
        last = root.position;
        vel = pull = Vector3.zero;
        for (int i = 0; i < 2; i++)
        {
            var f = feet[i];
            f.at = f.from = f.to = Home(i, 0);
            f.yaw = root.eulerAngles.y + (i == 0 ? -8 : 8);
            f.air = f.free = f.held = false;
            f.pitch = f.lift = 0;
        }
    }

    float Floor(Vector3 p, bool near)
    {
        if (near && Physics.Raycast(new Vector3(p.x, root.position.y + 0.55f, p.z), Vector3.down, out var h, 1.1f, Layers.WorldMask, QueryTriggerInteraction.Ignore) && h.normal.y > 0.6f) return Mathf.Clamp(h.point.y, root.position.y - 0.4f, root.position.y + 0.4f);
        return root.position.y;
    }

    void Lift(int i, bool free, float at, bool near)
    {
        var f = feet[i];
        f.air = true;
        f.free = free;
        f.from = f.at;
        f.yawFrom = f.yaw;
        f.pitchFrom = f.pitch;
        f.t = 0;
        f.start = at;
        f.wide = (Random.value - 0.4f) * 0.05f * loose * (i == 0 ? -1 : 1);
    }

    public void Slip(bool left, Vector3 by)
    {
        var f = feet[left ? 0 : 1];
        f.at += by;
        f.from += by;
    }

    public void Tick(float dt, bool near, bool aloft)
    {
        landed = -1;
        if (!set || (root.position - last).sqrMagnitude > 2.2f) Reset();
        Vector3 now = (root.position - last) / Mathf.Max(dt, 0.0005f);
        last = root.position;
        now.y = 0;
        now = Vector3.ClampMagnitude(now, 11);
        Vector3 was = vel;
        vel = Vector3.Lerp(vel, now, 1 - Mathf.Exp(-15 * dt));
        pull = Vector3.Lerp(pull, Vector3.ClampMagnitude((vel - was) / Mathf.Max(dt, 0.0005f), 22), 1 - Mathf.Exp(-10 * dt));
        speed = vel.magnitude;
        float size = Size * rig.scale, run = Mathf.Clamp01((speed - 1.3f) / 3.2f);
        float step = (0.3f + 0.33f * speed - 0.022f * speed * speed) * size * pace;
        float cycle = 2 * step / Mathf.Max(speed, 0.2f) * (1 + (Mathf.PerlinNoise(Time.time * 0.9f, seed) - 0.5f) * 0.36f * loose * (1 - run * 0.6f));
        float duty = Mathf.Lerp(0.65f, 0.38f, run);
        bool walking = speed > 0.22f;
        if (walking) rig.phase = Mathf.Repeat(rig.phase + dt / cycle, 1);
        float heading = root.eulerAngles.y;
        for (int i = 0; i < 2; i++)
        {
            var f = feet[i];
            bool bad = i == weak;
            float mine = Mathf.Clamp(duty * (bad ? 1 - 0.3f * limp : 1 + 0.16f * limp), 0.2f, 0.82f), p = Mathf.Repeat(rig.phase + i * 0.5f, 1), want = heading + (i == 0 ? -8 : 8) * (bad ? 1 + 2 * limp : 1);
            float raw = (p - mine) / (1 - mine), lame = bad ? limp : 0;
            if (aloft) { f.air = false; f.at = Home(i, 0); f.yaw = want; f.lift = 0; f.pitch = 30; continue; }
            if (!f.air)
            {
                Vector3 home = Home(i, 0);
                float off = Vector3.ProjectOnPlane(f.at - home, Vector3.up).magnitude, turn = Mathf.Abs(Mathf.DeltaAngle(f.yaw, want));
                bool other = feet[1 - i].air;
                if (walking && raw > 0 && raw < 0.6f) Lift(i, false, raw, near);
                else if (off > (walking ? 0.78f : 0.42f) * leg * Size || (!other && !walking && (off > 0.15f * size || turn > 32) && off + turn * 0.004f >= Vector3.ProjectOnPlane(feet[1 - i].at - Home(1 - i, 0), Vector3.up).magnitude)) Lift(i, true, 0, near);
            }
            if (f.air)
            {
                float remain;
                if (f.free || !walking)
                {
                    float len = Mathf.Lerp(0.4f, 0.2f, Mathf.Clamp01(speed / 2.5f));
                    f.free = true;
                    f.t += dt / len;
                    remain = (1 - f.t) * len;
                }
                else
                {
                    f.t = raw <= 0 ? 1 : Mathf.Max(f.t, (raw - f.start) / Mathf.Max(0.05f, 1 - f.start));
                    remain = (1 - f.t) * (1 - mine) * cycle;
                }
                float t = Mathf.Clamp01(f.t);
                if (t < 0.86f)
                {
                    float ahead = mine * cycle * Mathf.Lerp(0.5f, 0.4f, run) * (1 - 0.35f * lame);
                    f.to = Home(i, Mathf.Clamp01(speed)) + vel * (Mathf.Max(0, remain) + (walking ? ahead : 0.05f));
                    f.to.y = Floor(f.to, near && t > 0.45f);
                }
                float e = Mathf.Lerp(t * t * (3 - 2 * t), t, run * 0.7f);
                f.at = Vector3.Lerp(f.from, f.to, e);
                f.yaw = Mathf.LerpAngle(f.yawFrom, want, e);
                float clear = Mathf.Lerp(0.055f + 0.035f * Mathf.Clamp01(speed), 0.26f, run) * (1 - 0.8f * lame) + Mathf.Max(0, f.to.y - f.from.y) * 0.7f;
                f.lift = Mathf.Sin(Mathf.PI * Mathf.Pow(t, 0.75f)) * clear * size;
                float hang = Mathf.Lerp(24, 62, run) * (1 - 0.4f * lame);
                f.pitch = t < 0.35f ? Mathf.Lerp(f.pitchFrom, hang, t / 0.35f) : Mathf.Lerp(hang, lame > 0.3f ? 14 : Mathf.Lerp(-6, -13, Mathf.Clamp01(speed)), Mathf.SmoothStep(0, 1, (t - 0.35f) / 0.55f));
                if (t >= 1) { f.at = f.to; f.air = f.free = false; f.lift = 0; landed = i; }
            }
            else
            {
                float back = -Vector3.Dot(f.at - Home(i, 1), speed > 0.3f ? vel / speed : root.forward) / (step * 0.62f + 0.05f);
                float heel = walking ? Mathf.Lerp(0, Mathf.Lerp(30, 44, run) * (1 - 0.7f * lame), Mathf.SmoothStep(0, 1, Mathf.InverseLerp(0.3f, 1.1f, back))) : 0;
                f.pitch = Mathf.Lerp(f.pitch, heel, 1 - Mathf.Exp(-22 * dt));
                f.lift = 0;
            }
        }
        Hips(dt, run, size, step);
    }

    void Hips(float dt, float run, float size, float step)
    {
        float to = feet[0].air == feet[1].air ? 0 : feet[1].air ? -1 : 1;
        weight = Mathf.Lerp(weight, to, 1 - Mathf.Exp(-(speed > 0.22f ? 9 : 3.5f) * dt));
        Vector3 l = root.InverseTransformPoint(feet[0].at), r = root.InverseTransformPoint(feet[1].at);
        twist = Mathf.Lerp(twist, Mathf.Clamp((r.z - l.z) / Mathf.Max(0.3f, step / Size), -1.2f, 1.2f), 1 - Mathf.Exp(-18 * dt));
        float amp = Mathf.Clamp01(speed / 0.8f), lame = limp * (weak == 0 ? Mathf.Max(0, -weight) : Mathf.Max(0, weight));
        yaw = -twist * Mathf.Lerp(8, 13, run) * amp;
        roll = weight * Mathf.Lerp(5.5f, 3, run) * amp * loose;
        lurch = lame * amp * (weak == 0 ? 1 : -1) * 15;
        float t = Time.time + seed, still = 1 - amp;
        float mid = (l.x + r.x) * 0.5f;
        pelvis = new Vector3((mid * 0.55f + weight * 0.052f * loose * (1 - 0.65f * run) * amp + Mathf.Sin(t * 0.55f) * 0.032f * still) * rig.scale, 0, Mathf.Sin(t * 0.43f + 2) * 0.016f * still * rig.scale);
        reach = Mathf.Lerp(0.985f, 0.96f, run);
        pelvis.y = -(0.012f + 0.05f * run + lame * 0.035f) * rig.scale;
    }

    public Vector3 Settle(Vector3 want, Quaternion turn, float dt)
    {
        float low = 0;
        for (int i = 0; i < 2; i++)
        {
            var f = feet[i];
            f.ankle = Bone(i);
            if (f.air || (kneel > 0.01f && knee == i)) continue;
            Vector3 h = rig.Bind(B.pelvis) + want + turn * (rig.Bind(i == 0 ? B.thigh_l : B.thigh_r) - rig.Bind(B.pelvis)), d = f.ankle - h;
            float flat = d.x * d.x + d.z * d.z, len = leg * reach, high = f.ankle.y + Mathf.Sqrt(Mathf.Max(0.05f, len * len - flat));
            low = Mathf.Min(low, high - h.y);
        }
        drop = Mathf.Lerp(drop, Mathf.Max(low, -0.24f * rig.scale), 1 - Mathf.Exp(-(low < drop ? 34 : 13) * dt));
        want.y += drop;
        return want;
    }

    Vector3 Bone(int i)
    {
        var f = feet[i];
        Vector3 a = rig.Bind(Ankle(i)), ball = rig.Bind(Ankle(i) + 1) - a;
        ball.x = 0;
        Quaternion y = Quaternion.Euler(0, f.yaw, 0);
        Vector3 pivot = f.pitch > 0 ? ball : new Vector3(0, -a.y, -0.045f * rig.scale);
        Vector3 at = f.at + Vector3.up * (a.y * Size + f.lift) + y * (pivot - Quaternion.Euler(f.pitch, 0, 0) * pivot) * Size;
        return root.InverseTransformPoint(at);
    }

    public void Legs(bool aloft, float air, float dt)
    {
        float heading = root.eulerAngles.y;
        for (int i = 0; i < 2; i++)
        {
            var f = feet[i];
            bool left = i == 0;
            float x = left ? -1 : 1, y = Mathf.DeltaAngle(heading, f.yaw), pitch = f.pitch;
            Vector3 to = f.ankle;
            Vector3 hip = rig.pos[(int)(left ? B.thigh_l : B.thigh_r)];
            if (aloft)
            {
                to = hip + new Vector3(x * 0.03f, Mathf.Lerp(-0.82f, -0.74f, air), Mathf.Lerp(left ? -0.45f : -0.2f, left ? 0.4f : 0.18f, air)) * rig.scale;
                pitch = Mathf.Lerp(55, -10, air);
            }
            Vector3 pole = Quaternion.Euler(0, y * 0.7f, 0) * new Vector3(x * 0.1f, 0, 1);
            if (kneel > 0.01f && knee == i)
            {
                to = Vector3.Lerp(to, new Vector3(hip.x + x * 0.02f, 0.12f * rig.scale, hip.z - 0.4f * rig.scale), kneel);
                pitch = Mathf.Lerp(pitch, 58, kneel);
                pole = Vector3.Lerp(pole, new Vector3(x * 0.1f, -0.7f, 1), kneel);
            }
            f.shown = f.held ? Vector3.MoveTowards(f.shown, to, dt * 24 / Mathf.Max(0.3f, Size)) : to;
            f.held = true;
            rig.Limb(left ? B.thigh_l : B.thigh_r, left ? B.calf_l : B.calf_r, Ankle(i), f.shown, pole);
            rig.Foot(left, pitch, y);
        }
    }
}

public class Jolt
{
    static readonly B[] Chain = { B.pelvis, B.spine_01, B.spine_02, B.spine_03, B.neck_01, B.head };
    static readonly float[] Soft = { 0.35f, 0.8f, 0.9f, 1, 0.9f, 1.15f }, Limit = { 13, 17, 17, 17, 26, 34 };
    readonly Vector3[] ang = new Vector3[6], spin = new Vector3[6];
    public Vector3 shift, shiftV;
    public readonly Vector3[] hand = new Vector3[2], handV = new Vector3[2];
    bool held;

    public Quaternion Of(B b)
    {
        int i = (int)b;
        if (i > 5) return Quaternion.identity;
        float m = ang[i].magnitude;
        return m < 0.01f ? Quaternion.identity : Quaternion.AngleAxis(m, ang[i]);
    }

    public float Size { get { float s = 0; foreach (var a in ang) s += a.magnitude; return s; } }

    public void Hit(Rig rig, Vector3 at, Vector3 force, B part)
    {
        int top = part == B.head ? 5 : part == B.neck_01 ? 4 : 3;
        for (int i = 0; i < 6; i++)
        {
            Vector3 r = (at - rig.pos[(int)Chain[i]]) / rig.scale;
            if (part == B.head) r *= i == 5 ? 5.2f : i == 4 ? 2.4f : 0.5f;
            else if (i == 5) r = rig.pos[(int)B.head] - rig.pos[(int)B.spine_01];
            else if (i > top || r.y < 0.02f) r = -r * 0.5f;
            float lash = i > top || (part != B.head && i >= 4) ? -0.85f : 1;
            spin[i] += Vector3.ClampMagnitude(Vector3.Cross(r, force) * (640 * Soft[i] * lash), 680);
            spin[i] = Vector3.ClampMagnitude(spin[i], 900);
        }
        shiftV += force * 0.75f;
        shiftV = Vector3.ClampMagnitude(shiftV, 2.4f);
    }

    public void Lash(int i, Vector3 v) => handV[i] = Vector3.ClampMagnitude(handV[i] + v, 7);

    public void Tick(float dt)
    {
        int n = Mathf.Clamp(Mathf.CeilToInt(dt / 0.012f), 1, 5);
        float h = Mathf.Min(dt, 0.06f) / n;
        for (int q = 0; q < n; q++)
        {
            for (int i = 0; i < 6; i++)
            {
                spin[i] += (ang[i] * (i > 3 ? -230 : -190) - spin[i] * (i > 3 ? 11.5f : 10.5f)) * h;
                ang[i] = Vector3.ClampMagnitude(ang[i] + spin[i] * h, Limit[i]);
            }
            shiftV += (shift * -120 - shiftV * 13) * h;
            shift = Vector3.ClampMagnitude(shift + shiftV * h, 0.16f);
        }
    }

    public Vector3 Arm(int i, Vector3 to, Vector3 carry, float stiff, float dt)
    {
        if (!held || (hand[i] - to).sqrMagnitude > 2.5f) { hand[i] = to; handV[i] = carry; if (i == 1) held = true; }
        int n = Mathf.Clamp(Mathf.CeilToInt(dt / 0.01f), 1, 6);
        float h = Mathf.Min(dt, 0.06f) / n, k = Mathf.Lerp(75, 1100, stiff), c = Mathf.Lerp(10.5f, 52, stiff);
        for (int q = 0; q < n; q++)
        {
            handV[i] += ((to - hand[i]) * k - (handV[i] - carry) * c) * h;
            hand[i] += handV[i] * h;
        }
        return hand[i];
    }
}
