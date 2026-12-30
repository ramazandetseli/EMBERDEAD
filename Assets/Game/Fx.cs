using UnityEngine;

public class Fx : MonoBehaviour
{
    static Fx I;
    ParticleSystem blood, mist, spark, smoke, fire, dust, chips, ember, ash, rain, flash, drop, spray, brass, hull;
    readonly LineRenderer[] tracers = new LineRenderer[24];
    readonly float[] tracerLife = new float[24];
    readonly Transform[] marks = new Transform[240];
    static readonly string[] Meat = { "gib_a", "gib_b", "gib_c", "kafatasi_a", "kafatasi_b", "beyin", "bagirsak", "kaburga" };
    const int Each = 8;
    readonly Transform[] gibs = new Transform[Meat.Length * Each];
    readonly Vector3[] gibV = new Vector3[Meat.Length * Each], gibW = new Vector3[Meat.Length * Each];
    readonly float[] gibT = new float[Meat.Length * Each], poolT = new float[28], poolS = new float[28];
    readonly int[] gib = new int[Meat.Length];
    readonly Transform[] pools = new Transform[28];
    class Gush { public Transform t; public MeshRenderer r; public float age = 9, life, size; public Vector3 at, dir; }
    readonly Gush[] gushes = new Gush[18];
    readonly System.Collections.Generic.List<int> runs = new System.Collections.Generic.List<int>();
    readonly float[] runT = new float[240], runS = new float[240];
    MaterialPropertyBlock tint;
    int gush;
    readonly System.Collections.Generic.List<Fall> falls = new System.Collections.Generic.List<Fall>();
    struct Fall { public float t, size; public RaycastHit hit; }
    int pool;
    MeshRenderer[] markR;
    Light muzzle, blast;
    int tracer, mark;

    void Awake()
    {
        I = this;
        blood = Make("blood", "fx_blood", 900, 1.6f, 0);
        mist = Make("mist", "fx_mist", 300, 0.25f, 0);
        spark = Make("spark", "fx_spark", 600, 1.2f, 0.06f);
        smoke = Make("smoke", "fx_smoke", 300, -0.03f, 0);
        fire = Make("fire", "fx_fire", 420, -0.15f, 0);
        dust = Make("dust", "fx_dust", 400, -0.005f, 0);
        chips = Make("chips", "fx_chip", 500, 1.5f, 0);
        ember = Make("ember", "fx_spark", 500, -0.06f, 0);
        drop = Make("drop", Bank.Mat("fx_drop") != null ? "fx_drop" : "fx_blood", 1600, 1, 0.028f);
        drop.GetComponent<ParticleSystemRenderer>().maxParticleSize = 0.011f;
        spray = Make("spray", Bank.Mat("fx_spray") != null ? "fx_spray" : "fx_mist", 160, 0.3f, 0);
        flash = Make("flash", "fx_flash", 40, 0, 0);
        ash = Make("ash", "fx_ash", 700, 0.012f, 0);
        rain = Make("rain", "fx_rain", 1400, 0, 0.045f);
        var e = ash.emission; e.enabled = true; e.rateOverTime = 55;
        Volume(ash, new Vector3(30, 12, 30), 0.006f, 0.017f, 7, 0.35f);
        e = rain.emission; e.enabled = true; e.rateOverTime = 620;
        Volume(rain, new Vector3(26, 1, 26), 0.006f, 0.011f, 0.9f, 0);
        var rm = rain.main;
        rm.startColor = new Color(1, 1, 1, 0.2f);
        rain.GetComponent<ParticleSystemRenderer>().maxParticleSize = 0.1f;
        var v = rain.velocityOverLifetime; v.enabled = true; v.space = ParticleSystemSimulationSpace.World;
        v.x = new ParticleSystem.MinMaxCurve(0.8f); v.y = new ParticleSystem.MinMaxCurve(-15); v.z = new ParticleSystem.MinMaxCurve(0.5f);
        var col = rain.collision; col.enabled = true; col.type = ParticleSystemCollisionType.World; col.mode = ParticleSystemCollisionMode.Collision3D;
        col.collidesWith = Layers.WorldMask; col.lifetimeLoss = 1; col.quality = ParticleSystemCollisionQuality.Medium;
        ash.Play();
        rain.Play();

        var lm = Bank.Mat("fx_tracer");
        for (int i = 0; i < tracers.Length; i++)
        {
            var l = tracers[i] = new GameObject("tracer").AddComponent<LineRenderer>();
            l.transform.SetParent(transform, false);
            l.sharedMaterial = lm;
            l.startWidth = 0.002f;
            l.endWidth = 0.008f;
            l.positionCount = 2;
            l.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            l.enabled = false;
        }
        markR = new MeshRenderer[marks.Length];
        var quad = new Mesh { vertices = new[] { new Vector3(-0.5f, -0.5f, 0), new Vector3(0.5f, -0.5f, 0), new Vector3(0.5f, 0.5f, 0), new Vector3(-0.5f, 0.5f, 0) }, uv = new[] { Vector2.zero, Vector2.right, Vector2.one, Vector2.up }, triangles = new[] { 0, 2, 1, 0, 3, 2 } };
        quad.RecalculateNormals();
        quad.RecalculateTangents();
        for (int i = 0; i < marks.Length; i++)
        {
            var g = new GameObject("mark");
            g.transform.SetParent(transform, false);
            g.AddComponent<MeshFilter>().sharedMesh = quad;
            markR[i] = g.AddComponent<MeshRenderer>();
            markR[i].shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            markR[i].enabled = false;
            marks[i] = g.transform;
        }
        for (int i = 0; i < pools.Length; i++)
        {
            var g = new GameObject("pool");
            g.transform.SetParent(transform, false);
            g.AddComponent<MeshFilter>().sharedMesh = quad;
            var r = g.AddComponent<MeshRenderer>();
            r.sharedMaterial = Bank.Mat("fx_pool") ?? Bank.Mat("fx_splat");
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            g.SetActive(false);
            pools[i] = g.transform;
        }
        for (int i = 0; i < gibs.Length; i++)
        {
            string n = Meat[i / Each];
            if (!Bank.Has(n)) n = "gib_a";
            if (!Bank.Has(n)) break;
            gibs[i] = Bank.Make(n, transform).transform;
            gibs[i].gameObject.SetActive(false);
        }
        tint = new MaterialPropertyBlock();
        for (int i = 0; i < gushes.Length && Bank.Mat("fx_fiskiye") != null; i++)
        {
            var g = new GameObject("fiskiye");
            g.transform.SetParent(transform, false);
            g.AddComponent<MeshFilter>().sharedMesh = quad;
            var r = g.AddComponent<MeshRenderer>();
            r.sharedMaterial = Bank.Mat("fx_fiskiye");
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            r.enabled = false;
            gushes[i] = new Gush { t = g.transform, r = r };
        }
        brass = Shells("kovan");
        hull = Shells("kartus");
        muzzle = Lamp(new Color(1, 0.72f, 0.36f), 11);
        blast = Lamp(new Color(1, 0.55f, 0.2f), 28);
    }

