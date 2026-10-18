using Ashvale.Player;
using UnityEngine;

namespace Ashvale.Dungeon
{
    /// <summary>A patch of spider web on the arena floor: standing in it slows the hero (enemies are used to it).</summary>
    public class WebPatch : MonoBehaviour
    {
        [SerializeField] float radius = 1.4f;
        [SerializeField, Range(0.2f, 1f)] float slowFactor = 0.55f;
        float nextCheck;

        public void Configure(float patchRadius, float slow) { radius = patchRadius; slowFactor = slow; }

        void Update()
        {
            if (Time.time < nextCheck) return;
            nextCheck = Time.time + 0.25f;
            var hero = Hero.Current;
            if (hero == null || !hero.IsAlive) return;
            if (Interaction.PlayerInteraction.Distance(hero.transform.position, transform.position) <= radius)
                hero.Status.ApplySlow(slowFactor, 0.4f);
        }
    }
}
