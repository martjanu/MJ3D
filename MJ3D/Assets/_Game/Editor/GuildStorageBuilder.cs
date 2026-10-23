using Ashvale.UI;
using Ashvale.World;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Ashvale.EditorTools
{
    /// <summary>
    /// "Ashvale/Add Guild Storage" (idempotent; re-run after Build Town Graybox): a sturdy iron-bound chest in
    /// the corner of the Adventurers' Guild that opens <see cref="StorageWindow"/>, and the window itself on the
    /// game rig's UI (next to the shop window).
    /// </summary>
    public static class GuildStorageBuilder
    {
        static readonly Vector3 ChestPos = new Vector3(5.2f, 0f, 25.6f);

        [MenuItem("Ashvale/Add Guild Storage")]
        public static void Build()
        {
            if (EditorApplication.isPlaying) { Debug.LogWarning("Stop play mode first."); return; }

            // the window on the rig
            const string rigPath = "Assets/_Game/Prefabs/Resources/GameRoot.prefab";
            var rig = PrefabUtility.LoadPrefabContents(rigPath);
            var shop = rig.GetComponentInChildren<ShopWindow>(true);
            if (shop != null && shop.GetComponent<StorageWindow>() == null) shop.gameObject.AddComponent<StorageWindow>();
            PrefabUtility.SaveAsPrefabAsset(rig, rigPath);
            PrefabUtility.UnloadPrefabContents(rig);

            // the chest in the guild
            var scene = EditorSceneManager.OpenScene("Assets/_Game/Scenes/Chapter1 Ashvale/Town.unity", OpenSceneMode.Single);
            var old = GameObject.Find("Guild Storage Chest");
            if (old != null) Object.DestroyImmediate(old);
            var guild = GameObject.Find("Adventurers' Guild");
            var root = new GameObject("Guild Storage Chest");
            if (guild != null) root.transform.SetParent(guild.transform, true);
            root.transform.position = ChestPos;
            root.transform.rotation = Quaternion.Euler(0f, 200f, 0f);
            root.layer = LayerMask.NameToLayer("Interactable");
            var col = root.AddComponent<BoxCollider>();
            col.center = new Vector3(0f, 0.5f, 0f); col.size = new Vector3(1.4f, 1f, 1f);
            var sp = root.AddComponent<ServicePoint>();
            sp.serviceId = StorageWindow.ServiceId;
            sp.range = 2.6f;
            sp.needsKeeper = false;

            var chestPrefab = Resources.Load<GameObject>("Props/Chest");
            if (chestPrefab != null)
            {
                var v = (GameObject)PrefabUtility.InstantiatePrefab(chestPrefab, root.transform);
                v.transform.localPosition = Vector3.zero; v.transform.localRotation = Quaternion.identity; v.transform.localScale = Vector3.one * 1.25f;
                foreach (var c in v.GetComponentsInChildren<Collider>()) Object.DestroyImmediate(c);
            }
            else
            {
                var b = GameObject.CreatePrimitive(PrimitiveType.Cube);
                Object.DestroyImmediate(b.GetComponent<Collider>());
                b.transform.SetParent(root.transform, false);
                b.transform.localPosition = new Vector3(0f, 0.45f, 0f); b.transform.localScale = new Vector3(1.3f, 0.9f, 0.85f);
            }
            var plate = new GameObject("Name Plate");
            plate.transform.SetParent(root.transform, false);
            plate.transform.localPosition = new Vector3(0f, 1.7f, 0f);
            var tm = plate.AddComponent<TextMesh>();
            tm.text = "Storage"; tm.fontSize = 48; tm.characterSize = 0.06f; tm.anchor = TextAnchor.MiddleCenter;
            tm.color = new Color(1f, 0.9f, 0.7f);
            tm.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            plate.GetComponent<MeshRenderer>().sharedMaterial = tm.font.material;
            plate.AddComponent<Billboard>();

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            Debug.Log("[Storage] guild storage chest placed" + (guild == null ? " (guild object not found: placed at world position)" : ""));
        }
    }
}
