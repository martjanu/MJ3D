using System;
using System.Collections.Generic;

namespace Ashvale.Pit
{
    /// <summary>
    /// Chapter VI: the whole Pit as data, saved with the game (<see cref="Save.SaveData.pit"/>). Floors count from the
    /// top: 1 is the highest, <see cref="PitTuning.floors"/> the deepest, then the Bottom (<see cref="PitWorld.Bottom"/>).
    /// Ids and field names are permanent (saves).
    /// </summary>
    [Serializable]
    public class PitData
    {
        /// <summary>False in every save made before the hero reached the Pit.</summary>
        public bool started;
        public int seed;
        /// <summary>Days since the hero arrived (day 0 = arrival).</summary>
        public int day;
        /// <summary>The last day the platform came down (its daily run happens once).</summary>
        public int lastRunDay = -1;
        /// <summary>The day of the last gassing (every <see cref="PitTuning.moveEveryDays"/> days).</summary>
        public int lastMoveDay;
        public int heroFloor = 1;
        /// <summary>How many moves the hero has had (index into <see cref="PitTuning.heroOrder"/>; past its end, a random floor).</summary>
        public int heroMoves;
        /// <summary>What the hero holds in each hand (no inventory in the Pit): a dish's portions, a jug, a potion, a scroll,
        /// a weapon. An empty id = an empty hand.</summary>
        public DishData heroMain = new DishData(), heroOff = new DishData();
        /// <summary>His two pockets (2026-11-06, the user; the quick slots 1 / 2): anything but a weapon. Empty in older saves.</summary>
        public DishData heroPocket1 = new DishData(), heroPocket2 = new DishData();
        /// <summary>Corvin's rope hooked over a floor's edge (2026-11-06): that floor (-1: none, as in older saves), and where
        /// on its rim (room space). It hangs down to the floor below until it's tugged down.</summary>
        public int ropeFloor = -1;
        /// <summary>The special floors (2026-11-07): the day he last prayed at a shrine, the cages he has broken open, the
        /// collapsed floors whose hidden thing he has found, the first prisoner's entries he has read, and the day he last
        /// fed Old Corvin (who, unfed, grows weak and dies; <see cref="PitWorld.CorvinDays"/>).</summary>
        public int lastPrayDay = -1, corvinFedDay;
        /// <summary>Old Corvin was given food by the hero at least once: that keeps him alive (he can't be reached again
        /// once the gas has taken the hero off floor 1, so once is what counts).</summary>
        public bool corvinFed;
        public List<int> cagesOpened = new List<int>(), stashesFound = new List<int>(), diaryRead = new List<int>();
        public float ropeX, ropeZ;
        /// <summary>His ropes hanging now (2026-11-08, the user: a second rope can hang while the first does): each from a
        /// floor's rim down to the next. <see cref="ropeFloor"/> is an older save's one rope, moved in here on load.</summary>
        public List<HungRope> hung = new List<HungRope>();
        /// <summary>The floors where he left a rope hanging (what he remembers: it may have been taken since).</summary>
        public List<int> ropeNotes = new List<int>();
        /// <summary>Some prisoners own a rope (2026-11-07): handed out once, in a new Pit or the first time an older save
        /// loads (<see cref="PitWorld"/>).</summary>
        public bool ropesDealt;
        /// <summary>The deep ones' antidotes handed out (2026-11-07), once, as the ropes.</summary>
        public bool curesDealt;
        /// <summary>Floors whose bitter moss he has picked today (it grows back overnight).</summary>
        public List<int> mossPicked = new List<int>();
        /// <summary>The next new prisoner's number (new arrivals replace the dead at each gassing).</summary>
        public int nextId;
        public List<PrisonerData> prisoners = new List<PrisonerData>();
        /// <summary>What lies on the platform right now (today's load, less what was eaten above).</summary>
        public List<DishData> platform = new List<DishData>();
        /// <summary>Things lying on the floors (put down, dropped, left by the dead).</summary>
        public List<FloorItemData> floorItems = new List<FloorItemData>();
        /// <summary>Where the platform is on today's run: 0 = still at the top, else the floor it last stopped at.</summary>
        public int platformFloor;
    }

    [Serializable]
    public class PrisonerData
    {
        public string id;
        /// <summary>One of the prisoner types (<see cref="PitWorld.Looks"/>), e.g. "pr_killer_2".</summary>
        public string look;
        public int floor;
        /// <summary>0 friendly, 1 neutral, 2 cruel.</summary>
        public int temper;
        /// <summary>How they meet the hero (<see cref="PitWorld.Reaction"/>): when he lands on their floor, or when the
        /// platform goes past with him on it (going up, attackers jump aboard). Drawn per prisoner, weighted by temper.</summary>
        public int reaction;
        /// <summary>Cruel for the fun of it: hurts floor-mates even when fed (most just try to get through the days).</summary>
        public bool sadist;
        public bool alive = true;
        /// <summary>0..1 of their own max health.</summary>
        public float health = 1f;
        /// <summary>0 starving .. 1 full.</summary>
        public float satiety = 0.6f;
        /// <summary>0..1; max health × (1 − poison).</summary>
        public float poison;
        /// <summary>What each hand holds (an item id, or empty).</summary>
        public string mainHand = "", offHand = "";
        /// <summary>Once dead: portions of meat left on the body (food for the desperate, but it poisons).</summary>
        public float corpseMeat;
        /// <summary>What they think of the hero (2026-11-07): up when he feeds or deals fairly with them, down when he hurts
        /// or robs them (<see cref="PitTalk"/>). It travels with them when the gas moves them.</summary>
        public int favour;
        /// <summary>Gone mad down in the Hungry (2026-11-07, the user): mutters dark bolts at people (<see cref="PrisonerSkill.Mad"/>).</summary>
        public bool mad;
        /// <summary>Owns a rope and hook (2026-11-07, the user): the hungry climb up with it, the cruel climb down to hunt.
        /// It falls where they die, the kind trade it, a thief keeps the one he snatched.</summary>
        public bool rope;
        /// <summary>How many of <see cref="offHand"/> they hold (up to four, 2026-11-07; 0 in older saves = one).</summary>
        public int offCount;
    }

    [Serializable]
    public class HungRope
    {
        /// <summary>The floor whose rim the hook bites; it hangs down to the next.</summary>
        public int floor;
        /// <summary>Where on the rim (room space).</summary>
        public float x, z;
    }

    [Serializable]
    public class FloorItemData
    {
        public int floor;
        /// <summary>Where on the floor, in the floor's own space.</summary>
        public float x, z;
        public DishData item = new DishData();
        /// <summary>The game minute it was put down (2026-11-07): nobody touches it for a while (0 in older saves: free).</summary>
        public double droppedAt;
    }

    [Serializable]
    public class DishData
    {
        /// <summary>The dish kind (<see cref="PitWorld.Dishes"/>), e.g. "pit_stew".</summary>
        public string id;
        /// <summary>Which of the platform's 6 sectors it lies in (0..5).</summary>
        public int sector;
        /// <summary>Portions left (one portion fills half a stomach: a day's food).</summary>
        public float portions;
        /// <summary>Poison taken in per portion eaten (0 = clean).</summary>
        public float poison;
    }
}
