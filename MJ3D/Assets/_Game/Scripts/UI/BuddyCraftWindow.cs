using System.Collections.Generic;
using Ashvale.Core;
using Ashvale.Dungeon;
using Ashvale.Ghost;
using Ashvale.Items;
using Ashvale.Player;
using Ashvale.World;
using UnityEngine;
using UnityEngine.UI;

namespace Ashvale.UI
{
    /// <summary>
    /// Chapter IV: "Can you make anything?" — what the crewmate knows how to make, and what he needs for it. The list
    /// on the left (only what he can make for you now: holy bombs once Ezra has told you of them, a deck copied into
    /// the Hold Chart for each chart leaf you've found), the recipe on the right: what it takes, what you have, and
    /// Make. Service "c4_craft"; closes if you walk off.
    /// </summary>
    public class BuddyCraftWindow : GameWindow
    {
        public const string ServiceId = "c4_craft";
        const float W = 800f, H = 520f, ListW = 260f;

        class Need { public ItemDefinition item; public int count; public bool kept; public string label; public ItemDefinition[] anyOf; }
        class Recipe
        {
            public string key, title, line;
            public ItemDefinition result; public int resultCount = 1;
            public readonly List<Need> needs = new List<Need>();
            public bool canMany;
            public bool infoOnly;
            public System.Action<int> after;   // what else happens once made (count made)
            public ItemDefinition givesBack;   // a container that comes back empty (the bucket)
        }

        readonly List<Recipe> recipes = new List<Recipe>();
        readonly List<Button> listButtons = new List<Button>();
        RectTransform listRoot, detail;
        int listHeightFor = -1;   // the list's scrolled height is set when the number of recipes changes (not on every refresh, which would jump to the top)
        ItemSlotView resultSlot;
        Text title, line, info, empty;
        readonly List<ItemSlotView> needSlots = new List<ItemSlotView>();
        readonly List<Text> needTexts = new List<Text>();
        Button make, makeAll;
        int selected;
        string selectedKey;
        HeroInventory inv;
        Vector3 openedAt;

        protected override string WindowTitle => "Make";
        protected override Vector2 Anchor => new Vector2(0.5f, 0.5f);
        protected override Vector2 Position => new Vector2(0f, 30f);
        protected override Vector2 Size => new Vector2(W, H);

        void OnEnable() => EventBus.Subscribe<ServiceRequestedEvent>(OnRequested);
        void OnDisable() => EventBus.Unsubscribe<ServiceRequestedEvent>(OnRequested);

        static string Who => GhostShipManager.Current != null ? GhostShipManager.Current.BuddyName : "He";

        void OnRequested(ServiceRequestedEvent e)
        {
            if (e.serviceId != ServiceId) return;
            var h = Hero.Current;
            if (h == null) return;
            inv = h.GetComponent<HeroInventory>();
            openedAt = h.transform.position;
            Open();
        }

        public override void Open()
        {
            base.Open();
            if (Title != null) Title.text = "What " + Who + " can make";
            Say("", false);
        }

