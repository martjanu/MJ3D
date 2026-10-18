using Ashvale.Combat;
using Ashvale.Core;
using Ashvale.Interaction;
using Ashvale.Player;
using UnityEngine;

namespace Ashvale.Dungeon
{
    /// <summary>
    /// Campfire safe zone: while the hero is close and no living enemy is near, HP/mana/stamina regenerate
    /// much faster. (Cooking, sleeping and teleporting arrive with the town and survival step.)
    /// </summary>
    public class SafeZone : MonoBehaviour
    {
        public float radius = 5f;
        public float enemyCheckRadius = 12f;
        public float regenMultiplier = 4f;

        bool active;

        /// <summary>The hero is by this fire and no enemy is near (teleport scrolls work).</summary>
        public bool HeroResting => active;
        float nextCheck;
        bool enemiesNear;

        void Update()
        {
            var hero = Hero.Current;
            if (hero == null) return;
            bool inside = hero.IsAlive && PlayerInteraction.Distance(hero.transform.position, transform.position) <= radius;
            if (inside && Time.time >= nextCheck)
            {
                nextCheck = Time.time + 0.5f;
                enemiesNear = false;
                foreach (var e in AI.EnemyAI.All)
                    if (e.Damageable.IsAlive && PlayerInteraction.Distance(e.transform.position, transform.position) <= enemyCheckRadius) { enemiesNear = true; break; }
            }
            bool want = inside && !enemiesNear;
            if (want == active) return;
            active = want;
            hero.RegenMultiplier = active ? regenMultiplier : 1f;
            hero.InSafeZone = active;
            if (active) UIMessageEvent.Show("Safe zone: you recover faster by the fire", new Color(1f, 0.8f, 0.45f));
            else if (inside && enemiesNear) UIMessageEvent.Warn("Enemies nearby: you can't rest");
        }

        void OnDisable()
        {
            if (active && Hero.Current != null) { Hero.Current.RegenMultiplier = 1f; Hero.Current.InSafeZone = false; }
            active = false;
        }
    }
}
