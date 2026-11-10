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

        /// <summary>These tiers apply (Chapter VII); Chapter IX keeps the search as it was built.</summary>
        public static bool On => !WildwoodStory.Ch9;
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
