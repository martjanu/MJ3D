using System.Collections.Generic;

namespace Ashvale.Dialogue
{
    /// <summary>Named booleans the story remembers (registered at the guild, met someone, heard a rumour). Saved.</summary>
    public class StoryFlags
    {
        public const string Registered = "guild_registered";
        public const string MetBrannoc = "met_brannoc";
        public const string Intro = "intro_done";
        public const string ChapterDone = "chapter1_done";

        readonly HashSet<string> flags = new HashSet<string>();

        public bool Has(string flag) => !string.IsNullOrEmpty(flag) && flags.Contains(flag);

        public void Set(string flag, bool on)
        {
            if (string.IsNullOrEmpty(flag)) return;
            if (on) flags.Add(flag); else flags.Remove(flag);
        }

        public List<string> ToList() { var l = new List<string>(flags); l.Sort(); return l; }

        public void Restore(IEnumerable<string> list)
        {
            flags.Clear();
            if (list != null) foreach (var f in list) if (!string.IsNullOrEmpty(f)) flags.Add(f);
        }
    }
}
