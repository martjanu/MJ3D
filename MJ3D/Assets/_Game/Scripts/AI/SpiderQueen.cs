using System.Collections;
using System.Collections.Generic;
using Ashvale.Combat;
using Ashvale.Core;
using Ashvale.Dungeon;
using Ashvale.Player;
using Ashvale.UI;
using Ashvale.VFX;
using UnityEngine;
using UnityEngine.AI;

namespace Ashvale.AI
{
    /// <summary>The queen woke up / changed phase / died (boss bar, music).</summary>
    public struct BossEvent { public SpiderQueen boss; public string what; }

    /// <summary>
    /// The Giant Spider Queen, fought in three phases (rules in <see cref="BossPhaseLogic"/>):
    /// HUNTER — bites, poison spit and lunges along a red telegraph line;
    /// NEST — she climbs into the dark above and can't be hurt: drops onto marked circles, spiderling waves,
    ///   sticky web patches; destroying her two egg sacs brings her crashing down, stunned;
    /// COCOON — enraged: poison pools and web bolts that cocoon the hero.
    /// At 10 % she can't be hurt any more and unleashes a web blast in slow motion: only the Blue Flame Rune
    /// (prompt shown only if the hero carries it) saves the hero — blue fire burns every web and spider and
    /// the Queen dies in the ending cutscene. Without it the blast is death. Summoned spiderlings drop no loot.
    /// </summary>
    [RequireComponent(typeof(NavMeshAgent), typeof(Damageable), typeof(StatusEffects))]
    public class SpiderQueen : MonoBehaviour
    {
        enum State { Asleep, Idle, Chase, WindUp, Recover, Nest, Finale, Dead }

        public const string RuneItemId = "item_blue_flame_rune";

        [SerializeField] EnemyDefinition definition;
        [SerializeField] EnemyDefinition spiderling;
        [SerializeField] EnemyAI enemyPrefab;
        [SerializeField] Renderer telegraph;
        [SerializeField, Range(1, 10)] int maxSpiderlings = 6;

        public static SpiderQueen Current { get; private set; }
        public Damageable Damageable { get; private set; }
        public EnemyDefinition Definition => definition;
        public BossPhaseLogic Logic { get; } = new BossPhaseLogic();
        public bool IsAwake => state != State.Asleep && state != State.Dead;
        public bool IsDead => state == State.Dead;
        public int Phase => Logic.Phase;
        public string PhaseLabel => state == State.Finale ? "THE LAST WEB" : BossPhaseLogic.PhaseName(Logic.Phase).ToUpperInvariant() + (inNest ? " · on the ceiling" : "");
        /// <summary>Raised once the rune has won the fight (the death cutscene takes over).</summary>
        public static event System.Action<SpiderQueen> RuneVictory;

        State state = State.Asleep;
        NavMeshAgent agent;
        StatusEffects status;
        Hero hero;
        Transform spawnParent, staging;
        BossAction pending;
        float stateEnd, nextThink;
        readonly List<EnemyAI> spiderlings = new List<EnemyAI>();
        Vector3[] nooks = new Vector3[0];
        Vector3[] eggCells = new Vector3[0];
        Vector3 arenaCenter;
        float arenaRadius = 18f;
        float biteReach;
        bool inNest, nestDone, finaleStarted;
        float slowFixedDelta;   // the physics step before the finale's slow motion (0 = not slowed)
        readonly List<Damageable> eggSacs = new List<Damageable>();
        readonly List<GameObject> patches = new List<GameObject>();
        LineRenderer thread;
        Vector3 lungeDir, actionTarget;
        GameObject activeTelegraph;
        const float NestHeight = 4.2f;

        void Awake()
        {
            agent = GetComponent<NavMeshAgent>();
            Damageable = GetComponent<Damageable>();
            status = GetComponent<StatusEffects>();
            if (telegraph != null) telegraph.enabled = false;
        }

        /// <summary>The red lunge line, taken over from the enemy prefab the Queen is built on.</summary>
        public void SetTelegraph(Renderer line) => telegraph = line;

