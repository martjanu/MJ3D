using System.Collections.Generic;
using UnityEngine;

namespace Ashvale.Cinematics
{
    /// <summary>
    /// The people in a scene's boat actually row: after the animator has posed them (sitting), every rower facing aft
    /// gets his arms swung and his back rocked in time with the oars, which sweep on the same stroke. Put it on the boat
    /// root once the actors sit in it; <see cref="rowing"/> eases the stroke in and out (gliding to a quay, resting).
    /// </summary>
    public class RowingPose : MonoBehaviour
    {
        class Rower { public Transform root, spine, upL, upR, lowL, lowR, handL, handR; }

        readonly List<Rower> rowers = new List<Rower>();
        readonly List<Transform> oars = new List<Transform>();
        Rower oarsman;   // the rower amidships, beside the oars: they are in his hands (2026-10-28)
        /// <summary>0 = oars shipped and still, 1 = full stroke.</summary>
        public float rowing = 1f;
        public float strokesPerSecond = 0.38f;
        float phase;

        public static RowingPose Attach(Transform boat)
        {
            var r = boat.GetComponent<RowingPose>(); if (r == null) r = boat.gameObject.AddComponent<RowingPose>();
            r.Collect(); return r;
        }

        /// <summary>Find the oars and every seated actor who faces aft (the rowers) under the boat.</summary>
        public void Collect()
        {
            rowers.Clear(); oars.Clear();
            foreach (Transform t in GetComponentsInChildren<Transform>()) if (t.name == "Oar") oars.Add(t);
            // a real oar's blade: flat, a hand wide, running on along the shaft past the loom (the boat's own blade was a
            // 2.6 m board standing across the shaft, which reared up out of the water beside the boat)
            foreach (var o in oars)
            {
                var blade = o.Find("Blade");
                if (blade != null) { blade.localPosition = new Vector3(0f, -1.85f, 0f); blade.localScale = new Vector3(0.05f, 0.7f, 0.24f); blade.localRotation = Quaternion.identity; }
            }
            foreach (Transform child in transform)
            {
                if (child.GetComponentInChildren<Animator>() == null) continue;
                if (Mathf.Abs(Mathf.DeltaAngle(child.localEulerAngles.y, 180f)) > 45f) continue;   // facing forward: a passenger
                var r = new Rower { root = child };
                foreach (var b in child.GetComponentsInChildren<Transform>())
                    switch (b.name)
                    {
                        case "spine": r.spine = b; break;
                        case "upperarm.l": r.upL = b; break;
                        case "upperarm.r": r.upR = b; break;
                        case "lowerarm.l": r.lowL = b; break;
                        case "lowerarm.r": r.lowR = b; break;
                        case "hand.l": r.handL = b; break;
                        case "hand.r": r.handR = b; break;
                    }
                if (r.upL != null || r.upR != null) rowers.Add(r);
            }
            // the oars belong to whoever sits level with them
            oarsman = null;
            if (oars.Count > 0)
            {
                float oz = 0f; foreach (var o in oars) oz += o.localPosition.z; oz /= oars.Count;
                float best = 0.9f;   // within a seat's width of the thole pins
                foreach (var r in rowers)
                {
                    float d = Mathf.Abs(transform.InverseTransformPoint(r.root.position).z - oz);
                    if (d < best && r.handL != null && r.handR != null) { best = d; oarsman = r; }
                }
            }
        }

        void LateUpdate()
        {
            phase += Time.deltaTime * strokesPerSecond * Mathf.PI * 2f;
            float s = Mathf.Sin(phase) * rowing;          // −1 = reaching forward, +1 = the pull
            float c = Mathf.Cos(phase) * rowing;
            Vector3 axis = transform.right;               // across the boat: arms and backs swing fore and aft
            foreach (var o in oars) if (o != null) o.localRotation = Quaternion.Euler(s * 28f, 0f, Mathf.Sign(o.localPosition.x) * (75f - Mathf.Max(0f, c) * 8f));
            foreach (var r in rowers)
            {
                if (r.root == null) continue;
                if (r.spine != null) r.spine.Rotate(axis, -s * 9f, Space.World);
                float up = -s * 34f - 10f * rowing, low = (1f - s) * 14f * rowing;
                if (r.upL != null) r.upL.Rotate(axis, up, Space.World);
                if (r.upR != null) r.upR.Rotate(axis, up, Space.World);
                if (r.lowL != null) r.lowL.Rotate(axis, low, Space.World);
                if (r.lowR != null) r.lowR.Rotate(axis, low, Space.World);
            }
            if (oarsman != null && oarsman.root != null && rowing > 0.05f) GripOars(oarsman, s);   // shipped oars lie where they were stowed
        }

