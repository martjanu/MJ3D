using System.Collections.Generic;
using Ashvale.Core;
using Ashvale.Interaction;
using Ashvale.Items;
using Ashvale.World;
using UnityEngine;

namespace Ashvale.Wildwood
{
    /// <summary>
    /// A hut's chest (design: "weapons and gear, food and water"): fixed contents, opened like any container. What the
    /// hero takes is remembered in the save as a bitmask in the story flags (<see cref="KeyPrefix"/> + id; bit 30 =
    /// the coins), so leaving, saving and coming back never fills it again.
    /// </summary>
    [RequireComponent(typeof(Corpse))]
    public class HutStash : MonoBehaviour
    {
        public const string KeyPrefix = "ch7_stash_";
        const int GoldBit = 30;

        /// <summary>Unique within the chapter (saved).</summary>
        public string id;
        public ItemDefinition[] items;
        public int[] counts;
        public int gold;

        Corpse box;
        readonly List<ItemInstance> placed = new List<ItemInstance>();
        readonly List<int> placedIndex = new List<int>();

        int Taken
        {
            get { var s = GameSession.Current; return s != null ? s.Flags.Number(KeyPrefix + id) : 0; }
            set { var s = GameSession.Current; if (s != null) s.Flags.SetNumber(KeyPrefix + id, value); }
        }

        void Start()
        {
            box = GetComponent<Corpse>();
            box.IsContainer = true;
            box.SetTitle("Chest");
            int taken = Taken;
            var left = new List<ItemInstance>();
            for (int i = 0; items != null && i < items.Length && i < GoldBit; i++)
            {
                if (items[i] == null || (taken & (1 << i)) != 0) continue;
                var it = new ItemInstance(items[i], counts != null && i < counts.Length ? Mathf.Max(1, counts[i]) : 1);
                left.Add(it); placed.Add(it); placedIndex.Add(i);
            }
            box.Restore(left, (taken & (1 << GoldBit)) != 0 ? 0 : gold);
            box.Changed += Remember;
        }

        void OnDestroy() { if (box != null) box.Changed -= Remember; }

        /// <summary>Whatever is no longer in the chest was taken (a stack taken in part counts once it's all gone).</summary>
        void Remember()
        {
            int taken = Taken;
            for (int k = 0; k < placed.Count; k++)
            {
                bool still = false;
                foreach (var it in box.Items) if (ReferenceEquals(it, placed[k])) { still = true; break; }
                if (!still) taken |= 1 << placedIndex[k];
            }
            if (box.Gold <= 0 && gold > 0) taken |= 1 << GoldBit;
            Taken = taken;
        }
    }
}
