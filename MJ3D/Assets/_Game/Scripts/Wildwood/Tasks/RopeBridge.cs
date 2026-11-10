using System.Collections;
using Ashvale.Core;
using Ashvale.Interaction;
using Ashvale.Player;
using Ashvale.World;
using UnityEngine;
using UnityEngine.AI;

namespace Ashvale.Wildwood
{
    /// <summary>
    /// The rope bridge over Splitrock (region 2's first task): its ropes still hang, half its boards are gone into the
    /// cleft. With a bundle of planks and a coil of rope (both lie at the woodcutters' camp south of it) the hero
    /// mends it: an hour's work, then it bears him, and anyone after him. Mended for good (<see cref="WildTasks.BridgeMended"/>).
    /// </summary>
    [RequireComponent(typeof(NavMeshObstacle))]
    public class RopeBridge : MonoBehaviour, IInteractable
    {
        /// <summary>The bridge as he finds it, and as he leaves it.</summary>
        public GameObject broken, whole;
        NavMeshObstacle block;
        bool busy;

        public float InteractRange => 3f;
        /// <summary>Its two ends (he mends it from whichever he stands at).</summary>
        public Transform south, north;
        public Vector3 InteractPoint
        {
            get
            {
                var hero = Hero.Current;
                if (hero == null || south == null || north == null) return transform.position;
                return (hero.transform.position - south.position).sqrMagnitude < (hero.transform.position - north.position).sqrMagnitude ? south.position : north.position;
            }
        }
        public bool CanInteract => !busy && !WildTasks.Has(WildTasks.BridgeMended);

        void Awake() { block = GetComponent<NavMeshObstacle>(); block.carving = true; }
        void Start() => Lay();

        void Lay()
        {
            bool mended = WildTasks.Has(WildTasks.BridgeMended);
            block.enabled = !mended;
            if (broken != null) broken.SetActive(!mended);
            if (whole != null) whole.SetActive(mended);
        }

        public void Interact(Hero hero)
        {
            if (busy || hero == null || !hero.IsAlive || WildTasks.Has(WildTasks.BridgeMended)) return;
            foreach (var h in HunterSenses.All)
                if (h != null && !h.IsBody && (h.SeesHero || h.Ai.IsAggro)) { UIMessageEvent.Warn("Not with them watching!"); return; }
            bool planks = WildTasks.Count(hero, WildTasks.Planks) > 0, rope = WildTasks.Count(hero, WildTasks.Rope) > 0;
            if (!planks || !rope)
            {
                WildTasks.Reach(WildTasks.QBridge, null);
                UIMessageEvent.Show("The ropes hold. The boards don't: half of them are down in the cleft. " +
                    (planks ? "You have the planks; you need rope to lash them." : rope ? "You have rope; you need planks to lay." : "It wants new planks, and rope to lash them down. Woodcutters would have both."),
                    new Color(0.9f, 0.88f, 0.75f));
                return;
            }
            StartCoroutine(Mend(hero));
        }

        IEnumerator Mend(Hero hero)
        {
            busy = true;
            hero.Movement.Stop(); hero.Movement.AcceptInput = false;
            UIMessageEvent.Show("You crawl out along the ropes, laying plank after plank and lashing each one down...", new Color(0.8f, 0.85f, 0.95f));
            Audio.AudioDirector.Play(Audio.SfxKind.Creak, 0.8f, 1f, transform.position);
            Audio.AudioDirector.Play(Audio.SfxKind.Repair, 0.8f, 1f, transform.position);   // boards knocked into place in the dark
            EventBus.Publish(new FadeRequestEvent { dark = true });
            yield return new WaitForSeconds(1.4f);
            WildTasks.Take(hero, WildTasks.Planks); WildTasks.Take(hero, WildTasks.Rope);
            var s = GameSession.Current;
            if (s != null) s.SkipHours(1f);
            WildTasks.Finish(WildTasks.QBridge, WildTasks.BridgeMended);
            Lay();
            Audio.AudioDirector.Play(Audio.SfxKind.Plank, 0.7f, 1.1f, transform.position);   // the last board down
            yield return new WaitForSeconds(0.6f);
            EventBus.Publish(new FadeRequestEvent { dark = false });
            hero.Movement.AcceptInput = true;
            busy = false;
            UIMessageEvent.Show("It sways, and it creaks, and it holds. Don't look down.", new Color(0.8f, 0.9f, 1f));
        }
    }
}
