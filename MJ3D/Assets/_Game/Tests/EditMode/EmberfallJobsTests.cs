using Ashvale.Mountain;
using NUnit.Framework;

namespace Ashvale.Tests
{
    /// <summary>Emberfall's chain of jobs (<see cref="EmberfallJobs"/>): eight, each with a giver, a thing and a good pay,
    /// and the pay rising along the chain.</summary>
    public class EmberfallJobsTests
    {
        [Test]
        public void TheChain_HasEightJobs_EachAskingAndPaying()
        {
            Assert.AreEqual(8, EmberfallJobs.Chain.Length);
            int xp = 0;
            for (int i = 0; i < EmberfallJobs.Chain.Length; i++)
            {
                var j = EmberfallJobs.Chain[i];
                Assert.IsFalse(string.IsNullOrEmpty(j.giver)); Assert.IsFalse(string.IsNullOrEmpty(j.item));
                Assert.Greater(j.count, 0); Assert.GreaterOrEqual(j.gold, 80, "they pay well");
                Assert.GreaterOrEqual(j.xp, xp, "harder further on"); xp = j.xp;
                Assert.AreEqual("q_ch8_job_" + (i + 1), EmberfallJobs.QuestId(i));
            }
            Assert.IsFalse(EmberfallJobs.AllDone(null));
        }

        [Test]
        public void Level2sCrystalsByTheWayIn_AreTheTwoAfterItsOwnVeins()
        {
            int own = 0; foreach (var (_, count) in MineFeatures.VeinsFor(2)) own += count;
            Assert.IsFalse(MineFeatures.IsEarlyCrystal(2, own - 1));
            Assert.IsTrue(MineFeatures.IsEarlyCrystal(2, own));
            Assert.IsTrue(MineFeatures.IsEarlyCrystal(2, own + 1));
            // the deeper, the more bad air (2026-11-18): none on the first level, then 3 more a level
            Assert.AreEqual(0, MineFeatures.GasPocketsFor(1));
            Assert.AreEqual(3, MineFeatures.GasPocketsFor(2));
            Assert.AreEqual(9, MineFeatures.GasPocketsFor(4));
            Assert.AreEqual(2f, Ashvale.Dungeon.Trap.MineWarning);
            Assert.AreEqual(5f, Ashvale.Dungeon.Trap.MineWarning + Ashvale.Dungeon.Trap.MineLinger);
            Assert.IsFalse(MineFeatures.IsEarlyCrystal(3, own), "only level 2");
            Assert.AreEqual(0.25f, OreVein.CrystalGasChance, 0.001f);
            Assert.AreEqual(600f, OreVein.CrystalGasSeconds, 0.001f);
        }
    }
}
