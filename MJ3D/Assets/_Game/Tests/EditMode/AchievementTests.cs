using System.IO;
using System.Linq;
using Ashvale.Platform;
using NUnit.Framework;
using UnityEngine;

namespace Ashvale.Tests
{
    public class AchievementTests
    {
        [Test]
        public void Ids_AreUnique_AndSteamShaped()
        {
            var ids = Achievements.All.Select(a => a.id).ToList();
            Assert.AreEqual(ids.Count, ids.Distinct().Count(), "an achievement id is used twice");
            foreach (var a in Achievements.All)
            {
                StringAssert.IsMatch("^ACH_[A-Z0-9_]+$", a.id);
                Assert.IsFalse(string.IsNullOrEmpty(a.name) || string.IsNullOrEmpty(a.description), a.id + " needs a name and description");
                Assert.IsTrue(a.level > 0 ^ !string.IsNullOrEmpty(a.flag), a.id + " needs exactly one of: a flag, a level");
            }
        }

        [Test]
        public void EveryFlag_IsOneTheGameReallySets()
        {
            var scripts = Path.Combine(Application.dataPath, "_Game", "Scripts");
            var code = string.Join("\n", Directory.GetFiles(scripts, "*.cs", SearchOption.AllDirectories)
                .Where(f => !f.EndsWith("Achievements.cs")).Select(File.ReadAllText));
            var missing = Achievements.All.Where(a => !string.IsNullOrEmpty(a.flag) && !code.Contains("\"" + a.flag + "\"")).Select(a => a.flag).ToList();
            Assert.IsEmpty(missing, "achievement flags no script mentions (typo or renamed): " + string.Join(", ", missing));
        }
    }
}
