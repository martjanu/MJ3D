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
        float[] weightFactor;
        bool[] noGear;
        public const int MaxCapacity = 60;

        /// <summary>Add plain slots at the end. Returns how many were actually added.</summary>
        public int Grow(int extra) => InsertSlots(slots.Length, extra, 1f, false);

        /// <summary>
        /// Insert <paramref name="count"/> empty slots at <paramref name="at"/> (a bag's section). Items in those
        /// slots weigh <paramref name="weight"/>x; <paramref name="noGearSection"/> refuses weapons and armour.
        /// </summary>
        public int InsertSlots(int at, int count, float weight, bool noGearSection)
        {
            at = Mathf.Clamp(at, 0, slots.Length);
            count = Mathf.Min(Mathf.Max(0, count), MaxCapacity - slots.Length);
            if (count <= 0) return 0;
            var ns = new ItemInstance[slots.Length + count];
            var nw = new float[ns.Length];
            var ng = new bool[ns.Length];
            for (int i = 0; i < ns.Length; i++)
            {
                if (i < at) { ns[i] = slots[i]; nw[i] = weightFactor[i]; ng[i] = noGear[i]; }
                else if (i < at + count) { nw[i] = weight; ng[i] = noGearSection; }
                else { ns[i] = slots[i - count]; nw[i] = weightFactor[i - count]; ng[i] = noGear[i - count]; }
            }
            slots = ns; weightFactor = nw; noGear = ng;
            Changed?.Invoke();
            return count;
        }

        /// <summary>Remove a section of slots; returns whatever items were in it.</summary>
        public System.Collections.Generic.List<ItemInstance> RemoveSlots(int at, int count)
        {
            var taken = new System.Collections.Generic.List<ItemInstance>();
            at = Mathf.Clamp(at, 0, slots.Length);
            count = Mathf.Clamp(count, 0, slots.Length - at);
            if (count <= 0 || slots.Length - count < 1) return taken;
            var ns = new ItemInstance[slots.Length - count];
            var nw = new float[ns.Length];
            var ng = new bool[ns.Length];
            for (int i = 0; i < slots.Length; i++)
            {
                if (i >= at && i < at + count) { if (slots[i] != null) taken.Add(slots[i]); continue; }
                int j = i < at ? i : i - count;
                ns[j] = slots[i]; nw[j] = weightFactor[i]; ng[j] = noGear[i];
            }
            slots = ns; weightFactor = nw; noGear = ng;
            Changed?.Invoke();
            return taken;
        }

        /// <summary>Weight multiplier of a slot (bag sections can make items lighter).</summary>
        public float WeightFactor(int index) => index >= 0 && index < slots.Length ? weightFactor[index] : 1f;
        public bool IsNoGearSlot(int index) => index >= 0 && index < slots.Length && noGear[index];

        /// <summary>Gear (weapons and armour) is refused by "no gear" slots (the mage's magic bag).</summary>
        public static bool IsGear(ItemDefinition d) => d.category == ItemCategory.Weapon || d.category == ItemCategory.Armor;

        public bool Accepts(int index, ItemInstance item) => item == null || !(IsNoGearSlot(index) && IsGear(item.Definition));

        public int Capacity => slots.Length;
        /// <summary>New items fill empty slots starting here (the first bag section), wrapping around.</summary>
        public int PreferFrom { get; set; }
        public int Gold { get; private set; }
        public event Action Changed;

        public Inventory(int capacity)
        {
            slots = new ItemInstance[Mathf.Max(1, capacity)];
            weightFactor = new float[slots.Length];
            noGear = new bool[slots.Length];
            for (int i = 0; i < weightFactor.Length; i++) weightFactor[i] = 1f;
        }

        public ItemInstance this[int index] => index >= 0 && index < slots.Length ? slots[index] : null;

        public int FreeSlots
        {
            get { int n = 0; for (int i = 0; i < slots.Length; i++) if (slots[i] == null) n++; return n; }
        }

        /// <summary>Empty slots that would take this item.</summary>
        public int FreeSlotsFor(ItemInstance item)
        {
            int n = 0; for (int i = 0; i < slots.Length; i++) if (slots[i] == null && Accepts(i, item)) n++; return n;
        }

        public float TotalWeight
        {
            get { float w = 0f; for (int i = 0; i < slots.Length; i++) if (slots[i] != null) w += slots[i].TotalWeight * weightFactor[i]; return w; }
        }

        /// <summary>How many of <paramref name="item"/> would fit (existing stacks first, then empty slots).</summary>
        public int SpaceFor(ItemInstance item)
        {
            int max = item.Definition.maxStack, space = 0;
            for (int i = 0; i < slots.Length; i++)
            {
                var s = slots[i];
                if (s == null) { if (Accepts(i, item)) space += max; }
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
            // 2) empty slots (bag sections first, they carry lighter): the last chunk is the instance itself, earlier chunks are split copies
            int from = Mathf.Clamp(PreferFrom, 0, slots.Length);
            for (int k = 0; k < slots.Length && item.Count > 0; k++)
            {
                int i = (from + k) % slots.Length;
                if (slots[i] != null || !Accepts(i, item)) continue;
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
            if (index < 0 || index >= slots.Length || slots[index] != null || item == null || !Accepts(index, item)) return false;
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

        /// <param name="earned">False when restoring a save or a snapshot (not counted as gold earned).</param>
        public void AddGold(int amount, bool earned = true) { if (amount <= 0) return; Gold += amount; Changed?.Invoke(); if (earned) GoldAdded?.Invoke(this, amount); }

        /// <summary>Any inventory received gold (the session counts the hero's bag for "gold earned").</summary>
        public static event System.Action<Inventory, int> GoldAdded;

        public bool SpendGold(int amount)
        {
            if (amount < 0 || Gold < amount) return false;
            Gold -= amount;
            Changed?.Invoke();
            return true;
        }

        public void Clear() { Array.Clear(slots, 0, slots.Length); Gold = 0; Changed?.Invoke(); }

        /// <summary>Swap the contents of two slots (drag and drop). False if a slot refuses the other's item.</summary>
        public bool Swap(int a, int b)
        {
            if (a == b || this[a] == null && this[b] == null) return false;
            if (a < 0 || b < 0 || a >= slots.Length || b >= slots.Length) return false;
            if (!Accepts(a, slots[b]) || !Accepts(b, slots[a])) return false;
            var t = slots[a]; slots[a] = slots[b]; slots[b] = t;
            Changed?.Invoke();
            return true;
        }
    }
}
