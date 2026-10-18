using System.Collections;
using System.Collections.Generic;
using Ashvale.AI;
using Ashvale.Core;
using Ashvale.Interaction;
using Ashvale.Player;
using Ashvale.World;
using UnityEngine;

namespace Ashvale.Desert
{
    /// <summary>
    /// Runs the Sunscar (Chapter II): places the hero (the teleport arrival beside the village, loads, returns),
    /// starts the "Return Home" quest on the first arrival, faster regen inside the village, and autosaves when the
    /// hero walks in. Points of interest are discovered by walking near them (saved as flags "poi_&lt;id&gt;").
    /// </summary>
    public class DesertManager : MonoBehaviour
    {
        public const string ReturnHomeQuest = "q_ch2_return_home";
        [SerializeField, Range(1f, 10f)] float regenMultiplier = 4f;

        public static DesertManager Current { get; private set; }
        readonly List<DesertPoi> pois = new List<DesertPoi>();
        float nextCheck;
        bool wasInVillage = true;

        void Awake() => Current = this;

        void OnDestroy()
        {
            if (Current == this) Current = null;
            if (Hero.Current != null) Hero.Current.RegenMultiplier = 1f;
        }

        public void Register(DesertPoi p) { if (!pois.Contains(p)) pois.Add(p); }
        public IReadOnlyList<DesertPoi> Pois => pois;

        IEnumerator Start()
        {
            yield return null;
            var session = GameSession.Current;
            string id = session != null && !string.IsNullOrEmpty(session.ArrivalId) ? session.ArrivalId : GameSession.ArriveChapter2;
            bool firstArrival = id == GameSession.ArriveChapter2 && session != null && !session.Flags.Has("ch2_arrived");
            if (id == GameSession.ArriveLoad && session != null) GameSession.PlaceHero(session.LoadPosition, session.LoadYaw);
            else
            {
                var spawn = SpawnPoint.Find(id) ?? SpawnPoint.Find(GameSession.ArriveChapter2);
                if (spawn != null) GameSession.PlaceHero(spawn.transform.position, spawn.transform.eulerAngles.y);
            }
            if (session != null) session.Arrived("The Sunscar", "Far from home");
            if (firstArrival) StartCoroutine(FirstArrival(session));
        }

        IEnumerator FirstArrival(GameSession session)
        {
            session.Flags.Set("ch2_arrived", true);
            session.Flags.Set("chapter2_started", true);
            var hero = Hero.Current;
            if (hero != null)
            {
                hero.RestoreAll();
                if (hero.TryGetComponent(out Survival.HeroDesertNeeds dn)) dn.Restore(0f, 0.8f);
            }
            yield return new WaitForSeconds(1.2f);
            UI.ScreenPrompt.Show("CHAPTER II", "The Sunscar", new Color(1f, 0.82f, 0.5f));
            yield return new WaitForSecondsRealtime(3.5f);
            UI.ScreenPrompt.Hide();
            UIMessageEvent.Show("Sand, everywhere. The light took you far from Ashvale... There are houses to the north.", new Color(1f, 0.9f, 0.7f));
            session.StartQuest(ReturnHomeQuest);
        }

        void Update()
        {
            var hero = Hero.Current;
            var climate = DesertClimate.Current;
            if (hero == null || Time.unscaledTime < nextCheck) return;
            nextCheck = Time.unscaledTime + 0.5f;
            bool inVillage = climate != null && climate.InVillage;
            hero.RegenMultiplier = inVillage ? regenMultiplier : 1f;
            if (inVillage && !wasInVillage)
            {
                UIMessageEvent.Show("Sunwell village: shade, water and a cool breeze.", new Color(0.85f, 0.95f, 0.75f));
                var s = GameSession.Current;
                if (s != null && s.SaveGame()) UIMessageEvent.Show("Game saved", new Color(0.8f, 0.9f, 0.7f));
            }
            wasInVillage = inVillage;
            foreach (var p in pois) if (p != null) p.CheckDiscovered(hero.transform.position);
        }
    }

    /// <summary>A place in the desert the world map shows once found (village, oasis, temple, canyon, ruins).</summary>
    public class DesertPoi : MonoBehaviour
    {
        public string id = "poi";
        public string displayName = "Place";
        public string icon = "map_portal";
        public float discoverRadius = 30f;
        [TextArea] public string discoverMessage;

        public bool Discovered => GameSession.Current != null && GameSession.Current.Flags.Has("poi_" + id);

        void Start() { if (DesertManager.Current != null) DesertManager.Current.Register(this); }

        public void CheckDiscovered(Vector3 heroPos)
        {
            if (Discovered) return;
            Vector3 d = heroPos - transform.position; d.y = 0f;
            if (d.magnitude > discoverRadius) return;
            var s = GameSession.Current;
            s.Flags.Set("poi_" + id, true);
            s.Quests.OnKeyEvent(Quests.ObjectiveKind.Flag, "poi_" + id);
            UIMessageEvent.Show("Discovered: " + displayName + (string.IsNullOrEmpty(discoverMessage) ? "" : "  —  " + discoverMessage), new Color(1f, 0.85f, 0.5f));
            Audio.AudioDirector.Play(Audio.SfxKind.QuestDone, 0.6f, 1.2f);
        }
    }

    /// <summary>Water you can drink from (the village pool, wells): fills the water bar and cools you down.</summary>
    public class WaterSource : MonoBehaviour, IInteractable
    {
        public float range = 3f;
        public string label = "the pool";
        public float InteractRange => range;
        public Vector3 InteractPoint => transform.position;
        public bool CanInteract => true;

