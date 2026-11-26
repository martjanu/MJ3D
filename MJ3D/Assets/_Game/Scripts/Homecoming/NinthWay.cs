using Ashvale.Player;
using Ashvale.Wildwood;
using UnityEngine;

namespace Ashvale.Homecoming
{
    /// <summary>
    /// The way on in Chapter IX's Westlands (the user, 2026-11-26: "there must be an arrow showing where to run"): on
    /// every region, the roads to Ashvale and the three of the flight, the gold arrow at the screen's edge
    /// (<see cref="UI.QuestCompass"/>, its "leading" arrow) points at the region's way out: on to Ashvale from the
    /// farmsteads, home from the lake shore.
    /// </summary>
    public static class NinthWay
    {
        static float next;
        static bool leading;

        /// <summary>What the arrow says in a region (plain rule, for the tests).</summary>
        public static string Title(int region) =>
            region == HomecomingStory.Farmsteads ? "Ashvale" : region == HomecomingStory.LakeShore ? "Home" : "The way on";

        public static void Tick(WildwoodManager wm)
        {
            if (wm == null || Time.time < next) return;
            next = Time.time + 0.3f;
            if (wm.GetComponent<UI.QuestCompass>() == null) wm.gameObject.AddComponent<UI.QuestCompass>();
            var hero = Hero.Current;
            var exit = wm.ActiveRegion != null ? wm.ActiveRegion.GetComponentInChildren<RegionExit>() : null;
            if (hero == null || !hero.IsAlive || exit == null) { Clear(); return; }
            UI.QuestCompass.LeadAt = exit.transform.position;
            UI.QuestCompass.LeadTitle = Title(wm.Region);
            UI.QuestCompass.Leading = true;
            leading = true;
        }

        /// <summary>The roads are left: no arrow stays behind.</summary>
        public static void Clear() { if (leading) { UI.QuestCompass.Leading = false; leading = false; } }
    }
}
