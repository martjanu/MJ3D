using System.Collections.Generic;
using Ashvale.Canopy;
using NUnit.Framework;
using UnityEngine;

namespace Ashvale.Tests
{
    /// <summary>Chapter X's rules: the ids, the spars, the dens, the fall's numbers, the camp's layout.</summary>
    public class CanopyTests
    {
        [Test]
        public void Ids_AreChapterTenOnes_AndDistinct()
        {
            var quests = new[] { CanopyStory.QuestCamp, CanopyStory.QuestIntroduce, CanopyStory.QuestMeat, CanopyStory.QuestNote, CanopyStory.QuestGarrick,
                                 CanopyStory.QuestBoats, CanopyStory.QuestCharm, CanopyStory.QuestNews, CanopyStory.QuestEmber, CanopyStory.QuestCouncil, CanopyStory.QuestEvening };
            Assert.AreEqual(quests.Length, new HashSet<string>(quests).Count);
            foreach (var q in quests) StringAssert.StartsWith("q_ch10_", q);
            Assert.AreEqual(8, CanopyStory.Rebels.Length, "the eight rebels the user approved");
            foreach (var r in CanopyStory.Rebels) StringAssert.StartsWith("npc_c10_", r);
            Assert.AreEqual("skill_pit_ember", CanopyStory.EmberSkill, "Vaelor's book teaches the Pit's own Ember: one spell, not two");
            foreach (var q in quests) Assert.IsTrue(Quests.QuestFlow.SelfHandIn.Contains(q), q + " is handed in when done");
        }

        [Test]
        public void Spar_HalfHealth_FifteenSeconds_AndTheirConditions()
        {
            Assert.AreEqual(0.5f, Spar.Half, 1e-4f, "the user: a spar ends when someone has lost 50 %");
            Assert.AreEqual(15f, Spar.PrepareSeconds, 1e-4f, "\"Prepare yourself\", then 15 s");
            Assert.IsNull(Spar.Refusal(CanopyStory.Ezra, 10f, 3, 2, 1, false), "Ezra by day");
            Assert.IsNotNull(Spar.Refusal(CanopyStory.Ezra, 12.5f, 3, 2, 1, false), "not while he eats");
            Assert.IsNotNull(Spar.Refusal(CanopyStory.Ezra, 10f, 3, 3, 1, false), "once a day");
            Assert.IsNotNull(Spar.Refusal(CanopyStory.Nyx, 22f, 3, 0, 1, false), "Nyx not in the first phase");
            Assert.IsNull(Spar.Refusal(CanopyStory.Nyx, 22f, 3, 0, 2, false), "Nyx after dark from phase 2");
            Assert.IsNotNull(Spar.Refusal(CanopyStory.Nyx, 14f, 3, 0, 2, false), "not in daylight");
            Assert.IsNotNull(Spar.Refusal(CanopyStory.Vaelor, 14f, 3, 0, 3, false), "Vaelor once the flame is tried");
            Assert.IsNull(Spar.Refusal(CanopyStory.Vaelor, 14f, 3, 0, 3, true));
        }

        [Test]
        public void Dens_KillsCountOnlyToday()
        {
            Assert.AreEqual(3, CanopyCreatures.Remaining(3, 5, 5, 0));
            Assert.AreEqual(1, CanopyCreatures.Remaining(3, 5, 5, 2), "two killed today: one left");
            Assert.AreEqual(0, CanopyCreatures.Remaining(3, 5, 5, 7));
            Assert.AreEqual(3, CanopyCreatures.Remaining(3, 6, 5, 3), "a new day fills it again");
        }

        [Test]
        public void Weather_SameSkyForASeedAndBlock_NeverFog()
        {
            CanopyWeather.Of(7, 12, out float r1, out float w1);
            CanopyWeather.Of(7, 12, out float r2, out float w2);
            Assert.AreEqual(r1, r2); Assert.AreEqual(w1, w2);
            int rainy = 0, heavy = 0;
            for (int b = 0; b < 400; b++)
            {
                CanopyWeather.Of(3, b, out float r, out float w);
                Assert.That(w, Is.InRange(0f, 1f));
                if (r > 0f) rainy++;
                if (r >= 0.75f) heavy++;
            }
            Assert.That(rainy, Is.InRange(120, 260), "it rains about half the time");
            Assert.Greater(heavy, 40, "and sometimes very, very hard (the user)");
        }

        [Test]
        public void Fall_Windows_AndTheFireNightHour()
        {
            Assert.That(TreeFall.Window, Is.InRange(0.8f, 1.6f), "a short window (proposed 1.2 s)");
            Assert.Less(TreeFall.LateWindow, TreeFall.Window, "the low canopy is faster");
            Assert.Less(TreeFall.SlowTime, 1f, "time slows while a window is open");
            Assert.Less(TreeFall.Origin.y, CanopyMap.DeckY + 1f);
            Assert.AreEqual(23f, FireNight.StartHour, 1e-4f, "the night after the war council");
        }

        [Test]
        public void Map_CampOneKilometreUp_BandsBelowIt_ShadeFallsWithDepth()
        {
            Assert.AreEqual(1000f, CanopyMap.DeckY, 1e-4f, "the user: about 1 km up");
            Assert.Greater(CanopyMap.CrownY, CanopyMap.DeckY);
            Assert.Less(CanopyMap.MidY, CanopyMap.DeckY);
            Assert.Less(CanopyMap.DeepY, CanopyMap.MidY);
            Assert.AreEqual(0f, CanopyMap.Shade(CanopyMap.DeckY), 1e-4f, "bright on the decks");
            Assert.Greater(CanopyMap.Shade(CanopyMap.DeepY), CanopyMap.Shade(CanopyMap.MidY), "darker the deeper");
            for (int i = 0; i < CanopyMap.Camp.Length; i++)
                for (int j = i + 1; j < CanopyMap.Camp.Length; j++)
                {
                    var a = CanopyMap.Camp[i]; var b = CanopyMap.Camp[j];
                    Assert.Greater(Vector2.Distance(a.at, b.at), a.deck + b.deck + 4f, a.id + " and " + b.id + " leave room for a bridge");
                }
        }
    }
}
