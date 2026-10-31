namespace Ashvale.Assault
{
    /// <summary>
    /// The day's march in the jungle (design §15): dawn to dusk is about 25 real minutes and the walk from camp to camp
    /// about 75 % of it, so there is a quarter of the day to spare. At 85 % and 95 % Vaelor warns; at 100 % — dusk, and
    /// not at the camp — he keeps his word. Pure numbers (tested); <see cref="JungleDay"/> runs them.
    /// </summary>
    public static class MarchDay
    {
        public const float Dawn = 6f, Dusk = 18.5f;
        /// <summary>Real seconds from dawn to dusk while marching.</summary>
        public const float RealSeconds = 25f * 60f;
        public const float FirstWarning = 0.85f, LastWarning = 0.95f;

        /// <summary>0 at dawn, 1 at dusk (clamped).</summary>
        public static float Progress(float hour)
        {
            float p = (hour - Dawn) / (Dusk - Dawn);
            return p < 0f ? 0f : p > 1f ? 1f : p;
        }

        /// <summary>The game clock's speed while marching, as a multiple of its normal speed (normal: one game day in
        /// <paramref name="dayLengthSeconds"/> real seconds).</summary>
        public static float ClockSpeed(float dayLengthSeconds)
        {
            float normalMinutesPerSecond = 1440f / (dayLengthSeconds > 1f ? dayLengthSeconds : 1f);
            float wantMinutesPerSecond = (Dusk - Dawn) * 60f / RealSeconds;
            return wantMinutesPerSecond / normalMinutesPerSecond;
        }

        /// <summary>Which warning is due at <paramref name="progress"/> (0 none, 1 the first, 2 the last, 3 the stone),
        /// given the highest already given.</summary>
        public static int Due(float progress, int given)
        {
            int at = progress >= 1f ? 3 : progress >= LastWarning ? 2 : progress >= FirstWarning ? 1 : 0;
            return at > given ? at : 0;
        }
    }
}
