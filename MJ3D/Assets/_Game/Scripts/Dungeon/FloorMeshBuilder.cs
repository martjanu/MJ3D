using System.Collections.Generic;
using Ashvale.Core;
using UnityEngine;
using UnityEngine.Rendering;

namespace Ashvale.Dungeon
{
    /// <summary>
    /// Turns a <see cref="FloorLayout"/> grid into graybox geometry: one ground mesh and one wall mesh per
    /// 16x16-cell chunk (few draw calls, MeshColliders on the Ground / Wall layers). Only wall faces that
    /// border open cells are emitted. A free modular cave kit can replace this later.
    /// </summary>
    public static class FloorMeshBuilder
    {
        const int Chunk = 8;   // smaller wall chunks so the see-through fade hides less of the cave

        public static void Build(FloorLayout L, DungeonConfig cfg, Transform parent) => Build(L, cfg, parent, cfg.wallHeight);

        public static void Build(FloorLayout L, DungeonConfig cfg, Transform parent, float wallHeight)
        {
            for (int cy = 0; cy < L.height; cy += Chunk)
                for (int cx = 0; cx < L.width; cx += Chunk)
                {
                    var ground = BuildGround(L, cx, cy);
                    if (ground != null) Spawn("Ground " + cx + "," + cy, ground, cfg.groundMaterial, Layers.Ground, parent, false);
                    var walls = BuildWalls(L, wallHeight, cx, cy);
                    if (walls != null) Spawn("Walls " + cx + "," + cy, walls, cfg.wallMaterial, Layers.Wall, parent, true);
                }
        }

        static void Spawn(string name, Mesh mesh, Material mat, int layer, Transform parent, bool shadows)
        {
            var go = new GameObject(name);
            go.layer = layer;
            go.transform.SetParent(parent, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var r = go.AddComponent<MeshRenderer>();
            r.sharedMaterial = mat;
            r.shadowCastingMode = shadows ? ShadowCastingMode.On : ShadowCastingMode.Off;
            go.AddComponent<MeshCollider>().sharedMesh = mesh;
            go.isStatic = true;
            Core.RuntimeAssetOwner.Own(go, mesh);   // freed with the chunk when the floor is cleared
        }

        static Mesh BuildGround(FloorLayout L, int cx, int cy)
        {
            var v = new List<Vector3>(); var t = new List<int>(); var uv = new List<Vector2>();
            float s = L.cellSize;
            for (int y = cy; y < Mathf.Min(cy + Chunk, L.height); y++)
                for (int x = cx; x < Mathf.Min(cx + Chunk, L.width); x++)
                {
                    if (!L.IsOpen(x, y)) continue;   // a stairway niche has no ground: its model carries its own steps
                    Quad(v, t, uv, new Vector3(x * s, 0f, y * s), new Vector3(0f, 0f, s), new Vector3(s, 0f, 0f));
                }
            return Make("Ground", v, t, uv);
        }

        static Mesh BuildWalls(FloorLayout L, float h, int cx, int cy)
        {
            var v = new List<Vector3>(); var t = new List<int>(); var uv = new List<Vector2>();
            float s = L.cellSize;
            for (int y = cy; y < Mathf.Min(cy + Chunk, L.height); y++)
                for (int x = cx; x < Mathf.Min(cx + Chunk, L.width); x++)
                {
                    if (L.IsOpen(x, y) || !NearOpen(L, x, y)) continue;
                    float x0 = x * s, x1 = x0 + s, z0 = y * s, z1 = z0 + s;
                    // top
                    Quad(v, t, uv, new Vector3(x0, h, z0), new Vector3(0f, 0f, s), new Vector3(s, 0f, 0f));
                    // sides facing open cells (normals point into the open cell); a stairway's niche is open on its room side
                    var room = Landing(L, x, y);
                    if (L.IsOpen(x, y - 1) && room != new Vector2Int(x, y - 1)) Quad(v, t, uv, new Vector3(x0, 0f, z0), new Vector3(0f, h, 0f), new Vector3(s, 0f, 0f));
                    if (L.IsOpen(x, y + 1) && room != new Vector2Int(x, y + 1)) Quad(v, t, uv, new Vector3(x1, 0f, z1), new Vector3(0f, h, 0f), new Vector3(-s, 0f, 0f));
                    if (L.IsOpen(x - 1, y) && room != new Vector2Int(x - 1, y)) Quad(v, t, uv, new Vector3(x0, 0f, z1), new Vector3(0f, h, 0f), new Vector3(0f, 0f, -s));
                    if (L.IsOpen(x + 1, y) && room != new Vector2Int(x + 1, y)) Quad(v, t, uv, new Vector3(x1, 0f, z0), new Vector3(0f, h, 0f), new Vector3(0f, 0f, s));
                }
            return Make("Walls", v, t, uv);
        }

        /// <summary>The open cell a stairway niche at (x, y) opens onto; <see cref="FloorLayout.NoCell"/> for any other wall.</summary>
        static Vector2Int Landing(FloorLayout L, int x, int y)
            => L.upNiche.x == x && L.upNiche.y == y ? L.upLanding : L.downNiche.x == x && L.downNiche.y == y ? L.downLanding : FloorLayout.NoCell;

        static bool NearOpen(FloorLayout L, int x, int y)
        {
            for (int dy = -1; dy <= 1; dy++)
                for (int dx = -1; dx <= 1; dx++)
                    if (L.IsOpen(x + dx, y + dy)) return true;
            return false;
        }

        /// <summary>Quad from origin spanning a then b; winding gives a normal of a x b.</summary>
        static void Quad(List<Vector3> v, List<int> t, List<Vector2> uv, Vector3 o, Vector3 a, Vector3 b)
        {
            int i = v.Count;
            v.Add(o); v.Add(o + a); v.Add(o + a + b); v.Add(o + b);
            uv.Add(new Vector2(0, 0)); uv.Add(new Vector2(0, 1)); uv.Add(new Vector2(1, 1)); uv.Add(new Vector2(1, 0));
            t.Add(i); t.Add(i + 1); t.Add(i + 2);
            t.Add(i); t.Add(i + 2); t.Add(i + 3);
        }

        static Mesh Make(string name, List<Vector3> v, List<int> t, List<Vector2> uv)
        {
            if (v.Count == 0) return null;
            var m = new Mesh { name = name };
            if (v.Count > 65000) m.indexFormat = IndexFormat.UInt32;
            m.SetVertices(v);
            m.SetUVs(0, uv);
            m.SetTriangles(t, 0);
            m.RecalculateNormals();
            m.RecalculateBounds();
            return m;
        }
    }
}
