using UnityEngine;
using UnityEngine.AI;

public class SafeDoor : Usable
{
    public bool open;
    float angle;
    NavMeshObstacle block;
    Quaternion shut;
    Collider[] leaf;

    void Start()
    {
        shut = transform.rotation;
        leaf = GetComponentsInChildren<Collider>();
        block = gameObject.AddComponent<NavMeshObstacle>();
        block.shape = NavMeshObstacleShape.Box;
        block.center = new Vector3(-0.65f, 1.1f, 0);
        block.size = new Vector3(1.3f, 2.2f, 0.3f);
        block.carving = true;
    }

    public override Vector3 Point => transform.TransformPoint(new Vector3(-0.8f, 1.1f, 0));
    public override string Prompt(Survivor s) => open ? "Kapıyı kapat" : "Kapıyı aç";

    bool Blocked()
    {
        Vector3 mid = transform.position + shut * new Vector3(-0.65f, 0, 0);
        foreach (var o in Survivor.All) if (o.Alive && new Vector2(o.Position.x - mid.x, o.Position.z - mid.z).magnitude < 0.85f) return true;
        return false;
    }

    public override void Use(Survivor s)
    {
        if (open && Blocked()) { Sfx.Play("door_close", Point, 0.4f, 20, 1.2f, 1); return; }
        open = !open;
        Sfx.Play(open ? "door_open" : "door_close", Point, 0.95f, 45, 1, 2);
        Director.Noise(Point, 12, s);
        if (open) { Game.LeaveSafeRoom(); Game.Armed(); }
    }

    void Update()
    {
        angle = Mathf.MoveTowards(angle, open ? 105 : 0, Time.deltaTime * 115);
        transform.rotation = shut * Quaternion.Euler(0, angle, 0);
        bool solid = !open && angle < 1;
        foreach (var c in leaf) if (c.enabled != solid) c.enabled = solid;
        if (block != null) block.enabled = !open;
    }
}
