using Ashvale.AI;
using Ashvale.Dungeon;
using NUnit.Framework;
using UnityEditor;

namespace Ashvale.Tests
{
    /// <summary>Data sanity for the Chapter 1 enemy roster and the pack tables that spawn it.</summary>
    public class EnemyRosterTests
    {
        static DungeonConfig Config() => AssetDatabase.LoadAssetAtPath<DungeonConfig>("Assets/_Game/Data/Dungeon/DungeonConfig.asset");

        [Test]
        public void SpecialRoles_ExistInPacks()
        {
            var cfg = Config();
            Assert.IsNotNull(cfg);
            bool scavenger = false, captain = false, golem = false;
            foreach (var p in cfg.packs)
                foreach (var m in p.members)
                {
                    Assert.IsNotNull(m.enemy, "pack " + p.name + " has a null member");
                    Assert.IsNotNull(m.enemy.lootTable, m.enemy.id + " has no loot table");
                    if (m.enemy.role == EnemyRole.Scavenger) scavenger = true;
                    if (m.enemy.role == EnemyRole.Captain) captain = true;
                    if (m.enemy.role == EnemyRole.Golem) golem = true;
                }
            Assert.IsTrue(scavenger && captain && golem, "scavenger " + scavenger + " captain " + captain + " golem " + golem);
        }

        [Test]
        public void Golems_AreRare_CaptainsDeepOnly()
        {
            var cfg = Config();
            int golems = 0, captains = 0, shallowCaptains = 0, total = 0;
            for (int seed = 1; seed <= 60; seed++)
                for (int floor = 1; floor <= 4; floor++)
                {
                    var L = CaveGenerator.Generate(cfg, seed * 977, floor, floor == 3);
                    foreach (var e in L.enemies)
                    {
                        total++;
                        if (e.enemy.role == EnemyRole.Golem) golems++;
                        if (e.enemy.role == EnemyRole.Captain) { captains++; if (floor < 3) shallowCaptains++; }
                    }
                }
            Assert.AreEqual(0, shallowCaptains, "captains must not appear on floors 1-2");
            Assert.Greater(captains, 20);
            Assert.Greater(golems, 0);
            Assert.Less(golems, total / 40, "golems should be rare: " + golems + " of " + total);
        }
    }
}
