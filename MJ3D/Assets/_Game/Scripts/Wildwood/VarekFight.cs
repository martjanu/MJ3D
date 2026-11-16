using System.Collections;
using Ashvale.AI;
using Ashvale.Core;
using Ashvale.Player;
using Ashvale.World;
using UnityEngine;
using UnityEngine.AI;

namespace Ashvale.Wildwood
{
    /// <summary>
    /// Region 4's boss (design: "the boss of region 4: when his health falls to about 30 % he retreats (smoke, his dog) with
    /// 'We'll meet again'; the arena closes, and stars don't matter during the fight"): Varek Thorne and his big grey dog
    /// catch the hero in the clearing before the hidden door.
    /// <list type="bullet">
    /// <item>Walking into the clearing (once, until he has fled) starts it: they come out of the trees, the ring closes
    /// (carving obstacles), the search level stands still and no searchers come (<see cref="WildwoodManager.BossFight"/>).</item>
    /// <item>He can't be killed (<see cref="Combat.Damageable.HealthFloor"/>): at the floor he throws smoke and is gone
    /// with his dog. <see cref="WildwoodStory.VarekFled"/>, XP, the ring opens.</item>
    /// <item>A death loads the last save: the fight starts again when he comes back into the clearing.</item>
    /// </list>
    /// </summary>
    public class VarekFight : MonoBehaviour
    {
        [SerializeField] EnemyAI enemyPrefab;
        [SerializeField] EnemyDefinition varekDef, dogDef;
        /// <summary>The clearing's radius (the ring stands just outside it).</summary>
        public float radius = 16f;
        /// <summary>Where they come from (local: toward the door).</summary>
        public Vector3 entry = new Vector3(0f, 0f, 12f);
        public const float RetreatAt = 0.3f;
        public const int Xp = 400;

        public static VarekFight Current { get; private set; }
        public EnemyAI Varek { get; private set; }
        public bool Running { get; private set; }
        NavMeshObstacle[] ring;
        EnemyAI dog;
        Transform staging;
        bool fled;

        void Awake()
        {
            Current = this;
            ring = GetComponentsInChildren<NavMeshObstacle>(true);
            foreach (var r in ring) r.gameObject.SetActive(false);
            var st = new GameObject("Varek Staging"); st.SetActive(false); staging = st.transform; staging.SetParent(transform, false);
        }

        void OnDestroy()
        {
            if (Current == this) Current = null;
            if (Running) EndFight();
        }

        void Update()
        {
            if (Running) { Watch(); return; }
            if (fled || WildwoodStory.Has(WildwoodStory.VarekFled)) return;
            var hero = Hero.Current;
            if (hero == null || !hero.IsAlive || Time.frameCount % 10 != 0) return;
            Vector3 d = hero.transform.position - transform.position; d.y = 0f;
            if (d.sqrMagnitude < (radius - 3f) * (radius - 3f)) Arrive();
        }

        bool arriving;
        /// <summary>He steps out of the trees (his scene), then the fight begins.</summary>
        void Arrive()
        {
            if (arriving || Cinematics.Cutscene.Active) return;
            arriving = true;
            var hero = Hero.Current;
            if (hero != null) hero.Movement.Stop();
            // Chapter VII: he has his say and goes, with no fight (the user, 2026-11-16: "there will be no fight with the
            // tracker: I have no real fighting skills"). Chapter IX's roads keep the fight
            Cinematics.VarekArrivalScene.Play(() =>
            {
                arriving = false;
                var h = Hero.Current;
                if (h == null || !h.IsAlive || Running) return;
                if (StarTiers.On) StartCoroutine(Withdraw(h)); else Begin(h);
            });
        }

        void Begin(Hero hero)
        {
            if (enemyPrefab == null || varekDef == null) return;
            Running = true;
            var wm = WildwoodManager.Current;
            if (wm != null) wm.BossFight = true;
            foreach (var r in ring) r.gameObject.SetActive(true);
            Vector3 at = transform.TransformPoint(entry);
            Varek = Dungeon.EnemyFactory.Spawn(enemyPrefab, varekDef, at, transform.eulerAngles.y + 180f, transform, staging);
            Varek.name = "Varek Thorne";
            Varek.Damageable.HealthFloor = Varek.Damageable.Health.Max * RetreatAt;
            Varek.Notice(false);
            if (dogDef != null)
            {
                dog = Dungeon.EnemyFactory.Spawn(enemyPrefab, dogDef, at + transform.right * 2f, transform.eulerAngles.y + 180f, transform, staging);
                dog.name = "Varek's Hound";
                dog.Notice(false);
            }
            UI.BossBar.Expedition = Varek;
            Audio.AudioDirector.Play(Audio.SfxKind.BossRoar, 0.5f, 1.3f, at);
        }

