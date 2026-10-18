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
        public string scene;
        /// <summary>Dungeon floor the hero is on (0 = not in the dungeon).</summary>
        public int floor;
        public float posX, posY, posZ, yaw;
        public double clockMinutes;
        public int worldSeed;
        public List<ShopData> shops = new List<ShopData>();
        public List<string> flags = new List<string>();
        public List<string> questIds = new List<string>();
        public List<int> questStates = new List<int>();
        public List<string> questCounts = new List<string>();
        public int rankPoints;
        public HeroData hero = new HeroData();
        public InventoryData inventory = new InventoryData();
        public SurvivalData survival = new SurvivalData();
        public DungeonData dungeon = new DungeonData();
        public StatisticsData statistics = new StatisticsData();
        /// <summary>
        /// When saved inside the dungeon: the state from just before entering it (JSON of a SaveData),
        /// so dying after loading still resets to the dungeon entrance. Empty in town.
        /// </summary>
        public string dungeonEntryJson;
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
    }

    [Serializable]
    public class SurvivalData
    {
        public float satiety = 1f, fatigue;
        public float bodyTemp, water = 1f;
    }

    [Serializable]
    public class FloorData
    {
        public int floor, visits, totalEnemies;
        public bool cleared;
        public List<int> killed = new List<int>();
        public List<int> lootedChests = new List<int>();
        public List<int> openedDoors = new List<int>();
        public List<int> takenKeys = new List<int>();
        public List<int> gatheredNodes = new List<int>();
        public List<int> revealedSecrets = new List<int>();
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
        public List<ItemData> items = new List<ItemData>();
    }

    [Serializable]
    public class StatisticsData
    {
        public int enemiesKilled, deaths, deepestFloor, goldEarned;
        public float playSeconds;
    }
}
