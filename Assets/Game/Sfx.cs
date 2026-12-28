using System.Collections.Generic;
using UnityEngine;

public enum Bus { Effect, Voice, Ambience, Music }
public enum Space3 { Open, Walls, Small }

[DefaultExecutionOrder(50)]
public class Sfx : MonoBehaviour
{
    class Voice
    {
        public AudioSource src;
        public AudioLowPassFilter low;
        public Transform follow;
        public string set;
        public float vol, start, fade, block, blockNow, range, muffle;
        public int priority, id;
        public bool world, tail, loop;
        public Bus bus;
        public bool Free => !loop && !AudioListener.pause && !src.isPlaying && Time.unscaledTime > start + 0.05f;
    }

    const int Size = 56;
    static Sfx I;
    static int counter;
    public static readonly float[] Levels = { 1, 1, 1, 0.8f };
    public static readonly HashSet<string> Missing = new HashSet<string>();
    public static System.Action<string, Vector3, float> Heard;
    public static Space3 Room = Space3.Walls;
    public static float Indoor;
    public static string Clip = "";
    readonly Voice[] pool = new Voice[Size];
    readonly Dictionary<string, Vector2Int> last = new Dictionary<string, Vector2Int>();
    readonly Dictionary<string, float> stamp = new Dictionary<string, float>();
    AudioReverbZone zone;
    AudioSource music, ui;
    float duck, probe, rollSince = 9, quietFor = 9, slapT;
    string rolling;
    float valley;
    float farRoll;
    static readonly Vector3[] walls = new Vector3[8];
    static readonly float[] reach = new float[8];
    int turn;

    void Awake()
    {
        I = this;
        Missing.Clear();
        for (int i = 0; i < Size; i++)
        {
            var g = new GameObject("ses" + i);
            g.SetActive(false);
            g.transform.SetParent(transform, false);
            var a = g.AddComponent<AudioSource>();
            a.playOnAwake = false;
            a.dopplerLevel = 0;
            a.rolloffMode = AudioRolloffMode.Logarithmic;
            pool[i] = new Voice { src = a, low = g.AddComponent<AudioLowPassFilter>() };
            g.SetActive(true);
        }
        music = gameObject.AddComponent<AudioSource>();
        music.loop = true;
        music.playOnAwake = false;
        music.spatialBlend = 0;
        ui = gameObject.AddComponent<AudioSource>();
        ui.playOnAwake = false;
        ui.spatialBlend = 0;
        ui.ignoreListenerPause = true;
        zone = new GameObject("yanki").AddComponent<AudioReverbZone>();
        zone.transform.SetParent(transform, false);
        zone.minDistance = 500;
        zone.maxDistance = 600;
        zone.reverbPreset = AudioReverbPreset.User;
    }

    static Vector3 Ear => PlayerView.Cam != null ? PlayerView.Cam.transform.position : Vector3.zero;

    AudioClip Pick(string set)
    {
        var c = Bank.Set(set);
        if (c == null || c.Length == 0)
        {
            if (Missing.Add(set)) Debug.LogWarning("Ses bulunamadı: " + set);
            return null;
        }
        if (c.Length == 1) return c[0];
        last.TryGetValue(set, out var p);
        int n = Random.Range(0, c.Length);
        for (int k = 0; k < 6 && (n == p.x - 1 || (c.Length > 3 && n == p.y - 1)); k++) n = Random.Range(0, c.Length);
        last[set] = new Vector2Int(n + 1, p.x);
        return c[n];
    }

    Voice Take(int priority, Vector3 p)
    {
        Voice worst = null;
        float score = -1;
        foreach (var v in pool)
        {
            if (v.Free) return v;
            if (v.loop || v.priority > priority) continue;
            float s = (3 - v.priority) * 100 + (v.world ? Vector3.Distance(v.src.transform.position, Ear) : 0) + (Time.unscaledTime - v.start) * 6 + (v.tail ? 40 : 0);
            if (s > score) { score = s; worst = v; }
        }
        return worst;
    }

