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
        [Tooltip("If set and this story flag is on, the open message is shown instead (the south gate after the chapter).")]
        public string openFlag;
        [TextArea] public string openMessage;
        [Tooltip("A home: the NpcSpot id at this door. While its residents are inside the door is locked.")]
        public string homeSpot;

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
            if (!string.IsNullOrEmpty(homeSpot))
            {
                var sleepers = Npc.NpcBrain.InsideAt(homeSpot);
                if (sleepers.Count > 0)
                {
                    var names = new System.Collections.Generic.List<string>();
                    foreach (var n in sleepers) names.Add(n.DisplayName);
                    string who = names.Count == 1 ? names[0] + " is" : string.Join(", ", names.GetRange(0, names.Count - 1).ToArray()) + " and " + names[names.Count - 1] + " are";
                    UIMessageEvent.Warn("Locked and barred for the night. " + who + " asleep inside.");
                    return;
                }
            }
            if (kind == Kind.Travel && GameSession.Current != null) GameSession.Current.Travel(targetScene, arrivalId);
            else if (!string.IsNullOrEmpty(openFlag) && GameSession.Current != null && GameSession.Current.Flags.Has(openFlag) && !string.IsNullOrEmpty(openMessage)) UIMessageEvent.Show(openMessage, new Color(0.95f, 0.85f, 0.55f));
            else if (!string.IsNullOrEmpty(message)) UIMessageEvent.Show(message);
        }
    }
}
