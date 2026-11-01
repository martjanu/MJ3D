using System.Collections.Generic;
using System.IO;
using System.Linq;
using Ashvale.Items;
using Ashvale.Save;
using Ashvale.Throne;
using NUnit.Framework;
using UnityEditor;

namespace Ashvale.Tests
{
    /// <summary>Chapter XII's rules: the ids, the shadow host's pillars and tokens, the mash, the end of the save, the graves,
    /// the title's chapter checks, the rename, the data and the scene files.</summary>
    public class ThroneTests
    {
        static IEnumerable<string> Ids() => typeof(ThroneStory).GetFields().Where(f => f.IsLiteral && f.FieldType == typeof(string)).Select(f => (string)f.GetRawConstantValue());

        [Test]
        public void Ids_AreChapterTwelveOnes_AndDistinct()
        {
            var ids = Ids().ToList();
            Assert.AreEqual(ids.Count, ids.Distinct().Count(), "every id distinct");
            foreach (var id in ids)
                Assert.IsTrue(id.StartsWith("ch12_") || id.StartsWith("chapter12_") || id.StartsWith("q_ch12") || id.StartsWith("item_c12_") || id.StartsWith("c12_") || id == ThroneStory.GameComplete, id);
            // never the same as an XI id (old saves)
            var eleven = typeof(Assault.AssaultStory).GetFields().Where(f => f.IsLiteral && f.FieldType == typeof(string)).Select(f => (string)f.GetRawConstantValue());
            CollectionAssert.IsEmpty(ids.Intersect(eleven));
        }

        [Test]
        public void ShadowHost_TenPillars_ShieldNotches_AndTheTokenRule()
        {
            var h = new ShadowHostLogic();
            Assert.AreEqual(10, h.Notches);
            Assert.IsTrue(h.Shielded);
            // at most three on the hero at once
            Assert.IsTrue(h.MayAttackHero(0, 0f)); Assert.IsTrue(h.MayAttackHero(1, 0f)); Assert.IsTrue(h.MayAttackHero(2, 0f));
            Assert.IsFalse(h.MayAttackHero(3, 0f), "a fourth waits");
            Assert.IsTrue(h.MayAttackHero(1, 1f), "a holder keeps its token");
            Assert.AreEqual(3, h.OnHero(1f));
            // a fallen shadow frees its token and takes its pillar down
            Assert.IsTrue(h.Fell(0));
            Assert.IsFalse(h.Fell(0), "once only");
            Assert.AreEqual(9, h.Notches);
            Assert.IsTrue(h.MayAttackHero(3, 1f));
            // tokens run out
            Assert.IsTrue(h.MayAttackHero(4, ShadowHostLogic.TokenSeconds + 2f));
            for (int i = 1; i < 10; i++) h.Fell(i);
            Assert.IsFalse(h.Shielded);
            Assert.AreEqual(0f, h.Shield01, 1e-4f);
            Assert.IsFalse(h.MayAttackHero(5, 100f), "a fallen shadow attacks no one");
        }

        [Test]
        public void TheMash_GoesInWithClicks_SlidesBack_CanNotBeLost()
        {
            var m = new MashLogic();
            for (int i = 0; i < 10; i++) m.Click();
            float p = m.Progress;
            Assert.Greater(p, 0.3f);
            m.Tick(0.2f);
            Assert.AreEqual(p, m.Progress, 1e-4f, "a short pause costs nothing");
            for (int i = 0; i < 100; i++) m.Tick(0.1f);
            Assert.AreEqual(0f, m.Progress, 1e-4f, "it slides back, never below zero");
            Assert.IsFalse(m.Done);
            for (int i = 0; i < MashLogic.Clicks; i++) m.Click();
            Assert.IsTrue(m.Done);
            m.Tick(10f);
            Assert.IsTrue(m.Done, "once home it stays home");
        }

        [Test]
        public void TheEnd_SavesOnceBeforeTheEpilogue_ThenBlocks_AndMarksTheSlotOnly()
        {
            Assert.IsNull(GameEnd.SaveBlockedReason(new List<string> { ThroneStory.Crown }));
            Assert.IsNotNull(GameEnd.SaveBlockedReason(new List<string> { ThroneStory.EpilogueSaved }));
            Assert.IsNotNull(GameEnd.SaveBlockedReason(new List<string> { ThroneStory.GameComplete }));
            var d = new SaveData { heroName = "Test", flags = new List<string> { ThroneStory.EpilogueSaved, ThroneStory.Started } };
            string before = JsonUtilityWithout(d);
            Assert.IsTrue(GameEnd.MarkComplete(d));
            Assert.IsFalse(GameEnd.MarkComplete(d), "once");
            Assert.IsTrue(GameEnd.IsComplete(d.flags));
            d.flags.Remove(ThroneStory.GameComplete);
            Assert.AreEqual(before, JsonUtilityWithout(d), "nothing else in the save changes");
        }

        static string JsonUtilityWithout(SaveData d) => UnityEngine.JsonUtility.ToJson(d);

