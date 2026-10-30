using Ashvale.Dungeon;
using Ashvale.Player;
using Ashvale.World;

namespace Ashvale.Mountain
{
    /// <summary>
    /// The miner's chart (Chapter VIII, the user's idea): Sefa the gear-maker makes it from a pelt and a lump of iron. Carried
    /// in the old mine, the hero draws each tunnel as he walks it (the cells around him, like the Hollow's map); what's
    /// drawn stays on the chart between trips and in the save (<see cref="GameSession.MineChart"/>). Tab shows it.
    /// Without it the mine has no map at all.
    /// </summary>
    public static class MineChart
    {
        public static bool Carried(Hero hero)
        {
            var inv = hero != null ? hero.GetComponent<HeroInventory>() : null;
            if (inv == null) return false;
            foreach (var it in inv.AllItems()) if (it.Definition.id == EmberfallCrafts.MineChartItem) return true;
            return false;
        }

        /// <summary>What's drawn on the chart for the mine's current level, or null when he isn't carrying it.</summary>
        public static FloorDiff Drawing(DungeonManager dm)
        {
            var s = GameSession.Current;
            if (s == null || dm == null || dm.State == null || !Carried(Hero.Current)) return null;
            return Of(s, dm.State.MasterSeed).Floor(dm.CurrentFloor);
        }

        /// <summary>Set once the chart has been started over for the hand-drawn levels (2026-10-30): a chart drawn on the
        /// old generated levels would show passages that aren't there.</summary>
        public const string HandDrawnFlag = "ch8_chart_hand_drawn";

        /// <summary>The chart for this game's mine (a new one if the mine's layout seed changed, or if it was drawn on the
        /// old generated levels).</summary>
        public static DungeonState Of(GameSession s, int mineSeed)
        {
            bool old = !s.Flags.Has(HandDrawnFlag);
            if (old || s.MineChart == null || s.MineChart.MasterSeed != mineSeed) s.MineChart = new DungeonState(mineSeed, 0);
            if (old) s.Flags.Set(HandDrawnFlag, true);
            return s.MineChart;
        }
    }
}
