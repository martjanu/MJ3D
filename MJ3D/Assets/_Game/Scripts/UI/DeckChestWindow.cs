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
    /// Chapter IV: one of the two sea-chests in the galleon's deckhouse — 4×3 slots on the left (click to take), your
    /// bags on the right (click puts one in, Shift+click the whole stack). Whatever is inside stays there, safe, for good.
    /// Services "c4_chest_0" and "c4_chest_1"; closes if you walk off.
    /// </summary>
    public class DeckChestWindow : GameWindow
    {
        public const string ServicePrefix = "c4_chest_";
        public static string ServiceId(int chest) => ServicePrefix + chest;
        static readonly string[] Names = { "Sea-Chest (port side)", "Sea-Chest (starboard side)" };

        const int Cols = 4, Rows = 3;
        const float Slot = 60f, Gap = 8f, RightX = 330f;

        ItemSlotView[] stored, carried;
        readonly List<int> carriedIndex = new List<int>();
        Text info, leftTitle;
        HeroInventory inv;
        RectTransform page;
        Vector3 openedAt;
        int chest;
        bool dirty;

        protected override string WindowTitle => "Sea-Chest";
        protected override Vector2 Anchor => new Vector2(0.5f, 0.5f);
        protected override Vector2 Position => new Vector2(0f, 30f);
        protected override Vector2 Size => new Vector2(780f, 470f);

        void OnEnable() => EventBus.Subscribe<ServiceRequestedEvent>(OnRequested);
        void OnDisable() => EventBus.Unsubscribe<ServiceRequestedEvent>(OnRequested);

        List<ItemInstance> Box => WorldStash.DeckChests[Mathf.Clamp(chest, 0, WorldStash.DeckChests.Length - 1)];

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
            if (e.serviceId == null || !e.serviceId.StartsWith(ServicePrefix)) return;
            if (!int.TryParse(e.serviceId.Substring(ServicePrefix.Length), out chest)) return;
            Bind();
            openedAt = Hero.Current != null ? Hero.Current.transform.position : Vector3.zero;
            Open();
        }

        public override void Open()
        {
            base.Open();
            if (Title != null) Title.text = Names[Mathf.Clamp(chest, 0, Names.Length - 1)];
            var bag = FindFirstObjectByType<InventoryWindow>();
            if (bag != null) bag.Close();
            Say("", false);
            Audio.AudioDirector.Play(Audio.SfxKind.Creak, 0.5f, 1.1f);
            Refresh();
        }

        protected override void Build(RectTransform content)
        {
            var hint = UIFactory.Text("Hint", content, "Whatever you leave in here stays safe. Click your things to put them in, the chest's to take them. " + StackMove.Hint, 15, new Color(0.9f, 0.86f, 0.78f), TextAnchor.UpperLeft);
            hint.horizontalOverflow = HorizontalWrapMode.Wrap;
            UIFactory.TopLeft(hint.rectTransform, 2f, 0f, 740f, 40f);
            page = UIFactory.Rect("Page", content, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, -44f), new Vector2(750f, 330f));
            leftTitle = UIFactory.Text("Left", page, "In the chest", 15, new Color(1f, 0.92f, 0.75f), TextAnchor.MiddleLeft);
            UIFactory.TopLeft(leftTitle.rectTransform, 0f, 0f, 300f, 22f);
            var rightTitle = UIFactory.Text("Right", page, "You carry: click to put in", 15, new Color(1f, 0.92f, 0.75f), TextAnchor.MiddleLeft);
            UIFactory.TopLeft(rightTitle.rectTransform, RightX, 0f, 400f, 22f);
            stored = new ItemSlotView[WorldStash.DeckChestSlots];
            for (int i = 0; i < stored.Length; i++)
            {
                var s = ItemSlotView.Create("Chest " + i, page, Slot);
                ((RectTransform)s.transform).anchoredPosition = new Vector2((i % Cols) * (Slot + Gap), -28f - (i / Cols) * (Slot + Gap));
                int idx = i;
                s.Clicked += _ => Take(idx);
                stored[i] = s;
            }
            info = UIFactory.Text("Info", content, "", 16, new Color(1f, 0.92f, 0.75f), TextAnchor.MiddleLeft);
            UIFactory.TopLeft(info.rectTransform, 2f, 380f, 740f, 26f);
        }

        void EnsureCarried()
        {
            carriedIndex.Clear();
            if (inv != null)
                for (int i = 0; i < inv.Bag.Capacity; i++)
                    if (inv.Bag[i] != null) carriedIndex.Add(i);
            int count = Mathf.Max(12, carriedIndex.Count);
            if (carried != null && carried.Length == count) return;
            if (carried != null) foreach (var c in carried) if (c != null) Destroy(c.gameObject);
            const float width = 750f - RightX, height = 330f - 28f;
            int cols = 6; float size = 52f;
            for (int c = 6; c <= 12; c++)
            {
                cols = c; size = Mathf.Min(52f, (width - 6f * (c - 1)) / c);
                if (Mathf.CeilToInt(count / (float)c) * (size + 6f) - 6f <= height) break;
            }
            carried = new ItemSlotView[count];
            for (int i = 0; i < count; i++)
            {
                var s = ItemSlotView.Create("Carried " + i, page, size);
                ((RectTransform)s.transform).anchoredPosition = new Vector2(RightX + (i % cols) * (size + 6f), -28f - (i / cols) * (size + 6f));
                int idx = i;
                s.Clicked += _ => Put(idx);
                carried[i] = s;
            }
        }

        protected override void Update()
        {
            base.Update();
            if (!IsOpen) return;
            var h = Hero.Current;
            if (h != null && Interaction.PlayerInteraction.Distance(h.transform.position, openedAt) > 4f) { Close(); return; }
            if (dirty || Time.frameCount % 30 == 0) Refresh();
        }

        protected override void Refresh()
        {
            dirty = false;
            Bind();
            if (inv == null || stored == null) return;
            EnsureCarried();
            var box = Box;
            for (int i = 0; i < stored.Length; i++) stored[i].Set(i < box.Count ? box[i] : null);
            for (int i = 0; i < carried.Length; i++) carried[i].Set(i < carriedIndex.Count ? inv.Bag[carriedIndex[i]] : null);
            leftTitle.text = "In the chest (" + box.Count + " / " + WorldStash.DeckChestSlots + "): click to take";
        }

        void Put(int shown)
        {
            if (shown >= carriedIndex.Count) return;
            int bi = carriedIndex[shown];
            var it = inv.Bag[bi];
            if (it == null) return;
            if (it.Definition.IsBoundQuestItem) { Say("You'd better keep that on you.", true); return; }
            var taken = StackMove.FromBag(inv.Bag, bi);   // one at a time (Shift: the whole stack)
            if (!Ghost.BuddyLife.AddTo(Box, taken)) { inv.Bag.Add(taken); Say("The chest is full.", true); Refresh(); return; }
            inv.NotifyChanged();
            Audio.AudioDirector.Play(Audio.SfxKind.Pickup, 0.6f, 0.85f);
            Say("You put the " + taken.Name + (taken.Count > 1 ? " ×" + taken.Count : "") + " in the chest.", false);
            Refresh();
        }

        void Take(int i)
        {
            var box = Box;
            if (i >= box.Count) return;
            var it = box[i];
            int added = StackMove.ToHero(box, i, inv);
            if (added <= 0) { Say("No room in your bags.", true); return; }
            Audio.AudioDirector.Play(Audio.SfxKind.Pickup, 0.7f, 1f);
            Say("You take the " + it.Name + (added > 1 ? " ×" + added : "") + ".", false);
            Refresh();
        }

        void Say(string msg, bool bad)
        {
            if (info == null) return;
            info.text = msg;
            info.color = bad ? new Color(1f, 0.5f, 0.45f) : new Color(1f, 0.92f, 0.75f);
        }
    }
}
