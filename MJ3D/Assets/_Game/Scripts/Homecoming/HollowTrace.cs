using Ashvale.Core;
using Ashvale.Interaction;
using Ashvale.Player;
using UnityEngine;

namespace Ashvale.Homecoming
{
    /// <summary>Something the one who digs left behind on the Hollow's upper floors (Chapter IX): a cold camp and a scrap
    /// of writing. Click it to read; the first reading is a story flag.</summary>
    public class HollowTrace : MonoBehaviour, IInteractable
    {
        public string flag;
        [TextArea] public string text;

        public float InteractRange => 2.6f;
        public Vector3 InteractPoint => transform.position;
        public bool CanInteract => true;

        public void Interact(Hero hero)
        {
            UIMessageEvent.Show(text, new Color(0.92f, 0.86f, 0.7f));
            HomecomingStory.Mark(flag);
        }
    }
}
