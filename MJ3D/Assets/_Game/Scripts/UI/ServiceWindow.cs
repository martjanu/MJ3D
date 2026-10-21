using System.Collections.Generic;
using Ashvale.Core;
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
            buttons = new Button[MaxActions];
            labels = new Text[MaxActions];
            for (int i = 0; i < MaxActions; i++)
            {
                int idx = i;
                buttons[i] = UIFactory.Button("Action " + i, content, "", 17, () => Run(idx));
                UIFactory.TopLeft((RectTransform)buttons[i].transform, 0f, 78f + i * 46f, w, 40f);
                labels[i] = buttons[i].GetComponentInChildren<Text>();
            }
            gold = UIFactory.Text("Gold", content, "", 15, new Color(1f, 0.85f, 0.35f), TextAnchor.LowerRight);
            UIFactory.TopLeft(gold.rectTransform, 0f, 312f, w, 20f);
        }

        Vector3 openedAt;
        string label;

        void OnRequested(ServiceRequestedEvent e)
        {
            if (e.serviceId != ServicePoint.Inn && e.serviceId != ServicePoint.Hearth && e.serviceId != ServicePoint.Campfire && e.serviceId != ServicePoint.SquareFire && e.serviceId != ServicePoint.Fountain && e.serviceId != ServicePoint.LighthouseCot && e.serviceId != Desert.CampTent.ServiceId) return;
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
            switch (service)
            {
                case ServicePoint.Inn:
                    Title.text = "Inn";
                    description.text = "Marta's inn. A warm bed, hot stew and a roof over your head.\n" +
                                       "Sleeping here restores everything and saves the game.";
                    actions.Add(new Action { label = "Rent a room and sleep (" + cfg.innRoomPrice + " g)", enabled = rest.Gold >= cfg.innRoomPrice, run = () => { if (rest.RentRoom()) Close(); } });
                    actions.Add(new Action { label = "Hot meal (" + cfg.mealPrice + " g, +" + Pct(cfg.mealHunger) + " food)", enabled = rest.Gold >= cfg.mealPrice, run = () => rest.BuyMeal() });
                    actions.Add(new Action { label = "Buy bread (" + cfg.breadPrice + " g)", enabled = rest.Gold >= cfg.breadPrice, run = () => rest.BuyBread() });
                    if (rest.Gold < cfg.innRoomPrice)
                        actions.Add(new Action { label = "Work in the kitchen for a free night (" + cfg.workHours.ToString("0") + " h)", enabled = true, run = () => { if (rest.WorkForRoom()) Close(); } });
                    break;
                case ServicePoint.Hearth:
                    Title.text = "Hearth";
                    description.text = "The inn's big fireplace. Tobin lets guests cook here.";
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
                        float hrs = HeroRest.HoursUntil(now, night ? 6f : 18f);
                        actions.Add(new Action { label = (night ? "Sleep until dawn (" : "Sleep until dusk (") + hrs.ToString("0") + " h)", enabled = met, run = () => { if (rest.SleepInLighthouse(hrs)) Close(); } });
                    }
                    break;
                }
                case ServicePoint.Fountain:
                {
                    Title.text = "Fountain";
                    string where = string.IsNullOrEmpty(label) ? "the fountain" : label;
                    var dn = hero.GetComponent<Survival.HeroDesertNeeds>();
                    var bag = hero.GetComponent<HeroInventory>();
                    int skins = 0, empty = 0;
                    if (bag != null) foreach (var it in bag.AllItems()) if (it.Definition.refillable) { skins++; if (it.Durability01 < 0.999f) empty++; }
                    description.text = "Water still runs clear from " + where + ", cold and clean.\n" +
                                       (skins == 0 ? "You have nothing to carry water in." : empty > 0 ? "Your waterskin could use filling." : "Your waterskins are full.");
                    actions.Add(new Action { label = "Drink", enabled = dn != null && dn.Water < 0.995f, run = () => { if (Desert.WaterSource.DrinkHere(hero, where)) { } } });
                    actions.Add(new Action { label = skins == 0 ? "Fill a waterskin (you have none)" : "Fill your waterskin" + (skins > 1 ? "s" : ""), enabled = empty > 0, run = () => Desert.WaterSource.FillHere(hero, where) });
                    break;
                }
                case ServicePoint.Campfire:
                    Title.text = "Campfire";
                    description.text = "A small fire in a quiet corner of the cave. Sleeping here is risky: something may find you.";
                    actions.Add(new Action { label = "Cook raw food (" + rest.RawMeatCount + ")", enabled = rest.RawMeatCount > 0, run = () => rest.CookAll() });
                    float radius = point != null && point.TryGetComponent(out Ashvale.Dungeon.SafeZone sz) ? sz.enemyCheckRadius : 12f;
                    Vector3 fire = point != null ? point.transform.position : hero.transform.position;
                    var inv = hero.GetComponent<HeroInventory>();
                    int scrollIndex = -1;
                    for (int i = 0; i < inv.Bag.Capacity; i++) if (inv.Bag[i] != null && inv.Bag[i].Definition.teleportsToTown) { scrollIndex = i; break; }
                    if (scrollIndex >= 0) actions.Add(new Action { label = "Read Scroll of Teleportation (back to town)", enabled = true, run = () => { if (inv.ReadTeleportScroll(scrollIndex)) Close(); } });
                    actions.Add(new Action { label = "Sleep by the fire (" + cfg.campfireSleepHours.ToString("0") + " h, risky)", enabled = true, run = () => { if (rest.SleepAtCampfire(fire, radius)) Close(); } });
                    break;
                case Desert.CampTent.ServiceId:
                {
                    Title.text = "Camp";
                    description.text = Coast.CoastManager.Current != null ? "Your tent inside the walls of the town square. Sleeping here is safe, restores your energy and saves." : "Your tent and a small fire. Sleeping here is safe and saves.\nDie out in the desert and you wake here, not in Sunwell.";
                    float now = GameSession.Current != null ? GameSession.Current.Clock.Hour : 12f;
                    Vector3 tent = point != null ? point.transform.position : hero.transform.position;
                    {
                        bool night = HeroRest.IsNightHour(now);
                        float hrs = HeroRest.HoursUntil(now, night ? 6f : 18f);
                        actions.Add(new Action { label = (night ? "Sleep until dawn (" : "Sleep until dusk (") + hrs.ToString("0") + " h)", enabled = true, run = () => { if (rest.SleepInTent(tent, hrs)) Close(); } });
                    }
                    actions.Add(new Action { label = "Cook raw food (" + rest.RawMeatCount + ")", enabled = rest.RawMeatCount > 0, run = () => rest.CookAll() });
                    // in Saltreach the tent stays where it was pitched (there's nowhere else to go)
                    if (Coast.CoastManager.Current == null)
                        actions.Add(new Action { label = "Pack up the tent", enabled = true, run = () => { Desert.CampTent.PackUp(); Close(); } });
                    break;
                }
                default:
                    Title.text = "Service";
                    description.text = "";
                    break;
            }
            for (int i = 0; i < MaxActions; i++)
            {
                bool used = i < actions.Count;
                buttons[i].gameObject.SetActive(used);
                if (!used) continue;
                labels[i].text = actions[i].label;
                buttons[i].interactable = actions[i].enabled;
            }
            gold.text = "Gold: " + rest.Gold;
        }

        void Run(int i)
        {
            if (i < 0 || i >= actions.Count || !actions[i].enabled) return;
            actions[i].run();
            if (IsOpen) Refresh();
        }

        static string Pct(float v) => Mathf.RoundToInt(v * 100f) + "%";
    }
}