    static int Emit(string set, Vector3 p, bool world, float vol, float range, float pitch, int priority, float delay, Transform follow, Bus bus, bool tail, float vary)
    {
        if (I == null) return 0;
        float d = world ? Vector3.Distance(p, Ear) : 0;
        if (world && d > range) return 0;
        if (priority < 3 && I.stamp.TryGetValue(set, out var t) && Time.unscaledTime - t < 0.03f) return 0;
        int same = 0;
        Voice old = null;
        foreach (var v in I.pool)
            if (!v.Free && v.set == set) { same++; if (old == null || v.start < old.start) old = v; }
        int cap = tail ? set.EndsWith("_far") ? 7 : 3 : priority >= 3 ? 8 : 5;
        if (same >= cap && old != null && !old.loop) { if (tail) old.fade = set.EndsWith("_roll") ? 1.1f : 3; else if (priority < 2) return 0; }
        var clip = I.Pick(set);
        if (clip == null) return 0;
        var o = I.Take(priority, p);
        if (o == null) return 0;
        I.stamp[set] = Time.unscaledTime;
        Clip = clip.name;
        o.src.Stop();
        o.id = ++counter;
        o.set = set;
        o.vol = vol * Random.Range(1 - vary, 1);
        o.range = range;
        o.priority = priority;
        o.world = world;
        o.follow = follow;
        o.bus = bus;
        o.tail = tail;
        o.loop = false;
        o.fade = 0;
        o.muffle = 22000;
        o.start = Time.unscaledTime + delay;
        o.src.clip = clip;
        o.src.loop = false;
        o.src.priority = 190 - priority * 60;
        o.src.pitch = pitch * Random.Range(0.965f, 1.035f);
        o.src.spatialBlend = world ? 1 : 0;
        o.src.spread = world ? Mathf.Lerp(50, 8, d / 12) : 0;
        o.src.minDistance = Mathf.Max(1, range * 0.06f);
        o.src.maxDistance = range;
        o.src.reverbZoneMix = tail || bus == Bus.Music || set.EndsWith("_shot") || set.EndsWith("_mid") || set.EndsWith("_far") ? 0 : world ? 1 : 0.55f;
        o.src.transform.position = p;
        o.block = world ? Blocked(p, d) : 0;
        o.blockNow = o.block;
        I.Shape(o, 1);
        if (delay > 0) o.src.PlayDelayed(delay);
        else o.src.Play();
        Heard?.Invoke(set, p, o.vol);
        return o.id;
    }

    static float Blocked(Vector3 p, float d)
    {
        if (d < 1.2f) return 0;
        return Physics.Linecast(Ear, p + Vector3.up * 0.15f, Layers.WorldMask, QueryTriggerInteraction.Ignore) ? 1 : 0;
    }

    void Shape(Voice v, float dt)
    {
        v.blockNow = dt >= 1 ? v.block : Mathf.MoveTowards(v.blockNow, v.block, dt * 4);
        float cut = v.loop ? 22000 : v.muffle, k = Levels[(int)v.bus];
        if (v.world)
        {
            float d = Vector3.Distance(v.src.transform.position, Ear);
            cut = Mathf.Max(1400, 22000 * Mathf.Exp(-d / 38));
            cut = Mathf.Lerp(cut, Mathf.Min(cut, 1050), v.blockNow);
            k *= Mathf.Lerp(1, 0.55f, v.blockNow) * Mathf.Clamp01((v.range - d) / (v.range * 0.25f));
        }
        if (v.priority < 3) k *= 1 - 0.5f * duck;
        bool soft = cut < 20000;
        if (v.low.enabled != soft) v.low.enabled = soft;
        if (soft) v.low.cutoffFrequency = cut;
        v.src.volume = v.vol * k;
    }

    public static int Play(string set, Vector3 p, float vol = 1, float range = 35, float pitch = 1, int priority = 1, float delay = 0) => Emit(set, p, true, vol, range, pitch, priority, delay, null, Bus.Effect, false, 0.18f);

