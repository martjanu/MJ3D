using System.Collections.Generic;
using System.IO;
using System.Linq;
using Ashvale.Pit;
using Ashvale.Save;
using Ashvale.UI;
using NUnit.Framework;
using UnityEngine;

namespace Ashvale.Tests
{
    /// <summary>Chapter VI: the Pit's rules (PitWorld) — the floors, the platform, the food, the gas, poison, the save.</summary>
    public class PitTests
    {
        static PitWorld NewWorld(int seed) => new PitWorld(PitWorld.NewPit(seed));

        /// <summary>The platform's run as the scene will see it: the food on board as it reaches each floor.</summary>
        static int EmptyAt(PitWorld w)
        {
            w.LoadPlatform();
            int empty = w.Bottom;
            for (int f = 1; f < w.Bottom; f++)
            {
                if (empty == w.Bottom && w.FoodOnPlatform() < 1f) empty = f;
                if (f != w.Data.heroFloor && w.Stops(f)) w.EatAt(f);
            }
            return empty;
        }

        [Test]
        public void NewPit_FourPerFloor_CorvinOnTheFirst_IdsUnique()
        {
            var w = NewWorld(7);
            Assert.AreEqual(320, w.Data.prisoners.Count);
            for (int f = 1; f <= 80; f++) Assert.AreEqual(4, w.Data.prisoners.Count(p => p.floor == f), "floor " + f);
            Assert.AreEqual(1, w.Data.prisoners.Single(p => p.id == PitWorld.CorvinId).floor);
            Assert.AreEqual(w.Data.prisoners.Count, w.Data.prisoners.Select(p => p.id).Distinct().Count());
            Assert.AreEqual(1, w.Data.heroFloor);
            Assert.IsTrue(w.Data.started);
            // friendlier at the top, crueller deep down
            float TopCruel() => w.Data.prisoners.Count(p => p.floor <= 12 && p.temper == 2);
            float DeepCruel() => w.Data.prisoners.Count(p => p.floor >= 57 && p.temper == 2);
            Assert.Less(TopCruel(), DeepCruel());
        }

        [Test]
        public void Platform_PassesEmptyFloors_StopsWhereAnyoneLives_AndAtTheBottom()
        {
            var w = NewWorld(3);
            foreach (var p in w.Data.prisoners.Where(p => p.floor == 5 || p.floor == 50)) p.alive = false;
            var stops = w.StopsInOrder();
            Assert.IsFalse(stops.Contains(5)); Assert.IsFalse(stops.Contains(50));
            Assert.IsTrue(stops.Contains(4)); Assert.AreEqual(w.Bottom, stops.Last());
            // the hero alone keeps a floor a stop
            w.Data.heroFloor = 50;
            Assert.IsTrue(w.Stops(50));
        }

        [Test]
        public void DailyLoad_DifferentEveryDay_NearlyTheSameAmount()
        {
            var w = NewWorld(11);
            var t = w.Tuning;
            string last = null;
            for (int day = 0; day < 200; day++)
            {
                w.Data.day = day;
                w.LoadPlatform();
                float food = w.FoodOnPlatform();
                float season = w.SeasonFactor(day);   // lean and feast runs (2026-11-07)
                Assert.GreaterOrEqual(food, t.dailyFood * season * (1f - t.dailyFoodSpread) - 0.01f, "day " + day);
                Assert.LessOrEqual(food, t.dailyFood * season * (1f + t.dailyFoodSpread) + 0.01f, "day " + day);
                Assert.IsTrue(w.Data.platform.All(d => d.sector >= 0 && d.sector < 6));
                string load = string.Join(",", w.Data.platform.Select(d => d.id + d.sector));
                Assert.AreNotEqual(last, load, "day " + day + " came down the same as the day before");
                last = load;
            }
        }

        [Test]
        public void Food_RunsOut_AroundFloor40()
        {
            foreach (int seed in new[] { 11, 22, 33 })
            {
                var w = NewWorld(seed);
                var empties = new List<int>();
                for (int day = 0; day < 40; day++) { empties.Add(EmptyAt(w)); w.EndDay(); }
                empties.Sort();
                int median = empties[empties.Count / 2];
                Assert.That(median, Is.InRange(30, 48), "seed " + seed + ": the food usually ran out at floor " + median);
                Assert.Greater(w.AliveCount(), 200, "seed " + seed + ": the Pit emptied");
            }
        }

        [Test]
        public void Hero_WakesInTheFixedOrder_EveryThirdDay()
        {
            var w = NewWorld(5);
            var seen = new List<int>();
            for (int day = 0; day < 8 * 3; day++)
            {
                w.SimulateDay();
                if (w.Data.day % 3 == 0) seen.Add(w.Data.heroFloor);
            }
            // the fixed order once (heroOrder), then random floors (backlog 64), never the floor he was on
            CollectionAssert.AreEqual(new[] { 60, 30, 73, 6, 78 }, seen.Take(5));
            for (int i = 5; i < seen.Count; i++) Assert.AreNotEqual(seen[i - 1], seen[i]);
        }

        [Test]
        public void Seasons_LeanAndFeast_AverageAboutNormal()   // 2026-11-07, the user
        {
            var w = NewWorld(5);
            float sum = 0f; int lean = 0, feast = 0;
            for (int day = 0; day < 400; day++)
            {
                float f = w.SeasonFactor(day); sum += f;
                if (f < 1f) lean++; if (f > 1f) feast++;
                Assert.AreEqual(w.SeasonOf(day - day % PitWorld.SeasonDays), w.SeasonOf(day), "one run, one season");
            }
            Assert.That(sum / 400f, Is.InRange(0.9f, 1.1f));
            Assert.Greater(lean, 0); Assert.Greater(feast, 0);
        }

        [Test]
        public void Hunger_TurnsTheNeutralAgainstEveryone_AFullStomachCalms()   // 2026-11-07, the user
        {
            var w = NewWorld(7);
            var starving = w.Data.prisoners.Where(p => p.alive && p.temper == 1 && p.id != PitWorld.CorvinId && p.floor <= 80).Take(40).ToList();
            var fed = w.Data.prisoners.Where(p => p.alive && p.temper == 2 && p.id != PitWorld.CorvinId && p.floor <= 80).Take(40).ToList();
            foreach (var p in starving) { p.satiety = 0.1f; p.reaction = (int)Reaction.Ignores; }
            foreach (var p in fed) { p.satiety = 1f; p.reaction = (int)Reaction.Attacks; p.sadist = false; }
            w.EndDay();
            int turned = starving.Count(p => p.reaction == (int)Reaction.Attacks);
            int calmed = fed.Count(p => p.reaction != (int)Reaction.Attacks);
            Assert.That(turned, Is.InRange(5, 25), "about a third of the starving neutral turn");
            Assert.That(calmed, Is.InRange(2, 18), "about a fifth of the fed cruel calm down");
        }

        [Test]
        public void PrisonerSkills_FitWhoTheyAre_AndTheDeepAreTougher()   // 2026-11-07, the user
        {
            var w = NewWorld(19);
            var alive = w.Data.prisoners.Where(p => p.alive && p.floor <= 80).ToList();
            foreach (var p in alive)
            {
                var k = w.SkillOf(p);
                Assert.AreEqual(k, w.SkillOf(p), "the same every time (nothing saved)");
                if (p.id == PitWorld.CorvinId) Assert.AreEqual(PrisonerSkill.None, k);
                if (p.mainHand == "pit_chain") Assert.AreEqual(PrisonerSkill.Chain, k);
                else if (p.temper == 0 && (p.look == null || !p.look.StartsWith("pr_mad"))) Assert.AreEqual(PrisonerSkill.None, k, "the kind have no tricks");
                if (k == PrisonerSkill.Poisoner) Assert.Greater(p.floor, w.Tuning.dripEnd, "spitters live deep");
            }
            int skilled = alive.Count(p => w.SkillOf(p) != PrisonerSkill.None);
            Assert.That(skilled, Is.InRange(alive.Count / 6, alive.Count * 2 / 3), "some, not all");
            Assert.AreEqual(1f, w.Toughness(1), 0.001f);
            Assert.AreEqual(1.8f, w.Toughness(80), 0.001f);
        }

