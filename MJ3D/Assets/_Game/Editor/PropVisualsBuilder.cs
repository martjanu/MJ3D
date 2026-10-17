using UnityEditor;
using UnityEngine;

namespace Ashvale.EditorTools
{
    /// <summary>
    /// Wraps Kenney kit models (CC0) into ready-scaled prefabs under Resources/Props so the dungeon can
    /// swap its graybox props at runtime (KitProps.Spawn). Menu: Ashvale / Build Prop Visuals.
    /// </summary>
    public static class PropVisualsBuilder
    {
        const string Dir = "Assets/_Game/Prefabs/Resources/Props";
        const string MD = "Assets/_Game/Art/Kenney/MiniDungeon/";
        const string NT = "Assets/_Game/Art/Kenney/Nature/";
        const string FT = "Assets/_Game/Art/Kenney/FantasyTown/";

        // key, model, target height (m), centre horizontally
        static readonly object[][] Props =
        {
            new object[] { "Chest", MD + "chest.fbx", 0.9f },
            new object[] { "Stairs", MD + "stairs.fbx", 1.6f },
            new object[] { "Key", MD + "key.fbx", 0.5f },
            new object[] { "Gate", MD + "gate.fbx", 2.4f },
            new object[] { "Trap", MD + "trap.fbx", 0.25f },
            new object[] { "Barrel", MD + "barrel.fbx", 1.0f },
            new object[] { "Pot", MD + "pot.fbx", 0.7f },
            new object[] { "Column", MD + "column.fbx", 2.2f },
            new object[] { "Banner", MD + "banner.fbx", 2.0f },
            new object[] { "Table", MD + "table.fbx", 0.9f },
            new object[] { "Coin", MD + "coin.fbx", 0.3f },
            new object[] { "Potion", MD + "potion.fbx", 0.4f },
            new object[] { "Rocks", MD + "rocks.fbx", 0.8f },
            new object[] { "Stones", MD + "stones.fbx", 0.4f },
            new object[] { "Campfire", NT + "campfire_logs.fbx", 0.5f },
            new object[] { "Ore", NT + "rock_smallA.fbx", 0.9f },
            new object[] { "Herb", NT + "mushroom_redGroup.fbx", 0.6f },
            new object[] { "Lantern", FT + "lantern.fbx", 3.2f },
            new object[] { "Cart", FT + "cart.fbx", 1.6f },
            new object[] { "Stall", FT + "stall-red.fbx", 2.6f },
            new object[] { "Fence", FT + "fence.fbx", 1.1f },
        };

        [MenuItem("Ashvale/Build Prop Visuals")]
        public static void Build()
        {
            if (!AssetDatabase.IsValidFolder(Dir)) AssetDatabase.CreateFolder("Assets/_Game/Prefabs/Resources", "Props");
            int n = 0;
            foreach (var p in Props)
            {
                string key = (string)p[0], model = (string)p[1]; float h = (float)p[2];
                var src = AssetDatabase.LoadAssetAtPath<GameObject>(model);
                if (src == null) { Debug.LogWarning("[PropVisualsBuilder] missing " + model); continue; }
                var root = new GameObject(key);
                var inst = (GameObject)PrefabUtility.InstantiatePrefab(src);
                inst.name = "Model";
                inst.transform.SetParent(root.transform, false);
                var b = Bounds(inst);
                float k = h / Mathf.Max(0.01f, b.size.y);
                inst.transform.localScale = Vector3.one * k;
                // sit on the ground, centred
                b = Bounds(inst);
                inst.transform.localPosition = new Vector3(-b.center.x, -b.min.y, -b.center.z);
                foreach (var r in root.GetComponentsInChildren<Renderer>()) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
                string path = Dir + "/" + key + ".prefab";
                if (AssetDatabase.LoadAssetAtPath<GameObject>(path) != null) AssetDatabase.DeleteAsset(path);
                PrefabUtility.SaveAsPrefabAsset(root, path);
                Object.DestroyImmediate(root);
                n++;
            }
            AssetDatabase.SaveAssets();
            Debug.Log("[PropVisualsBuilder] built " + n + " prop prefabs");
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
