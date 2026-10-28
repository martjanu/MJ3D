using Unity.AI.Navigation;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Ashvale.EditorTools
{
    /// <summary>
    /// The menacing Mossfang Hollow entrance (Art/Props/Hollow, Blender/tools/hollow_entrance.py, approved 2026-10-28)
    /// over the graybox one in the Town scene. The old Cliff / Rock L / Rock R / Lintel / Mouth boxes stay as colliders
    /// with their renderers off. The model goes on the Wall layer with a mesh collider for its wider rock. The
    /// interactable, the cave glow, the name plate and the spawn are untouched. The Town NavMesh is rebuilt.
    /// Menu "Ashvale/Chapter 1/Dress the Hollow Entrance" (safe to run again).
    /// </summary>
    public static class HollowEntrancePass
    {
        const string Dir = "Assets/_Game/Art/Props/Hollow";
        const string TownScene = "Assets/_Game/Scenes/Chapter1 Ashvale/Town.unity";
        const string ModelName = "Hollow Entrance Model";
        static readonly string[] Graybox = { "Cliff", "Rock L", "Rock R", "Lintel", "Mouth" };

        [MenuItem("Ashvale/Chapter 1/Dress the Hollow Entrance")]
        public static void Run()
        {
            if (EditorApplication.isPlaying) { Debug.LogWarning("Stop play mode first."); return; }
            SetUpMaterials();
            var scene = BuilderUtil.OpenScene(TownScene);
            var cave = GameObject.Find("Mossfang Hollow Entrance");
            if (cave == null) { Debug.LogError("[Hollow] no Mossfang Hollow Entrance in the Town scene"); return; }
            foreach (var n in Graybox)
            {
                var t = cave.transform.Find(n);
                if (t != null && t.TryGetComponent(out MeshRenderer r)) r.enabled = false;
            }
            var old = cave.transform.Find(ModelName);
            if (old != null) Object.DestroyImmediate(old.gameObject);
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(Dir + "/HE_Hollow_Entrance.fbx");
            var model = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
            model.name = ModelName;
            model.transform.SetParent(cave.transform, false);
            model.transform.localPosition = Vector3.zero; model.transform.localRotation = Quaternion.identity;
            int wall = LayerMask.NameToLayer("Wall");
            foreach (var mf in model.GetComponentsInChildren<MeshFilter>())
            {
                mf.gameObject.layer = wall;
                GameObjectUtility.SetStaticEditorFlags(mf.gameObject, StaticEditorFlags.BatchingStatic | StaticEditorFlags.OccludeeStatic);
                var col = mf.gameObject.AddComponent<MeshCollider>(); col.sharedMesh = mf.sharedMesh;
            }
            // Town bakes its NavMesh when it loads (Level/NavMeshBuilder), so nothing is baked here: a NavMesh built in the
            // editor would be kept inside the scene and force Unity to write Town.unity as a binary file (2026-10-28)
            var surface = Object.FindAnyObjectByType<NavMeshSurface>();
            if (surface != null && surface.navMeshData != null && string.IsNullOrEmpty(AssetDatabase.GetAssetPath(surface.navMeshData)))
            {
                surface.RemoveData(); surface.navMeshData = null; EditorUtility.SetDirty(surface);
            }
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            Debug.Log("[Hollow] the entrance is dressed");
        }

        public static void SetUpMaterials()
        {
            string folder = Dir + "/Materials";
            if (!AssetDatabase.IsValidFolder(folder)) AssetDatabase.CreateFolder(Dir, "Materials");
            var lit = Shader.Find("Universal Render Pipeline/Lit"); var unlit = Shader.Find("Universal Render Pipeline/Unlit");
            BlenderPropMaterials.Make(folder, "HE_Rock", lit, new Color(0.19f, 0.18f, 0.17f), 0.08f, 0f, null);
            BlenderPropMaterials.Make(folder, "HE_RockDark", lit, new Color(0.07f, 0.065f, 0.06f), 0.05f, 0f, null);
            BlenderPropMaterials.Make(folder, "HE_Moss", lit, new Color(0.12f, 0.2f, 0.07f), 0.05f, 0f, null);
            BlenderPropMaterials.Make(folder, "HE_Fang", lit, new Color(0.7f, 0.66f, 0.55f), 0.25f, 0f, null);
            BlenderPropMaterials.Make(folder, "HE_Void", unlit, new Color(0.004f, 0.004f, 0.005f), 0f, 0f, null);
            BlenderPropMaterials.Make(folder, "HE_Wood", lit, new Color(0.22f, 0.15f, 0.09f), 0.12f, 0f, null);
            BlenderPropMaterials.Make(folder, "HE_Iron", lit, new Color(0.08f, 0.075f, 0.07f), 0.45f, 0.6f, null);
            BlenderPropMaterials.Make(folder, "HE_Bone", lit, new Color(0.82f, 0.77f, 0.64f), 0.2f, 0f, null);
            BlenderPropMaterials.Make(folder, "HE_Web", lit, new Color(0.78f, 0.78f, 0.76f), 0.3f, 0f, null);
            BlenderPropMaterials.Make(folder, "HE_Flame", lit, new Color(1f, 0.55f, 0.18f), 0.3f, 0f, new Color(1f, 0.5f, 0.15f) * 3f);
            BlenderPropMaterials.Remap(Dir);
        }
    }
}