        [Test]
        public void NewArms_CarriedAndTraded_NeverOnThePlatform_HeavierDeep()   // 2026-11-07, the user
        {
            foreach (var id in new[] { "pit_glass_knife", "pit_bone_spear", "pit_chain_flail" })
            {
                Assert.IsTrue(PitItems.IsWeapon(id), id);
                Assert.AreEqual(HandPlace.Main, PitItems.Take(PitWorld.NewPit(1), new DishData { id = id, portions = 1f }), id + " goes to the main hand");
                Assert.IsNotNull(Resources.Load<Sprite>("Icons/" + id), id + " icon");
                Assert.IsNotNull(Resources.Load<GameObject>("PitKit/" + PitKit.ItemPiece(id)), id + " model");
            }
            Assert.IsFalse(PitItems.IsWeapon(PitWorld.PotLid), "the lid is held, not swung");
            Assert.IsNotNull(Resources.Load<GameObject>("PitKit/" + PitKit.ItemPiece(PitWorld.PotLid)));
            var w = NewWorld(3);
            for (int day = 0; day < 300; day++)
            {
                w.Data.day = day; w.LoadPlatform();
                foreach (var d in w.Data.platform) if (PitItems.IsWeapon(d.id)) CollectionAssert.Contains(PitWorld.PlatformWeapons, d.id, "day " + day);
            }
            int heavyTop = 0, heavyDeep = 0;
            var rng = new Ashvale.Dungeon.SeededRandom(9, "test");
            for (int i = 0; i < 2000; i++)
            {
                string top = w.ArmFor(2, rng), deep = w.ArmFor(79, rng);
                if (top == "pit_chain_flail" || top == "pit_bone_spear") heavyTop++;
                if (deep == "pit_chain_flail" || deep == "pit_bone_spear") heavyDeep++;
            }
            Assert.Greater(heavyDeep, heavyTop * 2, "the heavy ones live deep");
            Assert.IsTrue(w.Data.prisoners.Any(p => p.offHand == PitWorld.PotLid || PitItems.IsWeapon(p.offHand)), "some keep a spare to trade");
        }

        [Test]
        public void Hands_StackTheSameThingUpToFour_NotWeapons_NotSpoiltWithClean()   // 2026-11-07, the user
        {
            var d = PitWorld.NewPit(4);
            for (int i = 0; i < 4; i++) Assert.AreEqual(HandPlace.Pocket1, PitItems.Take(d, new DishData { id = "pit_bread", portions = 1f }), "bread " + i + " onto the first");
            Assert.AreEqual(4f, d.heroPocket1.portions, 1e-4f);
            Assert.AreEqual(HandPlace.Pocket2, PitItems.Take(d, new DishData { id = "pit_bread", portions = 1f }), "the fifth to the next place");
            Assert.AreEqual(HandPlace.Off, PitItems.Take(d, new DishData { id = "pit_bread", portions = 1f, poison = 0.1f }), "spoilt bread apart from the clean");
            d.heroPocket2 = new DishData(); d.heroOff = new DishData();
            Assert.AreEqual(HandPlace.Main, PitItems.Take(d, new DishData { id = "pit_bone_club", portions = 1f }));
            Assert.IsNull(PitItems.Take(d, new DishData { id = "pit_bone_club", portions = 1f }), "a weapon doesn't stack");
            Assert.AreEqual(HandPlace.Pocket2, PitItems.Take(d, new DishData { id = PitItems.Rope, portions = 1f }));
            Assert.AreEqual(HandPlace.Pocket2, PitItems.Take(d, new DishData { id = PitItems.Rope, portions = 1f }), "ropes stack too");
            PitItems.UseUpOne(d, HandPlace.Pocket2);
            Assert.AreEqual(1f, d.heroPocket2.portions, 1e-4f, "one rope used, one left");
        }

        [Test]
        public void Ropes_SomePrisonersOwnOne_LeftRopesGetTaken_TheyClimb_AndTheDeadDropTheirs()   // 2026-11-07, the user
        {
            var w = NewWorld(21);
            int ropes = w.Data.prisoners.Count(p => p.rope);
            Assert.Greater(ropes, 0, "some own a rope");
            Assert.Less(ropes, w.Data.prisoners.Count / 8, "rare");
            Assert.IsFalse(w.Data.prisoners.Single(p => p.id == PitWorld.CorvinId).rope);
            // an older save: dealt once, the same each time
            var old = PitWorld.NewPit(21); foreach (var p in old.prisoners) p.rope = false; old.ropesDealt = false;
            var w2 = new PitWorld(old);
            Assert.IsTrue(old.ropesDealt);
            Assert.AreEqual(ropes, old.prisoners.Count(p => p.rope));

            // a hungry one with a rope climbs up a floor in the night; a cruel fed one may go down; never onto floor 0
            var hungry = w.Data.prisoners.First(p => p.alive && p.id != PitWorld.CorvinId && p.floor > 5 && p.floor < 50);
            hungry.rope = true; hungry.satiety = 0.3f + w.Tuning.satietyPerDay; hungry.health = 1f;   // hungry, not yet desperate
            hungry.poison = 0f; int was = hungry.floor;
            var top = w.Data.prisoners.First(p => p.alive && p.id != PitWorld.CorvinId && p != hungry);
            top.rope = true; top.satiety = 0.3f + w.Tuning.satietyPerDay; top.health = 1f; top.floor = 1;
            w.Data.lastMoveDay = w.Data.day;   // no gas tonight
            w.EndDay();
            Assert.AreEqual(was - 1, hungry.floor, "the hungry climb towards the food");
            Assert.AreEqual(1, top.floor, "no climbing onto floor 0");

            // a rope he left hanging far behind is taken by someone there, sooner or later
            var w3 = NewWorld(22);
            w3.Data.hung.Add(new HungRope { floor = 20 }); w3.Data.hung.Add(new HungRope { floor = 40 }); w3.Data.heroFloor = 60;   // two of his (2026-11-08)
            foreach (var p in w3.Data.prisoners) if (p.floor == 20 || p.floor == 21) p.rope = false;
            for (int n = 0; n < 20 && w3.Data.hung.Count > 0; n++) { w3.Data.lastMoveDay = w3.Data.day; w3.EndDay(); }
            Assert.AreEqual(0, w3.Data.hung.Count, "taken in the end");
            // an older save's one rope moves into the list
            var olds = PitWorld.NewPit(22); olds.ropeFloor = 33; olds.ropeX = 1f;
            var ow = new PitWorld(olds);
            Assert.AreEqual(-1, olds.ropeFloor); Assert.AreEqual(33, olds.hung[0].floor); Assert.Contains(33, olds.ropeNotes);

            // a dead man's rope lies where he fell
            var dead = w3.Data.prisoners.First(p => p.alive && p.id != PitWorld.CorvinId);
            dead.rope = true;
            int before = w3.Data.floorItems.Count(fi => fi.item.id == PitItems.Rope);
            w3.DropRope(dead, 1f, 1f);
            Assert.IsFalse(dead.rope);
            Assert.AreEqual(before + 1, w3.Data.floorItems.Count(fi => fi.item.id == PitItems.Rope));
        }

