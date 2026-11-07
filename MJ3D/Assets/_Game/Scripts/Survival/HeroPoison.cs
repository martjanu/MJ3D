using Ashvale.Player;
using Ashvale.Stats;
using UnityEngine;

namespace Ashvale.Survival
{
    /// <summary>
    /// Chapter VI: the hero's poison, 0..1. Spoiled food, the meat of the dead and bites put it up; antidotes, Purge
    /// and each night's sleep take it down. It never kills by itself: it lowers max health to max × (1 − poison),
    /// never below 1 (at 100 % the hero has a single hit point). Only in the Pit (<see cref="Active"/>); it stays in
    /// the save either way.
    /// While there's any poison in him (the user, 2026-11-07): health doesn't come back by itself at all, mana and
    /// stamina come back at half the rate, and max mana and max stamina are lowered the same way as max health. (Sleep
    /// gives back 1 % of max health an hour everywhere: <see cref="HeroRest.SleepHealPerHour"/>.)
    /// </summary>
    [RequireComponent(typeof(Hero))]
    public class HeroPoison : MonoBehaviour
    {
        public static bool Active => Pit.PitManager.Current != null;
        public static HeroPoison Current { get; private set; }

        public float Value { get; private set; }

        /// <summary>Any poison at all, where poison counts (the Pit).</summary>
        public bool Poisoned => Active && Value > 0.001f;
        /// <summary>How fast mana and stamina come back while poisoned.</summary>
        public const float PoisonedRegen = 0.5f;

        Hero hero;
        bool applying;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => Current = null;

        void Awake() { hero = GetComponent<Hero>(); Current = this; }
        void OnEnable() { if (hero != null && hero.Stats != null) hero.Stats.Changed += Apply; }
        void Start() { if (hero.Stats != null) { hero.Stats.Changed -= Apply; hero.Stats.Changed += Apply; } Apply(); }
        void OnDisable() { if (hero != null && hero.Stats != null) hero.Stats.Changed -= Apply; }
        void OnDestroy() { if (Current == this) Current = null; }

        bool wasActive;
        void Update()
        {
            // entering or leaving the Pit changes the cap
            if (Active != wasActive) { wasActive = Active; Apply(); }
        }

        public void Add(float amount)
        {
            if (amount <= 0f) return;
            Value = Mathf.Clamp01(Value + amount);
            Apply();
        }

        public void Cure(float amount)
        {
            if (amount <= 0f) return;
            Value = Mathf.Clamp01(Value - amount);
            Apply();
        }

        /// <summary>Loading a save, or a death reset.</summary>
        public void Restore(float value)
        {
            Value = Mathf.Clamp01(value);
            lastApplied = -1f;   // a load: nothing given back
            Apply();
        }

        /// <summary>Max health, mana and stamina and their regeneration under poison (re-applied after the hero's own stats
        /// are pushed, which reset them).</summary>
        void Apply()
        {
            if (applying || hero == null || hero.Stats == null || hero.Damageable == null) return;
            applying = true;
            float p = Active ? Value : 0f;
            bool poisoned = Poisoned;
            // the share of each pool the poison had locked comes back with it as it goes (2026-11-07, the user: 400 of 500,
            // cured, is 900 of 1000 — what was lost stays lost, what was locked is given back)
            float was = hero.IsAlive ? lastApplied : -1f;   // (never back to life this way)
            lastApplied = p;
            var hp = hero.Damageable.Health;
            float hpBase = hero.Stats.Get(Stat.MaxHealth);
            hp.SetMax(Pit.PitWorld.EffectiveMaxHealth(hpBase, p), false);
            GiveBack(hp, hpBase, was, p);
            hp.RegenPerSecond = poisoned ? 0f : hero.Stats.Get(Stat.HealthRegen);
            if (hero.Mana != null)
            {
                hero.Mana.SetMax(Capped(hero.Stats.Get(Stat.MaxMana), p), false);
                GiveBack(hero.Mana, hero.Stats.Get(Stat.MaxMana), was, p);
                hero.Mana.RegenPerSecond = hero.Stats.Get(Stat.ManaRegen) * (poisoned ? PoisonedRegen : 1f);
            }
            if (hero.Stamina != null)
            {
                hero.Stamina.SetMax(Capped(hero.Stats.Get(Stat.MaxStamina), p), false);
                GiveBack(hero.Stamina, hero.Stats.Get(Stat.MaxStamina), was, p);
                hero.Stamina.RegenPerSecond = hero.Stats.Get(Stat.StaminaRegen) * (poisoned ? PoisonedRegen : 1f);
            }
            applying = false;
        }

        float lastApplied = -1f;

        /// <summary>The poison went down from <paramref name="was"/> to <paramref name="now"/>: the pool gets back what it had locked.</summary>
        static void GiveBack(Combat.ResourcePool pool, float baseMax, float was, float now)
        {
            if (pool == null || baseMax <= 0f || was < 0f || now >= was - 0.0001f) return;
            float gain = Capped(baseMax, now) - Capped(baseMax, was);
            if (gain > 0f) pool.SetCurrent(Mathf.Min(pool.Max, pool.Current + gain));
        }

        /// <summary>A pool's max under poison, as max health's (a pool with no max keeps none).</summary>
        static float Capped(float baseMax, float poison) => baseMax <= 0f ? baseMax : Pit.PitWorld.EffectiveMaxHealth(baseMax, poison);
    }
}
