using Ashvale.Interaction;
using Ashvale.Player;
using UnityEngine;

namespace Ashvale.Throne
{
    /// <summary>
    /// A thing to use in the Keep (placed by the Keep builder; <see cref="KeepManager"/> decides what happens): the stairs
    /// up to the next level (open once that level's fight is won), the crewmate at his desk in the archives, the Vault's
    /// secret door (only he knows it) and its chest, and the door behind the throne (only his key opens it).
    /// </summary>
    public class KeepPoint : MonoBehaviour, IInteractable
    {
        public enum Kind { Stairs, CrewmateDesk, VaultDoor, VaultChest, SanctumDoor }
        public Kind kind;
        /// <summary>For stairs: the level they lead to (<see cref="ThroneStory"/> levels).</summary>
        public int toLevel;
        public float range = 3.2f;

        public float InteractRange => range;
        public Vector3 InteractPoint => transform.position;
        public bool CanInteract => KeepManager.Current != null && !Cinematics.Cutscene.Active && gameObject.activeInHierarchy;
        public void Interact(Hero hero) { if (KeepManager.Current != null) KeepManager.Current.Use(this); }
    }
}
