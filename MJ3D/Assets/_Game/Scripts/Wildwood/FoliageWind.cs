using UnityEngine;

namespace Ashvale.Wildwood
{
    /// <summary>
    /// The wind in the Wildwood's trees and plants (the "Ashvale/Wind Lit" shader, Shaders/AshvaleWind.hlsl; the user's
    /// choice, 2026-10-29): one global the shader reads. A light breeze from the south-west by default (the title's night
    /// forest too); <see cref="WildwoodWeather"/> makes it blow harder and gustier in the rain.
    /// </summary>
    public static class FoliageWind
    {
        static readonly int Id = Shader.PropertyToID("_AshvaleWind");
        public const float Calm = 1f, Storm = 2.3f;
        static readonly Vector2 From = new Vector2(0.55f, 0.83f).normalized;   // blowing toward the north-east

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Init() => Set(0f);

        /// <summary>0..1 how stormy: the strength and the gusts between a breeze and a rainstorm's wind.</summary>
        public static void Set(float storm)
        {
            storm = Mathf.Clamp01(storm);
            Shader.SetGlobalVector(Id, new Vector4(From.x, From.y, Mathf.Lerp(Calm, Storm, storm), Mathf.Lerp(0.5f, 1.2f, storm)));
        }
    }
}
