using System.Globalization;
using System.IO;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEngine;

namespace Ashvale.EditorTools
{
    /// <summary>
    /// The canopy kit's and the Keep pieces' materials (Blender/tools/canopy_kit.py, built on forest_kit.py's colour
    /// table): one URP Lit material per colour key, made from the scripts' own numbers (the FBX colours arrive in the
    /// wrong colour space), then the models remapped to them. Run after every export; the scene builder runs it too.
    /// </summary>
    public static class CanopyKitSetup
    {
        static readonly string[] Dirs = { "Assets/_Game/Art/Resources/Canopy", "Assets/_Game/Art/Resources/Keep" };
        static readonly string[] Scripts = { "../Blender/tools/forest_kit.py", "../Blender/tools/canopy_kit.py", "../Blender/tools/canopy_kit_extra.py", "../Blender/tools/ch12_keep_kit.py" };

        [MenuItem("Ashvale/Chapter 10/Set Up Canopy Kit Materials")]
        public static void Run()
        {
            var lit = Shader.Find("Universal Render Pipeline/Lit");
            var rx = new Regex("\"(\\w+)\":\\s*\\(\\(([\\d.]+),\\s*([\\d.]+),\\s*([\\d.]+)\\),\\s*([\\d.]+)(?:,\\s*([\\d.]+))?\\)");
            int n = 0;
            foreach (var dir in Dirs)
            {
                if (!AssetDatabase.IsValidFolder(dir)) continue;
                string folder = dir + "/Materials";
                if (!AssetDatabase.IsValidFolder(folder)) AssetDatabase.CreateFolder(dir, "Materials");
                foreach (var script in Scripts)
                {
                    string path = Path.GetFullPath(Path.Combine(Application.dataPath, "..", script));
                    if (!File.Exists(path)) { Debug.LogWarning("[CanopyKit] can't find " + path); continue; }
                    foreach (Match m in rx.Matches(File.ReadAllText(path)))
                    {
                        string key = m.Groups[1].Value;
                        if (key.StartsWith("keep_") && !dir.EndsWith("/Keep")) continue;   // ch12_keep_kit.py's colours are the Keep's alone
                        float F(int i) => float.Parse(m.Groups[i].Value, CultureInfo.InvariantCulture);
                        var c = new Color(F(2), F(3), F(4));
                        float rough = F(5), metal = m.Groups[6].Success ? F(6) : 0f;
                        float smooth = key == "water" ? 0.95f : (1f - rough) * 0.6f;
                        Color? glow = key == "glow_cap" ? new Color(0.3f, 1.2f, 0.8f) : key == "ember" ? new Color(1.6f, 0.6f, 0.15f) : key == "glass" ? new Color(1.2f, 0.85f, 0.45f) : key == "amber" ? new Color(0.9f, 0.45f, 0.08f)
                            : key == "keep_ember" ? new Color(1.6f, 0.6f, 0.15f) : key == "keep_flame" ? new Color(1.4f, 0.9f, 0.4f)
                            : key == "keep_violet" ? new Color(0.9f, 0.5f, 1.6f) : key == "keep_crystal" ? new Color(0.35f, 0.18f, 0.6f) : (Color?)null;
                        BlenderPropMaterials.Make(folder, "FK_" + Title(key), lit, c, smooth, metal, glow);
                        n++;
                    }
                }
                BlenderPropMaterials.Remap(dir);
                foreach (var g in AssetDatabase.FindAssets("t:Model", new[] { dir }))
                {
                    var imp = (ModelImporter)AssetImporter.GetAtPath(AssetDatabase.GUIDToAssetPath(g));
                    if (imp.addCollider || imp.importAnimation) { imp.addCollider = false; imp.importAnimation = false; imp.animationType = ModelImporterAnimationType.None; imp.SaveAndReimport(); }
                }
            }
            AssetDatabase.SaveAssets();
            Debug.Log("[CanopyKit] " + n + " materials");
        }

        /// <summary>"bark_jungle" → "BarkJungle" (Blender's key.title() without the underscores).</summary>
        static string Title(string key)
        {
            var parts = key.Split('_');
            for (int i = 0; i < parts.Length; i++) if (parts[i].Length > 0) parts[i] = char.ToUpperInvariant(parts[i][0]) + parts[i].Substring(1).ToLowerInvariant();
            return string.Join("", parts);
        }
    }
}
