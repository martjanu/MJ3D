using Ashvale.Interaction;
using Ashvale.Player;
using UnityEngine;

namespace Ashvale.Pit
{
    /// <summary>
    /// A real bed on some floors of the Pit (2026-11-06, the user; <see cref="PitWorld.HasBed"/>): its head against the
    /// south wall. Right-click it to sleep (<see cref="PitManager.SleepInBed"/>).
    /// </summary>
    public class PitBed : MonoBehaviour, IInteractable
    {
        PitManager manager;

        public static PitBed Make(Transform room, PitManager m, float x, Material stand, int layer)
        {
            var at = new Vector3(x, 0f, -PitRoom.RoomHalf + 1.05f);
            GameObject g = PitKit.Ready ? PitKit.Put(room, "PK_Bed", at, 0f, new Vector3(1.0f, 0.6f, 2.05f), layer) : null;
            if (g == null)
            {
                g = GameObject.CreatePrimitive(PrimitiveType.Cube);
                g.transform.SetParent(room, false);
                g.transform.localPosition = at + new Vector3(0f, 0.25f, 0f);
                g.transform.localScale = new Vector3(0.95f, 0.5f, 2f);
                g.GetComponent<Renderer>().sharedMaterial = stand;
                g.layer = layer;
            }
            g.name = "Bed";
            var b = g.AddComponent<PitBed>();
            b.manager = m;
            return b;
        }

        public float InteractRange => 1.6f;
        public Vector3 InteractPoint => transform.position;
        public bool CanInteract => manager != null && !manager.Aboard && !manager.RopeBusy;

        /// <summary>Where he lies, and where he gets up to (beside it, into the room).</summary>
        public Vector3 LiePoint => transform.position + Vector3.up * 0.5f;
        public Vector3 Beside => transform.position + transform.right * 1.0f;

        public void Interact(Hero hero) { if (manager != null) manager.SleepInBed(this); }
    }
}
