namespace Ashvale.Assault
{
    /// <summary>
    /// One timed stage of a Chapter XI mission (3–4 minutes each, design §4): counts down while running, stands still
    /// while held (paused, a window open), and says when it has run out. Pure logic: <see cref="MissionClock"/> shows it.
    /// </summary>
    public class StageClock
    {
        /// <summary>Under this many seconds the clock turns red and ticks.</summary>
        public const float WarnSeconds = 30f;

        public float Limit { get; private set; }
        public float Left { get; private set; }
        public bool Running { get; private set; }
        public bool Expired => Left <= 0f;
        public bool Warning => Running && Left < WarnSeconds;

        public StageClock(float seconds) { Limit = seconds > 0f ? seconds : 1f; Left = Limit; }

        /// <summary>From the top again (a new stage, or the same one restarted).</summary>
        public void Restart(float seconds = -1f)
        {
            if (seconds > 0f) Limit = seconds;
            Left = Limit;
            Running = true;
        }

        public void Stop() => Running = false;

        /// <summary>Count <paramref name="dt"/> off unless <paramref name="held"/>. True only on the tick it runs out.</summary>
        public bool Tick(float dt, bool held)
        {
            if (!Running || held || dt <= 0f) return false;
            Left -= dt;
            if (Left > 0f) return false;
            Left = 0f;
            Running = false;
            return true;
        }

        /// <summary>"3:30", "0:07".</summary>
        public static string Format(float seconds)
        {
            int s = (int)System.Math.Ceiling(System.Math.Max(0f, seconds));
            return (s / 60) + ":" + (s % 60).ToString("00");
        }
    }
}
