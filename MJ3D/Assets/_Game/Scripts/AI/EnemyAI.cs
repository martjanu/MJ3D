using System.Collections.Generic;
using Ashvale.Combat;
using Ashvale.Core;
using Ashvale.Player;
using UnityEngine;
using UnityEngine.AI;

namespace Ashvale.AI
{
    /// <summary>
    /// Enemy brain: Idle -> Chase -> WindUp -> Recover -> (Chase | Return). Perception is staggered,
    /// packs alert each other, attacks need an <see cref="AttackTokens"/> slot, and the wind-up is
    /// interruptible (stun cancels the hit). On death it becomes a corpse.
    /// </summary>
    [RequireComponent(typeof(NavMeshAgent), typeof(Damageable), typeof(StatusEffects))]
    public class EnemyAI : MonoBehaviour
    {
        enum State { Idle, Chase, WindUp, Recover, Return, Dead }

        [SerializeField] EnemyDefinition definition;
        [Tooltip("Optional: shown during the wind-up as a warning.")]
        [SerializeField] Renderer telegraph;

        /// <summary>All living or dead enemies in the scene (for pack alerts and health bars).</summary>
        public static readonly List<EnemyAI> All = new List<EnemyAI>();

        public EnemyDefinition Definition => definition;
        public Damageable Damageable { get; private set; }
        public bool IsDead => state == State.Dead;
        public bool IsAggro => state == State.Chase || state == State.WindUp || state == State.Recover;
        /// <summary>True briefly before the hit lands (for UI/telegraphs).</summary>
        public bool IsWindingUp => state == State.WindUp;

        const float ThinkInterval = 0.2f;

        State state = State.Idle;
        NavMeshAgent agent;
        StatusEffects status;
        Vector3 home;
        float nextThink, stateEnd, nextAttack;
        Vector3 lastPlayerPos;
        Hero hero;
        AttackTokens tokens;
        float ringAngle;

        void Awake()
        {
            agent = GetComponent<NavMeshAgent>();
            Damageable = GetComponent<Damageable>();
            status = GetComponent<StatusEffects>();
            if (definition != null) Apply(definition);
            home = transform.position;
            nextThink = Random.value * ThinkInterval; // stagger perception across enemies
            ringAngle = Random.value * 360f;
            if (telegraph != null) telegraph.enabled = false;
        }

        public void Apply(EnemyDefinition def)
        {
            definition = def;
            if (Damageable == null) Damageable = GetComponent<Damageable>();
            if (agent == null) agent = GetComponent<NavMeshAgent>();
            Damageable.Configure(def.maxHealth, 0f, def.armor, def.resistances, def.tags);
            agent.speed = def.moveSpeed;
        }

        void OnEnable()
        {
            All.Add(this);
            Damageable.Died += OnDied;
            Damageable.Damaged += OnDamaged;
            status.Interrupted += OnInterrupted;
        }

