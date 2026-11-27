using System.Collections.Generic;
using Ashvale.Core;
using Ashvale.Economy;
using Ashvale.Player;
using Ashvale.Survival;
using Ashvale.World;
using UnityEngine;
using UnityEngine.UI;

namespace Ashvale.UI
{
    /// <summary>
    /// Small window for a service point: a description and a list of actions (inn counter, hearth,
    /// campfire). Rebuilds its button labels and enabled state whenever it refreshes.
    /// </summary>
    public class ServiceWindow : GameWindow
    {
        const int MaxActions = 5;

        struct Action { public string label; public bool enabled; public System.Action run; }

        Text description, gold;
        Button[] buttons;
        // the bed's one row: "Sleep" and how long — a few hours, or right through to the next change of light
        RectTransform sleepRow;
        Button[] sleepChips;
        Text[] sleepLabels;
        static readonly float[] NapHours = { 2f, 4f, 6f, 8f };
        float sleepUntil;
        /// <summary>The longest sleep this place allows now (a fire's hours left; no limit otherwise).</summary>
        float sleepCap = float.MaxValue;
        bool sleepAllowed, sleepShown;
        /// <summary>Only the first nap (two hours) is offered: out in the wild he never sleeps longer at a stretch.</summary>
        bool sleepFixed;
        Text sleepHint;
        const string FullNightHint = "A full night (8 h) gives everything back; a shorter sleep gives back its share.";
        System.Func<float, bool, bool> sleepRun;
        Text[] labels;
        readonly List<Action> actions = new List<Action>(MaxActions);
        string service;
        ServicePoint point;

        protected override string WindowTitle => "Service";
        protected override Vector2 Anchor => new Vector2(0.5f, 0.5f);
        protected override Vector2 Position => new Vector2(0f, 40f);
        protected override Vector2 Size => new Vector2(440f, 400f);

        void OnEnable() => EventBus.Subscribe<ServiceRequestedEvent>(OnRequested);
        void OnDisable() => EventBus.Unsubscribe<ServiceRequestedEvent>(OnRequested);

        protected override void Build(RectTransform content)
        {
            const float w = 412f;
            description = UIFactory.Text("Description", content, "", 16, new Color(0.9f, 0.86f, 0.78f), TextAnchor.UpperLeft);
            UIFactory.TopLeft(description.rectTransform, 2f, 0f, w - 4f, 70f);
            description.horizontalOverflow = HorizontalWrapMode.Wrap;
            sleepRow = UIFactory.Rect("Sleep Row", content, new Vector2(0f, 1f), new Vector2(0f, 1f), Vector2.zero, Vector2.zero);
            UIFactory.TopLeft(sleepRow, 0f, 78f, w, 40f);
            var sl = UIFactory.Text("Sleep", sleepRow, "Sleep", 17, MenuStyle.Gold, TextAnchor.MiddleLeft);
            sl.font = MenuStyle.Display != null ? MenuStyle.Display : sl.font;
            UIFactory.TopLeft(sl.rectTransform, 2f, 0f, 58f, 40f);
            sleepChips = new Button[NapHours.Length + 1];
            sleepLabels = new Text[sleepChips.Length];
            float cx = 62f;
            for (int i = 0; i < sleepChips.Length; i++)
            {
                int idx = i;
                bool last = i == NapHours.Length;
                float cw = last ? w - cx : 52f;
                sleepChips[i] = UIFactory.Button("Sleep " + i, sleepRow, last ? "" : NapHours[i].ToString("0") + " h", 16, () => Sleep(idx));
                UIFactory.TopLeft((RectTransform)sleepChips[i].transform, cx, 0f, cw, 40f);
                sleepLabels[i] = sleepChips[i].GetComponentInChildren<Text>();
                cx += cw + 6f;
            }
            var hint = sleepHint = UIFactory.Text("Hint", sleepRow, "A full night (8 h) gives everything back; a shorter sleep gives back its share.", 13, new Color(0.75f, 0.72f, 0.65f), TextAnchor.UpperLeft);
            hint.horizontalOverflow = HorizontalWrapMode.Wrap;
            UIFactory.TopLeft(hint.rectTransform, 2f, 46f, w - 4f, 20f);
            sleepRow.gameObject.SetActive(false);
            buttons = new Button[MaxActions];
            labels = new Text[MaxActions];
            for (int i = 0; i < MaxActions; i++)
            {
                int idx = i;
                buttons[i] = UIFactory.Button("Action " + i, content, "", 17, () => Run(idx));
                UIFactory.TopLeft((RectTransform)buttons[i].transform, 0f, 78f + i * 46f, w, 40f);
                labels[i] = buttons[i].GetComponentInChildren<Text>();
                labels[i].horizontalOverflow = HorizontalWrapMode.Wrap; labels[i].verticalOverflow = VerticalWrapMode.Truncate;
                labels[i].resizeTextForBestFit = true; labels[i].resizeTextMinSize = 11; labels[i].resizeTextMaxSize = 17;
            }
            gold = UIFactory.Text("Gold", content, "", 15, new Color(1f, 0.85f, 0.35f), TextAnchor.LowerRight);
            UIFactory.TopLeft(gold.rectTransform, 0f, 312f, w, 20f);
        }

        Vector3 openedAt;
        string label;

        void OnRequested(ServiceRequestedEvent e)
        {
            if (e.serviceId != ServicePoint.Inn && e.serviceId != City.VellmarkStory.InnService && e.serviceId != ServicePoint.Hearth && e.serviceId != ServicePoint.Campfire && e.serviceId != ServicePoint.SquareFire && e.serviceId != ServicePoint.Fountain && e.serviceId != ServicePoint.LighthouseCot && e.serviceId != Desert.CampTent.ServiceId && e.serviceId != Voyage.VoyageManager.BunkService
                && e.serviceId != ServicePoint.GalleonTent && e.serviceId != ServicePoint.ManaRoaster && e.serviceId != ServicePoint.WaterFilter && e.serviceId != Ghost.BuddyLife.FeedService && e.serviceId != Ghost.EzraLife.FeedService
                && e.serviceId != Canopy.CanopyStory.HammockService && e.serviceId != Assault.AssaultStory.CampService && e.serviceId != ServicePoint.RopeBucket && e.serviceId != Wildwood.WildwoodCampfire.Service && e.serviceId != Wildwood.WildwoodManager.HideSleepService && e.serviceId != Ghost.FogStairs.ChoiceService && e.serviceId != Ghost.ShipsBoat.LeaveService
                && e.serviceId != Mountain.MadeCampfire.Service && e.serviceId != Mountain.MountainSpring.Service
                && e.serviceId != Mountain.GreyspineStory.HouseBedService && e.serviceId != Mountain.MadeCampfire.LightService && e.serviceId != Mountain.VillageBrazier.Service && e.serviceId != Mountain.GuestHearth.Service && e.serviceId != Mountain.EmberfallLoans.Service) return;   // (the bed's window had a case below but was never let in here: it never opened, 2026-11-17)
            service = e.serviceId;
            point = e.point;
            label = e.label;
            openedAt = Hero.Current != null ? Hero.Current.transform.position : Vector3.zero;
            Open();
        }

        protected override void Update()
        {
            base.Update();
            // Walked away (or something else moved the hero): close.
            var hero = Hero.Current;
            if (IsOpen && hero != null && (point != null
                    ? Ashvale.Interaction.PlayerInteraction.Distance(hero.transform.position, point.transform.position) > point.InteractRange + 2.5f
                    : Ashvale.Interaction.PlayerInteraction.Distance(hero.transform.position, openedAt) > 4f))   // opened by talking to someone
                Close();
            if (IsOpen && Time.frameCount % 15 == 0) Refresh();
        }

