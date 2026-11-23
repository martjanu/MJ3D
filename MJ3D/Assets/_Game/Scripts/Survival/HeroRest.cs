using System.Collections;
using Ashvale.AI;
using Ashvale.Combat;
using Ashvale.Core;
using Ashvale.Interaction;
using Ashvale.Items;
using Ashvale.Player;
using Ashvale.World;
using UnityEngine;

namespace Ashvale.Survival
{
    /// <summary>
    /// Inn and campfire actions on the hero: sleeping (time skip, full restore, autosave at the inn,
    /// ambush risk at a campfire), buying a meal or bread, working for a night, cooking raw meat.
    /// Every action checks first (gold, space, enemies) and reports failures with a message.
    /// </summary>
    [RequireComponent(typeof(Hero))]
    public class HeroRest : MonoBehaviour
    {
        Hero hero;
        HeroInventory inventory;
        HeroSurvival survival;

        /// <summary>Asleep or working: input is off and saving is blocked.</summary>
        public bool IsBusy { get; private set; }
        SurvivalConfig Cfg => survival.Config;

        void Awake()
        {
            hero = GetComponent<Hero>();
            inventory = GetComponent<HeroInventory>();
            survival = GetComponent<HeroSurvival>();
        }

        /// <summary>A rest cut off half-way (the hero hidden for a cutscene, a scene change) stops its coroutine before
        /// End runs: don't leave needs frozen, saving blocked and the screen dark.</summary>
        void OnDisable()
        {
            if (!IsBusy) return;
            IsBusy = false;
            if (survival != null) survival.Paused = false;
            if (hero != null && hero.Movement != null) hero.Movement.AcceptInput = hero.IsAlive;
            EventBus.Publish(new FadeRequestEvent { dark = false });
        }

        public int Gold => inventory.Bag.Gold;
        public int RawMeatCount
        {
            get
            {
                int n = 0;
                for (int i = 0; i < inventory.Bag.Capacity; i++) { var it = inventory.Bag[i]; if (it != null && CookedFrom(it.Definition) != null) n += it.Count; }
                return n;
            }
        }

        public bool CanAct(out string reason)
        {
            reason = null;
            if (!hero.IsAlive) reason = "You are dead.";
            else if (IsBusy || survival.IsUnconscious) reason = "You are busy.";
            return reason == null;
        }

        // ---------------- inn ----------------

        public int RoomPrice(int cityTax = 0) => Economy.HeroTrading.FeeFor(Cfg.innRoomPrice) + Mathf.Max(0, cityTax);

        /// <summary>A night at the inn. <paramref name="cityTax"/> is added on top (Vellmark), never discounted;
        /// <paramref name="woke"/> runs on waking, before the autosave, so what it sets is saved with the night.</summary>
        public bool RentRoom(int cityTax = 0, System.Action woke = null)
        {
            if (!CanAct(out var why)) { UIMessageEvent.Warn(why); return false; }
            if (!CanSleep(out why)) { UIMessageEvent.Warn(why); return false; }
            if (!FedForSleep(Cfg.sleepHours, out why)) { UIMessageEvent.Warn(why); return false; }
            if (!inventory.Bag.SpendGold(RoomPrice(cityTax))) { UIMessageEvent.Warn("Not enough gold for a room."); return false; }
            StartCoroutine(SleepRoutine(Cfg.sleepHours, 0f, true, "You wake up rested.", woke));
            return true;
        }

        /// <summary>No money: work in the kitchen for a few hours, get a bowl of stew and a free night.</summary>
        public bool WorkForRoom(int cityTax = 0)
        {
            if (!CanAct(out var why)) { UIMessageEvent.Warn(why); return false; }
            if (!CanSleep(out why)) { UIMessageEvent.Warn(why); return false; }
            if (Gold >= RoomPrice(cityTax)) { UIMessageEvent.Show("You can afford a room."); return false; }
            // the shift burns food at the normal rate, then the stew
            float fed = Mathf.Clamp01(survival.Needs.SatietyAfter(survival.Needs.Satiety, RealSeconds(Cfg.workHours)) + Cfg.workMealHunger);
            if (!FedForSleep(Cfg.sleepHours, out why, fed)) { UIMessageEvent.Warn(why); return false; }
            StartCoroutine(WorkThenSleep());
            return true;
        }

