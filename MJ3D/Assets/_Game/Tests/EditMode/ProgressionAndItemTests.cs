using System.Collections.Generic;
using Ashvale.Items;
using Ashvale.Stats;
using NUnit.Framework;
using UnityEngine;

namespace Ashvale.Tests
{
    public class CharacterStatsTests
    {
        static CharacterStats New() => new CharacterStats(new StatFormulas(), new XpCurve { baseXp = 20f, exponent = 1.5f }, 3, 5f);

        [Test]
        public void StartingValues_MatchOldHeroNumbers()
        {
            var s = New();
            Assert.AreEqual(120f, s.Get(Stat.MaxHealth), 0.001f);
            Assert.AreEqual(60f, s.Get(Stat.MaxMana), 0.001f);
            Assert.AreEqual(100f, s.Get(Stat.MaxStamina), 0.001f);
            Assert.AreEqual(1.5f, s.Get(Stat.ManaRegen), 0.001f);
            Assert.AreEqual(1f, s.Get(Stat.SpellPower), 0.001f);
            Assert.AreEqual(45f, s.Get(Stat.CarryWeight), 0.001f);
        }

        [Test]
        public void Modifiers_FlatThenPercent_AndRemoveBySource()
        {
            var s = New();
            var ring = new object();
            s.AddModifier(new StatModifier(Stat.Vitality, 2f, 0f, ring));          // 7 Vit -> 140 HP
            s.AddModifier(new StatModifier(Stat.MaxHealth, 10f, 0.1f, ring));      // (140 + 10) * 1.1
            Assert.AreEqual(165f, s.Get(Stat.MaxHealth), 0.001f);
            Assert.AreEqual(2, s.RemoveModifiersFrom(ring));
            Assert.AreEqual(120f, s.Get(Stat.MaxHealth), 0.001f);
        }

        [Test]
        public void AddXp_LevelsUp_AndGrantsPoints()
        {
            var s = New();
            int ups = 0;
            s.LeveledUp += _ => ups++;
            Assert.AreEqual(20, s.XpToNext);
            int gained = s.AddXp(20 + 57 + 5);   // level 2 needs 20, level 3 needs round(20 * 2^1.5) = 57
            Assert.AreEqual(2, gained);
            Assert.AreEqual(2, ups);
            Assert.AreEqual(3, s.Level);
            Assert.AreEqual(5, s.Xp);
            Assert.AreEqual(6, s.UnspentPoints);
            Assert.AreEqual(120f + 2 * 8f, s.Get(Stat.MaxHealth), 0.001f);
        }

        [Test]
        public void SpendPoint_OnlyAttributes_AndOnlyWithPoints()
        {
            var s = New();
            Assert.IsFalse(s.SpendPoint(Stat.Intelligence));
            s.AddXp(20);
            Assert.IsFalse(s.SpendPoint(Stat.MaxHealth));
            Assert.IsTrue(s.SpendPoint(Stat.Intelligence));
            Assert.AreEqual(6f, s.Get(Stat.Intelligence), 0.001f);
            Assert.AreEqual(1.05f, s.Get(Stat.SpellPower), 0.001f);
            Assert.AreEqual(2, s.UnspentPoints);
        }
    }

    public class InventoryTests
    {
        static ItemDefinition Def(string id, int maxStack = 1, float weight = 1f, EquipSlot slot = EquipSlot.None, bool roll = false)
        {
            var d = ScriptableObject.CreateInstance<ItemDefinition>();
            d.id = id; d.maxStack = maxStack; d.weight = weight; d.slot = slot; d.canRollRarity = roll;
            return d;
        }

