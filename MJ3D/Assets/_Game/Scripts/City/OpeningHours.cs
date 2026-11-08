using Ashvale.World;
using UnityEngine;

namespace Ashvale.City
{
    /// <summary>
    /// When Vellmark's big buildings keep their doors open (the user, 2026-11-04: "some don't work, and there must be a
    /// message that they're closed; the inns always work"). The inns, the Sovereign Hotel and Rook's Rest never close;
    /// City Hall and the Magistracy 8–18, the Smithy 7–20, the Warehouses 6–20, the Cathedral 6–22, the Guild's hall
    /// 7–23. A closed door says so and when it opens — unless a quest you have on sends you to someone in there, then it
    /// opens (a quest never sticks on a locked door).
    /// </summary>
    public static class OpeningHours
    {
        struct Hours { public string room; public float open, close; }

        static readonly Hours[] Table =
        {
            new Hours { room = "cityhall", open = 8f, close = 18f },
            new Hours { room = "magistracy", open = 8f, close = 18f },
            new Hours { room = "smithy", open = 7f, close = 20f },
            new Hours { room = "warehouses", open = 6f, close = 20f },
            new Hours { room = "cathedral", open = 6f, close = 22f },
            new Hours { room = "guild", open = 7f, close = 23f },
            new Hours { room = BonesGame.Room, open = BonesGame.Opens, close = BonesGame.Closes },   // the dice den: dusk till the dawn bells
        };

        /// <summary>Is the room's door open at this hour? Rooms not in the table never close.</summary>
        public static bool IsOpen(string room, float hour)
        {
            foreach (var h in Table) if (h.room == room) return h.open < h.close ? hour >= h.open && hour < h.close : hour >= h.open || hour < h.close;   // (over midnight)
            return true;
        }

        /// <summary>The hour the room opens (0 for one that never closes).</summary>
        public static float OpensAt(string room)
        {
            foreach (var h in Table) if (h.room == room) return h.open;
            return 0f;
        }

        public static string ClosedMessage(string room, string name)
        {
            float o = OpensAt(room);
            return name + " is closed. Opens at " + Mathf.FloorToInt(o) + ":" + Mathf.RoundToInt((o % 1f) * 60f).ToString("00") + ".";
        }

        public static void Register() => Doorway.Locked = Check;
        public static void Unregister() { if (Doorway.Locked == Check) Doorway.Locked = null; }

        /// <summary>The message for a city door that is shut right now, or null when you may go in.</summary>
        static string Check(Doorway door)
        {
            var s = GameSession.Current;
            if (door == null || s == null || string.IsNullOrEmpty(door.arrivalId) || door.targetScene != VellmarkInteriors.Scene) return null;
            string room = door.arrivalId.StartsWith("in_") ? door.arrivalId.Substring(3) : null;
            if (room == null || IsOpen(room, s.Clock.Hour) || QuestInside(room)) return null;
            string name = room;
            foreach (var l in VellmarkMap.Landmarks) if (l.id == room) name = l.name;
            if (room == BonesGame.Room) return "The cellar door's barred. Bones opens at dusk (" + Mathf.FloorToInt(BonesGame.Opens) + ":00).";
            if (!name.StartsWith("The ") && name != "City Hall") name = "The " + name;   // "The Smithy is closed", "City Hall is closed"
            return ClosedMessage(room, name);
        }

        /// <summary>Does a quest you have on want you inside this building now (its person, its place)?</summary>
        static bool QuestInside(string room)
        {
            var s = GameSession.Current;
            VellmarkMap.Landmark lm = default; bool found = false;
            foreach (var l in VellmarkMap.Landmarks) if (l.id == room) { lm = l; found = true; }
            if (!found) return false;
            foreach (var q in s.Quests.All)
            {
                if (q.Def == null || (q.State != Quests.QuestState.Active && q.State != Quests.QuestState.Complete)) continue;
                if (QuestWaypoint.Where(q, out var at, out _) && VellmarkMap.InFootprint(lm, new Vector2(at.x, at.z), 0.5f)) return true;
            }
            return false;
        }
    }
}
