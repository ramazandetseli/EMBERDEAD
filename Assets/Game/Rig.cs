using UnityEngine;

public enum B { pelvis, spine_01, spine_02, spine_03, neck_01, head, clavicle_l, upperarm_l, lowerarm_l, hand_l, clavicle_r, upperarm_r, lowerarm_r, hand_r, thigh_l, calf_l, foot_l, ball_l, thigh_r, calf_r, foot_r, ball_r }

public class Rig
{
    public const int N = 22;
    static readonly int[] Parent = { -1, 0, 1, 2, 3, 4, 3, 6, 7, 8, 3, 10, 11, 12, 0, 14, 15, 16, 0, 18, 19, 20 };
    public readonly Transform[] bones = new Transform[N];
    readonly Vector3[] bindPos = new Vector3[N];
    readonly Quaternion[] bindRot = new Quaternion[N];
    public readonly Vector3[] pos = new Vector3[N];
    public readonly Quaternion[] acc = new Quaternion[N];
    public Transform root;
    public float hip;
    public float scale;
    public bool whole;
    public float puff = 1, bulk = 1;
    readonly int[] cut = new int[N];

    public Rig(Transform root)
    {
        this.root = root;
        foreach (var t in root.GetComponentsInChildren<Transform>(true))
            for (int i = 0; i < N; i++)
                if (t.name == ((B)i).ToString()) bones[i] = t;
        var inv = Quaternion.Inverse(root.rotation);
        for (int i = 0; i < N; i++)
        {
            if (bones[i] == null) continue;
            bindPos[i] = root.InverseTransformPoint(bones[i].position);
            bindRot[i] = inv * bones[i].rotation;
        }
        for (int i = 0; i < N; i++) cut[i] = -1;
        hip = bindPos[0].y;
        scale = hip / 0.99f;
    }

    public bool Gone(B b) => cut[(int)b] >= 0;

    public void Sever(B b)
    {
        int r = (int)b;
        for (int i = r; i < N; i++)
        {
            int q = i;
            while (q > r) q = Parent[q];
            if (q != r || cut[i] >= 0) continue;
            cut[i] = r;
            if (bones[i] != null && !whole) bones[i].localScale = Vector3.one * (i == r ? 0.002f : 1);
        }
    }

    public void Follow(B parent, B b, Quaternion delta)
    {
        int i = (int)b, q = (int)parent;
        acc[i] = acc[q] * delta;
        if (Parent[i] == q && i >= (int)B.ball_l && (b == B.ball_l || b == B.ball_r)) pos[i] = pos[q] + acc[q] * (bindPos[i] - bindPos[q]);
    }

    public Vector3 Bind(B b) => bindPos[(int)b];
    public Vector3 World(B b) => root.TransformPoint(pos[(int)b]);

    public void Begin(Vector3 pelvisOffset, Quaternion pelvis)
    {
        for (int i = 0; i < N; i++) acc[i] = Quaternion.identity;
        acc[0] = pelvis;
        pos[0] = bindPos[0] + pelvisOffset;
    }

    public void Turn(B b, Quaternion delta) => acc[(int)b] = delta;

    public void Spine()
    {
        for (int i = 1; i < N; i++)
        {
            int p = Parent[i];
            pos[i] = pos[p] + acc[p] * (bindPos[i] - bindPos[p]);
            if (i < 14) acc[i] = acc[p] * acc[i];
        }
    }

    public void Limb(B a, B b, B c, Vector3 target, Vector3 pole)
    {
        int ia = (int)a, ib = (int)b, ic = (int)c;
        float l1 = Vector3.Distance(bindPos[ia], bindPos[ib]), l2 = Vector3.Distance(bindPos[ib], bindPos[ic]);
        Vector3 o = pos[ia], d = target - o;
        float len = Mathf.Clamp(d.magnitude, Mathf.Abs(l1 - l2) + 0.01f, (l1 + l2) * 0.998f);
        d = d.normalized;
        Vector3 side = Vector3.ProjectOnPlane(pole, d).normalized;
        float x = (l1 * l1 - l2 * l2 + len * len) / (2 * len);
        float h = Mathf.Sqrt(Mathf.Max(0, l1 * l1 - x * x));
        Vector3 mid = o + d * x + side * h, end = o + d * len;
        Vector3 b1 = bindPos[ib] - bindPos[ia], b2 = bindPos[ic] - bindPos[ib];
        Vector3 bindPole = ia >= 14 ? Vector3.forward : Vector3.back;
        acc[ia] = Quaternion.LookRotation(mid - o, side) * Quaternion.Inverse(Quaternion.LookRotation(b1, bindPole));
        acc[ib] = Quaternion.LookRotation(end - mid, side) * Quaternion.Inverse(Quaternion.LookRotation(b2, bindPole));
        pos[ib] = mid;
        pos[ic] = end;
    }

    public void Hand(bool left, Vector3 along, Vector3 thumb)
    {
        float s = left ? -1 : 1;
        var bind = Quaternion.LookRotation(new Vector3(s * 0.40f, -0.51f, 0.76f), new Vector3(s * -0.38f, 0.44f, 0.81f));
        acc[(int)(left ? B.hand_l : B.hand_r)] = Quaternion.LookRotation(along, thumb) * Quaternion.Inverse(bind);
    }

