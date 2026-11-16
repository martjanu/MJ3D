using Ashvale.Wildwood;
using NUnit.Framework;
using UnityEngine;

namespace Ashvale.Tests
{
    /// <summary>Chapter VII's search level (Docs/Ashvale/ashvale-chapter7-design.md, "The search level" and "Edge cases").</summary>
    public class WildwoodTests
    {
        static SearchLevel Fresh(float start = 0f) => new SearchLevel(new WildwoodTuning(), start);

        [Test]
        public void Spotted_JumpsToTheNextStar_ThenClimbsWhileSeen()
        {
            var s = Fresh();
            s.Seen(0.02f, true);
            Assert.AreEqual(1, s.Stars);
            s.Seen(0.02f, true);   // spotted again by someone else: the next star
            Assert.AreEqual(2, s.Stars);
            float before = s.Value;
            for (int i = 0; i < 50; i++) s.Seen(0.1f, false);
            Assert.Greater(s.Value, before + 1f);
            for (int i = 0; i < 500; i++) s.Seen(0.1f, false);
            Assert.AreEqual(5, s.Stars);
            Assert.AreEqual(WildwoodTuning.MaxStars, s.Value, 1e-4f);
        }

        [Test]
        public void Unseen_WaitsForTheCalmDelay_ThenFallsFasterStillAndInCover()
        {
            var t = new WildwoodTuning();
            var moving = new SearchLevel(t, 3f); var still = new SearchLevel(t, 3f); var cover = new SearchLevel(t, 3f);
            moving.Seen(0.01f, false); still.Seen(0.01f, false); cover.Seen(0.01f, false);
            float v = moving.Value;
            for (int i = 0; i < 10; i++) { moving.Unseen(1f, LyingLow.Moving); still.Unseen(1f, LyingLow.Still); cover.Unseen(1f, LyingLow.InCover); }
            Assert.AreEqual(v, moving.Value, 1e-5f, "it doesn't fall right after being seen");
            for (int i = 0; i < 60; i++) { moving.Unseen(1f, LyingLow.Moving); still.Unseen(1f, LyingLow.Still); cover.Unseen(1f, LyingLow.InCover); }
            Assert.Less(moving.Value, v);
            Assert.Less(still.Value, moving.Value);
            Assert.Less(cover.Value, still.Value);
        }

        [Test]
        public void BodiesPeacefulKillsSleepAndHidingPlaces()
        {
            var s = Fresh();
            s.BodyFound(); Assert.AreEqual(1f, s.Value, 1e-4f);
            s.PeacefulKilled(); Assert.AreEqual(3f, s.Value, 1e-4f);
            s.Slept(2f); Assert.AreEqual(3f - 2f * new WildwoodTuning().fallPerSleptHour, s.Value, 1e-4f);
            s.HidingPlace(); Assert.AreEqual(0f, s.Value, 1e-4f);
            Assert.AreEqual(0, s.Stars);
        }

