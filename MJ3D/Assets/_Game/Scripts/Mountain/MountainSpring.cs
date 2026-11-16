using Ashvale.Core;
using Ashvale.Interaction;
using Ashvale.Player;
using Ashvale.World;
using UnityEngine;

namespace Ashvale.Mountain
{
    /// <summary>
    /// A spring in the mountains (Chapter VIII; the user, 2026-11-16: "the mountains must have springs to fill up with
    /// water"): water running out from under a rock, too quick to freeze. Right-click opens its window
    /// (<see cref="Service"/>): drink, or fill the waterskins. Some carry the crystal's runoff
    /// (<see cref="poisoned"/>: violet water, dead grass, the kit's GK_SpringPoisoned): drinking there poisons him and
    /// hardly helps his thirst, filling a waterskin there spoils the whole skin (it poisons when drunk from, until it's
    /// rinsed at clean water), and nothing tells him which is which but what he sees.
    /// </summary>
    public class MountainSpring : MonoBehaviour, IInteractable
    {
        /// <summary>The service window's id for a spring.</summary>
        public const string Service = "c8_spring";
        /// <summary>Marked the first time he drinks from a poisoned one.</summary>
        public const string DrankBadFlag = "ch8_drank_bad_spring";
        /// <summary>What a mouthful of the runoff does: 80 a second for 5 s, 400 in all (the user, 2026-11-16). It hardly
        /// helps his thirst at the spring.</summary>
        public const float PoisonPerSecond = 80f, PoisonSeconds = 5f, BadWater = 0.15f;

        /// <summary>The spring whose window is open.</summary>
        public static MountainSpring Using { get; private set; }

        public bool poisoned;
        public float range = 2.8f;

        public float InteractRange => range;
        public Vector3 InteractPoint => transform.position;
        public bool CanInteract => true;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => Using = null;

        public void Interact(Hero hero)
        {
            Using = this;
            EventBus.Publish(new ServiceRequestedEvent { serviceId = Service, at = transform.position });
        }

        /// <summary>He drinks the crystal's runoff: a little water, and poison.</summary>
        public void DrinkPoisoned(Hero hero)
        {
            if (hero == null || !hero.TryGetComponent(out Survival.HeroDesertNeeds dn)) return;
            dn.Drink(BadWater);
            Poison(hero, gameObject);
            Audio.AudioDirector.Play(Audio.SfxKind.Eat, 0.6f, 1.4f);
            UIMessageEvent.Warn(GreyspineStory.Has(DrankBadFlag)
                ? "Metal on your tongue, and your stomach turns. The violet water again."
                : "It tastes of metal, and your stomach turns. The water's poisoned: the violet ones carry what the mine left behind.");
            GreyspineStory.Mark(DrankBadFlag);
        }

        /// <summary>The violet water's poison (at the spring, or from a skin filled there).</summary>
        public static void Poison(Hero hero, GameObject source)
        {
            if (hero != null && hero.TryGetComponent(out Combat.StatusEffects fx)) fx.ApplyPoison(PoisonPerSecond, PoisonSeconds, source);
        }

        /// <summary>He fills his waterskins here: every one of them is poisoned now, whatever was in it.</summary>
        public void FillPoisoned(Hero hero)
        {
            int n = hero != null && hero.TryGetComponent(out HeroInventory inv) ? inv.PoisonDrinks() : 0;
            if (n == 0) { UIMessageEvent.Show("Your waterskins are already full of this."); return; }
            Audio.AudioDirector.Play(Audio.SfxKind.Pickup, 0.6f, 0.9f);
            UIMessageEvent.Show("You fill " + (n == 1 ? "your waterskin" : n + " waterskins") + " at the spring. The water in the neck of the skin has a violet tint.", new Color(0.8f, 0.7f, 0.95f));
        }
    }
}
