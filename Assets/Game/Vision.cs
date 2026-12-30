using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

public class Vision : MonoBehaviour
{
    public static readonly List<Zombie> Ghosts = new List<Zombie>();
    public static float Trip;
    const float Full = 0.5f, Smoke = 1 / 900f;
    float rest = 90, calm, next, began = -99;
    int left;
    bool asked;

    void Awake()
    {
        Ghosts.Clear();
        Trip = 0;
    }

    void Update()
    {
        float dt = Time.deltaTime;
        var me = Game.Player;
#if UNITY_EDITOR
        if (Gosteri.On != null) return;
#endif
        if (dt <= 0 || me == null || Game.State != GameState.Playing) return;
        bool on = left > 0 || Ghosts.Count > 0;
        Trip = Mathf.MoveTowards(Trip, on ? 1 : 0, dt * (on ? 0.8f : 0.4f));
        if (!Game.LeftSafeRoom || Game.ElevatorCalled) { left = 0; return; }
        calm = Director.Danger ? 0 : calm + dt;
        rest -= dt;
        if (left > 0 && (next -= dt) <= 0)
        {
            next = Random.Range(0.25f, 0.7f);
            left--;
            Appear(me);
        }
        if (on && !asked && me.lastShot > began)
        {
            asked = true;
            Talk.Remark("ghost", 1.2f);
        }
        foreach (var s in Survivor.All)
        {
            if (s.life != Life.Up) continue;
            s.haze = Mathf.Min(1, s.haze + dt * Smoke * (0.7f + 0.2f * s.id));
            if (on || s.haze < Full || rest > 0 || calm < 8 || Talk.Busy) continue;
            s.haze = 0;
            rest = Random.Range(45f, 80f);
            if (s.isPlayer) Begin();
            else if (s.bot.Spook())
            {
                Talk.Say(s, "zombie");
                Talk.Remark("ghost", 2.6f, s);
            }
            return;
        }
    }

    public static void Swipe(Survivor s, float reach)
    {
        for (int i = Ghosts.Count - 1; i >= 0; i--)
        {
            Vector3 d = Ghosts[i].transform.position - s.Position;
            d.y = 0;
            if (d.magnitude < reach && Vector3.Angle(d, Quaternion.Euler(0, s.yaw, 0) * Vector3.forward) < 70) Ghosts[i].Vanish();
        }
    }

    void Begin()
    {
        left = Random.Range(6, 11);
        next = 0.6f;
        began = Time.time;
        asked = false;
        Sfx.Play2D("horde", 0.4f, 0.72f);
    }

    static void Appear(Survivor me)
    {
        for (int i = 0; i < 6; i++)
        {
            float a = me.yaw + Random.Range(-48f, 48f);
            Vector3 p = me.Position + Quaternion.Euler(0, a, 0) * Vector3.forward * Random.Range(13f, 24f);
            if (!NavMesh.SamplePosition(p, out var h, 3, NavMesh.AllAreas)) continue;
            Fx.Wisp(h.position + Vector3.up);
            Zombie.Spawn(Kind.Common, h.position, a + 180, true, true);
            return;
        }
    }
}
