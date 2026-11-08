using UnityEngine;
using UnityEngine.SceneManagement;

namespace Ashvale.World
{
    /// <summary>
    /// The sky over the open-air scenes (the user, 2026-11-01): Poly Haven pure-sky HDRIs (CC0, Resources/Sky), one day
    /// sky per chapter's mood, the dawn or dusk sky at the low sun and the night sky after dark, blended by
    /// <see cref="DayNightLighting"/> each frame through the "Ashvale/Sky Blend" shader. The horizon fades into the fog's
    /// colour; clouds, storms and blinding rain widen that band and grey the sky. Scenes with no mood here (caves, the
    /// Pit, holds, interiors) and anything underground keep their plain camera background.
    /// </summary>
    public static class SkyDome
    {
        const string Fair = "kloofendal_48d_partly_cloudy_puresky_2k", Desert = "syferfontein_0d_clear_puresky_2k",
            Sea = "kloofendal_43d_clear_puresky_2k", Overcast = "kloofendal_overcast_puresky_2k", Misty = "kloofendal_28d_misty_puresky_2k",
            Dawn = "qwantani_dawn_puresky_2k", Dusk = "qwantani_dusk_2_puresky_2k", Night = "qwantani_night_puresky_2k";

        /// <summary>Each HDRI's brightness brought to the game's range (measured 2026-11-01: the captures differ by up to 15x).</summary>
        static float Exposure(string sky)
        {
            switch (sky)
            {
                case Fair: return 0.85f;
                case Desert: return 0.65f;
                case Sea: return 0.85f;
                case Overcast: return 0.3f;
                case Misty: return 0.19f;
                case Dawn: return 0.35f;
                case Dusk: return 0.28f;
                case Night: return 0.09f;
                default: return 1f;
            }
        }

        static Material mat;
        static Camera owned;
        static string loadedDay, loadedLow;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { mat = null; owned = null; loadedDay = loadedLow = null; TitleSky = null; }

        /// <summary>The sky behind a title backdrop that wants one (Chapter VII: the night over the Wildwood); null for none.</summary>
        public static string TitleSky { get; set; }

        /// <summary>The day sky for a scene, or null for no sky.</summary>
        public static string DaySky(string scene)
        {
            switch (scene)
            {
                case GameSession.HomesteadScene: case GameSession.TownScene: case GameSession.WildwoodScene: case GameSession.CanopyScene:
                case GameSession.VellmarkScene: case GameSession.CapitalScene: case GameSession.KeepScene: return Fair;
                case GameSession.DesertScene: return Desert;
                case GameSession.CoastScene: case GameSession.VoyageScene: case GameSession.ShoreScene: return Sea;
                case GameSession.GhostShipScene: case GameSession.AshvaleRuinsScene: return Overcast;
                case GameSession.GreyspineScene: case GameSession.WestlandsScene: case GameSession.JungleScene: return Misty;
                default: return null;
            }
        }

        /// <summary>Called by <see cref="DayNightLighting.Apply"/> after the fog: <paramref name="day"/> the daylight 0..1,
        /// <paramref name="height"/> the sun's height 0..1, <paramref name="glow"/> the sunset, <paramref name="cloud"/> the
        /// overcast, <paramref name="black"/> the black hours, <paramref name="haze"/> a storm or blinding rain.</summary>
        public static void Apply(float hour, float day, float height, float glow, float cloud, float black, float haze)
        {
            var cam = Camera.main;
            if (cam == null) return;
            string daySky = TitleScene.Active ? TitleSky : DaySky(SceneManager.GetActiveScene().name);
            bool show = daySky != null && DayNightLighting.Underground <= 0.001f && !(Cinematics.Cutscene.Active && cam != owned);
            if (!show)
            {
                // hand the camera back to its plain background (the lighting sets its colour)
                if (owned == cam && cam.clearFlags == CameraClearFlags.Skybox) cam.clearFlags = CameraClearFlags.SolidColor;
                return;
            }
            string lowSky = hour < 12f ? Dawn : Dusk;
            if (!Prepare(daySky, lowSky)) return;
            // weights: the low sun's sky near sunrise and sunset and in the afterglow; the night's sky after dark
            float low = 1f - Mathf.Clamp01(height * 3f);
            float wDay = day * (1f - low), wLow = Mathf.Max(day * low, glow), wNight = (1f - day) * (1f - glow);
            float sum = Mathf.Max(0.0001f, wDay + wLow + wNight);
            mat.SetVector("_Weights", new Vector4(wDay / sum * Exposure(daySky), wLow / sum * Exposure(lowSky), wNight / sum * Exposure(Night), 0f));
            mat.SetColor("_Tint", Color.Lerp(Color.white, new Color(0.62f, 0.64f, 0.68f), cloud * 0.8f));
            mat.SetFloat("_Exposure", Mathf.Lerp(1f, 0.08f, black) * Mathf.Lerp(1f, 0.7f, cloud));
            mat.SetColor("_Horizon", RenderSettings.fogColor);
            mat.SetFloat("_Band", Mathf.Lerp(Mathf.Lerp(0.14f, 0.55f, cloud), 1f, Mathf.Clamp01(haze)));
            if (RenderSettings.skybox != mat) RenderSettings.skybox = mat;
            if (cam.clearFlags == CameraClearFlags.SolidColor) { cam.clearFlags = CameraClearFlags.Skybox; owned = cam; }
        }

        static bool Prepare(string day, string low)
        {
            if (mat == null)
            {
                var src = Resources.Load<Material>("Sky/Ashvale Sky");   // carries the shader into the build
                var night = Resources.Load<Cubemap>("Sky/" + Night);
                if (src == null || night == null) return false;
                mat = new Material(src) { name = "Ashvale Sky" };
                mat.SetTexture("_Night", night);
            }
            if (loadedDay != day) { var t = Resources.Load<Cubemap>("Sky/" + day); if (t == null) return false; mat.SetTexture("_Day", t); loadedDay = day; }
            if (loadedLow != low) { var t = Resources.Load<Cubemap>("Sky/" + low); if (t == null) return false; mat.SetTexture("_Dusk", t); loadedLow = low; }
            return true;
        }
    }
}