        protected override void Build(RectTransform content)
        {
            var hint = UIFactory.Text("Hint", content, "Bring him what a thing takes and he'll make it. What you can't make yet shows what's missing in red.", 15, new Color(0.9f, 0.86f, 0.78f), TextAnchor.UpperLeft);
            hint.horizontalOverflow = HorizontalWrapMode.Wrap;
            UIFactory.TopLeft(hint.rectTransform, 2f, 0f, W - 40f, 24f);
            // the list scrolls: with a chart for every deck it ran out of the window (2026-10-31, the user)
            listRoot = UIScroll.Create(content, 0f, 32f, ListW, 292f);   // (his lines show below it, at 330)
            var sep = UIFactory.Image("Sep", content, new Color(MenuStyle.GoldLine.r, MenuStyle.GoldLine.g, MenuStyle.GoldLine.b, 0.35f));
            UIFactory.TopLeft(sep.rectTransform, ListW + 12f, 32f, 1f, 390f);
            detail = UIFactory.Rect("Detail", content, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(ListW + 28f, -32f), new Vector2(W - ListW - 60f, 400f));
            resultSlot = ItemSlotView.Create("Result", detail, 64f);
            ((RectTransform)resultSlot.transform).anchoredPosition = new Vector2(0f, 0f);
            title = UIFactory.Text("Title", detail, "", 20, MenuStyle.TextBright, TextAnchor.MiddleLeft);
            title.font = MenuStyle.Display != null ? MenuStyle.Display : title.font;
            UIFactory.TopLeft(title.rectTransform, 76f, 4f, 400f, 28f);
            line = UIFactory.Text("Line", detail, "", 15, new Color(0.88f, 0.84f, 0.76f), TextAnchor.UpperLeft);
            line.horizontalOverflow = HorizontalWrapMode.Wrap;
            UIFactory.TopLeft(line.rectTransform, 76f, 34f, 410f, 60f);
            var needCap = UIFactory.Text("Needs", detail, "It takes:", 15, MenuStyle.Gold, TextAnchor.MiddleLeft);
            UIFactory.TopLeft(needCap.rectTransform, 0f, 104f, 200f, 22f);
            for (int i = 0; i < 4; i++)
            {
                var s = ItemSlotView.Create("Need " + i, detail, 44f);
                ((RectTransform)s.transform).anchoredPosition = new Vector2(0f, -(132f + i * 52f));
                needSlots.Add(s);
                var t = UIFactory.Text("Need Text " + i, detail, "", 16, Color.white, TextAnchor.MiddleLeft);
                UIFactory.TopLeft(t.rectTransform, 54f, 132f + i * 52f, 420f, 44f);
                needTexts.Add(t);
            }
            make = UIFactory.Button("Make", content, "Make one", 16, () => Make(false));
            UIFactory.TopLeft((RectTransform)make.transform, ListW + 28f, 410f, 170f, 36f);
            makeAll = UIFactory.Button("MakeAll", content, "Make all you can", 16, () => Make(true));
            UIFactory.TopLeft((RectTransform)makeAll.transform, ListW + 210f, 410f, 210f, 36f);
            info = UIFactory.Text("Info", content, "", 15, new Color(1f, 0.92f, 0.75f), TextAnchor.MiddleLeft);
            info.horizontalOverflow = HorizontalWrapMode.Wrap;
            UIFactory.TopLeft(info.rectTransform, 2f, 330f, ListW, 70f);
            empty = UIFactory.Text("Empty", detail, "", 16, MenuStyle.TextMuted, TextAnchor.MiddleCenter);
            UIFactory.TopLeft(empty.rectTransform, 0f, 150f, W - ListW - 60f, 40f);
        }

        protected override void Update()
        {
            base.Update();
            if (!IsOpen) return;
            var h = Hero.Current;
            if (h != null && Interaction.PlayerInteraction.Distance(h.transform.position, openedAt) > 4f) { Close(); return; }
            if (Time.frameCount % 20 == 0) Refresh();
        }

        // ---------------- the recipes ----------------

        static ItemDefinition Def(string id) => Services.TryGet(out GameDatabase db) ? db.FindItem(id) : null;

