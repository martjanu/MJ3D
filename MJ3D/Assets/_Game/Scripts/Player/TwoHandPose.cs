using System.Collections.Generic;
using UnityEngine;

namespace Ashvale.Player
{
    /// <summary>
    /// Both hands on a two-handed weapon (the user, 2026-11-18: "a two-handed weapon is carried diagonally across both
    /// hands, seen on the model", in every chapter). The KayKit bodies walk, run and stand with one arm free; while a
    /// two-hander is held this lays the arms of the KayKit two-handed stance (<see cref="HeldModels.twoHandBones"/>, baked
    /// from <c>2H_Melee_Idle</c> by bone name) over whatever the legs and body are doing, standing, walking or running,
    /// and lets go for a swing, a cast, a fall or a sit (those clips move the arms themselves). Added and removed by
    /// <see cref="HeldGear.Dress"/>; it sits on the visual's Animator object.
    /// </summary>
    [DefaultExecutionOrder(-50)]   // before the grip aligners: the weapon follows the posed hand the same frame
    public class TwoHandPose : MonoBehaviour
    {
        /// <summary>The states the stance is laid over (the clips with free arms).</summary>
        static readonly string[] Free = { "Idle", "Walk", "Run" };
        const float BlendSeconds = 0.18f;
        /// <summary>How far the weapon's head leans forward off the body's line (the chest is round).</summary>
        public const float Lean = 0.45f;
        /// <summary>How steeply it rises from the right fist to the left.</summary>
        public const float Rise = 0.75f;

        Animator anim;
        Transform handR, handL, body;
        Transform grip; GripAligner aligner;
        readonly List<Transform> bones = new List<Transform>();
        readonly List<Quaternion> pose = new List<Quaternion>();
        float weight;

        /// <summary>The bones the stance moves: the shoulders, arms, wrists, hands, fingers and the hand slots.</summary>
        public static bool IsArm(string bone)
        {
            if (string.IsNullOrEmpty(bone) || !(bone.EndsWith(".l") || bone.EndsWith(".r"))) return false;
            return bone.Contains("arm") || bone.Contains("wrist") || bone.Contains("hand") || bone.Contains("shoulder") || bone.Contains("finger") || bone.Contains("thumb");
        }

        void Awake()
        {
            anim = GetComponent<Animator>();
            var m = HeldModels.Get();
            if (m == null || m.twoHandBones == null || m.twoHandRotations == null) return;
            var byName = new Dictionary<string, Transform>();
            foreach (var t in GetComponentsInChildren<Transform>(true)) if (IsArm(t.name) && !byName.ContainsKey(t.name)) byName[t.name] = t;
            byName.TryGetValue("hand.r", out handR); byName.TryGetValue("hand.l", out handL);
            // the hero (or actor) itself, not the scene's root: the hero hangs under the game's root object, whose forward
            // is the world's, so the weapon leaned the world's way and often into his head or behind him (2026-11-19)
            var who = GetComponentInParent<Hero>();
            body = who != null ? who.transform : transform.parent != null ? transform.parent : transform;
            for (int i = 0; i < m.twoHandBones.Length && i < m.twoHandRotations.Length; i++)
                if (byName.TryGetValue(m.twoHandBones[i], out var t)) { bones.Add(t); pose.Add(m.twoHandRotations[i]); }
        }

        bool InFreeState()
        {
            if (anim == null || anim.runtimeAnimatorController == null) return false;
            var st = anim.IsInTransition(0) ? anim.GetNextAnimatorStateInfo(0) : anim.GetCurrentAnimatorStateInfo(0);
            foreach (var n in Free) if (st.IsName(n)) return true;
            return false;
        }

        void LateUpdate()
        {
            if (bones.Count == 0) return;
            weight = Mathf.MoveTowards(weight, InFreeState() ? 1f : 0f, Time.deltaTime / BlendSeconds);
            if (aligner == null) FindGrip();
            if (weight <= 0.001f) { if (aligner != null && !aligner.enabled) aligner.enabled = true; return; }
            for (int i = 0; i < bones.Count; i++)
                bones[i].localRotation = weight >= 0.999f ? pose[i] : Quaternion.Slerp(bones[i].localRotation, pose[i], weight);
            // the weapon across both hands: from the right fist through the left, rising on the slant (its head up by the
            // left shoulder), its flat facing forward. The grip aligner keeps its one-handed hold for the swings.
            if (grip == null || handR == null || handL == null) return;
            if (aligner != null && aligner.enabled) aligner.enabled = false;
            Vector3 across = handL.position - handR.position;
            Vector3 dir = (across.normalized + body.up * Rise + body.forward * Lean).normalized;   // (leaning out a little: clear of the chest)
            Vector3 fwd = Vector3.ProjectOnPlane(body.forward, dir);
            var target = Quaternion.LookRotation(fwd.sqrMagnitude > 0.001f ? fwd.normalized : body.forward, dir);
            grip.rotation = weight >= 0.999f ? target : Quaternion.Slerp(grip.rotation, target, weight);
        }

        void FindGrip()
        {
            foreach (var t in GetComponentsInChildren<Transform>(true))
                if (t.name == "Grip R") { grip = t; aligner = t.GetComponent<GripAligner>(); return; }
        }

        void OnDisable() { if (aligner != null) aligner.enabled = true; }
    }
}