        [Test]
        public void Cures_ManyOnTheSlab_TakenByNeed_StackedToFour_TheDeepCarrySome_MossDown_ThePureTakesAll()   // 2026-11-07, the user
        {
            var w = NewWorld(31);
            w.LoadPlatform();
            int anti = w.Data.platform.Count(d => d.id == PitWorld.Antidote), heal = w.Data.platform.Count(d => d.id == PitWorld.HealPotion);
            Assert.That(anti, Is.InRange(6, 10)); Assert.That(heal, Is.InRange(5, 8));
            Assert.AreEqual(1f, w.CureOf(PitWorld.PureAntidote)); Assert.AreEqual(PitWorld.MossCure, w.CureOf(PitWorld.BitterMoss));
            Assert.AreEqual(PitUse.Antidote, PitItems.UseOf(PitWorld.PureAntidote)); Assert.AreEqual(PitUse.Antidote, PitItems.UseOf(PitWorld.BitterMoss));

            // the clean and whole leave the cures; the poisoned take them, up to four
            w.Data.platform.RemoveAll(d => !PitWorld.IsCure(d.id) && d.id != PitWorld.HealPotion);   // (just the cures)
            var clean = new PrisonerData { id = "clean", alive = true, floor = 5, poison = 0f, health = 1f };
            Assert.AreEqual(-1, w.Grabbable(clean), "nothing they need");
            var sick = new PrisonerData { id = "sick", alive = true, floor = 5, poison = 0.2f, health = 1f };
            for (int k = 0; k < 6; k++) { int i = w.Grabbable(sick); if (i < 0) break; w.PrisonerGrabs(sick, 0f); }
            Assert.That(PitWorld.OffCount(sick), Is.InRange(1, 4));
            Assert.IsTrue(PitWorld.IsCure(sick.offHand));
            PitWorld.TakeOff(sick); PitWorld.TakeOff(sick); PitWorld.TakeOff(sick); PitWorld.TakeOff(sick);
            Assert.AreEqual(0, PitWorld.OffCount(sick)); Assert.AreEqual("", sick.offHand);

            // the deep carry antidotes; the top don't
            Assert.Greater(w.Data.prisoners.Count(p => p.floor > w.Tuning.dripEnd && PitWorld.IsCure(p.offHand)), 0, "the deep carry cures");
            Assert.AreEqual(0, w.Data.prisoners.Count(p => p.floor <= w.Tuning.ledgeEnd && p.offHand == PitWorld.Antidote && p.offCount > 1), "not handed out on the Ledge");
            // moss on about half the deep floors, none above
            int moss = 0, deep = 0;
            for (int f = 1; f < w.Bottom; f++) { var z = w.Zone(f); if (z == PitZone.Rot || z == PitZone.Hungry) { deep++; if (w.HasMoss(f)) moss++; } else Assert.IsFalse(w.HasMoss(f)); }
            Assert.That(moss, Is.InRange(deep / 4, deep * 3 / 4));
            w.Data.mossPicked.Add(60); w.Data.lastMoveDay = w.Data.day; w.EndDay();
            Assert.IsEmpty(w.Data.mossPicked, "it grows back overnight");
        }

        [Test]
        public void TimeSpeed_CyclesOneTwoThreeFive_AndBack()   // 2026-11-07, the user
        {
            Core.GameSpeed.Reset();
            Assert.AreEqual(2f, Core.GameSpeed.Next()); Assert.AreEqual(3f, Core.GameSpeed.Next()); Assert.AreEqual(5f, Core.GameSpeed.Next()); Assert.AreEqual(10f, Core.GameSpeed.Next()); Assert.AreEqual(1f, Core.GameSpeed.Next());
            Core.GameSpeed.Next(); Core.GameSpeed.Reset(); Assert.AreEqual(1f, Core.GameSpeed.Factor);
        }

        [Test]
        public void EmberOnFloor30_GassedToIsKnown()   // 2026-11-07, the user: a mage needs a fighting spell (the writing is now always there)
        {
            var w = NewWorld(9);
            Assert.AreEqual(PitWorld.EmberFloor, w.Tuning.heroOrder[1], "30 is the second of his gas floors");
            Assert.IsFalse(w.GassedTo(PitWorld.EmberFloor), "not before");
            w.Data.heroMoves = 1;   // gassed once: to 60
            Assert.IsFalse(w.GassedTo(PitWorld.EmberFloor));
            w.Data.heroMoves = 2;   // and then to 30
            Assert.IsTrue(w.GassedTo(PitWorld.EmberFloor));
            w.Data.heroMoves = 7;   // round again: still
            Assert.IsTrue(w.GassedTo(PitWorld.EmberFloor));
        }

        [Test]
        public void NextGas_IsKnownOnceItHasCome_AndCountsTheNightsRight()   // 2026-11-07, the user: show when the next gas comes
        {
            var w = NewWorld(9);
            Assert.IsFalse(w.GasSeen, "nothing to tell before the first gassing");
            int n = w.Tuning.moveEveryDays;
            for (int i = 0; i < n; i++) w.EndDay();
            Assert.IsTrue(w.GasSeen);
            for (int left = n; left >= 1; left--)
            {
                Assert.AreEqual(left, w.NightsToGas, "day " + w.Data.day);
                int last = w.Data.lastMoveDay;
                w.EndDay();
                Assert.AreEqual(left == 1, w.Data.lastMoveDay != last, "the gas comes on the night it was told");
            }
        }

        [Test]
        public void PrisonersLamps_SomeCarryOne_AlwaysTheSameOnes_NeverCorvinOrAtTheBottom()   // 2026-11-07, the user: light with the prisoners
        {
            var w = NewWorld(5);
            int carry = 0, all = 0;
            foreach (var p in w.Data.prisoners)
            {
                bool c = PitLights.CarriesLamp(w, p);
                Assert.AreEqual(c, PitLights.CarriesLamp(w, p), "the same prisoner, the same answer");
                if (p.id == PitWorld.CorvinId || p.floor >= w.Bottom) Assert.IsFalse(c, p.id + " carries no lamp");
                else { all++; if (c) carry++; }
            }
            Assert.Greater(carry, 0, "some carry a lamp");
            Assert.Less(carry, all / 2, "most don't: pools of light, not a lit Pit");
            // the deeper, the fewer (the user)
            for (int f = 2; f < w.Bottom; f++) Assert.LessOrEqual(PitLights.LampChance(w, f), PitLights.LampChance(w, f - 1), "floor " + f);
            Assert.AreEqual(0f, PitLights.LampChance(w, w.Bottom));
        }

        [Test]
        public void SpecialFloors_AboutOneInEight_FloodedHaveWater_TheDiaryRunsToTheBottom()   // 2026-11-07, the user
        {
            int special = 0, seeds = 0;
            foreach (int seed in new[] { 1, 2, 3, 4, 5, 6, 7, 8 })
            {
                var w = NewWorld(seed); seeds++;
                Assert.AreEqual(FloorKind.Plain, w.KindOf(1)); Assert.AreEqual(FloorKind.Plain, w.KindOf(w.Bottom));
                for (int f = 2; f < w.Bottom; f++)
                {
                    var k = w.KindOf(f);
                    Assert.AreEqual(k, w.KindOf(f), "the same every time");
                    if (k != FloorKind.Plain) special++;
                    if (k == FloorKind.Flooded) Assert.IsTrue(w.HasTap(f), "a flooded floor has its water");
                    if (k == FloorKind.Collapsed) Assert.IsFalse(string.IsNullOrEmpty(w.StashOf(f)));
                }
            }
            Assert.That(special / (float)seeds, Is.InRange(5f, 16f), "about one floor in eight");
            var d = NewWorld(1).DiaryFloors;
            Assert.AreEqual(PitDiary.Entries.Length, d.Length);
            Assert.AreEqual(NewWorld(1).Bottom, d[d.Length - 1], "the last entry is at the Bottom");
        }

        [Test]
        public void ACagedPrisonerLetOut_IsKindAndOwesTheHero()
        {
            var w = NewWorld(5);
            int n = w.Data.prisoners.Count;
            var p = w.FreeCaged(40);
            Assert.AreEqual(n + 1, w.Data.prisoners.Count);
            Assert.AreEqual(0, p.temper); Assert.GreaterOrEqual(p.favour, 3); Assert.AreEqual(40, p.floor);
            Assert.IsFalse(w.CagedPrisoner(40), "the cage stays open");
        }

