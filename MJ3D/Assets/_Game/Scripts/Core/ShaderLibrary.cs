using UnityEngine;

namespace Ashvale.Core
{
    /// <summary>
    /// The shaders runtime code builds materials from, found once and cached. In a player build
    /// <c>Shader.Find</c> only sees shaders that are in the build: URP Lit comes in with the scenes' materials,
    /// URP Unlit and Particles/Unlit are in Graphics settings' Always Included list for this. A missing shader is
    /// logged once and the next best one is used, so a material is never made from null.
    /// </summary>
    public static class ShaderLibrary
    {
        public const string LitName = "Universal Render Pipeline/Lit";
        public const string UnlitName = "Universal Render Pipeline/Unlit";
        public const string ParticlesUnlitName = "Universal Render Pipeline/Particles/Unlit";
        public const string SpriteName = "Sprites/Default";

        static Shader lit, unlit, particlesUnlit, sprite;

        public static Shader Lit => lit != null ? lit : lit = Find(LitName, UnlitName);
        public static Shader Unlit => unlit != null ? unlit : unlit = Find(UnlitName, LitName);
        public static Shader ParticlesUnlit => particlesUnlit != null ? particlesUnlit : particlesUnlit = Find(ParticlesUnlitName, SpriteName);
        public static Shader Sprite => sprite != null ? sprite : sprite = Find(SpriteName, UnlitName);

        static Shader Find(string name, string fallback)
        {
            var s = Shader.Find(name);
            if (s != null) return s;
            Debug.LogError("[Shaders] '" + name + "' is not in the build; using '" + fallback + "'. Add it to Graphics > Always Included Shaders.");
            s = Shader.Find(fallback);
            return s != null ? s : Shader.Find("Hidden/InternalErrorShader");
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { lit = unlit = particlesUnlit = sprite = null; }
    }
}
