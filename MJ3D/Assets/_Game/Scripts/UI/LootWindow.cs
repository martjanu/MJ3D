using System.Collections.Generic;
using Ashvale.Core;
using Ashvale.Interaction;
using Ashvale.Player;
using UnityEngine;
using UnityEngine.UI;

namespace Ashvale.UI
{
    /// <summary>
    /// Loot window opened by right-clicking a corpse: gold + item rows (click to take one entry) and
    /// Take all. Closes when emptied or when the hero walks away.
    /// </summary>
    public class LootWindow : GameWindow
    {
        const int MaxRows = 8;
        const float RowH = 56f;

        class Row { public RectTransform root; public ItemSlotView slot; public Text name; public Button button; }

        HeroInventory inv;
        Corpse corpse;
        readonly List<Row> rows = new List<Row>();
        Row goldRow;
        Text emptyText;
        Button takeAll;

        protected override string WindowTitle => "Loot";
        protected override Vector2 Anchor => new Vector2(0.5f, 0.5f);
        protected override Vector2 Position => new Vector2(-330f, 60f);
        protected override Vector2 Size => new Vector2(360f, 52f + (MaxRows + 1) * RowH + 70f);

        void OnEnable() => EventBus.Subscribe<OpenLootEvent>(OnOpenLoot);
        void OnDisable() => EventBus.Unsubscribe<OpenLootEvent>(OnOpenLoot);

        protected override void Start()
        {
            inv = FindFirstObjectByType<HeroInventory>();
            base.Start();
        }

        void OnOpenLoot(OpenLootEvent e)
        {
            if (Root == null) return;
            if (corpse != null) corpse.Changed -= Refresh;
            corpse = e.corpse;
            corpse.Changed += Refresh;
            Title.text = corpse.Title;
            Open();
        }

        public override void Close()
        {
            base.Close();
            if (corpse != null) corpse.Changed -= Refresh;
            corpse = null;
        }

        protected override void Build(RectTransform c)
        {
            goldRow = MakeRow(c, 0);
            goldRow.slot.Set(null);
            goldRow.button.onClick.AddListener(() => { if (corpse != null) corpse.TakeGold(inv); });
            for (int i = 0; i < MaxRows; i++)
            {
                var r = MakeRow(c, i + 1);
                int index = i;
                r.button.onClick.AddListener(() => Take(index));
                r.slot.Clicked += _ => Take(index);
                rows.Add(r);
            }
            emptyText = UIFactory.Text("Empty", c, "Nothing left", 18, new Color(1f, 1f, 1f, 0.5f));
            UIFactory.TopLeft(emptyText.rectTransform, 0f, 0f, 332f, RowH);

            takeAll = UIFactory.Button("Take all", c, "Take all", 20, TakeAll);
            var tr = (RectTransform)takeAll.transform;
            tr.anchorMin = tr.anchorMax = new Vector2(0.5f, 0f); tr.pivot = new Vector2(0.5f, 0f);
            tr.anchoredPosition = new Vector2(0f, 2f); tr.sizeDelta = new Vector2(200f, 44f);
        }

        Row MakeRow(RectTransform c, int i)
        {
            var r = new Row();
            r.root = UIFactory.TopLeft(UIFactory.Rect("Row " + i, c, Vector2.zero, Vector2.zero, Vector2.zero, Vector2.zero), 0f, i * RowH, 332f, RowH - 6f);
            var bg = UIFactory.Image("Back", r.root, new Color(1f, 1f, 1f, 0.04f), true);
            UIFactory.Fill(bg.rectTransform);
            r.button = bg.gameObject.AddComponent<Button>();
            r.slot = ItemSlotView.Create("Slot", r.root, RowH - 6f);
            r.name = UIFactory.Text("Name", r.root, "", 18, Color.white, TextAnchor.MiddleLeft);
            var nr = r.name.rectTransform;
            nr.anchorMin = Vector2.zero; nr.anchorMax = Vector2.one; nr.offsetMin = new Vector2(RowH + 4f, 0f); nr.offsetMax = Vector2.zero;
            return r;
        }

        void Take(int index) { if (corpse != null && corpse.TakeItem(index, inv) && corpse.IsEmpty) Close(); }

        void TakeAll() { if (corpse != null && corpse.TakeAll(inv)) Close(); }

        protected override void Update()
        {
            base.Update();
            if (!IsOpen) return;
            var hero = Hero.Current;
            if (corpse == null || hero == null || !hero.IsAlive ||
                PlayerInteraction.Distance(hero.transform.position, corpse.InteractPoint) > corpse.InteractRange + 1.5f)
                Close();
        }

        protected override void Refresh()
        {
            if (corpse == null || rows.Count == 0) return;
            int row = 0;
            bool hasGold = corpse.Gold > 0;
            goldRow.root.gameObject.SetActive(hasGold);
            if (hasGold)
            {
                goldRow.name.text = corpse.Gold + " gold";
                goldRow.name.color = new Color(1f, 0.85f, 0.3f);
                row = 1;
            }
            var items = corpse.Items;
            for (int i = 0; i < rows.Count; i++)
            {
                var r = rows[i];
                bool show = i < items.Count;
                r.root.gameObject.SetActive(show);
                if (!show) continue;
                UIFactory.TopLeft(r.root, 0f, (row + i) * RowH, 332f, RowH - 6f);
                var it = items[i];
                r.slot.Set(it);
                r.name.text = it.Count > 1 ? $"{it.Name}  x{it.Count}" : it.Name;
                r.name.color = it.NameColor;
            }
            emptyText.enabled = corpse.IsEmpty;
            takeAll.gameObject.SetActive(!corpse.IsEmpty);
            // Fit the window to its rows (title 52 + rows + Take all button 70).
            int shown = Mathf.Max(1, row + Mathf.Min(items.Count, rows.Count));
            Root.sizeDelta = new Vector2(Size.x, 52f + shown * RowH + 70f);
        }
    }
}
