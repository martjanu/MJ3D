using System.Collections.Generic;
using UnityEngine;

namespace Ashvale.Core
{
    /// <summary>
    /// Plain-colour URP materials for things built in code (props, cutscene stand-ins, gear). <see cref="Lit"/> and
    /// <see cref="Unlit"/> make a new material each call — give it to <see cref="RuntimeAssetOwner"/> when its object
    /// comes and goes. <see cref="SharedLit"/> hands out one cached material per look, for things spawned again and again.
    /// </summary>
    public static class RuntimeMaterials
    {
        static readonly int BaseColor = Shader.PropertyToID("_BaseColor"), Smoothness = Shader.PropertyToID("_Smoothness"),
                            Metallic = Shader.PropertyToID("_Metallic"), EmissionColor = Shader.PropertyToID("_EmissionColor");
        static readonly Dictionary<(Color, float, float, float), Material> shared = new Dictionary<(Color, float, float, float), Material>();

        public static Material Lit(Color c, float smooth, float metal = 0f, float emission = 0f)
        {
            var m = new Material(ShaderLibrary.Lit);
            m.SetColor(BaseColor, c);
            m.SetFloat(Smoothness, smooth);
            m.SetFloat(Metallic, metal);
            if (emission > 0f) { m.EnableKeyword("_EMISSION"); m.SetColor(EmissionColor, c * emission); }
            return m;
        }

        public static Material Unlit(Color c)
        {
            var m = new Material(ShaderLibrary.Unlit);
            m.SetColor(BaseColor, c);
            return m;
        }

        /// <summary>One material per (colour, smoothness, metal, emission), kept for the session.</summary>
        public static Material SharedLit(Color c, float smooth, float metal = 0f, float emission = 0f)
        {
            var key = (c, smooth, metal, emission);
            if (shared.TryGetValue(key, out var m) && m != null) return m;
            return shared[key] = Lit(c, smooth, metal, emission);
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => shared.Clear();
    }
}
