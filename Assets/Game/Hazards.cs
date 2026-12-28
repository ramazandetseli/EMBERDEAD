using System.Collections.Generic;
using UnityEngine;

public class Dynamite : MonoBehaviour
{
    static readonly List<Dynamite> live = new List<Dynamite>();
    Survivor owner;
    float t = 5.2f, beep;
    Light lamp;
    AudioSource fuse;
    float bounced;

    public static void Throw(Vector3 at, Vector3 v, Survivor by)
    {
        var g = Bank.Make("dynamite", null);
        g.transform.position = at;
        g.layer = Layers.Item;
        var c = g.AddComponent<CapsuleCollider>();
        c.radius = 0.045f;
        c.height = 0.2f;
        c.center = Vector3.up * 0.1f;
        var r = g.AddComponent<Rigidbody>();
        r.mass = 0.6f;
        r.collisionDetectionMode = CollisionDetectionMode.Continuous;
        r.AddForce(v, ForceMode.VelocityChange);
        r.AddTorque(Random.insideUnitSphere * 6, ForceMode.VelocityChange);
        var d = g.AddComponent<Dynamite>();
        d.owner = by;
        d.lamp = new GameObject("lamp").AddComponent<Light>();
        d.lamp.transform.SetParent(g.transform, false);
        d.lamp.transform.localPosition = Vector3.up * 0.3f;
        d.lamp.range = 5;
        d.lamp.color = new Color(1, 0.35f, 0.1f);
        d.fuse = Sfx.Loop("loop_fuse", at, 0.7f, 22, Bus.Effect, g.transform);
        live.Add(d);
    }

    void OnDestroy()
    {
        live.Remove(this);
        Sfx.End(fuse);
    }

    void OnCollisionEnter(Collision c)
    {
        if (Time.time - bounced < 0.12f || c.relativeVelocity.magnitude < 1.2f) return;
        bounced = Time.time;
        Sfx.Play("bounce", transform.position, Mathf.Clamp01(c.relativeVelocity.magnitude / 9) * 0.8f, 24);
    }

    public static Vector3? Lure(Vector3 from)
    {
        foreach (var d in live) if (Vector3.Distance(d.transform.position, from) < 24) return d.transform.position;
        return null;
    }

    void Update()
    {
        t -= Time.deltaTime;
        beep -= Time.deltaTime;
        lamp.intensity = Mathf.MoveTowards(lamp.intensity, 0.6f, Time.deltaTime * 20);
        if (beep <= 0) { beep = Mathf.Lerp(0.09f, 0.6f, t / 5); lamp.intensity = 4; Sfx.Play("ui_charge_beep", transform.position, 0.6f, 40, 1, 2); Fx.Spark(transform.position + transform.up * 0.3f); }
        if (t > 0) return;
        Blast.Make(transform.position, 7.5f, 420, owner);
        Destroy(gameObject);
    }
}

public static class Blast
{
    public static void Make(Vector3 at, float radius, float dmg, Survivor by)
    {
        Fx.Explosion(at);
        bool room = Senses.Room(at);
        float far = Game.Player != null ? Vector3.Distance(at, Game.Player.Position) : 0;
        Vector3 up = at + Vector3.up * 1.5f;
        if (far < 60) Sfx.Play(room ? "blast_room" : "blast_near", up, 1, 300, 1, 3, far / 343);
        if (far > 25) Sfx.Play("amb_explosion_far", up, 1, 500, 1, 3, far / 343);
        Director.Quake(at, 1);
        Director.Noise(at, 85, null);
        for (int i = Zombie.All.Count - 1; i >= 0; i--)
        {
            var z = Zombie.All[i];
            float d = Vector3.Distance(z.transform.position, at);
            if (d < radius && Layers.Clear(at + Vector3.up * 0.4f, z.AimPoint)) z.Hurt(dmg * (1 - d / radius * 0.6f), z.AimPoint, (z.transform.position - at).normalized, by, false);
        }
        foreach (var s in Survivor.All.ToArray())
        {
            float d = Vector3.Distance(s.Position, at);
            if (d < radius * 0.7f && Layers.Clear(at + Vector3.up * 0.4f, s.Chest)) { s.Hurt(38 * (1 - d / radius), at); s.Knock((s.Position - at).normalized * 6 + Vector3.up * 3); }
        }
        foreach (var b in FuelBarrel.All.ToArray())
            if (Vector3.Distance(b.transform.position, at) < radius * 0.6f) b.Hurt(100);
    }
}

public class FuelBarrel : MonoBehaviour
{
    public static readonly List<FuelBarrel> All = new List<FuelBarrel>();
    float hp = 45, fuse = -1;

    void OnEnable() => All.Add(this);
    void OnDisable() => All.Remove(this);

    public void Hurt(float d)
    {
        hp -= d;
        if (hp <= 0 && fuse < 0) fuse = 0.18f;
    }

    void Update()
    {
        if (fuse < 0) return;
        fuse -= Time.deltaTime;
        if (fuse > 0) return;
        var at = transform.position + Vector3.up * 0.4f;
        gameObject.SetActive(false);
        Blast.Make(at, 6.5f, 300, null);
        Destroy(gameObject);
    }
}

public class DustCloud : MonoBehaviour
{
    public static readonly List<DustCloud> All = new List<DustCloud>();
    public float radius, life;
    float tick;

    public static void Make(Vector3 at, float r, float life)
    {
        var d = new GameObject("dust").AddComponent<DustCloud>();
        d.transform.position = at;
        d.radius = r;
        d.life = life;
        All.Add(d);
        Fx.Dust(at, r, life);
    }

    void OnDestroy() => All.Remove(this);

    void Update()
    {
        life -= Time.deltaTime;
        tick -= Time.deltaTime;
        if (life <= 0) { Destroy(gameObject); return; }
        if (tick > 0) return;
        tick = 0.5f;
        foreach (var s in Survivor.All)
        {
            if (!s.Alive || Vector3.Distance(s.Eye, transform.position) > radius) continue;
            s.dust = Mathf.Min(1.6f, s.dust + 0.5f);
            s.Hurt(2, transform.position);
        }
    }
}
