using System.Collections;
using UnityEngine;

public class Sfx : MonoBehaviour
{
    static Sfx I;
    readonly AudioSource[] pool = new AudioSource[36];
    AudioSource flat, music, wind, tension, heart;
    int at;

    void Awake()
    {
        I = this;
        for (int i = 0; i < pool.Length; i++)
        {
            pool[i] = Make("s" + i);
            pool[i].spatialBlend = 1;
            pool[i].rolloffMode = AudioRolloffMode.Linear;
            pool[i].dopplerLevel = 0;
        }
        flat = Make("flat");
        music = Make("music");
        music.loop = true;
        wind = Make("wind");
        wind.loop = true;
        wind.clip = Bank.Clip("ambience");
        wind.volume = 0.5f;
        wind.Play();
        tension = Make("tension");
        heart = Make("heart");
        heart.clip = Bank.Clip("heart");
    }

    AudioSource Make(string n)
    {
        var a = new GameObject(n).AddComponent<AudioSource>();
        a.transform.SetParent(transform, false);
        a.playOnAwake = false;
        return a;
    }

    public static void Play(string n, Vector3 p, float vol = 1, float range = 35)
    {
        if (I == null) return;
        var c = Bank.Clip(n);
        if (c == null) return;
        AudioSource a = null;
        for (int i = 0; i < I.pool.Length; i++)
        {
            I.at = (I.at + 1) % I.pool.Length;
            if (!I.pool[I.at].isPlaying) { a = I.pool[I.at]; break; }
        }
        if (a == null) a = I.pool[I.at];
        a.loop = false;
        a.transform.position = p;
        a.clip = c;
        a.volume = vol;
        a.pitch = Random.Range(0.93f, 1.07f);
        a.minDistance = 1.5f;
        a.maxDistance = range;
        a.Play();
    }

    public static void Play2D(string n, float vol)
    {
        var c = Bank.Clip(n);
        if (I != null && c != null) I.flat.PlayOneShot(c, vol);
    }

    public static void Delayed(string n, Vector3 p, float t, float vol)
    {
        if (I != null) I.StartCoroutine(I.Later(n, p, t, vol));
    }

    IEnumerator Later(string n, Vector3 p, float t, float vol)
    {
        yield return new WaitForSeconds(t);
        Play(n, p, vol);
    }

    public static AudioSource Loop(string n, Vector3 p, float vol, float range)
    {
        var a = I.Make(n);
        a.transform.position = p;
        a.clip = Bank.Clip(n);
        a.loop = true;
        a.spatialBlend = 1;
        a.rolloffMode = AudioRolloffMode.Linear;
        a.maxDistance = range;
        a.volume = vol;
        a.Play();
        return a;
    }

    public static void Music(string n)
    {
        if (I == null) return;
        I.music.Stop();
        I.music.clip = n == null ? null : Bank.Clip(n);
        I.music.volume = 0.55f;
        if (I.music.clip != null) I.music.Play();
    }

    void Update()
    {
        if (Game.State != GameState.Playing || Game.Player == null) return;
        if (Game.Player.Alive && Game.Player.Total < 30 && !heart.isPlaying) heart.Play();
        if (!Director.Danger && Game.LeftSafeRoom && !tension.isPlaying && Random.value < Time.deltaTime / 38) tension.PlayOneShot(Bank.Clip("tension"), 0.35f);
    }
}
