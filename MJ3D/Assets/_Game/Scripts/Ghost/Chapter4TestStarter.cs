using System.Collections;
using Ashvale.Core;
using Ashvale.Player;
using Ashvale.World;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Ashvale.Ghost
{
    /// <summary>
    /// Test scenes for Chapter IV (Scenes/Tests/Chapter4Test_*.unity): press Play and you are on the ghost galleon as
    /// the strong Chapter III test hero, with one of the Kittiwake's sailors as the survivor — either the very first
    /// morning (the intro cutscene plays) or with the camp already up. Saving is off (the game was started from a scene).
    /// </summary>
    public class Chapter4TestStarter : MonoBehaviour
    {
        public bool campUp;
        [Tooltip("Which sailor came across (npc_voy_*).")]
        public string buddy = "npc_voy_jory";
        [Tooltip("Hour of the day to start at.")]
        public float hour = 9f;

        IEnumerator Start()
        {
            DontDestroyOnLoad(gameObject);
            for (float t = 0f; t < 10f && (GameSession.Current == null || Hero.Current == null); t += Time.unscaledDeltaTime) yield return null;
            var s = GameSession.Current;
            if (s == null) { Debug.LogError("[Chapter4Test] no game session"); yield break; }
            yield return null;
            Voyage.VoyageTestStarter.ApplyPreset();
            s.Flags.Set("chapter3_started", true);
            s.Flags.Set("chapter4_started", true);
            s.Flags.Set(GhostShipManager.BuddyPrefix + buddy, true);
            if (campUp) { s.Flags.Set(GhostShipManager.CampFlag, true); s.Flags.Set(GhostShipManager.ArrivedFlag, true); }
            int day = Mathf.Max(1, s.Clock.Day);
            s.Clock.SetTotalMinutes(day * Survival.GameClock.MinutesPerDay + hour * 60.0);
            s.Travel(GameSession.GhostShipScene, GameSession.ArriveChapter4);
            while (s.IsTraveling || SceneManager.GetActiveScene().name != GameSession.GhostShipScene) yield return null;
            yield return new WaitForSeconds(1f);
            UIMessageEvent.Show(campUp ? "Test: Chapter IV, the camp already up." : "Test: Chapter IV, the first morning.", Color.cyan);
            Destroy(gameObject);
        }
    }
}
