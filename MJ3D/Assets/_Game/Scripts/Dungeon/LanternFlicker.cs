using UnityEngine;

namespace Ashvale.Dungeon
{
    /// <summary>An old lantern's weak, unsteady light.</summary>
    public class LanternFlicker : MonoBehaviour
    {
        Light l; float base0, seed;
        void Awake() { l = GetComponent<Light>(); base0 = l.intensity; seed = Random.value * 100f; }
        void Update() { l.intensity = base0 * (0.78f + 0.22f * Mathf.PerlinNoise(seed, Time.time * 3.2f)) * (Random.value < 0.004f ? 0.3f : 1f); }
    }
}
