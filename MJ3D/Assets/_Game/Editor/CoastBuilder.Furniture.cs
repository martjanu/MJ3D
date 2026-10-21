using System.Collections.Generic;
using Ashvale.Coast;
using Ashvale.World;
using UnityEditor;
using UnityEngine;

namespace Ashvale.EditorTools
{
    /// <summary>
    /// Furnishing Saltreach's houses: each kind of household gets its own rooms (a fisherman's kitchen with a net
    /// frame, the widow's parlour with a rocking chair, the doctor's study, the tavern's tables...). Pieces come from
    /// Art/Saltreach/Furniture (Blender) when present, otherwise from simple shapes of the same size. Cupboards,
    /// wardrobes, desks, chests and shelves can be searched (a loot window, see SaltStash): what they hold depends
    /// on who lived there, and a few hold the town's special finds.
    /// </summary>
    public static partial class CoastBuilder
    {
        struct Piece { public float w, d, h; public bool solid; public string container; }

        // sizes (width x, depth z, height) and whether it blocks walking / can be searched
        static readonly Dictionary<string, Piece> Catalog = new Dictionary<string, Piece>
        {
            { "SR_Bed", new Piece { w = 1.0f, d = 2.0f, h = 0.9f, solid = true } },
            { "SR_BedDouble", new Piece { w = 1.6f, d = 2.1f, h = 1.0f, solid = true } },
            { "SR_Crib", new Piece { w = 0.7f, d = 1.1f, h = 0.9f, solid = true } },
            { "SR_Table", new Piece { w = 1.6f, d = 0.9f, h = 0.78f, solid = true } },
            { "SR_TableRound", new Piece { w = 1.1f, d = 1.1f, h = 0.75f, solid = true } },
            { "SR_Chair", new Piece { w = 0.45f, d = 0.45f, h = 0.95f } },
            { "SR_ChairFallen", new Piece { w = 0.5f, d = 0.95f, h = 0.5f } },
            { "SR_Bench", new Piece { w = 1.6f, d = 0.35f, h = 0.45f, solid = true } },
            { "SR_Stool", new Piece { w = 0.35f, d = 0.35f, h = 0.5f } },
            { "SR_Wardrobe", new Piece { w = 1.2f, d = 0.6f, h = 2.0f, solid = true, container = "the wardrobe" } },
            { "SR_Dresser", new Piece { w = 1.1f, d = 0.5f, h = 0.95f, solid = true, container = "the chest of drawers" } },
            { "SR_Shelf", new Piece { w = 1.2f, d = 0.35f, h = 1.8f, solid = true, container = "the shelves" } },
            { "SR_Bookcase", new Piece { w = 1.2f, d = 0.4f, h = 2.0f, solid = true, container = "the bookcase" } },
            { "SR_Stove", new Piece { w = 0.9f, d = 0.7f, h = 1.0f, solid = true } },
            { "SR_Fireplace", new Piece { w = 1.8f, d = 0.7f, h = 1.6f, solid = true } },
            { "SR_Desk", new Piece { w = 1.3f, d = 0.7f, h = 0.78f, solid = true, container = "the desk" } },
            { "SR_Workbench", new Piece { w = 2.0f, d = 0.8f, h = 0.9f, solid = true, container = "the workbench" } },
            { "SR_NetFrame", new Piece { w = 2.0f, d = 0.4f, h = 1.8f, solid = true } },
            { "SR_Washstand", new Piece { w = 0.6f, d = 0.45f, h = 0.85f, solid = true } },
            { "SR_RockingChair", new Piece { w = 0.6f, d = 0.9f, h = 1.0f, solid = true } },
            { "SR_Rug", new Piece { w = 2.0f, d = 1.4f, h = 0.02f } },
            { "SR_CoatRack", new Piece { w = 0.5f, d = 0.5f, h = 1.8f } },
            { "SR_WineRack", new Piece { w = 1.2f, d = 0.4f, h = 1.6f, solid = true, container = "the wine rack" } },
            { "SR_Pantry", new Piece { w = 1.0f, d = 0.5f, h = 1.9f, solid = true, container = "the pantry" } },
            { "SR_Counter", new Piece { w = 2.4f, d = 0.7f, h = 1.0f, solid = true, container = "behind the counter" } },
            { "SR_Pew", new Piece { w = 2.2f, d = 0.6f, h = 0.95f, solid = true } },
            { "SR_SeaChest", new Piece { w = 1.0f, d = 0.6f, h = 0.6f, solid = true, container = "a sea chest" } },
            { "SR_Crate", new Piece { w = 1.06f, d = 1.06f, h = 1.02f, solid = true, container = "a crate" } },
            { "SR_CrateBroken", new Piece { w = 1.6f, d = 1.2f, h = 1.0f } },
            { "SR_Barrel", new Piece { w = 0.86f, d = 0.86f, h = 1.1f, solid = true, container = "a barrel" } },
            { "SR_Barrel_Fish", new Piece { w = 0.9f, d = 0.86f, h = 1.13f, solid = true, container = "a barrel of fish" } },
            { "SR_LobsterPot", new Piece { w = 0.76f, d = 1.45f, h = 0.48f } },
            { "SR_FishRack", new Piece { w = 2.2f, d = 0.6f, h = 1.9f, solid = true } },
            { "SR_Oven", new Piece { w = 2.2f, d = 1.4f, h = 1.8f, solid = true } },
            { "SR_Sacks", new Piece { w = 1.2f, d = 0.8f, h = 0.7f, container = "the sacks" } },
            { "SR_SchoolDesk", new Piece { w = 1.2f, d = 0.6f, h = 0.75f, solid = true } },
            { "SR_Blackboard", new Piece { w = 2.0f, d = 0.1f, h = 1.8f } },
            { "SR_PlankStack", new Piece { w = 2.4f, d = 0.8f, h = 0.6f, solid = true } },
            { "SR_Sawhorse", new Piece { w = 1.2f, d = 0.5f, h = 0.8f } },
            { "SR_BarrelStaves", new Piece { w = 0.9f, d = 0.9f, h = 0.9f } },
            { "SR_SmallBed", new Piece { w = 0.9f, d = 1.7f, h = 0.7f, solid = true } },
        };

        // ====================================================================== what each household keeps

        class Loot { public string id; public int min, max; public float chance; public Loot(string i, int a, int b, float c) { id = i; min = a; max = b; chance = c; } }

        static Loot[] Pool(string kind)
        {
            var food = new[] { new Loot("item_salted_fish", 1, 3, 0.45f), new Loot("item_ship_biscuit", 1, 3, 0.45f), new Loot("item_red_apple", 1, 4, 0.35f) };
            switch (kind)
            {
                case "fisher": case "hut": return Join(food, new Loot("item_fish_herring_raw", 1, 3, 0.3f), new Loot("item_lantern_oil", 1, 1, 0.3f), new Loot("item_storm_lantern", 1, 1, 0.06f));
                case "netmaker": return Join(food, new Loot("item_lantern_oil", 1, 2, 0.35f), new Loot("item_torch", 1, 1, 0.2f));
                case "family": return Join(food, new Loot("item_red_apple", 2, 4, 0.4f), new Loot("item_minor_health_potion", 1, 1, 0.15f));
                case "widow": return Join(food, new Loot("item_regen_draught", 1, 1, 0.25f), new Loot("item_pearl", 1, 1, 0.12f));
                case "poor": return new[] { new Loot("item_ship_biscuit", 1, 2, 0.4f), new Loot("item_salted_fish", 1, 1, 0.3f) };
                case "sailor": case "boarding": return Join(food, new Loot("item_lantern_oil", 1, 1, 0.25f), new Loot("item_stamina_tonic", 1, 1, 0.2f));
                case "clerk": case "office": return new[] { new Loot("item_lantern_oil", 1, 2, 0.3f), new Loot("item_ship_biscuit", 1, 2, 0.3f) };
                case "chandlery": return new[] { new Loot("item_lantern_oil", 1, 3, 0.6f), new Loot("item_torch", 1, 2, 0.4f), new Loot("item_storm_lantern", 1, 1, 0.2f) };
                case "tavern": return Join(food, new Loot("item_bread", 1, 3, 0.4f), new Loot("item_stamina_tonic", 1, 1, 0.2f));
                case "baker": return new[] { new Loot("item_bread", 2, 4, 0.7f), new Loot("item_ship_biscuit", 2, 5, 0.6f), new Loot("item_red_apple", 1, 3, 0.3f) };
                case "doctor": return new[] { new Loot("item_minor_health_potion", 1, 2, 0.6f), new Loot("item_minor_mana_potion", 1, 2, 0.45f), new Loot("item_regen_draught", 1, 1, 0.35f) };
                case "school": return new[] { new Loot("item_red_apple", 1, 2, 0.4f) };
                case "captain": return Join(food, new Loot("item_pearl", 1, 2, 0.35f), new Loot("item_lantern_oil", 1, 1, 0.3f));
                case "carpenter": case "cooper": return new[] { new Loot("item_lantern_oil", 1, 2, 0.35f), new Loot("item_torch", 1, 2, 0.3f), new Loot("item_ship_biscuit", 1, 2, 0.3f) };
                case "smokehouse": return new[] { new Loot("item_salted_fish", 2, 5, 0.8f) };
                case "warehouse": return new[] { new Loot("item_salted_fish", 1, 4, 0.5f), new Loot("item_lantern_oil", 1, 2, 0.4f), new Loot("item_ship_biscuit", 2, 4, 0.4f), new Loot("item_storm_lantern", 1, 1, 0.08f) };
                default: return food;
            }
        }

