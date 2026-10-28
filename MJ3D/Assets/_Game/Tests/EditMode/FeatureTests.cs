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

        /// <summary>The Hollow's extras (plates, vaults, vault keys a floor down) never change what an older save's floor
        /// already had, every vault's key lies on the floor below it and every vault key has its vault.</summary>
        [Test]
        public void HollowExtras_LeaveTheFloorAsItWas_AndEveryVaultHasItsKeyBelow()
        {
            int vaults = 0, plates = 0, floors = 0;
            for (int seed = 1; seed <= 80; seed++)
            {
                int ms = seed * 7919;
                var safe = CaveGenerator.SafeZoneFloors(ms, cfg.safeZoneCount);
                var withX = new FloorLayout[5];
                for (int f = 1; f <= 4; f++)
                {
                    cfg.hollowExtras = false;
                    var plain = CaveGenerator.Generate(cfg, ms, f, safe.Contains(f));
                    cfg.hollowExtras = true;
                    var x = CaveGenerator.Generate(cfg, ms, f, safe.Contains(f));
                    withX[f] = x; floors++;
                    // the same floor: same cave, and everything it had keeps its id and place
                    // the cave is the same, plus at most a vault dug into the rock behind its door
                    var vaultShut = new System.Collections.Generic.List<Vector2Int>();
                    foreach (var d in x.doors) if (!d.progress) vaultShut.AddRange(FloorFeatures.DoorCells(x, d.cell, d.along));
                    var outside = FloorFeatures.BfsBlocked(x, x.stairsUp, vaultShut);
                    var inside = FloorFeatures.BfsBlocked(plain, plain.stairsUp, new System.Collections.Generic.List<Vector2Int>());
                    for (int ci = 0; ci < plain.open.Length; ci++)
                    {
                        if (plain.open[ci]) Assert.IsTrue(x.open[ci], "seed " + seed + " floor " + f + ": a cell was filled in");
                        else if (x.open[ci]) Assert.Less(outside[ci], 0, "seed " + seed + " floor " + f + ": a dug cell is reachable past the vault door");
                    }
                    Assert.AreEqual(plain.stairsUp, x.stairsUp); Assert.AreEqual(plain.stairsDown, x.stairsDown);
                    Assert.AreEqual(plain.enemies.Count, x.enemies.Count);
                    for (int i = 0; i < plain.enemies.Count; i++) Assert.AreEqual(plain.enemies[i].cell, x.enemies[i].cell);
                    Assert.AreEqual(plain.traps.Count, x.traps.Count);
                    Assert.AreEqual(plain.nodes.Count, x.nodes.Count);
                    foreach (var d in plain.doors) Assert.IsTrue(x.doors.Exists(e => e.id == d.id && e.cell == d.cell && e.keyId == d.keyId), "a door moved");
                    foreach (var k in plain.keys) Assert.IsTrue(x.keys.Exists(e => e.id == k.id && e.cell == k.cell && e.keyId == k.keyId), "a key moved");
                    foreach (var s in plain.secrets) Assert.IsTrue(x.secrets.Exists(e => e.id == s.id && e.wallCell == s.wallCell && e.chestCell == s.chestCell), "a secret moved");
                    foreach (var c in plain.chests)
                        if (!x.chests.Exists(e => e.id == c.id && e.cell == c.cell))
                            Assert.IsTrue(x.doors.Exists(d => d.keyId.StartsWith("vault:")), "a chest went missing without a vault taking its chamber");
                    Assert.IsTrue(FloorFeatures.ValidateKeys(x, out var err), err);
                    // the way down stays open with every vault and secret shut
                    var shut = new System.Collections.Generic.List<Vector2Int>();
                    foreach (var d in x.doors) if (!d.progress) shut.AddRange(FloorFeatures.DoorCells(x, d.cell, d.along));
                    foreach (var s in x.secrets) shut.AddRange(FloorFeatures.DoorCells(x, s.wallCell, s.along));
                    var reach = FloorFeatures.BfsBlocked(x, x.stairsUp, shut);
                    foreach (var dd in x.doors) if (dd.progress) shut.AddRange(FloorFeatures.DoorCells(x, dd.cell, dd.along));
                    foreach (var s in x.secrets) if (s.plate) { plates++; Assert.GreaterOrEqual(reach[s.plateCell.y * x.width + s.plateCell.x], 0, "a plate shut away"); }
                    foreach (var k in x.keys) if (!k.progress) Assert.GreaterOrEqual(reach[k.cell.y * x.width + k.cell.x], 0, "a vault key shut away");
                    if (FloorFeatures.HasVault(x)) vaults++;
                }
                for (int f = 1; f <= 4; f++)
                {
                    bool vault = FloorFeatures.HasVault(withX[f]);
                    bool keyBelow = f < 4 && withX[f + 1].keys.Exists(k => k.keyId == FloorFeatures.VaultKeyId(f));
                    Assert.AreEqual(vault, keyBelow, "seed " + seed + " floor " + f + ": vault " + vault + " but key below " + keyBelow);
                    Assert.IsFalse(withX[f].keys.Exists(k => k.keyId == FloorFeatures.VaultKeyId(f)), "a vault's key on its own floor");
                }
            }
            Assert.Greater(vaults, floors / 5, "too few vaults: " + vaults);
            Assert.Greater(plates, floors / 20, "too few plates: " + plates);
            Debug.Log("[FeatureTests] extras over " + floors + " floors: " + vaults + " vaults, " + plates + " plates");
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
