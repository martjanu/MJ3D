using System.Collections.Generic;
using UnityEngine;

namespace Ashvale.Audio
{
    /// <summary>
    /// A fire you can hear (2026-10-27): a crackling loop (<see cref="SfxKind.Fire"/> — PagDev's CC0 fireplace
    /// recording, the synth when it's missing) that swells as the hero comes near. Only the <see cref="MaxActive"/>
    /// nearest fires play at once; <see cref="AudioDirector"/> calls <see cref="UpdateAll"/> a few times a second. The
    /// loudness follows the hero, not the camera (it hangs high above), and the stereo pan follows the fire.
    /// </summary>
    public class FireSound : MonoBehaviour
    {
        public enum Size { Torch, Brazier, Hearth }
        public Size size = Size.Hearth;

        public const int MaxActive = 6;
        static readonly List<FireSound> all = new List<FireSound>();
        static readonly List<FireSound> near = new List<FireSound>();
        AudioSource src;
        float dist;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { all.Clear(); near.Clear(); }

        /// <summary>Put a fire sound on <paramref name="go"/> (once).</summary>
        public static FireSound Add(GameObject go, Size size)
        {
            if (go == null) return null;
            var f = go.GetComponent<FireSound>();
            if (f == null) f = go.AddComponent<FireSound>();
            f.size = size;
            return f;
        }

        void OnEnable() => all.Add(this);
        void OnDisable() { all.Remove(this); if (src != null) src.Stop(); }

        // per size: full volume within, silent beyond (metres), loudness, pitch
        float Inner => size == Size.Torch ? 1.2f : size == Size.Brazier ? 2f : 2.5f;
        float Outer => size == Size.Torch ? 9f : size == Size.Brazier ? 14f : 16f;
        float Loud => size == Size.Torch ? 0.32f : size == Size.Brazier ? 0.5f : 0.6f;
        float Pitch => size == Size.Torch ? 1.15f : size == Size.Brazier ? 1.0f : 0.92f;

        /// <summary>Run the nearest fires to <paramref name="hero"/>, silence the rest. <paramref name="volume"/> is the effects volume.</summary>
        public static void UpdateAll(Vector3 hero, float volume)
        {
            near.Clear();
            for (int i = 0; i < all.Count; i++)
            {
                var f = all[i];
                f.dist = Vector3.Distance(hero, f.transform.position);
                if (f.dist < f.Outer && volume > 0.001f) near.Add(f); else f.Silence();
            }
            near.Sort((a, b) => a.dist.CompareTo(b.dist));
            for (int i = 0; i < near.Count; i++)
            {
                var f = near[i];
                if (i >= MaxActive) { f.Silence(); continue; }
                float k = 1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(f.Inner, f.Outer, f.dist));
                f.Play(f.Loud * k * volume);
            }
        }

        void Play(float vol)
        {
            if (src == null)
            {
                var clip = RecordedClips.Sfx(SfxKind.Fire) ?? SynthClips.Sfx(SfxKind.Fire);
                if (clip == null) return;
                src = gameObject.AddComponent<AudioSource>();
                src.clip = clip; src.loop = true; src.playOnAwake = false; src.dopplerLevel = 0f;
                src.spatialBlend = 0.35f; src.rolloffMode = AudioRolloffMode.Linear; src.minDistance = 1f; src.maxDistance = 500f;   // loudness is ours; the blend only pans
                src.pitch = Pitch * Random.Range(0.95f, 1.05f);
            }
            src.volume = vol;
            if (!src.isPlaying) { src.time = Random.Range(0f, Mathf.Max(0f, src.clip.length - 0.1f)); src.Play(); }
        }

        void Silence() { if (src != null && src.isPlaying) src.Stop(); }
    }
}