        [Test]
        public void TheTitleRidesLowOverTheRoad_AndTheForestFindsItsPathsQuickly()
        {
            // the user, 2026-11-13: "closer to the ground": over the road's own line, a few metres up, all the way
            for (float t = 0f; t < 900f; t += 37f)
            {
                Ashvale.World.WildwoodTitleView.Drift(t, out var eye, out var look);
                Assert.AreEqual(Ashvale.World.WildwoodTitleView.Height, eye.y, 0.001f);
                Assert.LessOrEqual(Ashvale.World.WildwoodTitleView.Height, 8f, "low: among the trees, not over them");
                Assert.AreEqual(Ashvale.World.WildwoodTitleView.RoadX(eye.z), eye.x, 0.001f, "over the road's middle");
                Assert.Greater(look.z, eye.z, "looking on along the road");
                Assert.LessOrEqual(eye.z, Ashvale.World.WildwoodTitleView.StartZ + Ashvale.World.WildwoodTitleView.DriftLength + 0.01f);
            }
            // the warden's gear: nobody sees through it while no star is up, however near; with one up, from close by
            Assert.IsFalse(WildTasks.SeenThrough(0.5f, 0f));
            Assert.IsFalse(WildTasks.SeenThrough(0.5f, 0.9f));
            Assert.IsTrue(WildTasks.SeenThrough(3f, 1f));
            Assert.IsFalse(WildTasks.SeenThrough(6f, 3f));
            Assert.AreEqual(3, WildTasks.PiecesWorn(WildTasks.WardenGear[0], "item_padded_tunic", WildTasks.WardenGear[2], WildTasks.WardenGear[3]));
            Assert.IsNotNull(WildTasks.GearWord(3, 4)); Assert.IsNotNull(WildTasks.GearWord(4, 3));
            Assert.IsNull(WildTasks.GearWord(2, 3)); Assert.IsNull(WildTasks.GearWord(4, 4));
            // the arrow of a tracked task: to her first; once she's asked, roughly to the island; with the herb, back to her
            System.Func<string, bool> none = _ => false;
            Assert.IsTrue(WildWay.Where(WildTasks.QEel, none, none, -300f, out int wr, out Vector2 wat, out string wt, out bool wrough));
            Assert.AreEqual(WildwoodStory.Marsh, wr); Assert.AreEqual(WildwoodMap.EelHut, wat); Assert.IsFalse(wrough);
            Assert.IsTrue(WildWay.Where(WildTasks.QEel, f => f == WildWay.HerbAsked, none, -300f, out wr, out wat, out wt, out wrough));
            Assert.AreEqual(WildwoodMap.SnakeIsland, wat); Assert.IsTrue(wrough, "roughly: he still has to look");
            Assert.IsTrue(WildWay.Where(WildTasks.QEel, f => f == WildWay.HerbAsked, i => i == WildTasks.Fenwort, -300f, out wr, out wat, out wt, out wrough));
            Assert.AreEqual(WildwoodMap.EelHut, wat, "back to her with it"); Assert.IsFalse(wrough);
            Assert.IsFalse(WildWay.Where(WildTasks.QEel, f => f == WildTasks.HerbGiven, none, -300f, out wr, out wat, out wt, out wrough));
            Assert.IsFalse(WildWay.Where(WildTasks.QBog, none, none, 20f, out wr, out wat, out wt, out wrough), "no arrow across the bog: the rags are the way");
            // Nyx's marks: the arrow to the nearest one not found, then the next; none once he has all four
            Assert.IsTrue(WildWay.Where(WildTasks.QMarks, none, none, -100f, out wr, out wat, out wt, out wrough, -250f));
            Assert.AreEqual(WildwoodStory.OldForest, wr); Assert.AreEqual(WildwoodMap.Marks[0], wat); StringAssert.Contains("wolf", wt);
            Assert.IsTrue(WildWay.Where(WildTasks.QMarks, f => f == WildTasks.MarkPrefix + 0, none, -100f, out wr, out wat, out wt, out wrough, -250f));
            Assert.AreNotEqual(WildwoodMap.Marks[0], wat);
            Assert.IsFalse(WildWay.Where(WildTasks.QMarks, f => f == WildTasks.MarksFound, none, 0f, out wr, out wat, out wt, out wrough, 0f));
            Assert.AreEqual(-1, WildWay.NearestMark(f => f.StartsWith(WildTasks.MarkPrefix), 0f, 0f));
            // with her path known the way over the bog is a dotted line on the ground: no arrow across, as before
            Assert.IsFalse(WildWay.Where(WildTasks.QBog, f => f == WildTasks.PathKnown, none, 6f, out wr, out wat, out wt, out wrough, -60f));
            Assert.IsTrue(WildWay.Where(WildTasks.QBog, f => f == WildTasks.PathKnown, none, -80f, out wr, out wat, out wt, out wrough, 0f)); Assert.AreEqual("The dotted trail", wt);
            Assert.AreEqual(0, BogTrail.Dashes(0.2f)); Assert.AreEqual(1, BogTrail.Dashes(BogTrail.Dash)); Assert.AreEqual(42, BogTrail.Dashes(84f));
            // the task's line in the log moves on with it: speak to her, find the herb, bring it; done, the quest's own line
            StringAssert.Contains("Speak to the eel-catcher", WildWay.Step(WildTasks.QEel, "line", none, none));
            StringAssert.Contains("Find fenwort", WildWay.Step(WildTasks.QEel, "line", f => f == WildWay.HerbAsked, none));
            StringAssert.Contains("Bring the fenwort", WildWay.Step(WildTasks.QEel, "line", f => f == WildWay.HerbAsked, i => i == WildTasks.Fenwort));
            Assert.AreEqual("line", WildWay.Step(WildTasks.QEel, "line", f => f == WildTasks.HerbGiven, none));
            Assert.AreEqual("line", WildWay.Step(WildTasks.QRiver, "line", none, none));
            Assert.AreEqual(WildWay.Rough, WildWay.Off(WildTasks.QEel).magnitude, 0.01f);
            Assert.AreEqual(WildWay.Off(WildTasks.QEel), WildWay.Off(WildTasks.QEel));
            // the search zone: none at no stars; with every star a smaller circle, more of the region called, sooner
            Assert.AreEqual(0f, StarTiers.ZoneRadius(0), 0.001f); Assert.AreEqual(0f, StarTiers.ZoneShare(0), 0.001f);
            for (int st = 2; st <= 5; st++)
            {
                Assert.Less(StarTiers.ZoneRadius(st), StarTiers.ZoneRadius(st - 1));
                Assert.Greater(StarTiers.ZoneShare(st), StarTiers.ZoneShare(st - 1));
                Assert.Less(StarTiers.ZoneEvery(st), StarTiers.ZoneEvery(st - 1));
            }
            Assert.AreEqual(1f, StarTiers.ZoneShare(5), 0.001f, "at five everyone comes");
            Assert.IsTrue(HunterPatrol.Called(0.1f, 1)); Assert.IsFalse(HunterPatrol.Called(0.2f, 1));
            Assert.IsTrue(HunterPatrol.Called(0.2f, 2)); Assert.IsFalse(HunterPatrol.Called(-1f, 5), "a posted guard stays at his post");
            // far-off hunters look about less often (a hundred and eighty of them all looking seven times a second lagged)
            Assert.Less(HunterSenses.ThinkEvery(10f), HunterSenses.ThinkEvery(80f));
            Assert.Less(HunterSenses.ThinkEvery(80f), HunterSenses.ThinkEvery(200f));
            Assert.LessOrEqual(HunterSenses.ThinkEvery(200f), 1.5f);
            // the eel-catcher's door: open to him with no star up, barred with any; from inside it always opens
            Assert.IsTrue(EelDoor.Opens(false, 0)); Assert.IsFalse(EelDoor.Opens(false, 1)); Assert.IsFalse(EelDoor.Opens(false, 5));
            Assert.IsTrue(EelDoor.Opens(true, 3));
            // a thicket has one mark; and in a small circle the called parties stand round it, each at its own distance
            Assert.IsFalse(HidingPlace.MayGoIn(1f)); Assert.IsTrue(HidingPlace.MayGoIn(HidingPlace.OutFor + 0.1f));
            Assert.IsTrue(WildwoodManager.PastTheEdge(new Vector2(52.9f, 353f))); Assert.IsFalse(WildwoodManager.PastTheEdge(new Vector2(60f, 338f)));
            // the dell at the old wood's end: a refuge with no star up, not with one, not in Varek's fight, not elsewhere
            Assert.IsTrue(DellRefuge.InDell(WildwoodStory.OldForest, WildwoodMap.DellSouth.y + 30f)); Assert.IsFalse(DellRefuge.InDell(WildwoodStory.OldForest, 0f));
            Assert.IsFalse(DellRefuge.InDell(WildwoodStory.Marsh, 300f));
            Assert.IsTrue(DellRefuge.Safe(true, 0, false)); Assert.IsFalse(DellRefuge.Safe(true, 1, false)); Assert.IsFalse(DellRefuge.Safe(true, 0, true)); Assert.IsFalse(DellRefuge.Safe(false, 0, false));
            // the old wood's arrows: the nearest cord not cut, then nothing; the plates only with the marks and the bells done
            Assert.IsTrue(WildWay.Where(WildTasks.QBells, none, none, 240f, out wr, out wat, out wt, out wrough, 0f));
            Assert.AreEqual(WildwoodMap.BellLines[0], wat.y, 0.01f); StringAssert.Contains("0 of 3", wt);
            Assert.IsTrue(WildWay.Where(WildTasks.QBells, f => f == WildTasks.BellPrefix + 0, none, 240f, out wr, out wat, out wt, out wrough, 0f));
            Assert.AreEqual(WildwoodMap.BellLines[1], wat.y, 0.01f); StringAssert.Contains("1 of 3", wt);
            Assert.IsFalse(WildWay.Where(WildTasks.QBells, f => f == WildTasks.BellsDown, none, 240f, out wr, out wat, out wt, out wrough, 0f));
            Assert.IsFalse(WildWay.Where(WildwoodStory.QuestVillage, f => f == WildTasks.BellsDown, none, 240f, out wr, out wat, out wt, out wrough, 0f), "not before the marks");
            Assert.IsTrue(WildWay.Where(WildwoodStory.QuestVillage, f => f == WildTasks.BellsDown || f == WildTasks.MarksFound, none, 240f, out wr, out wat, out wt, out wrough, 0f));
            Assert.AreEqual(WildwoodMap.DoorHill, wat); StringAssert.Contains("plates", wt);
            // its to-do list: five things, counted, only in the old wood
            Assert.IsNull(WildWay.ToDo(WildwoodStory.QuestVillage, WildwoodStory.Marsh, none)); Assert.IsNull(WildWay.ToDo(WildTasks.QBells, WildwoodStory.OldForest, none));
            var todo = WildWay.ToDo(WildwoodStory.QuestVillage, WildwoodStory.OldForest, f => f == WildTasks.MarkPrefix + 2 || f == WildTasks.BellsDown);
            Assert.AreEqual(5, todo.Length); Assert.IsFalse(todo[0].done); StringAssert.Contains("1 of 4", todo[0].text); Assert.IsTrue(todo[1].done); StringAssert.Contains("3 of 3", todo[1].text);
            // the saved hunt: a man's key tells his marker and his number apart, and an older save has none
            Assert.AreNotEqual(SearchDirector.Key(3, 1), SearchDirector.Key(1, 3)); Assert.AreEqual(2, SearchDirector.Key(5, 2) % 64); Assert.AreEqual(5, SearchDirector.Key(5, 2) / 64);
            Assert.AreEqual(0, new Ashvale.Save.SaveData().wildHunt.region);
            Assert.AreEqual(4, HiddenDoor.RightCount(new[] { 0, 3, 2, 1 })); Assert.AreEqual(1, HiddenDoor.RightCount(new[] { 0, 0, 0, 0 })); Assert.AreEqual(0, HiddenDoor.RightCount(null));
            Assert.AreEqual(5, HunterTorch.Lit(5)); Assert.AreEqual(HunterTorch.MaxLit, HunterTorch.Lit(60)); Assert.AreEqual(0, HunterTorch.Lit(0));
            // dusk and dawn: a day party is out by day only, a night party by night only, the rest always
            Assert.IsTrue(SearchDirector.OutNow(true, false, true)); Assert.IsFalse(SearchDirector.OutNow(true, false, false));
            Assert.IsFalse(SearchDirector.OutNow(false, true, true)); Assert.IsTrue(SearchDirector.OutNow(false, true, false)); Assert.IsTrue(SearchDirector.OutNow(false, false, false));
            Assert.IsTrue(HidingMark.GivesWay(5f)); Assert.IsFalse(HidingMark.GivesWay(HidingMark.OneMarkWithin + 1f));
            Assert.AreEqual(0f, HunterPatrol.RingFor(0.5f, 100f));
            Assert.AreEqual(HunterPatrol.RingNear, HunterPatrol.RingFor(0f, 10f), 0.01f); Assert.AreEqual(HunterPatrol.RingFar, HunterPatrol.RingFor(1f, 10f), 0.01f);
            // a search with no news ends: the region's own go back to their rounds; the stars' searchers and a party
            // called to the circle keep at it
            Assert.IsFalse(HunterPatrol.GivesUp(20f, false, false)); Assert.IsTrue(HunterPatrol.GivesUp(HunterPatrol.SearchGivesUp + 1f, false, false));
            Assert.IsFalse(HunterPatrol.GivesUp(300f, true, false)); Assert.IsFalse(HunterPatrol.GivesUp(300f, false, true));
            // her hearth: lit from dusk through the night, cold by day
            Assert.IsTrue(HearthFire.Lit(18.5f)); Assert.IsTrue(HearthFire.Lit(0f)); Assert.IsTrue(HearthFire.Lit(6.5f));
            Assert.IsFalse(HearthFire.Lit(7.5f)); Assert.IsFalse(HearthFire.Lit(12f)); Assert.IsFalse(HearthFire.Lit(17.5f));
            // the water's marks: seen from a whole region off; the springs carry their own, the fen's pools none
            Assert.GreaterOrEqual(WaterEdge.SeenFrom, 1000f);
            Assert.IsTrue(WaterMark.IsSpring("the spring", false));
            Assert.IsFalse(WaterMark.IsSpring("the pool", true));
            Assert.IsFalse(WaterMark.IsSpring("the river", false));
            // a chase: he sprints, stands winded, jogs, and round again; never faster than his own speed
            Assert.AreEqual(HunterSenses.SprintShare, HunterSenses.BreathShare(3f), 0.001f);
            Assert.AreEqual(0f, HunterSenses.BreathShare(12f), 0.001f, "winded: he stands");
            Assert.AreEqual(HunterSenses.JogShare, HunterSenses.BreathShare(18f), 0.001f);
            Assert.AreEqual(HunterSenses.SprintShare, HunterSenses.BreathShare(26f), 0.001f, "his breath back");
            Assert.Less(HunterSenses.SprintShare, 1f);
            // a hiding place: known to a man who sees him go in from close by, to nobody else
            Assert.IsTrue(HidingPlace.Known(true, 10f));
            Assert.IsFalse(HidingPlace.Known(true, 20f));
            Assert.IsFalse(HidingPlace.Known(false, 3f));
            Assert.AreEqual(3, WildwoodMap.Springs(WildwoodStory.Marsh).Length, "the fen has clean water of its own");
            Assert.GreaterOrEqual(HidingMark.ShowWithin, 500f);
            // caught in a torch's light: by night, within its circle, only a man who carries one
            Assert.IsTrue(HunterSenses.InTorchLight(true, 23f, 6f));
            Assert.IsFalse(HunterSenses.InTorchLight(true, 23f, 9f));
            Assert.IsFalse(HunterSenses.InTorchLight(true, 13f, 3f), "not by day");
            Assert.IsFalse(HunterSenses.InTorchLight(false, 23f, 3f), "a hound carries no torch");
            Assert.Greater(HunterSenses.WhistleHeard, HunterSenses.TorchLight * 4f);
            Assert.AreEqual(5f, HunterSenses.HoundStandOff, 0.001f);
            // the fen fire runs in fans of fingers right across the band: every fan's root burns, the same seed gives
            // the same fire, more lane than fire, and a man can walk from its south edge to its north on ground that
            // never burns (a lane right through)
            const int fw = 300, fd = 38;
            var fingers = FireGrid.Fingers(fw, fd, 7303, 150, 4, out int[] spots);
            Assert.GreaterOrEqual(spots.Length, 9, "fans right across");
            Assert.AreEqual(4 * fw + 150, spots[0], 6, "the torch's own fan first");
            foreach (int sp in spots) Assert.IsTrue(fingers[sp]);
            CollectionAssert.AreEqual(fingers, FireGrid.Fingers(fw, fd, 7303, 150, 4, out _), "the same seed, the same fire");
            int burns = 0; foreach (bool f in fingers) if (f) burns++;
            Assert.Greater(burns, fw * fd / 8, "a great deal of fire");
            Assert.Less(burns, fw * fd / 2, "more lane than fire");
            var reach = new bool[fw * fd]; var queue = new System.Collections.Generic.Queue<int>();
            for (int x = 0; x < fw; x++) if (!fingers[x]) { reach[x] = true; queue.Enqueue(x); }
            int lanesOut = 0;
            while (queue.Count > 0)
            {
                int i = queue.Dequeue(), x = i % fw, z = i / fw;
                foreach (int j in new[] { x > 0 ? i - 1 : -1, x < fw - 1 ? i + 1 : -1, z > 0 ? i - fw : -1, z < fd - 1 ? i + fw : -1 })
                    if (j >= 0 && !fingers[j] && !reach[j]) { reach[j] = true; queue.Enqueue(j); }
            }
            for (int x = 20; x < fw - 20; x++) if (reach[(fd - 1) * fw + x]) lanesOut++;
            Assert.Greater(lanesOut, 20, "lanes come out at the north");
            Assert.Greater(FireGrid.BurnTime(Fuel.Peat), 120f);
            Assert.Greater(FenTasks.BogBiteEvery, 1f, "the bog bites once a moment, not every frame");
            Assert.LessOrEqual(FenFire.SmokeReach, 20f);
            // the full moon rises and sets: no switch (06:00 was dark at once)
            Assert.AreEqual(0f, StarTiers.MoonStrength(4, 19f), 0.001f);
            Assert.AreEqual(1f, StarTiers.MoonStrength(4, 23f), 0.001f);
            Assert.AreEqual(1f, StarTiers.MoonStrength(5, 6f), 0.001f, "still up at dawn: the sun takes over from it");
            Assert.Less(StarTiers.MoonStrength(5, 9f), 0.5f);
            Assert.AreEqual(0f, StarTiers.MoonStrength(5, 9.5f), 0.001f);
            Assert.AreEqual(0f, StarTiers.MoonStrength(5, 23f), 0.001f, "the next night is black");
            // a long message stays up longer; a short one as it did
            Assert.AreEqual(3f, Ashvale.UI.Toasts.Lifetime(3f, 40), 0.001f);
            Assert.Greater(Ashvale.UI.Toasts.Lifetime(3f, 160), 6f);
            Assert.LessOrEqual(Ashvale.UI.Toasts.Lifetime(3f, 4000), 9f);
            // "for some reason fatigue doesn't go down": he tires in Chapter VII's wood, not in the hamlet, not in Chapter IX
            Assert.IsTrue(WildwoodManager.WildwoodTires(true, WildwoodStory.Road));
            Assert.IsTrue(WildwoodManager.WildwoodTires(true, WildwoodStory.OldForest));
            Assert.IsFalse(WildwoodManager.WildwoodTires(true, WildwoodStory.Village));
            Assert.IsFalse(WildwoodManager.WildwoodTires(false, WildwoodStory.Pines));
            Assert.AreEqual(0.5f, WildwoodManager.TiringScale(720f, 1440f), 0.001f, "rested to collapsing in one day");
            Assert.AreEqual(1f, WildwoodManager.TiringScale(720f, 300f), 0.001f, "never faster than the usual");
            // "I loaded my save and can't walk": one unreachable beast's search must not hold the hero's own click up
            Assert.GreaterOrEqual(WildwoodManager.PathIterations, 2000);
        }

