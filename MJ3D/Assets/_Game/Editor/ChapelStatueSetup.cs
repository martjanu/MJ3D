using UnityEditor;
using UnityEngine;

namespace Ashvale.EditorTools
{
    /// <summary>
    /// Materials for the Sea Chapel's four stone statues (Art/Resources/ChapelStatues, Blender/tools/chapel_statues.py,
    /// approved 2026-10-28): weathered grey stone, a darker plinth, lichen, and the near-black of the deep-cut eyes,
    /// the hood's shadow and the worn name plate. <c>ChapelStage</c> loads them by name.
    /// Menu "Ashvale/Chapter 4/Set Up Chapel Statue Materials" (safe to run again).
    /// </summary>
    public static class ChapelStatueSetup
    {
        const string Dir = "Assets/_Game/Art/Resources/ChapelStatues";

        [MenuItem("Ashvale/Chapter 4/Set Up Chapel Statue Materials")]
        public static void Run()
        {
            string folder = Dir + "/Materials";
            if (!AssetDatabase.IsValidFolder(folder)) AssetDatabase.CreateFolder(Dir, "Materials");
            var lit = Shader.Find("Universal Render Pipeline/Lit");
            BlenderPropMaterials.Make(folder, "CS_Stone", lit, new Color(0.34f, 0.34f, 0.32f), 0.08f, 0f, null);
            BlenderPropMaterials.Make(folder, "CS_Plinth", lit, new Color(0.27f, 0.26f, 0.25f), 0.08f, 0f, null);
            BlenderPropMaterials.Make(folder, "CS_Lichen", lit, new Color(0.22f, 0.28f, 0.13f), 0.05f, 0f, null);
            BlenderPropMaterials.Make(folder, "CS_Dark", lit, new Color(0.12f, 0.12f, 0.11f), 0.05f, 0f, null);
            BlenderPropMaterials.Remap(Dir);
        }
    }
}
