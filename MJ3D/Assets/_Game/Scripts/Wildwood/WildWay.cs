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
        static readonly string[] Order = { WildTasks.QRiver, WildTasks.QPost, WildTasks.QBridge, WildTasks.QBarricade, WildTasks.QEel, WildTasks.QBog, WildTasks.QMarks, WildTasks.QBells };

        /// <summary>Where a task wants him (plain rule, for the tests): the region, the spot (its local x, z), what the
        /// arrow says, and whether it is only roughly there. False: nothing to point at (done, or a riddle he has to
        /// work out himself). <paramref name="flag"/>: is this flag set; <paramref name="carries"/>: is this item on him;
        /// <paramref name="heroZ"/>: how far north he stands in his region.</summary>
        public static bool Where(string quest, System.Func<string, bool> flag, System.Func<string, bool> carries, float heroZ,
            out int region, out Vector2 at, out string title, out bool rough, float heroX = float.NaN)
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
                    // to the first rag; in the bog itself the rags are the way (an arrow to the far side would walk him into it),
                    // and once she has shown him the path the arrow goes from rag to rag along it (the user, 2026-11-15, at
                    // the first rag by night in the rain, the next one fourteen metres off in the dark: "the arrow led me to
                    // a spot and I don't understand what I am to do")
                    region = WildwoodStory.Marsh;
                    if (heroZ > WildwoodMap.BogSouth - RagStep * 0.5f && !float.IsNaN(heroX) && flag(WildTasks.PathKnown))
                    {
                        at = NextRag(new Vector2(heroX, heroZ)); title = "The next rag";
                        // the last rag: on to firm ground beyond it (the task ends a few steps past the bog's edge)
                        Vector2 end = WildwoodMap.SafePath[WildwoodMap.SafePath.Length - 1];
                        if ((at - end).sqrMagnitude < 0.25f && (new Vector2(heroX, heroZ) - end).magnitude < RagStep) { at = end + new Vector2(0f, 14f); title = "Firm ground"; }
                        return true;
                    }
                    if (heroZ > WildwoodMap.BogSouth + 4f) return false;
                    at = WildwoodMap.SafePath[0]; title = "The first rag"; return true;
                case WildTasks.QMarks:
                {
                    // to each of Nyx's four marks in turn, the nearest one he has not found first (the user, 2026-11-15:
                    // "make the arrow lead to every mark"; they stand in the old wood's four corners, with only her
                    // note on the map to find them by)
                    if (flag(WildTasks.MarksFound) || flag(HiddenDoor.OpenFlag)) return false;
                    int nearest = NearestMark(flag, heroX, heroZ);
                    if (nearest < 0) return false;
                    region = WildwoodStory.OldForest; at = WildwoodMap.Marks[nearest];
                    title = "Nyx's mark: the " + ((HiddenDoor.Sign)nearest).ToString().ToLowerInvariant();
                    return true;
                }
                case WildTasks.QBells:
                    region = WildwoodStory.OldForest; at = WildwoodMap.DellSouth; title = "The dell"; return true;
            }
            return false;
        }

        /// <summary>What a task's line in the log says now (plain rule, for the tests): the step he is on, as it changes
        /// (the user, 2026-11-14, after Ysbet had asked for the herb: "the quest didn't change"). The quest's own line
        /// where it has no steps.</summary>
        public static string Step(string quest, string line, System.Func<string, bool> flag, System.Func<string, bool> carries)
        {
            switch (quest)
            {
                case WildTasks.QEel:
                    if (flag(WildTasks.HerbGiven)) return line;
                    if (carries(WildTasks.Fenwort)) return "Bring the fenwort to Ysbet the eel-catcher";
                    if (flag(HerbAsked)) return "Find fenwort for Ysbet: it grows on the island in the mere, west of her house (mind the adders)";
                    return "Speak to the eel-catcher in her house: she knows the way across the bog";
                case WildTasks.QBridge:
                    if (flag(WildTasks.BridgeMended)) return line;
                    if (carries(WildTasks.Planks) && carries(WildTasks.Rope)) return "Mend Splitrock's bridge with the planks and the rope";
                    if (carries(WildTasks.Planks)) return "Planks found. Now find rope for Splitrock's bridge";
                    if (carries(WildTasks.Rope)) return "Rope found. Now find planks for Splitrock's bridge";
                    return line;
                case WildTasks.QBarricade:
                    if (flag(WildTasks.BarricadePassed)) return line;
                    if (carries(WildTasks.Honeycomb)) return "Lay the honeycomb near the big camp, then slip past the barricade";
                    return line;
            }
            return line;
        }

        /// <summary>The same, for the hero as he is now.</summary>
        public static string StepNow(string quest, string line)
        {
            var hero = Hero.Current;
            if (hero == null || GameSession.Current == null) return line;
            return Step(quest, line, WildTasks.Has, id => WildTasks.Count(hero, id) > 0);
        }

        /// <summary>The step each task was last seen on (so a new one is said once, as it comes).</summary>
        static readonly System.Collections.Generic.Dictionary<string, string> stepSaid = new System.Collections.Generic.Dictionary<string, string>();

        /// <summary>The nearest of Nyx's marks he has not found (plain rule, for the tests): its number (wolf, moon,
        /// raven, eye), or -1 when he has them all. With no place of his known, the first one not found.</summary>
        public static int NearestMark(System.Func<string, bool> flag, float heroX, float heroZ)
        {
            int best = -1; float bd = float.MaxValue;
            for (int i = 0; i < WildwoodMap.Marks.Length; i++)
            {
                if (flag(WildTasks.MarkPrefix + i)) continue;
                float d = float.IsNaN(heroX) ? i : (WildwoodMap.Marks[i] - new Vector2(heroX, heroZ)).sqrMagnitude;
                if (d < bd) { bd = d; best = i; }
            }
            return best;
        }

        /// <summary>How far along the safe path the arrow points ahead of him (m).</summary>
        public const float RagStep = 9f;

        /// <summary>The next spot on the bog's safe path for a man standing at <paramref name="hero"/> (plain rule, for
        /// the tests): the path's point nearest him, and <see cref="RagStep"/> metres further along it toward the far
        /// side (never past its end).</summary>
        public static Vector2 NextRag(Vector2 hero)
        {
            var path = WildwoodMap.SafePath;
            float best = float.MaxValue, bestAlong = 0f, along = 0f;
            for (int i = 0; i + 1 < path.Length; i++)
            {
                Vector2 a = path[i], ab = path[i + 1] - a; float len = ab.magnitude;
                float t = len < 0.001f ? 0f : Mathf.Clamp01(Vector2.Dot(hero - a, ab) / (len * len));
                float d = (hero - (a + ab * t)).sqrMagnitude;
                if (d < best) { best = d; bestAlong = along + t * len; }
                along += len;
            }
            float want = Mathf.Min(along, bestAlong + RagStep), walked = 0f;
            for (int i = 0; i + 1 < path.Length; i++)
            {
                float len = (path[i + 1] - path[i]).magnitude;
                if (want <= walked + len || i + 2 == path.Length) return Vector2.Lerp(path[i], path[i + 1], len < 0.001f ? 1f : Mathf.Clamp01((want - walked) / len));
                walked += len;
            }
            return path[path.Length - 1];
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
        static void ResetStatics() { next = 0f; leading = false; stepSaid.Clear(); }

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
                Vector2 heroAt = WildwoodGround.Local(wm.ActiveRegion, hero.transform.position);
                float heroZ = heroAt.y;
                // in the old wood her marks are a task from the first step (it used to begin only when he touched a plate
                // or a mark): so it stands in the log, and its arrow leads him
                if (wm.Region == WildwoodStory.OldForest && !WildTasks.Has(WildTasks.MarksFound) && !WildTasks.Has(HiddenDoor.OpenFlag)) WildTasks.Reach(WildTasks.QMarks, null);
                foreach (string q in Order)
                {
                    if (s.Quests.StateOf(q) != Quests.QuestState.Active) continue;
                    // the task's next step, said as it changes (not the one it stands on when the game is loaded)
                    string step = Step(q, "", WildTasks.Has, id => WildTasks.Count(hero, id) > 0);
                    if (!stepSaid.TryGetValue(q, out string said)) stepSaid[q] = step;
                    else if (said != step)
                    {
                        stepSaid[q] = step;
                        var def = s.Quests.Get(q);
                        if (step.Length > 0) Core.UIMessageEvent.Show((def != null ? def.Def.title + ": " : "") + step + ".", new Color(1f, 0.85f, 0.45f));
                    }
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
                    if (!Where(q, WildTasks.Has, id => WildTasks.Count(hero, id) > 0, heroZ, out int region, out Vector2 at, out string title, out bool rough, heroAt.x)) continue;
                    // at the bog's edge with her path known: said once, what the rags are for
                    if (q == WildTasks.QBog && title == "The next rag" && !s.Flags.Has(ToldPrefix + "rags"))
                    {
                        s.Flags.Set(ToldPrefix + "rags", true);
                        Core.UIMessageEvent.Show("Ysbet's red rags mark the one safe way over the bog. Walk from rag to rag: the gold arrow points to the next one. Step off the line and the bog takes you.", new Color(1f, 0.85f, 0.45f));
                    }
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
