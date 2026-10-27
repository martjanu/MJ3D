using System.Collections.Generic;
using System.Linq;
using Ashvale.Items;
using Ashvale.Quests;
using NUnit.Framework;
using UnityEditor;

namespace Ashvale.Tests
{
    /// <summary>
    /// The shipped data holds together: ids are unique (saves find things by id) and what quests point at exists.
    /// A rename or a deleted asset fails here instead of in a player's save.
    /// </summary>
    public class DataIntegrityTests
    {
        static GameDatabase Db()
        {
            var db = AssetDatabase.LoadAssetAtPath<GameDatabase>("Assets/_Game/Data/GameDatabase.asset");
            Assert.IsNotNull(db, "Assets/_Game/Data/GameDatabase.asset is missing");
            return db;
        }

        static void AssertUnique(string what, IEnumerable<string> ids)
        {
            var list = ids.ToList();
            Assert.IsFalse(list.Any(string.IsNullOrEmpty), what + ": an entry has no id (or the asset is missing)");
            var dupes = list.GroupBy(i => i).Where(g => g.Count() > 1).Select(g => g.Key).ToList();
            Assert.IsEmpty(dupes, what + " ids used twice: " + string.Join(", ", dupes));
        }

        [Test]
        public void Ids_AreUnique_AndNoEntryIsMissing()
        {
            var db = Db();
            AssertUnique("items", db.items.Select(i => i != null ? i.id : null));
            AssertUnique("skills", db.skills.Select(s => s != null ? s.id : null));
            AssertUnique("shops", db.shops.Select(s => s != null ? s.id : null));
            AssertUnique("quests", db.quests.Select(q => q != null ? q.id : null));
            AssertUnique("residents", db.residents.Select(n => n != null ? n.id : null));
        }

        [Test]
        public void Quests_PointAtThingsThatExist()
        {
            var db = Db();
            var questIds = new HashSet<string>(db.quests.Where(q => q != null).Select(q => q.id));
            var problems = new List<string>();
            foreach (var q in db.quests.Where(q => q != null))
            {
                if (!string.IsNullOrEmpty(q.requires) && !questIds.Contains(q.requires)) problems.Add(q.id + " requires unknown quest " + q.requires);
                if (q.reward.item != null && db.FindItem(q.reward.item.id) == null) problems.Add(q.id + " rewards " + q.reward.item.id + ", not in the database");
                if (q.objectives == null) continue;
                foreach (var o in q.objectives)
                {
                    if (o.kind != ObjectiveKind.Collect || string.IsNullOrEmpty(o.key)) continue;
                    bool found = o.key.Contains("*") ? db.items.Any(i => i != null && ItemDefinition.IdMatches(o.key, i.id)) : db.FindItem(o.key) != null;
                    if (!found) problems.Add(q.id + " collects " + o.key + ", which no item matches");
                }
            }
            Assert.IsEmpty(problems, string.Join("\n", problems));
        }

        /// <summary>NpcDefinition.Current takes the last entry that has started: an unsorted schedule keeps a person at
        /// its last entry all day (Kael Draven sat at the inn door until this test).</summary>
        [Test]
        public void NpcSchedules_AreSortedByStartHour()
        {
            var problems = new List<string>();
            foreach (var guid in AssetDatabase.FindAssets("t:NpcDefinition", new[] { "Assets/_Game/Data" }))
            {
                var def = AssetDatabase.LoadAssetAtPath<Npc.NpcDefinition>(AssetDatabase.GUIDToAssetPath(guid));
                if (def == null || def.schedule == null) continue;
                for (int i = 1; i < def.schedule.Length; i++)
                    if (def.schedule[i].startHour < def.schedule[i - 1].startHour) { problems.Add(def.id + ": " + def.schedule[i - 1].startHour + " before " + def.schedule[i].startHour); break; }
            }
            Assert.IsEmpty(problems, string.Join("\n", problems));
        }

        [Test]
        public void VellmarkJobBoard_EveryJobHasItsQuest_AfterTheTrial_AndPaysAfterTheCut()
        {
            var db = Db();
            var all = new System.Collections.Generic.List<City.GuildJobs.Job>(City.GuildJobs.TierC);
            all.AddRange(City.GuildJobs.TierB);
            Assert.IsTrue(System.Array.Exists(City.GuildJobs.TierB, j => j.quest == City.GuildJobs.RequiredB), "the required B → A job must be in its tier");
            foreach (var j in all)
            {
                var q = db.FindQuest(j.quest);
                Assert.IsNotNull(q, "job " + j.title + ": quest " + j.quest + " is not in the GameDatabase");
                Assert.AreEqual(City.VellmarkStory.TrialQuest, q.requires, j.quest + " must need the trial (rank C) first");
                Assert.AreEqual(j.Net, q.reward.gold, j.quest + ": the quest's gold is the pay after the guild's cut");
                Assert.Greater(j.Net, 0, j.quest);
                Assert.IsNotEmpty(q.objectives, j.quest);
            }
            Assert.LessOrEqual(City.GuildJobs.TierSize, City.GuildJobs.TierC.Length, "a tier must offer at least as many jobs as it asks for");
            Assert.LessOrEqual(City.GuildJobs.TierSize, City.GuildJobs.TierB.Length, "a tier must offer at least as many jobs as it asks for");
        }
    }
}
