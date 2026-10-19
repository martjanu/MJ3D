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
            if (Missing(hero).Count == 0) { s.Flags.Set(OutfitFlag, true); s.Quests.OnKeyEvent(Quests.ObjectiveKind.Flag, OutfitFlag); Core.UIMessageEvent.Show("Your outfit is complete. The coast road waits in the north.", new Color(1f, 0.85f, 0.55f)); }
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

        public void Interact(Player.Hero hero)
        {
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
            UI.ScreenPrompt.Show("CHAPTER III", "The Long Road — coming soon", new Color(1f, 0.82f, 0.5f));
            yield return new WaitForSecondsRealtime(3.5f);
            UI.ScreenPrompt.Hide();
        }
    }
}
