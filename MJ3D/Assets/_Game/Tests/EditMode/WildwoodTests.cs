using Ashvale.Wildwood;
using NUnit.Framework;

namespace Ashvale.Tests
{
    /// <summary>Chapter VII's search level (Docs/Ashvale/ashvale-chapter7-design.md, "The search level" and "Edge cases").</summary>
    public class WildwoodTests
    {
        static SearchLevel Fresh(float start = 0f) => new SearchLevel(new WildwoodTuning(), start);

        [Test]
        public void Spotted_JumpsToTheNextStar_ThenClimbsWhileSeen()
        {
            var s = Fresh();
            s.Seen(0.02f, true);
            Assert.AreEqual(1, s.Stars);
            s.Seen(0.02f, true);   // spotted again by someone else: the next star
            Assert.AreEqual(2, s.Stars);
            float before = s.Value;
            for (int i = 0; i < 50; i++) s.Seen(0.1f, false);
            Assert.Greater(s.Value, before + 1f);
            for (int i = 0; i < 500; i++) s.Seen(0.1f, false);
            Assert.AreEqual(5, s.Stars);
            Assert.AreEqual(WildwoodTuning.MaxStars, s.Value, 1e-4f);
        }

        [Test]
        public void Unseen_WaitsForTheCalmDelay_ThenFallsFasterStillAndInCover()
        {
            var t = new WildwoodTuning();
            var moving = new SearchLevel(t, 3f); var still = new SearchLevel(t, 3f); var cover = new SearchLevel(t, 3f);
            moving.Seen(0.01f, false); still.Seen(0.01f, false); cover.Seen(0.01f, false);
            float v = moving.Value;
            for (int i = 0; i < 10; i++) { moving.Unseen(1f, LyingLow.Moving); still.Unseen(1f, LyingLow.Still); cover.Unseen(1f, LyingLow.InCover); }
            Assert.AreEqual(v, moving.Value, 1e-5f, "it doesn't fall right after being seen");
            for (int i = 0; i < 60; i++) { moving.Unseen(1f, LyingLow.Moving); still.Unseen(1f, LyingLow.Still); cover.Unseen(1f, LyingLow.InCover); }
            Assert.Less(moving.Value, v);
            Assert.Less(still.Value, moving.Value);
            Assert.Less(cover.Value, still.Value);
        }

        [Test]
        public void BodiesPeacefulKillsSleepAndHidingPlaces()
        {
            var s = Fresh();
            s.BodyFound(); Assert.AreEqual(1f, s.Value, 1e-4f);
            s.PeacefulKilled(); Assert.AreEqual(3f, s.Value, 1e-4f);
            s.Slept(2f); Assert.AreEqual(3f - 2f * new WildwoodTuning().fallPerSleptHour, s.Value, 1e-4f);
            s.HidingPlace(); Assert.AreEqual(0f, s.Value, 1e-4f);
            Assert.AreEqual(0, s.Stars);
        }

        [Test]
        public void ANewRegion_KeepsHalf_AndStartsItsPeakOver()
        {
            var s = Fresh(4f);
            Assert.AreEqual(4f, s.RegionPeak, 1e-4f);
            s.NewRegion();
            Assert.AreEqual(2f, s.Value, 1e-4f);
            Assert.AreEqual(2f, s.RegionPeak, 1e-4f);
            var calm = Fresh(0f);
            calm.NewRegion();
            Assert.AreEqual(0f, calm.RegionPeak, "a region left at zero starts the next at zero (Nobody saw)");
        }

        [Test]
        public void FiveStarsShakenOff_IsReportedOnce()
        {
            var s = Fresh();
            int shook = 0;
            s.ShookThemOff += () => shook++;
            s.Add(5f);
            Assert.IsTrue(s.WasAtFive);
            s.HidingPlace(); s.HidingPlace();
            Assert.AreEqual(1, shook);
            Assert.IsFalse(s.WasAtFive);
            s.Add(2f); s.HidingPlace();
            Assert.AreEqual(1, shook, "only after five stars");
        }

        [Test]
        public void Searchers_FollowTheStars_CappedAndEased()
        {
            var t = new WildwoodTuning();
            Assert.AreEqual(0, Fresh(0f).Searchers(false));
            Assert.AreEqual(t.searchers[3], Fresh(3f).Searchers(false));
            Assert.LessOrEqual(Fresh(5f).Searchers(false), t.maxSearchers);
            Assert.Less(Fresh(5f).Searchers(true), Fresh(5f).Searchers(false));
        }

