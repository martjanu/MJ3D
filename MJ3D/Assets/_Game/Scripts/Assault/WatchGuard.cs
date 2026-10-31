using Ashvale.AI;
using Ashvale.Audio;
using Ashvale.Combat;
using Ashvale.Player;
using UnityEngine;

namespace Ashvale.Assault
{
    /// <summary>
    /// A guard Nyx must not be seen by (design §4: Chapter VII's stealth — sight cones, bodies found, silent takedowns
    /// from behind). Walks its round (<see cref="EnemyAI"/> holds still: the guard isn't fighting unless it sees her);
    /// its cone shrinks in the rain (<see cref="AssaultRain.SenseFactor"/>). Seeing the one played, or a body, fails
    /// the stage (being seen raises the alarm). Hit from behind while unaware: a silent takedown — on the wall the body
    /// goes over the edge into the lake (a splash the rain mostly hides).
    /// </summary>
    [RequireComponent(typeof(EnemyAI))]
    public class WatchGuard : MonoBehaviour
    {
        public Vector3[] round = new Vector3[0];
        public float sight = 12f, cone = 70f, pause = 3f;
        /// <summary>On a wall top: a takedown tips the body into the lake.</summary>
        public bool onWall;
        public System.Action<WatchGuard> TakenDown;

        EnemyAI ai;
        UnityEngine.AI.NavMeshAgent agent;
        int at;
        float waitUntil, nextLook;
        bool down;
        Light lantern;

        public bool IsDown => down;
        public static readonly System.Collections.Generic.List<WatchGuard> All = new System.Collections.Generic.List<WatchGuard>();

        void OnEnable() => All.Add(this);
        void OnDisable() => All.Remove(this);

        void Start()
        {
            ai = GetComponent<EnemyAI>();
            agent = GetComponent<UnityEngine.AI.NavMeshAgent>();
            ai.enabled = false;   // a watcher, not a fighter (the alarm is the danger)
            ai.Damageable.Damaged += OnHit;
            lantern = new GameObject("Lantern").AddComponent<Light>();
            lantern.transform.SetParent(transform, false); lantern.transform.localPosition = new Vector3(0.35f, 1.5f, 0.35f);
            lantern.type = LightType.Point; lantern.range = 6f; lantern.intensity = 1.8f; lantern.color = new Color(1f, 0.72f, 0.38f); lantern.shadows = LightShadows.None;
        }

        void OnDestroy() { if (ai != null) ai.Damageable.Damaged -= OnHit; }

        void Update()
        {
            if (down || ai == null) return;
            Walk();
            if (Time.time < nextLook) return;
            nextLook = Time.time + 0.15f;
            var run = MissionRun.Current;
            var hero = Hero.Current;
            if (run == null || !run.Running || hero == null || !hero.IsAlive) return;
            if (Sees(hero.transform.position + Vector3.up * 1f)) { Alarm("You were seen. The guard shouts the alarm."); return; }
            foreach (var g in All)
                if (g != this && g.IsDown && g.bodyLying && Sees(g.transform.position + Vector3.up * 0.3f)) { Alarm("A guard found a body and raised the alarm."); return; }
        }

        bool bodyLying;

        void Walk()
        {
            if (agent == null || !agent.enabled || !agent.isOnNavMesh || round == null || round.Length == 0 || Time.time < waitUntil) return;
            var target = round[at];
            if (!agent.hasPath || (agent.destination - target).sqrMagnitude > 1f) agent.SetDestination(target);
            agent.speed = 1.6f;
            if ((transform.position - target).sqrMagnitude < 0.6f * 0.6f) { at = (at + 1) % round.Length; waitUntil = Time.time + pause; }
        }

        /// <summary>Within the cone (range shrunk by the rain), no wall between, at about the same height.</summary>
        public bool Sees(Vector3 p)
        {
            Vector3 eye = transform.position + Vector3.up * 1.6f;
            Vector3 d = p - eye;
            float range = sight * AssaultRain.SenseFactor;
            if (d.sqrMagnitude > range * range || Mathf.Abs(d.y) > 4f) return false;
            Vector3 flat = d; flat.y = 0f;
            if (flat.sqrMagnitude > 1.5f && Vector3.Angle(transform.forward, flat) > cone * 0.5f) return false;
            return !Physics.Linecast(eye, p, Core.Layers.WallMask, QueryTriggerInteraction.Ignore);
        }

        void Alarm(string why)
        {
            var run = MissionRun.Current;
            AudioDirector.Play(SfxKind.Horn, 0.7f, 1.2f, transform.position);
            if (run != null && run.member == PartyMember.Nyx) AssaultStory.Mark(AssaultStory.NyxSeen);
            if (run != null) run.FailStage(why);
        }

        /// <summary>Hit: from behind and unaware — a silent takedown; anything else — the alarm.</summary>
        void OnHit(DamageResult r, DamageInfo info)
        {
            if (down) return;
            var hero = Hero.Current;
            if (hero == null) return;
            Vector3 toHero = hero.transform.position - transform.position; toHero.y = 0f;
            bool behind = Vector3.Angle(transform.forward, toHero) > 110f;
            if (!behind) { Alarm("The guard saw the blow coming and shouted."); return; }
            TakeDown();
        }

        public void TakeDown()
        {
            if (down) return;
            down = true;
            if (agent != null && agent.enabled && agent.isOnNavMesh) agent.ResetPath();
            if (lantern != null) lantern.enabled = false;
            AudioDirector.Play(SfxKind.Thud, 0.5f, 1.2f, transform.position);
            ai.Damageable.Kill();
            if (onWall)
            {
                // over the edge, into the lake: gone (the rain hides most of the splash)
                StartCoroutine(OverTheEdge());
            }
            else bodyLying = true;
            TakenDown?.Invoke(this);
        }

        System.Collections.IEnumerator OverTheEdge()
        {
            yield return new WaitForSeconds(0.4f);
            Vector3 from = transform.position, outward = new Vector3(from.x, 0f, from.z).normalized;
            for (float t = 0f; t < 0.8f; t += Time.deltaTime) { transform.position = from + outward * (t * 4f) + Vector3.down * (t * t * 18f); yield return null; }
            AudioDirector.Play(SfxKind.Splash, 0.45f * (1f - 0.6f * AssaultRain.Amount), 0.9f, transform.position);
            gameObject.SetActive(false);
        }

        /// <summary>The stage again: up and on his round (from where the scene put him).</summary>
        public void ResetGuard(Vector3 at0)
        {
            down = false; bodyLying = false; at = 0;
            gameObject.SetActive(true);
            if (ai == null) ai = GetComponent<EnemyAI>();
            ai.Damageable.Revive();
            if (agent != null && agent.enabled) agent.Warp(at0);
            if (lantern != null) lantern.enabled = true;
        }
    }
}
