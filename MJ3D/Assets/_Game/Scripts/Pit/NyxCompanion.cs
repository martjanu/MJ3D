using Ashvale.AI;
using Ashvale.Combat;
using Ashvale.Core;
using Ashvale.Npc;
using Ashvale.Player;
using UnityEngine;
using UnityEngine.AI;

namespace Ashvale.Pit
{
    /// <summary>
    /// Nyx on her feet: she keeps a few steps behind the hero, rides the platform with him, and goes for whatever
    /// attacks him (on floor 0, every one of the staff) — quick, with a step through the shadows to come out behind
    /// them. She kept her skills all those months: her blows kill. She can't be killed (a story companion), and in the
    /// dark her wounds close. Stand-in look until her model is exported in step G.
    /// </summary>
    public class NyxCompanion : MonoBehaviour
    {
        public const float Damage = 45f, StrikeEvery = 0.9f, Reach = 1.6f, Sight = 9f;
        public static NyxCompanion Current { get; private set; }

        NpcBrain brain;
        NavMeshAgent agent;
        Damageable body;
        Damageable target;
        float nextThink, nextStrike, nextBark;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => Current = null;

        public static NyxCompanion Take(NpcBrain npc)
        {
            var c = npc.GetComponent<NyxCompanion>() ?? npc.gameObject.AddComponent<NyxCompanion>();
            return c;
        }

        void Awake()
        {
            Current = this;
            brain = GetComponent<NpcBrain>();
            agent = GetComponent<NavMeshAgent>();
            body = GetComponent<Damageable>() ?? gameObject.AddComponent<Damageable>();
            body.Configure(600f, 3f, 6f, null, CreatureTag.None);
            body.Friendly = true;
            body.HealthFloor = 1f;   // a story companion: knocked about, never killed
            if (brain != null) { brain.Direct(true); brain.BusyMessage = null; }
            if (agent != null) { agent.enabled = true; agent.stoppingDistance = 1.5f; agent.speed = 4.2f; }
        }

        void OnDestroy() { if (Current == this) Current = null; }

        /// <summary>The hero boards or steps off: she goes with him.</summary>
        public void Ride(Transform platform, Vector3 at)
        {
            if (agent != null) agent.enabled = false;
            StopAllCoroutines();
            StartCoroutine(HopOn(platform, at));
        }

        /// <summary>She jumps aboard after him: a short run-up and a leap onto the slab (backlog 65, 2026-11-08: no more
        /// appearing on it).</summary>
        System.Collections.IEnumerator HopOn(Transform platform, Vector3 at)
        {
            var anim = GetComponentInChildren<Animator>();
            Vector3 from = transform.position;
            var dir = at - from; dir.y = 0f;
            if (dir.sqrMagnitude > 0.01f) transform.rotation = Quaternion.LookRotation(dir);
            AnimCue.Fire(anim, "Jump", "Interact");
            Audio.PitSounds.Hop(from);
            Vector3 local = platform.InverseTransformPoint(at);   // where on the slab (it may already be moving)
            for (float t = 0f; t < 1f; t += Time.deltaTime / 0.55f)
            {
                if (platform == null) yield break;
                Vector3 to = platform.TransformPoint(local);
                var p = Vector3.Lerp(from, to, Mathf.SmoothStep(0f, 1f, t)); p.y += Mathf.Sin(t * Mathf.PI) * 0.9f;
                transform.position = p;
                yield return null;
            }
            transform.SetParent(platform, true);
            transform.position = platform.TransformPoint(local);
            Audio.PitSounds.Hop(transform.position);
        }

        public void Land(Transform parent, Vector3 near)
        {
            transform.SetParent(parent, true);
            if (NavMesh.SamplePosition(near, out var hit, 3f, NavMesh.AllAreas)) near = hit.position;
            transform.position = near;
            if (agent != null) { agent.enabled = true; if (agent.isOnNavMesh) agent.Warp(near); }
        }

        void Update()
        {
            var hero = Hero.Current;
            if (hero == null) return;
            // in the dark her wounds close
            if (Skills.PitSpells.InDarkAt(transform.position)) body.Heal(12f * Time.deltaTime);
            if (agent == null || !agent.enabled || !agent.isOnNavMesh) return;
            if (Time.time >= nextThink)
            {
                nextThink = Time.time + 0.3f;
                if (target == null || !target.IsAlive) target = PickTarget(hero);
            }
            if (target != null && target.IsAlive)
            {
                float d = Vector3.Distance(transform.position, target.transform.position);
                if (d > 3.5f && d < Sight && Time.time >= nextStrike - 0.2f)
                {
                    // out of the shadows, behind it
                    var behind = target.transform.position - target.transform.forward * 1.1f;
                    if (NavMesh.SamplePosition(behind, out var hit, 1.5f, NavMesh.AllAreas)) { CombatFx.Burst(transform.position + Vector3.up, 0.8f, new Color(0.15f, 0.1f, 0.2f), 0.3f); agent.Warp(hit.position); }
                }
                else if (d > Reach) agent.SetDestination(target.transform.position);
                if (Vector3.Distance(transform.position, target.transform.position) <= Reach + 0.4f && Time.time >= nextStrike)
                {
                    nextStrike = Time.time + StrikeEvery;
                    agent.ResetPath();
                    var look = target.transform.position - transform.position; look.y = 0f;
                    if (look.sqrMagnitude > 0.01f) transform.rotation = Quaternion.LookRotation(look);
                    var info = DamageInfo.Simple(Damage, DamageType.Physical, hero.gameObject);   // her kills are his to claim
                    info.critChance = 0.3f; info.critMultiplier = 2f;
                    target.ApplyDamage(info);
                    if (Time.time >= nextBark && Random.value < 0.25f) { nextBark = Time.time + 12f; UIMessageEvent.Show("Nyx: “" + Lines[Random.Range(0, Lines.Length)] + "”", new Color(0.8f, 0.72f, 0.9f)); }
                }
                return;
            }
            // follow, a few steps behind
            float toHero = Vector3.Distance(transform.position, hero.transform.position);
            if (toHero > 14f && NavMesh.SamplePosition(hero.transform.position - hero.transform.forward * 1.5f, out var near, 3f, NavMesh.AllAreas)) agent.Warp(near.position);
            else if (toHero > 2.6f) agent.SetDestination(hero.transform.position - hero.transform.forward * 1.4f);
        }

        /// <summary>Whatever is after the hero (or anything at all on floor 0, the staff's level).</summary>
        Damageable PickTarget(Hero hero)
        {
            bool floor0 = PitManager.Current != null && PitManager.Current.HeroFloor == 0;
            Damageable best = null; float bd = float.MaxValue;
            foreach (var e in EnemyAI.All)
            {
                if (e == null || e.IsDead) continue;
                if (!floor0 && !e.IsAggro) continue;
                if (e.GetComponent<PitPrisoner>() is PitPrisoner pp && pp.Data.id == PitWorld.CorvinId) continue;
                float d = (e.transform.position - transform.position).sqrMagnitude;
                if (d < Sight * Sight * 4f && d < bd) { bd = d; best = e.GetComponent<Damageable>(); }
            }
            return best;
        }

        static readonly string[] Lines = { "Stay behind me.", "Too slow.", "Next.", "They never learn to look behind them." };
    }
}
