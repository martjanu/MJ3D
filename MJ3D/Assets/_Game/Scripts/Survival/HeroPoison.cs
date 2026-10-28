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
    /// </summary>
    [RequireComponent(typeof(Hero))]
    public class HeroPoison : MonoBehaviour
    {
        public static bool Active => Pit.PitManager.Current != null;
        public static HeroPoison Current { get; private set; }

        public float Value { get; private set; }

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
            Apply();
        }

        /// <summary>Max health under poison (re-applied after the hero's own stats are pushed, which reset it).</summary>
        void Apply()
        {
            if (applying || hero == null || hero.Stats == null || hero.Damageable == null) return;
            applying = true;
            float baseMax = hero.Stats.Get(Stat.MaxHealth);
            hero.Damageable.Health.SetMax(Active ? Pit.PitWorld.EffectiveMaxHealth(baseMax, Value) : baseMax, false);
            applying = false;
        }
    }
}
