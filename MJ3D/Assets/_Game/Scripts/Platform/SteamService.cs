#if !DISABLESTEAMWORKS && (UNITY_EDITOR || UNITY_STANDALONE_WIN || UNITY_STANDALONE_LINUX || UNITY_STANDALONE_OSX)
#define ASHVALE_STEAM
#endif
using UnityEngine;
#if ASHVALE_STEAM
using Steamworks;
#endif

namespace Ashvale.Platform
{
    /// <summary>
    /// Steam for the whole session: started before the first scene, kept across scene loads, shut down on quit.
    /// The game runs without it (editor without Steam running, a DRM-free copy): <see cref="Ready"/> is then false and
    /// every call here does nothing. Saves go to Steam Cloud through Auto-Cloud (set up on the Steamworks site, path
    /// WinAppDataLocalLow/MJStudio/Ashvale, files ashvale_save*.json* — all four slots and their .bak — and
    /// seen_cutscenes.json), so no save code depends on Steam.
    /// </summary>
    public class SteamService : MonoBehaviour
    {
        /// <summary>Ashvale's Steam App ID. 480 is Valve's test app (Spacewar) until the store page exists — replace it
        /// here and in steam_appid.txt next to the project.</summary>
        public const uint AppId = 480;

        public static bool Ready { get; private set; }
        static SteamService instance;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Boot()
        {
            if (instance != null) return;
            var go = new GameObject("Steam");
            DontDestroyOnLoad(go);
            instance = go.AddComponent<SteamService>();
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { Ready = false; instance = null; }

#if ASHVALE_STEAM
        /// <summary>Steam in the editor's play mode. Off: Steam would inject its overlay into the editor's DX12 device and
        /// re-init on every play/stop. Builds always use Steam; turn this on only to test Steam calls in the editor.</summary>
        const bool InEditor = false;

        void Awake()
        {
            if (Application.isEditor && !InEditor) { Debug.Log("[Steam] Off in the editor (SteamService.InEditor)."); return; }
            // a release started outside Steam relaunches through it (not for the test app: that would start Spacewar)
            if (!Application.isEditor && AppId != 480 && SteamAPI.RestartAppIfNecessary(new AppId_t(AppId)))
            {
                Application.Quit();
                return;
            }
            try { Ready = SteamAPI.Init(); }
            catch (System.DllNotFoundException e) { Debug.LogWarning("[Steam] steam_api library missing: " + e.Message); Ready = false; }
            if (!Ready) Debug.Log("[Steam] Not running through Steam; playing without it.");
            else Debug.Log("[Steam] Ready as " + SteamFriends.GetPersonaName() + ".");
        }

        void Update()
        {
            if (Ready) SteamAPI.RunCallbacks();
        }

        void OnDestroy()
        {
            if (instance != this) return;
            if (Ready) SteamAPI.Shutdown();
            Ready = false;
            instance = null;
        }

        /// <summary>Unlock an achievement (its API name from the Steamworks site). Safe to call again or without Steam.</summary>
        public static void Unlock(string achievementId)
        {
            if (string.IsNullOrEmpty(achievementId)) return;
            if (!Ready) { Debug.Log("[Steam] (offline) achievement " + achievementId); return; }
            if (SteamUserStats.GetAchievement(achievementId, out bool done) && done) return;
            if (SteamUserStats.SetAchievement(achievementId)) SteamUserStats.StoreStats();
        }
#else
        public static void Unlock(string achievementId) { }
#endif
    }
}
