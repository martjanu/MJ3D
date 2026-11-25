using System.IO;
using System.Linq;
using Ashvale.Combat;
using Ashvale.UI;
using NUnit.Framework;
using UnityEngine;

namespace Ashvale.Tests
{
    /// <summary>A health bar over every monster in the game (the user, 2026-11-25).</summary>
    public class EnemyHealthBarTests
    {
        [Test]
        public void TheRig_CarriesTheBars()
        {
            var root = Resources.Load<GameObject>("GameRoot");
            Assert.IsNotNull(root, "GameRoot prefab");
            Assert.IsNotNull(root.GetComponentInChildren<EnemyHealthBars>(true), "GameRoot has no EnemyHealthBars: no monster would get a bar");
        }

        [Test]
        public void EveryMonsterThatIsNotAnEnemyAI_IsTracked()
        {
            // anything put on the Enemy layer by hand (not through EnemyFactory) is a foe without an EnemyAI: it must
            // join the bars itself
            var scripts = Path.Combine(Application.dataPath, "_Game", "Scripts");
            var missing = Directory.GetFiles(scripts, "*.cs", SearchOption.AllDirectories)
                .Where(f => { var s = File.ReadAllText(f); return s.Contains("layer = Layers.Enemy") && !s.Contains("EnemyHealthBars.Track"); })
                .Select(Path.GetFileName).ToList();
            Assert.IsEmpty(missing, "a hand-made monster without a health bar: " + string.Join(", ", missing));
        }

        [Test]
        public void Tracked_DropOut_WhenDestroyed_OrUntracked()
        {
            int before = EnemyHealthBars.TrackedCount;
            var a = new GameObject("bar test a").AddComponent<Damageable>();
            var b = new GameObject("bar test b").AddComponent<Damageable>();
            var owner = new GameObject("bar test c");
            try
            {
                EnemyHealthBars.Track(a, "A", () => Vector3.zero);
                EnemyHealthBars.Track(a, "A again", () => Vector3.zero);   // once only
                EnemyHealthBars.Track(b, "B", () => Vector3.zero);
                EnemyHealthBars.TrackScripted(owner, "C", () => Vector3.zero, () => 3f, () => 5f);
                Assert.AreEqual(before + 3, EnemyHealthBars.TrackedCount);
                EnemyHealthBars.Untrack(b);
                Assert.AreEqual(before + 2, EnemyHealthBars.TrackedCount);
                Object.DestroyImmediate(a.gameObject);
                Object.DestroyImmediate(owner);
                Assert.AreEqual(before, EnemyHealthBars.TrackedCount);
            }
            finally
            {
                if (a != null) Object.DestroyImmediate(a.gameObject);
                if (b != null) Object.DestroyImmediate(b.gameObject);
                if (owner != null) Object.DestroyImmediate(owner);
            }
        }
    }
}
