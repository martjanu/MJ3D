using System.Collections.Generic;
using Ashvale.City;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;

namespace Ashvale.EditorTools
{
    /// <summary>
    /// Each chapter's own trees from the approved Blender sets (Blender/Trees.blend, built by Blender/tools/trees.py →
    /// Art/Resources/Trees/TR*_*.fbx, 2026-10-27). Every Kenney tree the builders placed (Homestead, Town and its
    /// outskirts, Sunwell's palms) and every code-built Vellmark tree keeps its object, its colliders and its place;
    /// it stops drawing and gets "Kit Tree" — the chapter's model at the same height, a species picked from where it
    /// stands — and an <see cref="OcclusionGroup"/> so the new model fades when it hides the hero. Saltreach (which had
    /// none) and Sunwell's dunes get new trees, planted only where the ground is not walkable but in sight of where
    /// the hero goes, so the NavMesh and every path stay as they were. Idempotent: menu "Ashvale/Swap Trees (per
    /// chapter)"; run it again after rebuilding any of these scenes.
    /// </summary>
    public static class TreeSwap
    {
        const string Dir = "Assets/_Game/Art/Resources/Trees/";
        const string KitName = "Kit Tree", PlantedName = "Planted Trees (kit)";

        static readonly (string scene, System.Func<int> run)[] Scenes =
        {
            ("Assets/_Game/Scenes/Chapter0 Homestead/Homestead.unity", Homestead),
            ("Assets/_Game/Scenes/Chapter1 Ashvale/Town.unity", Town),
            ("Assets/_Game/Scenes/Chapter2 Sunscar/Desert.unity", Desert),
            ("Assets/_Game/Scenes/Chapter3 Saltreach/Coast.unity", Coast),
            ("Assets/_Game/Scenes/Chapter5 Vellmark/Vellmark.unity", Vellmark),
        };

        [MenuItem("Ashvale/Swap Trees (per chapter)")]
        static void Menu()
        {
            if (EditorApplication.isPlaying) { Debug.LogWarning("Stop play mode first."); return; }
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            string back = UnityEngine.SceneManagement.SceneManager.GetActiveScene().path;
            SetUpMaterials();
            foreach (var (path, run) in Scenes)
            {
                var scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Single);
                int n = run();
                EditorSceneManager.MarkSceneDirty(scene);
                EditorSceneManager.SaveScene(scene);
                Debug.Log("[Trees] " + scene.name + ": " + n + " trees");
            }
            if (!string.IsNullOrEmpty(back)) EditorSceneManager.OpenScene(back, OpenSceneMode.Single);
        }

        // ================================================================== per chapter

        public static int Homestead() => SwapKenney(p => Vector3.Distance(Flat(p), Flat(Ashvale.Homestead.HomesteadMap.AppleTree)) < 1.5f ? "TR1_FieldMaple"
            : Pick(p, ("TR0_Spruce", 0.45f), ("TR0_ScotsPine", 0.30f), ("TR0_Birch", 0.25f)));

        public static int Town() => SwapKenney(p => Pick(p, ("TR1_Oak", 0.35f), ("TR1_Linden", 0.30f), ("TR1_FieldMaple", 0.35f)));

        public static int Desert()
        {
            int n = SwapKenney(p => Pick(p, ("TR2_DatePalm", 0.55f), ("TR2_DatePalmBent", 0.45f)));
            return n + PlantOnSand(p => "TR2_Acacia", 24, 14f);
        }

        public static int Coast() => Plant(p => p.y < 2.5f ? Pick(p, ("TR3_SaltSnag", 0.6f), ("TR3_Tamarisk", 0.4f))
            : Pick(p, ("TR3_WindPine", 0.55f), ("TR3_Tamarisk", 0.3f), ("TR3_SaltSnag", 0.15f)), 46, 8f, 9f, 5f);

        /// <summary>Vellmark's trees (CityKit.Tree: the object with the OcclusionFadeAlways mark): willows round the
        /// Lantern Gardens pond, clipped limes on Crown Hill, planes everywhere else.</summary>
        public static int Vellmark()
        {
            int n = 0;
            foreach (var mark in Object.FindObjectsByType<OcclusionFadeAlways>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                var t = mark.transform;
                if (t.name != "Tree") continue;
                var p2 = new Vector2(t.position.x, t.position.z);
                string sp = Vector2.Distance(p2, VellmarkMap.Pond) < VellmarkMap.PondRadius + 26f ? "TR5_Willow"
                    : VellmarkMap.DistrictAt(p2) == VellmarkMap.District.CrownHill ? "TR5_Lime" : "TR5_Plane";
                if (Replace(t, sp, 1.25f)) n++;
            }
            return n;
        }

