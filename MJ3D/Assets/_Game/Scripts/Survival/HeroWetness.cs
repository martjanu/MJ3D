using Ashvale.Mountain;
using Ashvale.Player;
using UnityEngine;

namespace Ashvale.Survival
{
    /// <summary>
    /// Chapter VIII: how wet the hero is, 0 dry .. 1 soaked (<see cref="MountainWeather.WetStep"/>). Wading soaks him
    /// (falling snow doesn't wet him), a fire dries him fast and a roof slowly. While wet the cold works harder
    /// (<see cref="HeroDesertNeeds"/> reads <see cref="Value"/>). Only in the mountains.
    /// </summary>
    [RequireComponent(typeof(Hero))]
    public class HeroWetness : MonoBehaviour
    {
        public float Value { get; private set; }
        public static bool Active => MountainClimate.Current != null || Mountain.CavesManager.Current != null || (Dungeon.DungeonManager.Current != null && Dungeon.DungeonManager.Current.IsMine);

        Hero hero;
        int warned;

        void Awake() => hero = GetComponent<Hero>();

        /// <summary>Soak him at once (falling into water, thin ice breaking).</summary>
        public void Soak(float amount) => Value = Mathf.Clamp01(Value + amount);
        public void Restore(float value) => Value = Mathf.Clamp01(value);

        void Update()
        {
            var c = MountainClimate.Current;
            var mine = Dungeon.DungeonManager.Current != null && Dungeon.DungeonManager.Current.IsMine ? Dungeon.DungeonManager.Current : null;
            bool caves = Mountain.CavesManager.Current != null;   // the caves under the mine: the river soaks him too (2026-11-19)
            if ((c == null && mine == null && !caves) || !hero.IsAlive) { Value = 0f; warned = 0; return; }
            bool water = Wildwood.WildwoodWater.HeroIn;
            if (c != null) Value = MountainWeather.WetStep(Value, Time.deltaTime, water, MountainClimate.Sheltered ? Snowfall.Clear : c.Snow, c.FireHeat, MountainClimate.Sheltered);   // (he dries faster the nearer the fire)
            else Value = MountainWeather.WetStep(Value, Time.deltaTime, caves && water, Snowfall.Clear, hero.InSafeZone ? 1f : WarmthSource.Heat(transform.position), false);   // the mine: a trap's water dries by a fire
            int w = Value >= 0.7f ? 2 : Value >= 0.3f ? 1 : 0;
            if (w > warned) Core.UIMessageEvent.Warn(w == 2 ? "You're soaked to the skin. Get to a fire, fast!" : "You're wet. The cold will bite harder until you dry off.");
            if (w < warned && w == 0 && (c != null ? c.ByFire : hero.InSafeZone)) Core.UIMessageEvent.Warn("You're dry again.");
            warned = w;
        }
    }
}
