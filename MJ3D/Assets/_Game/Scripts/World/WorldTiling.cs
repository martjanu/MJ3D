using UnityEngine;

namespace Ashvale.World
{
    /// <summary>
    /// Tiles a textured material in world metres on a primitive whose UVs span 0..1 per face
    /// (cubes/planes/quads): sets _BaseMap_ST per renderer from its bounds. Added by TownDresser.
    /// </summary>
    [ExecuteAlways, DisallowMultipleComponent]
    public class WorldTiling : MonoBehaviour
    {
        public float metersPerTile = 2f;
        [Tooltip("If set (x,y > 0), use this tile count instead of measuring the object (cylinders, cones).")]
        public Vector2 fixedTiles;
        static readonly int BaseMapST = Shader.PropertyToID("_BaseMap_ST");
        static readonly int BumpMapST = Shader.PropertyToID("_BumpMap_ST");
        static MaterialPropertyBlock block;

        void OnEnable() => Apply();
        void OnValidate() => Apply();

        public void Apply()
        {
            var r = GetComponent<Renderer>(); if (r == null || metersPerTile <= 0f) return;
            var s = transform.lossyScale; s = new Vector3(Mathf.Abs(s.x), Mathf.Abs(s.y), Mathf.Abs(s.z));
            var mf = GetComponent<MeshFilter>(); var mesh = mf != null ? mf.sharedMesh : null;
            if (mesh != null) { var b = mesh.bounds.size; s = new Vector3(s.x * b.x, s.y * b.y, s.z * b.z); }
            // the two largest extents are the visible face
            float a, b2;
            if (s.x <= s.y && s.x <= s.z) { a = s.z; b2 = s.y; }
            else if (s.y <= s.x && s.y <= s.z) { a = s.x; b2 = s.z; }
            else { a = s.x; b2 = s.y; }
            var st = fixedTiles.x > 0f && fixedTiles.y > 0f ? new Vector4(fixedTiles.x, fixedTiles.y, 0f, 0f)
                   : new Vector4(Mathf.Max(1f, Mathf.Round(a / metersPerTile)), Mathf.Max(1f, Mathf.Round(b2 / metersPerTile)), 0f, 0f);
            if (block == null) block = new MaterialPropertyBlock();
            r.GetPropertyBlock(block); block.SetVector(BaseMapST, st); block.SetVector(BumpMapST, st); r.SetPropertyBlock(block);
        }
    }
}
