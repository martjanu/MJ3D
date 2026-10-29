using Ashvale.Wildwood;
using NUnit.Framework;

namespace Ashvale.Tests
{
    /// <summary>The fen fire's spread (<see cref="FireGrid"/>): the same every time, stopped by water, faster downwind, it
    /// burns out, and it runs about as fast as the design asks through dry grass.</summary>
    public class FenFireTests
    {
        static FireGrid Field(int seed)
        {
            var g = new FireGrid(40, 40, 2f, seed);
            g.Ignite(20, 10);
            return g;
        }

        [Test]
        public void TheSameFire_BurnsTheSameWay()
        {
            var a = Field(7); var b = Field(7);
            for (int i = 0; i < 120; i++) { a.Tick(); b.Tick(); }
            Assert.AreEqual(a.BurningCount, b.BurningCount);
            Assert.AreEqual(a.BurntCount, b.BurntCount);
            for (int z = 0; z < 40; z++) for (int x = 0; x < 40; x++) Assert.AreEqual(a.StateAt(x, z), b.StateAt(x, z));
        }

        [Test]
        public void Water_StopsIt()
        {
            var g = new FireGrid(40, 40, 2f, 3);
            for (int x = 0; x < 40; x++) { g.SetFuel(x, 20, Fuel.None); g.SetFuel(x, 21, Fuel.None); }   // a channel right across
            g.Ignite(20, 5);
            g.RunToEnd();
            for (int z = 22; z < 40; z++) for (int x = 0; x < 40; x++) Assert.AreEqual(CellFire.Unburnt, g.StateAt(x, z), "fire crossed the water at " + x + "," + z);
            Assert.Greater(g.BurntCount, 200);
        }

        [Test]
        public void Downwind_RunsFurther_AndItBurnsOut()
        {
            var g = Field(11);   // the wind blows +z
            for (int i = 0; i < 80; i++) g.Tick();   // 20 s
            int up = 0, down = 0;
            for (int z = 0; z < 40; z++) for (int x = 0; x < 40; x++)
                if (g.StateAt(x, z) != CellFire.Unburnt) { if (z > 10) down = System.Math.Max(down, z - 10); else up = System.Math.Max(up, 10 - z); }
            Assert.Greater(down, up * 2, "downwind " + down + " cells, upwind " + up);
            g.RunToEnd();
            Assert.IsFalse(g.Active);
        }

        [Test]
        public void ThroughDryGrass_TheFrontRunsAbout1To2MetresASecond()
        {
            var g = new FireGrid(10, 120, 2f, 5);
            g.Ignite(5, 0);
            for (int i = 0; i < 120; i++) g.Tick();   // 30 s
            int reach = 0;
            for (int z = 0; z < 120; z++) for (int x = 0; x < 10; x++) if (g.StateAt(x, z) != CellFire.Unburnt) reach = System.Math.Max(reach, z);
            float speed = reach * 2f / 30f;
            Assert.That(speed, Is.InRange(1f, 2.6f), "front speed " + speed + " m/s");
        }
    }
}