        public bool BuyMeal()
        {
            if (!CanAct(out var why)) { UIMessageEvent.Warn(why); return false; }
            if (survival.Needs.Satiety >= 0.995f) { UIMessageEvent.Show("You're not hungry."); return false; }
            if (!inventory.Bag.SpendGold(Economy.HeroTrading.FeeFor(Cfg.mealPrice))) { UIMessageEvent.Warn("Not enough gold."); return false; }
            survival.Eat(Cfg.mealHunger);
            UIMessageEvent.Show("A bowl of hot stew. Delicious.");
            return true;
        }

        public bool BuyBread()
        {
            if (!CanAct(out var why)) { UIMessageEvent.Warn(why); return false; }
            if (Cfg.bread == null) return false;
            var loaf = new ItemInstance(Cfg.bread, 1);
            if (!inventory.Bag.CanAddAll(loaf)) { UIMessageEvent.Warn("Inventory full"); return false; }
            if (!inventory.Bag.SpendGold(Economy.HeroTrading.FeeFor(Cfg.breadPrice))) { UIMessageEvent.Warn("Not enough gold."); return false; }
            inventory.Add(loaf);
            UIMessageEvent.Show("Bought a loaf of bread.");
            return true;
        }

        // ---------------- cooking ----------------

        /// <summary>Turn all raw meat in the bag into cooked meat. Returns how many were cooked.</summary>
        public int CookAll() => CookAll(int.MaxValue);

        /// <summary>Cook up to <paramref name="limit"/> pieces of raw food (the rest stays raw).</summary>
        public int CookAll(int limit)
        {
            if (!CanAct(out var why)) { UIMessageEvent.Warn(why); return 0; }
            int n = Mathf.Min(RawMeatCount, limit);
            if (n <= 0) { UIMessageEvent.Show("You have nothing raw to cook."); return 0; }
            // gather every raw kind -> what the fire turns it into (meat, fish...)
            var counts = new System.Collections.Generic.Dictionary<ItemDefinition, int>();
            for (int i = 0; i < inventory.Bag.Capacity; i++)
            {
                var it = inventory.Bag[i];
                if (it == null || CookedFrom(it.Definition) == null) continue;
                counts.TryGetValue(it.Definition, out int c);
                int total = 0; foreach (var v in counts.Values) total += v;
                int take = Mathf.Min(it.Count, n - total);
                if (take <= 0) break;
                counts[it.Definition] = c + take;
            }
            var taking = new System.Collections.Generic.Dictionary<ItemDefinition, int>(counts);
            // Raw food leaves first, so its slots are free for the cooked food.
            for (int i = 0; i < inventory.Bag.Capacity; i++)
            {
                var it = inventory.Bag[i];
                if (it == null || !taking.TryGetValue(it.Definition, out int want) || want <= 0) continue;
                int k = Mathf.Min(want, it.Count);
                inventory.Bag.RemoveAt(i, k);
                taking[it.Definition] = want - k;
            }
            int burned = 0, done = 0;
            foreach (var kv in counts)
            {
                var into = CookedFrom(kv.Key);
                int left = kv.Value;
                while (left > 0)
                {
                    int chunk = Mathf.Min(left, Mathf.Max(1, into.maxStack));
                    int added = inventory.Bag.Add(new ItemInstance(into, chunk));
                    left -= added; done += added;
                    if (added < chunk) break;
                }
                burned += left;
            }
            if (burned > 0) UIMessageEvent.Warn("Inventory full: " + burned + " cooked food burned.");
            UIMessageEvent.Show(counts.Count == 1 && Cfg.rawMeat != null && counts.ContainsKey(Cfg.rawMeat) ? "You cook " + n + " raw meat." : "You cook " + n + " pieces of raw food.");
            if (done > 0) EventBus.Publish(new FoodCookedEvent { count = done });
            if (done > 0) Audio.AudioDirector.Play(Audio.SfxKind.Sizzle, 0.8f, Random.Range(0.95f, 1.05f), transform.position);   // the meat frying on the fire (2026-11-19)
            return done;
        }

