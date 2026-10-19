using System.Collections.Generic;
using Ashvale.AI;
using Ashvale.Items;
using UnityEngine;

namespace Ashvale.Quests
{
    /// <summary>
    /// What the hero's active quests still need from monsters: kills of a given enemy, and items that
    /// enemies drop. The dungeon uses it to always place those monsters, the desert to favour them,
    /// and corpses to always carry a needed quest drop — no waiting for a lucky ghost or a lucky roll.
    /// </summary>
    public static class QuestNeeds
    {
        /// <summary>At most this many quest monsters are forced onto one dungeon floor per visit.</summary>
        public const int MaxForcedPerFloor = 5;

        public static QuestLog CurrentLog => World.GameSession.Current != null ? World.GameSession.Current.Quests : null;

        /// <summary>Enemy id → kills still needed (Kill objectives of active quests, specific enemies only).</summary>
        public static Dictionary<string, int> Kills(QuestLog log)
        {
            var r = new Dictionary<string, int>();
            if (log == null) return r;
            foreach (var q in log.All)
            {
                if (q.State != QuestState.Active || q.Def == null || q.Def.objectives == null) continue;
                for (int i = 0; i < q.Def.objectives.Length; i++)
                {
                    var o = q.Def.objectives[i];
                    if (o.kind != ObjectiveKind.Kill || string.IsNullOrEmpty(o.key)) continue;
                    int left = QuestLog.Required(o) - log.Progress(q, i);
                    if (left > 0) r[o.key] = (r.TryGetValue(o.key, out int n) ? n : 0) + left;
                }
            }
            return r;
        }

        /// <summary>Item id → how many are still missing for Collect objectives of active quests.</summary>
        public static Dictionary<string, int> Items(QuestLog log)
        {
            var r = new Dictionary<string, int>();
            if (log == null) return r;
            foreach (var q in log.All)
            {
                if (q.State != QuestState.Active || q.Def == null || q.Def.objectives == null) continue;
                for (int i = 0; i < q.Def.objectives.Length; i++)
                {
                    var o = q.Def.objectives[i];
                    if (o.kind != ObjectiveKind.Collect || string.IsNullOrEmpty(o.key)) continue;
                    int left = QuestLog.Required(o) - log.Progress(q, i);
                    if (left > 0) r[o.key] = Mathf.Max(r.TryGetValue(o.key, out int n) ? n : 0, left);
                }
            }
            return r;
        }

        /// <summary>
        /// Of the given enemy kinds, which ones a quest wants and how many: kills still needed, or (for a
        /// quest item that enemy drops) as many as items are missing.
        /// </summary>
        public static Dictionary<EnemyDefinition, int> WantedEnemies(QuestLog log, IEnumerable<EnemyDefinition> candidates)
        {
            var r = new Dictionary<EnemyDefinition, int>();
            if (log == null || candidates == null) return r;
            var kills = Kills(log);
            var items = Items(log);
            if (kills.Count == 0 && items.Count == 0) return r;
            foreach (var e in candidates)
            {
                if (e == null || r.ContainsKey(e)) continue;
                int want = kills.TryGetValue(e.id, out int k) ? k : 0;
                if (e.lootTable != null && e.lootTable.entries != null)
                    foreach (var en in e.lootTable.entries)
                        if (en.item != null && en.chance > 0f && items.TryGetValue(en.item.id, out int miss))
                            want = Mathf.Max(want, Mathf.CeilToInt(miss / (float)Mathf.Max(1, en.min)));
                if (want > 0) r[e] = want;
            }
            return r;
        }

        /// <summary>Quest items this loot table can drop that a quest still needs (one stack each).</summary>
        public static List<ItemInstance> GuaranteedDrops(QuestLog log, LootTable table, IReadOnlyList<ItemInstance> alreadyRolled)
        {
            var r = new List<ItemInstance>();
            if (log == null || table == null || table.entries == null) return r;
            var items = Items(log);
            if (items.Count == 0) return r;
            foreach (var en in table.entries)
            {
                if (en.item == null || en.chance <= 0f || !items.ContainsKey(en.item.id)) continue;
                bool rolled = false;
                if (alreadyRolled != null) foreach (var it in alreadyRolled) if (it != null && it.Definition == en.item) { rolled = true; break; }
                if (!rolled) r.Add(new ItemInstance(en.item, Mathf.Max(1, en.min)));
            }
            return r;
        }
    }
}
