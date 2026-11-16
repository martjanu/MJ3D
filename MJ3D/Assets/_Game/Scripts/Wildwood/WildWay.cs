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
        static readonly string[] Order = { WildTasks.QRiver, WildTasks.QPost, WildTasks.QBridge, WildTasks.QBarricade, WildTasks.QEel, WildTasks.QBog, WildTasks.QMarks, WildTasks.QBells, WildwoodStory.QuestVillage };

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
                    // to the first rag; in the bog itself the dotted line on the ground is the way (BogTrail). For a day
                    // the arrow went from rag to rag ahead of him: it never stood still, and flickered in his eyes (the
                    // user, 2026-11-16). No arrow across: one to the far side would walk him into the bog
                    if (heroZ > WildwoodMap.BogSouth + 4f) return false;
                    region = WildwoodStory.Marsh; at = WildwoodMap.SafePath[0]; title = flag(WildTasks.PathKnown) ? "The dotted trail" : "The first rag"; return true;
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
                {
                    // to the nearest of Varek's cords not yet cut (the user, 2026-11-16: "the arrows show where the cords
                    // are, and the stones to be turned, and the plates as well")
                    if (flag(WildTasks.BellsDown)) return false;
                    region = WildwoodStory.OldForest;
                    int cord = -1, cut = 0; float bd = float.MaxValue;
                    for (int i = 0; i < WildwoodMap.BellLines.Length; i++)
                    {
                        if (flag(WildTasks.BellPrefix + i)) { cut++; continue; }
                        float d = Mathf.Abs(WildwoodMap.BellLines[i] - heroZ);
                        if (d < bd) { bd = d; cord = i; }
                    }
                    if (cord < 0) return false;
                    at = new Vector2(0f, WildwoodMap.BellLines[cord]); title = "Varek's bell cord (" + cut + " of " + WildwoodMap.BellLines.Length + " cut)";
                    return true;
                }
                case WildwoodStory.QuestVillage:
                    // the last arrow, and only when the old wood's tasks are done (the user, 2026-11-16: "the final arrow
                    // will show only when the tasks are carried out"): the four plates, then the way in
                    if (!flag(WildTasks.BellsDown) || !(flag(WildTasks.MarksFound) || flag(HiddenDoor.OpenFlag))) return false;
                    region = WildwoodStory.OldForest; at = WildwoodMap.DoorHill;
                    title = flag(HiddenDoor.OpenFlag) ? "The way in, to Nyx's people" : "The four plates at the hill";
                    return true;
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

        /// <summary>The old wood's main task as a list of things to do (plain rule, for the tests; the user, 2026-11-16:
        /// "in the fourth region break the main quest down into a to-do list"): each with whether it is done. Null for
        /// any other quest, and before he is in the old wood.</summary>
        public static (bool done, string text)[] ToDo(string quest, int region, System.Func<string, bool> flag)
        {
            if (quest != WildwoodStory.QuestVillage || region != WildwoodStory.OldForest) return null;
            int marks = 0, cords = 0;
            for (int i = 0; i < WildwoodMap.Marks.Length; i++) if (flag(WildTasks.MarkPrefix + i)) marks++;
            for (int i = 0; i < WildwoodMap.BellLines.Length; i++) if (flag(WildTasks.BellPrefix + i)) cords++;
            bool open = flag(HiddenDoor.OpenFlag);
            bool allMarks = open || flag(WildTasks.MarksFound), allCords = flag(WildTasks.BellsDown);
            return new[]
            {
                (allMarks, "Find Nyx's four marks in the wood (" + (allMarks ? WildwoodMap.Marks.Length : marks) + " of " + WildwoodMap.Marks.Length + ")"),
                (allCords, "Cut Varek's bell cords across the dell (" + (allCords ? WildwoodMap.BellLines.Length : cords) + " of " + WildwoodMap.BellLines.Length + ")"),
                (flag(WildwoodStory.VarekFled), "Get past Varek Thorne in the clearing"),
                (open, "Turn the four plates at the hill: wolf, moon, raven, eye"),
                (false, "Go in through the door in the hill"),
            };
        }

        /// <summary>The same, for the game as it stands.</summary>
        public static (bool done, string text)[] ToDoNow(string quest) => GameSession.Current == null ? null : ToDo(quest, WildwoodStory.Region, WildTasks.Has);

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

        /// <summary>Something the arrow depends on has just changed (a cord cut, a mark found, a thing picked up): it looks
        /// again at once, not at its next third of a second (the user, 2026-11-16: "once I have taken one, it shows the
        /// next place straight away").</summary>
        public static void Now() { next = 0f; }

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
                    if (q == WildTasks.QBog && title == "The dotted trail" && heroZ > WildwoodMap.BogSouth - 20f && !s.Flags.Has(ToldPrefix + "trail"))
                    {
                        s.Flags.Set(ToldPrefix + "trail", true);
                        Core.UIMessageEvent.Show("Ysbet's red rags mark the one safe way over the bog, and a dotted line on the ground runs from rag to rag. Keep to the line: step off it and the bog takes you.", new Color(1f, 0.85f, 0.45f));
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
                    Vector3 leadAt = WildwoodGround.At(wm.ActiveRegion, at.x, at.y);
                    // a bell cord is cut at one of its posts: the arrow stands on the post nearest him of the nearest cord
                    // not cut, to the step (the user, 2026-11-16: "the arrows must show the exact spot where the bells are
                    // taken"); it stood on the middle of the cord, where a click does nothing and a step rings it
                    if (q == WildTasks.QBells && region == wm.Region)
                    {
                        BellLine cord = null; float bd = float.MaxValue;
                        foreach (var line in BellLine.All)
                        {
                            if (line == null || line.Cut) continue;
                            float d = (line.PostNear(hero.transform.position) - hero.transform.position).sqrMagnitude;
                            if (d < bd) { bd = d; cord = line; }
                        }
                        if (cord != null) leadAt = cord.PostNear(hero.transform.position);
                    }
                    UI.QuestCompass.LeadAt = leadAt;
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