        /// <summary>What the fire turns this into (raw meat -> cooked meat, raw fish -> cooked fish), or null.</summary>
        ItemDefinition CookedFrom(ItemDefinition d)
        {
            if (d == null) return null;
            if (d.cooksInto != null) return d.cooksInto;
            return d == Cfg.rawMeat ? Cfg.cookedMeat : null;
        }

        // ---------------- campfire ----------------

        public bool SleepAtCampfire(Vector3 firePosition, float enemyRadius)
        {
            if (!CanAct(out var why)) { UIMessageEvent.Warn(why); return false; }
            if (!CanSleep(out why)) { UIMessageEvent.Warn(why); return false; }
            if (!FedForSleep(Cfg.campfireSleepHours, out why)) { UIMessageEvent.Warn(why); return false; }
            if (EnemyAI.AwakeEnemyNear(transform.position) || EnemyAI.AwakeEnemyNear(firePosition)) { UIMessageEvent.Warn("Enemies are too close!"); return false; }
            StartCoroutine(SleepRoutine(Cfg.campfireSleepHours, Cfg.campfireAmbushChance, false, "You wake up by the embers."));
            return true;
        }

        // ---------------- hidden in the Wildwood (Chapter VII) ----------------

        /// <summary>Chapter VII: sleep hidden (a campfire ring, a thick bush, an empty hut): the hours pass and the search
        /// for him cools (<see cref="Wildwood.WildwoodManager.Slept"/>); it saves only at a campfire at 0–1 stars.</summary>
        public bool SleepHidden(Vector3 at, float hours, bool autosave, string startLine, string endLine)
        {
            if (!CanAct(out var why)) { UIMessageEvent.Warn(why); return false; }
            if (!CanSleep(out why)) { UIMessageEvent.Warn(why); return false; }
            if (!FedForSleep(hours, out why)) { UIMessageEvent.Warn(why); return false; }
            if (EnemyAI.AwakeEnemyNear(transform.position, 18f) || EnemyAI.AwakeEnemyNear(at, 18f)) { UIMessageEvent.Warn("Someone's too close to sleep!"); return false; }
            StartCoroutine(HiddenSleep(hours, autosave, startLine, endLine));
            return true;
        }

        /// <summary>Chapter VI: a bed in the Pit (2026-11-06). Nobody is ever far enough away down there for the usual
        /// "enemies too close" check; the danger is being set on in his sleep, which the Pit decides (and wakes him for).</summary>
        /// <param name="quality">How much of the sleep's rest he gets (1 = a bed; the Pit's bare stone less, the user
        /// 2026-11-07): the tiredness taken off is scaled by it.</param>
        public bool SleepInPit(float hours, string startLine, string endLine, float quality = 1f)
        {
            if (!CanAct(out var why)) { UIMessageEvent.Warn(why); return false; }
            if (!CanSleep(out why)) { UIMessageEvent.Warn(why); return false; }
            if (!FedForSleep(hours, out why)) { UIMessageEvent.Warn(why); return false; }
            StartCoroutine(HiddenSleep(hours, false, startLine, endLine, quality));
            return true;
        }

        IEnumerator HiddenSleep(float hours, bool autosave, string startLine, string endLine, float quality = 1f)
        {
            yield return Begin(startLine);
            float before = SleepLeft;
            float tiredBefore = survival.Needs.Fatigue;
            yield return Nap(hours);
            if (quality < 0.999f) survival.Needs.SetFatigue(Mathf.Lerp(tiredBefore, survival.Needs.Fatigue, Mathf.Clamp01(quality)));
            float slept = Mathf.Max(0f, before - SleepLeft);
            var wm = Wildwood.WildwoodManager.Current;
            if (wm != null) wm.Slept(slept);
            yield return End(autosave, hours < FullRestHours - 0.001f ? NapLine(hours) : endLine);
        }

        // ---------------- camp tent (Chapter II) ----------------

        /// <summary>Hours from now until the clock reads <paramref name="targetHour"/> (at least one).</summary>
        /// <summary>Dusk to dawn (18:00–06:00): a bed then sleeps until dawn; otherwise until dusk.</summary>
        public static bool IsNightHour(float hour) => hour >= 18f || hour < 6f;

        public static float HoursUntil(float now, float targetHour) { float h = (targetHour - now + 24f) % 24f; return h < 1f ? h + 24f : h; }

