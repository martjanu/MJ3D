using UnityEngine;

namespace Ashvale.Mountain
{
    /// <summary>A lantern's or a fire's light that breathes; a fire (a brazier, a hearth) also crackles.</summary>
    public class LampFlicker : MonoBehaviour
    {
        public Light lamp;
        public bool fire;
        float baseIntensity, seed;

        void Start()
        {
            if (lamp == null) lamp = GetComponentInChildren<Light>();
            baseIntensity = lamp != null ? lamp.intensity : 1f;
            seed = Random.value * 10f;
            if (fire) Audio.FireSound.Add(gameObject, Audio.FireSound.Size.Brazier);
        }

        void Update()
        {
            if (lamp == null) return;
            float n = Mathf.PerlinNoise(Time.time * (fire ? 5f : 1.5f), seed);
            lamp.intensity = baseIntensity * (fire ? 0.75f + n * 0.5f : 0.9f + n * 0.15f);
        }
    }
}
