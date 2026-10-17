using Ashvale.Combat;
using NUnit.Framework;

namespace Ashvale.Tests
{
    public class DamageCalculatorTests
    {
        static DamageInfo Hit(float amount, DamageType type = DamageType.Physical, float crit = 0f) =>
            new DamageInfo { amount = amount, type = type, critChance = crit, critMultiplier = 1.5f };

        [Test]
        public void NoVariance_NoArmor_DealsBaseDamage()
        {
            var r = DamageCalculator.Compute(Hit(20f), 0f, null, 0.5f, 1f);
            Assert.AreEqual(20f, r.final);
            Assert.IsFalse(r.crit);
        }

        [TestCase(0f, 18f)]
        [TestCase(1f, 22f)]
        public void Variance_IsPlusMinusTenPercent(float roll, float expected)
        {
            Assert.AreEqual(expected, DamageCalculator.Compute(Hit(20f), 0f, null, roll, 1f).final);
        }

        [Test]
        public void Crit_MultipliesByCritMultiplier()
        {
            var r = DamageCalculator.Compute(Hit(20f, DamageType.Fire, crit: 1f), 0f, null, 0.5f, 0f);
            Assert.IsTrue(r.crit);
            Assert.AreEqual(30f, r.final);
        }

        [Test]
        public void Armor_ReducesOnlyPhysical()
        {
            // 50 armor = 50% mitigation
            Assert.AreEqual(10f, DamageCalculator.Compute(Hit(20f), 50f, null, 0.5f, 1f).final);
            Assert.AreEqual(20f, DamageCalculator.Compute(Hit(20f, DamageType.Fire), 50f, null, 0.5f, 1f).final);
        }

        [Test]
        public void ZeroMultiplier_IsImmune()
        {
            var res = new[] { new Resistance(DamageType.Physical, 0f) };
            var r = DamageCalculator.Compute(Hit(50f), 0f, res, 0.5f, 1f);
            Assert.IsTrue(r.immune);
            Assert.AreEqual(0f, r.final);
        }

        [Test]
        public void Weakness_IncreasesDamage()
        {
            var res = new[] { new Resistance(DamageType.Holy, 1.5f) };
            Assert.AreEqual(30f, DamageCalculator.Compute(Hit(20f, DamageType.Holy), 0f, res, 0.5f, 1f).final);
        }

        [Test]
        public void Damage_IsAtLeastOne()
        {
            Assert.AreEqual(1f, DamageCalculator.Compute(Hit(0.2f), 1000f, null, 0f, 1f).final);
        }
    }

    public class ResourcePoolTests
    {
        [Test]
        public void Spend_FailsWithoutEnough_AndSpendsNothing()
        {
            var p = new ResourcePool(50f);
            Assert.IsTrue(p.Spend(30f));
            Assert.IsFalse(p.Spend(30f));
            Assert.AreEqual(20f, p.Current);
        }

        [Test]
        public void Drain_And_Restore_AreClamped()
        {
            var p = new ResourcePool(100f);
            Assert.AreEqual(100f, p.Drain(250f));
            Assert.IsTrue(p.IsEmpty);
            p.Restore(500f);
            Assert.AreEqual(100f, p.Current);
        }

        [Test]
        public void Tick_RegeneratesOverTime_ButNotWhenEmpty()
        {
            var p = new ResourcePool(100f, 10f) { RegenWhenEmpty = false };
            p.Drain(50f);
            p.Tick(2f);
            Assert.AreEqual(70f, p.Current, 0.001f);
            p.Drain(100f);
            p.Tick(5f);
            Assert.AreEqual(0f, p.Current, "a dead/empty pool must not regenerate");
        }

        [Test]
        public void ManaStyle_RegeneratesFromEmpty()
        {
            var p = new ResourcePool(60f, 2f);
            p.Drain(60f);
            p.Tick(3f);
            Assert.AreEqual(6f, p.Current, 0.001f);
        }

        [Test]
        public void SetMax_KeepsRatio()
        {
            var p = new ResourcePool(100f);
            p.Drain(50f);
            p.SetMax(200f);
            Assert.AreEqual(100f, p.Current, 0.001f);
        }
    }
}
