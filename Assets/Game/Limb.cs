using System.Collections.Generic;
using UnityEngine;

public class Limb : MonoBehaviour
{
    static readonly List<Limb> all = new List<Limb>();
    float age, drip, thud;
    Vector3 last;
    Rigidbody body;

    public static void Throw(Flesh.Piece p, Vector3 at, Quaternion turn, float scale, Vector3 v, Vector3 spin)
    {
        all.RemoveAll(l => l == null);
        if (all.Count > 15) { Destroy(all[0].gameObject); all.RemoveAt(0); }
        var g = new GameObject("uzuv") { layer = Layers.Item };
        g.transform.SetPositionAndRotation(at, turn);
        g.transform.localScale = Vector3.one * scale;
        g.AddComponent<MeshFilter>().sharedMesh = p.mesh;
        g.AddComponent<MeshRenderer>().sharedMaterials = p.skin;
        if (Bank.Has("kesik"))
        {
            var c = Bank.Make("kesik", g.transform).transform;
            c.localRotation = Quaternion.Euler(180, Random.Range(0, 360), 0);
            c.localScale = Vector3.one * p.radius;
        }
        var box = g.AddComponent<CapsuleCollider>();
        box.direction = 1;
        box.center = new Vector3(p.middle.x, p.middle.y, p.middle.z);
        box.radius = Mathf.Clamp(Mathf.Min(p.size.x, p.size.z) * 0.42f, 0.035f, 0.11f);
        box.height = Mathf.Max(box.radius * 2, p.size.y);
        var l = g.AddComponent<Limb>();
        l.body = g.AddComponent<Rigidbody>();
        l.body.mass = 1.5f + p.size.y * 4;
        l.body.linearDamping = 0.15f;
        l.body.angularDamping = 0.8f;
        l.body.AddForce(v, ForceMode.VelocityChange);
        l.body.AddTorque(spin, ForceMode.VelocityChange);
        l.last = at;
        all.Add(l);
    }

    void OnCollisionEnter(Collision c)
    {
        float v = c.relativeVelocity.magnitude;
        if (v < 1.1f || Time.time - thud < 0.14f) return;
        thud = Time.time;
        Sfx.Play("body_gore", transform.position, Mathf.Clamp01(v / 9) * 0.6f, 20, 1.15f, 0);
        Fx.Splat(transform.position, Mathf.Clamp(v * 0.06f, 0.14f, 0.42f));
    }

    void Update()
    {
        float dt = Time.deltaTime;
        age += dt;
        if (age < 3.4f) Fx.Jet(transform.position, -transform.up, (1 - age / 3.4f) * (0.35f + 0.65f * Mathf.Max(0, Mathf.Sin(age * 14))), dt);
        if (age < 6 && (drip += (transform.position - last).magnitude) > 0.32f) { drip = 0; Fx.Splat(transform.position, Random.Range(0.1f, 0.24f)); }
        last = transform.position;
        if (age > 1.4f && age - dt <= 1.4f) Fx.Pool(transform.position, Random.Range(0.45f, 0.75f));
        if (age < 26) return;
        if (body != null) { Destroy(body); Destroy(GetComponent<Collider>()); body = null; }
        transform.position += Vector3.down * dt * 0.12f;
        if (age > 29) Destroy(gameObject);
    }
}
