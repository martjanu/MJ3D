using System.Collections.Generic;
using Ashvale.Core;
using Ashvale.Economy;
using Ashvale.Items;
using Ashvale.Player;
using Ashvale.World;
using UnityEngine;
using UnityEngine.UI;

namespace Ashvale.UI
{
    /// <summary>
    /// Shop screen opened from a shop counter: the shop's stock (click = buy one) and the hero's bag
    /// (click = sell one). Hovering shows the price. The blacksmith also has a Repair &amp; upgrade page.
    /// </summary>
    public class ShopWindow : GameWindow
    {
        const int Columns = 6, StockSlots = 24, RepairRows = 9;
        const float Slot = 56f, Gap = 6f, RightX = 440f, GridY = 30f;

        ShopDefinition def;
        ShopState state;
        ServicePoint counter;
        HeroTrading trading;
        HeroInventory inv;

        ItemSlotView[] stockSlots, bagSlots;
        Text stockTitle, bagTitle, info, gold, greeting;
        Button tradeTab, repairTab, repairAll;
        RectTransform tradePage, repairPage;
        Text[] rowLabels;
        Button[] rowRepair, rowUpgrade;
        Text[] rowRepairLabel, rowUpgradeLabel;
        readonly List<ItemInstance> rowItems = new List<ItemInstance>();
        readonly List<int> sellIndex = new List<int>();
        bool repairMode, dirty;

        protected override string WindowTitle => "Shop";
        protected override Vector2 Anchor => new Vector2(0.5f, 0.5f);
        protected override Vector2 Position => new Vector2(0f, 30f);
        protected override Vector2 Size => new Vector2(840f, 520f);

        void OnEnable() => EventBus.Subscribe<ServiceRequestedEvent>(OnRequested);
        void OnDisable() => EventBus.Unsubscribe<ServiceRequestedEvent>(OnRequested);

        protected override void Start()
        {
            base.Start();
            BindHero();
        }

        void BindHero()
        {
            var hero = Hero.Current;
            if (hero == null || (trading != null && inv != null)) return;
            trading = hero.GetComponent<HeroTrading>();
            inv = hero.GetComponent<HeroInventory>();
            if (inv != null) inv.Changed += MarkDirty;
        }

        protected override void OnDestroy()
        {
            base.OnDestroy();
            if (Current == this) Current = null;
            HeroTrading.ShopMarkup = 1f;
            if (inv != null) inv.Changed -= MarkDirty;
        }

        void MarkDirty() => dirty = true;

        protected override void Build(RectTransform content)
        {
            greeting = UIFactory.Text("Greeting", content, "", 15, new Color(0.9f, 0.86f, 0.78f), TextAnchor.UpperLeft);
            UIFactory.TopLeft(greeting.rectTransform, 2f, 0f, 590f, 26f);
            UIFactory.FitInside(greeting, 10);   // (a long greeting ran on under the Trade tab)
            tradeTab = UIFactory.Button("Trade Tab", content, "Trade", 15, () => SetMode(false));
            UIFactory.TopLeft((RectTransform)tradeTab.transform, 600f, -2f, 90f, 26f);
            repairTab = UIFactory.Button("Repair Tab", content, "Repair & upgrade", 15, () => SetMode(true));
            UIFactory.TopLeft((RectTransform)repairTab.transform, 696f, -2f, 116f, 26f);
            UIFactory.FitInside(tradeTab.GetComponentInChildren<Text>(), 10);
            UIFactory.FitInside(repairTab.GetComponentInChildren<Text>(), 10);   // ("Repair & upgrade" ran over its edges)

            // ---- trade page ----
            tradePage = UIFactory.Rect("Trade", content, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, -GridY), new Vector2(812f, 380f));
            stockTitle = UIFactory.Text("Stock Title", tradePage, "", 15, new Color(1f, 0.92f, 0.75f), TextAnchor.MiddleLeft);
            UIFactory.TopLeft(stockTitle.rectTransform, 0f, 0f, 380f, 22f);
            bagTitle = UIFactory.Text("Bag Title", tradePage, "Your bag: click to sell one", 15, new Color(1f, 0.92f, 0.75f), TextAnchor.MiddleLeft);
            UIFactory.TopLeft(bagTitle.rectTransform, RightX, 0f, 380f, 22f);

            stockSlots = new ItemSlotView[StockSlots];
            for (int i = 0; i < StockSlots; i++)
            {
                var s = ItemSlotView.Create("Stock " + i, tradePage, Slot);
                ((RectTransform)s.transform).anchoredPosition = new Vector2((i % Columns) * (Slot + Gap), -26f - (i / Columns) * (Slot + Gap));
                int idx = i;
                s.Clicked += _ => Buy(idx);
                s.Hovered += _ => HoverStock(idx);
                stockSlots[i] = s;
            }
            BindHero();
            EnsureBagSlots();

