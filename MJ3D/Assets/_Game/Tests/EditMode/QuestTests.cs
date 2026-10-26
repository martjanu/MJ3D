using System.Collections.Generic;
using Ashvale.Quests;
using NUnit.Framework;
using UnityEngine;

namespace Ashvale.Tests
{
    public class QuestLogTests
    {
        readonly Dictionary<string, int> bag = new Dictionary<string, int>();
        QuestDefinition rats, bones, floor;
        readonly List<Object> made = new List<Object>();

        QuestDefinition Make(string id, int rank, params QuestObjective[] objs)
        {
            var q = ScriptableObject.CreateInstance<QuestDefinition>();
            q.id = id; q.title = id; q.objectives = objs; q.reward = new QuestReward { rankPoints = rank, gold = 10 };
            made.Add(q);
            return q;
        }

        [SetUp]
        public void SetUp()
        {
            bag.Clear();
            rats = Make("rats", 30, new QuestObjective { kind = ObjectiveKind.Kill, key = "enemy_giant_rat", count = 3, text = "rats" },
                                     new QuestObjective { kind = ObjectiveKind.ReachFloor, count = 1, text = "enter" });
            bones = Make("bones", 80, new QuestObjective { kind = ObjectiveKind.Collect, key = "item_bones", count = 2, text = "bones" });
            floor = Make("floor", 10, new QuestObjective { kind = ObjectiveKind.ReachFloor, count = 3, text = "floor 3" });
        }

        [TearDown] public void TearDown() { foreach (var o in made) Object.DestroyImmediate(o); made.Clear(); }

        QuestLog NewLog() => new QuestLog(id => bag.TryGetValue(id, out var n) ? n : 0);

        [Test]
        public void KillCounts_StopAtRequired_AndCompleteWhenAllDone()
        {
            var l = NewLog();
            Assert.IsTrue(l.Start(rats));
            Assert.IsFalse(l.Start(rats));   // already active
            for (int i = 0; i < 5; i++) l.OnKill("enemy_giant_rat");
            l.OnKill("enemy_ghost");
            var q = l.Get("rats");
            Assert.AreEqual(3, q.Counts[0]);
            Assert.AreEqual(QuestState.Active, q.State);   // floor not entered yet
            l.OnFloorReached(1);
            Assert.AreEqual(QuestState.Complete, q.State);
            Assert.IsTrue(l.AllDone(q));
        }

        [Test]
        public void TurnIn_RefusedWhenTheItemsWentSinceItCompleted()
        {
            var l = NewLog();
            l.Start(bones);
            bag["item_bones"] = 2;
            l.OnInventoryChanged();
            Assert.AreEqual(QuestState.Complete, l.StateOf("bones"));
            bag["item_bones"] = 1;   // sold or dropped, and no inventory event reached the log yet
            int taken = 0;
            Assert.IsFalse(l.TurnIn("bones", (id, n) => taken += n));
            Assert.AreEqual(0, taken, "nothing is taken from a refused turn-in");
            Assert.AreEqual(0, l.RankPoints, "no reward for a refused turn-in");
        }

        [Test]
        public void CollectObjective_ReadsTheBag_AndTurnInTakesItems()
        {
            var l = NewLog();
            l.Start(bones);
            Assert.AreEqual(QuestState.Active, l.StateOf("bones"));
            bag["item_bones"] = 1;
            l.OnInventoryChanged();
            Assert.AreEqual(QuestState.Active, l.StateOf("bones"));
            Assert.AreEqual(1, l.Progress(l.Get("bones"), 0));
            bag["item_bones"] = 7;
            l.OnInventoryChanged();
            Assert.AreEqual(QuestState.Complete, l.StateOf("bones"));
            string taken = null; int takenN = 0;
            Assert.IsTrue(l.TurnIn("bones", (id, n) => { taken = id; takenN = n; }));
            Assert.AreEqual("item_bones", taken);
            Assert.AreEqual(2, takenN);
            Assert.AreEqual(QuestState.TurnedIn, l.StateOf("bones"));
            Assert.IsFalse(l.TurnIn("bones", null));
        }

