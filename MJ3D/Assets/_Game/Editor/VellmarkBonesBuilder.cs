using System.Collections.Generic;
using Ashvale.City;
using Ashvale.Core;
using Ashvale.Dialogue;
using Ashvale.Npc;
using Ashvale.Quests;
using Ashvale.World;
using UnityEditor;
using UnityEngine;

namespace Ashvale.EditorTools
{
    /// <summary>
    /// "Bones", the Rookery's dice den (backlog 54; <see cref="BonesGame"/>): the cellar door out in the Rookery with
    /// its doorman (there from dusk to dawn), the quest "Try Your Luck", and the people of the den. The room itself is
    /// one of the interiors (VellmarkInteriorsBuilder, "bones"). Run by "Build the Vellmark interiors" (the room, the
    /// quest) and by the Vellmark builder's interior doors (the cellar door); the menu adds the door to the open city.
    /// </summary>
    public static class VellmarkBonesBuilder
    {
        const string Art = "Assets/_Game/Art/Chapter5/Interiors/";
        public const string DoorSpot = "vm_bones_door", Doorman = "npc_c5_bones_doorman", Boss = "npc_c5_in_bones_boss";

        [MenuItem("Ashvale/Chapter 5/Add the Bones cellar door to the open Vellmark")]
        static void Menu()
        {
            var root = GameObject.Find("Vellmark");
            if (root == null) { Debug.LogError("[Bones] Open the Vellmark scene first."); return; }
            AddCityDoor(root.transform);
            BuildQuest();
            UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(root.scene);
        }

        // ---------------------------------------------------------------- the quest

        public static void BuildQuest()
        {
            string path = "Assets/_Game/Data/Quests/" + BonesGame.Quest + ".asset";
            var q = AssetDatabase.LoadAssetAtPath<QuestDefinition>(path);
            if (q == null) { q = ScriptableObject.CreateInstance<QuestDefinition>(); AssetDatabase.CreateAsset(q, path); }
            q.id = BonesGame.Quest; q.title = "Try Your Luck"; q.main = false; q.giver = "";
            q.description = "They say there's a cellar in the Rookery where the dice roll from dusk till the dawn bells. No tax, no questions — and no mercy from the house. Bones, they call it.";
            q.turnInHint = "";
            q.requires = null; q.requiresFlag = ""; q.endsChapter = false;
            q.reward = new QuestReward { gold = 0, xp = 60, rankPoints = 0, item = null, itemCount = 1 };
            q.objectives = new[]
            {
                VellmarkAct2.Obj(BonesGame.VisitedFlag, "Find Bones, the dice den in a Rookery cellar (open from dusk till dawn)"),
                VellmarkAct2.Obj(BonesGame.PlayedFlag, "Sit down at a table and play a round"),
            };
            EditorUtility.SetDirty(q);
            VellmarkAct2.RegisterQuest(q);
        }

        // ---------------------------------------------------------------- the city side

