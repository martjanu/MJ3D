using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEngine;

namespace Ashvale.EditorTools
{
    /// <summary>
    /// Materials for the Greyspine kit (Art/GreyspineKit, Blender/tools/greyspine_kit.py): one URP Lit material per
    /// Blender material, read from the forest kit's SPEC table and the Greyspine kit's GK_SPEC (the kit uses both).
    /// Lamps, glowstone and the crystal glow; the trees and the snow on them sway (the Wind Lit shader).
    /// Menu "Ashvale/Chapter 8/Set Up Greyspine Kit Materials" (safe to run again).
    /// </summary>
    public static class GreyspineKitSetup
    {
        public const string Dir = "Assets/_Game/Art/GreyspineKit";
        static readonly string[] Scripts = { "../Blender/tools/forest_kit.py", "../Blender/tools/greyspine_kit.py" };

        public static bool Ready => AssetDatabase.LoadAssetAtPath<GameObject>(Dir + "/GK_SnowPine.fbx") != null;

        static readonly Dictionary<string, Color> Glows = new Dictionary<string, Color>
        {
            { "LampGlass", new Color(1f, 0.7f, 0.35f) * 2.2f }, { "Glow", new Color(0.45f, 0.85f, 1f) * 2.4f }, { "Crystal", new Color(0.55f, 0.2f, 0.85f) * 1.4f }, { "CaveCrystal", new Color(0.35f, 0.6f, 1f) * 1.6f },
        };
        static readonly string[] Trunks = { "Bark", "BarkDark", "BarkGrey", "FrostBark", "Wither", "WitherDark", "SnowTree" };
        static readonly string[] Flex = { "Pine", "PineLight", "DeadGrass" };

        [MenuItem("Ashvale/Chapter 8/Set Up Greyspine Kit Materials")]
        public static void Run()
        {
            string folder = Dir + "/Materials";
            if (!AssetDatabase.IsValidFolder(Dir)) { Debug.LogWarning("[GreyspineKit] export the kit first (greyspine_kit.py -- export)"); return; }
            if (!AssetDatabase.IsValidFolder(folder)) AssetDatabase.CreateFolder(Dir, "Materials");
            var lit = Shader.Find("Universal Render Pipeline/Lit");
            var rx = new Regex("\"(\\w+)\":\\s*\\(\\(([\\d.]+),\\s*([\\d.]+),\\s*([\\d.]+)\\),\\s*([\\d.]+)(?:,\\s*([\\d.]+))?\\)");
            int n = 0;
            foreach (var script in Scripts)
            {
                string path = Path.GetFullPath(Path.Combine(Application.dataPath, "..", script));
                if (!File.Exists(path)) { Debug.LogWarning("[GreyspineKit] can't find " + path); continue; }
                foreach (Match m in rx.Matches(File.ReadAllText(path)))
                {
                    string key = Title(m.Groups[1].Value);
                    float F(int i) => float.Parse(m.Groups[i].Value, CultureInfo.InvariantCulture);
                    var c = new Color(F(2), F(3), F(4));
                    float rough = F(5), metal = m.Groups[6].Success ? F(6) : 0f;
                    Color? glow = Glows.TryGetValue(key, out var g) ? g : (Color?)null;
                    BlenderPropMaterials.Make(folder, "FK_" + key, lit, c, (1f - rough) * 0.6f, metal, glow);
                    n++;
                }
            }
            var wind = Shader.Find("Ashvale/Wind Lit");
            if (wind != null)
            {
                foreach (var k in Trunks) Windy(folder + "/FK_" + k + ".mat", wind, false);
                foreach (var k in Flex) Windy(folder + "/FK_" + k + ".mat", wind, true);
            }
            BlenderPropMaterials.Remap(Dir);
            foreach (var g in AssetDatabase.FindAssets("t:Model", new[] { Dir }))
            {
                var imp = (ModelImporter)AssetImporter.GetAtPath(AssetDatabase.GUIDToAssetPath(g));
                if (imp.addCollider || imp.importAnimation) { imp.addCollider = false; imp.importAnimation = false; imp.animationType = ModelImporterAnimationType.None; imp.SaveAndReimport(); }
            }
            AssetDatabase.SaveAssets();
            Debug.Log("[GreyspineKit] " + n + " materials");
        }

        static void Windy(string path, Shader wind, bool flex)
        {
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m == null) return;
            if (m.shader != wind) m.shader = wind;
            m.SetFloat("_WindFlex", flex ? 1f : 0f);
            if (flex) m.EnableKeyword("_WIND_FLEX"); else m.DisableKeyword("_WIND_FLEX");
            if (path.EndsWith("FK_DeadGrass.mat")) m.SetFloat("_Cull", 0f);
            m.enableInstancing = true;
            EditorUtility.SetDirty(m);
        }

        static string Title(string key)
        {
            var parts = key.Split('_');
            for (int i = 0; i < parts.Length; i++) if (parts[i].Length > 0) parts[i] = char.ToUpperInvariant(parts[i][0]) + parts[i].Substring(1);
            return string.Concat(parts);
        }
    }
}