        [Test]
        public void TurnIn_RequiresComplete_AndRaisesRank()
        {
            var l = NewLog();
            l.Start(rats); l.Start(bones);
            Assert.IsFalse(l.TurnIn("rats", null));
            Rank? ranked = null;
            l.RankedUp += r => ranked = r;
            for (int i = 0; i < 3; i++) l.OnKill("enemy_giant_rat");
            l.OnFloorReached(2);
            l.TurnIn("rats", null);
            Assert.AreEqual(30, l.RankPoints);
            Assert.AreEqual(Rank.F, l.CurrentRank);
            Assert.AreEqual(70, l.PointsToNextRank);
            bag["item_bones"] = 2; l.OnInventoryChanged();
            l.TurnIn("bones", null);
            Assert.AreEqual(110, l.RankPoints);
            Assert.AreEqual(Rank.E, l.CurrentRank);
            Assert.AreEqual(Rank.E, ranked);
        }

        [Test]
        public void ReachFloor_CountsAnyDeeperFloor()
        {
            var l = NewLog();
            l.Start(floor);
            l.OnFloorReached(2);
            Assert.AreEqual(QuestState.Active, l.StateOf("floor"));
            l.OnFloorReached(4);
            Assert.AreEqual(QuestState.Complete, l.StateOf("floor"));
        }

        [Test]
        public void CaptureRestore_RoundTrip()
        {
            var l = NewLog();
            l.Start(rats); l.OnKill("enemy_giant_rat"); l.OnKill("enemy_giant_rat");
            l.Start(floor); l.OnFloorReached(3); l.TurnIn("floor", null);
            var ids = new List<string>(); var states = new List<int>(); var counts = new List<string>();
            l.Capture(ids, states, counts, out int rank);
            var copy = NewLog();
            copy.Restore(ids, states, counts, rank, id => id == "rats" ? rats : id == "floor" ? floor : null);
            Assert.AreEqual(10, copy.RankPoints);
            Assert.AreEqual(QuestState.Active, copy.StateOf("rats"));
            Assert.AreEqual(2, copy.Get("rats").Counts[0]);
            Assert.AreEqual(QuestState.TurnedIn, copy.StateOf("floor"));
            Assert.AreEqual(QuestState.Unavailable, copy.StateOf("missing"));
        }

        [Test]
        public void RaiseRankTo_IsAFloor_NeverLowers_AndAnnouncesOnlyAChange()
        {
            var l = NewLog(); var ups = new List<Rank>();
            l.RankedUp += r => ups.Add(r);
            l.RaiseRankTo(Rank.E);
            Assert.AreEqual(Rank.E, l.CurrentRank);
            Assert.AreEqual(QuestLog.RankThresholds[(int)Rank.E], l.RankPoints);
            l.RaiseRankTo(Rank.E);   // already there: nothing
            l.RaiseRankTo(Rank.C);
            Assert.AreEqual(Rank.C, l.CurrentRank);
            l.RaiseRankTo(Rank.D);   // lower: kept at C
            Assert.AreEqual(Rank.C, l.CurrentRank);
            CollectionAssert.AreEqual(new[] { Rank.E, Rank.C }, ups);
        }

        [Test]
        public void SetRank_IsExact_AndLeavesBankedPointsAlone()
        {
            // Vellmark registers everyone at E: earlier guilds' rank doesn't count, banked points stay in the save
            var l = NewLog(); var ups = new List<Rank>();
            l.RankedUp += r => ups.Add(r);
            l.RaiseRankTo(Rank.C);
            l.PendingRankPoints = 200;
            l.SetRank(Rank.E);
            Assert.AreEqual(Rank.E, l.CurrentRank);
            Assert.AreEqual(200, l.PendingRankPoints);
            CollectionAssert.AreEqual(new[] { Rank.C }, ups);   // going down is no "rank up"
        }
    }
}