        [Test]
        public void PouringOutALantern_GivesItsWholeFlasks()
        {
            var lamp = Def("item_storm_lantern");
            lamp.lightRange = 14f; lamp.maxDurability = 100f; lamp.burnSeconds = 1800f;   // as the game's storm lantern: 30 flasks full
            Assert.AreEqual(30, Ashvale.UI.BuddyCraftWindow.Flasks(new ItemInstance(lamp, 1, Rarity.Common, null, 100f)), "full");
            Assert.AreEqual(15, Ashvale.UI.BuddyCraftWindow.Flasks(new ItemInstance(lamp, 1, Rarity.Common, null, 50f)), "half");
            Assert.AreEqual(1, Ashvale.UI.BuddyCraftWindow.Flasks(new ItemInstance(lamp, 1, Rarity.Common, null, 5f)), "a flask and a half: the half stays behind");
            Assert.AreEqual(0, Ashvale.UI.BuddyCraftWindow.Flasks(new ItemInstance(lamp, 1, Rarity.Common, null, 3f)), "less than a flask");
            var stone = Def("stone");
            Assert.AreEqual(0, Ashvale.UI.BuddyCraftWindow.Flasks(new ItemInstance(stone)), "not a lamp");
            Object.DestroyImmediate(lamp); Object.DestroyImmediate(stone);
        }

        [Test]
        public void Potions_HealTheLargerOfFlatAndShare()
        {
            var potion = Def("potion");
            potion.restoreHealth = 40f; potion.restoreHealthShare = 0.15f;
            potion.restoreMana = 30f; potion.restoreManaShare = 0.15f;
            Assert.AreEqual(40f, potion.HealthFor(100f), 0.001f, "a young hero: the flat 40 is more than 15 %");
            Assert.AreEqual(271.65f, potion.HealthFor(1811f), 0.01f, "level 90: 15 % of 1811");
            Assert.AreEqual(313.35f, potion.ManaFor(2089f), 0.01f);
            var food = Def("food"); food.restoreHealth = 40f;
            Assert.AreEqual(40f, food.HealthFor(1811f), 0.001f, "no share set: the flat amount only");
            Object.DestroyImmediate(potion); Object.DestroyImmediate(food);
        }

        [Test]
        public void Stacks_FillExistingFirst_ThenNewSlots()
        {
            var potion = Def("potion", maxStack: 10, weight: 0.5f);
            var inv = new Inventory(3);
            Assert.AreEqual(7, inv.Add(new ItemInstance(potion, 7)));
            Assert.AreEqual(8, inv.Add(new ItemInstance(potion, 8)));
            Assert.AreEqual(10, inv[0].Count);
            Assert.AreEqual(5, inv[1].Count);
            Assert.AreEqual(1, inv.FreeSlots);
            Assert.AreEqual(7.5f, inv.TotalWeight, 0.001f);
        }

        [Test]
        public void Full_AddsWhatFits_AndKeepsRemainder()
        {
            var bone = Def("bone", maxStack: 5);
            var inv = new Inventory(1);
            var drop = new ItemInstance(bone, 5);
            inv.Add(drop);
            var more = new ItemInstance(bone, 3);
            Assert.AreEqual(0, inv.Add(more));
            Assert.AreEqual(3, more.Count);
            Assert.IsFalse(inv.CanAddAll(more));
        }

        [Test]
        public void RolledItems_DoNotStack()
        {
            var ring = Def("ring", maxStack: 5, slot: EquipSlot.Ring, roll: true);
            var a = new ItemInstance(ring, 1, Rarity.Rare, new List<StatBonus> { new StatBonus(Stat.Strength, 2f) });
            var b = new ItemInstance(ring, 1);
            Assert.IsFalse(a.CanStackWith(b));
        }

        [Test]
        public void Gold_CannotGoNegative()
        {
            var inv = new Inventory(5);
            inv.AddGold(60);
            Assert.IsFalse(inv.SpendGold(61));
            Assert.IsTrue(inv.SpendGold(20));
            Assert.AreEqual(40, inv.Gold);
        }

        [Test]
        public void TwoHanded_TakesOffShield()
        {
            var eq = new Equipment();
            var shield = new ItemInstance(Def("shield", slot: EquipSlot.OffHand));
            var spearDef = Def("spear", slot: EquipSlot.Weapon); spearDef.twoHanded = true;
            eq.Equip(shield, out _, out _);
            Assert.AreEqual(1, eq.DisplacedCount(spearDef));
            eq.Equip(new ItemInstance(spearDef), out var a, out var b);
            Assert.IsNull(a);
            Assert.AreSame(shield, b);
            Assert.IsNull(eq[WornSlot.OffHand]);
        }

