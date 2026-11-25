using System.Text;

namespace Ashvale.World
{
    /// <summary>
    /// The hero's pronouns (backlog 1, 2026-11-25): the hero can be a man or a woman (<see cref="Player.HeroLooks"/>), so
    /// every line that speaks of the hero in the third person writes a token, filled here wherever {name} and {epithet}
    /// are filled (<see cref="HeroEpithet.Fill(string)"/> calls this):
    /// <list type="bullet">
    /// <item>{he} {him} {his} {hers} {himself}: she, her, her, hers, herself;</item>
    /// <item>{man} {men}... the nouns in <see cref="Pairs"/>: {man} woman, {lad} lass, {boy} girl, {son} daughter,
    /// {sir} ma'am, {brother} sister, {mister} mistress, {fellow} woman, {king} queen, {lord} lady;</item>
    /// <item>a capital first letter gives a capital ({He}, {His}, {Lad}); all capitals shout ({HIM} → HIM / HER).</item>
    /// </list>
    /// Only the hero's lines use them; anyone else keeps plain he/she. Unknown {tokens} are left as they are.
    /// </summary>
    public static class HeroPronouns
    {
        // the token (the man's word) → the woman's word; {his} is the determiner ("{his} sword"), {hers} the pronoun on its own
        static readonly string[,] Pairs =
        {
            { "he", "she" }, { "him", "her" }, { "his", "her" }, { "hers", "hers" }, { "himself", "herself" },
            { "man", "woman" }, { "lad", "lass" }, { "boy", "girl" }, { "son", "daughter" }, { "sir", "ma'am" },
            { "brother", "sister" }, { "mister", "mistress" }, { "fellow", "woman" }, { "king", "queen" }, { "lord", "lady" },
            { "men", "women" }, { "lads", "lasses" }, { "boys", "girls" }, { "sons", "daughters" }, { "husband", "wife" },
            { "father", "mother" }, { "nephew", "niece" }, { "grandson", "granddaughter" }, { "gentleman", "lady" },
        };

        /// <summary>The hero's word for a token key ("he" → "he" or "she"), or null when it isn't one. {hers} reads "his" for a man.</summary>
        public static string Word(string key, bool female)
        {
            if (string.IsNullOrEmpty(key)) return null;
            string k = key.ToLowerInvariant();
            for (int i = 0; i < Pairs.GetLength(0); i++)
                if (Pairs[i, 0] == k)
                {
                    string w = female ? Pairs[i, 1] : (k == "hers" ? "his" : Pairs[i, 0]);
                    if (key.Length > 1 && key == key.ToUpperInvariant()) return w.ToUpperInvariant();   // {HIM}: shouted
                    return char.IsUpper(key[0]) ? char.ToUpperInvariant(w[0]) + w.Substring(1) : w;
                }
            return null;
        }

        /// <summary>Is the hero in play a woman?</summary>
        public static bool Female => Player.HeroLooks.IsFemale(Player.HeroLooks.Current);

        public static string Fill(string text) => Fill(text, Female);

        /// <summary>The line with every pronoun token filled for a man or a woman.</summary>
        public static string Fill(string text, bool female)
        {
            if (string.IsNullOrEmpty(text) || text.IndexOf('{') < 0) return text;
            StringBuilder sb = null; int last = 0;
            for (int i = 0; i < text.Length; i++)
            {
                if (text[i] != '{') continue;
                int end = text.IndexOf('}', i + 1);
                if (end < 0) break;
                string w = Word(text.Substring(i + 1, end - i - 1), female);
                if (w == null) continue;
                sb ??= new StringBuilder(text.Length + 8);
                sb.Append(text, last, i - last).Append(w);
                last = end + 1; i = end;
            }
            if (sb == null) return text;
            sb.Append(text, last, text.Length - last);
            return sb.ToString();
        }
    }
}
