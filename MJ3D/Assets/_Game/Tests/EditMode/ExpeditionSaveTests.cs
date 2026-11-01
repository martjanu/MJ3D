using Ashvale.Dungeon;
using Ashvale.Save;
using NUnit.Framework;

namespace Ashvale.Tests
{
    /// <summary>An expedition dungeon (the catacombs) keeps what you did down there through a save and a load
    /// (2026-11-01: it came back as new, the hero shut behind a locked gate).</summary>
    public class ExpeditionSaveTests
    {
        [Test]
        public void TheCatacombs_KeepTheirDeadAndOpenGates_ThroughSaveAndLoad()
        {
            var s = new DungeonState(1234, 2);
            s.MarkKilled(1, 7); s.MarkKilled(2, 3);
            s.Floor(1).openedDoors.Add(5); s.Floor(1).takenKeys.Add(2); s.Floor(2).lootedChests.Add(1);
            var data = new SaveData();
            data.expeditionIds.Add("catacombs"); data.expeditions.Add(GameStateMapper.CaptureDungeon(s));

            var back = SaveSystem.FromJson(SaveSystem.ToJson(data));
            Assert.AreEqual(1, back.expeditionIds.Count);
            Assert.AreEqual("catacombs", back.expeditionIds[0]);
            var r = GameStateMapper.RestoreDungeon(back.expeditions[0]);
            Assert.IsNotNull(r);
            Assert.AreEqual(1234, r.MasterSeed);
            Assert.IsTrue(r.Floor(1).killed.Contains(7));
            Assert.IsTrue(r.Floor(2).killed.Contains(3));
            Assert.IsTrue(r.Floor(1).openedDoors.Contains(5));
            Assert.IsTrue(r.Floor(1).takenKeys.Contains(2));
            Assert.IsTrue(r.Floor(2).lootedChests.Contains(1));
        }

        [Test]
        public void AnOlderSave_HasNoExpeditions_AndStillLoads()
        {
            var old = SaveSystem.FromJson("{\"version\":1,\"heroName\":\"Kael\",\"scene\":\"Catacombs\"}");
            Assert.IsNotNull(old);
            Assert.IsTrue(old.expeditionIds == null || old.expeditionIds.Count == 0);
        }
    }
}
