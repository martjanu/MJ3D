using Ashvale.Core;
using Ashvale.Player;
using UnityEngine;
using UnityEngine.UI;

namespace Ashvale.UI
{
    /// <summary>Bag grid (key A): left click equips or uses, right click drops the stack, hover shows details. Shows gold and weight.</summary>
    public class InventoryWindow : GameWindow
    {
        const int Columns = 6;
        const float SlotSize = 64f, Gap = 6f;

        HeroInventory inv;
        ItemSlotView[] slots;
        Text gold, weight;
        bool dirty;

        protected override string WindowTitle => "Inventory";
        protected override Vector2 Anchor => new Vector2(1f, 0.5f);
        protected override Vector2 Position => new Vector2(-24f, 40f);
        protected override Vector2 Size
        {
            get
            {
                int rows = Mathf.CeilToInt(Capacity / (float)Columns);
                return new Vector2(Columns * SlotSize + (Columns - 1) * Gap + 28f, rows * SlotSize + (rows - 1) * Gap + 52f + 14f + 44f);
            }
        }
        protected override bool TogglePressed => GameInput.InventoryPressed;

        int Capacity => inv != null ? inv.Bag.Capacity : 30;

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

        protected override void Build(RectTransform content)
        {
            slots = new ItemSlotView[Capacity];
            for (int i = 0; i < slots.Length; i++)
            {
                var s = ItemSlotView.Create("Slot " + i, content, SlotSize);
                ((RectTransform)s.transform).anchoredPosition = new Vector2((i % Columns) * (SlotSize + Gap), -(i / Columns) * (SlotSize + Gap));
                int index = i;
                s.Clicked += _ => inv.UseOrEquip(index);
                s.RightClicked += _ => inv.DropAt(index);
                slots[i] = s;
            }
            gold = UIFactory.Text("Gold", content, "", 20, new Color(1f, 0.85f, 0.3f), TextAnchor.MiddleLeft);
            var gr = gold.rectTransform; gr.anchorMin = gr.anchorMax = new Vector2(0f, 0f); gr.pivot = new Vector2(0f, 0f);
            gr.anchoredPosition = new Vector2(2f, 0f); gr.sizeDelta = new Vector2(180f, 32f);
            weight = UIFactory.Text("Weight", content, "", 18, Color.white, TextAnchor.MiddleRight);
            var wr = weight.rectTransform; wr.anchorMin = wr.anchorMax = new Vector2(1f, 0f); wr.pivot = new Vector2(1f, 0f);
            wr.anchoredPosition = new Vector2(-2f, 0f); wr.sizeDelta = new Vector2(220f, 32f);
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
            for (int i = 0; i < slots.Length; i++) slots[i].Set(inv.Bag[i]);
            gold.text = inv.Bag.Gold + " gold";
            float w = inv.CarriedWeight, lim = inv.WeightLimit;
            weight.text = $"{w:0.#} / {lim:0} kg";
            weight.color = w > lim ? new Color(1f, 0.4f, 0.35f) : Color.white;
        }
    }
}
