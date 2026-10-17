using System.Collections.Generic;
using Ashvale.Combat;
using Ashvale.Core;
using Ashvale.Dungeon;
using Ashvale.Player;
using UnityEngine;
using UnityEngine.AI;

namespace Ashvale.AI
{
    /// <summary>The queen woke up / changed phase / died (boss bar, music later).</summary>
    public struct BossEvent { public SpiderQueen boss; public string what; }

    /// <summary>
    /// The Giant Spider Queen. Sleeps in her arena until the hero crosses the throat; then fights in
    /// three phases (see <see cref="BossPhaseLogic"/>): bites (poison), spits poison from range, bursts
    /// webs that slow everything around her, and calls spiderlings from the arena nooks. Weak to fire.
    /// Telegraphs every attack; the wind-up is interruptible by stun. Dies into a corpse with boss loot.
    /// </summary>
    [RequireComponent(typeof(NavMeshAgent), typeof(Damageable), typeof(StatusEffects))]
    public class SpiderQueen : MonoBehaviour
    {
        enum State { Asleep, Idle, Chase, WindUp, Recover, Dead }

        [SerializeField] EnemyDefinition definition;
        [SerializeField] EnemyDefinition spiderling;
        [SerializeField] EnemyAI enemyPrefab;
        [SerializeField] Renderer telegraph;
        [SerializeField, Range(1, 8)] int maxSpiderlings = 5;

        public static SpiderQueen Current { get; private set; }
        public Damageable Damageable { get; private set; }
        public EnemyDefinition Definition => definition;
        public BossPhaseLogic Logic { get; } = new BossPhaseLogic();
        public bool IsAwake => state != State.Asleep && state != State.Dead;
        public bool IsDead => state == State.Dead;
        public int Phase => Logic.Phase;

        State state = State.Asleep;
        NavMeshAgent agent;
        StatusEffects status;
        Hero hero;
        Transform spawnParent, staging;
        BossAction pending;
        float stateEnd, nextThink;
        readonly List<EnemyAI> spiderlings = new List<EnemyAI>();
        Vector3[] nooks = new Vector3[0];
        float biteReach;

        void Awake()
        {
            agent = GetComponent<NavMeshAgent>();
            Damageable = GetComponent<Damageable>();
            status = GetComponent<StatusEffects>();
            if (telegraph != null) telegraph.enabled = false;
        }

        public void Configure(EnemyDefinition def, EnemyDefinition ling, EnemyAI prefab, Vector3[] spawnNooks, Transform parent, Transform inactiveStaging)
        {
            definition = def; spiderling = ling; enemyPrefab = prefab; nooks = spawnNooks; spawnParent = parent; staging = inactiveStaging;
            if (agent == null) agent = GetComponent<NavMeshAgent>();
            if (Damageable == null) Damageable = GetComponent<Damageable>();
            if (status == null) status = GetComponent<StatusEffects>();
            Damageable.Configure(def.maxHealth, 0f, def.armor, def.resistances, def.tags | CreatureTag.Boss);
            agent.speed = def.moveSpeed;
            biteReach = def.attackRange + 1.4f;
        }

        void OnEnable()
        {
            Current = this;
            Damageable.Died += OnDied;
            Damageable.Damaged += OnDamaged;
            status.Interrupted += OnInterrupted;
            Logic.PhaseChanged += OnPhase;
        }