    Light Lamp(Color c, float r)
    {
        var l = new GameObject("flashlight").AddComponent<Light>();
        l.transform.SetParent(transform, false);
        l.color = c;
        l.range = r;
        l.intensity = 0;
        return l;
    }

    void Volume(ParticleSystem p, Vector3 box, float a, float b, float life, float noise)
    {
        var m = p.main;
        m.startSize = new ParticleSystem.MinMaxCurve(a, b);
        m.startLifetime = life;
        m.startSpeed = 0;
        m.prewarm = false;
        var s = p.shape;
        s.enabled = true;
        s.shapeType = ParticleSystemShapeType.Box;
        s.scale = box;
        var n = p.noise;
        n.enabled = noise > 0;
        n.strength = noise;
        n.frequency = 0.25f;
    }

    ParticleSystem Make(string n, string mat, int max, float gravity, float stretch)
    {
        var g = new GameObject(n);
        g.SetActive(false);
        g.transform.SetParent(transform, false);
        var p = g.AddComponent<ParticleSystem>();
        var m = p.main;
        m.playOnAwake = false;
        m.loop = true;
        m.maxParticles = max;
        m.simulationSpace = ParticleSystemSimulationSpace.World;
        m.gravityModifier = gravity;
        var e = p.emission; e.enabled = false;
        var s = p.shape; s.enabled = false;
        var r = g.GetComponent<ParticleSystemRenderer>();
        r.sharedMaterial = Bank.Mat(mat);
        r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        if (n == "ash" || n == "chips" || n == "drop" || n == "ember" || n == "spark") r.maxParticleSize = 0.011f;
        if (stretch > 0)
        {
            r.renderMode = ParticleSystemRenderMode.Stretch;
            r.velocityScale = stretch;
            r.lengthScale = 1;
        }
        var c = p.colorOverLifetime;
        c.enabled = true;
        var gr = new Gradient();
        gr.SetKeys(new[] { new GradientColorKey(Color.white, 0), new GradientColorKey(Color.white, 1) }, new[] { new GradientAlphaKey(n == "smoke" || n == "dust" || n == "ash" ? 0 : 1, 0), new GradientAlphaKey(1, 0.12f), new GradientAlphaKey(0, 1) });
        c.color = gr;
        if (n == "smoke" || n == "dust" || n == "mist" || n == "fire" || n == "spray")
        {
            var z = p.sizeOverLifetime;
            z.enabled = true;
            z.size = new ParticleSystem.MinMaxCurve(1, new AnimationCurve(new Keyframe(0, 0.45f), new Keyframe(1, 1)));
        }
        g.SetActive(true);
        p.Play();
        return p;
    }

