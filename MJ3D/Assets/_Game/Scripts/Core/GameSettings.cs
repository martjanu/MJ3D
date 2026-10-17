using UnityEngine;

namespace Ashvale.Core
{
    /// <summary>
    /// Player settings (not game state): volumes, graphics quality, fullscreen, screen shake.
    /// Kept in PlayerPrefs with an "ashvale.settings." prefix and applied at startup.
    /// Music and effect volumes are stored now and used by the audio system later.
    /// </summary>
    public static class GameSettings
    {
        const string Prefix = "ashvale.settings.";

        public static float MasterVolume { get; private set; } = 1f;
        public static float MusicVolume { get; private set; } = 0.8f;
        public static float EffectsVolume { get; private set; } = 1f;
        public static int Quality { get; private set; } = -1;
        public static bool Fullscreen { get; private set; } = true;
        public static bool ScreenShake { get; private set; } = true;

        public static event System.Action Changed;

        public static string[] QualityNames => QualitySettings.names;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Init() => Load();

        public static void Load()
        {
            MasterVolume = PlayerPrefs.GetFloat(Prefix + "master", 1f);
            MusicVolume = PlayerPrefs.GetFloat(Prefix + "music", 0.8f);
            EffectsVolume = PlayerPrefs.GetFloat(Prefix + "effects", 1f);
            Quality = PlayerPrefs.GetInt(Prefix + "quality", QualitySettings.GetQualityLevel());
            Fullscreen = PlayerPrefs.GetInt(Prefix + "fullscreen", Screen.fullScreen ? 1 : 0) == 1;
            ScreenShake = PlayerPrefs.GetInt(Prefix + "shake", 1) == 1;
            Apply();
        }

        public static void SetMasterVolume(float v) { MasterVolume = Mathf.Clamp01(v); Commit(); }
        public static void SetMusicVolume(float v) { MusicVolume = Mathf.Clamp01(v); Commit(); }
        public static void SetEffectsVolume(float v) { EffectsVolume = Mathf.Clamp01(v); Commit(); }
        public static void SetQuality(int level) { Quality = Mathf.Clamp(level, 0, QualityNames.Length - 1); Commit(); }
        public static void SetFullscreen(bool on) { Fullscreen = on; Commit(); }
        public static void SetScreenShake(bool on) { ScreenShake = on; Commit(); }

        static void Commit()
        {
            Apply();
            PlayerPrefs.SetFloat(Prefix + "master", MasterVolume);
            PlayerPrefs.SetFloat(Prefix + "music", MusicVolume);
            PlayerPrefs.SetFloat(Prefix + "effects", EffectsVolume);
            PlayerPrefs.SetInt(Prefix + "quality", Quality);
            PlayerPrefs.SetInt(Prefix + "fullscreen", Fullscreen ? 1 : 0);
            PlayerPrefs.SetInt(Prefix + "shake", ScreenShake ? 1 : 0);
            PlayerPrefs.Save();
            Changed?.Invoke();
        }

        static void Apply()
        {
            AudioListener.volume = MasterVolume;
            if (Quality >= 0 && Quality < QualityNames.Length && QualitySettings.GetQualityLevel() != Quality)
                QualitySettings.SetQualityLevel(Quality, true);
            if (!Application.isEditor && Screen.fullScreen != Fullscreen) Screen.fullScreen = Fullscreen;
        }
    }
}
