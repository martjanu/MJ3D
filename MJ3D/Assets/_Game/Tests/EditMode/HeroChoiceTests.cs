using System.Collections.Generic;
using Ashvale.Audio;
using Ashvale.Player;
using Ashvale.Save;
using Ashvale.World;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Ashvale.Tests
{
    /// <summary>
    /// Choose your hero from 10 (backlog 1, 2026-11-25): five men and five women on the same body, the pronoun tokens,
    /// an old save loading as the hero of old, a voice each.
    /// </summary>
    public class HeroChoiceTests
    {
        [Test]
        public void TenHeroes_FiveMenThenFiveWomen()
        {
            Assert.AreEqual(10, HeroLooks.Count);
            for (int i = 0; i < 5; i++) Assert.IsFalse(HeroLooks.IsFemale(i), "look " + i);
            for (int i = 5; i < 10; i++) Assert.IsTrue(HeroLooks.IsFemale(i), "look " + i);
            Assert.AreEqual(0, HeroLooks.Clamp(-1)); Assert.AreEqual(0, HeroLooks.Clamp(10), "an unknown look reads as the hero of old");
            Assert.AreEqual("V5_hero", HeroLooks.PrefabName(0));
            Assert.AreEqual("V5_hero_10", HeroLooks.PrefabName(9));
        }

        [Test]
        public void Pronouns_FillForAManOrAWoman()
        {
            const string line = "{He} lost {his} sword; we found {him} by {himself}. The choice is {hers}, {lad}.";
            Assert.AreEqual("He lost his sword; we found him by himself. The choice is his, lad.", HeroPronouns.Fill(line, false));
            Assert.AreEqual("She lost her sword; we found her by herself. The choice is hers, lass.", HeroPronouns.Fill(line, true));
            Assert.AreEqual("she's here", HeroPronouns.Fill("{he}'s here", true));
            Assert.AreEqual("You're HER.", HeroPronouns.Fill("You're {HIM}.", true), "all capitals shout");
            Assert.AreEqual("Wanted woman! Farm girl.", HeroPronouns.Fill("Wanted {man}! Farm {boy}.", true));
        }

        [Test]
        public void Pronouns_LeaveOtherTokensAlone()
        {
            const string line = "{name} and {love} met {epithet}; {Epithet} {unknown} {";
            Assert.AreEqual(line, HeroPronouns.Fill(line, true));
            Assert.AreEqual("", HeroPronouns.Fill("", true));
            Assert.IsNull(HeroPronouns.Fill(null, true));
        }

        [Test]
        public void OldSave_WithoutAChoice_LoadsAsTheHeroOfOld()
        {
            var d = JsonUtility.FromJson<SaveData>("{\"version\":1,\"heroName\":\"Old\",\"heroEpithet\":\"Wolf\"}");
            Assert.AreEqual(0, d.heroLook);
            Assert.IsFalse(HeroLooks.IsFemale(d.heroLook));
            var round = JsonUtility.FromJson<SaveData>(JsonUtility.ToJson(new SaveData { heroLook = 7 }));
            Assert.AreEqual(7, round.heroLook, "the choice is saved");
        }

        [Test]
        public void LookKeys_MatchAcrossLooks()
        {
            Assert.AreEqual("Rogue_Body", HeroLooks.Key("V_hero_Rogue_Body"));
            Assert.AreEqual("Rogue_Body", HeroLooks.Key("V_hero_03_Rogue_Body"));
            Assert.AreEqual("Knife", HeroLooks.Key("V_hero_10_Knife"));
            Assert.AreEqual("braid", HeroLooks.Key("A_hero_06_braid"));
        }

        [Test]
        public void EveryLook_HasItsPrefab_OnTheHerosOwnBody()
        {
            var baseKeys = Keys(Load(0), out _);
            Assert.IsTrue(baseKeys.Contains("Rogue_Body"), "V5_hero has its body");
            for (int look = 1; look < HeroLooks.Count; look++)
            {
                var p = Load(look);
                Assert.IsNotNull(p, HeroLooks.PrefabName(look) + " exists");
                var keys = Keys(p, out var pieces);
                foreach (var k in keys) Assert.IsTrue(baseKeys.Contains(k), HeroLooks.PrefabName(look) + ": the hero's body has no " + k);
                Assert.Greater(pieces, 0, HeroLooks.PrefabName(look) + " has its hair pieces");
                Assert.IsNotNull(HeroLooks.Portrait(look), "portrait " + (look + 1));
            }
            Assert.IsNotNull(HeroLooks.Portrait(0), "portrait 1");
        }

        static GameObject Load(int look) => AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Game/Prefabs/Resources/Visuals/" + HeroLooks.PrefabName(look) + ".prefab");

        static HashSet<string> Keys(GameObject p, out int pieces)
        {
            var s = new HashSet<string>(); pieces = 0;
            if (p == null) return s;
            foreach (var r in p.GetComponentsInChildren<Renderer>(true))
            {
                if (r.name.StartsWith("A_hero_")) { pieces++; continue; }
                s.Add(HeroLooks.Key(r.name));
            }
            return s;
        }

        [Test]
        public void EachHero_HasAVoiceOfTheirOwn_TheFirstAsBefore()
        {
            var a = VoiceAccent.Of(VoiceAccent.Ashvale); var h0 = VoiceAccent.Of(VoiceAccent.HeroBase);
            Assert.AreEqual(a.f0, h0.f0); Assert.AreEqual(a.formantScale, h0.formantScale); Assert.AreEqual(a.fall, h0.fall);
            var seen = new HashSet<string>();
            for (int i = 0; i < HeroLooks.Count; i++)
            {
                var s = VoiceAccent.Of(VoiceAccent.HeroBase + i);
                Assert.IsTrue(seen.Add(s.f0 + "/" + s.formantScale), "hero " + (i + 1) + " sounds like another");
                if (HeroLooks.IsFemale(i)) Assert.Greater(s.f0, 180f, "a woman's voice is higher");
                else Assert.Less(s.f0, 160f);
            }
        }
    }
}