        /// <summary>Sleep in the pitched tent: safe, rests you (health only 1 % an hour, as all sleep), saves, and the tent becomes where you wake after dying out here.</summary>
        public bool SleepInTent(Vector3 tentPosition, float hours, bool nap = false)
        {
            if (!CanAct(out var why)) { UIMessageEvent.Warn(why); return false; }
            if (!CanSleep(out why)) { UIMessageEvent.Warn(why); return false; }
            if (Coast.Chapter3Story.NoSleep) { UIMessageEvent.Warn(Coast.Chapter3Story.NoSleepLine); return false; }
            if (!FedForSleep(hours, out why)) { UIMessageEvent.Warn(why); return false; }
            if (EnemyAI.AwakeEnemyNear(transform.position, 18f) || EnemyAI.AwakeEnemyNear(tentPosition, 18f)) { UIMessageEvent.Warn("Enemies are too close!"); return false; }
            StartCoroutine(TentSleep(hours, nap));
            return true;
        }

        IEnumerator TentSleep(float hours, bool nap)
        {
            yield return Begin(nap ? "You crawl into the tent for a short sleep..." : "You crawl into the tent and pull the flap shut...");
            yield return nap ? Nap(hours) : SleepCore(hours, 0f);
            if (GameSession.Current != null) GameSession.Current.MarkCampCheckpoint();
            yield return End(true, nap ? NapLine(hours) : Coast.CoastManager.Current != null ? "You wake in your tent in the square, rested. Gulls, and the sea beyond the walls." : "You wake in your tent, rested. If the desert gets you, you'll wake here.");
        }

        /// <summary>The spare cot in the lighthouse lamp room (the keeper lets you, once you've met).</summary>
        public bool SleepInLighthouse(float hours, bool nap = false)
        {
            if (!CanAct(out var why)) { UIMessageEvent.Warn(why); return false; }
            if (!CanSleep(out why)) { UIMessageEvent.Warn(why); return false; }
            if (Coast.Chapter3Story.NoSleep) { UIMessageEvent.Warn(Coast.Chapter3Story.NoSleepLine); return false; }
            if (!FedForSleep(hours, out why)) { UIMessageEvent.Warn(why); return false; }
            if (EnemyAI.AwakeEnemyNear(transform.position, 18f)) { UIMessageEvent.Warn("Enemies are too close!"); return false; }
            StartCoroutine(LighthouseSleep(hours, nap));
            return true;
        }

        IEnumerator LighthouseSleep(float hours, bool nap)
        {
            yield return Begin("You stretch out on the keeper's spare cot. The lamp ticks and hums overhead...");
            yield return nap ? Nap(hours) : SleepCore(hours, 0f);
            yield return End(true, nap ? NapLine(hours) : "You wake in the lighthouse, rested. Tobias is muttering over his log.");
        }

        /// <summary>Chapter 0: his own bed at home (safe; saves).</summary>
        public bool SleepAtHome(float hours)
        {
            if (!CanAct(out var why)) { UIMessageEvent.Warn(why); return false; }
            if (!CanSleep(out why)) { UIMessageEvent.Warn(why); return false; }
            if (!FedForSleep(hours, out why)) { UIMessageEvent.Warn(why); return false; }
            if (EnemyAI.AwakeEnemyNear(transform.position, 18f)) { UIMessageEvent.Warn("Enemies are too close!"); return false; }
            StartCoroutine(HomeSleep(hours));
            return true;
        }

        IEnumerator HomeSleep(float hours)
        {
            yield return Begin("Your own bed. The forest ticks and sighs outside, same as every night...");
            yield return SleepCore(hours, 0f);
            yield return End(true, "Morning. The last one here, if you mean it.");
        }

        /// <summary>The guest bunk aboard the Kittiwake.</summary>
        /// <summary>Chapter IV: the tent on the galleon's deck (safe; saves).</summary>
        public bool SleepOnGalleon(float hours, bool nap = false)
        {
            if (!CanAct(out var why)) { UIMessageEvent.Warn(why); return false; }
            if (!CanSleep(out why)) { UIMessageEvent.Warn(why); return false; }
            if (!FedForSleep(hours, out why)) { UIMessageEvent.Warn(why); return false; }
            if (EnemyAI.AwakeEnemyNear(transform.position, 18f)) { UIMessageEvent.Warn("Enemies are too close!"); return false; }
            StartCoroutine(GalleonSleep(hours, nap));
            return true;
        }