    ParticleSystem Shells(string n)
    {
        var p = Make(n, "fx_chip", 90, 1, 0);
        var col = p.colorOverLifetime;
        col.enabled = false;
        var c = p.collision;
        c.enabled = true;
        c.type = ParticleSystemCollisionType.World;
        c.mode = ParticleSystemCollisionMode.Collision3D;
        c.collidesWith = Layers.WorldMask;
        c.bounce = 0.42f;
        c.dampen = 0.35f;
        c.radiusScale = 0.5f;
        var f = Bank.Has(n) ? Bank.Make(n, null) : null;
        var m = f != null ? f.GetComponentInChildren<MeshFilter>() : null;
        if (m != null)
        {
            var r = p.GetComponent<ParticleSystemRenderer>();
            r.renderMode = ParticleSystemRenderMode.Mesh;
            r.mesh = m.sharedMesh;
            r.sharedMaterial = f.GetComponentInChildren<MeshRenderer>().sharedMaterial;
            r.alignment = ParticleSystemRenderSpace.World;
            r.maxParticleSize = 0.5f;
        }
        if (f != null) Destroy(f);
        return p;
    }

    static void Emit(ParticleSystem p, Vector3 at, Vector3 v, float size, float life, Color c)
    {
        var e = new ParticleSystem.EmitParams { position = at, velocity = v, startSize = size, startLifetime = life, startColor = c, rotation = Random.Range(0, 360) };
        p.Emit(e, 1);
    }

    public static void Muzzle(Vector3 at, Vector3 dir, bool mine, bool quiet)
    {
        if (quiet) { for (int i = 0; i < 3; i++) Emit(I.smoke, at + dir * 0.15f, dir * Random.Range(0.4f, 1.2f) + Random.insideUnitSphere * 0.2f, 0.25f, 0.6f, new Color(0.24f, 0.24f, 0.25f, 0.08f)); return; }
        I.muzzle.transform.position = at + dir * 0.2f;
        I.muzzle.intensity = mine ? 7 : 5;
        Emit(I.flash, at + dir * 0.05f, Vector3.zero, Random.Range(0.13f, 0.24f), 0.045f, new Color(1, 0.8f, 0.5f));
        for (int i = 0; i < 2; i++) Emit(I.smoke, at + dir * 0.1f, dir * Random.Range(0.6f, 1.6f) + Random.insideUnitSphere * 0.3f, 0.3f, 0.5f, new Color(0.2f, 0.2f, 0.21f, 0.07f));
    }

    public static void Tracer(Vector3 a, Vector3 b)
    {
        int i = I.tracer = (I.tracer + 1) % I.tracers.Length;
        Vector3 d = b - a;
        float m = d.magnitude;
        if (m < 5) return;
        float from = Random.Range(2, Mathf.Min(m - 2.5f, 26));
        I.tracers[i].SetPosition(0, a + d * (from / m));
        I.tracers[i].SetPosition(1, a + d * (Mathf.Min(m, from + Random.Range(1.6f, 3.4f)) / m));
        I.tracers[i].enabled = true;
        I.tracerLife[i] = 0.022f;
    }

    static Color Red(float k) => new Color(0.2f * k, 0.012f * k, 0.012f * k, 1);

    static Vector3 Cone(Vector3 dir, float wide) => (dir + Random.insideUnitSphere * wide).normalized;

    static void Land(Vector3 at, Vector3 v, float size)
    {
        if (I.falls.Count > 60) return;
        for (int k = 0; k < 7; k++)
        {
            Vector3 n = at + v * 0.12f + Vector3.down * 0.07f;
            Vector3 d = n - at;
            if (Physics.Raycast(at, d, out var h, d.magnitude, Layers.WorldMask, QueryTriggerInteraction.Ignore))
            {
                I.falls.Add(new Fall { t = Time.time + k * 0.12f, size = size, hit = h });
                return;
            }
            v += Vector3.down * 1.18f;
            at = n;
        }
    }

    static void Spurt(Vector3 at, Vector3 dir, float size, float life)
    {
        int i = I.gush = (I.gush + 1) % I.gushes.Length;
        var g = I.gushes[i];
        if (g == null) return;
        g.at = at;
        g.dir = dir.normalized;
        g.size = size;
        g.life = life;
        g.age = 0;
    }

    void Gushes(float dt)
    {
        foreach (var g in gushes)
        {
            if (g == null || g.age >= g.life) continue;
            g.age += dt;
            float k = g.age / g.life;
            if (k >= 1) { g.r.enabled = false; continue; }
            float s = g.size * (0.35f + 0.65f * Mathf.Sqrt(k));
            Vector3 mid = g.at + g.dir * (s * (0.42f + 0.25f * k)) + Vector3.down * (0.35f * g.age * g.age * 9.8f), eye = PlayerView.Cam.transform.position - mid;
            Vector3 face = Vector3.ProjectOnPlane(eye, g.dir);
            if (face.sqrMagnitude < 0.0001f) face = eye;
            g.t.SetPositionAndRotation(mid, Quaternion.LookRotation(-face, g.dir));
            g.t.localScale = new Vector3(s * (0.7f + 0.3f * k), s, s);
            tint.SetColor("_BaseColor", new Color(0.17f, 0.008f, 0.008f, (1 - k * k) * 0.95f));
            g.r.SetPropertyBlock(tint);
            g.r.enabled = true;
        }
    }

