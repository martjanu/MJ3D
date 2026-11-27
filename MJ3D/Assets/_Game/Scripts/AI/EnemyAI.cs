using System.Collections.Generic;
using Ashvale.Combat;
using Ashvale.Core;
using Ashvale.Items;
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
        enum State { Idle, Chase, WindUp, Recover, Return, Flee, Dead }

        [SerializeField] EnemyDefinition definition;
        [Tooltip("Optional: shown during the wind-up as a warning.")]
        [SerializeField] Renderer telegraph;

        /// <summary>All living or dead enemies in the scene (for pack alerts and health bars).</summary>
        public static readonly List<EnemyAI> All = new List<EnemyAI>();
        /// <summary>Called when a body's loot has been rolled (a dungeon can add something of its own: the hold's chart leaves).</summary>
        public static System.Action<EnemyAI, Interaction.Corpse> LootRolled;

        public EnemyDefinition Definition => definition;
        public Damageable Damageable { get; private set; }
        public bool IsDead => state == State.Dead;
        /// <summary>Doesn't go for the hero on sight, only when hurt (Chapter VI: a prisoner who leaves you be).</summary>
        public bool Passive { get; set; }
        /// <summary>A share of its speed that something else sets (Chapter VII: a hunter who has run himself out of
        /// breath stands, then jogs: <see cref="Wildwood.HunterSenses"/>). 1 = its own speed.</summary>
        public float SpeedShare { get; set; } = 1f;
        /// <summary>It never turns back for being far from where it started (Chapter VII's hunters: their one aim is to
        /// catch him; they stopped after 60 m and walked home: the user, 2026-11-14).</summary>
        public bool NoLeash { get; set; }
        /// <summary>Never fights at all, not even when hit (Chapter VI: Old Corvin Ash).</summary>
        public bool Peaceful { get; set; }
        public bool IsAggro => state == State.Chase || state == State.WindUp || state == State.Recover;
        /// <summary>True briefly before the hit lands (for UI/telegraphs).</summary>
        public bool IsWindingUp => state == State.WindUp;
        /// <summary>Raised when an attack wind-up starts (animation hook).</summary>
        public event System.Action WindUpStarted;
        /// <summary>Raised when the wound-up attack is let go (animation hook: the lunge).</summary>
        public event System.Action Struck;
        /// <summary>Scavengers: the item snatched from the hero (returned through the corpse).</summary>
        public ItemInstance Stolen { get; private set; }
        /// <summary>True while a living captain's aura covers this enemy.</summary>
        public bool IsRallied => Time.time < ralliedUntil;

        /// <summary>Multiplies all enemy melee/ranged damage (the dungeon raises it at night).</summary>
        public static float GlobalDamageMultiplier = 1f;
        /// <summary>This one's own share of its kind's damage (Chapter VII: the hunt hits harder as the stars rise).</summary>
        public float DamageShare { get; set; } = 1f;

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
        float ralliedUntil, rallyDamage, rallySpeed, fleeEnd;
        bool rallyAnnounced;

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
            // killed while this AI was switched off (a fishman climbing out of the sea): die now, or it stands about at 0 HP
            if (state != State.Dead && Damageable.Health != null && !Damageable.IsAlive) OnDied();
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
        static void ResetStatics() { All.Clear(); GlobalDamageMultiplier = 1f; LootRolled = null; }

        /// <summary>Danger rule radius: stairs, portals and sleep are refused while an awake enemy is this close.</summary>
        public const float DangerRadius = 12f;
        /// <summary>How far above or below an enemy can still hit (or be hit by) someone: about one storey.</summary>
        public const float VerticalReach = 2.2f;

        /// <summary>
        /// Is an awake enemy near <paramref name="position"/>? Awake = chasing/attacking/fleeing, or idle but
        /// able to see the hero right now (in aggro range with line of sight). The awake Spider Queen counts too.
        /// </summary>
        public static bool AwakeEnemyNear(Vector3 position, float radius = DangerRadius)
        {
            float r2 = radius * radius;
            for (int i = 0; i < All.Count; i++)
            {
                var e = All[i];
                if (e == null || e.state == State.Dead || !e.Damageable.IsAlive) continue;
                Vector3 d = e.transform.position - position; d.y = 0f;
                if (d.sqrMagnitude > r2) continue;
                if (e.state != State.Idle && e.state != State.Return) return true;
                if (e.definition != null && d.magnitude <= e.definition.aggroRange &&
                    CombatQuery.HasLineOfSight(e.transform.position, position, Layers.WallMask)) return true;
            }
            var q = SpiderQueen.Current;
            if (q != null && q.IsAwake)
            {
                Vector3 d = q.transform.position - position; d.y = 0f;
                if (d.sqrMagnitude <= r2 * 2.25f) return true;
            }
            return false;
        }

        /// <summary>Checks the danger rule and shows the standard warning. True = safe to go.</summary>
        public static bool CheckSafeToLeave(Vector3 position)
        {
            if (!AwakeEnemyNear(position)) return true;
            UIMessageEvent.Warn("Enemies are too close!");
            return false;
        }

        /// <summary>A special skill (<see cref="EnemySkillSet"/>) is running: the normal brain waits.</summary>
        public bool SkillBusy { get; set; }
        /// <summary>Something else decided this one has spotted the hero (e.g. a fishman's sight check): start the chase.</summary>
        public void Notice(bool alertPack) { if (state == State.Idle || state == State.Return) Aggro(alertPack); }

        /// <summary>
        /// Someone other than the hero to go after (an NPC being escorted). While it is set and alive the chase and the
        /// blows go to it; when the hero hits this enemy it turns back on the hero.
        /// </summary>
        public Damageable AltTarget { get; set; }

        /// <summary>The next basic attack may come at once (after a stun skill lands).</summary>
        public void ReadyAttack() { nextAttack = Time.time; if (state == State.Recover) stateEnd = Time.time; }
        public NavMeshAgent Agent => agent;
        /// <summary>Drawn at all (not hidden on another floor of a house or the lighthouse).</summary>
        /// Any of its body's renderers counts: a creature model stands in for the graybox body, whose own renderer is
        /// switched off (the Giant Rat read as hidden, so it got no health bar: 2026-11-25). The wind-up ring, effects
        /// and name plates (which stay on when a house hides its other floors) don't count.
        public bool Visible
        {
            get
            {
                if (bodyRenderers == null || (bodyRenderers.Count > 0 && bodyRenderers[0] == null)) CacheBodyRenderers();
                if (bodyRenderers.Count == 0) return true;
                for (int i = 0; i < bodyRenderers.Count; i++)
                {
                    var r = bodyRenderers[i];
                    if (r != null && r.enabled && r.gameObject.activeInHierarchy) return true;
                }
                return false;
            }
        }
        List<Renderer> bodyRenderers;

        void CacheBodyRenderers()
        {
            bodyRenderers = new List<Renderer>();
            foreach (var r in GetComponentsInChildren<Renderer>(true))
            {
                if (r == telegraph || r is ParticleSystemRenderer || r is LineRenderer || r is TrailRenderer) continue;
                if (r.GetComponent<World.Billboard>() != null) continue;
                bodyRenderers.Add(r);
            }
        }
        public StatusEffects Status => status;

        /// <summary>In the Pit nobody goes for the hero while a scene plays, nor for 3 s after (backlog 60, 2026-11-08).</summary>
        static bool HeldOffByScene => Pit.PitManager.Current != null && Cinematics.Cutscene.JustPlayed(3f);

        void Update()
        {
            if (state == State.Dead || definition == null) return;
            if (SkillBusy) return;
            if (hero == null) { hero = Hero.Current; if (hero != null) tokens = hero.GetComponent<AttackTokens>(); }

            if (status.IsStunned || HeldOffByScene)
            {
                Halt();
                if (state == State.WindUp) EndAttack(0.3f);
                return;
            }
            float speedMul = status.SpeedMultiplier * (IsRallied ? 1f + rallySpeed : 1f) * (state == State.Flee ? definition.fleeSpeedMultiplier : 1f);
            agent.speed = definition.moveSpeed * speedMul * (state == State.Idle ? IdleSpeedShare : state == State.Flee ? 1f : ChaseSpeedShare) * SpeedShare;
            // its own clock: nextThink stands still while winding up or recovering, which made this run every frame
            if (definition.role == EnemyRole.Captain && Time.time >= nextRally) { nextRally = Time.time + ThinkInterval; Rally(); }

            if (AltTarget != null && !AltTarget.IsAlive) AltTarget = null;
            bool alt = AltTarget != null;
            bool heroAlive = alt || (hero != null && hero.IsAlive);
            Vector3 heroPos = alt ? AltTarget.transform.position : heroAlive ? hero.transform.position : Vector3.zero;
            Vector3 toHero = heroPos - transform.position; toHero.y = 0f;
            float dist = toHero.magnitude;

            switch (state)
            {
                case State.Idle:
                    if (Time.time >= nextThink)
                    {
                        nextThink = Time.time + ThinkInterval;
                        if (!Passive && heroAlive && dist <= definition.aggroRange && Mathf.Abs(heroPos.y - transform.position.y) < 2.6f &&
                            CombatQuery.HasLineOfSight(transform.position, heroPos, Layers.WallMask))
                        {
                            if (Stolen != null) StartFlee(heroPos); else Aggro(true);
                        }
                    }
                    break;

                case State.Chase:
                    if (!heroAlive || (!definition.relentless && !NoLeash && (transform.position - home).magnitude > definition.leashRange)) { GoHome(); break; }
                    if (ChasePoint.HasValue && !alt)
                    {
                        // lost sight of him (Chapter VII): go where he was last seen, no blows at what it can't see
                        if (Time.time >= nextThink) { nextThink = Time.time + ThinkInterval; MoveTo(ChasePoint.Value); }
                        break;
                    }
                    float reach = definition.attackRange + Damageable.Radius + 0.4f;
                    // a floor (or a lighthouse's height) in between: no blows through it, keep coming the long way round
                    bool level = Mathf.Abs(heroPos.y - transform.position.y) < VerticalReach;
                    bool canSee = level && (!definition.isRanged || CombatQuery.HasLineOfSight(transform.position, heroPos, Layers.WallMask));
                    if (dist <= reach && canSee && Time.time >= nextAttack)
                    {
                        if (alt || tokens == null || tokens.TryAcquire(this, definition.isRanged)) { StartWindUp(); break; }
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
                        if (state == State.WindUp) EndAttack(definition.recovery);
                        else if (telegraph != null) telegraph.enabled = false;   // the strike changed state (scavenger fled)
                    }
                    break;

                case State.Recover:
                    if (Time.time >= stateEnd)
                    {
                        if (tokens != null) tokens.Release(this);   // the slot is held through recovery
                        state = heroAlive ? State.Chase : State.Return;
                    }
                    break;

                case State.Flee:
                    if (Time.time >= stateEnd || (!agent.pathPending && agent.remainingDistance <= 0.6f && Time.time >= nextThink))
                    {
                        if (Time.time >= stateEnd || dist > definition.aggroRange * 1.5f) { state = State.Idle; home = transform.position; break; }
                        nextThink = Time.time + ThinkInterval * 2f;
                        MoveTo(FleePoint(heroPos));
                    }
                    break;

                case State.Return:
                    if (!Passive && heroAlive && dist <= definition.aggroRange * 0.6f) { Aggro(true); break; }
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
            WindUpStarted?.Invoke();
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
            Struck?.Invoke();
            float dmg = definition.attackDamage * GlobalDamageMultiplier * DamageShare * (IsRallied ? 1f + rallyDamage : 1f);
            var info = DamageInfo.Simple(dmg, definition.attackType, gameObject);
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
            else if (dist <= definition.attackRange + Damageable.Radius + 1f && Mathf.Abs(heroPos.y - transform.position.y) < VerticalReach)
            {
                if (AltTarget != null) { AltTarget.ApplyDamage(info); return; }
                hero.Damageable.ApplyDamage(info);
                if (definition.role == EnemyRole.Scavenger && Stolen == null && Random.value < 0.5f && TrySteal()) StartFlee(heroPos);
            }
        }

        // ---------- roles ----------

        /// <summary>Goblin Scavenger: snatch one random non-quest stack from the bag and run.</summary>
        bool TrySteal()
        {
            var inv = hero.GetComponent<HeroInventory>();
            if (inv == null) return false;
            var bag = inv.Bag;
            var candidates = new List<int>();
            for (int i = 0; i < bag.Capacity; i++)
            {
                var it = bag[i];
                if (it == null || it.Definition.category == ItemCategory.Quest) continue;
                candidates.Add(i);
            }
            if (candidates.Count == 0) return false;
            int slot = candidates[Random.Range(0, candidates.Count)];
            Stolen = bag.TakeAt(slot);
            inv.NotifyChanged();
            UIMessageEvent.Show(definition.displayName + " snatched your " + Stolen.Name + "!", new Color(1f, 0.6f, 0.4f));
            return true;
        }

        void StartFlee(Vector3 heroPos)
        {
            if (tokens != null) tokens.Release(this);
            state = State.Flee;
            stateEnd = Time.time + definition.fleeSeconds;
            nextThink = 0f;
            MoveTo(FleePoint(heroPos));
        }

        Vector3 FleePoint(Vector3 heroPos)
        {
            Vector3 away = transform.position - heroPos; away.y = 0f;
            if (away.sqrMagnitude < 0.01f) away = Random.insideUnitSphere; away.y = 0f;
            away.Normalize();
            for (int attempt = 0; attempt < 6; attempt++)
            {
                var dir = Quaternion.Euler(0f, Random.Range(-50f, 50f) * attempt / 3f, 0f) * away;
                var target = transform.position + dir * Random.Range(8f, 14f);
                if (NavMesh.SamplePosition(target, out var hit, 4f, NavMesh.AllAreas)) return hit.position;
            }
            return home;
        }

        /// <summary>Skeleton Captain: nearby allies hit harder and move faster while it lives.</summary>
        float nextRally;

        void Rally()
        {
            float r2 = definition.auraRadius * definition.auraRadius;
            for (int i = 0; i < All.Count; i++)
            {
                var o = All[i];
                if (o == this || o.state == State.Dead) continue;
                if ((o.transform.position - transform.position).sqrMagnitude > r2) continue;
                o.ralliedUntil = Time.time + ThinkInterval * 2f;
                o.rallyDamage = definition.auraDamageBonus;
                o.rallySpeed = definition.auraSpeedBonus;
            }
            if (!rallyAnnounced && IsAggro)
            {
                rallyAnnounced = true;
                UIMessageEvent.Show(definition.displayName + " rallies its warband!", new Color(0.9f, 0.8f, 0.6f));
            }
        }

        /// <summary>Where it walks back to after a chase (Chapter VII: a patrol's home moves along its route).</summary>
        public void SetHome(Vector3 p) => home = p;
        /// <summary>Its pace while not in a fight (a patrol walks; 1 = its full speed).</summary>
        public float IdleSpeedShare { get; set; } = 1f;
        /// <summary>Its pace in a fight or a chase (the Wildwood's hunters run you down; 1 = its full speed).</summary>
        public float ChaseSpeedShare { get; set; } = 1f;
        /// <summary>Not fighting, not fleeing, not on its way back: free for something else to walk it about.</summary>
        public bool IsIdle => state == State.Idle;

        /// <summary>Chasing a place, not the hero (Chapter VII: where he was last seen, while he's out of sight); null = the hero.</summary>
        public Vector3? ChasePoint { get; set; }
        /// <summary>Lost the hero (Chapter VII: out of sight long enough, hidden): stop the chase and walk back.</summary>
        public void GiveUp() { ChasePoint = null; if (IsAggro) { if (telegraph != null) telegraph.enabled = false; GoHome(); } }

        /// <summary>Off home now, whatever it was doing (an animal at Emberfall's palisade turns back: <c>MountainSpawner</c>).</summary>
        public void GoBackHome() { if (IsDead || state == State.Return) return; ChasePoint = null; if (telegraph != null) telegraph.enabled = false; GoHome(); }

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

        /// <summary>Summoned spawns (the Queen's spiderlings) drop nothing; their bodies sink away.</summary>
        public bool NoLoot { get; set; }
        /// <summary>No XP for this one either (Chapter IX's endless crowd in the flight: fighting it gains nothing).</summary>
        public bool NoReward { get; set; }

        System.Collections.IEnumerator FadeAway()
        {
            foreach (var c in GetComponentsInChildren<Collider>()) c.enabled = false;
            yield return new WaitForSeconds(2.5f);
            Vector3 start = transform.position;
            for (float t = 0f; t < 1.2f; t += Time.deltaTime)
            {
                transform.position = start + Vector3.down * (t * 0.8f);
                yield return null;
            }
            Destroy(gameObject);
        }

                // ---------- events ----------

        void OnDamaged(DamageResult r, DamageInfo info)
        {
            if (AltTarget != null && hero != null && info.source == hero.gameObject) AltTarget = null;   // the hero hit it: now it's the hero
            if (Stolen != null && state != State.Flee && state != State.Dead) { StartFlee(hero != null ? hero.transform.position : transform.position); return; }
            if (Peaceful) return;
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
            if (GetComponent<Player.CharacterAnimator>() == null && GetComponentInChildren<CreatureVisual>() == null)
                transform.localScale = new Vector3(transform.localScale.x * 1.15f, transform.localScale.y * 0.35f, transform.localScale.z * 1.15f);
            EventBus.Publish(new EnemyKilledEvent
            {
                enemyId = definition.id, displayName = definition.displayName, position = transform.position,
                xp = NoReward ? 0 : definition.xp, masteryKills = NoReward ? 0 : definition.masteryKills
            });
            if (NoLoot && Stolen == null) { StartCoroutine(FadeAway()); return; }   // summoned spawn: nothing to loot, the body melts away
            if (!TryGetComponent(out Interaction.Corpse corpse)) corpse = gameObject.AddComponent<Interaction.Corpse>();
            corpse.Fill(NoLoot ? null : definition.lootTable, definition.displayName);
            if (!NoLoot)   // a quest still needs what this creature carries: it always drops
                foreach (var it in Quests.QuestNeeds.GuaranteedDrops(Quests.QuestNeeds.CurrentLog, definition.lootTable, corpse.Items)) corpse.AddItem(it);
            if (!NoLoot && LootRolled != null) LootRolled(this, corpse);
            if (Stolen != null) { corpse.AddItem(Stolen); Stolen = null; }
        }
    }
}
