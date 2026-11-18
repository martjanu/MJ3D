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
            "Your energy is running low.",
            "Exhausted: you move and attack slower. Rest by a fire or find a bed.",
            "Out of energy: you're about to pass out!"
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

        /// <summary>A story stretch with no sleep allowed (escorting Tobias): tiredness stops here (0.5 = half your energy left).</summary>
        public static float FatigueCap = 1f;
        /// <summary>A run where tiring would be unfair (Chapter V's chase: a collapse there killed the hero and the
        /// tournament came round again; the user, 2026-11-05): hunger and tiredness both stand still while this is on
        /// (the user, 2026-11-06: "the food stops at 50 too").</summary>
        public static bool FatigueHeld;
        /// <summary>How fast tiredness builds here, against the usual (Chapter VI's Pit, the user 2026-11-07: from rested to
        /// collapsing in about one of its days).</summary>
        public static float FatigueRateScale = 1f;
        /// <summary>Somewhere with no town to rest in: tiredness only builds, and only sleep takes it off (the Pit).</summary>
        public static bool NoRestHere;
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetCap() { FatigueCap = 1f; FatigueHeld = false; FatigueRateScale = 1f; NoRestHere = false; }

        /// <summary>Real seconds from rested to collapsing, at the usual rate (the config's).</summary>
        public float SecondsToCollapse => config.secondsRestedToCollapse;

        void OnEnable() => hero.Revived += OnRevived;
        void OnDisable() => hero.Revived -= OnRevived;

        float HungerRate => SurvivalNeeds.VitalityRate(config, hero.Stats.Get(Stat.Vitality), hero.Config.startingAttribute);
        float FatigueRate => HungerRate * OverweightFatigue(Inv != null ? Inv.CarriedWeight : 0f, Inv != null ? Inv.WeightLimit : 1f);
        Player.HeroInventory inv;
        Player.HeroInventory Inv => inv != null ? inv : (inv = GetComponent<Player.HeroInventory>());

        /// <summary>
        /// How much faster he tires under too much weight: by how far over he is (the user, 2026-11-18: "if I carry too
        /// much, fatigue scales with how much I'm over"). Twice the share he's over, on top: 10 % over ×1.2, 25 % ×1.5,
        /// 50 % ×2, and at most ×3 (twice the limit and beyond). Under the limit ×1. Until then a flat ×1.5 for any excess.
        /// </summary>
        public static float OverweightFatigue(float carried, float limit)
        {
            if (limit <= 0f || carried <= limit) return 1f;
            return Mathf.Min(MaxOverweightFatigue, 1f + 2f * (carried - limit) / limit);
        }
        public const float MaxOverweightFatigue = 3f;

        void Update()
        {
            if (!hero.IsAlive || IsUnconscious || Paused) return;
            // the Cutscene Gallery and the boss tests stand outside the game: no hunger, no fatigue (a gallery hero
            // starved after twelve minutes of watching, and the death fell back to loading the save)
            if (Cinematics.CutsceneGallery.Testing || SurvivalNeeds.Paused) return;
            // fatigue only comes down in town or by a campfire; underground it keeps building
            // Saltreach: you tire wherever you are — only a night's sleep (the tent, the lighthouse) gives it back
            // the galleon (Chapter IV) is the same: you tire on her deck, only the tent gives it back
            // Vellmark (Chapter V) too, streets and rooms: you tire as you walk the city, a night's sleep at an inn gives it
            // back (the user, 2026-11-01)
            bool city = City.VellmarkManager.Current != null || City.VellmarkInteriors.Current != null;
            // the Pit (Chapter VI) too: you tire on the stone, only sleep gives it back (a bed best) (the user, 2026-11-07)
            bool resting = !NoRestHere && ((DungeonManager.Current == null && Coast.CoastManager.Current == null && Ghost.GhostShipManager.Current == null && !city) || hero.InSafeZone);
            float fatigueRate = FatigueHeld ? 0f : resting ? -(DungeonManager.Current == null ? config.townFatigueRecovery : config.campfireFatigueRecovery) : FatigueRate * FatigueRateScale;
            Needs.Tick(Time.deltaTime * Core.GameSpeed.Factor, FatigueHeld ? 0f : HungerRate, fatigueRate);   // as fast as the clock runs
            if (Needs.Fatigue > FatigueCap) Needs.SetFatigue(FatigueCap);
            if (resting) fatigueWarned = Mathf.Min(fatigueWarned, Level(config.fatigueWarnings, Needs.Fatigue, false));
            UpdatePenalties();
            UpdateWarnings();
            // starving: like thirst, it eats at him a second at a time, with a cry he can hear, till it kills him (the user,
            // 2026-11-18: "when hunger takes damage there must be a sound"; it used to kill outright at 0)
            if (Needs.Starved) { StarveTick(); if (!hero.IsAlive) return; }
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

        float starveTick;
        /// <summary>Share of max HP starving takes each second (thirst takes 0.02).</summary>
        public const float StarveHurt = 0.02f;

        void StarveTick()
        {
            starveTick -= Time.deltaTime * Core.GameSpeed.Factor;
            if (starveTick > 0f) return;
            starveTick = 1f;
            hero.Damageable.Suffer(hero.Damageable.Health.Max * StarveHurt);
            if (!hero.IsAlive) UIMessageEvent.Warn("You starved to death.");
        }

        void Starve()
        {
            UIMessageEvent.Warn("You starved to death.");
            hero.Damageable.Kill();
        }

        /// <summary>Waking from a collapse (fed, not a death): half your energy back (the user, 2026-11-01).</summary>
        public const float CollapseWakeFatigue = 0.5f;

        IEnumerator Collapse()
        {
            IsUnconscious = true;
            hero.Movement.Stop();
            hero.Movement.AcceptInput = false;
            if (TryGetComponent(out PlayerInteraction pi)) pi.Cancel();
            if (TryGetComponent(out PlayerCombat pc)) pc.ClearTarget();
            UIMessageEvent.Warn("You pass out from exhaustion...");

            // worn out on an empty stomach: you don't wake up (the user, 2026-11-01: it counts as dying)
            if (Needs.Hungry)
            {
                yield return new WaitForSeconds(1f);
                Needs.SetFatigue(config.fatigueAfterCollapse);
                IsUnconscious = false;
                UIMessageEvent.Warn("Starved and spent, you never woke from that sleep.");
                hero.Damageable.Kill();
                yield break;
            }

            // passed out in the mountains or the old mine: the cold goes on building while he lies there, as it would have
            // in those hours, and takes his health; he wakes if he lives through it (the user, 2026-11-17; until then the
            // open air simply killed him). By a burning fire he sleeps two hours, warm as long as the fire lasts
            var cold = Mountain.MountainClimate.Current;
            bool openAir = cold != null && !Mountain.MountainClimate.Sheltered, byFire = openAir && (cold.ByFire || Mountain.WarmthSource.Heat(transform.position) > 0f);   // (decided as he falls; a fire lit this very moment counts)
            bool inMine = cold == null && DungeonManager.Current != null && DungeonManager.Current.IsMine;
            if (inMine && TryGetComponent(out Survival.HeroDesertNeeds mineNeeds)) byFire = hero.InSafeZone || Mountain.WarmthSource.Heat(transform.position) > 0f;
            bool coldSleep = openAir || inMine || (cold != null && Mountain.MountainClimate.ColdRoof);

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
            // by a fire he lit in the mountains he sleeps two hours, as he would have chosen to (the user, 2026-11-17)
            float hours = byFire ? Mountain.MadeCampfire.SleepHours : config.collapseHours;
            // asleep by one of Emberfall's braziers as it's let go out: its keeper wakes him then (2026-11-17)
            Mountain.VillageBrazier woken = null;
            if (byFire)
                foreach (var b in Object.FindObjectsByType<Mountain.VillageBrazier>(FindObjectsSortMode.None))
                    if (b != null && b.Lit && (b.transform.position - transform.position).sqrMagnitude < 36f && b.HoursLeft < hours) { hours = Mathf.Max(0.1f, b.HoursLeft); woken = b; }
            float realSeconds = session != null ? session.Clock.RealSecondsFor(hours) : hours * 37.5f;
            if (coldSleep && TryGetComponent(out Survival.HeroDesertNeeds needs) && !needs.SleepInCold(realSeconds))
            {
                // the cold had him before he woke (the death itself goes the usual way)
                if (session != null) session.SkipHours(hours * 0.5f);
                Needs.SetFatigue(config.fatigueAfterCollapse);
                IsUnconscious = false;
                EventBus.Publish(new FadeRequestEvent { dark = false });
                UIMessageEvent.Warn(byFire ? "The fire burned down while you slept, and the cold took you before you woke." : "You never woke: the cold took you where you lay.");
                yield break;
            }
            if (session != null) session.SkipHours(hours);
            Needs.Tick(realSeconds, HungerRate, 0f);
            Needs.SetFatigue(CollapseWakeFatigue);   // fed enough: you wake where you fell, with half your energy

            string msg = hours < config.collapseHours ? "You wake by the embers two hours later, still half spent." : "You wake up hours later where you fell, still half spent.";
            if (woken != null) msg = woken.WakeLine;
            if (coldSleep && TryGetComponent(out Survival.HeroDesertNeeds woke) && woke.BodyTemp <= -Survival.HeroDesertNeeds.Danger)
                msg = "You wake shaking, numb to the bone, the cold deep in you. Get to a fire, now.";
            if (TownManager.Current != null && inventory != null && Random.value < config.townRobberyChance) msg = Robbed();

            yield return new WaitForSeconds(0.8f);
            EventBus.Publish(new FadeRequestEvent { dark = false });
            IsUnconscious = false;
            UpdatePenalties();
            UpdateWarnings();
            if (Needs.Starved) { Starve(); yield break; }
            hero.Movement.AcceptInput = hero.IsAlive;
            UIMessageEvent.Warn(msg);
        }

        /// <summary>Passed out in town: a thief takes 20–50 % of the gold and 1–2 random pack items (never worn gear, bags or quest items).</summary>
        string Robbed()
        {
            int gold = inventory.Bag.Gold, lost = 0;
            if (gold > 0) { lost = Mathf.Max(1, Mathf.RoundToInt(gold * Random.Range(config.robberyMinShare, config.robberyMaxShare))); inventory.Bag.SpendGold(lost); }
            var candidates = new System.Collections.Generic.List<int>();
            for (int i = 0; i < inventory.Bag.Capacity; i++)
            {
                var it = inventory.Bag[i];
                if (it != null && it.Definition.category != Items.ItemCategory.Quest) candidates.Add(i);
            }
            int take = Mathf.Min(candidates.Count, Random.Range(1, 3));
            var names = new System.Collections.Generic.List<string>();
            for (int k = 0; k < take; k++)
            {
                int pick = Random.Range(0, candidates.Count);
                var it = inventory.Bag.TakeAt(candidates[pick]);
                candidates.RemoveAt(pick);
                if (it != null) names.Add(it.Name + (it.Count > 1 ? " x" + it.Count : ""));
            }
            inventory.NotifyChanged();
            if (lost == 0 && names.Count == 0) return "You wake up in the street. Luckily there was nothing to steal.";
            var what = new System.Collections.Generic.List<string>();
            if (lost > 0) what.Add(lost + " gold");
            what.AddRange(names);
            return "You wake up in the street, robbed! Gone: " + string.Join(", ", what) + ".";
        }

        bool EnemyNear()
        {
            foreach (var e in EnemyAI.All)
                if (e != null && e.Damageable.IsAlive && PlayerInteraction.Distance(e.transform.position, transform.position) <= config.collapseEnemyRadius)
                    return true;
            return EnemyAI.AwakeEnemyNear(transform.position, config.collapseEnemyRadius);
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