        [Test]
        public void ANewRegion_KeepsHalf_AndStartsItsPeakOver()
        {
            var s = Fresh(4f);
            Assert.AreEqual(4f, s.RegionPeak, 1e-4f);
            s.NewRegion();
            Assert.AreEqual(2f, s.Value, 1e-4f);
            Assert.AreEqual(2f, s.RegionPeak, 1e-4f);
            // Chapter VII: all of it crosses with him, and the new region's peak starts there
            var hunted = Fresh(4f);
            hunted.NewRegion(StarTiers.RegionKeep);
            Assert.AreEqual(4f, hunted.Value, 1e-4f, "the stars go with him into the next region");
            Assert.AreEqual(4f, hunted.RegionPeak, 1e-4f);
            var calm = Fresh(0f);
            calm.NewRegion();
            Assert.AreEqual(0f, calm.RegionPeak, "a region left at zero starts the next at zero (Nobody saw)");
        }

        [Test]
        public void FiveStarsShakenOff_IsReportedOnce()
        {
            var s = Fresh();
            int shook = 0;
            s.ShookThemOff += () => shook++;
            s.Add(5f);
            Assert.IsTrue(s.WasAtFive);
            s.HidingPlace(); s.HidingPlace();
            Assert.AreEqual(1, shook);
            Assert.IsFalse(s.WasAtFive);
            s.Add(2f); s.HidingPlace();
            Assert.AreEqual(1, shook, "only after five stars");
        }

