using UnityEngine;

public static class Senses
{
    public static float Reach(float loud, bool wall, bool room) => loud * (wall ? 0.6f : 1) * (room ? 0.65f : 1);

    public static float Hear(float distance, float reach) => distance >= reach ? 0 : Mathf.Clamp01(1.25f * (1 - distance / reach));

    public static float Error(float distance, float clarity) => Mathf.Lerp(distance * 0.3f, 0.5f, clarity * clarity);

    public static float Sight(bool torch, bool crouch, float speed) => (torch ? 24 : 13) * (crouch ? 0.65f : 1) * (speed > 4.4f ? 1.2f : speed < 0.3f ? 0.85f : 1);

    public static bool Room(Vector3 p) => Physics.Raycast(p + Vector3.up * 0.5f, Vector3.up, 9, Layers.WorldMask, QueryTriggerInteraction.Ignore);

    public static void Noise(Vector3 at, float loud, Survivor by)
    {
        if (loud < 0.5f) return;
        bool room = loud > 6 && Room(at);
        foreach (var z in Zombie.All)
        {
            if (z.dead) continue;
            float d = Vector3.Distance(z.transform.position, at);
            if (d > loud) continue;
            bool wall = !Layers.Clear(at + Vector3.up * 1.4f, z.HeadPoint);
            float c = Hear(d, Reach(loud, wall, room));
            if (c > 0) z.Listen(at, d, c, by);
        }
    }
}
