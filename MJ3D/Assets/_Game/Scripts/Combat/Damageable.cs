using System;
using Ashvale.Core;
using UnityEngine;
using UnityEngine.AI;

namespace Ashvale.Combat
{
    public interface IDamageable
    {
        bool IsAlive { get; }
        DamageResult ApplyDamage(DamageInfo info);
    }

    /// <summary>
    /// Health + defenses for anything that can be hit (hero, enemies, destructibles).
    /// Resolves damage through <see cref="DamageCalculator"/>, applies crowd control and knockback,
    /// flashes the model white on hit and publishes a <see cref="DamageEvent"/> for UI and feedback.
    /// </summary>
    [DisallowMultipleComponent]
    public class Damageable : MonoBehaviour, IDamageable
    {
        [SerializeField, Min(1f)] float maxHealth = 100f;
        [SerializeField, Min(0f)] float healthRegen = 0f;
        [SerializeField, Min(0f)] float armor = 0f;
        [SerializeField] Resistance[] resistances;
        [SerializeField] CreatureTag tags;
        [Tooltip("Marks the hero (damage numbers in red, camera shake on hit).")]
        [SerializeField] bool isPlayer;

        [Header("Feedback")]
        [SerializeField, Range(0f, 0.5f)] float flashDuration = 0.12f;
        [SerializeField, Range(0f, 30f)] float knockbackDecay = 12f;

        public ResourcePool Health { get; private set; }
        public bool IsAlive => Health != null && Health.Current > 0f;
        public bool IsPlayer => isPlayer;
        public CreatureTag Tags => tags;
        public float Armor { get => armor; set => armor = Mathf.Max(0f, value); }
        public float RegenMultiplier { get; set; } = 1f;

        /// <summary>Approximate body radius for range checks.</summary>
        public float Radius { get; private set; } = 0.5f;

        /// <summary>Takes no damage at all (a boss up on the ceiling, scripted moments).</summary>
        public bool Invulnerable { get; set; }
        /// <summary>On the hero's side (an escorted NPC): clicking it never starts an attack.</summary>
        public bool Friendly { get; set; }
        /// <summary>Damage never takes health below this (0 = off). Scripted finishes (the Queen at 10 %).</summary>
        public float HealthFloor { get; set; }
        public event Action<DamageResult, DamageInfo> Damaged;
        public event Action Died;

        static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");

        StatusEffects status;
        NavMeshAgent agent;
        Renderer[] renderers;
        Color[] baseColors;
        MaterialPropertyBlock block;
        float flashTimer;
        Vector3 knockVelocity;

        void Awake()
        {
            if (Health == null) Health = new ResourcePool(maxHealth, healthRegen) { RegenWhenEmpty = false }; // may already exist via Configure
            status = GetComponent<StatusEffects>();
            agent = GetComponent<NavMeshAgent>();
            if (agent != null) Radius = agent.radius;
            CacheRenderers();
        }

        /// <summary>Set up from data (enemy definitions, hero config).</summary>
        public void Configure(float maxHp, float hpRegen, float armorValue, Resistance[] res, CreatureTag creatureTags)
        {
            maxHealth = maxHp; healthRegen = hpRegen; armor = armorValue; resistances = res; tags = creatureTags;
            if (Health == null) Health = new ResourcePool(maxHp, hpRegen) { RegenWhenEmpty = false };
            else { Health.SetMax(maxHp, false); Health.RegenPerSecond = hpRegen; Health.Fill(); }
        }

        public void CacheRenderers()
        {
            renderers = GetComponentsInChildren<Renderer>();
            baseColors = new Color[renderers.Length];
            for (int i = 0; i < renderers.Length; i++)
            {
                var m = renderers[i].sharedMaterial;
                baseColors[i] = m != null && m.HasProperty(BaseColorId) ? m.GetColor(BaseColorId) : Color.white;
                if (block == null) block = new MaterialPropertyBlock();
                renderers[i].GetPropertyBlock(block);
                if (block.HasColor(BaseColorId)) baseColors[i] = block.GetColor(BaseColorId);   // pre-tinted visuals keep their tint
            }
            if (block == null) block = new MaterialPropertyBlock();
        }

        public bool HasTag(CreatureTag t) => (tags & t) != 0;

        /// <summary>Gets the first say on a blow: true takes it whole, before any damage (Chapter VII: a knockout from behind).</summary>
        public Func<DamageInfo, bool> Intercept { get; set; }
        /// <summary>Share of each blow that gets through (1 = all; Chapter VI's pot lid held in the off hand: 0.75).</summary>
        public float DamageTakenFactor { get; set; } = 1f;

