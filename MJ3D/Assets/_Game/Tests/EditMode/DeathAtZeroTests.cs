using Ashvale.Combat;
using NUnit.Framework;
using UnityEngine;

namespace Ashvale.Tests
{
    /// <summary>
    /// 0 HP is always a death (the user, 2026-11-17: dying of thirst in Chapter VIII left him standing at 0 HP, and
    /// "make sure future chapters can't have this problem"): harm with no blow behind it kills, Kill() kills even
    /// after the health was drained straight to 0, and every death is told once.
    /// </summary>
    public class DeathAtZeroTests
    {
        static Damageable Make(out GameObject go)
        {
            go = new GameObject("Body");
            var d = go.AddComponent<Damageable>();
            d.Configure(100f, 0f, 0f, null, default);
            return d;
        }

        [Test]
        public void Suffer_ThatEmptiesHim_IsADeath_ToldOnce()
        {
            var d = Make(out var go);
            try
            {
                int deaths = 0; d.Died += () => deaths++;
                d.Suffer(60f); Assert.AreEqual(0, deaths); Assert.IsTrue(d.IsAlive);
                d.Suffer(60f); Assert.AreEqual(1, deaths); Assert.IsFalse(d.IsAlive);
                d.Suffer(10f); d.Kill(); Assert.AreEqual(1, deaths, "told once");
            }
            finally { Object.DestroyImmediate(go); }
        }

        [Test]
        public void Kill_AfterAStraightDrainToZero_StillKills()
        {
            var d = Make(out var go);
            try
            {
                int deaths = 0; d.Died += () => deaths++;
                d.Health.Drain(100f);              // the old way: health gone, no death told
                Assert.AreEqual(0, deaths);
                d.Kill();
                Assert.AreEqual(1, deaths, "the death that was missing");
                d.Revive(); Assert.IsTrue(d.IsAlive);
            }
            finally { Object.DestroyImmediate(go); }
        }

        [Test]
        public void Suffer_KeepsToTheFloor_AndInvulnerableTakesNothing()
        {
            var d = Make(out var go);
            try
            {
                d.HealthFloor = 30f; d.Suffer(500f); Assert.AreEqual(30f, d.Health.Current, 0.01f);
                d.HealthFloor = 0f; d.Invulnerable = true; d.Suffer(500f); Assert.AreEqual(30f, d.Health.Current, 0.01f);
            }
            finally { Object.DestroyImmediate(go); }
        }
    }
}
