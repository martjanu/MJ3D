using System.Collections.Generic;
using Ashvale.Mountain;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Ashvale.EditorTools
{
    /// <summary>
    /// The title menu's backdrop for a Chapter VIII save (the user: "the wide mountains and the open land, and Emberfall
    /// seen somewhere nearby"): a snowfield ringed by peaks under a grey afternoon, snow drifting down, and far across it
    /// Emberfall's roofs and lit windows. Scenery only. Menu "Ashvale/Chapter 8/Build title backdrop (scene)".
    /// </summary>
    public static partial class GreyspineBuilder
    {
        public const string TitlePath = SceneDir + "/GreyspineTitle.unity";

        [MenuItem("Ashvale/Chapter 8/Build title backdrop (scene)")]
        public static void BuildTitle()
        {
            if (EditorApplication.isPlaying) { Debug.LogWarning("[Greyspine] stop play mode first"); return; }
            groundLayer = LayerMask.NameToLayer("Ground");
            var scene = BuilderUtil.NewEmptyScene();
            GameLighting();
            var root = new GameObject("Title Mountains").transform;
            var sh = new Shape { index = 9, y0 = 18f, y1 = 40f, ridge = 40f, wayAmp = 0f, wayFreq = 0f, wayPhase = 0f, wayX = 200f,
                                 snowLine = -50f, baseAltitude = 1900f, southOpen = false, northOpen = false,
                                 shelf = new Vector2(0f, 0f), shelfR = 70f, shelfY = 22f };
            var terrain = RegionTerrain(root, sh);
            DressRegion(root, sh, terrain);
            // Emberfall, far across the snowfield: its roofs, the tower, lamps and lit windows
            var village = new GameObject("Emberfall (far)").transform; village.SetParent(root, false);
            Vector3 vc = new Vector3(-42f, 0f, 46f);   // on the far side of the snowfield, still on the flat
            vc.y = sh.HeightAt(vc.x, vc.z);
            village.localPosition = vc;
            var rng = new System.Random(8801);
            (string kit, float x, float z)[] houses =
            {
                ("GK_MageTower", 0f, 10f), ("GK_House", -12f, 2f), ("GK_House", 10f, 0f), ("GK_HouseSmall", -4f, -8f), ("GK_HouseSmall", 6f, -10f),
                ("GK_House", -18f, 14f), ("GK_HouseSmall", 16f, 12f), ("GK_Palisade", -8f, -16f), ("GK_Palisade", -4f, -16f), ("GK_Palisade", 0f, -16f),
                ("GK_Gate", 6f, -16.5f), ("GK_Palisade", 11f, -16f), ("GK_Palisade", 15f, -16f),
            };
            foreach (var h in houses)
            {
                float y = sh.HeightAt(vc.x + h.x, vc.z + h.z) - vc.y;
                var go = Kit(h.kit, village, new Vector3(h.x, y, h.z), h.kit == "GK_Palisade" || h.kit == "GK_Gate" ? 0f : 180f + (float)(rng.NextDouble() * 30 - 15), 1f);
                if (go == null || h.kit == "GK_Palisade" || h.kit == "GK_Gate") continue;
                var l = new GameObject("Window Light").AddComponent<Light>();
                l.transform.SetParent(go.transform, false); l.transform.localPosition = new Vector3(0f, 2f, -3f);
                l.type = LightType.Point; l.range = 9f; l.intensity = 1.6f; l.color = new Color(1f, 0.68f, 0.35f); l.shadows = LightShadows.None;
            }
            Snowfall(root, terrain);
            EditorSceneManager.SaveScene(scene, TitlePath);
            Paint(terrain);
            EditorSceneManager.SaveScene(scene, TitlePath);
            var scenes = new List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
            if (!scenes.Exists(s => s.path == TitlePath)) scenes.Add(new EditorBuildSettingsScene(TitlePath, true));
            EditorBuildSettings.scenes = scenes.ToArray();
            AssetDatabase.SaveAssets();
            Debug.Log("[Greyspine] title backdrop built: " + TitlePath);
        }
    }
}
