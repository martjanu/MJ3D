using UnityEditor;
using UnityEngine;

namespace Ashvale.EditorTools
{
    /// <summary>
    /// Chapter IV's own props and the camp tent (backlog 1, the interiors audit; the user, 2026-11-09): the models
    /// Blender/tools/c4_galleon_props.py exports into Art/Resources/Galleon and Art/Resources/Camp. This gives every
    /// material in them a URP Lit material of its own (Art/Chapter4/PropMaterials, colour from the FBX; the lamps,
    /// runes and embers glow, the deckhouse's boards a little so they read in the fog), remaps the models onto them,
    /// and imports them without colliders, rigs or animation. Runtime code loads them through World.PropModels.
    /// Run again after a re-export.
    /// </summary>
    public static class GalleonPropsBuilder
    {
        static readonly string[] ModelDirs = { "Assets/_Game/Art/Resources/Galleon", "Assets/_Game/Art/Resources/Camp" };
        const string MatDir = "Assets/_Game/Art/Chapter4/PropMaterials";

        /// <summary>Emission strength by material name (× its colour); everything else is plain lit.</summary>
        static float Glow(string name)
        {
            switch (name)
            {
                case "GL_LanternGlow": return 2.2f;
                case "GL_RuneGlow": return 2.2f;
                case "GL_Ember": return 2.0f;
                case "GL_HouseBoard": case "GL_HouseBoardDark": case "GL_HouseTrim": return 0.25f;
                default: return 0f;
            }
        }

        static float Smoothness(string name)
        {
            if (name.Contains("Glass")) return 0.75f;
            if (name == "GL_Brass" || name == "GL_Gold" || name == "GL_Iron") return 0.35f;
            if (name == "GL_Salt") return 0.05f;
            return 0.12f;
        }

        [MenuItem("Ashvale/Chapter 4/Set up the galleon's prop models")]
        static void Menu()
        {
            if (EditorApplication.isPlaying) { Debug.LogWarning("Stop play mode first."); return; }
            Debug.Log("[Galleon props] " + Run());
        }

        public static string Run()
        {
            if (!AssetDatabase.IsValidFolder(MatDir)) AssetDatabase.CreateFolder("Assets/_Game/Art/Chapter4", "PropMaterials");
            var shader = Shader.Find("Universal Render Pipeline/Lit");
            int models = 0, made = 0;
            foreach (var g in AssetDatabase.FindAssets("t:Model", ModelDirs))
            {
                string path = AssetDatabase.GUIDToAssetPath(g);
                var imp = (ModelImporter)AssetImporter.GetAtPath(path);
                bool dirty = false;
                if (imp.addCollider) { imp.addCollider = false; dirty = true; }
                if (imp.animationType != ModelImporterAnimationType.None) { imp.animationType = ModelImporterAnimationType.None; dirty = true; }
                if (imp.importAnimation) { imp.importAnimation = false; dirty = true; }
                if (imp.importCameras || imp.importLights) { imp.importCameras = false; imp.importLights = false; dirty = true; }
                if (imp.isReadable) { imp.isReadable = false; dirty = true; }
                foreach (var a in AssetDatabase.LoadAllAssetsAtPath(path))
                {
                    if (!(a is Material m)) continue;
                    string mp = MatDir + "/" + m.name + ".mat";
                    if (AssetDatabase.LoadAssetAtPath<Material>(mp) != null) continue;
                    var nm = new Material(shader) { name = m.name };
                    var col = m.HasProperty("_BaseColor") ? m.GetColor("_BaseColor") : m.color;
                    col.a = 1f;
                    nm.SetColor("_BaseColor", col);
                    nm.SetFloat("_Smoothness", Smoothness(m.name));
                    float glow = Glow(m.name);
                    if (glow > 0f)
                    {
                        nm.EnableKeyword("_EMISSION"); nm.SetColor("_EmissionColor", col * glow);
                        nm.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
                    }
                    nm.enableInstancing = true;
                    AssetDatabase.CreateAsset(nm, mp);
                    made++;
                }
                if (imp.materialImportMode != ModelImporterMaterialImportMode.ImportStandard || imp.materialLocation != ModelImporterMaterialLocation.InPrefab)
                {
                    imp.materialImportMode = ModelImporterMaterialImportMode.ImportStandard;
                    imp.materialLocation = ModelImporterMaterialLocation.InPrefab;
                    dirty = true;
                }
                // every slot onto its own material in PropMaterials (by name)
                imp.SearchAndRemapMaterials(ModelImporterMaterialName.BasedOnMaterialName, ModelImporterMaterialSearch.Everywhere);
                if (dirty) imp.SaveAndReimport(); else AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
                models++;
            }
            AssetDatabase.SaveAssets();
            return models + " models set up, " + made + " materials made in " + MatDir;
        }
    }
}
