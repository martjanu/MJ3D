using System.Collections.Generic;
using Ashvale.Desert;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Ashvale.EditorTools
{
    /// <summary>
    /// Restores desert components that lost their script (they used to live inside DesertManager.cs, which
    /// Unity can't always serialize): the map points of interest, the village pool, cactus harvesting and the
    /// coast road sign. Each gets a fresh component with the builder's values. Safe to run again.
    /// </summary>
    public static class DesertRepairPass
    {
        const string ScenePath = "Assets/_Game/Scenes/Chapter2 Sunscar/Desert.unity";

        struct PoiData { public string id, icon, msg; public float radius; }

        static readonly Dictionary<string, PoiData> Pois = new Dictionary<string, PoiData>
        {
            { "Sunwell", new PoiData { id = "village", icon = "map_safe_zone", radius = 60f, msg = null } },
            { "The Red Rocks", new PoiData { id = "redrocks", icon = "map_door", radius = 30f, msg = "Wind-carved pillars. Yara said the temple lies further east." } },
            { "The Bone Field", new PoiData { id = "bones", icon = "map_boss", radius = 30f, msg = "The bones of something that walked here before the sand." } },
            { "The Far Oasis", new PoiData { id = "far_oasis", icon = "map_safe_zone", radius = 28f, msg = "Green, impossible, wonderful. The water is drinkable." } },
            { "Temple of the Sun", new PoiData { id = "temple", icon = "map_portal", radius = 40f, msg = "Sandstone columns and stone faces half buried in the dunes. The bronze doors stand ajar." } },
            { "The Weeping Canyon", new PoiData { id = "canyon", icon = "map_stairs_down", radius = 45f, msg = "A rift where water seeps out of the red rock. A path winds down into cold shadow." } },
        };

        [MenuItem("Ashvale/Repair Desert Components")]
        public static void Run()
        {
            var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Additive);
            int pois = 0, water = 0, cacti = 0, gates = 0, removed = 0;
            foreach (var root in scene.GetRootGameObjects())
                foreach (var t in root.GetComponentsInChildren<Transform>(true))
                {
                    var go = t.gameObject;
                    string n = go.name;
                    if (n.StartsWith("POI ") && Pois.TryGetValue(n.Substring(4), out var d))
                    {
                        removed += StripBroken(go);
                        var p = go.GetComponent<DesertPoi>() ?? go.AddComponent<DesertPoi>();
                        p.id = d.id; p.displayName = n.Substring(4); p.icon = d.icon; p.discoverRadius = d.radius; p.discoverMessage = d.msg;
                        pois++;
                    }
                    else if (n == "Drink from the pool" || n == "Drink from the oasis")
                    {
                        removed += StripBroken(go);
                        var w = go.GetComponent<WaterSource>() ?? go.AddComponent<WaterSource>();
                        w.label = n == "Drink from the pool" ? "the village pool" : "the oasis";
                        water++;
                    }
                    else if (n.StartsWith("cactus_") && go.GetComponent<SphereCollider>() != null)
                    {
                        removed += StripBroken(go);
                        if (go.GetComponent<CactusHarvest>() == null) go.AddComponent<CactusHarvest>();
                        cacti++;
                    }
                    else if (n == "Coast Road Sign")
                    {
                        removed += StripBroken(go);
                        if (go.GetComponent<TravelKitGate>() == null) go.AddComponent<TravelKitGate>();
                        gates++;
                    }
                }
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            EditorSceneManager.CloseScene(scene, true);
            Debug.Log($"[DesertRepair] POIs {pois}, water {water}, cacti {cacti}, road sign {gates}, broken entries removed {removed}");
        }

        /// <summary>Drop component slots whose script can't be loaded.</summary>
        static int StripBroken(GameObject go)
        {
            int n = GameObjectUtility.RemoveMonoBehavioursWithMissingScript(go);
            var so = new SerializedObject(go);
            var list = so.FindProperty("m_Component");
            for (int i = list.arraySize - 1; i >= 0; i--)
            {
                var c = list.GetArrayElementAtIndex(i).FindPropertyRelative("component");
                if (c != null && c.objectReferenceValue == null) { list.DeleteArrayElementAtIndex(i); n++; }
            }
            so.ApplyModifiedPropertiesWithoutUndo();
            return n;
        }
    }
}
