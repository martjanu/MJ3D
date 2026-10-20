using System.Collections.Generic;
using Ashvale.Cinematics;
using Ashvale.World;
using Unity.AI.Navigation;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Ashvale.EditorTools
{
    /// <summary>
    /// "Ashvale/Build Cutscene Gallery": a tiny test scene (ground, light, spawn point, the gallery controller)
    /// from which every story cutscene can be played. Open Scenes/CutsceneGallery.unity and press Play.
    /// </summary>
    public static class CutsceneGalleryBuilder
    {
        const string Path = "Assets/_Game/Scenes/Tests/" + CutsceneGallery.SceneName + ".unity";

        [MenuItem("Ashvale/Build Cutscene Gallery")]
        public static void Build()
        {
            if (EditorApplication.isPlaying) { Debug.LogWarning("Stop play mode first."); return; }
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            var light = new GameObject("Light").AddComponent<Light>();
            light.type = LightType.Directional; light.intensity = 0.6f; light.color = new Color(1f, 0.9f, 0.75f);
            light.transform.rotation = Quaternion.Euler(50f, -30f, 0f);

            var ground = GameObject.CreatePrimitive(PrimitiveType.Plane);
            ground.name = "Ground"; ground.transform.localScale = new Vector3(4f, 1f, 4f);
            ground.layer = LayerMask.NameToLayer("Ground");
            var gm = AssetDatabase.LoadAssetAtPath<Material>("Assets/_Game/Materials/Cave_Ground.mat");
            if (gm != null) ground.GetComponent<Renderer>().sharedMaterial = gm;
            var surf = ground.AddComponent<NavMeshSurface>();
            surf.collectObjects = CollectObjects.Children;
            surf.BuildNavMesh();
            if (surf.navMeshData != null)
            {
                string navPath = "Assets/_Game/Scenes/Tests/" + CutsceneGallery.SceneName + "-NavMesh.asset";
                AssetDatabase.DeleteAsset(navPath);
                AssetDatabase.CreateAsset(surf.navMeshData, navPath);
            }

            var sp = new GameObject("Spawn - gallery").AddComponent<SpawnPoint>();
            sp.id = "gallery";
            sp.transform.position = Vector3.zero;

            new GameObject("Cutscene Gallery").AddComponent<CutsceneGallery>();

            RenderSettings.ambientLight = new Color(0.25f, 0.24f, 0.28f);
            EditorSceneManager.SaveScene(scene, Path);
            var scenes = new List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
            if (!scenes.Exists(s => s.path == Path)) scenes.Add(new EditorBuildSettingsScene(Path, true));
            EditorBuildSettings.scenes = scenes.ToArray();
            Debug.Log("[Gallery] built " + Path);
        }
    }
}
