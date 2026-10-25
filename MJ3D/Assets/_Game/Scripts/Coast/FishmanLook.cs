using System.Collections.Generic;
using UnityEngine;

namespace Ashvale.Coast
{
    /// <summary>
    /// The fishmen's everyday look (Chapter III, the harbour at night): the anglerfish body in darker, greener skin,
    /// the lure and eyes a dull marsh-light rather than neon. The full moon's neon (FishmanBrain.Frenzied / MoonGlow)
    /// is laid over this. Shared materials, one per source, so a quay full of them still batches.
    /// </summary>
    public static class FishmanLook
    {
        static readonly Dictionary<Material, Material> dim = new Dictionary<Material, Material>();

        public static void Dim(Transform root)
        {
            if (root == null) return;
            foreach (var r in root.GetComponentsInChildren<Renderer>(true))
            {
                if (r is ParticleSystemRenderer || r is LineRenderer || r is TrailRenderer) continue;
                var src = r.sharedMaterials; bool changed = false;
                for (int i = 0; i < src.Length; i++)
                {
                    var m = src[i]; if (m == null) continue;
                    if (!dim.TryGetValue(m, out var d) || d == null)
                    {
                        d = new Material(m) { name = m.name + " (marsh)" };
                        Color c = m.HasProperty("_BaseColor") ? m.GetColor("_BaseColor") : Color.gray;
                        switch (m.name)
                        {
                            case "AF_Skin": d.SetColor("_BaseColor", new Color(0.1f, 0.2f, 0.14f)); break;
                            case "AF_Belly": d.SetColor("_BaseColor", new Color(0.24f, 0.36f, 0.26f)); break;
                            case "AF_Fin": d.SetColor("_BaseColor", new Color(0.12f, 0.28f, 0.2f)); break;
                            case "AF_Glow": d.SetColor("_BaseColor", new Color(0.55f, 0.75f, 0.5f)); d.SetColor("_EmissionColor", new Color(0.25f, 0.5f, 0.22f)); break;
                            case "AF_Teeth": d.SetColor("_BaseColor", new Color(0.78f, 0.8f, 0.7f)); d.SetColor("_EmissionColor", Color.black); d.DisableKeyword("_EMISSION"); break;
                            case "AF_Mouth": d.SetColor("_EmissionColor", Color.black); d.DisableKeyword("_EMISSION"); break;
                            default: d.SetColor("_BaseColor", Color.Lerp(c, new Color(0.14f, 0.26f, 0.18f), 0.6f)); break;
                        }
                        dim[m] = d;
                    }
                    src[i] = d; changed = true;
                }
                if (changed) r.sharedMaterials = src;
            }
        }
    }
}
