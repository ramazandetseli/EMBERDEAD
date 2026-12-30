using UnityEngine;

public class Pickup : Usable
{
    public string kind;
    public Weapon kept;
    public bool single;
    static readonly string[] Take = { "Arbaleti al", "Av tüfeğini al", "Çivi tabancasını al", "Alev püskürtücüyü al", "Kaya matkabını al" };

    public override string Prompt(Survivor s)
    {
        var d = WeaponDef.Named(kind);
        if (d != null) return s.blade != null && s.blade.def == d ? null : kind == "balta" ? "Yangın baltasını al" : kind == "katana" ? "Katanayı al" : "Palayı al";
        for (int i = 0; i < WeaponDef.Rare.Length; i++)
            if (WeaponDef.Rare[i].model == kind) return s.primary != null && s.primary.def == WeaponDef.Rare[i] ? null : Take[i];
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
        var d = WeaponDef.Named(kind);
        if (d != null)
        {
            s.blade = new Weapon(d);
            s.useBlade = true;
            s.Equip();
            return;
        }
        var g = WeaponDef.Long(kind);
        if (g != null && single) { Swap(s, g); return; }
        Sfx.Own(s, kind == "ammo" || kind == "medkit" ? "gear_up" : "pickup", 0.7f, 16);
        switch (kind)
        {
            case "shotgun": s.primary = new Weapon(WeaponDef.Shotgun); s.usePistol = s.useBlade = false; s.Equip(); return;
            case "rifle": s.primary = new Weapon(WeaponDef.Rifle); s.usePistol = s.useBlade = false; s.Equip(); return;
            case "ammo": s.primary.reserve = s.primary.def.reserve; return;
            case "medkit": s.medkit = true; break;
            default: s.dynamite++; break;
        }
        Destroy(gameObject);
    }

    void Swap(Survivor s, WeaponDef g)
    {
        var old = s.primary;
        if (old != null) { old.Cancel(s); Special.Hush(old); }
        s.primary = kept ?? new Weapon(g);
        s.usePistol = s.useBlade = false;
        s.Equip();
        Sfx.Own(s, "pickup", 0.7f, 16);
        Leave(old);
    }

    public void Taken(Weapon old)
    {
        if (single) Leave(old);
        else if (kind == "medkit" || kind == "dynamite") Destroy(gameObject);
    }

    void Leave(Weapon old)
    {
        if (old == null) { Destroy(gameObject); return; }
        kept = old;
        kind = old.def == WeaponDef.Shotgun ? "shotgun" : old.def == WeaponDef.Rifle ? "rifle" : old.def.model;
        foreach (Transform t in transform) Destroy(t.gameObject);
        var m = Bank.Make(old.def.model, transform);
        Layers.Set(m, Layers.Item);
        new Gun(m.transform);
    }

    void Update()
    {
        if (Game.State != GameState.Playing || single) return;
        foreach (var s in Survivor.All)
        {
            if (s.isPlayer || s.remote || s.life != Life.Up || Vector3.Distance(s.Position, transform.position) > 5) continue;
            if (kind == "dynamite" || WeaponDef.Named(kind) != null || Prompt(s) == null) continue;
            if ((kind == "shotgun" || kind == "rifle") && s.primary != null) continue;
            if (kind == "rifle" && s.id % 2 == 1) continue;
            if (kind == "shotgun" && s.id % 2 == 0) continue;
            if (kind == "ammo" && s.primary.reserve > s.primary.def.reserve / 2) continue;
            if (kind == "medkit" && Game.Player != null && !Game.Player.medkit && Vector3.Distance(Game.Player.Position, transform.position) < 12 && !Spare()) continue;
            var had = s.primary;
            Use(s);
            Net.Used(this, s, had);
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
