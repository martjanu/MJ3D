using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Ashvale.EditorTools
{
    /// <summary>
    /// "Ashvale/Build Review Sheets": three browser pages in Docs/Ashvale/Sheets for reviewing the game at a glance —
    /// ui.html (every screen and window, filled as a player sees it mid-game), characters.html (every NPC, plus the
    /// hero in each wearable item), enemies.html and models.html (every model file in Art/, by chapter and kit), each
    /// from the front and at 3/4. Plays the
    /// Town scene as a throwaway game (nothing is saved), captures, writes the pages and stops. Rerun after any UI,
    /// character or enemy change (working rules).
    /// </summary>
    public static class ReviewSheets
    {
        const string Pending = "Ashvale.ReviewSheets.Pending";
        public const string TownScene = "Assets/_Game/Scenes/Chapter1 Ashvale/Town.unity";

        [MenuItem("Ashvale/Build Review Sheets")]
        static void Build()
        {
            if (EditorApplication.isPlaying) { Debug.LogWarning("[Sheets] Stop play mode first."); return; }
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            SessionState.SetBool(Pending, true);
            EditorSceneManager.OpenScene(TownScene);
            EditorApplication.isPlaying = true;
        }

        [InitializeOnLoadMethod]
        static void Hook()
        {
            EditorApplication.playModeStateChanged -= OnPlayMode;
            EditorApplication.playModeStateChanged += OnPlayMode;
        }

        static void OnPlayMode(PlayModeStateChange change)
        {
            if (change != PlayModeStateChange.EnteredPlayMode || !SessionState.GetBool(Pending, false)) return;
            SessionState.SetBool(Pending, false);
            Run(true);
        }

        /// <summary>Start the capture in the running game (the menu does this; a play test can call it directly).</summary>
        public static void Run(bool stopAfter, bool heroOnly = false)
        {
            // a plain class on a runtime host: a component from this editor-only assembly can't go on a game object
            Core.CoroutineHost.Run(new ReviewSheetsRunner { stopAfter = stopAfter, heroOnly = heroOnly }.Run(), "Review Sheets");
        }

        /// <summary>The runner's progress (a play test reads it).</summary>
        public static string Status = "";
    }
}
