using Ashvale.Player;
using UnityEngine;

namespace Ashvale.Canopy
{
    /// <summary>
    /// A rope bridge between two decks: it swings with the wind (harder as it blows harder, see
    /// <see cref="CanopyWeather.Wind"/>), creaks now and then, and in strong wind slows the hero walking on it.
    /// The swing is a small roll about the bridge's long axis; the walkable NavMesh stays where it was baked.
    /// </summary>
    public class BridgeSway : MonoBehaviour
    {
        /// <summary>The hero's walking speed on a bridge (1 off the bridges or in calm air; 0.65 in a gale).</summary>
        public static float Slow { get; private set; } = 1f;
        static BridgeSway heroOn;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { Slow = 1f; heroOn = null; }

        Quaternion rest;
        Vector3 along;
        float halfLength, phase, nextCreak;

        void Awake()
        {
            rest = transform.rotation;
            phase = (transform.position.x * 0.37f + transform.position.z * 0.11f) % 6.28f;
            // the bridge's planks run between its first and last child: its long axis
            Vector3 a = transform.position, b = transform.position;
            if (transform.childCount > 1) { a = transform.GetChild(0).position; b = transform.GetChild(transform.childCount - 1).position; }
            along = b - a; along.y = 0f;
            halfLength = along.magnitude / 2f + 1.5f;
            along = along.sqrMagnitude > 0.01f ? along.normalized : Vector3.forward;
        }

        void OnDisable() { if (heroOn == this) { heroOn = null; Slow = 1f; } }

        void Update()
        {
            float wind = CanopyWeather.Wind;
            float roll = Mathf.Sin(Time.time * (0.7f + wind * 0.8f) + phase) * (0.6f + wind * 4.5f);
            transform.rotation = Quaternion.AngleAxis(roll, along) * rest;
            if (wind > 0.55f && Time.time > nextCreak && OnScreen())
            {
                nextCreak = Time.time + Random.Range(3f, 7f) / wind;
                Audio.AudioDirector.Play(Audio.SfxKind.Creak, 0.35f * wind, Random.Range(0.8f, 1.1f), transform.position);
            }
            var h = Hero.Current;
            if (h == null) return;
            Vector3 d = h.transform.position - transform.position;
            bool on = Mathf.Abs(Vector3.Dot(d, along)) < halfLength && Mathf.Abs(Vector3.Dot(d, Vector3.Cross(Vector3.up, along))) < 1.6f && Mathf.Abs(d.y) < 3f;
            if (on) { heroOn = this; Slow = Mathf.Lerp(1f, 0.65f, Mathf.InverseLerp(0.4f, 1f, wind)); }
            else if (heroOn == this) { heroOn = null; Slow = 1f; }
        }

        bool OnScreen()
        {
            var h = Hero.Current;
            return h != null && (h.transform.position - transform.position).sqrMagnitude < 60f * 60f;
        }
    }
}