        /// <summary>No fight (Chapter VII): he and his dog stand a moment where the scene left them, then the smoke, and
        /// they are gone. The flag, the XP and the lines as after the fight.</summary>
        IEnumerator Withdraw(Hero hero)
        {
            fled = true;
            Vector3 at = transform.TransformPoint(entry);
            if (enemyPrefab != null && varekDef != null)
            {
                Varek = Dungeon.EnemyFactory.Spawn(enemyPrefab, varekDef, at, transform.eulerAngles.y + 180f, transform, staging);
                Varek.name = "Varek Thorne";
                if (dogDef != null) { dog = Dungeon.EnemyFactory.Spawn(enemyPrefab, dogDef, at + transform.right * 2f, transform.eulerAngles.y + 180f, transform, staging); dog.name = "Varek's Hound"; }
                foreach (var e in new[] { Varek, dog })
                {
                    if (e == null) continue;
                    e.enabled = false;   // they stand: nobody raises a hand
                    if (e.Damageable != null) e.Damageable.Invulnerable = true;
                    var senses = e.GetComponent<HunterSenses>(); if (senses != null) senses.enabled = false;
                }
            }
            WildwoodStory.Mark(WildwoodStory.VarekFled);
            UIMessageEvent.Show("Varek Thorne: “...No. Not here, not with my bells cut and my dog's nose full of this dell. I know where your trail ends now, Traveler. That will do. We'll meet again.”", new Color(0.75f, 0.9f, 0.7f));
            yield return new WaitForSeconds(2.6f);
            foreach (var e in new[] { Varek, dog })
                if (e != null) Combat.CombatFx.SphereBurst(e.transform.position + Vector3.up, 2.4f, new Color(0.6f, 0.62f, 0.6f, 0.8f), 1.6f);
            Audio.AudioDirector.Play(Audio.SfxKind.Thud, 0.7f, 0.7f, at);
            yield return new WaitForSeconds(0.9f);
            if (Varek != null) Destroy(Varek.gameObject);
            if (dog != null) Destroy(dog.gameObject);
            var prog = hero != null ? hero.GetComponent<HeroProgression>() : null;
            if (prog != null && hero.IsAlive) prog.GiveXp(Xp, transform.position);
            UIMessageEvent.Show("When the smoke thins, he's gone, and the dog with him. Only the marks on the old posts are left watching.", new Color(0.85f, 0.85f, 0.8f));
        }

        void Watch()
        {
            var hero = Hero.Current;
            if (Varek == null || hero == null || !hero.IsAlive) { if (hero != null && !hero.IsAlive) EndFight(); return; }
            if (Varek.Damageable.Health.Current <= Varek.Damageable.HealthFloor + 0.5f) StartCoroutine(Retreat(hero));
        }

        IEnumerator Retreat(Hero hero)
        {
            Running = false; fled = true;
            WildwoodStory.Mark(WildwoodStory.VarekFled);
            UIMessageEvent.Show("Varek Thorne: “Not bad... not bad at all. This isn't over, Traveler. We'll meet again.”", new Color(0.75f, 0.9f, 0.7f));
            foreach (var e in new[] { Varek, dog })
            {
                if (e == null) continue;
                e.enabled = false;
                if (e.Agent != null && e.Agent.enabled) e.Agent.ResetPath();
                Combat.CombatFx.SphereBurst(e.transform.position + Vector3.up, 2.4f, new Color(0.6f, 0.62f, 0.6f, 0.8f), 1.6f);
            }
            Audio.AudioDirector.Play(Audio.SfxKind.Thud, 0.7f, 0.7f, Varek != null ? Varek.transform.position : transform.position);
            yield return new WaitForSeconds(0.9f);
            if (Varek != null) Destroy(Varek.gameObject);
            if (dog != null) Destroy(dog.gameObject);
            var prog = hero != null ? hero.GetComponent<HeroProgression>() : null;
            if (prog != null && hero.IsAlive) prog.GiveXp(Xp, transform.position);
            EndFight();
            UIMessageEvent.Show("When the smoke thins, he's gone, and the dog with him. Only the marks on the old posts are left watching.", new Color(0.85f, 0.85f, 0.8f));
        }

        void EndFight()
        {
            Running = false;
            foreach (var r in ring) if (r != null) r.gameObject.SetActive(false);
            if (UI.BossBar.Expedition == Varek) UI.BossBar.Expedition = null;
            var wm = WildwoodManager.Current;
            if (wm != null) wm.BossFight = false;
        }
    }
}