        [Test]
        public void Searchers_FollowTheStars_CappedAndEased()
        {
            var t = new WildwoodTuning();
            Assert.AreEqual(0, Fresh(0f).Searchers(false));
            Assert.AreEqual(t.searchers[3], Fresh(3f).Searchers(false));
            Assert.LessOrEqual(Fresh(5f).Searchers(false), t.maxSearchers);
            Assert.Less(Fresh(5f).Searchers(true), Fresh(5f).Searchers(false));
        }

        [Test]
        public void Sight_ShortAtNight_TorchAndALitHeroShowFar_RainAndFogShorten()
        {
            float day = Stealth.SightRange(18f, 12f, 0f, false, false, false);
            float night = Stealth.SightRange(18f, 1f, 0f, false, false, false);
            Assert.AreEqual(18f, day, 1e-3f);
            Assert.Less(night, day * 0.5f);
            Assert.GreaterOrEqual(Stealth.SightRange(18f, 1f, 0f, false, false, true), Stealth.TorchSight);
            Assert.GreaterOrEqual(Stealth.SightRange(18f, 1f, 0f, false, true, false), Stealth.LitHeroSight - 1e-3f, "a light in his hand shows him at night");
            Assert.Less(Stealth.SightRange(18f, 12f, 1f, false, false, false), day);
            Assert.Less(Stealth.SightRange(18f, 12f, 0f, true, false, false), day);
            Assert.Greater(Stealth.Daylight(6f), Stealth.Daylight(4f));
            // with no light in his hand he is far harder to see by night, and harder already at dusk
            Assert.AreEqual(18f * Stealth.UnlitNightShare, Stealth.SightRange(18f, 1f, 0f, false, false, false), 1e-3f);
            Assert.AreEqual(Stealth.TorchSight, Stealth.SightRange(18f, 1f, 0f, false, false, true), 1e-3f, "a torch-bearer sees him only in his own torch's circle");
            float dusk = Stealth.SightRange(18f, 19f, 0f, false, false, false);
            Assert.Less(dusk, day); Assert.Greater(dusk, night);
            Assert.Greater(Stealth.SightRange(18f, 1f, 0f, false, true, false), Stealth.SightRange(18f, 1f, 0f, false, false, true) * 3f, "a light in his hand gives him away three times as far");
            Assert.Less(Stealth.Daylight(19f), Stealth.Daylight(17f));
        }