        void BuildRecipes()
        {
            recipes.Clear();
            var cloth = Def(HolyBomb.ClothId); var oil = Def("item_lantern_oil"); var salt = Def(HolyBomb.SaltId);
            var s = GameSession.Current;
            // holy bombs: he knows the trick from the start (an empty bottle, the hold's monsters carry them)
            {
                var r = new Recipe { key = "bomb", title = "Holy Bombs", result = Def(HolyBomb.ItemId), resultCount = HolyBomb.PerCraft, canMany = true,
                    line = "\"A pinch of salt, a flask of lamp oil, a strip of sailcloth, corked in a bottle of brine. Set it down where they walk, and get clear.\" (Three bombs from one lot.)" };
                r.needs.Add(new Need { item = Def(HolyBomb.BottleId), count = 1 });
                r.needs.Add(new Need { item = salt, count = 1 }); r.needs.Add(new Need { item = oil, count = 1 }); r.needs.Add(new Need { item = cloth, count = 1 });
                r.after = n => HolyBomb.OnMade();
                recipes.Add(r);
            }
            var torch = new Recipe { key = "torch", title = "Torch", result = Def("item_torch"), canMany = true,
                line = "\"Sailcloth round a stave, dipped in pitch. Burns smoky, but it burns. Keep the oil for your lantern.\"" };
            torch.needs.Add(new Need { item = cloth, count = 2 }); torch.needs.Add(new Need { item = Def("item_ship_pitch"), count = 1 });
            recipes.Add(torch);
            var tea = new Recipe { key = "tea", title = "Salt Tea", result = Def("item_salt_tea"), resultCount = 2, canMany = true, givesBack = Def("item_bucket_empty"),
                line = "\"A bucket of the sea, boiled down on the roaster, and a twist of leaves off one of them down below. Tastes like a drowned man's boot. Steadies the hands, though.\" (Two cups; you get the bucket back.)" };
            tea.needs.Add(new Need { item = Def("item_bucket_seawater"), count = 1 }); tea.needs.Add(new Need { item = Def("item_tea_leaves"), count = 1 });
            recipes.Add(tea);
            // the whole bucket at once: enough sea in one for three brews
            var pot = new Recipe { key = "tea_pot", title = "Salt Tea (a full pot)", result = Def("item_salt_tea"), resultCount = 6, canMany = true, givesBack = Def("item_bucket_empty"),
                line = "\"One bucket'll stretch to three brews if you've the leaves for it. Three twists, and I'll fill six cups.\" (Six cups; you get the bucket back.)" };
            pot.needs.Add(new Need { item = Def("item_bucket_seawater"), count = 1 }); pot.needs.Add(new Need { item = Def("item_tea_leaves"), count = 3 });
            recipes.Add(pot);
            // lamp oil rendered out of fish, the way the whalers do it: any raw fish, boiled down on the roaster
            {
                var fishes = new List<ItemDefinition>();
                foreach (var id in new[] { "item_fish_herring_raw", "item_fish_mackerel_raw", "item_fish_cod_raw", "item_fish_eel_raw" }) { var d = Def(id); if (d != null) fishes.Add(d); }
                if (fishes.Count > 0 && oil != null)
                {
                    var r = new Recipe { key = "fishoil", title = "Lantern Oil (fish oil)", result = oil, resultCount = 2, canMany = true,
                        line = "\"Boil the fish down on the roaster, skim the oil off the top and strain it through a rag into a bottle. Stinks to high heaven, but it burns clean enough.\" (Two flasks from three raw fish.)" };
                    r.needs.Add(new Need { item = fishes[0], anyOf = fishes.ToArray(), count = 3, label = "Raw fish (any kind)" });
                    r.needs.Add(new Need { item = Def(HolyBomb.BottleId), count = 1 });
                    recipes.Add(r);
                }
                // (2026-10-31, the user) a lantern poured out: it's gone, and you get the oil that was in it, flask by flask
                var lamp = FullestLantern(inv, out int flasks);
                if (lamp != null && oil != null && flasks >= 1)
                {
                    var r = new Recipe { key = DrainKey, title = "Lantern Oil (pour out a lantern)", result = oil, resultCount = flasks,
                        line = "\"Give it here. I'll tip what's left in it into flasks for you — the lamp's no good to me after, mind; the glass is cracked and the wick's burnt down to nothing.\" (" + flasks + (flasks == 1 ? " flask" : " flasks") + " from your fullest lantern; the lantern is gone.)" };
                    r.needs.Add(new Need { item = lamp.Definition, count = 1 });
                    recipes.Add(r);
                }
                var tallow = Def("item_tallow");
                if (tallow != null && oil != null)
                {
                    var r = new Recipe { key = "tallowoil", title = "Lantern Oil (tallow)", result = oil, resultCount = 2, canMany = true,
                        line = "\"That grease the dead lot carry? Melt it down slow, strain it, and it'll burn in your lantern near as well as the real thing.\" (Two flasks from two lumps.)" };
                    r.needs.Add(new Need { item = tallow, count = 2 });
                    r.needs.Add(new Need { item = Def(HolyBomb.BottleId), count = 1 });
                    recipes.Add(r);
                }
            }
            // the end of the chapter: a boat to row away in (once the fog's gone and Ezra's up)
            if (s != null && s.Flags.Has(Escape.FogSceneFlag) && !s.Flags.Has(Escape.BoatFlag))
            {
                var r = new Recipe { key = "boat", title = "A Boat with Oars", result = null,
                    line = "\"Planks off her own deck — ten sound ones. Sailcloth for the seams, pitch to caulk her, and I'll shape you two oars out of the spare. She'll hold the three of us as far as we need.\" (He builds it at the rail.)" };
                r.needs.Add(new Need { item = Def(Escape.PlankId), count = Escape.BoatPlanks });
                r.needs.Add(new Need { item = cloth, count = Escape.BoatCloth });
                r.needs.Add(new Need { item = Def(Escape.PitchId), count = Escape.BoatPitch });
                r.after = n =>
                {
                    var gs = GameSession.Current;
                    if (gs != null) gs.Flags.Set(Escape.BoatFlag, true);
                    if (GhostShipManager.Current != null) GhostShipManager.Current.BuildEndgameProps();
                    UIMessageEvent.Show(Who + " works through the day with your knife and his. By the end of it a boat hangs at the port rail, two oars across her thwarts. \"Now we wait for the moon.\"", new Color(0.95f, 0.88f, 0.7f));
                };
                recipes.Insert(0, r);
            }
            // the Hold Chart: a deck copied in for each leaf you've found
            var chart = Def(HoldChart.ItemId);
            if (!HoldChart.Owns(inv) && chart != null)
            {
                // no book yet: he binds one, with the Gun Deck drawn in from what you tell him (it's never found below)
                var r = new Recipe { key = "chartbind", title = "Bind a Hold Chart", result = chart,
                    line = "\"Want a chart of the hold? Give me some sailcloth and I'll stitch you a book — the Gun Deck I can draw from what you tell me. Then bring me the torn leaves of the other decks and I'll copy them in.\"" };
                r.needs.Add(new Need { item = cloth, count = 2 });
                r.after = n =>
                {
                    var gs = GameSession.Current;
                    if (gs != null) gs.Flags.Set(HoldChart.FoundFlag, true);
                    HoldChart.Cover(1);
                };
                recipes.Add(r);
            }
            if (HoldChart.Owns(inv) && chart != null)
            {
                bool any = false;
                for (int f = 2; f <= HoldFloors.Count; f++)
                {
                    if (HoldChart.Covers(f)) continue;
                    var leaf = Def(HoldChart.LeafId(f));
                    if (leaf == null || inv.CountOf(leaf) <= 0) continue;
                    any = true;
                    int floor = f;
                    var r = new Recipe { key = "chart" + f, title = "Chart: " + HoldFloors.Label(f), result = chart,
                        line = "\"Give it here — and the leaf. Steady hand, bad light... there. " + HoldFloors.Label(f) + ", copied in, stairs and all.\"" };
                    r.needs.Add(new Need { item = chart, count = 1, kept = true });
                    r.needs.Add(new Need { item = leaf, count = 1 });
                    r.after = n => { HoldChart.Cover(floor); UIMessageEvent.Show(Who + " copies " + HoldFloors.Label(floor) + " into the Hold Chart. (" + HoldChart.Covered().Count + " decks charted)", new Color(0.95f, 0.88f, 0.7f)); };
                    recipes.Add(r);
                }
                if (!any)
                {
                    var r = new Recipe { key = "chartinfo", title = "Copy a deck into the chart", result = chart, infoOnly = true,
                        line = "\"Find me a leaf of a deck you haven't got — they're lying about down there, torn out of somebody's log — and I'll copy it into your book.\"" };
                    r.needs.Add(new Need { item = chart, count = 1, kept = true });
                    r.needs.Add(new Need { label = "A chart leaf of that deck (found on it)" });
                    recipes.Add(r);
                }
            }
        }