        [Test]
        public void TheGraves_NameTheWaterGateLeader_FromXsChoice_AndTheCrewmate()
        {
            Assert.AreEqual("Aldren Voss", EpilogueGraves.GateLeader(f => false), "a save without a choice");
            Assert.AreEqual("Old Fenn Rusk", EpilogueGraves.GateLeader(f => f == Canopy.CanopyStory.GateFenn));
            Assert.AreEqual("Bram Coldwater", EpilogueGraves.GateLeader(f => f == Canopy.CanopyStory.GateBram));
            var g = EpilogueGraves.Named(f => f == Canopy.CanopyStory.GateBram, "Hal");
            CollectionAssert.IsSubsetOf(new[] { "Dora Quell", "Tomas", "Agna", "Merrow", "Bram Coldwater", "Hal" }, g.Select(x => x.name).ToList());
            Assert.IsTrue(g.Single(x => x.name == "Hal").empty, "only ashes were left");
        }

        [Test]
        public void TheTitle_ReadsChapterTwelve_AndElevenStepsAside()
        {
            var xi = new SaveData { scene = World.GameSession.CapitalScene, flags = new List<string> { Assault.AssaultStory.Started, Assault.AssaultStory.Done } };
            var xii = new SaveData { scene = World.GameSession.KeepScene, flags = new List<string> { Assault.AssaultStory.Started, Assault.AssaultStory.Done, ThroneStory.Started } };
            Assert.IsTrue(World.TitleScene.InChapter11(xi));
            Assert.IsFalse(World.TitleScene.InChapter12(xi));
            Assert.IsTrue(World.TitleScene.InChapter12(xii));
            Assert.IsFalse(World.TitleScene.InChapter11(xii), "a XII save is not an XI one");
            var done = new SaveData { scene = World.GameSession.KeepScene, flags = new List<string> { ThroneStory.Started, ThroneStory.EpilogueSaved, ThroneStory.GameComplete } };
            Assert.IsTrue(GameEnd.IsComplete(done.flags));
        }

        [Test]
        public void TheRename_NoWorldGovernment_InTheShownText()
        {
            var hits = new List<string>();
            foreach (var dir in new[] { "Assets/_Game/Scripts", "Assets/_Game/Data", "Assets/_Game/Editor" })
                foreach (var f in Directory.GetFiles(dir, "*.*", SearchOption.AllDirectories).Where(p => p.EndsWith(".cs") || p.EndsWith(".asset")))
                {
                    var text = File.ReadAllText(f);
                    if (text.Contains("World Government") || text.Contains("Government Soldier")) hits.Add(f);
                }
            CollectionAssert.IsEmpty(hits, "shown as the Crown Council / the Crown of Aldane now");
        }

        [Test]
        public void TheData_GravesongAnswersToTheBestAttribute_AndTheTenShadowsExist()
        {
            var db = AssetDatabase.LoadAssetAtPath<GameDatabase>("Assets/_Game/Data/GameDatabase.asset");
            Assert.IsNotNull(db);
            var sword = db.FindItem(ThroneStory.Gravesong);
            Assert.IsNotNull(sword, "Gravesong in the database");
            Assert.IsTrue(sword.bestAttribute);
            Assert.IsNotNull(db.FindItem(ThroneStory.CrownItem));
            Assert.IsNotNull(db.FindItem(ThroneProps.Sceptre), "the sceptre (held by her)");
            foreach (var id in new[] { "queen", "worm", "snake", "moonbound", "chaplain", "lich", "golem", "commander", "apprentice_elin", "apprentice_lira", "knight" })
            {
                var e = AssetDatabase.LoadAssetAtPath<AI.EnemyDefinition>("Assets/_Game/Data/Enemies/Keep/c12_shadow_" + id + ".asset");
                Assert.IsNotNull(e, id);
                Assert.Greater(e.maxHealth, 5000f, id + " stronger than the originals");
            }
            Assert.IsNotNull(AssetDatabase.LoadAssetAtPath<Quests.QuestDefinition>("Assets/_Game/Data/Quests/" + ThroneStory.QuestKeep + ".asset"));
        }

        [Test]
        public void TheMusic_IsAppended_AfterChapterElevens()
        {
            Assert.Greater((int)Audio.MusicKind.Keep, (int)Audio.MusicKind.Wardens);
            Assert.Greater((int)Audio.MusicKind.FinalTheme, (int)Audio.MusicKind.Keep);
        }

        [Test]
        public void ChapterTwelvesSceneFiles_StayUnderTenMegabytes()
        {
            foreach (var f in Directory.GetFiles("Assets/_Game/Scenes/Chapter12 Keep"))
            {
                if (f.EndsWith(".meta")) continue;
                Assert.Less(new FileInfo(f).Length, 10L * 1024 * 1024, f);
            }
            Assert.IsTrue(File.Exists("Assets/_Game/Scenes/Chapter12 Keep/Keep.unity"));
            Assert.IsTrue(File.Exists("Assets/_Game/Scenes/Chapter12 Keep/Epilogue.unity"));
        }
    }
}
