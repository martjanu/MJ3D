using Ashvale.Dialogue;
using Ashvale.Economy;
using Ashvale.Items;
using Ashvale.World;
using NUnit.Framework;
using UnityEngine;

namespace Ashvale.Tests
{
    /// <summary>Shops only want their own kind of goods, keepers always offer trade, the guild chest stacks.</summary>
    public class TownServicesTests
    {
        ItemDefinition herb, staff, sword;

        [SetUp]
        public void SetUp()
        {
            herb = ScriptableObject.CreateInstance<ItemDefinition>();
            herb.id = "herb"; herb.maxStack = 20; herb.category = ItemCategory.Material;
            staff = ScriptableObject.CreateInstance<ItemDefinition>();
            staff.id = "staff"; staff.category = ItemCategory.Weapon; staff.role = GearRole.Mage; staff.slot = EquipSlot.Weapon;
            sword = ScriptableObject.CreateInstance<ItemDefinition>();
            sword.id = "sword"; sword.category = ItemCategory.Weapon; sword.role = GearRole.Warrior; sword.slot = EquipSlot.Weapon;
            WorldStash.Clear();
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(herb); Object.DestroyImmediate(staff); Object.DestroyImmediate(sword);
            WorldStash.Clear();
        }

        [Test]
        public void Alchemist_BuysHerbsAndMageGear_ButNotSwords()
        {
            var shop = ScriptableObject.CreateInstance<ShopDefinition>();
            shop.buys = new[] { ItemCategory.Consumable, ItemCategory.Material };
            shop.buysMageGear = true;
            try
            {
                Assert.IsTrue(shop.Buys(herb));
                Assert.IsTrue(shop.Buys(staff));
                Assert.IsFalse(shop.Buys(sword));
            }
            finally { Object.DestroyImmediate(shop); }
        }

        [Test]
        public void Keeper_AlwaysOffersTrade_EvenInAQuestConversation()
        {
            var g = ScriptableObject.CreateInstance<DialogueGraph>();
            g.nodes = new[] { new DialogueNode { id = "q", entry = true, line = "Bring me five pelts?", choices = new[] { new DialogueChoice { text = "Sure.", next = "" } } } };
            var w = new FakeWorld();
            var r = new DialogueRunner(w) { ServiceId = "shop_x" };
            try
            {
                Assert.IsTrue(r.Start(g));
                Assert.AreEqual(2, r.Choices.Count);
                r.Choose(1);
                Assert.Contains("service shop_x", w.log);
                Assert.IsFalse(r.IsActive);
            }
            finally { Object.DestroyImmediate(g); }
        }

        [Test]
        public void AlwaysStockedItem_IsOnTheShelfEveryRefresh_EvenWhenTheShelfIsFull()
        {
            var shop = ScriptableObject.CreateInstance<ShopDefinition>();
            shop.id = "shop_test";
            shop.stock = new[]
            {
                new StockEntry { item = herb, min = 5, max = 5, chance = 1f },
                new StockEntry { item = sword, min = 1, max = 1, chance = 1f },
                new StockEntry { item = staff, min = 1, max = 1, chance = 0f, always = true },
            };
            try
            {
                for (int day = 1; day <= 20; day++)
                {
                    var st = new ShopState(shop.id, 0);
                    st.Roll(shop, 777, day, 2);
                    Assert.IsTrue(st.Items.Exists(i => i.Definition == staff), "day " + day);
                }
            }
            finally { Object.DestroyImmediate(shop); }
        }

        [Test]
        public void GuildStorage_StacksSameItems()
        {
            Assert.IsTrue(WorldStash.Deposit(new ItemInstance(herb, 5)));
            Assert.IsTrue(WorldStash.Deposit(new ItemInstance(herb, 4)));
            Assert.AreEqual(1, WorldStash.Storage.Count);
            Assert.AreEqual(9, WorldStash.Storage[0].Count);
        }
    }
}
