using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

public abstract class Usable : MonoBehaviour
{
    public static readonly List<Usable> All = new List<Usable>();
    public abstract string Prompt(Survivor s);
    public abstract void Use(Survivor s);
    protected virtual void OnEnable() => All.Add(this);
    protected virtual void OnDisable() => All.Remove(this);
    public virtual Vector3 Point => transform.position + Vector3.up * 0.1f;

    public static Usable Looked(Survivor s)
    {
        Usable best = null;
        float score = 0.86f;
        foreach (var u in All)
        {
            Vector3 d = u.Point - s.Eye;
            float m = d.magnitude;
            if (m > 2.7f) continue;
            float k = Vector3.Dot(d / Mathf.Max(m, 0.01f), s.AimDir) + (m < 1.1f ? 0.1f : 0);
            if (k > score && u.Prompt(s) != null) { score = k; best = u; }
        }
        return best;
    }

    public static void Try(Survivor s)
    {
        var u = Looked(s);
        if (u != null) u.Use(s);
    }
}

public class SafeDoor : Usable
{
    public bool open;
    float angle;
    NavMeshObstacle block;
    Quaternion shut;

    void Start()
    {
        shut = transform.rotation;
        block = gameObject.AddComponent<NavMeshObstacle>();
        block.shape = NavMeshObstacleShape.Box;
        block.center = new Vector3(-0.65f, 1.1f, 0);
        block.size = new Vector3(1.3f, 2.2f, 0.3f);
        block.carving = true;
    }

    public override Vector3 Point => transform.TransformPoint(new Vector3(-0.8f, 1.1f, 0));
    public override string Prompt(Survivor s) => open ? "Kapıyı kapat" : "Kapıyı aç";

    public override void Use(Survivor s)
    {
        open = !open;
        Sfx.Play(open ? "door_open" : "door_close", Point, 0.95f, 45, 1, 2);
        Director.Noise(Point, 12, s);
        if (open) Game.LeaveSafeRoom();
    }

    void Update()
    {
        angle = Mathf.MoveTowards(angle, open ? 105 : 0, Time.deltaTime * 150);
        transform.rotation = shut * Quaternion.Euler(0, angle, 0);
        if (block != null) block.enabled = !open;
    }
}

public class Pickup : Usable
{
    public string kind;

    public override string Prompt(Survivor s)
    {
        switch (kind)
        {
            case "shotgun": return s.primary != null && s.primary.def == WeaponDef.Shotgun ? null : "Pompalıyı al";
            case "rifle": return s.primary != null && s.primary.def == WeaponDef.Rifle ? null : "Tüfeği al";
            case "ammo": return s.primary != null && s.primary.reserve < s.primary.def.reserve ? "Mermi doldur" : null;
            case "medkit": return s.medkit ? null : "İlk yardım çantasını al";
            default: return s.dynamite > 0 ? null : "Dinamiti al";
        }
    }

    public override void Use(Survivor s)
    {
        if (Prompt(s) == null) return;
        Sfx.Own(s, kind == "ammo" || kind == "medkit" ? "gear_up" : "pickup", 0.7f, 16);
        switch (kind)
        {
            case "shotgun": s.primary = new Weapon(WeaponDef.Shotgun); s.usePistol = false; s.Equip(); return;
            case "rifle": s.primary = new Weapon(WeaponDef.Rifle); s.usePistol = false; s.Equip(); return;
            case "ammo": s.primary.reserve = s.primary.def.reserve; return;
            case "medkit": s.medkit = true; break;
            default: s.dynamite++; break;
        }
        Destroy(gameObject);
    }

    void Update()
    {
        if (Game.State != GameState.Playing) return;
        foreach (var s in Survivor.All)
        {
            if (s.isPlayer || s.life != Life.Up || Vector3.Distance(s.Position, transform.position) > 3.4f) continue;
            if (kind == "dynamite" || Prompt(s) == null) continue;
            if ((kind == "shotgun" || kind == "rifle") && s.primary != null) continue;
            if (kind == "rifle" && s.id % 2 == 1) continue;
            if (kind == "shotgun" && s.id % 2 == 0) continue;
            if (kind == "ammo" && s.primary.reserve > s.primary.def.reserve / 2) continue;
            if (kind == "medkit" && Game.Player != null && !Game.Player.medkit && Vector3.Distance(Game.Player.Position, transform.position) < 12 && !Spare()) continue;
            Use(s);
            return;
        }
    }

    bool Spare()
    {
        foreach (var u in All)
            if (u != this && u is Pickup p && p.kind == "medkit" && Vector3.Distance(p.transform.position, transform.position) < 12) return true;
        return false;
    }
}

public class Generator : Usable
{
    public override Vector3 Point => transform.position + Vector3.up;
    public override string Prompt(Survivor s) => Game.ElevatorCalled ? null : "Jeneratörü çalıştır, asansörü çağır";

    public override void Use(Survivor s)
    {
        if (Game.ElevatorCalled) return;
        Game.CallElevator();
        Sfx.Loop("loop_generator", transform.position, 0.8f, 42, Bus.Effect);
    }
}
