using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

public class Director : MonoBehaviour
{
    static Director I;
    public static bool Danger { get; private set; }
    public static float Shake;
    public static string Message = "";
    public static float MessageTime;
    readonly float[] stress = new float[4];
    readonly Queue<Kind> queue = new Queue<Kind>();
    float hordeTimer = 48, specialTimer = 32, relax, spawnT, dangerT;
    bool tankDone, finale;
    int finaleTanks;
    readonly List<Kind> bag = new List<Kind>();
    const int Cap = 34;

    void Awake()
    {
        I = this;
        Danger = false;
        Shake = 0;
        MessageTime = 0;
    }

    public static void Say(string s) { Message = s; MessageTime = 5; }

    public static void Echo(string cue, string sound, Vector3 at)
    {
        if (cue != "") Score.Cue(cue, 0.8f);
        if (sound == "tank") { Sfx.Play("zk_roar", at, 1, 220, 0.9f, 3); Sfx.Music("tank_music"); }
        else if (sound != "") Sfx.Play(sound, at, 0.9f, 160, 1, 2, 1.1f);
    }

    static void Announce(string cue, float vol, string sound = null, Vector3 at = default)
    {
        Score.Cue(cue, vol);
        Net.Cue(cue, sound, at);
    }

    public static float Crew
    {
        get
        {
            int n = 0;
            foreach (var s in Survivor.All) if (s.Alive) n++;
            return n >= 4 ? 1 : n == 3 ? 0.85f : n == 2 ? 0.68f : 0.5f;
        }
    }

    public static void Stress(Survivor s, float dmg)
    {
        if (I != null) I.stress[s.id] = Mathf.Min(1, I.stress[s.id] + dmg / 45f);
    }

    public static void Quake(Vector3 at, float power)
    {
        if (Game.Player != null) Shake = Mathf.Max(Shake, power * Mathf.Clamp01(1 - Vector3.Distance(at, Game.Player.Position) / 22));
    }

    public static void Noise(Vector3 at, float loud, Survivor by) => Senses.Noise(at, loud, by);

    public static void Horde(int n)
    {
        if (I == null) return;
        n = Mathf.CeilToInt(n * Crew);
        for (int i = 0; i < n; i++) I.queue.Enqueue(Mix(0.25f));
        Vector3 from = Behind(34);
        Announce("cue_horde", I.finale ? 0.55f : 0.95f, "horde", from);
        Sfx.Play("horde", from, 0.9f, 160, 1, 2, 1.1f);
        Bark.Any("contact", 0.9f, 2.6f);
        I.spawnT = Mathf.Max(I.spawnT, 2.2f);
    }

    Kind Special()
    {
        if (bag.Count == 0) bag.AddRange(new[] { Kind.Ciglik, Kind.Ciger, Kind.Kanca, Kind.Katran, Kind.Grizu });
        int i = Random.Range(0, bag.Count);
        var k = bag[i];
        bag.RemoveAt(i);
        return k;
    }

    static Vector3 Behind(float d)
    {
        if (Game.Player == null) return Vector3.zero;
        var path = Game.Map.path;
        return Along(path, Mathf.Max(0, Progress(Game.Player.Position) * Length(path) - d)) + Vector3.up * 2;
    }

    static Kind Mix(float rare)
    {
        float far = Game.Player != null ? Mathf.Clamp01(Mall.Town(Game.Player.Position)) : 0, r = Random.value / (rare * (0.6f + 0.6f * far));
        return r < 0.3f ? Kind.Kosucu : r < 0.55f ? Kind.Surungen : r < 0.78f ? Kind.Zirhli : r < 1 ? Kind.Kor : Kind.Common;
    }

    public static void Finale()
    {
        I.finale = true;
        I.hordeTimer = 3;
        I.specialTimer = 14;
        I.relax = 0;
    }

