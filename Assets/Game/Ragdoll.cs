using UnityEngine;

public class Ragdoll
{
    public const int Pelvis = 0, HipL = 1, HipR = 2, Chest = 3, ShL = 4, ShR = 5, Head = 6, ElbL = 7, ElbR = 8, HandL = 9, HandR = 10, KneeL = 11, KneeR = 12, FootL = 13, FootR = 14, N = 15;
    static readonly B[] From = { B.pelvis, B.thigh_l, B.thigh_r, B.neck_01, B.upperarm_l, B.upperarm_r, B.head, B.lowerarm_l, B.lowerarm_r, B.hand_l, B.hand_r, B.calf_l, B.calf_r, B.foot_l, B.foot_r };
    static readonly float[] Size = { 0.11f, 0.1f, 0.1f, 0.12f, 0.09f, 0.09f, 0.1f, 0.05f, 0.05f, 0.04f, 0.04f, 0.06f, 0.06f, 0.055f, 0.055f };
    static readonly float[] Heavy = { 3, 2, 2, 3, 2, 2, 1.4f, 1, 1, 0.7f, 0.7f, 1.3f, 1.3f, 1, 1 };
    static readonly int[,] Bones =
    {
        { 0, 1 }, { 0, 2 }, { 1, 2 }, { 0, 3 }, { 0, 4 }, { 0, 5 }, { 1, 3 }, { 2, 3 }, { 1, 4 }, { 2, 5 }, { 1, 5 }, { 2, 4 }, { 3, 4 }, { 3, 5 }, { 4, 5 }, { 3, 6 },
        { 4, 7 }, { 5, 8 }, { 7, 9 }, { 8, 10 }, { 1, 11 }, { 2, 12 }, { 11, 13 }, { 12, 14 }
    };
    static readonly int[,] Apart = { { 6, 0 }, { 6, 4 }, { 6, 5 }, { 4, 9 }, { 5, 10 }, { 1, 13 }, { 2, 14 }, { 11, 12 }, { 13, 14 }, { 9, 0 }, { 10, 0 }, { 7, 0 }, { 8, 0 }, { 11, 3 }, { 12, 3 }, { 13, 0 }, { 14, 0 } };
    static readonly float[] Least = { 0.52f, 0.15f, 0.15f, 0.2f, 0.2f, 0.34f, 0.34f, 0.12f, 0.12f, 0.18f, 0.18f, 0.2f, 0.2f, 0.32f, 0.32f, 0.3f, 0.3f };

    public readonly Vector3[] p = new Vector3[N];
    readonly Vector3[] old = new Vector3[N];
    readonly float[] length = new float[24], floor = new float[N];
    readonly Vector3[] spot = new Vector3[N];
    readonly float s;
    float still, clock, step;
    int turn;
    public bool asleep;
    public float slam;
    public Vector3 slamAt;

    public Ragdoll(Rig rig, Transform root, Vector3 velocity)
    {
        s = rig.scale * root.lossyScale.x;
        for (int i = 0; i < N; i++)
        {
            p[i] = root.TransformPoint(rig.pos[(int)From[i]]);
            if (i == Head) p[i] += (p[Head] - p[Chest]).normalized * 0.09f * s;
            old[i] = p[i] - velocity / 60;
            floor[i] = root.position.y;
        }
        for (int i = 0; i < length.Length; i++)
        {
            Vector3 a = rig.Bind(From[Bones[i, 0]]), b = rig.Bind(From[Bones[i, 1]]);
            length[i] = Vector3.Distance(a, b) * root.lossyScale.x + (i == 15 ? 0.07f * s : 0);
        }
        for (int i = 0; i < N; i++) Ground(i);
    }

    public void Push(Vector3 at, Vector3 impulse, float all)
    {
        asleep = false;
        still = 0;
        for (int i = 0; i < N; i++)
        {
            float d = (p[i] - at).sqrMagnitude / (0.09f * s * s);
            old[i] -= impulse * ((Mathf.Exp(-d) + all) / Mathf.Sqrt(Heavy[i]) / 60);
        }
    }

    void Ground(int i)
    {
        if (Physics.Raycast(p[i] + Vector3.up * 0.6f, Vector3.down, out var h, 4, Layers.WorldMask, QueryTriggerInteraction.Ignore)) floor[i] = h.point.y;
        spot[i] = p[i];
    }

    public void Tick(float dt)
    {
        if (asleep) return;
        step = Mathf.Min(step + dt, 0.05f);
        while (step >= 1 / 60f) { step -= 1 / 60f; Step(); }
    }

