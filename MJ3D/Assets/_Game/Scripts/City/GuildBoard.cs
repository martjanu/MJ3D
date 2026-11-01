using Ashvale.Core;
using Ashvale.Interaction;
using Ashvale.Player;
using UnityEngine;

namespace Ashvale.City
{
    /// <summary>The job board in the Adventurers' Guild yard: click it to open the <see cref="UI.JobBoardWindow"/>.
    /// Before rank C it only shows what everyone reads (the bounty, the tournament).</summary>
    public class GuildBoard : MonoBehaviour, IInteractable
    {
        public static GuildBoard Current { get; private set; }
        public float range = 2.6f;

        public float InteractRange => range;
        public Vector3 InteractPoint => transform.position;
        public bool CanInteract => true;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => Current = null;

        void OnEnable() => Current = this;
        void OnDisable() { if (Current == this) Current = null; }

        public void Interact(Hero hero)
        {
            VellmarkStory.Mark(VellmarkStory.BoardSeen);   // "read the job board" done
            if (!GuildJobs.Open)
            {
                UIMessageEvent.Show("Jobs for rank C and up. Pinned over them: a bounty for Lord Vaelor Morne, 10 000 gold, and the Ruler's Day tournament — rank A only.", new Color(0.85f, 0.8f, 0.7f));
                VellmarkStory.PinBoardNote();   // never an empty board: who to see next
                return;
            }
            UI.JobBoardWindow.Show();
            if (!GuildJobs.AnyToDo()) VellmarkStory.PinBoardNote();
        }
    }
}