        /// <summary>The oarsman's hands on the oar handles (2026-10-28): each oar pivots on its thole pin, its handle
        /// swept fore and aft through the stroke a little above the pin (so the blade dips into the water outboard),
        /// and his arms reach to the handles — elbow out and down — wherever his seat puts his shoulders.</summary>
        void GripOars(Rower r, float s)
        {
            foreach (var o in oars)
            {
                if (o == null) continue;
                Vector3 pin = o.position;
                Vector3 inboard = transform.position - pin; inboard = Vector3.ProjectOnPlane(inboard, transform.up);
                inboard = Vector3.ProjectOnPlane(inboard, transform.forward).normalized;
                if (inboard.sqrMagnitude < 0.01f) continue;
                // the handle: 0.55 m in from the pin, 0.15 m above it, swept aft on the pull and forward on the reach
                Vector3 grip = pin + inboard * 0.55f + transform.up * 0.15f - transform.forward * s * 0.3f;
                Vector3 toGrip = grip - pin;
                o.rotation = Quaternion.LookRotation(Vector3.ProjectOnPlane(transform.forward, toGrip.normalized), toGrip.normalized);
                var loom = o.Find("Loom");
                if (loom != null)
                {
                    float reach = toGrip.magnitude / Mathf.Max(0.001f, o.lossyScale.y);   // the handle ends right at the grip
                    loom.localPosition = new Vector3(0f, (reach - 1.55f) * 0.5f, 0f);
                    loom.localScale = new Vector3(loom.localScale.x, (reach + 1.55f) * 0.5f, loom.localScale.z);
                }
                // the arm on that side reaches for it
                bool left = Vector3.Distance(r.upL != null ? r.upL.position : r.handL.position, pin) < Vector3.Distance(r.upR != null ? r.upR.position : r.handR.position, pin);
                var up = left ? r.upL : r.upR; var low = left ? r.lowL : r.lowR; var hand = left ? r.handL : r.handR;
                if (up != null && low != null && hand != null) Reach(up, low, hand, grip, up.position - inboard * 0.6f - transform.up * 0.5f);
            }
        }

        /// <summary>Two-bone reach: turn the upper arm so the elbow bends toward <paramref name="pole"/>, then the
        /// forearm so the hand lands on <paramref name="target"/> (or as close as the arm's length allows).</summary>
        static void Reach(Transform upper, Transform lower, Transform hand, Vector3 target, Vector3 pole)
        {
            Vector3 a = upper.position, b = lower.position, c = hand.position;
            float lab = Vector3.Distance(a, b), lbc = Vector3.Distance(b, c);
            if (lab < 0.001f || lbc < 0.001f) return;
            Vector3 toT = target - a;
            float d = Mathf.Clamp(toT.magnitude, 0.01f, lab + lbc - 0.001f);
            Vector3 dir = toT.normalized;
            float cosA = Mathf.Clamp((lab * lab + d * d - lbc * lbc) / (2f * lab * d), -1f, 1f);
            Vector3 bend = Vector3.ProjectOnPlane(pole - a, dir);
            if (bend.sqrMagnitude < 0.0001f) bend = Vector3.ProjectOnPlane(Vector3.down, dir);
            bend.Normalize();
            Vector3 elbow = a + dir * (cosA * lab) + bend * (Mathf.Sqrt(1f - cosA * cosA) * lab);
            upper.rotation = Quaternion.FromToRotation(b - a, elbow - a) * upper.rotation;
            Vector3 lb = lower.position, lc = hand.position;
            lower.rotation = Quaternion.FromToRotation(lc - lb, target - lb) * lower.rotation;
        }
    }
}
