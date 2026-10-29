using System.Globalization;
using System.IO;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEngine;

namespace Ashvale.EditorTools
{
    /// <summary>
    /// Materials for the Wildwood kit (Art/ForestKit, Blender/tools/forest_kit.py): one URP Lit material per Blender
    /// material, read straight from the script's SPEC table so the colours can't drift apart (smoothness from Blender's
    /// roughness; water glossy). The kit's models import without colliders or animation: the builder adds what it needs.
    /// Menu "Ashvale/Chapter 7/Set Up Forest Kit Materials" (safe to run again).
    /// </summary>
    public static class ForestKitSetup
    {
        public const string Dir = "Assets/_Game/Art/ForestKit";
        const string Script = "../Blender/tools/forest_kit.py";

        /// <summary>Is the kit exported into the project?</summary>
        public static bool Ready => AssetDatabase.LoadAssetAtPath<GameObject>(Dir + "/FK_Oak.fbx") != null;

        [MenuItem("Ashvale/Chapter 7/Set Up Forest Kit Materials")]
        public static void Run()
        {
            string folder = Dir + "/Materials";
            if (!AssetDatabase.IsValidFolder(Dir)) { Debug.LogWarning("[ForestKit] export the kit first (forest_kit.py -- export)"); return; }
            if (!AssetDatabase.IsValidFolder(folder)) AssetDatabase.CreateFolder(Dir, "Materials");
            var lit = Shader.Find("Universal Render Pipeline/Lit");
            string path = Path.GetFullPath(Path.Combine(Application.dataPath, "..", Script));
            if (!File.Exists(path)) { Debug.LogWarning("[ForestKit] can't find " + path); return; }
            string src = File.ReadAllText(path);
            // "key": ((r, g, b), roughness[, metallic])
            var rx = new Regex("\"(\\w+)\":\\s*\\(\\(([\\d.]+),\\s*([\\d.]+),\\s*([\\d.]+)\\),\\s*([\\d.]+)(?:,\\s*([\\d.]+))?\\)");
            int n = 0;
            foreach (Match m in rx.Matches(src))
            {
                string key = m.Groups[1].Value;
                float F(int i) => float.Parse(m.Groups[i].Value, CultureInfo.InvariantCulture);
                var c = new Color(F(2), F(3), F(4));
                float rough = F(5), metal = m.Groups[6].Success ? F(6) : 0f;
                float smooth = key == "water" ? 0.95f : (1f - rough) * 0.6f;
                BlenderPropMaterials.Make(folder, "FK_" + Title(key), lit, c, smooth, metal, null);
                n++;
            }
            Wind(folder);
            BlenderPropMaterials.Remap(Dir);
            foreach (var g in AssetDatabase.FindAssets("t:Model", new[] { Dir }))
            {
                var imp = (ModelImporter)AssetImporter.GetAtPath(AssetDatabase.GUIDToAssetPath(g));
                if (imp.addCollider || imp.importAnimation || imp.isReadable) { imp.addCollider = false; imp.importAnimation = false; imp.animationType = ModelImporterAnimationType.None; imp.SaveAndReimport(); }
            }
            AssetDatabase.SaveAssets();
            Debug.Log("[ForestKit] " + n + " materials");
        }

        /// <summary>The trees' and plants' materials sway in the wind ("Ashvale/Wind Lit", 2026-10-29): bark and the
        /// charred wood lean from 1.5 m up; leaves, needles, grass, reeds, ferns and flowers bend low down too.</summary>
        static readonly string[] Trunks = { "Bark", "BarkDark", "BarkGrey", "Birch", "BirchMark", "Char" };
        static readonly string[] Flex = { "Leaf", "LeafLight", "LeafDark", "LeafOld", "Pine", "PineLight", "Grass", "GrassDry", "Fern", "Reed", "Cattail", "FlowerY", "FlowerB", "FlowerW",
                                                   "Berry", "Heather", "Blueberry", "Clover", "Sedge", "MossLight" };

        static readonly string[] Blades = { "Grass", "GrassDry", "Fern", "Reed", "Sedge", "Clover" };

        static void Wind(string folder)
        {
            var wind = Shader.Find("Ashvale/Wind Lit");
            if (wind == null) { Debug.LogWarning("[ForestKit] the Wind Lit shader is missing"); return; }
            foreach (var key in Trunks) Windy(folder + "/FK_" + key + ".mat", wind, false);
            foreach (var key in Flex) Windy(folder + "/FK_" + key + ".mat", wind, true);
            foreach (var key in Blades)   // one-sided blades of grass and reeds: seen from both sides
            {
                var m = AssetDatabase.LoadAssetAtPath<Material>(folder + "/FK_" + key + ".mat");
                if (m != null) { m.SetFloat("_Cull", 0f); EditorUtility.SetDirty(m); }
            }
        }

        static void Windy(string path, Shader wind, bool flex)
        {
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m == null) return;
            if (m.shader != wind) m.shader = wind;
            m.SetFloat("_WindFlex", flex ? 1f : 0f);
            if (flex) m.EnableKeyword("_WIND_FLEX"); else m.DisableKeyword("_WIND_FLEX");
            m.enableInstancing = true;   // the ground's growth is drawn instanced (GroundGrowth)
            EditorUtility.SetDirty(m);
        }

        /// <summary>Blender's material name: "leaf_light" → "LeafLight" (as forest_kit.py's M() names it).</summary>
        static string Title(string key)
        {
            var parts = key.Split('_');
            for (int i = 0; i < parts.Length; i++) if (parts[i].Length > 0) parts[i] = char.ToUpperInvariant(parts[i][0]) + parts[i].Substring(1);
            return string.Concat(parts);
        }
    }
}
