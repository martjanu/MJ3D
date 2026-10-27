using System.Collections.Generic;
using System.IO;
using Ashvale.Dungeon;
using Ashvale.Items;
using Ashvale.Save;
using Ashvale.Stats;
using NUnit.Framework;
using UnityEngine;

namespace Ashvale.Tests
{
    public class SaveSystemTests
    {
        string dir, path;

        [SetUp]
        public void SetUp()
        {
            dir = Path.Combine(Path.GetTempPath(), "ashvale_tests_" + System.Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(dir);
            path = Path.Combine(dir, "save.json");
        }

        [TearDown]
        public void TearDown() { try { Directory.Delete(dir, true); } catch { } }

        [Test]
        public void LegacyFolder_SaveIsCopied_NeverMoved_AndNeverOverwrites()
        {
            string old = Path.Combine(dir, "DefaultCompany", "MJ3D"), now = Path.Combine(dir, "MJStudio", "Ashvale");
            Directory.CreateDirectory(old);
            File.WriteAllText(Path.Combine(old, SaveSystem.FileName), "old");
            File.WriteAllText(Path.Combine(old, SaveSystem.FileName + ".bak"), "older");
            Assert.IsTrue(SaveSystem.CopyLegacySave(old, now));
            Assert.AreEqual("old", File.ReadAllText(Path.Combine(now, SaveSystem.FileName)));
            Assert.AreEqual("older", File.ReadAllText(Path.Combine(now, SaveSystem.FileName + ".bak")));
            Assert.IsTrue(File.Exists(Path.Combine(old, SaveSystem.FileName)), "the old save stays where it was");
            File.WriteAllText(Path.Combine(now, SaveSystem.FileName), "new");
            File.WriteAllText(Path.Combine(old, SaveSystem.FileName), "changed");
            Assert.IsFalse(SaveSystem.CopyLegacySave(old, now), "a save in the new folder is never replaced");
            Assert.AreEqual("new", File.ReadAllText(Path.Combine(now, SaveSystem.FileName)));
            Assert.IsFalse(SaveSystem.CopyLegacySave(now, now));
            Assert.IsFalse(SaveSystem.CopyLegacySave(Path.Combine(dir, "nothing"), Path.Combine(dir, "empty")));
        }

        [Test]
        public void Slots_SlotOneIsTheOriginalFile_OthersAreNumbered()
        {
            Assert.AreEqual(SaveSystem.FileName, SaveSystem.SlotFileName(1), "older saves must load as slot 1");
            Assert.AreEqual("ashvale_save_2.json", SaveSystem.SlotFileName(2));
            Assert.AreEqual("ashvale_save_4.json", SaveSystem.SlotFileName(SaveSystem.SlotCount));
            var names = new HashSet<string>();
            for (int s = 1; s <= SaveSystem.SlotCount; s++) Assert.IsTrue(names.Add(SaveSystem.SlotFileName(s)), "every slot has its own file");
        }

        [Test]
        public void DeleteSlot_RemovesSaveBackupAndTemp_AndReportsNothingToDelete()
        {
            Assert.IsTrue(SaveSystem.Write(Sample(), path));
            Assert.IsTrue(SaveSystem.Write(Sample(), path));   // now there is a .bak too
            File.WriteAllText(path + ".tmp", "half-written");
            Assert.IsNotNull(SaveSystem.SavedAtPath(path));
            Assert.IsTrue(SaveSystem.DeletePath(path));
            Assert.IsFalse(File.Exists(path) || File.Exists(path + ".bak") || File.Exists(path + ".tmp"));
            Assert.IsFalse(SaveSystem.Exists(path));
            Assert.IsNull(SaveSystem.SavedAtPath(path));
            Assert.IsFalse(SaveSystem.DeletePath(path));
        }

        static SaveData Sample()
        {
            var d = new SaveData { scene = "Town", posX = 1.5f, posZ = -3f, yaw = 90f, clockMinutes = 1234.5, floor = 0 };
            d.hero.level = 4; d.hero.xp = 17; d.hero.attributes = new[] { 5f, 6f, 9f, 5f, 5f, 5f };
            d.hero.killIds.Add("enemy_rat"); d.hero.killCounts.Add(12);
            d.hero.skillSlots.AddRange(new[] { "skill_fireball_1", "", "skill_blink_1", "" });
            d.inventory.gold = 77;
            d.inventory.bag.Add(new SlotItemData { slot = 3, item = new ItemData { id = "item_bread", count = 2 } });
            d.inventory.worn.Add(new SlotItemData { slot = 0, item = new ItemData { id = "item_sword", durability = 12.5f, rarity = 2,
                affixes = new List<StatBonus> { new StatBonus(Stat.Strength, 2f), new StatBonus(Stat.SpellPower, 0f, 0.1f) } } });
            d.survival.satiety = 0.4f; d.survival.fatigue = 0.6f;
            d.statistics.deaths = 2;
            return d;
        }

        [Test]
        public void WriteThenRead_RoundTripsEverything()
        {
            Assert.IsTrue(SaveSystem.Write(Sample(), path));
            var r = SaveSystem.Read(path);
            Assert.NotNull(r);
            Assert.AreEqual(SaveData.CurrentVersion, r.version);
            Assert.AreEqual("Town", r.scene);
            Assert.AreEqual(1234.5, r.clockMinutes, 0.0001);
            Assert.AreEqual(4, r.hero.level);
            Assert.AreEqual(9f, r.hero.attributes[2]);
            Assert.AreEqual(12, r.hero.killCounts[0]);
            Assert.AreEqual("skill_blink_1", r.hero.skillSlots[2]);
            Assert.AreEqual(77, r.inventory.gold);
            Assert.AreEqual(3, r.inventory.bag[0].slot);
            var sword = r.inventory.worn[0].item;
            Assert.AreEqual(12.5f, sword.durability);
            Assert.AreEqual(2, sword.affixes.Count);
            Assert.AreEqual(Stat.SpellPower, sword.affixes[1].stat);
            Assert.AreEqual(0.1f, sword.affixes[1].percent, 0.0001f);
            Assert.AreEqual(0.4f, r.survival.satiety, 0.0001f);
            Assert.AreEqual(2, r.statistics.deaths);
            Assert.IsFalse(string.IsNullOrEmpty(r.savedAtUtc));
        }

        [Test]
        public void SecondWrite_KeepsPreviousAsBackup()
        {
            var a = Sample(); a.inventory.gold = 1;
            var b = Sample(); b.inventory.gold = 2;
            SaveSystem.Write(a, path);
            SaveSystem.Write(b, path);
            Assert.AreEqual(2, SaveSystem.Read(path).inventory.gold);
            Assert.IsTrue(File.Exists(path + ".bak"));
            Assert.IsFalse(File.Exists(path + ".tmp"));
        }

        [Test]
        public void BrokenMainFile_FallsBackToBackup()
        {
            var a = Sample(); a.inventory.gold = 5;
            SaveSystem.Write(a, path);
            SaveSystem.Write(Sample(), path);   // a is now the .bak
            File.WriteAllText(path, "{ this is not json");
            var r = SaveSystem.Read(path);
            Assert.NotNull(r);
            Assert.AreEqual(5, r.inventory.gold);
        }

        [Test]
        public void NoSave_ReadsNull()
        {
            Assert.IsFalse(SaveSystem.Exists(path));
            Assert.IsNull(SaveSystem.Read(path));
        }

        [Test]
        public void NestedEntrySnapshot_SurvivesAsJsonString()
        {
            var inside = Sample(); inside.scene = "Dungeon"; inside.floor = 3;
            inside.dungeonEntryJson = SaveSystem.ToJson(Sample());
            SaveSystem.Write(inside, path);
            var r = SaveSystem.Read(path);
            var entry = SaveSystem.FromJson(r.dungeonEntryJson);
            Assert.AreEqual(3, r.floor);
            Assert.AreEqual("Town", entry.scene);
            Assert.AreEqual(77, entry.inventory.gold);
        }
    }

