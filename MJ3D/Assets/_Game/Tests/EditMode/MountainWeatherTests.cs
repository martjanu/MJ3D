using Ashvale.Survival;
using NUnit.Framework;

namespace Ashvale.Tests
{
    /// <summary>Chapter VIII's weather (<see cref="MountainWeather"/>): higher and later at night is colder, a blizzard
    /// is warmer, days differ but repeat, and wetness soaks, dries and makes the cold work harder.</summary>
    public class MountainWeatherTests
    {
        [Test]
        public void Higher_IsColder()
        {
            Assert.Less(MountainWeather.Celsius(2000f, 12f, 1, Snowfall.Clear), MountainWeather.Celsius(600f, 12f, 1, Snowfall.Clear));
            Assert.AreEqual(MountainWeather.LapsePer100m * 10f,
                MountainWeather.Celsius(1000f, 12f, 3, Snowfall.Clear) - MountainWeather.Celsius(2000f, 12f, 3, Snowfall.Clear), 0.001f);
        }

        [Test]
        public void TheNight_IsMuchColderThanTheDay()
        {
            float noon = MountainWeather.Celsius(1500f, 14f, 2, Snowfall.Clear), night = MountainWeather.Celsius(1500f, 2f, 2, Snowfall.Clear);
            Assert.AreEqual(MountainWeather.DayRise + MountainWeather.NightDrop, noon - night, 0.01f);
            Assert.Greater(MountainWeather.NightDrop, MountainWeather.DayRise, "the nights are the deep side of the day");
        }

        [Test]
        public void ABlizzard_IsWarmerThanAClearSky()
        {
            float clear = MountainWeather.Celsius(1500f, 3f, 4, Snowfall.Clear);
            Assert.Greater(MountainWeather.Celsius(1500f, 3f, 4, Snowfall.Blizzard), MountainWeather.Celsius(1500f, 3f, 4, Snowfall.Light));
            Assert.Greater(MountainWeather.Celsius(1500f, 3f, 4, Snowfall.Light), clear);
        }

        [Test]
        public void Days_Differ_ButEachDayIsAlwaysTheSame()
        {
            bool differ = false;
            for (int d = 1; d < 20; d++)
            {
                float o = MountainWeather.DayOffset(d);
                Assert.AreEqual(o, MountainWeather.DayOffset(d));
                Assert.That(o, Is.InRange(-5f, 3f));
                if (System.Math.Abs(o - MountainWeather.DayOffset(1)) > 0.5f) differ = true;
            }
            Assert.IsTrue(differ);
        }

        [Test]
        public void Ambient_IsFineWhenMild_AndTheWorstAtFreezing()
        {
            Assert.AreEqual(0f, MountainWeather.Ambient(15f));
            Assert.AreEqual(0f, MountainWeather.Ambient(MountainWeather.Comfortable), 0.0001f);
            Assert.AreEqual(-1f, MountainWeather.Ambient(MountainWeather.Freezing), 0.0001f);
            Assert.AreEqual(-1f, MountainWeather.Ambient(-40f));
        }

        [Test]
        public void Wet_IsColder_AndColdWorksFaster()
        {
            float dry = MountainWeather.ColdTarget(-0.4f, 0.2f, 0f), wet = MountainWeather.ColdTarget(-0.4f, 0.2f, 1f);
            Assert.Less(wet, dry);
            Assert.Less(MountainWeather.ColdTarget(0f, 0f, 1f), 0f, "soaked, he gets cold even in mild air");
            Assert.Greater(MountainWeather.ColdRate(1f), MountainWeather.ColdRate(0.3f));
            Assert.AreEqual(1f, MountainWeather.ColdRate(0f));
        }

        [Test]
        public void Water_Soaks_AFireDries_SnowWetsSlowly()
        {
            float w = MountainWeather.WetStep(0f, 2f, true, Snowfall.Clear, false, false);
            Assert.AreEqual(1f, w, 0.0001f, "two seconds in the water soak him through");
            float byFire = MountainWeather.WetStep(1f, 10f, false, Snowfall.Blizzard, true, false);
            float indoors = MountainWeather.WetStep(1f, 10f, false, Snowfall.Blizzard, false, true);
            float outdoors = MountainWeather.WetStep(1f, 10f, false, Snowfall.Clear, false, false);
            Assert.Less(byFire, indoors); Assert.Less(indoors, outdoors); Assert.Less(outdoors, 1f);
            Assert.Greater(MountainWeather.WetStep(0f, 60f, false, Snowfall.Light, false, false), 0f, "falling snow wets him");
            Assert.AreEqual(0f, MountainWeather.WetStep(0.01f, 60f, false, Snowfall.Clear, true, false));
        }
    }
}
