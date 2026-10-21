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
            int filled = hero.TryGetComponent(out HeroInventory inv) ? inv.RefillDrinks() : 0;
            if (!dn.TemperatureMatters)
            {
                // the coast: just clean water (and the waterskin filled)
                UIMessageEvent.Show("You drink from " + label + (filled > 0 ? " and fill your waterskin." : ". Cold, clean water."), new Color(0.6f, 0.85f, 1f));
                Audio.AudioDirector.Play(Audio.SfxKind.Eat, 0.6f, 1.4f);
                if (filled > 0) GameSession.Mark("ch3_filled_skin");
                return;
            }
            var s = World.GameSession.Current;
            bool night = s != null && s.Clock != null && s.Clock.IsNight;
            if (night)
            {
                // the desert night turns the water ice-cold: you come out of it frozen through
                dn.ChangeTemperature(-1f - dn.BodyTemp + 0.005f);
                UIMessageEvent.Warn("You plunge into " + label + " — the night water is ice-cold! Get warm, fast.");
            }
            else
            {
                dn.ChangeTemperature(-dn.BodyTemp * 0.8f);
                UIMessageEvent.Show("You drink deeply from " + label + " and splash your face. Cool, clean water.", new Color(0.6f, 0.85f, 1f));
            }
            Audio.AudioDirector.Play(Audio.SfxKind.Eat, 0.6f, 1.4f);
        }
    }
}
