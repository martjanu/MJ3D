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
    /// Chapter IV: "What have you got on you?" — the crewmate's things on the left (click = take), yours on the right
    /// (click = hand him one, Shift+click = the whole stack). Cooked food you give him he eats when he's hungry; his waterskin lives here.
    /// Opened from his dialogue (service "c4_trade"); closes if you walk off.
    /// The same window for Ezra up on deck (service "c4_ezra_trade", 2026-10-31): his things, his food gauge; hungry, he eats
    /// what you hand him (<see cref="Ghost.EzraLife.EatOwn"/>).
    /// </summary>
    public class BuddyTradeWindow : GameWindow
    {
        public const string ServiceId = "c4_trade", EzraServiceId = "c4_ezra_trade";
        bool ezra;
        List<ItemInstance> List => ezra ? WorldStash.Ezra : WorldStash.Buddy;
        const int Columns = 6;
        const float Slot = 52f, Gap = 6f, RightX = 440f, GridY = 30f;

        ItemSlotView[] his, carried;
        readonly List<int> carriedIndex = new List<int>();
        Text info, status, leftTitle, rightTitle, hint;
        RoundGauge foodGauge, energyGauge;
        static readonly Color FoodColor = new Color(0.78f, 0.5f, 0.2f), EnergyColor = new Color(0.55f, 0.5f, 0.78f), Danger = new Color(0.9f, 0.15f, 0.1f);
        HeroInventory inv;
        RectTransform page;
        Vector3 openedAt;
        bool dirty;

        protected override string WindowTitle => "Trade";
        protected override Vector2 Anchor => new Vector2(0.5f, 0.5f);
        protected override Vector2 Position => new Vector2(0f, 30f);
        protected override Vector2 Size => new Vector2(840f, 520f);

        void OnEnable() => EventBus.Subscribe<ServiceRequestedEvent>(OnRequested);
        void OnDisable() => EventBus.Unsubscribe<ServiceRequestedEvent>(OnRequested);

        string Who => ezra ? "Ezra" : Ghost.GhostShipManager.Current != null ? Ghost.GhostShipManager.Current.BuddyName : "He";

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
            if (e.serviceId != ServiceId && e.serviceId != EzraServiceId) return;
            ezra = e.serviceId == EzraServiceId;
            Bind();
            openedAt = Hero.Current != null ? Hero.Current.transform.position : Vector3.zero;
            Open();
        }

        public override void Open()
        {
            base.Open();
            if (Title != null) Title.text = Who + "'s things";
            if (hint != null) hint.text = (ezra ? "Hand him food and he'll eat it when he's hungry — raw fish he'll roast. Whatever he carries is his to keep — or to give back. "
                                                : "Hand him cooked food and he'll eat it when he's hungry. Whatever he carries is his to keep — or to give back. ") + StackMove.Hint;
            if (energyGauge != null) energyGauge.SetVisible(!ezra);
            var bag = FindFirstObjectByType<InventoryWindow>();
            if (bag != null) bag.Close();
            Say("", false);
            Refresh();
        }

        protected override void Build(RectTransform content)
        {
            hint = UIFactory.Text("Hint", content, "Hand him cooked food and he'll eat it when he's hungry. Whatever he carries is his to keep — or to give back. " + StackMove.Hint, 15, new Color(0.9f, 0.86f, 0.78f), TextAnchor.UpperLeft);
            hint.horizontalOverflow = HorizontalWrapMode.Wrap;
            UIFactory.TopLeft(hint.rectTransform, 2f, 0f, 800f, 24f);
            page = UIFactory.Rect("Page", content, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, -GridY), new Vector2(812f, 380f));
            leftTitle = UIFactory.Text("Left", page, "He carries: click to take", 15, new Color(1f, 0.92f, 0.75f), TextAnchor.MiddleLeft);
            UIFactory.TopLeft(leftTitle.rectTransform, 0f, 0f, 400f, 22f);
            rightTitle = UIFactory.Text("Right", page, "You carry: click to give him", 15, new Color(1f, 0.92f, 0.75f), TextAnchor.MiddleLeft);
            UIFactory.TopLeft(rightTitle.rectTransform, RightX, 0f, 380f, 22f);
            his = new ItemSlotView[WorldStash.BuddySlots];
            for (int i = 0; i < his.Length; i++)
            {
                var s = ItemSlotView.Create("His " + i, page, Slot);
                ((RectTransform)s.transform).anchoredPosition = new Vector2((i % Columns) * (Slot + Gap), -26f - (i / Columns) * (Slot + Gap));
                int idx = i;
                s.Clicked += _ => Take(idx);
                his[i] = s;
            }
            // his food and energy, as round gauges like your own
            var needs = UIFactory.Rect("His Needs", page, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, -(26f + 2 * (Slot + Gap) + 14f)), new Vector2(240f, 110f));
            foodGauge = new RoundGauge("Food", needs, new Vector2(4f, 0f), FoodColor, "hud_food");
            energyGauge = new RoundGauge("Energy", needs, new Vector2(104f, 0f), EnergyColor, "hud_energy");
            status = UIFactory.Text("Status", page, "", 14, new Color(0.85f, 0.85f, 0.8f), TextAnchor.UpperLeft);
            status.horizontalOverflow = HorizontalWrapMode.Wrap;
            UIFactory.TopLeft(status.rectTransform, 0f, 26f + 2 * (Slot + Gap) + 130f, 400f, 40f);
            info = UIFactory.Text("Info", content, "", 16, new Color(1f, 0.92f, 0.75f), TextAnchor.MiddleLeft);
            UIFactory.TopLeft(info.rectTransform, 2f, 420f, 800f, 26f);
        }

        void EnsureCarried()
        {
            carriedIndex.Clear();
            if (inv != null)
                for (int i = 0; i < inv.Bag.Capacity; i++)
                {
                    var it = inv.Bag[i];
                    if (it != null) carriedIndex.Add(i);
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
                s.Clicked += _ => Give(idx);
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
            if (inv == null || his == null) return;
            EnsureCarried();
            var list = List;
            for (int i = 0; i < his.Length; i++) his[i].Set(i < list.Count ? list[i] : null);
            for (int i = 0; i < carried.Length; i++) carried[i].Set(i < carriedIndex.Count ? inv.Bag[carriedIndex[i]] : null);
            leftTitle.text = Who + " carries (" + list.Count + " / " + WorldStash.BuddySlots + "): click to take";
            if (ezra)
            {
                float pulse0 = 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 6f), f = Ghost.EzraLife.Food;
                foodGauge.Set(f, Pct(f));
                foodGauge.FillImage.color = f < 0.3f || Ghost.EzraLife.Down ? Color.Lerp(FoodColor, Danger, pulse0) : FoodColor;
                status.text = Ghost.EzraLife.Down ? "Collapsed — hand him food and he'll eat it" : f <= Ghost.EzraLife.HungryAt ? "Hungry" : "";
                return;
            }
            var life = Ghost.GhostShipManager.Current != null ? Ghost.GhostShipManager.Current.Life : null;
            if (life != null)
            {
                float pulse = 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 6f);
                foodGauge.Set(life.Food, Pct(life.Food));
                energyGauge.Set(life.Energy, Pct(life.Energy));
                foodGauge.FillImage.color = life.Food < 0.2f ? Color.Lerp(FoodColor, Danger, pulse) : FoodColor;
                energyGauge.FillImage.color = life.Energy < 0.15f ? Color.Lerp(EnergyColor, Danger, pulse) : EnergyColor;
                status.text = life.Basket > 0 ? life.Basket + " raw fish of his catch — take what you like" : "Nothing biting yet";
            }
        }

        static string Pct(float v) => UIFormat.Percent(v);

        void Give(int shown)
        {
            if (shown >= carriedIndex.Count) return;
            int bi = carriedIndex[shown];
            var it = inv.Bag[bi];
            if (it == null) return;
            if (it.Definition.IsBoundQuestItem) { Say("That's yours to carry.", true); return; }
            if (ezra) { GiveEzra(bi, it); return; }
            var life = Ghost.GhostShipManager.Current != null ? Ghost.GhostShipManager.Current.Life : null;
            bool food = Ghost.BuddyLife.IsFood(it.Definition);
            if (!food && life != null && life.Hungry) { Say(Who + " pushes it back. \"Food first, friend. Something to eat — raw fish will do, I'll cook it.\"", true); return; }
            var taken = StackMove.FromBag(inv.Bag, bi);   // one at a time (Shift: the whole stack)
            if (!Ghost.BuddyLife.AddTo(WorldStash.Buddy, taken)) { inv.Add(taken); Say(Who + " has no room for more.", true); return; }
            inv.NotifyChanged();
            Audio.AudioDirector.Play(Audio.SfxKind.Pickup, 0.6f, 0.9f);
            if (food && life != null && life.Down && !life.Fed && !life.Dead)
            {
                // he's lying at the rail: what you hand him goes into him, not into his pack (2026-10-31: it used to sit
                // there out of reach while the feeding window only offered what was in your bag)
                if (life.FeedFromHisThings(taken.Definition)) { Say("You get it into " + Who + ". He swallows, eyes half-closed. Give him an hour.", false); Refresh(); return; }
            }
            if (food && life != null && life.Hungry)
            {
                // he's starving: he eats it there and then (raw fish he cooks first)
                int ate = life.EatNow();
                string how = Ghost.BuddyLife.LastCooked ? " cooks it at the roaster and" : "";
                Say(ate > 0 ? (life.Hungry ? Who + how + " wolfs it down. \"More, if you've got it — I'm not full yet.\" (" + Pct(life.Food) + ")" : Who + how + " eats until he can't. \"That's better. Now — what did you need?\" (" + Pct(life.Food) + ")") : "You hand " + Who + " the " + taken.Name + ".", false);
            }
            else Say(food ? Who + " stows the " + taken.Name.ToLowerInvariant() + ": \"I'll have that when I'm hungry. Thanks.\"" : "You hand " + Who + " the " + taken.Name + ".", false);
            Refresh();
        }

        void GiveEzra(int bi, ItemInstance it)
        {
            bool food = Ghost.EzraLife.Nourishes(it.Definition) > 0f;
            var taken = StackMove.FromBag(inv.Bag, bi);   // one at a time (Shift: the whole stack)
            if (!Ghost.BuddyLife.AddTo(WorldStash.Ezra, taken)) { inv.Add(taken); Say("Ezra has no room for more.", true); return; }
            inv.NotifyChanged();
            Audio.AudioDirector.Play(Audio.SfxKind.Pickup, 0.6f, 0.9f);
            if (food && (Ghost.EzraLife.Down || Ghost.EzraLife.Food <= Ghost.EzraLife.HungryAt))
            {
                bool wasDown = Ghost.EzraLife.Down;
                int ate = Ghost.EzraLife.EatOwn(false);
                Say(ate > 0 ? (wasDown ? "You get it into Ezra. He chews, and sits up. (" + Pct(Ghost.EzraLife.Food) + ")" : "Ezra eats it there and then. (" + Pct(Ghost.EzraLife.Food) + ")") : "You hand Ezra the " + taken.Name + ".", false);
            }
            else Say(food ? "Ezra tucks the " + taken.Name.ToLowerInvariant() + " into his coat: \"For when I'm hungry. Thank you.\"" : "You hand Ezra the " + taken.Name + ".", false);
            Refresh();
        }

        void Take(int i)
        {
            var list = List;
            if (i >= list.Count) return;
            var it = list[i];
            int added = StackMove.ToHero(list, i, inv);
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
