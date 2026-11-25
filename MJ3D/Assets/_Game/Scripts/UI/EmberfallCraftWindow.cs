using System.Collections.Generic;
using Ashvale.Core;
using Ashvale.Items;
using Ashvale.Mountain;
using Ashvale.Player;
using Ashvale.World;
using UnityEngine;
using UnityEngine.UI;

namespace Ashvale.UI
{
    /// <summary>
    /// Chapter VIII: an Emberfall craftsperson's window (<see cref="EmberfallCrafts"/>). On the left what they make, on the
    /// right the chosen thing: what it takes, what you have, the fee for the work, and Make. Below, what they buy and for
    /// how much: Sell one, or Sell all. Service "c8_craft_&lt;who&gt;"; closes if you walk off.
    /// </summary>
    public class EmberfallCraftWindow : GameWindow
    {
        const float W = 820f, H = 600f, ListW = 250f;   // (600 since 2026-11-19: three rows of things they buy, and the line under them)

        readonly List<Button> listButtons = new List<Button>();
        readonly List<ItemSlotView> needSlots = new List<ItemSlotView>();
        readonly List<Text> needTexts = new List<Text>();
        readonly List<Button> sellButtons = new List<Button>();
        RectTransform listRoot, detail, sellRoot;
        ItemSlotView resultSlot;
        Text title, line, fee, info;
        Button make;
        string who = EmberfallCrafts.Furrier;
        List<EmberfallCrafts.Recipe> recipes = new List<EmberfallCrafts.Recipe>();
        int selected;
        HeroInventory inv;
        Vector3 openedAt;

        protected override string WindowTitle => "Emberfall";
        protected override Vector2 Anchor => new Vector2(0.5f, 0.5f);
        protected override Vector2 Position => new Vector2(0f, 30f);
        protected override Vector2 Size => new Vector2(W, H);

        /// <summary>The window exists once in any scene that has craftspeople (the Greyspine builds it).</summary>
        public static void Ensure(GameObject host) { if (FindFirstObjectByType<EmberfallCraftWindow>() == null) host.AddComponent<EmberfallCraftWindow>(); }

        void OnEnable() => EventBus.Subscribe<ServiceRequestedEvent>(OnRequested);
        void OnDisable() => EventBus.Unsubscribe<ServiceRequestedEvent>(OnRequested);

        void OnRequested(ServiceRequestedEvent e)
        {
            if (e.serviceId == null || !e.serviceId.StartsWith(EmberfallCrafts.ServicePrefix)) return;
            var h = Hero.Current;
            if (h == null) return;
            who = e.serviceId.Substring(EmberfallCrafts.ServicePrefix.Length);
            inv = h.GetComponent<HeroInventory>();
            openedAt = h.transform.position;
            recipes = EmberfallCrafts.For(who);
            selected = 0;
            Open();
        }

        public override void Open()
        {
            base.Open();
            if (Title != null) Title.text = EmberfallCrafts.Name(who);
            Say("", false);
        }