        public void Configure(EnemyDefinition def, EnemyDefinition ling, EnemyAI prefab, Vector3[] spawnNooks, Transform parent, Transform inactiveStaging)
        {
            definition = def; spiderling = ling; enemyPrefab = prefab; nooks = spawnNooks; spawnParent = parent; staging = inactiveStaging;
            if (agent == null) agent = GetComponent<NavMeshAgent>();
            if (Damageable == null) Damageable = GetComponent<Damageable>();
            if (status == null) status = GetComponent<StatusEffects>();
            Damageable.Configure(def.maxHealth, 0f, def.armor, def.resistances, def.tags | CreatureTag.Boss);
            Damageable.HealthFloor = def.maxHealth * BossPhaseLogic.FinaleRatio;   // damage alone never kills her
            agent.speed = def.moveSpeed;
            biteReach = def.attackRange + 1.4f;
        }

        /// <summary>Arena geometry for drops, egg sacs and the finale.</summary>
        public void ConfigureArena(Vector3 center, float radius, Vector3[] eggSacPositions)
        {
            arenaCenter = center; arenaRadius = radius; eggCells = eggSacPositions;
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
            if (finaleStarted && Time.timeScale < 1f) Time.timeScale = 1f;
            if (slowFixedDelta > 0f) { Time.fixedDeltaTime = slowFixedDelta; slowFixedDelta = 0f; }   // left mid slow-motion (quit, unload)
            ScreenPrompt.Hide();
        }

