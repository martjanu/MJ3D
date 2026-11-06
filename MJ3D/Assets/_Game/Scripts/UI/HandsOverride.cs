using System.Collections.Generic;
using Ashvale.Items;
using UnityEngine;

namespace Ashvale.UI
{
    /// <summary>The four places the hero can carry something in the Pit: two hands and two pockets.</summary>
    public enum HandPlace { Main, Off, Pocket1, Pocket2 }

    /// <summary>Whoever owns the four places (Chapter VI: the Pit) shows them and acts on them.</summary>
    public interface IHands
    {
        /// <summary>What lies there, as an item to draw (null = empty).</summary>
        ItemInstance Shown(HandPlace p);
        void Use(HandPlace p);
        void PutDown(HandPlace p);
        void Move(HandPlace from, HandPlace to);
    }

    /// <summary>
    /// Chapter VI (the user, 2026-11-06): no inventory in the Pit, only two hands and two pockets. While
    /// <see cref="Current"/> is set, the C window's Weapon and Off-hand slots are the hands and the two quick slots
    /// (keys 1 / 2) are the pockets: they show what's there; click uses it, right click puts it down, drag moves it.
    /// </summary>
    public static class HandsOverride
    {
        public static IHands Current { get; private set; }
        /// <summary>Goes up whenever what the four places hold changes (the views redraw).</summary>
        public static int Version { get; private set; }

        public static void Set(IHands hands) { Current = hands; Version++; }
        public static void Clear(IHands hands) { if (Current == hands) { Current = null; Version++; } }
        public static void Changed() => Version++;

        static readonly Dictionary<ItemSlotView, HandPlace> places = new Dictionary<ItemSlotView, HandPlace>();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { Current = null; Version = 0; places.Clear(); }

        /// <summary>The view stands for that place while the override is on; otherwise its own click does what it always did.</summary>
        public static void Wire(ItemSlotView v, HandPlace p, System.Action ownClick)
        {
            places[v] = p;
            v.Clicked += _ => { if (Current != null) Current.Use(p); else ownClick?.Invoke(); };
            v.RightClicked += _ => Current?.PutDown(p);
            v.DroppedOn += (from, to) =>
            {
                if (Current != null && from != null && places.TryGetValue(from, out var a) && places.TryGetValue(to, out var b) && a != b) Current.Move(a, b);
            };
        }

        /// <summary>Draws the place into its view and lets it be dragged and dropped on, and true; false while the override is
        /// off (the view is then the owner's to draw, and can't be dragged).</summary>
        public static bool Show(ItemSlotView v)
        {
            if (v == null || !places.TryGetValue(v, out var p)) return false;
            bool on = Current != null;
            v.Draggable = on; v.DropTarget = on;
            if (on) v.Set(Current.Shown(p));
            return on;
        }
    }
}