        static int Have(HeroInventory inv, Need n)
        {
            if (n.item == null || inv == null) return 0;
            if (n.anyOf == null) return inv.CountOf(n.item);
            int sum = 0; foreach (var d in n.anyOf) if (d != null) sum += inv.CountOf(d);
            return sum;
        }

        /// <summary>Use up a need: for "any of these" it takes from each kind in turn until the count is met.</summary>
        static void Take(HeroInventory inv, Need n)
        {
            if (n.anyOf == null) { inv.RemoveItems(n.item, n.count); return; }
            int left = n.count;
            foreach (var d in n.anyOf)
            {
                if (d == null || left <= 0) continue;
                int t = Mathf.Min(left, inv.CountOf(d));
                if (t > 0 && inv.RemoveItems(d, t)) left -= t;
            }
        }

        const string DrainKey = "drainlantern";

        /// <summary>The oil lamp with the most oil, in the bag or in hand, and how many whole flasks it holds.</summary>
        static ItemInstance FullestLantern(HeroInventory inv, out int flasks)
        {
            flasks = 0;
            if (inv == null) return null;
            ItemInstance best = null;
            void Consider(ItemInstance it) { if (it != null && it.Definition.IsOilLamp && (best == null || it.Durability > best.Durability)) best = it; }
            for (int i = 0; i < inv.Bag.Capacity; i++) Consider(inv.Bag[i]);
            Consider(inv.CarriedLight);
            if (best == null) return null;
            flasks = Flasks(best);
            return best;
        }

