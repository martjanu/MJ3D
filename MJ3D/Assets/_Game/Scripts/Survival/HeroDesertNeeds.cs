using Ashvale.Combat;
using Ashvale.Core;
using Ashvale.Desert;
using Ashvale.Items;
using Ashvale.Player;
using Ashvale.Stats;
using UnityEngine;

namespace Ashvale.Survival
{
    /// <summary>
    /// Chapter II survival on the hero: body temperature (-1 freezing .. 0 fine .. +1 overheating) drifts toward the
    /// desert's ambient temperature, slowed by heat / cold protection from worn clothes and carried travel gear;
    /// at 90 % either way the hero slows down and loses health, at 100 % they pass out and die. Water drains in
    /// the desert (faster when hot); empty = losing health. The village is always comfortable, and drinking or
    /// cactus pulp cool you down. Only active while a desert climate exists (the Sunscar, later its temple and canyon).
    /// Chapter VIII uses the cold side the same way in the mountains (<see cref="Mountain.MountainClimate"/>): the air
    /// from the altitude and the weather, and wetness (<see cref="HeroWetness"/>) makes the cold colder and faster.
    /// </summary>
    [RequireComponent(typeof(Hero))]
    public class HeroDesertNeeds : MonoBehaviour
    {
        [Tooltip("Real seconds for the body to go from comfortable to the limit in the worst weather, unprotected.")]
        public float secondsToLimit = 200f;
        [Tooltip("Real seconds from full water to empty in mild weather.")]
        public float secondsFullToDry = 600f;
        public const float Danger = 0.9f;

        public float BodyTemp { get; private set; }
        public float Water { get; private set; } = 1f;
        public bool Active => DesertClimate.Current != null || OverrideAmbient.HasValue || ThirstOnly || Mountain.MountainClimate.Current != null;
        /// <summary>Chapter III (the coast): no heat or cold, only thirst, at about half the desert rate. Set by the coast scene.</summary>
        public static bool ThirstOnly { get; set; }
        /// <summary>While true (the safe square) thirst doesn't drain in thirst-only mode.</summary>
        public static bool Sheltered { get; set; }
        /// <summary>True while only thirst matters (no temperature gauge).</summary>
        public bool TemperatureMatters => !ThirstOnly || DesertClimate.Current != null || OverrideAmbient.HasValue || Mountain.MountainClimate.Current != null;
        /// <summary>Indoor areas set their own ambient (temple warm, canyon cold). Null = the desert decides.</summary>
        public static float? OverrideAmbient { get; set; }

        Hero hero;
        readonly object slowSource = new object();
        bool slowApplied;
        int warnHeat, warnCold, warnWater;
        bool warnedWrap;
        /// <summary>How much worn cold-weather gear is cooking the hero in daytime heat (0 = none).</summary>
        public float Overheating { get; private set; }
        float hurtTick;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { OverrideAmbient = null; ThirstOnly = false; Sheltered = false; }

        void Awake() { hero = GetComponent<Hero>(); UI.TemperatureVignette.Ensure(); }

        /// <summary>Cold protection from gear actually worn (not carried).</summary>
        float WornWarmth()
        {
            var inv = GetComponent<HeroInventory>();
            if (inv == null) return 0f;
            float w = 0f;
            for (int i = 0; i < Equipment.SlotCount; i++) { var it = inv.Gear[(WornSlot)i]; if (it != null) w += it.Definition.coldProtection; }
            return w;
        }