        [Test]
        public void OldCorvin_DiesUnfed_NeverInFrontOfTheHero_FeedingKeepsHimAlive()
        {
            var w = NewWorld(5);
            var corvin = w.Data.prisoners.Single(p => p.id == PitWorld.CorvinId);
            int heroAt = 1;
            System.Action night = () => { corvin.satiety = 1f; corvin.health = 1f; w.Data.heroFloor = heroAt; w.EndDay(); };   // fed by the slab; the hero kept where the test puts him (the gas moves him)
            for (int i = 0; i < PitWorld.CorvinDays + 2; i++) night();
            Assert.IsTrue(corvin.alive, "not while the hero is on his floor");
            Assert.IsTrue(w.CorvinWeak, "unfed, he's weak");
            heroAt = 20;
            night();
            Assert.IsFalse(corvin.alive, "unfed, and the hero gone: he dies");
            var w2 = NewWorld(6);
            var c2 = w2.Data.prisoners.Single(p => p.id == PitWorld.CorvinId);
            w2.Data.corvinFed = true;
            for (int i = 0; i < 20; i++) { c2.satiety = 1f; c2.health = 1f; w2.Data.heroFloor = 30; w2.EndDay(); }
            Assert.IsTrue(c2.alive, "fed once, he lives");
            Assert.IsFalse(w2.CorvinWeak);
        }

        [Test]
        public void Bottom_IsNeverGassed_AndNobodyIsCarriedThere()
        {
            var w = NewWorld(9);
            w.Data.heroFloor = w.Bottom;
            for (int day = 0; day < 12; day++)
            {
                w.SimulateDay();
                Assert.AreEqual(w.Bottom, w.Data.heroFloor, "day " + w.Data.day);
                Assert.IsTrue(w.Data.prisoners.All(p => p.floor <= 80), "a prisoner ended up at the Bottom");
            }
        }

        [Test]
        public void Gas_TakesTheDeadAway_AndNewPrisonersFillThePit_CorvinStays()
        {
            var w = NewWorld(13);
            foreach (var p in w.Data.prisoners.Take(40)) if (p.id != PitWorld.CorvinId) p.alive = false;
            w.Data.day = 3; w.Gas();
            Assert.AreEqual(320, w.Data.prisoners.Count);
            Assert.AreEqual(320, w.AliveCount());
            Assert.AreEqual(1, w.Data.prisoners.Single(p => p.id == PitWorld.CorvinId).floor);
            Assert.AreEqual(w.Data.prisoners.Count, w.Data.prisoners.Select(p => p.id).Distinct().Count());
        }

        [Test]
        public void TheStarving_EatTheDead_AndAreFedButPoisoned()
        {
            var w = NewWorld(17);
            foreach (var p in w.Data.prisoners.Where(p => p.floor == 10)) p.floor = 11;
            var body = new PrisonerData { id = "body", look = "pr_worn_1", floor = 10, alive = false, corpseMeat = w.Tuning.corpsePortions };
            var eater = new PrisonerData { id = "eater", look = "pr_mad_1", floor = 10, temper = 1, satiety = 0.1f };
            w.Data.prisoners.Add(body); w.Data.prisoners.Add(eater);
            w.EndDay();
            Assert.Greater(eater.satiety, 0.4f, "the dead fed nobody");
            Assert.Greater(eater.poison, 0.05f, "their meat didn't poison");
            Assert.Less(body.corpseMeat, w.Tuning.corpsePortions);
        }

        [Test]
        public void Prisoners_TakeTheItems_SoLittleReachesTheDeep()
        {
            var w = NewWorld(19);
            int loaded = 0, deep = 0, potions = 0;
            for (int day = 0; day < 30; day++)
            {
                w.LoadPlatform();
                bool Item(DishData d) => !PitWorld.IsFood(d.id) && d.id != PitWorld.Water;
                loaded += w.Data.platform.Count(Item);
                potions += w.Data.platform.Count(d => d.id == PitWorld.HealPotion);
                for (int f = 1; f < w.Bottom; f++)
                {
                    if (f == 41) deep += w.Data.platform.Where(Item).Sum(d => Mathf.RoundToInt(d.portions));
                    if (f != w.Data.heroFloor && w.Stops(f)) w.EatAt(f);
                }
                w.EndDay();
            }
            Assert.Greater(potions, 0, "no healing potion came down in 30 days");
            Assert.Less(deep, loaded / 4, "items reaching floor 41: " + deep + " of " + loaded);
            Assert.IsTrue(w.Data.prisoners.Any(p => !string.IsNullOrEmpty(p.offHand)), "nobody holds anything");
        }

        [Test]
        public void Prisoners_MeetTheHeroDifferently()
        {
            var ps = PitWorld.NewPit(23).prisoners.Where(p => p.id != PitWorld.CorvinId).ToList();
            foreach (Reaction r in System.Enum.GetValues(typeof(Reaction))) Assert.IsTrue(ps.Any(p => p.reaction == (int)r), "nobody " + r);
            var cruel = ps.Where(p => p.temper == 2).ToList();
            Assert.Greater(cruel.Count(p => p.reaction == (int)Reaction.Attacks), cruel.Count / 2, "most of the cruel attack");
            Assert.IsTrue(cruel.Any(p => p.reaction != (int)Reaction.Attacks), "some cruel ones only watch");
            Assert.IsTrue(ps.Any(p => p.sadist), "nobody cruel for fun");
            Assert.IsFalse(ps.Any(p => p.sadist && p.temper == 0), "a friendly sadist");
        }

        [Test]
        public void HandsAndPockets_TakeOneThingEach_PocketsFirst_WeaponsToTheMainHand()
        {
            var d = PitWorld.NewPit(41);
            var bread = new DishData { id = "pit_bread", portions = 3f, poison = 0.05f };
            var jug = new DishData { id = PitWorld.Water, portions = 4f };
            var shiv = new DishData { id = "pit_shiv", portions = 1f };
            Assert.AreEqual(HandPlace.Pocket1, PitItems.Take(d, bread), "food goes to a pocket first");
            Assert.AreEqual(2f, bread.portions, 0.001f, "one portion taken");
            Assert.AreEqual(1f, d.heroPocket1.portions, 0.001f);
            Assert.AreEqual(0.05f, d.heroPocket1.poison, 0.001f, "the poison comes with it");
            Assert.AreEqual(HandPlace.Main, PitItems.Take(d, shiv), "a weapon to the free main hand");
            Assert.AreEqual("pit_shiv", d.heroMain.id);
            Assert.IsNull(PitItems.Take(d, new DishData { id = "pit_bone_club", portions = 1f }), "one weapon at a time");
            Assert.AreEqual(HandPlace.Pocket1, PitItems.Take(d, bread), "the same bread stacks onto the first (2026-11-07)");
            Assert.AreEqual(2f, d.heroPocket1.portions, 0.001f);
            Assert.AreEqual(HandPlace.Pocket2, PitItems.Take(d, new DishData { id = "pit_stew", portions = 1f }), "another thing to the next pocket");
            Assert.AreEqual(HandPlace.Off, PitItems.Take(d, new DishData { id = "pit_cheese", portions = 1f }), "pockets full: the off hand");
            Assert.IsNull(PitItems.Take(d, jug), "hands and pockets full");
            Assert.AreEqual(4f, jug.portions, 0.001f, "nothing taken when full");
            var dropped = PitItems.Drop(d, HandPlace.Pocket2);
            Assert.AreEqual("pit_stew", dropped.id);
            Assert.IsTrue(PitItems.IsEmpty(d.heroPocket2));
            Assert.AreEqual(HandPlace.Pocket2, PitItems.Take(d, jug));
            Assert.AreEqual(4f, d.heroPocket2.portions, 0.001f, "the whole jug");
            for (int i = 0; i < 4; i++) Assert.AreEqual(PitUse.Drink, PitItems.UseOne(d, HandPlace.Pocket2, out _, out _));
            Assert.IsTrue(PitItems.IsEmpty(d.heroPocket2), "an empty jug leaves the pocket");
            Assert.AreEqual(PitUse.Weapon, PitItems.UseOne(d, true, out _, out _));
            Assert.AreEqual("pit_shiv", d.heroMain.id, "a weapon isn't used up");
            // moving: a swap, but a weapon never leaves the main hand
            Assert.IsTrue(PitItems.Move(d, HandPlace.Off, HandPlace.Pocket2), "into an empty pocket");
            Assert.IsTrue(PitItems.IsEmpty(d.heroOff)); Assert.AreEqual("pit_cheese", d.heroPocket2.id);
            Assert.IsFalse(PitItems.Move(d, HandPlace.Main, HandPlace.Pocket1), "a weapon into a pocket");
            Assert.IsFalse(PitItems.Move(d, HandPlace.Pocket1, HandPlace.Main), "it would push the weapon out of the main hand");
            Assert.IsTrue(PitItems.Move(d, HandPlace.Pocket1, HandPlace.Off));
            Assert.AreEqual("pit_bread", d.heroOff.id); Assert.IsTrue(PitItems.IsEmpty(d.heroPocket1));
        }