    static void Wall(Vector3 at, Vector3 dir, float reach, float size)
    {
        if (!Physics.Raycast(at, dir, out var h, reach, Layers.WorldMask, QueryTriggerInteraction.Ignore)) return;
        size *= Mathf.Lerp(1.3f, 0.75f, h.distance / reach);
        if (Mathf.Abs(h.normal.y) > 0.35f || Bank.Mat("fx_akan") == null) { Mark(h, "fx_splat", size); return; }
        Mark(h, "fx_splat", size * 0.8f);
        Mark(h, "fx_akan", size * 1.25f);
        int i = I.mark;
        I.marks[i].rotation = Quaternion.LookRotation(-h.normal, Vector3.up);
        I.runs.Add(i);
        I.runT[i] = 0;
        I.runS[i] = size * 1.25f;
        I.marks[i].localScale = new Vector3(I.runS[i], I.runS[i] * 0.35f, 1);
    }

    void Runs(float dt)
    {
        for (int k = runs.Count - 1; k >= 0; k--)
        {
            int i = runs[k];
            runT[i] += dt / 4.5f;
            float s = runS[i], y = Mathf.Lerp(0.35f, 1, 1 - (1 - runT[i]) * (1 - runT[i])), was = marks[i].localScale.y;
            marks[i].localScale = new Vector3(s, s * y, 1);
            marks[i].position += Vector3.down * ((s * y - was) * 0.25f);
            if (runT[i] >= 1 || markR[i].sharedMaterial != Bank.Mat("fx_akan")) runs.RemoveAt(k);
        }
    }

    public static void Splat(Vector3 at, float size)
    {
        if (Physics.Raycast(at + Vector3.up * 0.2f, Vector3.down, out var h, 1.4f, Layers.WorldMask, QueryTriggerInteraction.Ignore)) Mark(h, "fx_splat", size);
    }

    public static void Blood(Vector3 at, Vector3 dir, bool head, float dmg)
    {
        float k = Mathf.Clamp(dmg / 40, 0.5f, 2) * (head ? 1.6f : 1);
        int n = (int)(20 * k);
        for (int i = 0; i < n; i++)
        {
            Vector3 v = Cone(dir, 0.38f) * Random.Range(1.6f, 8.5f) + Vector3.up * Random.Range(0, 1.8f);
            Emit(I.drop, at, v, Random.Range(0.007f, 0.023f), Random.Range(0.45f, 1), Red(Random.Range(0.7f, 1.5f)));
            if (i < 6) Land(at, v, Random.Range(0.12f, 0.38f));
        }
        for (int i = 0; i < 8 * k; i++) Emit(I.drop, at, Cone(-dir + Vector3.up * 0.35f, 0.7f) * Random.Range(0.8f, 3.8f), Random.Range(0.006f, 0.015f), 0.55f, Red(1.2f));
        Spurt(at, dir + Vector3.up * 0.12f + Random.insideUnitSphere * 0.12f, Random.Range(0.42f, 0.7f) * Mathf.Sqrt(k), Random.Range(0.16f, 0.24f));
        if (k > 0.8f) Spurt(at, -dir + Vector3.up * 0.4f + Random.insideUnitSphere * 0.3f, Random.Range(0.2f, 0.34f) * k, 0.14f);
        Emit(I.spray, at + dir * 0.06f, dir * 1.2f, Random.Range(0.13f, 0.2f), 0.09f, Red(1.2f));
        for (int i = 0; i < 3; i++) Emit(I.mist, at + dir * 0.1f * i, dir * Random.Range(1f, 3.4f) + Random.insideUnitSphere * 0.3f, Random.Range(0.09f, 0.2f), Random.Range(0.18f, 0.36f), new Color(0.17f, 0.012f, 0.012f, 0.32f));
        Wall(at, dir + Vector3.down * 0.16f + Random.insideUnitSphere * 0.12f, 4.2f, Random.Range(0.45f, 0.85f) * k);
        if (Cam && (at - PlayerView.Cam.transform.position).sqrMagnitude < 4.4f) Hud.Splash(k);
    }

    public static void Through(Vector3 at, Vector3 dir, float power)
    {
        for (int i = 0; i < 34 * power; i++)
        {
            Vector3 v = Cone(dir, 0.16f) * Random.Range(5f, 15f) + Vector3.up * Random.Range(-0.3f, 1.2f);
            Emit(I.drop, at, v, Random.Range(0.007f, 0.028f), Random.Range(0.4f, 0.9f), Red(Random.Range(0.6f, 1.3f)));
            if (i % 4 == 0) Land(at, v, Random.Range(0.12f, 0.36f));
        }
        for (int i = 0; i < 3 * power; i++) Throw(at, Cone(dir, 0.3f) * Random.Range(4f, 8f) + Vector3.up * Random.Range(0.5f, 2), Random.Range(0.35f, 0.75f), Random.Range(0, 3));
        Spurt(at, dir + Vector3.up * 0.08f, Random.Range(0.5f, 0.8f), 0.16f);
        Wall(at, dir, 9, Random.Range(0.8f, 1.3f));
        Wall(at, Cone(dir, 0.25f), 9, Random.Range(0.4f, 0.7f));
    }

