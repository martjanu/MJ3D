using UnityEngine;

namespace Ashvale.VFX
{
    /// <summary>Fades and removes one spell-look light (only <see cref="SpellLooks"/> makes these, at run time).</summary>
    public class FadeLight : MonoBehaviour
    {
        Light li; float start, seconds, t;
        public void Begin(float intensity, float s) { li = GetComponent<Light>(); start = intensity; seconds = Mathf.Max(0.05f, s); }
        void Update()
        {
            t += Time.deltaTime;
            if (li != null) li.intensity = start * Mathf.Clamp01(1f - t / seconds);
            if (t >= seconds) Destroy(gameObject);
        }
    }
}
