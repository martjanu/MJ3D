using System.Collections.Generic;
using Ashvale.Core;
using Ashvale.Player;
using Ashvale.UI;
using UnityEngine;
using UnityEngine.UI;

namespace Ashvale.Pit
{
    /// <summary>
    /// The Pit's loot window (the user, 2026-11-06: "like a chest, choose what to take"), laid out like the game's own
    /// <see cref="LootWindow"/>: a row a thing, its icon (hover: what it is, the food and the poison), click to take it
    /// into a pocket or a hand, Take all at the bottom, and a button to eat, drink or read it where it lies. Opened at a
    /// platform sector, at a body (its meat and what fell from its hands) or at things lying together on the floor.
    /// Refreshed as the others eat and things change; closes when it's out of reach.
    /// </summary>
    public class PitLootPanel : MonoBehaviour
    {
        public static PitLootPanel Current { get; private set; }
        static bool escRegistered;

        /// <summary>How far round a body or a clicked thing the others lying there are gathered in.</summary>
        public const float GatherRadius = 1.3f;
        const float RowH = 56f, Width = 440f;

        class Entry { public DishData dish; public FloorItemData floor; public PitBody body; }

        PitManager manager;
        int sector = -1, floor, shownVersion = -1;
        Vector3 point;
        PitBody body;
        float nextPoll;
        RectTransform root, list;
        Text title;
        Button takeAll;
        readonly List<Entry> entries = new List<Entry>();
        readonly List<GameObject> rows = new List<GameObject>();

        public bool IsOpen => root != null && root.gameObject.activeSelf;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { Current = null; escRegistered = false; }

        /// <summary>A platform sector's dishes (walked up to, or clicked riding).</summary>
        public static void OpenSector(PitManager m, int sector) => Open(m, "Sector " + (sector + 1), sector, 0, Vector3.zero, null);

        /// <summary>What lies at a spot on a floor: a body's meat, and every thing lying within <see cref="GatherRadius"/>.</summary>
        public static void OpenAt(PitManager m, int floor, Vector3 at, PitBody b) => Open(m, b != null ? "The Dead" : "On the Floor", -1, floor, at, b);

        static void Open(PitManager m, string heading, int sector, int floor, Vector3 at, PitBody b)
        {
            if (m == null) return;
            if (Current == null)
            {
                var hud = FindFirstObjectByType<HUD>();
                if (hud == null) return;
                Current = new GameObject("Pit Loot Panel").AddComponent<PitLootPanel>();
                Current.transform.SetParent(hud.Canvas.transform, false);
                Current.Build();
                if (!escRegistered) { escRegistered = true; GameWindow.RegisterPanel(() => Current != null && Current.IsOpen, () => { if (Current != null) Current.Close(); }); }
            }
            var p = Current;
            p.manager = m; p.sector = sector; p.floor = floor; p.point = at; p.body = b; p.shownVersion = -1;
            p.root.gameObject.SetActive(true);
            p.title.text = MenuStyle.Spaced(heading.ToUpperInvariant());
            Audio.AudioDirector.Play(Audio.SfxKind.UiOpen);
            p.Refresh();
        }

        public void Close() { if (root != null) root.gameObject.SetActive(false); ItemTooltip.Hide(); }

        void OnDestroy() { if (Current == this) Current = null; }

        void Build()
        {
            list = UIFactory.Window("Loot Window", transform, "Loot", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                                    new Vector2(260f, 40f), new Vector2(Width + 28f, 160f), Close, out root, out title);
            takeAll = UIFactory.Button("Take all", root, "Take all", 18, TakeAll);
            var tr = (RectTransform)takeAll.transform;
            tr.anchorMin = tr.anchorMax = new Vector2(0.5f, 0f); tr.pivot = new Vector2(0.5f, 0f);
            tr.anchoredPosition = new Vector2(0f, 12f); tr.sizeDelta = new Vector2(200f, 40f);
            root.gameObject.SetActive(false);
        }

