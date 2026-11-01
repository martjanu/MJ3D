using System.Collections.Generic;
using Ashvale.Assault;
using Ashvale.Items;
using Ashvale.Save;
using Ashvale.Stats;
using NUnit.Framework;
using UnityEditor;

namespace Ashvale.Tests
{
    /// <summary>Chapter XI's rules: the ids, the stage clock, the order of the night, the Three's kits and the save.</summary>
    public class AssaultTests
    {
        [Test]
        public void Ids_AreChapterElevenOnes_AndDistinct()
        {
            var flags = new[] { AssaultStory.Started, AssaultStory.Done, AssaultStory.CouncilSeen, AssaultStory.Camp1Done, AssaultStory.Day1Done,
                                AssaultStory.RidgeSeen, AssaultStory.ReedNightDone, AssaultStory.Scouted, AssaultStory.Split, AssaultStory.MissionNyx,
                                AssaultStory.MissionEzra, AssaultStory.MissionVaelor, AssaultStory.MissionHero, AssaultStory.AlarmSeen, AssaultStory.WardensWon };
            Assert.AreEqual(flags.Length, new HashSet<string>(flags).Count);
            foreach (var f in flags) Assert.IsTrue(f.StartsWith("ch11_") || f.StartsWith("chapter11_"), f);
            StringAssert.StartsWith("item_c11_", AssaultStory.MapsBook);
            StringAssert.StartsWith("item_c11_", AssaultStory.JungleHerb);
        }

        [Test]
        public void Arrivals_AreDistinct_AndATitleKnowsAChapterElevenSave()
        {
            var arrivals = new[] { AssaultStory.ArriveRiver, AssaultStory.ArriveCamp1, AssaultStory.ArriveCamp2, AssaultStory.ArriveReeds,
                                   AssaultStory.ArriveSplit, AssaultStory.ArriveGoldenGate };
            Assert.AreEqual(arrivals.Length, new HashSet<string>(arrivals).Count);
            foreach (var a in arrivals) StringAssert.StartsWith("ch11_", a);

            var tenDone = new SaveData { scene = World.GameSession.CanopyScene };
            tenDone.flags.Add(Canopy.CanopyStory.Started); tenDone.flags.Add(Canopy.CanopyStory.Done);
            Assert.IsFalse(World.TitleScene.InChapter11(tenDone), "a save at Chapter X's end is still Chapter X");
            tenDone.flags.Add(AssaultStory.Started);
            Assert.IsTrue(World.TitleScene.InChapter11(tenDone), "XI begun: the flag counts even before the scene changes");
            foreach (var scene in new[] { World.GameSession.JungleScene, World.GameSession.ShoreScene, World.GameSession.CapitalScene })
                Assert.IsTrue(World.TitleScene.InChapter11(new SaveData { scene = scene }), scene);
        }

        [Test]
        public void MarchDay_DawnToDusk_TwentyFiveMinutes_WarningsThenTheStone()
        {
            Assert.AreEqual(0f, MarchDay.Progress(5f), 0.001f);
            Assert.AreEqual(0f, MarchDay.Progress(MarchDay.Dawn), 0.001f);
            Assert.AreEqual(1f, MarchDay.Progress(MarchDay.Dusk), 0.001f);
            Assert.AreEqual(0.5f, MarchDay.Progress((MarchDay.Dawn + MarchDay.Dusk) / 2f), 0.001f);
            // a 15-minute game day: the march's clock runs at 0.3125 of it, so dawn to dusk is 25 real minutes
            float speed = MarchDay.ClockSpeed(900f);
            float realSeconds = (MarchDay.Dusk - MarchDay.Dawn) * 60f / (1440f / 900f * speed);
            Assert.AreEqual(25f * 60f, realSeconds, 1f);
            Assert.AreEqual(0, MarchDay.Due(0.5f, 0));
            Assert.AreEqual(1, MarchDay.Due(0.86f, 0), "85 %: the first warning");
            Assert.AreEqual(0, MarchDay.Due(0.9f, 1), "once");
            Assert.AreEqual(2, MarchDay.Due(0.96f, 1), "95 %: the last");
            Assert.AreEqual(3, MarchDay.Due(1f, 2), "dusk: the stone");
            Assert.AreEqual(3, MarchDay.Due(1f, 0), "a jump straight to dusk still brings the stone");
        }

