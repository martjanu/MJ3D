using Ashvale.Core;
using Ashvale.Interaction;
using Ashvale.Player;
using UnityEngine;

namespace Ashvale.Wildwood
{
    /// <summary>
    /// One of Varek Thorne's bell lines across the dell that leads to the hill (region 4): a cord at shin height from
    /// wall to wall, hung with little bells. Walk into it and the whole wood hears (the stars jump, the hunt comes).
    /// At either of its posts it can be cut (click the post), for good (<see cref="WildTasks.BellPrefix"/> + id). All of
    /// them down is the task (<see cref="WildTasks.BellsDown"/>).
    /// </summary>
    public class BellLine : MonoBehaviour, IInteractable
    {
        public string id;
        /// <summary>The line's two ends (its posts), in the world.</summary>
        public Transform a, b;
        /// <summary>The cord and its bells: gone once cut.</summary>
        public GameObject cord;
        /// <summary>How many lines there are in all.</summary>
        public int total = 3;
        public const float StarsRung = 1.5f;

        float rungAt = -99f, next;
        Vector3 lastHero;

        public bool Cut => WildTasks.Has(WildTasks.BellPrefix + id);
        public float InteractRange => 2.2f;
        public bool CanInteract => !Cut;
        public Vector3 InteractPoint
        {
            get
            {
                var hero = Hero.Current;
                if (hero == null || a == null || b == null) return transform.position;
                return (hero.transform.position - a.position).sqrMagnitude < (hero.transform.position - b.position).sqrMagnitude ? a.position : b.position;
            }
        }

        /// <summary>The lines of the part of the wood that is awake (for the arrow: <see cref="WildWay"/>).</summary>
        public static readonly System.Collections.Generic.List<BellLine> All = new System.Collections.Generic.List<BellLine>();
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetAll() => All.Clear();
        void OnEnable() { if (!All.Contains(this)) All.Add(this); }
        void OnDisable() => All.Remove(this);

        /// <summary>The post of this line nearest to <paramref name="from"/>: where the cord is cut.</summary>
        public Vector3 PostNear(Vector3 from)
        {
            if (a == null || b == null) return transform.position;
            return (from - a.position).sqrMagnitude < (from - b.position).sqrMagnitude ? a.position : b.position;
        }

        void Start() { if (cord != null) cord.SetActive(!Cut); }

        public void Interact(Hero hero)
        {
            if (Cut || hero == null || !hero.IsAlive) return;
            WildwoodStory.Mark(WildTasks.BellPrefix + id);
            WildWay.Now();   // the arrow moves on to the next cord at once
            if (cord != null) cord.SetActive(false);
            Audio.AudioDirector.Play(Audio.SfxKind.Gather, 0.5f, 1.4f, InteractPoint);
            int down = 0;
            for (int i = 0; i < total; i++) if (WildTasks.Has(WildTasks.BellPrefix + i)) down++;
            if (down >= total) WildTasks.Finish(WildTasks.QBells, WildTasks.BellsDown, "The last of Varek's bells, muffled in your fist and cut. The dell is quiet. He'll know soon enough that it is.");
            else UIMessageEvent.Show("You close your hand round the nearest bell and cut the cord behind it. It sags without a sound. (" + down + " of " + total + ")", new Color(0.8f, 0.9f, 1f));
        }

        /// <summary>The hero crossed the line between two moments (plain rule, for the tests): the segments cross.</summary>
        public static bool Crossed(Vector2 from, Vector2 to, Vector2 lineA, Vector2 lineB)
        {
            float d1 = Side(lineA, lineB, from), d2 = Side(lineA, lineB, to), d3 = Side(from, to, lineA), d4 = Side(from, to, lineB);
            return d1 * d2 < 0f && d3 * d4 < 0f;
        }
        /// <summary>The hero walked or ran from one moment's place to the next (plain rule, for the tests): no further
        /// than a step can carry him in a frame, even a slow one.</summary>
        public const float LongestStep = 3f;
        public static bool IsStep(Vector3 from, Vector3 to) => (to - from).sqrMagnitude <= LongestStep * LongestStep;

        static float Side(Vector2 p, Vector2 q, Vector2 r) => (q.x - p.x) * (r.y - p.y) - (q.y - p.y) * (r.x - p.x);

        void Update()
        {
            var hero = Hero.Current;
            if (hero == null || !hero.IsAlive || a == null || b == null) return;
            Vector3 hp = hero.transform.position;
            // (a step, not a jump: being put somewhere — a loaded game, a scene, the gallery — is not walking through the cord.
            // Before 2026-11-10 any such move from south of the dell to north of it rang all three: 4.5 stars out of nowhere.)
            if (!Cut && Time.time - rungAt > 6f && IsStep(lastHero, hp) && !Cinematics.Cutscene.Active && !Cinematics.CutsceneGallery.Testing && Crossed(new Vector2(lastHero.x, lastHero.z), new Vector2(hp.x, hp.z), new Vector2(a.position.x, a.position.z), new Vector2(b.position.x, b.position.z)))
            {
                rungAt = Time.time;
                // a string of little brass bells: the hand bell's voice, higher, three of them a breath apart
                Audio.AudioDirector.Play(Audio.SfxKind.Bell, 0.9f, 1.9f, hp);
                Audio.AudioDirector.Play(Audio.SfxKind.Bell, 0.7f, 2.3f, hp);
                Audio.AudioDirector.Play(Audio.SfxKind.Coin, 0.9f, 1.4f, hp);
                UIMessageEvent.Warn("Bells! A whole string of them, jangling down the dell. Somewhere a hound answers.");
                var wm = WildwoodManager.Current;
                if (wm != null && wm.Search != null && !wm.BossFight) { wm.Search.Add(StarsRung); wm.Persist(); }
                HunterSenses.AlertAround(hp, 60f, hp);
            }
            lastHero = hp;
            if (Time.time < next) return;
            next = Time.time + 0.5f;
            if (!Cut && (hp - transform.position).sqrMagnitude < 30f * 30f)
                WildTasks.Reach(WildTasks.QBells, "A cord across the path, shin-high, with little brass bells on it. And another beyond. Varek's work. Touch one, and the whole wood knows where you are.");
        }
    }
}
