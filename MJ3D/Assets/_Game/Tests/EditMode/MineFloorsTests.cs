using Ashvale.Dungeon;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Ashvale.Tests
{
    /// <summary>
    /// The old mine's hand-drawn levels (<see cref="MineFloors"/>): every level is valid for many saves, its rock is the
    /// same in every save, every chamber can be walked to, the walk down is long, the stairs go into a wall, and the
    /// golem's hall on the last level holds no packs or chests.
    /// </summary>
    public class MineFloorsTests
    {
        static DungeonConfig Config() => AssetDatabase.LoadAssetAtPath<DungeonConfig>("Assets/_Game/Data/Dungeon/DungeonConfig_Mine.asset");

        [Test]
        public void EveryLevel_IsValid_ForManySaves()
        {
            var cfg = Config();
            Assert.IsNotNull(cfg);
            for (int seed = 1; seed <= 20; seed++)
                for (int f = 1; f <= MineFloors.Levels; f++)
                {
                    var L = MineFloors.Build(cfg, seed * 7717, f, true);
                    Assert.IsTrue(CaveGenerator.Validate(cfg, L, true, out var err), "level " + f + " seed " + seed + ": " + err);
                }
        }

        [Test]
        public void TheRock_IsTheSameInEverySave()
        {
            var cfg = Config();
            for (int f = 1; f <= MineFloors.Levels; f++)
            {
                var a = MineFloors.Build(cfg, 11, f, true);
                var b = MineFloors.Build(cfg, 98765, f, true);
                CollectionAssert.AreEqual(a.open, b.open, "level " + f);
                Assert.AreEqual(a.stairsUp, b.stairsUp); Assert.AreEqual(a.stairsDown, b.stairsDown);
            }
        }

        [Test]
        public void EveryChamber_CanBeReached_AndTheWalkIsLong()
        {
            var cfg = Config();
            for (int f = 1; f <= MineFloors.Levels; f++)
            {
                var L = MineFloors.Rock(cfg, f);
                var plan = MineFloors.PlanOf(f);
                foreach (var r in plan.rooms) Assert.GreaterOrEqual(L.Distance(r.Centre), 0, "level " + f + ": " + r.name);
                Assert.GreaterOrEqual(L.Distance(L.stairsDown), 120, "level " + f + ": the way down is a long walk");
                for (int i = 0; i < L.open.Length; i++) if (L.open[i]) Assert.GreaterOrEqual(L.distance[i], 0, "level " + f + ": no closed-off pockets");
            }
        }

        [Test]
        public void TheStairs_GoIntoAWall()
        {
            var cfg = Config();
            for (int f = 1; f <= MineFloors.Levels; f++)
            {
                var L = MineFloors.Build(cfg, 4242, f, true);
                StairNiche.Assign(L, true, f < MineFloors.Levels);
                Assert.IsTrue(L.HasUpNiche, "level " + f + ": the way up is in a wall");
                if (f < MineFloors.Levels) Assert.IsTrue(L.HasDownNiche, "level " + f + ": the way down is in a wall");
            }
        }

        [Test]
        public void EveryStoryPlace_IsARoom_AndIsBuilt()
        {
            var rooms = new System.Collections.Generic.HashSet<string>();
            foreach (var p in MineFloors.Plans) foreach (var r in p.rooms) rooms.Add(r.name);
            foreach (var kv in Mountain.MineFeatures.StoryPlaces)
            {
                Assert.IsTrue(rooms.Contains(kv.Key), "no room called " + kv.Key);
                string prefab = kv.Value == "lake" ? "Mine_PoisonPool" : kv.Value;
                Assert.IsNotNull(Resources.Load<GameObject>("Mountain/" + prefab), kv.Key + ": " + prefab + " isn't built (Ashvale/Chapter 8/Build the mine's story places)");
            }
        }

        [Test]
        public void TheGolemsHall_HoldsTheGolemAlone()
        {
            var cfg = Config();
            for (int seed = 1; seed <= 20; seed++)
            {
                var L = MineFloors.Build(cfg, seed * 313, MineFloors.Levels, true);
                var hall = L.chambers[L.departureChamber];
                foreach (var e in L.enemies) Assert.Greater(Vector2.Distance(e.cell, hall.center), hall.radius, "seed " + seed + ": a pack in the hall");
                foreach (var c in L.chests) Assert.Greater(Vector2.Distance(c.cell, hall.center), hall.radius, "seed " + seed + ": a chest in the hall");
                Assert.AreNotEqual(L.departureChamber, L.safeZoneChamber, "no safe zone in the hall");
            }
        }
    }
}
