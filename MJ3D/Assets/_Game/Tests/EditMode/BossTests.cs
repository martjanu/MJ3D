using Ashvale.AI;
using Ashvale.Dungeon;
using NUnit.Framework;
using UnityEngine;

namespace Ashvale.Tests
{
    public class BossPhaseTests
    {
        [Test]
        public void Phases_FollowHealth_AndNeverGoBack()
        {
            var l = new BossPhaseLogic();
            Assert.AreEqual(1, l.Phase);
            Assert.IsFalse(l.UpdatePhase(0.9f));
            Assert.IsTrue(l.UpdatePhase(0.5f));
            Assert.AreEqual(2, l.Phase);
            Assert.IsFalse(l.UpdatePhase(0.8f));   // healed? still phase 2
            Assert.IsTrue(l.UpdatePhase(0.2f));
            Assert.AreEqual(3, l.Phase);
            Assert.Greater(l.SpeedMultiplier, 1f);
            Assert.AreEqual(3, l.SpiderlingsPerSummon);
        }

        [Test]
        public void Decide_PrioritisesSummon_ThenWeb_ThenBite_ThenSpit()
        {
            var l = new BossPhaseLogic();
            float now = 100f;
            Assert.AreEqual(BossAction.Summon, l.Decide(now, 2f, 3f, 0, 5));          // summon is due at the start
            l.Mark(BossAction.Summon, now);
            Assert.AreEqual(BossAction.Bite, l.Decide(now, 2f, 3f, 2, 5));            // in reach: bite
            l.Mark(BossAction.Bite, now);
            Assert.AreEqual(BossAction.None, l.Decide(now + 0.5f, 2f, 3f, 2, 5));     // bite on cooldown
            Assert.AreEqual(BossAction.Spit, l.Decide(now + 0.5f, 12f, 3f, 2, 5));    // far: spit
            Assert.AreEqual(BossAction.Summon, l.Decide(now + 20f, 12f, 3f, 2, 5));   // summon again after its interval
            Assert.AreEqual(BossAction.Spit, l.Decide(now + 20f, 12f, 3f, 5, 5));     // at the spiderling cap: no summon
            l.UpdatePhase(0.5f);
            l.Mark(BossAction.Summon, now + 20f);
            Assert.AreEqual(BossAction.WebBurst, l.Decide(now + 21f, 5f, 3f, 5, 5));   // phase 2: web when near
        }
    }

    public class BossFloorTests
    {
        [Test]
        public void Layout_IsConnected_FromStairsToGate_AndHasSafeZone()
        {
            var cfg = ScriptableObject.CreateInstance<DungeonConfig>();
            try
            {
                var L = BossFloor.Build(cfg);
                Assert.IsTrue(L.IsOpen(BossFloor.Stairs));
                Assert.IsTrue(L.IsOpen(BossFloor.Campfire));
                Assert.IsTrue(L.IsOpen(BossFloor.QueenCell));
                Assert.IsTrue(L.IsOpen(BossFloor.GateCell));
                Assert.Greater(L.Distance(BossFloor.GateCell), 0);
                Assert.Greater(L.Distance(BossFloor.QueenCell), L.Distance(BossFloor.Campfire));
                foreach (var w in BossFloor.WebCells) Assert.IsTrue(L.IsOpen(w), "web cell open " + w);
                foreach (var n in BossFloor.SpawnNooks) Assert.Greater(L.Distance(n), 0, "nook reachable " + n);
                Assert.IsTrue(L.HasSafeZone);
                Assert.AreEqual(BossFloor.Campfire, L.safeZoneCell);
                Assert.IsTrue(BossFloor.InArena(L, L.CellToWorld(BossFloor.QueenCell)));
                Assert.IsFalse(BossFloor.InArena(L, L.CellToWorld(BossFloor.Campfire)));
            }
            finally { Object.DestroyImmediate(cfg); }
        }
    }
}