    void Step()
    {
        const float h = 1 / 60f;
        clock += h;
        float moved = 0;
        for (int i = 0; i < N; i++)
        {
            Vector3 v = (p[i] - old[i]) * 0.988f;
            float m = v.magnitude;
            if (m > 0.3f) v *= 0.3f / m;
            old[i] = p[i];
            p[i] += v + Vector3.down * (11.5f * h * h);
        }
        if (clock < 0.32f)
        {
            float hold = (1 - clock / 0.32f) * 11.5f * h * h * 0.82f;
            for (int i = 0; i < 7; i++) p[i].y += hold;
        }
        for (int k = 0; k < 3; k++)
        {
            turn = (turn + 1) % N;
            Ground(turn);
        }
        foreach (int i in Walls)
        {
            Vector3 v = p[i] - old[i];
            float m = v.magnitude;
            if (m < 0.03f || !Physics.Raycast(old[i], v, out var hit, m + Size[i] * s, Layers.WorldMask, QueryTriggerInteraction.Ignore) || hit.normal.y > 0.6f) continue;
            if (m > 0.07f && slam < m * 60) { slam = m * 60; slamAt = hit.point; }
            p[i] = hit.point + hit.normal * (Size[i] * s);
            old[i] = p[i] - Vector3.Reflect(v, hit.normal) * 0.18f;
        }
        for (int it = 0; it < 7; it++)
        {
            for (int k = 0; k < length.Length; k++) Fix(Bones[k, 0], Bones[k, 1], length[k], false);
            for (int k = 0; k < Least.Length; k++) Fix(Apart[k, 0], Apart[k, 1], Least[k] * s, true);
            Limit(FootL, FootR, 0.98f);
            Limit(KneeL, KneeR, 0.6f);
            Bend(HipL, KneeL, FootL);
            Bend(HipR, KneeR, FootR);
            for (int i = 0; i < N; i++)
            {
                float y = floor[i] + Size[i] * s;
                if (p[i].y >= y) continue;
                float fall = old[i].y - p[i].y;
                p[i].y = y;
                if (it > 0) continue;
                if (i <= Head && fall * 60 > slam && fall * 60 > 1.2f) { slam = fall * 60; slamAt = p[i]; }
                Vector3 d = p[i] - old[i];
                old[i] = p[i] - new Vector3(d.x * 0.62f, d.y > 0 ? 0 : -fall * 0.12f, d.z * 0.62f);
            }
        }
        for (int i = 0; i < N; i++) moved = Mathf.Max(moved, (p[i] - old[i]).sqrMagnitude);
        still = moved < 0.0016f * 0.0016f * 4 ? still + h : 0;
        if (still > 0.35f || clock > 6) asleep = true;
    }

    static readonly int[] Walls = { Pelvis, Chest, Head, HandL, HandR };

    void Fix(int a, int b, float want, bool least)
    {
        Vector3 d = p[b] - p[a];
        float m = d.magnitude;
        if (m < 0.0001f || (least && m >= want)) return;
        float wa = 1 / Heavy[a], wb = 1 / Heavy[b];
        d *= (m - want) / m / (wa + wb);
        p[a] += d * wa;
        p[b] -= d * wb;
    }

    void Limit(int a, int b, float most)
    {
        if ((p[a] - p[b]).sqrMagnitude > most * most * s * s) Fix(a, b, most * s, false);
    }

    void Bend(int hip, int knee, int foot)
    {
        Vector3 side = p[HipR] - p[HipL], up = p[Chest] - p[Pelvis], fwd = Vector3.Cross(side, up).normalized;
        float k = Vector3.Dot(p[knee] - (p[hip] + p[foot]) * 0.5f, fwd);
        if (k > 0.02f * s) return;
        Vector3 d = fwd * ((0.02f * s - k) * 0.5f);
        p[knee] += d;
        p[hip] -= d * 0.3f;
        p[foot] -= d * 0.5f;
    }

    public void Apply(Rig rig, Transform root)
    {
        Vector3 L(int i) => root.InverseTransformPoint(p[i]);
        Vector3 hl = L(HipL), hr = L(HipR), sl = L(ShL), sr = L(ShR), mid = (hl + hr) * 0.5f, top = (sl + sr) * 0.5f, up = (top - mid).normalized;
        Quaternion low = Quaternion.LookRotation(Vector3.Cross(hr - hl, up), up), high = Quaternion.LookRotation(Vector3.Cross(sr - sl, up), up);
        Vector3 bind = (rig.Bind(B.thigh_l) + rig.Bind(B.thigh_r)) * 0.5f;
        rig.Begin(mid - low * (bind - rig.Bind(B.pelvis)) - rig.Bind(B.pelvis), low);
        Quaternion third = Quaternion.Slerp(Quaternion.identity, Quaternion.Inverse(low) * high, 0.34f);
        rig.Turn(B.spine_01, third);
        rig.Turn(B.spine_02, third);
        rig.Turn(B.spine_03, third);
        Vector3 face = L(Head) - L(Chest);
        Quaternion look = Quaternion.LookRotation(Vector3.ProjectOnPlane(high * Vector3.forward, face), face);
        Quaternion half = Quaternion.Slerp(Quaternion.identity, Quaternion.Inverse(high) * look, 0.5f);
        rig.Turn(B.neck_01, half);
        rig.Turn(B.head, half);
        rig.Spine();
        for (int i = 0; i < 2; i++)
        {
            bool left = i == 0;
            Vector3 a = L(left ? ShL : ShR), b = L(left ? ElbL : ElbR), c = L(left ? HandL : HandR);
            Vector3 pole = b - (a + c) * 0.5f;
            rig.Limb(left ? B.upperarm_l : B.upperarm_r, left ? B.lowerarm_l : B.lowerarm_r, left ? B.hand_l : B.hand_r, c, pole.sqrMagnitude > 0.0004f ? pole : low * Vector3.back);
            rig.Follow(left ? B.lowerarm_l : B.lowerarm_r, left ? B.hand_l : B.hand_r, Quaternion.identity);
            a = L(left ? HipL : HipR); b = L(left ? KneeL : KneeR); c = L(left ? FootL : FootR);
            pole = b - (a + c) * 0.5f;
            rig.Limb(left ? B.thigh_l : B.thigh_r, left ? B.calf_l : B.calf_r, left ? B.foot_l : B.foot_r, c, pole.sqrMagnitude > 0.0004f ? pole : low * Vector3.forward);
            rig.Follow(left ? B.calf_l : B.calf_r, left ? B.foot_l : B.foot_r, Quaternion.Euler(28, left ? -10 : 10, 0));
            B ball = left ? B.ball_l : B.ball_r;
            rig.Follow(left ? B.foot_l : B.foot_r, ball, Quaternion.identity);
        }
        rig.Apply();
    }
}