        protected override void Refresh()
        {
            if (description == null) return;
            var hero = Hero.Current;
            if (hero == null || !hero.TryGetComponent(out HeroRest rest) || !hero.TryGetComponent(out HeroSurvival sv)) return;
            var cfg = sv.Config;
            actions.Clear();
            sleepShown = false; sleepFixed = false; sleepCap = float.MaxValue;
            switch (service)
            {
                case ServicePoint.Inn:
                    Title.text = "Inn";
                    description.text = "Marta's inn. A warm bed, hot stew and a roof over your head.\n" +
                                       "Sleeping here restores everything and saves the game.";
                    actions.Add(new Action { label = "Rent a room and sleep (" + HeroTrading.FeeFor(cfg.innRoomPrice) + " g)", enabled = rest.Gold >= HeroTrading.FeeFor(cfg.innRoomPrice), run = () => { if (rest.RentRoom()) Close(); } });
                    actions.Add(new Action { label = "Hot meal (" + HeroTrading.FeeFor(cfg.mealPrice) + " g, +" + Pct(cfg.mealHunger) + " food)", enabled = rest.Gold >= HeroTrading.FeeFor(cfg.mealPrice), run = () => rest.BuyMeal() });
                    actions.Add(new Action { label = "Buy bread (" + HeroTrading.FeeFor(cfg.breadPrice) + " g)", enabled = rest.Gold >= HeroTrading.FeeFor(cfg.breadPrice), run = () => rest.BuyBread() });
                    if (rest.Gold < HeroTrading.FeeFor(cfg.innRoomPrice))
                        actions.Add(new Action { label = "Work in the kitchen for a free night (" + cfg.workHours.ToString("0") + " h)", enabled = true, run = () => { if (rest.WorkForRoom()) Close(); } });
                    break;
                case City.VellmarkStory.InnService:
                    Title.text = "The Drowned Gull";
                    description.text = "A harbour inn: salt on the windows, sailors at the tables, a room upstairs.\n" +
                                       "Vellmark adds its city tax to every bill. Sleeping here restores everything and saves the game.";
                    int room = rest.RoomPrice(City.RulersDay.InnTax);
                    actions.Add(new Action { label = "Rent a room and sleep (" + (room - City.RulersDay.InnTax) + " g + " + City.RulersDay.InnTax + " g " + Economy.CityTax.LodgingTax + ")", enabled = rest.Gold >= room, run = () => { if (rest.RentRoom(City.RulersDay.InnTax, City.VellmarkStory.SleptAtInn)) Close(); } });
                    actions.Add(new Action { label = "Hot meal (" + HeroTrading.FeeFor(cfg.mealPrice) + " g, +" + Pct(cfg.mealHunger) + " food)", enabled = rest.Gold >= HeroTrading.FeeFor(cfg.mealPrice), run = () => rest.BuyMeal() });
                    if (rest.Gold < room)
                        actions.Add(new Action { label = "Wash dishes for a free night (" + cfg.workHours.ToString("0") + " h)", enabled = true, run = () => { if (rest.WorkForRoom(City.RulersDay.InnTax)) { City.VellmarkStory.SleptAtInn(); Close(); } } });
                    break;
                case ServicePoint.Hearth:
                    Title.text = label == Canopy.CanopyStory.KitchenFireLabel ? "Kitchen Fire" : "Hearth";
                    description.text = label == Canopy.CanopyStory.KitchenFireLabel
                        ? "Dora's fire, banked in a clay pit on the planks. She lets anyone cook over it, if they don't burn her deck."   // (Chapter X, 2026-11-27)
                        : Mountain.GreyspineManager.Current != null
                        ? "The guest house's long hearth, a fire pit down the middle of the hall. It keeps the cold out, and anyone may cook over it."
                        : "The inn's big fireplace. Tobin lets guests cook here.";
                    actions.Add(new Action { label = "Cook raw food (" + rest.RawMeatCount + ")", enabled = rest.RawMeatCount > 0, run = () => rest.CookAll() });
                    break;
                case ServicePoint.SquareFire:
                    Title.text = "The Old Fire";
                    description.text = "A fire pit in the middle of the square, ringed with sea-smoothed stones. Someone kept it going, once.\nCook your catch here: raw fish isn't food until it's been over a fire.";
                    actions.Add(new Action { label = "Cook raw food (" + rest.RawMeatCount + ")", enabled = rest.RawMeatCount > 0, run = () => rest.CookAll() });
                    break;
                case ServicePoint.LighthouseCot:
                {
                    Title.text = "Spare Cot";
                    bool met = GameSession.Current != null && GameSession.Current.Flags.Has("met_keeper");
                    float now = GameSession.Current != null ? GameSession.Current.Clock.Hour : 12f;
                    description.text = met ? "A narrow cot by the stove, a blanket that smells of lamp oil. Tobias doesn't mind — nothing comes up these stairs."
                                           : "Someone's spare cot. You'd better ask whoever lives here first.";
                    {
                        // only ever to the next change of light: at night until dawn, by day until dusk
                        bool night = HeroRest.IsNightHour(now);
                        bool tobias = Coast.Chapter3Story.WakeForHomeward(now, out float wake) && !night;
                        float hrs = tobias ? Mathf.Max(0.1f, wake - now) : HeroRest.HoursUntil(now, night ? 6f : 18f);
                        ShowSleep(tobias ? "Till he leaves" : night ? "Until dawn" : "Until dusk", hrs, met && !Coast.Chapter3Story.NoSleep, (h, nap) => rest.SleepInLighthouse(h, nap));
                        if (Coast.Chapter3Story.NoSleep) description.text += "\n" + Coast.Chapter3Story.NoSleepLine;
                    }
                    break;
                }
                case ServicePoint.Fountain:
                {
                    string where = string.IsNullOrEmpty(label) ? "the fountain" : label;
                    bool barrel = where == Canopy.CanopyStory.RainBarrelLabel;   // (Chapter X's camp, 2026-11-27)
                    Title.text = where == ServicePoint.WellLabel ? "The Well"   // (Chapter IX's wells, 2026-11-26)
                               : barrel ? "Rain Barrel"
                               : Wildwood.WildwoodManager.Current != null ? "The Water's Edge" : "Fountain";   // (Chapter VII and IX: a river, a stream, a pool)
                    var dn = hero.GetComponent<Survival.HeroDesertNeeds>();
                    var bag = hero.GetComponent<HeroInventory>();
                    int skins = 0, empty = 0;
                    if (bag != null) foreach (var it in bag.AllItems()) if (it.Definition.refillable) { skins++; if (it.Durability01 < 0.999f) empty++; }
                    description.text = (barrel ? "Rainwater, caught off the leaves above. Cool and clean enough.\n" : "Water still runs clear from " + where + ", cold and clean.\n") +
                                       (skins == 0 ? "You have nothing to carry water in." : empty > 0 ? "Your waterskin could use filling." : "Your waterskins are full.");
                    actions.Add(new Action { label = "Drink", enabled = dn != null && dn.Water < 0.995f, run = () => { if (Desert.WaterSource.DrinkHere(hero, where)) { } } });
                    actions.Add(new Action { label = skins == 0 ? "Fill a waterskin (you have none)" : "Fill your waterskin" + (skins > 1 ? "s" : ""), enabled = empty > 0, run = () => Desert.WaterSource.FillHere(hero, where) });
                    break;
                }
                case Mountain.MadeCampfire.LightService:
                {
                    // Chapter VIII: the flint struck: what is the fire built of?
                    var pack = hero.GetComponent<HeroInventory>();
                    Title.text = "Build a Fire";
                    description.text = "Flint and steel in your hand. What do you build the fire of? Split firewood burns long; sticks are soon gone.";
                    foreach (var (firewood, sticks) in Mountain.MadeCampfire.Recipes)
                    {
                        int fw = firewood, st = sticks;
                        string wood = (fw > 0 ? fw + (fw == 1 ? " piece of firewood" : " pieces of firewood") : "") + (fw > 0 && st > 0 ? " and " : "") + (st > 0 ? st + " sticks" : "");
                        int minutes = Mathf.RoundToInt(Mountain.MadeCampfire.BurnFor(fw, st) / 60f * 2f);
                        actions.Add(new Action { label = wood + " (burns " + (minutes / 2f).ToString("0.#") + " min)", enabled = pack != null && pack.CanBuild(fw, st), run = () => { if (pack.LightCampfireWith(fw, st)) Close(); } });
                    }
                    break;
                }
                case Mountain.VillageBrazier.Service:
                {
                    // Chapter VIII: one of Emberfall's braziers, burning (by the village's keeping, or on wood he put on it at night)
                    var brazier = Mountain.VillageBrazier.Using;
                    if (brazier == null || !brazier.Lit) { Close(); return; }
                    Title.text = "Brazier";
                    bool his = brazier.OnHisWood;
                    description.text = "An iron basket of coals on three legs. Stand close: it warms less with every step away." +
                                       (his ? "\nIt burns on the wood you put on it: about " + Mathf.CeilToInt(brazier.SecondsLeft / 60f) + " min more." : "\nThe village keeps it burning till the night.") +
                                       "\nYou can sleep by it, two hours at a time.";
                    Vector3 by = brazier.transform.position;
                    // (if it goes out sooner, its keeper wakes him as it does: 2026-11-17)
                    float left = brazier.HoursLeft;
                    bool cut = left < Mountain.MadeCampfire.SleepHours;
                    float sleepH = cut ? Mathf.Max(0.1f, left) : Mountain.MadeCampfire.SleepHours;
                    actions.Add(new Action { label = "Sleep by the fire (" + Mountain.MadeCampfire.SleepHours.ToString("0") + " h)", enabled = true, run = () => { if (rest.SleepHidden(by, sleepH, true,
                        "You sit down with your back to the brazier's legs, pull your cloak round you and let your head drop...", cut ? brazier.WakeLine : "You wake stiff, your face warm and your back cold.")) Close(); } });
                    if (his)
                    {
                        actions.Add(new Action { label = "Put a stick on it", enabled = true, run = () => brazier.Feed(hero, true) });
                        actions.Add(new Action { label = "Put a piece of firewood on it", enabled = true, run = () => brazier.Feed(hero, false) });
                    }
                    break;
                }
                case Mountain.MadeCampfire.Service:
                {
                    // Chapter VIII: the fire he lit himself (sticks and flint). It burns down: the window goes with it
                    var made = Mountain.MadeCampfire.Using;
                    if (made == null || !made.Burning) { Close(); return; }
                    Title.text = "Your Campfire";
                    description.text = "Three sticks and a spark, and it's the warmest place on the mountain. It warms you and dries you while it burns.\nSitting by it saves the game, and you can sleep by it. Raw meat and fish cook over it.";
                    actions.Add(new Action { label = "Sit by the fire (save)", enabled = true, run = () => made.Sit() });
                    // out on the mountain he sleeps two hours at a time and no more (as in the wild of Chapter VII)
                    Vector3 fireAt = made.transform.position;
                    // two hours, or as long as the fire has left (it won't keep him warm past that)
                    float madeLeft = made.HoursLeft, madeSleep = Mathf.Min(Mountain.MadeCampfire.SleepHours, madeLeft);
                    actions.Add(new Action { label = madeSleep >= Mountain.MadeCampfire.SleepHours - 0.01f ? "Sleep by the fire (" + Mountain.MadeCampfire.SleepHours.ToString("0") + " h)" : "Sleep by the fire (" + madeSleep.ToString("0.#") + " h: as long as it lasts)",
                        enabled = madeSleep >= 0.25f, run = () => { if (rest.SleepHidden(fireAt, madeSleep, true,
                        "You feed the fire, pull your cloak round you and lie down with your back to it...", "You wake stiff, the fire low. The mountain hasn't moved.")) Close(); } });
                    actions.Add(new Action { label = "Cook raw food (" + rest.RawMeatCount + ")", enabled = rest.RawMeatCount > 0, run = () => rest.CookAll() });
                    break;
                }
                case Mountain.MountainSpring.Service:
                {
                    // Chapter VIII: a spring in the rock. Some run clean; some carry the crystal's runoff (look before you drink)
                    var spring = Mountain.MountainSpring.Using;
                    if (spring == null) { Close(); return; }
                    Title.text = "Mountain Spring";
                    var dn = hero.GetComponent<Survival.HeroDesertNeeds>();
                    var bag = hero.GetComponent<HeroInventory>();
                    int skins = 0, empty = 0;
                    if (bag != null) foreach (var it in bag.AllItems()) if (it.Definition.refillable) { skins++; if (it.Durability01 < 0.999f) empty++; }
                    string fill = skins == 0 ? "Fill a waterskin (you have none)" : "Fill your waterskin" + (skins > 1 ? "s" : "");
                    if (spring.poisoned)
                    {
                        description.text = "Water runs out from under the rock, too quick to freeze. It has a violet sheen. Pale dust lies on the wet stones, and whatever grew by it is dead.";
                        actions.Add(new Action { label = "Drink", enabled = dn != null && dn.Water < 0.995f, run = () => spring.DrinkPoisoned(hero) });
                        actions.Add(new Action { label = fill, enabled = skins > 0, run = () => spring.FillPoisoned(hero) });
                        break;
                    }
                    description.text = "Water runs out from under the rock, too quick to freeze. Moss grows where it falls. Cold enough to hurt your teeth, and clean.\n" +
                                       (skins == 0 ? "You have nothing to carry water in." : empty > 0 ? "Your waterskin could use filling." : "Your waterskins are full.");
                    actions.Add(new Action { label = "Drink", enabled = dn != null && dn.Water < 0.995f, run = () => Desert.WaterSource.DrinkHere(hero, "the spring") });
                    actions.Add(new Action { label = fill, enabled = empty > 0, run = () => Desert.WaterSource.FillHere(hero, "the spring") });
                    break;
                }
                case ServicePoint.Campfire:
                    bool saltRing = Dungeon.DungeonManager.Current != null && Dungeon.DungeonManager.Current.IsHold;
                    Title.text = saltRing ? "Salt Circle" : "Campfire";
                    description.text = saltRing ? "A ring of salt on the planks and a lantern that never gutters. The dark keeps its distance here — mostly. You can change your spells while you're inside it."
                                                : "A small fire in a quiet corner of the cave. Sleeping here is risky: something may find you.";
                    if (!saltRing) actions.Add(new Action { label = "Cook raw food (" + rest.RawMeatCount + ")", enabled = rest.RawMeatCount > 0, run = () => rest.CookAll() });
                    float radius = point != null && point.TryGetComponent(out Ashvale.Dungeon.SafeZone sz) ? sz.enemyCheckRadius : 12f;
                    Vector3 fire = point != null ? point.transform.position : hero.transform.position;
                    var inv = hero.GetComponent<HeroInventory>();
                    int scrollIndex = -1;
                    for (int i = 0; i < inv.Bag.Capacity; i++) if (inv.Bag[i] != null && inv.Bag[i].Definition.teleportsToTown) { scrollIndex = i; break; }
                    if (scrollIndex >= 0) actions.Add(new Action { label = Dungeon.DungeonManager.Current != null && Dungeon.DungeonManager.Current.IsHold ? "Read Scroll of Teleportation (up to the deck)" : "Read Scroll of Teleportation (back to town)", enabled = true, run = () => { if (inv.ReadTeleportScroll(scrollIndex)) Close(); } });
                    actions.Add(new Action { label = (saltRing ? "Sleep inside the salt (" : "Sleep by the fire (") + cfg.campfireSleepHours.ToString("0") + " h, risky)", enabled = true, run = () => { if (rest.SleepAtCampfire(fire, radius)) Close(); } });
                    break;
                case Wildwood.WildwoodCampfire.Service:
                case Wildwood.WildwoodManager.HideSleepService:
                {
                    // Chapter VII: a hidden campfire ring, or a place to lie hidden (a thick bush, an empty hut)
                    bool camp = service == Wildwood.WildwoodCampfire.Service;
                    var wm = Wildwood.WildwoodManager.Current;
                    bool saves = wm != null && wm.Search != null && wm.Search.CampfireSaves;
                    Title.text = camp ? "Hidden Camp" : string.IsNullOrEmpty(label) ? "Hiding Place" : label;
                    description.text = camp
                        ? "A ring of old stones out of sight of any path. " + (saves ? "Nobody's close: sitting here saves the game, and you can sleep." : "Too many are looking for you to make camp: you can sleep, but it won't save.")
                        : "Out of sight, if you keep still. Sleeping here lets the hours pass and the search for you cool off.";
                    description.text += "\nTravel by night: fewer people are out, and they see less far.";
                    float now = GameSession.Current != null ? GameSession.Current.Clock.Hour : 12f;
                    bool night = HeroRest.IsNightHour(now);
                    Vector3 at = openedAt;
                    ShowSleep(night ? "Until dawn" : "Until dusk", HeroRest.HoursUntil(now, night ? 6f : 18f), true, (h, nap) => rest.SleepHidden(at, h, camp && saves,
                        camp ? "You bank a tiny fire behind the stones and lie down beside it..." : "You curl up out of sight and close your eyes...",
                        camp ? "You wake by the embers. Nobody came." : "You wake stiff and cold, still hidden."));
                    // out in the wild (a bush, a hollow, a cart: not a bed, not a camp) he sleeps two hours and no more (the
                    // user, 2026-11-15: "in the wild you can sleep only 2 h; there should be no other options")
                    // (and by a hidden camp's fire too: the user, the same day, "by the fire only 2 h as well")
                    if (Wildwood.StarTiers.On && (camp || !(label != null && label.EndsWith("Bed"))))
                    {
                        sleepFixed = true;
                        if (camp) description.text += " Out in the wild you sleep two hours at a time and no more.";
                        else description.text = "Out of sight, if you keep still. You can lie hidden here for as long as you like, or sleep: out in the wild, two hours at a time and no more.";
                        if (Wildwood.HidingPlace.Inside != null) actions.Add(new Action { label = "Stay hidden, awake (right-click to come out)", enabled = true, run = () => Close() });
                    }
                    if (camp) actions.Add(new Action { label = "Cook raw food (" + rest.RawMeatCount + ")", enabled = rest.RawMeatCount > 0, run = () => rest.CookAll() });
                    // the fen's water is foul: over a fire it can be boiled, drunk and carried
                    if (camp && wm != null && wm.ActiveRegion != null && wm.ActiveRegion.fog)
                        actions.Add(new Action { label = "Boil fen water (drink, fill the waterskins)", enabled = true, run = () => Wildwood.WaterEdge.BoilAndFill(hero) });
                    break;
                }
                case Canopy.CanopyStory.HammockService:
                {
                    // Chapter X: his hammock in the camp, under the thatch on the Sleeping Tree (safe; it saves)
                    Title.text = "Your Hammock";
                    description.text = "A rope hammock under the thatch, between Ezra's and a stack of oars. It swings when the wind does.";
                    float now = GameSession.Current != null ? GameSession.Current.Clock.Hour : 12f;
                    bool night = HeroRest.IsNightHour(now);
                    Vector3 at = openedAt;
                    // the night after the war council: nobody sleeps through it (the fire comes before midnight)
                    bool eve = Canopy.CanopyStory.Has(Canopy.CanopyStory.CouncilHeld) && !Canopy.CanopyStory.Has(Canopy.CanopyStory.FireNight);
                    if (eve)
                        ShowSleep("Try to sleep", HeroRest.HoursUntil(now, Canopy.FireNight.StartHour + 0.1f), true, (h, nap) => rest.SleepHidden(at, h, true,
                            "You climb into the hammock. Nobody sleeps much the night before...", "Something wakes you. A horn, far below."));
                    else
                        ShowSleep(night ? "Until dawn" : "Until dusk", HeroRest.HoursUntil(now, night ? 6f : 18f), true, (h, nap) => rest.SleepHidden(at, h, true,
                            "You climb into the hammock. It sways, and the rain ticks on the thatch...", "You wake swaying, high in the green."));
                    break;
                }
                case Assault.AssaultStory.CampService:
                {
                    // Chapter XI: a camp on the way to the Capital — the talk round the fire, sleep until first light (it
                    // saves), cooking, a whetstone, the fever herb brewed. The reeds' camp is cold: no fire, no cooking
                    var camp = Assault.JungleCamp.Current;
                    bool cold = camp != null && camp.cold;
                    Title.text = cold ? "Cold Camp" : "Camp";
                    description.text = cold ? "A hollow in the reeds out of sight of the walls. No fire tonight: they'd see it from the island."
                                            : "A small fire on dry ground, the Three round it. The jungle loud all around.";
                    if (camp != null && camp.Topics != null && !camp.TalkDone)
                        actions.Add(new Action { label = "Sit with the Three and talk", enabled = true, run = () => { Close(); camp.OpenTalk(); } });
                    float now = GameSession.Current != null ? GameSession.Current.Clock.Hour : 12f;
                    bool night = HeroRest.IsNightHour(now) || now >= Assault.MarchDay.Dusk;
                    Vector3 at = openedAt;
                    bool talkFirst = camp != null && camp.Topics != null && !camp.TalkDone;
                    if (night)
                        ShowSleep("Until first light", HeroRest.HoursUntil(now, Assault.MarchDay.Dawn), !talkFirst, (h, nap) => rest.SleepHidden(at, h, true,
                            cold ? "You curl up in the reeds, wet and cold, and close your eyes anyway..." : "You lie down by the fire. The jungle never goes quiet...",
                            cold ? "You wake stiff and damp. Grey light over the water." : "Grey light through the leaves. Vaelor is already up."));
                    else if (Assault.ShoreManager.Current != null && Assault.ShoreManager.Day3)
                        ShowSleep("Wait for dusk", HeroRest.HoursUntil(now, Assault.ShoreManager.DuskHour + 0.05f), true, (h, nap) => rest.SleepHidden(at, h, false,
                            "You lie low in the reeds and watch the light go...", "The sun's gone behind the island. The wind changes."));
                    if (talkFirst) description.text += "\nThe Three are waiting to talk before anyone sleeps.";
                    if (!cold)
                    {
                        actions.Add(new Action { label = "Cook raw food (" + rest.RawMeatCount + ")", enabled = rest.RawMeatCount > 0, run = () => rest.CookAll() });
                        var bag = hero.GetComponent<HeroInventory>();
                        Items.ItemDefinition herb = null, draught = null;
                        if (Core.Services.TryGet(out Items.GameDatabase gdb)) { herb = gdb.FindItem(Assault.AssaultStory.JungleHerb); draught = gdb.FindItem(Assault.AssaultStory.FeverDraught); }
                        int herbs = bag != null && herb != null ? bag.CountOf(herb) : 0;
                        actions.Add(new Action { label = "Brew the herb into a fever draught (" + herbs + ")", enabled = herbs > 0 && draught != null, run = () =>
                        {
                            if (bag == null || !bag.RemoveItems(herb, 1)) return;
                            bag.Add(new Items.ItemInstance(draught, 1));
                            Audio.AudioDirector.Play(Audio.SfxKind.Gather, 0.6f, 0.8f);
                            Core.UIMessageEvent.Show("You steep the leaves until the water goes green and bitter. A draught that keeps.", new Color(0.8f, 0.9f, 0.7f));
                        } });
                    }
                    bool armed = hero.TryGetComponent(out HeroInventory inv2) && inv2.Gear != null && inv2.Gear.Weapon != null;
                    actions.Add(new Action { label = Assault.JungleCamp.Sharpened ? "Your edge is keen (until the next camp)" : "Sharpen your weapon", enabled = armed && !Assault.JungleCamp.Sharpened, run = () => Assault.JungleCamp.Sharpen(hero) });
                    break;
                }
                case Mountain.EmberfallLoans.Service:
                {
                    // Chapter VIII: Bram lends from the village's chest, 50 g at a time, up to 250; 60 back for every 50
                    int loans = Mountain.EmberfallLoans.Loans, free = Mountain.EmberfallLoans.CanBorrow(loans);
                    Title.text = "The Village's Chest";
                    description.text = "Bram lifts the lid of an iron-bound chest. \"The village lends to them that need it. Fifty at a time, " +
                                       Mountain.EmberfallLoans.Repay + " back for every fifty, and no more than " + Mountain.EmberfallLoans.Loan * Mountain.EmberfallLoans.MaxLoans + " owing.\"\n" +
                                       (loans > 0 ? "<color=#FFB070>You owe " + Mountain.EmberfallLoans.Owed + " g (" + loans * Mountain.EmberfallLoans.Loan + " g borrowed). Until it's paid, nobody in Emberfall makes you anything.</color>" : "You owe the village nothing.");
                    for (int k = 1; k <= Mountain.EmberfallLoans.MaxLoans; k++)
                    {
                        int n = k;
                        if (n > free) break;
                        actions.Add(new Action { label = "Borrow " + n * Mountain.EmberfallLoans.Loan + " g (pay back " + Mountain.EmberfallLoans.Owes(n) + ")", enabled = true, run = () => Mountain.EmberfallLoans.Borrow(hero, n) });
                    }
                    if (loans > 0)
                    {
                        actions.Add(new Action { label = "Pay back " + Mountain.EmberfallLoans.Repay + " g", enabled = rest.Gold >= Mountain.EmberfallLoans.Repay, run = () => Mountain.EmberfallLoans.PayBack(hero, 1) });
                        if (loans > 1) actions.Add(new Action { label = "Pay back all of it (" + Mountain.EmberfallLoans.Owed + " g)", enabled = rest.Gold >= Mountain.EmberfallLoans.Owed, run = () => Mountain.EmberfallLoans.PayBack(hero, Mountain.EmberfallLoans.Loans) });
                    }
                    break;
                }
                case Mountain.GuestHearth.Service:
                {
                    // Chapter VIII: the guest house's hearth. Nobody keeps it: it burns on the wood he lays on it, and the
                    // hall is warm only while it does. Warming here costs nothing; only the bed is paid for
                    var gh = Mountain.GuestHearth.Current;
                    if (gh == null) { Close(); return; }
                    Title.text = "Hearth";
                    var pack = hero.GetComponent<HeroInventory>();
                    Items.ItemDefinition stickDef = null, woodDef = null;
                    if (Core.Services.TryGet(out Items.GameDatabase hdb)) { stickDef = hdb.FindItem(Mountain.StickPile.SticksItem); woodDef = hdb.FindItem(Mountain.EmberfallCrafts.Firewood); }
                    int nSticks = pack != null && stickDef != null ? pack.CountOf(stickDef) : 0, nWood = pack != null && woodDef != null ? pack.CountOf(woodDef) : 0;
                    description.text = !gh.Lit
                        ? "The guest house's long hearth, cold: grey ash between the stones. Nobody keeps it. Guests burn their own wood, and warming here costs nothing.\nFor a night's sleep it wants six sticks or two pieces of firewood."
                        : "The long hearth burns: about " + Mathf.Max(1, Mathf.CeilToInt(gh.SecondsLeft / 60f)) + " min of wood on it. The hall is warm.\n" +
                          (gh.LaidForTheNight ? "It's laid for the night: the hall will stay warm however long you sleep." : "<color=#FF9A80>Not enough for a night's sleep: it wants " + gh.StillWants + ".</color>");
                    actions.Add(new Action { label = "Put a stick on it (" + nSticks + ")", enabled = nSticks > 0, run = () => gh.Feed(hero, true) });
                    actions.Add(new Action { label = "Put a piece of firewood on it (" + nWood + ")", enabled = nWood > 0, run = () => gh.Feed(hero, false) });
                    actions.Add(new Action { label = "Cook raw food (" + rest.RawMeatCount + ")", enabled = gh.Lit && rest.RawMeatCount > 0, run = () => rest.CookAll() });
                    break;
                }
                case Mountain.GreyspineStory.HouseBedService:
                {
                    // Chapter VIII: a bed in Emberfall's guest house, paid for by the night (safe; it saves). Only by a hearth
                    // laid for the night (three sticks, or two pieces of firewood): in a cold hall he doesn't lie down
                    int fee = Mountain.GreyspineStory.GuestHouseFee;
                    var gh = Mountain.GuestHearth.Current;
                    // only by a hearth laid for the night, and then as long as he likes (the user, 2026-11-19: "nine sticks or three
                    // firewood and the house is warmed so I can sleep fully; I can't sleep if I haven't laid that much, and I
                    // can choose how long to sleep")
                    bool warm = gh == null || gh.LaidForTheNight;
                    Title.text = "A Bed for the Night";
                    description.text = "A box bed against the logs: straw, two blankets and a white fur. A night costs " + fee + " g, left in the bowl by the door. Sleeping here is safe and saves." +
                                       (!warm ? "\n<color=#FF9A80>" + (gh.Lit ? "The hearth won't last the night: it wants " + gh.StillWants + "." : "The hall is cold. Light the hearth first (six sticks or two pieces of firewood): nobody sleeps in this cold.") + "</color>"
                                        : (gh != null ? "\nThe hearth is laid for the night: sleep as long as you like." : "") +
                                          (rest.Gold < fee ? "\n<color=#FF9A80>" + Mountain.EmberfallLoans.WithHint("You haven't the gold. Warming by the hearth costs nothing.") + "</color>" : ""));
                    float now = GameSession.Current != null ? GameSession.Current.Clock.Hour : 12f;
                    bool night = HeroRest.IsNightHour(now);
                    Vector3 at = openedAt;
                    ShowSleep(night ? "Until dawn" : "Until dusk", HeroRest.HoursUntil(now, night ? 6f : 18f), warm && rest.Gold >= fee, (h, nap) =>
                    {
                        if (gh != null && !gh.LaidForTheNight) { Core.UIMessageEvent.Warn("The hearth won't last the night. Put more wood on it first."); return false; }
                        if (rest.Gold < fee) { Core.UIMessageEvent.Warn(Mountain.EmberfallLoans.WithHint("A night here costs " + fee + " g.")); return false; }
                        if (gh != null) gh.KeepThrough(h);   // warm the whole sleep, however long; what's left of the wood after it is still there
                        bool slept = rest.SleepHidden(at, h, true, "You leave " + fee + " g in the bowl, pull the blankets up to your chin and watch the hearth burn low...", "You wake under the furs, the hearth low. Outside the mountains are white.");
                        if (slept) hero.GetComponent<HeroInventory>().Bag.SpendGold(fee);
                        return slept;
                    });
                    break;
                }
                case Voyage.VoyageManager.BunkService:
                {
                    Title.text = "Your Bunk";
                    float now = GameSession.Current != null ? GameSession.Current.Clock.Hour : 12f;
                    description.text = "A narrow bunk in the little cabin aft, a blanket that smells of tar and salt. The ship creaks you to sleep.";
                    bool night = HeroRest.IsNightHour(now);
                    float hrs = HeroRest.HoursUntil(now, night ? 6f : 18f);
                    bool no = Voyage.VoyageManager.NoSleep;
                    float cap = Voyage.VoyageManager.HoursUntilNoSleep;
                    if (cap < hrs) { hrs = cap; description.text += "\nYou won't sleep past this afternoon — the crew are too restless."; }
                    ShowSleep(night ? "Until dawn" : "Until dusk", hrs, !no, (h, nap) => rest.SleepAboard(h, nap));
                    if (no) description.text += "\n" + Voyage.VoyageManager.NoSleepLine;
                    break;
                }
                case Desert.CampTent.ServiceId:
                {
                    Title.text = "Camp";
                    description.text = Coast.CoastManager.Current != null ? "Your tent inside the walls of the town square. Sleeping here is safe, restores your energy and saves." : "Your tent and a small fire. Sleeping here is safe and saves.\nDie out in the desert and you wake here, not in Sunwell.";
                    float now = GameSession.Current != null ? GameSession.Current.Clock.Hour : 12f;
                    Vector3 tent = point != null ? point.transform.position : hero.transform.position;
                    {
                        bool night = HeroRest.IsNightHour(now);
                        bool tobias = Coast.Chapter3Story.WakeForHomeward(now, out float wake) && !night;
                        float hrs = tobias ? Mathf.Max(0.1f, wake - now) : HeroRest.HoursUntil(now, night ? 6f : 18f);
                        ShowSleep(tobias ? "Till he leaves" : night ? "Until dawn" : "Until dusk", hrs, !Coast.Chapter3Story.NoSleep, (h, nap) => rest.SleepInTent(tent, h, nap));
                        if (Coast.Chapter3Story.NoSleep) description.text += "\n" + Coast.Chapter3Story.NoSleepLine;
                    }
                    actions.Add(new Action { label = "Cook raw food (" + rest.RawMeatCount + ")", enabled = rest.RawMeatCount > 0, run = () => rest.CookAll() });
                    // in Saltreach the tent stays where it was pitched (there's nowhere else to go)
                    if (Coast.CoastManager.Current == null)
                        actions.Add(new Action { label = "Pack up the tent", enabled = true, run = () => { Desert.CampTent.PackUp(); Close(); } });
                    break;
                }
                case ServicePoint.GalleonTent:
                {
                    Title.text = "Tent";
                    description.text = "A patched canvas tent lashed to the galleon's deck. Sleeping here is safe and saves.";
                    float now = GameSession.Current != null ? GameSession.Current.Clock.Hour : 12f;
                    bool night = HeroRest.IsNightHour(now);
                    var gm = Ghost.GhostShipManager.Current;
                    float taken = gm != null ? gm.BuddyAsleepFor : 0f;
                    if (taken > 0f) description.text += "\n" + gm.BuddyName + " is asleep in it — there's no room for two. He'll be up in about " + Mathf.Max(1, Mathf.CeilToInt(taken)) + " h.";
                    bool dying = gm != null && gm.Life != null && gm.Life.Down && !gm.Life.Fed && !gm.Life.Dead;
                    if (dying) description.text += "\nNot with " + gm.BuddyName + " lying at the rail. Get food into him first.";
                    ShowSleep(night ? "Until dawn" : "Until dusk", HeroRest.HoursUntil(now, night ? 6f : 18f), taken <= 0f && !dying, (h, nap) => rest.SleepOnGalleon(h, nap));
                    if (taken > 0f)
                    {
                        float wait = taken + 0.1f;
                        actions.Add(new Action { label = "Wait until he wakes (" + wait.ToString("0.#") + " h)", enabled = true,
                            run = () => { if (rest.WaitFor(wait, "You sit down against the mast and wait. " + gm.BuddyName + " snores in the tent.", gm.BuddyName + " crawls out of the tent, yawning. The tent is yours.")) Close(); } });
                    }
                    break;
                }
                case ServicePoint.ManaRoaster:
                {
                    Title.text = "Mana Roaster";
                    int raw = rest.RawMeatCount;
                    int per = Ghost.GhostShipManager.ManaPerCook;
                    int can = per > 0 ? Mathf.FloorToInt(hero.Mana.Current / per) : raw;
                    int n = Mathf.Min(raw, can);
                    description.text = "A squat iron box from the Kittiwake's galley, its lid scratched with runes. No fire, no smoke: charge it with a little mana and it roasts whatever's inside.\n" +
                                       "Cooking costs " + per + " mana a piece." + (raw > 0 && n < raw ? "\nNot enough mana for all of it — it will cook " + n + "." : "");
                    actions.Add(new Action { label = raw == 0 ? "Cook raw food (nothing raw)" : "Cook raw food (" + n + (n < raw ? " of " + raw : "") + ", " + (n * per) + " mana)", enabled = n > 0,
                        run = () => { int k = Mathf.Min(rest.RawMeatCount, per > 0 ? Mathf.FloorToInt(hero.Mana.Current / per) : rest.RawMeatCount); if (k <= 0) return; int done = rest.CookAll(k); if (done > 0) hero.Mana.Spend(done * per); } });
                    break;
                }
                case Ghost.ShipsBoat.LeaveService:
                {
                    Title.text = "The Boat";
                    description.text = "Ten planks off her own deck, caulked with pitch and sailcloth, two oars. The moon is full and the sea is clear to the horizon. " +
                                       "Ezra and your crewmate are waiting by the rail.\n(Your game is saved first.)";
                    actions.Add(new Action { label = "Lower the boat and leave the galleon", enabled = true, run = () =>
                    {
                        Close();
                        var gs = GameSession.Current;
                        if (gs != null && gs.SaveGame()) UIMessageEvent.Show("Game saved.", new Color(0.7f, 0.8f, 0.9f));
                        Cinematics.LowerBoatCutscene.Play();
                    } });
                    actions.Add(new Action { label = "Not yet", enabled = true, run = () => Close() });
                    break;
                }
                case Ghost.FogStairs.ChoiceService:
                {
                    Title.text = "The Black Stairs";
                    var fs = FindFirstObjectByType<Ghost.FogStairs>();
                    var bag = hero.GetComponent<HeroInventory>();
                    int scroll = -1, scrolls = 0;
                    for (int i = 0; i < bag.Bag.Capacity; i++) if (bag.Bag[i] != null && bag.Bag[i].Definition.teleportsToTown) { if (scroll < 0) scroll = i; scrolls += bag.Bag[i].Count; }
                    description.text = "Fog pours up the steps, cold as a cellar. The stairs go down to the gun deck. A teleport scroll would take you straight to the Chained Hall." + (scrolls == 0 ? "\nYou have no teleport scroll." : "");
                    actions.Add(new Action { label = "Down the stairs (the gun deck)", enabled = fs != null, run = () => { Close(); fs.Go(GameSession.ArriveHoldTop); } });
                    int si = scroll;
                    actions.Add(new Action { label = "Read a teleport scroll: to the Chained Hall (" + scrolls + " left)", enabled = si >= 0, run = () => { Close(); bag.ReadTeleportScroll(si); } });
                    break;
                }
                case Ghost.BuddyLife.FeedService:
                {
                    var gm = Ghost.GhostShipManager.Current;
                    var life = gm != null ? gm.Life : null;
                    Title.text = "Feed " + (gm != null ? gm.BuddyName : "him");
                    var bag = hero.GetComponent<HeroInventory>();
                    var kinds = new List<Items.ItemDefinition>();
                    if (bag != null) foreach (var it in bag.AllItems()) if (Ghost.BuddyLife.Nourishes(it.Definition) > 0f && !kinds.Contains(it.Definition)) kinds.Add(it.Definition);
                    // and what he has on him (food you handed him, his own catch): yours to give him too
                    var his = new List<Items.ItemDefinition>();
                    foreach (var it in World.WorldStash.Buddy) if (it != null && Ghost.BuddyLife.Nourishes(it.Definition) > 0f && !his.Contains(it.Definition)) his.Add(it.Definition);
                    foreach (var d in his) if (!kinds.Contains(d)) kinds.Add(d);
                    kinds.Sort((a, b) => Ghost.BuddyLife.Nourishes(b).CompareTo(Ghost.BuddyLife.Nourishes(a)));
                    description.text = life == null || !life.Down ? "He's on his feet." : life.Fed ? "He's eating already. Give him an hour." :
                        kinds.Count == 0 ? "He's lying on the deck, barely breathing. You have nothing he could eat — find food, fast." :
                        "He's lying on the deck, grey-faced, barely breathing. Choose what to feed him:";
                    if (life != null && life.Down && !life.Fed)
                        for (int k = 0; k < kinds.Count && k < MaxActions; k++)
                        {
                            var d = kinds[k];
                            int have = 0; foreach (var it in bag.AllItems()) if (it.Definition == d) have += it.Count;
                            int hisCount = 0; foreach (var it in World.WorldStash.Buddy) if (it != null && it.Definition == d) hisCount += it.Count;
                            string from = have > 0 ? "(" + have + ")" : "(his: " + hisCount + ")";
                            actions.Add(new Action { label = d.displayName + " " + from + "  +" + Mathf.RoundToInt(Ghost.BuddyLife.Nourishes(d) * 100f) + "% food", enabled = true,
                                run = () => { if (have > 0 ? life.Feed(d) : life.FeedFromHisThings(d)) Close(); } });
                        }
                    break;
                }
                case Ghost.EzraLife.FeedService:
                {
                    Title.text = "Feed Ezra";
                    var bag = hero.GetComponent<HeroInventory>();
                    var kinds = new List<Items.ItemDefinition>();
                    if (bag != null) foreach (var it in bag.AllItems()) if (Ghost.EzraLife.Nourishes(it.Definition) > 0f && !kinds.Contains(it.Definition)) kinds.Add(it.Definition);
                    // and what your crewmate carries (his catch, food you gave him): his to share
                    var crew = Ghost.GhostShipManager.Current;
                    bool crewAlive = crew != null && crew.Life != null && !crew.Life.Dead;
                    if (crewAlive) foreach (var it in World.WorldStash.Buddy) if (it != null && Ghost.EzraLife.Nourishes(it.Definition) > 0f && !kinds.Contains(it.Definition)) kinds.Add(it.Definition);
                    foreach (var it in World.WorldStash.Ezra) if (it != null && Ghost.EzraLife.Nourishes(it.Definition) > 0f && !kinds.Contains(it.Definition)) kinds.Add(it.Definition);
                    kinds.Sort((a, b) => Ghost.EzraLife.Nourishes(b).CompareTo(Ghost.EzraLife.Nourishes(a)));
                    bool down = Ghost.EzraLife.Down;
                    int left = Ghost.EzraLife.MinutesLeft;
                    description.text = (down ? "He's lying by the deckhouse, barely breathing. About " + (left >= 60 ? left / 60 + " h " + left % 60 + " min" : left + " min") + " left to get food into him."
                                             : "He's on his feet. Food: " + Mathf.RoundToInt(Ghost.EzraLife.Food * 100f) + "%.") +
                                       (kinds.Count == 0 ? "\nNeither you nor your crewmate has anything he could eat. Fish, cooked or raw — catch some at the rail." : "\nChoose what to give him:");
                    for (int k = 0; k < kinds.Count && k < MaxActions; k++)
                    {
                        var d = kinds[k];
                        int have = 0; foreach (var it in bag.AllItems()) if (it.Definition == d) have += it.Count;
                        int hisCount = 0; if (crewAlive) foreach (var it in World.WorldStash.Buddy) if (it != null && it.Definition == d) hisCount += it.Count;
                        int ownCount = 0; foreach (var it in World.WorldStash.Ezra) if (it != null && it.Definition == d) ownCount += it.Count;
                        // yours first, then his own, then your crewmate's
                        var src = have > 0 ? null : ownCount > 0 ? World.WorldStash.Ezra : World.WorldStash.Buddy;
                        string from = have > 0 ? "(" + have + ")" : ownCount > 0 ? "(his: " + ownCount + ")" : "(" + crew.BuddyName + "'s: " + hisCount + ")";
                        actions.Add(new Action { label = d.displayName + " " + from + "  +" + Mathf.RoundToInt(Ghost.EzraLife.Nourishes(d) * 100f) + "% food", enabled = Ghost.EzraLife.Food < 0.98f,
                            run = () => { if (Ghost.EzraLife.Feed(d, src)) Close(); } });
                    }
                    break;
                }
                case ServicePoint.WaterFilter:
                {
                    Title.text = "Water Filter";
                    var dn = hero.GetComponent<Survival.HeroDesertNeeds>();
                    var bag = hero.GetComponent<HeroInventory>();
                    var sess = GameSession.Current;
                    const string WKey = Ghost.GhostShipManager.FilterWaterKey, SKey = Ghost.GhostShipManager.FilterSaltKey;
                    int stored = sess != null ? sess.Flags.Number(WKey, 0) : 0;
                    int saltReady = sess != null ? sess.Flags.Number(SKey, 0) : 0;
                    bool clogged = saltReady >= Ghost.GhostShipManager.FilterSaltMax;
                    int skins = 0, empty = 0;
                    if (bag != null) foreach (var it in bag.AllItems()) if (it.Definition.refillable) { skins++; if (it.Durability01 < 0.999f) empty++; }
                    Services.TryGet(out Items.GameDatabase wdb);
                    var sea = wdb != null ? wdb.FindItem("item_bucket_seawater") : null;
                    var pail = wdb != null ? wdb.FindItem("item_bucket_empty") : null;
                    var saltDef = wdb != null ? wdb.FindItem(Ghost.HolyBomb.SaltId) : null;
                    int buckets = sea != null && bag != null ? bag.CountOf(sea) : 0;
                    description.text = "A barrel of sand, charcoal and cloth. Seawater in at the top, drinkable water out of the bottom.\n" +
                                       "Clean water: " + (stored == 0 ? "none" : stored + " / " + Ghost.GhostShipManager.FilterMax + " drinks") +
                                       "     Salt on the cloth: " + saltReady + " / " + Ghost.GhostShipManager.FilterSaltMax +
                                       (clogged ? "\nThe cloth is caked solid with salt — nothing gets through. Scrape it off." : "") +
                                       (skins == 0 ? "\nYou have nothing to carry water in." : "");
                    // (2026-10-31, the user) a full barrel still takes seawater, for the salt: the clean water runs over the
                    // top, the salt stays on the cloth
                    bool barrelFull = stored >= Ghost.GhostShipManager.FilterMax;
                    actions.Add(new Action { label = clogged ? "Pour in seawater (clogged with salt)" : buckets == 0 ? "Pour in seawater (no full bucket)" : barrelFull ? "Pour in seawater (barrel full: for the salt)" : "Pour in seawater (+" + Ghost.GhostShipManager.BucketDrinks + ")",
                        enabled = buckets > 0 && !clogged, run = () =>
                        {
                            bool overflow = sess.Flags.Number(WKey, 0) >= Ghost.GhostShipManager.FilterMax;
                            if (!bag.RemoveItems(sea, 1)) return;
                            if (pail != null) bag.Bag.Add(new Items.ItemInstance(pail, 1));
                            sess.Flags.SetNumber(WKey, Mathf.Min(Ghost.GhostShipManager.FilterMax, sess.Flags.Number(WKey, 0) + Ghost.GhostShipManager.BucketDrinks));
                            int left = Random.Range(1, 6);   // every bucket leaves its salt on the cloth: 1-5 pinches
                            int salt = sess.Flags.Number(SKey, 0) + left;
                            sess.Flags.SetNumber(SKey, salt);
                            Audio.AudioDirector.Play(Audio.SfxKind.Splash, 0.4f, 1.3f);
                            UIMessageEvent.Show(salt >= Ghost.GhostShipManager.FilterSaltMax
                                ? "You tip the bucket in. The water barely seeps through — the cloth is crusted grey with salt. Scrape it before the next bucket."
                                : overflow
                                ? "You tip the bucket in. The barrel's already full, and the clean water runs over the rim onto the deck, but it leaves " + left + " pinch" + (left == 1 ? "" : "es") + " of salt on the cloth. You keep the empty bucket."
                                : "You tip the bucket into the filter. Clean drops start to fall into the barrel, and it leaves " + left + " pinch" + (left == 1 ? "" : "es") + " of salt on the cloth. You keep the empty bucket.", new Color(0.6f, 0.85f, 1f));
                        } });
                    actions.Add(new Action { label = saltReady > 0 ? "Scrape off the salt (" + saltReady + ")" : "Scrape off the salt (none yet)", enabled = saltReady > 0 && saltDef != null, run = () =>
                        {
                            int have = sess.Flags.Number(SKey, 0);
                            int got = 0; for (int i = 0; i < have; i++) { if (bag.Bag.Add(new Items.ItemInstance(saltDef, 1)) <= 0) break; got++; }
                            sess.Flags.SetNumber(SKey, have - got);
                            if (got > 0) UIMessageEvent.Show("You scrape the grey crust off the filter cloth: " + got + " pinch" + (got == 1 ? "" : "es") + " of sea salt." + (have - got > 0 ? " Your bag can't take the rest." : ""), new Color(0.9f, 0.9f, 0.85f));
                            else UIMessageEvent.Warn("Your bag is full.");
                        } });
                    actions.Add(new Action { label = "Drink (1)", enabled = stored >= 1 && dn != null && dn.Water < 0.995f, run = () =>
                        { if (Desert.WaterSource.DrinkHere(hero, "the filter")) sess.Flags.SetNumber(WKey, Mathf.Max(0, sess.Flags.Number(WKey, 0) - 1)); } });
                    actions.Add(new Action { label = skins == 0 ? "Fill waterskin (you have none)" : empty == 0 ? "Fill waterskin (it's full)" : "Fill waterskin (" + Ghost.GhostShipManager.SkinDrinks + ")",
                        enabled = empty > 0 && stored >= Ghost.GhostShipManager.SkinDrinks, run = () =>
                        { if (Desert.WaterSource.FillHere(hero, "the filter")) sess.Flags.SetNumber(WKey, Mathf.Max(0, sess.Flags.Number(WKey, 0) - Ghost.GhostShipManager.SkinDrinks)); } });
                    break;
                }
                case ServicePoint.RopeBucket:
                {
                    Title.text = "Bucket on a Rope";
                    var bag = hero.GetComponent<HeroInventory>();
                    Services.TryGet(out Items.GameDatabase wdb);
                    var sea = wdb != null ? wdb.FindItem("item_bucket_seawater") : null;
                    var pail = wdb != null ? wdb.FindItem("item_bucket_empty") : null;
                    int full = sea != null && bag != null ? bag.CountOf(sea) : 0, emptyB = pail != null && bag != null ? bag.CountOf(pail) : 0;
                    description.text = "A spar lashed out over the rail, a block, and a rope going down into the fog. Somewhere below, the bucket knocks against the hull." +
                                       (full > 0 ? "\nYou're carrying a full bucket already — take it to the filter." : emptyB > 0 ? "\nTie your empty bucket on and let it down." : "");
                    actions.Add(new Action { label = "Haul up a bucket of seawater", enabled = full == 0 && sea != null, run = () =>
                    {
                        if (emptyB > 0) bag.RemoveItems(pail, 1);
                        if (bag.Bag.Add(new Items.ItemInstance(sea, 1)) <= 0) { UIMessageEvent.Warn("Your bag is full."); if (emptyB > 0) bag.Bag.Add(new Items.ItemInstance(pail, 1)); return; }
                        Audio.AudioDirector.Play(Audio.SfxKind.Splash, 0.5f, 0.9f);
                        UIMessageEvent.Show("Hand over hand, the bucket comes up out of the fog, slopping black seawater. Too salt to drink — the filter will clean it.", new Color(0.6f, 0.85f, 1f));
                        Close();
                    } });
                    break;
                }
                default:
                    Title.text = "Service";
                    description.text = "";
                    break;
            }
            sleepRow.gameObject.SetActive(sleepShown);
            if (sleepHint != null) sleepHint.text = sleepFixed ? "Two hours give back a quarter of a night's rest." : FullNightHint;
            if (sleepShown)
                for (int i = 0; i < sleepChips.Length; i++)
                {
                    bool last = i == NapHours.Length;
                    // a nap must end before the light changes (that's what the last chip is for)
                    sleepChips[i].interactable = sleepAllowed && (sleepFixed ? i == 0 : last || NapHours[i] < sleepUntil - 0.25f) && (last ? sleepUntil : NapHours[i]) <= sleepCap + 0.01f;   // (not longer than the fire lasts)
                    bool chipShown = !sleepFixed || i == 0;
                    if (sleepChips[i].gameObject.activeSelf != chipShown) sleepChips[i].gameObject.SetActive(chipShown);
                }
            // the window grows to fit: the text never runs under the buttons, and a long label shrinks to fit its button
            float descH = Mathf.Max(40f, Mathf.Ceil(description.preferredHeight) + 4f);
            var dr = description.rectTransform; dr.sizeDelta = new Vector2(dr.sizeDelta.x, descH);
            ((RectTransform)sleepRow.transform).anchoredPosition = new Vector2(0f, -(descH + 8f));
            float top = descH + 8f + (sleepShown ? 76f : 0f);
            int shown = 0;
            for (int i = 0; i < MaxActions; i++)
            {
                bool used = i < actions.Count;
                ((RectTransform)buttons[i].transform).anchoredPosition = new Vector2(0f, -(top + i * 46f));
                buttons[i].gameObject.SetActive(used);
                if (!used) continue;
                shown++;
                labels[i].text = actions[i].label;
                buttons[i].interactable = actions[i].enabled;
            }
            gold.text = "Gold: " + rest.Gold;
            float goldY = top + shown * 46f + 2f;
            ((RectTransform)gold.transform).anchoredPosition = new Vector2(0f, -goldY);
            if (Root != null) Root.sizeDelta = new Vector2(Root.sizeDelta.x, Mathf.Max(220f, goldY + 22f + 70f));
        }

