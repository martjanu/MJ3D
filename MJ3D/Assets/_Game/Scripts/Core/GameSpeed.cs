using UnityEngine;

namespace Ashvale.Core
{
    /// <summary>
    /// The player's time speed (2026-11-07, the user: "so I don't wait 15 minutes for the next day"): the clock and what
    /// runs on it (hunger, thirst, tiredness, the Pit's platform) go ×1, ×2, ×3, ×5 or ×10; the hero, fights and everything else
    /// keep their pace. Shown and switched in the Pit (<see cref="Pit.PitHandsHud"/>); back to ×1 when it closes.
    /// </summary>
    public static class GameSpeed
    {
        public static readonly float[] Steps = { 1f, 2f, 3f, 5f, 10f };   // (×10 added 2026-11-07, the user)
        public static float Factor { get; private set; } = 1f;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => Factor = 1f;

        /// <summary>The next step, round to ×1 after ×10.</summary>
        public static float Next()
        {
            int i = System.Array.IndexOf(Steps, Factor);
            Factor = Steps[(i + 1) % Steps.Length];
            return Factor;
        }

        public static void Reset() => Factor = 1f;
    }
}
