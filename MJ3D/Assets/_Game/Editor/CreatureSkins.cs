using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;
using Skin = Ashvale.EditorTools.CreatureTextureBaker.Skin;

namespace Ashvale.EditorTools
{
    /// <summary>
    /// Gives every creature model in <c>Art/Resources/Creatures</c> its surface detail. Each material slot that is a skin
    /// (fur, chitin, stone, scales, hide, and their colour patches) gets a material asset in
    /// <c>Art/Creatures/Skins/&lt;model&gt;/</c>. It has the slot's name, colour and shine, uses "Ashvale/Creature Lit" with
    /// that skin's baked detail, and the FBX's slot is remapped to it. Eyes, teeth, claws, marks, wings and ghost slots keep
    /// the plain imported material. The slot names don't change, so <c>CreatureVisual</c>'s tint by name still works. Every
    /// place that loads the FBX (enemies, the sandworm, cutscenes) gets the skin. Idempotent. Menu: Ashvale/Apply Creature Skins.
    /// </summary>
    public static class CreatureSkins
    {
        const string ModelDir = "Assets/_Game/Art/Resources/Creatures";
        const string SkinDir = "Assets/_Game/Art/Creatures/Skins";
        const string ShaderName = "Ashvale/Creature Lit";

        [MenuItem("Ashvale/Apply Creature Skins")]
        public static void Apply()
        {
            var shader = Shader.Find(ShaderName);
            if (shader == null) { Debug.LogError("[Creature skins] Shader " + ShaderName + " not found."); return; }
            if (AssetDatabase.LoadAssetAtPath<Texture2D>(CreatureTextureBaker.AlbedoPath(Skin.Fur)) == null) CreatureTextureBaker.Bake();
            int models = 0, slots = 0;
            foreach (var path in Directory.GetFiles(ModelDir, "*.fbx"))
            {
                var p = path.Replace('\\', '/');
                var imp = AssetImporter.GetAtPath(p) as ModelImporter;
                if (imp == null) continue;
                string model = Path.GetFileNameWithoutExtension(p);
                var sources = new Dictionary<string, Material>();
                // the slot materials as the importer has them now: embedded, or already remapped to a skin
                foreach (var o in AssetDatabase.LoadAllAssetsAtPath(p)) if (o is Material m && !sources.ContainsKey(m.name)) sources[m.name] = m;
                foreach (var kv in imp.GetExternalObjectMap())
                    if (kv.Key.type == typeof(Material) && kv.Value is Material ext) sources[kv.Key.name] = ext;
                var kinds = Classify(sources.Keys);
                float size = Size(AssetDatabase.LoadAssetAtPath<GameObject>(p));
                bool changed = false;
                foreach (var kv in kinds)
                {
                    if (kv.Value == Skin.None) continue;
                    var mat = SkinMaterial(model, kv.Key, kv.Value, sources[kv.Key], shader, size);
                    var id = new AssetImporter.SourceAssetIdentifier(typeof(Material), kv.Key);
                    if (!imp.GetExternalObjectMap().TryGetValue(id, out var cur) || cur != mat) { imp.AddRemap(id, mat); changed = true; }
                    slots++;
                }
                if (changed) imp.SaveAndReimport();
                models++;
            }
            AssetDatabase.SaveAssets();
            Debug.Log("[Creature skins] " + slots + " skin slots on " + models + " models.");
        }

        /// <summary>The model's longest side in its own units (metres): a crocodile's scales are bigger than a cobra's.</summary>
        static float Size(GameObject model)
        {
            if (model == null) return 2f;
            var b = new Bounds(); bool any = false;
            foreach (var mf in model.GetComponentsInChildren<MeshFilter>(true))
            {
                if (mf.sharedMesh == null) continue;
                var mb = mf.sharedMesh.bounds; var m = mf.transform.localToWorldMatrix;
                for (int i = 0; i < 8; i++)
                {
                    var c = m.MultiplyPoint3x4(mb.center + Vector3.Scale(mb.extents, new Vector3((i & 1) == 0 ? -1 : 1, (i & 2) == 0 ? -1 : 1, (i & 4) == 0 ? -1 : 1)));
                    if (!any) { b = new Bounds(c, Vector3.zero); any = true; } else b.Encapsulate(c);
                }
            }
            return any ? Mathf.Max(b.size.x, Mathf.Max(b.size.y, b.size.z)) : 2f;
        }

