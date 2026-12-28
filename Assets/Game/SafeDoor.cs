using UnityEngine;
using UnityEngine.AI;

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
