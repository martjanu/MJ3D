using System.Collections.Generic;
using Ashvale.Cinematics;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Ashvale.EditorTools
{
    /// <summary>
    /// "Ashvale/Build Test Scenes" (safe to run again): the test scenes, grouped by chapter under Scenes/Tests.
    /// The Cutscene Gallery moves there too (it covers both chapters). Each boss test scene is one object with a
    /// <see cref="BossTest"/> on it: open it, press Play, and you're in the fight.
    /// </summary>
    public static class TestScenesBuilder
    {
        const string Root = "Assets/_Game/Scenes/Tests";

        [MenuItem("Ashvale/Build Test Scenes (boss fights, siege)")]
        public static void Build()
        {
            if (EditorApplication.isPlaying) { Debug.LogWarning("Stop play mode first."); return; }
            Folder("Assets/_Game/Scenes", "Tests");
            Folder(Root, "Chapter 1");
            Folder(Root, "Chapter 2");

            // the gallery moves into Tests (it has both chapters)
            const string oldGallery = "Assets/_Game/Scenes/" + CutsceneGallery.SceneName + ".unity";
            const string newGallery = Root + "/" + CutsceneGallery.SceneName + ".unity";
            if (AssetDatabase.LoadAssetAtPath<SceneAsset>(oldGallery) != null)
            {
                string err = AssetDatabase.MoveAsset(oldGallery, newGallery);
                if (!string.IsNullOrEmpty(err)) Debug.LogWarning("[Tests] " + err);
                const string oldNav = "Assets/_Game/Scenes/" + CutsceneGallery.SceneName + "-NavMesh.asset";
                if (AssetDatabase.LoadMainAssetAtPath(oldNav) != null) AssetDatabase.MoveAsset(oldNav, Root + "/" + CutsceneGallery.SceneName + "-NavMesh.asset");
            }

            string before = EditorSceneManager.GetActiveScene().path;
            var made = new List<string>
            {
                Make("Chapter 1", "Test - Spider Queen", BossTest.Fight.SpiderQueen, 12),
                Make("Chapter 2", "Test - Mummy Priest (Temple boss)", BossTest.Fight.MummyPriest, 22),
                Make("Chapter 2", "Test - Giant Snake (Canyon boss)", BossTest.Fight.GiantSnake, 26),
                Make("Chapter 2", "Test - Siege of Sunwell (protect the Elder)", BossTest.Fight.SunwellSiege, 26),
            };

            // build settings: the gallery at its new path (it travels back to itself by name)
            var scenes = new List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
            scenes.RemoveAll(s => s.path == oldGallery || s.path == newGallery);
            scenes.Add(new EditorBuildSettingsScene(newGallery, true));
            EditorBuildSettings.scenes = scenes.ToArray();

            if (!string.IsNullOrEmpty(before) && System.IO.File.Exists(before)) EditorSceneManager.OpenScene(before, OpenSceneMode.Single);
            else EditorSceneManager.OpenScene(newGallery, OpenSceneMode.Single);
            AssetDatabase.SaveAssets();
            Debug.Log("[Tests] " + string.Join(", ", made.ToArray()) + "; gallery at " + newGallery);
        }

        static void Folder(string parent, string name)
        {
            if (!AssetDatabase.IsValidFolder(parent + "/" + name)) AssetDatabase.CreateFolder(parent, name);
        }

        static string Make(string chapter, string name, BossTest.Fight fight, int level)
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var light = new GameObject("Light").AddComponent<Light>();
            light.type = LightType.Directional; light.intensity = 0.6f;
            light.transform.rotation = Quaternion.Euler(50f, -30f, 0f);
            var cam = new GameObject("Loading Camera").AddComponent<Camera>();   // only until the game rig brings its own
            cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = Color.black;
            cam.gameObject.tag = "Untagged";
            var t = new GameObject("Boss Test").AddComponent<BossTest>();
            t.fight = fight; t.heroLevel = level;
            string path = Root + "/" + chapter + "/" + name + ".unity";
            EditorSceneManager.SaveScene(scene, path);
            return name;
        }
    }
}
