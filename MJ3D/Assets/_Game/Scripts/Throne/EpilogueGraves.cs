using System.Collections.Generic;

namespace Ashvale.Throne
{
    /// <summary>
    /// Who has a named grave in the cemetery (design: "The graves"): Chapter X's dead (Dora, Tomas, Agna, Merrow); the
    /// Water Gate leader, who died holding the gate (the rebel chosen in X: Aldren, Fenn or Bram; Aldren in a save without
    /// one); the crewmate's empty grave (only ashes were left). Ezra's and Vaelor's stand apart, side by side, at the end.
    /// Pure (tested).
    /// </summary>
    public static class EpilogueGraves
    {
        public struct Grave { public string name, line; public bool empty; }

        /// <summary>The Water Gate leader's name from X's choice (flags as in <see cref="Canopy.CanopyStory"/>).</summary>
        public static string GateLeader(System.Func<string, bool> has)
        {
            if (has != null && has(Canopy.CanopyStory.GateFenn)) return "Old Fenn Rusk";
            if (has != null && has(Canopy.CanopyStory.GateBram)) return "Bram Coldwater";
            return "Aldren Voss";
        }

        /// <summary>The named graves among the many, in the order the two walk past them.</summary>
        public static List<Grave> Named(System.Func<string, bool> has, string crewmate)
        {
            return new List<Grave>
            {
                new Grave { name = "Dora Quell", line = "The camp's heart" },
                new Grave { name = "Tomas", line = "Fell at the camp" },
                new Grave { name = "Agna", line = "Fell at the camp" },
                new Grave { name = "Merrow", line = "Fell at the camp" },
                new Grave { name = GateLeader(has), line = "Held the Water Gate" },
                new Grave { name = string.IsNullOrEmpty(crewmate) ? "Jory" : crewmate, line = "Clerk of the Archives. He knocked.", empty = true },
            };
        }

        public static readonly Grave Ezra = new Grave { name = "Ezra Holloway", line = "The Sword" };
        public static readonly Grave Vaelor = new Grave { name = "Vaelor Morne", line = "The Traveller" };
    }
}
