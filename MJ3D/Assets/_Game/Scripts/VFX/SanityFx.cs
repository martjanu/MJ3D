using Ashvale.Player;
using Ashvale.Survival;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Ashvale.VFX
{
    /// <summary>
    /// What low sanity does to your eyes (Chapter IV). Below 50 the colours drain toward grey with a faint sickly
    /// cast in the light (no hue jump); below 30 the dark closes in — distant things go black first, then the edges
    /// of the frame, so you can't see far even on the open deck; below 15 everything flows and swims (a gentle
    /// liquid warp and a double image, never a camera spin); a broken mind (0) adds a heavy blur.
    /// The colour part is a post-processing volume; the rest is the Ashvale/SanityScreen full-screen pass, driven
    /// through global shader values (all 0 = untouched picture).
    /// </summary>
    public class SanityFx : MonoBehaviour
    {
        static SanityFx instance;
        Volume volume;
        ColorAdjustments color;
        Vignette vignette;
        float grey, dark, warp, blur;
        Camera lastCam;

        static readonly int DarkId = Shader.PropertyToID("_SanityDark"), WarpId = Shader.PropertyToID("_SanityWarp"),
            BlurId = Shader.PropertyToID("_SanityBlur"), NearId = Shader.PropertyToID("_SanityNear"), FarId = Shader.PropertyToID("_SanityFar"),
            ClockId = Shader.PropertyToID("_SanityClock"), HeroId = Shader.PropertyToID("_SanityHero");

        /// <summary>Test panel / previews: force a sanity value for the look (null = the hero's).</summary>
        public static float? Preview { get; set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { instance = null; Preview = null; Clear(); }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Spawn()
        {
            if (instance != null) return;
            var go = new GameObject("Sanity FX");
            DontDestroyOnLoad(go);
            instance = go.AddComponent<SanityFx>();
        }

        static void Clear()
        {
            Shader.SetGlobalFloat(DarkId, 0f); Shader.SetGlobalFloat(WarpId, 0f); Shader.SetGlobalFloat(BlurId, 0f);
        }

        void Awake()
        {
            volume = gameObject.AddComponent<Volume>();
            volume.isGlobal = true;
            volume.priority = 30f;   // over the base look (PostFx: 10)
            volume.weight = 0f;
            var profile = ScriptableObject.CreateInstance<VolumeProfile>();
            profile.name = "Ashvale Sanity";
            color = profile.Add<ColorAdjustments>(true);
            color.saturation.Override(0f);
            color.colorFilter.Override(Color.white);
            color.contrast.Override(6f);
            vignette = profile.Add<Vignette>(true);
            vignette.intensity.Override(0.16f);
            vignette.smoothness.Override(0.5f);
            vignette.color.Override(Color.black);
            volume.sharedProfile = profile;
            Clear();
        }

        void OnDestroy() { Clear(); }

        void LateUpdate()
        {
            float target = HeroSanity.Max;
            bool broken = false, on = false;
            var hero = Hero.Current;
            var s = hero != null ? hero.GetComponent<HeroSanity>() : null;
            if (Preview.HasValue) { target = Preview.Value; broken = target <= 0.01f; on = true; }
            else if (s != null && HeroSanity.Active && hero.IsAlive) { target = s.Value; broken = s.Broken; on = true; }
            if (Cinematics.Cutscene.Active && !Preview.HasValue) on = false;
            if (!on) { target = HeroSanity.Max; broken = false; }

            // what each band wants (eased, so a fright eases in over a second instead of snapping)
            // each comes in clearly the moment you cross its line, and deepens on the way down to 0
            float g = target < HeroSanity.Grey ? Mathf.Lerp(0.5f, 1f, Mathf.InverseLerp(HeroSanity.Grey, 0f, target)) : 0f;
            float d = target < HeroSanity.Narrow ? Mathf.Lerp(0.45f, 1f, Mathf.InverseLerp(HeroSanity.Narrow, 0f, target)) : 0f;
            float w = target < HeroSanity.Flow ? Mathf.Lerp(0.5f, 1f, Mathf.InverseLerp(HeroSanity.Flow, 0f, target)) : 0f;
            float b = broken ? 1f : 0f;
            float k = Time.unscaledDeltaTime;
            grey = Mathf.MoveTowards(grey, g, k * 0.8f);
            dark = Mathf.MoveTowards(dark, d, k * 0.6f);
            warp = Mathf.MoveTowards(warp, w, k * 0.5f);
            blur = Mathf.MoveTowards(blur, b, k * 0.7f);

            // colour: toward grey (nearly black and white at the bottom), a sickly greenish-grey cast in the light
            volume.weight = grey > 0.001f || dark > 0.001f ? 1f : 0f;
            color.saturation.Override(Mathf.Lerp(0f, -92f, grey));
            color.colorFilter.Override(Color.Lerp(Color.white, new Color(0.9f, 0.95f, 0.86f), grey));
            color.contrast.Override(Mathf.Lerp(6f, 18f, grey));
            vignette.intensity.Override(Mathf.Lerp(0.16f, 0.5f, dark));

            Shader.SetGlobalFloat(DarkId, dark);
            // metres from the hero: at the line you still see a room or two; at the bottom barely past your own light
            Shader.SetGlobalFloat(NearId, Mathf.Lerp(16f, 4.5f, dark));
            Shader.SetGlobalFloat(FarId, Mathf.Lerp(30f, 10f, dark));
            if (hero != null) Shader.SetGlobalVector(HeroId, hero.transform.position);
            Shader.SetGlobalFloat(WarpId, warp);
            Shader.SetGlobalFloat(BlurId, blur);
            Shader.SetGlobalFloat(ClockId, Time.time % 3600f);

            var cam = Camera.main;
            if (cam != null && cam != lastCam)
            {
                lastCam = cam;
                var data = cam.GetUniversalAdditionalCameraData();
                if (data != null) data.requiresDepthTexture = true;   // the dark comes in from the far distance
            }
        }
    }
}