    public static int Play2D(string set, float vol, float pitch = 1, float delay = 0) => Emit(set, Vector3.zero, false, vol, 1, pitch, 3, delay, null, Bus.Effect, false, 0.1f);

    public static int Cue(string set, float vol, float delay = 0) => Emit(set, Vector3.zero, false, vol, 1, 1, 3, delay, null, Bus.Music, true, 0.05f);

    public static int Own(Survivor s, string set, float vol, float range = 18, float pitch = 1, float delay = 0) => s.isPlayer ? Play2D(set, vol, pitch, delay) : Play(set, s.Chest, vol, range, pitch, 1, delay);

    public static int Speak(string set, Transform who, Vector3 p, float vol, float range, float pitch, int priority) => Emit(set, p, true, vol, range, pitch, priority, 0, who, Bus.Voice, false, 0.12f);

    public static int Speaking()
    {
        int n = 0;
        if (I != null) foreach (var v in I.pool) if (!v.Free && v.bus == Bus.Voice) n++;
        return n;
    }

    public static int Active()
    {
        int n = 0;
        if (I != null) foreach (var v in I.pool) if (!v.Free) n++;
        return n;
    }

    public static void Stop(int id, float speed = 12)
    {
        if (I == null || id == 0) return;
        foreach (var v in I.pool) if (v.id == id && !v.Free) { v.fade = speed; v.loop = false; }
    }

    public static AudioSource Loop(string set, Vector3 p, float vol, float range, Bus bus = Bus.Ambience, Transform follow = null)
    {
        if (I == null) return null;
        var c = I.Pick(set);
        var o = I.Take(3, p);
        if (c == null || o == null) return null;
        o.src.Stop();
        o.id = ++counter;
        o.set = set;
        o.vol = vol;
        o.range = range;
        o.world = range > 0;
        o.loop = true;
        o.fade = 0;
        o.priority = 2;
        o.follow = follow;
        o.bus = bus;
        o.tail = false;
        o.start = Time.unscaledTime;
        o.src.clip = c;
        o.src.loop = true;
        o.src.priority = 40;
        o.src.pitch = 1;
        o.src.spatialBlend = o.world ? 1 : 0;
        o.src.spread = o.world ? 40 : 0;
        o.src.minDistance = Mathf.Max(1, range * 0.08f);
        o.src.maxDistance = Mathf.Max(2, range);
        o.src.reverbZoneMix = o.world ? 1 : 0;
        o.src.transform.position = p;
        o.src.time = Random.value * c.length * 0.9f;
        o.block = o.blockNow = 0;
        I.Shape(o, 1);
        o.src.Play();
        return o.src;
    }

    public static void End(AudioSource a)
    {
        if (I == null || a == null) return;
        foreach (var v in I.pool) if (v.src == a && v.loop) v.fade = 4;
    }

    public static void LoopLevel(AudioSource a, float vol)
    {
        if (I == null || a == null) return;
        foreach (var v in I.pool) if (v.src == a) v.vol = vol;
    }

