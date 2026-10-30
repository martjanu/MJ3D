using Ashvale.Core;
using Ashvale.Interaction;
using Ashvale.Player;
using Ashvale.World;
using UnityEngine;

namespace Ashvale.Mountain
{
    /// <summary>
    /// The edge at the end of the high crossing (Chapter VIII): the last, longest way down. It needs the ropes and pitons
    /// and Vaelor's map (only his drafts show the safe line down). With them the chapter ends: the descent, and Ashvale
    /// burned far below (the ending card; the scenes come with the cutscenes step). Without, the edge says only what
    /// you see.
    /// </summary>
    public class FinalDescent : MonoBehaviour, IInteractable
    {
        static readonly string[] Gear = { EmberfallCrafts.Rope, EmberfallCrafts.Pitons };

        public float InteractRange => 3.5f;
        public Vector3 InteractPoint => transform.position;
        public bool CanInteract => !GreyspineStory.Has(GreyspineStory.Done);

        public void Interact(Hero hero)
        {
            if (GreyspineStory.Has(GreyspineStory.Done)) return;
            if (!GreyspineManager.HasAll(Gear))
            {
                UIMessageEvent.Show("The mountain falls away under your feet: hundreds of feet of ice and rock, cloud below. Without ropes and pitons, there's no going down here.", new Color(0.85f, 0.88f, 0.95f));
                return;
            }
            if (!GreyspineManager.HasAll(new[] { GreyspineStory.VaelorMapItem }))
            {
                UIMessageEvent.Show("You could rope down — but to where? The face is cut by ledges that end in nothing. You'd need to know the line someone's already found.", new Color(0.85f, 0.88f, 0.95f));
                return;
            }
            EndChapter();
        }

        /// <summary>Down the face on the ropes, along Vaelor's line: the chapter's end.</summary>
        public static void EndChapter()
        {
            var s = GameSession.Current;
            if (s == null) return;
            GreyspineStory.Mark(GreyspineStory.Done);
            if (s.Quests.StateOf(GreyspineStory.QuestCrossing) != Quests.QuestState.TurnedIn) s.CompleteQuest(GreyspineStory.QuestCrossing);
            s.SaveAtChapterEnd();
            var edge = FindFirstObjectByType<FinalDescent>();
            Cinematics.DescentScene.Play(edge != null ? edge.transform : null);   // then "Time to Go Home", then the card
        }
    }
}
