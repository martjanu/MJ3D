using Ashvale.Save;
using NUnit.Framework;

namespace Ashvale.Tests
{
    /// <summary>The five things hidden when the hero is taken (Chapter V's end) survive a save, and older saves load.</summary>
    public class PitCacheTests
    {
        [Test]
        public void TheHiddenThings_SurviveASave()
        {
            var data = new SaveData();
            data.pitCache.Add(new ItemData { id = "item_iron_mace", count = 1 });
            data.pitCache.Add(new ItemData { id = "item_minor_health_potion", count = 3 });
            var back = SaveSystem.FromJson(SaveSystem.ToJson(data));
            Assert.AreEqual(2, back.pitCache.Count);
            Assert.AreEqual("item_iron_mace", back.pitCache[0].id);
            Assert.AreEqual(3, back.pitCache[1].count);
        }

        [Test]
        public void AnOlderSave_HasAnEmptyCache()
        {
            var old = SaveSystem.FromJson("{\"version\":1,\"heroName\":\"Kael\",\"scene\":\"Pit\"}");
            Assert.IsNotNull(old);
            Assert.IsTrue(old.pitCache == null || old.pitCache.Count == 0);
        }
    }
}
