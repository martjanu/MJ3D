using UnityEditor;
using UnityEngine;

namespace Ashvale.EditorTools
{
    /// <summary>
    /// Materials for the cutscene props and the talking mouth (Blender/tools/cutscene_props.py and mouth.py, approved
    /// 2026-10-28): the ghost galleon's boarding plank, the scene boat and its oar, the survivor's canvas bundle,
    /// Sunwell's debris (Art/Resources/CutsceneProps), and the mouth every speaking character wears
    /// (Art/Resources/Characters/Mouth.fbx). Menu "Ashvale/Set Up Cutscene Prop and Mouth Materials" (safe to run again).
    /// </summary>
    public static class CutscenePropSetup
    {
        const string Props = "Assets/_Game/Art/Resources/CutsceneProps", Chars = "Assets/_Game/Art/Resources/Characters";

        [MenuItem("Ashvale/Set Up Cutscene Prop and Mouth Materials")]
        public static void Run()
        {
            var lit = Shader.Find("Universal Render Pipeline/Lit");
            string pf = Folder(Props);
            BlenderPropMaterials.Make(pf, "CP_GhostWood", lit, new Color(0.2f, 0.19f, 0.16f), 0.08f, 0f, null);
            BlenderPropMaterials.Make(pf, "CP_GhostWoodDark", lit, new Color(0.12f, 0.11f, 0.1f), 0.08f, 0f, null);
            BlenderPropMaterials.Make(pf, "CP_Iron", lit, new Color(0.16f, 0.15f, 0.15f), 0.45f, 0.6f, null);
            BlenderPropMaterials.Make(pf, "CP_Wood", lit, new Color(0.42f, 0.3f, 0.18f), 0.15f, 0f, null);
            BlenderPropMaterials.Make(pf, "CP_WoodDark", lit, new Color(0.27f, 0.18f, 0.1f), 0.15f, 0f, null);
            BlenderPropMaterials.Make(pf, "CP_Canvas", lit, new Color(0.62f, 0.55f, 0.42f), 0.05f, 0f, null);
            BlenderPropMaterials.Make(pf, "CP_Rope", lit, new Color(0.55f, 0.45f, 0.3f), 0.08f, 0f, null);
            BlenderPropMaterials.Make(pf, "CP_Adobe", lit, new Color(0.72f, 0.55f, 0.38f), 0.05f, 0f, null);
            BlenderPropMaterials.Make(pf, "CP_AdobeDark", lit, new Color(0.55f, 0.4f, 0.27f), 0.05f, 0f, null);
            BlenderPropMaterials.Make(pf, "CP_Barnacle", lit, new Color(0.55f, 0.57f, 0.5f), 0.1f, 0f, null);
            BlenderPropMaterials.Remap(Props);
            string cf = Folder(Chars);
            BlenderPropMaterials.Make(cf, "mouth_dark", lit, new Color(0.12f, 0.03f, 0.04f), 0.1f, 0f, null);
            BlenderPropMaterials.Make(cf, "teeth", lit, new Color(0.95f, 0.93f, 0.86f), 0.45f, 0f, null);
            BlenderPropMaterials.Make(cf, "lips", lit, new Color(0.48f, 0.2f, 0.19f), 0.3f, 0f, null);
            BlenderPropMaterials.Make(cf, "tongue", lit, new Color(0.78f, 0.36f, 0.38f), 0.35f, 0f, null);
            BlenderPropMaterials.Remap(Chars);
        }

        static string Folder(string dir)
        {
            string f = dir + "/Materials";
            if (!AssetDatabase.IsValidFolder(f)) AssetDatabase.CreateFolder(dir, "Materials");
            return f;
        }
    }
}
