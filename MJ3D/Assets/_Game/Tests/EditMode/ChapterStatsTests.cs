using Ashvale.Save;
using NUnit.Framework;

namespace Ashvale.Tests
{
    /// <summary>
    /// Each chapter's own numbers (<see cref="GameStatistics"/>, 2026-10-31): a chapter counts only what happened in it,
    /// its card fixes them once, the next chapter closes one left open, and they survive a save and a load.
    /// </summary>
    public class ChapterStatsTests
    {
        [Test]
        public void AChapter_CountsOnlyItsOwnTime_AndKills()
        {
            var st = new GameStatistics { PlaySeconds = 600f, EnemiesKilled = 40, Deaths = 2 };
            st.StartChapter(4, 10);
            st.PlaySeconds += 3600f; st.EnemiesKilled += 25; st.Deaths += 1;
            Assert.AreEqual(3600f, st.ChapterSeconds(4), 0.01f, "running while it lasts");
            st.EndChapter(4, 13, 6, 8);
            st.PlaySeconds += 999f; st.EnemiesKilled += 99;
            var c = st.Chapter(4);
            Assert.AreEqual(3600f, st.ChapterSeconds(4), 0.01f, "fixed once its card showed");
            Assert.AreEqual(25, c.kills); Assert.AreEqual(1, c.deaths); Assert.AreEqual(4, c.days); Assert.AreEqual(6, c.quests); Assert.AreEqual(8, c.questsTotal);
            Assert.IsFalse(c.partial);
        }

        [Test]
        public void TheNextChapter_ClosesOneLeftOpen_AndStartsOnce()
        {
            var st = new GameStatistics();
            st.StartChapter(0, 1);
            st.PlaySeconds = 300f;
            st.StartChapter(1, 2);
            Assert.IsTrue(st.Chapter(0).ended);
            Assert.AreEqual(300f, st.ChapterSeconds(0), 0.01f);
            st.PlaySeconds = 900f;
            st.StartChapter(1, 5, true);   // a load later: already begun, nothing changes
            Assert.IsFalse(st.Chapter(1).partial);
            Assert.AreEqual(600f, st.ChapterSeconds(1), 0.01f);
        }

        [Test]
        public void ChapterNumbers_SurviveASaveAndALoad()
        {
            var st = new GameStatistics { PlaySeconds = 100f };
            st.StartChapter(5, 3, true);
            st.PlaySeconds = 400f;
            var json = UnityEngine.JsonUtility.ToJson(st.ToData());
            var back = new GameStatistics();
            back.FromData(UnityEngine.JsonUtility.FromJson<StatisticsData>(json));
            Assert.IsTrue(back.Chapter(5).started);
            Assert.IsTrue(back.Chapter(5).partial);
            Assert.AreEqual(300f, back.ChapterSeconds(5), 0.01f);
            // an older save without chapters loads clean
            var old = new GameStatistics();
            old.FromData(new StatisticsData { playSeconds = 50f });
            Assert.IsFalse(old.Chapter(3).started);
        }
    }
}