        [Test]
        public void FloorMates_RaceForThePlatform_UntilFull()
        {
            var w = NewWorld(43);
            w.LoadPlatform();
            var p = new PrisonerData { id = "racer", look = "pr_worn_1", floor = 5, temper = 0, satiety = 0f };
            float before = w.FoodOnPlatform();
            int takes = 0;
            while (w.PrisonerTakesOne(p) != null) takes++;
            Assert.Greater(takes, 0);
            Assert.Less(w.FoodOnPlatform(), before);
            Assert.GreaterOrEqual(p.satiety, 0.5f, "they stop once fed");
            Assert.LessOrEqual(takes, 3);
        }

        [Test]
        public void ThePitWeapons_AreRealWeapons()
        {
            var db = UnityEditor.AssetDatabase.LoadAssetAtPath<Ashvale.Items.GameDatabase>("Assets/_Game/Data/GameDatabase.asset");
            foreach (var id in PitWorld.Weapons)
            {
                var def = db.FindItem(id);
                Assert.IsNotNull(def, id + " is not in the game database (run Ashvale/Build Chapter VI Pit)");
                Assert.AreEqual(Ashvale.Items.EquipSlot.Weapon, def.slot);
                Assert.Greater(def.damage, 0f);
                Assert.AreEqual(PitUse.Weapon, PitItems.UseOf(id));
            }
        }

        [Test]
        public void EveryPrisonerLook_HasAModel_AndThePrisonerEnemiesExist()
        {
            foreach (var kind in PitWorld.Looks)
                foreach (var look in kind)
                    Assert.IsNotNull(PitLooks.Visual(look, out _), look + " has no model to wear");
            Assert.IsNotNull(PitLooks.Visual(PitWorld.CorvinId, out _));
            foreach (var id in new[] { "pit_prisoner", "pit_killer" })
            {
                var d = UnityEditor.AssetDatabase.LoadAssetAtPath<Ashvale.AI.EnemyDefinition>("Assets/_Game/Data/Enemies/Pit/" + id + ".asset");
                Assert.IsNotNull(d, id + " missing (run Ashvale/Build Chapter VI Pit)");
                Assert.AreEqual(0f, d.packAlertRadius, id + ": one prisoner's fight must not wake the floor");
                Assert.IsNull(d.lootTable, id + ": no packs, no pockets");
            }
        }

        [Test]
        public void ThePitSpells_Exist_AndEveryScrollTeachesOne()
        {
            var db = UnityEditor.AssetDatabase.LoadAssetAtPath<Ashvale.Items.GameDatabase>("Assets/_Game/Data/GameDatabase.asset");
            var kinds = new System.Collections.Generic.Dictionary<string, Ashvale.Skills.SkillKind>
            {
                { "skill_pit_ember", Ashvale.Skills.SkillKind.Ember }, { "skill_pit_purge", Ashvale.Skills.SkillKind.Purge },
                { "skill_pit_stillness", Ashvale.Skills.SkillKind.Stillness }, { "skill_pit_ratsense", Ashvale.Skills.SkillKind.RatSense },
                { "skill_pit_shadowstep", Ashvale.Skills.SkillKind.Shadowstep },
            };
            foreach (var kv in kinds)
            {
                var s = db.FindSkill(kv.Key);
                Assert.IsNotNull(s, kv.Key + " missing (run Ashvale/Build Chapter VI Pit)");
                Assert.AreEqual(kv.Value, s.kind, kv.Key);
            }
            Assert.Greater(db.FindSkill("skill_pit_ember").manaPerSecond, 0f, "Ember burns mana while lit");
            foreach (var scroll in PitWorld.Scrolls)
            {
                Assert.AreEqual(PitUse.Read, PitItems.UseOf(scroll));
                Assert.IsNotNull(db.FindSkill(PitHero.SpellOfScroll(scroll)), scroll + " teaches nothing");
            }
        }

        [Test]
        public void ThePrisonersRags_DontComeOff()
        {
            var db = UnityEditor.AssetDatabase.LoadAssetAtPath<Ashvale.Items.GameDatabase>("Assets/_Game/Data/GameDatabase.asset");
            var rags = db.FindItem(PitItems.Rags);
            Assert.IsNotNull(rags);
            Assert.IsTrue(rags.cannotRemove);
            Assert.AreEqual(Ashvale.Items.EquipSlot.Chest, rags.slot);
            var gear = new Ashvale.Items.Equipment();
            gear.Equip(new Ashvale.Items.ItemInstance(rags, 1), out _, out _);
            var shirt = UnityEngine.ScriptableObject.CreateInstance<Ashvale.Items.ItemDefinition>();
            shirt.slot = Ashvale.Items.EquipSlot.Chest;
            Assert.AreSame(rags, gear.StuckFor(shirt).Definition, "a chest piece would push the rags off");
            UnityEngine.Object.DestroyImmediate(shirt);
        }

        [Test]
        public void ThePitsSpellsAndThePrisonersSet_HaveIcons()   // no white squares in the bar, the spellbook or the gear slots
        {
            var db = UnityEditor.AssetDatabase.LoadAssetAtPath<Ashvale.Items.GameDatabase>("Assets/_Game/Data/GameDatabase.asset");
            foreach (var id in new[] { "skill_pit_ember", "skill_pit_purge", "skill_pit_stillness", "skill_pit_ratsense", "skill_pit_shadowstep" })
            {
                var s = db.FindSkill(id);
                Assert.IsNotNull(s, id);
                Assert.IsNotNull(s.Icon, id + " has no icon");
            }
            foreach (var id in PitItems.PrisonerSet) Assert.IsNotNull(db.FindItem(id).Icon, id + " has no icon");
            // and every thing the hands and pockets can hold, each its own (2026-11-06)
            var things = new List<string> { PitWorld.Water, PitWorld.Antidote, PitWorld.HealPotion, PitItems.Corpse, PitItems.BlindFish, PitItems.Rope };
            foreach (var k in PitWorld.Dishes) if (!things.Contains(k.id)) things.Add(k.id);
            things.AddRange(PitWorld.Scrolls); things.AddRange(PitWorld.Weapons); things.Add(PitWorld.PotLid);
            var seen = new HashSet<Sprite>();
            foreach (var id in things)
            {
                var icon = UnityEngine.Resources.Load<Sprite>("Icons/" + id);
                Assert.IsNotNull(icon, id + " has no icon");
                Assert.IsTrue(seen.Add(icon), id + " shares its icon");
            }
        }

        [Test]
        public void PitThings_TellTheFoodAndThePoison()   // the hover text (the user, 2026-11-06: what it is, how much food, the poison)
        {
            var spoiled = PitThings.Tell(new DishData { id = "pit_stew", portions = 3f, poison = 0.12f }, 3);
            StringAssert.Contains("3 portions", spoiled);
            StringAssert.Contains("+50 % food", spoiled);
            StringAssert.Contains("+12 % poison", spoiled);
            StringAssert.Contains("Clean.", PitThings.Tell(new DishData { id = "pit_bread", portions = 1f }, 1));
            StringAssert.Contains("+35 % water", PitThings.Tell(new DishData { id = PitWorld.Water, portions = 4f }, 4));
            StringAssert.Contains("of your poison away", PitThings.Tell(new DishData { id = PitWorld.Antidote, portions = 1f }, 1));
            var shown = PitThings.Shown(new DishData { id = "pit_stew", portions = 2.5f, poison = 0f }, true);
            Assert.AreEqual(3, shown.Count, "two and a half portions show as 3");
            Assert.IsTrue(shown.Definition.plainTooltip, "no weight or price in the Pit");
        }