        /// <summary>
        /// He lies out cold for <paramref name="realSeconds"/> (the game time of a faint, told in real seconds) in the
        /// mountains or the mine (the user, 2026-11-17: "while you're passed out the cold rises as much as it would have
        /// in that time and takes your health; if you live you wake and can still save yourself, otherwise you die"):
        /// the cold builds on him second by second as it would have, held back only as long as the fire beside him still
        /// burns; at the danger line it takes his health. False if it killed him. Under a warm roof it does nothing.
        /// </summary>
        public bool SleepInCold(float realSeconds)
        {
            var mountain = Mountain.MountainClimate.Current;
            var dm = Dungeon.DungeonManager.Current;
            bool mine = mountain == null && dm != null && dm.IsMine;
            if ((mountain == null && !mine) || OverrideAmbient.HasValue && !mine) return true;
            if (mountain != null && Mountain.MountainClimate.Sheltered && !Mountain.MountainClimate.ColdRoof) return true;
            float air = mine ? Survival.MountainWeather.MineCelsiusAt(dm.CurrentFloor) : mountain.Celsius;
            float heat0 = mine ? (hero.InSafeZone ? 1f : Mountain.WarmthSource.Heat(transform.position)) : mountain.FireHeat;
            float fireLeft = heat0 > 0f ? (hero.InSafeZone ? float.MaxValue : FireLeftAt(transform.position)) : 0f;
            TryGetComponent(out HeroWetness wetness);
            float cold = Mathf.Max(0f, -BodyTemp);
            for (float t = 0f; t < realSeconds; t += 1f)
            {
                float heat = t < fireLeft ? heat0 : 0f;
                float wet = 0f;
                if (wetness != null) { wetness.Restore(Survival.MountainWeather.WetStep(wetness.Value, 1f, false, Snowfall.Clear, heat, false)); wet = wetness.Value; }
                cold = Survival.MountainWeather.ColdStep(cold, 1f, air, Protection(false), wet, heat);
                BodyTemp = -cold;
                float hurt = (cold >= Danger ? 0.03f : 0f) + (Water <= 0f ? 0.02f : 0f);
                if (hurt > 0f) hero.Damageable.Suffer(hero.Damageable.Health.Max * hurt, false);
                if (cold >= 0.999f && hero.IsAlive) { BodyTemp = 0f; hero.Damageable.Kill(); }
                if (!hero.IsAlive) return false;
            }
            return true;
        }

        /// <summary>How much longer (real seconds) the fire warming this spot will burn: his own fire as long as its wood
        /// lasts, a brazier on his wood as long as that, a kept brazier the rest of the night, the guest hall's hearth as
        /// long as its wood.</summary>
        static float FireLeftAt(Vector3 p)
        {
            float best = 0f;
            foreach (var f in Object.FindObjectsByType<Mountain.MadeCampfire>(FindObjectsSortMode.None))
                if (f != null && (f.transform.position - p).sqrMagnitude < 36f) best = Mathf.Max(best, f.SecondsLeft);
            foreach (var b in Object.FindObjectsByType<Mountain.VillageBrazier>(FindObjectsSortMode.None))
                if (b != null && b.Lit && (b.transform.position - p).sqrMagnitude < 36f) best = Mathf.Max(best, b.HoursLeft * 60f / Mathf.Max(0.01f, World.GameSession.Current != null ? World.GameSession.Current.Clock.MinutesPerSecond : 1.6f));
            var gh = Mountain.GuestHearth.Current;
            if (gh != null && gh.Lit && (gh.transform.position - p).sqrMagnitude < 64f) best = Mathf.Max(best, gh.SecondsLeft);
            return best;
        }

        public void Restore(float bodyTemp, float water) { BodyTemp = Mathf.Clamp(bodyTemp, -1f, 1f); Water = Mathf.Clamp01(water); warnHeat = warnCold = warnWater = 0; }

        /// <summary>Protection from heat (positive ambient) or cold (negative), 0..0.9.</summary>
        public float Protection(bool heat)
        {
            var inv = GetComponent<HeroInventory>();
            if (inv == null) return 0f;
            float p = 0f;
            for (int i = 0; i < Equipment.SlotCount; i++)
            {
                var it = inv.Gear[(WornSlot)i];
                if (it != null) p += heat ? it.Definition.heatProtection : it.Definition.coldProtection;
            }
            var seen = new System.Collections.Generic.HashSet<ItemDefinition>();
            for (int i = 0; i < inv.Bag.Capacity; i++)
            {
                var it = inv.Bag[i];
                if (it == null || !it.Definition.travelGear || !seen.Add(it.Definition)) continue;   // one of each kind counts
                p += heat ? it.Definition.heatProtection : it.Definition.coldProtection;
            }
            return Mathf.Clamp(p, 0f, 0.9f);
        }

