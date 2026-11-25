using System;
using System.Collections.Generic;
using Ashvale.Stats;

namespace Ashvale.Save
{
    /// <summary>
    /// Everything that makes up one saved game, as plain serializable data (JsonUtility).
    /// Content is referenced by stable string ids, never by asset. Bump <see cref="CurrentVersion"/>
    /// and add a migration in <see cref="SaveSystem"/> when the shape changes.
    /// </summary>
    [Serializable]
    public class SaveData
    {
        public const int CurrentVersion = 1;

        public int version = CurrentVersion;
        public string savedAtUtc;
        public string heroName;
        /// <summary>The hero's epithet word, signed at the Vellmark guild ("Wolf" = "the Wolf"). Empty in old saves and
        /// before the guild (<see cref="World.HeroEpithet"/>).</summary>
        public string heroEpithet;
        /// <summary>Which of the ten heroes was chosen at New Game (<see cref="Player.HeroLooks"/>: 0–4 men, 5–9 women).
        /// 0 in old saves = the hero as he always was (backlog 1, 2026-11-25).</summary>
        public int heroLook;
        public string scene;
        /// <summary>Dungeon floor the hero is on (0 = not in the dungeon).</summary>
        public int floor;
        public float posX, posY, posZ, yaw;
        public double clockMinutes;
        public int worldSeed;
        public List<ShopData> shops = new List<ShopData>();
        /// <summary>Items kept in the Adventurers' Guild storage chest.</summary>
        public List<ItemData> storage = new List<ItemData>();
        /// <summary>What the Chapter IV crewmate carries (his waterskin, cooked fish, what you hand him). Empty in old saves.</summary>
        public List<ItemData> buddyItems = new List<ItemData>();
        /// <summary>What Ezra carries up on the galleon's deck (food you hand him). Empty in older saves (2026-10-31).</summary>
        public List<ItemData> ezraItems = new List<ItemData>();
        /// <summary>Chapter IV: the two sea-chests in the galleon's deckhouse (12 slots each). Empty in older saves.</summary>
        public List<ItemData> deckChestA = new List<ItemData>(), deckChestB = new List<ItemData>();
        /// <summary>Chapter V's end: everything taken from the hero when he was caught (gear, bag, gold), kept for
        /// Chapter VI to decide about. Empty in older saves.</summary>
        public List<ItemData> confiscated = new List<ItemData>();
        /// <summary>Chapter V's end: the five things (at most) the hero hid when taken, given back after the Pit (2026-11-01).
        /// Empty in older saves.</summary>
        public List<ItemData> pitCache = new List<ItemData>();
        public int confiscatedGold;
        /// <summary>Sacks lying around in town / the desert (gone after a day: someone takes them).</summary>
        public List<PileData> piles = new List<PileData>();
        public List<string> flags = new List<string>();
        public List<string> questIds = new List<string>();
        public List<int> questStates = new List<int>();
        public List<string> questCounts = new List<string>();
        public int rankPoints;
        public HeroData hero = new HeroData();
        public InventoryData inventory = new InventoryData();
        public SurvivalData survival = new SurvivalData();
        public DungeonData dungeon = new DungeonData();
        /// <summary>Chapter IV: the galleon's hold (kills, looted chests, explored cells), kept between visits. Empty in older saves.</summary>
        public DungeonData hold = new DungeonData();
        /// <summary>Chapter VIII: the miner's chart of the old mine (the cells drawn on it, per level). Empty in older saves.</summary>
        public DungeonData mineChart = new DungeonData();
        /// <summary>The expedition dungeons (the catacombs, the temple, the canyon...): what you did down there, by
        /// dungeon id, so a save made inside loads as you left it (2026-11-01). Empty in older saves.</summary>
        public List<string> expeditionIds = new List<string>();
        public List<DungeonData> expeditions = new List<DungeonData>();
        public StatisticsData statistics = new StatisticsData();
        /// <summary>
        /// When saved inside the dungeon: the state from just before entering it (JSON of a SaveData),
        /// so dying after loading still resets to the dungeon entrance. Empty in town.
        /// </summary>
        public string dungeonEntryJson;
        /// <summary>Chapter II: the hero as they walked out of Sunwell (death outside the village returns here).</summary>
        public string villageExitJson;
        /// <summary>Chapter VIII: the hero as he walked out of Emberfall (or, before he reached it, as he began the climb):
        /// a death in the mountains, the mine or the caves returns to this. Empty inside the village.</summary>
        public string greyspineHomeJson;
        /// <summary>The death snapshot above was taken in the camp tent (wake there, not in Sunwell).</summary>
        public bool villageExitAtCamp;
        /// <summary>Rank points earned with no guild to verify them (Chapter II).</summary>
        public int pendingRankPoints;
        /// <summary>Chapter VII: where the hunt stood when the game was saved (the user, 2026-11-16: "if I save and come
        /// back into the game, the NPCs' places must be kept, not made anew": with a crowd round him a save and a load
        /// sent them all home). Region 0 (an older save, or not in the Wildwood): the hunt begins as it always did.</summary>
        public WildHuntData wildHunt = new WildHuntData();
        /// <summary>Chapter II: the pitched camp tent (one at a time).</summary>
        public bool hasCamp;
        public float campX, campY, campZ;
        /// <summary>Chapter VI: the Pit (floors, prisoners, the platform, the day count). Not started in older saves.</summary>
        public Pit.PitData pit = new Pit.PitData();
    }

