using UnityEditor;
using UnityEngine;

namespace Ashvale.EditorTools
{
    /// <summary>
    /// Materials for the Pit kit (Art/Resources/PitKit, Blender/tools/pit_kit.py, approved 2026-10-28): one URP Lit
    /// material per Blender material, the same colours (smoothness from Blender's roughness), the flames, embers and the
    /// Bottom's fungus glowing. Generated from pit_kit.py's SPEC table.
    /// Menu "Ashvale/Chapter 6/Set Up Pit Kit Materials" (safe to run again).
    /// </summary>
    public static class PitKitSetup
    {
        public const string Dir = "Assets/_Game/Art/Resources/PitKit";
        static string folder;
        static Shader lit;

        [MenuItem("Ashvale/Chapter 6/Set Up Pit Kit Materials")]
        public static void Run()
        {
            folder = Dir + "/Materials";
            if (!AssetDatabase.IsValidFolder(folder)) AssetDatabase.CreateFolder(Dir, "Materials");
            lit = Shader.Find("Universal Render Pipeline/Lit");
            M("PK_Stone", new Color(0.34f, 0.32f, 0.3f), 0.06f, 0f, null, false);
            M("PK_StoneDark", new Color(0.21f, 0.2f, 0.19f), 0.06f, 0f, null, false);
            M("PK_Mortar", new Color(0.12f, 0.115f, 0.11f), 0.03f, 0f, null, false);
            M("PK_Flag", new Color(0.3f, 0.29f, 0.27f), 0.09f, 0f, null, false);
            M("PK_Rim", new Color(0.11f, 0.105f, 0.1f), 0.33f, 0f, null, false);
            M("PK_Iron", new Color(0.16f, 0.15f, 0.15f), 0.3f, 0.6f, null, false);
            M("PK_Rust", new Color(0.3f, 0.2f, 0.14f), 0.18f, 0.3f, null, false);
            M("PK_Wood", new Color(0.42f, 0.3f, 0.18f), 0.12f, 0f, null, false);
            M("PK_WoodDark", new Color(0.27f, 0.18f, 0.1f), 0.12f, 0f, null, false);
            M("PK_WoodOld", new Color(0.33f, 0.29f, 0.23f), 0.06f, 0f, null, false);
            M("PK_Straw", new Color(0.7f, 0.58f, 0.3f), 0.03f, 0f, null, false);
            M("PK_Rag", new Color(0.4f, 0.35f, 0.27f), 0.03f, 0f, null, false);
            M("PK_RagGrey", new Color(0.33f, 0.33f, 0.31f), 0.03f, 0f, null, false);
            M("PK_Blanket", new Color(0.3f, 0.22f, 0.15f), 0.03f, 0f, null, false);
            M("PK_Bone", new Color(0.8f, 0.75f, 0.62f), 0.12f, 0f, null, false);
            M("PK_Clay", new Color(0.55f, 0.33f, 0.2f), 0.09f, 0f, null, false);
            M("PK_Wax", new Color(0.86f, 0.8f, 0.64f), 0.24f, 0f, null, false);
            M("PK_Water", new Color(0.015f, 0.02f, 0.03f), 0.95f, 0f, null, false);
            M("PK_Moss", new Color(0.12f, 0.19f, 0.07f), 0.03f, 0f, null, false);
            M("PK_MushStem", new Color(0.78f, 0.72f, 0.6f), 0.12f, 0f, null, false);
            M("PK_MushCap", new Color(0.48f, 0.33f, 0.2f), 0.12f, 0f, null, false);
            M("PK_Lime", new Color(0.78f, 0.78f, 0.72f), 0.36f, 0f, null, false);
            M("PK_Slime", new Color(0.3f, 0.42f, 0.14f), 0.45f, 0f, null, false);
            M("PK_Rot", new Color(0.24f, 0.21f, 0.11f), 0.06f, 0f, null, false);
            M("PK_Blood", new Color(0.28f, 0.04f, 0.03f), 0.24f, 0f, null, false);
            M("PK_Sheet", new Color(0.58f, 0.56f, 0.5f), 0.03f, 0f, null, false);
            M("PK_Brick", new Color(0.5f, 0.25f, 0.17f), 0.06f, 0f, null, false);
            M("PK_Paper", new Color(0.85f, 0.8f, 0.65f), 0.06f, 0f, null, false);
            M("PK_Stew", new Color(0.45f, 0.28f, 0.14f), 0.36f, 0f, null, false);
            M("PK_Bread", new Color(0.72f, 0.5f, 0.25f), 0.09f, 0f, null, false);
            M("PK_Meat", new Color(0.55f, 0.2f, 0.17f), 0.24f, 0f, null, false);
            M("PK_Fat", new Color(0.85f, 0.75f, 0.62f), 0.24f, 0f, null, false);
            M("PK_Apple", new Color(0.62f, 0.55f, 0.18f), 0.24f, 0f, null, false);
            M("PK_GlassGreen", new Color(0.3f, 0.7f, 0.28f), 0.51f, 0f, null, false);
            M("PK_GlassShard", new Color(0.62f, 0.74f, 0.7f), 0.85f, 0.1f, null, false);   // the glass knife (2026-11-07)
            M("PK_StoneHead", new Color(0.4f, 0.38f, 0.35f), 0.1f, 0f, null, false);   // the flail's stone
            M("PK_Flood", new Color(0.13f, 0.17f, 0.15f), 0.93f, 0.15f, null, false);   // a flooded floor's water (2026-11-07)
            M("PK_Scratch", new Color(0.62f, 0.6f, 0.55f), 0.03f, 0f, null, false);     // the first prisoner's marks
            M("PK_GlassRed", new Color(0.78f, 0.15f, 0.13f), 0.51f, 0f, null, false);
            M("PK_GlassGold", new Color(0.95f, 0.75f, 0.25f), 0.6f, 0f, new Color(1f, 0.8f, 0.3f) * 0.6f, false);   // the pure antidote (2026-11-07)
            M("PK_MossBitter", new Color(0.2f, 0.24f, 0.08f), 0.03f, 0f, null, false);   // the bitter moss
            M("PK_MossTip", new Color(0.72f, 0.68f, 0.38f), 0.1f, 0f, null, false);
            M("PK_Mud", new Color(0.27f, 0.21f, 0.15f), 0.05f, 0f, null, false);        // the road in (backlog 57)
            M("PK_GrassDry", new Color(0.32f, 0.34f, 0.17f), 0.05f, 0f, null, false);
            M("PK_Slate", new Color(0.19f, 0.2f, 0.22f), 0.2f, 0f, null, false);
            M("PK_Bark", new Color(0.23f, 0.19f, 0.15f), 0.05f, 0f, null, false);
            M("PK_Cork", new Color(0.55f, 0.4f, 0.25f), 0.06f, 0f, null, false);
            M("PK_Chalk", new Color(0.85f, 0.85f, 0.8f), 0.03f, 0f, null, false);
            M("PK_Pebble", new Color(0.5f, 0.49f, 0.46f), 0.12f, 0f, null, false);
            M("PK_Rope", new Color(0.55f, 0.45f, 0.3f), 0.06f, 0f, null, false);
            M("PK_Sack", new Color(0.62f, 0.53f, 0.37f), 0.03f, 0f, null, false);
            M("PK_Card", new Color(0.88f, 0.85f, 0.78f), 0.12f, 0f, null, false);
            M("PK_CardRed", new Color(0.6f, 0.12f, 0.1f), 0.12f, 0f, null, false);
            M("PK_Leather", new Color(0.32f, 0.22f, 0.14f), 0.15f, 0f, null, false);
            M("PK_Brass", new Color(0.7f, 0.55f, 0.25f), 0.39f, 0.8f, null, false);
            M("PK_Onion", new Color(0.75f, 0.6f, 0.4f), 0.24f, 0f, null, false);
            M("PK_Cheese", new Color(0.92f, 0.76f, 0.36f), 0.24f, 0f, null, false);
            M("PK_CheeseRind", new Color(0.72f, 0.48f, 0.2f), 0.18f, 0f, null, false);
            M("PK_FishSkin", new Color(0.6f, 0.6f, 0.56f), 0.33f, 0f, null, false);
            M("PK_Salt", new Color(0.9f, 0.9f, 0.86f), 0.06f, 0f, null, false);
            M("PK_Porridge", new Color(0.8f, 0.72f, 0.56f), 0.27f, 0f, null, false);
            M("PK_Flame", new Color(1f, 0.6f, 0.2f), 0.3f, 0f, new Color(1f, 0.55f, 0.18f) * 3.6f, true);
            M("PK_Ember", new Color(0.9f, 0.3f, 0.08f), 0.24f, 0f, new Color(1f, 0.35f, 0.08f) * 2.4f, true);
            M("PK_GlowFungus", new Color(0.35f, 0.8f, 0.65f), 0.3f, 0f, new Color(0.25f, 0.85f, 0.65f) * 0.96f, true);
            M("PK_Soot", new Color(0.06f, 0.055f, 0.05f), 0.03f, 0f, null, false);
            BlenderPropMaterials.Remap(Dir);
            // the kit's meshes are dressing: no import-time colliders, the game adds its own
            foreach (var g in AssetDatabase.FindAssets("t:Model", new[] { Dir }))
            {
                var imp = (ModelImporter)AssetImporter.GetAtPath(AssetDatabase.GUIDToAssetPath(g));
                if (imp.addCollider || imp.importAnimation || imp.isReadable) { imp.addCollider = false; imp.importAnimation = false; imp.animationType = ModelImporterAnimationType.None; imp.SaveAndReimport(); }
            }
        }

        static void M(string name, Color c, float smooth, float metal, Color? emission, bool glows)
        {
            var m = BlenderPropMaterials.Make(folder, name, lit, c, smooth, metal, emission);
            if (glows) m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None;
        }
    }
}
