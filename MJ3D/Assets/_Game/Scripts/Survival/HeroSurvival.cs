using System.Collections;
using Ashvale.AI;
using Ashvale.Core;
using Ashvale.Dungeon;
using Ashvale.Interaction;
using Ashvale.Player;
using Ashvale.Stats;
using Ashvale.World;
using UnityEngine;

namespace Ashvale.Survival
{
    /// <summary>
    /// Hunger and fatigue on the hero: ticks them in real time everywhere, pushes the penalty modifiers,
    /// shows warnings, and handles the hard rules: starving = death; full fatigue = collapse
    /// (death if enemies are near in the dungeon, otherwise you lie unconscious for hours, maybe get robbed in town).
    /// </summary>
    [RequireComponent(typeof(Hero))]
    public class HeroSurvival : MonoBehaviour
    {
        [SerializeField] SurvivalConfig config;

        static readonly string[] HungerMessages =
        {
            "You're getting hungry.",
            "Starving: HP no longer regenerates and stamina regenerates slower. Eat something!",
            "You will starve to death soon!"
        };
        static readonly string[] FatigueMessages =
        {
            "You're getting tired.",
            "Exhausted: you move and attack slower. Find a bed.",
            "You're about to collapse!"
        };

        public SurvivalNeeds Needs { get; private set; }
        public SurvivalConfig Config => config;
        public bool IsUnconscious { get; private set; }
        /// <summary>Needs don't tick (sleeping/working: the rest code applies the time skip itself).</summary>
        public bool Paused { get; set; }

        Hero hero;
        HeroInventory inventory;
        readonly object hungerSource = new object();
        readonly object tiredSource = new object();
        bool hungryApplied, tiredApplied;
        int hungerWarned, fatigueWarned;

        void Awake()
        {
            hero = GetComponent<Hero>();
            inventory = GetComponent<HeroInventory>();
            Needs = new SurvivalNeeds(config);
        }

        void OnEnable() => hero.Revived += OnRevived;
        void OnDisable() => hero.Revived -= OnRevived;

        float HungerRate => SurvivalNeeds.VitalityRate(config, hero.Stats.Get(Stat.Vitality), hero.Config.startingAttribute);
        float FatigueRate => HungerRate * (hero.OverweightMultiplier < 0.999f ? config.overweightFatigueMultiplier : 1f);

        void Update()
        {
            if (!hero.IsAlive || IsUnconscious || Paused) return;
            // fatigue only comes down in town or by a campfire; underground it keeps building
            bool resting = DungeonManager.Current == null || hero.InSafeZone;
            float fatigueRate = resting ? -(DungeonManager.Current == null ? config.townFatigueRecovery : config.campfireFatigueRecovery) : FatigueRate;
            Needs.Tick(Time.deltaTime, HungerRate, fatigueRate);
            if (resting) fatigueWarned = Mathf.Min(fatigueWarned, Level(config.fatigueWarnings, Needs.Fatigue, false));
            UpdatePenalties();
            UpdateWarnings();
            if (Needs.Starved) { Starve(); return; }
            if (Needs.Exhausted) StartCoroutine(Collapse());
        }

        /// <summary>Eat food. Returns false if not hungry at all.</summary>
        public bool Eat(float amount)
        {
            if (Needs.Satiety >= 0.995f) return false;
            Needs.Eat(amount);
            UpdatePenalties();
            UpdateWarnings();
            return true;
        }

        /// <summary>Set saved values (loading / death reset); warnings already passed stay quiet.</summary>
        public void Restore(float satiety, float fatigue)
        {
            StopAllCoroutines();
            IsUnconscious = false;
            Needs.SetSatiety(satiety);
            Needs.SetFatigue(fatigue);
            hungerWarned = Level(config.hungerWarnings, Needs.Satiety, true);
            fatigueWarned = Level(config.fatigueWarnings, Needs.Fatigue, false);
            UpdatePenalties();
        }

        static int Level(float[] thresholds, float value, bool below)
        {
            int n = 0;
            for (int i = 0; i < thresholds.Length; i++) if (below ? value < thresholds[i] : value > thresholds[i]) n = i + 1;
            return n;
        }