        /// <summary>Whole flasks of oil in a lamp (one flask is <see cref="ItemDefinition.OilSeconds"/> of light, as when refilling).</summary>
        public static int Flasks(ItemInstance lamp)
        {
            if (lamp == null || !lamp.Definition.IsOilLamp || lamp.Definition.burnSeconds <= 0f) return 0;
            float perFlask = lamp.MaxDurability * lamp.Definition.FlaskSeconds / lamp.Definition.burnSeconds;
            return perFlask <= 0f ? 0 : Mathf.FloorToInt(lamp.Durability / perFlask + 0.001f);
        }

        /// <summary>Pour out the fullest lantern: it's taken away, its oil comes back as flasks.</summary>
        void DrainLantern()
        {
            var lamp = FullestLantern(inv, out int flasks);
            var oil = Def("item_lantern_oil");
            if (lamp == null || oil == null || flasks < 1) { Say("You haven't got a lantern with oil in it.", true); return; }
            if (inv.Bag.SpaceFor(new ItemInstance(oil, flasks)) < flasks) { Say("No room in your bags.", true); return; }
            bool gone = false;
            if (lamp == inv.CarriedLight) gone = inv.TakeHeldLantern() != null;
            else
                for (int i = 0; i < inv.Bag.Capacity && !gone; i++)
                    if (inv.Bag[i] == lamp) gone = inv.Bag.RemoveAt(i, 1);
            if (!gone) return;
            inv.Add(new ItemInstance(oil, flasks));
            inv.NotifyChanged();
            Audio.AudioDirector.Play(Audio.SfxKind.Pickup, 0.8f, 0.7f);
            Say(Who + " tips the " + lamp.Definition.displayName + " into " + (flasks == 1 ? "a flask" : flasks + " flasks") + ". The lamp goes over the side.", false);
            Refresh();
        }

        int CanMake(Recipe r)
        {
            if (r.infoOnly || inv == null) return 0;
            if (r.key == DrainKey) { FullestLantern(inv, out int f); return f >= 1 ? 1 : 0; }
            int can = int.MaxValue;
            foreach (var n in r.needs)
            {
                if (n.item == null) return 0;
                int have = Have(inv, n);
                if (n.kept) { if (have < n.count) return 0; continue; }
                can = Mathf.Min(can, have / Mathf.Max(1, n.count));
            }
            if (!r.canMany) can = Mathf.Min(can, 1);
            return can == int.MaxValue ? 1 : can;
        }