            // ---- repair page ----
            repairPage = UIFactory.Rect("Repair", content, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, -GridY), new Vector2(812f, 380f));
            rowLabels = new Text[RepairRows];
            rowRepair = new Button[RepairRows]; rowUpgrade = new Button[RepairRows];
            rowRepairLabel = new Text[RepairRows]; rowUpgradeLabel = new Text[RepairRows];
            for (int i = 0; i < RepairRows; i++)
            {
                int idx = i;
                float y = i * 38f;
                rowLabels[i] = UIFactory.Text("Row " + i, repairPage, "", 15, Color.white, TextAnchor.MiddleLeft);
                UIFactory.TopLeft(rowLabels[i].rectTransform, 4f, y, 330f, 32f);
                rowRepair[i] = UIFactory.Button("Repair " + i, repairPage, "", 14, () => RepairRow(idx));
                UIFactory.TopLeft((RectTransform)rowRepair[i].transform, 340f, y, 150f, 32f);
                rowRepairLabel[i] = rowRepair[i].GetComponentInChildren<Text>();
                rowUpgrade[i] = UIFactory.Button("Upgrade " + i, repairPage, "", 14, () => UpgradeRow(idx));
                UIFactory.TopLeft((RectTransform)rowUpgrade[i].transform, 498f, y, 314f, 32f);
                rowUpgradeLabel[i] = rowUpgrade[i].GetComponentInChildren<Text>();
            }
            repairAll = UIFactory.Button("Repair All", repairPage, "", 15, () => { if (trading.RepairAll()) Refresh(); });
            UIFactory.TopLeft((RectTransform)repairAll.transform, 340f, RepairRows * 38f + 4f, 472f, 34f);

