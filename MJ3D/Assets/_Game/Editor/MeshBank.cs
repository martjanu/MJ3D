using System.Collections.Generic;
using System.IO;
using System.Runtime.InteropServices;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace Ashvale.EditorTools
{
    /// <summary>
    /// Generated meshes kept out of a scene file: each goes into a mesh-bank asset (<c>prefix-1.asset</c>,
    /// <c>prefix-2.asset</c> …), a new file started before one would pass <see cref="FileLimit"/>, so no file in the
    /// repository grows past GitHub's comfort (the user: new files under 10 MB). Each mesh is packed first
    /// (<see cref="Pack"/>): half-precision normals and tangents, no second UV set (nothing is lightmapped), 16-bit
    /// indices when they fit.
    /// </summary>
    public class MeshBank
    {
        /// <summary>The most a bank file may hold (text YAML: two characters a byte, plus a little per mesh).</summary>
        public const long FileLimit = 7_000_000;

        readonly string prefix;
        Mesh file;
        long bytes;
        int part, count;

        /// <summary>A bank writing <paramref name="prefix"/>-N.asset; the old files of that prefix are deleted.</summary>
        public MeshBank(string prefix)
        {
            this.prefix = prefix;
            Clear(prefix);
        }

        public int Count => count;
        public int Files => part;

        /// <summary>Delete every bank file of <paramref name="prefix"/> (and the old single-file bank, if any).</summary>
        public static void Clear(string prefix)
        {
            string dir = Path.GetDirectoryName(prefix).Replace('\\', '/'), stem = Path.GetFileName(prefix);
            if (!AssetDatabase.IsValidFolder(dir)) return;
            foreach (var guid in AssetDatabase.FindAssets(stem, new[] { dir }))
            {
                string p = AssetDatabase.GUIDToAssetPath(guid), name = Path.GetFileNameWithoutExtension(p);
                if (p.EndsWith(".asset") && (name == stem || (name.StartsWith(stem + "-") && int.TryParse(name.Substring(stem.Length + 1), out _))))
                    AssetDatabase.DeleteAsset(p);
            }
        }

        /// <summary>Pack <paramref name="m"/> and add it to the bank (the CityKit's <c>keepMesh</c>).</summary>
        public void Keep(Mesh m)
        {
            Pack(m);
            long size = Estimate(m);
            if (file == null || bytes + size > FileLimit)
            {
                part++;
                file = new Mesh { name = Path.GetFileName(prefix) + " " + part };
                AssetDatabase.CreateAsset(file, prefix + "-" + part + ".asset");
                bytes = 0;
            }
            m.name = "m" + count++;
            AssetDatabase.AddObjectToAsset(m, file);
            bytes += size;
        }

        /// <summary>Roughly what the mesh costs in a text asset.</summary>
        public static long Estimate(Mesh m)
        {
            long vb = 0;
            for (int s = 0; s < m.vertexBufferCount; s++) vb += (long)m.GetVertexBufferStride(s) * m.vertexCount;
            long ib = 0;
            for (int s = 0; s < m.subMeshCount; s++) ib += (long)m.GetIndexCount(s) * (m.indexFormat == IndexFormat.UInt16 ? 2 : 4);
            return (vb + ib) * 2 + 1500 + 120L * m.subMeshCount;
        }

        [StructLayout(LayoutKind.Sequential)]
        struct Vertex
        {
            public Vector3 pos;
            public ushort nx, ny, nz, nw, tx, ty, tz, tw;
            public Vector2 uv;
        }

        static readonly VertexAttributeDescriptor[] Layout =
        {
            new VertexAttributeDescriptor(VertexAttribute.Position, VertexAttributeFormat.Float32, 3),
            new VertexAttributeDescriptor(VertexAttribute.Normal, VertexAttributeFormat.Float16, 4),
            new VertexAttributeDescriptor(VertexAttribute.Tangent, VertexAttributeFormat.Float16, 4),
            new VertexAttributeDescriptor(VertexAttribute.TexCoord0, VertexAttributeFormat.Float32, 2),
        };

        /// <summary>Repack the mesh in place: same shape, same submeshes, a smaller vertex layout.</summary>
        public static void Pack(Mesh m)
        {
            int n = m.vertexCount;
            if (n == 0) return;
            var pos = m.vertices; var nor = m.normals; var tan = m.tangents; var uv = m.uv;
            int subs = m.subMeshCount;
            var idx = new List<int[]>(subs); var topo = new List<MeshTopology>(subs);
            for (int s = 0; s < subs; s++) { idx.Add(m.GetIndices(s)); topo.Add(m.GetTopology(s)); }
            var bounds = m.bounds;

            var data = new Vertex[n];
            for (int i = 0; i < n; i++)
            {
                Vector3 nv = nor.Length == n ? nor[i] : Vector3.up;
                Vector4 tv = tan.Length == n ? tan[i] : new Vector4(1f, 0f, 0f, 1f);
                data[i] = new Vertex
                {
                    pos = pos[i],
                    nx = Mathf.FloatToHalf(nv.x), ny = Mathf.FloatToHalf(nv.y), nz = Mathf.FloatToHalf(nv.z), nw = 0,
                    tx = Mathf.FloatToHalf(tv.x), ty = Mathf.FloatToHalf(tv.y), tz = Mathf.FloatToHalf(tv.z), tw = Mathf.FloatToHalf(tv.w),
                    uv = uv.Length == n ? uv[i] : Vector2.zero,
                };
            }
            m.Clear();
            m.SetVertexBufferParams(n, Layout);
            m.SetVertexBufferData(data, 0, 0, n);
            m.indexFormat = n <= 65535 ? IndexFormat.UInt16 : IndexFormat.UInt32;
            m.subMeshCount = subs;
            for (int s = 0; s < subs; s++) m.SetIndices(idx[s], topo[s], s, false);
            m.bounds = bounds;
        }
    }
}
