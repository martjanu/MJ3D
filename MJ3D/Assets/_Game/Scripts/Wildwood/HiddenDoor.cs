using System.Collections;
using Ashvale.Core;
using UnityEngine;
using UnityEngine.AI;

namespace Ashvale.Wildwood
{
    /// <summary>
    /// The way into Nyx's people's hill (design: "four old posts with rotating ring plates; turn them to the right order
    /// and the boulder slides away"): four <see cref="MarkPlate"/>s, each showing one of the four signs at the top under
    /// its post's pointer. Left to right they must read as on Nyx's map: wolf, moon, raven, eye. Then the boulder rolls
    /// aside and the mouth of the hill opens (its <see cref="RegionExit"/>: on to the hamlet). Opened for good
    /// (<see cref="OpenFlag"/>).
    /// </summary>
    public class HiddenDoor : MonoBehaviour
    {
        public const string OpenFlag = "ch7_door_open";
        public enum Sign { Wolf, Moon, Raven, Eye }
        /// <summary>The answer, left to right (Nyx's map's margin).</summary>
        public static readonly Sign[] Answer = { Sign.Wolf, Sign.Moon, Sign.Raven, Sign.Eye };

        /// <summary>The sign at the top after <paramref name="quarterTurns"/> turns (at rest the wolf is up, the eye left,
        /// the raven down, the moon right; each turn brings the next one round to the top).</summary>
        public static Sign TopSign(int quarterTurns)
        {
            switch (((quarterTurns % 4) + 4) % 4)
            {
                case 0: return Sign.Wolf;
                case 1: return Sign.Eye;
                case 2: return Sign.Raven;
                default: return Sign.Moon;
            }
        }

        /// <summary>The four signs read left to right are the answer.</summary>
        public static bool Solved(int[] turns)
        {
            if (turns == null || turns.Length != Answer.Length) return false;
            for (int i = 0; i < turns.Length; i++) if (TopSign(turns[i]) != Answer[i]) return false;
            return true;
        }

        public MarkPlate[] plates;
        public Transform boulder;
        public RegionExit way;
        /// <summary>How the plates stand when he first finds them (none right... or one, to show the idea).</summary>
        public int[] start = { 2, 0, 1, 3 };

        public bool IsOpen => WildwoodStory.Has(OpenFlag);
        int[] turns;
        bool rolling;

        void Start()
        {
            turns = (int[])start.Clone();
            for (int i = 0; i < plates.Length && i < turns.Length; i++) { plates[i].door = this; plates[i].index = i; plates[i].Show(turns[i], true); }
            if (IsOpen) { MoveBoulderAside(1f); if (way != null) way.enabled = true; }
            else if (way != null) way.enabled = false;
        }

        public void Turn(int i)
        {
            if (IsOpen || rolling || i < 0 || i >= turns.Length) return;
            // the old wood's tasks first (2026-11-10; not on Chapter IX's roads, and not on a floor without hills)
            var region = GetComponentInParent<WildwoodRegion>();
            if (region != null && region.terrain != null && !WildwoodStory.Ch9)
            {
                if (!WildTasks.Has(WildTasks.BellsDown))
                {
                    Core.UIMessageEvent.Show("Not with Varek's bells still strung across the dell behind you: one touch of a cord and the whole wood would know where this door is.", new Color(0.9f, 0.88f, 0.75f));
                    return;
                }
                if (!CarvedMark.Ready)
                {
                    WildTasks.Reach(WildTasks.QMarks, null);
                    Core.UIMessageEvent.Show("Four posts, four plates, the same four signs on each: wolf, moon, raven, eye. Which goes where? Nyx's marks are cut somewhere in this wood, each with its place. (" + CarvedMark.FoundCount + " of 4 found)", new Color(0.9f, 0.88f, 0.75f));
                    return;
                }
            }
            turns[i] = (turns[i] + 1) % 4;
            plates[i].Show(turns[i], false);
            Audio.AudioDirector.Play(Audio.SfxKind.Lever, 0.6f, 1.1f, plates[i].transform.position);
            if (Solved(turns)) { StartCoroutine(Open()); return; }
            // a plate that stands right says so (the user, 2026-11-16: "when I turn a plate, give a message when each
            // one is right"): its sign, its post, and how many of the four stand right now
            if (TopSign(turns[i]) == Answer[i])
            {
                int right = RightCount(turns);
                Core.UIMessageEvent.Show("The " + Answer[i].ToString().ToLowerInvariant() + " stands at the top of the " + Post[i] + " post, and something inside the post clicks home. That one is right. (" + right + " of " + Answer.Length + ")", new Color(0.75f, 0.92f, 0.75f));
                Audio.AudioDirector.Play(Audio.SfxKind.UiConfirm, 0.6f, 0.8f, plates[i].transform.position);
            }
        }

        static readonly string[] Post = { "first", "second", "third", "fourth" };
        /// <summary>How many of the plates stand right (plain rule, for the tests).</summary>
        public static int RightCount(int[] turns)
        {
            int n = 0;
            if (turns != null) for (int i = 0; i < turns.Length && i < Answer.Length; i++) if (TopSign(turns[i]) == Answer[i]) n++;
            return n;
        }

        /// <summary>The gallery: the boulder back in the mouth, then it rolls again (its scene with it).</summary>
        public void Replay()
        {
            if (rolling) return;
            MoveBoulderAside(0f);
            StartCoroutine(Open());
        }

        IEnumerator Open()
        {
            rolling = true;
            WildwoodStory.Mark(OpenFlag);
            yield return new WaitForSeconds(0.6f);
            Cinematics.DoorOpenScene.Play();   // the camera watches it roll
            Audio.AudioDirector.Play(Audio.SfxKind.Rumble, 0.9f, 0.8f, boulder != null ? boulder.position : transform.position);
            for (float t = 0f; t < 1f; t += Time.deltaTime / 2.2f) { MoveBoulderAside(Mathf.SmoothStep(0f, 1f, t)); yield return null; }
            MoveBoulderAside(1f);
            if (way != null) way.enabled = true;
            rolling = false;
        }

        Vector3 restLocal; Quaternion restRot; bool rested;
        /// <summary>The boulder rolled 3.2 m to the side (turning as a ball would), its obstacle gone once it's aside.</summary>
        void MoveBoulderAside(float k)
        {
            if (boulder == null) return;
            if (!rested) { restLocal = boulder.localPosition; restRot = boulder.localRotation; rested = true; }
            boulder.localPosition = restLocal + Vector3.right * 3.2f * k;
            boulder.localRotation = restRot * Quaternion.Euler(0f, 0f, -131f * k);   // 3.2 m round a 1.4 m radius
            if (k >= 1f && boulder.TryGetComponent(out NavMeshObstacle ob)) ob.enabled = false;
        }
    }
}
