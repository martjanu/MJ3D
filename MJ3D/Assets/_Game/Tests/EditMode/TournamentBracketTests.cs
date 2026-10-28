using Ashvale.City;
using NUnit.Framework;

namespace Ashvale.Tests
{
    /// <summary>The 16-fighter bracket always gives the hero the story's path (Otto, Mordecai, Kael, Rennick), whatever
    /// the save's seed; the unnamed bouts are stable for a seed; the odds favour the stronger fighter.</summary>
    public class TournamentBracketTests
    {
        [Test]
        public void HeroPath_IsTheStorys_ForAnySeed()
        {
            for (int seed = 1; seed < 400; seed += 7)
            {
                Assert.AreEqual((TournamentBracket.Hero, TournamentBracket.Otto), TournamentBracket.Bouts(0, seed)[0]);
                Assert.AreEqual((TournamentBracket.Hero, TournamentBracket.Mordecai), TournamentBracket.Bouts(1, seed)[0]);
                Assert.AreEqual((TournamentBracket.Hero, TournamentBracket.Kael), TournamentBracket.Bouts(2, seed)[0]);
                Assert.AreEqual((TournamentBracket.Hero, TournamentBracket.Rennick), TournamentBracket.Bouts(3, seed)[0]);
            }
        }

        [Test]
        public void Rounds_HaveTheRightNumberOfBouts()
        {
            Assert.AreEqual(8, TournamentBracket.Bouts(0, 5).Count);
            Assert.AreEqual(4, TournamentBracket.Bouts(1, 5).Count);
            Assert.AreEqual(2, TournamentBracket.Bouts(2, 5).Count);
            Assert.AreEqual(1, TournamentBracket.Bouts(3, 5).Count);
        }

        [Test]
        public void UnnamedBouts_AreStableForASeed()
        {
            Assert.AreEqual(TournamentBracket.Winner(7, 8, 42, 0), TournamentBracket.Winner(7, 8, 42, 0));
            Assert.AreEqual(TournamentBracket.Winner(7, 8, 42, 0), TournamentBracket.Winner(8, 7, 42, 0), "the order of the pair doesn't matter");
        }

        [Test]
        public void Odds_FavourTheStronger()
        {
            Assert.Less(TournamentBracket.Odds(TournamentBracket.Kael, 6), TournamentBracket.Odds(6, TournamentBracket.Kael));
            Assert.GreaterOrEqual(TournamentBracket.Odds(TournamentBracket.Kael, 6), 1.1f);
            Assert.AreEqual(TournamentBracket.Kael, TournamentBracket.Winner(TournamentBracket.Kael, 6, 9, 0));
        }
    }
}
