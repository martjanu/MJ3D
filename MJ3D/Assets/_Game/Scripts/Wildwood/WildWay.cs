using Ashvale.Player;
using Ashvale.World;
using UnityEngine;

namespace Ashvale.Wildwood
{
    /// <summary>
    /// The way to a Chapter VII task he has chosen to follow (the user, 2026-11-13: "the eel-catcher gives the quest
    /// for the herb and says roughly where it grows; when I click that quest there should be a pointer to roughly where
    /// to look; and when I have it, the pointer goes back to her"). Click a quest in the log (J) to track it, as in
    /// Vellmark: one gold arrow at the screen's edge (<see cref="UI.QuestCompass"/>, its "leading" arrow) points at where
    /// that task wants him now. A thing to be searched for is pointed at roughly (<see cref="Rough"/> off, the same way
    /// each time); a person or a place exactly. Untracked, nothing points: Nyx's map and her notes are all he has, as
    /// before. Chapter IX's roads have none of this.
    /// </summary>
    public static class WildWay
    {
        /// <summary>The eel-catcher has told him what she wants and where it grows.</summary>
        public const string HerbAsked = "ch7_herb_asked";
        /// <summary>A task has been set following once (flag per quest).</summary>
        public const string ToldPrefix = "ch7_way_told_";
        /// <summary>How far off the pointer is from a thing he has to look for (m).</summary>
        public const float Rough = 14f;

        /// <summary>The tasks, in the order the wood sets them.</summary>
        static readonly string[] Order = { WildTasks.QRiver, WildTasks.QPost, WildTasks.QBridge, WildTasks.QBarricade, WildTasks.QEel, WildTasks.QBog, WildTasks.QBells };

        /// <summary>Where a task wants him (plain rule, for the tests): the region, the spot (its local x, z), what the
        /// arrow says, and whether it is only roughly there. False: nothing to point at (done, or a riddle he has to
        /// work out himself). <paramref name="flag"/>: is this flag set; <paramref name="carries"/>: is this item on him;
        /// <paramref name="heroZ"/>: how far north he stands in his region.</summary>
        public static bool Where(string quest, System.Func<string, bool> flag, System.Func<string, bool> carries, float heroZ,
            out int region, out Vector2 at, out string title, out bool rough)
        {
            region = 0; at = Vector2.zero; title = null; rough = false;
            switch (quest)
            {
                case WildTasks.QRiver:
                    if (flag(WildTasks.RiverCrossed)) return false;
                    region = WildwoodStory.Road; at = WildwoodMap.Ford; title = "A way over the Alder"; rough = true; return true;
                case WildTasks.QPost:
                    if (flag(WildTasks.PostPassed)) return false;
                    region = WildwoodStory.Road; at = WildwoodMap.BridgePost; title = flag(WildTasks.GearGot) ? "The bar at the bridge" : "The bridge post"; return true;
                case WildTasks.QBridge:
                    if (flag(WildTasks.BridgeMended)) return false;
                    region = WildwoodStory.Pines;
                    if (carries(WildTasks.Planks) && carries(WildTasks.Rope)) { at = WildwoodMap.RopeBridge; title = "Splitrock's bridge"; }
                    else { at = WildwoodMap.PlankCamp; title = "Planks and rope"; rough = true; }
                    return true;
                case WildTasks.QBarricade:
                    if (flag(WildTasks.BarricadePassed)) return false;
                    region = WildwoodStory.Pines; rough = true;
                    if (carries(WildTasks.Honeycomb)) { at = WildwoodMap.BigCamp; title = "Lay the honey near the camp"; }
                    else { at = WildwoodMap.Hives; title = "Wild honey"; }
                    return true;
                case WildTasks.QEel:
                    if (flag(WildTasks.HerbGiven)) return false;
                    region = WildwoodStory.Marsh;
                    if (!carries(WildTasks.Fenwort) && flag(HerbAsked)) { at = WildwoodMap.SnakeIsland; title = "Fenwort"; rough = true; }
                    else { at = WildwoodMap.EelHut; title = "The eel-catcher"; }   // to meet her, and back to her with the herb
                    return true;
                case WildTasks.QBog:
                    if (flag(WildTasks.BogCrossed)) return false;
                    // to the first rag; in the bog itself the rags are the way (an arrow to the far side would walk him into it)
                    if (heroZ > WildwoodMap.BogSouth + 4f) return false;
                    region = WildwoodStory.Marsh; at = WildwoodMap.SafePath[0]; title = "The first rag"; return true;
                case WildTasks.QBells:
                    region = WildwoodStory.OldForest; at = WildwoodMap.DellSouth; title = "The dell"; return true;
            }
            return false;
        }

