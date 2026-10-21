using System.Collections;
using Ashvale.Core;
using Ashvale.Interaction;
using Ashvale.Player;
using Ashvale.World;
using UnityEngine;
using UnityEngine.AI;

namespace Ashvale.Coast
{
    /// <summary>
    /// A gate in the town-square wall. Click it to swing the iron leaves shut (or open again). Shut, it carves the
    /// NavMesh: nothing walks through — not you, not the fishmen, who would otherwise follow you straight in at night.
    /// Remembered in a story flag, so it stays shut after saving.
    /// </summary>
    public class SquareGate : MonoBehaviour, IInteractable
    {
        public string id = "gate";
        public Transform leafA, leafB;
        [Tooltip("+1: the square is on this object's +z side, -1: on its -z side (the leaves swing inward).")]
        public float inside = 1f;
        public NavMeshObstacle block;
        public float range = 3.2f;

        public string Flag => "square_" + id + "_closed";
        public bool Closed { get; private set; }
        bool moving;

        public float InteractRange => range;
        public Vector3 InteractPoint => transform.position;
        public bool CanInteract => !moving;

        void Start()
        {
            var s = GameSession.Current;
            Set(s != null && s.Flags.Has(Flag), true);
        }

        public void Interact(Hero hero)
        {
            if (moving) return;
            bool close = !Closed;
            var s = GameSession.Current;
            if (s != null) s.Flags.Set(Flag, close);
            Audio.AudioDirector.Play(Audio.SfxKind.DoorOpen, 0.7f, close ? 0.7f : 0.85f, transform.position);
            UIMessageEvent.Show(close ? "You swing the iron gate shut and drop the bar. Nothing gets through here now." : "You lift the bar and the gate grinds open.", new Color(0.8f, 0.85f, 0.9f));
            StartCoroutine(Swing(close));
        }

        IEnumerator Swing(bool close)
        {
            moving = true;
            float from = Closed ? 0f : 1f, to = close ? 0f : 1f;
            for (float t = 0f; t < 1f; t += Time.deltaTime / 0.9f) { Pose(Mathf.Lerp(from, to, Mathf.SmoothStep(0f, 1f, t))); yield return null; }
            Set(close, true);
            moving = false;
        }

        void Set(bool closed, bool instant)
        {
            Closed = closed;
            if (instant) Pose(closed ? 0f : 1f);
            if (block != null) block.enabled = closed;
        }

        /// <summary>0 = shut across the opening, 1 = swung open against the inside of the wall.</summary>
        void Pose(float open)
        {
            if (leafA != null) leafA.localRotation = Quaternion.Euler(0f, -95f * inside * open, 0f);
            if (leafB != null) leafB.localRotation = Quaternion.Euler(0f, 95f * inside * open, 0f);
        }
    }
}
