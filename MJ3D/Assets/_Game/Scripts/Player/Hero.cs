using Ashvale.CameraSystem;
using Ashvale.Combat;
using Ashvale.Core;
using Ashvale.Stats;
using UnityEngine;

namespace Ashvale.Player
{
    /// <summary>
    /// Root component of the hero: owns <see cref="CharacterStats"/>, mana and stamina, keeps health,
    /// armor and speed in sync with the derived stats, and handles death (disables control, publishes
    /// <see cref="PlayerDiedEvent"/>).
    /// </summary>
    [RequireComponent(typeof(Damageable), typeof(StatusEffects), typeof(PlayerMovement))]
    [DefaultExecutionOrder(-20)]
    public class Hero : MonoBehaviour
    {
        [SerializeField] HeroConfig config;

        public static Hero Current { get; private set; }

        public HeroConfig Config => config;
        // Lazy so other components can safely use them from their own Awake/OnEnable.
        public Damageable Damageable => damageable != null ? damageable : (damageable = GetComponent<Damageable>());
        public StatusEffects Status => status != null ? status : (status = GetComponent<StatusEffects>());
        public PlayerMovement Movement => movement != null ? movement : (movement = GetComponent<PlayerMovement>());
        Damageable damageable;
        StatusEffects status;
        PlayerMovement movement;

        /// <summary>Attributes, level, XP and every derived number (gear and buffs included).</summary>
        public CharacterStats Stats { get; private set; }
        public ResourcePool Mana { get; private set; }
        public ResourcePool Stamina { get; private set; }
        public bool IsAlive => Damageable.IsAlive;
        /// <summary>Spell multiplier: Intelligence-based, plus a staff bonus per Intelligence while a Mage weapon is held.</summary>
        public float SpellPower
        {
            get
            {
                float sp = Stats.Get(Stat.SpellPower);
                var inv = GetComponent<HeroInventory>();
                if (inv != null && inv.WeaponRole == Items.GearRole.Mage)
                    sp += Stats.Formulas.staffSpellPowerPerIntelligence * Mathf.Max(0f, Stats.Get(Stat.Intelligence) - 5f);
                return sp;
            }
        }

        /// <summary>Set by the inventory when carrying more than the weight limit (1 = not slowed).</summary>
        public float OverweightMultiplier { get; set; } = 1f;

        /// <summary>Multiplier for HP/mana/stamina regen (town and safe zones use higher values).</summary>
        public float RegenMultiplier { get; set; } = 1f;
        /// <summary>No health comes back for now (Chapter VII: while he has any search star; set by its manager every frame).</summary>
        public bool NoHealthRegen { get; set; }
        /// <summary>Multiplier for stamina coming back (Chapter XI: a fever slows it).</summary>
        public float StaminaRegenMultiplier { get; set; } = 1f;
        float baseAcceleration;

        /// <summary>Resting by a dungeon campfire: the one place underground where HP regenerates.</summary>
        public bool InSafeZone { get; set; }

        public event System.Action Died;
        public event System.Action Revived;

        void Awake()
        {
            Stats = new CharacterStats(config.formulas, config.xpCurve, config.pointsPerLevel, config.startingAttribute);
            Damageable.Configure(Stats.Get(Stat.MaxHealth), Stats.Get(Stat.HealthRegen), Stats.Get(Stat.Armor), null, CreatureTag.Hero);
            Mana = new ResourcePool(Stats.Get(Stat.MaxMana), Stats.Get(Stat.ManaRegen));
            Stamina = new ResourcePool(Stats.Get(Stat.MaxStamina), Stats.Get(Stat.StaminaRegen));
            Stats.Changed += ApplyStats;
            if (GetComponent<Survival.HeroDesertNeeds>() == null) gameObject.AddComponent<Survival.HeroDesertNeeds>();
            if (GetComponent<Survival.HeroWetness>() == null) gameObject.AddComponent<Survival.HeroWetness>();
            if (GetComponent<Survival.HeroSanity>() == null) gameObject.AddComponent<Survival.HeroSanity>();
            if (GetComponent<Survival.HeroPoison>() == null) gameObject.AddComponent<Survival.HeroPoison>();
            if (GetComponent<Audio.Footsteps>() == null) gameObject.AddComponent<Audio.Footsteps>();
            if (GetComponent<HeroWading>() == null) gameObject.AddComponent<HeroWading>();   // knee-deep in water (2026-11-19)
        }

