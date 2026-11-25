namespace Ashvale.World
{
    /// <summary>
    /// The hero's epithet (2026-10-31): one word he signs into the Vellmark guild's ledger (Chapter V), the way the Three
    /// are known as the Traveller, the Shadow and the Sword. "the" is always added ("Wolf" → "the Wolf"), and it never
    /// changes. The save keeps the word alone (<see cref="Save.SaveData.heroEpithet"/>); a save already past the guild
    /// without one reads <see cref="DefaultWord"/>. Lines name it with the tokens {epithet} ("the Wolf") and {Epithet}
    /// ("The Wolf", to open a sentence).
    /// </summary>
    public static class HeroEpithet
    {
        public const string DefaultWord = "Fourth";
        public const int MinLength = 3, MaxLength = 12;
        public const string LowerToken = "{epithet}", UpperToken = "{Epithet}";

        /// <summary>The word now: the one signed, or the default (also before the guild, so a line never shows a bare token).</summary>
        public static string Word
        {
            get
            {
                var s = GameSession.Current;
                return s != null && !string.IsNullOrEmpty(s.Epithet) ? s.Epithet : DefaultWord;
            }
        }

        /// <summary>"the Wolf", for the middle of a sentence.</summary>
        public static string Lower => "the " + Word;
        /// <summary>"The Wolf", to open a sentence.</summary>
        public static string Upper => "The " + Word;

        /// <summary>Has the hero signed the ledger yet?</summary>
        public static bool Chosen => GameSession.Current != null && !string.IsNullOrEmpty(GameSession.Current.Epithet);

        /// <summary>A line's epithet tokens filled in.</summary>
        /// <summary>(The hero's pronoun tokens, {he} {him} {his}…, are filled here too: <see cref="HeroPronouns"/>.)</summary>
        public static string Fill(string text) => Fill(HeroPronouns.Fill(text), Word);

        public static string Fill(string text, string word)
        {
            if (string.IsNullOrEmpty(text) || text.IndexOf('{') < 0) return text;
            return text.Replace(LowerToken, "the " + word).Replace(UpperToken, "The " + word);
        }

        /// <summary>A save's word: as signed; empty before the guild; <see cref="DefaultWord"/> for a save already past it
        /// (signed before the ledger existed, or in a later chapter).</summary>
        public static string FromSave(string saved, bool pastGuild)
        {
            string w = Normalize(saved);
            return w.Length > 0 ? w : pastGuild ? DefaultWord : "";
        }

        /// <summary>The word as the ledger writes it: trimmed, a leading "the" dropped, first letter capital, the rest small.</summary>
        public static string Normalize(string raw)
        {
            string w = (raw ?? "").Trim();
            if (w.StartsWith("the ", System.StringComparison.OrdinalIgnoreCase)) w = w.Substring(4).Trim();
            if (w.Length == 0) return w;
            return char.ToUpperInvariant(w[0]) + w.Substring(1).ToLowerInvariant();
        }

        /// <summary>Why the clerk won't write this word (null = fine). <paramref name="word"/> is the normalized word.</summary>
        public static string Check(string raw, out string word)
        {
            word = Normalize(raw);
            if (word.Length == 0) return "Write a word first.";
            foreach (char c in word)
                if (!((c >= 'A' && c <= 'Z') || (c >= 'a' && c <= 'z'))) return "One word, letters A–Z only.";
            if (word.Length < MinLength) return "At least " + MinLength + " letters.";
            if (word.Length > MaxLength) return "At most " + MaxLength + " letters.";
            string lower = word.ToLowerInvariant();
            if (lower == "the") return "Just the word. The clerk writes the \"the\".";
            foreach (var t in Taken) if (lower == t) return "That one's already on a poster.";
            if (IsBlocked(lower)) return "The clerk won't write that.";
            return null;
        }

        // the Three's own names (both spellings the game uses)
        static readonly string[] Taken = { "traveller", "traveler", "shadow", "sword" };

        // words refused outright (whole word only, so "Scunthorpe"-style names aren't caught by accident)
        static readonly string[] BlockedWords =
        {
            "ass", "arse", "anal", "anus", "cum", "fag", "gay", "hoe", "jizz", "nazi", "piss", "poo", "poop", "porn",
            "rape", "rapist", "semen", "sex", "slut", "tit", "tits", "twat", "wank", "whore", "pussy", "penis",
            "vagina", "dildo", "boob", "boobs", "butt", "crap", "damn", "hitler", "retard", "spaz", "coon", "kike",
            "spic", "chink", "gook", "wop", "dyke", "tranny", "homo", "negro", "paki", "pedo", "incest", "molester",
            "bastard", "bitch", "bollock", "bollocks", "prick", "knob", "bellend", "wanker", "tosser", "skank",
            "cock", "cocks", "dick", "dicks", "dickhead",
        };

        // roots refused anywhere in the word (long and unambiguous enough not to catch real names)
        static readonly string[] BlockedRoots =
        {
            "fuck", "shit", "cunt", "nigg", "faggot", "asshole", "arsehole", "motherf", "cocksuck",
            "bitch", "whore", "slut", "rapist", "pedophil", "paedo", "retard", "wank", "jizz", "dildo", "porn",
        };

        static bool IsBlocked(string lower)
        {
            foreach (var w in BlockedWords) if (lower == w) return true;
            foreach (var r in BlockedRoots) if (lower.Contains(r)) return true;
            return false;
        }
    }
}
