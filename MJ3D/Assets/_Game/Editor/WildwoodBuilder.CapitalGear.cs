using System.Collections.Generic;
using Ashvale.Items;
using Ashvale.Stats;
using UnityEditor;
using UnityEngine;

namespace Ashvale.EditorTools
{
    /// <summary>
    /// Chapter XI's gear tier (build plan §10; levels 95–100, a step above Chapter IX's Hollow tier): the Capital
    /// garrison's longsword and war axe, the Lightbinder's staff and the Gatewatch's needle, the guard's plate and a white
    /// robe. Found on the Capital's guards (<see cref="CapitalLoot"/>); each warden drops its own piece. The weapons' held
    /// models and icons: Blender/tools/ch11_weapons.py.
    /// </summary>
    public static partial class WildwoodBuilder
    {
        const string CapItemDir = "Assets/_Game/Data/Items/Capital", CapLootDir = "Assets/_Game/Data/Loot/Capital";
        public const string C11Longsword = "item_c11_capital_longsword", C11Axe = "item_c11_garrison_axe", C11Staff = "item_c11_lightbinder_staff",
            C11Needle = "item_c11_gatewatch_needle", C11Helm = "item_c11_guard_helm", C11Cuirass = "item_c11_golden_cuirass",
            C11Gauntlets = "item_c11_guard_gauntlets", C11Boots = "item_c11_guard_boots", C11Robe = "item_c11_white_robe";

