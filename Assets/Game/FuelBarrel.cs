using System.Collections.Generic;
using UnityEngine;

public class FuelBarrel : MonoBehaviour
{
    public static readonly List<FuelBarrel> All = new List<FuelBarrel>();
    float hp = 45, fuse = -1;

    void OnEnable() => All.Add(this);
    void OnDisable() => All.Remove(this);

    public void Hurt(float d)
    {
        hp -= d;
        if (hp > 0 || fuse >= 0) return;
        fuse = 0.18f;
        Net.Boom(this);
    }

    void Update()
    {
        if (fuse < 0) return;
        fuse -= Time.deltaTime;
        if (fuse > 0) return;
        var at = transform.position + Vector3.up * 0.4f;
        gameObject.SetActive(false);
        Blast.Make(at, 6.5f, 300, null);
        Destroy(gameObject);
    }
}
