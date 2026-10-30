using Ashvale.Core;
using Ashvale.Interaction;
using Ashvale.Items;
using Ashvale.Player;
using Ashvale.World;
using UnityEngine;

namespace Ashvale.Canopy
{
    /// <summary>
    /// Something to take from the branches once (Chapter X): the howler apes' resin, a cap of glow-fungus. Taken is
    /// remembered by its flag; until a quest wants it, it says so and stays. A sound for picking or prising it loose.
    /// </summary>
    public class CanopyPickup : MonoBehaviour, IInteractable
    {
        public string itemId;
        /// <summary>Set when taken (permanent: a save id).</summary>
        public string takenFlag;
        /// <summary>The quest that must be active before it can be taken (empty: always).</summary>
        public string needsQuest;
        [TextArea] public string takeLine, notYetLine;

        public float InteractRange => 2.2f;
        public Vector3 InteractPoint => transform.position;
        public bool CanInteract => !CanopyStory.Has(takenFlag);

        void Start() { if (CanopyStory.Has(takenFlag)) gameObject.SetActive(false); }

        public void Interact(Hero hero)
        {
            var s = GameSession.Current;
            if (s == null || CanopyStory.Has(takenFlag)) return;
            if (!string.IsNullOrEmpty(needsQuest) && s.Quests.StateOf(needsQuest) != Quests.QuestState.Active)
            {
                UIMessageEvent.Show(notYetLine, new Color(0.85f, 0.85f, 0.75f));
                return;
            }
            if (!Services.TryGet(out GameDatabase db) || !hero.TryGetComponent(out HeroInventory inv)) return;
            var def = db.FindItem(itemId);
            if (def == null || inv.Add(new ItemInstance(def, 1)) <= 0) return;
            CanopyStory.Mark(takenFlag);
            Audio.AudioDirector.Play(Audio.SfxKind.Gather, 0.7f, 1f, transform.position);
            UIMessageEvent.Show(takeLine, new Color(0.85f, 0.95f, 0.8f));
            gameObject.SetActive(false);
        }
    }
}
