using Ashvale.Dungeon;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Ashvale.Tests
{
    /// <summary>
    /// The stairs go into a wall (<see cref="StairNiche"/>): across many seeds of every dungeon, each floor gets its
    /// niches, a niche is a wall cell in a straight wall with rock behind it, and you stand on an open, reachable cell
    /// in front of it that nothing else uses.
    /// </summary>
    public class StairNicheTests
    {
        static readonly string[] Configs = { "DungeonConfig", "DungeonConfig_Temple", "DungeonConfig_Canyon", "DungeonConfig_Catacombs", "DungeonConfig_ShipHold" };

        static FloorLayout Make(DungeonConfig cfg, bool hold, int seed, int floor)
            => hold ? HoldFloors.BuildLayout(cfg, seed, floor) : CaveGenerator.Generate(cfg, seed, floor, true);

        [Test]
        public void EveryDungeon_PutsItsStairsIntoAWall()
        {
            foreach (var name in Configs)
            {
                var cfg = AssetDatabase.LoadAssetAtPath<DungeonConfig>("Assets/_Game/Data/Dungeon/" + name + ".asset");
                Assert.IsNotNull(cfg, name);
                bool hold = name.EndsWith("ShipHold");
                int floors = hold ? 12 : Mathf.Min(4, cfg.floors != null && cfg.floors.Length > 0 ? cfg.floors.Length : 1), tried = 0, missed = 0;
                for (int seed = 1; seed <= 15; seed++)
                    for (int f = 1; f <= floors; f++)
                    {
                        var L = Make(cfg, hold, seed, f);
                        if (L == null) continue;
                        StairNiche.Assign(L, true, true);
                        tried++;
                        if (!L.HasUpNiche) missed++;
                        if (L.HasUpNiche) Check(L, L.upNiche, L.upLanding, name + " seed " + seed + " floor " + f + " up");
                        if (L.HasDownNiche) Check(L, L.downNiche, L.downLanding, name + " seed " + seed + " floor " + f + " down");
                        if (L.HasUpNiche && L.HasDownNiche) Assert.AreNotEqual(L.upNiche, L.downNiche, name);
                    }
                Assert.Greater(tried, 0, name);
                Assert.LessOrEqual(missed, tried / 20, name + ": too many floors keep loose stairs");
            }
        }

        static void Check(FloorLayout L, Vector2Int w, Vector2Int c, string what)
        {
            Assert.IsFalse(L.IsOpen(w), what + ": the niche is in rock");
            Assert.IsTrue(L.IsOpen(c), what + ": you stand on open ground");
            Assert.AreEqual(1, Mathf.Abs(w.x - c.x) + Mathf.Abs(w.y - c.y), what + ": the landing is right in front");
            Assert.GreaterOrEqual(L.Distance(c), 0, what + ": the landing can be walked to");
            var d = w - c; var p = new Vector2Int(d.y, d.x);
            Assert.IsFalse(L.IsOpen(w + p) || L.IsOpen(w - p), what + ": a straight wall either side");
            Assert.IsFalse(L.IsOpen(w + d), what + ": rock behind it");
            foreach (var x in L.chests) Assert.AreNotEqual(c, x.cell, what + ": not on a chest");
            foreach (var x in L.traps) Assert.AreNotEqual(c, x.cell, what + ": not on a trap");
            foreach (var x in L.secrets) Assert.AreNotEqual(w, x.wallCell, what + ": not a secret wall");
        }

        [Test]
        public void SameSeed_SameNiches()
        {
            var cfg = AssetDatabase.LoadAssetAtPath<DungeonConfig>("Assets/_Game/Data/Dungeon/DungeonConfig.asset");
            var a = CaveGenerator.Generate(cfg, 77, 2, true); StairNiche.Assign(a, true, true);
            var b = CaveGenerator.Generate(cfg, 77, 2, true); StairNiche.Assign(b, true, true);
            Assert.AreEqual(a.upNiche, b.upNiche); Assert.AreEqual(a.downNiche, b.downNiche);
            Assert.AreEqual(a.UpStand, b.UpStand);
        }

        [Test]
        public void NoWayDown_NoDownNiche()
        {
            var cfg = AssetDatabase.LoadAssetAtPath<DungeonConfig>("Assets/_Game/Data/Dungeon/DungeonConfig.asset");
            var L = CaveGenerator.Generate(cfg, 5, 1, true);
            StairNiche.Assign(L, true, false);
            Assert.IsFalse(L.HasDownNiche);
            Assert.AreEqual(L.stairsDown, L.DownStand);
        }
    }
}
