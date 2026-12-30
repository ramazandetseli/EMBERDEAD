using UnityEngine;

public class Ambience : MonoBehaviour
{
    AudioSource wind, rain, roof, inside, drips;
    readonly AudioSource[] lamps = new AudioSource[3];
    float gust = 6, creak = 9, dogs = 25, shutter = 14, breath, heart, moan = 12, guns = 30, wolf = 40, owl = 18;
    bool inhale = true;

    void Start()
    {
        wind = Sfx.Loop("loop_wind", Vector3.zero, 0.27f, 0);
        rain = Sfx.Loop("amb_rain", Vector3.zero, 0.3f, 0);
        roof = Sfx.Loop("amb_rain_roof", Vector3.zero, 0, 0);
        inside = Sfx.Loop("amb_interior", Vector3.zero, 0, 0);
        drips = Sfx.Loop("amb_rain_drips", Vector3.zero, 0, 0);
        for (int i = 0; i < lamps.Length; i++) lamps[i] = Sfx.Loop("amb_buzz", Vector3.down * 90, 0.5f, 11);
    }

    static Vector3 Around(float a, float b)
    {
        float r = Random.Range(a, b), t = Random.Range(0, Mathf.PI * 2);
        return PlayerView.Cam.transform.position + new Vector3(Mathf.Cos(t) * r, Random.Range(1f, 5f), Mathf.Sin(t) * r);
    }

    void Update()
    {
        if (PlayerView.Cam == null) return;
        float dt = Time.deltaTime, k = Sfx.Indoor, h = (1 - 0.75f * Mathf.SmoothStep(0, 1, Score.Hush)) * (Director.Danger ? 0.6f : 1), air = 0.55f + 0.8f * Mathf.PerlinNoise(Time.time * 0.05f, 4);
        Sfx.LoopLevel(wind, Mathf.Lerp(0.2f, 0.05f, k) * h * air);
        Sfx.LoopLevel(rain, Mathf.Lerp(0.2f, 0.05f, k) * h);
        Sfx.LoopLevel(roof, 0.28f * k * h);
        Sfx.LoopLevel(inside, 0.16f * k * h);
        Sfx.LoopLevel(drips, 0.07f * (1 - k) * h);
        Lamps();
        if (Score.Hush > 0.35f) { Body(dt); return; }
        if ((gust -= dt) < 0) { gust = Random.Range(18f, 45f); Sfx.Play("amb_gust", Around(10, 25), 0.6f * (1 - 0.6f * k), 60); }
        if ((guns -= dt) < 0)
        {
            guns = Random.Range(40f, 95f);
            Vector3 far = Around(140, 200);
            int n = Random.Range(2, 7);
            for (int i = 0; i < n; i++) Sfx.Play("rifle_far", far, 0.55f * (1 - 0.7f * k), 700, Random.Range(0.92f, 1), 1, i * Random.Range(0.14f, 0.5f));
            if (Random.value < 0.4f) Sfx.Play("zs_die", far, 0.5f, 500, 0.8f, 1, 2.6f);
        }
        if ((creak -= dt) < 0) { creak = Random.Range(20f, 60f); Sfx.Play("amb_creak", Around(6, 20), 0.55f, 35); }
        if ((shutter -= dt) < 0) { shutter = Random.Range(35f, 90f); Sfx.Play(Random.value < 0.5f ? "amb_shutter" : "amb_canvas", Around(12, 26), 0.5f, 45); }
        if ((dogs -= dt) < 0) { dogs = Random.Range(50f, 110f); Sfx.Play("amb_dogs", Around(45, 70), 0.9f, 140); }
        if ((wolf -= dt) < 0) { wolf = Random.Range(70f, 150f); Sfx.Play("amb_wolf", Around(50, 60), 0.85f, 900, Random.Range(0.92f, 1.04f)); }
        if ((owl -= dt) < 0) { owl = Random.Range(28f, 70f); if (k < 0.5f) Sfx.Play("amb_owl", Around(25, 45), 0.6f, 260); }
        if (Game.State != GameState.Playing) return;
        if ((moan -= dt) < 0)
        {
            moan = Random.Range(12f, 34f);
            if (!Director.Danger) Sfx.Play(Random.value < 0.5f ? "z_roam" : "z_search", Around(35, 60), 0.9f, 110, Random.Range(0.78f, 0.95f));
        }
        Body(dt);
    }

    void Lamps()
    {
        var map = Game.Map;
        Vector3 e = PlayerView.Cam.transform.position;
        for (int n = 0; n < lamps.Length; n++)
        {
            if (lamps[n] == null) continue;
            float best = 14;
            Vector3 at = Vector3.down * 90;
            for (int i = n; i < map.lamps.Length; i += lamps.Length)
            {
                var l = map.lamps[i];
                if (l == null || !l.enabled || l.type != LightType.Spot) continue;
                float d = Vector3.Distance(l.transform.position, e);
                if (d < best) { best = d; at = l.transform.position; }
            }
            lamps[n].transform.position = at;
        }
    }

    void Body(float dt)
    {
        var p = Game.Player;
        if (p == null || !p.Alive || Game.State != GameState.Playing) return;
        float tired = 1 - p.stamina;
        bool hurt = p.Total < 35 || p.life == Life.Down;
        breath -= dt;
        if (breath <= 0 && (tired > 0.35f || hurt))
        {
            float vol = hurt ? 0.5f : Mathf.Lerp(0.12f, 0.5f, Mathf.InverseLerp(0.35f, 1, tired));
            Sfx.Play2D((hurt ? "breath_hurt_" : "breath_") + (inhale ? "in" : "out"), vol, p.id == 1 || p.id == 3 ? 1.16f : 1);
            breath = Mathf.Lerp(hurt ? 1.05f : 0.95f, 0.5f, tired);
            inhale = !inhale;
        }
        heart -= dt;
        if (heart <= 0 && (p.Total < 30 || p.life == Life.Down))
        {
            heart = Mathf.Lerp(0.62f, 0.95f, p.Total / 30);
            Sfx.Play2D("heartbeat", Mathf.Lerp(0.95f, 0.45f, p.Total / 30));
        }
    }
}
