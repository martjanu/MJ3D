using System;
using Ashvale.AI;

namespace Ashvale.Wildwood
{
    /// <summary>Who is out in the Wildwood (the design's four kinds, the trackers' dogs, and peaceful travellers).
    /// Append only (saved in scene markers).</summary>
    public enum HunterKind { Adventurer, Archer, Volunteer, Guard, Tracker, Hound, Traveller,
        // the Wildwood's animals (step C9): not hunters; they attack anyone (WildAnimal)
        Wolf, Bear, Boar, Snake, Spider,
        // Chapter IX: the government's army (the flight home)
        Soldier, ArmyArcher, BattleMage,
        // Chapter VII's stars (2026-11-10): a light, fast bounty hunter who runs as fast as the hero does
        Runner,
        // Chapter VII's food (2026-11-10): a deer; it runs from everyone, and is hunted for its meat
        Deer }

    /// <summary>One kind's enemy and how it hunts.</summary>
    [Serializable]
    public class HunterSpec
    {
        public HunterKind kind;
        public EnemyDefinition def;
        /// <summary>How far it sees in full daylight.</summary>
        public float sight = 18f;
        /// <summary>Carries a torch at night.</summary>
        public bool torch = true;
        /// <summary>A dog: smells the hero close by (cover doesn't hide him) and follows his trail.</summary>
        public bool nose;
        /// <summary>A volunteer: doesn't fight when he spots the hero; runs off shouting for the others.</summary>
        public bool caller;
        /// <summary>A peaceful traveller (a merchant, a carter): never fights; killing one costs stars.</summary>
        public bool peaceful;
        public int knockoutXp = 30;
        /// <summary>An animal (wolf, bear, boar, snake, spider): no eyes for the hunt, it attacks anyone near.</summary>
        public bool animal;
    }

    /// <summary>
    /// Which kinds make up a search party in each region (plain rules, tested): the road has the watch and the villages'
    /// volunteers, the pines the adventurers, the marsh the trackers with their dogs, the old wood a mix.
    /// </summary>
    public static class SearchParties
    {
        /// <summary>At this many stars a pair is posted to watch the way out of the region; they go when the stars are
        /// back down to <see cref="ExitWatchUntil"/> (balance, 2026-10-29: a hunted man doesn't just walk off the map).</summary>
        public const int ExitWatchFrom = 4, ExitWatchUntil = 2;
        public static HunterKind[] ExitWatch(int region) => WildwoodStory.Ch9 ? ExitWatchNine(region)
            : region == WildwoodStory.Road ? new[] { HunterKind.Guard, HunterKind.Guard } : new[] { HunterKind.Adventurer, HunterKind.Archer };

        /// <summary>Chapter IX: the road wardens watch the way to Ashvale; in the flight the army holds the way out.</summary>
        public static HunterKind[] ExitWatchNine(int region) => region < Homecoming.HomecomingStory.Woods
            ? new[] { HunterKind.Guard, HunterKind.Guard } : new[] { HunterKind.Soldier, HunterKind.ArmyArcher };

        public static HunterKind[] Party(int region, int index) => WildwoodStory.Ch9 ? PartyNine(region, index) : PartySeven(region, index);

        /// <summary>The party for these stars (Chapter VII's tiers: <see cref="StarTiers"/>; Chapter IX's as they were).</summary>
        public static HunterKind[] Party(int region, int index, int stars) => StarTiers.On ? StarTiers.Party(region, index, stars) : Party(region, index);

        /// <summary>Chapter IX's parties: wardens and volunteers in the meadows, wardens and bounty hunters among the empty
        /// farms; in the flight the army's squads, the trackers with their dogs, and the bounty hunters after the price.</summary>
        public static HunterKind[] PartyNine(int region, int index)
        {
            switch (region)
            {
                case Homecoming.HomecomingStory.Meadows:
                    return index % 2 == 0 ? new[] { HunterKind.Guard, HunterKind.Volunteer } : new[] { HunterKind.Volunteer, HunterKind.Volunteer };
                case Homecoming.HomecomingStory.Farmsteads:
                    return index % 2 == 0 ? new[] { HunterKind.Guard, HunterKind.Guard } : new[] { HunterKind.Adventurer, HunterKind.Archer };
                default:
                    switch (index % 4)
                    {
                        case 0: return new[] { HunterKind.Soldier, HunterKind.Soldier, HunterKind.ArmyArcher };
                        case 1: return new[] { HunterKind.Tracker, HunterKind.Hound };
                        case 2: return new[] { HunterKind.BattleMage, HunterKind.Soldier };
                        default: return new[] { HunterKind.Adventurer, HunterKind.Archer };
                    }
            }
        }

        static HunterKind[] PartySeven(int region, int index)
        {
            switch (region)
            {
                case WildwoodStory.Road:
                    return index % 2 == 0 ? new[] { HunterKind.Guard, HunterKind.Volunteer } : new[] { HunterKind.Volunteer, HunterKind.Volunteer };
                case WildwoodStory.Pines:
                    return index % 2 == 0 ? new[] { HunterKind.Adventurer, HunterKind.Archer } : new[] { HunterKind.Adventurer, HunterKind.Volunteer };
                case WildwoodStory.Marsh:
                    return new[] { HunterKind.Tracker, HunterKind.Hound };
                default:
                    return index % 3 == 0 ? new[] { HunterKind.Tracker, HunterKind.Hound } : new[] { HunterKind.Adventurer, HunterKind.Archer };
            }
        }

        /// <summary>The day is busy, the night quiet: share of the stars' searchers out at this hour.</summary>
        public static float HourShare(float hour) => UnityEngine.Mathf.Lerp(0.6f, 1f, (Stealth.Daylight(hour) - Stealth.NightShare) / (1f - Stealth.NightShare));

        /// <summary>Searchers wanted now: the stars' count, eased after deaths, fewer at night, never above the cap.</summary>
        public static int Wanted(SearchLevel level, bool eased, float hour)
        {
            int n = level.Searchers(eased);
            if (StarTiers.On)
            {
                n = StarTiers.Searchers(level.Stars);
                if (eased) n = UnityEngine.Mathf.FloorToInt(n * 0.75f);
            }
            if (n <= 0) return 0;
            return UnityEngine.Mathf.Max(1, UnityEngine.Mathf.RoundToInt(n * HourShare(hour)));
        }
    }
}
