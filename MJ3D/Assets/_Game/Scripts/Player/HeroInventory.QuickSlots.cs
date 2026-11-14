using System.Collections.Generic;
using Ashvale.Combat;
using Ashvale.Core;
using Ashvale.Items;
using Ashvale.Stats;
using UnityEngine;

namespace Ashvale.Player
{
    /// <summary>The two quick slots (keys 1 / 2): which kind each holds, the stacks they carry, using and saving them.
    /// A light for the off hand (a torch, a lantern) can go on a key too (the user, 2026-11-14, for the whole game): the
    /// slot only points at it; the key takes it into the off hand, and pressed again puts it away. There is only ever
    /// the one torch: in the bag, or in his hand.</summary>
    public partial class HeroInventory
    {
        // ---------- quick slots (keys 1 / 2) ----------

        public const int QuickSlotCount = 2;
        /// <summary>What a new hero (or an old save) has in the quick slots: a health and a mana potion.</summary>
        public static readonly string[] QuickDefaults = { "item_minor_health_potion", "item_minor_mana_potion" };
        readonly string[] quick = (string[])QuickDefaults.Clone();
        /// <summary>The quick slots hold their potions themselves (one stack each, out of the bag). Empty, a slot keeps
        /// its kind, and what you pick up of that kind goes into it first.</summary>
        readonly ItemInstance[] quickStacks = new ItemInstance[QuickSlotCount];

        /// <summary>The item kind linked to a quick slot ("" = empty).</summary>
        public string QuickId(int q) => q >= 0 && q < QuickSlotCount ? quick[q] ?? "" : "";

        public ItemDefinition QuickItem(int q)
        {
            var id = QuickId(q);
            return id.Length > 0 && Services.TryGet(out GameDatabase db) ? db.FindItem(id) : null;
        }

        /// <summary>The stack the slot holds (null when it's run out).</summary>
        public ItemInstance QuickStack(int q) => q >= 0 && q < QuickSlotCount ? quickStacks[q] : null;
        public int QuickCount(int q)
        {
            var s = QuickStack(q);
            if (s != null) return s.Count;
            var d = QuickItem(q);
            if (d == null || Holdable(d)) return 0;
            int n = 0;   // a linked kind (waterskin, oil, a light): how many are in the bags
            if (QuickLight(d) && LightInHand(d)) n++;   // (and the one in his hand)
            for (int i = 0; i < Bag.Capacity; i++) if (Bag[i] != null && Bag[i].Definition == d) n += Bag[i].Count;
            return n;
        }

        /// <summary>How many of this item kind the hero carries (bags and quick slots).</summary>
        public int CountOf(ItemDefinition d)
        {
            if (d == null) return 0;
            int n = 0;
            for (int i = 0; i < Bag.Capacity; i++) if (Bag[i] != null && Bag[i].Definition == d) n += Bag[i].Count;
            for (int q = 0; q < QuickSlotCount; q++) if (quickStacks[q] != null && quickStacks[q].Definition == d) n += quickStacks[q].Count;
            return n;
        }

        /// <summary>Anything you use up or drink from can go on a quick key.</summary>
        static bool QuickAllowed(ItemDefinition d) => d != null && (d.IsConsumable || d.id == Ghost.HolyBomb.ItemId || QuickLight(d));   // (a holy bomb: the key sets one down; a light: the key takes it out and puts it away)
        /// <summary>A light he carries in his off hand (a torch, a lantern): it can go on a quick key (plain rule).</summary>
        public static bool QuickLight(ItemDefinition d) => d != null && d.IsLight && !d.IsConsumable;
        bool LightInHand(ItemDefinition d) { var it = Gear != null ? Gear[WornSlot.OffHand] : null; return it != null && it.Definition == d; }
        /// <summary>Plain stacks (potions, food, tea) move into the slot itself. Things with charges or wear (a waterskin,
        /// lamp oil) stay in the bag: the slot just points at them.</summary>
        static bool Holdable(ItemDefinition d) => QuickAllowed(d) && !QuickLight(d) && d.refuelLight <= 0f && !d.refillable && !d.Breakable;