    public static void Slash(Vector3 at, Vector3 dir, float dmg)
    {
        int n = (int)Mathf.Clamp(dmg * 0.28f, 10, 34);
        for (int i = 0; i < n; i++)
        {
            float k = i / (float)n;
            Vector3 v = Cone(dir + Vector3.up * 0.25f, 0.22f) * Mathf.Lerp(1.4f, 6.4f, k);
            Emit(I.drop, at + dir * (0.18f * k), v, Random.Range(0.007f, 0.020f), Random.Range(0.45f, 0.9f), Red(Random.Range(0.8f, 1.6f)));
            if (i % 5 == 0) Land(at, v, Random.Range(0.12f, 0.34f));
        }
        Emit(I.spray, at + dir * 0.12f, dir * 2.2f, 0.42f, 0.14f, Red(1.4f));
        Spurt(at, dir + Vector3.up * 0.25f, Random.Range(0.6f, 0.95f), 0.24f);
        Wall(at, dir + Vector3.up * 0.1f, 3.4f, Random.Range(0.5f, 0.9f));
    }

    public static void Tar(Vector3 at, Vector3 v, int n, float small, float big)
    {
        for (int i = 0; i < n; i++) Emit(I.drop, at + Random.insideUnitSphere * 0.1f, v + Random.insideUnitSphere * (1.1f + v.magnitude * 0.45f), Random.Range(small, big), Random.Range(0.35f, 0.9f), new Color(0.006f, 0.005f, 0.005f, 1));
        for (int i = 0; i < n / 5 + 1; i++) Emit(I.mist, at, v * 0.3f + Random.insideUnitSphere * 0.4f, Random.Range(0.3f, 0.6f), Random.Range(0.25f, 0.5f), new Color(0.008f, 0.007f, 0.006f, 0.6f));
    }

    public static void TarPool(Vector3 at, float size)
    {
        int was = I.pool;
        Pool(at, size);
        if (I.pool == was) return;
        I.tint.SetColor("_BaseColor", new Color(0.05f, 0.45f, 0.5f, 1));
        I.pools[I.pool].GetComponent<MeshRenderer>().SetPropertyBlock(I.tint);
        I.poolT[I.pool] = 0.7f;
    }

    static bool Cam => PlayerView.Cam != null;

    public static void Jet(Vector3 at, Vector3 dir, float power, float dt)
    {
        int n = Mathf.Min(9, (int)(power * 230 * dt + Random.value));
        for (int i = 0; i < n; i++)
        {
            Vector3 v = Cone(dir, 0.12f) * Random.Range(1.6f, 4.4f) * Mathf.Lerp(0.5f, 1, power);
            Emit(I.drop, at, v, Random.Range(0.008f, 0.022f), 0.95f, Red(Random.Range(0.8f, 1.4f)));
            if (Random.value < 0.09f) Land(at, v, Random.Range(0.1f, 0.26f));
        }
        if (Random.value < power * 6 * dt) Emit(I.mist, at, dir * 0.8f, 0.2f, 0.3f, new Color(0.2f, 0.014f, 0.014f, 0.4f));
    }

    public static void Burst(Vector3 at, Vector3 dir, int chunks, float power, int kind = 0)
    {
        for (int i = 0; i < 38 * power; i++)
        {
            Vector3 v = Cone(dir * 0.7f + Vector3.up * 0.5f, 0.9f) * Random.Range(1.5f, 7.5f);
            Emit(I.drop, at, v, Random.Range(0.010f, 0.031f), Random.Range(0.5f, 1.2f), Red(Random.Range(0.7f, 1.5f)));
            if (i % 4 == 0) Land(at, v, Random.Range(0.16f, 0.5f));
        }
        for (int i = 0; i < 2 + kind; i++) Spurt(at, Cone(dir + Vector3.up * 0.8f, 0.8f), Random.Range(0.55f, 1) * power, Random.Range(0.2f, 0.34f));
        for (int i = 0; i < 2; i++) Emit(I.spray, at + Random.insideUnitSphere * 0.08f, dir * 0.8f, Random.Range(0.18f, 0.3f), Random.Range(0.08f, 0.13f), Red(1.3f));
        for (int i = 0; i < 6; i++) Emit(I.mist, at, Random.insideUnitSphere * 1.3f + dir * 1.6f, Random.Range(0.14f, 0.32f), Random.Range(0.25f, 0.5f), new Color(0.17f, 0.012f, 0.012f, 0.34f));
        for (int i = 0; i < 3; i++) Wall(at, Cone(dir + Vector3.up * 0.15f, 0.55f), 4.5f, Random.Range(0.4f, 0.95f) * power);
        Splat(at, 0.7f * power);
        for (int i = 0; i < chunks; i++) Throw(at, Fling(dir, 2, 5.5f), Random.Range(0.6f, 1.15f), Random.Range(0, 3));
        if (kind == 1)
        {
            Throw(at, Fling(dir, 2.5f, 5), 1, 3);
            Throw(at, Fling(dir, 2, 6), Random.Range(0.8f, 1), 4);
            if (Random.value < 0.6f) Throw(at, Fling(dir, 2, 5), Random.Range(0.55f, 0.8f), 3);
            Throw(at, Fling(dir, 1, 3), Random.Range(0.75f, 0.95f), 5);
        }
        if (kind == 2)
        {
            Throw(at, Fling(dir, 1.5f, 4), 1, 6);
            if (Random.value < 0.6f) Throw(at, Fling(dir, 2, 4.5f), 1, 7);
        }
        if (Cam && (at - PlayerView.Cam.transform.position).sqrMagnitude < 7) Hud.Splash(1.6f);
    }

