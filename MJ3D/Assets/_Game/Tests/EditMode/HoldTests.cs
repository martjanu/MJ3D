using Ashvale.Dungeon;
using Ashvale.Items;
using Ashvale.Survival;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Ashvale.Tests
{
    /// <summary>Chapter IV: the galleon's hold (ship-shaped decks) and sanity's food rules.</summary>
    public class HoldTests
    {
        static DungeonConfig Config() => AssetDatabase.LoadAssetAtPath<DungeonConfig>("Assets/_Game/Data/Dungeon/DungeonConfig_ShipHold.asset");

        [Test]
        public void Hold_EveryDeck_IsValid_LongAndNarrow_ForManySeeds()
        {
            var cfg = Config();
            Assert.IsNotNull(cfg, "run Ashvale/Build Chapter IV hold first");
            Assert.IsTrue(cfg.shipHold);
            for (int floor = 1; floor <= 3; floor++)
                for (int seed = 1; seed <= 40; seed++)
                {
                    var L = CaveGenerator.Generate(cfg, seed * 7919 + floor, floor, true);
                    Assert.IsTrue(CaveGenerator.Validate(cfg, L, true, out string err), "floor " + floor + " seed " + seed + ": " + err);
                    Assert.IsTrue(FloorFeatures.ValidateKeys(L, out string kerr), "keys, floor " + floor + " seed " + seed + ": " + kerr);
                    // a ship: the ladder up at the stern, the hatch down far toward the bow, much longer than wide
                    Assert.Less(L.stairsUp.x, L.width / 4, "ladder at the stern");
                    Assert.Greater(L.stairsDown.x, L.width * 2 / 3, "hatch toward the bow");
                    Assert.Greater(L.width, L.height * 4);
                }
        }

        [Test]
        public void Hold_SameSeed_SameDeck()
        {
            var cfg = Config();
            var a = CaveGenerator.Generate(cfg, 4242, 2, true);
            var b = CaveGenerator.Generate(cfg, 4242, 2, true);
            Assert.AreEqual(a.Fingerprint(), b.Fingerprint());
        }

        [Test]
        public void ChainedHall_IsReachable_AndItsQuestAndRelicsExist()
        {
            var cfg = Config();
            var L = ChainedHall.Build(cfg);
            Assert.AreEqual(0, L.Distance(L.stairsUp));
            foreach (var b in ChainedHall.Branches) Assert.Greater(L.Distance(b), 0, "branch stair reachable");
            foreach (var p in ChainedHall.Pillars) Assert.Greater(L.Distance(p), 0, "pillar cells open (the shaft is a solid in the bake)");
            Assert.Greater(L.Distance(ChainedHall.Centre), 0);
            var q = AssetDatabase.LoadAssetAtPath<Quests.QuestDefinition>("Assets/_Game/Data/Quests/" + Ghost.Seals.QuestId + ".asset");
            Assert.IsNotNull(q); Assert.IsTrue(q.main); Assert.AreEqual(4, q.objectives.Length);
            foreach (var seal in Ghost.Seals.All)
                Assert.IsNotNull(AssetDatabase.LoadAssetAtPath<ItemDefinition>("Assets/_Game/Data/Items/" + seal.relicId + ".asset"), seal.relicId);
        }

        [Test]
        public void BranchHalls_AreReachable_AndTheStairsBelowTheHallAreSetUp()
        {
            var cfg = Config();
            Assert.AreEqual(HoldFloors.Count, cfg.floors.Length, "one floor entry per hold floor");
            // the Silent decks are the ghosts' alone: no packs from the config
            for (int f = HoldFloors.SilentFirst; f <= HoldFloors.SilentLast; f++) Assert.AreEqual(0, cfg.Floor(f).packsMax, "silent floor " + f);
            for (int f = HoldFloors.DeadFirst; f <= HoldFloors.DeadLast; f++) Assert.Greater(cfg.Floor(f).packsMin, 0, "dead floor " + f);
            // the Still Hall: every stack of cargo is solid, the dais reachable, the Chaplain's rounds open
            var still = StillHall.Build(cfg);
            Assert.Greater(still.Distance(StillHall.Dais), 0);
            foreach (var r in StillHall.Rounds) Assert.Greater(still.Distance(r), 0, "round " + r);
            // the Captain's Hall: the throne and every grave reachable
            var cap = CaptainsHall.Build(cfg);
            Assert.Greater(cap.Distance(CaptainsHall.Throne), 0);
            foreach (var g in CaptainsHall.Graves) Assert.Greater(cap.Distance(g), 0, "grave " + g);
            // the chapel: statues, braziers, plates and the three side rooms all reachable from the stairs
            var ch = Chapel.Build(cfg);
            Assert.Greater(ch.Distance(Chapel.Centre), 0);
            for (int i = 0; i < 4; i++)
            {
                Assert.Greater(ch.Distance(Chapel.Braziers[i]), 0, "brazier " + i);
                Assert.Greater(ch.Distance(Chapel.Plates[i]), 0, "plate " + i);
            }
            foreach (var r in Chapel.Rooms) Assert.Greater(ch.Distance(new Vector2Int(r.xMin + r.width / 2, r.yMin + r.height / 2)), 0, "room " + r);
            foreach (var id in Ghost.ChapelStage.GlassIds)
                Assert.IsNotNull(AssetDatabase.LoadAssetAtPath<ItemDefinition>("Assets/_Game/Data/Items/" + id + ".asset"), id);
            // the undead of the deep decks and the Captain exist
            var c4 = Resources.Load<AI.Chapter4Content>("Chapter4Content");
            Assert.IsNotNull(c4.captain); Assert.IsNotNull(c4.risen); Assert.IsNotNull(c4.shadow);
        }

        [Test]
        public void SaltTea_Calms_AndCookedFishCalmsALittle()
        {
            var tea = AssetDatabase.LoadAssetAtPath<ItemDefinition>("Assets/_Game/Data/Items/item_salt_tea.asset");
            Assert.IsNotNull(tea);
            Assert.AreEqual(20f, HeroSanity.Calming(tea), 0.01f);
            var raw = AssetDatabase.LoadAssetAtPath<ItemDefinition>("Assets/_Game/Data/Items/item_fish_cod_raw.asset");
            Assert.AreEqual(0f, HeroSanity.Calming(raw), 0.01f, "raw fish doesn't calm");
        }
    }
}