        /// <summary>Drag a bag stack onto a quick slot: it moves into the slot (the slot's old stack goes back to the bag).</summary>
        public bool SetQuickFromBag(int q, int bagIndex)
        {
            if (q < 0 || q >= QuickSlotCount) return false;
            var it = bagIndex >= 0 && bagIndex < Bag.Capacity ? Bag[bagIndex] : null;
            if (it == null) return false;
            var d = it.Definition;
            if (!QuickAllowed(d)) { UIMessageEvent.Show("Only things you can use up (potions, food, drink) or a light for your off hand go in a quick slot."); return false; }
            var cur = quickStacks[q];
            if (!Holdable(d))
            {
                // linked, not held: what was in the slot goes back to the bag, the item itself stays where it is
                if (cur != null && cur.Count > 0)
                {
                    if (Bag.SpaceFor(cur) < cur.Count) { UIMessageEvent.Warn("No room in your bags for what's in the slot."); return false; }
                    Bag.Add(cur);
                }
                for (int o = 0; o < QuickSlotCount; o++) if (o != q && quick[o] == d.id) { quick[o] = ""; }
                quick[q] = d.id;
                quickStacks[q] = null;
                OnContentsChanged();
                return true;
            }
            if (cur != null && cur.Definition == d)
            {
                int move = Mathf.Min(d.maxStack - cur.Count, it.Count);
                if (move <= 0) { UIMessageEvent.Show("That quick slot is full."); return false; }
                cur.Count += move;
                Bag.RemoveAt(bagIndex, move);
                OnContentsChanged();
                return true;
            }
            // the other slot holds this kind already: the two swap kinds
            for (int o = 0; o < QuickSlotCount; o++)
                if (o != q && quick[o] == d.id) { var t = quickStacks[o]; quickStacks[o] = quickStacks[q]; quickStacks[q] = t; quick[o] = quick[q]; quick[q] = d.id; return SetQuickFromBag(q, bagIndex); }
            var taken = Bag.TakeAt(bagIndex);
            if (cur != null && cur.Count > 0)
            {
                if (Bag.SpaceFor(cur) < cur.Count) { Bag.Add(taken); UIMessageEvent.Warn("No room in your bags for what's in the slot."); OnContentsChanged(); return false; }
                Bag.Add(cur);
            }
            quick[q] = d.id;
            quickStacks[q] = taken;
            OnContentsChanged();
            return true;
        }

        /// <summary>Right-click a quick slot: its potions go back into the bag and the slot is cleared.</summary>
        public bool ClearQuick(int q)
        {
            if (q < 0 || q >= QuickSlotCount) return false;
            var cur = quickStacks[q];
            if (cur != null && cur.Count > 0)
            {
                if (Bag.SpaceFor(cur) < cur.Count) { UIMessageEvent.Warn("No room in your bags."); return false; }
                Bag.Add(cur);
            }
            quickStacks[q] = null;
            quick[q] = "";
            OnContentsChanged();
            return true;
        }

        /// <summary>Kept for old callers: link a kind (null clears and returns the stack to the bag).</summary>
        public bool SetQuick(int q, ItemDefinition d)
        {
            if (d == null) return ClearQuick(q);
            for (int i = 0; i < Bag.Capacity; i++) if (Bag[i] != null && Bag[i].Definition == d) return SetQuickFromBag(q, i);
            return false;
        }

        /// <summary>Use one from the quick slot (key 1 / 2); run out, it reaches into the bags for the same kind.</summary>
        public bool UseQuick(int q)
        {
            if (!hero.IsAlive || RefuseLocked()) return false;
            var d = QuickItem(q);
            if (d == null) { UIMessageEvent.Show("Quick slot " + (q + 1) + " is empty. Drag a potion, food or drink onto it in the inventory."); return false; }
            var st = quickStacks[q];
            if (QuickLight(d))
            {
                // a light: out into the off hand, or back into the bag (the same one item: the slot only points at it)
                if (LightInHand(d))
                {
                    if (!Unequip(WornSlot.OffHand)) return false;
                    UIMessageEvent.Show("You put the " + d.displayName.ToLowerInvariant() + " away.", new Color(0.85f, 0.85f, 0.9f));
                    return true;
                }
                for (int i = 0; i < Bag.Capacity; i++)
                    if (Bag[i] != null && Bag[i].Definition == d)
                    {
                        if (!Equip(i)) return false;
                        UIMessageEvent.Show("You take out the " + d.displayName.ToLowerInvariant() + ".", new Color(1f, 0.85f, 0.6f));
                        return true;
                    }
                UIMessageEvent.Warn("No " + d.displayName + " left.");
                return false;
            }
            if (d.id == Ghost.HolyBomb.ItemId)
            {
                // the key sets a bomb down where you stand, like right-clicking one in the bag
                if (st != null && st.Count > 0)
                {
                    if (!Ghost.HolyBomb.Place(d, transform.position + transform.forward * 0.6f)) { UIMessageEvent.Warn("No floor to set it on here."); return false; }
                    st.Count--; if (st.Count <= 0) { quickStacks[q] = null; ForgetIfGone(q); }
                    OnContentsChanged();
                    UIMessageEvent.Show("You set the holy bomb down, wick up, and step back.", new Color(0.85f, 1f, 0.95f));
                    Audio.AudioDirector.Play(Audio.SfxKind.Pickup, 0.5f, 0.7f);
                    return true;
                }
                for (int i = 0; i < Bag.Capacity; i++) if (Bag[i] != null && Bag[i].Definition == d) return DropAt(i);
                UIMessageEvent.Warn("No holy bombs left.");
                return false;
            }
            if (st != null && st.Count > 0)
                return ConsumeCore(st, () =>
                {
                    st.Count--;
                    if (st.Count <= 0) { quickStacks[q] = null; ForgetIfGone(q); }
                    OnContentsChanged();
                    return true;
                });
            for (int i = 0; i < Bag.Capacity; i++)
                if (Bag[i] != null && Bag[i].Definition == d) return Consume(i);
            UIMessageEvent.Warn("No " + d.displayName + " left.");
            return false;
        }

