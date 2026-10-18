using System.Collections.Generic;
using System.Diagnostics;
using Ashvale.AI;
using Ashvale.Dungeon;
using NUnit.Framework;
using UnityEngine;

namespace Ashvale.Tests
{
    public class DungeonGenerationTests
    {
        DungeonConfig cfg;

        [SetUp]
        public void Setup()
        {
            cfg = ScriptableObject.CreateInstance<DungeonConfig>();
            var rat = ScriptableObject.CreateInstance<EnemyDefinition>(); rat.id = "rat";
            var ghost = ScriptableObject.CreateInstance<EnemyDefinition>(); ghost.id = "ghost";
            cfg.packs = new[]
            {
                new PackTemplate { name = "rats", minFloor = 1, maxFloor = 4, weight = 3, members = new[] { new PackMember { enemy = rat, min = 3, max = 5 } } },
                new PackTemplate { name = "ghosts", minFloor = 3, maxFloor = 4, weight = 2, members = new[] { new PackMember { enemy = ghost, min = 1, max = 2 } } },
            };
            cfg.floors = new[]
            {
                new FloorSettings { packsMin = 5, packsMax = 6, chestsMin = 2, chestsMax = 3 },
                new FloorSettings { packsMin = 6, packsMax = 7, chestsMin = 2, chestsMax = 3 },
                new FloorSettings { packsMin = 7, packsMax = 8, chestsMin = 3, chestsMax = 3 },
                new FloorSettings { packsMin = 8, packsMax = 9, chestsMin = 3, chestsMax = 4 },
            };
        }

        [Test]
        public void SameSeed_SameFloor_DifferentSeed_DifferentFloor()
        {
            var a = CaveGenerator.Generate(cfg, 1234, 2, false).Fingerprint();
            var b = CaveGenerator.Generate(cfg, 1234, 2, false).Fingerprint();
            var c = CaveGenerator.Generate(cfg, 1235, 2, false).Fingerprint();
            var d = CaveGenerator.Generate(cfg, 1234, 3, false).Fingerprint();
            Assert.AreEqual(a, b);
            Assert.AreNotEqual(a, c);
            Assert.AreNotEqual(a, d);
        }

        [Test]
        public void StableHash_IsFixed()
        {
            // Known FNV-1a value: if this changes, every saved dungeon would change.
            Assert.AreEqual(unchecked((int)0x811C9DC5), StableHash.Fnv1a(""));
            Assert.AreEqual(StableHash.Fnv1a("floor:1"), StableHash.Fnv1a("floor:1"));
        }

        [Test]
        public void SafeZones_OnePerFloor_WithShippedConfig()
        {
            Assert.AreEqual(4, cfg.safeZoneCount);
            for (int seed = 1; seed <= 50; seed++)
            {
                var s = CaveGenerator.SafeZoneFloors(seed, cfg.safeZoneCount);
                for (int f = 1; f <= 4; f++) Assert.IsTrue(s.Contains(f), "seed " + seed + " floor " + f);
                for (int f = 1; f <= 4; f++) Assert.IsTrue(CaveGenerator.Generate(cfg, seed, f, true).HasSafeZone, "seed " + seed + " floor " + f);
            }
        }

        [Test]
        public void SafeZones_ExactlyTwo_OnDistinctFloors()
        {
            for (int seed = 1; seed <= 200; seed++)
            {
                var s = CaveGenerator.SafeZoneFloors(seed, 2);
                Assert.AreEqual(2, s.Count, "seed " + seed);
                foreach (var f in s) Assert.IsTrue(f >= 1 && f <= 4);
            }
        }

        [Test]
        public void SweepSeeds_AllFloorsValid()
        {
            var sw = Stopwatch.StartNew();
            int retries = 0, floorsBuilt = 0;
            long worstMs = 0;
            var failures = new List<string>();
            for (int seed = 1; seed <= 150; seed++)
            {
                var safe = CaveGenerator.SafeZoneFloors(seed, cfg.safeZoneCount);   // one per floor in the shipped config
                for (int floor = 1; floor <= 4; floor++)
                {
                    var t = Stopwatch.StartNew();
                    var L = CaveGenerator.Generate(cfg, seed, floor, safe.Contains(floor));
                    worstMs = System.Math.Max(worstMs, t.ElapsedMilliseconds);
                    floorsBuilt++;
                    retries += L.attempts - 1;
                    if (!CaveGenerator.Validate(cfg, L, safe.Contains(floor), out var err)) failures.Add($"seed {seed} floor {floor}: {err}");
                    // every open cell is reachable from the arrival stairs
                    for (int i = 0; i < L.open.Length; i++)
                        if (L.open[i] && L.distance[i] < 0) { failures.Add($"seed {seed} floor {floor}: unreachable cell"); break; }
                    if (floor < 3)
                        foreach (var e in L.enemies) if (e.enemy.id == "ghost") failures.Add($"seed {seed} floor {floor}: ghost above floor 3");
                }
            }
            UnityEngine.Debug.Log($"[DungeonSweep] {floorsBuilt} floors, {retries} retries, worst {worstMs} ms, total {sw.ElapsedMilliseconds} ms");
            Assert.IsEmpty(failures, string.Join("\n", failures));
            Assert.Less(worstMs, 250, "one floor should generate well under a frame budget");
        }

        [Test]
        public void Regrowth_RevivesSome_ClearedStaysEmpty()
        {
            var st = new DungeonState(99, 2);
            st.OnEnter(1, 20, 0.1f);
            for (int i = 0; i < 10; i++) st.MarkKilled(1, i);
            Assert.AreEqual(50f, st.ClearedPercent(1), 0.01f);
            st.OnEnter(1, 20, 0.1f);   // 10 alive -> 1 returns
            Assert.AreEqual(9, st.Floor(1).killed.Count);

            for (int i = 0; i < 20; i++) st.MarkKilled(1, i);
            Assert.IsTrue(st.Floor(1).cleared);
            st.OnEnter(1, 20, 0.1f);
            Assert.AreEqual(100f, st.ClearedPercent(1), 0.01f);
            Assert.AreEqual(20, st.Floor(1).killed.Count);
        }
    }
}