        bool InReach()
        {
            var hero = Hero.Current;
            if (manager == null || manager.World == null || hero == null || !hero.IsAlive) return false;
            if (sector >= 0) return manager.CanUseSectors;
            if (manager.Aboard || manager.HeroFloor != floor) return false;
            var d = hero.transform.position - point; d.y = 0f;
            return d.sqrMagnitude < 2.6f * 2.6f;
        }

        void Update()
        {
            if (!IsOpen) return;
            if (!InReach()) { Close(); return; }
            // the others eat from it too (the body's meat doesn't bump the version): a look twice a second
            if (shownVersion != manager.Version || Time.unscaledTime >= nextPoll) Refresh();
        }

        void Gather()
        {
            entries.Clear();
            var data = manager.World.Data;
            if (sector >= 0)
            {
                foreach (var d in data.platform) if (d.sector == sector && d.portions > 0.001f) entries.Add(new Entry { dish = d });
                return;
            }
            if (body != null && body.Meat > 0.001f)
                entries.Add(new Entry { body = body, dish = new DishData { id = PitItems.Corpse, portions = body.Meat, poison = body.PoisonPerPortion, sector = -1 } });
            foreach (var fi in data.floorItems)
            {
                if (fi.floor != floor || PitItems.IsEmpty(fi.item)) continue;
                var d = manager.FloorPoint(fi) - point; d.y = 0f;
                if (d.sqrMagnitude <= GatherRadius * GatherRadius) entries.Add(new Entry { dish = fi.item, floor = fi });
            }
        }

        void Refresh()
        {
            if (manager == null || manager.World == null) return;
            shownVersion = manager.Version; nextPoll = Time.unscaledTime + 0.5f;
            Gather();
            if (sector < 0 && entries.Count == 0) { Close(); return; }   // a body picked clean, the floor cleared
            foreach (var r in rows) Destroy(r);
            rows.Clear();
            for (int i = 0; i < entries.Count; i++) MakeRow(entries[i], i);
            if (entries.Count == 0)
            {
                var empty = UIFactory.Text("Empty", list, "Nothing left here. Crumbs and a smear of grease.", 16, new Color(1f, 1f, 1f, 0.5f), TextAnchor.UpperLeft);
                UIFactory.TopLeft(empty.rectTransform, 4f, 6f, Width - 8f, 60f);
                rows.Add(empty.gameObject);
            }
            takeAll.gameObject.SetActive(entries.Count > 1);
            int shown = Mathf.Max(1, entries.Count);
            root.sizeDelta = new Vector2(Width + 28f, 64f + shown * RowH + (entries.Count > 1 ? 60f : 16f));
        }

        void MakeRow(Entry e, int i)
        {
            var row = UIFactory.TopLeft(UIFactory.Rect("Row " + i, list, Vector2.zero, Vector2.zero, Vector2.zero, Vector2.zero), 0f, i * RowH, Width, RowH - 6f);
            rows.Add(row.gameObject);
            var bg = UIFactory.Image("Back", row, new Color(1f, 1f, 1f, 0.04f), true);
            UIFactory.Fill(bg.rectTransform);
            var rowButton = bg.gameObject.AddComponent<Button>();
            rowButton.onClick.AddListener(() => Take(e));
            var slot = ItemSlotView.Create("Slot", row, RowH - 6f);
            slot.Set(PitThings.Shown(e.dish, true));
            slot.Clicked += _ => Take(e);
            var use = PitItems.UseOf(e.dish.id);
            int n = Mathf.Max(1, Mathf.CeilToInt(e.dish.portions - 0.001f));
            string amount = use == PitUse.Drink ? "  (" + n + (n == 1 ? " drink)" : " drinks)") : use == PitUse.Eat && n > 1 ? "  ×" + n : "";
            var name = UIFactory.Text("Name", row, PitItems.Name(e.dish.id) + amount, 17, new Color(0.92f, 0.88f, 0.78f), TextAnchor.MiddleLeft);
            UIFactory.TopLeft(name.rectTransform, RowH + 4f, 0f, Width - RowH - 180f, RowH - 6f);
            string verb = use == PitUse.Eat ? "Eat" : use == PitUse.Drink || use == PitUse.Antidote || use == PitUse.Heal ? "Drink" : use == PitUse.Read ? "Read" : null;
            if (verb != null)
            {
                var b = UIFactory.Button("Use", row, verb, 14, () => UseHere(e));
                UIFactory.TopLeft((RectTransform)b.transform, Width - 168f, 9f, 80f, 32f);
            }
            var t = UIFactory.Button("Take", row, "Take", 14, () => Take(e));
            UIFactory.TopLeft((RectTransform)t.transform, Width - 82f, 9f, 80f, 32f);
        }

