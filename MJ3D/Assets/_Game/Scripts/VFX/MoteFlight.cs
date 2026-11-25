using UnityEngine;

namespace Ashvale.VFX
{
    /// <summary>Carries a spell look's mote from one point to another (only <see cref="SpellLooks"/> makes these, at run time).</summary>
    public class MoteFlight : MonoBehaviour
    {
        Vector3 from, to; float seconds, sway, t; System.Action done;
        public void Begin(Vector3 a, Vector3 b, float s, float swayAmount, System.Action onDone = null) { from = a; to = b; seconds = Mathf.Max(0.05f, s); sway = swayAmount; done = onDone; }
        void Update()
        {
            t += Time.deltaTime;
            float k = Mathf.Clamp01(t / seconds);
            Vector3 side = Vector3.Cross(to - from, Vector3.up).normalized;
            transform.position = Vector3.Lerp(from, to, k) + side * Mathf.Sin(k * Mathf.PI * 2f) * sway * (1f - k) + Vector3.up * Mathf.Sin(k * Mathf.PI) * sway * 0.5f;
            if (t >= seconds)
            {
                done?.Invoke(); done = null;
                foreach (Transform c in transform) c.SetParent(null, true);   // the particles finish where it landed
                Destroy(gameObject);
            }
        }
    }
}