        [Test]
        public void Sight_ShortAtNight_TorchAndALitHeroShowFar_RainAndFogShorten()
        {
            float day = Stealth.SightRange(18f, 12f, 0f, false, false, false);
            float night = Stealth.SightRange(18f, 1f, 0f, false, false, false);
            Assert.AreEqual(18f, day, 1e-3f);
            Assert.Less(night, day * 0.5f);
            Assert.GreaterOrEqual(Stealth.SightRange(18f, 1f, 0f, false, false, true), Stealth.TorchSight);
            Assert.GreaterOrEqual(Stealth.SightRange(18f, 1f, 0f, false, true, false), Stealth.LitHeroSight - 1e-3f, "a light in his hand shows him at night");
            Assert.Less(Stealth.SightRange(18f, 12f, 1f, false, false, false), day);
            Assert.Less(Stealth.SightRange(18f, 12f, 0f, true, false, false), day);
            Assert.Greater(Stealth.Daylight(6f), Stealth.Daylight(4f));
            Assert.Less(Stealth.Daylight(19f), Stealth.Daylight(17f));
        }

        [Test]
        public void TheCone_CoverAndBehind()
        {
            var eye = UnityEngine.Vector3.zero; var fwd = UnityEngine.Vector3.forward;
            Assert.IsTrue(Stealth.InCone(eye, fwd, new UnityEngine.Vector3(0f, 0f, 10f), 15f));
            Assert.IsFalse(Stealth.InCone(eye, fwd, new UnityEngine.Vector3(0f, 0f, 20f), 15f), "beyond his sight");
            Assert.IsFalse(Stealth.InCone(eye, fwd, new UnityEngine.Vector3(10f, 0f, -2f), 15f), "beside and behind him");
            Assert.IsTrue(Stealth.HiddenByCover(true, 6f));
            Assert.IsFalse(Stealth.HiddenByCover(true, 1.5f), "someone walked right into the bush");
            Assert.IsFalse(Stealth.HiddenByCover(false, 6f));
            Assert.IsTrue(Stealth.Behind(eye, fwd, new UnityEngine.Vector3(0f, 0f, -1f)));
            Assert.IsFalse(Stealth.Behind(eye, fwd, new UnityEngine.Vector3(1f, 0f, 0f)), "beside him isn't behind");
        }

        [Test]
        public void Awareness_FasterClose_AndRunningIsLoud()
        {
            Assert.Greater(Stealth.AwarenessRate(1f, 18f, false), Stealth.AwarenessRate(16f, 18f, false));
            Assert.Greater(Stealth.AwarenessRate(8f, 18f, true), Stealth.AwarenessRate(8f, 18f, false));
            Assert.Greater(Stealth.NoiseRange(true, true, 0f), Stealth.NoiseRange(false, true, 0f));
            Assert.AreEqual(0f, Stealth.NoiseRange(false, false, 0f));
            Assert.Less(Stealth.NoiseRange(true, true, 1f), Stealth.NoiseRange(true, true, 0f), "rain covers the footsteps");
        }

        [Test]
        public void TheTrail_LeadsTheDogOnward_FadesAndWaterBreaksIt()
        {
            var t = new HeroTrail();
            for (int i = 0; i <= 20; i++) t.Walk(new UnityEngine.Vector3(i, 0f, 0f), i);
            Assert.AreEqual(7, t.Count, "a mark every 2.5 m (0, 3, 6 … 18)");
            int next = t.NextFor(new UnityEngine.Vector3(0f, 0f, 1f), 5f);
            Assert.Greater(t[next].x, 0f, "the dog goes on toward the hero");
            Assert.AreEqual(-1, t.NextFor(new UnityEngine.Vector3(0f, 0f, 40f), 5f), "nothing to smell from far off");
            t.Fade(HeroTrail.Lifetime + 10f);
            Assert.Less(t.Count, 7, "old marks fade");
            t.Break();
            Assert.AreEqual(0, t.Count);
        }

        [Test]
        public void SearchParties_ByRegion_FewerAtNight_NoneAtZero()
        {
            CollectionAssert.Contains(SearchParties.Party(WildwoodStory.Marsh, 0), HunterKind.Hound);
            CollectionAssert.Contains(SearchParties.Party(WildwoodStory.Road, 0), HunterKind.Guard);
            var s = Fresh(5f);
            Assert.AreEqual(0, SearchParties.Wanted(Fresh(0f), false, 12f));
            Assert.Greater(SearchParties.Wanted(s, false, 12f), SearchParties.Wanted(s, false, 1f));
            Assert.LessOrEqual(SearchParties.Wanted(s, false, 12f), new WildwoodTuning().maxSearchers);
            Assert.GreaterOrEqual(SearchParties.Wanted(Fresh(1f), false, 1f), 1, "even at night one star sends someone");
        }

