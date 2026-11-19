using Ashvale.Player;
using UnityEngine;

namespace Ashvale.Mountain
{
    /// <summary>
    /// Feeling the way in the dark (Chapter VIII; the user, 2026-11-19: "in the dark the hero must be very slow if no
    /// light is lit"). In the old mine, and on the mountain by night outside Emberfall, a hero with no lit light in his
    /// hand or on his head (and no fire beside him, no safe camp) walks at <see cref="Factor"/> of his pace.
    /// </summary>
    public static class DarkSlow
    {
        public const float Factor = 0.5f;

        static float nextLook, cached = 1f;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { nextLook = 0f; cached = 1f; }

        /// <summary>Movement multiplier (1 = none).</summary>
        public static float Slow
        {
            get
            {
                if (Time.time < nextLook) return cached;
                nextLook = Time.time + 0.25f;
                cached = Dark(Hero.Current) ? Factor : 1f;
                return cached;
            }
        }

        /// <summary>A light he carries that burns: a torch, or a lamp with oil in it.</summary>
        public static bool HasLight(Hero hero)
        {
            var inv = hero != null ? hero.GetComponent<HeroInventory>() : null;
            var it = inv != null ? inv.CarriedLight : null;
            return it != null && (!it.Definition.Breakable || it.Durability > 0f);
        }

        /// <summary>Is he in the dark without a light (where it matters)?</summary>
        public static bool Dark(Hero hero)
        {
            if (hero == null || !hero.IsAlive || Cinematics.Cutscene.Active || HasLight(hero) || hero.InSafeZone) return false;
            var dm = Dungeon.DungeonManager.Current;
            if (dm != null && dm.IsMine) return WarmthSource.Heat(hero.transform.position) <= 0f;   // a fire lights the drift round it
            var c = MountainClimate.Current;
            var s = World.GameSession.Current;
            if (c == null || s == null || s.Clock == null || !s.Clock.IsNight) return false;
            return !GreyspineManager.InsideEmberfall && !c.ByFire;
        }

        /// <summary>The pure rule, for tests.</summary>
        public static float For(bool dark) => dark ? Factor : 1f;
    }
}