    public class GameStateMapperTests
    {
        [Test]
        public void DungeonState_RoundTrip()
        {
            var s = new DungeonState(12345, 2);
            s.OnEnter(1, 10, 0.3f);
            s.MarkKilled(1, 3); s.MarkKilled(1, 7);
            s.Floor(1).lootedChests.Add(2);
            s.OnEnter(2, 5, 0.3f);
            for (int i = 0; i < 5; i++) s.MarkKilled(2, i);

            var copy = GameStateMapper.RestoreDungeon(GameStateMapper.CaptureDungeon(s));
            Assert.AreEqual(12345, copy.MasterSeed);
            CollectionAssert.AreEquivalent(s.SafeZoneFloors, copy.SafeZoneFloors);
            CollectionAssert.AreEquivalent(new[] { 3, 7 }, copy.Floor(1).killed);
            CollectionAssert.AreEquivalent(new[] { 2 }, copy.Floor(1).lootedChests);
            Assert.AreEqual(1, copy.Floor(1).visits);
            Assert.IsTrue(copy.Floor(2).cleared);
            Assert.AreEqual(100f, copy.ClearedPercent(2));
        }

        [Test]
        public void NoDungeonYet_RestoresNull_FreshKeepsSeedOnly()
        {
            Assert.IsNull(GameStateMapper.RestoreDungeon(GameStateMapper.CaptureDungeon(null)));
            var s = new DungeonState(99, 2);
            s.OnEnter(1, 4, 0.3f); s.MarkKilled(1, 0);
            var fresh = s.Fresh();
            Assert.AreEqual(99, fresh.MasterSeed);
            CollectionAssert.AreEquivalent(s.SafeZoneFloors, fresh.SafeZoneFloors);
            Assert.AreEqual(0, fresh.Floor(1).killed.Count);
            Assert.AreEqual(0, fresh.Floor(1).visits);
        }

        [Test]
        public void ItemInstance_RoundTrip()
        {
            var def = ScriptableObject.CreateInstance<ItemDefinition>();
            def.id = "item_test_sword"; def.canRollRarity = true; def.maxDurability = 50f; def.slot = EquipSlot.Weapon;
            var db = ScriptableObject.CreateInstance<GameDatabase>();
            db.items = new[] { def };
            try
            {
                var it = new ItemInstance(def, 1, Rarity.Rare, new List<StatBonus> { new StatBonus(Stat.Dexterity, 3f) }, 20f);
                var back = GameStateMapper.FromData(GameStateMapper.ToData(it), db);
                Assert.AreEqual(def, back.Definition);
                Assert.AreEqual(Rarity.Rare, back.Rarity);
                Assert.AreEqual(20f, back.Durability);
                Assert.AreEqual(3f, back.Affixes[0].flat);
                UnityEngine.TestTools.LogAssert.Expect(LogType.Warning, new System.Text.RegularExpressions.Regex("Unknown item id"));
                Assert.IsNull(GameStateMapper.FromData(new ItemData { id = "missing" }, db));
            }
            finally
            {
                Object.DestroyImmediate(def);
                Object.DestroyImmediate(db);
            }
        }
    }
}