        void Update()
        {
            if (SurvivalNeeds.Paused && hero.IsAlive) return;   // Chapter XI's night of the assault: thirst stands still
            if (!Active || !hero.IsAlive) { if (slowApplied) { hero.Stats.RemoveModifiersFrom(slowSource); slowApplied = false; } return; }
            var climate = DesertClimate.Current;
            var mountain = Mountain.MountainClimate.Current;
            float ambient = OverrideAmbient ?? (climate != null ? climate.Ambient : mountain != null ? mountain.Ambient : 0f);
            bool village = (climate != null && climate.InVillage || mountain != null && Mountain.MountainClimate.Sheltered && !Mountain.MountainClimate.ColdRoof) && !OverrideAmbient.HasValue;   // (a roof with a dead hearth is still cold)
            float wet = (mountain != null || Dungeon.DungeonManager.Current != null && Dungeon.DungeonManager.Current.IsMine) && TryGetComponent(out HeroWetness wetness) ? wetness.Value : 0f;   // (the mine's traps soak him too)
            float dt = Time.deltaTime * Core.GameSpeed.Factor;   // as fast as the clock runs (2026-11-07)
            var survival = GetComponent<HeroSurvival>();
            if (survival != null && (survival.Paused || survival.IsUnconscious)) return;
            if (!TemperatureMatters) { ThirstUpdate(dt); return; }

            // body temperature
            float target = ambient * (1f - Protection(ambient > 0f));   // the village shades you by day, but its nights are cold too
            float rate = village ? 1f / 15f : 1f / Mathf.Max(10f, secondsToLimit);
            // the mountains, out of doors: the cold has no limit to stop at. It builds as fast as the air is cold, slower in
            // warm clothes, faster wet, all the way to freezing; only a fire, a roof or mild air takes it off (2026-11-17)
            bool mountainCold = mountain != null && !village && !OverrideAmbient.HasValue;
            // the old mine keeps the same rule in its own, milder air (out of the wind: a hat and mittens are enough), and
            // its safe corners and fires warm him
            var dungeon = Dungeon.DungeonManager.Current;
            bool mineCold = !mountainCold && dungeon != null && dungeon.IsMine;
            if (mountainCold || mineCold)
            {
                Overheating = 0f;
                float air = mineCold ? Survival.MountainWeather.MineCelsiusAt(dungeon.CurrentFloor) : mountain.Celsius;   // (colder the deeper)
                // (a fire's heat falls off with the distance from it; a safe corner's own fire is all round him)
                float fire = mineCold ? (hero.InSafeZone ? 1f : Mountain.WarmthSource.Heat(transform.position)) : mountain.FireHeat;
                BodyTemp = BodyTemp > 0f ? Mathf.MoveTowards(BodyTemp, 0f, rate * dt * 1.5f)
                                         : -Survival.MountainWeather.ColdStep(-BodyTemp, dt, air, Protection(false), wet, fire);
            }
            else
            {
            // warm night gear (the wool wrap...) worn in the heat of the day: you cook inside it
            Overheating = ambient > 0.15f && !village ? WornWarmth() : 0f;
            if (Overheating > 0f)
            {
                target = Mathf.Min(1f, target + Overheating * 1.4f);
                rate *= 1f + Overheating * 5f;
                if (!warnedWrap && BodyTemp > 0.3f) { warnedWrap = true; UIMessageEvent.Warn("You're roasting inside your night wraps! Take the warm gear off by day."); }
            }
            else if (BodyTemp < 0.2f) warnedWrap = false;
            bool otherSide = Mathf.Abs(BodyTemp) > 0.02f && Mathf.Abs(target) > 0.02f && Mathf.Sign(target) != Mathf.Sign(BodyTemp);
            if (otherSide && !village)
                BodyTemp = Mathf.MoveTowards(BodyTemp, 0f, rate * dt * 1.5f);   // a frozen body warms (or a cooked one cools) slowly, even in a hot temple
            else if (Mathf.Abs(target) > Mathf.Abs(BodyTemp)) BodyTemp = Mathf.MoveTowards(BodyTemp, target, rate * dt * Mathf.Max(0.25f, Mathf.Abs(target - BodyTemp)) * 2f);
            else BodyTemp = Mathf.MoveTowards(BodyTemp, target, rate * dt * (village ? 3f : 1.5f));   // recovering takes a while outside the village
            }

            // water: drains outside the village, faster in the heat
            if (!village) Water = Mathf.Max(0f, Water - dt / Mathf.Max(30f, secondsFullToDry) * (1f + Mathf.Max(0f, BodyTemp) * 1.5f));

            bool danger = Mathf.Abs(BodyTemp) >= Danger;
            if (danger != slowApplied)
            {
                slowApplied = danger;
                if (danger) hero.Stats.AddModifier(new StatModifier(Stat.MoveSpeed, 0f, -0.3f, slowSource));
                else hero.Stats.RemoveModifiersFrom(slowSource);
            }
            hurtTick -= dt;
            if (hurtTick <= 0f)
            {
                hurtTick = 1f;
                // (a hurt each second, heard and seen, the user 2026-11-17; and a death when it empties him: it used to
                // leave him standing at 0 HP)
                float hurt = (danger ? 0.03f : 0f) + (Water <= 0f ? 0.02f : 0f);
                if (hurt > 0f) hero.Damageable.Suffer(hero.Damageable.Health.Max * hurt);
                if (!hero.Damageable.IsAlive) return;
            }
            if (Mathf.Abs(BodyTemp) >= 0.999f)
            {
                UIMessageEvent.Warn(BodyTemp > 0f ? "You collapse from heatstroke..." : "You freeze where you stand...");
                hero.Damageable.Kill();
                BodyTemp = 0f;
                return;
            }
            Warnings();
        }

