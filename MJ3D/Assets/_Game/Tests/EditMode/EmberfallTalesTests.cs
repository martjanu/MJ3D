using System.Collections.Generic;
using Ashvale.Mountain;
using NUnit.Framework;

namespace Ashvale.Tests
{
    /// <summary>Emberfall's people and their tales (<see cref="EmberfallTales"/>): twenty each, none told twice in a round,
    /// and a new round never opens with the one just heard.</summary>
    public class EmberfallTalesTests
    {
        static readonly string[] People =
        {
            GreyspineStory.WrenNpc, GreyspineStory.BramNpc, GreyspineStory.HildeNpc, GreyspineStory.OdranNpc, GreyspineStory.SefaNpc,
            GreyspineStory.IlvaneNpc, GreyspineStory.GerdNpc, GreyspineStory.RefugeeANpc, GreyspineStory.RefugeeBNpc,
        };

        [Test]
        public void EveryoneInEmberfall_HasTwentyTales_AllDifferent()
        {
            var seen = new HashSet<string>();
            foreach (var id in People)
            {
                Assert.AreEqual(20, EmberfallTales.Count(id), id);
                for (int i = 0; i < 20; i++)
                {
                    string t = EmberfallTales.Tale(id, i);
                    Assert.IsFalse(string.IsNullOrWhiteSpace(t), id + " " + i);
                    Assert.IsTrue(seen.Add(t), "told twice: " + t);
                }
            }
            Assert.AreEqual(0, EmberfallTales.Count("npc_someone_else"));
        }

        [Test]
        public void ARound_TellsEveryTaleOnce_AndTheNextNeverOpensWithTheLast()
        {
            for (int seed = 0; seed < 30; seed++)
            {
                var rng = new System.Random(seed);
                int told = 0, last = -1;
                var round = new HashSet<int>();
                for (int i = 0; i < 20; i++)
                {
                    last = EmberfallTales.Pick(20, told, last, rng.Next(), out told);
                    Assert.IsTrue(round.Add(last), "a tale came twice in one round");
                }
                Assert.AreEqual(20, round.Count);
                int first = EmberfallTales.Pick(20, told, last, rng.Next(), out told);
                Assert.AreNotEqual(last, first, "the new round opened with the tale just heard");
            }
        }
    }
}