    public static void Shot(Survivor s, Weapon w, Vector3 muzzle)
    {
        var d = w.def;
        string g = d.audio;
        if (w.quiet)
        {
            if (s.isPlayer) Play2D("pistol_quiet", 0.8f);
            else Play("pistol_quiet", muzzle, 0.8f, 40, 1, 2);
            return;
        }
        if (s.isPlayer)
        {
            I.duck = 1;
            Play2D(g + "_shot", d.loud);
            Emit(g + "_tail_" + Room.ToString().ToLower(), Vector3.zero, false, Room == Space3.Small ? 0.66f : 0.62f, 1, 1, 3, 0.012f, null, Bus.Effect, true, 0.08f);
            I.Echo(g);
            if (w.ammo == 0 && d.pellets == 1) Play2D(g + "_last", 0.5f);
            return;
        }
        float r = Vector3.Distance(muzzle, Ear), wait = r / 343f;
        float near = Mathf.Clamp01((26 - r) / 14), far = Mathf.Clamp01((r - 38) / 20), mid = 1 - Mathf.Max(near, far);
        if (near > 0.02f)
        {
            Emit(g + "_shot", muzzle, true, near * 0.62f, 90, 1, 2, wait, null, Bus.Effect, false, 0.1f);
            if (Random.value < 0.35f) Emit(g + "_tail_" + Room.ToString().ToLower(), muzzle, true, near * 0.34f, 90, 1, 1, wait, null, Bus.Effect, true, 0.1f);
        }
        if (mid > 0.05f) Emit(g + "_mid", muzzle, true, mid * 0.7f, 160, 1, 2, wait, null, Bus.Effect, true, 0.1f);
        if (far > 0.05f) Emit(g + "_far", muzzle, true, far * 0.7f, 320, 1, 1, wait, null, Bus.Effect, true, 0.1f);
        if (I.farRoll <= 0 && Room != Space3.Small) { I.farRoll = 3.5f; Emit(g + "_roll", muzzle, true, 0.8f, 420, 1, 1, wait + 0.05f, null, Bus.Effect, true, 0.15f); }
    }

    public static void Ui(string set)
    {
        var c = I == null ? null : I.Pick(set);
        if (c != null) I.ui.PlayOneShot(c, 0.6f * Levels[0]);
    }

    void Echo(string g)
    {
        rolling = g;
        quietFor = 0;
        if (rollSince > 0.75f) Roll(0.75f);
        if (slapT > 0) return;
        slapT = 0.16f;
        int a = -1, b = -1;
        for (int i = 0; i < 8; i++)
        {
            if (reach[i] < 9 || reach[i] > 58) continue;
            if (a < 0 || reach[i] < reach[a]) { b = a; a = i; }
            else if (b < 0 || reach[i] < reach[b]) b = i;
        }
        if (a >= 0) Emit(g + "_mid", walls[a], true, 0.85f, 300, 0.97f, 1, 2 * reach[a] / 343 + 0.03f, null, Bus.Effect, true, 0.2f);
        if (b >= 0) Emit(g + "_far", walls[b], true, 0.95f, 340, 1, 1, 2 * reach[b] / 343 + 0.09f, null, Bus.Effect, true, 0.2f);
    }

    void Valley(string g)
    {
        if (Room == Space3.Small || valley > 0) return;
        valley = 0.5f;
        float a = Random.Range(0, Mathf.PI * 2);
        for (int i = 0; i < 3; i++)
        {
            a += 2.1f + Random.Range(-0.4f, 0.4f);
            Vector3 p = Ear + new Vector3(Mathf.Cos(a) * 46, 24, Mathf.Sin(a) * 46);
            Emit(g + "_far", p, true, (Room == Space3.Open ? 1 : 0.8f) * Mathf.Pow(0.68f, i), 900, 0.97f - i * 0.035f, 2, 0.42f + i * 0.47f, null, Bus.Effect, true, 0.05f);
        }
    }

    void Roll(float k)
    {
        rollSince = 0;
        foreach (var v in pool) if (!v.Free && v.tail && !v.world && v.set.EndsWith("_roll") && v.fade <= 0) v.fade = 0.9f;
        float vol = Room == Space3.Open ? 1 : Room == Space3.Walls ? 0.95f : 0.5f;
        int id = Emit(rolling + "_roll", Vector3.zero, false, vol * k, 1, 1, 3, 0.07f, null, Bus.Effect, true, 0.06f);
        foreach (var v in pool) if (v.id == id) { v.muffle = Room == Space3.Small ? 1900 : 22000; }
    }

    public static void Music(string n)
    {
        if (I == null) return;
        I.music.Stop();
        Score.Tank = n != null;
        var c = n == null ? null : Bank.Set(n);
        if (c == null) return;
        I.music.clip = c[0];
        I.music.Play();
    }

