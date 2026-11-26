using Ashvale.Combat;
using Ashvale.Stats;
using UnityEngine;

namespace Ashvale.Items
{
    public enum ItemCategory { Weapon, Armor, Accessory, Consumable, Material, SkillBook, Quest, Misc }

    /// <summary>Where an item is worn. Rings fit either ring slot.</summary>
    /// <summary>Serialized by index in item assets: only append.</summary>
    // (Legs added at the end, 2026-11-19: saved assets keep their numbers)
    public enum EquipSlot { None, Weapon, OffHand, Helmet, Chest, Gloves, Boots, Ring, Amulet, Face, Legs }

    public enum Rarity { Common, Uncommon, Rare, Epic, Legendary }

    /// <summary>
    /// Which build a piece of gear is made for. Warrior = heavy armour and crushing weapons (Strength),
    /// Rogue = light armour and quick blades (Dexterity), Mage = cloth and staffs (Intelligence).
    /// A role weapon's damage scales with that role's attribute. Any = basic gear for everyone.
    /// </summary>
    public enum GearRole { Any, Warrior, Rogue, Mage }

    /// <summary>
    /// Static data for one kind of item. Runtime state (rarity, rolled bonuses, durability, stack count)
    /// lives in <see cref="ItemInstance"/>; never change these assets at runtime.
    /// </summary>
    [CreateAssetMenu(fileName = "Item", menuName = "Ashvale/Item")]
    public class ItemDefinition : ScriptableObject
    {
        [Header("Identity")]
        [Tooltip("Stable id used in saves and quests (never change once shipped).")]
        public string id = "item_id";
        public string displayName = "Item";
        [TextArea(2, 4)] public string description;
        [Tooltip("Short label shown in slots until icons exist.")]
        public string shortLabel = "IT";
        [Tooltip("Inventory icon (white glyph, tinted by iconColor). Falls back to Resources/Icons/<asset name>.")]
        public Sprite icon;

        /// <summary>The icon to draw: the assigned sprite, else Resources/Icons/&lt;asset name&gt;, else null.</summary>
        public Sprite Icon
        {
            get
            {
                if (icon == null && !iconLooked) { iconLooked = true; icon = Resources.Load<Sprite>("Icons/" + name); }
                return icon;
            }
        }
        [System.NonSerialized] bool iconLooked;

        /// <summary>The attribute this gear's role leans on (weapon damage scaling). Any = Strength.</summary>
        public Stat RoleStat => role == GearRole.Rogue ? Stat.Dexterity : role == GearRole.Mage ? Stat.Intelligence : Stat.Strength;

        public Color iconColor = Color.gray;
        public ItemCategory category = ItemCategory.Misc;
        public EquipSlot slot = EquipSlot.None;

        [Header("Inventory")]
        [Min(0)] public float weight = 1f;
        [Tooltip("Base sell value in gold (rarity multiplies it).")]
        [Min(0)] public int value = 1;
        [Min(1)] public int maxStack = 1;
        [Tooltip("Gear can roll Uncommon+ with random bonuses when dropped.")]
        public bool canRollRarity;
        [Tooltip("Highest rarity this base can roll. Simple Chapter I gear tops out at Rare; better bases found later can go to Epic or Legendary.")]
        public Rarity maxRarity = Rarity.Rare;

        [Header("Equipping")]
        [Tooltip("Build this gear is made for; a role weapon scales with that role's attribute.")]
        public GearRole role = GearRole.Any;
        [Tooltip("Scales with whichever of Strength, Dexterity and Intelligence is highest (Gravesong: it has a will of its own).")]
        public bool bestAttribute;
        public StatRequirement[] requirements;
        [Tooltip("Fixed bonuses every copy has.")]
        public StatBonus[] bonuses;

        [Header("Weapon")]
        [Min(0)] public float damage;
        public DamageType damageType = DamageType.Physical;
        [Tooltip("Seconds between swings before attack speed.")]
        [Range(0.2f, 3f)] public float attackInterval = 1f;
        [Tooltip("Reach from body edge in metres.")]
        [Range(0.5f, 4f)] public float range = 1.4f;
        [Tooltip("Uses both hands: the off-hand slot must stay empty.")]
        public bool twoHanded;
        [Tooltip("A blow's chance to open a bleeding wound (damage over time), e.g. the Pit's glass knife.")]
        [Range(0f, 1f)] public float bleedChance;
        [Min(0)] public float bleedPerSecond, bleedSeconds;

        [Header("Armor")]
        [Min(0)] public float armor;

        [Header("Durability")]
        [Tooltip("0 = never breaks (magic staffs, jewellery).")]
        [Min(0)] public float maxDurability;