        /// <summary>The cellar door near the Black Market, the doorman beside it, the way in and back out.</summary>
        public static void AddCityDoor(Transform root)
        {
            var old = root.Find("Bones Cellar"); if (old != null) Object.DestroyImmediate(old.gameObject);
            var group = new GameObject("Bones Cellar").transform; group.SetParent(root, false);
            VellmarkMap.Landmark bm = default;
            foreach (var l in VellmarkMap.Landmarks) if (l.id == "blackmarket") bm = l;
            var entrance = VellmarkMap.Entrance(bm, out var front);
            Vector2 side = new Vector2(front.y, -front.x);
            // a clear piece of street a few metres along from the Black Market's door
            Vector3 at = Vector3.zero; bool found = false;
            foreach (float along in new[] { 7f, -7f, 10f, -10f, 13f, -13f })
            {
                Vector2 p2 = entrance + side * along + front * 1.5f;
                if (VellmarkMap.DistrictAt(p2) != VellmarkMap.District.Rookery) continue;
                var p = Ground(p2);
                if (Physics.CheckBox(p + Vector3.up * 1.2f, new Vector3(1.3f, 1f, 1.2f), Quaternion.LookRotation(new Vector3(front.x, 0f, front.y)), ~0, QueryTriggerInteraction.Ignore)) continue;
                if (!UnityEngine.AI.NavMesh.SamplePosition(p + front3(front) * 2.2f, out _, 1f, UnityEngine.AI.NavMesh.AllAreas)) continue;
                at = p; found = true; break;
            }
            if (!found) { at = Ground(entrance + side * 7f + front * 1.5f); Debug.LogWarning("[Bones] no clear spot found; the door stands at " + at); }
            var yaw = Quaternion.LookRotation(front3(front));
            var src = AssetDatabase.LoadAssetAtPath<GameObject>(Art + "VI_BonesCellarDoor.fbx");
            if (src != null)
            {
                var m = (GameObject)PrefabUtility.InstantiatePrefab(src, group);
                m.name = "Cellar Door"; m.transform.SetPositionAndRotation(at, yaw);
                m.layer = Layers.Wall;
                var col = m.AddComponent<BoxCollider>(); col.size = new Vector3(2f, 0.6f, 1.8f); col.center = new Vector3(0f, 0.3f, 0f);
            }
            var lg = new GameObject("Lantern Light"); lg.transform.SetParent(group, false); lg.transform.position = at + yaw * new Vector3(-0.95f, 1.7f, 0.7f);
            var li = lg.AddComponent<Light>(); li.type = LightType.Point; li.range = 6f; li.intensity = 2.2f; li.color = new Color(1f, 0.75f, 0.42f); li.shadows = LightShadows.None;
            // the door itself: down the steps into the den
            var d = new GameObject("Door " + BonesGame.Room); d.transform.SetParent(group, false); d.layer = Layers.Interactable;
            d.transform.SetPositionAndRotation(at, yaw);
            var bc = d.AddComponent<BoxCollider>(); bc.size = new Vector3(1.8f, 1.2f, 1.6f); bc.center = new Vector3(0f, 0.6f, 0f);
            var door = d.AddComponent<Doorway>(); door.kind = Doorway.Kind.Travel; door.range = 3f; door.exactClickOnly = true;
            door.targetScene = VellmarkInteriors.Scene; door.arrivalId = VellmarkInteriors.InArrival(BonesGame.Room);
            var sp = new GameObject("Spawn - " + VellmarkInteriors.OutArrival(BonesGame.Room)); sp.transform.SetParent(group, false);
            sp.transform.SetPositionAndRotation(Nav(at + front3(front) * 2.2f), yaw);
            sp.AddComponent<SpawnPoint>().id = VellmarkInteriors.OutArrival(BonesGame.Room);
            // the doorman's place, beside the steps
            var spots = root.Find("Spots");
            if (spots != null) VellmarkAct2.Spot(spots, DoorSpot, at + yaw * new Vector3(1.6f, 0f, 1.2f), at + front3(front) * 4f);
            // by day he sleeps it off at home: the nearest Rookery house door (a city spot, so the spawner keeps him)
            string home = DoorSpot; float hd = float.MaxValue;
            foreach (var spot in Object.FindObjectsByType<NpcSpot>(FindObjectsSortMode.None))
                if (spot.id != null && spot.id.StartsWith("vm_door_") && spot.gameObject.scene == root.gameObject.scene)
                { float dd = Vector3.Distance(spot.transform.position, at); if (dd < hd) { hd = dd; home = spot.id; } }
            var doorman = DoormanDef(home);
            var spawner = Object.FindFirstObjectByType<NpcSpawner>();
            if (spawner != null && spawner.gameObject.scene == root.gameObject.scene) VellmarkAct2.AddResidents(spawner, new List<NpcDefinition> { doorman });
            Debug.Log("[Bones] the cellar door at " + at);
        }

        static Vector3 front3(Vector2 f) => new Vector3(f.x, 0f, f.y);

        static NpcDefinition DoormanDef(string home)
        {
            var g = VellmarkAct2.Graph("c5_bones_doorman",
                VellmarkAct2.Node("night", true, null,
                    "Mind the steps. House rules: no blades on the tables, no tricks with the dice, and when the Cathedral bells go at dawn, you go too. The Watch comes down a quarter after.",
                    VellmarkAct2.Choice("What's down there?", "what"),
                    VellmarkAct2.Choice("Goodbye.", "")),
                VellmarkAct2.Node("what", false, null,
                    "Bones. Two dice against the house, higher wins, ties to the house. Raise, stay or fold after your throw. Vesper Kine runs the place — pay her and she'll let you run a table yourself.",
                    VellmarkAct2.Choice("Goodbye.", "")));
            var d = VellmarkAct2.Person("bones_doorman", "Grub", "Doorman", "warrior_b", g, null,
                0f, DoorSpot, "minding the cellar door", 6.5f, home, "asleep at home", 19.5f, DoorSpot, "minding the cellar door");
            return d;
        }

        // ---------------------------------------------------------------- helpers

        static Vector3 Ground(Vector2 p)
        {
            var t = Terrain.activeTerrain;
            float y = t != null ? t.SampleHeight(new Vector3(p.x, 0f, p.y)) + t.transform.position.y : 0f;
            if (UnityEngine.AI.NavMesh.SamplePosition(new Vector3(p.x, y + 1f, p.y), out var hit, 2.5f, UnityEngine.AI.NavMesh.AllAreas)) y = hit.position.y;
            return new Vector3(p.x, y, p.y);
        }

        static Vector3 Nav(Vector3 p) => UnityEngine.AI.NavMesh.SamplePosition(p + Vector3.up, out var hit, 3f, UnityEngine.AI.NavMesh.AllAreas) ? hit.position : p;

        /// <summary>The boss's talk: a table of your own.</summary>
        public static DialogueGraph BossTalk() => VellmarkAct2.Graph("c5_bones_boss",
            VellmarkAct2.Node("hello", true, null,
                "Vesper Kine. My cellar, my dice, my rules. You want to play, pick a table. You want to be the house — that's " + BonesGame.OwnTableFee + " gold, once, for the corner table. You cover the winners out of your own pot.",
                VellmarkAct2.Choice("I'll take the corner table. (" + BonesGame.OwnTableFee + " g)", "", null, VellmarkAct2.Custom(BonesGame.OwnTableAction)),
                VellmarkAct2.Choice("Just here to play.", "")));
    }
}
