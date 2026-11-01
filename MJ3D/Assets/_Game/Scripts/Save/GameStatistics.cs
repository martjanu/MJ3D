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

        // ---------------- each chapter's own numbers (2026-10-31) ----------------

        /// <summary>Chapters 0 (the Quiet Life) to XII.</summary>
        public const int ChapterCount = 13;
        readonly ChapterStatsData[] chapters = NewChapters();

        static ChapterStatsData[] NewChapters()
        {
            var a = new ChapterStatsData[ChapterCount];
            for (int i = 0; i < a.Length; i++) a[i] = new ChapterStatsData();
            return a;
        }

        public ChapterStatsData Chapter(int n) => n >= 0 && n < ChapterCount ? chapters[n] : null;

        /// <summary>A chapter begins: remember where the totals stood. Any earlier chapter still open is closed here (no
        /// card of its own, like the Quiet Life). <paramref name="partial"/>: an older save, recorded only from now.</summary>
        public void StartChapter(int n, int day, bool partial = false)
        {
            var c = Chapter(n);
            if (c == null || c.started) return;
            for (int i = 0; i < n; i++) if (chapters[i].started && !chapters[i].ended) EndChapter(i, day, -1, -1);
            c.started = true; c.partial = partial;
            c.startSeconds = PlaySeconds; c.startKills = EnemiesKilled; c.startDeaths = Deaths; c.startGold = GoldEarned; c.startDay = day;
        }

        /// <summary>A chapter's card: its numbers are fixed (quests -1 = not counted). Once only.</summary>
        public void EndChapter(int n, int day, int quests, int questsTotal)
        {
            var c = Chapter(n);
            if (c == null || c.ended) return;
            if (!c.started) { c.started = true; c.partial = true; c.startSeconds = PlaySeconds; c.startKills = EnemiesKilled; c.startDeaths = Deaths; c.startGold = GoldEarned; c.startDay = day; }
            c.ended = true;
            c.seconds = PlaySeconds - c.startSeconds; c.kills = EnemiesKilled - c.startKills; c.deaths = Deaths - c.startDeaths;
            c.gold = GoldEarned - c.startGold; c.days = UnityEngine.Mathf.Max(1, day - c.startDay + 1); c.quests = quests; c.questsTotal = questsTotal;
        }

        /// <summary>Real time played in a chapter: fixed once it ended, running while it lasts (0 if never begun).</summary>
        public float ChapterSeconds(int n)
        {
            var c = Chapter(n);
            if (c == null || !c.started) return 0f;
            return c.ended ? c.seconds : PlaySeconds - c.startSeconds;
        }

        public StatisticsData ToData()
        {
            var d = new StatisticsData
            {
                enemiesKilled = EnemiesKilled, deaths = Deaths, deepestFloor = DeepestFloor, goldEarned = GoldEarned, playSeconds = PlaySeconds,
                ch2Set = Ch2Set, ch2Kills = Ch2Kills, ch2Deaths = Ch2Deaths, ch2Gold = Ch2Gold, ch2Day = Ch2Day, ch2Seconds = Ch2Seconds
            };
            d.chapters = new ChapterStatsData[ChapterCount];
            for (int i = 0; i < ChapterCount; i++) d.chapters[i] = UnityEngine.JsonUtility.FromJson<ChapterStatsData>(UnityEngine.JsonUtility.ToJson(chapters[i]));
            return d;
        }

        public void FromData(StatisticsData d)
        {
            if (d == null) return;
            EnemiesKilled = d.enemiesKilled; Deaths = d.deaths; DeepestFloor = d.deepestFloor; GoldEarned = d.goldEarned; PlaySeconds = d.playSeconds;
            Ch2Set = d.ch2Set; Ch2Kills = d.ch2Kills; Ch2Deaths = d.ch2Deaths; Ch2Gold = d.ch2Gold; Ch2Day = d.ch2Day; Ch2Seconds = d.ch2Seconds;
            for (int i = 0; i < ChapterCount; i++)
                chapters[i] = d.chapters != null && i < d.chapters.Length && d.chapters[i] != null
                    ? UnityEngine.JsonUtility.FromJson<ChapterStatsData>(UnityEngine.JsonUtility.ToJson(d.chapters[i])) : new ChapterStatsData();
            // Chapter II's old baseline counts as its start (saves from before chapters were recorded)
            if (Ch2Set && !chapters[2].started)
            {
                var c = chapters[2]; c.started = true; c.startSeconds = Ch2Seconds; c.startKills = Ch2Kills; c.startDeaths = Ch2Deaths; c.startGold = Ch2Gold; c.startDay = Ch2Day;
            }
        }
    }
}
