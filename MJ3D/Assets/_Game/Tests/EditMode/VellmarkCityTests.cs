using Ashvale.City;
using Ashvale.Economy;
using Ashvale.Items;
using NUnit.Framework;
using UnityEngine;

namespace Ashvale.Tests
{
    /// <summary>
    /// Vellmark's taxes (<see cref="CityTax"/>): named per kind of goods, rounded against you, written out next to every
    /// price, and nothing outside the city. The townsfolk (<see cref="TownTalk"/>): each keeps the same manner, guards
    /// always answer, and directions point the right way.
    /// </summary>
    public class VellmarkCityTests
    {
        static ItemDefinition Item(ItemCategory c, float hunger = 0f)
        {
            var d = ScriptableObject.CreateInstance<ItemDefinition>();
            d.category = c; d.restoreHunger = hunger;
            return d;
        }

        [Test]
        public void EachKindOfGoods_HasItsNamedTax()
        {
            Assert.AreEqual(CityTax.FoodDuty.name, CityTax.OnBuy(Item(ItemCategory.Consumable, 0.2f)).name);
            Assert.AreEqual(CityTax.PhysicDuty.name, CityTax.OnBuy(Item(ItemCategory.Consumable)).name);
            Assert.AreEqual(CityTax.ArmsLevy.name, CityTax.OnBuy(Item(ItemCategory.Weapon)).name);
            Assert.AreEqual(CityTax.ArmsLevy.name, CityTax.OnBuy(Item(ItemCategory.Armor)).name);
            Assert.AreEqual(CityTax.BookExcise.name, CityTax.OnBuy(Item(ItemCategory.SkillBook)).name);
            Assert.AreEqual(CityTax.MarketToll.name, CityTax.OnBuy(Item(ItemCategory.Misc)).name);
            Assert.IsTrue(CityTax.OnBuy(Item(ItemCategory.Quest)).None);
        }

        [Test]
        public void Tax_RoundsUp_AndIsNothingOutsideTheCity()
        {
            Assert.AreEqual(3, CityTax.Amount(30, CityTax.FoodDuty, true));   // 2.4 → 3
            Assert.AreEqual(1, CityTax.Amount(2, CityTax.FoodDuty, true));    // never a free ride
            Assert.AreEqual(0, CityTax.Amount(30, CityTax.FoodDuty, false));
            Assert.AreEqual(0, CityTax.Amount(0, CityTax.ArmsLevy, true));
        }

        [Test]
        public void Labels_WriteTheTaxOut()
        {
            bool was = CityTax.Active;
            try
            {
                CityTax.Active = true;
                Assert.AreEqual("33 g (30 g + 3 g Food Duty)", CityTax.BuyLabel(30, CityTax.FoodDuty));
                Assert.AreEqual("5 g (8 g − 3 g Trade Levy 30%)", CityTax.SellLabel(8));
                Assert.AreEqual("15 g (10 g + 5 g Harbour Dues)", CityTax.FeeLabel(10, 5, CityTax.HarbourDues));
                CityTax.Active = false;
                Assert.AreEqual("30 g", CityTax.BuyLabel(30, CityTax.FoodDuty));
                Assert.AreEqual("8 g", CityTax.SellLabel(8));
            }
            finally { CityTax.Active = was; }
        }

        [Test]
        public void Townsfolk_KeepTheirManner_AndGuardsAlwaysAnswer()
        {
            for (int i = 0; i < 40; i++)
            {
                string id = "npc_c5_oldtown_Townsperson_" + i;
                Assert.AreEqual(TownTalk.MannerOf(id, "Townsperson"), TownTalk.MannerOf(id, "Townsperson"));
                var g = TownTalk.MannerOf("npc_c5_guard_" + i, "City Guard");
                Assert.IsTrue(g == TownTalk.Manner.Helpful || g == TownTalk.Manner.Curt, "a guard always answers");
                Assert.IsTrue(TownTalk.Knows("npc_c5_guard_" + i, "City Guard", "arena"), "guards know the way everywhere");
                Assert.AreNotEqual(TownTalk.Manner.Silent, TownTalk.MannerOf("npc_c5_merchant_" + i, "Merchant"), "a trader always talks");
            }
            int silent = 0;
            for (int i = 0; i < 200; i++) if (TownTalk.MannerOf("npc_test_" + i, "Townsperson") == TownTalk.Manner.Silent) silent++;
            Assert.That(silent, Is.InRange(10, 70), "some, not most, won't stop");
        }

        [Test]
        public void Directions_PointTheRightWay()
        {
            StringAssert.Contains("Head north", TownTalk.Directions(Vector3.zero, new Vector3(0f, 0f, 100f), "the Guild"));
            StringAssert.Contains("Head west", TownTalk.Directions(new Vector3(100f, 0f, 0f), Vector3.zero, "the harbour"));
            StringAssert.Contains("south-east", TownTalk.Directions(Vector3.zero, new Vector3(60f, 0f, -60f), "the smithy"));
            StringAssert.Contains("practically standing in it", TownTalk.Directions(Vector3.zero, new Vector3(5f, 0f, 5f), "the inn"));
        }
    }
}
