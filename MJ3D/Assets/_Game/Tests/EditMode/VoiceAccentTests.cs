using Ashvale.Audio;
using NUnit.Framework;

namespace Ashvale.Tests
{
    /// <summary>Speakers keep the accent of their home chapter, by NPC id (dialogue window) and by display name (cutscenes).</summary>
    public class VoiceAccentTests
    {
        [TestCase("npc_keeper")]
        [TestCase("Tobias Wren")]
        [TestCase("Captain Maren Holt")]
        [TestCase("npc_crew_captain")]
        [TestCase("Edda Strand")]
        public void SaltreachFolk_SpeakSaltreach(string who) => Assert.AreEqual(VoiceAccent.Saltreach, VoiceAccent.ForSpeaker(who));

        [TestCase("Old Fennick")]
        [TestCase("Aldric")]
        public void AshvaleFolk_SpeakAshvale(string who) => Assert.AreEqual(VoiceAccent.Ashvale, VoiceAccent.ForSpeaker(who));

        [Test]
        public void EveryVoiceClip_IsAsLoudAsTheNext()
        {
            for (int a = 1; a <= VoiceAccent.Count; a++)
                for (int v = 0; v < 5; v++)
                {
                    var clip = SynthClips.Voice(a, v);
                    var d = new float[clip.samples]; clip.GetData(d, 0);
                    float peak = 0f; foreach (var x in d) peak = System.Math.Max(peak, System.Math.Abs(x));
                    Assert.AreEqual(0.9f, peak, 0.01f, "accent " + a + " vowel " + v);
                }
        }

        [TearDown]
        public void TearDown() => SynthClips.ResetForTests();
    }
}
