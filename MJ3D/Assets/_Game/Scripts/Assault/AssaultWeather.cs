using Ashvale.Player;
using UnityEngine;

namespace Ashvale.Assault
{
    /// <summary>
    /// The assault's rain (design §5): it starts at dusk on day 3 and gets heavier into the night. Drives
    /// <see cref="AssaultRain.Amount"/> toward <see cref="target"/>, falls around the hero (the same streaks and splash
    /// rings as Saltreach's storms), and the rain's sound over everything while it falls.
    /// </summary>
    public class AssaultWeather : MonoBehaviour
    {
        /// <summary>How hard it should rain here (the scene sets it: 0 the shore by day, 0.8 the missions, 1 the wardens).</summary>
        public float target;
        public float riseSeconds = 6f;

        ParticleSystem rain, splash;

        void Start() => VFX.RainParticles.Build(transform, out rain, out splash);

        void OnDisable() { AssaultRain.Amount = 0f; Audio.AudioDirector.AmbienceOverride = null; }

        void Update()
        {
            AssaultRain.Amount = Mathf.MoveTowards(AssaultRain.Amount, target, Time.deltaTime / Mathf.Max(0.1f, riseSeconds));
            var h = Hero.Current;
            var cam = Camera.main;
            Vector3 around = h != null ? h.transform.position : cam != null ? cam.transform.position : transform.position;
            bool under = h != null && h.transform.position.y < -10f;   // the sewer: the rain is above (heard, not seen)
            if (rain != null) VFX.RainParticles.Drive(rain, splash, under ? 0f : AssaultRain.Amount, around);
            Audio.AudioDirector.AmbienceOverride = AssaultRain.Amount > 0.15f ? Audio.AmbienceKind.Rain : (Audio.AmbienceKind?)null;
        }
    }
}