        /// <summary>A rough spot's offset: the same for a task every time (it doesn't jump about), never the spot itself.</summary>
        public static Vector2 Off(string quest)
        {
            int h = 17; foreach (char c in quest) h = unchecked(h * 31 + c);
            float a = (Mathf.Abs(h) % 360) * Mathf.Deg2Rad;
            return new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * Rough;
        }

        static float next;
        static bool leading;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { next = 0f; leading = false; }

        /// <summary>The manager's tick: which arrow, if any.</summary>
        public static void Tick(WildwoodManager wm)
        {
            if (!StarTiers.On || wm == null || Time.time < next) return;
            next = Time.time + 0.3f;
            if (wm.GetComponent<UI.QuestCompass>() == null) wm.gameObject.AddComponent<UI.QuestCompass>();
            var s = GameSession.Current; var hero = Hero.Current;
            bool found = false;
            if (s != null && hero != null && hero.IsAlive && wm.ActiveRegion != null && wm.Region >= WildwoodStory.Road && wm.Region <= WildwoodStory.OldForest)
            {
                float heroZ = WildwoodGround.Local(wm.ActiveRegion, hero.transform.position).y;
                foreach (string q in Order)
                {
                    if (s.Quests.StateOf(q) != Quests.QuestState.Active) continue;
                    // a task is followed from the moment he has it (the user, 2026-11-14, lost at the bog's far western
                    // end with the eel-catcher's task untracked: "I don't understand how to cross that bog: is there
                    // someone by it?"). Once only: if he stops following it in the log, it stays stopped
                    if (!s.Flags.Has(ToldPrefix + q))
                    {
                        s.Flags.Set(ToldPrefix + q, true);
                        City.QuestWaypoint.SetTracked(q, true);
                        Core.UIMessageEvent.Show("The gold arrow at the screen's edge points the way for this task. (J: click a task to stop or start following it.)", new Color(1f, 0.85f, 0.45f));
                    }
                    if (!City.QuestWaypoint.IsTracked(q)) continue;
                    if (!Where(q, WildTasks.Has, id => WildTasks.Count(hero, id) > 0, heroZ, out int region, out Vector2 at, out string title, out bool rough)) continue;
                    if (region < wm.Region) continue;
                    if (region > wm.Region)
                    {
                        // a task of a part of the wood further on: the way out of this one
                        var shape = WildwoodMap.Of(wm.Region);
                        if (shape == null) continue;
                        at = shape.exit; title = "The way north"; rough = false;
                    }
                    if (rough) at += Off(q);
                    UI.QuestCompass.LeadAt = WildwoodGround.At(wm.ActiveRegion, at.x, at.y);
                    UI.QuestCompass.LeadTitle = title;
                    found = true;
                    break;
                }
            }
            if (found) { UI.QuestCompass.Leading = true; leading = true; }
            else if (leading) { UI.QuestCompass.Leading = false; leading = false; }
        }

        /// <summary>The forest is left: no arrow stays behind.</summary>
        public static void Clear() { if (leading) { UI.QuestCompass.Leading = false; leading = false; } }
    }
}
