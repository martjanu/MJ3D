using Ashvale.Interaction;
using Ashvale.Player;
using UnityEngine;

namespace Ashvale.Canopy
{
    /// <summary>
    /// The table on the Command deck with the government's plans laid out on it (Chapter X): click it and the pages open
    /// (<see cref="UI.PlansBookWindow"/>), the island first, so the player gets a feel for what is waiting.
    /// </summary>
    public class PlansTable : MonoBehaviour, IInteractable
    {
        public float InteractRange => 2.6f;
        public Vector3 InteractPoint => transform.position;
        public bool CanInteract => true;

        public void Interact(Hero hero)
        {
            Audio.AudioDirector.Play(Audio.SfxKind.UiTick, 0.6f, 0.7f, transform.position);   // paper lifted off the table
            UI.PlansBookWindow.ShowPage(UI.PlansBookWindow.Island);
        }
    }
}