        IEnumerator GalleonSleep(float hours, bool nap)
        {
            yield return Begin(nap ? "You crawl into the tent for a short sleep..." : "You crawl into the tent. The dead ship creaks around you...");
            float before = SleepLeft;
            yield return nap ? Nap(hours) : SleepCore(hours, 0f);
            // sleep mends the mind too: the full +40 for a full night, its share for a nap
            float slept = Mathf.Max(0f, before - SleepLeft);
            var sanity = GetComponent<HeroSanity>();
            if (sanity != null) sanity.Calm(HeroSanity.SleepCalm * Mathf.Clamp01(slept / FullRestHours));
            yield return End(true, nap ? NapLine(hours) : "You wake in the tent. Fog against the canvas, and the slow creak of a ship nobody steers.");
        }

        /// <summary>Sit and let the hours pass awake (hungry and tired as if you'd been up and about), then go on.</summary>
        public bool WaitFor(float hours, string startLine, string endLine)
        {
            if (!CanAct(out var why)) { UIMessageEvent.Warn(why); return false; }
            // awake, the hours burn food at the full rate: never wait into starvation either
            if (survival.Needs.SatietyAfter(survival.Needs.Satiety, RealSeconds(hours)) <= SurvivalNeeds.SleepFoodMargin) { UIMessageEvent.Warn(TooHungryToWaitLine); return false; }
            if (EnemyAI.AwakeEnemyNear(transform.position, 18f)) { UIMessageEvent.Warn("Enemies are too close!"); return false; }
            StartCoroutine(Waiting(hours, startLine, endLine));
            return true;
        }

        IEnumerator Waiting(float hours, string startLine, string endLine)
        {
            yield return Begin(startLine);
            var session = GameSession.Current;
            float seconds = session != null ? session.Clock.RealSecondsFor(hours) : hours * 37.5f;
            if (session != null) session.SkipHours(hours);
            survival.Needs.Tick(seconds, 1f, 1f);
            yield return End(false, endLine);
        }

        public bool SleepAboard(float hours, bool nap = false)
        {
            if (!CanAct(out var why)) { UIMessageEvent.Warn(why); return false; }
            if (!CanSleep(out why)) { UIMessageEvent.Warn(why); return false; }
            if (Voyage.VoyageManager.NoSleep) { UIMessageEvent.Warn(Voyage.VoyageManager.NoSleepLine); return false; }
            hours = Mathf.Min(hours, Voyage.VoyageManager.HoursUntilNoSleep);   // you wake before the fourth afternoon
            if (!FedForSleep(hours, out why)) { UIMessageEvent.Warn(why); return false; }
            if (EnemyAI.AwakeEnemyNear(transform.position, 18f)) { UIMessageEvent.Warn("Enemies are too close!"); return false; }
            StartCoroutine(AboardSleep(hours, nap));
            return true;
        }

        IEnumerator AboardSleep(float hours, bool nap)
        {
            yield return Begin("You climb into your bunk. The ship creaks and sways...");
            yield return nap ? Nap(hours) : SleepCore(hours, 0f);
            yield return End(true, nap ? NapLine(hours) : "You wake to the slap of water on the hull and the cook banging pans forward.");
        }

        // ---------------- time skips ----------------

        IEnumerator WorkThenSleep()
        {
            yield return Begin("Marta puts you to work in the kitchen...");
            SkipHours(Cfg.workHours, 1f);
            survival.Needs.SetFatigue(survival.Needs.Fatigue + Cfg.workFatigue);
            survival.Eat(Cfg.workMealHunger);
            yield return SleepCore(Cfg.sleepHours, 0f);
            yield return End(true, "Hard work, a bowl of stew and a bed. You wake up rested.");
        }