    public void Grip(bool left, Vector3 point, Vector3 along, Vector3 thumb, Vector3 pole, float s)
    {
        along = along.normalized;
        thumb = Vector3.ProjectOnPlane(thumb, along).normalized;
        Vector3 palm = left ? Vector3.Cross(thumb, along) : Vector3.Cross(along, thumb);
        Vector3 wrist = point - (along * 0.074f + palm * 0.034f) * s;
        Limb(left ? B.upperarm_l : B.upperarm_r, left ? B.lowerarm_l : B.lowerarm_r, left ? B.hand_l : B.hand_r, wrist, pole);
        Hand(left, along, thumb);
    }

    public void Foot(bool left, float pitch, float yaw)
    {
        int f = (int)(left ? B.foot_l : B.foot_r);
        acc[f] = Quaternion.Euler(pitch, yaw, 0);
        acc[f + 1] = Quaternion.Euler(Mathf.Min(0, -pitch * 0.6f), yaw, 0);
        pos[f + 1] = pos[f] + acc[f] * (bindPos[f + 1] - bindPos[f]);
    }

    public void Apply()
    {
        if (puff * bulk != 1 && bones[1] != null)
        {
            bones[1].localScale = Vector3.one * (puff * bulk);
            if (bulk != 1) Fill();
        }
        var r = root.rotation;
        for (int i = 0; i < N; i++)
            if (bones[i] != null)
                bones[i].SetPositionAndRotation(root.TransformPoint(pos[cut[i] >= 0 && !whole ? cut[i] : i]), r * (acc[i] * bindRot[i]));
    }

    void Fill()
    {
        float legs = 1 + (bulk - 1) * 0.8f;
        if (whole || cut[(int)B.head] < 0) bones[(int)B.head].localScale = Vector3.one * (1 / Mathf.Lerp(1, bulk, 0.75f));
        if (whole || cut[(int)B.thigh_l] < 0) bones[(int)B.thigh_l].localScale = Vector3.one * legs;
        if (whole || cut[(int)B.thigh_r] < 0) bones[(int)B.thigh_r].localScale = Vector3.one * legs;
    }

    public float phase;

    public void Legs(float speed, Vector3 dir, float crouch, float dt, float limp)
    {
        float run = Mathf.Clamp01((speed - 1.6f) / 3f);
        float stride = Mathf.Lerp(0.78f, 1.3f, Mathf.Sqrt(run)) * scale;
        float duty = Mathf.Lerp(0.6f, 0.39f, run);
        if (speed > 0.15f) phase = Mathf.Repeat(phase + dt * speed * duty / stride, 1);
        float amt = Mathf.Clamp01(speed / 0.7f);
        for (int s = 0; s < 2; s++)
        {
            bool left = s == 0;
            B th = left ? B.thigh_l : B.thigh_r, ca = left ? B.calf_l : B.calf_r, fo = left ? B.foot_l : B.foot_r;
            float p = Mathf.Repeat(phase + (left ? 0 : 0.5f), 1);
            float fwd, up = 0, pitch = 0;
            if (p < duty)
            {
                float t = p / duty;
                fwd = Mathf.Lerp(0.5f, -0.5f, t);
                pitch = Mathf.Lerp(-16, 0, Mathf.Clamp01(t * 5)) + Mathf.Lerp(0, 38, Mathf.Clamp01((t - 0.62f) / 0.38f));
                up = Mathf.Max(0, pitch) * 0.0026f;
            }
            else
            {
                float t = (p - duty) / (1 - duty);
                float e = t * t * (3 - 2 * t);
                fwd = Mathf.Lerp(-0.5f, 0.5f, e);
                up = Mathf.Sin(Mathf.PI * Mathf.Pow(t, 0.8f)) * Mathf.Lerp(0.09f, 0.3f, run) + 0.1f * (1 - t) * (1 - t);
                pitch = Mathf.Lerp(38 + 25 * run, -16, Mathf.Clamp01(t * 1.25f));
            }
            if (limp > 0 && !left) { fwd *= 1 - limp * 0.45f; up *= 1 - limp * 0.75f; pitch *= 1 - limp * 0.5f; }
            Vector3 f = bindPos[(int)fo];
            f.x *= 0.72f;
            Vector3 stand = f + new Vector3(0, 0, left ? 0.09f : -0.09f) * scale;
            Vector3 step = f + dir * ((fwd - 0.14f * run) * stride) + Vector3.up * (up * scale);
            Vector3 target = Vector3.Lerp(stand, step, amt);
            float outw = (left ? -8 : 8);
            Limb(th, ca, fo, target, Vector3.forward + Vector3.right * (left ? -0.12f : 0.12f));
            Foot(left, pitch * amt * Mathf.Sign(dir.z + 0.3f), outw);
        }
    }

    public float Bob(float speed)
    {
        float run = Mathf.Clamp01((speed - 1.6f) / 3f), amt = Mathf.Clamp01(speed / 0.7f);
        return (Mathf.Cos(phase * Mathf.PI * 4 + 0.6f) * Mathf.Lerp(0.018f, 0.045f, run) - Mathf.Lerp(0.02f, 0.115f, run)) * amt * scale;
    }
}