        public DamageResult ApplyDamage(DamageInfo info)
        {
            if (!IsAlive) return default;
            if (Intercept != null && Intercept(info)) return default;

            var result = DamageCalculator.Compute(info, armor, resistances, UnityEngine.Random.value, UnityEngine.Random.value);
            if (DamageTakenFactor < 0.999f) result.final *= Mathf.Max(0f, DamageTakenFactor);
            if (Invulnerable) { result.immune = true; result.final = 0f; }
            if (!result.immune)
            {
                float floor = HealthFloor > 0f ? HealthFloor : 0f;
                if (floor > 0f && Health.Current - result.final < floor) result.final = Mathf.Max(0f, Health.Current - floor);
                Health.Drain(result.final);
                flashTimer = flashDuration;
                if (status != null)
                {
                    if (info.stunSeconds > 0f) status.ApplyStun(info.stunSeconds);
                    if (info.rootSeconds > 0f) status.ApplyRoot(info.rootSeconds);
                    if (info.slowSeconds > 0f) status.ApplySlow(info.slowFactor, info.slowSeconds);
                    if (info.poisonSeconds > 0f) status.ApplyPoison(info.poisonPerSecond, info.poisonSeconds, info.source);
                }
                if (info.knockback > 0f && info.source != null)
                {
                    Vector3 dir = transform.position - info.source.transform.position; dir.y = 0f;
                    if (dir.sqrMagnitude > 0.001f) knockVelocity = dir.normalized * info.knockback;
                }
            }
            result.killed = !IsAlive;

            EventBus.Publish(new DamageEvent
            {
                position = transform.position + Vector3.up * 2f,
                amount = result.final, crit = result.crit, immune = result.immune,
                type = info.type, targetIsPlayer = isPlayer
            });

            Damaged?.Invoke(result, info);
            if (result.killed) SignalDeath();
            return result;
        }

        public float Heal(float amount)
        {
            if (!IsAlive) return 0f;
            float healed = Health.Restore(amount);
            if (healed > 0f) EventBus.Publish(new HealEvent { position = transform.position + Vector3.up * 2f, amount = healed });
            return healed;
        }

        /// <summary>
        /// Harm with no blow behind it (thirst, frost, heat, a ghost's light, a floor-mate's torment): past armour and
        /// resistances, it takes <paramref name="amount"/> HP and, when that empties him, he dies as from a blow
        /// (<see cref="Died"/>). Until 2026-11-17 these drained the health straight and then called <see cref="Kill"/>,
        /// which did nothing at 0 HP: the hero stood on at 0 HP and nothing could be used (the user, in Chapter VIII,
        /// dying of thirst). <paramref name="show"/>: the red number and the hurt cry (off for a drain every frame).
        /// </summary>
        public float Suffer(float amount, bool show = true)
        {
            if (!IsAlive || amount <= 0f || Invulnerable) return 0f;
            if (HealthFloor > 0f && Health.Current - amount < HealthFloor) amount = Mathf.Max(0f, Health.Current - HealthFloor);
            float done = Health.Drain(amount);
            if (show && done > 0f)
            {
                flashTimer = flashDuration;
                EventBus.Publish(new DamageEvent { position = transform.position + Vector3.up * 2f, amount = done, targetIsPlayer = isPlayer });
            }
            if (!IsAlive) SignalDeath();
            return done;
        }

        /// <summary>Instant death that skips armor and resistances (starving, collapsing next to monsters).</summary>
        public void Kill()
        {
            if (deathSignalled) return;
            Health.Drain(Health.Current);
            SignalDeath();   // (also when something had already drained him to 0 without a death: then this is that death)
        }

        /// <summary>
        /// Every death goes out once, here. A safety net for the whole game, the chapters to come included (the user,
        /// 2026-11-17: "make sure future chapters can't have this 0 HP problem"): however the health reaches 0 (a blow,
        /// <see cref="Suffer"/>, <see cref="Kill"/>, or code that drains <see cref="Health"/> straight), the next frame at the
        /// latest the death is signalled (<see cref="Update"/>), so nobody stands on at 0 HP. Coming back above 0 (a
        /// revive, a load, a heal by script) makes the next death count again.
        /// </summary>
        void SignalDeath()
        {
            if (deathSignalled) return;
            deathSignalled = true;
            Died?.Invoke();
        }
        bool deathSignalled;
        /// <summary>Has this death been signalled (0 HP and <see cref="Died"/> sent)?</summary>
        public bool DeathSignalled => deathSignalled;

        /// <summary>Bring back to full health (respawn / reset).</summary>
        public void Revive()
        {
            Health.Fill();
            knockVelocity = Vector3.zero;
            if (status != null) status.ClearAll();
        }

        void Update()
        {
            // the safety net: 0 HP is death, always; above 0 the next death will be told again
            if (Health != null)
            {
                if (Health.Current <= 0f) { if (!deathSignalled && Health.Max > 0f) SignalDeath(); }
                else deathSignalled = false;
            }
            float dt = Time.deltaTime;
            if (IsAlive) Health.Tick(dt, RegenMultiplier);

            if (knockVelocity.sqrMagnitude > 0.01f)
            {
                if (agent != null && agent.enabled && agent.isOnNavMesh) agent.Move(knockVelocity * dt);
                knockVelocity = Vector3.Lerp(knockVelocity, Vector3.zero, 1f - Mathf.Exp(-knockbackDecay * dt));
            }

            if (flashTimer > 0f || flashTimer > -1f)
            {
                flashTimer -= dt;
                float k = flashDuration > 0f ? Mathf.Clamp01(flashTimer / flashDuration) : 0f;
                ApplyTint(k);
                if (flashTimer <= 0f) flashTimer = -1f; // tint cleared, stop updating
            }
        }

        void ApplyTint(float whiteAmount)
        {
            for (int i = 0; i < renderers.Length; i++)
            {
                if (renderers[i] == null) continue;
                renderers[i].GetPropertyBlock(block);
                block.SetColor(BaseColorId, Color.Lerp(baseColors[i], Color.white, whiteAmount));
                renderers[i].SetPropertyBlock(block);
            }
        }

        /// <summary>Permanently tint (e.g. corpses go dark).</summary>
        public void SetTint(Color multiply)
        {
            for (int i = 0; i < baseColors.Length; i++) baseColors[i] *= multiply;
            ApplyTint(0f);
        }
    }
}
