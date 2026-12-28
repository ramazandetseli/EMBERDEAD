using System.Collections.Generic;
using UnityEngine;

public class Hands
{
    class Digit
    {
        public Transform t;
        public Quaternion rest;
        public Vector3 axis;
        public int side, finger;
        public float bend;
    }

    static readonly string[] Names = { "thumb", "index", "middle", "ring", "pinky" };
    static readonly float[] Bend = { 52, 88, 58 }, Thumb = { 26, 42, 58 };
    readonly List<Digit> digits = new List<Digit>();
    readonly float[] now = new float[10], want = new float[10];

    public Hands(Transform root)
    {
        var bones = new Dictionary<string, Transform>();
        foreach (var t in root.GetComponentsInChildren<Transform>(true)) bones[t.name] = t;
        if (!bones.ContainsKey("index_01_r")) return;
        for (int side = 0; side < 2; side++)
        {
            string s = side == 0 ? "_l" : "_r";
            Vector3 along = (bones["middle_01" + s].position - bones["hand" + s].position).normalized, across = (bones["pinky_01" + s].position - bones["index_01" + s].position).normalized;
            Vector3 palm = side == 0 ? Vector3.Cross(-across, along) : Vector3.Cross(along, -across);
            for (int f = 0; f < 5; f++)
                for (int j = 0; j < 3; j++)
                {
                    var t = bones[Names[f] + "_0" + (j + 1) + s];
                    Vector3 dir = j < 2 ? bones[Names[f] + "_0" + (j + 2) + s].position - t.position : t.position - bones[Names[f] + "_02" + s].position;
                    Vector3 axis = f > 0 ? Vector3.Cross(along, palm) : Vector3.Cross(dir, palm * 0.75f + across * 0.65f - along * 0.1f);
                    digits.Add(new Digit { t = t, rest = t.localRotation, axis = Quaternion.Inverse(t.rotation) * axis.normalized, side = side, finger = f, bend = f > 0 ? Bend[j] : Thumb[j] });
                }
        }
    }

    public void Curl(bool left, float thumb, float index, float rest)
    {
        int k = left ? 0 : 5;
        want[k] = thumb;
        want[k + 1] = index;
        want[k + 2] = rest;
        want[k + 3] = rest * 1.04f;
        want[k + 4] = rest * 1.08f;
    }

    public void Tick(float dt)
    {
        for (int i = 0; i < 10; i++) now[i] = Mathf.Lerp(now[i], want[i], 1 - Mathf.Exp(-dt * (i == 6 ? 40 : 16)));
        foreach (var d in digits) d.t.localRotation = d.rest * Quaternion.AngleAxis(d.bend * now[d.side * 5 + d.finger], d.axis);
    }
}