            info = UIFactory.Text("Info", content, "", 16, new Color(1f, 0.92f, 0.75f), TextAnchor.MiddleLeft);
            UIFactory.TopLeft(info.rectTransform, 2f, 404f, 630f, 44f);
            UIFactory.FitInside(info, 11);   // (a price with the loan hint ran on over the gold, out of the window)
            gold = UIFactory.Text("Gold", content, "", 17, new Color(1f, 0.85f, 0.3f), TextAnchor.MiddleRight);
            UIFactory.TopLeft(gold.rectTransform, 640f, 420f, 172f, 26f);
        }

        void OnRequested(ServiceRequestedEvent e)
        {
            if (e.serviceId == null || !e.serviceId.StartsWith("shop_")) return;
            if (!Services.TryGet(out GameDatabase db)) return;
            var shop = db.FindShop(e.serviceId);
            var session = GameSession.Current;
            BindHero();
            if (shop == null || session == null || trading == null) return;
            def = shop;
            HeroTrading.ShopMarkup = Mathf.Max(1f, def.buyMarkup);
            counter = e.point;
            openedAt = Hero.Current != null ? Hero.Current.transform.position : Vector3.zero;   // opened by talking to the keeper: no counter
            state = session.GetShop(def, trading.Config.maxShopStock);
            repairMode = false;
            Open();
        }

        /// <summary>The shop open now, if any: the item tooltip asks it for the real price (<see cref="PriceLine"/>).</summary>
        public static ShopWindow Current { get; private set; }

        /// <summary>
        /// What the tooltip says the thing costs here, in place of its bare value (the user, 2026-11-18: "wood's buy and
        /// sell prices are the same"; the tooltip showed the one value on the shelf and in the bag alike): on the shelf
        /// the price to buy it, in the bag what the keeper gives for it, or that he doesn't buy it. Null: not his business.
        /// </summary>
        public string PriceLine(ItemInstance it)
        {
            if (!IsOpen || it == null || def == null || trading == null) return null;
            if (state != null && state.Items.Contains(it)) return "Buy for " + trading.BuyLabel(it);
            if (inv == null || inv.Bag.IndexOf(it) < 0) return null;
            if (!def.Buys(it.Definition)) return def.keeper + " doesn't buy it";
            return "Sells for " + trading.SellLabel(it) + (it.Count > 1 ? " each" : "");
        }

        public override void Close() { base.Close(); if (Current == this) Current = null; HeroTrading.ShopMarkup = 1f; }

        public override void Open()
        {
            base.Open();
            Current = this;
            var bagWindow = FindFirstObjectByType<InventoryWindow>();
            if (bagWindow != null) bagWindow.Close();   // the shop shows the bag itself
        }

        Vector3 openedAt;
        /// <summary>How far you may wander from the counter (or from where you spoke to the keeper) before the shop closes.</summary>
        const float WalkAway = 2.5f, TalkedAway = 4f;

        void SetMode(bool repair) { repairMode = repair; Refresh(); }

        protected override void Update()
        {
            base.Update();
            if (!IsOpen) return;
            var hero = Hero.Current;
            if (hero != null && (counter != null
                    ? Ashvale.Interaction.PlayerInteraction.Distance(hero.transform.position, counter.transform.position) > counter.InteractRange + WalkAway
                    : Ashvale.Interaction.PlayerInteraction.Distance(hero.transform.position, openedAt) > TalkedAway))
            { Close(); return; }
            if (dirty) Refresh();
        }

        protected override void Refresh()
        {
            dirty = false;
            if (def == null || state == null || inv == null || stockSlots == null) return;
            Title.text = def.shopName;
            greeting.text = def.keeper + ": \"" + def.greeting + "\"";
            bool canRepair = def.repairs;
            tradeTab.gameObject.SetActive(canRepair);
            repairTab.gameObject.SetActive(canRepair);
            if (!canRepair) repairMode = false;
            tradePage.gameObject.SetActive(!repairMode);
            repairPage.gameObject.SetActive(repairMode);
            gold.text = inv.Bag.Gold + " gold";

            if (!repairMode)
            {
                Economy.HeroTrading.SnappedUp(state);   // what's too rare for your luck is never still on the shelf
                stockTitle.text = def.keeper + "'s wares: click to buy one";
                for (int i = 0; i < stockSlots.Length; i++) stockSlots[i].Set(i < state.Items.Count ? state.Items[i] : null);
                EnsureBagSlots();
                for (int i = 0; i < bagSlots.Length; i++) { int bi = BagIndex(i); bagSlots[i].Set(bi >= 0 ? inv.Bag[bi] : null); }
                return;
            }

            rowItems.Clear();
            foreach (var it in inv.AllItems())
                if (((it.Definition.Breakable && !it.Definition.refillable) || Pricing.CanUpgrade(it)) && rowItems.Count < RepairRows) rowItems.Add(it);
            for (int i = 0; i < RepairRows; i++)
            {
                bool used = i < rowItems.Count;
                rowLabels[i].gameObject.SetActive(used);
                rowRepair[i].gameObject.SetActive(used);
                rowUpgrade[i].gameObject.SetActive(used);
                if (!used) continue;
                var it = rowItems[i];
                rowLabels[i].text = it.Name + (it.Definition.Breakable ? "  (" + Mathf.RoundToInt(it.Durability01 * 100f) + "%)" : "");
                rowLabels[i].color = it.NameColor;
                int cost = trading.RepairCost(it);
                rowRepairLabel[i].text = cost > 0 ? "Repair " + CityTax.BuyLabel(trading.RepairBase(it), CityTax.WorksTax) : "Not damaged";
                rowRepair[i].interactable = cost > 0 && inv.Bag.Gold >= cost;
                string blocked = trading.UpgradeBlocked(it, out var tier, out int g);
                bool atMax = !Pricing.NextUpgrade(trading.Config, it, out _, out _, trading.PriceFactor);
                rowUpgradeLabel[i].text = atMax ? (Pricing.CanUpgrade(it) ? "Fully upgraded" : "Can't be upgraded")
                                                : "Upgrade to +" + (it.Upgrade + 1) + ": " + g + " g" + (CityTax.Active ? " incl. " + CityTax.WorksTax.name : "") + Materials(tier);
                rowUpgrade[i].interactable = blocked == null;
            }
            int all = trading.RepairAllCost();
            repairAll.GetComponentInChildren<Text>().text = all > 0 ? "Repair everything (" + all + " g" + (CityTax.Active ? " incl. " + CityTax.WorksTax.name : "") + ")" : "Nothing needs repairing";
            repairAll.interactable = all > 0 && inv.Bag.Gold >= all;
            info.text = "Upgrades add 10% damage or armor per level and need materials from the dungeon.";
        }

        static string Materials(UpgradeTier tier)
        {
            if (tier.materials == null || tier.materials.Length == 0) return "";
            var sb = new System.Text.StringBuilder();
            foreach (var m in tier.materials) if (m.item != null) sb.Append(", ").Append(m.count).Append(' ').Append(m.item.displayName);
            return sb.ToString();
        }

        /// <summary>
        /// Only what this shop will buy, packed together (pack + every worn bag): the alchemist doesn't list your
        /// sword, the smith doesn't list your herbs. <see cref="sellIndex"/> maps each shown slot to its inventory slot.
        /// Rebuilt when the count changes; the grid shrinks to fit the panel.
        /// </summary>
        void EnsureBagSlots()
        {
            if (tradePage == null) return;
            sellIndex.Clear();
            if (inv != null && def != null)
                for (int i = 0; i < inv.Bag.Capacity; i++)
                {
                    var it = inv.Bag[i];
                    if (it != null && def.Buys(it.Definition)) sellIndex.Add(i);
                }
            int count = Mathf.Max(12, sellIndex.Count);
            if (bagSlots == null || bagSlots.Length != count)
            {
                if (bagSlots != null) foreach (var old in bagSlots) if (old != null) Destroy(old.gameObject);
                const float width = 812f - RightX, height = 380f - 26f;
                int cols = Columns; float size = Slot;
                for (int c = Columns; c <= 12; c++)
                {
                    cols = c;
                    size = Mathf.Min(Slot, (width - Gap * (c - 1)) / c);
                    int rows = Mathf.CeilToInt(count / (float)c);
                    if (rows * (size + Gap) - Gap <= height) break;
                }
                bagSlots = new ItemSlotView[count];
                for (int i = 0; i < count; i++)
                {
                    var s = ItemSlotView.Create("Sell " + i, tradePage, size);
                    ((RectTransform)s.transform).anchoredPosition = new Vector2(RightX + (i % cols) * (size + Gap), -26f - (i / cols) * (size + Gap));
                    int idx = i;
                    s.Clicked += _ => Sell(idx);
                    s.Hovered += _ => HoverBag(idx);
                    bagSlots[i] = s;
                }
            }
            if (bagTitle != null)
                bagTitle.text = def == null ? "" : sellIndex.Count == 0 ? "Nothing you carry interests " + def.keeper + "." : def.keeper + " will buy these: click to sell one";
        }

        int BagIndex(int shown) => shown >= 0 && shown < sellIndex.Count ? sellIndex[shown] : -1;

        // ---------------- actions ----------------

        void Buy(int index)
        {
            if (state == null || index >= state.Items.Count) return;
            var bought = state.Items[index] != null ? state.Items[index].Definition : null;
            if (trading.Buy(state, index)) { Audio.AudioDirector.Play(Audio.WindowSounds.ForItem(bought), 0.8f); Refresh(); HoverStock(index); }
            else Audio.AudioDirector.Play(Audio.SfxKind.Refuse, 0.7f);   // not enough gold (or no room)
        }

        void Sell(int shown)
        {
            int bagIndex = BagIndex(shown);
            if (bagIndex < 0 || inv.Bag[bagIndex] == null) return;
            if (trading.Sell(def, state, bagIndex)) { Refresh(); HoverBag(shown); }
        }

        void RepairRow(int i) { if (i < rowItems.Count && trading.Repair(rowItems[i])) { Audio.AudioDirector.Play(Audio.SfxKind.Repair, 0.8f); Refresh(); } else Audio.AudioDirector.Play(Audio.SfxKind.Refuse, 0.7f); }
        void UpgradeRow(int i) { if (i < rowItems.Count && trading.UpgradeItem(rowItems[i])) { Audio.AudioDirector.Play(Audio.SfxKind.Repair, 0.9f, 0.85f); Refresh(); } else Audio.AudioDirector.Play(Audio.SfxKind.Refuse, 0.7f); }

        void HoverStock(int i)
        {
            if (state == null || i >= state.Items.Count) { info.text = ""; return; }
            var it = state.Items[i];
            int price = trading.BuyPrice(it);
            bool afford = inv.Bag.Gold >= price;
            info.text = it.Name + ": buy for " + trading.BuyLabel(it) + (afford ? "" : "  (not enough gold)" + Mountain.EmberfallLoans.Hint());
            info.color = afford ? new Color(1f, 0.92f, 0.75f) : new Color(1f, 0.5f, 0.45f);
        }

        void HoverBag(int i)
        {
            int bi = BagIndex(i);
            var it = bi >= 0 ? inv.Bag[bi] : null;
            if (it == null) { info.text = ""; return; }
            bool buys = def.Buys(it.Definition);
            info.text = buys ? it.Name + ": sell for " + trading.SellLabel(it) : def.keeper + " doesn't buy " + it.Name + ".";
            info.color = buys ? new Color(1f, 0.92f, 0.75f) : new Color(1f, 0.5f, 0.45f);
        }
    }
}
