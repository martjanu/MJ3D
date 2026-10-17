using System.Collections.Generic;
using Ashvale.UI;
using Ashvale.World;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;

namespace Ashvale.EditorTools
{
    /// <summary>
    /// Builds the title screen scene (Assets/_Game/Scenes/Title.unity) and makes it build index 0:
    /// camera, event system, the dusk-village background controller and the menu. Re-run to rebuild.
    /// </summary>
    public static class TitleSceneBuilder
    {
        public const string ScenePath = "Assets/_Game/Scenes/Title.unity";

        [MenuItem("Ashvale/Build Title Scene")]
        public static void BuildMenu()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            Build();
        }

        public static void Build()
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            var camGo = new GameObject("Main Camera");
            camGo.tag = "MainCamera";
            var cam = camGo.AddComponent<Camera>();
            cam.fieldOfView = 38f;
            cam.nearClipPlane = 0.5f;
            cam.farClipPlane = 400f;
            camGo.AddComponent<AudioListener>();
            camGo.transform.position = new Vector3(-20f, 26f, -50f);

            var es = new GameObject("EventSystem");
            es.AddComponent<EventSystem>();
            es.AddComponent<InputSystemUIInputModule>();

            var title = new GameObject("Title");
            var bg = title.AddComponent<TitleScene>();
            var so = new SerializedObject(bg);
            so.FindProperty("cam").objectReferenceValue = cam;
            so.ApplyModifiedPropertiesWithoutUndo();
            var menu = title.AddComponent<TitleMenu>();
            var mso = new SerializedObject(menu);
            mso.FindProperty("titleCamera").objectReferenceValue = cam;
            mso.ApplyModifiedPropertiesWithoutUndo();

            EditorSceneManager.SaveScene(scene, ScenePath);
            var list = new List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
            list.RemoveAll(s => s.path == ScenePath);
            list.Insert(0, new EditorBuildSettingsScene(ScenePath, true));
            EditorBuildSettings.scenes = list.ToArray();
            PlayerSettings.bundleVersion = "0.5";
            Debug.Log("[Title] Title scene built: " + ScenePath);
        }
    }
}
