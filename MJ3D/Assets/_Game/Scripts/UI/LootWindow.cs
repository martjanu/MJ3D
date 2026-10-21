using System.Collections.Generic;
using Ashvale.Core;
using Ashvale.Interaction;
using Ashvale.Player;
using UnityEngine;
using UnityEngine.UI;

namespace Ashvale.UI
{
    /// <summary>
    /// Loot window opened by right-clicking a corpse. Bodies lying on top of each other are looted together:
    /// every non-empty corpse within <see cref="GatherRadius"/> of the clicked one is merged into one list
    /// (gold summed, item rows from all of them). Click a row to take it, or Take all. Closes when everything
    /// is empty or the hero walks away.
    /// </summary>
    public class LootWindow : GameWindow
    {
        const int MaxRows = 10;
        const float RowH = 56f;
        const float GatherRadius = 2.6f;

        class Row { public RectTransform root; public ItemSlotView slot; public Text name; public Button button; }
        struct Entry { public Corpse corpse; public int index; }

        HeroInventory inv;
        Corpse anchor;
        readonly List<Corpse> corpses = new List<Corpse>();
        readonly List<Entry> entries = new List<Entry>();
        readonly List<Row> rows = new List<Row>();
        readonly Collider[] overlap = new Collider[32];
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
            if (Root == null || e.corpse == null) return;
            Unhook();
            anchor = e.corpse;
            Gather(anchor);
            foreach (var c in corpses) c.Changed += Refresh;
            Title.text = corpses.Count > 1 ? corpses.Count + " bodies" : anchor.Title;
            Open();
        }

        /// <summary>The clicked corpse first, then every other non-empty corpse lying close to it.</summary>
        void Gather(Corpse clicked)
        {
            corpses.Clear();
            corpses.Add(clicked);
            if (clicked.IsContainer) return;
            int n = Physics.OverlapSphereNonAlloc(clicked.transform.position, GatherRadius, overlap, ~0, QueryTriggerInteraction.Collide);
            for (int i = 0; i < n; i++)
            {
                var c = overlap[i].GetComponentInParent<Corpse>();
                if (c == null || c.IsEmpty || c.IsContainer || corpses.Contains(c)) continue;
                corpses.Add(c);
            }
        }

        void Unhook()
        {
            foreach (var c in corpses) if (c != null) c.Changed -= Refresh;
            corpses.Clear();
        }

        public override void Close()
        {
            base.Close();
            Unhook();
            anchor = null;
        }

        protected override void Build(RectTransform c)
        {
            goldRow = MakeRow(c, 0);
            goldRow.slot.SetIcon(Resources.Load<Sprite>("Icons/item_gold"), new Color(1f, 0.82f, 0.3f));
            goldRow.button.onClick.AddListener(TakeGold);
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

        bool AllEmpty { get { foreach (var c in corpses) if (c != null && !c.IsEmpty) return false; return true; } }
        int TotalGold { get { int g = 0; foreach (var c in corpses) if (c != null) g += c.Gold; return g; } }

        void TakeGold() { foreach (var c in corpses.ToArray()) if (c != null) c.TakeGold(inv); if (AllEmpty) Close(); }

        void Take(int row)
        {
            if (row < 0 || row >= entries.Count) return;
            var e = entries[row];
            if (e.corpse != null && e.corpse.TakeItem(e.index, inv) && AllEmpty) Close();
        }

        void TakeAll()
        {
            foreach (var c in corpses.ToArray()) if (c != null) c.TakeAll(inv);
            if (AllEmpty) Close();
        }

        protected override void Update()
        {
            base.Update();
            if (!IsOpen) return;
            var hero = Hero.Current;
            if (anchor == null || hero == null || !hero.IsAlive ||
                PlayerInteraction.Distance(hero.transform.position, anchor.InteractPoint) > anchor.InteractRange + 1.5f)
                Close();
        }

        protected override void Refresh()
        {
            if (anchor == null || rows.Count == 0) return;
            int row = 0;
            int gold = TotalGold;
            goldRow.root.gameObject.SetActive(gold > 0);
            if (gold > 0)
            {
                goldRow.name.text = gold + " gold";
                goldRow.name.color = new Color(1f, 0.85f, 0.3f);
                row = 1;
            }
            entries.Clear();
            foreach (var c in corpses)
            {
                if (c == null) continue;
                for (int i = 0; i < c.Items.Count; i++) entries.Add(new Entry { corpse = c, index = i });
            }
            for (int i = 0; i < rows.Count; i++)
            {
                var r = rows[i];
                bool show = i < entries.Count;
                r.root.gameObject.SetActive(show);
                if (!show) continue;
                UIFactory.TopLeft(r.root, 0f, (row + i) * RowH, 332f, RowH - 6f);
                var it = entries[i].corpse.Items[entries[i].index];
                r.slot.Set(it);
                r.name.text = it.Count > 1 ? $"{it.Name}  x{it.Count}" : it.Name;
                r.name.color = it.NameColor;
            }
            bool empty = AllEmpty;
            emptyText.enabled = empty;
            takeAll.gameObject.SetActive(!empty);
            int shown = Mathf.Max(1, row + Mathf.Min(entries.Count, rows.Count));
            Root.sizeDelta = new Vector2(Size.x, 52f + shown * RowH + 70f);
        }
    }
}