        IEnumerator SleepRoutine(float hours, float ambushChance, bool autosave, string message, System.Action woke = null)
        {
            yield return Begin(null);
            bool ambushed = Random.value < ambushChance;
            float before = SleepLeft;
            yield return SleepCore(hours, 0f);   // sleep always fills Energy to max (an ambush only hurts)
            // the galleon's hold: a night by a fire inside the salt circle mends the mind as the tent on deck does
            float slept = Mathf.Max(0f, before - SleepLeft);
            var sanity = GetComponent<HeroSanity>();
            if (sanity != null && HeroSanity.Active) sanity.Calm(HeroSanity.SleepCalm * Mathf.Clamp01(slept / FullRestHours));
            if (ambushed)
            {
                var hpPool = hero.Damageable.Health;   // never lethal (sleep no longer fills health first)
                hpPool.Drain(Mathf.Min(hpPool.Max * Cfg.ambushDamage, hpPool.Current - 1f));
                message = "Something bit you in your sleep! You wake up hurt.";
            }
            woke?.Invoke();
            yield return End(autosave, message);
        }

        IEnumerator Begin(string message)
        {
            IsBusy = true;
            survival.Paused = true;
            hero.Movement.Stop();
            hero.Movement.AcceptInput = false;
            if (TryGetComponent(out PlayerInteraction pi)) pi.Cancel();
            if (TryGetComponent(out PlayerCombat pc)) pc.ClearTarget();
            if (!string.IsNullOrEmpty(message)) UIMessageEvent.Show(message);
            EventBus.Publish(new FadeRequestEvent { dark = true });
            yield return new WaitForSeconds(1.2f);
        }

        /// <summary>A sleep of this many hours gives everything back; a shorter nap gives back its share.</summary>
        public const float FullRestHours = 8f;

        /// <summary>A short sleep: energy and mana come back in proportion to the hours slept, health 1 % an hour.</summary>
        IEnumerator Nap(float hours)
        {
            if (hours >= FullRestHours - 0.001f) { yield return SleepCore(hours, 0f); yield break; }
            hours = TakeSleep(hours);
            yield return PartialRest(hours);
        }

        static string NapLine(float hours) => "You wake after " + hours.ToString("0") + (hours < 1.5f ? " hour" : " hours") + ", a little rested.";

        IEnumerator SleepCore(float hours, float fatigueAfter)
        {
            float want = hours;
            hours = TakeSleep(hours);
            if (hours < want - 0.01f && hours < FullRestHours) { yield return PartialRest(hours); yield break; }   // woken by the daily limit
            SkipHours(hours, Cfg.sleepHungerRate);
            survival.Needs.SetFatigue(fatigueAfter);
            SleepMend(hours);
            hero.Mana.Fill();
            hero.Stamina.Fill();
            yield return null;
        }

        /// <summary>Health a night's sleep gives back, per hour slept, as a share of max health: everywhere in the game, sleep
        /// barely mends wounds (the user, 2026-11-07; a full night of 8 hours = 8 %). Potions, healing and the hero's own
        /// regeneration while awake do the rest.</summary>
        public const float SleepHealPerHour = 0.01f;

        void SleepMend(float hours)
        {
            if (!hero.IsAlive || hours <= 0f) return;
            var hp = hero.Damageable.Health;
            hp.Restore(hp.Max * SleepHealPerHour * hours);
        }

        // ---------------- at most 12 hours of sleep in any 24 ----------------

        /// <summary>No more than this many hours of sleep in any 24 hours of game time.</summary>
        public const float MaxSleepPerDay = 12f;
        const int SleepLogSize = 8;
        const string SleepAtKey = "sleep_end", SleepLenKey = "sleep_len";
        /// <summary>The last sleep was cut short by the daily limit (the wake-up line says so).</summary>
        bool cutShort;

        static double NowMinutes => GameSession.Current != null && GameSession.Current.Clock != null ? GameSession.Current.Clock.TotalMinutes : 0.0;

        /// <summary>Hours slept in the 24 hours before now (from the save's sleep log).</summary>
        public static float SleptLastDay()
        {
            var s = GameSession.Current;
            if (s == null) return 0f;
            double now = NowMinutes, from = now - 1440.0;
            double sum = 0;
            for (int i = 0; i < SleepLogSize; i++)
            {
                int end = s.Flags.Number(SleepAtKey + i, -1), len = s.Flags.Number(SleepLenKey + i, 0);
                if (end < 0 || len <= 0) continue;
                double a = System.Math.Max(end - len, from), b = System.Math.Min(end, now);
                if (b > a) sum += b - a;
            }
            return (float)(sum / 60.0);
        }