        protected override void Build(RectTransform content)
        {
            var hint = UIFactory.Text("Hint", content, "Bring what a thing is made of, and pay for the work. What's missing shows in red.", 15, new Color(0.9f, 0.86f, 0.78f), TextAnchor.UpperLeft);
            UIFactory.TopLeft(hint.rectTransform, 2f, 0f, W - 40f, 24f);
            listRoot = UIFactory.Rect("List", content, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, -32f), new Vector2(ListW, 300f));
            detail = UIFactory.Rect("Detail", content, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(ListW + 28f, -32f), new Vector2(W - ListW - 60f, 300f));
            resultSlot = ItemSlotView.Create("Result", detail, 64f);
            ((RectTransform)resultSlot.transform).anchoredPosition = Vector2.zero;
            title = UIFactory.Text("Title", detail, "", 20, MenuStyle.TextBright, TextAnchor.MiddleLeft);
            if (MenuStyle.Display != null) title.font = MenuStyle.Display;
            UIFactory.TopLeft(title.rectTransform, 76f, 4f, 420f, 28f);
            line = UIFactory.Text("Line", detail, "", 15, new Color(0.88f, 0.84f, 0.76f), TextAnchor.UpperLeft);
            line.horizontalOverflow = HorizontalWrapMode.Wrap;
            UIFactory.TopLeft(line.rectTransform, 76f, 34f, 430f, 60f);
            for (int i = 0; i < 3; i++)
            {
                var s = ItemSlotView.Create("Need " + i, detail, 44f);
                ((RectTransform)s.transform).anchoredPosition = new Vector2(0f, -(104f + i * 50f));
                needSlots.Add(s);
                var t = UIFactory.Text("Need Text " + i, detail, "", 16, Color.white, TextAnchor.MiddleLeft);
                UIFactory.TopLeft(t.rectTransform, 54f, 104f + i * 50f, 420f, 44f);
                needTexts.Add(t);
            }
            fee = UIFactory.Text("Fee", detail, "", 16, MenuStyle.Gold, TextAnchor.MiddleLeft);
            UIFactory.TopLeft(fee.rectTransform, 0f, 258f, 300f, 26f);
            make = UIFactory.Button("Make", detail, "Have it made", 16, Make);
            UIFactory.TopLeft((RectTransform)make.transform, 300f, 254f, 190f, 34f);
            var sep = UIFactory.Image("Sep", content, new Color(MenuStyle.GoldLine.r, MenuStyle.GoldLine.g, MenuStyle.GoldLine.b, 0.35f));
            UIFactory.TopLeft(sep.rectTransform, 0f, 340f, W - 40f, 1f);
            var sellCap = UIFactory.Text("SellCap", content, "They buy:", 15, MenuStyle.Gold, TextAnchor.MiddleLeft);
            UIFactory.TopLeft(sellCap.rectTransform, 2f, 348f, 200f, 24f);
            sellRoot = UIFactory.Rect("Sell", content, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, -376f), new Vector2(W - 40f, 100f));
            info = UIFactory.Text("Info", content, "", 15, new Color(1f, 0.92f, 0.75f), TextAnchor.MiddleLeft);
            UIFactory.TopLeft(info.rectTransform, 2f, 488f, W - 40f, 40f);   // (under the third row of sell buttons: "Sold..." sat on it)
            UIFactory.FitInside(info, 11);   // (it sat on the window's bottom edge, and a long one ran out of it)
        }

        protected override void Update()
        {
            base.Update();
            if (!IsOpen) return;
            var h = Hero.Current;
            if (h != null && Interaction.PlayerInteraction.Distance(h.transform.position, openedAt) > 4f) { Close(); return; }
            if (Time.frameCount % 20 == 0) Refresh();
        }

        static ItemDefinition Def(string id) => Services.TryGet(out GameDatabase db) ? db.FindItem(id) : null;

        bool CanMake(EmberfallCrafts.Recipe r)
        {
            if (inv == null) return false;
            foreach (var n in r.needs) { var d = Def(n.item); if (d == null || Have(d) < n.count) return false; }
            return inv.Bag.Gold >= r.fee;
        }

        protected override void Refresh()
        {
            if (detail == null) return;
            if (inv == null && Hero.Current != null) inv = Hero.Current.GetComponent<HeroInventory>();
            while (listButtons.Count < recipes.Count)
            {
                int idx = listButtons.Count;
                var b = UIFactory.Button("Recipe " + idx, listRoot, "", 15, () => { selected = idx; Refresh(); });
                UIFactory.TopLeft((RectTransform)b.transform, 0f, idx * 38f, ListW, 34f);
                listButtons.Add(b);
            }
            for (int i = 0; i < listButtons.Count; i++)
            {
                bool on = i < recipes.Count;
                listButtons[i].gameObject.SetActive(on);
                if (!on) continue;
                var label = listButtons[i].GetComponentInChildren<Text>();
                label.text = (i == selected ? "» " : "") + recipes[i].title;
                label.color = i == selected ? MenuStyle.Gold : CanMake(recipes[i]) ? MenuStyle.TextBright : MenuStyle.TextMuted;
            }
            bool has = recipes.Count > 0;
            resultSlot.gameObject.SetActive(has); title.gameObject.SetActive(has); line.gameObject.SetActive(has); make.gameObject.SetActive(has); fee.gameObject.SetActive(has);
            for (int i = 0; i < needSlots.Count; i++) { needSlots[i].gameObject.SetActive(false); needTexts[i].gameObject.SetActive(false); }
            if (has)
            {
                selected = Mathf.Clamp(selected, 0, recipes.Count - 1);
                var r = recipes[selected];
                var res = Def(r.result);
                resultSlot.Set(res != null ? new ItemInstance(res, r.count) : null);
                title.text = r.title; line.text = r.line;
                for (int i = 0; i < r.needs.Count && i < needSlots.Count; i++)
                {
                    var n = r.needs[i]; var d = Def(n.item);
                    needSlots[i].gameObject.SetActive(true); needTexts[i].gameObject.SetActive(true);
                    needSlots[i].Set(d != null ? new ItemInstance(d, n.count) : null);
                    int have = d != null && inv != null ? Have(d) : 0;
                    needTexts[i].text = (d != null ? d.displayName : n.item) + "   " + have + " / " + n.count;
                    needTexts[i].color = have >= n.count ? new Color(0.75f, 0.95f, 0.7f) : new Color(1f, 0.5f, 0.45f);
                }
                int gold = inv != null ? inv.Bag.Gold : 0;
                bool room = res == null || inv == null || inv.Bag.SpaceFor(new ItemInstance(res, r.count)) >= r.count;
                fee.text = "For the work: " + r.fee + " g  (you have " + gold + " g)" + (room ? "" : "   · Your bags are full");
                fee.color = gold >= r.fee && room ? MenuStyle.Gold : new Color(1f, 0.5f, 0.45f);
                make.interactable = CanMake(r);
            }
            // what they buy
            var buys = EmberfallCrafts.Buys(who);
            while (sellButtons.Count < buys.Count * 2)
            {
                int idx = sellButtons.Count; int row = idx / 2; bool all = idx % 2 == 1;
                var b = UIFactory.Button("Sell " + idx, sellRoot, "", 14, () => Sell(row, all));
                UIFactory.TopLeft((RectTransform)b.transform, (row % 2) * 390f + (all ? 280f : 0f), (row / 2) * 36f, all ? 100f : 274f, 32f);
                sellButtons.Add(b);
            }
            for (int i = 0; i < sellButtons.Count; i++)
            {
                int row = i / 2; bool all = i % 2 == 1;
                bool on = row < buys.Count;
                sellButtons[i].gameObject.SetActive(on);
                if (!on) continue;
                var d = Def(buys[row].item);
                int have = d != null && inv != null ? inv.CountOf(d) : 0;
                var label = sellButtons[i].GetComponentInChildren<Text>();
                label.text = all ? "Sell all" : "Sell " + (d != null ? d.displayName : buys[row].item) + " (" + have + ") · " + buys[row].price + " g";
                sellButtons[i].interactable = have > 0;
            }
        }

        void Make()
        {
            if (recipes.Count == 0 || inv == null) return;
            var r = recipes[Mathf.Clamp(selected, 0, recipes.Count - 1)];
            // nobody in Emberfall makes him anything while he owes the village (the user, 2026-11-17)
            if (Mountain.EmberfallLoans.InDebt) { Say(string.Format(Mountain.EmberfallLoans.Refusal, Mountain.EmberfallLoans.Owed), true); return; }
            if (!CanMake(r)) { Say(inv.Bag.Gold < r.fee ? Mountain.EmberfallLoans.WithHint("You haven't the fee: " + r.fee + " g.") : "You haven't brought what it takes.", true); return; }
            var res = Def(r.result);
            if (res == null) return;
            if (inv.Bag.SpaceFor(new ItemInstance(res, r.count)) < r.count) { Say(NoRoom, true); Core.UIMessageEvent.Warn(NoRoom); return; }
            bool tookWorn = false;
            foreach (var n in r.needs) tookWorn |= Take(Def(n.item), n.count, res);
            inv.Bag.SpendGold(r.fee);
            // (made from what he had on, the fur boots under the crampons: he gets them back on his feet, 2026-11-25)
            if (tookWorn && r.count == 1 && res.IsEquippable) inv.WearNow(res);
            else inv.Add(new ItemInstance(res, r.count));
            inv.NotifyChanged();
            Audio.AudioDirector.Play(Audio.SfxKind.Pickup, 0.8f, 1f);
            Say(r.title + ": done. It's yours.", false);
            Refresh();
        }

        /// <summary>How many he has, carried or worn (the crampons are made on the fur boots he may be wearing, 2026-11-25).</summary>
        int Have(ItemDefinition d)
        {
            int n = inv.CountOf(d);
            if (inv.Gear != null) foreach (WornSlot s in System.Enum.GetValues(typeof(WornSlot))) { var it = inv.Gear[s]; if (it != null && it.Definition == d) n += it.Count; }
            return n;
        }

        /// <summary>Takes <paramref name="count"/> from the bag first, then off his body; true if a worn piece of the same
        /// slot as <paramref name="result"/> went.</summary>
        bool Take(ItemDefinition d, int count, ItemDefinition result)
        {
            if (d == null) return false;
            int fromBag = Mathf.Min(count, inv.CountOf(d));
            if (fromBag > 0) inv.RemoveItems(d, fromBag);
            count -= fromBag;
            bool worn = false;
            if (count > 0 && inv.Gear != null)
                foreach (WornSlot s in System.Enum.GetValues(typeof(WornSlot)))
                {
                    if (count <= 0) break;
                    var it = inv.Gear[s];
                    if (it == null || it.Definition != d) continue;
                    inv.TakeOffNow(s); count--;
                    if (result != null && result.slot == d.slot) worn = true;
                }
            return worn;
        }

        void Sell(int row, bool all)
        {
            var buys = EmberfallCrafts.Buys(who);
            if (row >= buys.Count || inv == null) return;
            var d = Def(buys[row].item);
            if (d == null) return;
            int n = all ? inv.CountOf(d) : Mathf.Min(1, inv.CountOf(d));
            if (n <= 0 || !inv.RemoveItems(d, n)) return;
            inv.Bag.AddGold(n * buys[row].price);
            inv.NotifyChanged();
            Audio.AudioDirector.Play(Audio.SfxKind.Coin, 0.7f, 1f);
            Say("Sold " + n + "× " + d.displayName + " for " + (n * buys[row].price) + " g.", false);
            Refresh();
        }

        /// <summary>(Said in the window's line only, it went unseen: the user, 2026-11-24, "I can't craft at the mage: am I in
        /// debt?" with a full bag. Now a warning on the screen too, and the fee line says it before he tries.)</summary>
        const string NoRoom = "No room in your bags: make space first (sell something, or put it in the guest house chest).";

        void Say(string msg, bool bad)
        {
            if (info == null) return;
            info.text = msg;
            info.color = bad ? new Color(1f, 0.5f, 0.45f) : new Color(1f, 0.92f, 0.75f);
        }
    }
}