        // ================================================================== swapping

        /// <summary>Every Kenney tree (a model whose file is tree_*.fbx under Art/Kenney) gets the species chosen for its spot.</summary>
        static int SwapKenney(System.Func<Vector3, string> species)
        {
            int n = 0;
            var roots = new List<GameObject>();
            foreach (var go in Object.FindObjectsByType<GameObject>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (!PrefabUtility.IsAnyPrefabInstanceRoot(go)) continue;
                string path = PrefabUtility.GetPrefabAssetPathOfNearestInstanceRoot(go);
                if (string.IsNullOrEmpty(path) || !path.StartsWith("Assets/_Game/Art/Kenney/")) continue;
                if (!System.IO.Path.GetFileName(path).StartsWith("tree_")) continue;
                roots.Add(go);
            }
            foreach (var go in roots) if (Replace(go.transform, species(go.transform.position), 1f)) n++;
            return n;
        }

        /// <summary>Hide what the tree drew, put the new model at its foot at the same height (times k).</summary>
        static bool Replace(Transform tree, string species, float k)
        {
            var old = tree.Find(KitName); if (old != null) Object.DestroyImmediate(old.gameObject);
            if (!MeshBounds(tree, out var b)) return false;
            var src = AssetDatabase.LoadAssetAtPath<GameObject>(Dir + species + ".fbx");
            if (src == null) { Debug.LogWarning("[Trees] missing " + species); return false; }
            float modelH = ModelHeight(src);
            var go = (GameObject)PrefabUtility.InstantiatePrefab(src, tree);
            go.name = KitName;
            float s = b.size.y * k / modelH;
            var ls = tree.lossyScale;
            go.transform.position = new Vector3(tree.position.x, b.min.y, tree.position.z);
            go.transform.rotation = Quaternion.Euler(0f, Hash(tree.position) * 360f, 0f);
            go.transform.localScale = new Vector3(s / ls.x, s / ls.y, s / ls.z);
            foreach (var r in go.GetComponentsInChildren<Renderer>()) r.gameObject.isStatic = true;
            foreach (var r in tree.GetComponentsInChildren<Renderer>(true))
                if (!r.transform.IsChildOf(go.transform)) r.enabled = false;
            if (tree.GetComponentInChildren<Collider>(true) != null && tree.GetComponent<OcclusionGroup>() == null) tree.gameObject.AddComponent<OcclusionGroup>();
            return true;
        }

        // ================================================================== planting

        /// <summary>New trees on ground nobody walks on (no NavMesh within <paramref name="offMesh"/> m) but in sight of
        /// where the hero goes (NavMesh within <paramref name="near"/> m), on the terrain only, spaced apart.</summary>
        static int Plant(System.Func<Vector3, string> species, int count, float offMesh, float near, float spacing)
        {
            var old = GameObject.Find(PlantedName); if (old != null) Object.DestroyImmediate(old);
            var terrains = Object.FindObjectsByType<Terrain>(FindObjectsSortMode.None);
            if (terrains.Length == 0) { Debug.LogWarning("[Trees] no terrain to plant on"); return 0; }
            var root = new GameObject(PlantedName).transform;
            var rng = new System.Random(UnityEngine.SceneManagement.SceneManager.GetActiveScene().name.GetHashCode());
            var placed = new List<Vector3>();
            int tries = 0;
            while (placed.Count < count && tries++ < 20000)
            {
                var t = terrains[rng.Next(terrains.Length)];
                var size = t.terrainData.size; var o = t.transform.position;
                var p = new Vector3(o.x + (float)rng.NextDouble() * size.x, 0f, o.z + (float)rng.NextDouble() * size.z);
                p.y = t.SampleHeight(p) + o.y;
                if (p.y < 0.6f) continue;   // the sea and the wet sand
                if (t.terrainData.GetSteepness((p.x - o.x) / size.x, (p.z - o.z) / size.z) > 16f) continue;   // not on a slope or a cliff
                // nothing standing there (a house, a rock, a wall): the first thing straight down must be the terrain
                if (!Physics.Raycast(p + Vector3.up * 60f, Vector3.down, out var hit, 80f, ~0, QueryTriggerInteraction.Ignore) || !(hit.collider is TerrainCollider)) continue;
                if (NavMesh.SamplePosition(p, out _, offMesh, NavMesh.AllAreas)) continue;
                if (!NavMesh.SamplePosition(p, out _, offMesh + near, NavMesh.AllAreas)) continue;
                bool crowded = false; foreach (var q in placed) if ((q - p).sqrMagnitude < spacing * spacing) { crowded = true; break; }
                if (crowded) continue;
                string sp = species(p);
                var src = AssetDatabase.LoadAssetAtPath<GameObject>(Dir + sp + ".fbx");
                if (src == null) continue;
                var go = (GameObject)PrefabUtility.InstantiatePrefab(src, root);
                go.transform.position = p + Vector3.down * 0.15f;
                // the wind pines all lean inland (the model leans toward its local -x; the sea is to the north, +z)
                float yaw = sp.Contains("WindPine") ? 270f + (float)(rng.NextDouble() * 24.0 - 12.0) : (float)rng.NextDouble() * 360f;
                go.transform.rotation = Quaternion.Euler(0f, yaw, 0f);
                go.transform.localScale = Vector3.one * (0.8f + (float)rng.NextDouble() * 0.45f);
                go.isStatic = true;
                placed.Add(p);
            }
            return placed.Count;
        }

