using System.Collections.Generic;
using Ashvale.AI;
using Ashvale.Items;
using Ashvale.Quests;
using NUnit.Framework;
using UnityEngine;

namespace Ashvale.Tests
{
    /// <summary>Quest monsters and quest drops are never left to luck.</summary>
    public class QuestNeedsTests
    {
        readonly List<Object> made = new List<Object>();
        T Make<T>() where T : ScriptableObject { var o = ScriptableObject.CreateInstance<T>(); made.Add(o); return o; }

        [TearDown] public void TearDown() { foreach (var o in made) Object.DestroyImmediate(o); made.Clear(); }

        QuestDefinition Quest(string id, ObjectiveKind kind, string key, int count)
        {
            var q = Make<QuestDefinition>();
            q.id = id; q.objectives = new[] { new QuestObjective { kind = kind, key = key, count = count } };
            return q;
        }

        [Test]
        public void GhostKillQuest_WantsTheRemainingGhosts_AndEctoplasmWantsGhostsToo()
        {
            var ecto = Make<ItemDefinition>(); ecto.id = "item_ectoplasm"; ecto.maxStack = 20;
            var loot = Make<LootTable>(); loot.entries = new[] { new LootEntry { item = ecto, chance = 0.3f, min = 1, max = 1 } };
            var ghost = Make<EnemyDefinition>(); ghost.id = "enemy_ghost"; ghost.lootTable = loot;
            var rat = Make<EnemyDefinition>(); rat.id = "enemy_giant_rat";

            var log = new QuestLog(_ => 0);
            log.Start(Quest("q_deeper", ObjectiveKind.Kill, "enemy_ghost", 3));
            log.OnKill("enemy_ghost");
            var w = QuestNeeds.WantedEnemies(log, new[] { ghost, rat });
            Assert.AreEqual(2, w[ghost]);
            Assert.IsFalse(w.ContainsKey(rat));

            log.Start(Quest("q_ecto", ObjectiveKind.Collect, "item_ectoplasm", 3));
            Assert.AreEqual(3, QuestNeeds.WantedEnemies(log, new[] { ghost })[ghost]);

            var drops = QuestNeeds.GuaranteedDrops(log, loot, new List<ItemInstance>());
            Assert.AreEqual(1, drops.Count, "the ghost always drops ectoplasm while the quest needs it");
            Assert.AreEqual(0, QuestNeeds.GuaranteedDrops(log, loot, new List<ItemInstance> { new ItemInstance(ecto, 1) }).Count, "no double drop");
        }

        [Test]
        public void NothingWanted_WhenTheQuestIsDone()
        {
            var bones = Make<ItemDefinition>(); bones.id = "item_bones"; bones.maxStack = 20;
            var loot = Make<LootTable>(); loot.entries = new[] { new LootEntry { item = bones, chance = 0.5f, min = 1, max = 2 } };
            var skel = Make<EnemyDefinition>(); skel.id = "enemy_skeleton_warrior"; skel.lootTable = loot;
            int have = 5;
            var log = new QuestLog(id => id == "item_bones" ? have : 0);
            log.Start(Quest("q_lantern", ObjectiveKind.Collect, "item_bones", 5));
            Assert.AreEqual(0, QuestNeeds.WantedEnemies(log, new[] { skel }).Count);
            Assert.AreEqual(0, QuestNeeds.GuaranteedDrops(log, loot, null).Count);
        }
    }
}
