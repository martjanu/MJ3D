using UnityEditor;
using UnityEngine;

namespace Ashvale.EditorTools
{
    /// <summary>
    /// Materials for the dungeon stairways set into the walls (Art/Resources/Stairways, Blender/tools/stairways.py,
    /// 2026-10-27): the FBX colours come in too light, and the darkness the steps disappear into must stay black
    /// whatever torch is near (an unlit material). DG_Main is a stand-in: the game swaps in the dungeon's wall material.
    /// Menu "Ashvale/Dungeon/Set Up Stairway Materials" (safe to run again).
    /// </summary>
    public static class StairwaySetup
    {
        const string Dir = "Assets/_Game/Art/Resources/Stairways";

        [MenuItem("Ashvale/Dungeon/Set Up Stairway Materials")]
        public static void Run()
        {
            string folder = Dir + "/Materials";
            if (!AssetDatabase.IsValidFolder(folder)) AssetDatabase.CreateFolder(Dir, "Materials");
            var lit = Shader.Find("Universal Render Pipeline/Lit"); var unlit = Shader.Find("Universal Render Pipeline/Unlit");
            Make(folder, "DG_Main", lit, new Color(0.42f, 0.4f, 0.37f), 0.1f, 0f, null);
            Make(folder, "DG_Void", unlit, new Color(0.004f, 0.004f, 0.005f), 0f, 0f, null);
            Make(folder, "DG_Dusk", lit, new Color(0.03f, 0.03f, 0.035f), 0f, 0f, null);
            Make(folder, "DG_Iron", lit, new Color(0.07f, 0.07f, 0.075f), 0.45f, 0.6f, null);
            Make(folder, "DG_Wood", lit, new Color(0.24f, 0.17f, 0.11f), 0.12f, 0f, null);
            Make(folder, "DG_Flame", lit, new Color(1f, 0.62f, 0.25f), 0.3f, 0f, new Color(1f, 0.55f, 0.2f) * 3f);
            foreach (var g in AssetDatabase.FindAssets("t:Model", new[] { Dir }))
            {
                var imp = (ModelImporter)AssetImporter.GetAtPath(AssetDatabase.GUIDToAssetPath(g));
                imp.materialImportMode = ModelImporterMaterialImportMode.ImportStandard;
                imp.SearchAndRemapMaterials(ModelImporterMaterialName.BasedOnMaterialName, ModelImporterMaterialSearch.Local);
                imp.SaveAndReimport();
            }
            AssetDatabase.SaveAssets();
        }

        static void Make(string folder, string name, Shader shader, Color c, float smooth, float metal, Color? emission)
        {
            string p = folder + "/" + name + ".mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(p);
            if (m == null) { m = new Material(shader) { name = name }; AssetDatabase.CreateAsset(m, p); }
            m.shader = shader;
            m.SetColor("_BaseColor", c);
            if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", smooth);
            if (m.HasProperty("_Metallic")) m.SetFloat("_Metallic", metal);
            if (emission.HasValue) { m.EnableKeyword("_EMISSION"); m.SetColor("_EmissionColor", emission.Value); m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive; }
            m.enableInstancing = true;
            EditorUtility.SetDirty(m);
        }
    }
}
