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
    }
}
