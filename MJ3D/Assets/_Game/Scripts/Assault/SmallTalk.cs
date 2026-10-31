using Ashvale.Interaction;
using Ashvale.Player;
using UnityEngine;

namespace Ashvale.Assault
{
    /// <summary>
    /// A word with one of the Three on the shore's scouting day (design §9: small talk): each click, their next line,
    /// over their head. The lines are Claude's; the user corrects them.
    /// </summary>
    public class SmallTalk : MonoBehaviour, IInteractable
    {
        public JungleWalker.Who who;
        int next;

        public float InteractRange => 2.6f;
        public Vector3 InteractPoint => transform.position;
        public bool CanInteract => true;

        public static string[] Lines(JungleWalker.Who w)
        {
            switch (w)
            {
                case JungleWalker.Who.Ezra: return new[]
                {
                    "See that gate in the harbour wall? Tonight that's mine. I've been looking forward to it for a week.",
                    "Don't worry about me. Worry about the gate.",
                    "If you see a lot of guards running south tonight, that's me being popular.",
                };
                case JungleWalker.Who.Nyx: return new[]
                {
                    "The bell tower, by the Water Gate. One guard, one rope. He won't pull it.",
                    "Watch the patrols, not the walls. Walls don't move. People do.",
                    "Get some rest this afternoon. You'll be underground and wet all night.",
                };
                default: return new[]
                {
                    "The Mage Tower's in the second ring, north-east. The ward on the Iron Gate is fed from its roof.",
                    "When you see the violet flash, it means go. Whoever you are, wherever you are: go.",
                    "If the water rises in the tunnels, keep your head up and wait for me. I'll find you.",
                };
            }
        }

        public void Interact(Hero hero)
        {
            var lines = Lines(who);
            SpeechBubble.Say(transform, who.ToString(), lines[next % lines.Length], JungleWalker.Colour(who));
            next++;
        }
    }
}
