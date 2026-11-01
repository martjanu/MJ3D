using Ashvale.Dialogue;
using Ashvale.Save;
using Ashvale.World;
using NUnit.Framework;
using UnityEditor;

namespace Ashvale.Tests
{
    /// <summary>
    /// The hero's epithet (<see cref="HeroEpithet"/>, 2026-10-31): one word signed at the Vellmark guild, "the" added,
    /// filtered; saved; old saves past the guild read "the Fourth"; the tokens fill in dialogue and cutscene lines.
    /// </summary>
    public class HeroEpithetTests
    {
        [Test]
        public void TheLedger_WritesOneCapitalisedWord_WithoutTheThe()
        {
            Assert.IsNull(HeroEpithet.Check("wolf", out var w)); Assert.AreEqual("Wolf", w);
            Assert.IsNull(HeroEpithet.Check("  the RAVEN ", out w)); Assert.AreEqual("Raven", w, "a typed \"the\" is dropped, the rest small");
            Assert.IsNull(HeroEpithet.Check("Peacock", out _), "a real word that holds a rude one is fine");
            Assert.IsNull(HeroEpithet.Check("Assassin", out _));
            Assert.IsNull(HeroEpithet.Check("Fourth", out _));
        }

        [Test]
        public void TheLedger_RefusesWhatTheClerkWontWrite()
        {
            Assert.IsNotNull(HeroEpithet.Check("", out _), "empty");
            Assert.IsNotNull(HeroEpithet.Check("Grey Wolf", out _), "two words");
            Assert.IsNotNull(HeroEpithet.Check("Wolf2", out _), "a digit");
            Assert.IsNotNull(HeroEpithet.Check("Šešėlis", out _), "letters outside A–Z (the font)");
            Assert.IsNotNull(HeroEpithet.Check("Ox", out _), "too short");
            Assert.IsNotNull(HeroEpithet.Check(new string('a', HeroEpithet.MaxLength + 1), out _), "too long");
            Assert.IsNotNull(HeroEpithet.Check("the", out _), "just \"the\"");
            Assert.IsNotNull(HeroEpithet.Check("Traveller", out _), "one of the Three");
            Assert.IsNotNull(HeroEpithet.Check("sword", out _));
            Assert.IsNotNull(HeroEpithet.Check("Shitlord", out _), "a blocked root anywhere");
            Assert.IsNotNull(HeroEpithet.Check("Whore", out _), "a blocked word");
        }

        [Test]
        public void TheTokens_FillLowerAndUpper()
        {
            Assert.AreEqual("Not the Wolf. The Wolf himself.", HeroEpithet.Fill("Not {epithet}. {Epithet} himself.", "Wolf"));
            Assert.AreEqual("No token here.", HeroEpithet.Fill("No token here.", "Wolf"));
            Assert.AreEqual("{name} stays for the name filler.", HeroEpithet.Fill("{name} stays for the name filler.", "Wolf"));
        }

        [Test]
        public void OldSaves_PastTheGuild_ReadTheFourth()
        {
            Assert.AreEqual("Wolf", HeroEpithet.FromSave("Wolf", true));
            Assert.AreEqual("Wolf", HeroEpithet.FromSave("wolf", false));
            Assert.AreEqual("Fourth", HeroEpithet.FromSave(null, true), "an old save already registered in Vellmark, or later");
            Assert.AreEqual("", HeroEpithet.FromSave(null, false), "before the guild: chosen there");
        }

        [Test]
        public void TheWord_SurvivesASave_AndAnOldSaveLoadsWithoutIt()
        {
            var back = SaveSystem.FromJson(SaveSystem.ToJson(new SaveData { heroName = "Kael", heroEpithet = "Wolf" }));
            Assert.AreEqual("Wolf", back.heroEpithet);
            var old = SaveSystem.FromJson("{\"version\":1,\"heroName\":\"Kael\",\"scene\":\"Vellmark\"}");
            Assert.IsNotNull(old);
            Assert.IsTrue(string.IsNullOrEmpty(old.heroEpithet));
        }

        [Test]
        public void TheRewrittenLines_NameHimByIt()
        {
            foreach (var id in new[] { "dlg_c9_vaelor", "dlg_c10_bram", "dlg_c10_kip", "dlg_c5_guild_clerk" })
            {
                var g = AssetDatabase.LoadAssetAtPath<DialogueGraph>("Assets/_Game/Data/Dialogues/" + id + ".asset");
                Assert.IsNotNull(g, id);
                bool found = false;
                foreach (var n in g.nodes)
                {
                    Assert.IsFalse(n.line != null && n.line.Contains("fourth villain") && !n.line.Contains("{Epithet}"), id + "/" + n.id + " still says \"fourth villain\" alone");
                    if (n.line != null && (n.line.Contains("{epithet}") || n.line.Contains("{Epithet}"))) found = true;
                }
                Assert.IsTrue(found, id + " has an epithet token");
            }
        }
    }
}