        protected override void Refresh()
        {
            if (detail == null) return;
            if (inv == null && Hero.Current != null) inv = Hero.Current.GetComponent<HeroInventory>();
            BuildRecipes();
            int keep = recipes.FindIndex(r => r.key == selectedKey);
            selected = keep >= 0 ? keep : Mathf.Clamp(selected, 0, Mathf.Max(0, recipes.Count - 1));
            // the list
            while (listButtons.Count < recipes.Count)
            {
                int idx = listButtons.Count;
                var b = UIFactory.Button("Recipe " + idx, listRoot, "", 15, () => { selected = idx; selectedKey = idx < recipes.Count ? recipes[idx].key : null; Refresh(); });
                UIFactory.TopLeft((RectTransform)b.transform, 0f, idx * 38f, ListW - UIScroll.BarW - 8f, 34f);
                listButtons.Add(b);
            }
            if (recipes.Count != listHeightFor) { listHeightFor = recipes.Count; UIScroll.SetHeight(listRoot, recipes.Count * 38f); }
            for (int i = 0; i < listButtons.Count; i++)
            {
                bool on = i < recipes.Count;
                listButtons[i].gameObject.SetActive(on);
                if (!on) continue;
                var r = recipes[i];
                var label = listButtons[i].GetComponentInChildren<Text>();
                int can = CanMake(r);
                label.text = (i == selected ? "» " : "") + r.title + (can > 0 && r.canMany ? "  (" + can + ")" : "");
                label.color = i == selected ? MenuStyle.Gold : can > 0 ? MenuStyle.TextBright : MenuStyle.TextMuted;
            }
            // the recipe
            bool has = recipes.Count > 0;
            empty.text = has ? "" : Who + " shrugs. \"Nothing you've the makings for.\"";
            resultSlot.gameObject.SetActive(has); title.gameObject.SetActive(has); line.gameObject.SetActive(has);
            make.gameObject.SetActive(has); makeAll.gameObject.SetActive(has);
            for (int i = 0; i < needSlots.Count; i++) { needSlots[i].gameObject.SetActive(false); needTexts[i].gameObject.SetActive(false); }
            if (!has) return;
            var rc = recipes[selected];
            selectedKey = rc.key;
            resultSlot.Set(rc.result != null ? new ItemInstance(rc.result, rc.resultCount) : null);
            title.text = rc.title;
            line.text = rc.line;
            for (int i = 0; i < rc.needs.Count && i < needSlots.Count; i++)
            {
                var n = rc.needs[i];
                needSlots[i].gameObject.SetActive(true); needTexts[i].gameObject.SetActive(true);
                needSlots[i].Set(n.item != null ? new ItemInstance(n.item, Mathf.Max(1, n.count)) : null);
                int have = Have(inv, n);
                bool ok = n.item != null && have >= n.count;
                string name = n.item != null && n.label == null ? n.item.displayName : n.label;
                needTexts[i].text = n.item == null ? name : name + (n.kept ? "  (he gives it back)" : "") + "   " + have + " / " + n.count;
                needTexts[i].color = n.item == null ? MenuStyle.TextMuted : ok ? new Color(0.75f, 0.95f, 0.7f) : new Color(1f, 0.5f, 0.45f);
            }
            int canNow = CanMake(rc);
            var lifeNow = GhostShipManager.Current != null ? GhostShipManager.Current.Life : null;
            if (lifeNow != null && lifeNow.Hungry)
            {
                canNow = 0;   // too hungry to work: feed him full first
                Say(Who + " shakes his head. \"Not on an empty belly. Feed me first — properly, till I'm full (" + Mathf.RoundToInt(lifeNow.Food * 100f) + "% now).\"", true);
            }
            make.interactable = canNow > 0;
            make.gameObject.SetActive(!rc.infoOnly);
            makeAll.gameObject.SetActive(!rc.infoOnly && rc.canMany);
            makeAll.interactable = canNow > 1;
            var mt = make.GetComponentInChildren<Text>(); if (mt != null) mt.text = rc.canMany ? "Make one" : "Make it";
        }

        void Make(bool all)
        {
            if (recipes.Count == 0 || inv == null) return;
            var hungry = GhostShipManager.Current != null ? GhostShipManager.Current.Life : null;
            if (hungry != null && hungry.Hungry) { Say(Who + ": \"Not on an empty belly. Feed me till I'm full first.\"", true); return; }
            var r = recipes[Mathf.Clamp(selected, 0, recipes.Count - 1)];
            if (r.key == DrainKey) { DrainLantern(); return; }
            int can = CanMake(r);
            if (can <= 0) { Say("You haven't got what it takes.", true); return; }
            int n = all ? can : 1, made = 0;
            for (int i = 0; i < n; i++)
            {
                bool kept = true;
                foreach (var nd in r.needs) if (!nd.kept && nd.item != null && Have(inv, nd) < nd.count) kept = false;
                if (!kept) break;
                // the result first: no room for it, nothing is used up
                bool resultIsKept = false;
                foreach (var nd in r.needs) if (nd.kept && nd.item == r.result) resultIsKept = true;
                if (!resultIsKept && r.result != null && inv.Bag.SpaceFor(new ItemInstance(r.result, r.resultCount)) < r.resultCount) { Say("No room in your bags.", true); break; }
                foreach (var nd in r.needs) if (!nd.kept && nd.item != null) Take(inv, nd);
                if (!resultIsKept && r.result != null) inv.Add(new ItemInstance(r.result, r.resultCount));
                if (r.givesBack != null && inv.Add(new ItemInstance(r.givesBack, 1)) <= 0 && Hero.Current != null)
                    Interaction.DroppedPile.Drop(Hero.Current.transform.position, Hero.Current.transform.forward, new ItemInstance(r.givesBack, 1));
                made++;
            }
            if (made <= 0) return;
            inv.NotifyChanged();
            Audio.AudioDirector.Play(Audio.SfxKind.Pickup, 0.8f, 1f);
            r.after?.Invoke(made);
            Say(Who + " gets to work. " + (made > 1 ? made + "× " : "") + r.title + (made > 1 ? ", done." : " — done."), false);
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
