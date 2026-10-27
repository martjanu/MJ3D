using Ashvale.Audio;
using NUnit.Framework;
using UnityEngine;

namespace Ashvale.Tests
{
    /// <summary>
    /// The synth's samples can be computed on a worker thread (<see cref="SynthClips.Bake"/>): the clips made from them
    /// must be exactly the clips made on the main thread, and the baked samples are used up when the clip is made.
    /// </summary>
    public class SynthBakeTests
    {
        [TearDown]
        public void TearDown() => SynthClips.ResetForTests();

        static float[] Samples(AudioClip c)
        {
            var d = new float[c.samples];
            c.GetData(d, 0);
            return d;
        }

        [Test]
        public void BakedOnAWorkerThread_SameSamplesAsMadeDirectly_AndConsumed()
        {
            SynthClips.ResetForTests();
            var direct = Samples(SynthClips.Sfx(SfxKind.Wail));
            var directAmb = Samples(SynthClips.Ambience(AmbienceKind.Night));

            SynthClips.ResetForTests();
            System.Threading.Tasks.Task.Run(() => SynthClips.Bake(false)).Wait();
            int waiting = SynthClips.BakedWaiting;
            Assert.Greater(waiting, 0, "the worker baked samples");

            var baked = Samples(SynthClips.Sfx(SfxKind.Wail));
            var bakedAmb = Samples(SynthClips.Ambience(AmbienceKind.Night));
            CollectionAssert.AreEqual(direct, baked, "a baked sound is the same sound");
            CollectionAssert.AreEqual(directAmb, bakedAmb);
            Assert.AreEqual(waiting - 2, SynthClips.BakedWaiting, "making the clip uses its baked samples up");
            Assert.AreSame(SynthClips.Sfx(SfxKind.Wail), SynthClips.Sfx(SfxKind.Wail), "and the clip is cached as before");
        }
    }
}
