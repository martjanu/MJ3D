using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace Ashvale.EditorTools
{
    /// <summary>
    /// Windows player builds for Steam. The scene list comes from Build Settings; a release build leaves out the
    /// developer scenes (anything under Scenes/Dev/), a development build keeps them. Builds go to Builds/ at the
    /// repo root (git-ignored), one folder per kind.
    /// </summary>
    public static class ReleaseBuild
    {
        const string DevSceneFolder = "Assets/_Game/Scenes/Dev/";

        [MenuItem("Ashvale/Build/Windows Release")]
        static void BuildRelease() => Build(false);

        [MenuItem("Ashvale/Build/Windows Development")]
        static void BuildDevelopment() => Build(true);

        /// <summary>The scenes a build gets: enabled Build Settings scenes, minus the developer ones in a release.</summary>
        public static string[] Scenes(bool development) => EditorBuildSettings.scenes
            .Where(s => s.enabled && File.Exists(s.path) && (development || !s.path.StartsWith(DevSceneFolder)))
            .Select(s => s.path).ToArray();

        static void Build(bool development)
        {
            if (!UnityEditor.SceneManagement.EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            string root = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "..", "Builds", development ? "Windows-Dev" : "Windows"));
            var options = new BuildPlayerOptions
            {
                scenes = Scenes(development),
                locationPathName = Path.Combine(root, PlayerSettings.productName + ".exe"),
                target = BuildTarget.StandaloneWindows64,
                options = development ? BuildOptions.Development : BuildOptions.None,
            };
            var report = BuildPipeline.BuildPlayer(options);
            var sum = report.summary;
            // a development build run outside Steam needs the App ID beside the exe; a release gets it from Steam
            if (sum.result == BuildResult.Succeeded && development)
                File.WriteAllText(Path.Combine(root, "steam_appid.txt"), Platform.SteamService.AppId.ToString());
            if (sum.result == BuildResult.Succeeded)
                Debug.Log($"[Build] {(development ? "Development" : "Release")} build: {options.scenes.Length} scenes, {sum.totalSize / (1024 * 1024)} MB, {sum.totalTime.TotalMinutes:0.0} min → {options.locationPathName}");
            else
                Debug.LogError($"[Build] {sum.result}: {sum.totalErrors} errors. See the console above.");
        }
    }
}
