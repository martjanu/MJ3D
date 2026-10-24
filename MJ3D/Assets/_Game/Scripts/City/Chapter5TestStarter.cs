using System.Collections;
using Ashvale.Core;
using Ashvale.Player;
using Ashvale.World;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Ashvale.City
{
    /// <summary>
    /// Test scene for Chapter V (Scenes/Tests/Chapter5Test_Vellmark.unity): press Play and you stand on Vellmark's
    /// arrival pier as the strong test hero, in daylight. Saving is off (started from a scene).
    /// </summary>
    public class Chapter5TestStarter : MonoBehaviour
    {
        [Tooltip("Hour of the day to start at.")]
        public float hour = 10f;

        IEnumerator Start()
        {
            DontDestroyOnLoad(gameObject);
            for (float t = 0f; t < 10f && (GameSession.Current == null || Hero.Current == null); t += Time.unscaledDeltaTime) yield return null;
            var s = GameSession.Current;
            if (s == null) { Debug.LogError("[Chapter5Test] no game session"); yield break; }
            yield return null;
            Voyage.VoyageTestStarter.ApplyPreset();
            foreach (var f in new[] { "chapter3_started", "chapter4_started", "chapter5_started" }) s.Flags.Set(f, true);
            int day = Mathf.Max(1, s.Clock.Day);
            s.Clock.SetTotalMinutes(day * Survival.GameClock.MinutesPerDay + hour * 60.0);
            s.Travel(GameSession.VellmarkScene, GameSession.ArriveChapter5);
            while (s.IsTraveling || SceneManager.GetActiveScene().name != GameSession.VellmarkScene) yield return null;
            yield return new WaitForSeconds(1f);
            UIMessageEvent.Show("Test: Chapter V, Vellmark. Walk the city; the district's name shows as you cross into it.", Color.cyan);
            Destroy(gameObject);
        }
    }
}