        [Header("Consumable")]
        [Min(0)] public float restoreHealth;
        [Min(0)] public float restoreMana;
        [Min(0)] public float restoreStamina;
        [Tooltip("Potions: at least this share of max health (0.15 = 15%); the larger of this and restoreHealth heals, so they keep up at high levels.")]
        [Range(0f, 1f)] public float restoreHealthShare;
        [Tooltip("Potions: at least this share of max mana; the larger of this and restoreMana restores.")]
        [Range(0f, 1f)] public float restoreManaShare;
        [Tooltip("Food: share of the hunger bar restored (0.35 = 35%).")]
        [Range(0f, 1f)] public float restoreHunger;
        [Tooltip("0 = instant; otherwise the restore is spread over this many seconds.")]
        [Min(0)] public float overSeconds;

        [Header("Special use")]
        [Tooltip("Skill book: reading it teaches this skill (the book is used up).")]
        public Skills.SkillDefinition teachesSkill;
        [Tooltip("Scroll of Teleportation: back to town, only from a safe zone.")]
        public bool teleportsToTown;

        [Header("Light source (off-hand)")]
        [Tooltip("0 = not a light. Point-light range while carried.")]
        [Min(0)] public float lightRange;
        [Min(0)] public float lightIntensity = 1.2f;
        public Color lightColor = new Color(1f, 0.8f, 0.55f);
        [Tooltip("Seconds of real time it burns while carried in the dungeon (uses durability as fuel). 0 = never burns out.")]
        [Min(0)] public float burnSeconds;
        [Tooltip("An oil lamp: seconds of light one flask of oil gives it (0 = the usual minute). Added; old assets read 0.")]
        [Min(0)] public float secondsPerFlask;
        [Tooltip("Can be set down on the floor (L) and picked up again.")]
        public bool placeable;

        [Header("Map & bags")]
        [Tooltip("Owning this item reveals the dungeon map around the hero.")]
        public bool revealsMap;
        [Tooltip("A bag: worn in one of the two bag slots, it adds this many inventory slots.")]
        [Min(0)] public int bagSlots;
        [Tooltip("Items inside this bag weigh this much of their weight (rogue bags < 1, the mage's magic bag 0).")]
        [Range(0f, 1f)] public float bagWeightFactor = 1f;
        [Tooltip("Magic bag: weapons and armour can't be put inside.")]
        public bool bagNoGear;

        [Header("Desert (Chapter II)")]
        [Tooltip("Share of desert heat kept off the body while worn (or carried, for travel gear).")]
        [Range(0f, 1f)] public float heatProtection;
        [Tooltip("Share of night / canyon cold kept off the body while worn (or carried, for travel gear).")]
        [Range(0f, 1f)] public float coldProtection;
        [Tooltip("Carried travel gear (veil, goggles, wraps) protects from the bag; normal clothing must be worn.")]
        public bool travelGear;
        [Tooltip("Keeps a sandstorm out of your eyes: no storm slowdown, clear view.")]
        public bool stormProtection;
        [Tooltip("Drink: share of the water bar restored (0.5 = 50%).")]
        [Range(0f, 1f)] public float restoreWater;
        [Tooltip("Changes body temperature when used: negative cools (cactus pulp), positive warms (hot tea).")]
        [Range(-1f, 1f)] public float bodyTemperature;

        [Header("The coast (Chapter III)")]
        [Tooltip("A drink with charges (the waterskin): each use costs one durability point instead of the item; refilled at fountains and wells.")]
        public bool refillable;
        [Tooltip("Lantern oil: refills this share of the carried (or a bagged) lantern's fuel.")]
        [Range(0f, 1f)] public float refuelLight;
        [Tooltip("Raw food that a fire turns into this (raw fish -> cooked fish).")]
        public ItemDefinition cooksInto;
        [Header("The galleon (Chapter IV)")]
        [Tooltip("Sanity given back when used (0..100 scale). Cooked food gives a little anyway.")]
        [Min(0)] public float restoreSanity;
        [Tooltip("Rain hat: in a downpour you see much farther.")]
        public bool rainHat;
        [Tooltip("Raincoat: a downpour doesn't slow you down.")]
        public bool rainCoat;
        [Tooltip("A fishing rod: lets you fish from piers and the boat (just carry it).")]
        public bool fishingRod;
        [Tooltip("Flint and steel (Chapter VIII): use it with sticks in the bag to light a campfire where you stand.")]
        public bool firestarter;

        [Tooltip("Worn and can't be taken off (Chapter VI: the prisoner's rags). Only the story puts it on or takes it away.")]
        public bool cannotRemove;