        void ThirstUpdate(float dt)
        {
            BodyTemp = 0f; Overheating = 0f;
            if (slowApplied) { hero.Stats.RemoveModifiersFrom(slowSource); slowApplied = false; }
            if (!Sheltered) Water = Mathf.Max(0f, Water - dt / Mathf.Max(30f, secondsFullToDry * 2f));
            hurtTick -= dt;
            if (hurtTick <= 0f)
            {
                hurtTick = 1f;
                if (Water <= 0f) hero.Damageable.Suffer(hero.Damageable.Health.Max * 0.02f);
                if (!hero.Damageable.IsAlive) return;
            }
            int w = Water <= 0f ? 2 : Water < 0.25f ? 1 : 0;
            if (w > warnWater) UIMessageEvent.Warn(w == 2 ? "You're dying of thirst!" : "You're thirsty. Drink something.");
            warnWater = w;
        }

        void Warnings()
        {
            int h = BodyTemp >= Danger ? 2 : BodyTemp >= 0.6f ? 1 : 0;
            if (h > warnHeat) UIMessageEvent.Warn(h == 2 ? "Heatstroke! Find shade, water or the night — now!" : "The heat is getting to you. Drink, or rest in the village.");
            warnHeat = h;
            int c = BodyTemp <= -Danger ? 2 : BodyTemp <= -0.6f ? 1 : 0;
            if (c > warnCold) UIMessageEvent.Warn(c == 2 ? "You're freezing! Get warm or you won't wake up!" : "The cold bites. Warm clothes or a fire would help.");
            warnCold = c;
            int w = Water <= 0f ? 2 : Water < 0.25f ? 1 : 0;
            if (w > warnWater) UIMessageEvent.Warn(w == 2 ? "You're dying of thirst!" : "You're thirsty. Drink something.");
            warnWater = w;
        }

        public void Drink(float amount) { Water = Mathf.Clamp01(Water + amount); if (Water > 0.3f) warnWater = 0; }
        public void ChangeTemperature(float delta) { BodyTemp = Mathf.Clamp(BodyTemp + delta, -1f, 1f); }
    }
}