        void OnDisable()
        {
            if (Current == this) Current = null;
            Damageable.Died -= OnDied;
            Damageable.Damaged -= OnDamaged;
            status.Interrupted -= OnInterrupted;
            Logic.PhaseChanged -= OnPhase;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => Current = null;

        /// <summary>The hero entered the arena: wake up.</summary>
        public void Wake()
        {
            if (state != State.Asleep) return;
            state = State.Idle;
            nextThink = Time.time + 1.2f;   // a moment of her rising before the first move
            UIMessageEvent.Warn("The Giant Spider Queen stirs...");
            EventBus.Publish(new BossEvent { boss = this, what = "wake" });
        }

        void Update()
        {
            if (state == State.Asleep || state == State.Dead || definition == null) return;
            if (hero == null) hero = Hero.Current;
            bool heroAlive = hero != null && hero.IsAlive;
            if (!heroAlive) { Halt(); return; }

            Logic.UpdatePhase(Damageable.Health.Ratio);
            if (status.IsStunned) { Halt(); if (state == State.WindUp) EndAttack(0.4f); return; }
            agent.speed = definition.moveSpeed * Logic.SpeedMultiplier * status.SpeedMultiplier;

            Vector3 toHero = hero.transform.position - transform.position; toHero.y = 0f;
            float dist = toHero.magnitude - Damageable.Radius - hero.Damageable.Radius;
            spiderlings.RemoveAll(s => s == null || s.IsDead);

            switch (state)
            {
                case State.Idle:
                case State.Chase:
                    if (Time.time < nextThink) { Face(toHero); break; }
                    nextThink = Time.time + 0.25f;
                    var action = Logic.Decide(Time.time, dist, biteReach, spiderlings.Count, maxSpiderlings);
                    if (action != BossAction.None) { Begin(action); break; }
                    if (dist > biteReach * 0.8f) { state = State.Chase; MoveTo(hero.transform.position); }
                    else { Halt(); Face(toHero); }
                    break;

                case State.WindUp:
                    Face(toHero);
                    if (Time.time >= stateEnd) { Execute(pending, dist); EndAttack(Recovery(pending)); }
                    break;

                case State.Recover:
                    if (Time.time >= stateEnd) state = State.Chase;
                    break;
            }
        }

        // ---------------- actions ----------------

        float WindUp(BossAction a)
        {
            float f = Logic.Phase == 3 ? 0.75f : 1f;
            switch (a)
            {
                case BossAction.Bite: return 0.7f * f;
                case BossAction.Spit: return 0.9f * f;
                case BossAction.WebBurst: return 1.3f * f;
                case BossAction.Summon: return 1.6f * f;
                default: return 0.5f;
            }
        }

        static float Recovery(BossAction a) => a == BossAction.Summon ? 0.8f : a == BossAction.WebBurst ? 0.9f : 0.45f;

        void Begin(BossAction a)
        {
            pending = a;
            Halt();
            state = State.WindUp;
            stateEnd = Time.time + WindUp(a);
            if (telegraph != null)
            {
                telegraph.enabled = true;
                float d = a == BossAction.WebBurst ? WebRadius * 2f : a == BossAction.Summon ? 3f : (biteReach + 0.5f) * 2f;
                telegraph.transform.localScale = new Vector3(d / transform.localScale.x, 0.01f, d / transform.localScale.z);
            }
        }

        const float WebRadius = 6f;

        void Execute(BossAction a, float dist)
        {
            Logic.Mark(a, Time.time);
            var heroPos = hero.transform.position;
            switch (a)
            {
                case BossAction.Bite:
                    if (dist <= biteReach + 1.2f)
                    {
                        var info = DamageInfo.Simple(definition.attackDamage * Logic.BiteDamageMultiplier, DamageType.Physical, gameObject);
                        info.knockback = definition.knockback;
                        info.poisonPerSecond = definition.poisonPerSecond;
                        info.poisonSeconds = definition.poisonSeconds;
                        hero.Damageable.ApplyDamage(info);
                    }
                    break;
                case BossAction.Spit:
                {
                    Vector3 dir = heroPos - transform.position; dir.y = 0f;
                    var info = DamageInfo.Simple(definition.attackDamage * 0.7f, DamageType.Necrotic, gameObject);
                    info.poisonPerSecond = definition.poisonPerSecond * 1.5f;
                    info.poisonSeconds = definition.poisonSeconds;
                    CombatFx.LaunchProjectile(new ProjectileSpec
                    {
                        origin = transform.position + Vector3.up * 1.6f + dir.normalized * 1.2f,
                        direction = dir, speed = definition.projectileSpeed, maxDistance = 30f, radius = 0.35f,
                        targetMask = 1 << Layers.Player, damage = info, color = definition.projectileColor, visualScale = 0.45f
                    });
                    break;
                }
                case BossAction.WebBurst:
                {
                    CombatFx.Burst(transform.position + Vector3.up * 0.5f, WebRadius, new Color(0.9f, 0.9f, 0.85f), 0.6f);
                    if (Interaction.PlayerInteraction.Distance(heroPos, transform.position) <= WebRadius + hero.Damageable.Radius)
                    {
                        var info = DamageInfo.Simple(definition.attackDamage * 0.4f, DamageType.Physical, gameObject);
                        info.slowFactor = 0.45f; info.slowSeconds = 4f;
                        hero.Damageable.ApplyDamage(info);
                        UIMessageEvent.Warn("You're tangled in web: slowed!");
                    }
                    break;
                }
                case BossAction.Summon:
                    int n = Logic.SpiderlingsPerSummon;
                    for (int i = 0; i < n && spiderlings.Count < maxSpiderlings && nooks.Length > 0; i++)
                    {
                        var p = nooks[(i + Random.Range(0, nooks.Length)) % nooks.Length];
                        var e = EnemyFactory.Spawn(enemyPrefab, spiderling, p, Random.Range(0f, 360f), spawnParent, staging);
                        e.name = "Spiderling";
                        spiderlings.Add(e);
                        CombatFx.Burst(p + Vector3.up * 0.4f, 1.2f, new Color(0.5f, 0.9f, 0.4f), 0.5f);
                    }
                    UIMessageEvent.Warn("Spiderlings pour from the walls!");
                    break;
            }
        }

        void EndAttack(float recovery)
        {
            if (telegraph != null) telegraph.enabled = false;
            state = State.Recover;
            stateEnd = Time.time + recovery;
        }

        void MoveTo(Vector3 p)
        {
            if (!agent.enabled || !agent.isOnNavMesh || status.IsRooted) return;
            agent.isStopped = false;
            agent.SetDestination(p);
        }

        void Halt() { if (agent.enabled && agent.isOnNavMesh && agent.hasPath) { agent.isStopped = true; agent.ResetPath(); } }

        void Face(Vector3 dir)
        {
            if (dir.sqrMagnitude < 0.0001f) return;
            transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(dir), 240f * Time.deltaTime);
        }

