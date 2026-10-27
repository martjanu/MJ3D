using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Ashvale.EditorTools
{
    /// <summary>
    /// Puts a crackle (<see cref="Audio.FireSound"/>) on the fires already built into the saved scenes (2026-10-27): Sunwell's
    /// seven braziers, the Homestead's fire pit, the Ashvale inn's hearth fire. The builders add it themselves from now
    /// on; fires made while playing (the forge's coals, camp and temple fires, the arena's and the stairways' torches) get
    /// theirs in code. Menu "Ashvale/Audio/Add Fire Sounds" (safe to run again).
    /// </summary>
    public static class FireSoundsPass
    {
        [MenuItem("Ashvale/Audio/Add Fire Sounds")]
        public static void Run()
        {
            if (EditorApplication.isPlaying) { Debug.LogWarning("Stop play mode first."); return; }
            int n = 0;
            n += Scene("Assets/_Game/Scenes/Chapter2 Sunscar/Desert.unity", t => t.name == "Fire Light" && t.parent != null && t.parent.name == "Brazier", Audio.FireSound.Size.Brazier);
            n += Scene("Assets/_Game/Scenes/Chapter0 Homestead/Homestead.unity", t => t.name == "Fire Pit (cook)", Audio.FireSound.Size.Hearth);
            n += Scene("Assets/_Game/Scenes/Chapter1 Ashvale/Town.unity", t => t.name == "Fire" && t.parent != null && t.parent.name == "Inn", Audio.FireSound.Size.Hearth);
            Debug.Log("[FireSounds] " + n + " fires");
        }

        static int Scene(string path, System.Func<Transform, bool> pick, Audio.FireSound.Size size)
        {
            var scene = BuilderUtil.OpenScene(path);
            int n = 0;
            foreach (var t in Object.FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                if (pick(t)) { Audio.FireSound.Add(t.gameObject, size); n++; }
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            return n;
        }
    }
}