        [Test]
        public void TheRoute_IsAQuarterHoursWalk_WithTimeToSpare()
        {
            foreach (int r in new[] { AssaultStory.Lowlands, AssaultStory.HighForest })
            {
                var route = JungleMap.Route(r);
                float len = 0f;
                for (int i = 1; i < route.Length; i++) len += UnityEngine.Vector3.Distance(route[i - 1], route[i]);
                Assert.That(len, Is.InRange(2000f, 3200f), "region " + r + ": about 2.5 km");
                float share = len / JungleWalker.Speed / MarchDay.RealSeconds;
                Assert.That(share, Is.InRange(0.4f, 0.75f), "walking it takes under 75 % of the day, leaving time for fights, finds and the camp's mark");
                foreach (var p in route) Assert.That(UnityEngine.Mathf.Abs(p.x) < JungleMap.Half && UnityEngine.Mathf.Abs(p.z) < JungleMap.Half, "inside the region");
            }
        }

        [Test]
        public void Fever_BitesBuildIt_TheCureClearsIt_UnderTheLineItFades()
        {
            var f = new FeverMeter();
            int bites = 0;
            while (!f.Sick && bites < 50) { f.Bite(); bites++; }
            Assert.AreEqual(9, bites, "about nine bites");
            f.Tick(1000f);
            Assert.IsTrue(f.Sick, "a fever doesn't pass by itself");
            f.Cure();
            Assert.IsFalse(f.Sick); Assert.AreEqual(0f, f.Value);
            f.Bite(); f.Bite();
            f.Tick(10f);
            Assert.Less(f.Value, 2 * FeverMeter.PerBite, "a few bites fade");
            Assert.Less(FeverMeter.SickStaminaRegen, 1f);
            Assert.IsTrue(new FeverMeter(1f).Sick, "a saved fever loads as a fever");
        }

        [Test]
        public void CampTalks_HaveDistinctFlags_AndEachEndsOnItsClosingTopic()
        {
            var all = new HashSet<string>();
            foreach (var set in new[] { CampTalk.RiverBank, CampTalk.Reeds })
            {
                int closers = 0;
                foreach (var t in set)
                {
                    Assert.IsTrue(all.Add(CampTalk.Flag(t.label)), t.label);
                    StringAssert.StartsWith("ch11_talk_", CampTalk.Flag(t.label));
                    if (t.closes) closers++;
                    Assert.Greater(t.lines.Length, 1);
                }
                Assert.AreEqual(1, closers);
            }
            Assert.AreEqual(MarchTalk.Lowlands.Length + 1, JungleMap.Route(AssaultStory.Lowlands).Length, "one exchange per stop after the camp");
            Assert.AreEqual(MarchTalk.HighForest.Length + 1, JungleMap.Route(AssaultStory.HighForest).Length);
        }

        [Test]
        public void StageClock_CountsDown_HoldsStill_AndRunsOutOnce()
        {
            var c = new StageClock(210f);
            Assert.IsFalse(c.Tick(1f, false), "not started yet");
            c.Restart();
            Assert.IsFalse(c.Tick(10f, true), "held: paused or a window open");
            Assert.AreEqual(210f, c.Left, 0.001f);
            Assert.IsFalse(c.Tick(100f, false));
            Assert.IsFalse(c.Warning);
            Assert.IsFalse(c.Tick(85f, false));
            Assert.IsTrue(c.Warning, "under 30 s: red, ticking");
            Assert.IsTrue(c.Tick(30f, false), "runs out");
            Assert.IsFalse(c.Tick(1f, false), "only once");
            Assert.IsTrue(c.Expired);
            c.Restart(180f);
            Assert.AreEqual(180f, c.Left, 0.001f, "a restart is a full clock");
            Assert.AreEqual("3:30", StageClock.Format(210f));
            Assert.AreEqual("0:07", StageClock.Format(6.2f));
        }