        /// <summary>One entry from a household's pool, weighted by its chance.</summary>
        static Loot PickOne(Loot[] pool, System.Random rng)
        {
            float sum = 0f; foreach (var l in pool) sum += l.chance;
            if (sum <= 0f) return null;
            float x = (float)rng.NextDouble() * sum;
            foreach (var l in pool) { x -= l.chance; if (x <= 0f) return l; }
            return pool[pool.Length - 1];
        }

        static int SmallGold(string kind, System.Random rng)
        {
            switch (kind)
            {
                case "captain": case "office": case "tavern": return rng.Next(3, 9);
                case "poor": return 1;
                default: return rng.Next(1, 5);
            }
        }

        static int GoldFor(string kind, System.Random rng)
        {
            switch (kind)
            {
                case "captain": case "office": return rng.Next(15, 45);
                case "doctor": case "clerk": case "tavern": return rng.Next(6, 25);
                case "poor": return rng.Next(0, 4);
                default: return rng.Next(0, 12);
            }
        }

        static Loot[] Join(Loot[] a, params Loot[] b) { var l = new List<Loot>(a); l.AddRange(b); return l.ToArray(); }

        class Unique { public string kind, piece, id, note; public string[] items; public int[] counts; }

        /// <summary>The town's special finds: in the first house of each kind, in a particular piece of furniture.</summary>
        static readonly Unique[] Uniques =
        {
            new Unique { kind = "hut", piece = "SR_Shelf", id = "hut_rod", items = new[] { "item_fishing_rod", "item_boathook" }, counts = new[] { 1, 1 },
                         note = "A good rod, waxed line, the hook still sharp. And a boathook leaning by it." },
            new Unique { kind = "hut", piece = "SR_Barrel_Fish", id = "hut_barrel", items = new[] { "item_salted_fish" }, counts = new[] { 3 } },
            new Unique { kind = "chandlery", piece = "SR_Counter", id = "chandlery_lantern", items = new[] { "item_storm_lantern", "item_lantern_oil" }, counts = new[] { 1, 2 },
                         note = "A storm lantern, still half full. The nights here are black as tar — you'll want it." },
            new Unique { kind = "chandlery", piece = "SR_Shelf", id = "chandlery_shelf", items = new[] { "item_lantern_oil", "item_sou_wester" }, counts = new[] { 2, 1 } },
            new Unique { kind = "office", piece = "SR_SeaChest", id = "office_chest", items = new[] { "item_harbourmaster_cap", "item_anchor_shield", "item_book_skill_tide_bolt" }, counts = new[] { 1, 1, 1 },
                         note = "Under the cap, a book with a sodden blue cover: \"Tide Bolt\". The last page of the harbour log is torn out." },
            new Unique { kind = "family", piece = "SR_Wardrobe", id = "family_boots", items = new[] { "item_sea_boots" }, counts = new[] { 1 } },
            new Unique { kind = "netmaker", piece = "SR_Wardrobe", id = "netmaker_coat", items = new[] { "item_oilskin_coat" }, counts = new[] { 1 },
                         note = "An oilskin coat on a peg, stiff with salt. It still keeps the rain out." },
            new Unique { kind = "captain", piece = "SR_Wardrobe", id = "captain_cutlass", items = new[] { "item_sailors_cutlass" }, counts = new[] { 1 } },
            new Unique { kind = "captain", piece = "SR_Desk", id = "captain_ring", items = new[] { "item_pearl_ring", "item_pearl" }, counts = new[] { 1, 2 } },
            new Unique { kind = "widow", piece = "SR_Dresser", id = "widow_charm", items = new[] { "item_coral_charm" }, counts = new[] { 1 },
                         note = "Wrapped in a handkerchief: a coral charm, and a scrap of paper — \"for when he comes home\"." },
            new Unique { kind = "warehouse", piece = "SR_Crate", id = "warehouse_harpoon", items = new[] { "item_harpoon" }, counts = new[] { 1 } },
            new Unique { kind = "doctor", piece = "SR_Bookcase", id = "doctor_whirlpool", items = new[] { "item_book_skill_whirlpool" }, counts = new[] { 1 } },
            new Unique { kind = "school", piece = "SR_Desk", id = "school_riptide", items = new[] { "item_book_skill_riptide" }, counts = new[] { 1 } },
            new Unique { kind = "tavern", piece = "SR_Dresser", id = "tavern_geyser", items = new[] { "item_book_skill_geyser" }, counts = new[] { 1 } },
            // the lighthouse lamp's parts (the keeper's fourth job): one in each of five houses
            new Unique { kind = "captain", piece = "SR_Bookcase", id = "lamp_prism", items = new[] { "item_lamp_prism" }, counts = new[] { 1 },
                         note = "Behind the old captain's books, wrapped in oilcloth: a ring of cut glass — a lighthouse prism! He must have taken it home to keep it safe." },
            new Unique { kind = "smokehouse", piece = "SR_Crate", id = "lamp_burner", items = new[] { "item_lamp_burner" }, counts = new[] { 1 },
                         note = "Under the smoked-fish nets: a brass three-wick burner. Someone was using it to smoke herring." },
            new Unique { kind = "chandlery", piece = "SR_Crate", id = "lamp_chimney", items = new[] { "item_lamp_chimney" }, counts = new[] { 1 },
                         note = "Packed in straw at the bottom of the crate: a tall lamp chimney, not even chipped." },
            new Unique { kind = "office", piece = "SR_Desk", id = "lamp_reflector", items = new[] { "item_lamp_reflector" }, counts = new[] { 1 },
                         note = "Wedged behind the harbourmaster's desk: a curved silvered reflector, \"Saltreach Light\" stamped on the back." },
            new Unique { kind = "warehouse", piece = "SR_Crate", id = "lamp_clockwork", items = new[] { "item_lamp_clockwork" }, counts = new[] { 1 },
                         note = "In a crate addressed to the lighthouse that never got delivered: the clockwork drive for the lamp." },
        };
        static readonly HashSet<string> usedUniques = new HashSet<string>();

        // ====================================================================== room recipes

        struct Want { public string name; public string where; public int count; public Want(string n, string w, int c = 1) { name = n; where = w; count = c; } }
        static Want W(string n, int c = 1) => new Want(n, "wall", c);
        static Want C(string n, int c = 1) => new Want(n, "center", c);