        // ---------------- taking ----------------

        bool TakeOne(Entry e, bool say)
        {
            var data = manager.World.Data;
            HandPlace? place;
            if (e.body != null)
            {
                if (e.body.Meat <= 0.001f) return false;
                var piece = new DishData { id = PitItems.Corpse, portions = Mathf.Min(1f, e.body.Meat), poison = e.body.PoisonPerPortion * Mathf.Min(1f, e.body.Meat), sector = -1 };
                float before = piece.portions;
                place = PitItems.Take(data, piece);
                if (place != null) e.body.CutMeat(before);
            }
            else place = PitItems.Take(data, e.dish);
            if (place == null)
            {
                if (say) UIMessageEvent.Warn(PitItems.IsWeapon(e.dish.id) ? "Your main hand is full." : "Your hands and pockets are full.");
                return false;
            }
            if (say)
            {
                Audio.AudioDirector.Play(Audio.SfxKind.Pickup);
                UIMessageEvent.Show("You take the " + PitItems.Name(e.dish.id).ToLowerInvariant() + " — into your " + PitItems.PlaceName(place.Value) + ".", new Color(0.85f, 0.8f, 0.7f));
            }
            if (e.floor != null && PitItems.IsEmpty(e.floor.item)) data.floorItems.Remove(e.floor);
            return true;
        }

        void Changed(Entry e)
        {
            manager.HandsChanged();
            if (sector >= 0) manager.ContentsChanged();
            if (e == null || e.floor != null) manager.FloorItemsChanged();
            Refresh();
        }

        void Take(Entry e)
        {
            if (PitHero.Busy || !InReach()) return;
            if (TakeOne(e, true)) Changed(e);
        }

        void TakeAll()
        {
            if (PitHero.Busy || !InReach()) return;
            int got = 0;
            foreach (var e in entries.ToArray())
                for (int guard = 0; guard < 20 && TakeOne(e, false); guard++) got++;
            if (got == 0) { UIMessageEvent.Warn("Your hands and pockets are full."); return; }
            Audio.AudioDirector.Play(Audio.SfxKind.Pickup);
            UIMessageEvent.Show(got == 1 ? "You take one thing." : "You take " + got + " things.", new Color(0.85f, 0.8f, 0.7f));
            Changed(null);
        }

        // ---------------- using it where it lies ----------------

        void UseHere(Entry e)
        {
            var hero = Hero.Current;
            if (hero == null || PitHero.Busy || !InReach()) return;
            if (e.body != null) { e.body.EatHere(hero); return; }   // a body: eat a portion of it (its own rules)
            string why = PitHero.CantUse(hero, e.dish.id);
            if (why != null) { if (why.Length > 0) UIMessageEvent.Warn(why); return; }
            var use = PitItems.UseOf(e.dish.id);
            var tuning = manager.World.Tuning;
            var dish = e.dish;
            bool One()
            {
                if (dish.portions <= 0.001f) return false;
                dish.portions -= Mathf.Min(1f, dish.portions);
                PitHero.Apply(hero, use, dish.id, dish.poison, tuning);
                if (e.floor != null && PitItems.IsEmpty(e.floor.item)) manager.World.Data.floorItems.Remove(e.floor);
                Changed(e);
                return true;
            }
            if (use == PitUse.Eat || use == PitUse.Drink) manager.StartCoroutine(PitHero.Consume(hero, One));
            else One();
        }
    }
}
