using System.Collections.Generic;
using Ashvale.Dialogue;
using Ashvale.Npc;
using NUnit.Framework;
using UnityEngine;

namespace Ashvale.Tests
{
    class FakeWorld : IDialogueWorld
    {
        public readonly StoryFlags flags = new StoryFlags();
        public int gold = 60;
        public readonly Dictionary<string, int> items = new Dictionary<string, int>();
        public readonly List<string> log = new List<string>();
        public float charisma = 5f;

        public bool HasFlag(string f) => flags.Has(f);
        public void SetFlag(string f, bool on) { flags.Set(f, on); log.Add((on ? "+" : "-") + f); }
        public int Gold => gold;
        public bool SpendGold(int a) { if (gold < a) return false; gold -= a; log.Add("spend " + a); return true; }
        public void GiveGold(int a) { gold += a; }
        public int ItemCount(string id) => items.TryGetValue(id, out var n) ? n : 0;
        public bool GiveItem(string id, int c) { items[id] = ItemCount(id) + c; return true; }
        public bool TakeItem(string id, int c) { if (ItemCount(id) < c) return false; items[id] -= c; return true; }
        public int QuestState(string id) => 0;
        public void StartQuest(string id) { log.Add("quest " + id); }
        public void CompleteQuest(string id) { }
        public void OpenService(string id) { log.Add("service " + id); }
        public void GiveXp(int a) { log.Add("xp " + a); }
        public float Charisma => charisma;
    }

    public class DialogueRunnerTests
    {
        DialogueGraph graph;

        static DialogueCondition C(ConditionKind k, string key = "", int v = 0) => new DialogueCondition { kind = k, key = key, value = v };
        static DialogueEffect E(EffectKind k, string key = "", int v = 0) => new DialogueEffect { kind = k, key = key, value = v };

        [SetUp]
        public void SetUp()
        {
            graph = ScriptableObject.CreateInstance<DialogueGraph>();
            graph.nodes = new[]
            {
                new DialogueNode { id = "registered", entry = true, entryConditions = new[] { C(ConditionKind.FlagSet, "reg") }, line = "Welcome back.", choices = new[] { new DialogueChoice { text = "Bye", next = "" } } },
                new DialogueNode { id = "start", entry = true, line = "Register for 20?", choices = new[]
                {
                    new DialogueChoice { text = "Pay", next = "done", conditions = new[] { C(ConditionKind.GoldAtLeast, "", 20) }, effects = new[] { E(EffectKind.SpendGold, "", 20), E(EffectKind.SetFlag, "reg") } },
                    new DialogueChoice { text = "Shop", next = "", effects = new[] { E(EffectKind.OpenService, "shop_x") } },
                    new DialogueChoice { text = "Charming", next = "done", conditions = new[] { C(ConditionKind.CharismaAtLeast, "", 8) } },
                    new DialogueChoice { text = "No", next = "" }
                } },
                new DialogueNode { id = "done", line = "Done.", onEnter = new[] { E(EffectKind.GiveXp, "", 10) } }
            };
        }

        [TearDown] public void TearDown() => Object.DestroyImmediate(graph);

        [Test]
        public void EntryNodes_TriedInOrder_FirstPassingWins()
        {
            var w = new FakeWorld();
            var r = new DialogueRunner(w);
            Assert.IsTrue(r.Start(graph));
            Assert.AreEqual("start", r.Node.id);
            w.flags.Set("reg", true);
            r.Start(graph);
            Assert.AreEqual("registered", r.Node.id);
        }

        [Test]
        public void Choices_FilteredByConditions_MaxThree()
        {
            var w = new FakeWorld { gold = 5, charisma = 5f };
            var r = new DialogueRunner(w);
            r.Start(graph);
            Assert.AreEqual(2, r.Choices.Count);   // Pay (no gold) and Charming (no charisma) hidden
            Assert.AreEqual("Shop", r.Choices[0].text);
            w.gold = 100; w.charisma = 10f;
            r.Start(graph);
            Assert.AreEqual(3, r.Choices.Count);   // Pay, Shop, Charming; "No" is the 4th and cut
        }

        [Test]
        public void Choosing_AppliesEffectsOnce_AndEntersNext()
        {
            var w = new FakeWorld { gold = 60 };
            var r = new DialogueRunner(w);
            r.Start(graph);
            r.Choose(0);   // Pay
            Assert.AreEqual(40, w.gold);
            Assert.IsTrue(w.flags.Has("reg"));
            Assert.AreEqual("done", r.Node.id);
            CollectionAssert.AreEqual(new[] { "spend 20", "+reg", "xp 10" }, w.log);
            Assert.AreEqual(0, r.Choices.Count);
            r.Choose(0);   // Farewell
            Assert.IsFalse(r.IsActive);
        }

        [Test]
        public void OpenService_EndsTheTalk()
        {
            var w = new FakeWorld { gold = 0 };
            var r = new DialogueRunner(w);
            r.Start(graph);
            r.Choose(0);   // Shop (Pay hidden)
            Assert.AreEqual("shop_x", r.RequestedService);
            Assert.IsFalse(r.IsActive);
        }

        [Test]
        public void NoEntryPasses_ReturnsFalse()
        {
            var g = ScriptableObject.CreateInstance<DialogueGraph>();
            g.nodes = new[] { new DialogueNode { id = "x", entry = true, entryConditions = new[] { C(ConditionKind.FlagSet, "never") }, line = "..." } };
            try { Assert.IsFalse(new DialogueRunner(new FakeWorld()).Start(g)); }
            finally { Object.DestroyImmediate(g); }
        }
    }

    public class ScheduleTests
    {
        [Test]
        public void Current_PicksLatestStartedEntry_AndWrapsMidnight()
        {
            var n = ScriptableObject.CreateInstance<NpcDefinition>();
            n.schedule = new[]
            {
                new ScheduleEntry { startHour = 7f, spot = "work" },
                new ScheduleEntry { startHour = 19f, spot = "tavern" },
                new ScheduleEntry { startHour = 23f, spot = "home" }
            };
            try
            {
                Assert.AreEqual("home", n.Current(2f).spot);     // before 7: last entry wraps
                Assert.AreEqual("work", n.Current(7f).spot);
                Assert.AreEqual("work", n.Current(18.9f).spot);
                Assert.AreEqual("tavern", n.Current(20f).spot);
                Assert.AreEqual("home", n.Current(23.5f).spot);
            }
            finally { Object.DestroyImmediate(n); }
        }

        [Test]
        public void StoryFlags_RoundTrip()
        {
            var f = new StoryFlags();
            f.Set("b", true); f.Set("a", true); f.Set("c", true); f.Set("c", false);
            var list = f.ToList();
            CollectionAssert.AreEqual(new[] { "a", "b" }, list);
            var g = new StoryFlags();
            g.Restore(list);
            Assert.IsTrue(g.Has("a") && g.Has("b") && !g.Has("c"));
        }
    }
}
