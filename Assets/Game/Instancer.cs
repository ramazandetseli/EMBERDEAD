using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

public class Instancer : MonoBehaviour
{
    class Cell
    {
        public Mesh mesh;
        public Material[] mats;
        public Matrix4x4[] m;
        public Bounds box;
        public float far;
        public bool shadows;
    }

    readonly List<Cell> cells = new List<Cell>();
    readonly Plane[] planes = new Plane[6];

    public void Build(MapInfo map)
    {
        const float size = 32;
        foreach (var b in map.batches)
        {
            var split = new Dictionary<Vector2Int, List<Matrix4x4>>();
            foreach (var m in b.places)
            {
                var k = new Vector2Int(Mathf.FloorToInt(m.m03 / size), Mathf.FloorToInt(m.m23 / size));
                if (!split.TryGetValue(k, out var l)) split[k] = l = new List<Matrix4x4>();
                l.Add(m);
            }
            foreach (var l in split.Values)
                for (int i = 0; i < l.Count; i += 500)
                {
                    var part = l.GetRange(i, Mathf.Min(500, l.Count - i)).ToArray();
                    var box = new Bounds(part[0].GetPosition(), Vector3.zero);
                    foreach (var m in part) box.Encapsulate(m.GetPosition());
                    box.Expand(b.mesh.bounds.size.magnitude * 2.2f);
                    cells.Add(new Cell { mesh = b.mesh, mats = b.materials, m = part, box = box, far = b.distance, shadows = b.shadows });
                }
        }
    }

    void LateUpdate()
    {
        var cam = PlayerView.Cam;
        if (cam == null) return;
        GeometryUtility.CalculateFrustumPlanes(cam, planes);
        Vector3 at = cam.transform.position;
        foreach (var c in cells)
        {
            float d = Mathf.Sqrt(c.box.SqrDistance(at));
            if (d > c.far) continue;
            bool sh = c.shadows && d < 30;
            if (!sh && !GeometryUtility.TestPlanesAABB(planes, c.box)) continue;
            for (int i = 0; i < c.mats.Length; i++)
            {
                var p = new RenderParams(c.mats[i]) { worldBounds = c.box, receiveShadows = true, shadowCastingMode = sh ? ShadowCastingMode.On : ShadowCastingMode.Off };
                Graphics.RenderMeshInstanced(p, c.mesh, i, c.m);
            }
        }
    }
}