        void OnDestroy() { if (Stats != null) Stats.Changed -= ApplyStats; }

        void OnEnable()
        {
            Current = this;
            Damageable.Died += HandleDeath;
            Damageable.Damaged += HandleDamaged;
        }

        void OnDisable()
        {
            if (Current == this) Current = null;
            Damageable.Died -= HandleDeath;
            Damageable.Damaged -= HandleDamaged;
        }

        /// <summary>Push derived numbers into the resource pools and defenses. Current values are kept (clamped).</summary>
        void ApplyStats()
        {
            var hp = Damageable.Health;
            hp.SetMax(Stats.Get(Stat.MaxHealth), false);
            hp.RegenPerSecond = Stats.Get(Stat.HealthRegen);
            Mana.SetMax(Stats.Get(Stat.MaxMana), false);
            Mana.RegenPerSecond = Stats.Get(Stat.ManaRegen);
            Stamina.SetMax(Stats.Get(Stat.MaxStamina), false);
            Stamina.RegenPerSecond = Stats.Get(Stat.StaminaRegen);
            Damageable.Armor = Stats.Get(Stat.Armor);
            Ashvale.Items.Luck.Points = Stats.Get(Stat.Luck);   // prices, fees and how rare loot can come
        }

        /// <summary>Refill HP, mana and stamina (level up, sleeping).</summary>
        public void RestoreAll()
        {
            if (!IsAlive) return;
            Damageable.Health.Fill();
            Mana.Fill();
            Stamina.Fill();
        }

        // ---------------- running ----------------

        /// <summary>How much faster you run than you walk, and the stamina it burns a second.</summary>
        public const float RunSpeed = 1.6f, RunStaminaPerSecond = 18f;
        /// <summary>Run dry, you can't run again until this share of stamina is back.</summary>
        const float RunAgainAt = 0.25f;
        public bool IsRunning { get; private set; }
        bool winded;
        /// <summary>Chapter IV's planks are heavy (the user, 2026-11-01): each one carried slows you 4 % (30 % at most),
        /// and five or more and you can't run.</summary>
        float loadSlow = 1f; bool loadNoRun; float nextLoad;

        void UpdateLoad()
        {
            if (Time.time < nextLoad) return;
            nextLoad = Time.time + 0.5f;
            int planks = TryGetComponent(out HeroInventory inv) ? inv.CountMatching(HeroInventory.PlankItemId) : 0;
            loadSlow = Mathf.Max(0.7f, 1f - 0.04f * planks);
            loadNoRun = planks >= 5;
        }

        /// <summary>Hold Run (Left Shift) while moving: faster, and stamina drains instead of coming back. Empty, you're winded.</summary>
        void UpdateRunning(float dt)
        {
            bool moving = Movement != null && Movement.Agent != null && Movement.Agent.enabled && Movement.Agent.hasPath && Movement.Agent.remainingDistance > 0.3f;
            if (winded && Stamina.Ratio >= RunAgainAt) winded = false;
            bool want = GameInput.RunHeld && moving && !winded && !loadNoRun && !Status.IsRooted && !Status.IsFeared && !Cinematics.Cutscene.Active;
            if (want)
            {
                Stamina.Drain(RunStaminaPerSecond * dt);
                if (Stamina.Current <= 0.01f) { winded = true; want = false; }   // (the stop to catch your breath: UpdateBreath)
            }
            IsRunning = want;
        }

