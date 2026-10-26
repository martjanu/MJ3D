using Ashvale.AI;
using Ashvale.Dungeon;
using NUnit.Framework;
using UnityEngine;

namespace Ashvale.Tests
{
    public class FloorFeatureTests
    {
        DungeonConfig cfg;
        EnemyDefinition rat;

        [SetUp]
        public void Setup()
        {
            cfg = ScriptableObject.CreateInstance<DungeonConfig>();
            rat = ScriptableObject.CreateInstance<EnemyDefinition>(); rat.id = "rat";
            cfg.packs = new[] { new PackTemplate { name = "rats", minFloor = 1, maxFloor = 4, weight = 3, members = new[] { new PackMember { enemy = rat, min = 3, max = 5 } } } };
            cfg.floors = new[] { new FloorSettings { packsMin = 5, packsMax = 6, chestsMin = 2, chestsMax = 3 } };
        }

        [TearDown] public void TearDown() { Object.DestroyImmediate(cfg); Object.DestroyImmediate(rat); }

        [Test]
        public void SeedSweep_KeysAlwaysBeforeDoors_FeaturesPlaced()
        {
            int doors = 0, secrets = 0, traps = 0, nodes = 0, floors = 0;
            for (int seed = 1; seed <= 120; seed++)
                for (int floor = 1; floor <= 4; floor++)
                {
                    var L = CaveGenerator.Generate(cfg, seed * 7919, floor, floor == 2);
                    Assert.IsTrue(FloorFeatures.ValidateKeys(L, out var err), "seed " + seed + " floor " + floor + ": " + err);
                    foreach (var k in L.keys)
                    {
                        Assert.AreEqual(floor, k.doorFloor, "key must open a door on its own floor");
                        Assert.IsTrue(L.doors.Exists(dd => dd.keyId == k.keyId), "key without a door on the same floor");
                    }
                    foreach (var dd in L.doors) Assert.IsTrue(L.keys.Exists(k => k.keyId == dd.keyId), "door without a key on the same floor");
                    foreach (var d in L.doors)
                    {
                        // a progress door must actually block the stairs
                        var dist = FloorFeatures.BfsBlocked(L, L.stairsUp, FloorFeatures.DoorCells(L, d.cell, d.along));
                        Assert.Less(dist[L.stairsDown.y * L.width + L.stairsDown.x], 0, "door doesn't block");
                        Assert.IsTrue(L.IsOpen(d.cell));
                    }
                    foreach (var k in L.keys) { Assert.IsTrue(L.IsOpen(k.cell)); Assert.GreaterOrEqual(L.Distance(k.cell), 0); }
                    foreach (var t in L.traps) { Assert.IsTrue(L.IsOpen(t.cell)); Assert.GreaterOrEqual(L.Distance(t.cell), 0); }
                    foreach (var n in L.nodes) { Assert.IsTrue(L.IsOpen(n.cell)); Assert.GreaterOrEqual(L.Distance(n.cell), 0); }
                    foreach (var s in L.secrets)
                    {
                        // sealed secret: its chest is unreachable while the wall stands, reachable without it
                        var sealedDist = FloorFeatures.BfsBlocked(L, L.stairsUp, FloorFeatures.DoorCells(L, s.wallCell, s.along));
                        Assert.Less(sealedDist[s.chestCell.y * L.width + s.chestCell.x], 0, "secret chest reachable while sealed");
                        Assert.GreaterOrEqual(L.Distance(s.chestCell), 0);
                    }
                    doors += L.doors.Count; secrets += L.secrets.Count; traps += L.traps.Count; nodes += L.nodes.Count; floors++;
                }
            // Not every floor gets a door or a secret (depends on the cave), but most should have features.
            Assert.Greater(doors, floors / 3, "too few doors: " + doors + " over " + floors + " floors");
            Assert.Greater(secrets, floors / 6, "too few secrets: " + secrets);
            Assert.Greater(traps, floors, "too few traps");
            Assert.Greater(nodes, floors * 2, "too few nodes");
            Debug.Log("[FeatureTests] " + floors + " floors: " + doors + " doors, " + secrets + " secrets, " + traps + " traps, " + nodes + " nodes");
        }

        [Test]
        public void Features_AreDeterministic()
        {
            var a = CaveGenerator.Generate(cfg, 99, 3, false);
            var b = CaveGenerator.Generate(cfg, 99, 3, false);
            Assert.AreEqual(a.Fingerprint(), b.Fingerprint());
            Assert.AreEqual(a.doors.Count, b.doors.Count);
            Assert.AreEqual(a.secrets.Count, b.secrets.Count);
            for (int i = 0; i < a.keys.Count; i++) Assert.AreEqual(a.keys[i].keyId, b.keys[i].keyId);
        }
    }
}