    public void Populate()
    {
        var path = Game.Map.path;
        float total = Length(path);
        float thin = Crew;
        for (float d = Mall.On ? 34 : 58; d < total - 6; d += Random.Range(3.2f, 5.4f) / thin)
        {
            Vector3 p = Along(path, d);
            int n = Random.value < 0.25f * thin && d > 70 ? 3 : 1;
            for (int i = 0; i < n; i++)
            {
                Vector3 q = p + (Mall.On && d > Mall.Extra - 70 && d < Mall.Extra ? new Vector3(Random.Range(-2.4f, 2.4f), 0, Random.Range(-3f, 3f)) : new Vector3(Random.Range(-15f, 15f), 0, Random.Range(-4f, 4f)));
                if (NavMesh.SamplePosition(q, out var h, 5, NavMesh.AllAreas) && Connected(h.position)) Zombie.Spawn(d > 75 + Mall.Extra ? Mix(0.25f + 0.35f * d / total) : Kind.Common, h.position, Random.Range(0, 360), false);
            }
        }
        if (Mall.On) Church();
    }

    public static void Church()
    {
        for (int i = 0; i < 12; i++)
        {
            Vector3 q = new Vector3(-21.5f + Random.Range(-5f, 5f), 0.3f, 97 + Random.Range(-3.4f, 3.4f));
            if (NavMesh.SamplePosition(q, out var h, 1.2f, NavMesh.AllAreas) && I.Connected(h.position)) Zombie.Spawn(Kind.Common, h.position, 180 + Random.Range(-25f, 25f), false).Sleep();
        }
    }

    bool Connected(Vector3 p)
    {
        var path = new NavMeshPath();
        return NavMesh.SamplePosition(Game.Map.outside, out var s, 5, NavMesh.AllAreas) && NavMesh.CalculatePath(p, s.position, NavMesh.AllAreas, path) && path.status == NavMeshPathStatus.PathComplete;
    }

    void Update()
    {
        float dt = Time.deltaTime;
        MessageTime -= dt;
        Bark.Tick();
        Talk.Tick(dt);
        Shake = Mathf.MoveTowards(Shake, 0, dt * 1.6f);
#if UNITY_EDITOR
        if (Gosteri.On != null) return;
#endif
        if (Game.State != GameState.Playing || !Game.LeftSafeRoom) return;
        float peak = 0;
        int awake = 0;
        foreach (var z in Zombie.All)
        {
            if (z.dead || !z.awake) continue;
            awake++;
            if (z.prey != null && Vector3.Distance(z.transform.position, z.prey.Position) < 9) stress[z.prey.id] = Mathf.Min(1, stress[z.prey.id] + dt * 0.03f);
        }
        for (int i = 0; i < 4; i++) { stress[i] = Mathf.MoveTowards(stress[i], 0, dt * 0.035f); peak = Mathf.Max(peak, stress[i]); }
        dangerT = awake > 2 ? 3 : dangerT - dt;
        Danger = dangerT > 0;
        if (Net.Guest) return;
        if (peak > 0.85f && relax <= 0 && !finale) { relax = Random.Range(30f, 45f); queue.Clear(); }
        relax -= dt;

        if (relax <= 0)
        {
            hordeTimer -= dt;
            specialTimer -= dt;
        }
        if (hordeTimer <= 0)
        {
            hordeTimer = finale ? Random.Range(19f, 26f) : Random.Range(60f, 100f);
            Horde(finale ? 13 : Random.Range(20, 29));
        }
        if (specialTimer <= 0)
        {
            specialTimer = finale ? Random.Range(16f, 26f) : Random.Range(22f, 36f);
            queue.Enqueue(Special());
        }
        float progress = Game.Player != null ? Mall.Town(Game.Player.Position) : 0;
        if (!tankDone && progress > 0.6f) { tankDone = true; queue.Enqueue(Kind.Kazici); }
        if (finale && finaleTanks == 0 && Game.ElevatorTime < 38) { finaleTanks++; queue.Enqueue(Kind.Kazici); }

        spawnT -= dt;
        if (queue.Count > 0 && spawnT <= 0 && Alive() < (finale ? 14 : Cap))
        {
            spawnT = 0;
            if (FindSpot(out var p, queue.Peek() == Kind.Kazici ? 26 : 15))
            {
                spawnT = finale ? 0.5f : 0.4f;
                var k = queue.Dequeue();
                var z = Zombie.Spawn(k, p, Random.Range(0, 360), k != Kind.Ciglik);
                if (k == Kind.Ciglik) { z.hunter = true; z.Hunt(null, false); }
                if (k == Kind.Ciglik) Announce("cue_ciglik", 0.7f);
                if (k == Kind.Ciger) Announce("cue_ciger", 0.7f);
                if (k == Kind.Kanca) Announce("cue_kanca", 0.75f);
                if (k == Kind.Katran) Announce("cue_katran", 0.75f);
                if (k == Kind.Grizu) Announce("cue_grizu", 0.75f);
                if (k == Kind.Kazici) { Sfx.Play("zk_roar", p + Vector3.up * 2, 1, 220, 0.9f, 3); Sfx.Music("tank_music"); Net.Cue("", "tank", p + Vector3.up * 2); }
            }
        }
    }

