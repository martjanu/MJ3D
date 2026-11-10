using System.Collections;
using Ashvale.Core;
using Ashvale.Interaction;
using Ashvale.Player;
using Ashvale.World;
using UnityEngine;

namespace Ashvale.Wildwood
{
    /// <summary>
    /// The old ferry landing on the Alder (region 1's other way across): a pile of cut logs and no ferry. With a coil of
    /// rope the hero lashes a raft together (two hours' work); after that the raft poles him across, and back, as often
    /// as he likes. Remembered in the save (<see cref="WildTasks.RaftBuilt"/>, and which bank the raft lies at).
    /// </summary>
    public class RaftLanding : MonoBehaviour, IInteractable
    {
        /// <summary>Where he stands on each bank, and where the raft lies at each.</summary>
        public Transform south, north, raftSouth, raftNorth;
        public Transform raft;
        public GameObject logs;

        bool busy;
        bool Built => WildTasks.Has(WildTasks.RaftBuilt);
        bool AtNorth => WildTasks.Has(WildTasks.RaftNorthBank);

        public float InteractRange => 3.2f;
        public Vector3 InteractPoint => transform.position;
        public bool CanInteract => !busy;

        void Start() => Lay();

        void Lay()
        {
            if (raft != null)
            {
                raft.gameObject.SetActive(Built);
                var at = AtNorth ? raftNorth : raftSouth;
                if (at != null) raft.SetPositionAndRotation(at.position, at.rotation);
            }
            if (logs != null) logs.SetActive(!Built);
            // the click follows the raft: at the landing until it's built, then wherever the raft lies
            if (Built)
            {
                var bank = AtNorth ? north : south;
                if (bank != null) transform.position = bank.position;
            }
        }

        public void Interact(Hero hero)
        {
            if (busy || hero == null || !hero.IsAlive) return;
            foreach (var h in HunterSenses.All)
                if (h != null && !h.IsBody && (h.SeesHero || h.Ai.IsAggro)) { UIMessageEvent.Warn("Not with them watching!"); return; }
            if (!Built)
            {
                if (WildTasks.Count(hero, WildTasks.Rope) <= 0)
                {
                    WildTasks.Reach(WildTasks.QRiver, null);
                    UIMessageEvent.Show("An old ferry landing: a stack of cut logs, grey with weather. Enough for a raft, and nothing to bind them with. A good length of rope would do it.", new Color(0.9f, 0.88f, 0.75f));
                    return;
                }
                StartCoroutine(Build(hero));
                return;
            }
            StartCoroutine(Cross(hero));
        }

        IEnumerator Build(Hero hero)
        {
            busy = true;
            hero.Movement.Stop(); hero.Movement.AcceptInput = false;
            UIMessageEvent.Show("You drag the logs down to the water and lash them side by side with the rope...", new Color(0.8f, 0.85f, 0.95f));
            Audio.AudioDirector.Play(Audio.SfxKind.Creak, 0.8f, 0.8f, transform.position);
            EventBus.Publish(new FadeRequestEvent { dark = true });
            yield return new WaitForSeconds(1.4f);
            WildTasks.Take(hero, WildTasks.Rope);
            var s = GameSession.Current;
            if (s != null) s.SkipHours(2f);
            WildwoodStory.Mark(WildTasks.RaftBuilt);
            Lay();
            Audio.AudioDirector.Play(Audio.SfxKind.Thud, 0.7f, 0.8f, transform.position);
            yield return new WaitForSeconds(0.6f);
            EventBus.Publish(new FadeRequestEvent { dark = false });
            hero.Movement.AcceptInput = true;
            busy = false;
            UIMessageEvent.Show("It floats. Low, and it will turn like a drunk, but it floats. A pole from the bank, and you can cross.", new Color(0.8f, 0.9f, 1f));
        }

        IEnumerator Cross(Hero hero)
        {
            busy = true;
            hero.Movement.Stop(); hero.Movement.AcceptInput = false;
            bool toNorth = !AtNorth;
            UIMessageEvent.Show("You push off and lean on the pole. The current takes hold...", new Color(0.8f, 0.85f, 0.95f));
            Audio.AudioDirector.Play(Audio.SfxKind.Splash, 0.8f, 0.8f, transform.position);
            EventBus.Publish(new FadeRequestEvent { dark = true });
            yield return new WaitForSeconds(1.3f);
            var gs = GameSession.Current;
            if (gs != null) { gs.Flags.Set(WildTasks.RaftNorthBank, toNorth); gs.SkipHours(0.25f); }
            Lay();
            var bank = toNorth ? north : south;
            if (bank != null) GameSession.PlaceHero(bank.position, bank.eulerAngles.y);
            var wm = WildwoodManager.Current;
            if (wm != null) wm.Trail.Break();   // the water takes his scent
            Audio.AudioDirector.Play(Audio.SfxKind.Splash, 0.6f, 1.1f, transform.position);
            yield return new WaitForSeconds(0.5f);
            EventBus.Publish(new FadeRequestEvent { dark = false });
            hero.Movement.AcceptInput = true;
            busy = false;
        }
    }
}
