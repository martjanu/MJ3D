using System.Collections.Generic;
using Ashvale.Player;
using Ashvale.World;
using UnityEngine;

namespace Ashvale.Wildwood
{
    /// <summary>
    /// A hunter's torch after dark (design: "hunters carry torches at night: they see less far, and you see them from far
    /// away"): a flickering warm light at his shoulder from dusk to dawn, out while he's down. Not every torch in the
    /// wood is a real light: the <see cref="MaxLit"/> nearest the hero within <see cref="LitWithin"/> are, chosen
    /// again a few times a second. (It was the first six that happened to ask, near or far, so on a pitch-black night
    /// men stood next to him with no light at all: the user, 2026-11-16, "the NPCs use light sources when it is pitch
    /// black".) A lit torch crackles.
    /// </summary>
    public class HunterTorch : MonoBehaviour
    {
        public const int MaxLit = 16;
        public const float LitWithin = 70f;

        HunterSenses senses;
        Light lamp;
        Audio.FireSound crackle;
        float seed, sqrToHero;
        bool chosen;

        static readonly List<HunterTorch> All = new List<HunterTorch>();
        static readonly List<HunterTorch> near = new List<HunterTorch>();
        static float nextPick;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { All.Clear(); near.Clear(); nextPick = 0f; }

        /// <summary>How many of the torches near him are real lights (plain rule, for the tests): all of them up to
        /// <see cref="MaxLit"/>.</summary>
        public static int Lit(int nearby) => Mathf.Clamp(nearby, 0, MaxLit);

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

        void OnEnable() { if (!All.Contains(this)) All.Add(this); }
        void OnDisable() { All.Remove(this); chosen = false; }

        /// <summary>The torches nearest the hero are the ones that burn as lights: chosen four times a second.</summary>
        static void Pick()
        {
            nextPick = Time.time + 0.25f;
            near.Clear();
            var hero = Hero.Current;
            foreach (var t in All)
            {
                if (t == null) continue;
                t.chosen = false;
                if (hero == null || t.senses == null || !t.senses.torch || t.senses.IsBody) continue;
                t.sqrToHero = (hero.transform.position - t.transform.position).sqrMagnitude;
                if (t.sqrToHero < LitWithin * LitWithin) near.Add(t);
            }
            near.Sort((a, b) => a.sqrToHero.CompareTo(b.sqrToHero));
            int n = Lit(near.Count);
            for (int i = 0; i < n; i++) near[i].chosen = true;
        }

        void LateUpdate()
        {
            if (senses == null) { Destroy(gameObject); return; }
            if (Time.time >= nextPick) Pick();
            var s = GameSession.Current;
            float hour = s != null && s.Clock != null ? s.Clock.Hour : 12f;
            float dark = 1f - Mathf.InverseLerp(Stealth.NightShare, 1f, Stealth.Daylight(hour));
            bool on = chosen && senses.torch && !senses.IsBody && dark > 0.05f;
            if (lamp.enabled != on) { lamp.enabled = on; crackle.enabled = on; }
            if (!on) return;
            float flicker = 0.85f + 0.15f * Mathf.PerlinNoise(Time.time * 6f, seed);
            lamp.intensity = 2.2f * dark * flicker;
        }
    }
}
