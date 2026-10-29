using Ashvale.Interaction;
using Ashvale.Player;
using UnityEngine;

namespace Ashvale.Wildwood
{
    /// <summary>One of the hidden door's turning plates: right-click it and it turns a quarter (the sign under the
    /// pointer changes); <see cref="HiddenDoor"/> checks the four.</summary>
    public class MarkPlate : MonoBehaviour, IInteractable
    {
        /// <summary>The plate that turns (its pivot at the post's pin; it turns about its own facing axis).</summary>
        public Transform ring;
        [HideInInspector] public HiddenDoor door;
        [HideInInspector] public int index;

        public float InteractRange => 2.2f;
        public Vector3 InteractPoint => transform.position;
        public bool CanInteract => door != null && !door.IsOpen;

        float shown, target;

        public void Interact(Hero hero) { if (door != null) door.Turn(index); }

        /// <summary>Turn the plate to show this many quarter turns (snap, or ease round).</summary>
        public void Show(int quarterTurns, bool snap)
        {
            target = quarterTurns * 90f;
            if (snap || target < shown - 1f) shown = snap ? target : shown - 360f;
            Apply();
        }

        void Update()
        {
            if (Mathf.Abs(shown - target) < 0.1f) return;
            shown = Mathf.MoveTowards(shown, target, 360f * Time.deltaTime);
            Apply();
        }

        void Apply() { if (ring != null) ring.localRotation = Quaternion.Euler(0f, 0f, shown); }
    }
}
