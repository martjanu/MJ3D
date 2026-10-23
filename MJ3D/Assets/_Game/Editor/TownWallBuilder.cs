using System.Collections.Generic;
using Ashvale.World;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Ashvale.EditorTools
{
    /// <summary>
    /// Replaces the low graybox palisade with a tall stone curtain wall (towers, battlements, a gatehouse at
    /// the south gate) and surrounds the town with an endless-looking meadow, a road and woods that fade into
    /// fog. Idempotent. Menu: Ashvale/Build Town Wall. Run after Dress Town (it does not touch its objects).
    /// </summary>
    public static class TownWallBuilder
    {
        const string Nature = "Assets/_Game/Art/Kenney/Nature/";
        const string Mats = "Assets/_Game/Materials/Town/";
        // inner town rectangle (palisade line)
        const float X0 = -44f, X1 = 44f, Z0 = -42f, Z1 = 45f;
        const float WallH = 7f, WallT = 1.8f;
        const float GateX0 = 20.5f, GateX1 = 27.5f;   // south gate opening
        static readonly string[] Trees = { "tree_default", "tree_oak", "tree_detailed", "tree_fat", "tree_simple", "tree_pineRoundA", "tree_pineRoundC", "tree_pineTallB", "tree_default_dark", "tree_oak_dark", "tree_pineTallA", "tree_cone" };
        static readonly string[] Bushes = { "plant_bush", "plant_bushDetailed", "plant_bushLarge", "grass_large", "grass_leafsLarge", "flower_purpleA", "flower_redA", "flower_yellowA", "rock_largeA", "rock_smallA", "stone_largeA" };

        static Material stone, roof, grass, dirt;
        static int wallLayer;

        [MenuItem("Ashvale/Build Town Wall")]
        public static void Build()
        {
            var scene = EditorSceneManager.OpenScene("Assets/_Game/Scenes/Chapter1 Ashvale/Town.unity");
            stone = AssetDatabase.LoadAssetAtPath<Material>(Mats + "Stone Wall.mat");
            roof = AssetDatabase.LoadAssetAtPath<Material>(Mats + "Roof Slate.mat");
            grass = AssetDatabase.LoadAssetAtPath<Material>(Mats + "Grass.mat");
            dirt = AssetDatabase.LoadAssetAtPath<Material>(Mats + "Dirt.mat");
            wallLayer = LayerMask.NameToLayer("Wall");
            var town = GameObject.Find("Town");

            // old palisade + gate posts go
            var pal = GameObject.Find("Palisade"); if (pal != null) Object.DestroyImmediate(pal);
            var gate = GameObject.Find("South Gate");
            if (gate != null) foreach (var n in new[] { "Post L", "Post R", "Beam" }) { var c = gate.transform.Find(n); if (c != null) Object.DestroyImmediate(c.gameObject); }

            var old = GameObject.Find("Town Walls"); if (old != null) Object.DestroyImmediate(old);
            var walls = new GameObject("Town Walls").transform;
            if (town != null) walls.SetParent(town.transform, true);   // NavMeshSurface collects Town's children

            // curtain walls (south split around the gate)
            Wall(walls, new Vector3(X0, 0, Z1), new Vector3(X1, 0, Z1), Vector3.forward);
            Wall(walls, new Vector3(X0, 0, Z0), new Vector3(X0, 0, Z1), Vector3.left);
            Wall(walls, new Vector3(X1, 0, Z0), new Vector3(X1, 0, Z1), Vector3.right);
            Wall(walls, new Vector3(X0, 0, Z0), new Vector3(GateX0, 0, Z0), Vector3.back);
            Wall(walls, new Vector3(GateX1, 0, Z0), new Vector3(X1, 0, Z0), Vector3.back);
            // gatehouse: arch over the opening + two towers
            var gh = new GameObject("Gatehouse Arch").transform; gh.SetParent(walls, false); gh.gameObject.AddComponent<OcclusionGroup>();
            Box(gh, "Gate Arch", new Vector3((GateX0 + GateX1) / 2f, WallH - 1.2f, Z0), new Vector3(GateX1 - GateX0 + 0.2f, 2.4f, WallT + 0.4f), stone, true);
            Battlements(gh, new Vector3(GateX0, 0, Z0), new Vector3(GateX1, 0, Z0), Vector3.back, WallH + 1.2f);
            // towers
            var towers = new List<Vector3> {
                new Vector3(X0, 0, Z0), new Vector3(X1, 0, Z0), new Vector3(X0, 0, Z1), new Vector3(X1, 0, Z1),
                new Vector3(X0, 0, (Z0 + Z1) / 2f), new Vector3(X1, 0, (Z0 + Z1) / 2f), new Vector3(0f, 0, Z1), new Vector3(-12f, 0, Z0)
            };
            foreach (var t in towers) Tower(walls, t, 3.2f, 11f);
            Tower(walls, new Vector3(GateX0 - 1.6f, 0, Z0), 2.6f, 10f);
            Tower(walls, new Vector3(GateX1 + 1.6f, 0, Z0), 2.6f, 10f);

            // outskirts: meadow, road, woods (outside the Town root so the NavMesh ignores them)
            var oldOut = GameObject.Find("Outskirts"); if (oldOut != null) Object.DestroyImmediate(oldOut);
            var outs = new GameObject("Outskirts").transform;
            var meadow = GameObject.CreatePrimitive(PrimitiveType.Plane);
            meadow.name = "Meadow"; meadow.transform.SetParent(outs, false);
            meadow.transform.position = new Vector3(0f, -0.06f, 0f); meadow.transform.localScale = new Vector3(90f, 1f, 90f);   // 900 m
            Object.DestroyImmediate(meadow.GetComponent<Collider>());
            Finish(meadow, grass, 2.5f, false);
            var road = GameObject.CreatePrimitive(PrimitiveType.Plane);
            road.name = "Road South"; road.transform.SetParent(outs, false);
            road.transform.position = new Vector3((GateX0 + GateX1) / 2f, -0.04f, Z0 - 2f - 200f); road.transform.localScale = new Vector3(0.6f, 1f, 40f);
            Object.DestroyImmediate(road.GetComponent<Collider>());
            Finish(road, dirt, 2f, false);

            var rng = new System.Random(77);
            int trees = 0, bushes = 0;
            for (int i = 0; i < 2600 && trees < 520; i++)
            {
                var p = new Vector3((float)(rng.NextDouble() * 280 - 140), 0f, (float)(rng.NextDouble() * 280 - 140));
                float d = DistanceOutside(p);
                if (d < 5f || d > 105f) continue;
                if (Mathf.Abs(p.x - (GateX0 + GateX1) / 2f) < 7f && p.z < Z0) continue;      // keep the road clear
                // denser further out: a woods line with a clearing near the wall
                if (rng.NextDouble() > Mathf.Clamp01((d - 5f) / 25f) * 0.9f + 0.1f) continue;
                var go = Place(Nature + Trees[rng.Next(Trees.Length)] + ".fbx", outs, p, (float)rng.NextDouble() * 360f, 5f + (float)rng.NextDouble() * 5f);
                if (go != null) trees++;
            }
            for (int i = 0; i < 1500 && bushes < 260; i++)
            {
                var p = new Vector3((float)(rng.NextDouble() * 220 - 110), 0f, (float)(rng.NextDouble() * 220 - 110));
                float d = DistanceOutside(p);
                if (d < 2.5f || d > 80f) continue;
                if (Mathf.Abs(p.x - (GateX0 + GateX1) / 2f) < 4f && p.z < Z0) continue;
                var go = Place(Nature + Bushes[rng.Next(Bushes.Length)] + ".fbx", outs, p, (float)rng.NextDouble() * 360f, 0.5f + (float)rng.NextDouble() * 1.2f);
                if (go != null) bushes++;
            }

            // fog + sky settings saved with the scene (DayNightLighting keeps the colours in step with the clock)
            RenderSettings.fog = true; RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogStartDistance = 45f; RenderSettings.fogEndDistance = 140f;
            RenderSettings.fogColor = new Color(0.62f, 0.72f, 0.82f);

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            Debug.Log("Town wall built; outskirts: " + trees + " trees, " + bushes + " bushes.");
        }

        /// <summary>0 inside the town rectangle, otherwise the distance to it.</summary>
        static float DistanceOutside(Vector3 p)
        {
            float dx = Mathf.Max(X0 - p.x, 0f, p.x - X1), dz = Mathf.Max(Z0 - p.z, 0f, p.z - Z1);
            return Mathf.Sqrt(dx * dx + dz * dz);
        }

        static void Wall(Transform walls, Vector3 a, Vector3 b, Vector3 outward)
        {
            var parent = new GameObject("Wall Section").transform; parent.SetParent(walls, false);
            parent.gameObject.AddComponent<OcclusionGroup>();
            var mid = (a + b) / 2f; var len = (b - a).magnitude;
            bool alongX = Mathf.Abs(b.x - a.x) > Mathf.Abs(b.z - a.z);
            var size = alongX ? new Vector3(len, WallH, WallT) : new Vector3(WallT, WallH, len);
            Box(parent, "Wall", mid + Vector3.up * WallH / 2f, size, stone, true);
            // plinth (slightly wider base) and a walkway cap
            var plinth = alongX ? new Vector3(len, 1.2f, WallT + 0.6f) : new Vector3(WallT + 0.6f, 1.2f, len);
            Box(parent, "Plinth", mid + Vector3.up * 0.6f, plinth, stone, false);
            var cap = alongX ? new Vector3(len, 0.35f, WallT + 0.3f) : new Vector3(WallT + 0.3f, 0.35f, len);
            Box(parent, "Cap", mid + Vector3.up * (WallH + 0.17f), cap, stone, false);
            Battlements(parent, a, b, outward, WallH + 0.35f);
        }

        static void Battlements(Transform parent, Vector3 a, Vector3 b, Vector3 outward, float y)
        {
            var dir = (b - a); float len = dir.magnitude; dir /= len;
            int n = Mathf.FloorToInt(len / 2f);
            float start = (len - (n - 1) * 2f) / 2f;
            for (int i = 0; i < n; i++)
            {
                var p = a + dir * (start + i * 2f) + outward * (WallT / 2f - 0.3f) + Vector3.up * (y + 0.55f);
                var s = Mathf.Abs(dir.x) > 0.5f ? new Vector3(1.05f, 1.1f, 0.6f) : new Vector3(0.6f, 1.1f, 1.05f);
                Box(parent, "Merlon", p, s, stone, false);
            }
        }

        static void Tower(Transform parent, Vector3 basePos, float radius, float height)
        {
            var root = new GameObject("Tower").transform; root.SetParent(parent, false); root.position = basePos;
            root.gameObject.AddComponent<OcclusionGroup>();
            var body = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            body.name = "Body"; body.transform.SetParent(root, false);
            body.transform.localPosition = Vector3.up * height / 2f; body.transform.localScale = new Vector3(radius * 2f, height / 2f, radius * 2f);
            Finish(body, stone, 2f, true, new Vector2(Mathf.Round(radius * Mathf.PI / 2f), Mathf.Round(height / 2f)));
            // corbel ring + crenellations
            var ring = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            ring.name = "Corbel"; ring.transform.SetParent(root, false);
            ring.transform.localPosition = Vector3.up * (height + 0.25f); ring.transform.localScale = new Vector3(radius * 2f + 0.8f, 0.25f, radius * 2f + 0.8f);
            Object.DestroyImmediate(ring.GetComponent<Collider>());
            Finish(ring, stone, 2f, false, new Vector2(Mathf.Round(radius * Mathf.PI / 2f), 1f));
            int merlons = Mathf.RoundToInt(radius * 2.4f);
            for (int i = 0; i < merlons; i++)
            {
                float ang = i * Mathf.PI * 2f / merlons;
                var p = basePos + new Vector3(Mathf.Cos(ang), 0f, Mathf.Sin(ang)) * (radius + 0.15f) + Vector3.up * (height + 1.05f);
                var m = Box(root, "Merlon", p, new Vector3(0.6f, 1.1f, 1.0f), stone, false);
                m.transform.rotation = Quaternion.Euler(0f, -ang * Mathf.Rad2Deg, 0f);
            }
            // pointed slate roof
            var cone = new GameObject("Roof"); cone.transform.SetParent(root, false);
            cone.transform.localPosition = Vector3.up * (height + 0.5f);
            cone.AddComponent<MeshFilter>().sharedMesh = ConeMesh();
            var r = cone.AddComponent<MeshRenderer>(); r.sharedMaterial = roof;
            cone.transform.localScale = new Vector3(radius + 0.5f, radius * 1.7f, radius + 0.5f);
            cone.isStatic = true;
            cone.layer = wallLayer;
            var mc = cone.AddComponent<MeshCollider>(); mc.sharedMesh = cone.GetComponent<MeshFilter>().sharedMesh; mc.convex = true;
            var wt = cone.AddComponent<WorldTiling>(); wt.fixedTiles = new Vector2(Mathf.Round(radius * 2f), Mathf.Round(radius)); wt.Apply();
        }

        static GameObject Box(Transform parent, string name, Vector3 worldCentre, Vector3 size, Material m, bool collider)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name; go.transform.SetParent(parent, false);
            go.transform.position = worldCentre; go.transform.localScale = size;
            if (!collider) Object.DestroyImmediate(go.GetComponent<Collider>());
            Finish(go, m, 2f, collider);
            return go;
        }

        static void Finish(GameObject go, Material m, float metersPerTile, bool collider, Vector2 fixedTiles = default(Vector2))
        {
            go.GetComponent<Renderer>().sharedMaterial = m;
            go.isStatic = true;
            if (collider) go.layer = wallLayer;
            var wt = go.AddComponent<WorldTiling>(); wt.metersPerTile = metersPerTile; wt.fixedTiles = fixedTiles; wt.Apply();
        }

        static GameObject Place(string assetPath, Transform parent, Vector3 pos, float yaw, float height)
        {
            var src = AssetDatabase.LoadAssetAtPath<GameObject>(assetPath);
            if (src == null) return null;
            var go = (GameObject)PrefabUtility.InstantiatePrefab(src, parent);
            go.transform.position = pos; go.transform.rotation = Quaternion.Euler(0f, yaw, 0f); go.transform.localScale = Vector3.one;
            var rs = go.GetComponentsInChildren<Renderer>();
            if (rs.Length == 0) return go;
            var b = rs[0].bounds; foreach (var r in rs) b.Encapsulate(r.bounds);
            go.transform.localScale = Vector3.one * (height / Mathf.Max(0.01f, b.size.y));
            go.isStatic = true; foreach (var r in rs) { r.gameObject.isStatic = true; r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; }
            return go;
        }

        static Mesh cone;
        static Mesh ConeMesh()
        {
            const string path = "Assets/_Game/Art/Meshes/TowerCone.asset";
            if (cone == null) cone = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (cone != null) return cone;
            const int seg = 20;
            var v = new List<Vector3>(); var uv = new List<Vector2>(); var tri = new List<int>();
            for (int i = 0; i < seg; i++)
            {
                float a0 = i * Mathf.PI * 2f / seg, a1 = (i + 1) * Mathf.PI * 2f / seg;
                int k = v.Count;
                v.Add(new Vector3(Mathf.Cos(a0), 0f, Mathf.Sin(a0))); uv.Add(new Vector2((float)i / seg, 0f));
                v.Add(new Vector3(0f, 1f, 0f)); uv.Add(new Vector2((i + 0.5f) / seg, 1f));
                v.Add(new Vector3(Mathf.Cos(a1), 0f, Mathf.Sin(a1))); uv.Add(new Vector2((float)(i + 1) / seg, 0f));
                tri.Add(k); tri.Add(k + 1); tri.Add(k + 2);
            }
            cone = new Mesh { name = "TowerCone" };
            cone.SetVertices(v); cone.SetUVs(0, uv); cone.SetTriangles(tri, 0);
            cone.RecalculateNormals(); cone.RecalculateTangents(); cone.RecalculateBounds();
            System.IO.Directory.CreateDirectory("Assets/_Game/Art/Meshes");
            AssetDatabase.CreateAsset(cone, path);
            return cone;
        }
    }
}
