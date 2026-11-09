using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Ashvale.EditorTools
{
    /// <summary>
    /// The Crown Council's hall gets its own set (the interiors audit; the user, 2026-11-09). Its cutscene set stands in
    /// three scenes: Chapter VI's opening in Pit.unity (<see cref="PitOpeningSets"/>), and Chapter VII's Wildwood and
    /// Chapter IX's Westlands (WildwoodBuilder.CouncilHall). It was built from Ashvale's stone kit and candlesticks and
    /// Kenney's column, table and banner. Now it uses the Keep's own pieces (Blender/tools/crown_hall.py →
    /// Art/Props/CrownKeep/CK_*), which keep the pivots and proportions of what they replace: every piece is swapped in
    /// place, at the same transform. The builders use the CK pieces from now on. Runs on the open scene and can run again.
    /// </summary>
    public static class CouncilHallOwnPass
    {
        public const string Dir = "Assets/_Game/Art/Props/CrownKeep/";

        /// <summary>What each borrowed piece becomes (by the end of its asset path).</summary>
        public static readonly Dictionary<string, string> Map = new Dictionary<string, string>
        {
            { "Ashvale/Kit/AVK_FloorStone.fbx", "CK_FloorStone" }, { "Ashvale/Kit/AVK_StoneWall.fbx", "CK_Wall" },
            { "Ashvale/Kit/AVK_StoneWallWindow.fbx", "CK_WallWindow" }, { "MiniDungeon/column.fbx", "CK_Column" },
            { "MiniDungeon/banner.fbx", "CK_Banner" }, { "MiniDungeon/table.fbx", "CK_Table" },
            { "Interiors/AV_AdventurersGuild_CandleRing.fbx", "CK_CandleCrown" }, { "Interiors/AV_Alchemist_Candlestick_12x120x12.fbx", "CK_Candlestick" },
        };

        [MenuItem("Ashvale/Council Hall: its own pieces (open scene)")]
        static void Menu()
        {
            if (EditorApplication.isPlaying) { Debug.LogWarning("Stop play mode first."); return; }
            Debug.Log("[Council Hall] " + Run());
        }

        public static string Run()
        {
            SetUpMaterials();
            int n = 0, halls = 0;
            foreach (var t in Object.FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (t == null || t.name != "Council Hall") continue;
                halls++;
                foreach (var c in new List<Transform>(t.GetComponentsInChildren<Transform>(true)))
                {
                    if (c == null || c == t || !PrefabUtility.IsAnyPrefabInstanceRoot(c.gameObject)) continue;
                    var orig = PrefabUtility.GetCorrespondingObjectFromOriginalSource(c.gameObject);
                    string path = orig != null ? AssetDatabase.GetAssetPath(orig) : "";
                    string own = null;
                    foreach (var kv in Map) if (path.EndsWith(kv.Key)) own = kv.Value;
                    if (own == null) continue;
                    var src = AssetDatabase.LoadAssetAtPath<GameObject>(Dir + own + ".fbx");
                    if (src == null) { Debug.LogWarning("[Council Hall] no " + own); continue; }
                    var go = (GameObject)PrefabUtility.InstantiatePrefab(src, c.parent);
                    go.transform.SetSiblingIndex(c.GetSiblingIndex());
                    go.transform.localPosition = c.localPosition; go.transform.localRotation = c.localRotation; go.transform.localScale = c.localScale;
                    go.layer = c.gameObject.layer; go.isStatic = c.gameObject.isStatic;
                    Object.DestroyImmediate(c.gameObject);
                    n++;
                }
            }
            if (n > 0) EditorSceneManager.MarkSceneDirty(UnityEngine.SceneManagement.SceneManager.GetActiveScene());
            return halls + " hall(s), " + n + " pieces swapped";
        }

        /// <summary>The set's shared URP materials (CrownKeep/Materials, one per Blender material), the FBX remapped.</summary>
        public static void SetUpMaterials()
        {
            string folder = Dir + "Materials";
            if (!AssetDatabase.IsValidFolder(folder)) AssetDatabase.CreateFolder(Dir.TrimEnd('/'), "Materials");
            var shader = Shader.Find("Universal Render Pipeline/Lit");
            foreach (var g in AssetDatabase.FindAssets("t:Model", new[] { Dir.TrimEnd('/') }))
            {
                string path = AssetDatabase.GUIDToAssetPath(g);
                foreach (var a in AssetDatabase.LoadAllAssetsAtPath(path))
                {
                    if (!(a is Material m)) continue;
                    string mp = folder + "/" + m.name + ".mat";
                    if (AssetDatabase.LoadAssetAtPath<Material>(mp) != null) continue;
                    var nm = new Material(shader) { name = m.name };
                    var col = m.HasProperty("_BaseColor") ? m.GetColor("_BaseColor") : m.color;
                    nm.SetColor("_BaseColor", col);
                    bool shiny = m.name.EndsWith("Gold") || m.name.Contains("Glass") || m.name.EndsWith("Marble");
                    nm.SetFloat("_Smoothness", shiny ? 0.6f : 0.15f);
                    if (m.name.EndsWith("Gold")) nm.SetFloat("_Metallic", 0.6f);
                    if (m.name.EndsWith("Flame")) { nm.EnableKeyword("_EMISSION"); nm.SetColor("_EmissionColor", col * 3f); nm.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive; }
                    nm.enableInstancing = true;
                    AssetDatabase.CreateAsset(nm, mp);
                }
                var imp = (ModelImporter)AssetImporter.GetAtPath(path);
                imp.materialImportMode = ModelImporterMaterialImportMode.ImportStandard;
                imp.SearchAndRemapMaterials(ModelImporterMaterialName.BasedOnMaterialName, ModelImporterMaterialSearch.Local);
                imp.SaveAndReimport();
            }
            AssetDatabase.SaveAssets();
        }
    }
}
