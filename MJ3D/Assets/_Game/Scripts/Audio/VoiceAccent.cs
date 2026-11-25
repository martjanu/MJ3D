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

        /// <summary>The ten heroes' own voices (backlog 1, 2026-11-25): accents HeroBase … HeroBase + 9, one per
        /// <see cref="Player.HeroLooks"/> look. Look 0 speaks exactly as the hero always did (Ashvale's shape).
        /// Synth voices until the voice-over brings real ones.</summary>
        public const int HeroBase = 11;

        public static bool IsHero(int accent) => accent >= HeroBase && accent < HeroBase + Player.HeroLooks.Count;

        /// <summary>The voice of the hero in play.</summary>
        public static int Hero() => HeroBase + Player.HeroLooks.Current;

        static readonly Shape[] HeroShapes =
        {
            new Shape { f0 = 140f, fall = 0.12f, seconds = 0.13f, formantScale = 1.0f, breath = 0.03f, click = 0.04f, vibrato = 0f, lettersPerSyllable = 2 },     // 1: as always (Ashvale)
            new Shape { f0 = 112f, fall = 0.15f, seconds = 0.14f, formantScale = 0.92f, breath = 0.06f, click = 0.03f, vibrato = 0f, lettersPerSyllable = 2 },    // 2: low and husky
            new Shape { f0 = 150f, fall = 0.05f, seconds = 0.11f, formantScale = 1.06f, breath = 0.02f, click = 0.09f, vibrato = 0f, lettersPerSyllable = 2 },    // 3: bright and quick
            new Shape { f0 = 98f, fall = 0.10f, seconds = 0.16f, formantScale = 0.86f, breath = 0.04f, click = 0.02f, vibrato = 0.03f, lettersPerSyllable = 3 },  // 4: deep and slow
            new Shape { f0 = 126f, fall = -0.06f, seconds = 0.12f, formantScale = 0.97f, breath = 0.08f, click = 0.06f, vibrato = 0f, lettersPerSyllable = 2 },   // 5: lilting, a rise at the end
            new Shape { f0 = 205f, fall = 0.10f, seconds = 0.12f, formantScale = 1.14f, breath = 0.04f, click = 0.05f, vibrato = 0f, lettersPerSyllable = 2 },    // 6: warm and even
            new Shape { f0 = 240f, fall = -0.08f, seconds = 0.10f, formantScale = 1.2f, breath = 0.03f, click = 0.08f, vibrato = 0f, lettersPerSyllable = 2 },    // 7: high and lively
            new Shape { f0 = 222f, fall = 0.04f, seconds = 0.12f, formantScale = 1.17f, breath = 0.10f, click = 0.04f, vibrato = 0.02f, lettersPerSyllable = 2 }, // 8: soft and breathy
            new Shape { f0 = 190f, fall = 0.14f, seconds = 0.15f, formantScale = 1.1f, breath = 0.03f, click = 0.03f, vibrato = 0.04f, lettersPerSyllable = 3 },  // 9: low for a woman, rich
            new Shape { f0 = 232f, fall = 0.08f, seconds = 0.11f, formantScale = 1.22f, breath = 0.02f, click = 0.12f, vibrato = 0f, lettersPerSyllable = 2 },    // 10: crisp and clear
        };

        public static Shape Of(int accent)
        {
            if (IsHero(accent)) return HeroShapes[accent - HeroBase];
            switch (Mathf.Clamp(accent, 1, Count))
            {
                case Sunscar:   return new Shape { f0 = 118f, fall = 0.06f, seconds = 0.18f, formantScale = 0.9f, breath = 0.04f, click = 0.0f, vibrato = 0.06f, lettersPerSyllable = 3 };   // slow, drawn, a little nasal sing-song
                case Saltreach: return new Shape { f0 = 168f, fall = -0.10f, seconds = 0.10f, formantScale = 1.05f, breath = 0.12f, click = 0.08f, vibrato = 0f, lettersPerSyllable = 2 };  // clipped, rising, salty and breathy
                case Galleon:   return new Shape { f0 = 98f, fall = 0.18f, seconds = 0.22f, formantScale = 0.78f, breath = 0.1f, click = 0f, vibrato = 0.03f, lettersPerSyllable = 3 };      // hollow, low, falling away
                case Vellmark:  return new Shape { f0 = 150f, fall = 0.04f, seconds = 0.11f, formantScale = 1.12f, breath = 0.02f, click = 0.16f, vibrato = 0f, lettersPerSyllable = 2 };    // crisp city talk with hard consonants
                default:        return new Shape { f0 = 140f, fall = 0.12f, seconds = 0.13f, formantScale = 1.0f, breath = 0.03f, click = 0.04f, vibrato = 0f, lettersPerSyllable = 2 };    // Ashvale: warm and plain
            }
        }

        /// <summary>The accent of a speaker, by NPC id or display name. The hero speaks in the chosen hero's own voice (<see cref="Hero"/>); unknown names speak the current chapter's tongue.</summary>
        public static int ForSpeaker(string idOrName)
        {
            if (string.IsNullOrEmpty(idOrName)) return Current();
            string s = idOrName.ToLowerInvariant();
            // the hero (any name) and the chapter I villagers
            var sess = World.GameSession.Current;
            if (sess != null && !string.IsNullOrEmpty(sess.HeroName) && (s == sess.HeroName.ToLowerInvariant() || s == "hero" || s.StartsWith("hero_"))) return Hero();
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
