namespace Ashvale.Ghost
{
    /// <summary>
    /// Chapter IV's main quest: the four seals on the pillars of the Chained Hall, each broken by a relic of the
    /// galleon's old crew. The Bosun's Whistle is in the pocket of the Kittiwake's survivor (or on his body); the
    /// Captain's Compass lies with the lich, the Chaplain's Rosary under the great ghost, the Gunner's Flint in the
    /// chapel puzzle.
    /// </summary>
    public static class Seals
    {
        public const string QuestId = "q_c4_four_seals";
        public const string HallSeenFlag = "c4_hall_seen";
        public const string WhistleTakenFlag = "c4_whistle_taken";
        /// <summary>Set for a moment while the crewmate comes over to offer the whistle (the dialogue's entry), and once he has.</summary>
        public const string WhistleOfferFlag = "c4_whistle_offer", WhistleOfferedFlag = "c4_whistle_offered";

        public struct Seal
        {
            public string key, relicId, relicName, pillarName;
            public UnityEngine.Color glow;
            public string Flag => "c4_seal_" + key;
        }

        public static readonly Seal[] All =
        {
            new Seal { key = "bosun", relicId = "item_bosun_whistle", relicName = "Bosun's Whistle", pillarName = "Bosun's Seal", glow = new UnityEngine.Color(0.75f, 0.85f, 0.95f) },
            new Seal { key = "captain", relicId = "item_captain_compass", relicName = "Captain's Compass", pillarName = "Captain's Seal", glow = new UnityEngine.Color(1f, 0.8f, 0.4f) },
            new Seal { key = "chaplain", relicId = "item_chaplain_rosary", relicName = "Chaplain's Rosary", pillarName = "Chaplain's Seal", glow = new UnityEngine.Color(0.85f, 0.95f, 0.85f) },
            new Seal { key = "gunner", relicId = "item_gunner_flint", relicName = "Gunner's Flint", pillarName = "Gunner's Seal", glow = new UnityEngine.Color(1f, 0.45f, 0.3f) },
        };

        /// <summary>How much of the galleon's fog has lifted: a quarter for every seal broken, all of it at four.</summary>
        public static float FogLifted => Broken() / (float)All.Length;

        public static int Broken()
        {
            var s = World.GameSession.Current;
            if (s == null) return 0;
            int n = 0;
            foreach (var x in All) if (s.Flags.Has(x.Flag)) n++;
            return n;
        }
    }
}
