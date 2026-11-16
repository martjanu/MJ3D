using Ashvale.Core;
using Ashvale.Interaction;
using Ashvale.Player;
using UnityEngine;

namespace Ashvale.Wildwood
{
    /// <summary>
    /// One of Nyx's four marks, cut somewhere in the old wood (region 4): the wolf, the moon, the raven, the eye. The
    /// plates at the hill show the same four signs, but which goes where is only clear once all four have been found:
    /// each is carved with its place in the row (<see cref="HiddenDoor.Answer"/>). Until then the plates won't be
    /// turned (<see cref="Ready"/>). Found for good (<see cref="WildTasks.MarkPrefix"/> + its sign).
    /// </summary>
    public class CarvedMark : MonoBehaviour, IInteractable
    {
        public HiddenDoor.Sign sign;
        public const int Total = 4;

        public float InteractRange => 2.4f;
        public Vector3 InteractPoint => transform.position;
        public bool CanInteract => true;
        public bool Found => WildTasks.Has(WildTasks.MarkPrefix + (int)sign);

        static readonly string[] Place = { "first", "second", "third", "fourth" };

        /// <summary>How many of the four have been found.</summary>
        public static int FoundCount
        {
            get { int n = 0; for (int i = 0; i < Total; i++) if (WildTasks.Has(WildTasks.MarkPrefix + i)) n++; return n; }
        }

        /// <summary>All four found (or the door already open: an older save): the plates can be turned.</summary>
        public static bool Ready => WildTasks.Has(WildTasks.MarksFound) || WildTasks.Has(HiddenDoor.OpenFlag);

        public void Interact(Hero hero)
        {
            if (hero == null || !hero.IsAlive) return;
            int place = System.Array.IndexOf(HiddenDoor.Answer, sign);
            string what = sign == HiddenDoor.Sign.Wolf ? "a wolf's head" : sign == HiddenDoor.Sign.Moon ? "a thin moon" : sign == HiddenDoor.Sign.Raven ? "a raven" : "an open eye";
            string line = "Cut deep, and old: " + what + ", and under it " + (place + 1) + " short strokes. The " + Place[Mathf.Clamp(place, 0, 3)] + " of the four.";
            if (Found) { UIMessageEvent.Show(line, new Color(0.85f, 0.85f, 0.8f)); return; }
            WildTasks.Reach(WildTasks.QMarks, null);
            WildwoodStory.Mark(WildTasks.MarkPrefix + (int)sign);
            WildWay.Now();   // the arrow moves on to the next mark at once
            Audio.AudioDirector.Play(Audio.SfxKind.Scratch, 0.7f, 0.8f, transform.position);   // his fingers over the cut stone
            int n = FoundCount;
            if (n >= Total) WildTasks.Finish(WildTasks.QMarks, WildTasks.MarksFound, line + " That's all four: wolf, moon, raven, eye. Now the plates at the hill will make sense.");
            else UIMessageEvent.Show(line + " (" + n + " of " + Total + " found)", new Color(0.8f, 0.9f, 1f));
        }
    }
}
