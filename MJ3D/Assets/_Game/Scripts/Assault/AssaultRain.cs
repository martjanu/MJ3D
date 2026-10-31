namespace Ashvale.Assault
{
    /// <summary>
    /// How hard it is raining where the hero is in Chapter XI (0 dry .. 1 pouring), set by the scene's weather (the
    /// assault starts at dusk in the rain, design §5). The rain is cover and danger: guards see and hear less, fire is
    /// weaker in the open, the sewer's water rises faster.
    /// </summary>
    public static class AssaultRain
    {
        public static float Amount { get; set; }

        /// <summary>Guards' sight and hearing in the rain (the user's answer: cover; Proposed −30 % at full rain).</summary>
        public static float SenseFactor => 1f - 0.3f * Clamp(Amount);
        /// <summary>Fire's damage outdoors in the rain (Proposed −25 % at full rain).</summary>
        public static float FireFactor => 1f - 0.25f * Clamp(Amount);

        static float Clamp(float v) => v < 0f ? 0f : v > 1f ? 1f : v;

        [UnityEngine.RuntimeInitializeOnLoadMethod(UnityEngine.RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => Amount = 0f;
    }
}
