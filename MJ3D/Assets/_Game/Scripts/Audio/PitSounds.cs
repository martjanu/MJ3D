using UnityEngine;

namespace Ashvale.Audio
{
    /// <summary>
    /// Chapter VI, the Pit: one call per thing that makes a noise down there (2026-10-28, the real-world-sounds rule).
    /// The Pit's scripts call these at the moment it happens; each picks its sounds (recordings where there are any,
    /// the synth otherwise) and varies the pitch so nothing repeats exactly. Positional, so a thing far up or down the
    /// shaft is quieter. The ambience bed is <see cref="AmbienceKind.Pit"/>; the music is one track per depth zone (<see cref="AudioDirector.PitMusic(Pit.PitWorld, int)"/>: PitFloor0, PitLedge, PitDrip, PitRot, PitHungry, PitBelow) and PitEscape.
    /// </summary>
    public static class PitSounds
    {
        static float nextChain, nextCreak, nextFlap, nextCough;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { nextChain = nextCreak = nextFlap = nextCough = 0f; }

        static float P(float lo, float hi) => Random.Range(lo, hi);

        // ---------------- the platform

        /// <summary>The winch takes the weight: a groan from above and the chains drawing tight.</summary>
        public static void PlatformStart(Vector3 at)
        {
            AudioDirector.Play(SfxKind.Creak, 0.9f, P(0.5f, 0.6f), at + Vector3.up * 6f);
            AudioDirector.Play(SfxKind.ChainRattle, 0.8f, P(0.85f, 1f), at);
        }

        /// <summary>Every frame while it moves (speed in m/s): the four chains running, the winch creaking now and then.</summary>
        public static void PlatformMoving(Vector3 at, float speed)
        {
            float k = Mathf.Clamp01(Mathf.Abs(speed) / 3f);
            if (k < 0.05f) return;
            if (Time.time >= nextChain) { AudioDirector.Play(SfxKind.ChainRattle, 0.35f + 0.45f * k, P(0.8f, 1.05f) * (0.85f + 0.3f * k), at); nextChain = Time.time + Mathf.Lerp(0.8f, 0.4f, k); }
            if (Time.time >= nextCreak) { AudioDirector.Play(SfxKind.Creak, 0.35f + 0.3f * k, P(0.55f, 0.75f), at + Vector3.up * 3f); nextCreak = Time.time + P(2.5f, 5f); }
        }

        /// <summary>It stops at a floor: the stone slab settles with a thump, the chains clink slack.</summary>
        public static void PlatformStop(Vector3 at)
        {
            AudioDirector.Play(SfxKind.Thud, 1f, P(0.6f, 0.7f), at);
            AudioDirector.Play(SfxKind.ChainRattle, 0.5f, P(0.7f, 0.8f), at);
        }

        /// <summary>At the Bottom it jolts and shoots up: a bang, the chains snapping taut, the winch roaring.</summary>
        public static void PlatformJolt(Vector3 at)
        {
            AudioDirector.Play(SfxKind.Thud, 1f, 0.5f, at);
            AudioDirector.Play(SfxKind.ChainSnap, 0.8f, 0.7f, at + Vector3.up * 2f);
            AudioDirector.Play(SfxKind.Rumble, 0.7f, 1.2f, at + Vector3.up * 6f);
        }

        /// <summary>Someone jumps on or off the slab.</summary>
        public static void Hop(Vector3 at) => AudioDirector.Play(SfxKind.StepStone, 1f, P(0.75f, 0.9f), at);

        // ---------------- the floors

        /// <summary>A tally scratched into the wall, or a spell's words read off it.</summary>
        public static void WallScratch(Vector3 at) => AudioDirector.Play(SfxKind.Scratch, 0.8f, P(0.9f, 1.15f), at);

        /// <summary>Now and then from a prisoner standing about (call it often; it rations itself).</summary>
        public static void PrisonerIdle(Vector3 at)
        {
            if (Time.time < nextCough) return;
            nextCough = Time.time + P(6f, 14f);
            AudioDirector.Play(SfxKind.Cough, 0.7f, P(0.85f, 1.15f), at);
        }

        /// <summary>The gas comes down a floor: a long hiss, and those caught in it choking.</summary>
        public static void Gas(Vector3 at)
        {
            AudioDirector.Play(SfxKind.TrapGas, 1f, 0.8f, at);
            AudioDirector.Play(SfxKind.Cough, 0.8f, 0.9f, at);
        }

        /// <summary>The drain's grate dragged aside and the black water below.</summary>
        public static void Drain(Vector3 at)
        {
            AudioDirector.Play(SfxKind.Lever, 1f, 0.6f, at);
            AudioDirector.Play(SfxKind.Scratch, 0.8f, 0.6f, at);
            AudioDirector.Play(SfxKind.Splash, 0.7f, 0.7f, at + Vector3.down * 1f);
        }

        /// <summary>A blind fish snatched out of a puddle.</summary>
        public static void FishCaught(Vector3 at) => AudioDirector.Play(SfxKind.Splash, 0.6f, P(1.3f, 1.5f), at);

        // ---------------- the creatures

        public enum Creature { Rat, Centipede, Bat }
        public enum Moment { Idle, Attack, Hurt, Die }

        /// <summary>A creature's voice at a moment of its life. Idle is rationed by the caller (once every few seconds).</summary>
        public static void CreatureSound(Creature c, Moment m, Vector3 at)
        {
            switch (c)
            {
                case Creature.Rat:
                    AudioDirector.Play(SfxKind.Squeak, m == Moment.Idle ? 0.4f : 0.8f, m == Moment.Die ? P(0.8f, 0.9f) : P(0.95f, 1.15f), at);
                    break;
                case Creature.Centipede:
                    AudioDirector.Play(SfxKind.Chitter, m == Moment.Idle ? 0.5f : 0.9f, m == Moment.Die ? 0.7f : P(0.9f, 1.15f), at);
                    if (m == Moment.Attack) AudioDirector.Play(SfxKind.HitPhysical, 0.6f, 1.4f, at);   // the venom claws closing
                    break;
                case Creature.Bat:
                    AudioDirector.Play(SfxKind.Squeak, m == Moment.Idle ? 0.35f : 0.7f, P(1.6f, 1.9f), at);   // a bat's shriek: a squeak pitched way up
                    if (m == Moment.Die) AudioDirector.Play(SfxKind.Thud, 0.5f, 1.6f, at);                    // the body hitting the stone
                    break;
            }
        }

        /// <summary>Every frame for a flying bat: a wingbeat or two, rationed across all the bats in earshot.</summary>
        public static void BatFlying(Vector3 at)
        {
            if (Time.time < nextFlap) return;
            nextFlap = Time.time + P(0.25f, 0.45f);
            AudioDirector.Play(SfxKind.WingFlap, 0.5f, P(1.3f, 1.6f), at);   // the big-wing recording pitched up to a bat's size
        }
    }
}
