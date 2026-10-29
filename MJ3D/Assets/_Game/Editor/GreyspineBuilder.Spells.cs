using Ashvale.Combat;
using Ashvale.Items;
using Ashvale.Mountain;
using Ashvale.Skills;
using UnityEditor;
using UnityEngine;

namespace Ashvale.EditorTools
{
    /// <summary>
    /// The spells Emberfall's mages teach (Chapter VIII design: "a warmth aura and ice spells, for barter"): Master
    /// Ilvane writes the spellbooks for blue crystal and crystal shards and a fee (<see cref="EmberfallCrafts"/>, the
    /// tower's recipes). Warmth Aura (a campfire's warmth round you for a while), Ice Spike (a line of ice that slows)
    /// and Frozen Ground (a ring of frost that roots). Ids permanent. Icons: stand-ins copied from older spells.
    /// </summary>
    public static partial class GreyspineBuilder
    {
        const string SkillDir = "Assets/_Game/Data/Skills/Greyspine";

        static void MakeSpells()
        {
            if (!AssetDatabase.IsValidFolder(SkillDir)) AssetDatabase.CreateFolder("Assets/_Game/Data/Skills", "Greyspine");
            var warm = Spell(EmberfallCrafts.WarmthAuraSkill, "Warmth Aura", "A glow of warmth gathers round you, as if you stood at a campfire: for a minute the cold can't bite and wet clothes dry.",
                "WA", new Color(1f, 0.66f, 0.32f), SkillKind.WarmthAura, sk => { sk.element = DamageType.Fire; sk.manaCost = 35f; sk.cooldown = 90f; sk.castTime = 0.6f; sk.baseDamage = 0f; sk.duration = 60f; });
            var spike = Spell(EmberfallCrafts.IceSpikeSkill, "Ice Spike", "A spear of blue ice driven straight out: everything in its line is cut and slowed by the cold.",
                "IS", new Color(0.6f, 0.85f, 1f), SkillKind.Lance, sk => { sk.element = DamageType.Ice; sk.manaCost = 20f; sk.cooldown = 5f; sk.castTime = 0.3f; sk.baseDamage = 40f; sk.range = 12f; sk.projectileRadius = 0.5f; sk.slowFactor = 0.6f; sk.slowSeconds = 2.5f; });
            var ground = Spell(EmberfallCrafts.FrozenGroundSkill, "Frozen Ground", "The ground round you freezes in an instant: whatever stands on it is bitten by the frost and held fast.",
                "FG", new Color(0.75f, 0.9f, 1f), SkillKind.Nova, sk => { sk.element = DamageType.Ice; sk.manaCost = 30f; sk.cooldown = 14f; sk.castTime = 0.4f; sk.baseDamage = 30f; sk.radius = 5f; sk.rootSeconds = 2.5f; });
            foreach (var sk in new[] { warm, spike, ground })
            {
                var d = Item(EmberfallCrafts.BookOf(sk.id), "Spellbook: " + sk.displayName, sk.description + " Read it, then open the spellbook (K) to put it on a key.",
                             ItemCategory.SkillBook, "item_book_frostnova_1", sk.color, 140, 0.8f, 1);
                d.shortLabel = "SB"; d.teachesSkill = sk;
                EditorUtility.SetDirty(d);
            }
        }

        static SkillDefinition Spell(string id, string name, string desc, string label, Color color, SkillKind kind, System.Action<SkillDefinition> set)
        {
            string path = SkillDir + "/" + id + ".asset";
            var sk = AssetDatabase.LoadAssetAtPath<SkillDefinition>(path);
            if (sk == null) { sk = ScriptableObject.CreateInstance<SkillDefinition>(); AssetDatabase.CreateAsset(sk, path); }
            sk.id = id; sk.displayName = name; sk.description = desc; sk.shortLabel = label; sk.color = color; sk.kind = kind;
            sk.radius = 0f; sk.knockback = 0f; sk.stunSeconds = 0f; sk.rootSeconds = 0f; sk.healAmount = 0f; sk.range = 0f; sk.critChance = 0.05f;
            set(sk);
            EditorUtility.SetDirty(sk);
            string icon = "Assets/_Game/Art/Resources/SkillIcons/" + id + ".png";
            if (AssetImporter.GetAtPath(icon) is TextureImporter ti && (ti.textureType != TextureImporterType.Sprite || ti.spriteImportMode != SpriteImportMode.Single))
            { ti.textureType = TextureImporterType.Sprite; ti.spriteImportMode = SpriteImportMode.Single; ti.alphaIsTransparency = true; ti.SaveAndReimport(); }
            var db = AssetDatabase.LoadAssetAtPath<GameDatabase>("Assets/_Game/Data/GameDatabase.asset");
            if (db != null)
            {
                var so = new SerializedObject(db);
                var list = so.FindProperty("skills");
                if (list != null)
                {
                    bool have = false;
                    for (int i = 0; i < list.arraySize; i++) if (list.GetArrayElementAtIndex(i).objectReferenceValue == sk) have = true;
                    if (!have) { list.arraySize++; list.GetArrayElementAtIndex(list.arraySize - 1).objectReferenceValue = sk; so.ApplyModifiedPropertiesWithoutUndo(); }
                }
            }
            return sk;
        }
    }
}