        static List<ItemDefinition> CapitalTier()
        {
            foreach (var (root, name) in new[] { ("Assets/_Game/Data/Items", "Capital"), ("Assets/_Game/Data/Loot", "Capital") })
                if (!AssetDatabase.IsValidFolder(root + "/" + name)) AssetDatabase.CreateFolder(root, name);
            var list = new List<ItemDefinition>();
            ItemDefinition Gear(string id, string name, string desc, ItemCategory cat, EquipSlot slot, string icon, Color c, int value, float weight)
            {
                string path = CapItemDir + "/" + id + ".asset";
                var d = AssetDatabase.LoadAssetAtPath<ItemDefinition>(path);
                if (d == null) { d = ScriptableObject.CreateInstance<ItemDefinition>(); AssetDatabase.CreateAsset(d, path); }
                d.id = id; d.displayName = name; d.description = desc; d.category = cat; d.slot = slot;
                d.value = value; d.weight = weight; d.maxStack = 1; d.iconColor = c; d.maxDurability = 100f; d.canRollRarity = true;
                string iconPath = "Assets/_Game/Art/Resources/Icons/" + icon + ".png";
                if (AssetImporter.GetAtPath(iconPath) is TextureImporter ti && (ti.textureType != TextureImporterType.Sprite || ti.spriteImportMode != SpriteImportMode.Single))
                { ti.textureType = TextureImporterType.Sprite; ti.spriteImportMode = SpriteImportMode.Single; ti.alphaIsTransparency = true; ti.mipmapEnabled = false; ti.SaveAndReimport(); }
                d.icon = AssetDatabase.LoadAssetAtPath<Sprite>(iconPath);
                EditorUtility.SetDirty(d); list.Add(d);
                return d;
            }
            void Weapon(string id, string name, string desc, Color c, int value, float weight, GearRole role, bool two, float dmg, float interval, float range, StatRequirement need, params StatBonus[] bonus)
            {
                var d = Gear(id, name, desc, ItemCategory.Weapon, EquipSlot.Weapon, id, c, value, weight);
                d.role = role; d.twoHanded = two; d.damage = dmg; d.attackInterval = interval; d.range = range;
                d.requirements = new[] { need }; d.bonuses = bonus;
            }
            void Wear(string id, string name, string desc, EquipSlot slot, string icon, Color c, int value, float weight, float armor, StatRequirement need, params StatBonus[] bonus)
            {
                var d = Gear(id, name, desc, ItemCategory.Armor, slot, icon, c, value, weight);
                d.armor = armor; d.requirements = new[] { need }; d.bonuses = bonus;
            }
            var gold = new Color(1f, 0.82f, 0.4f);
            Weapon(C11Longsword, "Capital Longsword", "The garrison's sword: a long bright blade, a gold cross-guard and a grip wrapped in white. Made to be seen as much as used.",
                   new Color(0.85f, 0.88f, 0.95f), 1250, 3.5f, GearRole.Warrior, false, 30f, 1.0f, 1.7f, new StatRequirement(Stat.Strength, 34), new StatBonus(Stat.Strength, 5f));
            Weapon(C11Axe, "Garrison War Axe", "A broad steel bit on a pale haft banded in gold, with a spike behind for armour. Two hands, and a long swing.",
                   new Color(0.8f, 0.75f, 0.6f), 1300, 6.2f, GearRole.Warrior, true, 42f, 1.28f, 1.8f, new StatRequirement(Stat.Strength, 38));
            Weapon(C11Staff, "Lightbinder's Staff", "White wood and gold, and at its head a hoop holding a crystal that never quite stops glowing. The Lightbinder's own.",
                   new Color(1f, 0.95f, 0.7f), 1400, 2.4f, GearRole.Mage, true, 15f, 1.0f, 1.9f, new StatRequirement(Stat.Intelligence, 34),
                   new StatBonus(Stat.SpellPower, 0f, 0.65f), new StatBonus(Stat.MaxMana, 80f));
            Weapon(C11Needle, "Gatewatch's Needle", "A slim stiletto with a gold guard. The Gatewatch carried it for when a crossbow was too slow, and it never was.",
                   new Color(0.85f, 0.88f, 0.95f), 1220, 1.2f, GearRole.Rogue, false, 21f, 0.55f, 1.4f, new StatRequirement(Stat.Dexterity, 34), new StatBonus(Stat.CritChance, 0.09f));
            Wear(C11Helm, "Capital Guard's Helm", "Bright steel with a gold crest. The Capital likes its guards to shine.", EquipSlot.Helmet, "item_iron_helm", gold, 700, 2f, 6.5f, new StatRequirement(Stat.Strength, 28));
            Wear(C11Cuirass, "Golden Cuirass", "The Golden Knight's breastplate: gold over steel, dented where you hit it. Heavy, and nothing gets through.", EquipSlot.Chest, "item_chainmail", gold, 1300, 8f, 14f, new StatRequirement(Stat.Strength, 32), new StatBonus(Stat.MaxHealth, 120f));
            Wear(C11Gauntlets, "Capital Guard's Gauntlets", "Steel gloves with gold at the knuckles.", EquipSlot.Gloves, "item_iron_gauntlets", gold, 560, 1.5f, 5f, new StatRequirement(Stat.Strength, 28));
            Wear(C11Boots, "Capital Guard's Boots", "Steel-shod boots, polished, for parade stones and wall stairs.", EquipSlot.Boots, "item_iron_greaves", gold, 600, 2f, 6f, new StatRequirement(Stat.Strength, 28));
            Wear(C11Robe, "White Robe of the Capital", "A battle-mage's robe, white with a gold collar. Light, and it steadies a spell.", EquipSlot.Chest, "item_apprentice_robe", new Color(0.95f, 0.93f, 0.85f), 1150, 2f, 6.5f, new StatRequirement(Stat.Intelligence, 30),
                 new StatBonus(Stat.SpellPower, 0f, 0.2f), new StatBonus(Stat.MaxMana, 70f));

            var db = AssetDatabase.LoadAssetAtPath<GameDatabase>("Assets/_Game/Data/GameDatabase.asset");
            if (db != null)
            {
                var so = new SerializedObject(db);
                var items = so.FindProperty("items");
                foreach (var it in list)
                {
                    bool have = false;
                    for (int i = 0; i < items.arraySize && !have; i++) have = items.GetArrayElementAtIndex(i).objectReferenceValue == it;
                    if (have) continue;
                    items.arraySize++;
                    items.GetArrayElementAtIndex(items.arraySize - 1).objectReferenceValue = it;
                }
                so.ApplyModifiedPropertiesWithoutUndo();
            }
            return list;
        }

        /// <summary>A loot table for the Capital's people: gold and a chance at the tier.</summary>
        static LootTable CapitalLoot(string name, int goldMin, int goldMax, List<ItemDefinition> tier, float gearChance, float luck)
        {
            string path = CapLootDir + "/" + name + ".asset";
            var t = AssetDatabase.LoadAssetAtPath<LootTable>(path);
            if (t == null) { t = ScriptableObject.CreateInstance<LootTable>(); AssetDatabase.CreateAsset(t, path); }
            t.goldMin = goldMin; t.goldMax = goldMax; t.entries = new LootEntry[0];
            t.gearPool = tier.ToArray(); t.gearChance = gearChance; t.luck = luck;
            EditorUtility.SetDirty(t);
            return t;
        }
    }
}