        void OnDestroy()
        {
            foreach (var p in patches) if (p != null) Destroy(p);
            if (activeTelegraph != null) Destroy(activeTelegraph);
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { Current = null; RuneVictory = null; }

        /// <summary>The hero entered the arena: wake up.</summary>
        public void Wake()
        {
            if (state != State.Asleep) return;
            state = State.Idle;
            nextThink = Time.time + 1.2f;
            UIMessageEvent.Warn("The Giant Spider Queen stirs...");
            Audio.AudioDirector.Play(Audio.SfxKind.BossRoar, 1f, 0.9f);
            EventBus.Publish(new BossEvent { boss = this, what = "wake" });
        }

        void Update()
        {
            if (state == State.Asleep || state == State.Dead || state == State.Finale || definition == null) return;
            if (hero == null) hero = Hero.Current;
            bool heroAlive = hero != null && hero.IsAlive;
            if (!heroAlive) { Halt(); return; }

            spiderlings.RemoveAll(s => s == null || s.IsDead);
            float ratio = Damageable.Health.Ratio;
            if (ratio <= BossPhaseLogic.FinaleRatio + 0.0005f && !finaleStarted && !inNest) { StartCoroutine(Finale()); return; }
            if (!inNest) Logic.UpdatePhase(ratio);
            if (inNest) { NestUpdate(); return; }

            if (status.IsStunned) { Halt(); if (state == State.WindUp) EndAttack(0.4f); return; }
            if (agent.enabled) agent.speed = definition.moveSpeed * Logic.SpeedMultiplier * status.SpeedMultiplier;

            Vector3 toHero = hero.transform.position - transform.position; toHero.y = 0f;
            float dist = toHero.magnitude - Damageable.Radius - hero.Damageable.Radius;

            switch (state)
            {
                case State.Idle:
                case State.Chase:
                    if (Time.time < nextThink) { Face(toHero); break; }
                    nextThink = Time.time + 0.25f;
                    var action = Logic.Decide(Time.time, dist, biteReach, spiderlings.Count, maxSpiderlings);
                    if (action != BossAction.None) { Begin(action, toHero); break; }
                    if (dist > biteReach * 0.8f) { state = State.Chase; MoveTo(hero.transform.position); }
                    else { Halt(); Face(toHero); }
                    break;

                case State.WindUp:
                    if (pending != BossAction.Lunge) Face(toHero);
                    if (Time.time >= stateEnd) Execute(pending, dist);
                    break;

                case State.Recover:
                    if (Time.time >= stateEnd) state = State.Chase;
                    break;
            }
        }

        // ================================================================ ground actions

        float WindUp(BossAction a)
        {
            float f = Logic.Phase == 3 ? 0.8f : 1f;
            switch (a)
            {
                case BossAction.Bite: return 0.7f * f;
                case BossAction.Spit: return 0.9f * f;
                case BossAction.WebBurst: return 1.3f * f;
                case BossAction.Summon: return 1.6f * f;
                case BossAction.Lunge: return 1.0f * f;
                case BossAction.PoisonPool: return 1.1f * f;
                case BossAction.WebBolt: return 0.9f * f;
                default: return 0.5f;
            }
        }

        static float Recovery(BossAction a) => a == BossAction.Summon ? 0.8f : a == BossAction.WebBurst ? 0.9f : a == BossAction.Lunge ? 0.9f : 0.45f;

        void Begin(BossAction a, Vector3 toHero)
        {
            pending = a;
            Halt();
            state = State.WindUp;
            stateEnd = Time.time + WindUp(a);
            ClearTelegraph();
            float wind = WindUp(a);
            switch (a)
            {
                case BossAction.Lunge:
                    lungeDir = toHero.sqrMagnitude > 0.01f ? toHero.normalized : transform.forward;
                    float len = Mathf.Min(toHero.magnitude + 3f, BossPhaseLogic.LungeMaxDistance + 2f);
                    if (NavMesh.Raycast(transform.position, transform.position + lungeDir * len, out var hit, NavMesh.AllAreas)) len = Mathf.Max(2f, hit.distance - 0.5f);
                    actionTarget = transform.position + lungeDir * len;
                    activeTelegraph = BossTelegraphs.Strip(transform.position, lungeDir, len, 2.6f, wind, new Color(1f, 0.12f, 0.08f));
                    transform.rotation = Quaternion.LookRotation(lungeDir);
                    break;
                case BossAction.PoisonPool:
                    actionTarget = hero.transform.position;
                    activeTelegraph = BossTelegraphs.Circle(actionTarget, 2.4f, wind, new Color(0.4f, 1f, 0.2f));
                    break;
                default:
                    if (telegraph != null)
                    {
                        telegraph.enabled = true;
                        float d = a == BossAction.WebBurst ? WebRadius * 2f : a == BossAction.Summon ? 3f : (biteReach + 0.5f) * 2f;
                        telegraph.transform.localScale = new Vector3(d / transform.localScale.x, 0.01f, d / transform.localScale.z);
                    }
                    break;
            }
        }

        const float WebRadius = 6f;

        void Execute(BossAction a, float dist)
        {
            Logic.Mark(a, Time.time);
            ClearTelegraph();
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
                case BossAction.Spit: Spit(heroPos, false); break;
                case BossAction.WebBolt: Spit(heroPos, true); break;
                case BossAction.WebBurst:
                {
                    SpellVfx.Burst(transform.position + Vector3.up * 0.5f, WebRadius, new Color(0.9f, 0.9f, 0.85f));
                    if (Interaction.PlayerInteraction.Distance(heroPos, transform.position) <= WebRadius + hero.Damageable.Radius)
                    {
                        var info = DamageInfo.Simple(definition.attackDamage * 0.4f, DamageType.Physical, gameObject);
                        info.slowFactor = 0.45f; info.slowSeconds = 4f;
                        hero.Damageable.ApplyDamage(info);
                        UIMessageEvent.Warn("You're tangled in web: slowed!");
                    }
                    break;
                }
                case BossAction.Summon: Summon(Logic.SpiderlingsPerSummon); break;
                case BossAction.Lunge: StartCoroutine(LungeRoutine()); return;   // ends the attack itself
                case BossAction.PoisonPool: StartCoroutine(PoisonPool(actionTarget)); break;
            }
            EndAttack(Recovery(a));
        }

        void Spit(Vector3 heroPos, bool web)
        {
            Vector3 dir = heroPos - transform.position; dir.y = 0f;
            var info = DamageInfo.Simple(definition.attackDamage * (web ? 0.35f : 0.7f), web ? DamageType.Physical : DamageType.Necrotic, gameObject);
            if (!web) { info.poisonPerSecond = definition.poisonPerSecond * 1.5f; info.poisonSeconds = definition.poisonSeconds; }
            var spec = new ProjectileSpec
            {
                origin = transform.position + Vector3.up * 1.6f + dir.normalized * 1.2f,
                direction = dir, speed = definition.projectileSpeed * (web ? 0.85f : 1f), maxDistance = 30f, radius = web ? 0.5f : 0.35f,
                targetMask = 1 << Layers.Player, damage = info,
                color = web ? new Color(0.92f, 0.92f, 0.88f) : definition.projectileColor, visualScale = web ? 0.7f : 0.45f
            };
            if (web) spec.onHit = d => { var h = d.GetComponent<Hero>(); if (h != null) CocoonBind.Bind(h); };
            CombatFx.LaunchProjectile(spec);
        }