        [Test]
        public void SearchParties_ChapterNine_WardensWestThenTheArmyInTheFlight()
        {
            CollectionAssert.Contains(SearchParties.PartyNine(Ashvale.Homecoming.HomecomingStory.Meadows, 0), HunterKind.Guard);
            for (int r = Ashvale.Homecoming.HomecomingStory.Meadows; r <= Ashvale.Homecoming.HomecomingStory.Farmsteads; r++)
                for (int i = 0; i < 4; i++)
                    foreach (var k in SearchParties.PartyNine(r, i))
                        Assert.That(k != HunterKind.Soldier && k != HunterKind.ArmyArcher && k != HunterKind.BattleMage, "no army before the betrayal");
            bool soldiers = false, dogs = false, mages = false;
            for (int i = 0; i < 4; i++)
                foreach (var k in SearchParties.PartyNine(Ashvale.Homecoming.HomecomingStory.River, i))
                { soldiers |= k == HunterKind.Soldier; dogs |= k == HunterKind.Hound; mages |= k == HunterKind.BattleMage; }
            Assert.IsTrue(soldiers && dogs && mages, "the flight: soldiers, trackers' dogs and battle mages");
            CollectionAssert.Contains(SearchParties.ExitWatchNine(Ashvale.Homecoming.HomecomingStory.Woods), HunterKind.Soldier);
            CollectionAssert.Contains(SearchParties.Party(WildwoodStory.Road, 0), HunterKind.Guard, "Chapter VII's parties unchanged outside chapter 9");
        }

        [Test]
        public void Rain_ComesInSeededSpells_NeverAtTheChaptersStart()
        {
            int wet = 0, total = 0;
            for (float h = 0f; h < 24f * 14f; h += 0.25f)
            {
                bool r = WildwoodWeather.RainAt(42, h, 0f);
                Assert.AreEqual(r, WildwoodWeather.RainAt(42, h, 0f), "the same game, the same showers");
                if (h < WildwoodWeather.BlockHours) Assert.IsFalse(r, "the chapter opens dry");
                if (r) wet++; total++;
            }
            float share = wet / (float)total;
            Assert.Greater(share, 0.03f, "it does rain");
            Assert.Less(share, 0.35f, "but mostly it doesn't");
        }

        [Test]
        public void TheHiddenDoor_ReadsWolfMoonRavenEye()
        {
            Assert.AreEqual(HiddenDoor.Sign.Wolf, HiddenDoor.TopSign(0));
            Assert.AreEqual(HiddenDoor.Sign.Wolf, HiddenDoor.TopSign(4), "a full turn round");
            CollectionAssert.AreEquivalent(new[] { HiddenDoor.Sign.Wolf, HiddenDoor.Sign.Eye, HiddenDoor.Sign.Raven, HiddenDoor.Sign.Moon },
                new[] { HiddenDoor.TopSign(0), HiddenDoor.TopSign(1), HiddenDoor.TopSign(2), HiddenDoor.TopSign(3) }, "each turn shows another sign");
            Assert.IsTrue(HiddenDoor.Solved(new[] { 0, 3, 2, 1 }));
            Assert.IsFalse(HiddenDoor.Solved(new[] { 2, 0, 1, 3 }), "the start isn't the answer");
            Assert.IsFalse(HiddenDoor.Solved(new[] { 0, 3, 2 }));
        }

        [Test]
        public void Campfires_SaveOnlyAtOneStarOrLess()
        {
            Assert.IsTrue(Fresh(0f).CampfireSaves);
            Assert.IsTrue(Fresh(1f).CampfireSaves);
            Assert.IsFalse(Fresh(1.5f).CampfireSaves);
        }

        [Test]
        public void TheHunt_RunsYouDown_AndWatchesTheWayOut()
        {
            var t = new WildwoodTuning();
            Assert.Greater(4.1f * t.chaseSpeed, 4.5f, "a chasing hunter outpaces the hero walking");
            Assert.Less(4.1f * t.chaseSpeed, 4.5f * 1.6f, "and the hero running outpaces him");
            Assert.Less(SearchParties.ExitWatchUntil, SearchParties.ExitWatchFrom);
            Assert.AreEqual(2, SearchParties.ExitWatch(WildwoodStory.Road).Length);
            Assert.AreEqual(HunterKind.Guard, SearchParties.ExitWatch(WildwoodStory.Road)[0]);
            Assert.AreEqual(HunterKind.Adventurer, SearchParties.ExitWatch(WildwoodStory.OldForest)[0]);
        }

        [Test]
        public void ForestMusic_RisesAtOnce_FallsAfterTheDelay_DrumsInTheFight()
        {
            Assert.AreEqual(WildwoodMusic.Calm, WildwoodMusic.LayerFor(1));
            Assert.AreEqual(WildwoodMusic.Tense, WildwoodMusic.LayerFor(3));
            Assert.AreEqual(WildwoodMusic.Hunt, WildwoodMusic.LayerFor(4));
            var m = new WildwoodMusic();
            Assert.AreEqual(WildwoodMusic.Hunt, m.Update(5, false, 0.5f));
            Assert.AreEqual(WildwoodMusic.Hunt, m.Update(1, false, WildwoodMusic.FallDelay - 1f));
            Assert.AreEqual(WildwoodMusic.Hunt, m.Update(4, false, 0.5f));          // back up: the wait starts over
            Assert.AreEqual(WildwoodMusic.Hunt, m.Update(2, false, WildwoodMusic.FallDelay - 1f));
            Assert.AreEqual(WildwoodMusic.Tense, m.Update(2, false, 1.5f));
            Assert.AreEqual(WildwoodMusic.Hunt, m.Update(0, true, 0.5f));           // Varek's fight: the drums, whatever the stars
        }
    }
}
