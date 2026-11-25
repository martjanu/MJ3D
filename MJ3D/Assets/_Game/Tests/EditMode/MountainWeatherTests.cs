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
        public void WetThrough_HeWarmsNot_ButStillGetsColder()
        {
            Assert.AreEqual(0.6f, MountainWeather.ColdStep(0.6f, 30f, -10f, 0f, 0.5f, 1f), 1e-5f, "by a fire, still wet: no warmer");
            Assert.Greater(MountainWeather.ColdStep(0.6f, 30f, -10f, 0f, 0.5f, 0f), 0.6f, "away from it: colder");
            Assert.Less(MountainWeather.ColdStep(0.6f, 30f, -10f, 0f, 0f, 1f), 0.6f, "dry: the fire warms him");
        }

        [Test]
                public void PlainSnowNeverSlows_ABlizzardDoes_AndComesLikeASandstorm()
        {
            Assert.AreEqual(1f, Ashvale.Mountain.MountainClimate.SnowSlow(Snowfall.Light, 1f, false));
            Assert.AreEqual(1f, Ashvale.Mountain.MountainClimate.SnowSlow(Snowfall.Clear, 0.9f, false), "the last of a blizzard's snow, the sky already clearing");
            Assert.AreEqual(0.5f, Ashvale.Mountain.MountainClimate.SnowSlow(Snowfall.Blizzard, 1f, false), 0.001f);
            Assert.AreEqual(0.85f, Ashvale.Mountain.MountainClimate.SnowSlow(Snowfall.Blizzard, 1f, true), 0.001f);
            Assert.AreEqual(1f, Ashvale.Mountain.MountainClimate.SnowSlow(Snowfall.Blizzard, 0.3f, false), "it hasn't closed in yet");
            int storms = 0;
            for (int day = 2; day < 402; day++)
            {
                float a, b;
                if (!Ashvale.Mountain.MountainClimate.RollStorm(1234, day, Ashvale.Mountain.MountainClimate.StormChancePerDay, out a, out b)) continue;
                storms++;
                Assert.GreaterOrEqual(a, (day - 1) * 24f + 6f); Assert.LessOrEqual(a, (day - 1) * 24f + 20f);
                Assert.GreaterOrEqual(b - a, 6f); Assert.LessOrEqual(b - a, 48f);
            }
            Assert.Greater(storms, 80); Assert.Less(storms, 160);   // three days in ten
            float x, y2;
            Assert.IsFalse(Ashvale.Mountain.MountainClimate.RollStorm(1234, 1, 1f, out x, out y2), "never on the first day");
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
        public void TheCold_HasNoCeiling_ColderIsFaster_AndClothesOnlySlowIt()
        {
            // colder air chills faster, and goes on getting faster below "freezing"
            float mild = MountainWeather.ColdPerSecond(0f, 0f, 0f), hard = MountainWeather.ColdPerSecond(MountainWeather.Freezing, 0f, 0f), worse = MountainWeather.ColdPerSecond(-30f, 0f, 0f);
            Assert.Greater(hard, mild); Assert.Greater(worse, hard);
            Assert.AreEqual(1f / MountainWeather.SecondsToFreeze, hard, 0.00001f);
            // warm clothes come off the air's bite: in hard cold they slow it and the best of them never stop it
            float furs = MountainWeather.ColdPerSecond(-30f, 0.64f, 0f), everything = MountainWeather.ColdPerSecond(-30f, 5f, 0f);
            Assert.Less(furs, worse); Assert.Greater(everything, 0f);
            // so in chilling air he always freezes in the end, whatever he wears
            float cold = 0f;
            for (int i = 0; i < 20000 && cold < 1f; i++) cold = MountainWeather.ColdStep(cold, 1f, -5f, 0.64f, 0f, false);
            Assert.AreEqual(1f, cold, 0.0001f);
            // in mild cold enough of them stop it altogether: the mine asks a hat and mittens' worth, and no more
            float mine = MountainWeather.WarmthNeeded(MountainWeather.MineCelsius);
            Assert.That(mine, Is.InRange(0.15f, 0.2201f), "a fur hat (0.12) and mittens (0.10) must be enough in the mine");
            Assert.AreEqual(0f, MountainWeather.ColdPerSecond(MountainWeather.MineCelsius, 0.22f, 0f), 0.000001f);
            Assert.Greater(MountainWeather.ColdPerSecond(MountainWeather.MineCelsius, 0.12f, 0f), 0f, "the hat alone isn't");
            // wet is faster, and chills even in mild air
            Assert.Greater(MountainWeather.ColdPerSecond(-5f, 0f, 1f), MountainWeather.ColdPerSecond(-5f, 0f, 0f) * 4f - 0.00001f);
            Assert.Greater(MountainWeather.ColdPerSecond(15f, 0f, 1f), 0f);
            // the nearer the fire the warmer: all its heat close by, less further off, none at its edge
            Assert.AreEqual(1f, Ashvale.Mountain.WarmthSource.HeatAt(0.5f, 3.5f)); Assert.AreEqual(0f, Ashvale.Mountain.WarmthSource.HeatAt(3.5f, 3.5f));
            Assert.Greater(Ashvale.Mountain.WarmthSource.HeatAt(1.5f, 3.5f), Ashvale.Mountain.WarmthSource.HeatAt(3f, 3.5f));
            float close = MountainWeather.ColdStep(0.5f, 10f, -30f, 0f, 0f, 1f), far = MountainWeather.ColdStep(0.5f, 10f, -30f, 0f, 0f, 0.1f), none = MountainWeather.ColdStep(0.5f, 10f, -30f, 0f, 0f, 0f);
            Assert.Less(close, far); Assert.Less(far, none);
            Assert.Greater(far, 0.5f, "at the edge of its light, in hard frost, the cold still wins");
            // a fire warms him however cold it is; mild dry air does too, slowly
            Assert.Less(MountainWeather.ColdStep(0.8f, 10f, -30f, 0f, 0f, true), 0.8f);
            float inMild = MountainWeather.ColdStep(0.8f, 10f, 12f, 0f, 0f, false);
            Assert.Less(inMild, 0.8f); Assert.Greater(inMild, MountainWeather.ColdStep(0.8f, 10f, 12f, 0f, 0f, true));
        }

        [Test]
        public void Water_Soaks_AFireDries_SnowDoesNotWet()
        {
            Assert.Less(MountainWeather.WetStep(0f, 2f, true, Snowfall.Clear, false, false), 0.25f, "two seconds of wading only start to wet him");
            Assert.AreEqual(1f, MountainWeather.WetStep(0f, 12f, true, Snowfall.Clear, false, false), 0.0001f, "twelve soak him through");
            Assert.AreEqual(0f, MountainWeather.WetStep(1f, 40f, false, Snowfall.Clear, true, false), 0.0001f, "forty seconds right by a fire dry him");
            float byFire = MountainWeather.WetStep(1f, 10f, false, Snowfall.Blizzard, true, false);
            float indoors = MountainWeather.WetStep(1f, 10f, false, Snowfall.Blizzard, false, true);
            float outdoors = MountainWeather.WetStep(1f, 10f, false, Snowfall.Clear, false, false);
            Assert.Less(byFire, indoors); Assert.Less(indoors, outdoors); Assert.Less(outdoors, 1f);
            Assert.AreEqual(0f, MountainWeather.WetStep(0f, 600f, false, Snowfall.Light, false, false), "falling snow doesn't wet him");
            Assert.AreEqual(0f, MountainWeather.WetStep(0f, 600f, false, Snowfall.Blizzard, false, false), "nor a blizzard");
            Assert.AreEqual(0f, MountainWeather.WetStep(0.01f, 60f, false, Snowfall.Clear, true, false));
            // warm clothes warm him up a little faster by a fire, dry only (2026-11-23)
            Assert.Less(MountainWeather.ColdStep(0.8f, 5f, -10f, 0.8f, 0f, 1f), MountainWeather.ColdStep(0.8f, 5f, -10f, 0f, 0f, 1f) + 0.0001f);
            Assert.AreEqual(1.5f, MountainWeather.WarmFaster(1f), 0.0001f); Assert.AreEqual(1f, MountainWeather.WarmFaster(0f), 0.0001f);
        }
    }
}
