using System.Collections.Generic;
using System.IO;
using System.Linq;
using Ashvale.Items;
using Ashvale.Save;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Ashvale.Tests
{
    /// <summary>
    /// Real saves from every chapter so far (SaveFixtures/, copies of the developer's own saves) must keep loading:
    /// they parse, and every item, quest and skill id they hold still exists. A renamed or deleted id fails here
    /// before it breaks a player's save. Add a fixture when a chapter ships; never edit the old ones.
    /// </summary>
    public class OldSaveTests
    {
        static string Folder => Path.Combine(Application.dataPath, "_Game", "Tests", "EditMode", "SaveFixtures");

        static IEnumerable<string> Fixtures() => Directory.GetFiles(Path.Combine(Application.dataPath, "_Game", "Tests", "EditMode", "SaveFixtures"), "*.json").Select(Path.GetFileName);

        [Test]
        public void ThereAreFixtures_FromSeveralChapters()
        {
            var names = Fixtures().ToList();
            Assert.GreaterOrEqual(names.Count, 5, "save fixtures missing from " + Folder);
            foreach (var ch in new[] { "ch1", "ch2", "ch3", "ch4" }) Assert.IsTrue(names.Any(n => n.StartsWith(ch)), "no " + ch + " save fixture");
        }

        [TestCaseSource(nameof(Fixtures))]
        public void OldSave_Parses_AndEveryIdStillExists(string file)
        {
            var data = SaveSystem.FromJson(File.ReadAllText(Path.Combine(Folder, file)));
            Assert.IsNotNull(data, file + " no longer parses");
            Assert.IsFalse(string.IsNullOrEmpty(data.scene), file + ": no scene");
            Assert.IsTrue(data.hero.level >= 1, file + ": no hero");

            var db = AssetDatabase.LoadAssetAtPath<GameDatabase>("Assets/_Game/Data/GameDatabase.asset");
            var missing = new SortedSet<string>();
            void Item(ItemData it) { if (it != null && !string.IsNullOrEmpty(it.id) && db.FindItem(it.id) == null) missing.Add("item " + it.id); }
            foreach (var s in data.inventory.bag) Item(s.item);
            foreach (var s in data.inventory.worn) Item(s.item);
            foreach (var s in data.inventory.bags) Item(s.item);
            if (data.inventory.quick != null) foreach (var id in data.inventory.quick) if (!string.IsNullOrEmpty(id) && db.FindItem(id) == null) missing.Add("quick slot " + id);
            foreach (var it in data.storage) Item(it);
            foreach (var it in data.buddyItems) Item(it);
            foreach (var it in data.deckChestA.Concat(data.deckChestB)) Item(it);
            foreach (var p in data.piles) foreach (var it in p.items) Item(it);
            foreach (var shop in data.shops) foreach (var it in shop.items) Item(it);
            foreach (var q in data.questIds) if (!string.IsNullOrEmpty(q) && db.FindQuest(q) == null) missing.Add("quest " + q);
            foreach (var sk in data.hero.skillSlots.Concat(data.hero.learnedSkills)) if (!string.IsNullOrEmpty(sk) && db.FindSkill(sk) == null) missing.Add("skill " + sk);
            Assert.IsEmpty(missing, file + " holds ids the game no longer has:\n" + string.Join("\n", missing));
        }
    }
}
