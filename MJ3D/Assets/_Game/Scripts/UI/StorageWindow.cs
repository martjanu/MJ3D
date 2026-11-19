using System.Collections.Generic;
using Ashvale.Core;
using Ashvale.Items;
using Ashvale.Player;
using Ashvale.World;
using UnityEngine;
using UnityEngine.UI;

namespace Ashvale.UI
{
    /// <summary>
    /// The Adventurers' Guild storage chest ("guild_storage"): left, what you keep here (click = take back,
    /// free); right, everything you carry (click = store the whole stack for <see cref="WorldStash.DepositFee"/>
    /// gold). Things stored here are safe forever — unlike sacks left lying in the street.
    /// </summary>
    public class StorageWindow : GameWindow
    {
        public const string ServiceId = "guild_storage";
        const int Columns = 6;
        const float Slot = 52f, Gap = 6f, RightX = 440f, GridY = 30f;

        ItemSlotView[] stored, carried;
        readonly List<int> carriedIndex = new List<int>();
        Text info, gold, leftTitle, rightTitle;
        HeroInventory inv;
        ServicePoint point;
        RectTransform page;
        bool dirty;

        protected override string WindowTitle => "Guild Storage";
        protected override Vector2 Anchor => new Vector2(0.5f, 0.5f);
        protected override Vector2 Position => new Vector2(0f, 30f);
        protected override Vector2 Size => new Vector2(840f, 520f);

        void OnEnable() => EventBus.Subscribe<ServiceRequestedEvent>(OnRequested);
        void OnDisable() => EventBus.Unsubscribe<ServiceRequestedEvent>(OnRequested);

        void Bind()
        {
            if (inv != null) return;
            var h = Hero.Current;
            if (h == null) return;
            inv = h.GetComponent<HeroInventory>();
            if (inv != null) inv.Changed += () => dirty = true;
        }

        void OnRequested(ServiceRequestedEvent e)
        {
            if (e.serviceId != ServiceId) return;
            Bind();
            point = e.point;
            Open();
        }

        public override void Open()
        {
            base.Open();
            var bag = FindFirstObjectByType<InventoryWindow>();
            if (bag != null) bag.Close();
        }

        protected override void Build(RectTransform content)
        {
            var hint = UIFactory.Text("Hint", content, "Safe for good. A new stack costs " + Economy.HeroTrading.FeeFor(WorldStash.DepositFee) + " gold (the guest house's chest: free); adding to one and taking back are free. " + StackMove.Hint, 15, new Color(0.9f, 0.86f, 0.78f), TextAnchor.UpperLeft);
            UIFactory.TopLeft(hint.rectTransform, 2f, 0f, 806f, 26f);
            UIFactory.FitInside(hint, 10);   // (it ran out past the window's right edge: the user, 2026-11-19)
            page = UIFactory.Rect("Page", content, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, -GridY), new Vector2(812f, 380f));
            leftTitle = UIFactory.Text("Left", page, "Stored: click to take back", 15, new Color(1f, 0.92f, 0.75f), TextAnchor.MiddleLeft);
            UIFactory.TopLeft(leftTitle.rectTransform, 0f, 0f, 400f, 22f);
            rightTitle = UIFactory.Text("Right", page, "You carry: click to store", 15, new Color(1f, 0.92f, 0.75f), TextAnchor.MiddleLeft);
            UIFactory.TopLeft(rightTitle.rectTransform, RightX, 0f, 380f, 22f);
            stored = new ItemSlotView[WorldStash.StorageSlots];
            for (int i = 0; i < stored.Length; i++)
            {
                var s = ItemSlotView.Create("Stored " + i, page, Slot);
                ((RectTransform)s.transform).anchoredPosition = new Vector2((i % Columns) * (Slot + Gap), -26f - (i / Columns) * (Slot + Gap));
                int idx = i;
                s.Clicked += _ => Withdraw(idx);
                stored[i] = s;
            }
            info = UIFactory.Text("Info", content, "", 16, new Color(1f, 0.92f, 0.75f), TextAnchor.MiddleLeft);
            UIFactory.TopLeft(info.rectTransform, 2f, 404f, 630f, 44f);
            UIFactory.FitInside(info, 11);   // (a long line ran on over the gold: 2026-11-19)
            gold = UIFactory.Text("Gold", content, "", 17, new Color(1f, 0.85f, 0.3f), TextAnchor.MiddleRight);
            UIFactory.TopLeft(gold.rectTransform, 640f, 420f, 172f, 26f);
        }

        void EnsureCarried()
        {
            carriedIndex.Clear();
            if (inv != null)
                for (int i = 0; i < inv.Bag.Capacity; i++)
                {
                    var it = inv.Bag[i];
                    if (it != null && !it.Definition.IsBoundQuestItem) carriedIndex.Add(i);
                }
            int count = Mathf.Max(12, carriedIndex.Count);
            if (carried != null && carried.Length == count) return;
            if (carried != null) foreach (var c in carried) if (c != null) Destroy(c.gameObject);
            const float width = 812f - RightX, height = 380f - 26f;
            int cols = Columns; float size = Slot;
            for (int c = Columns; c <= 12; c++)
            {
                cols = c; size = Mathf.Min(Slot, (width - Gap * (c - 1)) / c);
                if (Mathf.CeilToInt(count / (float)c) * (size + Gap) - Gap <= height) break;
            }
            carried = new ItemSlotView[count];
            for (int i = 0; i < count; i++)
            {
                var s = ItemSlotView.Create("Carried " + i, page, size);
                ((RectTransform)s.transform).anchoredPosition = new Vector2(RightX + (i % cols) * (size + Gap), -26f - (i / cols) * (size + Gap));
                int idx = i;
                s.Clicked += _ => Deposit(idx);
                carried[i] = s;
            }
        }