        /// <summary>Made at run time for the Pit's hands and pockets (Pit.PitThings): the tooltip leaves out weight, price
        /// and the bag's click hint, none of which mean anything there.</summary>
        [System.NonSerialized] public bool plainTooltip;

        [Tooltip("Chapter XI: clears the jungle's fever (the herb, the camp's draught). Healing potions clear it too.")]
        public bool curesFever;
        /// <summary>It can't come off right now: the rags stay on only while he's in the Pit; from Chapter VII they come
        /// off like any shirt (thrown away at once, or worn until something better turns up).</summary>
        public bool StuckOn => cannotRemove && !Wildwood.WildwoodStory.Has(Wildwood.WildwoodStory.Started);

        public bool IsLight => lightRange > 0f;
        /// <summary>A lantern that burns oil (not a torch): stays lit whenever it is held, is refilled with oil
        /// (one flask = <see cref="OilSeconds"/> of light), never burns away, and can be set down on the ground.</summary>
        public bool IsOilLamp => IsLight && maxDurability > 0f && burnSeconds > 0f && !(id ?? "").Contains("torch");
        public const float OilSeconds = 60f;
        /// <summary>Seconds of light one flask of oil gives this lamp (<see cref="OilSeconds"/> unless it says otherwise).</summary>
        public float FlaskSeconds => secondsPerFlask > 0f ? secondsPerFlask : OilSeconds;

        /// <summary>An item id pattern with one '*' (e.g. "item_fish_*_raw": any raw fish), or an exact id.</summary>
        public static bool IdMatches(string pattern, string id)
        {
            if (string.IsNullOrEmpty(pattern) || id == null) return false;
            int star = pattern.IndexOf('*');
            if (star < 0) return pattern == id;
            string head = pattern.Substring(0, star), tail = pattern.Substring(star + 1);
            return id.Length >= head.Length + tail.Length && id.StartsWith(head) && id.EndsWith(tail);
        }

        /// <summary>The chapter each story item is needed in. Once that chapter is over the item is an ordinary
        /// keepsake: it can be dropped, stored or left behind. Items not listed stay bound for good.</summary>
        static readonly System.Collections.Generic.Dictionary<string, int> questChapters = new System.Collections.Generic.Dictionary<string, int>
        {
            { "item_dungeon_key", 1 }, { "item_blue_flame_rune", 1 }, { "item_flour_sack", 1 }, { "item_garrick_token", 1 },
            { "item_letter_reference", 1 }, { "item_star_chart", 2 }, { "item_sunpriest_rope", 2 },
            { "item_saltreach_sketch", 3 }, { "item_lamp_prism", 3 }, { "item_lamp_burner", 3 }, { "item_lamp_chimney", 3 }, { "item_lamp_reflector", 3 }, { "item_lamp_clockwork", 3 },
            { "item_flint", 8 }, { "item_c8_heart_shard", 8 }, { "item_c8_morne_irons", 8 },
            { "item_blue_crystal", 8 },   // (the caves hold only seven; "blue crystal can't be dropped", the user 2026-11-18)
        };

        /// <summary>A quest item still needed: can't be dropped, stored, sold or lost. The flint and steel is kept like
        /// one through Chapter VIII (the user, 2026-11-16: "the flint, like a quest item, can't be dropped"): without it
        /// he can't light a fire, and the cold kills him. It stays a consumable, so it's still used from the bag.</summary>
        public bool IsBoundQuestItem
        {
            get
            {
                if (category != ItemCategory.Quest && !firestarter && !questChapters.ContainsKey(id ?? "")) return false;   // (a few others listed above are kept so too)
                if (!questChapters.TryGetValue(id ?? "", out int ch)) return true;
                var s = World.GameSession.Current;
                // (the chapter by its start flags: GameSession.Chapter counts only to III, so the flint stayed bound for good;
                // the user, 2026-11-26: "I must be able to sell the flint")
                return s == null || World.ChapterItems.Current(s.Flags) <= ch;
            }
        }
        public bool IsBag => bagSlots > 0;
        public bool IsEquippable => slot != EquipSlot.None;
        public bool IsStackable => maxStack > 1;
        public bool IsConsumable => category == ItemCategory.Consumable;

        /// <summary>What a restore gives a pool of <paramref name="max"/>: the flat amount or the share of the max, whichever is larger.</summary>
        public static float Restore(float flat, float share, float max) => Mathf.Max(flat, share * Mathf.Max(0f, max));
        public float HealthFor(float maxHealth) => Restore(restoreHealth, restoreHealthShare, maxHealth);
        public float ManaFor(float maxMana) => Restore(restoreMana, restoreManaShare, maxMana);
        public bool Breakable => maxDurability > 0f;
    }
}