        static List<Want> Recipe(string kind, string role, System.Random rng)
        {
            var l = new List<Want>();
            bool kitchen = role == "front" || role == "hall";
            switch (kind)
            {
                case "fisher":
                    if (kitchen) l.AddRange(new[] { W("SR_Stove"), C("SR_Table"), W("SR_Bench"), W("SR_NetFrame"), W("SR_CoatRack"), W("SR_Barrel_Fish"), W("SR_LobsterPot"), C("SR_Rug") });
                    if (role == "back" || role == "hall") l.AddRange(new[] { W("SR_Bed"), W("SR_SeaChest"), W("SR_Washstand"), W("SR_Pantry") });
                    break;
                case "netmaker":
                    if (kitchen) l.AddRange(new[] { W("SR_NetFrame"), W("SR_NetFrame"), W("SR_Workbench"), W("SR_Barrel"), W("SR_LobsterPot"), C("SR_Stool"), W("SR_CoatRack") });
                    if (role == "back") l.AddRange(new[] { W("SR_Stove"), C("SR_TableRound"), W("SR_Pantry"), W("SR_Shelf") });
                    if (role.StartsWith("upper")) l.AddRange(new[] { W("SR_BedDouble"), W("SR_Wardrobe"), W("SR_Dresser"), C("SR_Rug") });
                    if (role == "landing") l.AddRange(new[] { W("SR_SeaChest"), W("SR_Painting") });
                    break;
                case "family":
                    if (kitchen) l.AddRange(new[] { W("SR_Stove"), C("SR_Table"), W("SR_Pantry"), W("SR_Shelf"), W("SR_Bench"), C("SR_Rug"), W("SR_CoatRack") });
                    if (role == "back") l.AddRange(new[] { W("SR_Fireplace"), W("SR_RockingChair"), W("SR_Bookcase"), C("SR_TableRound") });
                    if (role == "upper_a") l.AddRange(new[] { W("SR_BedDouble"), W("SR_Crib"), W("SR_Wardrobe"), W("SR_Washstand") });
                    if (role == "upper_b") l.AddRange(new[] { W("SR_SmallBed"), W("SR_SmallBed"), W("SR_SeaChest"), C("SR_Rug") });
                    if (role == "landing") l.AddRange(new[] { W("SR_Dresser"), W("SR_Painting") });
                    break;
                case "widow":
                    if (kitchen) l.AddRange(new[] { W("SR_Fireplace"), W("SR_RockingChair"), C("SR_TableRound"), W("SR_Bookcase"), C("SR_Rug"), W("SR_Painting"), W("SR_Painting") });
                    if (role == "back" || role == "hall") l.AddRange(new[] { W("SR_Bed"), W("SR_Dresser"), W("SR_Washstand"), W("SR_Pantry") });
                    break;
                case "poor":
                    l.AddRange(new[] { W("SR_Stove"), W("SR_SmallBed"), W("SR_SmallBed"), C("SR_TableRound"), W("SR_Stool"), W("SR_Barrel"), W("SR_CrateBroken") });
                    break;
                case "sailor":
                    if (kitchen) l.AddRange(new[] { W("SR_Stove"), C("SR_Table"), W("SR_SeaChest"), W("SR_CoatRack"), W("SR_Shelf"), W("SR_Painting") });
                    if (role == "back" || role.StartsWith("upper")) l.AddRange(new[] { W("SR_Bed"), W("SR_SeaChest"), W("SR_Dresser") });
                    if (role == "landing") l.Add(W("SR_Wardrobe"));
                    break;
                case "clerk":
                    if (kitchen) l.AddRange(new[] { W("SR_Desk"), W("SR_Bookcase"), W("SR_Bookcase"), C("SR_Rug"), W("SR_Painting"), W("SR_CoatRack") });
                    if (role == "back") l.AddRange(new[] { W("SR_Stove"), C("SR_TableRound"), W("SR_Pantry") });
                    if (role.StartsWith("upper")) l.AddRange(new[] { W("SR_Bed"), W("SR_Wardrobe"), W("SR_Washstand") });
                    break;
                case "boarding":
                    if (kitchen) l.AddRange(new[] { W("SR_Counter"), C("SR_Table"), W("SR_Bench"), W("SR_Bench"), W("SR_Fireplace"), W("SR_CoatRack") });
                    if (role == "back") l.AddRange(new[] { W("SR_Stove"), W("SR_Pantry"), W("SR_Shelf"), W("SR_Barrel") });
                    if (role.StartsWith("upper")) l.AddRange(new[] { W("SR_Bed"), W("SR_Bed"), W("SR_SeaChest"), W("SR_Washstand") });
                    if (role == "landing") l.AddRange(new[] { W("SR_Bed"), W("SR_Dresser") });
                    break;
                case "office":
                    if (kitchen) l.AddRange(new[] { W("SR_Counter"), W("SR_Bookcase"), W("SR_Bookcase"), W("SR_Desk"), W("SR_Bench"), W("SR_Painting") });
                    if (role == "back") l.AddRange(new[] { W("SR_Desk"), W("SR_Bookcase"), W("SR_SeaChest"), C("SR_Rug"), W("SR_Shelf") });
                    if (role.StartsWith("upper")) l.AddRange(new[] { W("SR_BedDouble"), W("SR_Wardrobe"), W("SR_Washstand"), W("SR_Painting") });
                    if (role == "landing") l.AddRange(new[] { W("SR_Bookcase") });
                    break;
                case "chandlery":
                    l.AddRange(new[] { W("SR_Counter"), W("SR_Shelf"), W("SR_Shelf"), W("SR_Shelf"), W("SR_Barrel"), W("SR_Crate"), W("SR_LobsterPot"), W("SR_CoatRack") });
                    if (role == "back") { l.Clear(); l.AddRange(new[] { W("SR_Crate"), W("SR_Crate"), W("SR_Barrel"), W("SR_Sacks"), W("SR_Bed") }); }
                    break;
                case "tavern":
                    if (kitchen) l.AddRange(new[] { W("SR_Counter"), W("SR_Fireplace"), C("SR_TableRound", 3), W("SR_Barrel"), W("SR_Barrel"), W("SR_Shelf"), W("SR_Bench") });
                    if (role == "back") l.AddRange(new[] { W("SR_Stove"), W("SR_Pantry"), W("SR_Barrel"), W("SR_Sacks"), C("SR_Table") });
                    if (role.StartsWith("upper")) l.AddRange(new[] { W("SR_Bed"), W("SR_Dresser"), W("SR_Washstand") });
                    if (role == "landing") l.AddRange(new[] { W("SR_Bed"), W("SR_SeaChest") });
                    break;
                case "baker":
                    if (kitchen) l.AddRange(new[] { W("SR_Counter"), W("SR_Shelf"), W("SR_Shelf"), W("SR_Sacks"), W("SR_Barrel") });
                    if (role == "back") l.AddRange(new[] { W("SR_Oven"), C("SR_Table"), W("SR_Sacks"), W("SR_Pantry") });
                    if (role.StartsWith("upper")) l.AddRange(new[] { W("SR_BedDouble"), W("SR_Wardrobe"), W("SR_Dresser") });
                    if (role == "landing") l.Add(W("SR_SmallBed"));
                    break;
                case "doctor":
                    if (kitchen) l.AddRange(new[] { W("SR_Bed"), W("SR_Washstand"), W("SR_Shelf"), W("SR_Desk"), W("SR_Bookcase"), C("SR_Rug") });
                    if (role == "back") l.AddRange(new[] { W("SR_Bookcase"), W("SR_Bookcase"), W("SR_Desk"), W("SR_Fireplace"), C("SR_TableRound") });
                    if (role.StartsWith("upper")) l.AddRange(new[] { W("SR_BedDouble"), W("SR_Wardrobe"), W("SR_Dresser"), W("SR_Painting") });
                    if (role == "landing") l.Add(W("SR_Bookcase"));
                    break;
                case "school":
                    l.AddRange(new[] { W("SR_Blackboard"), W("SR_Desk"), W("SR_Bookcase"), W("SR_Bookcase"), W("SR_Stove"), W("SR_CoatRack"), W("SR_Painting") });
                    break;
                case "captain":
                    if (kitchen) l.AddRange(new[] { W("SR_Fireplace"), C("SR_Table"), W("SR_Bookcase"), W("SR_Painting"), W("SR_Painting"), C("SR_Rug"), W("SR_CoatRack") });
                    if (role == "back") l.AddRange(new[] { W("SR_Desk"), W("SR_Bookcase"), W("SR_SeaChest"), W("SR_Painting") });
                    if (role.StartsWith("upper")) l.AddRange(new[] { W("SR_BedDouble"), W("SR_Wardrobe"), W("SR_Washstand"), W("SR_SeaChest") });
                    if (role == "landing") l.AddRange(new[] { W("SR_Painting"), W("SR_Dresser") });
                    break;
                case "carpenter":
                    l.AddRange(new[] { W("SR_Workbench"), W("SR_Workbench"), W("SR_PlankStack"), C("SR_Sawhorse"), W("SR_Shelf"), W("SR_Barrel") });
                    if (role == "back") { l.Clear(); l.AddRange(new[] { W("SR_Bed"), W("SR_Stove"), W("SR_Pantry"), C("SR_TableRound") }); }
                    break;
                case "cooper":
                    l.AddRange(new[] { W("SR_Workbench"), W("SR_Barrel"), W("SR_Barrel"), W("SR_Barrel"), C("SR_BarrelStaves"), W("SR_PlankStack"), W("SR_Shelf") });
                    if (role == "back") { l.Clear(); l.AddRange(new[] { W("SR_Bed"), W("SR_Stove"), W("SR_SeaChest"), W("SR_Barrel") }); }
                    break;
                case "smokehouse":
                    l.AddRange(new[] { W("SR_FishRack"), W("SR_FishRack"), W("SR_FishRack"), W("SR_Fireplace"), W("SR_Barrel_Fish"), W("SR_Barrel_Fish"), W("SR_Barrel") });
                    break;
                case "warehouse":
                    l.AddRange(new[] { W("SR_Crate", 4), W("SR_Barrel", 3), W("SR_Sacks", 2), C("SR_Crate", 2), W("SR_CrateBroken"), W("SR_LobsterPot", 2), W("SR_Barrel_Fish") });
                    break;
                case "hut":
                    l.AddRange(new[] { W("SR_Shelf"), W("SR_Barrel_Fish"), W("SR_SmallBed"), W("SR_LobsterPot") });
                    break;
            }
            if (role == "cellar") { l.Clear(); l.AddRange(new[] { W("SR_WineRack"), W("SR_Barrel"), W("SR_Crate"), W("SR_Shelf") }); }
            return l;
        }

        // ====================================================================== placing

        static void Furnish(Built b, System.Random rng)
        {
            var placed = new Dictionary<int, List<Rect>> { { 1, new List<Rect>() }, { 2, new List<Rect>() }, { 3, new List<Rect>() } };
            int stash = 0;
            foreach (var room in b.rooms)
            {
                var res = room.level == 1 ? b.reservedC : room.level == 3 ? b.reservedU : b.reservedG;
                foreach (var want in Recipe(b.p.kind, room.role, rng))
                    for (int k = 0; k < want.count; k++)
                    {
                        if (want.name == "SR_Painting") { HangPainting(b, room, rng); continue; }
                        var at = Fit(b, room, want, res, placed[room.level], rng, out float yaw);
                        if (!at.HasValue) continue;
                        var go = Place(b, room, want.name, at.Value, yaw);
                        if (want.name == "SR_Table" || want.name == "SR_TableRound") Chairs(b, room, want.name, at.Value, yaw, res, placed[room.level], rng);
                        if (Catalog.TryGetValue(want.name, out var pc) && pc.container != null) Searchable(b, go, want.name, pc, ref stash, rng);
                    }
                // a lived-in room: fill the rest along the walls with the household's odds and ends
                var filler = Filler(b.p.kind, room);
                int target = Mathf.RoundToInt(room.r.width * room.r.height / 5f), have = 0;
                foreach (var x in placed[room.level]) if (room.r.Overlaps(x)) have++;
                for (int i = 0; i < target * 3 && have < target && filler.Length > 0; i++)
                {
                    var want = filler[rng.Next(filler.Length)];
                    if (want.name == "SR_Painting") { HangPainting(b, room, rng); have++; continue; }
                    var at = Fit(b, room, want, res, placed[room.level], rng, out float yaw);
                    if (!at.HasValue) continue;
                    var go = Place(b, room, want.name, at.Value, yaw);
                    have++;
                    if (want.name == "SR_TableRound") { Chairs(b, room, want.name, at.Value, yaw, res, placed[room.level], rng); filler = System.Array.FindAll(filler, w => w.name != "SR_TableRound"); }
                    if (Catalog.TryGetValue(want.name, out var pc) && pc.container != null && rng.NextDouble() < 0.45) Searchable(b, go, want.name, pc, ref stash, rng);
                }
            }
            // a special find that found no furniture to sit in: a sea chest by the back wall
            foreach (var u in Uniques)
                if (u.kind == b.p.kind && !usedUniques.Contains(u.id))
                {
                    var room = b.rooms.Find(r => r.level == 2) ?? b.rooms[0];
                    var res = b.reservedG;
                    var at = Fit(b, room, W("SR_SeaChest"), res, placed[2], rng, out float yaw);
                    Vector3 pos = at ?? new Vector3(room.r.center.x, 0f, room.r.center.y);
                    var go = Place(b, room, "SR_SeaChest", pos, yaw);
                    AttachStash(b, go, "SR_SeaChest", "a sea chest", u.id, u.items, u.counts, 0, u.note);
                    usedUniques.Add(u.id);
                }
            // clutter on the floors: a fallen chair, a tipped bucket, scattered papers (lived-in, left in a hurry)
            foreach (var room in b.rooms)
                if (room.level >= 2 && rng.NextDouble() < 0.35)
                {
                    var res = room.level == 3 ? b.reservedU : b.reservedG;
                    var at = Fit(b, room, C("SR_ChairFallen"), res, placed[room.level], rng, out float yaw);
                    if (at.HasValue) Place(b, room, "SR_ChairFallen", at.Value, yaw + rng.Next(0, 360));
                }
        }