        void Summon(int n)
        {
            for (int i = 0; i < n && spiderlings.Count < maxSpiderlings && nooks.Length > 0; i++)
            {
                var p = nooks[(i + Random.Range(0, nooks.Length)) % nooks.Length];
                var e = EnemyFactory.Spawn(enemyPrefab, spiderling, p, Random.Range(0f, 360f), spawnParent, staging);
                e.name = "Spiderling";
                e.NoLoot = true;   // the brood carries nothing worth taking
                spiderlings.Add(e);
                SpellVfx.Burst(p + Vector3.up * 0.4f, 1.2f, new Color(0.5f, 0.9f, 0.4f));
            }
            UIMessageEvent.Warn("Spiderlings pour from the walls!");
        }

        IEnumerator LungeRoutine()
        {
            if (agent.enabled) agent.enabled = false;
            Vector3 from = transform.position, to = actionTarget;
            bool hitHero = false;
            float t = 0f, dur = 0.38f;
            Audio.AudioDirector.Play(Audio.SfxKind.BossRoar, 0.6f, 1.4f, transform.position);
            while (t < dur)
            {
                if (inNest) yield break;   // phase 2 began mid-charge: the nest takes over
                t += Time.deltaTime;
                transform.position = Vector3.Lerp(from, to, Mathf.SmoothStep(0f, 1f, t / dur));
                if (!hitHero && hero != null && hero.IsAlive && DistanceToSegment(hero.transform.position, from, transform.position) <= 1.4f + hero.Damageable.Radius)
                {
                    hitHero = true;
                    var info = DamageInfo.Simple(definition.attackDamage * 1.3f, DamageType.Physical, gameObject);
                    info.knockback = definition.knockback * 2f; info.stunSeconds = 0.4f;
                    hero.Damageable.ApplyDamage(info);
                    if (CameraSystem.IsoCameraRig.Main != null) CameraSystem.IsoCameraRig.Main.AddTrauma(0.4f);
                }
                yield return null;
            }
            SpellVfx.Burst(transform.position + Vector3.up * 0.3f, 2f, new Color(0.45f, 0.4f, 0.35f));
            if (inNest || state == State.Finale) yield break;
            agent.enabled = true;
            agent.Warp(transform.position);
            EndAttack(Recovery(BossAction.Lunge));
        }

        static float DistanceToSegment(Vector3 p, Vector3 a, Vector3 b)
        {
            p.y = a.y = b.y = 0f;
            Vector3 ab = b - a; float l2 = ab.sqrMagnitude;
            if (l2 < 0.0001f) return (p - a).magnitude;
            float t = Mathf.Clamp01(Vector3.Dot(p - a, ab) / l2);
            return (p - (a + ab * t)).magnitude;
        }

        IEnumerator PoisonPool(Vector3 at)
        {
            SpellVfx.Burst(at + Vector3.up * 0.3f, 2.2f, new Color(0.35f, 0.95f, 0.2f));
            var pool = BossTelegraphs.Patch(at, 2.3f, new Color(0.3f, 0.95f, 0.15f), 8f);
            patches.Add(pool);
            float end = Time.time + 8f;
            while (Time.time < end && pool != null)
            {
                if (hero != null && hero.IsAlive && Interaction.PlayerInteraction.Distance(hero.transform.position, at) <= 2.3f)
                    hero.Status.ApplyPoison(definition.poisonPerSecond * 1.2f, 2f, gameObject);
                yield return new WaitForSeconds(0.5f);
            }
        }

        void EndAttack(float recovery)
        {
            if (telegraph != null) telegraph.enabled = false;
            state = State.Recover;
            stateEnd = Time.time + recovery;
        }

        void ClearTelegraph() { if (activeTelegraph != null) Destroy(activeTelegraph); activeTelegraph = null; if (telegraph != null) telegraph.enabled = false; }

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

        // ================================================================ phase 2: the nest

        bool nestBusy;

        void OnPhase(int p)
        {
            UIMessageEvent.Warn(p == 3 ? "The Queen shrieks: she is enraged! (Cocoon)" : "The Queen climbs into her nest! Destroy the egg sacs!");
            EventBus.Publish(new BossEvent { boss = this, what = "phase" });
            SpellVfx.Burst(transform.position + Vector3.up, 3f, p == 3 ? new Color(1f, 0.3f, 0.2f) : new Color(0.7f, 0.9f, 0.5f));
            if (p == 2 && !nestDone) StartCoroutine(Ascend());
        }

