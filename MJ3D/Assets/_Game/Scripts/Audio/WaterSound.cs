using System.Collections.Generic;
using UnityEngine;

namespace Ashvale.Audio
{
    /// <summary>
    /// Running water you can hear (2026-10-29, the Wildwood's river): a flowing loop (<see cref="SfxKind.WaterFlow"/>,
    /// rubberduck's CC0 recording, the synth when it's missing) that swells as the hero comes near. The water is a
    /// rectangle (local <see cref="half"/> extents on X and Z), so a long river is heard from wherever its nearest bank
    /// is: the sound sits at the closest point and pans from there. Like <see cref="FireSound"/>, only the nearest few
    /// play; <see cref="AudioDirector"/> calls <see cref="UpdateAll"/> a few times a second.
    /// </summary>
    public class WaterSound : MonoBehaviour
    {
        public Vector2 half = new Vector2(1f, 1f);
        public float inner = 3f, outer = 26f, loud = 0.55f;

        public const int MaxActive = 3;
        static readonly List<WaterSound> all = new List<WaterSound>();
        static readonly List<WaterSound> near = new List<WaterSound>();
        AudioSource src;
        Vector3 closest;
        float dist;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { all.Clear(); near.Clear(); }

        void OnEnable() => all.Add(this);
        void OnDisable() { all.Remove(this); if (src != null) src.Stop(); }

        /// <summary>The nearest point of the water to <paramref name="p"/> (on its surface's plane).</summary>
        public Vector3 Closest(Vector3 p)
        {
            Vector3 l = transform.InverseTransformPoint(p);
            l.x = Mathf.Clamp(l.x, -half.x, half.x); l.z = Mathf.Clamp(l.z, -half.y, half.y); l.y = 0f;
            return transform.TransformPoint(l);
        }

        public static void UpdateAll(Vector3 hero, float volume)
        {
            near.Clear();
            for (int i = 0; i < all.Count; i++)
            {
                var w = all[i];
                w.closest = w.Closest(hero);
                w.dist = Vector3.Distance(new Vector3(hero.x, 0f, hero.z), new Vector3(w.closest.x, 0f, w.closest.z));
                if (w.dist < w.outer && volume > 0.001f) near.Add(w); else w.Silence();
            }
            near.Sort((a, b) => a.dist.CompareTo(b.dist));
            for (int i = 0; i < near.Count; i++)
            {
                var w = near[i];
                if (i >= MaxActive) { w.Silence(); continue; }
                float k = 1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(w.inner, w.outer, w.dist));
                w.Play(w.loud * k * volume);
            }
        }

        void Play(float vol)
        {
            if (src == null)
            {
                var clip = RecordedClips.Sfx(SfxKind.WaterFlow) ?? SynthClips.Sfx(SfxKind.WaterFlow);
                if (clip == null) return;
                var go = new GameObject("Water Sound");
                go.transform.SetParent(transform, false);
                src = go.AddComponent<AudioSource>();
                src.clip = clip; src.loop = true; src.playOnAwake = false; src.dopplerLevel = 0f;
                src.spatialBlend = 0.35f; src.rolloffMode = AudioRolloffMode.Linear; src.minDistance = 1f; src.maxDistance = 500f;   // loudness is ours; the blend only pans
            }
            src.transform.position = closest;
            src.volume = vol;
            if (!src.isPlaying) { src.time = Random.Range(0f, Mathf.Max(0f, src.clip.length - 0.1f)); src.Play(); }
        }

        void Silence() { if (src != null && src.isPlaying) src.Stop(); }
    }
}
