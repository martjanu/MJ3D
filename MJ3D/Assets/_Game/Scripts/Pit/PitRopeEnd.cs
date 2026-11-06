using Ashvale.Interaction;
using Ashvale.Player;
using UnityEngine;

namespace Ashvale.Pit
{
    /// <summary>
    /// One end of Corvin's hanging rope to right-click (2026-11-06; <see cref="PitManager"/>'s rope): the hook up on the
    /// floor it bites (climb down), or the rope's end on the floor below (tug it down). A click box beside the rim.
    /// </summary>
    public class PitRopeEnd : MonoBehaviour, IInteractable
    {
        PitManager manager;
        bool top;

        public static PitRopeEnd Make(Transform room, PitManager m, bool top, Vector3 local, int layer)
        {
            var g = new GameObject(top ? "Rope Top" : "Rope End") { layer = layer };
            g.transform.SetParent(room, false);
            g.transform.localPosition = local;
            var col = g.AddComponent<BoxCollider>(); col.size = new Vector3(0.9f, 1.6f, 0.9f); col.center = new Vector3(0f, 0.8f, 0f);
            var e = g.AddComponent<PitRopeEnd>();
            e.manager = m; e.top = top;
            return e;
        }

        public float InteractRange => 1.3f;
        public Vector3 InteractPoint => transform.position;
        public bool CanInteract => manager != null && !manager.Aboard && !manager.RopeBusy;

        public void Interact(Hero hero)
        {
            if (manager == null) return;
            if (top) manager.ClimbRope(); else manager.UnhookRope();
        }
    }
}
