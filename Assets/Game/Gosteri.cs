#if UNITY_EDITOR
using System.Collections;
using System.IO;
using UnityEngine;

public class Gosteri : MonoBehaviour
{
    public static Gosteri On;
    Vector3 road, ahead;
    Zombie z;
    WeaponDef gun;
    bool aim, reload, hold;
    float pitch;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Init()
    {
        On = null;
        if (!File.Exists("Test/gosteri")) return;
        File.Delete("Test/gosteri");
        Application.runInBackground = true;
        new GameObject("Gosteri").AddComponent<Gosteri>();
    }

    IEnumerator Start()
    {
        yield return new WaitForSeconds(3);
        On = this;
        Game.Begin();
        yield return new WaitForSeconds(1);
        var path = Game.Map.path;
        road = Director.Along(path, 78);
        ahead = (Director.Along(path, 86) - road).normalized;
        var p = Game.Player;
        foreach (var s in Survivor.All) if (s != p) { s.enabled = false; s.body.enabled = false; s.transform.position = road + Vector3.up * 200; }
        p.body.enabled = false;
        p.transform.position = road + Vector3.up * 0.3f;
        p.body.enabled = true;
        p.cmd.yaw = Quaternion.LookRotation(ahead).eulerAngles.y;
        Game.Torch = 0.4f;
        yield return null;
        foreach (var q in Zombie.All.ToArray()) Destroy(q.gameObject);
        foreach (var d in new[] { WeaponDef.Pistol, WeaponDef.Rifle, WeaponDef.Shotgun })
        {
            Arm(d);
            yield return new WaitForSeconds(1.6f);
            yield return Snap("silah_" + d.model + "_bel", 1, 0);
            aim = true;
            yield return new WaitForSeconds(0.8f);
            yield return Snap("silah_" + d.model + "_nisan", 1, 0);
            aim = false;
            p.Active.ammo = d.perShell ? 5 : 1;
            yield return new WaitForSeconds(0.4f);
            reload = true;
            yield return null;
            yield return null;
            reload = false;
            yield return Snap("silah_" + d.model + "_doldur", 4, d.reload / 4.5f);
            yield return new WaitForSeconds(1.5f);
        }
        Arm(WeaponDef.Rifle);
        Vector3 side = Vector3.Cross(Vector3.up, ahead);
        yield return Put(Kind.Common, 2.6f);
        for (int i = 0; i < 5; i++) z.Hurt(7, z.AimPoint + side * Random.Range(-0.16f, 0.16f) - ahead * 0.3f + Vector3.down * Random.Range(0.1f, 0.5f), ahead, p, false);
        yield return Snap("yara", 4, 0.12f);
        yield return Cut("kol", B.upperarm_r, 60, 40, false, null);
        yield return Cut("bacak", B.calf_l, 90, 60, false, null);
        yield return Cut("kafa_mermi", B.head, 300, 300, true, null);
        yield return Cut("kafa_kilic", B.head, 300, 300, true, WeaponDef.Katana, 1.7f);
        yield return Cut("pompali", B.spine_03, 260, 260, false, null);
        yield return Put(Kind.Kanca, 7);
        hold = false;
        yield return Snap("kancaci", 14, 0.35f);
        z.Hurt(9999, z.AimPoint, ahead, p, false);
        yield return new WaitForSeconds(1);
        yield return Put(Kind.Katran, 6);
        hold = false;
        yield return Snap("katranci", 16, 0.35f);
        z.Hurt(9999, z.AimPoint, ahead, p, false);
        yield return new WaitForSeconds(5);
        yield return Put(Kind.Grizu, 7);
        hold = false;
        yield return Snap("grizu", 18, 0.25f);
        File.WriteAllText("Test/gosteri_bitti", "ok");
    }

    void Arm(WeaponDef d)
    {
        var p = Game.Player;
        if (d != WeaponDef.Pistol) p.primary = new Weapon(d);
        p.usePistol = d == WeaponDef.Pistol;
        p.useBlade = false;
        p.Equip();
    }

    IEnumerator Put(Kind k, float far)
    {
        foreach (var q in Zombie.All.ToArray()) Destroy(q.gameObject);
        var p = Game.Player;
        p.body.enabled = false;
        p.transform.position = road + Vector3.up * 0.3f;
        p.body.enabled = true;
        yield return null;
        z = Zombie.Spawn(k, road + ahead * far, Quaternion.LookRotation(-ahead).eulerAngles.y, false);
        z.mind = Mind.Alert;
        z.enabled = true;
        hold = true;
        yield return new WaitForSeconds(0.6f);
    }

    IEnumerator Cut(string name, B bone, float a, float b, bool head, WeaponDef edge, float far = 2.6f)
    {
        yield return Put(Kind.Common, far);
        var rig = z.Bones;
        Vector3 At() => rig.World(bone) - ahead * 0.2f;
        z.Hurt(a, At(), ahead, Game.Player, head, edge);
        yield return Snap(name + "_an", 5, 0.09f);
        if (!z.dead) z.Hurt(b, At(), ahead, Game.Player, head, edge);
        yield return Snap(name, 5, 0.3f);
        pitch = 28;
        yield return new WaitForSeconds(1.5f);
        yield return Snap(name + "_yer", 1, 0);
        pitch = 0;
    }

    IEnumerator Snap(string n, int count, float gap)
    {
        for (int i = 0; i < count; i++)
        {
            ScreenCapture.CaptureScreenshot("Test/g_" + n + i + ".png");
            if (gap > 0) yield return new WaitForSeconds(gap);
            else yield return null;
        }
    }

    public void Drive(ref Cmd c)
    {
        var p = Game.Player;
        p.hp = 100;
        c.move = Vector2.zero;
        c.fire = c.fireDown = c.shove = c.sprint = c.use = c.useDown = false;
        c.aim = aim;
        c.reload = reload;
        c.pitch = pitch;
        if (z == null) return;
        if (hold && !z.dead) { z.mind = Mind.Alert; z.spot = p.Position; }
        if (z.dead) return;
        var e = Quaternion.LookRotation(z.AimPoint - p.Eye).eulerAngles;
        c.yaw = e.y;
        if (!hold) z.Hunt(p, false);
    }
}
#endif
