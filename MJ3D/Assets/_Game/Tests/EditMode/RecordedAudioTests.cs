using Ashvale.Audio;
using NUnit.Framework;

namespace Ashvale.Tests
{
    /// <summary>
    /// Recordings take the place of synthesised sounds (<see cref="RecordedClips"/>); a sound without recordings still
    /// has its synth, and the footsteps read the surface from a material or terrain-layer name.
    /// </summary>
    public class RecordedAudioTests
    {
        [TearDown]
        public void TearDown() => SynthClips.ResetForTests();

        [Test]
        public void EverySound_HasARecordingOrASynth()
        {
            foreach (SfxKind k in System.Enum.GetValues(typeof(SfxKind)))
                Assert.IsTrue(RecordedClips.Count(k) > 0 || SynthClips.Sfx(k) != null, k + " would be silent");
        }

        /// <summary>Every track has its real-instrument render: the melodic ones from Tools/render_music.py, the dark
        /// ones (caves, temple, canyon, the ghost ship) from Tools/render_dark_music.py. The synth stays the fallback.</summary>
        [Test]
        public void EveryMusic_IsRendered_AndKeepsItsSynth()
        {
            foreach (MusicKind k in System.Enum.GetValues(typeof(MusicKind)))
            {
                if (k == MusicKind.None) continue;
                Assert.IsNotNull(RecordedClips.Music(k), k + " has no rendered track");
                Assert.IsNotNull(SynthClips.Music(k), k + " lost its synth fallback");
            }
        }

        [Test]
        public void EveryAmbience_HasARecordingOrASynth()
        {
            foreach (AmbienceKind k in System.Enum.GetValues(typeof(AmbienceKind)))
                if (k != AmbienceKind.None) Assert.IsTrue(RecordedClips.Ambience(k) != null || SynthClips.Ambience(k) != null, k + " would be silent");
        }

        [Test]
        public void Priority1AndFootsteps_HaveRecordings_WithVariants()
        {
            foreach (var k in new[] { SfxKind.HitPhysical, SfxKind.HitCrit, SfxKind.HurtHero, SfxKind.EnemyDie, SfxKind.Pickup, SfxKind.Creak, SfxKind.Thud,
                                      SfxKind.StepGrass, SfxKind.StepStone, SfxKind.StepWood, SfxKind.StepSand, SfxKind.StepDirt })
                Assert.GreaterOrEqual(RecordedClips.Count(k), 3, k.ToString());
        }

        [Test]
        public void ASoundWithoutRecordings_FallsBackToTheSynth()
        {
            Assert.AreEqual(0, RecordedClips.Count(SfxKind.Whisper));
            Assert.IsNull(RecordedClips.Sfx(SfxKind.Whisper));
            Assert.IsNull(RecordedClips.Music(MusicKind.None));
            Assert.IsNotNull(SynthClips.Sfx(SfxKind.Whisper));
        }

        [Test]
        public void Variants_NeverRepeatTwiceRunning()
        {
            var prev = RecordedClips.Sfx(SfxKind.StepDirt);
            for (int i = 0; i < 40; i++)
            {
                var c = RecordedClips.Sfx(SfxKind.StepDirt);
                Assert.AreNotSame(prev, c);
                prev = c;
            }
        }

        [TestCase("Grey Planks", SfxKind.StepWood)]
        [TestCase("HS_Planks", SfxKind.StepWood)]
        [TestCase("Quay Flagstone", SfxKind.StepStone)]
        [TestCase("VM Stone", SfxKind.StepStone)]
        [TestCase("Sandstone", SfxKind.StepStone)]
        [TestCase("Sand Dunes", SfxKind.StepSand)]
        [TestCase("HS_Grass", SfxKind.StepGrass)]
        [TestCase("HS_Dirt", SfxKind.StepDirt)]
        [TestCase("Pier Walk", SfxKind.StepWood)]
        [TestCase("Temple Floor", SfxKind.StepStone)]   // the Temple of the Sun's generated floors
        [TestCase("Hold Planks", SfxKind.StepWood)]
        [TestCase("Cave_Ground", SfxKind.StepDirt)]
        public void Surface_FromName(string name, SfxKind expected) => Assert.AreEqual(expected, Footsteps.ByName(name));

        [Test]
        public void BuiltFloor_MaterialFirst_ThenItsName()
        {
            Assert.AreEqual(SfxKind.StepStone, Footsteps.Surface("VM Stone", "Bridge Deck"));      // a stone bridge is stone
            Assert.AreEqual(SfxKind.StepWood, Footsteps.Surface(null, "Pier Walk"));               // an invisible pier walk is wood
            Assert.AreEqual(SfxKind.StepStone, Footsteps.Surface(null, "Lighthouse Apron Walk"));  // an invisible box that says nothing: stone
            Assert.AreEqual(SfxKind.StepDirt, Footsteps.Surface("Dirt", "Road"));
            Assert.AreEqual(SfxKind.StepWood, Footsteps.Surface("Weathered Paint", "Ship Deck"));  // a material that says nothing: the name
            Assert.AreEqual(SfxKind.StepWood, Footsteps.Surface(null, "Floor"));                   // an invisible house floor
        }
    }
}
