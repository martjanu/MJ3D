using Ashvale.Npc;

namespace Ashvale.City
{
    /// <summary>
    /// City people whose day takes them into one of the big buildings (the user, 2026-11-01: they crowded the doors,
    /// the rooms being another scene): at the building's door spot they go in — gone from the street, like folk going
    /// home — and in <see cref="VellmarkInteriors"/> they're found in its room until their day takes them out again.
    /// Guards keep their posts outside, and so does anyone a quest needs to find on the steps.
    /// </summary>
    public static class BuildingVisits
    {
        /// <summary>The landmarks with a room inside (VellmarkInteriorsBuilder's rooms).</summary>
        public static readonly string[] Rooms = { "harbour_inn", "market_inn", "guild_inn", "grand_hotel", "flophouse", "cathedral", "cityhall", "magistracy", "warehouses", "smithy", "guild", "bones" };

        /// <summary>Waiting for you outside whatever their schedule says (a quest sends you to them there).</summary>
        static readonly string[] StayOutside = { "npc_c5_lord_varne", "npc_c5_bones_doorman" };   // Bones' doorman minds the cellar door from outside

        /// <summary>The room a door spot ("vm_&lt;landmark&gt;_door") opens into, or null.</summary>
        public static string RoomOfDoor(string spotId)
        {
            if (string.IsNullOrEmpty(spotId) || !spotId.StartsWith("vm_") || !spotId.EndsWith("_door")) return null;
            string id = spotId.Substring(3, spotId.Length - 8);
            return System.Array.IndexOf(Rooms, id) >= 0 ? id : null;
        }

        /// <summary>Does this person go in at this spot (rather than stand at the door)?</summary>
        public static bool GoesIn(NpcDefinition d, string spotId, string activity)
        {
            if (d == null || RoomOfDoor(spotId) == null) return false;
            if (d.title != null && d.title.EndsWith("Guard") && (activity == null || !activity.Contains("off duty"))) return false;   // on duty at the door
            if (System.Array.IndexOf(StayOutside, d.id) >= 0 || VellmarkInteriors.IndoorHosts.ContainsKey(d.id)) return false;
            return true;
        }

        public static void Register() => NpcBrain.EntersBuilding = Enters;
        public static void Unregister() { if (NpcBrain.EntersBuilding == Enters) NpcBrain.EntersBuilding = null; }

        static bool Enters(NpcBrain n, NpcSpot s) => n != null && s != null && GoesIn(n.Definition, s.id, n.Activity.activity);
    }
}
