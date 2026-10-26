using Ashvale.Core;
using Ashvale.Interaction;
using Ashvale.Player;
using UnityEngine;

namespace Ashvale.City
{
    /// <summary>
    /// The hidden shrine deep in Vellmark's catacombs (guild job "Below the Graves"): candle stubs, fresh flowers, and three
    /// symbols cut into the stone — a sword, a flame, a dagger. The three "villains" the city curses; someone down here
    /// still remembers them. Placed by the catacombs' DungeonManager on the last floor.
    /// </summary>
    public class ShrineOfThree : MonoBehaviour, IInteractable
    {
        public float range = 2.6f;
        public float InteractRange => range;
        public Vector3 InteractPoint => transform.position;
        public bool CanInteract => true;

        public void Interact(Hero hero)
        {
            var s = World.GameSession.Current;
            bool first = s != null && !s.Flags.Has(CatacombsJob.ShrineSeen);
            if (first) VellmarkStory.Mark(CatacombsJob.ShrineSeen);
            UIMessageEvent.Show(first
                ? "A shrine, hidden where no guard would look. Three symbols cut deep: a sword, a flame, a dagger. The candles are new, and the flowers are fresh. Someone still comes down here to remember the three."
                : "The sword, the flame, the dagger. Fresh flowers.", new Color(0.95f, 0.85f, 0.6f));
        }
    }
}
