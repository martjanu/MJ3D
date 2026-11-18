using Ashvale.Npc;
using UnityEngine;

namespace Ashvale.Mountain
{
    /// <summary>
    /// The guest house's door (Chapter VIII; the user, 2026-11-17: "the guest house must have a door"): a plank leaf on
    /// its hinge that is never barred. It swings in as he, or one of the village's people, comes up to the threshold,
    /// and falls shut behind them. The way over the threshold is a NavMesh link beside it (the doorway is too narrow
    /// for the walking mesh to run through). Stands at the hinge.
    /// </summary>
    public class GuestDoor : MonoBehaviour
    {
        public Transform leaf;
        [Tooltip("Degrees the leaf swings to stand open (its sign is the way it swings: into the hall).")]
        public float openAngle = 100f;
        [Tooltip("The middle of the doorway, from the hinge (local).")]
        public Vector3 threshold = new Vector3(-0.65f, 0f, 0f);
        public float near = 2.3f;

        float angle, nextLook;
        bool open;

        /// <summary>Does anybody stand close enough to the threshold for the door to be open?</summary>
        public static bool Wanted(float heroDistance, float nearestOther, float near) => heroDistance <= near || nearestOther <= near * 0.8f;

        void Update()
        {
            if (Time.time >= nextLook)
            {
                nextLook = Time.time + 0.2f;
                Vector3 at = transform.TransformPoint(threshold);
                var hero = Player.Hero.Current;
                float h = hero != null ? Flat(hero.transform.position, at) : 999f, other = 999f;
                foreach (var n in NpcBrain.All)
                    if (n != null && n.HomeSpotId == null) other = Mathf.Min(other, Flat(n.transform.position, at));
                bool want = Wanted(h, other, near);
                if (want != open)
                {
                    open = want;
                    if (h < 14f && EmberfallPeople.Heard(at, 14f)) Audio.AudioDirector.Play(open ? Audio.SfxKind.DoorOpen : Audio.SfxKind.Thud, open ? 0.55f : 0.3f, open ? 0.9f : 1.2f, at);
                }
            }
            float target = open ? openAngle : 0f;
            if (Mathf.Approximately(angle, target) || leaf == null) return;
            angle = Mathf.MoveTowards(angle, target, 240f * Time.deltaTime);
            leaf.localRotation = Quaternion.Euler(0f, angle, 0f);
        }

        static float Flat(Vector3 a, Vector3 b) { a.y = 0f; b.y = 0f; return Vector3.Distance(a, b); }
    }
}
