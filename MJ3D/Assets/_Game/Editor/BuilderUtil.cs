using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;

namespace Ashvale.EditorTools
{
    /// <summary>
    /// Shared by the scene builders and passes. Opening or creating a scene goes through here so unsaved edits in the
    /// open scene are never thrown away: Unity asks to save them first, and Cancel stops the tool.
    /// </summary>
    public static class BuilderUtil
    {
        /// <summary>Unsaved changes in the open scenes: ask to save them. Cancel aborts the calling tool.</summary>
        public static void KeepUnsavedWork()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
                throw new System.OperationCanceledException("Cancelled: the open scene has unsaved changes.");
        }

        public static Scene NewEmptyScene()
        {
            KeepUnsavedWork();
            return EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        }

        public static Scene OpenScene(string path)
        {
            KeepUnsavedWork();
            return EditorSceneManager.OpenScene(path, OpenSceneMode.Single);
        }
    }
}