        void OnDisable()
        {
            All.Remove(this);
            Damageable.Died -= OnDied;
            Damageable.Damaged -= OnDamaged;
            status.Interrupted -= OnInterrupted;
            if (tokens != null) tokens.Release(this);
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => All.Clear();

        void Update()
        {
            if (state == State.Dead || definition == null) return;
            if (hero == null) { hero = Hero.Current; if (hero != null) tokens = hero.GetComponent<AttackTokens>(); }

            if (status.IsStunned)
            {
                Halt();
                if (state == State.WindUp) EndAttack(0.3f);
                return;
            }
            agent.speed = definition.moveSpeed * status.SpeedMultiplier;

            bool heroAlive = hero != null && hero.IsAlive;
            Vector3 heroPos = heroAlive ? hero.transform.position : Vector3.zero;
            Vector3 toHero = heroPos - transform.position; toHero.y = 0f;
            float dist = toHero.magnitude;

            switch (state)
            {
                case State.Idle:
                    if (Time.time >= nextThink)
                    {
                        nextThink = Time.time + ThinkInterval;
                        if (heroAlive && dist <= definition.aggroRange &&
                            CombatQuery.HasLineOfSight(transform.position, heroPos, Layers.WallMask))
                            Aggro(true);
                    }
                    break;

                case State.Chase:
                    if (!heroAlive || (transform.position - home).magnitude > definition.leashRange) { GoHome(); break; }
                    float reach = definition.attackRange + Damageable.Radius + 0.4f;
                    bool canSee = !definition.isRanged || CombatQuery.HasLineOfSight(transform.position, heroPos, Layers.WallMask);
                    if (dist <= reach && canSee && Time.time >= nextAttack)
                    {
                        if (tokens == null || tokens.TryAcquire(this, definition.isRanged)) { StartWindUp(); break; }
                        WaitAround(heroPos, reach + 1.5f);   // no free slot: circle at a distance
                        break;
                    }
                    if (dist <= reach && canSee) { Halt(); Face(toHero); break; }
                    if (Time.time >= nextThink || (heroPos - lastPlayerPos).sqrMagnitude > 0.25f)
                    {
                        nextThink = Time.time + ThinkInterval;
                        lastPlayerPos = heroPos;
                        MoveTo(heroPos);
                    }
                    break;

                case State.WindUp:
                    Face(toHero);
                    if (Time.time >= stateEnd)
                    {
                        if (heroAlive) Strike(heroPos, dist);
                        EndAttack(definition.recovery);
                    }
                    break;

                case State.Recover:
                    if (Time.time >= stateEnd)
                    {
                        if (tokens != null) tokens.Release(this);   // the slot is held through recovery
                        state = heroAlive ? State.Chase : State.Return;
                    }
                    break;

                case State.Return:
                    if (heroAlive && dist <= definition.aggroRange * 0.6f) { Aggro(true); break; }
                    if (!agent.pathPending && agent.remainingDistance <= agent.stoppingDistance + 0.2f)
                    {
                        state = State.Idle;
                        Damageable.Revive();
                    }
                    break;
            }
        }

        // ---------- behaviour ----------

        void Aggro(bool alertPack)
        {
            if (state == State.Dead) return;
            if (state == State.Idle || state == State.Return) state = State.Chase;
            if (!alertPack) return;
            for (int i = 0; i < All.Count; i++)
            {
                var other = All[i];
                if (other == this || other.state != State.Idle) continue;
                if ((other.transform.position - transform.position).sqrMagnitude <= definition.packAlertRadius * definition.packAlertRadius)
                    other.Aggro(false);
            }
        }

        void StartWindUp()
        {
            Halt();
            state = State.WindUp;
            stateEnd = Time.time + definition.windup;
            if (telegraph != null) telegraph.enabled = true;
        }

        void EndAttack(float recovery)
        {
            if (telegraph != null) telegraph.enabled = false;
            nextAttack = Time.time + definition.attackCooldown;
            state = State.Recover;
            stateEnd = Time.time + recovery;
        }

        void Strike(Vector3 heroPos, float dist)
        {
            var info = DamageInfo.Simple(definition.attackDamage, definition.attackType, gameObject);
            info.knockback = definition.knockback;
            info.poisonPerSecond = definition.poisonPerSecond;
            info.poisonSeconds = definition.poisonSeconds;
            if (definition.isRanged)
            {
                Vector3 dir = heroPos - transform.position; dir.y = 0f;
                CombatFx.LaunchProjectile(new ProjectileSpec
                {
                    origin = transform.position + Vector3.up * 1.2f + dir.normalized * 0.6f,
                    direction = dir, speed = definition.projectileSpeed,
                    maxDistance = definition.attackRange + 6f, radius = 0.2f,
                    targetMask = 1 << Layers.Player, damage = info,
                    color = definition.projectileColor, visualScale = 0.25f
                });
            }
            else if (dist <= definition.attackRange + Damageable.Radius + 1f)
            {
                hero.Damageable.ApplyDamage(info);
            }
        }

        void GoHome()
        {
            if (tokens != null) tokens.Release(this);
            state = State.Return;
            MoveTo(home);
        }

        void WaitAround(Vector3 center, float radius)
        {
            if (Time.time < nextThink) return;
            nextThink = Time.time + ThinkInterval * 3f;
            ringAngle += 25f;
            Vector3 p = center + Quaternion.Euler(0f, ringAngle, 0f) * Vector3.forward * radius;
            MoveTo(p);
        }

        void MoveTo(Vector3 p)
        {
            if (!agent.enabled || !agent.isOnNavMesh || status.IsRooted) return;
            agent.isStopped = false;
            agent.SetDestination(p);
        }

        void Halt()
        {
            if (agent.enabled && agent.isOnNavMesh && agent.hasPath) { agent.isStopped = true; agent.ResetPath(); }
        }

        void Face(Vector3 dir)
        {
            if (dir.sqrMagnitude < 0.0001f) return;
            transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(dir), 540f * Time.deltaTime);
        }

        // ---------- events ----------

        void OnDamaged(DamageResult r, DamageInfo info)
        {
            if (state == State.Idle || state == State.Return) Aggro(true);
        }

        void OnInterrupted()
        {
            if (state == State.WindUp) EndAttack(0.3f);
        }

        void OnDied()
        {
            state = State.Dead;
            if (telegraph != null) telegraph.enabled = false;
            if (tokens != null) tokens.Release(this);
            agent.enabled = false;
            foreach (var c in GetComponentsInChildren<Collider>()) c.gameObject.layer = Layers.Corpse;
            gameObject.layer = Layers.Corpse;
            Damageable.SetTint(new Color(0.35f, 0.35f, 0.35f));
            transform.localScale = new Vector3(transform.localScale.x * 1.15f, transform.localScale.y * 0.35f, transform.localScale.z * 1.15f);
            EventBus.Publish(new EnemyKilledEvent
            {
                enemyId = definition.id, displayName = definition.displayName, position = transform.position,
                xp = definition.xp, masteryKills = definition.masteryKills
            });
            if (!TryGetComponent(out Interaction.Corpse corpse)) corpse = gameObject.AddComponent<Interaction.Corpse>();
            corpse.Fill(definition.lootTable, definition.displayName);
        }
    }
}
