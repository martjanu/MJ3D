namespace Ashvale.Assault
{
    /// <summary>
    /// The night of the assault as four missions over the same twenty minutes (design §4): played in the order Nyx,
    /// Ezra, Vaelor, the hero; after each one time goes back to the split and the next begins. Finished missions are
    /// kept in the save (one flag each), so a game quit half way resumes at the start of the first one not done.
    /// </summary>
    public static class AssaultNight
    {
        public static readonly PartyMember[] Order = { PartyMember.Nyx, PartyMember.Ezra, PartyMember.Vaelor, PartyMember.Hero };

        public static string DoneFlag(PartyMember m) => m == PartyMember.Nyx ? AssaultStory.MissionNyx
                                                      : m == PartyMember.Ezra ? AssaultStory.MissionEzra
                                                      : m == PartyMember.Vaelor ? AssaultStory.MissionVaelor : AssaultStory.MissionHero;

        /// <summary>The next mission to play (null: all four done), by the flags <paramref name="has"/> answers for.</summary>
        public static PartyMember? Next(System.Func<string, bool> has)
        {
            foreach (var m in Order) if (has == null || !has(DoneFlag(m))) return m;
            return null;
        }

        public static PartyMember? Next() => Next(AssaultStory.Has);

        /// <summary>How many of the four are done.</summary>
        public static int DoneCount(System.Func<string, bool> has)
        {
            int n = 0;
            foreach (var m in Order) if (has != null && has(DoneFlag(m))) n++;
            return n;
        }

        /// <summary>The card before a mission: the name and the goal.</summary>
        public static string Goal(PartyMember m)
        {
            switch (m)
            {
                case PartyMember.Nyx: return "Over the Harbour Wall. Silence the bell before Ezra strikes.";
                case PartyMember.Ezra: return "Break the Water Gate. Hold it, then cut your way to the Iron Gate.";
                case PartyMember.Vaelor: return "Fold across the rooftops. Break the Iron Gate's ward.";
                default: return "Through the sewers, under the wall. Open the Iron Gate.";
            }
        }

        /// <summary>The line as time runs back to the split (the first mission has none: it is the split).</summary>
        public static string RewindLine(int alreadyDone) => alreadyDone <= 0 ? null : "Earlier that evening…";
    }
}
