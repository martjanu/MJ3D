using System.Collections.Generic;
using Ashvale.Mountain;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;

namespace Ashvale.EditorTools
{
    /// <summary>
    /// Chapter VIII's woodcutting (the user, 2026-11-16): the grown trees of every region can be felled with Odran's axe
    /// (<see cref="FellableTree"/>: a solid trunk to click, the tree's own model to fall), a felled tree leaves a stump
    /// and logs (Resources/Mountain/TreeStump, LogPickup: the kit's GK_Stump and GK_Log), and Emberfall has one
    /// chopping block (<see cref="ChoppingBlock"/>, GK_ChopBlock) by the smithy's side of the square. Part of the scene
    /// build; "Ashvale/Chapter 8/Add woodcutting (items, prefabs, scene)" does it to the scene as it stands, and brings
    /// the animals' loot, the spawners' packs and the trader's stock up to date (safe to run again).
    /// </summary>
    public static partial class GreyspineBuilder
    {
        /// <summary>The trees worth an axe: kit piece → logs, trunk radius, height (at the piece's own scale 1).</summary>
        static readonly Dictionary<string, (int logs, float radius, float height)> FellableKinds = new Dictionary<string, (int, float, float)>
        {
            { "GK_SnowPine", (3, 0.32f, 7f) }, { "GK_SnowDeadTree", (2, 0.26f, 5f) }, { "GK_WitheredTree", (2, 0.28f, 5f) }, { "FK_Pine", (3, 0.32f, 7f) },   // (2–3 logs a tree: the user, 2026-11-16)
        };

        /// <summary>Make a placed tree fellable (nothing happens for shrubs, rocks and the young pines).</summary>
        static void Fellable(GameObject tree)
        {
            string kind = tree.name;
            int cut = kind.IndexOf(' '); if (cut > 0) kind = kind.Substring(0, cut);   // "GK_SnowPine (12)"
            if (!FellableKinds.TryGetValue(kind, out var k)) return;
            tree.layer = LayerMask.NameToLayer("Interactable");
            var col = tree.GetComponent<CapsuleCollider>();
            if (col == null) col = tree.AddComponent<CapsuleCollider>();
            col.isTrigger = false; col.direction = 1; col.radius = k.radius + 0.25f; col.height = 3f; col.center = new Vector3(0f, 1.5f, 0f);
            var ft = tree.GetComponent<FellableTree>();
            if (ft == null) ft = tree.AddComponent<FellableTree>();
            ft.logs = k.logs; ft.height = k.height * tree.transform.localScale.y;
            ft.model = AssetDatabase.LoadAssetAtPath<GameObject>((kind.StartsWith("GK_") ? GreyspineKitSetup.Dir : ForestKitSetup.Dir) + "/" + kind + ".fbx");
            EditorUtility.SetDirty(tree);
        }

