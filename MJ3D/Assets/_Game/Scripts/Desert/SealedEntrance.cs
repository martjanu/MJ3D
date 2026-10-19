using System.Collections;
using System.Collections.Generic;
using Ashvale.AI;
using Ashvale.Core;
using Ashvale.Interaction;
using Ashvale.Player;
using Ashvale.World;
using UnityEngine;

namespace Ashvale.Desert
{
    /// <summary>A sealed entrance in the desert (the temple and the canyon, opened in a later update).</summary>
    public class SealedEntrance : MonoBehaviour, IInteractable
    {
        [TextArea] public string message = "The way is blocked.";
        public float InteractRange => 3.5f;
        public Vector3 InteractPoint => transform.position;
        public bool CanInteract => true;
        public void Interact(Hero hero) => UIMessageEvent.Show(message, new Color(1f, 0.85f, 0.6f));
    }
}
