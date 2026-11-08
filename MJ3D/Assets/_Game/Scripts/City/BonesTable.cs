using Ashvale.Interaction;
using Ashvale.Player;
using UnityEngine;

namespace Ashvale.City
{
    /// <summary>
    /// One of Bones' tables (<see cref="BonesGame"/>): click it to sit down and play; the table screen
    /// (<see cref="UI.BonesTableWindow"/>) takes over. Seat 0 is yours (the camera looks over your shoulder from
    /// <see cref="camPoint"/>), seat 2 faces you across the felt (the dealer's, or the gambler's at your own table), seats 1
    /// and 3 are for whoever else is in for the night. Built by VellmarkInteriorsBuilder.
    /// </summary>
    public class BonesTable : MonoBehaviour, IInteractable
    {
        public Transform[] seats = new Transform[4];
        public Transform camPoint;
        /// <summary>The corner table you can buy from the boss: there you're the house.</summary>
        public bool ownTable;
        public string dealerLook = "beggar", dealerName = "Old Coll";
        public GameObject diePrefab, coinsPrefab;

        public float InteractRange => 2.4f;
        public Vector3 InteractPoint => transform.position;
        public bool CanInteract => !UI.BonesTableWindow.IsOpen;

        public void Interact(Hero hero)
        {
            var s = World.GameSession.Current; if (s == null) return;
            if (ownTable && !s.Flags.Has(BonesGame.OwnTableFlag))
            {
                Core.UIMessageEvent.Show("The corner table. Vesper Kine rents it out: " + BonesGame.OwnTableFee + " gold, and you play the house.", new Color(0.9f, 0.8f, 0.6f));
                return;
            }
            UI.BonesTableWindow.Show(this);
        }
    }
}
