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
            Assert.AreEqual(1f, Ashvale.Dungeon.Trap.MineWarning);
            // 2026-11-19: dark without a light halves the pace; snow greys the sky; the tower's books want the mine's crystals and ghost leavings, not the blue
            Assert.AreEqual(0.5f, DarkSlow.For(true)); Assert.AreEqual(1f, DarkSlow.For(false));
            // the golem's moods (2026-11-19): whole, cracked from 60 %, breaking from 25 %; the boss bar green -> red
            Assert.AreEqual(0, GolemSkills.MoodFor(0.9f)); Assert.AreEqual(1, GolemSkills.MoodFor(0.6f)); Assert.AreEqual(2, GolemSkills.MoodFor(0.2f));
            Assert.Greater(Ashvale.UI.BossBar.ColourFor(1f).g, Ashvale.UI.BossBar.ColourFor(1f).r);
            Assert.Greater(Ashvale.UI.BossBar.ColourFor(0.05f).r, Ashvale.UI.BossBar.ColourFor(0.05f).g);
            Assert.IsTrue(MineFeatures.GasClearance >= 1);
            Assert.AreEqual(-10f, Ashvale.Survival.MountainWeather.CavesCelsius, "the caves are -10 C (2026-11-24)");
            // wool is gone (2026-11-24): an old save's wool cap and cloak load as the fur ones; everything else as itself
            Assert.AreEqual("item_fur_hat", Ashvale.Save.GameStateMapper.CurrentId("item_wool_cap")); Assert.AreEqual("item_fur_cloak", Ashvale.Save.GameStateMapper.CurrentId("item_wool_cloak")); Assert.AreEqual("item_fur_hat", Ashvale.Save.GameStateMapper.CurrentId("item_fur_hat"));
            Assert.AreEqual(1f, Ashvale.Mountain.MountainClimate.OvercastFor(Ashvale.Survival.Snowfall.Blizzard));
            Assert.AreEqual(0f, Ashvale.Mountain.MountainClimate.OvercastFor(Ashvale.Survival.Snowfall.Clear));
            foreach (var r in EmberfallCrafts.For(EmberfallCrafts.Mage))
                if (r.key.StartsWith("book_")) foreach (var n in r.needs) Assert.AreNotEqual(EmberfallCrafts.BlueCrystal, n.item, r.key);
            Assert.AreEqual(5f, Ashvale.Dungeon.Trap.MineWarning + Ashvale.Dungeon.Trap.MineLinger);
            Assert.IsFalse(MineFeatures.IsEarlyCrystal(3, own), "only level 2");
            Assert.AreEqual(0.25f, OreVein.CrystalGasChance, 0.001f);
            Assert.AreEqual(600f, OreVein.CrystalGasSeconds, 0.001f);
        }
    }
}
