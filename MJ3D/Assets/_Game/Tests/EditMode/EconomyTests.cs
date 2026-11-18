using Ashvale.Economy;
using Ashvale.Items;
using Ashvale.Save;
using NUnit.Framework;
using UnityEngine;

namespace Ashvale.Tests
{
    public class EconomyTests
    {
        EconomyConfig cfg;
        ItemDefinition sword, bread, bones;
        ShopDefinition shop;

        [SetUp]
        public void SetUp()
        {
            cfg = ScriptableObject.CreateInstance<EconomyConfig>();
            bones = ScriptableObject.CreateInstance<ItemDefinition>();
            bones.id = "bones"; bones.value = 3; bones.maxStack = 20; bones.category = ItemCategory.Material;
            cfg.upgradeTiers = new[]
            {
                new UpgradeTier { goldBase = 15, goldPerValue = 0.3f, materials = new[] { new MaterialCost { item = bones, count = 3 } } },
                new UpgradeTier { goldBase = 30, goldPerValue = 0.6f }
            };
            sword = ScriptableObject.CreateInstance<ItemDefinition>();
            sword.id = "sword"; sword.value = 50; sword.damage = 10f; sword.maxDurability = 100f;
            sword.category = ItemCategory.Weapon; sword.slot = EquipSlot.Weapon;
            bread = ScriptableObject.CreateInstance<ItemDefinition>();
            bread.id = "bread"; bread.value = 3; bread.maxStack = 10; bread.category = ItemCategory.Consumable;
            shop = ScriptableObject.CreateInstance<ShopDefinition>();
            shop.id = "shop_test";
            shop.refreshDays = 3;
            shop.stock = new[]
            {
                new StockEntry { item = sword, min = 1, max = 1, chance = 0.5f },
                new StockEntry { item = bread, min = 4, max = 8, chance = 1f }
            };
            shop.buys = new[] { ItemCategory.Weapon };
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(cfg); Object.DestroyImmediate(bones); Object.DestroyImmediate(sword);
            Object.DestroyImmediate(bread); Object.DestroyImmediate(shop);
        }

        [Test]
        public void Luck_LowersBuyPrices_RaisesSellPrices_WithinLimits()
        {
            Assert.AreEqual(1f, Pricing.LuckFactor(cfg, 5f, 5f), 1e-5f);
            float better = Pricing.LuckFactor(cfg, 10f, 5f);
            Assert.AreEqual(0.9f, better, 1e-5f);
            Assert.AreEqual(cfg.bestPriceFactor, Pricing.LuckFactor(cfg, 100f, 5f), 1e-5f);
            var it = new ItemInstance(sword);
            Assert.AreEqual(50, Pricing.BuyPrice(cfg, it, 1f));
            Assert.AreEqual(45, Pricing.BuyPrice(cfg, it, better));
            Assert.AreEqual(20, Pricing.SellPrice(cfg, it, 1f));
            Assert.Greater(Pricing.SellPrice(cfg, it, better), 20);
        }

        [Test]
        public void DamagedItems_SellForLess_AndCostToRepair()
        {
            var it = new ItemInstance(sword);
            Assert.AreEqual(0, Pricing.RepairCost(cfg, it, 1f));
            it.Wear(50f);
            Assert.Less(Pricing.SellPrice(cfg, it, 1f), 20);
            Assert.AreEqual(13, Pricing.RepairCost(cfg, it, 1f));   // 50 value x 50% missing x 0.5, rounded up
            it.Repair();
            Assert.AreEqual(0, Pricing.RepairCost(cfg, it, 1f));
        }

        [Test]
        public void Upgrades_RaiseDamageAndValue_UpToMax()
        {
            var it = new ItemInstance(sword);
            Assert.IsTrue(Pricing.NextUpgrade(cfg, it, out var tier, out int gold, 1f));
            Assert.AreEqual(30, gold);   // 15 + 0.3 x 50
            Assert.AreEqual(3, tier.materials[0].count);
            it.AddUpgrade();
            Assert.AreEqual(11f, it.Damage, 1e-4f);
            Assert.AreEqual("+1", it.Name.Substring(it.Name.Length - 2));
            it.AddUpgrade();
            Assert.IsFalse(Pricing.NextUpgrade(cfg, it, out _, out _, 1f));   // only 2 tiers configured
            Assert.IsFalse(Pricing.CanUpgrade(new ItemInstance(bread)));
        }

        [Test]
        public void StockRoll_IsDeterministic_AndRefreshesAfterDays()
        {
            var a = new ShopState(shop.id, 1);
            var b = new ShopState(shop.id, 1);
            a.Roll(shop, 777, 1, 24);
            b.Roll(shop, 777, 1, 24);
            Assert.AreEqual(a.Items.Count, b.Items.Count);
            for (int i = 0; i < a.Items.Count; i++)
            {
                Assert.AreEqual(a.Items[i].Definition, b.Items[i].Definition);
                Assert.AreEqual(a.Items[i].Count, b.Items[i].Count);
            }
            Assert.IsFalse(a.NeedsRefresh(shop, 3));
            Assert.IsTrue(a.NeedsRefresh(shop, 4));
            int breadCount = 0;
            foreach (var it in a.Items) if (it.Definition == bread) breadCount += it.Count;
            Assert.That(breadCount, Is.InRange(4, 8));
        }

