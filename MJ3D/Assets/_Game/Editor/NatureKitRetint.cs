using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace Ashvale.EditorTools
{
    /// <summary>
    /// The Kenney nature kit ships with a turquoise palette; Ashvale wants warmer greens and browns.
    /// Creates one URP material per kit material name and remaps every FBX in the Nature folder to it.
    /// Menu: Ashvale / Retint Nature Kit.
    /// </summary>
    public static class NatureKitRetint
    {
        const string Dir = "Assets/_Game/Art/Kenney/Nature";
        const string MatDir = Dir + "/Materials";

        static readonly Dictionary<string, Color> Palette = new Dictionary<string, Color>
        {
            { "leafsGreen", new Color(0.33f, 0.62f, 0.27f) },
            { "leafsDark", new Color(0.2f, 0.46f, 0.22f) },
            { "leafsFall", new Color(0.9f, 0.5f, 0.2f) },
            { "grass", new Color(0.38f, 0.64f, 0.28f) },
            { "woodBark", new Color(0.45f, 0.31f, 0.19f) },
            { "woodBarkDark", new Color(0.36f, 0.25f, 0.16f) },
            { "wood", new Color(0.62f, 0.44f, 0.27f) },
            { "woodDark", new Color(0.48f, 0.33f, 0.2f) },
            { "woodInner", new Color(0.85f, 0.72f, 0.55f) },
            { "woodBirch", new Color(0.92f, 0.88f, 0.8f) },
            { "stone", new Color(0.62f, 0.62f, 0.6f) },
            { "stoneDark", new Color(0.46f, 0.46f, 0.45f) },
            { "dirt", new Color(0.52f, 0.38f, 0.25f) },
            { "dirtDark", new Color(0.4f, 0.28f, 0.18f) },
            { "colorRed", new Color(0.8f, 0.25f, 0.25f) },
            { "colorRedDark", new Color(0.62f, 0.18f, 0.18f) },
            { "colorTan", new Color(0.9f, 0.7f, 0.45f) },
            { "colorYellow", new Color(0.95f, 0.75f, 0.3f) },
            { "colorPurple", new Color(0.6f, 0.5f, 0.85f) },
            { "colorWhite", new Color(0.95f, 0.95f, 0.92f) },
            { "water", new Color(0.45f, 0.7f, 0.9f) },
            { "corn", new Color(0.9f, 0.75f, 0.4f) },
            { "_defaultMat", Color.white },
        };

        [MenuItem("Ashvale/Retint Nature Kit")]
        public static void Retint()
        {
            if (!AssetDatabase.IsValidFolder(MatDir)) AssetDatabase.CreateFolder(Dir, "Materials");
            var shader = Shader.Find("Universal Render Pipeline/Lit");
            var mats = new Dictionary<string, Material>();
            int remapped = 0;
            foreach (var guid in AssetDatabase.FindAssets("t:Model", new[] { Dir }))
            {
                var path = AssetDatabase.GUIDToAssetPath(guid);
                var imp = AssetImporter.GetAtPath(path) as ModelImporter;
                if (imp == null) continue;
                bool changed = false;
                foreach (var o in AssetDatabase.LoadAllAssetsAtPath(path))
                {
                    if (!(o is Material src)) continue;
                    if (!mats.TryGetValue(src.name, out var mat))
                    {
                        string mp = MatDir + "/" + src.name + ".mat";
                        mat = AssetDatabase.LoadAssetAtPath<Material>(mp);
                        if (mat == null)
                        {
                            mat = new Material(shader) { name = src.name };
                            AssetDatabase.CreateAsset(mat, mp);
                        }
                        var c = Palette.TryGetValue(src.name, out var pc) ? pc : (src.HasProperty("_BaseColor") ? src.GetColor("_BaseColor") : Color.white);
                        mat.SetColor("_BaseColor", c);
                        mat.SetFloat("_Smoothness", 0.15f);
                        EditorUtility.SetDirty(mat);
                        mats[src.name] = mat;
                    }
                    imp.AddRemap(new AssetImporter.SourceAssetIdentifier(typeof(Material), src.name), mat);
                    changed = true;
                }
                if (changed) { imp.SaveAndReimport(); remapped++; }
            }
            AssetDatabase.SaveAssets();
            Debug.Log("[NatureKitRetint] remapped " + remapped + " models, " + mats.Count + " materials");
        }
    }
}