        /// <summary>A slot whose stack ran out, with none of that kind left in the bags, empties: no icon stays behind on
        /// the key (2026-11-06: a spent holy bomb's icon sat on key 1 all through Chapter V).</summary>
        void ForgetIfGone(int q)
        {
            var d = QuickItem(q);
            if (d == null || !Holdable(d) || quickStacks[q] != null) return;
            for (int i = 0; i < Bag.Capacity; i++) if (Bag[i] != null && Bag[i].Definition == d) return;
            quick[q] = "";
        }

        public string[] QuickIds() => (string[])quick.Clone();
        /// <summary>For the save: what each slot holds itself. A linked kind (waterskin, oil) holds nothing — its items are in the bag.</summary>
        public int[] QuickCounts() { var c = new int[QuickSlotCount]; for (int q = 0; q < QuickSlotCount; q++) c[q] = quickStacks[q] != null ? quickStacks[q].Count : 0; return c; }

        /// <summary>From a save. Old saves (no counts): the slots only named a kind — that kind's potions move out of
        /// the bag into the slot (one stack's worth), so nothing is lost and the bag gets the room back.</summary>
        public void RestoreQuick(string[] ids, int[] counts = null)
        {
            for (int q = 0; q < QuickSlotCount; q++)
            {
                quick[q] = ids != null && ids.Length == QuickSlotCount ? ids[q] ?? "" : QuickDefaults[q];
                quickStacks[q] = null;
            }
            for (int q = 0; q < QuickSlotCount; q++)
            {
                var d = QuickItem(q);
                if (d == null) continue;
                if (counts != null && counts.Length == QuickSlotCount)
                {
                    // older saves wrote a linked kind's bag count here: that was a copy, not a stack
                    if (counts[q] > 0 && Holdable(d)) quickStacks[q] = new ItemInstance(d, counts[q]);
                    continue;
                }
                if (!Holdable(d)) continue;
                int want = d.maxStack, got = 0;
                for (int i = 0; i < Bag.Capacity && got < want; i++)
                {
                    var it = Bag[i];
                    if (it == null || it.Definition != d) continue;
                    int n = Mathf.Min(want - got, it.Count);
                    Bag.RemoveAt(i, n);
                    got += n;
                }
                if (got > 0) quickStacks[q] = new ItemInstance(d, got);
            }
            for (int q = 0; q < QuickSlotCount; q++) ForgetIfGone(q);   // a save with a spent slot loads it empty
            OnContentsChanged();
        }

        /// <summary>Picked-up potions of a quick slot's kind go into the slot first.</summary>
        int TopUpQuick(ItemInstance item)
        {
            var d = item.Definition;
            if (!Holdable(d)) return 0;
            int moved = 0;
            for (int q = 0; q < QuickSlotCount && item.Count > 0; q++)
            {
                if (quick[q] != d.id) continue;
                var st = quickStacks[q];
                int room = d.maxStack - (st != null ? st.Count : 0);
                int n = Mathf.Min(room, item.Count);
                if (n <= 0) continue;
                if (st == null) quickStacks[q] = new ItemInstance(d, n); else st.Count += n;
                item.Count -= n; moved += n;
            }
            return moved;
        }
    }
}
