using System.Collections.Generic;
using UnityEngine;

namespace Ashvale.Audio
{
    /// <summary>
    /// Real recordings that take the place of the synthesised sounds (2026-10-27). A sound's recordings live in
    /// <c>Resources/Audio/Sfx/&lt;SfxKind&gt;/</c> (also <c>Music/&lt;MusicKind&gt;/</c>, <c>Ambience/&lt;AmbienceKind&gt;/</c>),
    /// as many variants as wanted; each play picks one at random, never the same one twice running. A sound with no
    /// recordings returns null and <see cref="AudioDirector"/> falls back to <see cref="SynthClips"/>, so recordings can
    /// arrive one at a time and nothing ever goes silent. The folders are named after the enums, which are append-only.
    /// </summary>
    public static class RecordedClips
    {
        static readonly Dictionary<string, AudioClip[]> cache = new Dictionary<string, AudioClip[]>();
        static readonly Dictionary<string, int> last = new Dictionary<string, int>();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { cache.Clear(); last.Clear(); }

        public static AudioClip Sfx(SfxKind kind) => Pick("Sfx/" + kind);
        public static AudioClip Music(MusicKind kind) => kind == MusicKind.None ? null : Pick("Music/" + kind);
        public static AudioClip Ambience(AmbienceKind kind) => kind == AmbienceKind.None ? null : Pick("Ambience/" + kind);

        /// <summary>Loudness match for a sound's recordings against the synth it replaced (measured RMS, 2026-10-27), so
        /// swapping files in doesn't change the mix; 1 when not listed.</summary>
        public static float Gain(SfxKind kind)
        {
            switch (kind)
            {
                case SfxKind.HurtHero: return 1.6f;
                case SfxKind.Lever: return 1.8f;
                case SfxKind.Swing: return 0.75f;
                case SfxKind.HeroDie: case SfxKind.Splash: return 1.2f;
                case SfxKind.Eat: return 0.4f;
                case SfxKind.Wail: return 1.3f;
                case SfxKind.Thud: case SfxKind.Plank: return 1.4f;
                case SfxKind.ChainSnap: return 1.3f;
                case SfxKind.Squeak: return 0.35f;   // qubodup's rat is mastered hot
                case SfxKind.Cough: return 0.6f;
                case SfxKind.Greet: case SfxKind.Laugh: return 0.7f;
                case SfxKind.Coin: return 1.5f;
                case SfxKind.Pickup: return 1.3f;
                case SfxKind.UiTick: case SfxKind.UiClose: return 0.5f;
                case SfxKind.Gather: return 0.35f;
                case SfxKind.StepStone: case SfxKind.StepSand: case SfxKind.StepDirt: case SfxKind.StepSnow: return 0.7f;
                default: return 1f;
            }
        }

        /// <summary>How many recordings a sound has (0 = it is synthesised).</summary>
        public static int Count(SfxKind kind) => All("Sfx/" + kind).Length;

        static AudioClip[] All(string folder)
        {
            if (!cache.TryGetValue(folder, out var clips))
            {
                clips = Resources.LoadAll<AudioClip>("Audio/" + folder);
                System.Array.Sort(clips, (a, b) => string.CompareOrdinal(a.name, b.name));
                cache[folder] = clips;
            }
            return clips;
        }

        static AudioClip Pick(string folder)
        {
            var clips = All(folder);
            if (clips.Length == 0) return null;
            if (clips.Length == 1) return clips[0];
            int i;
            if (last.TryGetValue(folder, out int prev)) { i = Random.Range(0, clips.Length - 1); if (i >= prev) i++; }   // any but the one played last
            else i = Random.Range(0, clips.Length);
            last[folder] = i;
            return clips[i];
        }
    }
}
