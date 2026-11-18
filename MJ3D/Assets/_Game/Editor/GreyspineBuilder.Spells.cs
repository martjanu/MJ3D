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
            MakeMineSkills();
        }

        /// <summary>
        /// The old mine's own skills (the user, 2026-11-16; <see cref="MineBooks"/>): two for a fighter, two for a mage,
        /// two for a rogue, their books found in the mine's chests and on the golem (220 g each: a spare sells), and the
        /// healing Hearthglow that only Gerd sells, dear. Each is one of the game's skill kinds with its own numbers,
        /// for a hero of about level 90. Icons: copies of older skills' (stand-ins).
        /// </summary>
        static void MakeMineSkills()
        {
            var phys = DamageType.Physical;
            var made = new (SkillDefinition sk, string icon, int price)[]
            {
                (Spell(MineBooks.Rockbreaker, "Rockbreaker", "You drive your weapon into the ground as the miners drove their bars: the rock jumps, and everything close is thrown down and stunned.",
                    "RB", new Color(0.62f, 0.6f, 0.58f), SkillKind.Nova, sk => { sk.element = phys; sk.manaCost = 35f; sk.cooldown = 10f; sk.castTime = 0.45f; sk.baseDamage = 300f; sk.radius = 4.2f; sk.stunSeconds = 1.2f; sk.knockback = 3f; }),
                 "skill_c11_ground_slam", 220),
                (Spell(MineBooks.TunnelRush, "Tunnel Rush", "Head down and through, the way a man runs a low drift with the roof coming in: you are across the gap before anything can turn.",
                    "TR", new Color(0.75f, 0.6f, 0.4f), SkillKind.Blink, sk => { sk.element = phys; sk.manaCost = 22f; sk.cooldown = 7f; sk.castTime = 0.1f; sk.baseDamage = 0f; sk.range = 10f; }),
                 "skill_c11_charge", 220),
                (Spell(MineBooks.CrystalLance, "Crystal Lance", "A splinter of violet crystal, long as a pick handle, thrown straight: it goes through everything in its line and leaves them slow and numb.",
                    "CL", new Color(0.66f, 0.36f, 0.9f), SkillKind.Lance, sk => { sk.element = DamageType.Spirit; sk.manaCost = 30f; sk.cooldown = 6f; sk.castTime = 0.3f; sk.baseDamage = 260f; sk.range = 14f; sk.projectileRadius = 0.5f; sk.slowFactor = 0.5f; sk.slowSeconds = 3f; }),
                 "skill_frost_lance", 220),
                (Spell(MineBooks.CaveIn, "Cave-in", "You call down what the mine has been holding up: a moment's grit and creaking over the spot, then the roof, on everything under it.",
                    "CI", new Color(0.5f, 0.47f, 0.44f), SkillKind.Meteor, sk => { sk.element = phys; sk.manaCost = 48f; sk.cooldown = 16f; sk.castTime = 0.45f; sk.baseDamage = 420f; sk.range = 13f; sk.radius = 4.5f; sk.stunSeconds = 1.5f; sk.delay = 1.2f; }),
                 "skill_meteor", 220),
                (Spell(MineBooks.Chokedust, "Chokedust", "A fistful of the mine's violet dust thrown into the air round you: everyone in it chokes, blind and stumbling, and you are not where they last saw you.",
                    "CD", new Color(0.55f, 0.42f, 0.62f), SkillKind.Nova, sk => { sk.element = phys; sk.manaCost = 28f; sk.cooldown = 14f; sk.castTime = 0.2f; sk.baseDamage = 0f; sk.radius = 5f; sk.stunSeconds = 2.6f; }),
                 "skill_c11_smoke", 220),
                (Spell(MineBooks.Bloodletter, "Bloodletter", "A short, mean cut the chained men kept for the overseers: it opens deep, and what it takes from them it gives to you.",
                    "BL", new Color(0.7f, 0.16f, 0.14f), SkillKind.Drain, sk => { sk.element = phys; sk.manaCost = 20f; sk.cooldown = 5f; sk.castTime = 0.1f; sk.baseDamage = 320f; sk.range = 3f; sk.drainShare = 0.35f; sk.style = SpellStyle.Shadow; }),
                 "skill_c11_poison_cut", 220),
                (Spell(MineBooks.HealSkill, "Hearthglow", "The warmth of a fire you are not sitting by: it closes wounds and takes the ache out, and it burns whatever stands against you in its light.",
                    "HG", new Color(1f, 0.78f, 0.42f), SkillKind.HolyLight, sk => { sk.element = DamageType.Holy; sk.manaCost = 55f; sk.cooldown = 18f; sk.castTime = 0.6f; sk.baseDamage = 140f; sk.radius = 5f; sk.healAmount = 520f; sk.damagesTags = Ashvale.Skills.SkillEffects.AllCreatures; }),   // (it burns every enemy round him, the user 2026-11-18: "I'll need it against the boss")
                 "skill_holylight_1", 200),   // (500 g at Gerd's: the user 2026-11-18, "500, not 1000"; it was 4500)
            };
            const string icons = "Assets/_Game/Art/Resources/SkillIcons/";
            foreach (var (sk, icon, price) in made)
            {
                if (AssetDatabase.LoadAssetAtPath<Texture2D>(icons + sk.id + ".png") == null) AssetDatabase.CopyAsset(icons + icon + ".png", icons + sk.id + ".png");
                bool heal = sk.id == MineBooks.HealSkill;
                var d = Item(EmberfallCrafts.BookOf(sk.id), (heal ? "Spellbook: " : "Miner's Book: ") + sk.displayName,
                             sk.description + (heal ? " Gerd has had it under his counter for years, and prices it like it." : " Found in the old mine.") + " Read it, then open the spellbook (K) to put it on a key.",
                             ItemCategory.SkillBook, "item_book_frostnova_1", sk.color, price, 0.8f, 3);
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
