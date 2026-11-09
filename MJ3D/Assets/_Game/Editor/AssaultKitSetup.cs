using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEngine;

namespace Ashvale.EditorTools
{
    /// <summary>
    /// Chapter XI's own kit (Blender/tools/assault_kit.py, on forest_kit.py's helpers; 2026-11-09): one material per colour
    /// key the kit uses, made from the scripts' own numbers, then the models remapped to them. Leaves and grass sway
    /// ("Ashvale/Wind Lit") and show both sides; the ward's veil is see-through; its runes and the mana crystals glow.
    /// Menu "Ashvale/Chapter 11/Set Up Assault Kit Materials" (safe to run again); the Jungle, Shore and Capital builders run it.
    /// </summary>
    public static class AssaultKitSetup
    {
        public const string Dir = "Assets/_Game/Art/Resources/Assault";
        const string KitScript = "../Blender/tools/assault_kit.py", BaseScript = "../Blender/tools/forest_kit.py";

        static readonly string[] Flex = { "jleaf", "jleaf_light", "jleaf_dark", "jleaf_blue", "palm_leaf", "banana_leaf", "jgrass", "jsedge", "papyrus", "heli_red", "heli_gold" };
        static readonly string[] Water = { "jwater", "jwater_deep", "sewer_water" };

        public static bool Ready => AssetDatabase.LoadAssetAtPath<GameObject>(Dir + "/AK_SewerTunnel.fbx") != null;

        [MenuItem("Ashvale/Chapter 11/Set Up Assault Kit Materials")]
        public static void Run()
        {
            if (!AssetDatabase.IsValidFolder(Dir)) { Debug.LogWarning("[AssaultKit] export the kit first (assault_kit.py -- export)"); return; }
            string folder = Dir + "/Materials";
            if (!AssetDatabase.IsValidFolder(folder)) AssetDatabase.CreateFolder(Dir, "Materials");
            string kit = Read(KitScript), baseKit = Read(BaseScript);
            if (kit == null || baseKit == null) return;
            // "key": ((r, g, b), roughness[, metallic]); a base-kit key only when the kit names it
            var rx = new Regex("\"(\\w+)\":\\s*\\(\\(([\\d.]+),\\s*([\\d.]+),\\s*([\\d.]+)\\),\\s*([\\d.]+)(?:,\\s*([\\d.]+))?\\)");
            var lit = Shader.Find("Universal Render Pipeline/Lit");
            var wind = Shader.Find("Ashvale/Wind Lit");
            var made = new HashSet<string>();
            foreach (var src in new[] { kit, baseKit })
                foreach (Match m in rx.Matches(src))
                {
                    string key = m.Groups[1].Value;
                    if (made.Contains(key) || (src == baseKit && !kit.Contains("\"" + key + "\""))) continue;
                    made.Add(key);
                    float F(int i) => float.Parse(m.Groups[i].Value, CultureInfo.InvariantCulture);
                    var c = new Color(F(2), F(3), F(4));
                    float rough = F(5), metal = m.Groups[6].Success ? F(6) : 0f;
                    float smooth = System.Array.IndexOf(Water, key) >= 0 ? 0.92f : (1f - rough) * 0.6f;
                    Color? glow = key == "ward_rune" ? new Color(0.9f, 0.5f, 1.6f) : key == "crystal" ? new Color(0.55f, 0.3f, 1.1f) : key == "ward_veil" ? new Color(0.6f, 0.35f, 1.4f) : (Color?)null;
                    if (key == "ward_veil") c.a = 0.35f;
                    var mat = BlenderPropMaterials.Make(folder, "FK_" + Title(key), lit, c, smooth, metal, glow);
                    if (key == "ward_veil") { BuilderUtil.MakeTransparent(mat); mat.SetFloat("_Cull", 0f); }
                    if (System.Array.IndexOf(Flex, key) >= 0)
                    {
                        if (wind != null)
                        {
                            mat.shader = wind; mat.SetFloat("_WindFlex", 1f); mat.EnableKeyword("_WIND_FLEX");
                            mat.SetColor("_BaseColor", c); mat.enableInstancing = true;   // the ground's growth is drawn instanced
                        }
                        mat.SetFloat("_Cull", 0f);   // single-sided leaves and blades: seen from both sides
                    }
                    EditorUtility.SetDirty(mat);
                }
            BlenderPropMaterials.Remap(Dir);
            foreach (var g in AssetDatabase.FindAssets("t:Model", new[] { Dir }))
            {
                var imp = (ModelImporter)AssetImporter.GetAtPath(AssetDatabase.GUIDToAssetPath(g));
                if (imp.addCollider || imp.importAnimation || imp.isReadable) { imp.addCollider = false; imp.importAnimation = false; imp.animationType = ModelImporterAnimationType.None; imp.isReadable = false; imp.SaveAndReimport(); }
            }
            AssetDatabase.SaveAssets();
            Debug.Log("[AssaultKit] " + made.Count + " materials");
        }

        static string Read(string rel)
        {
            string path = Path.GetFullPath(Path.Combine(Application.dataPath, "..", rel));
            if (File.Exists(path)) return File.ReadAllText(path);
            Debug.LogWarning("[AssaultKit] can't find " + path); return null;
        }

        /// <summary>Blender's material name: "jleaf_light" → "JleafLight" (as forest_kit.py's M() names it: key.title()).</summary>
        static string Title(string key)
        {
            var parts = key.Split('_');
            for (int i = 0; i < parts.Length; i++) if (parts[i].Length > 0) parts[i] = char.ToUpperInvariant(parts[i][0]) + parts[i].Substring(1).ToLowerInvariant();
            return string.Concat(parts);
        }

        /// <summary>A kit piece placed as it is (static, no collider).</summary>
        public static GameObject Piece(string name, Transform parent, Vector3 local, float yaw, float scale, bool isStatic = true)
            => Piece(name, parent, local, Quaternion.Euler(0f, yaw, 0f), Vector3.one * scale, isStatic);

        public static GameObject Piece(string name, Transform parent, Vector3 local, Quaternion rot, Vector3 scale, bool isStatic = true)
        {
            var src = AssetDatabase.LoadAssetAtPath<GameObject>(Dir + "/" + name + ".fbx");
            if (src == null) { Debug.LogWarning("[AssaultKit] missing kit piece " + name); return null; }
            var go = (GameObject)PrefabUtility.InstantiatePrefab(src, parent);
            go.transform.localPosition = local; go.transform.localRotation = rot; go.transform.localScale = scale;
            go.isStatic = isStatic;
            return go;
        }
    }
}
