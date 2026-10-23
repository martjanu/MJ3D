namespace Ashvale.Dungeon
{
    /// <summary>
    /// The floors of the galleon's hold (Chapter IV) and how they join up. 1–3 are the hold's decks, 4 the Chained
    /// Hall; three branches go down out of the hall: the Silent Stair (5–7, then the great ghost's hall 8), the Dead
    /// Men's Stair (9–10, then the lich's hall 11) and the Chapel Stair (12, the chapel). "Up" from the first floor of
    /// a branch is the hall; "down" from the last is nowhere.
    /// </summary>
    public static class HoldFloors
    {
        public enum Kind { Deck, Hall, Silent, GreatGhost, Dead, Lich, Chapel }

        public const int Hall = 4, SilentFirst = 5, SilentLast = 7, GreatGhostHall = 8, DeadFirst = 9, DeadLast = 10, LichHall = 11, Chapel = 12, Count = 12;

        public static Kind Of(int floor)
        {
            if (floor <= 3) return Kind.Deck;
            if (floor == Hall) return Kind.Hall;
            if (floor <= SilentLast) return Kind.Silent;
            if (floor == GreatGhostHall) return Kind.GreatGhost;
            if (floor <= DeadLast) return Kind.Dead;
            if (floor == LichHall) return Kind.Lich;
            return Kind.Chapel;
        }

        /// <summary>The floor the up-stairs lead to (0 = out of the hold, to the deck).</summary>
        public static int Up(int floor)
        {
            if (floor == 1) return 0;
            if (floor == SilentFirst || floor == DeadFirst || floor == Chapel) return Hall;
            if (floor == Hall) return 3;
            return floor - 1;
        }

        /// <summary>The floor the down-stairs lead to (-1 = there are none: the hall's ways on are its three stairs; the branch ends).</summary>
        public static int Down(int floor)
        {
            if (floor < 3) return floor + 1;
            if (floor == 3) return Hall;
            if (floor == Hall) return -1;
            if (floor >= SilentFirst && floor < GreatGhostHall) return floor + 1;
            if (floor >= DeadFirst && floor < LichHall) return floor + 1;
            return -1;
        }

        /// <summary>The first floor of each of the hall's three branches, in the order of the stairs (undead, silent, chapel).</summary>
        public static int BranchStart(int branch) => branch == 0 ? DeadFirst : branch == 1 ? SilentFirst : Chapel;

        /// <summary>What the HUD calls it.</summary>
        public static string Label(int floor)
        {
            switch (Of(floor))
            {
                case Kind.Deck: return floor == 1 ? "The Gun Deck" : floor == 2 ? "The Orlop" : "The Bilge";
                case Kind.Hall: return "The Chained Hall";
                case Kind.Silent: return "The Silent Decks · " + (floor - SilentFirst + 1);
                case Kind.GreatGhost: return "The Still Hall";
                case Kind.Dead: return "The Dead Men's Decks · " + (floor - DeadFirst + 1);
                case Kind.Lich: return "The Captain's Hall";
                default: return "The Chapel";
            }
        }

        /// <summary>Generated decks only: how open the deck is (bays vs cabin rows).</summary>
        public static float OpenChance(int floor)
        {
            switch (Of(floor))
            {
                case Kind.Deck: return floor == 1 ? 0.62f : floor == 2 ? 0.32f : 0.78f;
                case Kind.Silent: return 0.25f;   // lots of cabins and lockers: places to hide
                case Kind.Dead: return 0.55f;
                default: return 0.5f;
            }
        }

        public static bool Flooded(int floor) => floor == 3;

        /// <summary>A deck's plan: the handmade halls as they are, the rest generated from the hold's seed.</summary>
        public static FloorLayout BuildLayout(DungeonConfig config, int masterSeed, int floor)
        {
            switch (Of(floor))
            {
                case Kind.Hall: return ChainedHall.Build(config);
                case Kind.GreatGhost: return StillHall.Build(config);
                case Kind.Lich: return CaptainsHall.Build(config);
                case Kind.Chapel: return global::Ashvale.Dungeon.Chapel.Build(config);
                default: return CaveGenerator.Generate(config, masterSeed, floor, HasSafeCorner(floor));
            }
        }
        public static bool HasSafeCorner(int floor) => Of(floor) == Kind.Deck || Of(floor) == Kind.Hall || Of(floor) == Kind.Dead;
    }
}