        void UpdatePenalties()
        {
            bool hungry = Needs.Hungry;
            if (hungry != hungryApplied)
            {
                hungryApplied = hungry;
                if (hungry)
                {
                    hero.Stats.AddModifier(new StatModifier(Stat.HealthRegen, 0f, -1f, hungerSource));
                    hero.Stats.AddModifier(new StatModifier(Stat.StaminaRegen, 0f, -config.hungryStaminaRegenPenalty, hungerSource));
                }
                else hero.Stats.RemoveModifiersFrom(hungerSource);
            }
            bool tired = Needs.Tired;
            if (tired != tiredApplied)
            {
                tiredApplied = tired;
                if (tired)
                {
                    hero.Stats.AddModifier(new StatModifier(Stat.MoveSpeed, 0f, -config.tiredSlowdown, tiredSource));
                    hero.Stats.AddModifier(new StatModifier(Stat.AttackSpeed, 0f, -config.tiredSlowdown, tiredSource));
                }
                else hero.Stats.RemoveModifiersFrom(tiredSource);
            }
        }

        void UpdateWarnings()
        {
            int h = 0;
            for (int i = 0; i < config.hungerWarnings.Length; i++) if (Needs.Satiety < config.hungerWarnings[i]) h = i + 1;
            if (h > hungerWarned && h <= HungerMessages.Length) UIMessageEvent.Warn(HungerMessages[h - 1]);
            hungerWarned = h;

            int f = 0;
            for (int i = 0; i < config.fatigueWarnings.Length; i++) if (Needs.Fatigue > config.fatigueWarnings[i]) f = i + 1;
            if (f > fatigueWarned && f <= FatigueMessages.Length) UIMessageEvent.Warn(FatigueMessages[f - 1]);
            fatigueWarned = f;
        }

        void Starve()
        {
            UIMessageEvent.Warn("You starved to death.");
            hero.Damageable.Kill();
        }

        IEnumerator Collapse()
        {
            IsUnconscious = true;
            hero.Movement.Stop();
            hero.Movement.AcceptInput = false;
            if (TryGetComponent(out PlayerInteraction pi)) pi.Cancel();
            if (TryGetComponent(out PlayerCombat pc)) pc.ClearTarget();
            UIMessageEvent.Warn("You collapse from exhaustion...");

            if (DungeonManager.Current != null && EnemyNear())
            {
                yield return new WaitForSeconds(1f);
                Needs.SetFatigue(config.fatigueAfterCollapse);   // so the placeholder revive doesn't collapse again
                IsUnconscious = false;
                UIMessageEvent.Warn("The monsters found you while you lay helpless.");
                hero.Damageable.Kill();
                yield break;
            }

            EventBus.Publish(new FadeRequestEvent { dark = true });
            yield return new WaitForSeconds(1.5f);

            // Hours pass. Hunger keeps dropping, HP does not heal.
            var session = GameSession.Current;
            float realSeconds = session != null ? session.Clock.RealSecondsFor(config.collapseHours) : config.collapseHours * 37.5f;
            if (session != null) session.SkipHours(config.collapseHours);
            Needs.Tick(realSeconds, HungerRate, 0f);
            Needs.SetFatigue(config.fatigueAfterCollapse);

            string msg = "You wake up hours later, still worn out.";
            int gold = inventory != null ? inventory.Bag.Gold : 0;
            if (TownManager.Current != null && gold > 0 && Random.value < config.townRobberyChance)
            {
                int lost = Mathf.Max(1, Mathf.RoundToInt(gold * Random.Range(config.robberyMinShare, config.robberyMaxShare)));
                inventory.Bag.SpendGold(lost);
                msg = "You wake up in the street. Someone went through your purse: -" + lost + " gold.";
            }

            yield return new WaitForSeconds(0.8f);
            EventBus.Publish(new FadeRequestEvent { dark = false });
            IsUnconscious = false;
            UpdatePenalties();
            UpdateWarnings();
            if (Needs.Starved) { Starve(); yield break; }
            hero.Movement.AcceptInput = hero.IsAlive;
            UIMessageEvent.Warn(msg);
        }

        bool EnemyNear()
        {
            foreach (var e in EnemyAI.All)
                if (e != null && e.Damageable.IsAlive && PlayerInteraction.Distance(e.transform.position, transform.position) <= config.collapseEnemyRadius)
                    return true;
            return false;
        }

        /// <summary>Placeholder until the step 5c death reset restores the pre-dungeon snapshot.</summary>
        void OnRevived()
        {
            if (Needs.Satiety < 0.3f) Needs.SetSatiety(0.3f);
            if (Needs.Fatigue > 0.7f) Needs.SetFatigue(0.7f);
            hungerWarned = fatigueWarned = 0;
            UpdatePenalties();
        }
    }
}
