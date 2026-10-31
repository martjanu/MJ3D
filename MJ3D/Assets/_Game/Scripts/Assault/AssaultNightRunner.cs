using System.Collections;
using Ashvale.Core;
using Ashvale.Player;
using Ashvale.World;
using UnityEngine;

namespace Ashvale.Assault
{
    /// <summary>
    /// Plays the night of the assault (design §4): the next mission not yet done, after the rewind and its card, then
    /// the next, until all four are through. A game loaded half way picks up at the first mission not done.
    /// <see cref="placeHeroOnStart"/> is for the test map only (the Capital's own manager places the hero).
    /// </summary>
    public class AssaultNightRunner : MonoBehaviour
    {
        public MissionRun nyx, ezra, vaelor, hero;
        /// <summary>The split's hour: every mission starts at dusk (time goes back to the split between them).</summary>
        public const float DuskHour = 18.4f;
        public bool placeHeroOnStart;
        public Transform heroStart;

        /// <summary>All four missions done (the Iron Gate opens next).</summary>
        public event System.Action AllDone;
        public bool Running { get; private set; }

        public MissionRun For(PartyMember m) => m == PartyMember.Nyx ? nyx : m == PartyMember.Ezra ? ezra : m == PartyMember.Vaelor ? vaelor : hero;

        IEnumerator Start()
        {
            if (!placeHeroOnStart) yield break;
            yield return null;   // the hero rig and UI finish their Start
            if (heroStart != null) GameSession.PlaceHero(heroStart.position, heroStart.eulerAngles.y);
            if (GameSession.Current != null) GameSession.Current.Arrived("Assault test", "Four missions, one night");
            yield return new WaitForSeconds(1f);
            Play();
        }

        public void Play() { if (!Running) StartCoroutine(Night()); }

        IEnumerator Night()
        {
            Running = true;
            while (true)
            {
                var next = AssaultNight.Next();
                if (next == null) break;
                var run = For(next.Value);
                if (run == null) { Debug.LogWarning("[Assault] No mission for " + next.Value); break; }
                var h = Hero.Current;
                if (h != null) h.Movement.AcceptInput = false;
                var who = next.Value;
                yield return NightRewind.Play(who, AssaultNight.DoneCount(AssaultStory.Has), () => Cinematics.TheSplitScene.For(who));
                var s = GameSession.Current;
                if (s != null) s.Clock.AdvanceHours((DuskHour - s.Clock.Hour + 24f) % 24f);   // back to the split, at dusk
                bool finished = false;
                System.Action done = () => finished = true;
                run.Finished += done;
                run.Begin();
                while (!finished) yield return null;
                run.Finished -= done;
                yield return new WaitForSeconds(1.5f);
            }
            Running = false;
            UIMessageEvent.Show("All four are through. The Iron Gate opens.", new Color(1f, 0.85f, 0.55f));
            AllDone?.Invoke();
        }
    }
}