        IEnumerator Ascend()
        {
            ClearTelegraph();
            inNest = true;
            nextThink = Time.time + 3f;
            state = State.Nest;
            Damageable.Invulnerable = true;
            Halt();
            agent.enabled = false;
            Vector3 from = transform.position, to = from + Vector3.up * NestHeight;
            BuildThread();
            for (float t = 0f; t < 1.1f; t += Time.deltaTime) { transform.position = Vector3.Lerp(from, to, Mathf.SmoothStep(0f, 1f, t / 1.1f)); yield return null; }
            transform.position = to;
            // two egg sacs swell at the arena's edge
            eggSacs.Clear();
            for (int i = 0; i < eggCells.Length; i++)
            {
                var sac = BossArena.EggSac(spawnParent, eggCells[i], 70f + definition.maxHealth * 0.05f);
                sac.Died += OnEggSacDied;
                eggSacs.Add(sac);
                SpellVfx.Burst(eggCells[i] + Vector3.up, 2f, new Color(0.5f, 1f, 0.35f));
            }
            Logic.Mark(BossAction.Summon, Time.time - 6f);   // the first wave comes soon
            nextThink = Time.time + 1.5f;
        }

        void BuildThread()
        {
            if (thread != null) return;
            var go = new GameObject("Silk Thread");
            go.transform.SetParent(transform, false);
            thread = go.AddComponent<LineRenderer>();
            thread.positionCount = 2;
            thread.widthMultiplier = 0.06f;
            var m = new Material(VfxAssets.Mat(VfxAssets.Glow, VfxBlend.Additive, 0.8f)); BossTelegraphs.NoSoft(m);
            thread.sharedMaterial = m;
            thread.startColor = thread.endColor = new Color(0.9f, 0.9f, 0.85f, 0.7f);
            thread.useWorldSpace = true;
            thread.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }

        void LateUpdate()
        {
            if (thread == null) return;
            thread.enabled = inNest;
            if (inNest) { thread.SetPosition(0, transform.position + Vector3.up * 0.6f); thread.SetPosition(1, transform.position + Vector3.up * 14f); }
        }

        void NestUpdate()
        {
            if (nestBusy || Time.time < nextThink || state != State.Nest) return;
            nextThink = Time.time + 0.4f;
            var a = Logic.DecideNest(Time.time, spiderlings.Count, maxSpiderlings);
            if (a == BossAction.None) { DriftAboveHero(); return; }
            Logic.Mark(a, Time.time);
            if (a == BossAction.Summon) Summon(3);
            else if (a == BossAction.Drop) StartCoroutine(DropRoutine());
            else if (a == BossAction.WebPatch) SpinPatches();
        }

        void DriftAboveHero()
        {
            var target = hero.transform.position + Vector3.up * NestHeight;
            target.y = arenaCenter.y + NestHeight;
            transform.position = Vector3.MoveTowards(transform.position, target, 2.5f * 0.4f);
        }

        IEnumerator DropRoutine()
        {
            nestBusy = true;
            Vector3 mark = hero.transform.position;
            float wind = 1.5f;
            activeTelegraph = BossTelegraphs.Circle(mark, 2.7f, wind, new Color(1f, 0.15f, 0.08f));
            Vector3 hang = new Vector3(mark.x, arenaCenter.y + NestHeight, mark.z), start = transform.position;
            for (float t = 0f; t < wind; t += Time.deltaTime)
            {
                transform.position = Vector3.Lerp(start, hang, Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(t / (wind * 0.7f))));
                yield return null;
            }
            // slam
            Vector3 ground = new Vector3(mark.x, arenaCenter.y, mark.z);
            if (NavMesh.SamplePosition(ground, out var nh, 3f, NavMesh.AllAreas)) ground = nh.position;
            for (float t = 0f; t < 0.22f; t += Time.deltaTime) { transform.position = Vector3.Lerp(hang, ground, t / 0.22f); yield return null; }
            transform.position = ground;
            ClearTelegraph();
            SpellVfx.Burst(ground + Vector3.up * 0.3f, 3.5f, new Color(0.45f, 0.4f, 0.35f));
            if (CameraSystem.IsoCameraRig.Main != null) CameraSystem.IsoCameraRig.Main.AddTrauma(0.55f);
            Audio.AudioDirector.Play(Audio.SfxKind.TrapSpikes, 1f, 0.6f, ground);
            if (hero != null && hero.IsAlive && Interaction.PlayerInteraction.Distance(hero.transform.position, ground) <= 2.7f + hero.Damageable.Radius)
            {
                var info = DamageInfo.Simple(definition.attackDamage * 1.6f, DamageType.Physical, gameObject);
                info.knockback = definition.knockback * 2.5f; info.stunSeconds = 0.6f;
                hero.Damageable.ApplyDamage(info);
            }
            yield return new WaitForSeconds(0.9f);
            if (!nestDone)
                for (float t = 0f; t < 0.8f; t += Time.deltaTime) { transform.position = Vector3.Lerp(ground, hang, Mathf.SmoothStep(0f, 1f, t / 0.8f)); yield return null; }
            nestBusy = false;
            nextThink = Time.time + 0.8f;
        }

