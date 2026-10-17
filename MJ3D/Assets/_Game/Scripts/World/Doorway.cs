using Ashvale.Core;
using Ashvale.Interaction;
using Ashvale.Player;
using UnityEngine;

namespace Ashvale.World
{
    /// <summary>
    /// Right-click target in the world that either takes the hero to another scene (dungeon entrance)
    /// or just shows a message (building doors and the closed south gate until their steps are built).
    /// </summary>
    public class Doorway : MonoBehaviour, IInteractable
    {
        public enum Kind { Message, Travel }

        public Kind kind = Kind.Message;
        [TextArea] public string message;
        public string targetScene;
        public string arrivalId;
        public float range = 2.5f;
        [Tooltip("Only usable once registered at the guild (the dungeon entrance).")]
        public bool requiresRegistration;

        public float InteractRange => range;
        public Vector3 InteractPoint => transform.position;
        public bool CanInteract => kind == Kind.Message || (GameSession.Current != null && !GameSession.Current.IsTraveling);

        public void Interact(Hero hero)
        {
            if (requiresRegistration && GameSession.Current != null && !GameSession.Current.IsRegistered)
            {
                UIMessageEvent.Warn("The guild keeps the Hollow sealed to outsiders. Register at the Adventurers' Guild first.");
                return;
            }
            if (kind == Kind.Travel && GameSession.Current != null) GameSession.Current.Travel(targetScene, arrivalId);
            else if (!string.IsNullOrEmpty(message)) UIMessageEvent.Show(message);
        }
    }
}
