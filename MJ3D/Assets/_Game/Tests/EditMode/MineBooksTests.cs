using System.Collections.Generic;
using Ashvale.Mountain;
using NUnit.Framework;

namespace Ashvale.Tests
{
    /// <summary>The old mine's skill books (<see cref="MineBooks"/>): a chest's chance grows with Luck, and any of the
    /// six can come.</summary>
    public class MineBooksTests
    {
        [Test]
        public void AChest_IsTenInAHundred_AndTwoMoreForEveryTenLuck()
        {
            Assert.AreEqual(0.10f, MineBooks.Chance(0f), 0.0001f);
            Assert.AreEqual(0.10f, MineBooks.Chance(9f), 0.0001f, "nine points aren't ten yet");
            Assert.AreEqual(0.12f, MineBooks.Chance(10f), 0.0001f);
            Assert.AreEqual(0.16f, MineBooks.Chance(35f), 0.0001f);
            Assert.AreEqual(0.10f, MineBooks.Chance(-4f), 0.0001f);
            Assert.AreEqual(1f, MineBooks.Chance(100000f), 0.0001f, "never more than certain");
        }

        [Test]
        public void AnyOfTheSix_CanCome_AndTheHealingBookNever()
        {
            var seen = new HashSet<string>();
            for (int roll = -12; roll < 60; roll++) seen.Add(MineBooks.BookFor(roll));
            Assert.AreEqual(6, seen.Count);
            Assert.IsFalse(seen.Contains(EmberfallCrafts.BookOf(MineBooks.HealSkill)), "the healing book is only sold");
        }
    }
}