    [Serializable]
    public class HeroData
    {
        public int level = 1, xp, unspentPoints;
        public float[] attributes;
        public float health, mana, stamina;
        public List<string> killIds = new List<string>();
        public List<int> killCounts = new List<int>();
        public List<string> skillSlots = new List<string>();
        public List<string> learnedSkills = new List<string>();
    }

    [Serializable]
    public class PileData
    {
        public string scene, title;
        public float x, y, z;
        /// <summary>Game time it was left there (TotalMinutes).</summary>
        public double droppedAt;
        public List<ItemData> items = new List<ItemData>();
    }

    [Serializable]
    public class ItemData
    {
        public string id;
        public int count = 1;
        public int rarity;
        public float durability = -1f;
        public int upgrade;
        public string tag;
        public List<StatBonus> affixes = new List<StatBonus>();
    }

    [Serializable]
    public class SlotItemData
    {
        /// <summary>Bag slot index, or WornSlot index for worn gear.</summary>
        public int slot;
        public ItemData item;
    }

    [Serializable]
    public class InventoryData
    {
        public int gold;
        public int capacity;   // 0 = config default
        public List<SlotItemData> bag = new List<SlotItemData>();
        public List<SlotItemData> worn = new List<SlotItemData>();
        /// <summary>Worn bags (slot = bag slot 0/1). Their sections come right after the base slots.</summary>
        public List<SlotItemData> bags = new List<SlotItemData>();
        /// <summary>Item ids linked to the quick slots (keys 1 / 2); "" = empty. Missing in old saves (defaults).</summary>
        public string[] quick;
        /// <summary>How many each quick slot holds (the slots keep their own stacks). Missing in old saves.</summary>
        public int[] quickCounts;
    }

    [Serializable]
    public class SurvivalData
    {
        public float satiety = 1f, fatigue;
        public float bodyTemp, water = 1f;
        /// <summary>Chapter IV, 0..100 (older saves: full).</summary>
        public float sanity = 100f;
        /// <summary>Chapter VI: poison 0..1 (lowers max health in the Pit). 0 in older saves.</summary>
        public float poison;
    }

    /// <summary>A list of items as one JSON string (a chest's leftovers).</summary>
    [Serializable]
    public class ItemList { public List<ItemData> items = new List<ItemData>(); public int gold; }

