using Ashvale.Dungeon;
using NUnit.Framework;

namespace Ashvale.Tests
{
    /// <summary>Quest materials and quest monsters must never run out: nodes grow back, half of the missing creatures return every day.</summary>
    public class RegrowTests
    {
        [Test]
        public void GatheredNodes_GrowBack_AfterTwoDays()
        {
            var s = new DungeonState(42, 4);
            s.MarkGathered(1, 3, 5);
            s.Regrow(1, 6, true);
            Assert.IsTrue(s.Floor(1).gatheredNodes.Contains(3), "one day later it is still gone");
            s.Regrow(1, 7, true);
            Assert.IsFalse(s.Floor(1).gatheredNodes.Contains(3), "two days later it is back");
        }

        [Test]
        public void OldSaveNodes_WithoutDay_GrowBackOnNextVisit()
        {
            var s = new DungeonState(42, 4);
            s.Floor(2).gatheredNodes.Add(1);
            s.Regrow(2, 1, true);
            Assert.AreEqual(0, s.Floor(2).gatheredNodes.Count);
        }

        [Test]
        public void EachDay_HalfOfTheMissingCreaturesReturn_ButNotTheQueen()
        {
            var s = new DungeonState(42, 4);
            s.Regrow(1, 10, true); s.OnEnter(1, 16);
            for (int i = 0; i < 16; i++) s.MarkKilled(1, i, 10);
            Assert.IsTrue(s.Floor(1).cleared);
            s.Regrow(1, 11, true);
            Assert.IsFalse(s.Floor(1).cleared);
            Assert.AreEqual(8, s.Floor(1).killed.Count, "day 1: 50 % back");
            s.Regrow(1, 12, true);
            Assert.AreEqual(4, s.Floor(1).killed.Count, "day 2: 75 %");
            s.Regrow(1, 14, true);
            Assert.AreEqual(1, s.Floor(1).killed.Count, "two more days: 4 → 2 → 1");
            s.Regrow(1, 15, true);
            Assert.AreEqual(0, s.Floor(1).killed.Count);

            s.OnEnter(5, 1); s.MarkKilled(5, 0, 10);
            s.Regrow(5, 30, false);
            Assert.IsTrue(s.Floor(5).cleared, "the Queen stays dead");
        }

        [Test]
        public void OldSave_ClearedFloor_GetsOneTopUp()
        {
            var s = new DungeonState(42, 4);
            s.OnEnter(2, 6);
            for (int i = 0; i < 6; i++) s.MarkKilled(2, i);   // no day known
            s.Regrow(2, 20, true);
            Assert.AreEqual(3, s.Floor(2).killed.Count);
        }
    }
}
