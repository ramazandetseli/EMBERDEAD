using UnityEngine;

public static class Layers
{
    public const int World = 0, Body = 8, Survivor = 9, Item = 10;
    public const int WorldMask = 1 << World;
    public const int Shoot = (1 << World) | (1 << Body);

    public static bool Clear(Vector3 a, Vector3 b) => !Physics.Linecast(a, b, WorldMask, QueryTriggerInteraction.Ignore);

    public static void Set(GameObject g, int layer)
    {
        foreach (var t in g.GetComponentsInChildren<Transform>(true)) t.gameObject.layer = layer;
    }
}

public class HitZone : MonoBehaviour
{
    public Zombie owner;
    public float mult = 1;
}