        [Test]
        public void TheCone_CoverAndBehind()
        {
            var eye = UnityEngine.Vector3.zero; var fwd = UnityEngine.Vector3.forward;
            Assert.IsTrue(Stealth.InCone(eye, fwd, new UnityEngine.Vector3(0f, 0f, 10f), 15f));
            Assert.IsFalse(Stealth.InCone(eye, fwd, new UnityEngine.Vector3(0f, 0f, 20f), 15f), "beyond his sight");
            Assert.IsFalse(Stealth.InCone(eye, fwd, new UnityEngine.Vector3(10f, 0f, -2f), 15f), "beside and behind him");
            Assert.IsTrue(Stealth.HiddenByCover(true, 6f));
            Assert.IsFalse(Stealth.HiddenByCover(true, 1.5f), "someone walked right into the bush");
            Assert.IsFalse(Stealth.HiddenByCover(false, 6f));
            Assert.IsTrue(Stealth.Behind(eye, fwd, new UnityEngine.Vector3(0f, 0f, -1f)));
            Assert.IsFalse(Stealth.Behind(eye, fwd, new UnityEngine.Vector3(1f, 0f, 0f)), "beside him isn't behind");
        }

        [Test]
        public void Awareness_FasterClose_AndRunningIsLoud()
        {
            Assert.Greater(Stealth.AwarenessRate(1f, 18f, false), Stealth.AwarenessRate(16f, 18f, false));
            Assert.Greater(Stealth.AwarenessRate(8f, 18f, true), Stealth.AwarenessRate(8f, 18f, false));
            Assert.Greater(Stealth.NoiseRange(true, true, 0f), Stealth.NoiseRange(false, true, 0f));
            Assert.AreEqual(0f, Stealth.NoiseRange(false, false, 0f));
            Assert.Less(Stealth.NoiseRange(true, true, 1f), Stealth.NoiseRange(true, true, 0f), "rain covers the footsteps");
        }

        [Test]
        public void TheTrail_LeadsTheDogOnward_FadesAndWaterBreaksIt()
        {
            var t = new HeroTrail();
            for (int i = 0; i <= 20; i++) t.Walk(new UnityEngine.Vector3(i, 0f, 0f), i);
            Assert.AreEqual(7, t.Count, "a mark every 2.5 m (0, 3, 6 … 18)");
            int next = t.NextFor(new UnityEngine.Vector3(0f, 0f, 1f), 5f);
            Assert.Greater(t[next].x, 0f, "the dog goes on toward the hero");
            Assert.AreEqual(-1, t.NextFor(new UnityEngine.Vector3(0f, 0f, 40f), 5f), "nothing to smell from far off");
            t.Fade(HeroTrail.Lifetime + 10f);
            Assert.Less(t.Count, 7, "old marks fade");
            t.Break();
            Assert.AreEqual(0, t.Count);
        }

        [Test]
        public void SearchParties_ByRegion_FewerAtNight_NoneAtZero()
        {
            CollectionAssert.Contains(SearchParties.Party(WildwoodStory.Marsh, 0), HunterKind.Hound);
            CollectionAssert.Contains(SearchParties.Party(WildwoodStory.Road, 0), HunterKind.Guard);
            var s = Fresh(5f);
            Assert.AreEqual(0, SearchParties.Wanted(Fresh(0f), false, 12f));
            Assert.Greater(SearchParties.Wanted(s, false, 12f), SearchParties.Wanted(s, false, 1f));
            Assert.LessOrEqual(SearchParties.Wanted(s, false, 12f), StarTiers.MaxSearchers);
            Assert.GreaterOrEqual(SearchParties.Wanted(Fresh(1f), false, 1f), 1, "even at night one star sends someone");
        }

        [Test]
        public void Stars_MoreAndStrongerAndSmarter_TheHigherTheyGo()
        {
            for (int st = 1; st <= 5; st++)
            {
                Assert.GreaterOrEqual(StarTiers.Searchers(st), StarTiers.Searchers(st - 1), "never fewer searchers with more stars");
                Assert.GreaterOrEqual(StarTiers.Strength(st), StarTiers.Strength(st - 1));
                Assert.GreaterOrEqual(StarTiers.LoseTrack(st), StarTiers.LoseTrack(st - 1));
                Assert.GreaterOrEqual(StarTiers.SearchRadius(st), StarTiers.SearchRadius(st - 1));
                Assert.LessOrEqual(StarTiers.FallShare(st), StarTiers.FallShare(st - 1), "high stars fall more slowly");
            }
            Assert.Greater(StarTiers.Searchers(5), StarTiers.Searchers(1) * 3, "five stars is a different game from one");
            Assert.AreEqual(0f, StarTiers.WordEvery(2), "below three stars they only know where he was last seen");
            Assert.Greater(StarTiers.WordEvery(3), StarTiers.WordEvery(5), "word of him comes more often the higher it goes");
            Assert.Less(StarTiers.WordError(5), StarTiers.WordError(3), "and closer");
            // runners only from three stars; archers from two; every region gets its runners at five
            for (int region = WildwoodStory.Road; region <= WildwoodStory.OldForest; region++)
            {
                bool runnerLow = false, runnerHigh = false, archer = false;
                for (int i = 0; i < 8; i++)
                {
                    foreach (var k in StarTiers.Party(region, i, 1)) runnerLow |= k == HunterKind.Runner;
                    foreach (var k in StarTiers.Party(region, i, 5)) { runnerHigh |= k == HunterKind.Runner; archer |= k == HunterKind.Archer; }
                }
                Assert.IsFalse(runnerLow, "no runners at one star in region " + region);
                Assert.IsTrue(runnerHigh, "runners at five stars in region " + region);
                if (region != WildwoodStory.Marsh) Assert.IsTrue(archer, "archers at five stars in region " + region);
            }
            // at five stars nothing falls while he keeps moving; standing hidden it still does, slowly
            var five = Fresh(5f);
            for (int i = 0; i < 600; i++) five.Unseen(1f, LyingLow.Moving);
            Assert.AreEqual(5f, five.Value, 0.001f, "five stars don't fall on the move");
            for (int i = 0; i < 600; i++) five.Unseen(1f, LyingLow.InCover);
            Assert.Less(five.Value, 5f, "in cover they do");
        }

