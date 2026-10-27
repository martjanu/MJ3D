using Ashvale.Core;
using Ashvale.Player;
using Ashvale.Quests;
using Ashvale.World;
using UnityEngine;

namespace Ashvale.City
{
    /// <summary>
    /// Guild job "The Missing" (the Rookery): Bettany Hollis's son Wil was taken from their room one night. Three things
    /// tell where he went — the door, kicked in from the street side ("missing_door"); a garrison belt buckle in the ruts
    /// of a cart in the lane ("missing_buckle"); and the north gate's night tally, "labour, north" ("missing_tally"). With
    /// all three, Bettany sends you to Grandmother Ysolde, who knows what the north is: the Pit. Hearing her out ends the
    /// job: the guild pays for the truth, not for Wil. No fighting. Added to the Vellmark manager at runtime.
    /// </summary>
    public class MissingJob : MonoBehaviour
    {
        public const string Quest = "q_ch5_job_missing";
        public const string Briefed = "ch5_missing_briefed", Door = "ch5_missing_door", Buckle = "ch5_missing_buckle", Tally = "ch5_missing_tally",
                            SentToYsolde = "ch5_missing_ysolde", Heard = "ch5_ysolde_heard";
        public const string DoorSite = "missing_door", BuckleSite = "missing_buckle", TallySite = "missing_tally";
        public const string BriefAction = "vm_missing_briefed", SendAction = "vm_missing_send", HeardAction = "vm_ysolde_heard";

        static GameSession S => GameSession.Current;
        static bool On => S != null && S.Quests.StateOf(Quest) == QuestState.Active;
        /// <summary>All three signs found.</summary>
        public static bool Clues => S != null && S.Flags.Has(Door) && S.Flags.Has(Buckle) && S.Flags.Has(Tally);

        void OnEnable()
        {
            JobSite.Handlers[DoorSite] = h => Clue(Door, "Bettany's door hangs off one hinge. It was kicked in from the street — boots, heavy, more than one pair. Nobody in the lane heard a thing. Nobody ever does.");
            JobSite.Handlers[BuckleSite] = h => Clue(Buckle, "In the ruts of a heavy cart, trodden into the mud: a belt buckle stamped with a tower and a key. The Garrison's mark.");
            JobSite.Handlers[TallySite] = h => Clue(Tally, "The gate's night tally, chalked on a board by the guard post: \"3rd night — 6 head, labour, north. 5th night — 4 head, labour, north.\" No names. Just heads.");
            Dialogue.DialogueActions.Register(BriefAction, () => VellmarkStory.Mark(Briefed));
            Dialogue.DialogueActions.Register(SendAction, () => VellmarkStory.Mark(SentToYsolde));
            Dialogue.DialogueActions.Register(HeardAction, () => { if (S != null && S.Flags.Has(SentToYsolde)) VellmarkStory.Mark(Heard); });
        }

        void OnDisable()
        {
            JobSite.Handlers.Remove(DoorSite);
            JobSite.Handlers.Remove(BuckleSite);
            JobSite.Handlers.Remove(TallySite);
            Dialogue.DialogueActions.Unregister(BriefAction);
            Dialogue.DialogueActions.Unregister(SendAction);
            Dialogue.DialogueActions.Unregister(HeardAction);
        }

        static bool Clue(string flag, string text)
        {
            var s = S; if (!On || s.Flags.Has(flag)) return false;
            if (!s.Flags.Has(Briefed)) return false;   // just a door, a rut, a board — until Bettany tells you what to look for
            VellmarkStory.Mark(flag);
            UIMessageEvent.Show(text, new Color(0.85f, 0.8f, 0.7f));
            if (Clues) UIMessageEvent.Show("Garrison boots, a garrison cart, the north gate at night. Bettany should hear this.", new Color(0.95f, 0.85f, 0.55f));
            return true;
        }
    }
}