        void SpinPatches()
        {
            patches.RemoveAll(p => p == null);
            for (int i = 0; i < 2 && patches.Count < 10; i++)
            {
                Vector3 off = Random.insideUnitSphere * 3.5f; off.y = 0f;
                Vector3 at = hero.transform.position + off;
                if (NavMesh.SamplePosition(at, out var h, 2f, NavMesh.AllAreas)) at = h.position;
                patches.Add(SpawnWebPatch(at));
            }
            SpellVfx.Burst(transform.position, 1.5f, new Color(0.9f, 0.9f, 0.85f));
            UIMessageEvent.Warn("Sticky web rains down!");
        }

        GameObject SpawnWebPatch(Vector3 at)
        {
            var q = GameObject.CreatePrimitive(PrimitiveType.Quad);
            Destroy(q.GetComponent<Collider>());
            q.name = "Sticky Web";
            q.transform.SetParent(spawnParent, false);
            q.transform.position = at + Vector3.up * 0.05f;
            q.transform.rotation = Quaternion.Euler(90f, Random.Range(0f, 360f), 0f);
            q.transform.localScale = Vector3.one * 3.4f;
            var m = new Material(VfxAssets.Mat("vfx_web", VfxBlend.Alpha, 0.85f)); BossTelegraphs.NoSoft(m);
            var r = q.GetComponent<Renderer>(); r.sharedMaterial = m; r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            var wp = q.AddComponent<WebPatch>();
            wp.Configure(1.6f, 0.35f);
            q.AddComponent<BurnableWeb>();
            return q;
        }

        void OnEggSacDied()
        {
            int alive = 0;
            foreach (var s in eggSacs) if (s != null && s.IsAlive) alive++;
            foreach (var s in eggSacs)
                if (s != null && !s.IsAlive && s.gameObject.activeSelf)
                {
                    SpellVfx.Burst(s.transform.position + Vector3.up, 2.2f, new Color(0.55f, 1f, 0.35f));
                    s.gameObject.SetActive(false);
                }
            if (alive > 0) { UIMessageEvent.Show("An egg sac bursts! " + alive + " left.", new Color(0.7f, 1f, 0.6f)); return; }
            StartCoroutine(Fall());
        }

        IEnumerator Fall()
        {
            nestDone = true;
            while (nestBusy) yield return null;
            UIMessageEvent.Show("The Queen shrieks and crashes down! Strike now!", new Color(1f, 0.85f, 0.5f));
            Audio.AudioDirector.Play(Audio.SfxKind.BossRoar, 1f, 0.75f);
            Vector3 from = transform.position;
            Vector3 ground = new Vector3(from.x, arenaCenter.y, from.z);
            if (NavMesh.SamplePosition(ground, out var nh, 6f, NavMesh.AllAreas)) ground = nh.position;
            for (float t = 0f; t < 0.4f; t += Time.deltaTime) { transform.position = Vector3.Lerp(from, ground, (t / 0.4f) * (t / 0.4f)); yield return null; }
            transform.position = ground;
            SpellVfx.Burst(ground + Vector3.up * 0.3f, 4f, new Color(0.45f, 0.4f, 0.35f));
            if (CameraSystem.IsoCameraRig.Main != null) CameraSystem.IsoCameraRig.Main.AddTrauma(0.7f);
            agent.enabled = true;
            agent.Warp(ground);
            inNest = false;
            Damageable.Invulnerable = false;
            status.ApplyStun(5f);
            state = State.Recover;
            stateEnd = Time.time + 5f;
        }