    static Vector3 Fling(Vector3 dir, float a, float b) => Cone(dir + Vector3.up * 0.7f, 0.8f) * Random.Range(a, b);

    static void Throw(Vector3 at, Vector3 v, float size, int kind)
    {
        int i = kind * Each + (I.gib[kind] = (I.gib[kind] + 1) % Each);
        var g = I.gibs[i];
        if (g == null) return;
        g.gameObject.SetActive(true);
        g.position = at;
        g.localScale = Vector3.one * size;
        g.rotation = Quaternion.Euler(Random.Range(0, 360), Random.Range(0, 360), 0);
        I.gibV[i] = v;
        I.gibW[i] = Random.insideUnitSphere * 700;
        I.gibT[i] = 18;
    }

    void Gibs(float dt)
    {
        for (int i = 0; i < gibs.Length; i++)
        {
            if (gibs[i] == null || gibT[i] <= 0) continue;
            gibT[i] -= dt;
            var g = gibs[i];
            if (gibT[i] <= 0) { g.gameObject.SetActive(false); continue; }
            Vector3 v = gibV[i];
            if (v == Vector3.zero) { if (gibT[i] < 1) g.position += Vector3.down * dt * 0.1f; continue; }
            v += Vector3.down * 9.8f * dt;
            Vector3 d = v * dt;
            if (Physics.Raycast(g.position, d, out var h, d.magnitude + 0.03f, Layers.WorldMask, QueryTriggerInteraction.Ignore))
            {
                if (v.magnitude > 1.3f) { Mark(h, "fx_splat", Random.Range(0.12f, 0.3f)); Sfx.Play("hit_flesh", h.point, 0.35f, 14, 1.2f, 0); }
                g.position = h.point + h.normal * 0.03f;
                v = Vector3.Reflect(v, h.normal) * 0.32f;
                gibW[i] *= 0.4f;
                if (v.magnitude < 0.6f && h.normal.y > 0.5f) v = Vector3.zero;
            }
            else g.position += d;
            g.rotation = Quaternion.Euler(gibW[i] * dt) * g.rotation;
            gibV[i] = v;
            if (v != Vector3.zero && Random.value < dt * 20) Emit(drop, g.position, v * 0.3f, 0.016f, 0.6f, Red(1));
        }
    }

    public static void Pool(Vector3 at, float size)
    {
        if (!Physics.Raycast(at + Vector3.up * 0.5f, Vector3.down, out var h, 2, Layers.WorldMask, QueryTriggerInteraction.Ignore) || h.normal.y < 0.7f) return;
        int i = I.pool = (I.pool + 1) % I.pools.Length;
        I.pools[i].gameObject.SetActive(true);
        I.pools[i].GetComponent<MeshRenderer>().SetPropertyBlock(null);
        I.pools[i].SetPositionAndRotation(h.point + h.normal * (0.007f + i * 0.0002f), Quaternion.LookRotation(-h.normal) * Quaternion.Euler(0, 0, Random.Range(0, 360)));
        I.poolS[i] = size;
        I.poolT[i] = 0;
        I.pools[i].localScale = Vector3.one * 0.05f;
    }

    public static void Flame(Vector3 at, int n, float size)
    {
        for (int i = 0; i < n; i++) Emit(I.fire, at + Random.insideUnitSphere * 0.16f, Random.insideUnitSphere * 0.25f + Vector3.up * Random.Range(0.6f, 1.5f), Random.Range(0.16f, 0.34f) * size, Random.Range(0.22f, 0.5f), new Color(2.4f, 0.86f, 0.22f, 0.75f));
        if (Random.value < 0.25f) Emit(I.smoke, at + Vector3.up * 0.4f, Vector3.up * 1.1f, 0.5f * size, 1.2f, new Color(0.05f, 0.048f, 0.046f, 0.3f));
        if (Random.value < 0.3f) Embers(at, 1);
    }

