using Ashvale.Player;
using UnityEngine;

namespace Ashvale.World
{
    /// <summary>
    /// At night names don't carry: a name plate over someone, or an enemy's name and health bar, shows only within
    /// reach of your light (a little further than its glow), or a few steps without one. By day nothing changes, except
    /// underground: the dungeons and the caves are dark at every hour (the user, 2026-11-26: "in the dark the monsters'
    /// health bars must not show").
    /// </summary>
    public static class NightNames
    {
        /// <summary>Without a light, how close you must be to make out a name at night.</summary>
        public const float Unlit = 6f;
        static int frame = -1;
        static float cached;

        /// <summary>How far names can be seen right now (metres from the hero); 0 = no limit (daytime).</summary>
        public static float Range
        {
            get
            {
                if (frame == Time.frameCount) return cached;
                frame = Time.frameCount;
                cached = Compute();
                return cached;
            }
        }

        static float Compute()
        {
            var s = GameSession.Current;
            if (s == null || s.Clock == null) return 0f;
            bool night;
            if (Dungeon.DungeonManager.Current != null || Mountain.CavesManager.Current != null) night = true;   // underground
            else if (Ghost.GhostShipManager.Current != null) night = Ghost.GhostShipManager.Current.Darkness > 0.5f;
            else if (Coast.CoastManager.Current != null) night = Coast.CoastTime.IsDark(s.Clock.Hour);
            else night = s.Clock.IsNight;
            if (!night) return 0f;
            var hero = Hero.Current;
            var hl = hero != null ? hero.GetComponent<HeroLight>() : null;
            float lit = hl != null && hl.HasLight ? hl.LitRange : 0f;
            return Mathf.Max(Unlit, lit * 1.1f);
        }

        /// <summary>Can a name at this spot be seen from where the hero stands?</summary>
        public static bool Visible(Vector3 at)
        {
            float r = Range;
            if (r <= 0f) return true;
            var hero = Hero.Current;
            if (hero == null) return true;
            Vector3 d = at - hero.transform.position; d.y = 0f;
            return d.sqrMagnitude <= r * r;
        }
    }
}
