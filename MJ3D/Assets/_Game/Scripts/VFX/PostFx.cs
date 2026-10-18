using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

namespace Ashvale.VFX
{
    /// <summary>
    /// Global post-processing so spells, torches and embers actually glow: bloom on HDR highlights only
    /// (threshold above 1, so the UI and lit walls don't bloom), a gentle vignette that is stronger
    /// underground, and slight colour adjustments. Self-spawning; makes sure the gameplay camera
    /// renders post-processing.
    /// </summary>
    public class PostFx : MonoBehaviour
    {
        public static PostFx Instance { get; private set; }

        Volume volume;
        Bloom bloom;
        Vignette vignette;
        ColorAdjustments color;
        Camera lastCam;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Spawn()
        {
            if (Instance != null) return;
            var go = new GameObject("Post FX");
            DontDestroyOnLoad(go);
            Instance = go.AddComponent<PostFx>();
        }

        void Awake()
        {
            Instance = this;
            volume = gameObject.AddComponent<Volume>();
            volume.isGlobal = true;
            volume.priority = 10f;
            var profile = ScriptableObject.CreateInstance<VolumeProfile>();
            profile.name = "Ashvale Runtime Post FX";

            bloom = profile.Add<Bloom>(true);
            bloom.threshold.Override(1.05f);
            bloom.intensity.Override(0.9f);
            bloom.scatter.Override(0.68f);
            bloom.tint.Override(new Color(1f, 0.96f, 0.9f));
            bloom.highQualityFiltering.Override(false);

            vignette = profile.Add<Vignette>(true);
            vignette.intensity.Override(0.18f);
            vignette.smoothness.Override(0.45f);
            vignette.color.Override(Color.black);

            color = profile.Add<ColorAdjustments>(true);
            color.contrast.Override(6f);
            color.saturation.Override(6f);

            volume.sharedProfile = profile;
            SceneManager.sceneLoaded += OnSceneLoaded;
            Apply(SceneManager.GetActiveScene());
        }

        void OnDestroy()
        {
            SceneManager.sceneLoaded -= OnSceneLoaded;
            if (Instance == this) Instance = null;
        }

        void OnSceneLoaded(Scene s, LoadSceneMode mode) { Apply(s); lastCam = null; }

        void Apply(Scene s)
        {
            bool dungeon = s.name == "Dungeon";
            vignette.intensity.Override(dungeon ? 0.32f : 0.16f);
            bloom.intensity.Override(dungeon ? 1.0f : 0.8f);
        }

        void LateUpdate()
        {
            var cam = Camera.main;
            if (cam == null || cam == lastCam) return;
            lastCam = cam;
            var data = cam.GetUniversalAdditionalCameraData();
            if (data != null) data.renderPostProcessing = true;
            cam.allowHDR = true;
        }
    }
}