        [Test]
        public void SecondRing_GoesToFreeRingSlot()
        {
            var eq = new Equipment();
            var ringDef = Def("ring", slot: EquipSlot.Ring);
            eq.Equip(new ItemInstance(ringDef), out _, out _);
            eq.Equip(new ItemInstance(ringDef), out var a, out _);
            Assert.IsNull(a);
            Assert.IsNotNull(eq[WornSlot.Ring1]);
            Assert.IsNotNull(eq[WornSlot.Ring2]);
        }

        [Test]
        public void Durability_BreaksAtZero()
        {
            var sword = Def("sword", slot: EquipSlot.Weapon); sword.maxDurability = 2f;
            var it = new ItemInstance(sword);
            Assert.IsFalse(it.Wear(1.5f));
            Assert.IsTrue(it.Wear(1f));
            Assert.IsTrue(it.IsBroken);
        }
    }

    public class LootTests
    {
        [Test]
        public void RarityAffixCount_MatchesRarity_AndNoDuplicateStats()
        {
            var settings = ScriptableObject.CreateInstance<LootSettings>();
            settings.affixes = new[]
            {
                new AffixDefinition { stat = Stat.Strength, minFlat = 1, maxFlat = 3 },
                new AffixDefinition { stat = Stat.Intelligence, minFlat = 1, maxFlat = 3 },
                new AffixDefinition { stat = Stat.Vitality, minFlat = 1, maxFlat = 3 },
                new AffixDefinition { stat = Stat.Armor, minFlat = 1, maxFlat = 3, slots = new[] { EquipSlot.Chest } },
            };
            var ring = ScriptableObject.CreateInstance<ItemDefinition>();
            ring.slot = EquipSlot.Ring; ring.canRollRarity = true; ring.maxRarity = Rarity.Legendary;   // a high-grade base
            var rng = new System.Random(7);
            var it = settings.Roll(ring, rng, Rarity.Epic);
            Assert.AreEqual(3, it.Affixes.Count);
            var seen = new HashSet<Stat>();
            foreach (var a in it.Affixes) { Assert.IsTrue(seen.Add(a.stat)); Assert.AreNotEqual(Stat.Armor, a.stat); }
        }

        [Test]
        public void SimpleBase_RarityCappedAtItsMax_AndNamed()
        {
            var settings = ScriptableObject.CreateInstance<LootSettings>();
            settings.affixes = new[] { new AffixDefinition { stat = Stat.Strength, minFlat = 1, maxFlat = 3 }, new AffixDefinition { stat = Stat.Dexterity, minFlat = 1, maxFlat = 3 }, new AffixDefinition { stat = Stat.Vitality, minFlat = 1, maxFlat = 3 } };
            var ring = ScriptableObject.CreateInstance<ItemDefinition>();
            ring.name = "item_test_ring"; ring.displayName = "Copper Ring"; ring.slot = EquipSlot.Ring; ring.canRollRarity = true;   // default maxRarity = Rare
            var it = settings.Roll(ring, new System.Random(3), Rarity.Legendary);
            Assert.AreEqual(Rarity.Rare, it.Rarity);
            StringAssert.Contains("Copper Ring of the", it.Name);
            Assert.IsFalse(it.Name.Contains("Legendary"));
            var again = new ItemInstance(ring, 1, it.Rarity, new List<StatBonus>(it.Affixes));
            Assert.AreEqual(it.Name, again.Name, "names are stable for the same bonuses (save/load)");
        }

        [Test]
        public void SameSeed_SameLoot()
        {
            var meat = ScriptableObject.CreateInstance<ItemDefinition>(); meat.maxStack = 20;
            var table = ScriptableObject.CreateInstance<LootTable>();
            table.goldMin = 1; table.goldMax = 10;
            table.entries = new[] { new LootEntry { item = meat, chance = 0.5f, min = 1, max = 3 } };
            string Run(int seed)
            {
                var rng = new System.Random(seed);
                var items = table.RollItems(rng, null);
                return table.RollGold(rng) + ":" + (items.Count > 0 ? items[0].Count : 0);
            }
            Assert.AreEqual(Run(42), Run(42));
        }
    }
}
