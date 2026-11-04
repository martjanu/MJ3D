using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.Playables;

namespace Ashvale.Cinematics
{
    /// <summary>
    /// A cutscene actor sitting on a bench or chair: plays a looping sit clip (the KayKit rig's Sit_Chair_Idle, from
    /// <see cref="CinematicAssets.sitChair"/>) on the actor's Animator in place of its controller, until destroyed. The
    /// clip puts the hips 0.4 m behind the feet at seat height, so the actor stands 0.4 m in front of the seat.
    /// </summary>
    public class SitPose : MonoBehaviour
    {
        PlayableGraph graph;

        /// <summary>Seat an actor on <paramref name="seat"/> (the middle of the seat, on the ground), facing
        /// <paramref name="facing"/>. Returns false if the actor has no animator or no sit clip is set up.</summary>
        public static bool Sit(Transform actor, Vector3 seat, Vector3 facing)
        {
            var anim = actor != null ? actor.GetComponentInChildren<Animator>() : null;
            // the actor's own sit clip (bound to its rig), else the shared one, which binds only to the rig it came from
            var clip = OwnClip(anim, "Sit_Chair_Idle");
            if (clip == null && CinematicAssets.Get() != null) clip = CinematicAssets.Get().sitChair;
            if (clip == null || anim == null) return false;
            facing.y = 0f; if (facing.sqrMagnitude < 0.0001f) facing = Vector3.forward; facing.Normalize();
            actor.position = seat + facing * 0.4f * actor.lossyScale.y;
            actor.rotation = Quaternion.LookRotation(facing);
            var pose = actor.gameObject.GetComponent<SitPose>();
            if (pose == null) pose = actor.gameObject.AddComponent<SitPose>();
            pose.Play(anim, clip);
            return true;
        }

        static AnimationClip OwnClip(Animator anim, string name)
        {
            var ctrl = anim != null ? anim.runtimeAnimatorController : null;
            if (ctrl == null) return null;
            foreach (var c in ctrl.animationClips) if (c != null && (c.name == name || c.name.EndsWith("|" + name))) return c;
            return null;
        }

        void Play(Animator anim, AnimationClip clip)
        {
            if (graph.IsValid()) graph.Destroy();
            var playable = AnimationPlayableUtilities.PlayClip(anim, clip, out graph);
            playable.SetTime(Random.Range(0f, clip.length));   // not all breathing in step
            graph.SetTimeUpdateMode(DirectorUpdateMode.UnscaledGameTime);
        }

        void OnDestroy() { if (graph.IsValid()) graph.Destroy(); }
    }
}
