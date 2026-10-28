using Ashvale.City;
using NUnit.Framework;

namespace Ashvale.Tests
{
    /// <summary>Ruler's Day's calendar: the phases follow the story's events, rounds open at their hours (or any later
    /// morning), and nothing is ever locked out by sleeping through an hour.</summary>
    public class RulersDayTests
    {
        static RulersDay.Phase P(bool rankA, int day1, int today, bool speech = false, int day2 = -1, bool semi = false, int day3 = -1)
            => RulersDay.PhaseOf(rankA, day1, today, speech, day2, semi, day3);

        [Test]
        public void Phases_FollowTheStory()
        {
            Assert.AreEqual(RulersDay.Phase.None, P(false, 10, 12));
            Assert.AreEqual(RulersDay.Phase.None, P(true, -1, 12));
            Assert.AreEqual(RulersDay.Phase.Waiting, P(true, 10, 8));
            Assert.AreEqual(RulersDay.Phase.Day1, P(true, 10, 10));
            Assert.AreEqual(RulersDay.Phase.Day1, P(true, 10, 13), "the speech not heard yet: still Day 1, however late");
            Assert.AreEqual(RulersDay.Phase.Day1, P(true, 10, 10, true, 11), "heard, but Day 2 starts tomorrow");
            Assert.AreEqual(RulersDay.Phase.Day2, P(true, 10, 11, true, 11));
            Assert.AreEqual(RulersDay.Phase.Day2, P(true, 10, 15, true, 11), "the semi-final not won: still Day 2");
            Assert.AreEqual(RulersDay.Phase.Day3, P(true, 10, 12, true, 11, true, 12));
        }

        [Test]
        public void Rounds_OpenAtTheirHours_InOrder()
        {
            var none = new[] { false, false, false };
            Assert.IsFalse(RulersDay.RoundOpen(0, 11, 8.5f, 11, none), "before nine bells");
            Assert.IsTrue(RulersDay.RoundOpen(0, 11, 9f, 11, none));
            Assert.IsFalse(RulersDay.RoundOpen(1, 11, 14f, 11, none), "round 1 not won");
            var one = new[] { true, false, false };
            Assert.IsFalse(RulersDay.RoundOpen(1, 11, 12f, 11, one), "before thirteen bells");
            Assert.IsTrue(RulersDay.RoundOpen(1, 11, 13f, 11, one));
            Assert.IsFalse(RulersDay.RoundOpen(0, 11, 13f, 11, one), "already won");
            Assert.IsFalse(RulersDay.RoundOpen(0, 10, 13f, 11, none), "Day 2 hasn't come");
        }

        [Test]
        public void MissedHours_OpenFromTheNextMorning()
        {
            var two = new[] { true, true, false };
            Assert.IsFalse(RulersDay.RoundOpen(2, 11, 18f, 11, two), "on Day 2 the semi-final waits for nineteen bells");
            Assert.IsTrue(RulersDay.RoundOpen(2, 12, 9f, 11, two), "slept through it: open from the next morning");
            Assert.IsFalse(RulersDay.FinalOpen(12, 14f, 12));
            Assert.IsTrue(RulersDay.FinalOpen(12, 15f, 12));
            Assert.IsTrue(RulersDay.FinalOpen(13, 9f, 12));
            Assert.IsFalse(RulersDay.FinalOpen(13, 9f, -1));
        }

        [Test]
        public void Prizes_LoseTheCutAndTheTax()
        {
            Assert.AreEqual(98, RulersDay.Net(150, out int cut, out int tax));
            Assert.AreEqual(37, cut); Assert.AreEqual(15, tax);
            Assert.AreEqual(325, RulersDay.Net(500, out _, out _));
        }

        [Test]
        public void Prize_FollowsTheBuild()
        {
            Assert.AreEqual(RulersDay.MagePrize, RulersDay.PrizeFor(Items.GearRole.Mage));
            Assert.AreEqual(RulersDay.RoguePrize, RulersDay.PrizeFor(Items.GearRole.Rogue));
            Assert.AreEqual(RulersDay.WarriorPrize, RulersDay.PrizeFor(Items.GearRole.Warrior));
            Assert.AreEqual(RulersDay.WarriorPrize, RulersDay.PrizeFor(Items.GearRole.Any));
        }
    }
}