        [Test]
        public void TheNight_NyxEzraVaelorThenTheHero_AndResumes()
        {
            var done = new HashSet<string>();
            Assert.AreEqual(PartyMember.Nyx, AssaultNight.Next(done.Contains));
            done.Add(AssaultStory.MissionNyx);
            Assert.AreEqual(PartyMember.Ezra, AssaultNight.Next(done.Contains));
            done.Add(AssaultStory.MissionEzra);
            Assert.AreEqual(PartyMember.Vaelor, AssaultNight.Next(done.Contains));
            done.Add(AssaultStory.MissionVaelor);
            Assert.AreEqual(PartyMember.Hero, AssaultNight.Next(done.Contains), "the hero is fourth, last");
            done.Add(AssaultStory.MissionHero);
            Assert.IsNull(AssaultNight.Next(done.Contains));
            Assert.AreEqual(4, AssaultNight.DoneCount(done.Contains));
            Assert.IsNull(AssaultNight.RewindLine(0), "the first mission is the split itself");
            Assert.IsNotNull(AssaultNight.RewindLine(1));
            foreach (var m in AssaultNight.Order) Assert.IsFalse(string.IsNullOrEmpty(AssaultNight.Goal(m)));
        }

        static SaveData HeroState()
        {
            var own = new SaveData();
            own.hero.level = 95; own.hero.xp = 1234; own.hero.unspentPoints = 7;
            own.hero.attributes = new[] { 50f, 60f, 200f, 40f, 30f, 10f };
            own.hero.killIds.Add("enemy_x"); own.hero.killCounts.Add(3);
            own.inventory.gold = 5000;
            own.inventory.bag.Add(new SlotItemData { slot = 0, item = new ItemData { id = "item_heros_own_thing" } });
            own.inventory.worn.Add(new SlotItemData { slot = (int)WornSlot.Weapon, item = new ItemData { id = "item_heros_own_sword" } });
            own.survival.satiety = 0.4f;
            return own;
        }

        [Test]
        public void Kits_AreFixed_AndCarryNothingOfTheHeros()
        {
            var db = AssetDatabase.LoadAssetAtPath<GameDatabase>("Assets/_Game/Data/GameDatabase.asset");
            Assert.IsNotNull(db);
            var own = HeroState();
            foreach (var m in new[] { PartyMember.Nyx, PartyMember.Ezra, PartyMember.Vaelor })
            {
                var kit = PartyKit.Build(m, own, 3, 5f);
                Assert.AreEqual(95, kit.hero.level, m + ": at the hero's level");
                Assert.AreEqual(0, kit.hero.unspentPoints);
                Assert.AreEqual(0, kit.inventory.gold, m + ": no gold");
                Assert.AreEqual(0, kit.inventory.bag.Count, m + ": no bag");
                Assert.AreEqual(1, kit.inventory.worn.Count, m + ": one weapon, nothing else");
                Assert.IsNotNull(db.FindItem(kit.inventory.worn[0].item.id), m + "'s weapon exists");
                Assert.AreEqual(PartyKit.Potion, kit.inventory.quick[0]);
                Assert.AreEqual(PartyKit.Potions, kit.inventory.quickCounts[0], m + ": three healing potions");
                Assert.IsNotNull(db.FindItem(PartyKit.Potion));
                Assert.AreEqual(4, kit.hero.skillSlots.Count);
                foreach (var s in kit.hero.skillSlots) if (s.Length > 0) Assert.IsNotNull(db.FindSkill(s), m + ": " + s);
                Assert.AreEqual(StatInfo.AttributeCount, kit.hero.attributes.Length);
                float sum = 0f; foreach (var a in kit.hero.attributes) sum += a;
                Assert.AreEqual(5f * 6 + 94 * 3, sum, 4f, m + ": the points of a hero of that level");
                Assert.AreEqual(0.4f, kit.survival.satiety, 0.001f, "needs as they were");
                Assert.IsNotNull(UnityEngine.Resources.Load<UnityEngine.GameObject>("Visuals/" + PartyKit.Visual(m)), m + "'s model");
            }
            var ez = PartyKit.Attributes(PartyMember.Ezra, 95, 3, 5f);
            var ny = PartyKit.Attributes(PartyMember.Nyx, 95, 3, 5f);
            var va = PartyKit.Attributes(PartyMember.Vaelor, 95, 3, 5f);
            Assert.Greater(ez[(int)Stat.Strength], ny[(int)Stat.Strength]);
            Assert.Greater(ny[(int)Stat.Dexterity], ez[(int)Stat.Dexterity]);
            Assert.Greater(va[(int)Stat.Intelligence], ny[(int)Stat.Intelligence]);
        }