        void ShowSleep(string untilLabel, float untilHours, bool allowed, System.Func<float, bool, bool> run)
        {
            sleepShown = true;
            sleepAllowed = allowed;
            sleepUntil = untilHours;
            sleepRun = run;
            sleepLabels[NapHours.Length].text = untilLabel + " (" + untilHours.ToString("0.#") + " h)";
        }

        void Sleep(int i)
        {
            if (!sleepShown || !sleepAllowed || sleepRun == null) return;
            bool last = i >= NapHours.Length;
            float h = last ? sleepUntil : NapHours[i];
            if (sleepFixed && i != 0) return;
            if (!last && !sleepFixed && h >= sleepUntil - 0.25f) return;
            if (h > sleepCap + 0.01f) { Core.UIMessageEvent.Warn("The fire won't last that long. Put more wood on it, or sleep less."); return; }
            if (sleepRun(h, !last)) { Audio.AudioDirector.Play(Audio.SfxKind.Sleep, 0.8f); Close(); }
        }

        void Run(int i)
        {
            if (i < 0 || i >= actions.Count || !actions[i].enabled) return;
            Audio.AudioDirector.Play(Audio.WindowSounds.ForAction(actions[i].label), 0.8f);   // each choice its own sound
            actions[i].run();
            if (IsOpen) Refresh();
        }

        static string Pct(float v) => UIFormat.Percent(v);
    }
}
