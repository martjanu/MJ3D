using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Ashvale.EditorTools
{
    /// <summary>
    /// Dresses the graybox Town scene with Kenney kit models (CC0): trees, lamps, scatter, building
    /// facades (wall tiles with windows/doors), chimneys, square props. Idempotent: run again after
    /// rebuilding the graybox. Menu: Ashvale / Dress Town.
    /// </summary>
    public static class TownDresser
    {
        const string Nature = "Assets/_Game/Art/Kenney/Nature/";
        const string Town = "Assets/_Game/Art/Kenney/FantasyTown/";
        const float Tile = 2f;   // kit tiles are 1 m; the town uses 2 m storeys
        static readonly string[] Trees = { "tree_default", "tree_oak", "tree_detailed", "tree_fat", "tree_simple", "tree_pineRoundA", "tree_pineRoundC", "tree_pineTallB", "tree_default_dark", "tree_oak_dark" };
        static readonly string[] Bushes = { "plant_bush", "plant_bushDetailed", "plant_bushLarge", "plant_bushSmall", "grass_large", "grass_leafsLarge", "mushroom_redGroup", "mushroom_tanGroup", "flower_purpleA", "flower_redA", "flower_yellowA" };
        static readonly string[] Rocks = { "rock_largeA", "rock_largeB", "rock_smallA", "rock_smallC", "rock_tallB", "stone_largeA", "stone_smallB" };

        [MenuItem("Ashvale/Dress Town")]
        public static void Dress()
        {
            var scene = BuilderUtil.OpenScene("Assets/_Game/Scenes/Chapter1 Ashvale/Town.unity");
            var rng = new System.Random(31);
            int trees = 0, lamps = 0, scatter = 0;
            var treePositions = new List<Vector3>();
            foreach (var tr in Object.FindObjectsByType<Transform>(FindObjectsSortMode.None))
            {
                if (tr == null) continue;
                if (tr.name == "Tree" && (tr.Find("Canopy") != null || tr.Find("Model") != null))
                {
                    DressTree(tr, rng); trees++;
                    treePositions.Add(tr.position);
                }
                else if (tr.name == "Lamp" && (tr.Find("Post") != null || tr.Find("Model") != null)) { DressLamp(tr); lamps++; }
            }
            var scatterRoot = GameObject.Find("Scatter");
            if (scatterRoot != null) Object.DestroyImmediate(scatterRoot);
            scatterRoot = new GameObject("Scatter");
            foreach (var p in treePositions)
            {
                int n = rng.Next(0, 3);
                for (int i = 0; i < n; i++)
                {
                    float a = (float)rng.NextDouble() * Mathf.PI * 2f, d = 1.6f + (float)rng.NextDouble() * 1.4f;
                    var pos = p + new Vector3(Mathf.Cos(a) * d, 0f, Mathf.Sin(a) * d);
                    bool rock = rng.NextDouble() < 0.25;
                    var name = rock ? Rocks[rng.Next(Rocks.Length)] : Bushes[rng.Next(Bushes.Length)];
                    var go = Place(Nature + name + ".fbx", scatterRoot.transform, pos, (float)rng.NextDouble() * 360f, rock ? 0.9f : 0.8f, rock);
                    if (go != null) scatter++;
                }
            }
            int facades = DressBuildings(rng);
            DressSquare();
            TownKitDresser.DressTown();   // the Blender building kit over the shells (replaces the facades above)
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            Debug.Log("[TownDresser] trees " + trees + ", lamps " + lamps + ", scatter " + scatter + ", facades " + facades);
        }

        // ---------------- trees & lamps ----------------

        static void DressTree(Transform tree, System.Random rng)
        {
            var canopy = tree.Find("Canopy");
            float s = canopy != null ? canopy.localScale.x / 3.4f : (tree.GetComponent<CapsuleCollider>() != null ? tree.GetComponent<CapsuleCollider>().radius / 0.35f : 1f);
            foreach (Transform c in new List<Transform>(tree.GetComponentsInChildren<Transform>()))
                if (c != null && c != tree && (c.name == "Canopy" || c.name == "Trunk" || c.name == "Model")) Object.DestroyImmediate(c.gameObject);
            var name = Trees[rng.Next(Trees.Length)];
            var go = Place(Nature + name + ".fbx", tree, tree.position, (float)rng.NextDouble() * 360f, 6.5f * s, false);
            if (go == null) return;
            go.name = "Model";
            var col = tree.GetComponent<CapsuleCollider>();
            if (col == null) col = tree.gameObject.AddComponent<CapsuleCollider>();
            col.center = new Vector3(0f, 1.5f, 0f); col.radius = 0.35f * s; col.height = 3f;
            tree.gameObject.layer = LayerMask.NameToLayer("Wall");
            tree.gameObject.isStatic = true;
        }

        static void DressLamp(Transform lamp)
        {
            foreach (var n in new[] { "Post", "Lantern", "Model" }) { var c = lamp.Find(n); if (c != null) Object.DestroyImmediate(c.gameObject); }
            var go = Place(Town + "lantern.fbx", lamp, lamp.position, 0f, 3.2f, false);
            if (go != null) go.name = "Model";
            var light = lamp.Find("Light");
            if (light != null) light.localPosition = new Vector3(0f, 2.9f, 0f);
        }

        // ---------------- buildings ----------------

        /// <summary>Overlay kit wall tiles (windows, doors) on every graybox building face, add chimneys and door overhangs.</summary>
        static int DressBuildings(System.Random rng)
        {
            int count = 0;
            foreach (var bi in Object.FindObjectsByType<Ashvale.World.BuildingInterior>(FindObjectsSortMode.None))
            {
                DressShell(bi, rng);
                count++;
            }
            foreach (var tr in Object.FindObjectsByType<Transform>(FindObjectsSortMode.None))
            {
                if (tr == null || tr.name != "Walls" || tr.parent == null || tr.parent.GetComponent<Ashvale.World.BuildingInterior>() != null) continue;
                var b = tr.parent;
                var old = b.Find("Facade"); if (old != null) Object.DestroyImmediate(old.gameObject);
                var facade = new GameObject("Facade").transform; facade.SetParent(b, false);
                bool wood = b.name.Contains("Barn") || b.name == "House 3" || b.name == "House 4";
                var size = tr.localScale;
                var door = b.Find("Door");
                Vector3 doorDir = Vector3.back;
                if (door != null) { var dp = door.localPosition; dp.y = 0f; doorDir = dp.normalized; }
                foreach (var n in new[] { Vector3.forward, Vector3.back, Vector3.left, Vector3.right })
                {
                    bool alongX = Mathf.Abs(n.z) > 0.5f;
                    float half = alongX ? size.z / 2f : size.x / 2f;
                    float len = alongX ? size.x : size.z;
                    var centre = tr.localPosition + n * half; centre.y = 0f;
                    bool isDoor = Vector3.Dot(n, doorDir) > 0.9f;
                    TileFace(facade, centre, n, len, size.y, wood, rng, isDoor);
                }
                if (door != null && door.TryGetComponent(out Renderer dr)) dr.enabled = false;
                Chimney(facade, b.Find("Roof"));
                count++;
            }
            return count;
        }

        /// <summary>Kit wall tiles (windows, the door), a chimney, for one walk-in building. Idempotent.</summary>
        internal static void DressShell(Ashvale.World.BuildingInterior bi, System.Random rng)
        {
            var old = bi.transform.Find("Facade"); if (old != null) Object.DestroyImmediate(old.gameObject);
            var facade = new GameObject("Facade").transform; facade.SetParent(bi.transform, false);
            bool wood = bi.name == "Inn" || bi.name == "Blacksmith";
            var tiles = new List<Renderer>(); var normals = new List<Vector3>();
            var keptWalls = new List<Renderer>(); var keptNormals = new List<Vector3>();
            for (int i = 0; i < bi.walls.Length; i++)
            {
                var w = bi.walls[i];
                if (w == null) continue;
                if (w.transform.parent == facade) continue;   // tiles from an earlier run (already destroyed)
                keptWalls.Add(w); keptNormals.Add(bi.wallNormals[i]);
                var centre = w.transform.localPosition; centre.y = 0f;
                var size = w.transform.localScale;
                var n = bi.wallNormals[i];
                bool alongX = Mathf.Abs(n.z) > 0.5f;     // wall runs along x when its normal is +-z
                float len = alongX ? size.x : size.z;
                float thick = alongX ? size.z : size.x;
                var outer = centre + n * (thick / 2f);
                if (w.name == "Lintel")
                {
                    // the door column: plain tiles above the opening only (storey 2 and up), full building height
                    float full = 0f; foreach (var ww in bi.walls) if (ww != null && ww.name != "Lintel" && ww.transform.parent != facade) full = Mathf.Max(full, ww.transform.localScale.y);
                    foreach (var r in TileFace(facade, outer, n, Tile, full, wood, rng, false, 1))
                    { tiles.Add(r); normals.Add(n); }
                    continue;
                }
                foreach (var r in TileFace(facade, outer, n, len, size.y, wood, rng, false))
                { tiles.Add(r); normals.Add(n); }
            }
            keptWalls.AddRange(tiles); keptNormals.AddRange(normals);
            bi.walls = keptWalls.ToArray(); bi.wallNormals = keptNormals.ToArray();
            var roofList = new List<Renderer>();
            foreach (var r in bi.roof) if (r != null && r.transform.parent != facade) roofList.Add(r);
            roofList.AddRange(Chimney(facade, bi.transform.Find("Roof")));
            bi.roof = roofList.ToArray();
            EditorUtility.SetDirty(bi);
        }

        static List<Renderer> TileFace(Transform facade, Vector3 faceCentreLocal, Vector3 n, float length, float height, bool wood, System.Random rng, bool doorFace, int firstRow = 0)
        {
            var result = new List<Renderer>();
            var tangent = Vector3.Cross(Vector3.up, n).normalized;
            int cols = Mathf.Max(1, Mathf.RoundToInt(length / Tile));
            int rows = Mathf.Max(1, Mathf.FloorToInt(height / Tile + 0.01f));
            float start = -(cols - 1) * Tile / 2f;
            int doorCol = doorFace ? cols / 2 : -1;
            var rot = Quaternion.LookRotation(Vector3.Cross(-n, Vector3.up), Vector3.up);   // tile wall face (local -x) -> outward normal
            for (int c = 0; c < cols; c++)
                for (int r = firstRow; r < rows; r++)
                {
                    string piece;
                    bool win = r > 0 ? rng.NextDouble() < 0.5 : rng.NextDouble() < 0.3;
                    if (c == doorCol && r == 0) piece = wood ? "wall-wood-door" : "wall-door";
                    else if (win) piece = wood ? (rng.NextDouble() < 0.5 ? "wall-wood-window-shutters" : "wall-wood-window-glass") : (rng.NextDouble() < 0.5 ? "wall-window-shutters" : "wall-window-glass");
                    else piece = wood ? (rng.NextDouble() < 0.25 ? "wall-wood-detail-cross" : "wall-wood") : (rng.NextDouble() < 0.2 ? "wall-detail-horizontal" : "wall");
                    var src = AssetDatabase.LoadAssetAtPath<GameObject>(Town + piece + ".fbx");
                    if (src == null) continue;
                    var go = (GameObject)PrefabUtility.InstantiatePrefab(src, facade);
                    go.name = piece;
                    go.transform.localRotation = rot;
                    go.transform.localScale = Vector3.one * Tile;
                    go.transform.localPosition = faceCentreLocal + tangent * (start + c * Tile) + Vector3.up * (r * Tile) - n * (0.45f * Tile - 0.03f);
                    go.isStatic = true;
                    foreach (var rr in go.GetComponentsInChildren<Renderer>()) { rr.gameObject.isStatic = true; result.Add(rr); }
                    if (c == doorCol && r == 0)
                    {
                        var oh = AssetDatabase.LoadAssetAtPath<GameObject>(Town + "overhang.fbx");
                        if (oh != null)
                        {
                            var o = (GameObject)PrefabUtility.InstantiatePrefab(oh, facade);
                            o.transform.localRotation = rot; o.transform.localScale = Vector3.one * Tile;
                            o.transform.localPosition = go.transform.localPosition + Vector3.up * (Tile * 0.35f);
                            o.isStatic = true;
                        }
                    }
                }
            return result;
        }

        static List<Renderer> Chimney(Transform facade, Transform roof)
        {
            var list = new List<Renderer>();
            if (roof == null) return list;
            var src = AssetDatabase.LoadAssetAtPath<GameObject>(Town + "chimney.fbx");
            if (src == null) return list;
            var go = (GameObject)PrefabUtility.InstantiatePrefab(src, facade);
            go.name = "Chimney";
            go.transform.localScale = Vector3.one * Tile;
            var r = roof.Find("Roof");
            float ridgeY = roof.localPosition.y + (r != null ? r.localScale.x * 0.5f * 0.5f : 1f);
            go.transform.localPosition = new Vector3(roof.localPosition.x + 1.5f, ridgeY - 0.6f, roof.localPosition.z + 1.0f);
            go.transform.localRotation = Quaternion.identity;
            go.isStatic = true;
            foreach (var rr in go.GetComponentsInChildren<Renderer>()) list.Add(rr);
            return list;
        }

        /// <summary>Market square: stalls, a cart, fences by the field, a watermill by the stream side.</summary>
        static void DressSquare()
        {
            var old = GameObject.Find("Square Props"); if (old != null) Object.DestroyImmediate(old);
            var root = new GameObject("Square Props").transform;
            Place(Town + "stall-red.fbx", root, new Vector3(-8f, 0f, -6f), 20f, 2.6f, true);
            Place(Town + "stall-green.fbx", root, new Vector3(-10f, 0f, 2f), -70f, 2.6f, true);
            Place(Town + "cart.fbx", root, new Vector3(9f, 0f, -7f), 110f, 1.6f, true);
            for (int i = 0; i < 8; i++) Place(Nature + "fence_simple.fbx", root, new Vector3(-39f + i * 2f, 0f, -33.5f), 0f, 1.0f, false);
            DressWell();
        }

        /// <summary>The square's well: the graybox cylinder (and its water disc) stop drawing but keep their collider; the
        /// approved Blender well from the homestead (stone ring, plank roof, windlass, bucket) stands in their place.</summary>
        [MenuItem("Ashvale/Dress Town Well")]
        static void DressWellMenu()
        {
            var scene = BuilderUtil.OpenScene("Assets/_Game/Scenes/Chapter1 Ashvale/Town.unity");
            DressWell();
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
        }

        static void DressWell()
        {
            var well = GameObject.Find("Well");
            if (well == null) { Debug.LogWarning("[TownDresser] no Well on the square"); return; }
            var old = well.transform.parent != null ? well.transform.parent.Find("Well (model)") : null;
            if (old != null) Object.DestroyImmediate(old.gameObject);
            var model = Place("Assets/_Game/Art/Props/Homestead/Well.fbx", well.transform.parent, new Vector3(well.transform.position.x, 0f, well.transform.position.z), 0f, 3.0f, false);
            if (model == null) return;   // keep the graybox when the model is missing
            model.name = "Well (model)";
            foreach (var n in new[] { "Well", "Well Water" })
            {
                var t = well.transform.parent != null ? well.transform.parent.Find(n) : null;
                if (t != null && t.TryGetComponent(out Renderer r)) r.enabled = false;
            }
        }

        // ---------------- helpers ----------------

        /// <summary>Instantiate a kit model scaled to a target height (metres); optional collider on the Wall layer.</summary>
        public static GameObject Place(string assetPath, Transform parent, Vector3 worldPos, float yaw, float targetHeight, bool collider)
        {
            var src = AssetDatabase.LoadAssetAtPath<GameObject>(assetPath);
            if (src == null) { Debug.LogWarning("[TownDresser] missing " + assetPath); return null; }
            var go = (GameObject)PrefabUtility.InstantiatePrefab(src, parent);
            go.transform.position = worldPos;
            go.transform.rotation = Quaternion.Euler(0f, yaw, 0f);
            go.transform.localScale = Vector3.one;
            var b = Bounds(go);
            float h = Mathf.Max(0.01f, b.size.y);
            float k = targetHeight / h;
            go.transform.localScale = Vector3.one * k;
            go.isStatic = true;
            foreach (var r in go.GetComponentsInChildren<Renderer>()) r.gameObject.isStatic = true;
            if (collider)
            {
                b = Bounds(go);
                var c = go.AddComponent<BoxCollider>();
                c.center = go.transform.InverseTransformPoint(b.center);
                c.size = new Vector3(b.size.x / k, b.size.y / k, b.size.z / k);
                go.layer = LayerMask.NameToLayer("Wall");
            }
            return go;
        }

        static Bounds Bounds(GameObject go)
        {
            var rs = go.GetComponentsInChildren<Renderer>();
            if (rs.Length == 0) return new Bounds(go.transform.position, Vector3.one);
            var b = rs[0].bounds;
            foreach (var r in rs) b.Encapsulate(r.bounds);
            return b;
        }
    }
}
