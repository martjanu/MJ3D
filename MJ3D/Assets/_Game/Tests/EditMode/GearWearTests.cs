using Ashvale.Items;
using Ashvale.Player;
using Ashvale.Stats;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Ashvale.Tests
{
    /// <summary>What wears how: magic gear by spells (faster the stronger its magic), clothes by time and blows, armour by blows.</summary>
    public class GearWearTests
    {
        static ItemDefinition Def(EquipSlot slot, GearRole role, float armor, float dur, params StatBonus[] b)
        {
            var d = ScriptableObject.CreateInstance<ItemDefinition>();
            d.id = "t"; d.slot = slot; d.role = role; d.armor = armor; d.maxDurability = dur; d.bonuses = b;
            return d;
        }

        [Test]
        public void Classification_MagicClothArmour()
        {
            var robe = Def(EquipSlot.Chest, GearRole.Mage, 1.5f, 50f, new StatBonus(Stat.SpellPower, 0f, 0.08f));
            var pendant = Def(EquipSlot.Amulet, GearRole.Any, 0f, 50f, new StatBonus(Stat.ManaRegen, 0.3f));
            var hat = Def(EquipSlot.Helmet, GearRole.Any, 0f, 30f); hat.heatProtection = 0.2f;
            var mail = Def(EquipSlot.Chest, GearRole.Warrior, 8f, 120f);
            var mightRing = Def(EquipSlot.Ring, GearRole.Warrior, 0f, 50f, new StatBonus(Stat.Strength, 2f));
            Assert.IsTrue(HeroInventory.IsMagicGear(robe));
            Assert.IsTrue(HeroInventory.IsMagicGear(pendant), "a pendant with mana regen is magic gear");
            Assert.IsFalse(HeroInventory.IsMagicGear(hat));
            Assert.IsTrue(HeroInventory.IsCloth(new ItemInstance(hat)));
            Assert.IsFalse(HeroInventory.IsCloth(new ItemInstance(mail)));
            Assert.IsFalse(HeroInventory.IsCloth(new ItemInstance(mightRing)), "a ring isn't clothing");
            Assert.IsFalse(HeroInventory.IsMagicGear(mightRing));
        }

        [Test]
        public void StrongerMagic_WearsFaster()
        {
            var weak = new ItemInstance(Def(EquipSlot.Amulet, GearRole.Mage, 0f, 50f, new StatBonus(Stat.ManaRegen, 0.2f)));
            var strong = new ItemInstance(Def(EquipSlot.Weapon, GearRole.Mage, 0f, 80f, new StatBonus(Stat.SpellPower, 0f, 0.3f), new StatBonus(Stat.ManaRegen, 0.7f), new StatBonus(Stat.MaxMana, 25f)));
            Assert.Greater(HeroInventory.MagicPower(strong), HeroInventory.MagicPower(weak) * 2f);
            Assert.LessOrEqual(HeroInventory.MagicPower(strong), 3f);
        }

        [Test]
        public void OldUnbreakableJewellery_NowWears_AndChapterFourGearDrops()
        {
            foreach (var id in new[] { "item_sages_pendant", "item_ember_staff", "item_copper_ring", "item_band_of_might" })
            {
                var d = AssetDatabase.LoadAssetAtPath<ItemDefinition>("Assets/_Game/Data/Items/" + id + ".asset");
                Assert.IsNotNull(d, id); Assert.IsTrue(d.Breakable, id + " should wear out now");
            }
            var chest = AssetDatabase.LoadAssetAtPath<LootTable>("Assets/_Game/Data/Loot/Loot_HoldChest.asset");
            Assert.IsNotNull(chest); Assert.IsNotNull(chest.gearPool);
            Assert.GreaterOrEqual(chest.gearPool.Length, 8, "the hold's chests can give Chapter IV gear");
            foreach (var g in chest.gearPool) { Assert.IsNotNull(g); Assert.IsTrue(g.Breakable, g.id); Assert.IsNotNull(g.Icon, g.id); }
        }
    }
}
