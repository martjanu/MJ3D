using Ashvale.Combat;
using Ashvale.Core;
using Ashvale.Interaction;
using Ashvale.Player;
using UnityEngine;

namespace Ashvale.Wildwood
{
    /// <summary>
    /// One of Varek Thorne's snares in the dell that leads to the hill (region 4; the user's task list, 2026-11-10:
    /// "bell lines and traps ring the way to the hill"): a noose laid on the path under a few dead leaves, a sapling
    /// bent over it. Step in it and it takes the hero's leg: he hangs there a few breaths, hurt, and the rattle of
    /// it tells the wood where he is (the stars rise, less than for a bell line). Seen in time it can be cut loose
    /// (click it). Sprung or cut, it is spent for good (<see cref="Prefix"/> + id). The bell lines are the task;
    /// the snares are what makes walking the dell without looking cost something.
    /// </summary>
    public class Snare : MonoBehaviour, IInteractable
    {
        public string id;
        /// <summary>The snare set (the bent sapling, the noose on the ground) and spent (the sapling upright).</summary>
        public GameObject set, spent;

        public const string Prefix = "ch7_snare_";
        /// <summary>How near the noose's middle a step springs it (m), how long it holds him (s), what it adds to the
        /// search (stars), and the share of his health it costs.</summary>
        public const float Radius = 0.75f, HoldSeconds = 2.6f, Stars = 1f, HurtShare = 0.06f;

        static bool hinted;
        float next;

        public bool Spent => WildTasks.Has(Prefix + id);
        public float InteractRange => 2.2f;
        public bool CanInteract => !Spent;
        public Vector3 InteractPoint => transform.position;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => hinted = false;

        void Start() => Show();

        void Show()
        {
            bool s = Spent;
            if (set != null) set.SetActive(!s);
            if (spent != null) spent.SetActive(s);
        }

        /// <summary>A step at <paramref name="foot"/> springs a snare whose noose lies at <paramref name="noose"/>
        /// (plain rule, for the tests).</summary>
        public static bool Springs(Vector2 foot, Vector2 noose) => (foot - noose).sqrMagnitude < Radius * Radius;

        public void Interact(Hero hero)
        {
            if (Spent || hero == null || !hero.IsAlive) return;
            WildwoodStory.Mark(Prefix + id);
            Show();
            Audio.AudioDirector.Play(Audio.SfxKind.Gather, 0.5f, 1.3f, transform.position);
            Audio.AudioDirector.Play(Audio.SfxKind.WoodSnap, 0.35f, 1.3f, transform.position);
            UIMessageEvent.Show("You cut the cord at the peg. The sapling whips upright and the noose swings empty. One less.", new Color(0.8f, 0.9f, 1f));
        }

        void Update()
        {
            if (Spent) return;
            var hero = Hero.Current;
            if (hero == null || !hero.IsAlive || Cinematics.Cutscene.Active || Cinematics.CutsceneGallery.Testing) return;
            Vector3 hp = hero.transform.position, p = transform.position;
            if (Mathf.Abs(hp.y - p.y) < 2f && Springs(new Vector2(hp.x, hp.z), new Vector2(p.x, p.z))) { Spring(hero); return; }
            if (hinted || Time.time < next) return;
            next = Time.time + 0.4f;
            if ((hp - p).sqrMagnitude < 5f * 5f)
            {
                hinted = true;   // once: after that it's his own eyes
                UIMessageEvent.Show("A sapling bent over the path, and the leaves under it lie too neatly. A snare. Varek doesn't only hang bells.", new Color(0.9f, 0.88f, 0.75f));
            }
        }

        void Spring(Hero hero)
        {
            WildwoodStory.Mark(Prefix + id);
            Show();
            Vector3 p = transform.position;
            Audio.AudioDirector.Play(Audio.SfxKind.WoodSnap, 1f, 0.9f, p);
            Audio.AudioDirector.Play(Audio.SfxKind.Swing, 0.9f, 0.7f, p);
            Audio.AudioDirector.Play(Audio.SfxKind.HurtHero, 0.7f, 1f, p);
            if (hero.Status != null) hero.Status.ApplyRoot(HoldSeconds);
            hero.Damageable.ApplyDamage(DamageInfo.Simple(Mathf.Max(3f, hero.Damageable.Health.Max * HurtShare), DamageType.Physical, gameObject));
            UIMessageEvent.Warn("The ground jerks your leg out from under you — a snare! The sapling thrashes, and every bird in the dell goes up.");
            var wm = WildwoodManager.Current;
            if (wm != null && wm.Search != null && !wm.BossFight) { wm.Search.Add(Stars); wm.Persist(); }
            HunterSenses.AlertAround(p, 40f, p);
        }
    }
}