        // ================================================================ finale: the last web

        IEnumerator Finale()
        {
            finaleStarted = true;
            state = State.Finale;
            ClearTelegraph();
            Damageable.Invulnerable = true;
            Halt();
            if (agent.enabled) agent.isStopped = true;
            var inv = hero.GetComponent<HeroInventory>();
            bool hasRune = HasRune(inv);
            UIMessageEvent.Warn("The Queen gathers every web in the Hollow...");
            Audio.AudioDirector.Play(Audio.SfxKind.BossRoar, 1f, 0.6f);
            activeTelegraph = BossTelegraphs.Circle(transform.position, arenaRadius * 1.05f, 6f, new Color(0.32f, 0.32f, 0.3f));
            SpellVfx.Burst(transform.position + Vector3.up * 2f, 4f, new Color(0.95f, 0.95f, 0.9f));
            // slow motion
            float prevScale = Time.timeScale;
            slowFixedDelta = Time.fixedDeltaTime;   // the project's physics step, put back after
            Time.timeScale = 0.18f;
            Time.fixedDeltaTime = slowFixedDelta * Time.timeScale;
            bool used = false;
            float window = hasRune ? 5f : 2.6f;
            float end = Time.unscaledTime + window;
            if (hasRune) ScreenPrompt.Show("USE THE BLUE FLAME RUNE!", "Press " + KeyBindings.Label(GameAction.UseRune), new Color(0.45f, 0.85f, 1f));
            else UIMessageEvent.Warn("The web blast comes down on you!");
            while (Time.unscaledTime < end)
            {
                if (hasRune && GameInput.UseRunePressed) { used = true; break; }
                yield return null;
            }
            ScreenPrompt.Hide();
            Time.timeScale = prevScale > 0f ? prevScale : 1f;
            Time.fixedDeltaTime = slowFixedDelta;
            slowFixedDelta = 0f;
            ClearTelegraph();
            if (used) { yield return RuneWin(inv); yield break; }
            // the web blast: certain death
            SpellVfx.Burst(transform.position + Vector3.up, arenaRadius, new Color(0.95f, 0.95f, 0.9f));
            if (CameraSystem.IsoCameraRig.Main != null) CameraSystem.IsoCameraRig.Main.AddTrauma(1f);
            UIMessageEvent.Warn(hasRune ? "Too late. The web crushes you." : "The web blast crushes you. Only fire that eats silk could have stopped it...");
            if (hero != null && hero.IsAlive) hero.Damageable.Kill();
            // reset for the next attempt (the death reset restores the floor anyway)
            yield return new WaitForSeconds(1f);
            finaleStarted = false;
            Damageable.Invulnerable = false;
            state = State.Recover; stateEnd = Time.time + 2f;
        }

        public static bool HasRune(HeroInventory inv)
        {
            if (inv == null) return false;
            foreach (var it in inv.AllItems()) if (it.Definition.id == RuneItemId) return true;
            return false;
        }

        IEnumerator RuneWin(HeroInventory inv)
        {
            if (inv != null)
                for (int i = 0; i < inv.Bag.Capacity; i++)
                    if (inv.Bag[i] != null && inv.Bag[i].Definition.id == RuneItemId) { inv.Bag.RemoveAt(i, 1); inv.NotifyChanged(); break; }
            hero.Damageable.Invulnerable = true;
            UIMessageEvent.Show("The rune shatters into blue fire!", new Color(0.55f, 0.9f, 1f));
            Audio.AudioDirector.Play(Audio.SfxKind.Victory, 0.8f, 0.7f);
            SpellVfx.BlueWildfire(hero.transform.position, arenaRadius, false);   // no circle yet: it opens under the hero later, as the teleport
            // the fire races out: every web burns in turn, every spider is stunned and burns
            var origin = hero.transform.position;
            foreach (var w in BurnableWeb.All.ToArray())
                if (w != null) w.Burn(0.1f + Vector3.Distance(origin, w.transform.position) / 22f);
            foreach (var s in spiderlings)
                if (s != null && !s.IsDead)
                {
                    s.GetComponent<StatusEffects>().ApplyStun(30f);
                    SpellVfx.BlueFlames(s.transform, 0.7f, 2.4f);
                    StartCoroutine(KillLater(s.Damageable, 0.6f + Random.value * 1.2f));
                }
            foreach (var e in EnemyAI.All.ToArray())
                if (e != null && !e.IsDead && !spiderlings.Contains(e)) { e.GetComponent<StatusEffects>().ApplyStun(30f); SpellVfx.BlueFlames(e.transform, 0.8f, 2.4f); StartCoroutine(KillLater(e.Damageable, 1f)); }
            status.ApplyStun(30f);
            SpellVfx.BlueFlames(transform, 2.6f, 9f);
            // she burns down to a sliver of life
            Damageable.Invulnerable = false;
            Damageable.HealthFloor = 1f;
            float start = Damageable.Health.Current;
            for (float t = 0f; t < 3f; t += Time.deltaTime)
            {
                Damageable.Health.SetCurrent(Mathf.Lerp(start, 1f, t / 3f));
                yield return null;
            }
            Damageable.Health.SetCurrent(1f);
            Damageable.Invulnerable = true;
            yield return new WaitForSeconds(0.6f);
            if (RuneVictory != null) RuneVictory(this);
            else DieScripted();   // no cutscene listening (tests): just die
        }

