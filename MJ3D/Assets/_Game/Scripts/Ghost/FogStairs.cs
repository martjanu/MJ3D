using Ashvale.Core;
using Ashvale.Interaction;
using Ashvale.Player;
using UnityEngine;

namespace Ashvale.Ghost
{
    /// <summary>The black stair in the galleon's deckhouse: it goes down into the hull, and fog pours up out of it.
    /// Not yet: the hero stops at the top.</summary>
    public class FogStairs : MonoBehaviour, IInteractable
    {
        [Tooltip("Where the hero stands at the top (local).")]
        public Vector3 front;
        float nextLine;

        public float InteractRange => 1.6f;
        public Vector3 InteractPoint => transform.TransformPoint(front);
        public bool CanInteract => true;

        static readonly string[] Lines =
        {
            "Pitch black down there. Cold air pours up the steps, and the fog with it. Not yet.",
            "You put a foot on the first step. Something below shifts — or the ship does. You step back.",
            "Nothing but darkness, and the smell of a hold that's been shut for a hundred years. Not yet.",
        };
        int line;

        public void Interact(Hero hero)
        {
            if (hero == null || Time.time < nextLine) return;
            nextLine = Time.time + 1.5f;
            hero.Movement.Stop();
            UIMessageEvent.Show(Lines[line % Lines.Length], new Color(0.75f, 0.8f, 0.88f));
            line++;
        }
    }
}
