using Ashvale.Player;
using Ashvale.World;
using UnityEngine;

namespace Ashvale.Wildwood
{
    /// <summary>
    /// A hunter's torch after dark (design: "hunters carry torches at night: they see less far, and you see them from far
    /// away"): a flickering warm light at his shoulder from dusk to dawn, out while he's down. Only hunters within
    /// <see cref="LitWithin"/> of the hero light up, at most <see cref="MaxLit"/> a frame, so a whole wood of them doesn't
    /// cost a light each. A lit torch crackles.
    /// </summary>
    public class HunterTorch : MonoBehaviour
    {
        public const int MaxLit = 6;
        public const float LitWithin = 70f;

        HunterSenses senses;
        Light lamp;
        Audio.FireSound crackle;
        float seed;
        static int frame = -1, litThisFrame;

        public static HunterTorch Attach(HunterSenses senses)
        {
            var go = new GameObject("Torch Light");
            go.transform.SetParent(senses.transform, false);
            go.transform.localPosition = new Vector3(0.35f, 1.9f, 0.2f);
            var t = go.AddComponent<HunterTorch>();
            t.senses = senses;
            t.lamp = go.AddComponent<Light>();
            t.lamp.type = LightType.Point; t.lamp.range = 7f; t.lamp.intensity = 0f; t.lamp.color = new Color(1f, 0.62f, 0.3f);
            t.lamp.shadows = LightShadows.None;
            t.seed = Random.value * 10f;
            t.crackle = Audio.FireSound.Add(go, Audio.FireSound.Size.Torch);   // you hear it as you see it
            t.crackle.enabled = false;
            return t;
        }

        void LateUpdate()
        {
            if (senses == null) { Destroy(gameObject); return; }
            if (frame != Time.frameCount) { frame = Time.frameCount; litThisFrame = 0; }
            var s = GameSession.Current;
            float hour = s != null && s.Clock != null ? s.Clock.Hour : 12f;
            float dark = 1f - Mathf.InverseLerp(Stealth.NightShare, 1f, Stealth.Daylight(hour));
            var hero = Hero.Current;
            bool near = hero != null && (hero.transform.position - transform.position).sqrMagnitude < LitWithin * LitWithin;
            bool on = senses.torch && !senses.IsBody && dark > 0.05f && near && litThisFrame < MaxLit;
            if (on) litThisFrame++;
            if (lamp.enabled != on) { lamp.enabled = on; crackle.enabled = on; }
            if (!on) return;
            float flicker = 0.85f + 0.15f * Mathf.PerlinNoise(Time.time * 6f, seed);
            lamp.intensity = 2.2f * dark * flicker;
        }
    }
}