        [Test]
        public void ShopBuysOnlyItsCategories_AndStacksSoldItems()
        {
            Assert.IsTrue(shop.Buys(sword));
            Assert.IsFalse(shop.Buys(bread));
            var s = new ShopState(shop.id, 1);
            Assert.IsTrue(s.Receive(new ItemInstance(bread, 2), 24));
            Assert.IsTrue(s.Receive(new ItemInstance(bread, 3), 24));
            Assert.AreEqual(1, s.Items.Count);
            Assert.AreEqual(5, s.Items[0].Count);
            Assert.IsFalse(s.Receive(new ItemInstance(sword), 1));   // full
        }

        [Test]
        public void SeedHash_IsStable()
        {
            Assert.AreEqual(ShopState.Seed(1, "shop_trader", 4), ShopState.Seed(1, "shop_trader", 4));
            Assert.AreNotEqual(ShopState.Seed(1, "shop_trader", 4), ShopState.Seed(1, "shop_trader", 7));
            Assert.AreNotEqual(ShopState.Seed(1, "shop_trader", 4), ShopState.Seed(1, "shop_smith", 4));
        }

        [Test]
        public void UpgradeLevel_SurvivesSaving()
        {
            var db = ScriptableObject.CreateInstance<GameDatabase>();
            db.items = new[] { sword };
            try
            {
                var it = new ItemInstance(sword);
                it.AddUpgrade(); it.AddUpgrade();
                var back = GameStateMapper.FromData(GameStateMapper.ToData(it), db);
                Assert.AreEqual(2, back.Upgrade);
                Assert.AreEqual(it.Damage, back.Damage, 1e-4f);
            }
            finally { Object.DestroyImmediate(db); }
        }

        [Test]
        public void OneOfGroup_PutsExactlyOneOnTheShelf_AndANewListRollsAgain()
        {
            var a = ScriptableObject.CreateInstance<ItemDefinition>(); a.id = "t_cap"; a.maxStack = 5;
            var b = ScriptableObject.CreateInstance<ItemDefinition>(); b.id = "t_cloak"; b.maxStack = 5;
            var shop = ScriptableObject.CreateInstance<ShopDefinition>(); shop.id = "t_shop"; shop.refreshDays = 3;
            shop.stock = new[] { new StockEntry { item = a, min = 1, max = 1, oneOf = "wool" }, new StockEntry { item = b, min = 1, max = 1, oneOf = "wool" } };
            try
            {
                bool sawA = false, sawB = false;
                for (int day = 1; day < 60; day++)
                {
                    var st = new ShopState(shop.id, day); st.Roll(shop, 77, day, 20);
                    Assert.AreEqual(1, st.Items.Count);
                    Assert.AreEqual(1, st.Items[0].Count);
                    if (st.Items[0].Definition == a) sawA = true; else sawB = true;
                }
                Assert.IsTrue(sawA && sawB, "both come up, in turn");
                var s1 = new ShopState(shop.id, 5); s1.Roll(shop, 77, 5, 20);
                Assert.IsFalse(s1.NeedsRefresh(shop, 6));
                shop.stockVersion = 2;
                Assert.IsTrue(s1.NeedsRefresh(shop, 6), "a shelf rolled under the old list is rolled again");
            }
            finally { Object.DestroyImmediate(a); Object.DestroyImmediate(b); Object.DestroyImmediate(shop); }
        }

        [Test]
        public void EverythingSellsForSomething_FoodForMore_AndNeverBuysAsCheap()
        {
            var cfg = ScriptableObject.CreateInstance<EconomyConfig>();
            var stick = ScriptableObject.CreateInstance<ItemDefinition>(); stick.id = "t_stick"; stick.value = 1;
            var nothing = ScriptableObject.CreateInstance<ItemDefinition>(); nothing.id = "t_nothing"; nothing.value = 0;
            var bread = ScriptableObject.CreateInstance<ItemDefinition>(); bread.id = "t_bread"; bread.value = 1; bread.restoreHunger = 0.2f;
            try
            {
                foreach (var d in new[] { stick, nothing, bread })
                {
                    var it = new ItemInstance(d, 1);
                    Assert.GreaterOrEqual(Pricing.SellPrice(cfg, it, 1f), 1, d.id);
                    Assert.Greater(Pricing.BuyPrice(cfg, it, 1f), Pricing.SellPrice(cfg, it, 1f), d.id + ": bought dearer than sold");
                }
                Assert.GreaterOrEqual(Pricing.SellPrice(cfg, new ItemInstance(bread, 1), 1f), 2, "food is worth more");
            }
            finally { Object.DestroyImmediate(cfg); Object.DestroyImmediate(stick); Object.DestroyImmediate(nothing); Object.DestroyImmediate(bread); }
        }

        [Test]
        public void Overweight_TiresByHowFarOver()
        {
            Assert.AreEqual(1f, Ashvale.Survival.HeroSurvival.OverweightFatigue(40f, 50f));
            Assert.AreEqual(1.2f, Ashvale.Survival.HeroSurvival.OverweightFatigue(55f, 50f), 0.001f);
            Assert.AreEqual(1.5f, Ashvale.Survival.HeroSurvival.OverweightFatigue(62.5f, 50f), 0.001f);
            Assert.AreEqual(2f, Ashvale.Survival.HeroSurvival.OverweightFatigue(75f, 50f), 0.001f);
            Assert.AreEqual(3f, Ashvale.Survival.HeroSurvival.OverweightFatigue(500f, 50f), 0.001f);
        }
    }
}