        [Test]
        public void Hills_EveryRegion_StartsDry_PathsWalkable_WatersWhereTheyShouldBe()
        {
            for (int region = WildwoodStory.Road; region <= WildwoodStory.OldForest; region++)
            {
                var s = WildwoodMap.Of(region);
                Assert.IsNotNull(s, "region " + region);
                Assert.IsNull(s.WaterAt(s.start.x, s.start.y), "the start is dry in region " + region);
                Assert.Less(s.Steepness(s.start.x, s.start.y), 20f, "the start is level in region " + region);
                Assert.Less(Mathf.Abs(s.start.y), WildwoodMap.Half, "the start is inside the square");
                // heights stay inside the terrain's range everywhere on the terrain
                for (float x = -WildwoodMap.TerrainHalf; x <= WildwoodMap.TerrainHalf; x += 70f)
                    for (float z = -WildwoodMap.TerrainHalf; z <= WildwoodMap.TerrainHalf; z += 70f)
                    {
                        float y = s.HeightAt(x, z);
                        Assert.That(y >= 0.5f && y < WildwoodMap.MaxHeight - 10f, "height " + y + " at " + x + ", " + z + " in region " + region);
                    }
                // a path is easy ground along its whole length, out of the water (but for fords and bridges)
                for (int p = 0; p < s.paths.Count; p++)
                    for (int i = 0; i + 1 < s.paths[p].Length; i++)
                        for (float t = 0f; t <= 1f; t += 0.1f)
                        {
                            var q = Vector2.Lerp(s.paths[p][i], s.paths[p][i + 1], t);
                            if (Mathf.Abs(q.x) > WildwoodMap.Half - 22f || Mathf.Abs(q.y) > WildwoodMap.Half - 22f) continue;   // the rim's notch
                            if (s.InChannel(q.x, q.y, 6f) || s.OnWall(q.x, q.y, 2f)) continue;
                            Assert.Less(s.Steepness(q.x, q.y), 34f, "path " + p + " too steep at " + q + " in region " + region);
                        }
            }
            var road = WildwoodMap.Of(WildwoodStory.Road);
            var alder = road.Find(WildwoodMap.Alder);
            Assert.IsTrue(alder.barrier && alder.Wet);
            Assert.IsTrue(alder.AtFord(WildwoodMap.Ford.x, WildwoodMap.Ford.y), "the ford is on the Alder");
            Assert.Less(alder.Distance(WildwoodMap.Ford.x, WildwoodMap.Ford.y, out _), 2f);
            Assert.Greater(alder.water - road.HeightAt(-60f, -135f), 2f, "the Alder is deep in its middle");
            Assert.Less(alder.water - road.HeightAt(WildwoodMap.Ford.x, WildwoodMap.Ford.y), 0.6f, "and shallow at the ford");
            var cleft = road.Find(WildwoodMap.Cleft);
            Assert.Greater(road.HeightAt(WildwoodMap.Bridge.x - 6f, WildwoodMap.Bridge.y - 14f) - road.HeightAt(WildwoodMap.Bridge.x + 40f, 176f), 8f, "the Cleft is a real drop");
            Assert.IsFalse(cleft.Wet);
            // the fen: the bog takes him off the safe path, not on it
            Assert.IsFalse(WildwoodMap.InBog(WildwoodMap.SafePath[2].x, WildwoodMap.SafePath[2].y));
            Assert.IsTrue(WildwoodMap.InBog(200f, 60f));
            Assert.IsFalse(WildwoodMap.InBog(200f, -200f), "firm ground south of the belt");
            var fen = WildwoodMap.Of(WildwoodStory.Marsh);
            Assert.IsNotNull(fen.PondAt(WildwoodMap.SnakeIsland.x + 40f, WildwoodMap.SnakeIsland.y), "the mere's water");
            Assert.IsNull(fen.PondAt(WildwoodMap.SnakeIsland.x, WildwoodMap.SnakeIsland.y), "the island is dry");
        }

