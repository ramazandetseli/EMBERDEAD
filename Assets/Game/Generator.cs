using UnityEngine;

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
