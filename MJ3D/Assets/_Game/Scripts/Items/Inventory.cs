using System;
using UnityEngine;

namespace Ashvale.Items
{
    /// <summary>
    /// Fixed number of equal slots plus gold. Weight is not a hard limit here (going over only slows the
    /// hero); the slot count is. Operations validate first, then apply, so a failed call changes nothing.
    /// </summary>
    public class Inventory
    {
        ItemInstance[] slots;
        public const int MaxCapacity = 60;

        /// <summary>Add slots (bags). Returns how many were actually added.</summary>
        public int Grow(int extra)
        {
            int target = Mathf.Min(MaxCapacity, slots.Length + Mathf.Max(0, extra));
            int added = target - slots.Length;
            if (added <= 0) return 0;
            Array.Resize(ref slots, target);
            Changed?.Invoke();
            return added;
        }

        public int Capacity => slots.Length;
        public int Gold { get; private set; }
        public event Action Changed;

        public Inventory(int capacity) { slots = new ItemInstance[Mathf.Max(1, capacity)]; }

        public ItemInstance this[int index] => index >= 0 && index < slots.Length ? slots[index] : null;

        public int FreeSlots
        {
            get { int n = 0; for (int i = 0; i < slots.Length; i++) if (slots[i] == null) n++; return n; }
        }

        public float TotalWeight
        {
            get { float w = 0f; for (int i = 0; i < slots.Length; i++) if (slots[i] != null) w += slots[i].TotalWeight; return w; }
        }

        /// <summary>How many of <paramref name="item"/> would fit (existing stacks first, then empty slots).</summary>
        public int SpaceFor(ItemInstance item)
        {
            int max = item.Definition.maxStack, space = 0;
            for (int i = 0; i < slots.Length; i++)
            {
                var s = slots[i];
                if (s == null) space += max;
                else if (s.CanStackWith(item)) space += max - s.Count;
                if (space >= item.Count) return item.Count;
            }
            return Mathf.Min(space, item.Count);
        }

        public bool CanAddAll(ItemInstance item) => SpaceFor(item) >= item.Count;

        /// <summary>
        /// Add as much as fits and return how many were added. If everything fit, the caller must drop its
        /// reference (the instance may now live in a slot). If only part fit, <paramref name="item"/>.Count
        /// is the remainder that is still the caller's.
        /// </summary>
        public int Add(ItemInstance item)
        {
            if (item == null || item.Count <= 0) return 0;
            int start = item.Count;
            // 1) top up existing stacks
            if (item.Definition.IsStackable)
                for (int i = 0; i < slots.Length && item.Count > 0; i++)
                {
                    var s = slots[i];
                    if (s == null || !s.CanStackWith(item)) continue;
                    int move = Mathf.Min(item.Definition.maxStack - s.Count, item.Count);
                    s.Count += move; item.Count -= move;
                }
            // 2) empty slots: the last chunk is the instance itself, earlier chunks are split copies
            for (int i = 0; i < slots.Length && item.Count > 0; i++)
            {
                if (slots[i] != null) continue;
                if (item.Count <= item.Definition.maxStack) { slots[i] = item; Changed?.Invoke(); return start; }
                slots[i] = item.Split(item.Definition.maxStack);
            }
            int done = start - item.Count;
            if (done > 0) Changed?.Invoke();
            return done;
        }

        /// <summary>Remove the whole stack in a slot and return it.</summary>
        public ItemInstance TakeAt(int index)
        {
            var s = this[index];
            if (s == null) return null;
            slots[index] = null;
            Changed?.Invoke();
            return s;
        }

        /// <summary>Remove <paramref name="amount"/> from the stack in a slot (clears the slot at zero).</summary>
        public bool RemoveAt(int index, int amount = 1)
        {
            var s = this[index];
            if (s == null || amount <= 0 || s.Count < amount) return false;
            s.Count -= amount;
            if (s.Count <= 0) slots[index] = null;
            Changed?.Invoke();
            return true;
        }

        /// <summary>Put an item into a specific empty slot (swapping gear back in). False if occupied.</summary>
        public bool PlaceAt(int index, ItemInstance item)
        {
            if (index < 0 || index >= slots.Length || slots[index] != null || item == null) return false;
            slots[index] = item;
            Changed?.Invoke();
            return true;
        }

        public int IndexOf(ItemInstance item)
        {
            for (int i = 0; i < slots.Length; i++) if (ReferenceEquals(slots[i], item)) return i;
            return -1;
        }

        /// <summary>Total count of a definition across all stacks (quest "collect" checks).</summary>
        public int CountOf(ItemDefinition def)
        {
            int n = 0;
            for (int i = 0; i < slots.Length; i++) if (slots[i] != null && slots[i].Definition == def) n += slots[i].Count;
            return n;
        }

        public void AddGold(int amount) { if (amount <= 0) return; Gold += amount; Changed?.Invoke(); }

        public bool SpendGold(int amount)
        {
            if (amount < 0 || Gold < amount) return false;
            Gold -= amount;
            Changed?.Invoke();
            return true;
        }

        public void Clear() { Array.Clear(slots, 0, slots.Length); Gold = 0; Changed?.Invoke(); }
    }
}