        IEnumerator KillLater(Damageable d, float delay)
        {
            yield return new WaitForSeconds(delay);
            if (d != null && d.IsAlive) d.Kill();
        }

        /// <summary>Cutscene gallery: wake her and play the Blue Flame Rune finale straight away (no fight).</summary>
        public void PlayRuneFinaleForGallery()
        {
            if (hero == null) hero = Hero.Current;
            if (!IsAwake) Wake();
            StopAllCoroutines();
            // as in the fight, the rune burns her down inside the finale: without it, Update saw her drop under 10 %
            // and started a second "last web" (rune already spent) whose blast killed the hero mid-cutscene
            finaleStarted = true;
            state = State.Finale;
            StartCoroutine(RuneWin(hero != null ? hero.GetComponent<HeroInventory>() : null));
        }

        /// <summary>The Queen dies (called by the ending cutscene at its dramatic moment).</summary>
        public void DieScripted()
        {
            if (state == State.Dead) return;
            Damageable.Invulnerable = false;
            Damageable.HealthFloor = 0f;
            Damageable.Kill();
        }

        // ================================================================ events

        void OnDamaged(DamageResult r, DamageInfo info) { if (state == State.Asleep) Wake(); }
        void OnInterrupted() { if (state == State.WindUp) EndAttack(0.4f); }

        void OnDied()
        {
            state = State.Dead;
            ClearTelegraph();
            ScreenPrompt.Hide();
            agent.enabled = false;
            foreach (var c in GetComponentsInChildren<Collider>()) c.gameObject.layer = Layers.Corpse;
            gameObject.layer = Layers.Corpse;
            Damageable.SetTint(new Color(0.3f, 0.3f, 0.3f));
            if (GetComponentInChildren<CreatureVisual>() == null) transform.localScale = new Vector3(transform.localScale.x * 1.1f, transform.localScale.y * 0.4f, transform.localScale.z * 1.1f);
            foreach (var s in spiderlings) if (s != null && !s.IsDead) s.Damageable.Kill();
            foreach (var s in eggSacs) if (s != null) Destroy(s.gameObject);
            EventBus.Publish(new EnemyKilledEvent { enemyId = definition.id, displayName = definition.displayName, position = transform.position, xp = definition.xp, masteryKills = 1 });
            EventBus.Publish(new BossEvent { boss = this, what = "dead" });
            // her hoard goes straight into the pack: the hero is torn away before anyone could loot the body
            var inv = Hero.Current != null ? Hero.Current.GetComponent<HeroInventory>() : null;
            if (inv != null && definition.lootTable != null)
            {
                var rng = new System.Random(Random.Range(int.MinValue, int.MaxValue));
                Services.TryGet(out Items.GameDatabase db);
                int gold = definition.lootTable.RollGold(rng);
                if (gold > 0) inv.Bag.AddGold(gold);
                foreach (var it in definition.lootTable.RollItems(rng, db != null ? db.lootSettings : null)) inv.Add(it);
            }
            UIMessageEvent.Show("The Giant Spider Queen is dead.", new Color(0.95f, 0.85f, 0.55f));
        }
    }
}
