namespace Ashvale.Save
{
    /// <summary>
    /// Running statistics for the pause menu and the end-of-chapter screen. Not reverted by the death
    /// reset (deaths must keep counting); saved with the game.
    /// </summary>
    public class GameStatistics
    {
        public int EnemiesKilled { get; set; }
        public int Deaths { get; set; }
        /// <summary>No longer tracked or shown (going deeper isn't the point); kept so old saves still load.</summary>
        public int DeepestFloor { get; set; }
        public int GoldEarned { get; set; }
        public float PlaySeconds { get; set; }

        /// <summary>Chapter II baseline: the totals when the hero woke in the Sunscar (false for saves from before it was recorded).</summary>
        public bool Ch2Set { get; private set; }
        public int Ch2Kills { get; private set; }
        public int Ch2Deaths { get; private set; }
        public int Ch2Gold { get; private set; }
        public int Ch2Day { get; private set; }
        public float Ch2Seconds { get; private set; }

        public void MarkChapter2(int day)
        {
            if (Ch2Set) return;
            Ch2Set = true; Ch2Kills = EnemiesKilled; Ch2Deaths = Deaths; Ch2Gold = GoldEarned; Ch2Seconds = PlaySeconds; Ch2Day = day;
        }

        public StatisticsData ToData() => new StatisticsData
        {
            enemiesKilled = EnemiesKilled, deaths = Deaths, deepestFloor = DeepestFloor, goldEarned = GoldEarned, playSeconds = PlaySeconds,
            ch2Set = Ch2Set, ch2Kills = Ch2Kills, ch2Deaths = Ch2Deaths, ch2Gold = Ch2Gold, ch2Day = Ch2Day, ch2Seconds = Ch2Seconds
        };

        public void FromData(StatisticsData d)
        {
            if (d == null) return;
            EnemiesKilled = d.enemiesKilled; Deaths = d.deaths; DeepestFloor = d.deepestFloor; GoldEarned = d.goldEarned; PlaySeconds = d.playSeconds;
            Ch2Set = d.ch2Set; Ch2Kills = d.ch2Kills; Ch2Deaths = d.ch2Deaths; Ch2Gold = d.ch2Gold; Ch2Day = d.ch2Day; Ch2Seconds = d.ch2Seconds;
        }
    }
}