        /// <summary>Odds and ends that fill out a room after its main pieces, by household and room.</summary>
        static Want[] Filler(string kind, RoomSpec room)
        {
            if (room.level == 1) return new[] { W("SR_Barrel"), W("SR_Crate"), W("SR_Sacks"), W("SR_WineRack"), W("SR_Shelf"), W("SR_CrateBroken"), W("SR_Barrel_Fish") };
            switch (kind)
            {
                case "warehouse": case "smokehouse": return new[] { W("SR_Crate"), W("SR_Barrel"), W("SR_Sacks"), W("SR_Barrel_Fish"), W("SR_CrateBroken") };
                case "carpenter": case "cooper": if (room.role != "back") return new[] { W("SR_PlankStack"), W("SR_Barrel"), W("SR_Crate"), W("SR_Shelf") }; break;
                case "chandlery": return new[] { W("SR_Shelf"), W("SR_Barrel"), W("SR_Crate"), W("SR_Sacks"), W("SR_LobsterPot") };
                case "school": return new[] { W("SR_Bookcase"), W("SR_CoatRack"), W("SR_Shelf"), W("SR_Painting") };
            }
            bool coast = kind == "fisher" || kind == "netmaker" || kind == "sailor" || kind == "hut" || kind == "poor";
            if (room.level == 3 || room.role == "back" && (kind == "widow" || kind == "fisher"))
                return room.role == "landing"
                    ? new[] { C("SR_TableRound"), W("SR_Bookcase"), W("SR_Dresser"), W("SR_SeaChest"), W("SR_Painting"), W("SR_Shelf"), W("SR_RockingChair"), W("SR_CoatRack") }
                    : new[] { W("SR_SeaChest"), W("SR_Dresser"), W("SR_Washstand"), W("SR_Stool"), W("SR_Painting"), W("SR_Shelf"), W("SR_Bookcase"), W("SR_CoatRack") };
            return coast
                ? new[] { W("SR_Barrel"), W("SR_LobsterPot"), W("SR_Crate"), W("SR_Shelf"), W("SR_Stool"), W("SR_Barrel_Fish"), W("SR_CoatRack"), W("SR_Painting") }
                : new[] { W("SR_Shelf"), W("SR_Bookcase"), W("SR_Barrel"), W("SR_Stool"), W("SR_CoatRack"), W("SR_Painting"), W("SR_Dresser"), W("SR_Crate") };
        }

        /// <summary>
        /// After the NavMesh is baked: a searchable spot the hero can't walk up to (boxed in by furniture, tucked
        /// behind a stairwell) stops being searchable. The town's special finds are never pruned (logged instead).
        /// </summary>
        static void PruneStashes()
        {
            UnityEngine.AI.NavMesh.SamplePosition(new Vector3(SaltreachMap.DuneCrest.x, 12f, SaltreachMap.DuneCrest.z), out var a, 4f, -1);
            int pruned = 0;
            System.Func<SaltStash, bool> reach = s =>
            {
                var sp = s.transform.position;
                if (!UnityEngine.AI.NavMesh.SamplePosition(sp, out var hh, 2.2f, -1) || Mathf.Abs(hh.position.y - sp.y) >= 1.5f) return false;
                var path = new UnityEngine.AI.NavMeshPath();
                return UnityEngine.AI.NavMesh.CalculatePath(a.position, hh.position, -1, path) && path.status == UnityEngine.AI.NavMeshPathStatus.PathComplete && Vector3.Distance(hh.position, sp) < 2.4f;
            };
            foreach (var s in Object.FindObjectsByType<SaltStash>(FindObjectsSortMode.None))
            {
                if (s == null || reach(s)) continue;
                bool unique = System.Array.Exists(Uniques, u => u.id == s.id);
                if (unique)
                {
                    // a special find boxed in: hand it to a reachable spot in the same house instead
                    var house = s.GetComponentInParent<HouseLevels>();
                    SaltStash to = null;
                    if (house != null)
                        foreach (var o in house.GetComponentsInChildren<SaltStash>())
                            if (o != s && !System.Array.Exists(Uniques, u => u.id == o.id) && reach(o)) { to = o; break; }
                    if (to == null) { Debug.LogWarning("[Coast] unreachable find " + s.id + " at " + s.transform.position); continue; }
                    to.id = s.id; to.itemIds = s.itemIds; to.counts = s.counts; to.gold = s.gold; to.note = s.note; to.vanish = s.vanish;
                }
                if (s.transform.parent == null || s.name != "Search") { Debug.LogWarning("[Coast] unreachable find " + s.id + " at " + s.transform.position); continue; }
                Object.DestroyImmediate(s.gameObject);
                pruned++;
            }
            if (pruned > 0) Debug.Log("[Coast] " + pruned + " unreachable searchable spots made plain furniture");
        }

        static Vector2 Size(string name, float yaw)
        {
            var pc = Catalog.TryGetValue(name, out var c) ? c : new Piece { w = 1f, d = 1f, h = 1f };
            bool turned = Mathf.Abs(Mathf.DeltaAngle(yaw, 90f)) < 1f || Mathf.Abs(Mathf.DeltaAngle(yaw, 270f)) < 1f;
            return turned ? new Vector2(pc.d, pc.w) : new Vector2(pc.w, pc.d);
        }

        static bool Free(Rect r, Rect room, List<Rect> res, List<Rect> placed)
        {
            if (r.xMin < room.xMin - 0.01f || r.xMax > room.xMax + 0.01f || r.yMin < room.yMin - 0.01f || r.yMax > room.yMax + 0.01f) return false;
            foreach (var x in res) if (x.Overlaps(r)) return false;
            foreach (var x in placed) if (x.Overlaps(new Rect(r.x - 0.12f, r.y - 0.12f, r.width + 0.24f, r.height + 0.24f))) return false;
            return true;
        }

        /// <summary>Find a spot: against a wall facing into the room, or near the middle. Returns local (x, y, z).</summary>
        static Vector3? Fit(Built b, RoomSpec room, Want want, List<Rect> res, List<Rect> placed, System.Random rng, out float yaw)
        {
            var r = room.r;
            yaw = 0f;
            if (want.where == "center")
            {
                for (int i = 0; i < 14; i++)
                {
                    float y = (rng.Next(4)) * 90f;
                    var sz = Size(want.name, y);
                    float cx = r.center.x + (float)(rng.NextDouble() - 0.5) * r.width * 0.45f, cz = r.center.y + (float)(rng.NextDouble() - 0.5) * r.height * 0.45f;
                    var rect = new Rect(cx - sz.x / 2f, cz - sz.y / 2f, sz.x, sz.y);
                    if (!Free(rect, r, res, placed)) continue;
                    placed.Add(rect); yaw = y;
                    return new Vector3(cx, room.y, cz);
                }
                return null;
            }
            // walls in a random order: back (z max), left, right, front
            int[] sides = { 0, 1, 2, 3 };
            for (int i = 3; i > 0; i--) { int j = rng.Next(i + 1); int tmp = sides[i]; sides[i] = sides[j]; sides[j] = tmp; }
            foreach (int side in sides)
            {
                float y = side == 0 ? 180f : side == 1 ? 90f : side == 2 ? 270f : 0f;
                var sz = Size(want.name, y);
                for (int tries = 0; tries < 10; tries++)
                {
                    float t = (float)rng.NextDouble();
                    float cx, cz;
                    if (side == 0 || side == 3)
                    {
                        cx = Mathf.Lerp(r.xMin + sz.x / 2f, r.xMax - sz.x / 2f, t);
                        cz = side == 0 ? r.yMax - sz.y / 2f - 0.02f : r.yMin + sz.y / 2f + 0.02f;
                    }
                    else
                    {
                        cz = Mathf.Lerp(r.yMin + sz.y / 2f, r.yMax - sz.y / 2f, t);
                        cx = side == 1 ? r.xMin + sz.x / 2f + 0.02f : r.xMax - sz.x / 2f - 0.02f;
                    }
                    var rect = new Rect(cx - sz.x / 2f, cz - sz.y / 2f, sz.x, sz.y);
                    if (!Free(rect, r, res, placed)) continue;
                    // a clear step in front of it, kept clear of everything placed later (no boxed-in chests)
                    const float a = 0.85f;
                    var front = side == 0 ? new Rect(rect.xMin, rect.yMin - a, rect.width, a) : side == 3 ? new Rect(rect.xMin, rect.yMax, rect.width, a)
                              : side == 1 ? new Rect(rect.xMax, rect.yMin, a, rect.height) : new Rect(rect.xMin - a, rect.yMin, a, rect.height);
                    bool clear = true;
                    foreach (var x in placed) if (x.Overlaps(front)) { clear = false; break; }
                    if (!clear) continue;
                    placed.Add(rect); res.Add(front); yaw = y;
                    return new Vector3(cx, room.y, cz);
                }
            }
            return null;
        }

