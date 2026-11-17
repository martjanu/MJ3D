using System.Collections.Generic;
using Ashvale.Items;
using UnityEngine;

namespace Ashvale.Economy
{
    /// <summary>
    /// What a shop has right now. Stock is rolled from the shop's entries with a seeded RNG (world seed +
    /// shop id + refresh day) so it is reproducible; items the player sells join the stock until the next
    /// refresh. Saved by the save system.
    /// </summary>
    public class ShopState
    {
        public string ShopId { get; }
        /// <summary>Day the current stock was rolled.</summary>
        public int StockDay { get; private set; }
        /// <summary>The shop's <see cref="ShopDefinition.stockVersion"/> this shelf was rolled under (saved).</summary>
        public int StockVersion { get; set; }
        public List<ItemInstance> Items { get; } = new List<ItemInstance>();

        public ShopState(string shopId, int stockDay)
        {
            ShopId = shopId;
            StockDay = stockDay;
        }

        public bool NeedsRefresh(ShopDefinition def, int today) => today >= StockDay + Mathf.Max(1, def.refreshDays) || StockVersion != def.stockVersion;

        /// <summary>Throw away the old stock and roll new stock for <paramref name="day"/>.</summary>
        public void Roll(ShopDefinition def, int worldSeed, int day, int maxItems)
        {
            StockDay = day;
            StockVersion = def.stockVersion;
            Items.Clear();
            if (def.stock == null) return;
            var rng = new System.Random(Seed(worldSeed, def.id, day));
            // the essentials first (e.g. Pell's map of the Sunscar): always there, never cut by the shelf size
            foreach (var e in def.stock)
                if (e.item != null && e.always && Items.Count < maxItems) Items.Add(new ItemInstance(e.item, Mathf.Min(Mathf.Max(1, e.min), e.item.maxStack)));
            foreach (var e in def.stock)
            {
                if (e.item == null || !string.IsNullOrEmpty(e.oneOf)) continue;   // (a group's entries are drawn below, from their own rng)
                if (e.always) { rng.NextDouble(); rng.Next(0, 1); continue; }   // keep the random draws of the others stable
                bool inStock = rng.NextDouble() < e.chance;
                int count = rng.Next(Mathf.Max(1, e.min), Mathf.Max(e.min, e.max) + 1);   // always draw: keeps later entries stable
                if (!inStock) continue;
                while (count > 0 && Items.Count < maxItems)
                {
                    int n = Mathf.Min(count, e.item.maxStack);
                    Items.Add(new ItemInstance(e.item, n));
                    count -= n;
                }
            }
            RollGroups(def, worldSeed, day, maxItems);
        }

        /// <summary>The "one of" groups: exactly one entry of each, drawn evenly, from a draw of its own (so adding a group
        /// leaves every other entry's roll as it was).</summary>
        void RollGroups(ShopDefinition def, int worldSeed, int day, int maxItems)
        {
            var groups = new List<string>();
            foreach (var e in def.stock) if (e.item != null && !string.IsNullOrEmpty(e.oneOf) && !groups.Contains(e.oneOf)) groups.Add(e.oneOf);
            foreach (var g in groups)
            {
                var members = new List<StockEntry>();
                foreach (var e in def.stock) if (e.item != null && e.oneOf == g) members.Add(e);
                var rng = new System.Random(Seed(worldSeed, def.id + "/" + g, day));
                var pick = members[rng.Next(members.Count)];
                int count = rng.Next(Mathf.Max(1, pick.min), Mathf.Max(pick.min, pick.max) + 1);
                if (Items.Count < maxItems) Items.Add(new ItemInstance(pick.item, Mathf.Min(count, pick.item.maxStack)));
            }
        }

        /// <summary>Restore from a save (items already built).</summary>
        public void Restore(int stockDay, IEnumerable<ItemInstance> items)
        {
            StockDay = stockDay;
            Items.Clear();
            Items.AddRange(items);
        }

        /// <summary>Something the player sold: stacks onto a matching stack, else a new entry (if there is room).</summary>
        public bool Receive(ItemInstance it, int maxItems)
        {
            foreach (var s in Items)
                if (s.CanStackWith(it) && s.Count + it.Count <= s.Definition.maxStack) { s.Count += it.Count; return true; }
            if (Items.Count >= maxItems) return false;
            Items.Add(it);
            return true;
        }

        /// <summary>Stable hash (string.GetHashCode differs between runtimes).</summary>
        public static int Seed(int worldSeed, string id, int day)
        {
            unchecked
            {
                int h = (int)2166136261;
                foreach (char c in id ?? "") h = (h ^ c) * 16777619;
                h = (h ^ worldSeed) * 16777619;
                h = (h ^ day) * 16777619;
                return h;
            }
        }
    }
}
