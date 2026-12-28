using UnityEngine;

public class Score : MonoBehaviour
{
    static Score I;
    public static float Hush;
    public static bool Tank;
    readonly AudioSource[] layer = new AudioSource[3];
    static readonly string[] Names = { "mus_low", "mus_horde", "mus_fiddle" };
    float heat, kill, quiet, calm = -1;
    int kills;
    bool fight;

    void Start()
    {
        I = this;
        Hush = 0;
        Tank = false;
        double at = AudioSettings.dspTime + 0.4;
        for (int i = 0; i < 3; i++)
        {
            var c = Bank.Set(Names[i]);
            if (c == null) continue;
            var a = layer[i] = gameObject.AddComponent<AudioSource>();
            a.clip = c[0];
            a.loop = true;
            a.playOnAwake = false;
            a.spatialBlend = 0;
            a.volume = 0;
            a.priority = 10;
            a.PlayScheduled(at);
        }
    }

    public static void Cue(string n, float vol, float delay = 0) => Sfx.Cue(n, vol, delay);

    void Update()
    {
        float dt = Time.deltaTime, near = 0;
        int sum = 0;
        for (int i = 0; i < 4; i++) sum += Game.Kills[i];
        if (sum != kills) { kill = 1; kills = sum; }
        kill = Mathf.MoveTowards(kill, 0, dt * 0.35f);
        Hush = Mathf.MoveTowards(Hush, 0, dt / 11);
        bool play = Game.State == GameState.Playing && PlayerView.Cam != null;
        if (play)
            foreach (var z in Zombie.All)
                if (!z.dead && z.awake) near += Mathf.Clamp01((28 - Vector3.Distance(z.transform.position, PlayerView.Cam.transform.position)) / 18);
        heat = Mathf.MoveTowards(heat, near, dt * (near > heat ? 2.4f : 0.9f));
        float[] want = { Mathf.Clamp01((heat - 2.5f) / 3) * 0.5f, Mathf.Clamp01((heat - 5) / 5) * 0.6f, Mathf.Clamp01((heat - 8) / 7) * (0.35f + 0.65f * kill) * 0.42f };
        for (int i = 0; i < 3; i++)
            if (layer[i] != null) layer[i].volume = Mathf.MoveTowards(layer[i].volume, (Tank ? 0 : want[i]) * Sfx.Levels[3], dt * 0.35f);
        if (!play) return;
        if (near > 4) { fight = true; quiet = 0; calm = -1; }
        else if (fight && near < 0.8f && (quiet += dt) > 4)
        {
            fight = false;
            Hush = 1;
            calm = Random.value < 0.6f ? Random.Range(6f, 10f) : -1;
            Bark.Any("go", 0.55f, 2.5f);
        }
        if (calm > 0 && (calm -= dt) <= 0) Cue("cue_calm", 0.5f);
    }
}
