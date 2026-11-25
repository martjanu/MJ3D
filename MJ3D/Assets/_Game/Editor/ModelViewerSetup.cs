using System.Collections.Generic;
using Ashvale.AI;
using Ashvale.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Ashvale.EditorTools
{
    /// <summary>
    /// Ashvale › Model Viewer: opens the Dev/ModelViewer scene (made the first time), refreshes its list of creatures
    /// and bosses from the enemy definitions, and plays it. See <see cref="ModelViewer"/>.
    /// </summary>
    public static class ModelViewerSetup
    {
        const string ScenePath = "Assets/_Game/Scenes/Dev/ModelViewer.unity";

        [MenuItem("Ashvale/Model Viewer")]
        public static void Open()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) { Debug.LogWarning("[Model Viewer] stop Play mode first"); return; }
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            Prepare();
            EditorApplication.isPlaying = true;
        }

        /// <summary>Opens (or makes) the scene and fills the creature list; does not play. Returns how many creatures.</summary>
        public static int Prepare()
        {
            Scene scene = System.IO.File.Exists(ScenePath) ? EditorSceneManager.OpenScene(ScenePath) : Make();
            var viewer = Object.FindFirstObjectByType<ModelViewer>();
            if (viewer == null) viewer = new GameObject("Model Viewer").AddComponent<ModelViewer>();
            viewer.creatures = Creatures();
            EditorUtility.SetDirty(viewer);
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            return viewer.creatures.Length;
        }

        static Scene Make()
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var cam = new GameObject("Main Camera", typeof(Camera), typeof(AudioListener));
            cam.tag = "MainCamera";
            var c = cam.GetComponent<Camera>();
            c.clearFlags = CameraClearFlags.SolidColor;
            c.backgroundColor = new Color(0.16f, 0.17f, 0.2f);
            c.fieldOfView = 35f;
            var sun = new GameObject("Sun", typeof(Light));
            var l = sun.GetComponent<Light>();
            l.type = LightType.Directional; l.intensity = 1.3f; l.shadows = LightShadows.Soft;
            sun.transform.rotation = Quaternion.Euler(45f, 150f, 0f);
            var fill = new GameObject("Fill", typeof(Light));
            var f = fill.GetComponent<Light>();
            f.type = LightType.Directional; f.intensity = 0.45f; f.shadows = LightShadows.None;
            fill.transform.rotation = Quaternion.Euler(25f, -40f, 0f);
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.45f, 0.46f, 0.5f);
            var ground = GameObject.CreatePrimitive(PrimitiveType.Plane);
            ground.name = "Ground";
            ground.transform.localScale = Vector3.one * 3f;
            System.IO.Directory.CreateDirectory(System.IO.Path.GetDirectoryName(ScenePath));
            EditorSceneManager.SaveScene(scene, ScenePath);
            return scene;
        }

        /// <summary>Every enemy built as a creature (not a person), one per look: kind, model, colour and size.</summary>
        static EnemyDefinition[] Creatures()
        {
            var seen = new HashSet<string>();
            var list = new List<EnemyDefinition>();
            foreach (var guid in AssetDatabase.FindAssets("t:EnemyDefinition"))
            {
                var d = AssetDatabase.LoadAssetAtPath<EnemyDefinition>(AssetDatabase.GUIDToAssetPath(guid));
                if (d == null || d.visualPrefab != null || d.creature == CreatureKind.None) continue;
                string key = d.creature + "|" + d.creatureModel + "|" + ColorUtility.ToHtmlStringRGB(d.color) + "|" + d.scale.ToString("0.00");
                if (seen.Add(key)) list.Add(d);
            }
            list.Sort((a, b) => string.CompareOrdinal(a.displayName, b.displayName));
            return list.ToArray();
        }
    }
}
