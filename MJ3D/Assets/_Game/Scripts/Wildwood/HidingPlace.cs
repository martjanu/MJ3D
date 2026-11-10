using System.Collections;
using Ashvale.Core;
using Ashvale.Interaction;
using Ashvale.Player;
using Ashvale.World;
using UnityEngine;

namespace Ashvale.Wildwood
{
    /// <summary>
    /// A place to vanish into when the whole wood is out after him (a hollow tree, a hollow under a rock, an overturned
    /// cart): crawl in out of sight, lie still while the boots go by, and the search level drops a lot
    /// (<see cref="SearchLevel.HidingPlace"/>). Each one works once (they'd look there next time); remembered in the save
    /// (<see cref="WildwoodStory.HidPrefix"/> + <see cref="id"/>). Not while someone is watching him.
    /// </summary>
    public class HidingPlace : MonoBehaviour, IInteractable
    {
        public enum Kind { HollowTree, UnderRock, OverturnedCart }

        /// <summary>Unique within the chapter (saved).</summary>
        public string id;
        public Kind kind;
        /// <summary>Game hours spent lying still in there.</summary>
        public const float Hours = 1f;

        public float InteractRange => 2.4f;
        public Vector3 InteractPoint => transform.position;
        public bool CanInteract => true;
        public bool Used => WildwoodStory.Has(WildwoodStory.HidPrefix + id);

        static bool busy;
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => busy = false;

        /// <summary>Its mark floats over it, seen from far off and through the trees (the user, 2026-11-10).</summary>
        void Start() => HidingMark.Attach(this);

        public string Label => kind == Kind.HollowTree ? "Hollow Tree" : kind == Kind.UnderRock ? "Hollow Under the Rock" : "Overturned Cart";

        public void Interact(Hero hero)
        {
            if (busy || hero == null || !hero.IsAlive) return;
            if (Used) { UIMessageEvent.Show("You've hidden here before. It's the first place they'd look now.", new Color(0.85f, 0.85f, 0.8f)); return; }
            foreach (var h in HunterSenses.All)
                if (h != null && !h.IsBody && (h.SeesHero || h.Ai.IsAggro)) { UIMessageEvent.Warn("Not with them watching! Lose them first."); return; }
            StartCoroutine(Hide(hero));
        }

        IEnumerator Hide(Hero hero)
        {
            busy = true;
            hero.Movement.Stop();
            hero.Movement.AcceptInput = false;
            UIMessageEvent.Show(kind == Kind.HollowTree ? "You squeeze into the hollow trunk and pull the dead leaves in after you..."
                              : kind == Kind.UnderRock ? "You wriggle into the hollow under the rock, face in the cold earth..."
                              : "You crawl under the cart's broken bed and lie still in the dark...", new Color(0.8f, 0.85f, 0.95f));
            Audio.AudioDirector.Play(Audio.SfxKind.Gather, 0.6f, 0.8f, transform.position);
            EventBus.Publish(new FadeRequestEvent { dark = true });
            yield return new WaitForSeconds(1.4f);
            var s = GameSession.Current;
            if (s != null) { s.SkipHours(Hours); s.Flags.Set(WildwoodStory.HidPrefix + id, true); }
            var wm = WildwoodManager.Current;
            if (wm != null && wm.Search != null) { wm.Search.HidingPlace(); wm.Persist(); }
            yield return new WaitForSeconds(0.6f);
            EventBus.Publish(new FadeRequestEvent { dark = false });
            hero.Movement.AcceptInput = true;
            busy = false;
            UIMessageEvent.Show("Boots went by, close enough to touch. Then nothing. They've lost you — for now.", new Color(0.8f, 0.9f, 1f));
        }
    }
}