        /// <summary>Trees on open walkable ground (the desert, where all the gentle ground is walkable): each gets a
        /// trunk collider and a carving NavMesh obstacle, so the hero walks round it without a rebake. Kept clear of
        /// anything else standing there (5 m) and of spawn / NPC spots (8 m).</summary>
        static int PlantOnSand(System.Func<Vector3, string> species, int count, float spacing)
        {
            var old = GameObject.Find(PlantedName); if (old != null) Object.DestroyImmediate(old);
            var terrains = Object.FindObjectsByType<Terrain>(FindObjectsSortMode.None);
            if (terrains.Length == 0) return 0;
            var keepClear = new List<Vector3>();
            foreach (var mb in Object.FindObjectsByType<MonoBehaviour>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                string tn = mb.GetType().Name;
                if (tn.Contains("Spawn") || tn.Contains("Spot") || tn.Contains("Doorway") || tn.Contains("ServicePoint")) keepClear.Add(mb.transform.position);
            }
            var root = new GameObject(PlantedName).transform;
            var rng = new System.Random(UnityEngine.SceneManagement.SceneManager.GetActiveScene().name.GetHashCode() + 7);
            var placed = new List<Vector3>();
            var buf = new Collider[16];
            int wall = LayerMask.NameToLayer("Wall"), tries = 0;
            while (placed.Count < count && tries++ < 20000)
            {
                var t = terrains[rng.Next(terrains.Length)];
                var size = t.terrainData.size; var o = t.transform.position;
                var p = new Vector3(o.x + (float)rng.NextDouble() * size.x, 0f, o.z + (float)rng.NextDouble() * size.z);
                p.y = t.SampleHeight(p) + o.y;
                if (t.terrainData.GetSteepness((p.x - o.x) / size.x, (p.z - o.z) / size.z) > 12f) continue;
                if (!NavMesh.SamplePosition(p, out var nh, 1.0f, NavMesh.AllAreas)) continue;   // on the walkable sand
                int k = Physics.OverlapSphereNonAlloc(p + Vector3.up * 1.5f, 5f, buf, ~0, QueryTriggerInteraction.Collide);
                bool busy = false; for (int i = 0; i < k; i++) if (!(buf[i] is TerrainCollider)) { busy = true; break; }
                if (busy) continue;
                foreach (var q in keepClear) if ((Flat(q) - Flat(p)).sqrMagnitude < 64f) { busy = true; break; }
                foreach (var q in placed) if ((q - p).sqrMagnitude < spacing * spacing) { busy = true; break; }
                if (busy) continue;
                var src = AssetDatabase.LoadAssetAtPath<GameObject>(Dir + species(p) + ".fbx");
                if (src == null) continue;
                var go = (GameObject)PrefabUtility.InstantiatePrefab(src, root);
                go.transform.position = p + Vector3.down * 0.1f;
                go.transform.rotation = Quaternion.Euler(0f, (float)rng.NextDouble() * 360f, 0f);
                float s = 0.85f + (float)rng.NextDouble() * 0.35f;
                go.transform.localScale = Vector3.one * s;
                go.isStatic = true;
                go.layer = wall;
                var cap = go.AddComponent<CapsuleCollider>(); cap.radius = 0.35f; cap.height = 3f / s; cap.center = new Vector3(0f, 1.5f / s, 0f);
                var ob = go.AddComponent<NavMeshObstacle>(); ob.shape = NavMeshObstacleShape.Capsule; ob.radius = 0.45f; ob.height = 3f / s; ob.center = cap.center;
                ob.carving = true; ob.carveOnlyStationary = true;
                go.AddComponent<OcclusionGroup>();
                placed.Add(p);
            }
            return placed.Count;
        }