        void Update()
        {
            if (!IsAlive) return;
            float dt = Time.deltaTime;
            // underground only mana and stamina come back on their own; HP needs potions, food, a campfire or town
            bool underground = Ashvale.Dungeon.DungeonManager.Current != null && !InSafeZone;
            Damageable.RegenMultiplier = underground || NoHealthRegen ? 0f : RegenMultiplier;
            Mana.Tick(dt, RegenMultiplier);
            UpdateLoad();
            UpdateRunning(dt);
            UpdateBreath();
            if (!IsRunning && !OutOfBreath) Stamina.Tick(dt, StaminaRegenMultiplier);   // a steady 2 a second, wherever you are; no breath comes back while you run
            float cheat = Survival.SurvivalNeeds.CheatNoHunger && !Cinematics.Cutscene.Active ? 3f : 1f;   // Ctrl+Shift+F / F10 explorer cheat (never in cutscenes: they play at normal speed)
            Movement.Agent.speed = Movement.BaseSpeed * Stats.Get(Stat.MoveSpeed) * OverweightMultiplier * loadSlow * Status.SpeedMultiplier * cheat * (IsRunning ? RunSpeed : 1f)
                                  * (Desert.DesertClimate.Current != null ? Desert.DesertClimate.Current.StormSlow : 1f) * Coast.CoastWeather.RainSlow
                                  * Mountain.MountainClimate.Slow * Mountain.DarkSlow.Slow * Canopy.BridgeSway.Slow * Pit.PitHero.WaterSlow;   // (DarkSlow: no light in the dark, 2026-11-19)
            if (baseAcceleration <= 0f) baseAcceleration = Movement.Agent.acceleration;
            Movement.Agent.acceleration = baseAcceleration * cheat;
            Movement.Rooted = Status.IsRooted || (OutOfBreath && !Cinematics.Cutscene.Active);
        }

        /// <summary>Stamina run all the way down (running, fighting): you stand bent over for this long, catching your
        /// breath — no walking, and only then does it start coming back.</summary>
        public const float BreathSeconds = 5f;
        float breathlessUntil;
        bool emptied;
        public bool OutOfBreath => Time.time < breathlessUntil;

        void UpdateBreath()
        {
            if (Stamina.Current > 0.5f) { emptied = false; return; }
            if (emptied || Stamina.Current > 0.01f) return;
            emptied = true;
            breathlessUntil = Time.time + BreathSeconds;
            IsRunning = false;
            if (Movement != null && Movement.Agent != null && Movement.Agent.enabled && Movement.Agent.isOnNavMesh) Movement.Agent.ResetPath();
            UIMessageEvent.Show("You're out of breath. You stop to catch it...", new Color(0.85f, 0.85f, 0.7f));
        }

        void HandleDamaged(DamageResult result, DamageInfo info)
        {
            if (result.immune || result.final <= 0f) return;
            float share = result.final / Damageable.Health.Max;
            if (IsoCameraRig.Main != null) IsoCameraRig.Main.AddTrauma(Mathf.Clamp(0.15f + share * 2f, 0.15f, 0.6f));
        }

        void HandleDeath()
        {
            Movement.Stop();
            Movement.AcceptInput = false;
            Movement.Agent.enabled = false;
            Died?.Invoke();
            EventBus.Publish(new PlayerDiedEvent());
        }

        /// <summary>
        /// Alive again with full pools, statuses cleared, but no movement changes: used before loading a
        /// save or the death-reset snapshot, which then travel and place the hero.
        /// </summary>
        public void ReviveForLoad()
        {
            Damageable.Revive();
            Mana.Fill();
            Stamina.Fill();
            Revived?.Invoke();
        }

        /// <summary>Full restore on the spot and re-enable control (test scenes without a GameSession).</summary>
        public void Revive(Vector3 position)
        {
            Movement.Agent.enabled = true;
            Movement.Warp(position);
            Damageable.Revive();
            Mana.Fill();
            Stamina.Fill();
            Movement.AcceptInput = true;
            Revived?.Invoke();
        }
    }
}