        [Test]
        public void Tasks_PlainRules_Disguise_Bog_Bells_Forage()
        {
            // the disguise is all four pieces, each in its place
            var g = WildTasks.WardenGear;
            Assert.IsTrue(WildTasks.Disguised(g[0], g[1], g[2], g[3]));
            Assert.IsFalse(WildTasks.Disguised(g[0], g[1], g[2], null), "no boots, no disguise");
            Assert.IsFalse(WildTasks.Disguised(g[0], "item_padded_tunic", g[2], g[3]));
            Assert.IsFalse(WildTasks.Disguised(null, null, null, null));
            // the bog takes him anywhere in the belt until he knows the path; then only off it
            var onPath = WildwoodMap.SafePath[3];
            Assert.IsTrue(FenTasks.Takes(onPath.x, onPath.y, false), "blind, even the path is no use");
            Assert.IsFalse(FenTasks.Takes(onPath.x, onPath.y, true), "knowing it, the path bears him");
            Assert.IsTrue(FenTasks.Takes(250f, 60f, true), "off the path the bog still takes him");
            Assert.IsFalse(FenTasks.Takes(0f, WildwoodMap.BogSouth - 20f, false), "firm ground south of the belt");
            Assert.IsFalse(FenTasks.Takes(0f, WildwoodMap.BogNorth + 20f, false), "and north of it");
            // the safe path leads from the belt's south edge to its north edge
            Assert.LessOrEqual(WildwoodMap.SafePath[0].y, WildwoodMap.BogSouth + 1f);
            Assert.GreaterOrEqual(WildwoodMap.SafePath[WildwoodMap.SafePath.Length - 1].y, WildwoodMap.BogNorth - 1f);
            // a bell line rings when his step crosses it, not when he walks beside it or stops short
            var a = new Vector2(-20f, 0f); var b = new Vector2(20f, 0f);
            Assert.IsTrue(BellLine.Crossed(new Vector2(1f, -1f), new Vector2(1f, 1f), a, b));
            Assert.IsFalse(BellLine.Crossed(new Vector2(1f, -3f), new Vector2(1f, -1f), a, b), "stopped short");
            Assert.IsFalse(BellLine.Crossed(new Vector2(30f, -1f), new Vector2(30f, 1f), a, b), "past its end");
            // being put somewhere (a loaded game, a scene) is not a step through the cord
            Assert.IsTrue(BellLine.IsStep(new Vector3(0f, 0f, 0f), new Vector3(0.2f, 0f, 0.1f)));
            Assert.IsFalse(BellLine.IsStep(new Vector3(0f, 0f, -318f), new Vector3(0f, 0f, 296f)), "from the region's start to Varek's clearing in one go");
            // what he picked grows back after a day and a bit
            Assert.IsFalse(ForageSpot.Regrown(10.0, 10.0 + ForageSpot.RegrowHours - 1.0));
            Assert.IsTrue(ForageSpot.Regrown(10.0, 10.0 + ForageSpot.RegrowHours));
            // the Alder runs west to east: a spot north of it is across
            var alder = WildwoodMap.Of(WildwoodStory.Road).Find(WildwoodMap.Alder);
            Assert.Greater(WildwoodMap.RaftNorth.y, alder.ZAt(WildwoodMap.RaftNorth.x), "the raft's far bank is north of the river");
            Assert.Less(WildwoodMap.Of(WildwoodStory.Road).start.y, alder.ZAt(0f), "the start is south of it");
            // Varek's snares lie in the dell, south of his clearing, before and between the bell lines, no two together
            Assert.IsTrue(Snare.Springs(new Vector2(0.3f, 0.3f), Vector2.zero), "a foot in the noose springs it");
            Assert.IsFalse(Snare.Springs(new Vector2(1.2f, 0f), Vector2.zero), "a step beside it does not");
            var snares = WildwoodMap.Snares;
            for (int i = 0; i < snares.Length; i++)
            {
                Assert.Greater(snares[i].y, WildwoodMap.DellSouth.y, "snare " + i + " is in the dell");
                Assert.Less(snares[i].y, WildwoodMap.VarekClearing.y - 20f, "and short of the clearing");
                Assert.Less(WildwoodMap.Of(WildwoodStory.OldForest).Steepness(snares[i].x, snares[i].y), 30f, "on ground he walks");
                foreach (float line in WildwoodMap.BellLines) Assert.Greater(Mathf.Abs(snares[i].y - line), 2f, "not under a bell line");
                for (int j = i + 1; j < snares.Length; j++) Assert.Greater((snares[i] - snares[j]).magnitude, 4f);
            }
            // the forest's voices keep their hours: owls only in the true dark, the day's birds by day, frogs dusk to dawn
            Assert.IsFalse(ForestSounds.DeepNight(12f)); Assert.IsFalse(ForestSounds.DeepNight(19f), "dusk is not the owls' hour yet");
            Assert.IsTrue(ForestSounds.DeepNight(23f)); Assert.IsTrue(ForestSounds.DeepNight(2f)); Assert.IsFalse(ForestSounds.DeepNight(6f));
            Assert.IsTrue(ForestSounds.BirdDay(10f)); Assert.IsFalse(ForestSounds.BirdDay(22f)); Assert.IsTrue(ForestSounds.DawnChorus(6f)); Assert.IsFalse(ForestSounds.DawnChorus(12f));
            Assert.IsTrue(ForestSounds.FrogHours(21f)); Assert.IsFalse(ForestSounds.FrogHours(13f));
            for (float hr = 0f; hr < 24f; hr += 0.5f) Assert.IsFalse(ForestSounds.DeepNight(hr) && ForestSounds.BirdDay(hr), "no hour has both owls and day birds: " + hr);
            // a walker's steps are heard only close by, louder the nearer; a cart only as it passes
            Assert.AreEqual(0f, ForestSounds.StepLoudness(ForestSounds.StepsWithin + 1f));
            Assert.Greater(ForestSounds.StepLoudness(2f), ForestSounds.StepLoudness(10f));
            Assert.Less(RoadCart.HeardWithin, 40f);
            // the way on to the next region is shut while he has any star (Chapter VII only)
            Assert.IsTrue(RegionExit.StarsRefuse(1, true)); Assert.IsTrue(RegionExit.StarsRefuse(5, true));
            Assert.IsFalse(RegionExit.StarsRefuse(0, true)); Assert.IsFalse(RegionExit.StarsRefuse(3, false), "Chapter IX's flight goes on with its stars");
            // hunted, he doesn't mend (Chapter VII only)
            Assert.IsTrue(WildwoodManager.HealthHeldBack(1, true)); Assert.IsFalse(WildwoodManager.HealthHeldBack(0, true)); Assert.IsFalse(WildwoodManager.HealthHeldBack(4, false));
            // the moon is full one night in six, and the same night before and after midnight
            int fulls = 0; for (int d = 1; d <= 60; d++) if (StarTiers.FullMoonNight(d, 22f)) fulls++;
            Assert.AreEqual(60 / StarTiers.MoonCycle, fulls);
            for (int d = 1; d <= 12; d++) Assert.AreEqual(StarTiers.FullMoonNight(d, 23f), StarTiers.FullMoonNight(d + 1, 2f), "one night, either side of midnight: day " + d);
            // by its light a hunter sees further than on a black night, and no further than by day
            float black = Stealth.SightRange(18f, 1f, 0f, false, false, false);
            Stealth.Moonlight = 1f;
            float moonlit = Stealth.SightRange(18f, 1f, 0f, false, false, false), noon = Stealth.SightRange(18f, 12f, 0f, false, false, false);
            Stealth.Moonlight = 0f;
            Assert.Greater(moonlit, black); Assert.Less(moonlit, noon);
            // the wood's black hours: none by day or at dusk, full black through the night, eased at both ends
            Assert.AreEqual(0f, Ashvale.World.DayNightLighting.OwnBlackness(12f, 20.5f, 5.5f)); Assert.AreEqual(0f, Ashvale.World.DayNightLighting.OwnBlackness(19f, 20.5f, 5.5f));
            Assert.AreEqual(1f, Ashvale.World.DayNightLighting.OwnBlackness(23f, 20.5f, 5.5f)); Assert.AreEqual(1f, Ashvale.World.DayNightLighting.OwnBlackness(3f, 20.5f, 5.5f));
            Assert.AreEqual(0f, Ashvale.World.DayNightLighting.OwnBlackness(6f, 20.5f, 5.5f));
            float easing = Ashvale.World.DayNightLighting.OwnBlackness(20f, 20.5f, 5.5f); Assert.Greater(easing, 0f); Assert.Less(easing, 1f);
            // the mark over something to eat shows only near it
            Assert.AreEqual(0f, ForageMark.Strength(ForageMark.ShowWithin + 1f)); Assert.AreEqual(1f, ForageMark.Strength(5f));
            // the four marks stand in four different quarters of the old wood
            for (int i = 0; i < WildwoodMap.Marks.Length; i++)
                for (int j = i + 1; j < WildwoodMap.Marks.Length; j++)
                    Assert.Greater((WildwoodMap.Marks[i] - WildwoodMap.Marks[j]).magnitude, 200f, "marks " + i + " and " + j + " are far apart");
        }

