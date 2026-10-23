using Ashvale.Npc;
using Ashvale.World;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Ashvale.EditorTools
{
    /// <summary>
    /// "Ashvale/Assign Homes" (idempotent; re-run after Build Town Graybox): who lives where in Ashvale.
    /// House 1 Lira · House 2 Brannoc and Hobb · House 3 Garrick and Pip · House 4 Selwyn, Odo and Elin ·
    /// the chapel Sister Elowen · a room upstairs at the inn Old Fennick (Marta, Tobin and the stranger live at
    /// the inn anyway). Home door spots get NpcSpot.home, house doors get Doorway.homeSpot (locked while
    /// someone sleeps inside), and the two schedules that used to end on the street are moved indoors.
    /// </summary>
    public static class HomesBuilder
    {
        [MenuItem("Ashvale/Assign Homes")]
        public static void Build()
        {
            if (EditorApplication.isPlaying) { Debug.LogWarning("Stop play mode first."); return; }
            var scene = EditorSceneManager.OpenScene("Assets/_Game/Scenes/Chapter1 Ashvale/Town.unity", OpenSceneMode.Single);

            var spotsParent = Object.FindAnyObjectByType<NpcSpot>().transform.parent;
            Home("home_1", "Lira's house", null);
            Home("home_2", "Brannoc and Hobb's house", null);
            Home("home_3", "the smith's house", null);
            Home("home_4", "Selwyn's house", null);
            Home("church_home", "the chapel", spotsParent, new Vector3(-28f, 0f, 16.5f), 0f, false);
            Home("inn_upstairs", "the inn", spotsParent, new Vector3(25.5f, 0f, 6.6f), 0f, true);

            foreach (var d in Object.FindObjectsByType<Doorway>(FindObjectsSortMode.None))
            {
                string parent = d.transform.parent != null ? d.transform.parent.name : "";
                string spot = null;
                if (parent.StartsWith("House ")) spot = "home_" + parent.Substring(6).Trim();
                else if (parent == "Church") { spot = "church_home"; d.message = "The chapel of Ashvale. Candles, old stone, and Sister Elowen's herbs drying by the door."; }
                if (spot == null) continue;
                d.homeSpot = spot;
                EditorUtility.SetDirty(d);
            }
            // the name plates over the houses say whose home it is
            var plates = new System.Collections.Generic.Dictionary<string, string>
            {
                { "House 1", "Lira's House" }, { "House 2", "Brannoc & Hobb" }, { "House 3", "The Smith's House" }, { "House 4", "Selwyn's House" },
            };
            foreach (var tm in Object.FindObjectsByType<TextMesh>(FindObjectsSortMode.None))
            {
                Transform t = tm.transform; string house = null;
                while (t != null && house == null) { if (plates.ContainsKey(t.name)) house = t.name; t = t.parent; }
                if (house == null || !(plates.ContainsKey(tm.text) || tm.text == plates[house])) continue;
                tm.text = plates[house];
                EditorUtility.SetDirty(tm);
            }
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);

            Schedule("npc_elowen", "church_door", 21f, "church_home", "asleep in the chapel");
            Schedule("npc_fennick", "home_1", 2f, "inn_upstairs", "sleeping it off upstairs");
            AssetDatabase.SaveAssets();
            Debug.Log("[Homes] homes assigned");
        }

        static void Home(string id, string house, Transform parent, Vector3 pos = default, float yaw = 0f, bool indoors = false)
        {
            var s = NpcSpot.Find(id);
            if (s == null)
            {
                foreach (var x in Object.FindObjectsByType<NpcSpot>(FindObjectsSortMode.None)) if (x.id == id) s = x;
            }
            if (s == null)
            {
                if (parent == null) { Debug.LogWarning("[Homes] missing spot " + id); return; }
                var go = new GameObject("Spot - " + id);
                go.transform.SetParent(parent, false);
                go.transform.position = pos; go.transform.rotation = Quaternion.Euler(0f, yaw, 0f);
                s = go.AddComponent<NpcSpot>();
                s.id = id; s.indoors = indoors;
            }
            s.home = true; s.houseName = house;
            EditorUtility.SetDirty(s);
        }

        static void Schedule(string npcId, string fromSpot, float hour, string toSpot, string activity)
        {
            var def = AssetDatabase.LoadAssetAtPath<NpcDefinition>("Assets/_Game/Data/Npcs/" + npcId + ".asset");
            if (def == null) { foreach (var g in AssetDatabase.FindAssets("t:NpcDefinition")) { var d = AssetDatabase.LoadAssetAtPath<NpcDefinition>(AssetDatabase.GUIDToAssetPath(g)); if (d.id == npcId) def = d; } }
            if (def == null || def.schedule == null) return;
            for (int i = 0; i < def.schedule.Length; i++)
                if (Mathf.Approximately(def.schedule[i].startHour, hour) && (def.schedule[i].spot == fromSpot || def.schedule[i].spot == toSpot))
                { def.schedule[i].spot = toSpot; def.schedule[i].activity = activity; }
            EditorUtility.SetDirty(def);
        }
    }
}