    [Serializable]
    public class FloorData
    {
        public int floor, visits, totalEnemies;
        public bool cleared;
        public List<int> killed = new List<int>();
        public List<int> lootedChests = new List<int>();
        /// <summary>Chests opened but not emptied: their ids and what's left in each (JSON of <see cref="ItemList"/>).</summary>
        public List<int> chestLeftIds = new List<int>();
        public List<string> chestLeftItems = new List<string>();
        public List<int> openedDoors = new List<int>();
        public List<int> takenKeys = new List<int>();
        public List<int> gatheredNodes = new List<int>();
        /// <summary>Game day per entry of gatheredNodes (same order). Missing in old saves.</summary>
        public List<int> gatheredDays = new List<int>();
        public int clearedDay = -1;
        /// <summary>Last daily creature top-up (-1 in old saves).</summary>
        public int refillDay = -1;
        public int lastKillDay = -1;
        public List<int> revealedSecrets = new List<int>();
        /// <summary>The old mine's veins dug out on this floor (none in older saves).</summary>
        public List<int> dugVeins = new List<int>();
        /// <summary>The old mine's woodwork smashed on this floor (none in older saves).</summary>
        public List<int> smashedWood = new List<int>();
        public List<string> lanternItems = new List<string>();
        public List<float> lanternPos = new List<float>();   // x,y,z triples
        public List<int> explored = new List<int>();
    }

    [Serializable]
    public class DungeonData
    {
        /// <summary>False until the hero has entered the dungeon once in this game.</summary>
        public bool exists;
        public int masterSeed;
        public List<int> safeZoneFloors = new List<int>();
        public List<FloorData> floors = new List<FloorData>();
    }

    [Serializable]
    public class ShopData
    {
        public string id;
        public int stockDay;
        /// <summary>The shop's stock list version this shelf was rolled under (0 in older saves).</summary>
        public int stockVersion;
        public List<ItemData> items = new List<ItemData>();
    }

    [Serializable]
    public class StatisticsData
    {
        public int enemiesKilled, deaths, deepestFloor, goldEarned;
        public float playSeconds;
        // Chapter II: the numbers when it began (appended; older saves read false / 0)
        public bool ch2Set;
        public int ch2Kills, ch2Deaths, ch2Gold, ch2Day;
        public float ch2Seconds;
        /// <summary>Each chapter's own numbers, 0 (the Quiet Life) to XII (2026-10-31; empty in older saves).</summary>
        public ChapterStatsData[] chapters;
    }

    /// <summary>The Wildwood's hunt as it stood: the region's own people and the searchers the stars had sent.</summary>
    [System.Serializable]
    public class WildHuntData
    {
        /// <summary>The region it was saved in (0: nothing saved), and how many patrol markers that region had (a
        /// rebuilt scene with other markers makes the list worthless: then the hunt begins afresh).</summary>
        public int region, markers;
        public List<WildHunterData> placed = new List<WildHunterData>();
        public List<WildHunterData> searchers = new List<WildHunterData>();
    }

    /// <summary>One of the hunt: whose he is (his marker and his number in its party; for a searcher his kind), where he
    /// stood and faced, which leg of his round he was on, how much of his health he had, and whether he was down.</summary>
    [System.Serializable]
    public class WildHunterData
    {
        public int marker, member, kind, leg;
        public float x, y, z, yaw, health = 1f;
        public bool down;
    }

    /// <summary>One chapter's record: the totals when it began, and what it came to when its card showed.</summary>
    [System.Serializable]
    public class ChapterStatsData
    {
        public bool started, ended;
        /// <summary>Begun before chapters were recorded (an older save): counted only from the load that started it.</summary>
        public bool partial;
        public float startSeconds, seconds;
        public int startKills, kills, startDeaths, deaths, startGold, gold, startDay, days, quests, questsTotal;
    }
}
