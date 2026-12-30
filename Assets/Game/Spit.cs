using UnityEngine;

public class Spit : MonoBehaviour
{
    Vector3 at, v;
    float age;
    Zombie owner;

    public static void Launch(Zombie owner, Vector3 from, Vector3 to)
    {
        Net.Spit(owner, from, to);
        float t = Mathf.Clamp(Vector3.Distance(from, to) / 13, 0.25f, 1.1f);
        Vector3 v = (to - from) / t;
        v.y += 4.9f * t;
        for (int i = 0; i < 3; i++)
        {
            var s = new GameObject("katran").AddComponent<Spit>();
            s.owner = owner;
            s.at = from;
            s.v = v + (i == 0 ? Vector3.zero : Random.insideUnitSphere * 1.6f);
        }
    }

    void Update()
    {
        float dt = Time.deltaTime;
        if (dt <= 0) return;
        age += dt;
        v += Vector3.down * 9.8f * dt;
        Vector3 d = v * dt;
        Fx.Tar(at, v * 0.25f, 5, 0.05f, 0.16f);
        foreach (var s in Survivor.All)
            if (s.Alive && ((s.Chest - at).sqrMagnitude < 0.42f || (s.Eye - at).sqrMagnitude < 0.3f)) { Land(at); return; }
        if (Physics.Raycast(at, d, out var h, d.magnitude + 0.05f, Layers.WorldMask, QueryTriggerInteraction.Ignore)) { Land(h.point + h.normal * 0.1f); return; }
        at += d;
        if (age > 4) Destroy(gameObject);
    }

    void Land(Vector3 p)
    {
        Fx.Tar(p, Vector3.up * 1.4f, 26, 0.03f, 0.13f);
        Fx.TarPool(p, Random.Range(0.8f, 1.3f));
        Sfx.Play("zt_hit", p, 0.9f, 36, 1, 2);
        foreach (var s in Survivor.All)
        {
            if (!s.Alive || (s.Chest - p).magnitude > 1.5f || !Layers.Clear(p, s.Chest)) continue;
            if (!s.remote) s.Smear(p);
            if (!Net.Guest) foreach (var z in Zombie.All)
                if (!z.dead && z != owner && (z.transform.position - s.Position).sqrMagnitude < 26 * 26) z.Hunt(s, z.mind != Mind.Chase && Random.value < 0.3f);
        }
        Destroy(gameObject);
    }
}