        [Test]
        public void TheSave_AlwaysGetsTheHerosOwnState_NeverTheKit()
        {
            var own = HeroState();
            var written = PartyKit.Build(PartyMember.Ezra, own, 3, 5f);   // what the body holds while Ezra is played
            PartyControl.PatchCapture(written, own);
            Assert.AreEqual(5000, written.inventory.gold);
            Assert.AreEqual("item_heros_own_sword", written.inventory.worn[0].item.id);
            Assert.AreEqual(1, written.inventory.bag.Count);
            Assert.AreEqual(7, written.hero.unspentPoints);
            Assert.AreEqual(200f, written.hero.attributes[(int)Stat.Intelligence]);

            var plain = HeroState();
            PartyControl.PatchCapture(plain, null);
            Assert.AreEqual("item_heros_own_sword", plain.inventory.worn[0].item.id, "the hero himself: nothing changes");
            Assert.IsFalse(PartyControl.Lent, "nothing lent in the editor");
        }

        [Test]
        public void ChapterElevensSceneFiles_StayUnderTenMegabytes()
        {
            // the user (2026-10-31): new files under 10 MB, so they commit (the city's meshes go to MeshBank files, the
            // plain kit pieces to ScatterData, the jungle's grass to GrowthPlants)
            var big = new List<string>();
            foreach (var f in System.IO.Directory.GetFiles("Assets/_Game/Scenes/Chapter11 Jungle"))
                if (new System.IO.FileInfo(f).Length > 10_000_000) big.Add(System.IO.Path.GetFileName(f));
            CollectionAssert.IsEmpty(big, "files over 10 MB");
        }

        [Test]
        public void EveryCreatureModel_HasABodyTheVisualFinds_EvenWithBlendersNumbering()
        {
            Assert.IsTrue(AI.CreatureVisual.IsPart("Body", "Body"));
            Assert.IsTrue(AI.CreatureVisual.IsPart("Body.006", "Body"));
            Assert.IsFalse(AI.CreatureVisual.IsPart("BodyArmour", "Body"));
            Assert.IsFalse(AI.CreatureVisual.IsPart("Body.left", "Body"));
            var missing = new List<string>();
            foreach (var g in UnityEngine.Resources.LoadAll<UnityEngine.GameObject>("Creatures"))
            {
                if (g.name.StartsWith("Sandworm")) continue;   // the sandworm is built by its own fight, not CreatureVisual
                bool found = false;
                foreach (var t in g.GetComponentsInChildren<UnityEngine.Transform>(true)) if (AI.CreatureVisual.IsPart(t.name, "Body")) found = true;
                if (!found) missing.Add(g.name);
            }
            CollectionAssert.IsEmpty(missing, "creature models without a Body part would show nothing (or a stand-in)");
        }