        /// <summary>Hours of sleep still allowed right now.</summary>
        public static float SleepLeft => Mathf.Max(0f, MaxSleepPerDay - SleptLastDay());

        public static bool CanSleep(out string reason)
        {
            reason = null;
            if (SleepLeft < 0.5f) reason = "You've already slept " + MaxSleepPerDay.ToString("0") + " hours today. You lie down, but sleep won't come.";
            return reason == null;
        }

        public const string TooHungryLine = "You're too hungry to sleep that long. Eat something first.";
        public const string TooHungryToWaitLine = "You're too hungry to wait that long. Eat something first.";

        /// <summary>
        /// Nobody starves in bed (2026-10-27): a sleep that would empty the food bar is refused before it starts.
        /// Counts only the hours the daily limit still allows; <paramref name="satiety"/> is the food at lying down
        /// (default: now; the kitchen work passes what's left after the shift and the stew).
        /// </summary>
        public bool FedForSleep(float hours, out string reason, float satiety = -1f)
        {
            reason = null;
            if (satiety < 0f) satiety = survival.Needs.Satiety;
            if (survival.Needs.StarvesInSleep(satiety, RealSeconds(Mathf.Min(hours, SleepLeft)), Cfg.sleepHungerRate)) reason = TooHungryLine;
            return reason == null;
        }

        static float RealSeconds(float hours) => GameSession.Current != null ? GameSession.Current.Clock.RealSecondsFor(hours) : hours * 37.5f;

        /// <summary>Clamps a sleep to what's still allowed and writes it into the log (the oldest entry goes).</summary>
        float TakeSleep(float hours)
        {
            float left = SleepLeft;
            cutShort = hours > left + 0.01f;
            hours = Mathf.Max(0f, Mathf.Min(hours, left));
            var s = GameSession.Current;
            if (s != null && hours > 0f)
            {
                int oldest = 0, oldestEnd = int.MaxValue;
                for (int i = 0; i < SleepLogSize; i++)
                {
                    int end = s.Flags.Number(SleepAtKey + i, -1);
                    if (end < oldestEnd) { oldestEnd = end; oldest = i; }
                }
                int startMin = (int)NowMinutes, len = Mathf.RoundToInt(hours * 60f);
                s.Flags.SetNumber(SleepAtKey + oldest, startMin + len);
                s.Flags.SetNumber(SleepLenKey + oldest, len);
            }
            return hours;
        }

        /// <summary>A short sleep: energy and mana back in proportion to the hours slept, health 1 % an hour (already taken from the allowance).</summary>
        IEnumerator PartialRest(float hours)
        {
            float k = Mathf.Clamp01(hours / FullRestHours);
            SkipHours(hours, Cfg.sleepHungerRate);
            survival.Needs.SetFatigue(Mathf.Max(0f, survival.Needs.Fatigue - k));
            if (hero.IsAlive)
            {
                SleepMend(hours);
                hero.Mana.Restore(hero.Mana.Max * k);
                hero.Stamina.Fill();
            }
            yield return null;
        }

        /// <summary>Jump the clock; hunger keeps dropping at <paramref name="hungerRate"/> of normal.</summary>
        void SkipHours(float hours, float hungerRate)
        {
            float seconds = RealSeconds(hours);
            if (GameSession.Current != null) GameSession.Current.SkipHours(hours);
            survival.Needs.Tick(seconds, hungerRate, 0f);
        }

        IEnumerator End(bool autosave, string message)
        {
            yield return new WaitForSeconds(0.6f);
            survival.Restore(survival.Needs.Satiety, survival.Needs.Fatigue);   // re-syncs penalties and warnings
            survival.Paused = false;
            IsBusy = false;
            EventBus.Publish(new FadeRequestEvent { dark = false });
            if (survival.Needs.Starved) { UIMessageEvent.Warn("You starved in your sleep."); hero.Damageable.Kill(); yield break; }
            if (!hero.IsAlive) yield break;
            hero.Movement.AcceptInput = true;
            bool saved = autosave && GameSession.Current != null && GameSession.Current.SaveGame();
            if (cutShort) { cutShort = false; message = "You wake early — " + MaxSleepPerDay.ToString("0") + " hours of sleep in a day is all you can manage."; }
            UIMessageEvent.Show(saved ? message + " Game saved." : message);
        }
    }
}
