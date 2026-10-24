using UnityEngine;

namespace Ashvale.City
{
    /// <summary>Lit windows glow only after the street lamps come on: by day they are plain glass.</summary>
    public class WindowGlow : MonoBehaviour
    {
        [SerializeField] Material[] materials;
        [SerializeField] Color glow = new Color(1f, 0.75f, 0.4f) * 1.6f;
        static readonly int EmissionId = Shader.PropertyToID("_EmissionColor");
        bool? applied;

        void Update()
        {
            bool on = Ashvale.World.DayNightLighting.LampsOn;
            if (applied == on) return;
            applied = on;
            foreach (var m in materials)
            {
                if (m == null) continue;
                m.SetColor(EmissionId, on ? glow : Color.black);
                if (on) m.EnableKeyword("_EMISSION"); else m.DisableKeyword("_EMISSION");
            }
        }

        void OnDisable() { if (applied == false) foreach (var m in materials) if (m != null) { m.SetColor(EmissionId, glow); m.EnableKeyword("_EMISSION"); } }
    }
}
