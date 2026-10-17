using System.Collections.Generic;
using Ashvale.Dungeon;
using Ashvale.Items;
using Ashvale.Save;
using NUnit.Framework;
using UnityEngine;

namespace Ashvale.Tests
{
    public class LightMapTests
    {
        [Test]
        public void Inventory_Grow_IsCappedAndKeepsItems()
        {
            var def = ScriptableObject.CreateInstance<ItemDefinition>(); def.id = "x"; def.maxStack = 5;
            var inv = new Inventory(30);
            inv.Add(new ItemInstance(def, 3));
            Assert.AreEqual(8, inv.Grow(8));
            Assert.AreEqual(38, inv.Capacity);
            Assert.AreEqual(3, inv.CountOf(def));
            Assert.AreEqual(Inventory.MaxCapacity - 38, inv.Grow(100));
            Assert.AreEqual(0, inv.Grow(8));
            Object.DestroyImmediate(def);
        }

        [Test]
        public void FloorDiff_LanternsAndExplored_RoundTrip()
        {
            var s = new DungeonState(123, new[] { 2, 4 });
            var f = s.Floor(3);
            f.lanterns.Add(new KeyValuePair<string, Vector3>("item_lantern", new Vector3(10.5f, 0.1f, 20.25f)));
            f.explored.Add(5); f.explored.Add(700); f.explored.Add(3599);
            var data = GameStateMapper.CaptureDungeon(s);
            var json = SaveSystem.ToJson(new SaveData { dungeon = data });
            var back = GameStateMapper.RestoreDungeon(SaveSystem.FromJson(json).dungeon);
            var g = back.Floor(3);
            Assert.AreEqual(1, g.lanterns.Count);
            Assert.AreEqual("item_lantern", g.lanterns[0].Key);
            Assert.AreEqual(20.25f, g.lanterns[0].Value.z, 0.001f);
            CollectionAssert.AreEquivalent(new[] { 5, 700, 3599 }, g.explored);
        }
    }
}
