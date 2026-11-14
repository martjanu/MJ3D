using UnityEngine;

namespace Ashvale.Wildwood
{
    /// <summary>
    /// What the search level's stars mean in Chapter VII since 2026-11-10 (the user, after playing it: at five stars he
    /// could still travel calmly; backlog 70). Plain numbers by whole stars, 0–5 (tests). The more stars:
    /// <list type="bullet">
    /// <item>the more searchers are out, and the harder they hit and the more they take;</item>
    /// <item>the parties change: archers from two stars, runners (as fast as he is) and more hounds from three;</item>
    /// <item>from three stars they know roughly where he is, however well he hid: word of him gets round, closer and
    /// more often with every star;</item>
    /// <item>a hunter who lost sight of him keeps looking longer, and the search spreads wider;</item>
    /// <item>the level falls more slowly; at five it doesn't fall while he's on the move at all.</item>
    /// </list>
    /// Chapter IX's roads run on the same systems with the older numbers (<see cref="On"/> is false there).
    /// </summary>
    public static class StarTiers
    {
        public const int MaxSearchers = 12;
        static readonly int[] searchers = { 0, 2, 4, 6, 9, 12 };
        static readonly float[] strength = { 1f, 1f, 1.1f, 1.25f, 1.4f, 1.6f };
        static readonly float[] loseTrack = { 7f, 9f, 12f, 16f, 22f, 30f };
        static readonly float[] searchRadius = { 28f, 28f, 32f, 38f, 46f, 56f };
        static readonly float[] wordEvery = { 0f, 0f, 0f, 20f, 10f, 5f };
        static readonly float[] wordError = { 0f, 0f, 0f, 14f, 7f, 2f };
        static readonly float[] fallShare = { 1f, 1f, 1f, 0.7f, 0.45f, 0.25f };

        // ---- the search zone (the user, 2026-11-14: "at no stars everyone walks their own ways; at one star there are a
        // few more of them round me, they only guess that side; with every star more of them guess where I am and come
        // that way, even one at the far end of the map: not attacking, just moving toward my spot; at four they know
        // quite exactly, at five everyone knows"; his choices: wide at first, the zone follows by the stars, the people
        // drawn from the whole region)
        static readonly float[] zoneRadius = { 0f, 150f, 100f, 60f, 30f, 10f };
        static readonly float[] zoneShare = { 0f, 0.15f, 0.30f, 0.50f, 0.75f, 1f };
        static readonly float[] zoneEvery = { 0f, 60f, 40f, 20f, 10f, 5f };
        /// <summary>How wide the circle is that the hunt believes he is somewhere inside (m; 0 = they have no idea).</summary>
        public static float ZoneRadius(int stars) => zoneRadius[I(stars)];
        /// <summary>The share of the region's own people (not its posted guards) who leave their rounds and make for the circle.</summary>
        public static float ZoneShare(int stars) => zoneShare[I(stars)];
        /// <summary>How often the circle moves after him (seconds).</summary>
        public static float ZoneEvery(int stars) => zoneEvery[I(stars)];

        /// <summary>These tiers apply (Chapter VII); Chapter IX keeps the search as it was built.</summary>
        public static bool On => !WildwoodStory.Ch9;

        // ---- the moon (the user, 2026-11-12: "at night it must be pitch black unless the moon is full")
        /// <summary>The moon is full one night in this many.</summary>
        public const int MoonCycle = 6;
        /// <summary>The night that began on this day (its evening; after midnight the clock's day has moved on, so the
        /// hour is needed too) has a full moon (plain rule, for the tests).</summary>
        public static bool FullMoonNight(int day, float hour)
        {
            int night = hour < 12f ? day - 1 : day;
            return ((night % MoonCycle) + MoonCycle) % MoonCycle == MoonCycle - 2;
        }
        /// <summary>How much of the full moon's light there is at an hour of its night, 0..1 (plain rule, for the tests):
        /// it rises through the evening (19:00 to 20:30) and stays until the day has come: the sun's own light takes
        /// over from it (the user, 2026-11-13: "when the full moon is down it's dark at once, as if someone switched
        /// the light off": it went out at 06:00, before the sun was up).</summary>
        public static float MoonStrength(int day, float hour)
        {
            if (!FullMoonNight(day, hour)) return 0f;
            if (hour >= 12f) return Mathf.Clamp01((hour - 19f) / 1.5f);
            return Mathf.Clamp01((MoonGone - hour) / 1.5f);
        }
        /// <summary>The hour by which the full moon's light is gone (well into the morning's daylight).</summary>
        public const float MoonGone = 9.5f;

