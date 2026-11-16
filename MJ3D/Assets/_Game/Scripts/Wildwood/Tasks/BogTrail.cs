using System.Collections.Generic;
using Ashvale.VFX;
using UnityEngine;

namespace Ashvale.Wildwood
{
    /// <summary>
    /// The safe way over the bog as a dotted line on the ground (the user, 2026-11-16: "not an arrow that keeps
    /// moving, but a dotted line or a trail on the ground: the arrow flickers in my eyes when it changes place all
    /// the time"). Short pale dashes from rag to rag along <see cref="WildwoodMap.SafePath"/>, laid on the ground as
    /// it lies, unlit so they show by night and in the rain. Shown once Ysbet has told him the way
    /// (<see cref="WildTasks.PathKnown"/>); made at run time by <see cref="FenTasks"/>, never saved in the scene.
    /// </summary>
    public class BogTrail : MonoBehaviour
    {
        /// <summary>A dash's length and width, the gap to the next, and how far it lies above the ground (m).</summary>
        public const float Dash = 0.9f, Width = 0.24f, Gap = 1.1f, Lift = 0.07f;
        static readonly Color Ink = new Color(1f, 0.86f, 0.5f, 0.85f);

        /// <summary>How many dashes a path of this length takes (plain rule, for the tests).</summary>
        public static int Dashes(float length) => Mathf.Max(0, Mathf.FloorToInt((length + Gap) / (Dash + Gap)));

        public static BogTrail Make(WildwoodRegion region)
        {
            if (region == null) return null;
            var go = new GameObject("Bog Trail");
            go.transform.SetParent(region.transform, false);
            go.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
            var t = go.AddComponent<BogTrail>();
            var mesh = new Mesh { name = "Bog Trail", hideFlags = HideFlags.HideAndDontSave };
            var verts = new List<Vector3>(); var tris = new List<int>(); var uvs = new List<Vector2>();
            var path = WildwoodMap.SafePath;
            for (int i = 0; i + 1 < path.Length; i++)
            {
                Vector2 a = path[i], b = path[i + 1]; float len = (b - a).magnitude; Vector2 dir = (b - a) / Mathf.Max(0.001f, len);
                Vector2 side = new Vector2(-dir.y, dir.x) * (Width * 0.5f);
                int n = Dashes(len);
                for (int k = 0; k < n; k++)
                {
                    Vector2 p0 = a + dir * (k * (Dash + Gap)), p1 = p0 + dir * Dash;
                    int v = verts.Count;
                    verts.Add(Lifted(region, p0 - side)); verts.Add(Lifted(region, p0 + side)); verts.Add(Lifted(region, p1 + side)); verts.Add(Lifted(region, p1 - side));
                    uvs.Add(new Vector2(0f, 0f)); uvs.Add(new Vector2(0f, 1f)); uvs.Add(new Vector2(1f, 1f)); uvs.Add(new Vector2(1f, 0f));
                    tris.Add(v); tris.Add(v + 1); tris.Add(v + 2); tris.Add(v); tris.Add(v + 2); tris.Add(v + 3);
                }
            }
            mesh.SetVertices(verts); mesh.SetUVs(0, uvs); mesh.SetTriangles(tris, 0); mesh.RecalculateBounds();
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = VfxAssets.Mat("vfx_plain", VfxBlend.Alpha, 1f);
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; mr.receiveShadows = false;
            var block = new MaterialPropertyBlock(); block.SetColor("_BaseColor", Ink); mr.SetPropertyBlock(block);
            t.mesh = mesh;
            return t;
        }

        static Vector3 Lifted(WildwoodRegion region, Vector2 local)
        {
            Vector3 w = WildwoodGround.At(region, local.x, local.y);
            w.y += Lift;
            return w;
        }

        Mesh mesh;
        void OnDestroy() { if (mesh != null) Destroy(mesh); }
    }
}