        // ---------------- events ----------------

        void OnDamaged(DamageResult r, DamageInfo info) { if (state == State.Asleep) Wake(); }
        void OnInterrupted() { if (state == State.WindUp) EndAttack(0.4f); }

        void OnPhase(int p)
        {
            UIMessageEvent.Warn(p == 3 ? "The Queen shrieks: she is enraged!" : "The Queen's wounds weep. She spins faster.");
            EventBus.Publish(new BossEvent { boss = this, what = "phase" });
            CombatFx.Burst(transform.position + Vector3.up, 3f, p == 3 ? new Color(1f, 0.3f, 0.2f) : new Color(0.7f, 0.9f, 0.5f), 0.8f);
        }

        void OnDied()
        {
            state = State.Dead;
            if (telegraph != null) telegraph.enabled = false;
            agent.enabled = false;
            foreach (var c in GetComponentsInChildren<Collider>()) c.gameObject.layer = Layers.Corpse;
            gameObject.layer = Layers.Corpse;
            Damageable.SetTint(new Color(0.3f, 0.3f, 0.3f));
            if (GetComponentInChildren<CreatureVisual>() == null) transform.localScale = new Vector3(transform.localScale.x * 1.1f, transform.localScale.y * 0.4f, transform.localScale.z * 1.1f);
            foreach (var s in spiderlings) if (s != null && !s.IsDead) s.Damageable.Kill();
            EventBus.Publish(new EnemyKilledEvent { enemyId = definition.id, displayName = definition.displayName, position = transform.position, xp = definition.xp, masteryKills = 1 });
            EventBus.Publish(new BossEvent { boss = this, what = "dead" });
            if (!TryGetComponent(out Interaction.Corpse corpse)) corpse = gameObject.AddComponent<Interaction.Corpse>();
            corpse.Fill(definition.lootTable, definition.displayName);
            UIMessageEvent.Show("The Giant Spider Queen is dead. The Hollow falls silent.", new Color(0.95f, 0.85f, 0.55f));
        }
    }
}