        protected override void Update()
        {
            base.Update();
            if (!IsOpen) return;
            var h = Hero.Current;
            if (point != null && h != null && Interaction.PlayerInteraction.Distance(h.transform.position, point.transform.position) > point.InteractRange + 2.5f) { Close(); return; }
            if (dirty) Refresh();
        }

        protected override void Refresh()
        {
            dirty = false;
            Bind();
            if (inv == null || stored == null) return;
            EnsureCarried();
            // the guest house's chest in Emberfall holds 16 (the user, 2026-11-17: "the chest was very big"); a slot is still
            // shown for anything stored past that (from the guild's 36), so nothing is ever hidden
            int shownSlots = Mathf.Max(Capacity, WorldStash.Storage.Count);
            for (int i = 0; i < stored.Length; i++)
            {
                if (stored[i].gameObject.activeSelf != i < shownSlots) stored[i].gameObject.SetActive(i < shownSlots);
                stored[i].Set(i < WorldStash.Storage.Count ? WorldStash.Storage[i] : null);
            }
            for (int i = 0; i < carried.Length; i++) carried[i].Set(i < carriedIndex.Count ? inv.Bag[carriedIndex[i]] : null);
            gold.text = inv.Bag.Gold + " gold";
            leftTitle.text = "Stored (" + WorldStash.Storage.Count + " / " + Capacity + "): click to take back";
        }

        void Deposit(int shown)
        {
            if (shown >= carriedIndex.Count) return;
            int bi = carriedIndex[shown];
            var it = inv.Bag[bi];
            if (it == null) return;
            // the fee is for a new place in the chest (a new stack); more of what's already there goes on its stack free
            // (the user, 2026-11-18: 11 firewood, a click a piece at 5 g a click, and the gold ran out after 6)
            int fee = Fee;
            bool onStack = CanMerge(it.Copy(1));
            if (!onStack && inv.Bag.Gold < fee) { Say(Mountain.EmberfallLoans.WithHint("A new place in the chest costs " + fee + " gold."), true); return; }
            if (WorldStash.Storage.Count >= Capacity && !onStack) { Say("The chest is full.", true); return; }
            var taken = StackMove.FromBag(inv.Bag, bi);   // one at a time (Shift: the whole stack)
            onStack = CanMerge(taken);
            if (!WorldStash.Deposit(taken)) { inv.Add(taken); Say("The chest is full.", true); return; }
            if (!onStack && fee > 0) inv.Bag.SpendGold(fee);
            inv.NotifyChanged();
            Audio.AudioDirector.Play(fee > 0 && !onStack ? Audio.SfxKind.Coin : Audio.SfxKind.Pickup, 0.7f, 0.9f);
            Say("Stored " + taken.Name + (fee <= 0 ? "." : onStack ? " (on its stack: free)." : " (" + fee + " gold)."), false);
            Refresh();
        }

        /// <summary>The chest by Emberfall's guest-house wall is a small one.</summary>
        public const int GuestChestSlots = 16;
        /// <summary>How many this chest holds: the guild's 36, the guest house's 16.</summary>
        static int Capacity => Mountain.GreyspineManager.Current != null ? GuestChestSlots : WorldStash.StorageSlots;
        /// <summary>The fee for a new stack: the guild's chest takes it; the guest house's in Emberfall is free, only its bed
        /// is paid for (the user, 2026-11-18: "the fee is only for the bed; I can put what I like in the chest").</summary>
        static int Fee => Mountain.GreyspineManager.Current != null ? 0 : Economy.HeroTrading.FeeFor(WorldStash.DepositFee);

        static bool CanMerge(ItemInstance it)
        {
            foreach (var s in WorldStash.Storage) if (s.CanStackWith(it) && s.Count + it.Count <= s.Definition.maxStack) return true;
            return false;
        }

        void Withdraw(int i)
        {
            if (i >= WorldStash.Storage.Count) return;
            var it = WorldStash.Storage[i];
            int added = StackMove.ToHero(WorldStash.Storage, i, inv);
            if (added <= 0) { Say("No room in your bags.", true); return; }
            Audio.AudioDirector.Play(Audio.SfxKind.Pickup, 0.7f, 1f);
            Say("Took " + it.Name + (added > 1 ? " ×" + added : "") + ".", false);
            Refresh();
        }

        void Say(string msg, bool bad)
        {
            info.text = msg;
            info.color = bad ? new Color(1f, 0.5f, 0.45f) : new Color(1f, 0.92f, 0.75f);
        }
    }
}
