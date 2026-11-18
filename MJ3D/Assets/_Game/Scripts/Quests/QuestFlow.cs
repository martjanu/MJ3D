using System.Collections.Generic;
using Ashvale.World;

namespace Ashvale.Quests
{
    /// <summary>
    /// The order quests come in. Every quest's <see cref="QuestDefinition.requires"/> (turned in first) and
    /// <see cref="QuestDefinition.requiresFlag"/> are enforced here for every way a quest can start (dialogue
    /// offers, entering an expedition), so the main quests of each chapter always follow one after another and
    /// side quests open up as the story reaches them.
    /// - Some quests follow on by themselves when the one before is handed in (nobody offers them).
    /// - Some are handed in by themselves as soon as they are complete (a boss falls, a place is found).
    /// - A quest started after its goal was already reached (the boss killed early) is complete at once.
    /// </summary>
    public static class QuestFlow
    {
        /// <summary>Handed in → this one starts on its own.</summary>
        public static readonly Dictionary<string, string> AutoNext = new Dictionary<string, string>
        {
            { "q_ch2_temple", "q_ch2_mummy_priest" },
            { "q_ch2_canyon", "q_ch2_giant_snake" },
        };

        /// <summary>No one to report to: done means handed in (<see cref="HeroQuests"/> hands them in the moment they
        /// complete). Chapter IV's three main quests are here too — Ezra has no hand-in talk, and before 2026-10-27 they
        /// stayed "complete" for good and paid nothing.</summary>
        public static readonly HashSet<string> SelfHandIn = new HashSet<string>
        {
            "q_ch2_mummy_priest", "q_ch2_giant_snake", "q_ch2_find_village", Ghost.HolyBomb.QuestId,
            Ghost.Seals.QuestId, Ghost.Escape.EscortQuest, Ghost.Escape.BoatQuest,
            Mountain.GreyspineStory.QuestManifest, Mountain.GreyspineStory.QuestMedallion,
            "q_ch8_jobtalk_1", "q_ch8_jobtalk_2", "q_ch8_jobtalk_3", "q_ch8_jobtalk_4", "q_ch8_jobtalk_5", "q_ch8_jobtalk_6", "q_ch8_jobtalk_7", "q_ch8_jobtalk_8",   // Chapter VIII: "go and speak with..." is done when you do
            Canopy.CanopyStory.QuestCamp, Canopy.CanopyStory.QuestIntroduce, Canopy.CanopyStory.QuestMeat, Canopy.CanopyStory.QuestNote, Canopy.CanopyStory.QuestGarrick, Canopy.CanopyStory.QuestBoats, Canopy.CanopyStory.QuestCharm, Canopy.CanopyStory.QuestNews, Canopy.CanopyStory.QuestEmber, Canopy.CanopyStory.QuestCouncil, Canopy.CanopyStory.QuestEvening,   // Chapter X: done = handed in
            Homecoming.HomecomingStory.QuestHome, Homecoming.HomecomingStory.QuestBelow, Homecoming.HomecomingStory.QuestEscape, Homecoming.HomecomingStory.QuestTraining,   // Chapter IX: done = handed in   // Chapter VIII: done the moment the list is complete / the medallion is in Wren's hands
        };

        public static bool CanStart(QuestDefinition d)
        {
            var s = GameSession.Current;
            if (d == null) return false;
            if (s == null) return true;
            if (!string.IsNullOrEmpty(d.requires) && s.Quests.StateOf(d.requires) != QuestState.TurnedIn) return false;
            if (!string.IsNullOrEmpty(d.requiresFlag) && !s.Flags.Has(d.requiresFlag)) return false;
            return true;
        }

        public static bool CanStart(string id) => CanStart(HeroQuests.Find(id));
    }
}
