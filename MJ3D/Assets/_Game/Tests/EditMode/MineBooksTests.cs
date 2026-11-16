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

        [Test]
        public void GuestHearth_ThreeSticksOrTwoFirewood_LastASleep()
        {
            Assert.IsTrue(Ashvale.Mountain.GuestHearth.Enough(Ashvale.Mountain.GuestHearth.PointsOf(3, 0)));
            Assert.IsTrue(Ashvale.Mountain.GuestHearth.Enough(Ashvale.Mountain.GuestHearth.PointsOf(0, 2)));
            Assert.IsTrue(Ashvale.Mountain.GuestHearth.Enough(Ashvale.Mountain.GuestHearth.PointsOf(2, 1)));
            Assert.IsFalse(Ashvale.Mountain.GuestHearth.Enough(Ashvale.Mountain.GuestHearth.PointsOf(2, 0)));
            Assert.IsFalse(Ashvale.Mountain.GuestHearth.Enough(Ashvale.Mountain.GuestHearth.PointsOf(0, 1)));
            Assert.IsFalse(Ashvale.Mountain.GuestHearth.Enough(Ashvale.Mountain.GuestHearth.PointsOf(1, 1)));
            StringAssert.Contains("1 more stick or 1 more piece", Ashvale.Mountain.GuestHearth.Wants(4));
            Assert.AreEqual("", Ashvale.Mountain.GuestHearth.Wants(6));
        }

        [Test]
        public void Homes_AreDarkAndSilent_FromMidnightToSix()
        {
            foreach (float h in new[] { 0f, 2.5f, 5.9f })
            {
                Assert.IsFalse(Ashvale.Mountain.HomeLife.LampLit(h)); Assert.IsFalse(Ashvale.Mountain.HomeLife.Heard(h, true));
            }
            Assert.IsTrue(Ashvale.Mountain.HomeLife.LampLit(21f)); Assert.IsTrue(Ashvale.Mountain.HomeLife.LampLit(23.9f)); Assert.IsTrue(Ashvale.Mountain.HomeLife.LampLit(6.5f));
            Assert.IsFalse(Ashvale.Mountain.HomeLife.LampLit(12f));
            Assert.IsTrue(Ashvale.Mountain.HomeLife.Heard(22f, true)); Assert.IsTrue(Ashvale.Mountain.HomeLife.Heard(13f, true));
            Assert.IsFalse(Ashvale.Mountain.HomeLife.Heard(22f, false));
        }
    }
}
