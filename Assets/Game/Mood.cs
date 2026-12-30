using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

public class Mood : MonoBehaviour
{
    public static float Flash;
    Light moon;
    float moonPower, wait = 16, burst, tense, pale;
    ColorAdjustments grade;
    Color moonColor, sky, mid, low;
    static readonly Color Bolt = new Color(0.78f, 0.86f, 1);

    void Start()
    {
        Flash = 0;
        moon = RenderSettings.sun;
        if (moon != null) { moonPower = 0.3f; moonColor = new Color(0.66f, 0.72f, 0.86f); }
        sky = new Color(0.082f, 0.09f, 0.108f);
        mid = new Color(0.06f, 0.063f, 0.069f);
        low = new Color(0.036f, 0.033f, 0.03f);
        var v = gameObject.AddComponent<Volume>();
        v.isGlobal = true;
        v.priority = 10;
        var p = v.profile = ScriptableObject.CreateInstance<VolumeProfile>();
        var c = p.Add<ColorAdjustments>();
        c.postExposure.Override(0.66f);
        c.contrast.Override(16);
        c.saturation.Override(-12);
        grade = c;
        var n = p.Add<FilmGrain>();
        n.type.Override(FilmGrainLookup.Medium2);
        n.intensity.Override(0.2f);
        n.response.Override(0.92f);
        var b = p.Add<Bloom>();
        b.threshold.Override(1.25f);
        b.intensity.Override(0.42f);
        b.scatter.Override(0.62f);
        var w = p.Add<WhiteBalance>();
        w.temperature.Override(-5);
        var g = p.Add<Vignette>();
        g.intensity.Override(0.16f);
        g.smoothness.Override(0.5f);
        Light(0);
    }

    void Update()
    {
        float dt = Time.deltaTime;
        if (dt <= 0) return;
        var me = Game.Player;
        tense = Mathf.MoveTowards(tense, Director.Danger ? 1 : 0, dt * (Director.Danger ? 0.8f : 0.2f));
        pale = Mathf.MoveTowards(pale, me == null ? 0 : me.life == Life.Down || me.downs >= 2 ? 1 : Mathf.Clamp01((35 - me.Total) / 35) * 0.8f, dt * 0.7f);
        grade.contrast.value = 16 + 11 * tense + 10 * pale + 9 * Vision.Trip;
        grade.saturation.value = Mathf.Max(-90, -12 - 74 * pale - 26 * Vision.Trip);
        if ((wait -= dt) <= 0) Strike();
        if (burst > 0)
        {
            burst -= dt;
            float t = 0.62f - burst;
            Flash = t < 0.07f ? 0.75f : t < 0.15f ? 0.1f : t < 0.21f ? 1 : Mathf.Max(0, 1 - (t - 0.21f) / 0.4f) * (0.55f + 0.45f * Mathf.PerlinNoise(Time.time * 32, 3));
            Flash *= near;
            if (burst <= 0) Flash = 0;
            Light(Flash);
        }
    }

    float near = 1;

    void Strike()
    {
        wait = Random.Range(26f, 62f);
        burst = 0.62f;
        near = Random.Range(0.3f, 1);
        float a = Random.Range(0, Mathf.PI * 2);
        Vector3 at = PlayerView.Cam.transform.position + new Vector3(Mathf.Cos(a) * 60, 40, Mathf.Sin(a) * 60);
        Sfx.Play("amb_thunder", at, Mathf.Lerp(0.6f, 1, near), 1200, Mathf.Lerp(0.82f, 1.02f, near), 2, Mathf.Lerp(4.2f, 0.7f, near));
    }

    void Light(float f)
    {
        if (moon != null)
        {
            moon.intensity = moonPower + 2.6f * f;
            moon.color = Color.Lerp(moonColor, Bolt, f);
        }
        RenderSettings.ambientSkyColor = sky + Bolt * (0.34f * f);
        RenderSettings.ambientEquatorColor = mid + Bolt * (0.2f * f);
        RenderSettings.ambientGroundColor = low + Bolt * (0.07f * f);
        if (PlayerView.Cam != null) PlayerView.Cam.backgroundColor = new Color(0.009f, 0.011f, 0.015f) + Bolt * (0.16f * f);
    }
}
