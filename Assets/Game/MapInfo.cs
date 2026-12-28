using System;
using UnityEngine;

public class MapInfo : MonoBehaviour
{
    [Serializable]
    public class Batch
    {
        public Mesh mesh;
        public Material[] materials;
        public Matrix4x4[] places;
        public float distance = 80;
        public bool shadows;
    }

    public string title, region;
    public Vector3[] start, path;
    public Vector3 cage, outside;
    public Transform lift;
    public Light[] lamps;
    public string[] lampKinds;
    public Batch[] batches;
}
