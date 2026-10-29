using Ashvale.Core;
using Ashvale.Interaction;
using Ashvale.Player;
using Ashvale.World;
using UnityEngine;

namespace Ashvale.Wildwood
{
    /// <summary>
    /// A hidden campfire spot (2–3 a region): sitting at it saves the game while the search level is at 0–1 stars, and
    /// opens the camp window (sleep until dusk or dawn, cook). Too many looking for him, and he can only sleep.
    /// </summary>
    public class WildwoodCampfire : MonoBehaviour, IInteractable
    {
        /// <summary>The service the camp window opens for (sleep, cook).</summary>
        public const string Service = "c7_campfire";
        /// <summary>Its number within the chapter (region × 10 + 1, 2, 3; saved as where he last saved).</summary>
        public int spot;

        public float InteractRange => 2.6f;
        public Vector3 InteractPoint => transform.position;
        public bool CanInteract => true;

        public void Interact(Hero hero)
        {
            var wm = WildwoodManager.Current;
            if (wm != null) wm.SitAt(this);
            EventBus.Publish(new ServiceRequestedEvent { serviceId = Service, at = transform.position });
        }
    }
}