        [Test]
        public void ThePlatform_SometimesCarriesOneWeapon_AndTheFloorsAboveTakeItInHand()   // 2026-11-06, the user
        {
            var w = NewWorld(91);
            int days = 0, withWeapon = 0;
            for (int day = 0; day < 60; day++)
            {
                w.Data.day = day;
                w.LoadPlatform();
                int n = 0; foreach (var d in w.Data.platform) if (PitItems.IsWeapon(d.id)) n++;
                Assert.LessOrEqual(n, 1, "never more than one weapon a load");
                days++; if (n == 1) withWeapon++;
            }
            Assert.That(withWeapon, Is.InRange(3, 25), "a rare find: about one day in five");
            // a prisoner with a free main hand, alone with the weapon, takes it there
            var t = NewWorld(92);
            t.Data.platform.Clear();
            t.Data.platform.Add(new DishData { id = "pit_shiv", portions = 1f, sector = 0 });
            foreach (var p in t.Data.prisoners) { p.floor = 50; p.alive = false; }
            var taker = t.Data.prisoners[0]; taker.alive = true; taker.floor = 3; taker.mainHand = ""; taker.offHand = ""; taker.temper = 2; taker.satiety = 1f;
            for (int i = 0; i < 40 && string.IsNullOrEmpty(taker.mainHand); i++) { t.Data.day = i; t.EatAt(3); if (t.Data.platform.Count == 0) t.Data.platform.Add(new DishData { id = "pit_shiv", portions = 1f, sector = 0 }); }
            Assert.AreEqual("pit_shiv", taker.mainHand, "the weapon goes to his main hand");
            // on his own floor too: the cruel grab it (a low roll), the friendly mostly leave it (a roll over their chance)
            var live = NewWorld(93);
            live.Data.platform.Clear();
            live.Data.platform.Add(new DishData { id = "pit_bone_club", portions = 1f, sector = 2 });
            live.Data.platform.Add(new DishData { id = PitWorld.Antidote, portions = 1f, sector = 3 });
            var kind = live.Data.prisoners[1]; kind.alive = true; kind.temper = 0; kind.mainHand = ""; kind.offHand = "";
            Assert.IsNull(live.PrisonerGrabs(kind, 0.5f), "a friendly prisoner's roll over 25 %");
            var cruel = live.Data.prisoners[2]; cruel.alive = true; cruel.temper = 2; cruel.mainHand = ""; cruel.offHand = "";
            cruel.poison = 0.2f;   // (a cure only for the poisoned, 2026-11-07)
            Assert.AreEqual("pit_bone_club", live.PrisonerGrabs(cruel, 0.1f).id);
            Assert.AreEqual("pit_bone_club", cruel.mainHand);
            Assert.AreEqual(PitWorld.Antidote, live.PrisonerGrabs(cruel, 0.1f).id, "then the antidote, into the off hand");
            Assert.AreEqual(0, live.Data.platform.Count, "both gone from the slab");
            Assert.IsNull(live.PrisonerGrabs(cruel, 0f), "nothing left to grab");
        }

        [Test]
        public void AfterTheGas_TheyScatterAnywhere_TheTopCalms_TheHungryMaddens_AndAllGrowCrueller()   // 2026-11-07, the user
        {
            float topCruel = 0f, deepCruel = 0f; int topN = 0, deepN = 0, deepMad = 0, topMad = 0;
            float cruelEarly = 0f, cruelLate = 0f;
            foreach (int seed in new[] { 5, 77, 1234, 42 })
            {
                var w = NewWorld(seed);
                for (int d = 0; d < 3; d++) w.SimulateDay();   // the first gassing
                cruelEarly += w.Data.prisoners.Count(p => p.alive && p.id != PitWorld.CorvinId && p.temper == 2) / (float)w.AliveCount();
                for (int d = 0; d < 27; d++) w.SimulateDay();  // ten gassings in all
                cruelLate += w.Data.prisoners.Count(p => p.alive && p.id != PitWorld.CorvinId && p.temper == 2) / (float)w.AliveCount();
                var per = new int[w.Bottom + 1];
                foreach (var p in w.Data.prisoners)
                {
                    if (!p.alive || p.id == PitWorld.CorvinId) continue;
                    per[p.floor]++;
                    if (p.floor <= w.Tuning.ledgeEnd) { topN++; if (p.temper == 2) topCruel++; if (p.mad) topMad++; }
                    else if (p.floor > w.Tuning.rotEnd && p.floor < w.Bottom) { deepN++; if (p.temper == 2) deepCruel++; if (p.mad) deepMad++; }
                    if (p.mad && p.mainHand != "pit_chain") Assert.AreEqual(PrisonerSkill.Mad, w.SkillOf(p), p.id + " mad but no bolts");
                }
                Assert.Greater(topN, 0); Assert.Greater(deepN, 0);
            }
            Assert.Less(topCruel / topN, deepCruel / deepN, "the Ledge calms them, the Hungry hardens them");
            Assert.Greater(deepMad, topMad, "the mad are made in the Hungry");
            Assert.Greater(cruelLate, cruelEarly, "the Pit wears everyone down: crueller with every gassing");
            Assert.AreEqual(0f, PitWorld.AngerChance(0)); Assert.AreEqual(0.4f, PitWorld.AngerChance(100), 1e-5f);
        }

        [Test]
        public void TapsAndBeds_OnSomeFloors_FixedBySeed_NeverAtTheBottom()   // 2026-11-06, the user
        {
            var w = NewWorld(77);
            int taps = 0, beds = 0;
            for (int f = 1; f < w.Bottom; f++) { if (w.HasTap(f)) taps++; if (w.HasBed(f)) beds++; }
            Assert.That(taps, Is.InRange(10, 34), "about one floor in four has a tap");
            Assert.That(beds, Is.InRange(5, 25), "about one floor in six has a bed");
            Assert.IsFalse(w.HasTap(w.Bottom) || w.HasBed(w.Bottom) || w.HasTap(0) || w.HasBed(0));
            var again = NewWorld(77);
            for (int f = 1; f < w.Bottom; f++) { Assert.AreEqual(w.HasTap(f), again.HasTap(f)); Assert.AreEqual(w.TapSpot(f), again.TapSpot(f)); Assert.AreEqual(w.HasBed(f), again.HasBed(f)); }
            var d = PitWorld.NewPit(5);
            Assert.AreEqual(HandPlace.Pocket1, PitItems.Take(d, new DishData { id = PitItems.Rope, portions = 1f }), "the rope goes in a pocket");
            Assert.AreEqual(PitUse.Rope, PitItems.UseOf(PitItems.Rope));
            Assert.AreEqual(-1, d.ropeFloor, "no rope hangs in a new Pit"); Assert.AreEqual(0, d.hung.Count);
        }

