using UnityEngine;

namespace Ashvale.Player
{
    /// <summary>
    /// The mouth every speaking character wears (the user's cutscene review, 2026-10-28: "talking mouths with visible
    /// teeth"): one Blender piece (Art/Resources/Characters/Mouth, Blender/tools/mouth.py) on the KayKit head bone,
    /// closed lips at rest, open lips with teeth and tongue while they talk. Each babble syllable
    /// (<see cref="Syllable"/>, from the cutscenes' subtitles and the dialogue window) opens it, wider for an a or an o
    /// than for an i, and it falls shut between them. Added by <see cref="Attach"/> right after a visual is made, while
    /// the rig is still in its rest pose. Nothing here is saved.
    /// </summary>
    public class TalkingMouth : MonoBehaviour
    {
        // Where the mouth sits, in the head bone's own frame (so any pose at attach time is fine). Pieces parented to the
        // KayKit head in Blender come out under it at (0, -1.2414, 0) turned 270° about x, in Blender's own coordinates
        // (the V5 moustache, Hask's badge…); the mouth's middle is at (0, -0.409, 1.318) there, measured on V_hask's face.
        static readonly Vector3 FrameOffset = new Vector3(0f, -1.2414f, 0f), MouthAt = new Vector3(0f, -0.409f, 1.318f);
        static readonly Quaternion FrameTurn = Quaternion.Euler(270f, 0f, 0f);

        Transform open, closed;
        float amount, target, until;
        static GameObject source; static bool looked;

        /// <summary>Puts a mouth on a KayKit character (does nothing for anything else, or if it already has one).</summary>
        public static TalkingMouth Attach(GameObject visual)
        {
            if (visual == null || visual.GetComponentInChildren<TalkingMouth>(true) != null) return null;
            Transform head = null; bool kaykit = false;
            foreach (var t in visual.GetComponentsInChildren<Transform>(true))
            {
                if (t.name == "head" && head == null) head = t;
                if (t.name == "handslot.r") kaykit = true;
            }
            if (head == null || !kaykit) return null;
            if (!looked) { looked = true; source = Resources.Load<GameObject>("Characters/Mouth"); }
            if (source == null) return null;
            var m = Instantiate(source);
            m.name = "Mouth";
            foreach (Transform c in m.transform) c.localPosition = Vector3.zero;   // each part's origin is the mouth's middle
            // through the head's Blender frame: Blender +Z is up the face, -Y out of it
            Quaternion frame = head.rotation * FrameTurn;
            Vector3 scale = head.lossyScale;
            Vector3 at = head.TransformPoint(FrameOffset) + frame * Vector3.Scale(MouthAt, scale);
            m.transform.SetPositionAndRotation(at, Quaternion.LookRotation(frame * Vector3.down, frame * Vector3.forward));
            m.transform.localScale = Vector3.one * scale.x;
            m.transform.SetParent(head, true);
            foreach (var r in m.GetComponentsInChildren<Renderer>()) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            var tm = m.AddComponent<TalkingMouth>();
            tm.open = m.transform.Find("Mouth_Open"); tm.closed = m.transform.Find("Mouth_Closed");
            tm.Apply();
            return tm;
        }

        /// <summary>One syllable from <paramref name="speaker"/> (an actor, an NPC or the hero): the mouth opens for it.</summary>
        public static void Syllable(Transform speaker, char letter)
        {
            if (speaker == null) return;
            var m = speaker.GetComponentInChildren<TalkingMouth>();
            if (m != null) m.Open(letter);
        }

        void Open(char letter)
        {
            switch (char.ToLowerInvariant(letter))
            {
                case 'a': target = 1f; break;
                case 'o': target = 0.9f; break;
                case 'e': target = 0.7f; break;
                case 'u': case 'w': target = 0.55f; break;
                case 'i': case 'y': target = 0.45f; break;
                default: target = 0.6f; break;
            }
            until = Time.unscaledTime + 0.1f;
        }

        void LateUpdate()
        {
            float want = Time.unscaledTime < until ? target : 0f;
            amount = Mathf.MoveTowards(amount, want, Time.unscaledDeltaTime * (want > amount ? 14f : 7f));
            Apply();
        }

        void Apply()
        {
            bool isOpen = amount > 0.12f;
            if (open != null)
            {
                if (open.gameObject.activeSelf != isOpen) open.gameObject.SetActive(isOpen);
                open.localScale = new Vector3(1f, Mathf.Lerp(0.35f, 1f, amount), 1f);
            }
            if (closed != null && closed.gameObject.activeSelf == isOpen) closed.gameObject.SetActive(!isOpen);
        }
    }
}