    void Probe()
    {
        Vector3 e = Ear;
        bool roof = Physics.Raycast(e, Vector3.up, 14, Layers.WorldMask, QueryTriggerInteraction.Ignore);
        float sum = 0;
        for (int i = 0; i < 8; i++)
        {
            float a = i * Mathf.PI / 4;
            Vector3 d = new Vector3(Mathf.Cos(a), 0.05f, Mathf.Sin(a));
            reach[i] = Physics.Raycast(e, d, out var h, 60, Layers.WorldMask, QueryTriggerInteraction.Ignore) ? h.distance : 60;
            walls[i] = e + d * Mathf.Max(0, reach[i] - 0.5f);
            sum += Mathf.Min(30, reach[i]);
        }
        float avg = sum / 8;
        Room = roof && avg < 11 ? Space3.Small : avg < 19 ? Space3.Walls : Space3.Open;
    }

    void LateUpdate()
    {
        if (AudioListener.pause) return;
        float dt = Time.unscaledDeltaTime;
        duck = Mathf.MoveTowards(duck, 0, dt * 2.6f);
        probe -= dt;
        rollSince += dt;
        quietFor += dt;
        slapT -= dt;
        farRoll -= dt;
        valley -= dt;
        if (rolling != null && quietFor > 0.13f)
        {
            if (rollSince > 0.2f) Roll(1);
            Valley(rolling);
            rolling = null;
        }
        if (probe <= 0) { probe = 0.2f; Probe(); }
        Indoor = Mathf.MoveTowards(Indoor, Room == Space3.Small ? 1 : 0, dt * 2.5f);
        zone.transform.position = Ear;
        float open = Room == Space3.Open ? 1 : 0;
        zone.room = (int)Mathf.Lerp(Mathf.Lerp(-1700, -2600, open), -900, Indoor);
        zone.roomHF = (int)Mathf.Lerp(-1400, -500, Indoor);
        zone.decayTime = Mathf.Lerp(Mathf.Lerp(1.7f, 2.2f, open), 0.75f, Indoor);
        zone.decayHFRatio = 0.55f;
        zone.reflections = (int)Mathf.Lerp(-2200, -500, Indoor);
        zone.reflectionsDelay = Mathf.Lerp(0.05f, 0.008f, Indoor);
        zone.reverb = (int)Mathf.Lerp(-900, 100, Indoor);
        zone.reverbDelay = Mathf.Lerp(0.05f, 0.012f, Indoor);
        zone.diffusion = 100;
        zone.density = 100;
        music.volume = 0.6f * Levels[3];
        for (int i = 0; i < 6; i++)
        {
            turn = (turn + 1) % Size;
            var v = pool[turn];
            if (!v.Free && v.world) v.block = Blocked(v.src.transform.position, Vector3.Distance(v.src.transform.position, Ear));
        }
        foreach (var v in pool)
        {
            if (v.Free) { v.follow = null; continue; }
            if (v.follow != null) v.src.transform.position = v.follow.position + Vector3.up * 1.5f;
            if (v.fade > 0)
            {
                v.vol = Mathf.MoveTowards(v.vol, 0, dt * v.fade);
                if (v.vol <= 0) { v.src.Stop(); v.loop = false; continue; }
            }
            Shape(v, dt);
        }
    }
}

public class Limiter : MonoBehaviour
{
    float gain = 1;

    void OnAudioFilterRead(float[] data, int channels)
    {
        for (int i = 0; i < data.Length; i += channels)
        {
            float peak = 0;
            for (int c = 0; c < channels; c++) { float a = data[i + c]; if (a < 0) a = -a; if (a > peak) peak = a; }
            float want = peak * gain > 0.86f ? 0.86f / peak : 1;
            gain += (want - gain) * (want < gain ? 0.35f : 0.00012f);
            for (int c = 0; c < channels; c++)
            {
                float x = data[i + c] * gain;
                data[i + c] = x > 0.98f ? 0.98f : x < -0.98f ? -0.98f : x;
            }
        }
    }
}
