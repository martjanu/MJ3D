using Ashvale.Dungeon;
using Ashvale.Homecoming;
using NUnit.Framework;

namespace Ashvale.Tests
{
    /// <summary>Chapter IX's rules: the Hollow's monsters by id, the Traveller's fight numbers.</summary>
    public class HomecomingTests
    {
        [Test]
        public void HollowMonsters_MapByIdToTheirChapterNineSelves()
        {
            Assert.AreEqual("c9_giant_rat", DungeonManager.NinthId("enemy_giant_rat"));
            Assert.AreEqual("c9_bone_golem", DungeonManager.NinthId("enemy_bone_golem"));
            Assert.AreEqual("c9_odd", DungeonManager.NinthId("odd"), "an id without the enemy_ prefix keeps its name");
        }

        [Test]
        public void TravellerFight_MedallionAtAThird_ShieldDwarfsHisHealth()
        {
            Assert.AreEqual(0.3f, TravellerFight.MedallionShare, 1e-4f, "the user: the medallion falls when he's down 30 %");
            Assert.GreaterOrEqual(AI.TravellerSkills.ShieldStrength, 15000f);
            Assert.LessOrEqual(AI.TravellerSkills.ShieldStrength, 18000f);
            Assert.AreEqual(10f, AI.TravellerSkills.ShieldSeconds, 1e-4f);
            Assert.AreEqual(5, AI.TravellerSkills.GeyserCount);
            Assert.AreEqual(2f, AI.TravellerSkills.GeyserDelay, 1e-4f);
            Assert.Less(AI.TravellerSkills.PullAt, AI.TravellerSkills.GeyserDelay, "the pull comes before the geysers burst");
            Assert.AreEqual(60f, TravellerFight.ReadySeconds, 1e-4f, "a minute to get ready after dying");
        }

        [Test]
        public void Assault_AboutAHundred_TheyBreakAtSixtyPercent_HerChainsFromForty()
        {
            Assert.AreEqual(100, AshvaleAssault.ArmySize, "the user: about a hundred men");
            Assert.AreEqual(0.6f, AshvaleAssault.RetreatAt / (float)AshvaleAssault.ArmySize, 1e-4f, "the commander dead and about 60 % of the rest");
            Assert.Less(AshvaleAssault.AliveCap, AshvaleAssault.ArmySize, "they come in squads, never all at once");
            Assert.AreEqual(0.4f, AI.HerSkills.ChainsFrom, 1e-4f, "her chain magic from 40 % of her health lost");
        }

        [Test]
        public void TableTalk_EveryTopicReachable_OnlyTheLastCloses_FlagsDistinct()
        {
            var labels = new System.Collections.Generic.HashSet<string>();
            var flags = new System.Collections.Generic.HashSet<string>();
            int closes = 0;
            foreach (var t in TableTalk.Topics)
            {
                Assert.IsTrue(labels.Add(t.label), "topics are distinct: " + t.label);
                Assert.IsTrue(flags.Add(TableTalk.Flag(t.label)), "each topic its own flag: " + t.label);
                Assert.IsNotEmpty(t.lines);
                if (t.closes) closes++;
                if (t.after != null) foreach (var a in t.after) Assert.IsTrue(labels.Contains(a), t.label + " opens after a topic listed before it");
            }
            Assert.AreEqual(1, closes, "\"I'm with you\" alone ends the talk");
            Assert.IsTrue(TableTalk.Topics[TableTalk.Topics.Length - 1].closes);
        }

        [Test]
        public void FoldCourse_ClockBeatsRunning()
        {
            float run = 90f / 5f;
            Assert.Less(VaelorLessons.CourseTime(90f, 5f), run, "running the course is too slow: you have to fold it");
            Assert.Greater(VaelorLessons.CourseTime(90f, 5f), run * 0.5f, "but not impossibly tight");
            Assert.AreEqual(5, VaelorLessons.CourseMarks.Length);
        }

        [Test]
        public void BurningHouse_FootprintAndMargin()
        {
            var go = new UnityEngine.GameObject("house");
            try
            {
                var h = go.AddComponent<BurningHouse>();
                h.center = new UnityEngine.Vector3(10f, 3f, 0f); h.size = new UnityEngine.Vector3(8f, 6f, 6f);
                Assert.IsTrue(h.Inside(new UnityEngine.Vector3(13.9f, 0f, 2.9f), 0f));
                Assert.IsFalse(h.Inside(new UnityEngine.Vector3(15.5f, 0f, 0f), 1f));
                Assert.IsTrue(h.Inside(new UnityEngine.Vector3(15.5f, 0f, 0f), BurningHouse.CatchMargin), "a fireball at the wall's foot still catches");
            }
            finally { UnityEngine.Object.DestroyImmediate(go); }
        }

        [Test]
        public void Roads_StarsShutTheWay_FlightDoesNot_HerErrandEnds_ShopsUnderHerName()
        {
            // the two roads to Ashvale: no crossing with a star; the flight's five stars never fall, so not there
            Assert.IsTrue(Ashvale.Wildwood.RegionExit.StarsRefuse(1, false, true));
            Assert.IsFalse(Ashvale.Wildwood.RegionExit.StarsRefuse(0, false, true));
            Assert.IsFalse(Ashvale.Wildwood.RegionExit.StarsRefuse(5, false, false), "the flight goes on with its stars");
            Assert.IsTrue(Ashvale.Wildwood.RegionExit.StarsRefuse(2, true, false), "Chapter VII as before");
            // her errand: over once he has walked off for a while, or left the shop shut long enough
            Assert.IsFalse(HerErrands.ErrandOver(0f, 0f));
            Assert.IsTrue(HerErrands.ErrandOver(HerErrands.WalkedOffSeconds, 0f));
            Assert.IsTrue(HerErrands.ErrandOver(0f, HerErrands.IdleSeconds));
            Assert.Less(HerErrands.HeroAtCounter, HerErrands.WalkedOff);
            // each girl her own shelf, the two counters distinct
            Assert.AreEqual("shop_c9_alchemist_elin", KeptCounter.ShopFor(KeptCounter.Alchemist, false));
            Assert.AreEqual("shop_c9_smith_lira", KeptCounter.ShopFor(KeptCounter.Smith, true));
            Assert.AreNotEqual(KeptCounter.Alchemist, KeptCounter.Smith);
        }
    }
}