        [Test]
        public void TheCapitalTier_IsInTheDatabase_WithIcons_AndTheWeaponsHaveModels()
        {
            var db = AssetDatabase.LoadAssetAtPath<GameDatabase>("Assets/_Game/Data/GameDatabase.asset");
            Assert.IsNotNull(db);
            var have = new Dictionary<string, ItemDefinition>();
            foreach (var it in db.items) if (it != null) have[it.id] = it;
            string[] weapons = { "item_c11_capital_longsword", "item_c11_garrison_axe", "item_c11_lightbinder_staff", "item_c11_gatewatch_needle" };
            string[] armour = { "item_c11_guard_helm", "item_c11_golden_cuirass", "item_c11_guard_gauntlets", "item_c11_guard_boots", "item_c11_white_robe" };
            foreach (var id in weapons)
            {
                Assert.IsTrue(have.ContainsKey(id), id + " is in the database");
                Assert.AreEqual(EquipSlot.Weapon, have[id].slot, id);
                Assert.IsNotNull(have[id].icon, id + " has an icon");
                Assert.IsNotNull(UnityEngine.Resources.Load<UnityEngine.GameObject>("HeldWeapons/" + id), id + " has a held model");
                Assert.Greater(have[id].requirements[0].minimum, 30, id + " sits above Chapter IX's tier");
            }
            foreach (var id in armour)
            {
                Assert.IsTrue(have.ContainsKey(id), id + " is in the database");
                Assert.IsNotNull(have[id].icon, id + " has an icon");
                Assert.Greater(have[id].armor, 0f, id);
            }
            // the wardens' own pieces: the knight's cuirass, the mage's staff, the archer's needle
            StringAssert.Contains("C11Cuirass, C11Staff, C11Needle", System.IO.File.ReadAllText("Assets/_Game/Editor/WildwoodBuilder.Capital.cs"));
        }
        // ---------------- the user's change, 2026-10-31: Vaelor dies at the Iron Gate

        [Test]
        public void VaelorsDeath_HasItsOwnNewFlag()
        {
            StringAssert.StartsWith("ch11_", AssaultStory.VaelorFell);
            foreach (var other in new[] { AssaultStory.Done, AssaultStory.AlarmSeen, AssaultStory.WardensWon, AssaultStory.MissionVaelor })
                Assert.AreNotEqual(other, AssaultStory.VaelorFell);
        }

        [Test]
        public void TheWardens_AreFoughtByThree_AndTheirHealthMatchesTheAssets()
        {
            CollectionAssert.AreEqual(new[] { PartyMember.Hero, PartyMember.Ezra, PartyMember.Nyx }, WardensFight.Order);
            foreach (var n in new[] { "knight", "mage", "archer" })
            {
                var d = AssetDatabase.LoadAssetAtPath<Ashvale.AI.EnemyDefinition>("Assets/_Game/Data/Enemies/Capital/c11_warden_" + n + ".asset");
                Assert.IsNotNull(d, n);
                Assert.AreEqual(WardensFight.WardenHealth, d.maxHealth, 0.5f, n);
            }
        }

        [Test]
        public void OldSaves_SeeVaelorsDeath_BeforeTheWardens_AndAtChapterTwelve()
        {
            string capital = System.IO.File.ReadAllText("Assets/_Game/Scripts/Assault/CapitalManager.cs");
            StringAssert.Contains("AssaultStory.Has(AssaultStory.VaelorFell)", capital);
            StringAssert.Contains("TravellersLastFoldScene.Play(() => Cinematics.TheWardensScene.Play(fight))", capital);
            StringAssert.Contains("ThroughTheIronGateScene.Play(() => Cinematics.TravellersLastFoldScene.Play(", capital);
        }
    }
}