    static int Alive()
    {
        int n = 0;
        foreach (var z in Zombie.All) if (!z.dead) n++;
        return n;
    }

    bool FindSpot(out Vector3 spot, float min)
    {
        spot = default;
        var up = Survivor.All.FindAll(s => s.Alive);
        if (up.Count == 0) return false;
        for (int i = 0; i < 3; i++)
        {
            var s = up[Random.Range(0, up.Count)];
            float a = Random.Range(0, Mathf.PI * 2), r = Random.Range(min, min + 24);
            Vector3 p = s.Position + new Vector3(Mathf.Cos(a) * r, 0, Mathf.Sin(a) * r);
            if (!finale && Random.value < 0.7f) p = Behind(r) + (Mall.Hidden(s.Position) ? new Vector3(Random.Range(-3f, 3f), -1.6f, Random.Range(-3f, 3f)) : new Vector3(Random.Range(-13f, 13f), 0, 0));
            if (!NavMesh.SamplePosition(p, out var h, 4, NavMesh.AllAreas) || !Connected(h.position)) continue;
            bool seen = false;
            foreach (var o in up)
            {
                float d = Vector3.Distance(o.Position, h.position);
                if (d < min - 3) seen = true;
                if (d < 42 && (!o.isPlayer || Vector3.Angle(o.AimDir, h.position - o.Eye) < 62) && Layers.Clear(o.Eye, h.position + Vector3.up * 1.4f)) seen = true;
            }
            if (seen) continue;
            spot = h.position;
            return true;
        }
        return false;
    }

    public static float Length(Vector3[] p)
    {
        float l = 0;
        for (int i = 1; i < p.Length; i++) l += Vector3.Distance(p[i - 1], p[i]);
        return l;
    }

    public static Vector3 Along(Vector3[] p, float d)
    {
        for (int i = 1; i < p.Length; i++)
        {
            float l = Vector3.Distance(p[i - 1], p[i]);
            if (d <= l) return Vector3.Lerp(p[i - 1], p[i], d / l);
            d -= l;
        }
        return p[p.Length - 1];
    }

    public static float Progress(Vector3 at)
    {
        var p = Game.Map.path;
        float best = 1e9f, run = 0, res = 0;
        for (int i = 1; i < p.Length; i++)
        {
            Vector3 d = p[i] - p[i - 1];
            float t = Mathf.Clamp01(Vector3.Dot(at - p[i - 1], d) / d.sqrMagnitude), q = Vector3.Distance(at, p[i - 1] + d * t);
            if (q < best) { best = q; res = run + t * d.magnitude; }
            run += d.magnitude;
        }
        return res / run;
    }
}
