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
        class Rower { public Transform root, spine, upL, upR, lowL, lowR; }

        readonly List<Rower> rowers = new List<Rower>();
        readonly List<Transform> oars = new List<Transform>();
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
                    }
                if (r.upL != null || r.upR != null) rowers.Add(r);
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
        }
    }
}
