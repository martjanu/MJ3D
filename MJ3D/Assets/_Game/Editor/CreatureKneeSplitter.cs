using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace Ashvale.EditorTools
{
    /// <summary>
    /// Gives the creatures knees (backlog job 51). On import of a model in <c>Art/Resources/Creatures</c>, each rigid
    /// <c>Leg_L*</c> / <c>Leg_R*</c> part is cut in two at the knee, about 45 % of the way from the hip to the foot:
    /// - the upper half stays the leg;
    /// - the lower half becomes a child called "Knee", with its pivot at the knee;
    /// - claws and other parts hanging below the knee move to the Knee.
    /// <c>CreatureVisual</c> bends the Knees as the legs step and fold them in a fall. The cut keeps the triangles that
    /// cross it on both halves, so no gap opens when the knee bends. Wings and ghost arms are left whole. The FBX files
    /// don't change; the split happens in the imported model, so every use gets it (enemies, cutscenes, the sheets).
    /// </summary>
    public class CreatureKneeSplitter : AssetPostprocessor
    {
        const string Folder = "Assets/_Game/Art/Resources/Creatures/";
        public const string KneeName = "Knee";
        /// <summary>Where the knee sits, as a share of the hip-to-foot length.</summary>
        const float KneeAt = 0.45f;
        static readonly HashSet<string> Skip = new HashSet<string> { "Bat", "Vulture", "GiantMoth", "GiantMosquito", "ChainedGhost" };

        public override uint GetVersion() => 1;

        void OnPostprocessModel(GameObject root)
        {
            if (!assetPath.StartsWith(Folder) || !assetPath.EndsWith(".fbx")) return;
            if (Skip.Contains(System.IO.Path.GetFileNameWithoutExtension(assetPath))) return;
            var legs = new List<Transform>();
            foreach (var t in root.GetComponentsInChildren<Transform>(true))
                if (IsLeg(t.name) && t.GetComponent<MeshFilter>() != null) legs.Add(t);
            foreach (var leg in legs) Split(leg);
        }

        static bool IsLeg(string n)
        {
            if (!(n.StartsWith("Leg_L") || n.StartsWith("Leg_R")) || n.Length < 6) return false;
            if (!char.IsDigit(n[5])) return false;
            for (int i = 6; i < n.Length; i++) if (n[i] != '.' && !char.IsDigit(n[i])) return false;   // Blender's "Leg_L0.002"
            return true;
        }

        void Split(Transform leg)
        {
            var mf = leg.GetComponent<MeshFilter>();
            var mr = leg.GetComponent<MeshRenderer>();
            var mesh = mf.sharedMesh;
            if (mesh == null || mr == null || mesh.vertexCount < 24) return;
            var v = mesh.vertices;
            // the leg runs from its pivot (the hip) to the vertex farthest from it (the foot)
            Vector3 foot = Vector3.zero; float far = 0f;
            foreach (var p in v) { float d = p.sqrMagnitude; if (d > far) { far = d; foot = p; } }
            float len = Mathf.Sqrt(far);
            if (len < 0.05f) return;
            var axis = foot / len;
            float cut = len * KneeAt;
            // the knee's pivot: the middle of the leg's cross-section at the cut
            Vector3 sum = Vector3.zero; int n = 0;
            foreach (var p in v) if (Mathf.Abs(Vector3.Dot(p, axis) - cut) < len * 0.06f) { sum += p; n++; }
            var knee = n > 0 ? sum / n : axis * cut;

            var nrm = mesh.normals; var tan = mesh.tangents; var uv = mesh.uv; var col = mesh.colors;
            var upper = new List<int>[mesh.subMeshCount];
            var lower = new List<int>[mesh.subMeshCount];
            bool anyLower = false;
            for (int s = 0; s < mesh.subMeshCount; s++)
            {
                upper[s] = new List<int>(); lower[s] = new List<int>();
                var tri = mesh.GetTriangles(s);
                for (int i = 0; i < tri.Length; i += 3)
                {
                    float a = Vector3.Dot(v[tri[i]], axis), b = Vector3.Dot(v[tri[i + 1]], axis), c = Vector3.Dot(v[tri[i + 2]], axis);
                    float lo = Mathf.Min(a, Mathf.Min(b, c)), hi = Mathf.Max(a, Mathf.Max(b, c));
                    // a triangle across the cut goes on both halves (the overlap hides the seam when the knee bends)
                    if (lo < cut + len * 0.02f) { upper[s].Add(tri[i]); upper[s].Add(tri[i + 1]); upper[s].Add(tri[i + 2]); }
                    if (hi > cut - len * 0.02f) { lower[s].Add(tri[i]); lower[s].Add(tri[i + 1]); lower[s].Add(tri[i + 2]); anyLower = true; }
                }
            }
            if (!anyLower) return;

            var low = Build(mesh.name + "_Knee", v, nrm, tan, uv, col, lower, -knee);
            var up = Build(mesh.name, v, nrm, tan, uv, col, upper, Vector3.zero);
            context.AddObjectToAsset(low.name, low);
            mesh.Clear();
            mesh.vertices = up.vertices; mesh.normals = up.normals;
            if (up.tangents.Length > 0) mesh.tangents = up.tangents;
            if (up.uv.Length > 0) mesh.uv = up.uv;
            if (up.colors.Length > 0) mesh.colors = up.colors;
            mesh.subMeshCount = up.subMeshCount;
            for (int s = 0; s < up.subMeshCount; s++) mesh.SetTriangles(up.GetTriangles(s), s);
            mesh.RecalculateBounds();
            Object.DestroyImmediate(up);

            var k = new GameObject(KneeName);
            k.transform.SetParent(leg, false);
            k.transform.localPosition = knee;
            k.AddComponent<MeshFilter>().sharedMesh = low;
            var kr = k.AddComponent<MeshRenderer>();
            kr.sharedMaterials = mr.sharedMaterials;
            kr.shadowCastingMode = mr.shadowCastingMode;
            // claws, hooves and the like below the knee go with the lower leg
            var hang = new List<Transform>();
            foreach (Transform c in leg) if (c != k.transform && Vector3.Dot(c.localPosition, axis) > cut) hang.Add(c);
            foreach (var c in hang) c.SetParent(k.transform, true);
        }

        /// <summary>A mesh of just the listed triangles, its vertices compacted and moved by <paramref name="shift"/>.</summary>
        static Mesh Build(string name, Vector3[] v, Vector3[] nrm, Vector4[] tan, Vector2[] uv, Color[] col, List<int>[] tris, Vector3 shift)
        {
            var map = new Dictionary<int, int>();
            var nv = new List<Vector3>(); var nn = new List<Vector3>(); var nt = new List<Vector4>(); var nu = new List<Vector2>(); var nc = new List<Color>();
            var outTris = new List<int>[tris.Length];
            for (int s = 0; s < tris.Length; s++)
            {
                outTris[s] = new List<int>(tris[s].Count);
                foreach (int i in tris[s])
                {
                    if (!map.TryGetValue(i, out int j))
                    {
                        j = nv.Count; map[i] = j;
                        nv.Add(v[i] + shift);
                        if (nrm.Length > 0) nn.Add(nrm[i]);
                        if (tan.Length > 0) nt.Add(tan[i]);
                        if (uv.Length > 0) nu.Add(uv[i]);
                        if (col.Length > 0) nc.Add(col[i]);
                    }
                    outTris[s].Add(j);
                }
            }
            var m = new Mesh { name = name };
            if (nv.Count > 65000) m.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
            m.SetVertices(nv);
            if (nn.Count > 0) m.SetNormals(nn);
            if (nt.Count > 0) m.SetTangents(nt);
            if (nu.Count > 0) m.SetUVs(0, nu);
            if (nc.Count > 0) m.SetColors(nc);
            m.subMeshCount = tris.Length;
            for (int s = 0; s < tris.Length; s++) m.SetTriangles(outTris[s], s);
            m.RecalculateBounds();
            return m;
        }
    }
}
