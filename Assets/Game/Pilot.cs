#if UNITY_EDITOR
using System.IO;
using UnityEngine;

public class Pilot : MonoBehaviour
{
    float shot, t, snap;
    int n, frames, cuts, walls;
    BotBrain brain;
    float goal = 40;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Init()
    {
        if (!File.Exists("Test/basla")) return;
        File.Delete("Test/basla");
        Application.runInBackground = true;
        new GameObject("Pilot").AddComponent<Pilot>();
    }

    void Update()
    {
        t += Time.unscaledDeltaTime;
        frames++;
        if (walls < 3 && t > (walls == 0 ? 6.3f : walls == 1 ? 7.45f : 18.1f)) ScreenCapture.CaptureScreenshot("Test/duvar" + walls++ + ".png");
        if (Time.unscaledDeltaTime > 0.045f && t > 4) File.AppendAllText("Test/pilot.log", "  takılma " + (Time.unscaledDeltaTime * 1000).ToString("F0") + " ms @ " + t.ToString("F1") + "s kapı " + Game.LeftSafeRoom + " zombi " + Zombie.All.Count + "\n");
        if (t > 8 && t < 13.4f && Game.Player != null && (snap -= Time.unscaledDeltaTime) <= 0 && cuts < 18) { snap = 0.12f; ScreenCapture.CaptureScreenshot("Test/kesici" + cuts++ + ".png"); }
        shot -= Time.unscaledDeltaTime;
        if (shot <= 0 && t > 3)
        {
            shot = 6;
            ScreenCapture.CaptureScreenshot("Test/kare" + n++ + ".png");
            var p = Game.Player;
            File.AppendAllText("Test/pilot.log", t.ToString("F0") + "s fps " + (frames / 6f).ToString("F0") + " durum " + Game.State + " yer " + (p != null ? p.Position.ToString("F1") + " can " + p.Total.ToString("F0") : "-") + " zombi " + Zombie.All.Count + " asansör " + Game.ElevatorTime.ToString("F0") + " ses " + Sfx.Active() + " eksik " + string.Join(",", Sfx.Missing) + "\n");
            frames = 0;
        }
        if (t > 5 && Game.State == GameState.Menu) { Game.Begin(); brain = new BotBrain(Game.Player); }
    }

    public static bool Drive(Survivor s, ref Cmd c, float dt)
    {
        var p = FindAnyObjectByType<Pilot>();
        if (p == null || p.brain == null) return false;
        float far = Director.Length(Game.Map.path);
        if (!Game.LeftSafeRoom && p.t > 14) foreach (var u in Usable.All) if (u is SafeDoor) { u.Use(s); break; }
        if (p.t < 14) foreach (var u in Usable.All.ToArray()) if (u is Pickup k && (k.kind != "shotgun" && k.kind != "rifle" || s.primary == null) && u.Prompt(s) != null && Vector3.Distance(u.transform.position, s.Position) < 9) { u.Use(s); break; }
        float at = Director.Progress(s.Position) * far;
        if (p.t > 16) p.goal = Mathf.Max(p.goal, at + 8);
        Vector3 g = Director.Along(Game.Map.path, Mathf.Min(p.goal, far - 1));
        if (at > far - 26) foreach (var u in Usable.All) if (u is Generator && !Game.ElevatorCalled) { g = u.transform.position; if (Vector3.Distance(g, s.Position) < 4) { u.Use(s); break; } }
        if (Game.ElevatorCalled) g = Game.Map.cage + new Vector3(0, 0, Game.Boarding ? 0 : -5);
        p.brain.Drive(ref c, dt, p.t < 14 ? s.Position : g);
        Vector3? wall = p.t > 5.3f && p.t < 6.5f ? new Vector3(8.9f, 1.75f, 4.1f) : p.t >= 6.5f && p.t < 7.6f ? new Vector3(12, 1.65f, 1.25f) : p.t > 16.5f && p.t < 18.3f ? new Vector3(-8.7f, 1.95f, 8) : (Vector3?)null;
        if (wall != null)
        {
            var e = Quaternion.LookRotation(wall.Value - s.Eye).eulerAngles;
            c.yaw = e.y;
            c.pitch = Mathf.DeltaAngle(0, e.x);
            c.move = Vector2.zero;
            c.fire = c.aim = false;
        }
        if (p.t > 7.6f && p.t < 13.4f && s.blade != null)
        {
            c.slot = s.Slot == 4 ? 0 : 4;
            c.fire = p.t > 8 && p.t < 10.5f;
            c.aim = p.t >= 10.5f;
            c.pitch = 0;
        }
        else if (s.Slot == 4) c.slot = s.primary != null ? 1 : 2;
        return true;
    }
}
#endif
