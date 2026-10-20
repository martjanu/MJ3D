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
    /// The road out of the Sunscar (Chapter III): only a hero with a full travel outfit may set off — clothes
    /// against both the midday sun and the night cold, sand goggles, a bag, and water and food for three days
    /// and three nights. Otherwise the signpost lists what is still missing.
    /// </summary>
    public class TravelKitGate : MonoBehaviour, Interaction.IInteractable
    {
        public const int WaterNeeded = 6, FoodNeeded = 6;
        /// <summary>The "Return Home" objectives: a full outfit gathered, and setting off on the coast road.</summary>
        public const string OutfitFlag = "ch2_outfit_ready", DepartureFlag = "ch3_departure";
        float checkAt;

        // ticks the "full outfit" objective as soon as the hero carries everything the road needs
        void Update()
        {
            if (Time.time < checkAt) return;
            checkAt = Time.time + 2f;
            var s = World.GameSession.Current;
            var hero = Player.Hero.Current;
            if (s == null || hero == null || s.Flags.Has(OutfitFlag)) return;
            if (Missing(hero).Count == 0) { s.Flags.Set(OutfitFlag, true); s.Quests.OnKeyEvent(Quests.ObjectiveKind.Flag, OutfitFlag); Core.UIMessageEvent.Show("Your outfit is complete. The coast road starts at the signpost by Sunwell's north gate.", new Color(1f, 0.85f, 0.55f)); }
        }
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
            if (dn.Protection(false) < ProtectionNeeded) miss.Add("warm clothes for the nights (the wool wrap round your neck, fur-lined boots)");
            int water = 0, food = 0; bool goggles = false, kit = false;
            foreach (var it in inv.AllItems())
            {
                var d = it.Definition;
                if (d.id == CampTent.KitItemId) kit = true;
                if (d.restoreWater >= 0.3f) water += it.Count;
                else if (d.restoreHunger > 0f) food += it.Count;
            }
            for (int i = 0; i < Items.Equipment.SlotCount; i++) { var g = inv.Gear[(Items.WornSlot)i]; if (g != null && g.Definition.stormProtection) goggles = true; }
            if (!goggles) miss.Add("sand goggles worn on your face for the storms");
            if (!kit) miss.Add(World.GameSession.Current != null && World.GameSession.Current.HasCamp ? "your camp kit (your tent is still pitched out in the sand: pack it up)" : "a camp kit for the nights on the road");
            bool bag = false;
            for (int b = 0; b < Player.HeroInventory.BagSlotCount; b++) if (inv.WornBag(b) != null) bag = true;
            if (!bag) miss.Add("a bag on your back");
            if (water < WaterNeeded) miss.Add("water for three days (" + water + "/" + WaterNeeded + " waterskins)");
            if (food < FoodNeeded) miss.Add("food for three days (" + food + "/" + FoodNeeded + ")");
            return miss;
        }

        /// <summary>One line of the "Return Home" to-do list.</summary>
        public struct Need { public string text; public bool done; public bool kit; }

        /// <summary>
        /// The crossing outfit as a to-do list (shown under the quest objective): every piece of clothing, goggles,
        /// kit, bag, and the water and food counts. A clothing line is also ticked once that protection is already
        /// reached some other way.
        /// </summary>
        public static List<Need> Checklist(Player.Hero hero)
        {
            var list = new List<Need>();
            var inv = hero != null ? hero.GetComponent<Player.HeroInventory>() : null;
            var dn = hero != null ? hero.GetComponent<Survival.HeroDesertNeeds>() : null;
            if (inv == null || dn == null) return list;
            bool sun = dn.Protection(true) >= ProtectionNeeded, cold = dn.Protection(false) >= ProtectionNeeded;
            var worn = new HashSet<string>();
            bool goggles = false;
            for (int i = 0; i < Items.Equipment.SlotCount; i++)
            {
                var g = inv.Gear[(Items.WornSlot)i];
                if (g == null) continue;
                worn.Add(g.Definition.id);
                if (g.Definition.stormProtection) goggles = true;
            }
            int water = 0, food = 0; bool kit = false;
            foreach (var it in inv.AllItems())
            {
                var d = it.Definition;
                if (d.id == CampTent.KitItemId) kit = true;
                if (d.restoreWater >= 0.3f) water += it.Count;
                else if (d.restoreHunger > 0f) food += it.Count;
            }
            bool bag = false;
            for (int b = 0; b < Player.HeroInventory.BagSlotCount; b++) if (inv.WornBag(b) != null) bag = true;
            list.Add(new Need { text = "Desert robe (worn)", done = sun || worn.Contains("item_desert_robe") });
            list.Add(new Need { text = "Sun hat (worn)", done = sun || worn.Contains("item_sun_hat") });
            list.Add(new Need { text = "Sand veil (worn)", done = sun || worn.Contains("item_sand_veil") });
            list.Add(new Need { text = "Wool wrap round the neck (worn)", done = cold || worn.Contains("item_wool_wrap") });
            list.Add(new Need { text = "Fur-lined boots (worn)", done = cold || worn.Contains("item_furlined_boots") });
            list.Add(new Need { text = "Sand goggles worn on the face", done = goggles });
            list.Add(new Need { text = "Camp kit (Elder Oshane's tent: she'll give it to you when you have the rest)", done = kit, kit = true });
            list.Add(new Need { text = "A bag on your back", done = bag });
            list.Add(new Need { text = "Water  " + Mathf.Min(water, WaterNeeded) + " / " + WaterNeeded + " waterskins", done = water >= WaterNeeded });
            list.Add(new Need { text = "Food  " + Mathf.Min(food, FoodNeeded) + " / " + FoodNeeded, done = food >= FoodNeeded });
            return list;
        }

        public void Interact(Player.Hero hero)
        {
            var st = World.GameSession.Current;
            if (st != null && !st.Flags.Has(Chapter2Story.SiegeDone))
            {
                Core.UIMessageEvent.Show("The coast road: three days and three nights of open sand, north. Gather everything on your list, then speak with Elder Oshane before you go.", new Color(1f, 0.85f, 0.55f));
                return;
            }
            var miss = Missing(hero);
            if (miss.Count > 0)
            {
                Core.UIMessageEvent.Warn("The coast road: three days and three nights of open sand. You still need " + string.Join(", ", miss.ToArray()) + ".");
                return;
            }
            var s = World.GameSession.Current;
            if (s != null) { s.Flags.Set("ch3_ready", true); s.Flags.Set(OutfitFlag, true); s.Flags.Set(DepartureFlag, true); s.Quests.OnKeyEvent(Quests.ObjectiveKind.Flag, OutfitFlag); s.Quests.OnKeyEvent(Quests.ObjectiveKind.Flag, DepartureFlag); }
            StartCoroutine(Ready());
        }

        IEnumerator Ready()
        {
            Core.UIMessageEvent.Show("You are ready for the long road to the coast. Somewhere beyond it: a ship, and the way home.", new Color(1f, 0.85f, 0.55f));
            yield return new WaitForSecondsRealtime(1.5f);
            UI.StoryScreen.ShowChapterTwoEnding();   // the chapter's statistics, like after Chapter I
        }
    }
}
