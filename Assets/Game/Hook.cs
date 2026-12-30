using UnityEngine;

public class Hook : MonoBehaviour
{
    enum Act { Fly, Drag, Back }
    const float Long = 17, Fast = 21, Link = 0.48f;
    readonly Transform[] links = new Transform[38];
    Zombie owner;
    Survivor prey;
    Transform head;
    AudioSource rattle;
    Act act;
    Vector3 at, dir;
    float gone, age, hurt;

    public Survivor Prey => act == Act.Drag ? prey : null;
    public bool Taut => act == Act.Drag;

    public static Hook Throw(Zombie owner, Vector3 from, Vector3 dir)
    {
        Net.Hook(owner, from, dir);
        var h = new GameObject("kanca").AddComponent<Hook>();
        h.owner = owner;
        h.at = from;
        h.dir = dir;
        h.head = Bank.Make("kanca", h.transform).transform;
        h.rattle = Sfx.Loop("loop_zincir", from, 0.8f, 32, Bus.Effect, h.head);
        Sfx.Play("zn_throw", from, 1, 60, 1, 2);
        return h;
    }

    void OnDestroy()
    {
        Sfx.End(rattle);
        Free();
    }

    void Free()
    {
        if (prey != null && prey.holder == this) prey.holder = null;
        prey = null;
    }

    public void Release()
    {
        if (act == Act.Back) return;
        Free();
        act = Act.Back;
    }

    public Vector3 Pull(Survivor s)
    {
        if (owner == null) return Vector3.zero;
        Vector3 d = owner.transform.position - s.Position;
        d.y = 0;
        return d.magnitude < 1.25f ? Vector3.zero : d.normalized * 3.3f;
    }

    void Update()
    {
        float dt = Time.deltaTime;
        if (dt <= 0) return;
        if (owner == null || owner.dead) { Free(); Destroy(gameObject); return; }
        Vector3 hand = owner.Grip;
        age += dt;
        if (act == Act.Fly) Fly(dt);
        else if (act == Act.Drag) Drag(dt, hand);
        else
        {
            at = Vector3.MoveTowards(at, hand, dt * 15);
            if ((at - hand).sqrMagnitude < 0.2f) { Destroy(gameObject); return; }
        }
        Draw(hand);
    }

    void Fly(float dt)
    {
        float step = Fast * dt;
        foreach (var s in Survivor.All)
        {
            if (s.life != Life.Up || s.holder != null) continue;
            Vector3 d = s.Chest - at;
            float k = Mathf.Clamp(Vector3.Dot(d, dir), 0, step);
            if ((d - dir * k).sqrMagnitude > 0.4f) continue;
            prey = s;
            s.holder = this;
            act = Act.Drag;
            hurt = 0.9f;
            if (!s.remote) s.Hurt(6, at);
            s.OnHooked();
            Fx.Blood(s.Chest, -dir, false, 40);
            Sfx.Play("zn_hook", s.Chest, 1, 60, 1, 3);
            if (s.isPlayer) Director.Say(Lang.F("Kancaya takıldın! Kancacıyı vur ya da yanına gelince it ({0})", Lang.T(Keys.Name(global::Act.Shove))));
            else { Bark.Say(s, "medic", 1); if (Radar.Link(s) > 0.5f) Director.Say(Lang.F("{0} kancaya takıldı! Kancacıyı vur", Talk.Name(s))); }
            return;
        }
        if (Physics.Raycast(at, dir, out var h, step + 0.1f, Layers.WorldMask, QueryTriggerInteraction.Ignore))
        {
            Sfx.Play("hit_metal", h.point, 0.9f, 40, 0.8f, 1);
            Fx.Clang(h.point, h.normal);
            act = Act.Back;
            return;
        }
        at += dir * step;
        gone += step;
        if (gone > Long) act = Act.Back;
    }

    void Drag(float dt, Vector3 hand)
    {
        if (prey == null || prey.life != Life.Up || age > 16) { Release(); return; }
        at = prey.Chest + (hand - prey.Chest).normalized * 0.12f;
        hurt -= dt;
        if (hurt > 0) return;
        hurt = 1.1f;
        if (!prey.remote) prey.Hurt(3, owner.transform.position);
        Fx.Splat(prey.Position + Vector3.up * 0.2f, Random.Range(0.25f, 0.5f));
    }

    void Draw(Vector3 hand)
    {
        head.SetPositionAndRotation(at, Quaternion.LookRotation(act == Act.Fly ? dir : at - hand == Vector3.zero ? Vector3.forward : at - hand));
        float len = Vector3.Distance(hand, at), slack = act == Act.Drag ? 0.05f : act == Act.Back ? 0.5f : 0.22f;
        int n = Mathf.Min(links.Length, Mathf.CeilToInt(len / Link));
        Vector3 Spot(float k)
        {
            Vector3 p = Vector3.Lerp(at, hand, k);
            p.y -= Mathf.Sin(k * Mathf.PI) * slack * Mathf.Min(1.6f, len * 0.16f);
            p += Vector3.up * (Mathf.Sin(k * 19 - age * 26) * 0.03f * Mathf.Sin(k * Mathf.PI));
            return p;
        }
        for (int i = 0; i < links.Length; i++)
        {
            bool on = i < n;
            if (links[i] == null)
            {
                if (!on) continue;
                links[i] = Bank.Make("zincir", transform).transform;
            }
            if (links[i].gameObject.activeSelf != on) links[i].gameObject.SetActive(on);
            if (!on) continue;
            Vector3 a = Spot(i / (float)n), b = Spot((i + 1) / (float)n);
            if ((b - a).sqrMagnitude < 0.0001f) continue;
            links[i].SetPositionAndRotation(a, Quaternion.LookRotation(b - a));
            links[i].localScale = new Vector3(1, 1, (b - a).magnitude / Link);
        }
    }
}
