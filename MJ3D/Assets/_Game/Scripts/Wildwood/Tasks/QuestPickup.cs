using Ashvale.Core;
using Ashvale.Interaction;
using Ashvale.Player;
using UnityEngine;

namespace Ashvale.Wildwood
{
    /// <summary>
    /// Something a task needs, lying where it would be (a coil of rope on a hut's wall, a bundle of planks at the
    /// woodcutters' camp, the fenwort on the mere's island): click to take it, once (<see cref="KeyPrefix"/> + id).
    /// </summary>
    public class QuestPickup : MonoBehaviour, IInteractable
    {
        public const string KeyPrefix = "ch7_got_";
        public string id;
        public string itemId;
        public string line = "You take it.";
        /// <summary>Hidden once taken (the thing itself: a coil, a bundle, a plant).</summary>
        public GameObject visual;

        public float InteractRange => 2.4f;
        public Vector3 InteractPoint => transform.position;
        public bool CanInteract => !Taken;
        public bool Taken => WildTasks.Has(KeyPrefix + id);

        void Start() { if (visual != null) visual.SetActive(!Taken); }

        public void Interact(Hero hero)
        {
            if (Taken || hero == null || !hero.IsAlive) return;
            if (!WildTasks.Give(hero, itemId)) { UIMessageEvent.Warn("No room in your bag."); return; }
            WildwoodStory.Mark(KeyPrefix + id);
            if (visual != null) visual.SetActive(false);
            Audio.AudioDirector.Play(Audio.SfxKind.Pickup, 0.7f, 1f, transform.position);
            UIMessageEvent.Show(line, new Color(0.8f, 0.9f, 0.7f));
        }
    }
}