        [Test]
        public void SearchParties_ChapterNine_WardensWestThenTheArmyInTheFlight()
        {
            CollectionAssert.Contains(SearchParties.PartyNine(Ashvale.Homecoming.HomecomingStory.Meadows, 0), HunterKind.Guard);
            for (int r = Ashvale.Homecoming.HomecomingStory.Meadows; r <= Ashvale.Homecoming.HomecomingStory.Farmsteads; r++)
                for (int i = 0; i < 4; i++)
                    foreach (var k in SearchParties.PartyNine(r, i))
                        Assert.That(k != HunterKind.Soldier && k != HunterKind.ArmyArcher && k != HunterKind.BattleMage, "no army before the betrayal");
            bool soldiers = false, dogs = false, mages = false;
            for (int i = 0; i < 4; i++)
                foreach (var k in SearchParties.PartyNine(Ashvale.Homecoming.HomecomingStory.River, i))
                { soldiers |= k == HunterKind.Soldier; dogs |= k == HunterKind.Hound; mages |= k == HunterKind.BattleMage; }
            Assert.IsTrue(soldiers && dogs && mages, "the flight: soldiers, trackers' dogs and battle mages");
            CollectionAssert.Contains(SearchParties.ExitWatchNine(Ashvale.Homecoming.HomecomingStory.Woods), HunterKind.Soldier);
            CollectionAssert.Contains(SearchParties.Party(WildwoodStory.Road, 0), HunterKind.Guard, "Chapter VII's parties unchanged outside chapter 9");
        }

        [Test]
        public void Rain_ComesInSeededSpells_NeverAtTheChaptersStart()
        {
            int wet = 0, total = 0;
            for (float h = 0f; h < 24f * 14f; h += 0.25f)
            {
                bool r = WildwoodWeather.RainAt(42, h, 0f);
                Assert.AreEqual(r, WildwoodWeather.RainAt(42, h, 0f), "the same game, the same showers");
                if (h < WildwoodWeather.BlockHours) Assert.IsFalse(r, "the chapter opens dry");
                if (r) wet++; total++;
            }
            float share = wet / (float)total;
            Assert.Greater(share, 0.03f, "it does rain");
            Assert.Less(share, 0.35f, "but mostly it doesn't");
        }

        [Test]
        public void TheHiddenDoor_ReadsWolfMoonRavenEye()
        {
            Assert.AreEqual(HiddenDoor.Sign.Wolf, HiddenDoor.TopSign(0));
            Assert.AreEqual(HiddenDoor.Sign.Wolf, HiddenDoor.TopSign(4), "a full turn round");
            CollectionAssert.AreEquivalent(new[] { HiddenDoor.Sign.Wolf, HiddenDoor.Sign.Eye, HiddenDoor.Sign.Raven, HiddenDoor.Sign.Moon },
                new[] { HiddenDoor.TopSign(0), HiddenDoor.TopSign(1), HiddenDoor.TopSign(2), HiddenDoor.TopSign(3) }, "each turn shows another sign");
            Assert.IsTrue(HiddenDoor.Solved(new[] { 0, 3, 2, 1 }));
            Assert.IsFalse(HiddenDoor.Solved(new[] { 2, 0, 1, 3 }), "the start isn't the answer");
            Assert.IsFalse(HiddenDoor.Solved(new[] { 0, 3, 2 }));
        }

        [Test]
        public void Campfires_SaveOnlyAtOneStarOrLess()
        {
            Assert.IsTrue(Fresh(0f).CampfireSaves);
            Assert.IsTrue(Fresh(1f).CampfireSaves);
            Assert.IsFalse(Fresh(1.5f).CampfireSaves);
        }

        [Test]
        public void TheHunt_RunsYouDown_AndWatchesTheWayOut()
        {
            var t = new WildwoodTuning();
            Assert.Greater(4.1f * t.chaseSpeed, 4.5f, "a chasing hunter outpaces the hero walking");
            Assert.Less(4.1f * t.chaseSpeed, 4.5f * 1.6f, "and the hero running outpaces him");
            Assert.Less(SearchParties.ExitWatchUntil, SearchParties.ExitWatchFrom);
            Assert.AreEqual(2, SearchParties.ExitWatch(WildwoodStory.Road).Length);
            Assert.AreEqual(HunterKind.Guard, SearchParties.ExitWatch(WildwoodStory.Road)[0]);
            Assert.AreEqual(HunterKind.Adventurer, SearchParties.ExitWatch(WildwoodStory.OldForest)[0]);
        }

        [Test]
        public void ForestMusic_RisesAtOnce_FallsAfterTheDelay_DrumsInTheFight()
        {
            Assert.AreEqual(WildwoodMusic.Calm, WildwoodMusic.LayerFor(1));
            Assert.AreEqual(WildwoodMusic.Tense, WildwoodMusic.LayerFor(3));
            Assert.AreEqual(WildwoodMusic.Hunt, WildwoodMusic.LayerFor(4));
            var m = new WildwoodMusic();
            Assert.AreEqual(WildwoodMusic.Hunt, m.Update(5, false, 0.5f));
            Assert.AreEqual(WildwoodMusic.Hunt, m.Update(1, false, WildwoodMusic.FallDelay - 1f));
            Assert.AreEqual(WildwoodMusic.Hunt, m.Update(4, false, 0.5f));          // back up: the wait starts over
            Assert.AreEqual(WildwoodMusic.Hunt, m.Update(2, false, WildwoodMusic.FallDelay - 1f));
            Assert.AreEqual(WildwoodMusic.Tense, m.Update(2, false, 1.5f));
            Assert.AreEqual(WildwoodMusic.Hunt, m.Update(0, true, 0.5f));           // Varek's fight: the drums, whatever the stars
        }
    }
}