        static Material SkinMaterial(string model, string slot, Skin skin, Material source, Shader shader, float size)
        {
            string dir = SkinDir + "/" + model;
            Directory.CreateDirectory(dir);
            string path = dir + "/" + slot + ".mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            bool fresh = mat == null;
            if (fresh)
            {
                mat = new Material(shader) { name = slot };
                // the authored colour and shine from the imported slot
                mat.SetColor("_BaseColor", source.HasProperty("_BaseColor") ? source.GetColor("_BaseColor") : source.color);
                if (source.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", source.GetFloat("_Smoothness"));
                if (source.HasProperty("_Metallic")) mat.SetFloat("_Metallic", source.GetFloat("_Metallic"));
                AssetDatabase.CreateAsset(mat, path);
            }
            mat.shader = shader;
            mat.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(CreatureTextureBaker.AlbedoPath(skin)));
            mat.SetTexture("_BumpMap", AssetDatabase.LoadAssetAtPath<Texture2D>(CreatureTextureBaker.NormalPath(skin)));
            Look(skin, out float tiles, out float bump, out float detail);
            tiles *= Mathf.Clamp(Mathf.Sqrt(2f / Mathf.Max(0.1f, size)), 0.55f, 1.6f);   // tuned on a 2 m wolf
            mat.SetTextureScale("_BaseMap", new Vector2(tiles, tiles));
            mat.SetFloat("_BumpScale", bump);
            mat.SetFloat("_OcclusionStrength", detail);
            EditorUtility.SetDirty(mat);
            return mat;
        }

        /// <summary>Per skin: tiles per model unit (metres), normal strength, how strong the albedo detail is.</summary>
        static void Look(Skin s, out float tiles, out float bump, out float detail)
        {
            switch (s)
            {
                case Skin.Fur: tiles = 2.2f; bump = 0.8f; detail = 0.7f; break;
                case Skin.Chitin: tiles = 1.6f; bump = 0.7f; detail = 0.6f; break;
                case Skin.Stone: tiles = 0.9f; bump = 1.0f; detail = 0.8f; break;
                case Skin.Scale: tiles = 3.0f; bump = 0.9f; detail = 0.65f; break;
                default: tiles = 1.8f; bump = 0.7f; detail = 0.6f; break;
            }
        }

        static string Clean(string n)
        {
            n = n.Replace(" (Instance)", "");
            int dot = n.LastIndexOf('.');
            if (dot > 0 && int.TryParse(n.Substring(dot + 1), out _)) n = n.Substring(0, dot);   // Blender's "Chitin.001"
            return n.ToLowerInvariant();
        }

        /// <summary>The skin of each slot. A colour patch (dark, pale, spots, bands, belly...) takes the model's main skin.</summary>
        public static Dictionary<string, Skin> Classify(IEnumerable<string> slotNames)
        {
            var result = new Dictionary<string, Skin>();
            var count = new Dictionary<Skin, int>();
            var patches = new List<string>();
            foreach (var name in slotNames)
            {
                var k = Primary(Clean(name));
                result[name] = k;
                if (k != Skin.None) { count.TryGetValue(k, out int c); count[k] = c + 1; }
                else if (IsPatch(Clean(name))) patches.Add(name);
            }
            Skin main = Skin.None; int best = 0;
            foreach (var kv in count) if (kv.Value > best) { best = kv.Value; main = kv.Key; }
            foreach (var p in patches) result[p] = main;
            return result;
        }

        static Skin Primary(string n)
        {
            if (n.StartsWith("ecto") || n.StartsWith("pivot") || n.Contains("wing") || n.Contains("fin") || n.Contains("membrane")) return Skin.None;
            if (n.StartsWith("fur") || n.Contains("shag") || n == "ruff" || n.Contains("bristle")) return Skin.Fur;
            if (n.StartsWith("chitin") || n.StartsWith("shell") || n == "worm_plate" || n == "mosq_body" || n == "centipede_leg") return Skin.Chitin;
            if (n.StartsWith("stone")) return Skin.Stone;
            if (n == "hide_scales" || n == "hide_croc" || n == "hide_cobra" || n == "hide_constrictor" || n == "hide_eel") return Skin.Scale;
            if (n.StartsWith("hide") || n == "worm_skin" || n == "bat_skin") return Skin.Hide;
            return Skin.None;
        }

        static bool IsPatch(string n)
        {
            if (n.Contains("eye") || n.Contains("fang") || n.Contains("tooth") || n.Contains("teeth") || n.Contains("claw")) return false;
            return n.EndsWith("_dark") || n.Contains("pale") || n.Contains("spot") || n.Contains("saddle") || n.Contains("stripe")
                   || n.Contains("patt") || n.Contains("belly") || n.Contains("muzzle") || n.Contains("_band")
                   || n == "mark_bands" || n == "mark_eel" || n == "mark_cobra" || n == "mark_scorpion" || n == "mark_giantscorpion";
        }
    }
}