        [Test]
        public void CorvinsRope_GoesToAFreeHandFirst_AndOnlyWhenThereIsRoom()
        {
            var d = PitWorld.NewPit(5);
            d.heroMain = new DishData(); d.heroOff = new DishData { id = "pit_bread", portions = 1f };
            Assert.AreEqual(HandPlace.Main, PitItems.Take(d, new DishData { id = PitItems.Rope, portions = 1f }, PitItems.HandsFirst), "a free hand first");
            d = PitWorld.NewPit(5);
            d.heroMain = new DishData { id = "pit_shiv", portions = 1f }; d.heroOff = new DishData();
            Assert.AreEqual(HandPlace.Off, PitItems.Take(d, new DishData { id = PitItems.Rope, portions = 1f }, PitItems.HandsFirst), "the other hand");
            Assert.AreEqual(HandPlace.Main, PitItems.Take(PitWorld.NewPit(5), new DishData { id = "pit_shiv", portions = 1f }), "a weapon still goes to the main hand");

            // every place full: room only if paying the two portions empties one
            d = PitWorld.NewPit(5);
            d.heroMain = new DishData { id = "pit_shiv", portions = 1f };
            d.heroOff = new DishData { id = PitWorld.Water, portions = 1f };
            d.heroPocket1 = new DishData { id = "pit_bread", portions = 3f };
            d.heroPocket2 = new DishData { id = PitWorld.Antidote, portions = 1f };
            Assert.IsFalse(PitStory.RoomForRope(d), "three portions in one pocket: it keeps one, no room");
            d.heroPocket1.portions = 2f;
            Assert.IsTrue(PitStory.RoomForRope(d), "two portions: the pocket empties");
            d.heroPocket1.portions = 1f; d.heroPocket2 = new DishData { id = "pit_cheese", portions = 1f };
            Assert.IsTrue(PitStory.RoomForRope(d), "a portion each from two pockets: both empty");
        }

        [Test]
        public void ThePrisonersSet_FillsEverySlotButTheHands_AndNoneComesOff()
        {
            var db = UnityEditor.AssetDatabase.LoadAssetAtPath<Ashvale.Items.GameDatabase>("Assets/_Game/Data/GameDatabase.asset");
            var gear = new Ashvale.Items.Equipment();
            foreach (var id in PitItems.PrisonerSet)
            {
                var d = db.FindItem(id);
                Assert.IsNotNull(d, id + " is not in the database");
                Assert.IsTrue(d.cannotRemove, id + " would come off");
                Assert.AreNotEqual(Ashvale.Items.EquipSlot.Weapon, d.slot); Assert.AreNotEqual(Ashvale.Items.EquipSlot.OffHand, d.slot);
                var target = gear.TargetSlot(d);
                Assert.IsNotNull(target, id);
                Assert.IsNull(gear[target.Value], id + " goes into a slot another piece already fills");
                gear.Equip(new Ashvale.Items.ItemInstance(d, 1), out _, out _);
            }
            foreach (var slot in new[] { Ashvale.Items.WornSlot.Helmet, Ashvale.Items.WornSlot.Face, Ashvale.Items.WornSlot.Chest, Ashvale.Items.WornSlot.Gloves,
                                         Ashvale.Items.WornSlot.Boots, Ashvale.Items.WornSlot.Amulet, Ashvale.Items.WornSlot.Ring1, Ashvale.Items.WornSlot.Ring2 })
                Assert.IsNotNull(gear[slot], slot + " is left empty");
            Assert.IsNull(gear[Ashvale.Items.WornSlot.Weapon]); Assert.IsNull(gear[Ashvale.Items.WornSlot.OffHand]);
        }

        [Test]
        public void TheStory_QuestsPeopleAndTalk_AreWired()
        {
            var db = UnityEditor.AssetDatabase.LoadAssetAtPath<Ashvale.Items.GameDatabase>("Assets/_Game/Data/GameDatabase.asset");
            var quests = new[] { (PitStory.QuestBottom, PitStory.BottomReached), (PitStory.QuestNyx, PitStory.NyxUp), (PitStory.QuestEscape, PitStory.Escaped) };
            foreach (var (id, flag) in quests)
            {
                var q = db.FindQuest(id);
                Assert.IsNotNull(q, id + " missing from the database (run Ashvale/Build Chapter VI Pit)");
                Assert.AreEqual(Ashvale.Quests.ObjectiveKind.Flag, q.objectives[0].kind, id);
                Assert.AreEqual(flag, q.objectives[0].key, id);
            }
            foreach (var npc in new[] { PitStory.CorvinNpc, PitStory.NyxNpc })
            {
                var d = UnityEditor.AssetDatabase.LoadAssetAtPath<Ashvale.Npc.NpcDefinition>("Assets/_Game/Data/Npcs/" + npc + ".asset");
                Assert.IsNotNull(d, npc);
                Assert.IsNotNull(d.dialogue, npc + " has nothing to say");
                Assert.IsNotNull(d.visualPrefab, npc + " has no look");
            }
            // every custom action in Nyx's talk is one PitStory registers
            var nyx = UnityEditor.AssetDatabase.LoadAssetAtPath<Ashvale.Dialogue.DialogueGraph>("Assets/_Game/Data/Dialogues/dlg_pit_nyx.asset");
            var known = new HashSet<string> { "nyx_window", "nyx_status", "nyx_teach" };   // (her care is a window now, 2026-11-07)
            var used = new HashSet<string>();
            foreach (var n in nyx.nodes)
                if (n.choices != null)
                    foreach (var c in n.choices)
                        if (c.effects != null)
                            foreach (var e in c.effects)
                                if (e.kind == Ashvale.Dialogue.EffectKind.Custom) { Assert.IsTrue(known.Contains(e.key), e.key); used.Add(e.key); }
            Assert.AreEqual(known.Count, used.Count, "an action Nyx never offers");
            var shadowstep = db.FindSkill(PitStory.Shadowstep);
            Assert.IsNotNull(shadowstep);
            Assert.AreEqual(Ashvale.Skills.SkillKind.Shadowstep, shadowstep.kind);
        }

        [Test]
        public void TheKit_HasEveryPieceTheGameAsksFor_AndThePeopleTheirModels()
        {
            // every piece named in the room, dressing and platform code, and every hand-held thing's model
            var used = new HashSet<string>();
            foreach (var file in new[] { "PitRoom.cs", "PitDressing.cs", "PitPlatform.cs", "PitKit.cs" })
                foreach (System.Text.RegularExpressions.Match m in System.Text.RegularExpressions.Regex.Matches(
                             File.ReadAllText(Path.Combine(Application.dataPath, "_Game", "Scripts", "Pit", file)), "\"(PK_\\w+)\""))
                    used.Add(m.Groups[1].Value);
            foreach (var id in new[] { "pit_bread", "pit_cheese", "pit_meat", "pit_fish", "pit_fruit", "pit_stew", "pit_porridge", "pit_water", "pit_antidote",
                                       "pit_heal_potion", "pit_scroll_ember", "pit_shiv", "pit_bone_club", "pit_chain", PitItems.Corpse })
                used.Add(PitKit.ItemPiece(id));
            Assert.Greater(used.Count, 40);
            foreach (var n in used) Assert.IsNotNull(Resources.Load<GameObject>("PitKit/" + n), n + " missing from Art/Resources/PitKit");
            foreach (var kind in PitWorld.Looks)
                foreach (var look in kind)
                    Assert.IsNotNull(Resources.Load<GameObject>("Visuals/V5_" + look), look + " has no model of its own");
            foreach (var v in new[] { "V5_nyx", "V5_corvin", "V5_pit_guard", "V5_pit_cook" }) Assert.IsNotNull(Resources.Load<GameObject>("Visuals/" + v), v);
            // the creatures: their enemies, kinds and models
            foreach (var (id, kind, model) in new[] { ("pit_centipede", Ashvale.AI.CreatureKind.Centipede, "Centipede"), ("pit_bat", Ashvale.AI.CreatureKind.Bat, "Bat") })
            {
                var d = UnityEditor.AssetDatabase.LoadAssetAtPath<Ashvale.AI.EnemyDefinition>("Assets/_Game/Data/Enemies/Pit/" + id + ".asset");
                Assert.IsNotNull(d, id);
                Assert.AreEqual(kind, d.creature, id);
                Assert.IsNotNull(Resources.Load<GameObject>("Creatures/" + model), model);
            }
            Assert.IsNotNull(Resources.Load<GameObject>("Creatures/BlindFish"));
            Assert.AreEqual(PitUse.Eat, PitItems.UseOf(PitItems.BlindFish), "a caught blind fish is food");
        }

