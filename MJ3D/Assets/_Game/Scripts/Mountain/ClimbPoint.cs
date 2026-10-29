using System.Collections;
using Ashvale.Core;
using Ashvale.Interaction;
using Ashvale.Player;
using Ashvale.World;
using UnityEngine;

namespace Ashvale.Mountain
{
    /// <summary>
    /// A place where the mountain needs gear (Chapter VIII, "Climbing gear"): a drop a rope gets you down, a wall of ice
    /// an ice axe and crampons get you up. With the gear in your pack it takes you to <see cref="to"/> (a short fade, the
    /// sounds of the climb); without, it says only what you see — no warning, the player works it out. Both ways: a
    /// matching point stands at the other end.
    /// </summary>
    public class ClimbPoint : MonoBehaviour, IInteractable
    {
        public Transform to;
        public string[] needs = new string[0];
        [TextArea] public string look = "A sheer drop. No way down without a rope.";
        [TextArea] public string doing = "You make the rope fast and let yourself down, hand under hand.";
        public float seconds = 2.5f;

        bool busy;

        public float InteractRange => 3f;
        public Vector3 InteractPoint => transform.position;
        public bool CanInteract => !busy;

        public void Interact(Hero hero)
        {
            if (busy || to == null) return;
            if (!GreyspineManager.HasAll(needs)) { UIMessageEvent.Show(look, new Color(0.85f, 0.88f, 0.95f)); return; }
            StartCoroutine(Climb(hero));
        }

        IEnumerator Climb(Hero hero)
        {
            busy = true;
            hero.Movement.Stop();
            hero.Movement.AcceptInput = false;
            UIMessageEvent.Show(doing, new Color(0.85f, 0.9f, 1f));
            EventBus.Publish(new FadeRequestEvent { dark = true });
            for (float t = 0f; t < seconds; t += 0.6f)
            {
                Audio.AudioDirector.Play(Audio.SfxKind.Gather, 0.45f, Random.Range(0.7f, 0.9f), hero.transform.position);   // boots on rock, the rope's rasp
                yield return new WaitForSeconds(0.6f);
            }
            GameSession.PlaceHero(to.position, to.eulerAngles.y);
            yield return null;
            EventBus.Publish(new FadeRequestEvent { dark = false });
            busy = false;
        }
    }
}
