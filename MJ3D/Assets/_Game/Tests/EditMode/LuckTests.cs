using Ashvale.Items;
using NUnit.Framework;
using UnityEngine;

namespace Ashvale.Tests
{
    public class LuckTests
    {
        [TearDown] public void Reset() => Luck.Points = -1f;

        static int RarestOf(float luckPoints, float tableLuck)
        {
            var s = ScriptableObject.CreateInstance<LootSettings>();
            Luck.Points = luckPoints;
            var rng = new System.Random(7);
            int top = 0;
            for (int i = 0; i < 4000; i++) top = Mathf.Max(top, (int)s.RollRarity(rng, tableLuck));
            Object.DestroyImmediate(s);
            return top;
        }

        [Test]
        public void Luck5_NeverRollsAboveRare_EvenFromElites()
        {
            Assert.AreEqual((int)Rarity.Rare, RarestOf(5f, 1f));
        }

        [Test]
        public void MoreLuck_LiftsTheCap()
        {
            Assert.AreEqual((int)Rarity.Epic, RarestOf(12f, 1f));
            Assert.AreEqual((int)Rarity.Legendary, RarestOf(15f, 1f));
        }

        [Test]
        public void NoHero_NoCap()
        {
            Assert.AreEqual((int)Rarity.Legendary, RarestOf(-1f, 1f));
        }
    }
}
