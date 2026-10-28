using UnityEngine;

namespace Ashvale.Audio
{
    /// <summary>
    /// Every chapter's people babble in their own "language": the hero and Ashvale folk (I), the Sunscar desert (II),
    /// Saltreach fisherfolk and the Kittiwake's crew (III), the drowned crew of the galleon (IV), Vellmark city (V).
    /// A speaker always keeps the accent of the chapter they come from: Jory sounds like Saltreach wherever he is,
    /// and the hero always sounds like Ashvale.
    /// </summary>
    public static class VoiceAccent
    {
        public const int Ashvale = 1, Sunscar = 2, Saltreach = 3, Galleon = 4, Vellmark = 5, Count = 5;

        /// <summary>How one accent sounds: base pitch, how the syllable falls (or rises), its length, how bright the vowels are, breath and consonant click.</summary>
        public struct Shape { public float f0, fall, seconds, formantScale, breath, click, vibrato; public int lettersPerSyllable; }

        public static Shape Of(int accent)
        {
            switch (Mathf.Clamp(accent, 1, Count))
            {
                case Sunscar:   return new Shape { f0 = 118f, fall = 0.06f, seconds = 0.18f, formantScale = 0.9f, breath = 0.04f, click = 0.0f, vibrato = 0.06f, lettersPerSyllable = 3 };   // slow, drawn, a little nasal sing-song
                case Saltreach: return new Shape { f0 = 168f, fall = -0.10f, seconds = 0.10f, formantScale = 1.05f, breath = 0.12f, click = 0.08f, vibrato = 0f, lettersPerSyllable = 2 };  // clipped, rising, salty and breathy
                case Galleon:   return new Shape { f0 = 98f, fall = 0.18f, seconds = 0.22f, formantScale = 0.78f, breath = 0.1f, click = 0f, vibrato = 0.03f, lettersPerSyllable = 3 };      // hollow, low, falling away
                case Vellmark:  return new Shape { f0 = 150f, fall = 0.04f, seconds = 0.11f, formantScale = 1.12f, breath = 0.02f, click = 0.16f, vibrato = 0f, lettersPerSyllable = 2 };    // crisp city talk with hard consonants
                default:        return new Shape { f0 = 140f, fall = 0.12f, seconds = 0.13f, formantScale = 1.0f, breath = 0.03f, click = 0.04f, vibrato = 0f, lettersPerSyllable = 2 };    // Ashvale: warm and plain
            }
        }

        /// <summary>The accent of a speaker, by NPC id or display name. The hero is always Ashvale; unknown names speak the current chapter's tongue.</summary>
        public static int ForSpeaker(string idOrName)
        {
            if (string.IsNullOrEmpty(idOrName)) return Current();
            string s = idOrName.ToLowerInvariant();
            // the hero (any name) and the chapter I villagers
            var sess = World.GameSession.Current;
            if (sess != null && !string.IsNullOrEmpty(sess.HeroName) && (s == sess.HeroName.ToLowerInvariant() || s == "hero" || s.StartsWith("hero_"))) return Ashvale;
            if (s.StartsWith("npc_c5_") || s.StartsWith("npc_vm_") || s.Contains("vellmark")) return Vellmark;
            if (s.StartsWith("npc_c4_") || s == "ezra" || s.Contains("holloway") || s.Contains("chaplain") || s.Contains("captain's shade") || s.Contains("drowned")) return Galleon;
            if (s.StartsWith("npc_crew_") || s.StartsWith("npc_voy_") || s.StartsWith("npc_sr_") || s.Contains("saltreach") || s == "jory" || s == "nell" || s == "pim" || s == "tamsin" || s == "wick" || s == "hal" || s == "bram" || s.Contains("maren holt") || s.Contains("bosun") || s.Contains("edda") || s == "mate" || s == "npc_keeper" || s.Contains("tobias")) return Saltreach;   // Tobias Wren, Saltreach's lighthouse keeper
            if (s.StartsWith("npc_ss_") || s.StartsWith("npc_c2_") || s.Contains("sunscar") || s == "elder" || s == "keeper" || s == "kesh" || s == "goatherd" || s.Contains("moonbound") || s.Contains("sun-priest") || s.Contains("sunpriest")) return Sunscar;
            if (s.StartsWith("npc_") || s == "villager" || s.Contains("fennick") || s.Contains("aldric") || s.Contains("elowen") || s == "marta" || s == "lira" || s == "pell" || s == "talo" || s == "yara" || s == "elin" || s == "oshane") return Ashvale;
            return Current();
        }

        /// <summary>The chapter the save is in: what a stranger with no home chapter speaks.</summary>
        public static int Current()
        {
            var sess = World.GameSession.Current;
            return sess != null ? Mathf.Clamp(World.ChapterItems.Current(sess.Flags), 1, Count) : Ashvale;
        }

        public static int VowelIndex(char c)
        {
            switch (char.ToLowerInvariant(c))
            {
                case 'a': return 0;
                case 'e': return 1;
                case 'i': case 'y': return 2;
                case 'o': return 3;
                case 'u': case 'w': return 4;
                default: return c % 5;
            }
        }
    }
}
