using Ashvale.Core;
using Ashvale.Interaction;
using Ashvale.Player;
using UnityEngine;

namespace Ashvale.World
{
    /// <summary>A service was used (inn counter, hearth, campfire...). The service window opens for it.</summary>
    public struct ServiceRequestedEvent { public string serviceId; public ServicePoint point; public string label; public Vector3 at; }

    /// <summary>
    /// Right-click target for a town or dungeon service: the inn counter, the hearth, a campfire, a shop
    /// counter. Services with a window publish <see cref="ServiceRequestedEvent"/>; placeholders just
    /// show their message.
    /// </summary>
    public class ServicePoint : MonoBehaviour, IInteractable
    {
        public const string Inn = "inn";
        public const string Hearth = "hearth";
        public const string Campfire = "campfire";
        /// <summary>Saltreach: the fire pit in the town-hall square (cooking).</summary>
        public const string SquareFire = "square_fire";
        /// <summary>Saltreach: a fountain or well (drink, or fill the waterskin).</summary>
        public const string Fountain = "fountain";
        /// <summary>Saltreach: the spare cot in the lighthouse (sleep, once you've met the keeper).</summary>
        public const string LighthouseCot = "lighthouse_cot";
        /// <summary>Chapter IV, the galleon's deck: the tent, the mana roaster and the water filter.</summary>
        public const string GalleonTent = "c4_tent", ManaRoaster = "c4_roaster", WaterFilter = "c4_filter", RopeBucket = "c4_rope_bucket";

        /// <summary>A well's label: its water window is "The Well" (Chapter IX, 2026-11-26).</summary>
        public const string WellLabel = "the well";

        public string serviceId;
        [Tooltip("What the window calls the place (\"the well\"); empty: the service's own word.")]
        public string label;
        [TextArea] public string message;
        public float range = 2.4f;
        [Tooltip("Closed while the keeper who runs this service is away (shops at night).")]
        public bool needsKeeper;

        public float InteractRange => range;
        public Vector3 InteractPoint => transform.position;
        public bool CanInteract => true;

        public void Interact(Hero hero)
        {
            if (needsKeeper && Npc.NpcBrain.HasKeeper(serviceId) && Npc.NpcBrain.KeeperOnDuty(serviceId) == null)
            {
                UIMessageEvent.Show("Closed. Come back in the morning.");
                return;
            }
            if (!string.IsNullOrEmpty(serviceId)) EventBus.Publish(new ServiceRequestedEvent { serviceId = serviceId, point = this, label = string.IsNullOrEmpty(label) ? null : label });
            else if (!string.IsNullOrEmpty(message)) UIMessageEvent.Show(message);
        }
    }
}
