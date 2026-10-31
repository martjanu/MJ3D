using Ashvale.Player;
using UnityEngine;

namespace Ashvale.Assault
{
    /// <summary>
    /// The flooding tunnel (the hero's stage 2, design §15): the water rises from <see cref="low"/> toward
    /// <see cref="high"/> (faster in the rain); while it's up to his chin a breath bar runs down, and empty, he drowns.
    /// <see cref="Rising"/> on and off from the mission; <see cref="ResetWater"/> for a restart.
    /// </summary>
    public class RisingWater : MonoBehaviour
    {
        public float low = -0.3f, high = 1.6f, secondsToChin = 60f, breathSeconds = 18f;
        public bool Rising { get; set; }
        public float Breath01 => breath / breathSeconds;
        public bool AtChin { get; private set; }

        float breath;
        Vector3 start;

        void Awake() { start = transform.localPosition; breath = breathSeconds; }

        public void ResetWater() { transform.localPosition = new Vector3(start.x, low, start.z); breath = breathSeconds; Rising = false; AtChin = false; }

        void Update()
        {
            if (!Rising) return;
            var p = transform.localPosition;
            float rate = (high - low) / Mathf.Max(1f, secondsToChin) * (1f + 0.5f * AssaultRain.Amount);
            p.y = Mathf.MoveTowards(p.y, high, rate * Time.deltaTime);
            transform.localPosition = p;
            var hero = Hero.Current;
            if (hero == null || !hero.IsAlive) return;
            AtChin = transform.position.y > hero.transform.position.y + 1.3f;
            if (!AtChin) { breath = Mathf.MoveTowards(breath, breathSeconds, Time.deltaTime * 4f); return; }
            breath -= Time.deltaTime;
            if (breath <= 0f) { hero.Damageable.Invulnerable = false; hero.Damageable.Kill(); }
        }
    }
}
