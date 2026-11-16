using Ashvale.Interaction;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Ashvale.EditorTools
{
    /// <summary>
    /// Chapter VIII's things to click were built with trigger colliders, and the cursor never finds a trigger
    /// (<see cref="Player.CursorPick"/> ignores them): the traveller's pack, the stick piles, the mine's door, the ore
    /// veins, the climbs, the village's hearth, bed and well could not be clicked at all (the user, 2026-11-16: "the pack
    /// can't be taken"). The builders now make them solid (the hero is a NavMesh agent: a solid collider on the
    /// Interactable layer doesn't stop him). "Ashvale/Chapter 8/Make click targets solid (scenes, prefabs)" does the same
    /// to the scenes and prefabs as they stand (safe to run again).
    /// </summary>
    public static partial class GreyspineBuilder
    {
        static readonly string[] ClickScenes = { ScenePath, MinePath, CavesPath };

        /// <summary>Every trigger on the Interactable layer that belongs to something he can use → solid.</summary>
        static int MakeSolid(GameObject root, bool mountainOnly = false)
        {
            int layer = LayerMask.NameToLayer("Interactable"), n = 0;
            foreach (var c in root.GetComponentsInChildren<Collider>(true))
            {
                if (!c.isTrigger || c.gameObject.layer != layer) continue;
                var it = c.GetComponentInParent<IInteractable>(true);
                // (the mine's scene began as a copy of Chapter I's dungeon: only the mountain's own things are touched there)
                if (it == null || (mountainOnly && it.GetType().Namespace != "Ashvale.Mountain")) continue;
                c.isTrigger = false; EditorUtility.SetDirty(c); n++;
            }
            return n;
        }

        [MenuItem("Ashvale/Chapter 8/Make click targets solid (scenes, prefabs)")]
        public static void MakeClickTargetsSolid()
        {
            if (EditorApplication.isPlaying) { Debug.LogWarning("[Greyspine] stop play mode first"); return; }
            var log = new System.Text.StringBuilder("[Greyspine] click targets made solid:");
            foreach (var guid in AssetDatabase.FindAssets("t:Prefab", new[] { "Assets/_Game/Art/Resources/Mountain" }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                var root = PrefabUtility.LoadPrefabContents(path);
                int n = MakeSolid(root);
                if (n > 0) { PrefabUtility.SaveAsPrefabAsset(root, path); log.Append(" " + System.IO.Path.GetFileNameWithoutExtension(path) + " " + n + ";"); }
                PrefabUtility.UnloadPrefabContents(root);
            }
            foreach (var path in ClickScenes)
            {
                if (AssetDatabase.LoadAssetAtPath<SceneAsset>(path) == null) continue;
                var scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Single);
                int n = 0;
                foreach (var root in scene.GetRootGameObjects()) n += MakeSolid(root, path != ScenePath && path != CavesPath);
                if (n > 0) { EditorSceneManager.MarkSceneDirty(scene); EditorSceneManager.SaveScene(scene); }
                log.Append(" " + System.IO.Path.GetFileNameWithoutExtension(path) + " " + n + ";");
            }
            Debug.Log(log.ToString());
        }
    }
}