        /// <summary>How far a hunter sees on a full-moon night, as a share of his daylight sight (the black nights: <see cref="Stealth.NightShare"/>).</summary>
        public const float FullMoonSight = 0.75f;
        /// <summary>Chapter VII: the stars cross into the next region whole (the user, 2026-11-10: "you may go on, only
        /// the stars go with you"; before that half of them came along). Running for the next region shakes nobody off.</summary>
        public const float RegionKeep = 1f;

        static int I(int stars) => Mathf.Clamp(stars, 0, 5);

        public static int Searchers(int stars) => searchers[I(stars)];
        /// <summary>A hunter's damage, and a searcher's health, against the kind's own numbers.</summary>
        public static float Strength(int stars) => strength[I(stars)];
        /// <summary>How long a hunter who lost sight of him keeps after him before he gives up (seconds).</summary>
        public static float LoseTrack(int stars) => loseTrack[I(stars)];
        /// <summary>How far round the last known place the searchers comb (m).</summary>
        public static float SearchRadius(int stars) => searchRadius[I(stars)];
        /// <summary>Word of where he is reaches the searchers this often (seconds; 0 = never: they only know where he was
        /// last seen), and how far off it is (m).</summary>
        public static float WordEvery(int stars) => wordEvery[I(stars)];
        public static float WordError(int stars) => wordError[I(stars)];
        /// <summary>The share of the usual fall rate; at five stars nothing falls while he moves.</summary>
        public static float FallShare(int stars) => fallShare[I(stars)];
        public static bool FallsOnTheMove(int stars) => stars < 5;

        /// <summary>Who comes in a search party, by region, by turn and by stars.</summary>
        public static HunterKind[] Party(int region, int index, int stars)
        {
            bool archers = stars >= 2, fast = stars >= 3, all = stars >= 5;
            switch (region)
            {
                case WildwoodStory.Road:
                    switch (index % (fast ? 4 : 2))
                    {
                        case 0: return archers ? new[] { HunterKind.Guard, HunterKind.Archer } : new[] { HunterKind.Guard, HunterKind.Volunteer };
                        case 1: return all ? new[] { HunterKind.Guard, HunterKind.Guard, HunterKind.Archer } : new[] { HunterKind.Volunteer, HunterKind.Volunteer };
                        case 2: return new[] { HunterKind.Runner, HunterKind.Runner };
                        default: return new[] { HunterKind.Tracker, HunterKind.Hound };
                    }
                case WildwoodStory.Pines:
                    switch (index % (fast ? 4 : 2))
                    {
                        case 0: return new[] { HunterKind.Adventurer, HunterKind.Archer };
                        case 1: return archers ? new[] { HunterKind.Adventurer, HunterKind.Archer, HunterKind.Archer } : new[] { HunterKind.Adventurer, HunterKind.Volunteer };
                        case 2: return new[] { HunterKind.Runner, HunterKind.Runner };
                        default: return all ? new[] { HunterKind.Tracker, HunterKind.Hound, HunterKind.Hound } : new[] { HunterKind.Tracker, HunterKind.Hound };
                    }
                case WildwoodStory.Marsh:
                    switch (index % (fast ? 3 : 2))
                    {
                        case 0: return new[] { HunterKind.Tracker, HunterKind.Hound };
                        case 1: return archers ? new[] { HunterKind.Tracker, HunterKind.Archer } : new[] { HunterKind.Tracker, HunterKind.Hound };
                        default: return all ? new[] { HunterKind.Runner, HunterKind.Hound, HunterKind.Hound } : new[] { HunterKind.Runner, HunterKind.Hound };
                    }
                default:
                    switch (index % (fast ? 4 : 3))
                    {
                        case 0: return new[] { HunterKind.Tracker, HunterKind.Hound };
                        case 1: return new[] { HunterKind.Adventurer, HunterKind.Archer };
                        case 2: return archers ? new[] { HunterKind.Adventurer, HunterKind.Archer, HunterKind.Archer } : new[] { HunterKind.Adventurer, HunterKind.Archer };
                        default: return new[] { HunterKind.Runner, HunterKind.Runner, HunterKind.Hound };
                    }
            }
        }
    }
}