        /// <summary>Resources/Mountain/TreeStump and LogPickup: what a felled tree leaves.</summary>
        static void MakeWoodPrefabs()
        {
            const string dir = "Assets/_Game/Art/Resources/Mountain";
            GameObject Model(string kit, Transform parent)
            {
                var src = AssetDatabase.LoadAssetAtPath<GameObject>(GreyspineKitSetup.Dir + "/" + kit + ".fbx");
                if (src == null) { Debug.LogWarning("[Greyspine] missing " + kit + ": run gk_wood.py -- build export"); return null; }
                var m = (GameObject)PrefabUtility.InstantiatePrefab(src, parent);
                PrefabUtility.UnpackPrefabInstance(m, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
                return m;
            }
            var stump = new GameObject("TreeStump");
            Model("GK_Stump", stump.transform);
            stump.layer = LayerMask.NameToLayer("Wall");
            var sc = stump.AddComponent<CapsuleCollider>(); sc.direction = 1; sc.radius = 0.32f; sc.height = 0.9f; sc.center = new Vector3(0f, 0.3f, 0f);
            var so = stump.AddComponent<NavMeshObstacle>(); so.shape = NavMeshObstacleShape.Capsule; so.radius = 0.35f; so.height = 0.9f; so.carving = true;
            PrefabUtility.SaveAsPrefabAsset(stump, dir + "/TreeStump.prefab");
            Object.DestroyImmediate(stump);

            var log = new GameObject("LogPickup");
            Model("GK_Log", log.transform);
            log.layer = LayerMask.NameToLayer("Interactable");
            var lc = log.AddComponent<CapsuleCollider>(); lc.direction = 0; lc.radius = 0.3f; lc.height = 2.3f; lc.center = new Vector3(0f, 0.22f, 0f);
            log.AddComponent<LogPickup>();
            PrefabUtility.SaveAsPrefabAsset(log, dir + "/LogPickup.prefab");
            Object.DestroyImmediate(log);

            // the old mine's chests: a miners' crate (gk_crate.py; the dungeon gives the root its collider and loot)
            var crate = new GameObject("MinerCrate");
            Model("GK_MinerCrate", crate.transform);
            PrefabUtility.SaveAsPrefabAsset(crate, dir + "/MinerCrate.prefab");
            Object.DestroyImmediate(crate);
        }

        const string ChopBlockName = "Chopping Block";

        /// <summary>Emberfall's one chopping block, on the square's east side (kept off the way through).</summary>
        static void ChopBlock(Transform root, Shape sh, Vector3 c)
        {
            wallLayer = LayerMask.NameToLayer("Wall"); interactLayer = LayerMask.NameToLayer("Interactable");
            Vector3 at = Polar(19f, 322f);
            if (NearWay(sh, c + at, 6f)) at = Polar(19f, 75f);
            var go = Piece("GK_ChopBlock", root, at, Face(at, Vector3.zero) + 90f, sh, c);
            if (go == null) return;
            go.name = ChopBlockName;
            go.isStatic = false; go.layer = interactLayer;
            var col = go.AddComponent<CapsuleCollider>(); col.direction = 1; col.radius = 0.55f; col.height = 1.3f; col.center = new Vector3(0f, 0.65f, 0f);
            go.AddComponent<ChoppingBlock>();
            var ob = go.AddComponent<NavMeshObstacle>(); ob.shape = NavMeshObstacleShape.Capsule; ob.radius = 0.45f; ob.height = 1.2f; ob.carving = true;
            Solid(go, new Vector3(1.75f, 0.5f, 0f), new Vector3(0.6f, 1f, 1.4f));   // the stacked pile
        }

        [MenuItem("Ashvale/Chapter 8/Add woodcutting (items, prefabs, scene)")]
        public static void AddWoodcutting()
        {
            if (EditorApplication.isPlaying) { Debug.LogWarning("[Greyspine] stop play mode first"); return; }
            GreyspineKitSetup.Run();
            MakeItems();
            MakeTraderShop();
            MakeWoodPrefabs();
            AssetDatabase.SaveAssets();
            var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            var shapes = Shapes();
            int trees = 0, spawners = 0; bool block = false;
            foreach (var root in scene.GetRootGameObjects())
                foreach (var region in root.GetComponentsInChildren<GreyspineRegion>(true))
                {
                    Shape sh = null; foreach (var s in shapes) if (s.index == region.index) sh = s;
                    if (sh == null) continue;
                    var dress = region.transform.Find("Trees and Rocks");
                    if (dress != null) foreach (Transform t in dress) { Fellable(t.gameObject); if (t.GetComponent<FellableTree>() != null) trees++; }
                    // the animals as they are now (the bear's meat, fewer wolves), and the night's smaller number
                    var spawner = region.GetComponent<MountainSpawner>();
                    if (spawner != null) { spawner.packs = AnimalsFor(region.index); spawner.nightBudget = 7; EditorUtility.SetDirty(spawner); spawners++; }
                    var people = region.GetComponentInChildren<EmberfallPeople>(true);
                    if (people != null)
                    {
                        var old = people.transform.Find(ChopBlockName);
                        if (old != null) Object.DestroyImmediate(old.gameObject);
                        ChopBlock(people.transform, sh, VillageCenter(sh));
                        block = people.transform.Find(ChopBlockName) != null;
                    }
                }
            AssetDatabase.SaveAssets();
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            Debug.Log("[Greyspine] woodcutting: " + trees + " fellable trees, " + spawners + " spawners refreshed, chopping block " + (block ? "placed" : "MISSING"));
        }
    }
}
