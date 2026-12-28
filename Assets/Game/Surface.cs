using System.Collections.Generic;
using UnityEngine;

public static class Surface
{
    static readonly Dictionary<Mesh, int[]> ends = new Dictionary<Mesh, int[]>();

    public static string Kind(string material)
    {
        if (material.StartsWith("grass") || material.StartsWith("pine")) return "grass";
        if (material.StartsWith("leaves")) return "dirt";
        if (material.StartsWith("gravel") || material.StartsWith("coal")) return "gravel";
        if (material.StartsWith("asphalt")) return "asphalt";
        if (material.StartsWith("planks") || material.StartsWith("floorwood") || material.StartsWith("bark") || material.StartsWith("siding") || material.StartsWith("shingle")) return "wood";
        if (material.StartsWith("tiles")) return "tile";
        if (material.StartsWith("rust") || material.StartsWith("celik") || material.StartsWith("corrugated") || material.StartsWith("paintmetal") || material.StartsWith("hazard") || material.StartsWith("signs")) return "metal";
        if (material.StartsWith("canvas") || material.StartsWith("rubber")) return "carpet";
        if (material.StartsWith("glass") || material.StartsWith("lamp")) return "glass";
        return "concrete";
    }

    public static string Of(RaycastHit h)
    {
        var c = h.collider as MeshCollider;
        if (c == null || c.sharedMesh == null) return h.collider.name.StartsWith("deadtree") ? "wood" : "concrete";
        var r = c.GetComponent<MeshRenderer>();
        if (r == null) return "concrete";
        if (!ends.TryGetValue(c.sharedMesh, out var e))
        {
            e = new int[c.sharedMesh.subMeshCount];
            for (int i = 0; i < e.Length; i++) { var s = c.sharedMesh.GetSubMesh(i); e[i] = s.indexStart + s.indexCount; }
            ends[c.sharedMesh] = e;
        }
        int t = h.triangleIndex * 3, k = 0;
        while (k < e.Length - 1 && t >= e[k]) k++;
        var m = r.sharedMaterials;
        if (k >= m.Length || m[k] == null) return "concrete";
        string kind = Kind(m[k].name);
        return kind == "asphalt" && Bank.Puddle(h.textureCoord) > 0.74f ? "water" : kind;
    }

    public static string Under(Vector3 p)
    {
        if (Physics.Raycast(p + Vector3.up * 0.5f, Vector3.down, out var h, 1.6f, Layers.WorldMask, QueryTriggerInteraction.Ignore)) return Of(h);
        return "concrete";
    }

    public static string Step(string kind) => "step_" + (kind == "asphalt" ? "concrete" : kind == "glass" ? "tile" : kind);
    public static string Hit(string kind) => "hit_" + (kind == "asphalt" || kind == "water" ? "concrete" : kind);
}

public static class Steps
{
    public static float Loudness(float speed, bool crouch) => crouch ? 0.8f : speed < 1.6f ? 2.5f : speed < 3.8f ? 7 : 14;

    public static void Foot(Vector3 at, float speed, bool crouch, bool mine, float weight)
    {
        string kind = Surface.Under(at);
        float run = Mathf.InverseLerp(1, 4.8f, speed);
        float vol = (crouch ? 0.32f : Mathf.Lerp(0.52f, 1, run)) * (mine ? 0.56f : 0.75f) * Random.Range(0.72f, 1.08f);
        float range = crouch ? 7 : Mathf.Lerp(12, 34, run);
        float pitch = Mathf.Lerp(0.97f, 1.05f, run) / Mathf.Lerp(1, 1.45f, weight - 1);
        Say(Surface.Step(kind), at, vol, range, pitch, mine);
        if (kind == "asphalt") Say("step_gravel", at, vol * 0.28f, range * 0.7f, 1.12f, mine);
        if (kind == "dirt") Say("step_grass", at, vol * 0.45f, range * 0.7f, 0.95f, mine);
        if (!mine) return;
        if (Random.value < 0.3f + 0.4f * run) Sfx.Play2D("step_cloth", Random.Range(0.4f, 1) * Mathf.Lerp(0.07f, 0.26f, run));
        if (speed > 2.6f && Random.value < 0.35f) Sfx.Play2D("step_gear", Random.Range(0.4f, 1) * Mathf.Lerp(0.05f, 0.24f, run));
    }

    static void Say(string set, Vector3 at, float vol, float range, float pitch, bool mine)
    {
        if (mine) Sfx.Play2D(set, vol, pitch);
        else Sfx.Play(set, at, vol, range, pitch, 0);
    }
}