        public void Interact(Hero hero)
        {
            if (!hero.TryGetComponent(out Survival.HeroDesertNeeds dn)) return;
            dn.Drink(1f);
            dn.ChangeTemperature(-dn.BodyTemp * 0.8f);
            UIMessageEvent.Show("You drink deeply from " + label + " and splash your face. Cool, clean water.", new Color(0.6f, 0.85f, 1f));
            Audio.AudioDirector.Play(Audio.SfxKind.Eat, 0.6f, 1.4f);
        }
    }

    /// <summary>A sealed entrance in the desert (the temple and the canyon, opened in a later update).</summary>
    public class SealedEntrance : MonoBehaviour, IInteractable
    {
        [TextArea] public string message = "The way is blocked.";
        public float InteractRange => 3.5f;
        public Vector3 InteractPoint => transform.position;
        public bool CanInteract => true;
        public void Interact(Hero hero) => UIMessageEvent.Show(message, new Color(1f, 0.85f, 0.6f));
    }
}

namespace Ashvale.Desert
{
    /// <summary>A cactus you can cut for cooling pulp; it grows back after a day.</summary>
    public class CactusHarvest : MonoBehaviour, Interaction.IInteractable
    {
        float readyAtHour = -1f;
        public float InteractRange => 2.4f;
        public Vector3 InteractPoint => transform.position;
        public bool CanInteract => true;

        static float Now() { var s = World.GameSession.Current; return s != null && s.Clock != null ? (s.Clock.Day - 1) * 24f + s.Clock.Hour : Time.time / 37.5f; }

        public void Interact(Player.Hero hero)
        {
            if (Now() < readyAtHour) { Core.UIMessageEvent.Show("This cactus has already been cut. It needs a day to grow back."); return; }
            if (!Core.Services.TryGet(out Items.GameDatabase db)) return;
            var def = db.FindItem("item_cactus_pulp");
            var inv = hero.GetComponent<Player.HeroInventory>();
            if (def == null || inv == null) return;
            if (inv.Add(new Items.ItemInstance(def, 2)) <= 0) return;
            readyAtHour = Now() + 24f;
            Core.UIMessageEvent.Show("You cut away the spines and take two handfuls of cold pulp.", new Color(0.6f, 0.9f, 0.5f));
            Audio.AudioDirector.Play(Audio.SfxKind.Gather, 0.6f, 1.1f);
        }
    }
}

namespace Ashvale.Desert
{
    /// <summary>
    /// The road out of the Sunscar (Chapter III): only a hero with a full travel outfit may set off — clothes
    /// against both the midday sun and the night cold, sand goggles, a bag, and water and food for three days
    /// and three nights. Otherwise the signpost lists what is still missing.
    /// </summary>
    public class TravelKitGate : MonoBehaviour, Interaction.IInteractable
    {
        public const int WaterNeeded = 6, FoodNeeded = 6;
        public const float ProtectionNeeded = 0.4f;
        public float InteractRange => 3.5f;
        public Vector3 InteractPoint => transform.position;
        public bool CanInteract => true;

        public static List<string> Missing(Player.Hero hero)
        {
            var miss = new List<string>();
            var inv = hero.GetComponent<Player.HeroInventory>();
            var dn = hero.GetComponent<Survival.HeroDesertNeeds>();
            if (inv == null || dn == null) { miss.Add("everything"); return miss; }
            if (dn.Protection(true) < ProtectionNeeded) miss.Add("clothes against the sun (robe, hat, veil)");
            if (dn.Protection(false) < ProtectionNeeded) miss.Add("warm clothes for the nights (wool wrap, fur-lined boots)");
            int water = 0, food = 0; bool goggles = false;
            foreach (var it in inv.AllItems())
            {
                var d = it.Definition;
                if (d.stormProtection) goggles = true;
                if (d.restoreWater >= 0.3f) water += it.Count;
                else if (d.restoreHunger > 0f) food += it.Count;
            }
            for (int i = 0; i < Items.Equipment.SlotCount; i++) { var g = inv.Gear[(Items.WornSlot)i]; if (g != null && g.Definition.stormProtection) goggles = true; }
            if (!goggles) miss.Add("sand goggles for the storms");
            bool bag = false;
            for (int b = 0; b < Player.HeroInventory.BagSlotCount; b++) if (inv.WornBag(b) != null) bag = true;
            if (!bag) miss.Add("a bag on your back");
            if (water < WaterNeeded) miss.Add("water for three days (" + water + "/" + WaterNeeded + " waterskins)");
            if (food < FoodNeeded) miss.Add("food for three days (" + food + "/" + FoodNeeded + ")");
            return miss;
        }

        public void Interact(Player.Hero hero)
        {
            var miss = Missing(hero);
            if (miss.Count > 0)
            {
                Core.UIMessageEvent.Warn("The coast road: three days and three nights of open sand. You still need " + string.Join(", ", miss.ToArray()) + ".");
                return;
            }
            var s = World.GameSession.Current;
            if (s != null) s.Flags.Set("ch3_ready", true);
            StartCoroutine(Ready());
        }

        IEnumerator Ready()
        {
            Core.UIMessageEvent.Show("You are ready for the long road to the coast. Somewhere beyond it: a ship, and the way home.", new Color(1f, 0.85f, 0.55f));
            UI.ScreenPrompt.Show("CHAPTER III", "The Long Road — coming soon", new Color(1f, 0.82f, 0.5f));
            yield return new WaitForSecondsRealtime(3.5f);
            UI.ScreenPrompt.Hide();
        }
    }
}
