using System.Collections.Generic;
using Ashvale.Core;
using UnityEngine;

namespace Ashvale.Items
{
    /// <summary>
    /// Registry of content by stable id (saves store ids, never asset references) plus global loot rules.
    /// One asset for the whole game; a <see cref="GameDatabaseProvider"/> in each scene registers it.
    /// </summary>
    [CreateAssetMenu(fileName = "GameDatabase", menuName = "Ashvale/Game Database")]
    public class GameDatabase : ScriptableObject
    {
        public LootSettings lootSettings;
        public ItemDefinition[] items;
        public Skills.SkillDefinition[] skills;
        public Economy.ShopDefinition[] shops;
        public Npc.NpcDefinition[] residents;
        public Quests.QuestDefinition[] quests;

        Dictionary<string, ItemDefinition> byId;

        /// <summary>Plain consumables (food, drink, potions, tonics — nothing with a rarity or durability) stack to 100
        /// in one slot; the weight is still per item. Enforced on load so a rebuilt item can't fall back to a small stack.</summary>
        public const int ConsumableStack = 100;

        void OnEnable()
        {
            if (items == null) return;
            foreach (var it in items)
                if (it != null && it.category == ItemCategory.Consumable && !it.canRollRarity && !it.Breakable && it.maxStack < ConsumableStack)
                    it.maxStack = ConsumableStack;
        }

        public ItemDefinition FindItem(string id)
        {
            if (byId == null)
            {
                byId = new Dictionary<string, ItemDefinition>();
                if (items != null)
                    foreach (var it in items)
                        if (it != null && !byId.ContainsKey(it.id)) byId.Add(it.id, it);
            }
            return id != null && byId.TryGetValue(id, out var d) ? d : null;
        }

        public Skills.SkillDefinition FindSkill(string id)
        {
            if (string.IsNullOrEmpty(id) || skills == null) return null;
            foreach (var s in skills) if (s != null && s.id == id) return s;
            return null;
        }

        public Economy.ShopDefinition FindShop(string id)
        {
            if (string.IsNullOrEmpty(id) || shops == null) return null;
            foreach (var s in shops) if (s != null && s.id == id) return s;
            return null;
        }

        public Quests.QuestDefinition FindQuest(string id)
        {
            if (string.IsNullOrEmpty(id) || quests == null) return null;
            foreach (var q in quests) if (q != null && q.id == id) return q;
            return null;
        }

        void OnValidate() => byId = null;
    }
}
