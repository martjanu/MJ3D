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
        public int DeepestFloor { get; set; }
        public int GoldEarned { get; set; }
        public float PlaySeconds { get; set; }

        public StatisticsData ToData() => new StatisticsData
        {
            enemiesKilled = EnemiesKilled, deaths = Deaths, deepestFloor = DeepestFloor, goldEarned = GoldEarned, playSeconds = PlaySeconds
        };

        public void FromData(StatisticsData d)
        {
            if (d == null) return;
            EnemiesKilled = d.enemiesKilled; Deaths = d.deaths; DeepestFloor = d.deepestFloor; GoldEarned = d.goldEarned; PlaySeconds = d.playSeconds;
        }
    }
}