        // ================================================================== helpers

        /// <summary>The trees' shared URP materials (Trees/Materials, one per Blender material), every tree FBX remapped.</summary>
        public static void SetUpMaterials()
        {
            string folder = Dir + "Materials";
            if (!AssetDatabase.IsValidFolder(folder)) AssetDatabase.CreateFolder(Dir.TrimEnd('/'), "Materials");
            var shader = Shader.Find("Universal Render Pipeline/Lit");
            foreach (var g in AssetDatabase.FindAssets("t:Model", new[] { Dir.TrimEnd('/') }))
            {
                string path = AssetDatabase.GUIDToAssetPath(g);
                foreach (var a in AssetDatabase.LoadAllAssetsAtPath(path))
                {
                    if (!(a is Material m)) continue;
                    string mp = folder + "/" + m.name + ".mat";
                    if (AssetDatabase.LoadAssetAtPath<Material>(mp) != null) continue;
                    var nm = new Material(shader) { name = m.name };
                    nm.SetColor("_BaseColor", m.HasProperty("_BaseColor") ? m.GetColor("_BaseColor") : m.color);
                    nm.SetFloat("_Smoothness", 0.08f);
                    nm.enableInstancing = true;
                    AssetDatabase.CreateAsset(nm, mp);
                }
                var imp = (ModelImporter)AssetImporter.GetAtPath(path);
                imp.materialImportMode = ModelImporterMaterialImportMode.ImportStandard;
                imp.SearchAndRemapMaterials(ModelImporterMaterialName.BasedOnMaterialName, ModelImporterMaterialSearch.Local);
                imp.SaveAndReimport();
            }
            AssetDatabase.SaveAssets();
        }

        static bool MeshBounds(Transform t, out Bounds b)
        {
            b = new Bounds(); bool any = false;
            foreach (var mf in t.GetComponentsInChildren<MeshFilter>(true))
            {
                if (mf.sharedMesh == null) continue;
                var mb = mf.sharedMesh.bounds; var m = mf.transform.localToWorldMatrix;
                for (int c = 0; c < 8; c++)
                {
                    var p = m.MultiplyPoint3x4(mb.center + Vector3.Scale(mb.extents, new Vector3((c & 1) == 0 ? -1 : 1, (c & 2) == 0 ? -1 : 1, (c & 4) == 0 ? -1 : 1)));
                    if (!any) { b = new Bounds(p, Vector3.zero); any = true; } else b.Encapsulate(p);
                }
            }
            return any && b.size.y > 0.5f;
        }

        static readonly Dictionary<string, float> heights = new Dictionary<string, float>();
        static float ModelHeight(GameObject src)
        {
            if (heights.TryGetValue(src.name, out var h)) return h;
            h = 1f;
            var mf = src.GetComponentInChildren<MeshFilter>();
            if (mf != null && mf.sharedMesh != null) h = Mathf.Max(0.5f, mf.sharedMesh.bounds.max.y * mf.transform.localScale.y);
            heights[src.name] = h;
            return h;
        }

        static string Pick(Vector3 p, params (string name, float w)[] options)
        {
            float r = Hash(p * 1.37f), acc = 0f, total = 0f;
            foreach (var o in options) total += o.w;
            foreach (var o in options) { acc += o.w / total; if (r <= acc) return o.name; }
            return options[options.Length - 1].name;
        }

        static float Hash(Vector3 p)
        {
            float h = Mathf.Sin(p.x * 12.9898f + p.z * 78.233f + p.y * 3.7f) * 43758.5453f;
            return h - Mathf.Floor(h);
        }

        static Vector3 Flat(Vector3 v) => new Vector3(v.x, 0f, v.z);
    }
}
