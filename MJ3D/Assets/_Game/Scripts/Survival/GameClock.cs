using UnityEngine;

namespace Ashvale.Survival
{
    /// <summary>
    /// In-game time. Stored as game minutes since Day 1 00:00 so it saves as one number.
    /// 1 in-game day = <see cref="DayLengthSeconds"/> real seconds (15 min by default).
    /// Plain C# (unit-tested); ticked by the persistent <c>GameSession</c>.
    /// </summary>
    public class GameClock
    {
        public const double MinutesPerDay = 1440.0;

        public float DayLengthSeconds { get; }
        public float DayStartHour { get; }
        public float NightStartHour { get; }

        /// <summary>Game minutes since Day 1 00:00.</summary>
        public double TotalMinutes { get; private set; }

        public int Day => (int)(TotalMinutes / MinutesPerDay) + 1;
        /// <summary>0..24.</summary>
        public float Hour => (float)((TotalMinutes % MinutesPerDay) / 60.0);
        public bool IsNight => Hour >= NightStartHour || Hour < DayStartHour;
        /// <summary>Game minutes that pass per real second.</summary>
        public float MinutesPerSecond => (float)(MinutesPerDay / DayLengthSeconds);

        public GameClock(float dayLengthSeconds, float startHour, float dayStartHour = 6f, float nightStartHour = 20f)
        {
            DayLengthSeconds = Mathf.Max(1f, dayLengthSeconds);
            DayStartHour = dayStartHour;
            NightStartHour = nightStartHour;
            TotalMinutes = Mathf.Clamp(startHour, 0f, 24f) * 60.0;
        }

        /// <summary>Advance by real seconds. Returns how many new days started.</summary>
        public int Tick(float realSeconds) => AdvanceMinutes(realSeconds * MinutesPerSecond);

        /// <summary>Skip game time (sleeping, collapsing, working). Returns how many new days started.</summary>
        public int AdvanceHours(float hours) => AdvanceMinutes(hours * 60.0);

        /// <summary>Real seconds that correspond to <paramref name="hours"/> of game time.</summary>
        public float RealSecondsFor(float hours) => hours * 60f / MinutesPerSecond;

        public void SetTotalMinutes(double minutes) => TotalMinutes = minutes < 0 ? 0 : minutes;

        int AdvanceMinutes(double minutes)
        {
            if (minutes <= 0) return 0;
            int before = Day;
            TotalMinutes += minutes;
            return Day - before;
        }

        /// <summary>"08:05".</summary>
        public string TimeLabel()
        {
            int m = (int)(TotalMinutes % MinutesPerDay);
            return (m / 60).ToString("00") + ":" + (m % 60).ToString("00");
        }

        public string PeriodLabel()
        {
            float h = Hour;
            if (h < 5f) return "Night";
            if (h < 7f) return "Dawn";
            if (h < 12f) return "Morning";
            if (h < 17f) return "Afternoon";
            if (h < NightStartHour) return "Evening";
            return "Night";
        }
    }
}