    public static void Stream(Vector3 at, Vector3 dir, float reach, Vector3 carry)
    {
        for (int i = 0; i < 4; i++)
        {
            float v = Random.Range(13f, 17.5f), life = reach / v * Random.Range(0.8f, 1.1f);
            Emit(I.fire, at + dir * Random.Range(0, 0.5f), Cone(dir, 0.075f) * v + carry, Random.Range(0.3f, 0.62f), Mathf.Max(0.08f, life), new Color(2.6f, Random.Range(0.8f, 1.2f), 0.24f, 0.8f));
        }
        Emit(I.fire, at + dir * 0.1f, dir * 6 + carry, 0.16f, 0.07f, new Color(1.4f, 1.6f, 3, 0.9f));
        if (Random.value < 0.35f) Emit(I.smoke, at + dir * reach * Random.Range(0.5f, 0.95f), dir * 2 + Vector3.up * 1.4f, 0.8f, 1.3f, new Color(0.045f, 0.043f, 0.042f, 0.35f));
        if (Random.value < 0.4f) Embers(at + dir * reach * Random.Range(0.4f, 1), 1);
    }

    public static void Clang(Vector3 at, Vector3 n)
    {
        for (int i = 0; i < 9; i++) Emit(I.spark, at, Cone(n, 0.8f) * Random.Range(2, 6.5f), 0.013f, Random.Range(0.15f, 0.35f), new Color(4, 2.2f, 0.8f));
    }

    public static void Wisp(Vector3 at)
    {
        for (int i = 0; i < 5; i++) Emit(I.smoke, at + Random.insideUnitSphere * 0.25f, Random.insideUnitSphere * 0.5f + Vector3.up * 0.7f, Random.Range(0.5f, 1), Random.Range(0.6f, 1.3f), new Color(0.06f, 0.058f, 0.055f, 0.5f));
        for (int i = 0; i < 4; i++) Emit(I.ember, at + Random.insideUnitSphere * 0.3f, Random.insideUnitSphere * 0.7f + Vector3.up, Random.Range(0.012f, 0.025f), Random.Range(0.6f, 1.4f), new Color(4, 1.3f, 0.25f));
    }

    static float casing;

    public static void Casing(Vector3 at, Vector3 right, Vector3 feet, bool shell)
    {
        Vector3 v = right * Random.Range(1.4f, 2.4f) + Vector3.up * Random.Range(1.2f, 2.1f) + Random.insideUnitSphere * 0.3f;
        (shell ? I.hull : I.brass).Emit(new ParticleSystem.EmitParams { position = at, velocity = v, startSize = 1, startLifetime = 6, startColor = Color.white, rotation3D = new Vector3(Random.Range(60, 120), Random.Range(0, 360), Random.Range(-30, 30)), angularVelocity3D = new Vector3(Random.Range(-900, 900), Random.Range(-500, 500), Random.Range(-900, 900)) }, 1);
        if (Mathf.Abs(Time.time - casing) < 0.07f) return;
        casing = Time.time;
        string kind = Surface.Under(feet);
        float soft = kind == "grass" || kind == "dirt" || kind == "carpet" || kind == "water" ? 0.25f : 1;
        if (right.sqrMagnitude > 0 && (feet - PlayerView.Cam.transform.position).sqrMagnitude > 9 && Random.value < 0.75f) return;
        Sfx.Play("casing", feet + right * 0.9f, 0.42f * soft, 11, shell ? 0.68f : 1, 0, Random.Range(0.42f, 0.6f));
    }

    public static void Impact(RaycastHit hit, Vector3 dir, string kind, bool sound)
    {
        Vector3 at = hit.point, n = hit.normal;
        bool hard = kind == "metal" || kind == "concrete" || kind == "asphalt" || kind == "tile" || kind == "gravel";
        if (sound)
        {
            Sfx.Play(Surface.Hit(kind), at, 0.75f, 48, 1, 1);
            float graze = 1 - Mathf.Abs(Vector3.Dot(dir, n));
            if (hard && Random.value < (kind == "metal" ? 0.3f : 0.12f) + graze * 0.3f) Sfx.Play("ricochet", at, 0.65f, 60, 1, 1, 0.02f);
        }
        for (int i = 0; i < 5; i++) Emit(I.chips, at, n * Random.Range(1, 3.5f) + Random.insideUnitSphere * 1.4f, Random.Range(0.012f, 0.035f), 0.6f, new Color(0.3f, 0.29f, 0.27f));
        for (int i = 0; hard && i < 3; i++) Emit(I.spark, at, n * Random.Range(2, 6) + Random.insideUnitSphere * 2.5f, 0.012f, Random.Range(0.12f, 0.3f), new Color(4, 2, 0.7f));
        Emit(I.smoke, at, n * 0.6f, 0.45f, 0.7f, new Color(0.24f, 0.23f, 0.21f, 0.16f));
        if (Physics.Raycast(at + n * 0.1f, -n, out var h, 0.3f, Layers.WorldMask, QueryTriggerInteraction.Ignore)) Mark(h, "fx_hole", Random.Range(0.06f, 0.1f));
    }

