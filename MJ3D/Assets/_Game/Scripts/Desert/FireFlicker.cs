using UnityEngine;

namespace Ashvale.Desert
{
    /// <summary>A small camp fire: the light and the embers breathe.</summary>
    public class FireFlicker : MonoBehaviour
    {
        public Light fireLight;
        Vector3 baseScale;
        void Start() { baseScale = transform.localScale; Audio.FireSound.Add(gameObject, Audio.FireSound.Size.Brazier); }   // and you can hear it
        void Update()
        {
            float n = Mathf.PerlinNoise(Time.time * 4f, 0.37f);
            if (fireLight != null) fireLight.intensity = 1.4f + n * 0.9f;
            transform.localScale = baseScale * (0.9f + n * 0.25f);
        }
    }
}
