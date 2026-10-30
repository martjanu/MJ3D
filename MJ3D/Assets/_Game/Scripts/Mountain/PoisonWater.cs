using Ashvale.Core;
using Ashvale.Player;
using UnityEngine;

namespace Ashvale.Mountain
{
    /// <summary>
    /// A pool of the mine's poisoned water (Chapter VIII, level 4, "the poisoned lakes"): the crystal's runoff, violet and
    /// still. Wading it soaks you like any water (its <see cref="Wildwood.WildwoodWater"/>), and the poison gets in
    /// through the skin while you stand in it. The gas mask doesn't help here; staying out does.
    /// </summary>
    public class PoisonWater : MonoBehaviour
    {
        public float radius = 4f;
        public float poisonPerSecond = 10f;

        float nextTick;
        bool warned;

        void Update()
        {
            var hero = Hero.Current;
            if (hero == null || !hero.IsAlive || Time.time < nextTick) return;
            Vector3 d = hero.transform.position - transform.position;
            if (Mathf.Abs(d.y) > 1.5f || new Vector2(d.x, d.z).magnitude > radius) return;
            nextTick = Time.time + 0.5f;
            if (!warned) { warned = true; UIMessageEvent.Warn("The water stings like nettles and smells of metal. It's poisoned — get out of it!"); }
            if (hero.TryGetComponent(out Combat.StatusEffects fx)) fx.ApplyPoison(poisonPerSecond, 3f, gameObject);
        }
    }
}
