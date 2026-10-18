using System.Collections.Generic;
using UnityEngine;

namespace Ashvale.VFX
{
    public enum VfxBlend { Additive, Alpha }

    /// <summary>
    /// Particle textures (Resources/VFX) and shared URP particle materials. Materials are cached per
    /// texture + blend + intensity so every effect of the same kind batches together. Pre-baked material
    /// assets in Resources/VFX/Materials are used when present (keeps the shader in builds).
    /// </summary>
    public static class VfxAssets
    {
        public const string Glow = "vfx_glow", Core = "vfx_core", Spark = "vfx_spark", Star = "vfx_star",
            Ring = "vfx_ring", Shard = "vfx_shard", Circle = "vfx_circle", Smoke = "vfx_smoke_sheet",
            Flame = "vfx_flame_sheet", Wisp = "vfx_wisp", Beam = "vfx_beam", Chip = "vfx_chip";

        static readonly Dictionary<string, Material> cache = new Dictionary<string, Material>();
        static readonly Dictionary<string, Texture2D> textures = new Dictionary<string, Texture2D>();

        public static Texture2D Texture(string name)
        {
            Texture2D t;
            if (textures.TryGetValue(name, out t) && t != null) return t;
            t = Resources.Load<Texture2D>("VFX/" + name);
            if (t == null) t = Texture2D.whiteTexture;
            textures[name] = t;
            return t;
        }

        public static string MaterialName(string tex, VfxBlend blend, float intensity)
        {
            return tex + (blend == VfxBlend.Additive ? "_add" : "_alpha") + "_" + Mathf.RoundToInt(intensity * 10f);
        }

        /// <summary>Shared particle material. Intensity above 1 makes additive cores HDR so bloom picks them up.</summary>
        public static Material Mat(string tex, VfxBlend blend, float intensity = 1f)
        {
            string key = MaterialName(tex, blend, intensity);
            Material m;
            if (cache.TryGetValue(key, out m) && m != null) return m;
            m = Resources.Load<Material>("VFX/Materials/" + key);
            if (m == null) m = Create(tex, blend, intensity);
            cache[key] = m;
            return m;
        }

        public static Material Create(string tex, VfxBlend blend, float intensity)
        {
            var sh = Shader.Find("Universal Render Pipeline/Particles/Unlit");
            if (sh == null) sh = Shader.Find("Particles/Standard Unlit");
            var m = new Material(sh) { name = MaterialName(tex, blend, intensity) };
            m.SetFloat("_Surface", 1f);
            m.SetFloat("_Blend", blend == VfxBlend.Additive ? 2f : 0f);
            m.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
            m.SetInt("_DstBlend", (int)(blend == VfxBlend.Additive ? UnityEngine.Rendering.BlendMode.One : UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha));
            m.SetInt("_ZWrite", 0);
            m.SetFloat("_Cull", 0f);
            m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            if (blend == VfxBlend.Additive) m.EnableKeyword("_BLENDMODE_ADD");
            // soft particles: fade where the quad meets the floor (needs the depth texture, on for PC)
            m.SetFloat("_SoftParticlesEnabled", 1f);
            m.SetVector("_SoftParticleFadeParams", new Vector4(0f, 1f / 0.6f, 0f, 0f));
            m.SetFloat("_SoftParticlesNearFadeDistance", 0f);
            m.SetFloat("_SoftParticlesFarFadeDistance", 0.6f);
            m.EnableKeyword("_SOFTPARTICLES_ON");
            m.renderQueue = 3000;
            var t = Texture(tex);
            m.SetTexture("_BaseMap", t);
            m.mainTexture = t;
            float k = Mathf.Max(0.05f, intensity);
            m.SetColor("_BaseColor", new Color(k, k, k, 1f));
            return m;
        }
    }
}
