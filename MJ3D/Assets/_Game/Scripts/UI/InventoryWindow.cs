using System.Collections.Generic;
using Ashvale.Core;
using Ashvale.Player;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Ashvale.UI
{
    /// <summary>
    /// Bag grid (key A). Top row: the two bag slots (left click takes an empty bag off, right click drops it with
    /// everything inside). Below: the hero's own pack, then one section per worn bag with its traits.
    /// Left click equips or uses, Ctrl+click moves an item to the next section, right click drops the stack.
    /// Right of the bag slots: two QUICK slots (keys 1 / 2) linked to a potion or food — drag one onto it, right
    /// click clears it. The layout rebuilds itself whenever the worn bags change.
    /// </summary>
    public class InventoryWindow : GameWindow
    {
        const int Columns = 6;
        const float SlotSize = 58f, Gap = 6f, HeaderH = 24f, BagRowH = 76f;

        HeroInventory inv;
        ItemSlotView[] slots = new ItemSlotView[0];
        readonly ItemSlotView[] bagSlots = new ItemSlotView[HeroInventory.BagSlotCount];
        readonly ItemSlotView[] quickSlots = new ItemSlotView[HeroInventory.QuickSlotCount];
        Text gold, weight;
        RectTransform content;
        string layoutKey = "";
        bool dirty;

        protected override string WindowTitle => "Inventory";
        protected override Vector2 Anchor => new Vector2(1f, 0.5f);
        protected override Vector2 Position => new Vector2(-24f, 40f);
        protected override Vector2 Size => ComputeSize();
        protected override bool TogglePressed => GameInput.InventoryPressed && Pit.PitManager.Current == null;   // the Pit: only two hands

        static float GridHeight(int count) { int rows = Mathf.CeilToInt(count / (float)Columns); return rows <= 0 ? 0f : rows * SlotSize + (rows - 1) * Gap; }

        Vector2 ComputeSize()
        {
            float w = Columns * SlotSize + (Columns - 1) * Gap + 28f;
            float h = 56f + 14f + BagRowH + HeaderH + GridHeight(inv != null ? inv.BaseSlots : 12) + 44f;
            if (inv != null)
                for (int b = 0; b < HeroInventory.BagSlotCount; b++)
                    if (inv.WornBag(b) != null) h += 10f + HeaderH + GridHeight(inv.SectionSize(b));
            return new Vector2(w, h);
        }

        protected override void Start()
        {
            inv = Hero.Current != null ? Hero.Current.GetComponent<HeroInventory>() : FindFirstObjectByType<HeroInventory>();
            base.Start();
            inv.Changed += MarkDirty;
        }

        protected override void OnDestroy()
        {
            base.OnDestroy();
            if (inv != null) inv.Changed -= MarkDirty;
        }

        void MarkDirty() => dirty = true;

        string KeyNow()
        {
            if (inv == null) return "";
            var k = inv.Bag.Capacity.ToString();
            for (int b = 0; b < HeroInventory.BagSlotCount; b++) k += "|" + (inv.WornBag(b) != null ? inv.WornBag(b).Definition.id : "-");
            return k;
        }

        protected override void Build(RectTransform c)
        {
            content = c;
            for (int i = c.childCount - 1; i >= 0; i--) Destroy(c.GetChild(i).gameObject);
            layoutKey = KeyNow();
            if (Root != null) Root.sizeDelta = ComputeSize();
            float y = 0f;

            // bag slots row
            var cap = Label("Bags", c, "BAGS", 0f, y, 120f, 18f, MenuStyle.Gold, 13);
            cap.fontStyle = FontStyle.Bold;
            for (int b = 0; b < HeroInventory.BagSlotCount; b++)
            {
                var s = ItemSlotView.Create("Bag Slot " + b, c, SlotSize - 6f, "Bag " + (b + 1));
                ((RectTransform)s.transform).anchoredPosition = new Vector2(b * (SlotSize + Gap), -(y + 18f));
                int bi = b;
                s.Clicked += _ => inv.UnequipBag(bi);
                s.RightClicked += _ => inv.DropBag(bi);
                bagSlots[b] = s;
            }
            // quick slots (keys 1 / 2) on the right of the same row: drag a potion or food onto one
            float qx = (Columns - HeroInventory.QuickSlotCount) * (SlotSize + Gap);
            var qcap = Label("Quick", c, "QUICK", qx, y, 2f * (SlotSize + Gap), 18f, MenuStyle.Gold, 13);
            qcap.fontStyle = FontStyle.Bold;
            for (int q = 0; q < HeroInventory.QuickSlotCount; q++)
            {
                var s = ItemSlotView.Create("Quick Slot " + q, c, SlotSize - 6f, "Potion");
                ((RectTransform)s.transform).anchoredPosition = new Vector2(qx + q * (SlotSize + Gap), -(y + 18f));
                int qi = q;
                s.DropTarget = true;
                s.DroppedOn += (src, dst) => { if (src.Item != null && src.Index >= 0) inv.SetQuickFromBag(qi, src.Index); };
                s.Clicked += _ => inv.UseQuick(qi);
                s.RightClicked += _ => inv.ClearQuick(qi);
                s.SetKey(KeyBindings.Label(qi == 0 ? GameAction.QuickSlot1 : GameAction.QuickSlot2));
                quickSlots[q] = s;
            }
            float hx = 2f * (SlotSize + Gap) + 2f, hw = qx - hx - 6f;
            var hint = Label("Hint", c, "Click a bag to wear it.\nDrag potions or food to QUICK (they're kept there): keys 1 / 2. Right-click empties it.", hx, y + 12f, hw, SlotSize, new Color(0.85f, 0.8f, 0.7f, 0.8f), 12, TextAnchor.MiddleLeft);
            hint.horizontalOverflow = HorizontalWrapMode.Wrap;
            hint.resizeTextForBestFit = true; hint.resizeTextMinSize = 10; hint.resizeTextMaxSize = 12;
            y += BagRowH;

            slots = inv != null ? new ItemSlotView[inv.Bag.Capacity] : new ItemSlotView[0];
            y = Section(c, "YOUR PACK", "", 0, inv != null ? inv.BaseSlots : 0, y);
            if (inv != null)
                for (int b = 0; b < HeroInventory.BagSlotCount; b++)
                {
                    var bag = inv.WornBag(b);
                    if (bag == null) continue;
                    y += 10f;
                    y = Section(c, bag.Name.ToUpperInvariant(), Traits(bag.Definition), inv.SectionStart(b), inv.SectionSize(b), y);
                }

            gold = UIFactory.Text("Gold", c, "", 20, new Color(1f, 0.85f, 0.3f), TextAnchor.MiddleLeft);
            var gr = gold.rectTransform; gr.anchorMin = gr.anchorMax = new Vector2(0f, 0f); gr.pivot = new Vector2(0f, 0f);
            gr.anchoredPosition = new Vector2(2f, 0f); gr.sizeDelta = new Vector2(180f, 32f);
            weight = UIFactory.Text("Weight", c, "", 18, Color.white, TextAnchor.MiddleRight);
            var wr = weight.rectTransform; wr.anchorMin = wr.anchorMax = new Vector2(1f, 0f); wr.pivot = new Vector2(1f, 0f);
            wr.anchoredPosition = new Vector2(-2f, 0f); wr.sizeDelta = new Vector2(220f, 32f);
        }

        static string Traits(Items.ItemDefinition d)
        {
            var parts = new List<string>();
            if (d.bagNoGear) parts.Add("no weapons or armour");
            if (d.bagWeightFactor <= 0.001f) parts.Add("contents weigh nothing");
            else if (d.bagWeightFactor < 0.999f) parts.Add("contents weigh " + Mathf.RoundToInt(d.bagWeightFactor * 100f) + "%");
            if (d.bonuses != null)
                foreach (var bn in d.bonuses) if (bn.stat == Stats.Stat.CarryWeight) parts.Add("+" + bn.flat.ToString("0") + " kg carry limit");
            return string.Join(" · ", parts);
        }

        float Section(RectTransform c, string title, string traits, int start, int count, float y)
        {
            var t = Label("Section " + start, c, title, 0f, y, 220f, HeaderH, MenuStyle.Gold, 13, TextAnchor.MiddleLeft);
            t.fontStyle = FontStyle.Bold;
            if (!string.IsNullOrEmpty(traits))
                Label("Traits " + start, c, traits, 150f, y, Columns * (SlotSize + Gap) - 156f, HeaderH, new Color(0.8f, 0.85f, 0.95f, 0.85f), 12, TextAnchor.MiddleRight);
            y += HeaderH;
            for (int k = 0; k < count; k++)
            {
                int i = start + k;
                if (i >= slots.Length) break;
                var s = ItemSlotView.Create("Slot " + i, c, SlotSize);
                ((RectTransform)s.transform).anchoredPosition = new Vector2((k % Columns) * (SlotSize + Gap), -(y + (k / Columns) * (SlotSize + Gap)));
                int index = i;
                s.Clicked += _ => { if (CtrlHeld) inv.MoveToNextSection(index); else inv.UseOrEquip(index); };
                s.RightClicked += _ => inv.DropAt(index);
                s.Draggable = true; s.Index = index;
                s.DroppedOn += (src, dst) => inv.MoveSlot(src.Index, dst.Index);
                slots[i] = s;
            }
            return y + GridHeight(count);
        }

        static bool CtrlHeld => Keyboard.current != null && (Keyboard.current.leftCtrlKey.isPressed || Keyboard.current.rightCtrlKey.isPressed);

        static Text Label(string name, RectTransform parent, string text, float x, float y, float w, float h, Color color, int size, TextAnchor align = TextAnchor.LowerLeft)
        {
            var t = UIFactory.Text(name, parent, text, size, color, align);
            UIFactory.TopLeft(t.rectTransform, x, y, w, h);
            return t;
        }

        protected override void Update()
        {
            base.Update();
            if (IsOpen && dirty) Refresh();
        }

        protected override void Refresh()
        {
            dirty = false;
            if (inv == null) return;
            if (KeyNow() != layoutKey) Build(content);
            for (int i = 0; i < slots.Length; i++) if (slots[i] != null) slots[i].Set(inv.Bag[i]);
            for (int b = 0; b < bagSlots.Length; b++) if (bagSlots[b] != null) bagSlots[b].Set(inv.WornBag(b));
            for (int q = 0; q < quickSlots.Length; q++)
                if (quickSlots[q] != null) { var d = inv.QuickItem(q); int n = inv.QuickCount(q); quickSlots[q].ShowStock(n > 0 ? d : null, n); }   // nothing left: no icon
            gold.text = inv.Bag.Gold + " gold";
            float w = inv.CarriedWeight, lim = inv.WeightLimit;
            weight.text = $"{w:0.#} / {lim:0} kg";
            weight.color = w > lim ? new Color(1f, 0.4f, 0.35f) : Color.white;
        }
    }
}
