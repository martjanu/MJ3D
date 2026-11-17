using Ashvale.Core;
using Ashvale.Interaction;
using Ashvale.Player;
using Ashvale.World;
using UnityEngine;

namespace Ashvale.Mountain
{
    /// <summary>
    /// The old mine's mouth above Emberfall (Chapter VIII): going in saves the game first (a death down there wakes you
    /// at this save, by the village) and takes you to the mine's first level. Once the deep shafts have caved in, the
    /// upper levels stay open for digging.
    /// </summary>
    public class MineEntrance : MonoBehaviour, IInteractable
    {
        public const string Scene = "GreyspineMine", Arrival = "expedition", ExitArrival = "mine_exit";

        /// <summary>From the door's middle, which stands inside the mouth's timbers: the nearest a man can stand is on the
        /// rails' end, about 4.4 m off (the user, 2026-11-17: "I can't get into the mine": it was 3.2 m, out of his reach).</summary>
        public float InteractRange => 5.5f;
        public Vector3 InteractPoint => transform.position;
        public bool CanInteract => true;

        public void Interact(Hero hero)
        {
            var s = GameSession.Current;
            if (s == null) return;
            if (!Application.CanStreamedLevelBeLoaded(Scene)) { UIMessageEvent.Show("The mine's mouth is boarded shut. (Not built yet.)"); return; }
            s.SaveCheckpoint();
            UIMessageEvent.Show("You duck under the timbers into the dark. Cold air breathes out of the hill.", new Color(0.8f, 0.8f, 0.9f));
            s.Travel(Scene, Arrival);
        }
    }
}