    static void Mark(RaycastHit h, string mat, float size)
    {
        int i = I.mark = (I.mark + 1) % I.marks.Length;
        I.marks[i].SetPositionAndRotation(h.point + h.normal * (0.008f + i * 0.00008f), Quaternion.LookRotation(-h.normal) * Quaternion.Euler(0, 0, Random.Range(0, 360)));
        I.marks[i].localScale = Vector3.one * size;
        I.markR[i].sharedMaterial = Bank.Mat(mat);
        I.markR[i].enabled = true;
    }

    public static void Spark(Vector3 at)
    {
        for (int i = 0; i < 4; i++) Emit(I.spark, at, Random.insideUnitSphere * 1.6f + Vector3.up, 0.01f, 0.25f, new Color(4, 2, 0.6f));
    }

    public static void Embers(Vector3 at, int n)
    {
        for (int i = 0; i < n; i++) Emit(I.ember, at + Random.insideUnitSphere * 0.6f, Random.insideUnitSphere * 1.8f + Vector3.up * 1.3f, Random.Range(0.012f, 0.035f), Random.Range(1, 3.2f), new Color(4, 1.3f, 0.25f));
    }

    public static void Explosion(Vector3 at)
    {
        I.blast.transform.position = at + Vector3.up;
        I.blast.intensity = 60;
        for (int i = 0; i < 18; i++) Emit(I.fire, at + Random.insideUnitSphere * 0.7f, Random.insideUnitSphere * 5 + Vector3.up * 2.5f, Random.Range(1.2f, 3), Random.Range(0.25f, 0.6f), new Color(2.6f, 0.95f, 0.26f, 0.9f));
        for (int i = 0; i < 22; i++) Emit(I.smoke, at + Random.insideUnitSphere, Random.insideUnitSphere * 2.6f + Vector3.up * 1.6f, Random.Range(2, 4.6f), Random.Range(1.6f, 3.8f), new Color(0.09f, 0.085f, 0.08f, 0.6f));
        for (int i = 0; i < 40; i++) Emit(I.spark, at, Random.insideUnitSphere * 13 + Vector3.up * 5, 0.03f, Random.Range(0.4f, 1.1f), new Color(4, 1.8f, 0.5f));
        for (int i = 0; i < 24; i++) Emit(I.chips, at, Random.insideUnitSphere * 9 + Vector3.up * 5, Random.Range(0.03f, 0.1f), 1.3f, new Color(0.12f, 0.11f, 0.1f));
        Embers(at, 30);
        if (Physics.Raycast(at + Vector3.up * 0.5f, Vector3.down, out var h, 3, Layers.WorldMask, QueryTriggerInteraction.Ignore)) Mark(h, "fx_scorch", 4.5f);
    }

    public static void Dust(Vector3 at, float r, float life)
    {
        for (int i = 0; i < 34; i++) Emit(I.dust, at + Random.insideUnitSphere * r * 0.65f, Random.insideUnitSphere * 0.5f, Random.Range(1.8f, 3.4f), life * Random.Range(0.8f, 1.15f), new Color(0.05f, 0.048f, 0.046f, 0.75f));
        Embers(at, 14);
    }

    void Update()
    {
        float dt = Time.deltaTime;
        muzzle.intensity = Mathf.MoveTowards(muzzle.intensity, 0, dt * 110);
        blast.intensity = Mathf.Lerp(blast.intensity, 0, dt * 6);
        Gibs(dt);
        Gushes(dt);
        Runs(dt);
        for (int i = falls.Count - 1; i >= 0; i--)
        {
            if (Time.time < falls[i].t) continue;
            Mark(falls[i].hit, "fx_splat", falls[i].size);
            falls.RemoveAt(i);
        }
        for (int i = 0; i < pools.Length; i++)
        {
            if (poolS[i] <= 0 || poolT[i] >= 1) continue;
            poolT[i] += dt / 9;
            float g = 1 - (1 - poolT[i]) * (1 - poolT[i]);
            pools[i].localScale = Vector3.one * Mathf.Lerp(0.08f, poolS[i], g);
        }
        for (int i = 0; i < tracers.Length; i++)
        {
            if (!tracers[i].enabled) continue;
            tracerLife[i] -= dt;
            if (tracerLife[i] <= 0) tracers[i].enabled = false;
        }
        var c = PlayerView.Cam;
        if (c == null) return;
        ash.transform.position = c.transform.position + Vector3.up * 2;
        bool roof = Physics.Raycast(c.transform.position, Vector3.up, 12, Layers.WorldMask, QueryTriggerInteraction.Ignore);
        rain.transform.position = c.transform.position + Vector3.up * 9 + c.transform.forward * 5;
        var e = rain.emission;
        e.rateOverTime = roof ? 260 : 620;
    }
}
