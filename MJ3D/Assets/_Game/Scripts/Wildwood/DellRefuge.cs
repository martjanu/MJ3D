using Ashvale.Core;
using Ashvale.Player;
using UnityEngine;

namespace Ashvale.Wildwood
{
    /// <summary>
    /// The dell at the old wood's end is one great hiding place (the user, 2026-11-15: "make the place where the end
    /// is, where the arrow points when I follow the quest in the fourth part, like one big hiding place: if I get
    /// there with 0 stars I can work the puzzle in peace and nobody sees what I am doing; there are so many of them,
    /// and the moment I come out they start hunting me again"). From the dell's mouth (<see cref="WildwoodMap.DellSouth"/>)
    /// to the door in the hill: Varek's bell lines, his clearing, the four plates. While he is in it with no star up,
    /// nobody of the hunt sees, hears or scents him, the word of where he is stops going round, and the hunt's circle
    /// stays where it was. A star ends it (a bell rung: the whole wood knows), and so does Varek's fight; out of the
    /// dell he is in the wood again. Chapter VII only.
    /// </summary>
    public static class DellRefuge
    {
        /// <summary>How far south of the dell's mouth the quiet begins (m).</summary>
        public const float Before = 10f;

        /// <summary>He is in the dell with no star up: nobody of the hunt knows he is there.</summary>
        public static bool HeroIn { get; private set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { HeroIn = false; }

        /// <summary>Is this spot of the old wood in the dell (plain rule, for the tests)? Its local z.</summary>
        public static bool InDell(int region, float localZ) => region == WildwoodStory.OldForest && localZ > WildwoodMap.DellSouth.y - Before;

        /// <summary>Is he safe there (plain rule, for the tests)? In the dell, with no star, and Varek not upon him.</summary>
        public static bool Safe(bool inDell, int stars, bool bossFight) => inDell && stars <= 0 && !bossFight;

        /// <summary>The manager's tick.</summary>
        public static void Tick(WildwoodManager wm, Hero hero)
        {
            bool safe = false;
            if (StarTiers.On && wm != null && wm.ActiveRegion != null && wm.Search != null && hero != null && hero.IsAlive)
                safe = Safe(InDell(wm.Region, WildwoodGround.Local(wm.ActiveRegion, hero.transform.position).y), wm.Search.Stars, wm.BossFight);
            if (safe == HeroIn) return;
            HeroIn = safe;
            if (safe) UIMessageEvent.Show("The dell. The hunt doesn't come in here, and nobody saw you go in: work in peace. A star on you, and that is over.", new Color(0.8f, 0.9f, 0.75f));
        }
    }
}