        static void Chairs(Built b, RoomSpec room, string table, Vector3 at, float yaw, List<Rect> res, List<Rect> placed, System.Random rng)
        {
            var ts = Size(table, yaw);
            var spots = new List<Vector4>   // x, z, chair yaw (facing the table)
            {
                new Vector4(at.x, at.z - ts.y / 2f - 0.35f, 0f, 0f), new Vector4(at.x, at.z + ts.y / 2f + 0.35f, 180f, 0f),
                new Vector4(at.x - ts.x / 2f - 0.35f, at.z, 90f, 0f), new Vector4(at.x + ts.x / 2f + 0.35f, at.z, 270f, 0f),
            };
            int n = 0;
            foreach (var s in spots)
            {
                if (n >= 3 || rng.NextDouble() < 0.2) continue;
                var rect = new Rect(s.x - 0.25f, s.y - 0.25f, 0.5f, 0.5f);
                bool ok = rect.xMin > room.r.xMin && rect.xMax < room.r.xMax && rect.yMin > room.r.yMin && rect.yMax < room.r.yMax;
                foreach (var x in res) if (x.Overlaps(rect)) ok = false;
                if (!ok) continue;
                bool fallen = rng.NextDouble() < 0.15;
                Place(b, room, fallen ? "SR_ChairFallen" : "SR_Chair", new Vector3(s.x, room.y, s.y), fallen ? s.z + rng.Next(-60, 60) : s.z + rng.Next(-12, 12));
                n++;
            }
        }

        static void HangPainting(Built b, RoomSpec room, System.Random rng)
        {
            var r = room.r;
            int side = rng.Next(3);   // back, left, right
            float y = room.y + 1.7f;
            Vector3 pos; float yaw;
            if (side == 0) { pos = new Vector3(Mathf.Lerp(r.xMin + 0.6f, r.xMax - 0.6f, (float)rng.NextDouble()), y, r.yMax - 0.04f); yaw = 180f; }
            else if (side == 1) { pos = new Vector3(r.xMin + 0.04f, y, Mathf.Lerp(r.yMin + 0.6f, r.yMax - 0.6f, (float)rng.NextDouble())); yaw = 90f; }
            else { pos = new Vector3(r.xMax - 0.04f, y, Mathf.Lerp(r.yMin + 0.6f, r.yMax - 0.6f, (float)rng.NextDouble())); yaw = 270f; }
            var go = Place(b, room, "SR_Painting", pos, yaw + rng.Next(-4, 4));
        }

        static List<Renderer> Group(Built b, int level) => level == 1 ? b.cellar : level == 3 ? b.upper : b.ground;

        /// <summary>Put a piece in the house (local position and yaw): the Blender model or its stand-in.</summary>
        static GameObject Place(Built b, RoomSpec room, string name, Vector3 local, float yaw)
        {
            var world = b.t.TransformPoint(local);
            float wyaw = b.p.yaw + yaw;
            GameObject go = null;
            string path = Art + "Furniture/" + name + ".fbx";
            string rootPath = Art + name + ".fbx";
            var src = AssetDatabase.LoadAssetAtPath<GameObject>(path) ?? AssetDatabase.LoadAssetAtPath<GameObject>(rootPath);
            if (src != null)
            {
                go = (GameObject)PrefabUtility.InstantiatePrefab(src, b.furn);
                go.transform.position = world; go.transform.rotation = Quaternion.Euler(0f, wyaw, 0f);
            }
            else
            {
                go = new GameObject(name);
                go.transform.SetParent(b.furn, false);
                go.transform.position = world; go.transform.rotation = Quaternion.Euler(0f, wyaw, 0f);
                StandIn(name, go.transform, new System.Random(b.p.seed ^ name.GetHashCode() ^ (int)(local.x * 100f) ^ (int)(local.z * 37f)));
            }
            go.name = name;
            go.isStatic = true;
            foreach (var r in go.GetComponentsInChildren<Renderer>()) { r.gameObject.isStatic = true; Group(b, room.level).Add(r); }
            foreach (var c in go.GetComponentsInChildren<Collider>()) Object.DestroyImmediate(c);
            if (Catalog.TryGetValue(name, out var pc) && pc.solid)
            {
                var col = new GameObject("Blocker"); col.transform.SetParent(go.transform, false); col.layer = wallLayer;
                var bc = col.AddComponent<BoxCollider>(); bc.center = new Vector3(0f, pc.h / 2f, 0f); bc.size = new Vector3(pc.w, Mathf.Max(0.5f, pc.h), pc.d);
            }
            return go;
        }

        static void Searchable(Built b, GameObject go, string name, Piece pc, ref int n, System.Random rng)
        {
            // the town's special finds first
            foreach (var u in Uniques)
                if (u.kind == b.p.kind && u.piece == name && !usedUniques.Contains(u.id))
                {
                    usedUniques.Add(u.id);
                    AttachStash(b, go, name, pc.container, u.id, u.items, u.counts, 0, u.note);
                    n++;
                    return;
                }
            // Most of what's left in Saltreach is nothing: an empty drawer, a mouse-eaten sack. Now and then one apple,
            // a fish, a few coins — never armfuls. (Searching everything should feed you for a day or two, not a chapter.)
            var pool = Pool(b.p.kind);
            var ids = new List<string>(); var counts = new List<int>();
            int gold = 0;
            double r = rng.NextDouble();
            if (r < 0.66) { }                                           // empty
            else if (r < 0.9) { var l = PickOne(pool, rng); if (l != null) { ids.Add(l.id); counts.Add(1); } }
            else if (r < 0.98) gold = SmallGold(b.p.kind, rng);
            else { var l = PickOne(pool, rng); if (l != null) { ids.Add(l.id); counts.Add(1); } gold = SmallGold(b.p.kind, rng); }
            AttachStash(b, go, name, pc.container, b.p.name.Replace(" ", "_") + "_" + n, ids.ToArray(), counts.ToArray(), gold, null);
            n++;
        }

        static void AttachStash(Built b, GameObject go, string name, string label, string id, string[] items, int[] counts, int gold, string note)
        {
            var pc = Catalog.TryGetValue(name, out var c) ? c : new Piece { w = 1f, d = 1f, h = 1f };
            var s = new GameObject("Search");
            s.transform.SetParent(go.transform, false);
            s.layer = interactLayer;
            var bc = s.AddComponent<BoxCollider>(); bc.center = new Vector3(0f, Mathf.Max(0.4f, pc.h / 2f), 0.05f); bc.size = new Vector3(pc.w + 0.2f, Mathf.Max(0.8f, pc.h), pc.d + 0.3f);
            var st = s.AddComponent<SaltStash>();
            st.id = id; st.label = label + " (" + b.p.label + ")"; st.itemIds = items; st.counts = counts; st.gold = gold; st.note = note; st.range = 2.4f;
        }

        // ====================================================================== stand-ins (until the Blender kit is in)

        static readonly Dictionary<string, Material> fm = new Dictionary<string, Material>();
        static Material F(string name, float r, float g, float b, float smooth = 0.15f, float metal = 0f, float glow = 0f)
        {
            if (fm.TryGetValue(name, out var m) && m != null) return m;
            m = Mat("Furn " + name, new Color(r, g, b), smooth, null, metal);
            if (glow > 0f) { m.EnableKeyword("_EMISSION"); m.SetColor("_EmissionColor", new Color(r, g, b) * glow); }
            fm[name] = m;
            return m;
        }

        static void P(Transform t, PrimitiveType type, Vector3 pos, Vector3 size, Material m, Vector3 euler = default(Vector3))
        {
            var g = GameObject.CreatePrimitive(type);
            Object.DestroyImmediate(g.GetComponent<Collider>());
            g.transform.SetParent(t, false);
            g.transform.localPosition = pos; g.transform.localScale = size; g.transform.localRotation = Quaternion.Euler(euler);
            g.GetComponent<Renderer>().sharedMaterial = m;
        }
        static void Bx(Transform t, Vector3 pos, Vector3 size, Material m, Vector3 euler = default(Vector3)) => P(t, PrimitiveType.Cube, pos, size, m, euler);
        static void Cy(Transform t, Vector3 pos, Vector3 size, Material m, Vector3 euler = default(Vector3)) => P(t, PrimitiveType.Cylinder, pos, size, m, euler);
        static void Sp(Transform t, Vector3 pos, Vector3 size, Material m) => P(t, PrimitiveType.Sphere, pos, size, m);

        static void Legs(Transform t, float w, float d, float h, Material m, float th = 0.06f)
        {
            foreach (var sx in new[] { -1f, 1f }) foreach (var sz in new[] { -1f, 1f })
                Bx(t, new Vector3(sx * (w / 2f - th), h / 2f, sz * (d / 2f - th)), new Vector3(th, h, th), m);
        }

