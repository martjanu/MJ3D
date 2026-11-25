using System.Collections.Generic;
using Ashvale.Mountain;
using NUnit.Framework;
using UnityEngine;

namespace Ashvale.Tests
{
    /// <summary>The old mine's skill books (<see cref="MineBooks"/>): a chest's chance grows with Luck, and any of the
    /// six can come.</summary>
    public class MineBooksTests
    {
        [Test]
        public void AChest_IsTenInAHundred_AndTwoMoreForEveryTenLuck()
        {
            Assert.AreEqual(1f / 6f, MineBooks.Chance(0f), 0.0001f);
            Assert.AreEqual(1f / 6f, MineBooks.Chance(9f), 0.0001f, "nine points aren't ten yet");
            Assert.AreEqual(1f / 6f + 0.02f, MineBooks.Chance(10f), 0.0001f);
            Assert.AreEqual(1f / 6f + 0.06f, MineBooks.Chance(35f), 0.0001f);
            Assert.AreEqual(1f / 6f, MineBooks.Chance(-4f), 0.0001f);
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
            // six sticks or two pieces of firewood a night (2026-11-19)
            Assert.IsTrue(Ashvale.Mountain.GuestHearth.Enough(Ashvale.Mountain.GuestHearth.PointsOf(6, 0)));
            Assert.IsTrue(Ashvale.Mountain.GuestHearth.Enough(Ashvale.Mountain.GuestHearth.PointsOf(0, 2)));
            Assert.IsTrue(Ashvale.Mountain.GuestHearth.Enough(Ashvale.Mountain.GuestHearth.PointsOf(3, 1)));
            Assert.IsFalse(Ashvale.Mountain.GuestHearth.Enough(Ashvale.Mountain.GuestHearth.PointsOf(5, 0)));
            Assert.IsFalse(Ashvale.Mountain.GuestHearth.Enough(Ashvale.Mountain.GuestHearth.PointsOf(0, 1)));
            Assert.IsFalse(Ashvale.Mountain.GuestHearth.Enough(Ashvale.Mountain.GuestHearth.PointsOf(2, 1)));
            StringAssert.Contains("1 more stick or 1 more piece", Ashvale.Mountain.GuestHearth.Wants(5));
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
            Assert.IsFalse(Ashvale.Mountain.HomeLife.Heard(22f, true)); Assert.IsTrue(Ashvale.Mountain.HomeLife.Heard(18f, true));   // (gone to bed from 20:00, 2026-11-24) Assert.IsTrue(Ashvale.Mountain.HomeLife.Heard(13f, true));
            Assert.IsFalse(Ashvale.Mountain.HomeLife.Heard(22f, false));
        }

        [Test]
        public void Braziers_BurnOutOneByOne_AndAreKeptFromFirstLight()
        {
            float lo = 99f, hi = -1f;
            for (int k = 0; k < 40; k++)
            {
                float st = Ashvale.Mountain.VillageBrazier.Stagger(new Vector3(k * 3.7f - 60f, 0f, k * 5.1f - 40f));
                Assert.GreaterOrEqual(st, 0f); Assert.Less(st, Ashvale.Mountain.VillageBrazier.StaggerHours);
                lo = Mathf.Min(lo, st); hi = Mathf.Max(hi, st);
            }
            Assert.Greater(hi - lo, 0.5f, "not all at the same time");
            Assert.AreEqual(Ashvale.Mountain.VillageBrazier.Stagger(new Vector3(3f, 0f, 4f)), Ashvale.Mountain.VillageBrazier.Stagger(new Vector3(3f, 0f, 4f)));
            Assert.IsFalse(Ashvale.Mountain.VillageBrazier.KeptHour(5.9f, 22.7f));
            Assert.IsTrue(Ashvale.Mountain.VillageBrazier.KeptHour(6f, 22.7f));
            Assert.IsTrue(Ashvale.Mountain.VillageBrazier.KeptHour(22.5f, 22.7f));
            Assert.IsFalse(Ashvale.Mountain.VillageBrazier.KeptHour(22.8f, 22.7f));
        }

        [Test]
        public void Loans_FiftyAtATime_SixtyBack_AtMostFive()
        {
            Assert.AreEqual(60, EmberfallLoans.Owes(1));
            Assert.AreEqual(300, EmberfallLoans.Owes(EmberfallLoans.MaxLoans));
            Assert.AreEqual(250, EmberfallLoans.Loan * EmberfallLoans.MaxLoans);
            Assert.AreEqual(5, EmberfallLoans.CanBorrow(0));
            Assert.AreEqual(2, EmberfallLoans.CanBorrow(3));
            Assert.AreEqual(0, EmberfallLoans.CanBorrow(5));
        }

        [Test]
        public void ADeath_WakesHimTheNextMorningAtEight()
        {
            Assert.AreEqual(1440.0 + 480.0, Ashvale.World.GameSession.NextMorning(0.0));
            Assert.AreEqual(1440.0 + 480.0, Ashvale.World.GameSession.NextMorning(23.9 * 60.0));
            Assert.AreEqual(2 * 1440.0 + 480.0, Ashvale.World.GameSession.NextMorning(1440.0 + 7 * 60.0), "even at seven in the morning: the next day");
        }

        [Test]
        public void BuyingWarmClothes_CostsMore_ThanTheirPeltsSoldAndTheFee()
        {
            // (the user, 2026-11-18: buying must not be cheaper than selling the pelts it would take and paying the furrier)
            int Sale(string id) { foreach (var b in EmberfallCrafts.Buys(EmberfallCrafts.Furrier)) if (b.item == id) return b.price; return 0; }
            int Craft(string result)
            {
                foreach (var r in EmberfallCrafts.For(EmberfallCrafts.Furrier))
                    if (r.result == result) { int c = r.fee; foreach (var n in r.needs) c += n.count * Sale(n.item); return c; }
                return 0;
            }
            const float Markup = 2.5f;   // (EconomyConfig.buyMarkup)
            Assert.Greater(40 * Markup, Craft(EmberfallCrafts.FurHat) * 1.1f, "the wool cap against the fur hat");
            Assert.Greater(120 * Markup, Craft(EmberfallCrafts.FurCloak) * 1.1f, "the wool cloak against the fur cloak");
        }

        [Test]
        public void NightAttacks_GrowWithTheDistanceFromTheVillage()
        {
            Assert.AreEqual(0f, MountainSpawner.NightFar(0f));
            Assert.AreEqual(0.5f, MountainSpawner.NightFar(MountainSpawner.FarOut / 2f), 1e-4f);
            Assert.AreEqual(1f, MountainSpawner.NightFar(float.MaxValue), "no village: the wild mountain");
        }

        [Test]
        public void MineWoodwork_GivesFirewoodBySize_AndNothingElseBreaks()
        {
            Assert.AreEqual(2, SmashableWood.YieldOf("PK_GuardTable"));
            Assert.AreEqual(2, SmashableWood.YieldOf("GK_MineSupport (1)"));
            Assert.AreEqual(3, SmashableWood.YieldOf("MK_LiftCage"));
            Assert.AreEqual(1, SmashableWood.YieldOf("GK_Crates(Clone)"));
            Assert.AreEqual(0, SmashableWood.YieldOf("GK_Chains"), "iron");
            Assert.AreEqual(0, SmashableWood.YieldOf("MK_CrystalCluster"));
            Assert.IsTrue(World.WorldStash.KeepsPilesForGood(World.GameSession.GreyspineScene), "logs left lying in the Greyspine stay for good");
        }
    }
}
