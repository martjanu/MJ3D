using System.Collections.Generic;
using Ashvale.Save;
using Ashvale.World;

namespace Ashvale.Throne
{
    /// <summary>
    /// The end of the save (design part 6; build plan §14). Right after Ezra dies, before the epilogue, the game saves one
    /// last time: that save holds Gravesong and the crown, and loading it replays the epilogue. From then on nothing more
    /// is saved ("The story is over"). After the credits the same slot gets <see cref="ThroneStory.GameComplete"/> and
    /// nothing else changes, so the slot reads "The End". To play on, the player loads an older save.
    /// </summary>
    public static class GameEnd
    {
        public const string Blocked = "The story is over. Your game was saved before the epilogue.";

        /// <summary>Why saving is refused at the end of the story (null: not the end yet).</summary>
        public static string SaveBlockedReason(ICollection<string> flags)
        {
            if (flags == null) return null;
            if (flags.Contains(ThroneStory.EpilogueSaved) || flags.Contains(ThroneStory.GameComplete)) return Blocked;
            return null;
        }

        /// <summary>The slot is a finished game ("The End" on the title, the cliff for a backdrop).</summary>
        public static bool IsComplete(ICollection<string> flags) => flags != null && flags.Contains(ThroneStory.GameComplete);

        /// <summary>The pre-epilogue save: the flag set, then the slot written past every block. Never in the gallery or a
        /// test scene.</summary>
        public static bool SaveBeforeEpilogue()
        {
            var s = GameSession.Current;
            if (s == null) return false;
            s.Flags.Set(ThroneStory.EpilogueSaved, true);
            return s.SaveAtChapterEnd();
        }

        /// <summary>The flag added to a save's data, nothing else touched (pure: tested).</summary>
        public static bool MarkComplete(SaveData data)
        {
            if (data == null) return false;
            if (data.flags == null) data.flags = new List<string>();
            if (data.flags.Contains(ThroneStory.GameComplete)) return false;
            data.flags.Add(ThroneStory.GameComplete);
            return true;
        }

        /// <summary>After the credits: the active slot's own file read back, marked complete, written again — only when it
        /// is this game's pre-epilogue save. Never in the gallery or a test scene.</summary>
        public static bool MarkSlotComplete()
        {
            var s = GameSession.Current;
            if (s == null || Cinematics.CutsceneGallery.Testing || GameSession.StartedInScene) return false;
            var data = SaveSystem.Read();
            if (data == null || data.flags == null || !data.flags.Contains(ThroneStory.EpilogueSaved)) return false;
            if (!MarkComplete(data)) return true;
            s.Flags.Set(ThroneStory.GameComplete, true);
            return SaveSystem.Write(data);
        }
    }
}
