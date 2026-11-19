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

        /// <summary>A flag was just turned on in play (not by loading a save): achievements listen.</summary>
        public static event System.Action<string> Raised;

        [UnityEngine.RuntimeInitializeOnLoadMethod(UnityEngine.RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => Raised = null;

        public bool Has(string flag) => !string.IsNullOrEmpty(flag) && flags.Contains(flag);

        public void Set(string flag, bool on)
        {
            if (string.IsNullOrEmpty(flag)) return;
            if (on) { if (flags.Add(flag)) Raised?.Invoke(flag); }
            else flags.Remove(flag);
        }

        /// <summary>A small whole number kept with the flags (saved with them as "key#value").</summary>
        public int Number(string key, int fallback = 0)
        {
            string pre = key + "#";
            foreach (var f in flags) if (f.StartsWith(pre) && int.TryParse(f.Substring(pre.Length), out int v)) return v;
            return fallback;
        }

        public bool HasNumber(string key) { string pre = key + "#"; foreach (var f in flags) if (f.StartsWith(pre)) return true; return false; }

        public void SetNumber(string key, int value)
        {
            string pre = key + "#";
            flags.RemoveWhere(f => f.StartsWith(pre));
            flags.Add(pre + value);
        }

        public List<string> ToList() { var l = new List<string>(flags); l.Sort(); return l; }

        /// <summary>The flags (and numbers, "key#value") whose name starts with one of these.</summary>
        public List<string> Starting(params string[] prefixes)
        {
            var l = new List<string>();
            foreach (var f in flags) foreach (var p in prefixes) if (f.StartsWith(p)) { l.Add(f); break; }
            return l;
        }

        public void Restore(IEnumerable<string> list)
        {
            flags.Clear();
            if (list != null) foreach (var f in list) if (!string.IsNullOrEmpty(f)) flags.Add(f);
        }
    }
}
