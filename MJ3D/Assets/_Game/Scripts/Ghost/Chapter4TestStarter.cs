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
        [Tooltip("Go straight down into the hold (as if by the black stairs) instead of staying on deck.")]
        public bool hold;
        [Tooltip("The sanity test panel (slider, thresholds, spawn hauntings, fire frights, jump floors).")]
        public bool sanityPanel;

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
            if (hold) Kit();
            string scene = hold ? GameSession.HoldScene : GameSession.GhostShipScene;
            s.Travel(scene, hold ? GameSession.ArriveHoldTop : GameSession.ArriveChapter4);
            while (s.IsTraveling || SceneManager.GetActiveScene().name != scene) yield return null;
            yield return new WaitForSeconds(1f);
            if (sanityPanel) { var p = new GameObject("Sanity Test Panel").AddComponent<SanityTestPanel>(); DontDestroyOnLoad(p.gameObject); }
            UIMessageEvent.Show(hold ? "Test: Chapter IV, down in the hold." + (sanityPanel ? " Sanity panel: top right (F9 hides it)." : "") : campUp ? "Test: Chapter IV, the camp already up." : "Test: Chapter IV, the first morning.", Color.cyan);
            Destroy(gameObject);
        }

        /// <summary>Down in the hold you need a light: a storm lantern in hand, oil for it, and some Salt Tea.</summary>
        static void Kit()
        {
            var inv = Hero.Current != null ? Hero.Current.GetComponent<HeroInventory>() : null;
            if (inv == null || !Services.TryGet(out Items.GameDatabase db)) return;
            var lamp = db.FindItem("item_storm_lantern") ?? db.FindItem("item_lantern");
            if (lamp != null && inv.CarriedLight == null && inv.Bag.Add(new Items.ItemInstance(lamp, 1)) > 0)
                for (int i = 0; i < inv.Bag.Capacity; i++) if (inv.Bag[i] != null && inv.Bag[i].Definition == lamp) { inv.Equip(i); break; }
            foreach (var (id, n) in new[] { ("item_lantern_oil", 3), ("item_salt_tea", 3) })
            {
                var d = db.FindItem(id);
                if (d != null) inv.Bag.Add(new Items.ItemInstance(d, n));
            }
        }
    }
}