        [Test]
        public void TheLight_FallsWithDepth_ToBlackAtTheBottom()
        {
            var w = NewWorld(5);
            Assert.AreEqual(1f, PitScenes.LightAt(w, 1), 0.001f);
            float prev = 2f;
            for (int f = 1; f < w.Bottom; f++)
            {
                float k = PitScenes.LightAt(w, f);
                Assert.Less(k, prev + 1e-6f, "floor " + f + " is brighter than the one above");
                Assert.Greater(k, 0f, "floor " + f + " must keep a trace of light");
                prev = k;
            }
            Assert.Less(PitScenes.LightAt(w, 20), 0.6f, "most of the light is gone by the Drip's middle");
            Assert.AreEqual(0f, PitScenes.LightAt(w, w.Bottom), "the Bottom is pitch black");
        }

        [Test]
        public void Poison_LowersMaxHealth_OneHpAtFull()
        {
            Assert.AreEqual(200f, PitWorld.EffectiveMaxHealth(200f, 0f), 0.001f);
            Assert.AreEqual(100f, PitWorld.EffectiveMaxHealth(200f, 0.5f), 0.001f);
            Assert.AreEqual(1f, PitWorld.EffectiveMaxHealth(200f, 1f), 0.001f);
            Assert.AreEqual(1f, PitWorld.EffectiveMaxHealth(200f, 0.999f), 0.001f);
        }

        [Test]
        public void SameSeed_SamePit_DayAfterDay()
        {
            var a = NewWorld(21); var b = NewWorld(21);
            for (int i = 0; i < 10; i++) { a.SimulateDay(); b.SimulateDay(); }
            Assert.AreEqual(JsonUtility.ToJson(a.Data), JsonUtility.ToJson(b.Data));
        }

        [Test]
        public void Pit_SurvivesASaveRoundTrip()
        {
            var w = NewWorld(31);
            for (int i = 0; i < 4; i++) w.SimulateDay();
            w.LoadPlatform();
            var save = new SaveData { scene = "Pit", pit = w.Data };
            var back = SaveSystem.FromJson(SaveSystem.ToJson(save));
            Assert.IsTrue(back.pit.started);
            Assert.AreEqual(JsonUtility.ToJson(w.Data), JsonUtility.ToJson(back.pit));
        }

        [Test]
        public void OldSaves_HaveNoPit()
        {
            string folder = Path.Combine(Application.dataPath, "_Game", "Tests", "EditMode", "SaveFixtures");
            foreach (var file in Directory.GetFiles(folder, "*.json"))
            {
                var data = SaveSystem.FromJson(File.ReadAllText(file));
                Assert.IsTrue(data.pit == null || !data.pit.started, Path.GetFileName(file) + " came back with a Pit");
            }
        }

        [Test]
        public void Prisoners_GetStrongerByZone_OnTopOfTheDepthCurve()
        {
            var w = NewWorld(3);
            // one floor in each zone: health and damage over the plain depth curve
            int[] floors = { 6, 20, 40, 70 };
            float[] hp = { 1.25f, 1.40f, 1.60f, 2.00f }, dmg = { 1.25f, 1.35f, 1.50f, 1.75f };
            for (int i = 0; i < floors.Length; i++)
            {
                Assert.AreEqual(hp[i], w.HealthFactor(floors[i]) / w.Toughness(floors[i]), 0.001f, "health, floor " + floors[i]);
                Assert.AreEqual(dmg[i], w.DamageFactor(floors[i]) / w.Toughness(floors[i]), 0.001f, "damage, floor " + floors[i]);
            }
            // steps at the zone edges, read from the Pit's own zone bounds
            Assert.AreEqual(1.25f, w.HealthFactor(w.Tuning.ledgeEnd) / w.Toughness(w.Tuning.ledgeEnd), 0.001f);
            Assert.AreEqual(1.40f, w.HealthFactor(w.Tuning.ledgeEnd + 1) / w.Toughness(w.Tuning.ledgeEnd + 1), 0.001f);
            Assert.AreEqual(1.25f, w.HealthFactor(1), 0.001f);
            Assert.AreEqual(1.25f, w.DamageFactor(1), 0.001f);
            Assert.AreEqual(3.6f, w.HealthFactor(80), 0.001f);
            Assert.AreEqual(3.15f, w.DamageFactor(80), 0.001f);
        }

        [Test]
        public void Music_OneTrackPerZone_DarkerTheDeeper()
        {
            var w = NewWorld(11);
            Assert.AreEqual(Ashvale.Audio.MusicKind.PitFloor0, Ashvale.Audio.AudioDirector.PitMusic(w, 0));
            Assert.AreEqual(Ashvale.Audio.MusicKind.PitLedge, Ashvale.Audio.AudioDirector.PitMusic(w, 1));
            Assert.AreEqual(Ashvale.Audio.MusicKind.PitLedge, Ashvale.Audio.AudioDirector.PitMusic(w, w.Tuning.ledgeEnd));
            Assert.AreEqual(Ashvale.Audio.MusicKind.PitDrip, Ashvale.Audio.AudioDirector.PitMusic(w, w.Tuning.ledgeEnd + 1));
            Assert.AreEqual(Ashvale.Audio.MusicKind.PitRot, Ashvale.Audio.AudioDirector.PitMusic(w, w.Tuning.dripEnd + 1));
            Assert.AreEqual(Ashvale.Audio.MusicKind.PitHungry, Ashvale.Audio.AudioDirector.PitMusic(w, w.Tuning.rotEnd + 1));
            Assert.AreEqual(Ashvale.Audio.MusicKind.PitHungry, Ashvale.Audio.AudioDirector.PitMusic(w, w.Bottom - 1));
            Assert.AreEqual(Ashvale.Audio.MusicKind.PitBelow, Ashvale.Audio.AudioDirector.PitMusic(w, w.Bottom));
            // each has its own recording
            foreach (var k in new[] { "PitFloor0", "PitLedge", "PitDrip", "PitRot", "PitHungry", "PitBelow" })
                Assert.IsNotEmpty(Resources.LoadAll<AudioClip>("Audio/Music/" + k), k);
        }

        [Test]
        public void GasFloors_FollowTheOrder_ThenGoRandom_NeverWhereHeIs()
        {
            var w = NewWorld(4242);
            var order = w.Tuning.heroOrder;
            var rng = new Ashvale.Dungeon.SeededRandom(7);
            for (int i = 0; i < order.Length; i++) Assert.AreEqual(order[i], w.HeroGasFloor(i, rng));
            var seen = new HashSet<int>();
            for (int i = 0; i < 200; i++)
            {
                w.Data.heroFloor = 1 + i % w.Tuning.floors;
                int f = w.HeroGasFloor(order.Length + i, rng);
                Assert.That(f, Is.InRange(1, w.Tuning.floors));
                Assert.AreNotEqual(w.Data.heroFloor, f, "the gas never leaves him where he was");
                seen.Add(f);
            }
            Assert.Greater(seen.Count, 20, "after the fixed order, the floors are random");
        }

        [Test]
        public void PrisonerLines_TwoToFour_SameEachTime_BitterDeep()
        {
            var w = NewWorld(99);
            Assert.IsNotEmpty(w.Data.prisoners);
            foreach (var p in w.Data.prisoners)
            {
                var a = PitLines.Of(w, p);
                Assert.That(a.Count, Is.InRange(2, 4), p.id);
                CollectionAssert.AreEqual(a, PitLines.Of(w, p), "the same prisoner says the same things");
                Assert.AreEqual(a.Count, a.Distinct().Count(), "no line twice");
            }
            var deep = w.Data.prisoners.First();
            int keep = deep.floor, temper = deep.temper;
            deep.floor = w.Bottom - 1;
            var bitter = PitLines.Of(w, deep);
            deep.floor = 1; deep.temper = 0;
            var top = PitLines.Of(w, deep);
            deep.floor = keep; deep.temper = temper;
            Assert.AreNotEqual(bitter[0], top[0], "why he's here reads differently near the top and deep down");
        }
    }
}
