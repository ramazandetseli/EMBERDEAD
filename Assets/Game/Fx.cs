using UnityEngine;

public class Fx : MonoBehaviour
{
    static Fx I;
    ParticleSystem blood, mist, spark, smoke, fire, dust, chips, ember, ash, rain, flash;
    readonly LineRenderer[] tracers = new LineRenderer[24];
    readonly float[] tracerLife = new float[24];
    readonly Transform[] marks = new Transform[90];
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
        fire = Make("fire", "fx_fire", 200, -0.15f, 0);
        dust = Make("dust", "fx_dust", 400, -0.005f, 0);
        chips = Make("chips", "fx_chip", 500, 1.5f, 0);
        ember = Make("ember", "fx_spark", 500, -0.06f, 0);
        flash = Make("flash", "fx_flash", 40, 0, 0);
        ash = Make("ash", "fx_ash", 700, 0.012f, 0);
        rain = Make("rain", "fx_rain", 1400, 0, 0.045f);
        var e = ash.emission; e.enabled = true; e.rateOverTime = 55;
        Volume(ash, new Vector3(30, 12, 30), 0.012f, 0.035f, 7, 0.35f);
        e = rain.emission; e.enabled = true; e.rateOverTime = 620;
        Volume(rain, new Vector3(26, 1, 26), 0.008f, 0.014f, 0.9f, 0);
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
            l.startWidth = 0.008f;
            l.endWidth = 0.02f;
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
        if (n == "smoke" || n == "dust" || n == "mist" || n == "fire")
        {
            var z = p.sizeOverLifetime;
            z.enabled = true;
            z.size = new ParticleSystem.MinMaxCurve(1, new AnimationCurve(new Keyframe(0, 0.45f), new Keyframe(1, 1)));
        }
        g.SetActive(true);
        p.Play();
        return p;
    }

    static void Emit(ParticleSystem p, Vector3 at, Vector3 v, float size, float life, Color c)
    {
        var e = new ParticleSystem.EmitParams { position = at, velocity = v, startSize = size, startLifetime = life, startColor = c, rotation = Random.Range(0, 360) };
        p.Emit(e, 1);
    }

    public static void Muzzle(Vector3 at, Vector3 dir, bool mine, bool quiet)
    {
        if (quiet) { for (int i = 0; i < 3; i++) Emit(I.smoke, at + dir * 0.15f, dir * Random.Range(0.4f, 1.2f) + Random.insideUnitSphere * 0.2f, 0.25f, 0.6f, new Color(0.5f, 0.5f, 0.52f, 0.1f)); return; }
        I.muzzle.transform.position = at + dir * 0.2f;
        I.muzzle.intensity = mine ? 7 : 5;
        Emit(I.flash, at + dir * 0.05f, Vector3.zero, Random.Range(0.13f, 0.24f), 0.045f, new Color(1, 0.8f, 0.5f));
        for (int i = 0; i < 2; i++) Emit(I.smoke, at + dir * 0.1f, dir * Random.Range(0.6f, 1.6f) + Random.insideUnitSphere * 0.3f, 0.35f, 0.6f, new Color(0.5f, 0.5f, 0.52f, 0.12f));
    }

    public static void Tracer(Vector3 a, Vector3 b)
    {
        int i = I.tracer = (I.tracer + 1) % I.tracers.Length;
        Vector3 d = b - a;
        I.tracers[i].SetPosition(0, a + d * Random.Range(0.05f, 0.35f));
        I.tracers[i].SetPosition(1, b);
        I.tracers[i].enabled = true;
        I.tracerLife[i] = 0.035f;
    }

    public static void Blood(Vector3 at, Vector3 dir, bool head)
    {
        int n = head ? 16 : 8;
        for (int i = 0; i < n; i++) Emit(I.blood, at, dir * Random.Range(0.5f, 4) + Random.insideUnitSphere * 1.8f + Vector3.up * 0.8f, Random.Range(0.02f, 0.075f), Random.Range(0.35f, 0.75f), new Color(0.28f, 0.02f, 0.02f, 1));
        for (int i = 0; i < 3; i++) Emit(I.mist, at, dir * 0.9f + Random.insideUnitSphere * 0.4f, Random.Range(0.25f, head ? 0.75f : 0.45f), 0.4f, new Color(0.25f, 0.02f, 0.02f, 0.55f));
        if (Random.value < 0.3f) Emit(I.ember, at, Random.insideUnitSphere + Vector3.up, 0.018f, 1.1f, new Color(3, 0.9f, 0.2f));
        if (Physics.Raycast(at, dir + Vector3.down * 0.5f, out var h, 3.2f, Layers.WorldMask, QueryTriggerInteraction.Ignore)) Mark(h, "fx_splat", Random.Range(0.3f, 0.95f));
    }

    static float casing;

    public static void Casing(Vector3 at, Vector3 right, Vector3 feet, bool shell)
    {
        Vector3 v = right * Random.Range(1.4f, 2.4f) + Vector3.up * Random.Range(1.2f, 2.1f) + Random.insideUnitSphere * 0.3f;
        Emit(I.chips, at, v, shell ? 0.022f : 0.013f, 0.8f, shell ? new Color(0.55f, 0.08f, 0.05f) : new Color(0.85f, 0.6f, 0.22f));
        if (Mathf.Abs(Time.time - casing) < 0.07f) return;
        casing = Time.time;
        string kind = Surface.Under(feet);
        float soft = kind == "grass" || kind == "dirt" || kind == "carpet" || kind == "water" ? 0.25f : 1;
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
        Emit(I.smoke, at, n * 0.6f, 0.45f, 0.7f, new Color(0.45f, 0.43f, 0.4f, 0.22f));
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
        for (int i = 0; i < 18; i++) Emit(I.fire, at + Random.insideUnitSphere * 0.7f, Random.insideUnitSphere * 5 + Vector3.up * 2.5f, Random.Range(1.2f, 3), Random.Range(0.25f, 0.6f), new Color(3, 1.35f, 0.4f, 1));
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
