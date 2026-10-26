using UnityEngine;

namespace Ashvale.Core
{
    /// <summary>
    /// Player settings (not game state): volumes, graphics quality, window mode, resolution, VSync, frame limit, screen shake.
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
        public static bool ScreenShake { get; private set; } = true;

        /// <summary>Borderless fills the screen without changing the monitor's mode (alt-tab friendly), the default.</summary>
        public enum Window { Borderless, Exclusive, Windowed }
        public static Window WindowMode { get; private set; } = Window.Borderless;
        public static bool Fullscreen => WindowMode != Window.Windowed;
        /// <summary>0 = the monitor's own resolution.</summary>
        public static int ResolutionWidth { get; private set; }
        public static int ResolutionHeight { get; private set; }
        public static bool VSync { get; private set; } = true;
        /// <summary>Frames per second when VSync is off (0 = no limit).</summary>
        public static int FrameLimit { get; private set; }
        public static readonly int[] FrameLimits = { 0, 30, 60, 120, 144, 165, 240 };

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
            // older settings only knew fullscreen on/off
            bool wasFullscreen = PlayerPrefs.GetInt(Prefix + "fullscreen", 1) == 1;
            WindowMode = (Window)Mathf.Clamp(PlayerPrefs.GetInt(Prefix + "window", wasFullscreen ? (int)Window.Borderless : (int)Window.Windowed), 0, 2);
            ResolutionWidth = PlayerPrefs.GetInt(Prefix + "resW", 0);
            ResolutionHeight = PlayerPrefs.GetInt(Prefix + "resH", 0);
            VSync = PlayerPrefs.GetInt(Prefix + "vsync", 1) == 1;
            FrameLimit = PlayerPrefs.GetInt(Prefix + "fps", 0);
            ScreenShake = PlayerPrefs.GetInt(Prefix + "shake", 1) == 1;
            Apply();
        }

        public static void SetMasterVolume(float v) { MasterVolume = Mathf.Clamp01(v); Commit(); }
        public static void SetMusicVolume(float v) { MusicVolume = Mathf.Clamp01(v); Commit(); }
        public static void SetEffectsVolume(float v) { EffectsVolume = Mathf.Clamp01(v); Commit(); }
        public static void SetQuality(int level) { Quality = Mathf.Clamp(level, 0, QualityNames.Length - 1); Commit(); }
        public static void SetFullscreen(bool on) { WindowMode = on ? Window.Borderless : Window.Windowed; Commit(); }
        public static void SetWindowMode(Window mode) { WindowMode = mode; Commit(); }
        public static void SetResolution(int width, int height) { ResolutionWidth = Mathf.Max(0, width); ResolutionHeight = Mathf.Max(0, height); Commit(); }
        public static void SetVSync(bool on) { VSync = on; Commit(); }
        public static void SetFrameLimit(int fps) { FrameLimit = Mathf.Max(0, fps); Commit(); }

        /// <summary>The sizes the monitor offers (each once, smallest first; refresh rates folded together).</summary>
        public static Vector2Int[] Resolutions()
        {
            var list = new System.Collections.Generic.List<Vector2Int>();
            foreach (var r in Screen.resolutions)
            {
                var v = new Vector2Int(r.width, r.height);
                if (v.x >= 1024 && v.y >= 600 && !list.Contains(v)) list.Add(v);
            }
            if (list.Count == 0) list.Add(new Vector2Int(Screen.currentResolution.width, Screen.currentResolution.height));
            list.Sort((a, b) => a.x != b.x ? a.x.CompareTo(b.x) : a.y.CompareTo(b.y));
            return list.ToArray();
        }

        /// <summary>The resolution in use: the chosen one, else the monitor's.</summary>
        public static Vector2Int CurrentResolution => ResolutionWidth > 0 && ResolutionHeight > 0
            ? new Vector2Int(ResolutionWidth, ResolutionHeight)
            : new Vector2Int(Screen.currentResolution.width, Screen.currentResolution.height);
        public static void SetScreenShake(bool on) { ScreenShake = on; Commit(); }

        static void Commit()
        {
            Apply();
            PlayerPrefs.SetFloat(Prefix + "master", MasterVolume);
            PlayerPrefs.SetFloat(Prefix + "music", MusicVolume);
            PlayerPrefs.SetFloat(Prefix + "effects", EffectsVolume);
            PlayerPrefs.SetInt(Prefix + "quality", Quality);
            PlayerPrefs.SetInt(Prefix + "fullscreen", Fullscreen ? 1 : 0);
            PlayerPrefs.SetInt(Prefix + "window", (int)WindowMode);
            PlayerPrefs.SetInt(Prefix + "resW", ResolutionWidth);
            PlayerPrefs.SetInt(Prefix + "resH", ResolutionHeight);
            PlayerPrefs.SetInt(Prefix + "vsync", VSync ? 1 : 0);
            PlayerPrefs.SetInt(Prefix + "fps", FrameLimit);
            PlayerPrefs.SetInt(Prefix + "shake", ScreenShake ? 1 : 0);
            PlayerPrefs.Save();
            Changed?.Invoke();
        }

        static void Apply()
        {
            AudioListener.volume = MasterVolume;
            if (Quality >= 0 && Quality < QualityNames.Length && QualitySettings.GetQualityLevel() != Quality)
                QualitySettings.SetQualityLevel(Quality, true);
            QualitySettings.vSyncCount = VSync ? 1 : 0;   // (after the quality level: a level carries its own vSync)
            Application.targetFrameRate = !VSync && FrameLimit > 0 ? FrameLimit : -1;
            if (Application.isEditor) return;   // the game view has its own size
            var mode = WindowMode == Window.Exclusive ? FullScreenMode.ExclusiveFullScreen : WindowMode == Window.Windowed ? FullScreenMode.Windowed : FullScreenMode.FullScreenWindow;
            var res = CurrentResolution;
            // only when something changed: Apply also runs for a volume change, and a mode switch flickers
            bool sizeDiffers = Screen.width != res.x || Screen.height != res.y;
            bool windowedFree = mode == FullScreenMode.Windowed && ResolutionWidth <= 0;   // a window with no chosen size keeps the size it was dragged to
            if (Screen.fullScreenMode != mode || (sizeDiffers && !windowedFree))
                Screen.SetResolution(res.x, res.y, mode);
        }
    }
}
