using Ashvale.World;
using UnityEngine;

namespace Ashvale.Mountain
{
    /// <summary>
    /// The time fires burn by (Chapter VIII; the user, 2026-11-17: "the fire's life must get shorter if I slept by it"):
    /// the game's clock, told in the real seconds it takes at the normal pace, so a fire burns down while the hours of a
    /// sleep or a faint go by in a moment. Without a game running, the real clock.
    /// </summary>
    public static class FireClock
    {
        public static float Now
        {
            get
            {
                var s = GameSession.Current;
                if (s == null || s.Clock == null || s.Clock.MinutesPerSecond <= 0f) return Time.time;
                return (float)(s.Clock.TotalMinutes / s.Clock.MinutesPerSecond);
            }
        }
    }
}
