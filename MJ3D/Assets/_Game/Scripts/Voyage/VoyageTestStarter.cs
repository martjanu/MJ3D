using System.Collections;
using Ashvale.Core;
using Ashvale.Items;
using Ashvale.Player;
using Ashvale.World;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Ashvale.Voyage
{
    /// <summary>
    /// Test scenes for the crossing (Scenes/Tests/VoyageTest_*.unity): press Play and you are aboard the Kittiwake as a
    /// strong hero (a fixed copy of a real Chapter III hero: level, stats, gear and spells — Resources/TestPresets/
    /// voyage_hero.json), either on the first morning at sea or on the fourth evening, just before the moon comes up.
    /// Saving is off (the game was started from a scene).
    /// </summary>
    public class VoyageTestStarter : MonoBehaviour
    {
        public enum Begin { FirstMorning, AttackEvening, Boss, Kraken }
        public Begin start = Begin.AttackEvening;

        IEnumerator Start()
        {
            DontDestroyOnLoad(gameObject);   // it carries on into the Voyage scene
            for (float t = 0f; t < 10f && (GameSession.Current == null || Hero.Current == null); t += Time.unscaledDeltaTime) yield return null;
            var s = GameSession.Current;
            if (s == null) { Debug.LogError("[VoyageTest] no game session"); yield break; }
            yield return null;
            ApplyPreset();
            s.Flags.Set("chapter3_started", true);
            s.Flags.Set(VoyageManager.OnBoard, true);
            int day0 = Mathf.Max(1, s.Clock.Day);
            s.Flags.SetNumber(VoyageManager.Day0Key, day0);
            s.Clock.SetTotalMinutes((day0) * Survival.GameClock.MinutesPerDay + 7.0 * 60.0);   // the first morning (day 1)
            s.Travel(GameSession.VoyageScene, GameSession.ArriveVoyage);
            while (s.IsTraveling || SceneManager.GetActiveScene().name != GameSession.VoyageScene) yield return null;
            for (float t = 0f; t < 6f && VoyageAttack.Current == null; t += Time.unscaledDeltaTime) yield return null;
            yield return new WaitForSeconds(1f);
            if (start == Begin.FirstMorning) { UIMessageEvent.Show("Test: the first morning at sea.", Color.cyan); Destroy(gameObject); yield break; }
            VoyageAttack.SetupTestEvening();
            UIMessageEvent.Show("Test: the fourth evening — the moon comes up in a few seconds.", Color.cyan);
            if (start == Begin.Boss) VoyageAttack.Current.DebugJump(VoyageAttack.Phase.BossIntro);
            if (start == Begin.Kraken) VoyageAttack.Current.DebugJump(VoyageAttack.Phase.Hold);
            Destroy(gameObject);
        }

        public static void ApplyPreset()
        {
            var json = Resources.Load<TextAsset>("TestPresets/voyage_hero");
            var hero = Hero.Current;
            if (json == null || hero == null) { Debug.LogWarning("[VoyageTest] no hero preset"); return; }
            var data = Save.SaveSystem.FromJson(json.text);
            Services.TryGet(out GameDatabase db);
            if (data != null) Save.GameStateMapper.ApplyHero(data, hero, db);
            hero.RestoreAll();
        }
    }
}
