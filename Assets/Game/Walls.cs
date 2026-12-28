using UnityEngine;

public class Walls : MonoBehaviour
{
    struct Note { public string pic; public Vector3 from, dir; public float wide, turn; }
    static Note N(string pic, float x, float y, float z, float dx, float dz, float wide, float turn = 0) => new Note { pic = pic, from = new Vector3(x, y, z), dir = new Vector3(dx, 0, dz), wide = wide, turn = turn };
    static readonly Note[] All =
    {
        N("asansor", 12, 1.75f, 4.1f, -1, 0, 2.9f, 1), N("notlar", 12, 1.65f, 4, 0, -1, 2.5f, -1), N("kayip", 13.5f, 1.65f, 7.35f, 1, 0, 0.4f, 3), N("yakit", 0, 1.95f, 8, -1, 0, 1.5f, -2),
        N("duman", 0, 1.9f, 30, 1, 0, 1.55f, 2), N("oku", 0, 1.75f, 73, -1, 0, 0.95f), N("kayip", -14, 1.6f, 37, 1, 0, 0.38f, -4), N("gunah", -24, 1.7f, 97, 0, -1, 2.7f), N("kayip", 0, 1.7f, 101, -1, 0, 0.36f, 2)
    };

    void Start()
    {
        var mat = Bank.Mat("fx_splat");
        if (mat == null) return;
        var quad = new Mesh { vertices = new[] { new Vector3(-0.5f, -0.5f, 0), new Vector3(0.5f, -0.5f, 0), new Vector3(0.5f, 0.5f, 0), new Vector3(-0.5f, 0.5f, 0) }, uv = new[] { Vector2.zero, Vector2.right, Vector2.one, Vector2.up }, triangles = new[] { 0, 2, 1, 0, 3, 2 } };
        quad.RecalculateNormals();
        quad.RecalculateTangents();
        foreach (var n in All)
        {
            var t = Resources.Load<Texture2D>("Duvar/" + n.pic);
            if (t == null || !Physics.Raycast(n.from, n.dir, out var h, 14, Layers.WorldMask, QueryTriggerInteraction.Ignore)) continue;
            var g = new GameObject("yazi " + n.pic);
            g.transform.SetParent(transform, false);
            g.transform.SetPositionAndRotation(h.point + h.normal * 0.012f, Quaternion.LookRotation(-h.normal) * Quaternion.Euler(0, 0, n.turn));
            g.transform.localScale = new Vector3(n.wide, n.wide * t.height / t.width, 1);
            g.AddComponent<MeshFilter>().sharedMesh = quad;
            var r = g.AddComponent<MeshRenderer>();
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            var m = r.material = new Material(mat);
            m.SetTexture("_BaseMap", t);
            m.SetTexture("_BumpMap", null);
            m.DisableKeyword("_NORMALMAP");
            m.SetColor("_BaseColor", Color.white);
            m.SetFloat("_Smoothness", 0.12f);
        }
    }
}