        /// <summary>A piece built from simple shapes, base centre at the origin, front toward +z.</summary>
        static void StandIn(string name, Transform t, System.Random rng)
        {
            var wood = F("Wood", 0.45f, 0.33f, 0.22f); var dark = F("DarkWood", 0.28f, 0.2f, 0.14f); var pale = F("PaleWood", 0.62f, 0.52f, 0.38f);
            var linen = F("Linen", 0.82f, 0.79f, 0.7f); var iron = F("Iron", 0.2f, 0.2f, 0.22f, 0.4f, 0.5f); var brass = F("Brass", 0.72f, 0.56f, 0.26f, 0.5f, 0.6f);
            var stone = F("Stone", 0.5f, 0.5f, 0.5f); var pot = F("Pottery", 0.65f, 0.4f, 0.28f); var paper = F("Paper", 0.88f, 0.84f, 0.72f);
            Material[] blankets = { F("BlanketRed", 0.55f, 0.18f, 0.16f), F("BlanketBlue", 0.2f, 0.3f, 0.5f), F("BlanketGreen", 0.25f, 0.4f, 0.28f), F("BlanketOchre", 0.7f, 0.55f, 0.25f) };
            Material[] books = { F("BookRed", 0.5f, 0.15f, 0.12f), F("BookBlue", 0.15f, 0.22f, 0.45f), F("BookGreen", 0.18f, 0.35f, 0.2f), F("BookBrown", 0.4f, 0.28f, 0.16f) };
            var blanket = blankets[rng.Next(blankets.Length)];
            switch (name)
            {
                case "SR_Bed": case "SR_SmallBed":
                {
                    float w = name == "SR_Bed" ? 1f : 0.9f, d = name == "SR_Bed" ? 2f : 1.7f;
                    Bx(t, new Vector3(0f, 0.25f, 0f), new Vector3(w, 0.18f, d), wood);
                    Legs(t, w, d, 0.25f, dark, 0.08f);
                    Bx(t, new Vector3(0f, 0.55f, -d / 2f + 0.04f), new Vector3(w, 0.7f, 0.08f), dark);
                    Bx(t, new Vector3(0f, 0.42f, 0.02f), new Vector3(w - 0.08f, 0.16f, d - 0.12f), linen);
                    Bx(t, new Vector3(0f, 0.53f, -d / 2f + 0.3f), new Vector3(w * 0.6f, 0.1f, 0.3f), linen);
                    Bx(t, new Vector3(0.02f, 0.52f, d * 0.12f), new Vector3(w - 0.04f, 0.06f, d * 0.6f), blanket, new Vector3(0f, rng.Next(-6, 6), 0f));
                    break;
                }
                case "SR_BedDouble":
                    Bx(t, new Vector3(0f, 0.28f, 0f), new Vector3(1.6f, 0.2f, 2.1f), wood);
                    Legs(t, 1.6f, 2.1f, 0.28f, dark, 0.09f);
                    Bx(t, new Vector3(0f, 0.65f, -1.01f), new Vector3(1.6f, 0.9f, 0.1f), dark);
                    Sp(t, new Vector3(0f, 1.1f, -1.01f), new Vector3(0.9f, 0.3f, 0.1f), dark);
                    Bx(t, new Vector3(0f, 0.46f, 0f), new Vector3(1.5f, 0.18f, 1.98f), linen);
                    Bx(t, new Vector3(-0.38f, 0.6f, -0.72f), new Vector3(0.6f, 0.12f, 0.35f), linen);
                    Bx(t, new Vector3(0.38f, 0.6f, -0.72f), new Vector3(0.6f, 0.12f, 0.35f), linen);
                    Bx(t, new Vector3(0f, 0.58f, 0.25f), new Vector3(1.55f, 0.08f, 1.4f), blanket);
                    break;
                case "SR_Crib":
                    Bx(t, new Vector3(0f, 0.35f, 0f), new Vector3(0.7f, 0.08f, 1.1f), pale);
                    for (int i = 0; i < 7; i++) { Bx(t, new Vector3(-0.33f, 0.6f, -0.5f + i * 0.165f), new Vector3(0.03f, 0.5f, 0.03f), pale); Bx(t, new Vector3(0.33f, 0.6f, -0.5f + i * 0.165f), new Vector3(0.03f, 0.5f, 0.03f), pale); }
                    Bx(t, new Vector3(0f, 0.86f, 0f), new Vector3(0.7f, 0.04f, 1.1f), pale);
                    Legs(t, 0.7f, 1.1f, 0.35f, pale, 0.05f);
                    Bx(t, new Vector3(0f, 0.42f, 0.1f), new Vector3(0.6f, 0.06f, 0.8f), blanket);
                    break;
                case "SR_Table":
                    Bx(t, new Vector3(0f, 0.74f, 0f), new Vector3(1.6f, 0.08f, 0.9f), wood);
                    Legs(t, 1.6f, 0.9f, 0.72f, dark, 0.08f);
                    Cy(t, new Vector3(-0.3f, 0.82f, 0.1f), new Vector3(0.22f, 0.04f, 0.22f), pot);
                    Cy(t, new Vector3(0.35f, 0.84f, -0.15f), new Vector3(0.09f, 0.08f, 0.09f), pot);
                    break;
                case "SR_TableRound":
                    Cy(t, new Vector3(0f, 0.72f, 0f), new Vector3(1.1f, 0.03f, 1.1f), wood);
                    Cy(t, new Vector3(0f, 0.36f, 0f), new Vector3(0.12f, 0.36f, 0.12f), dark);
                    Cy(t, new Vector3(0f, 0.03f, 0f), new Vector3(0.6f, 0.03f, 0.6f), dark);
                    if (rng.NextDouble() < 0.6) Cy(t, new Vector3(0.2f, 0.8f, 0.1f), new Vector3(0.08f, 0.06f, 0.08f), pot);
                    break;
                case "SR_Chair":
                    Bx(t, new Vector3(0f, 0.45f, 0f), new Vector3(0.45f, 0.05f, 0.45f), wood);
                    Legs(t, 0.45f, 0.45f, 0.44f, dark, 0.04f);
                    Bx(t, new Vector3(0f, 0.72f, -0.2f), new Vector3(0.45f, 0.5f, 0.04f), wood);
                    break;
                case "SR_ChairFallen":
                {
                    var c = new GameObject("Chair").transform; c.SetParent(t, false); c.localPosition = new Vector3(0f, 0.25f, 0f); c.localRotation = Quaternion.Euler(-90f, 0f, 0f);
                    Bx(c, new Vector3(0f, 0.2f, 0f), new Vector3(0.45f, 0.05f, 0.45f), wood);
                    Bx(c, new Vector3(0f, 0.45f, -0.2f), new Vector3(0.45f, 0.5f, 0.04f), wood);
                    foreach (var sx in new[] { -1f, 1f }) foreach (var sz in new[] { -1f, 1f }) Bx(c, new Vector3(sx * 0.19f, 0f, sz * 0.19f), new Vector3(0.04f, 0.42f, 0.04f), dark);
                    break;
                }
                case "SR_Bench":
                    Bx(t, new Vector3(0f, 0.42f, 0f), new Vector3(1.6f, 0.06f, 0.35f), wood);
                    Bx(t, new Vector3(-0.65f, 0.2f, 0f), new Vector3(0.06f, 0.4f, 0.3f), dark); Bx(t, new Vector3(0.65f, 0.2f, 0f), new Vector3(0.06f, 0.4f, 0.3f), dark);
                    break;
                case "SR_Stool":
                    Cy(t, new Vector3(0f, 0.48f, 0f), new Vector3(0.34f, 0.03f, 0.34f), wood);
                    for (int i = 0; i < 3; i++) { float a = i * 2.094f; Bx(t, new Vector3(Mathf.Sin(a) * 0.11f, 0.23f, Mathf.Cos(a) * 0.11f), new Vector3(0.04f, 0.46f, 0.04f), dark, new Vector3(Mathf.Cos(a) * 6f, 0f, -Mathf.Sin(a) * 6f)); }
                    break;
                case "SR_Wardrobe":
                    Bx(t, new Vector3(0f, 1f, 0f), new Vector3(1.2f, 1.96f, 0.6f), dark);
                    Bx(t, new Vector3(0f, 2.02f, 0f), new Vector3(1.28f, 0.08f, 0.66f), wood);
                    Bx(t, new Vector3(-0.3f, 1.02f, 0.305f), new Vector3(0.56f, 1.8f, 0.02f), wood);
                    Bx(t, new Vector3(0.45f, 1.02f, 0.5f), new Vector3(0.56f, 1.8f, 0.03f), wood, new Vector3(0f, -55f, 0f));   // a door ajar
                    Bx(t, new Vector3(0.2f, 1.2f, 0.12f), new Vector3(0.5f, 0.8f, 0.3f), blanket);   // clothes inside
                    Sp(t, new Vector3(-0.05f, 1.05f, 0.32f), Vector3.one * 0.05f, brass);
                    break;
                case "SR_Dresser":
                    Bx(t, new Vector3(0f, 0.47f, 0f), new Vector3(1.1f, 0.9f, 0.5f), dark);
                    Bx(t, new Vector3(0f, 0.94f, 0f), new Vector3(1.16f, 0.05f, 0.54f), wood);
                    for (int i = 0; i < 3; i++) Bx(t, new Vector3(0f, 0.2f + i * 0.28f, i == 1 ? 0.38f : 0.255f), new Vector3(1.0f, 0.22f, i == 1 ? 0.3f : 0.02f), wood);
                    Cy(t, new Vector3(-0.3f, 1.02f, 0f), new Vector3(0.3f, 0.05f, 0.3f), pot);
                    Cy(t, new Vector3(-0.3f, 1.12f, 0f), new Vector3(0.12f, 0.12f, 0.12f), pot);
                    if (rng.NextDouble() < 0.5) Bx(t, new Vector3(0.3f, 1.12f, -0.15f), new Vector3(0.25f, 0.3f, 0.03f), brass);   // a little mirror
                    break;
                case "SR_Shelf": case "SR_Pantry":
                {
                    float w = name == "SR_Shelf" ? 1.2f : 1.0f, h = name == "SR_Shelf" ? 1.8f : 1.9f, d = name == "SR_Shelf" ? 0.35f : 0.5f;
                    Bx(t, new Vector3(-w / 2f + 0.03f, h / 2f, 0f), new Vector3(0.05f, h, d), dark); Bx(t, new Vector3(w / 2f - 0.03f, h / 2f, 0f), new Vector3(0.05f, h, d), dark);
                    Bx(t, new Vector3(0f, h / 2f, -d / 2f + 0.02f), new Vector3(w, h, 0.03f), wood);
                    for (int i = 0; i < 4; i++)
                    {
                        float y = 0.08f + i * (h - 0.1f) / 3.6f;
                        Bx(t, new Vector3(0f, y, 0f), new Vector3(w - 0.06f, 0.035f, d), dark);
                        int items = rng.Next(1, 4);
                        for (int k = 0; k < items; k++)
                        {
                            float x = -w / 2f + 0.18f + (float)rng.NextDouble() * (w - 0.36f);
                            if (rng.NextDouble() < 0.5) Cy(t, new Vector3(x, y + 0.1f, 0f), new Vector3(0.12f, 0.08f, 0.12f), pot);
                            else Bx(t, new Vector3(x, y + 0.1f, 0f), new Vector3(0.18f, 0.17f, 0.15f), name == "SR_Pantry" ? linen : books[rng.Next(books.Length)]);
                        }
                    }
                    if (name == "SR_Pantry") { Bx(t, new Vector3(-w / 2f - 0.2f, h / 2f, d / 2f), new Vector3(0.03f, h - 0.1f, w / 2f), wood, new Vector3(0f, 60f, 0f)); }
                    break;
                }
                case "SR_Bookcase":
                    Bx(t, new Vector3(0f, 1f, 0f), new Vector3(1.2f, 2f, 0.4f), dark);
                    for (int i = 0; i < 5; i++)
                    {
                        float y = 0.15f + i * 0.38f;
                        Bx(t, new Vector3(0f, y + 0.15f, 0.04f), new Vector3(1.1f, 0.33f, 0.34f), F("Shadow", 0.08f, 0.06f, 0.05f));
                        float x = -0.5f;
                        while (x < 0.48f)
                        {
                            float bw = 0.04f + (float)rng.NextDouble() * 0.05f;
                            if (rng.NextDouble() < 0.85) Bx(t, new Vector3(x + bw / 2f, y + 0.12f, 0.08f), new Vector3(bw, 0.2f + (float)rng.NextDouble() * 0.06f, 0.24f), books[rng.Next(books.Length)], new Vector3(0f, 0f, rng.NextDouble() < 0.08 ? 18f : 0f));
                            x += bw + 0.005f;
                        }
                    }
                    break;
                case "SR_Stove":
                    Bx(t, new Vector3(0f, 0.45f, 0f), new Vector3(0.9f, 0.8f, 0.7f), iron);
                    Bx(t, new Vector3(0f, 0.88f, 0f), new Vector3(0.95f, 0.06f, 0.75f), iron);
                    Bx(t, new Vector3(-0.15f, 0.45f, 0.36f), new Vector3(0.35f, 0.3f, 0.02f), F("Soot", 0.05f, 0.05f, 0.05f));
                    Cy(t, new Vector3(0.25f, 1.8f, -0.2f), new Vector3(0.14f, 0.9f, 0.14f), iron);
                    Cy(t, new Vector3(-0.2f, 1.0f, 0f), new Vector3(0.3f, 0.12f, 0.3f), iron);
                    Legs(t, 0.9f, 0.7f, 0.08f, iron, 0.08f);
                    break;
                case "SR_Fireplace": case "SR_Oven":
                {
                    float w = name == "SR_Oven" ? 2.2f : 1.8f, d = name == "SR_Oven" ? 1.4f : 0.7f, h = name == "SR_Oven" ? 1.8f : 1.6f;
                    Bx(t, new Vector3(0f, h / 2f, 0f), new Vector3(w, h, d), stone);
                    Bx(t, new Vector3(0f, 0.45f, d / 2f - 0.05f), new Vector3(w * 0.5f, 0.8f, 0.12f), F("Soot", 0.05f, 0.05f, 0.05f));
                    Bx(t, new Vector3(0f, h * 0.68f, d / 2f + 0.05f), new Vector3(w + 0.15f, 0.1f, 0.25f), dark);   // mantel
                    Bx(t, new Vector3(0f, h + 0.7f, -d / 4f), new Vector3(w * 0.45f, 1.4f, d * 0.5f), stone);       // chimney breast
                    Cy(t, new Vector3(-w * 0.35f, h * 0.68f + 0.12f, d / 2f + 0.05f), new Vector3(0.05f, 0.1f, 0.05f), brass);
                    Cy(t, new Vector3(w * 0.35f, h * 0.68f + 0.12f, d / 2f + 0.05f), new Vector3(0.05f, 0.1f, 0.05f), brass);
                    Cy(t, new Vector3(0f, 0.15f, d / 2f - 0.15f), new Vector3(0.6f, 0.04f, 0.3f), F("Ash", 0.3f, 0.3f, 0.3f));
                    break;
                }
                case "SR_Desk":
                    Bx(t, new Vector3(0f, 0.75f, 0f), new Vector3(1.3f, 0.06f, 0.7f), dark);
                    Bx(t, new Vector3(-0.45f, 0.37f, 0f), new Vector3(0.38f, 0.72f, 0.64f), dark);
                    Bx(t, new Vector3(0.6f, 0.37f, 0f), new Vector3(0.06f, 0.72f, 0.64f), dark);
                    Bx(t, new Vector3(0f, 1.0f, -0.3f), new Vector3(1.2f, 0.45f, 0.1f), wood);
                    Bx(t, new Vector3(0.1f, 0.79f, 0.08f), new Vector3(0.42f, 0.02f, 0.3f), paper, new Vector3(0f, rng.Next(-20, 20), 0f));
                    Bx(t, new Vector3(-0.3f, 0.81f, 0.1f), new Vector3(0.3f, 0.05f, 0.22f), books[rng.Next(books.Length)]);
                    Cy(t, new Vector3(0.45f, 0.82f, -0.05f), new Vector3(0.06f, 0.04f, 0.06f), F("Ink", 0.05f, 0.05f, 0.1f, 0.6f));
                    break;
                case "SR_SchoolDesk":
                    Bx(t, new Vector3(0f, 0.7f, 0f), new Vector3(1.2f, 0.05f, 0.5f), pale, new Vector3(-8f, 0f, 0f));
                    Legs(t, 1.2f, 0.5f, 0.68f, dark, 0.05f);
                    Bx(t, new Vector3(0f, 0.42f, 0.5f), new Vector3(1.2f, 0.05f, 0.3f), pale);
                    break;
                case "SR_Workbench":
                    Bx(t, new Vector3(0f, 0.85f, 0f), new Vector3(2f, 0.1f, 0.8f), pale);
                    Legs(t, 2f, 0.8f, 0.82f, dark, 0.1f);
                    Bx(t, new Vector3(0f, 0.25f, 0f), new Vector3(1.8f, 0.05f, 0.7f), dark);
                    Bx(t, new Vector3(0.8f, 0.95f, 0.35f), new Vector3(0.2f, 0.12f, 0.15f), iron);
                    Bx(t, new Vector3(-0.3f, 0.92f, 0f), new Vector3(0.45f, 0.03f, 0.06f), iron, new Vector3(0f, 30f, 0f));
                    Bx(t, new Vector3(0.2f, 0.93f, 0.1f), new Vector3(0.25f, 0.05f, 0.08f), dark, new Vector3(0f, -15f, 0f));
                    break;
                case "SR_NetFrame":
                    Bx(t, new Vector3(-0.95f, 0.9f, 0f), new Vector3(0.08f, 1.8f, 0.08f), dark); Bx(t, new Vector3(0.95f, 0.9f, 0f), new Vector3(0.08f, 1.8f, 0.08f), dark);
                    Bx(t, new Vector3(0f, 1.75f, 0f), new Vector3(2f, 0.08f, 0.08f), dark);
                    Bx(t, new Vector3(-0.95f, 0.04f, 0f), new Vector3(0.1f, 0.08f, 0.4f), dark); Bx(t, new Vector3(0.95f, 0.04f, 0f), new Vector3(0.1f, 0.08f, 0.4f), dark);
                    for (int i = 0; i < 9; i++) Bx(t, new Vector3(-0.8f + i * 0.2f, 1.1f, 0f), new Vector3(0.01f, 1.2f, 0.01f), F("Rope", 0.7f, 0.62f, 0.45f));
                    for (int i = 0; i < 6; i++) Bx(t, new Vector3(0f, 0.55f + i * 0.2f, 0f), new Vector3(1.8f, 0.01f, 0.01f), F("Rope", 0.7f, 0.62f, 0.45f));
                    for (int i = 0; i < 4; i++) Sp(t, new Vector3(-0.7f + i * 0.45f, 0.5f, 0.02f), Vector3.one * 0.08f, F("Float", 0.85f, 0.35f, 0.2f));
                    break;
                case "SR_Washstand":
                    Bx(t, new Vector3(0f, 0.8f, 0f), new Vector3(0.6f, 0.05f, 0.45f), wood);
                    Legs(t, 0.6f, 0.45f, 0.78f, dark, 0.04f);
                    Cy(t, new Vector3(0f, 0.86f, 0f), new Vector3(0.38f, 0.05f, 0.38f), linen);
                    Cy(t, new Vector3(0.18f, 0.98f, -0.12f), new Vector3(0.1f, 0.14f, 0.1f), linen);
                    break;
                case "SR_RockingChair":
                    Bx(t, new Vector3(0f, 0.45f, 0f), new Vector3(0.55f, 0.05f, 0.5f), wood);
                    Bx(t, new Vector3(0f, 0.8f, -0.25f), new Vector3(0.55f, 0.7f, 0.05f), wood, new Vector3(-10f, 0f, 0f));
                    foreach (var sx in new[] { -0.25f, 0.25f })
                    {
                        Bx(t, new Vector3(sx, 0.06f, 0f), new Vector3(0.05f, 0.05f, 0.9f), dark);
                        Bx(t, new Vector3(sx, 0.25f, 0.18f), new Vector3(0.04f, 0.4f, 0.04f), dark); Bx(t, new Vector3(sx, 0.25f, -0.18f), new Vector3(0.04f, 0.4f, 0.04f), dark);
                    }
                    Bx(t, new Vector3(0.05f, 0.9f, -0.2f), new Vector3(0.5f, 0.5f, 0.06f), blanket, new Vector3(-10f, 0f, 8f));
                    break;
                case "SR_Rug":
                    Bx(t, new Vector3(0f, 0.012f, 0f), new Vector3(2f, 0.02f, 1.4f), blanket);
                    Bx(t, new Vector3(0f, 0.016f, 0f), new Vector3(1.6f, 0.02f, 1.0f), blankets[(System.Array.IndexOf(blankets, blanket) + 1) % blankets.Length]);
                    break;
                case "SR_CoatRack":
                    Cy(t, new Vector3(0f, 0.9f, 0f), new Vector3(0.05f, 0.9f, 0.05f), dark);
                    Cy(t, new Vector3(0f, 0.03f, 0f), new Vector3(0.4f, 0.03f, 0.4f), dark);
                    Bx(t, new Vector3(0f, 1.25f, 0.08f), new Vector3(0.45f, 0.75f, 0.12f), F("Oilskin", 0.82f, 0.68f, 0.22f, 0.6f));
                    Cy(t, new Vector3(0f, 1.82f, 0f), new Vector3(0.28f, 0.06f, 0.28f), F("Oilskin", 0.82f, 0.68f, 0.22f, 0.6f));
                    break;
                case "SR_WineRack":
                    Bx(t, new Vector3(0f, 0.8f, 0f), new Vector3(1.2f, 1.6f, 0.4f), dark);
                    for (int r = 0; r < 4; r++) for (int c = 0; c < 5; c++)
                        if (rng.NextDouble() < 0.7) Cy(t, new Vector3(-0.48f + c * 0.24f, 0.2f + r * 0.38f, 0.15f), new Vector3(0.09f, 0.14f, 0.09f), F("Bottle", 0.12f, 0.25f, 0.15f, 0.8f), new Vector3(90f, 0f, 0f));
                    break;
                case "SR_Counter":
                    Bx(t, new Vector3(0f, 0.5f, 0f), new Vector3(2.4f, 0.95f, 0.65f), dark);
                    Bx(t, new Vector3(0f, 0.98f, 0f), new Vector3(2.5f, 0.06f, 0.75f), wood);
                    Cy(t, new Vector3(0.7f, 1.06f, 0f), new Vector3(0.1f, 0.06f, 0.1f), pot);
                    Bx(t, new Vector3(-0.6f, 1.04f, 0.05f), new Vector3(0.4f, 0.04f, 0.3f), books[1]);
                    break;
                case "SR_Pew":
                    Bx(t, new Vector3(0f, 0.45f, 0f), new Vector3(2.2f, 0.06f, 0.45f), dark);
                    Bx(t, new Vector3(0f, 0.75f, -0.22f), new Vector3(2.2f, 0.55f, 0.06f), dark);
                    Bx(t, new Vector3(-1.07f, 0.45f, 0f), new Vector3(0.06f, 0.9f, 0.55f), dark); Bx(t, new Vector3(1.07f, 0.45f, 0f), new Vector3(0.06f, 0.9f, 0.55f), dark);
                    break;
                case "SR_SeaChest":
                    Bx(t, new Vector3(0f, 0.28f, 0f), new Vector3(1f, 0.52f, 0.6f), wood);
                    Bx(t, new Vector3(0f, 0.58f, 0f), new Vector3(1.02f, 0.1f, 0.62f), dark);
                    foreach (var sx in new[] { -0.35f, 0.35f }) Bx(t, new Vector3(sx, 0.32f, 0f), new Vector3(0.06f, 0.62f, 0.64f), iron);
                    Bx(t, new Vector3(0f, 0.4f, 0.31f), new Vector3(0.1f, 0.12f, 0.02f), brass);
                    break;
                case "SR_FishRack":
                    Bx(t, new Vector3(-1.05f, 0.95f, 0f), new Vector3(0.08f, 1.9f, 0.08f), dark); Bx(t, new Vector3(1.05f, 0.95f, 0f), new Vector3(0.08f, 1.9f, 0.08f), dark);
                    for (int r = 0; r < 3; r++)
                    {
                        float y = 0.8f + r * 0.5f;
                        Bx(t, new Vector3(0f, y, 0f), new Vector3(2.2f, 0.05f, 0.05f), dark);
                        for (int i = 0; i < 7; i++) if (rng.NextDouble() < 0.8) Bx(t, new Vector3(-0.9f + i * 0.3f, y - 0.2f, 0f), new Vector3(0.1f, 0.35f, 0.04f), F("SmokedFish", 0.55f, 0.36f, 0.18f, 0.4f));
                    }
                    break;
                case "SR_Sacks":
                    for (int i = 0; i < 3; i++) Sp(t, new Vector3(-0.35f + i * 0.35f, 0.3f, (i % 2) * 0.15f), new Vector3(0.45f, 0.6f, 0.4f), F("Sack", 0.7f, 0.62f, 0.45f));
                    break;
                case "SR_Blackboard":
                    Bx(t, new Vector3(0f, 1.3f, 0f), new Vector3(2f, 1.1f, 0.05f), F("Slate", 0.12f, 0.15f, 0.14f));
                    Bx(t, new Vector3(0f, 1.3f, -0.03f), new Vector3(2.1f, 1.2f, 0.04f), dark);
                    Bx(t, new Vector3(-0.3f, 1.4f, 0.03f), new Vector3(0.9f, 0.02f, 0.01f), F("Chalk", 0.9f, 0.9f, 0.88f)); Bx(t, new Vector3(-0.2f, 1.3f, 0.03f), new Vector3(1.1f, 0.02f, 0.01f), F("Chalk", 0.9f, 0.9f, 0.88f));
                    break;
                case "SR_PlankStack":
                    for (int i = 0; i < 5; i++) Bx(t, new Vector3((float)(rng.NextDouble() - 0.5) * 0.1f, 0.06f + i * 0.11f, 0f), new Vector3(2.4f, 0.1f, 0.25f + (i % 2) * 0.5f), pale, new Vector3(0f, rng.Next(-3, 3), 0f));
                    break;
                case "SR_Sawhorse":
                    Bx(t, new Vector3(0f, 0.75f, 0f), new Vector3(1.2f, 0.1f, 0.12f), pale);
                    foreach (var sx in new[] { -0.5f, 0.5f }) { Bx(t, new Vector3(sx, 0.37f, 0.12f), new Vector3(0.06f, 0.8f, 0.06f), dark, new Vector3(-15f, 0f, 0f)); Bx(t, new Vector3(sx, 0.37f, -0.12f), new Vector3(0.06f, 0.8f, 0.06f), dark, new Vector3(15f, 0f, 0f)); }
                    break;
                case "SR_BarrelStaves":
                    for (int i = 0; i < 9; i++) { float a = i * 0.7f; Bx(t, new Vector3(Mathf.Sin(a) * 0.3f, 0.05f + (i % 3) * 0.04f, Mathf.Cos(a) * 0.3f), new Vector3(0.1f, 0.03f, 0.8f), pale, new Vector3(0f, a * 57f, 0f)); }
                    Cy(t, new Vector3(0.2f, 0.3f, -0.2f), new Vector3(0.6f, 0.02f, 0.6f), iron, new Vector3(70f, 0f, 0f));
                    break;
                case "SR_Painting":
                    Bx(t, new Vector3(0f, 0f, 0f), new Vector3(0.8f, 0.6f, 0.04f), dark);
                    Bx(t, new Vector3(0f, -0.08f, 0.022f), new Vector3(0.7f, 0.24f, 0.01f), F("PaintSea", 0.18f, 0.33f, 0.45f));
                    Bx(t, new Vector3(0f, 0.1f, 0.022f), new Vector3(0.7f, 0.2f, 0.01f), F("PaintSky", 0.7f, 0.65f, 0.55f));
                    Bx(t, new Vector3(0.12f, -0.02f, 0.03f), new Vector3(0.12f, 0.14f, 0.01f), F("PaintSail", 0.85f, 0.82f, 0.75f));
                    break;
                default:
                    Bx(t, new Vector3(0f, 0.5f, 0f), new Vector3(1f, 1f, 1f), wood);
                    break;
            }
        }
    }
}
