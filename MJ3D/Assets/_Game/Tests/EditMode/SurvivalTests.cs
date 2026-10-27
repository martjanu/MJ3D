using Ashvale.Survival;
using Ashvale.World;
using NUnit.Framework;
using UnityEngine;

namespace Ashvale.Tests
{
    public class GameClockTests
    {
        [Test]
        public void StartsAtStartHour_OnDayOne()
        {
            var c = new GameClock(900f, 8f);
            Assert.AreEqual(1, c.Day);
            Assert.AreEqual(8f, c.Hour, 0.001f);
            Assert.AreEqual("08:00", c.TimeLabel());
            Assert.IsFalse(c.IsNight);
        }

        [Test]
        public void FifteenRealMinutes_IsOneDay()
        {
            var c = new GameClock(900f, 8f);
            int newDays = c.Tick(900f);
            Assert.AreEqual(1, newDays);
            Assert.AreEqual(2, c.Day);
            Assert.AreEqual(8f, c.Hour, 0.001f);
        }

        [Test]
        public void TickInSmallSteps_MatchesOneBigStep()
        {
            var a = new GameClock(900f, 8f);
            var b = new GameClock(900f, 8f);
            for (int i = 0; i < 6000; i++) a.Tick(1f / 60f);
            b.Tick(100f);
            Assert.AreEqual(b.TotalMinutes, a.TotalMinutes, 0.01);
        }

        [Test]
        public void NightAndDayBoundaries()
        {
            var c = new GameClock(900f, 19.9f, 6f, 20f);
            Assert.IsFalse(c.IsNight);
            c.AdvanceHours(0.2f);
            Assert.IsTrue(c.IsNight);
            c.AdvanceHours(9.95f);   // ~06:05 next day
            Assert.IsFalse(c.IsNight);
            Assert.AreEqual(2, c.Day);
        }

        [Test]
        public void AdvanceHours_CountsEveryNewDay()
        {
            var c = new GameClock(900f, 22f);
            Assert.AreEqual(2, c.AdvanceHours(30f));   // Day 1 22:00 -> Day 3 04:00
            Assert.AreEqual(3, c.Day);
            Assert.AreEqual(4f, c.Hour, 0.001f);
        }

        [Test]
        public void RealSecondsFor_ConvertsGameHours()
        {
            var c = new GameClock(900f, 8f);
            Assert.AreEqual(225f, c.RealSecondsFor(6f), 0.01f);
        }
    }

    public class SurvivalNeedsTests
    {
        SurvivalConfig cfg;

        bool cheatWas;

        // the no-hunger cheat is a static toggle restored from PlayerPrefs; tests need real hunger
        [SetUp] public void SetUp() { cfg = ScriptableObject.CreateInstance<SurvivalConfig>(); cheatWas = SurvivalNeeds.CheatNoHunger; SurvivalNeeds.CheatNoHunger = false; }
        [TearDown] public void TearDown() { Object.DestroyImmediate(cfg); SurvivalNeeds.CheatNoHunger = cheatWas; }

        [Test]
        public void StartsFullAndRested()
        {
            var n = new SurvivalNeeds(cfg);
            Assert.AreEqual(1f, n.Satiety);
            Assert.AreEqual(0f, n.Fatigue);
            Assert.IsFalse(n.Hungry || n.Tired || n.Starved || n.Exhausted);
        }

        [Test]
        public void TwelveMinutes_StarvesAndExhausts()
        {
            var n = new SurvivalNeeds(cfg);
            n.Tick(cfg.secondsFullToStarved * 0.5f);
            Assert.AreEqual(0.5f, n.Satiety, 0.001f);
            Assert.AreEqual(0.5f, n.Fatigue, 0.001f);
            n.Tick(cfg.secondsFullToStarved * 0.5f);
            Assert.IsTrue(n.Starved);
            Assert.IsTrue(n.Exhausted);
        }

        [Test]
        public void PenaltyThresholds()
        {
            var n = new SurvivalNeeds(cfg);
            n.Tick(cfg.secondsFullToStarved * 0.74f);
            Assert.IsFalse(n.Hungry);
            Assert.IsFalse(n.Tired);
            n.Tick(cfg.secondsFullToStarved * 0.02f);
            Assert.IsTrue(n.Hungry);   // satiety 0.24 < 0.25
            Assert.IsTrue(n.Tired);    // fatigue 0.76 > 0.75
        }

        [Test]
        public void Eat_ClampsToFull()
        {
            var n = new SurvivalNeeds(cfg);
            n.Tick(cfg.secondsFullToStarved * 0.2f);
            Assert.AreEqual(0.2f, n.Eat(0.35f), 0.001f);
            Assert.AreEqual(1f, n.Satiety);
        }

        [Test]
        public void RateMultipliers_SlowOrSpeedUp()
        {
            var n = new SurvivalNeeds(cfg);
            n.Tick(100f, 0.5f, 2f);
            Assert.AreEqual(1f - 50f / cfg.secondsFullToStarved, n.Satiety, 0.0001f);
            Assert.AreEqual(200f / cfg.secondsRestedToCollapse, n.Fatigue, 0.0001f);
        }

        [Test]
        public void SatietyAfter_PredictsTick_WithoutChangingAnything()
        {
            var n = new SurvivalNeeds(cfg);
            float predicted = n.SatietyAfter(n.Satiety, 300f, 0.5f);
            Assert.AreEqual(1f, n.Satiety);
            n.Tick(300f, 0.5f, 0f);
            Assert.AreEqual(predicted, n.Satiety, 0.0001f);
            Assert.AreEqual(0f, n.SatietyAfter(0.1f, cfg.secondsFullToStarved, 1f));   // clamps at empty
        }

        [Test]
        public void StarvesInSleep_OnlyWhenTheNightEmptiesTheBar()
        {
            var n = new SurvivalNeeds(cfg);
            float night = cfg.secondsFullToStarved * 0.6f;   // burns 0.3 of the bar at half rate
            Assert.IsTrue(n.StarvesInSleep(0.3f, night, 0.5f));
            Assert.IsTrue(n.StarvesInSleep(0.305f, night, 0.5f));   // waking with crumbs counts as starving
            Assert.IsFalse(n.StarvesInSleep(0.35f, night, 0.5f));
            SurvivalNeeds.CheatNoHunger = true;
            Assert.IsFalse(n.StarvesInSleep(0f, night, 0.5f));
        }

        [Test]
        public void Vitality_SlowsNeeds_WithFloor()
        {
            Assert.AreEqual(1f, SurvivalNeeds.VitalityRate(cfg, 5f, 5f), 0.0001f);
            Assert.Less(SurvivalNeeds.VitalityRate(cfg, 10f, 5f), 1f);
            Assert.AreEqual(cfg.minRateFromVitality, SurvivalNeeds.VitalityRate(cfg, 500f, 5f), 0.0001f);
            Assert.AreEqual(1f, SurvivalNeeds.VitalityRate(cfg, 3f, 5f), 0.0001f);   // never faster than normal
        }
    }

    public class DayNightTests
    {
        [Test]
        public void Daylight_ZeroAtNight_FullAtNoon()
        {
            Assert.AreEqual(0f, DayNightLighting.Daylight(2f, 6f, 20f));
            Assert.AreEqual(0f, DayNightLighting.Daylight(21f, 6f, 20f));
            Assert.AreEqual(1f, DayNightLighting.Daylight(13f, 6f, 20f), 0.001f);
            Assert.Greater(DayNightLighting.Daylight(6.5f, 6f, 20f), 0f);
        }
    }
}
