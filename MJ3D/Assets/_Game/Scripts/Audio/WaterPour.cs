using UnityEngine;

namespace Ashvale.Audio
{
    /// <summary>
    /// Water pouring down over someone for a moment (the user, 2026-11-17: "after a trap there must be the sound of
    /// water pouring over you"): the splash as it hits, then the rush of it running off for a couple of seconds, fading.
    /// A one-shot that removes itself.
    /// </summary>
    public class WaterPour : MonoBehaviour
    {
        public const float Seconds = 2.4f;
        AudioSource src;
        float start, loud;

        public static void At(Vector3 position, float volume = 0.9f)
        {
            var clip = RecordedClips.Sfx(SfxKind.WaterFlow) ?? SynthClips.Sfx(SfxKind.WaterFlow);
            AudioDirector.Play(SfxKind.Splash, volume, 0.85f, position);
            if (clip == null) return;
            var go = new GameObject("Water Pour"); go.transform.position = position;
            var p = go.AddComponent<WaterPour>();
            p.loud = volume * Core.GameSettings.MasterVolume * Core.GameSettings.EffectsVolume;
            p.src = go.AddComponent<AudioSource>();
            p.src.clip = clip; p.src.loop = false; p.src.spatialBlend = 0.35f; p.src.dopplerLevel = 0f;
            p.src.pitch = Random.Range(1.05f, 1.2f);
            p.src.time = Random.Range(0f, Mathf.Max(0f, clip.length - Seconds - 0.1f));
            p.src.volume = p.loud; p.src.Play();
            p.start = Time.time;
        }

        void Update()
        {
            float t = (Time.time - start) / Seconds;
            if (src != null) src.volume = loud * (t < 0.15f ? 1f : Mathf.Clamp01(1f - (t - 0.15f) / 0.85f));
            if (t >= 1f) Destroy(gameObject);
        }
    }
}
