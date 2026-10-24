using UnityEngine;

namespace Ashvale.Player
{
    /// <summary>
    /// A stand-in bone the gear code dresses instead of a real one. The worn-gear and held-gear builders were written
    /// for the Kenney mini-character (bones "head", "torso", "arm-right", "leg-right"…, gear in metres from the bone);
    /// on a KayKit rig <see cref="KayKitRig.Ensure"/> plants these proxies where those bones would be, each with the
    /// scale the gear should take there (the torso is twice as tall, the head about the same).
    /// </summary>
    public class RigProxy : MonoBehaviour
    {
        /// <summary>Scale of the gear built under this proxy (non-uniform allowed).</summary>
        public Vector3 gearScale = Vector3.one;
        /// <summary>Where the fist is, in gear metres from the proxy (the Kenney arm has it 0.6 m out along +x; here it is the proxy itself).</summary>
        public Vector3 fist = Vector3.zero;
        public bool hasFist;
    }

    /// <summary>
    /// Adapts a KayKit character (bones hips/spine/chest/head, upperarm/lowerarm/hand.l/.r, upperleg/lowerleg/foot.l/.r)
    /// so the Kenney-era gear code finds what it looks for: proxies named torso, arm-right, arm-left, leg-right,
    /// leg-left under the matching bones, and a <see cref="RigProxy"/> on the head bone. Idempotent; call it before
    /// dressing any visual. Must run while the rig is still in its rest pose (right after instantiating).
    /// </summary>
    public static class KayKitRig
    {
        public static bool IsKayKit(GameObject root)
        {
            foreach (var t in root.GetComponentsInChildren<Transform>(true)) if (t.name == "handslot.r") return true;
            return false;
        }

        public static void Ensure(GameObject root)
        {
            if (root == null) return;
            Transform torso = null, head = null, spine = null, hips = null, handR = null, handL = null, footR = null, footL = null, slotR = null;
            foreach (var t in root.GetComponentsInChildren<Transform>(true))
            {
                switch (t.name)
                {
                    case "torso": torso = t; break;
                    case "head": head = t; break;
                    case "spine": spine = t; break;
                    case "hips": hips = t; break;
                    case "hand.r": handR = t; break;
                    case "hand.l": handL = t; break;
                    case "foot.r": footR = t; break;
                    case "foot.l": footL = t; break;
                    case "handslot.r": slotR = t; break;
                }
            }
            if (torso != null || slotR == null || head == null || handR == null) return;   // a Kenney rig, already adapted, or not a character
            var rot = root.transform.rotation;   // "upright, facing the way the character faces": the Kenney bones' rest rotation
            float up = 1f;
            // the torso: from the hips up, gear stretched to the KayKit body (0.36–1.23 m vs Kenney's 0.41–0.79)
            Make("torso", spine != null ? spine : hips, (hips != null ? hips.position : root.transform.position), rot, new Vector3(1.15f, 1.95f, 1.05f), Vector3.zero);
            // the arms: the proxy sits at the fist itself so gloves and grips land in the hand whatever the arm does
            Make("arm-right", handR, handR.position, rot, Vector3.one * 1.1f, Vector3.zero, true);
            if (handL != null) Make("arm-left", handL, handL.position, rot, Vector3.one * 1.1f, Vector3.zero, true);
            // the legs: Kenney boots sit 0.31 m under the leg bone; the proxy stands that much above the foot
            if (footR != null) Make("leg-right", footR, footR.position + root.transform.up * (0.31f * 1.1f - 0.05f) * up, rot, Vector3.one * 1.1f, Vector3.zero);
            if (footL != null) Make("leg-left", footL, footL.position + root.transform.up * (0.31f * 1.1f - 0.05f) * up, rot, Vector3.one * 1.1f, Vector3.zero);
            // the head: the KayKit head is about the Kenney head's size, the bone at its base like Kenney's
            var hp = head.GetComponent<RigProxy>(); if (hp == null) hp = head.gameObject.AddComponent<RigProxy>();
            hp.gearScale = Vector3.one * 0.95f;
        }

        static void Make(string name, Transform parent, Vector3 pos, Quaternion rot, Vector3 gearScale, Vector3 fist, bool fist_ = false)
        {
            if (parent == null) return;
            var g = new GameObject(name).transform;
            g.SetParent(parent, true);
            g.SetPositionAndRotation(pos, rot);
            g.localScale = Vector3.one;
            var p = g.gameObject.AddComponent<RigProxy>(); p.gearScale = gearScale; p.fist = fist; p.hasFist = fist_;
        }
    }
}
