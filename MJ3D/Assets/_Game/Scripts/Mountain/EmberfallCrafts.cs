using System.Collections.Generic;

namespace Ashvale.Mountain
{
    /// <summary>
    /// What Emberfall's craftspeople make and buy (Chapter VIII, design "Getting things made"; plain data, tested). Not a
    /// shop: you bring what a thing is made of, and pay a fee for the work. Each one makes what they're good at (some
    /// several things, some one), and each buys their own kind of material for gold (furs to the furrier, ore to the
    /// smith, crystal to the mages). Ids are permanent (saves).
    /// </summary>
    public static class EmberfallCrafts
    {
        public const string Furrier = "furrier", Smith = "smith", Gearmaker = "gearmaker", Mage = "mage";
        public const string ServicePrefix = "c8_craft_";

        public class Need { public string item; public int count; public Need(string i, int c) { item = i; count = c; } }

        public class Recipe
        {
            public string key, title, line, result;
            public int count = 1, fee;
            public readonly List<Need> needs = new List<Need>();
            public Recipe Needs(string item, int count) { needs.Add(new Need(item, count)); return this; }
        }

        public class Buy { public string item; public int price; public Buy(string i, int p) { item = i; price = p; } }

        // ---- materials (from the mountain's animals and the mine)
        public const string WolfPelt = "item_wolf_pelt", RamFleece = "item_ram_fleece", BearPelt = "item_bear_pelt", CatPelt = "item_cat_pelt", YetiFur = "item_yeti_fur";
        public const string IronOre = "item_iron_ore", SilverOre = "item_silver_ore", CrystalShard = "item_crystal_shard", BlueCrystal = "item_blue_crystal", Glowstone = "item_glowstone";
        // ---- what they make
        public const string FurHat = "item_fur_hat", FurMittens = "item_fur_mittens", FurBoots = "item_fur_boots", FurCloak = "item_fur_cloak", YetiCloak = "item_yeti_cloak";
        /// <summary>Fur trousers, for the legs' slot (2026-11-19).</summary>
        public const string FurTrousers = "item_c8_fur_trousers";
        public const string IronPickaxe = "item_pickaxe_iron", IceAxe = "item_ice_axe", Crampons = "item_crampons", Pitons = "item_pitons";
        public const string Rope = "item_climbing_rope", Goggles = "item_snow_goggles", GasMask = "item_gas_mask";
        public const string MineChartItem = "item_mine_chart";
        /// <summary>Chapter VIII's weapon tier: Odran's forge (sword, sabre, axe) and the tower's staff.</summary>
        public const string Broadsword = "item_c8_greyspine_sword", SilverSabre = "item_c8_silver_sabre", WarAxe = "item_c8_mountain_axe", CrystalStaff = "item_c8_crystal_staff";
        /// <summary>The tower's spells (taught as spellbooks).</summary>
        public const string WarmthAuraSkill = "skill_c8_warmth_aura", IceSpikeSkill = "skill_c8_ice_spike", FrozenGroundSkill = "skill_c8_frozen_ground";
        public static string BookOf(string skillId) => "item_book_" + skillId;
        public const string StonePickaxe = "item_pickaxe_stone", MinerHat = "item_miner_hat", WoolCap = "item_wool_cap", WoolCloak = "item_wool_cloak";
        /// <summary>Woodcutting (2026-11-16): Odran's felling axe (in the hands: trees come down), a felled tree's log (30 kg), and
        /// the firewood a log is split into on the village's chopping block (two pieces make a campfire).</summary>
        public const string FellingAxe = "item_c8_felling_axe", Log = "item_c8_log", Firewood = "item_c8_firewood";
        /// <summary>A worn-out felling axe left in the guest house's chest (2026-11-18): enough left in it for two trees or so.</summary>
        public const string OldAxe = "item_c8_old_axe", OldAxeStored = "ch8_old_axe_stored";

        public static string Name(string who)
        {
            switch (who)
            {
                case Furrier: return "Hilde Varn, the furrier";
                case Smith: return "Odran Kell, the smith";
                case Mage: return "Master Ilvane, of the tower";
                default: return "Sefa Lind, the gear-maker";
            }
        }

        /// <summary>What <paramref name="who"/> can make.</summary>
        public static List<Recipe> For(string who)
        {
            var list = new List<Recipe>();
            switch (who)
            {
                case Furrier:   // (twice the pelts since 2026-11-17, the user: warm clothes must cost real hunting)
                    list.Add(new Recipe { key = "fur_hat", title = "Fur Hat", result = FurHat, fee = 20, line = "\"Wolf's warmer than it looks. Ears and all, if you like.\"" }.Needs(WolfPelt, 2));
                    list.Add(new Recipe { key = "fur_mittens", title = "Fur Mittens", result = FurMittens, fee = 15, line = "\"Cat fur inside, so your fingers still work.\"" }.Needs(CatPelt, 2));
                    list.Add(new Recipe { key = "fur_boots", title = "Fur Boots", result = FurBoots, fee = 25, line = "\"Fleece in the boots, two layers. Wet feet up there are dead feet.\"" }.Needs(RamFleece, 4));
                    list.Add(new Recipe { key = "fur_trousers", title = "Fur Trousers", result = FurTrousers, fee = 30, line = "\"Wolf outside, fleece in. The wind gets up a man's legs first, you'll find.\"" }.Needs(WolfPelt, 2).Needs(RamFleece, 2));
                    list.Add(new Recipe { key = "fur_cloak", title = "Fur Cloak", result = FurCloak, fee = 60, line = "\"A bear's pelt and two wolves' for the hood. That'll see you through most nights.\"" }.Needs(BearPelt, 2).Needs(WolfPelt, 4));
                    list.Add(new Recipe { key = "yeti_cloak", title = "Yeti-Fur Trousers", result = YetiCloak, fee = 120, line = "\"You brought me THAT? Then you'll have the warmest legs in the Greyspine. Nothing gets through it.\"" }.Needs(YetiFur, 4).Needs(BearPelt, 2));
                    break;
                case Smith:
                    list.Add(new Recipe { key = "pick_iron", title = "Iron Pickaxe", result = IronPickaxe, fee = 40, line = "\"Stone breaks on silver. Iron doesn't. Bring me the ore and I'll beat you a proper head.\"" }.Needs(IronOre, 4));
                    list.Add(new Recipe { key = "ice_axe", title = "Ice Axe", result = IceAxe, fee = 45, line = "\"Short haft, a pick and an adze. You'll climb ice walls with it — or you'll fall off them.\"" }.Needs(IronOre, 3).Needs(HeartShard, 1).Needs(MorneIrons, 1));
                    // (made on the fur boots since 2026-11-25, the user: "the crampons need the winter boots: the same boots come back
                    // with the crampons on them, one item"; the id stays item_crampons for the saves)
                    list.Add(new Recipe { key = "crampons", title = "Fur Boots with Crampons", result = Crampons, fee = 45, line = "\"Leave me your fur boots. I'll rivet the spikes on, and you'll walk the ice like a goat.\"" }.Needs(FurBoots, 1).Needs(IronOre, 3).Needs(HeartShard, 1).Needs(MorneIrons, 1));
                    list.Add(new Recipe { key = "broadsword", title = "Greyspine Broadsword", result = Broadsword, fee = 80, line = "\"Mountain iron, silver in the edge so it holds. Better than anything you'll find lying about in this country.\"" }.Needs(IronOre, 4).Needs(SilverOre, 2));
                    list.Add(new Recipe { key = "silver_sabre", title = "Silver Sabre", result = SilverSabre, fee = 80, line = "\"Light and quick. Silver bends where iron snaps. For a hand that's faster than it is strong.\"" }.Needs(SilverOre, 3).Needs(IronOre, 1));
                    list.Add(new Recipe { key = "war_axe", title = "Mountain War Axe", result = WarAxe, fee = 90, line = "\"Two hands, a long haft, a head that'll split a bear's skull. Don't say I didn't warn you about the weight.\"" }.Needs(IronOre, 6).Needs(SilverOre, 1));
                    list.Add(new Recipe { key = "felling_axe", title = "Felling Axe", result = FellingAxe, fee = 25, line = "\"A woodcutter's axe: ash haft, one good bit. Any sound tree on this mountain will come down to it. Split the logs on the block by my forge.\"" }.Needs(IronOre, 2));
                    list.Add(new Recipe { key = "pitons", title = "Pitons", result = Pitons, fee = 30, line = "\"Iron pegs to drive into the rock. You hang your life on these, so I make them well.\"" }.Needs(IronOre, 2).Needs(SilverOre, 1));
                    break;
                case Mage:
                    list.Add(new Recipe { key = "book_warmth", title = "Spellbook: Warmth Aura", result = BookOf(WarmthAuraSkill), fee = 60, line = "\"The first thing every child in the tower learns. Up here it's the difference between a cold night and the last one.\"" }.Needs(CrystalShard, 3).Needs(Glowstone, 2).Needs("item_ectoplasm", 2));   // (the mine's crystals, not the blue: the user, 2026-11-19, "the blue is only found at the chapter's end")
                    list.Add(new Recipe { key = "book_ice_spike", title = "Spellbook: Ice Spike", result = BookOf(IceSpikeSkill), fee = 80, line = "\"Clean crystal holds the cold. I'll write it into the pages for you; the rest is practice.\"" }.Needs(CrystalShard, 4).Needs(GlowcapPatch.Item, 2).Needs("item_spirit_dust", 2));   // (and the ghosts' leavings: the user, 2026-11-19)
                    list.Add(new Recipe { key = "crystal_staff", title = "Blue Crystal Staff", result = CrystalStaff, fee = 110, line = "\"Clean crystal on a blackwood staff. Every spell you cast through it comes out stronger.\"" }.Needs(BlueCrystal, 3).Needs(CrystalShard, 2));
                    list.Add(new Recipe { key = "book_frozen_ground", title = "Spellbook: Frozen Ground", result = BookOf(FrozenGroundSkill), fee = 120, line = "\"Freeze the ground under a charging bear and it stops being your problem. Mostly.\"" }.Needs(CrystalShard, 5).Needs(GlowcapPatch.Item, 2).Needs("item_ectoplasm", 3));
                    break;
                case Gearmaker:
                    list.Add(new Recipe { key = "rope", title = "Climbing Rope", result = Rope, fee = 35, line = "\"Braided hide, thirty fathoms. Strong enough to hold you and your pack over a drop.\"" }.Needs(WolfPelt, 1).Needs(RamFleece, 2));
                    list.Add(new Recipe { key = "goggles", title = "Snow Goggles", result = Goggles, fee = 30, line = "\"Silver rims, slits of smoked glass. In a blizzard you'll see a few steps further — and the snow won't blind you.\"" }.Needs(SilverOre, 1).Needs(CatPelt, 1));
                    list.Add(new Recipe { key = "mine_chart", title = "Miner's Chart", result = MineChartItem, fee = 25, line = "\"A scraped hide on a board, a stick of charcoal, a little compass. Draw the tunnels as you walk them, or you'll walk them forever.\"" }.Needs(WolfPelt, 1).Needs(IronOre, 1));
                    list.Add(new Recipe { key = "gas_mask", title = "Gas Mask", result = GasMask, fee = 50, line = "\"Leather, a glowstone filter, charcoal. The mine breathes poison in places. This breathes for you.\"" }.Needs(Glowstone, 1).Needs(WolfPelt, 1).Needs(CrystalShard, 1));
                    break;
            }
            return list;
        }

        /// <summary>What <paramref name="who"/> buys, and for how much each.</summary>
        public static List<Buy> Buys(string who)
        {
            var list = new List<Buy>();
            switch (who)
            {
                // (2026-11-18, the user: pelts dearer still, and what the monsters leave worth 10 to 20 g here)
                case Furrier: list.Add(new Buy(WolfPelt, 22)); list.Add(new Buy(CatPelt, 25)); list.Add(new Buy(RamFleece, 16)); list.Add(new Buy(BearPelt, 60)); list.Add(new Buy(YetiFur, 140));
                              list.Add(new Buy("item_c10_bat_wing", 12)); list.Add(new Buy("item_bones", 10)); break;
                case Smith: list.Add(new Buy(IronOre, 9)); list.Add(new Buy(SilverOre, 22)); break;
                case Mage: list.Add(new Buy(BlueCrystal, 35)); list.Add(new Buy(CrystalShard, 25)); list.Add(new Buy(GlowcapPatch.Item, 15));
                           list.Add(new Buy("item_ectoplasm", 20)); list.Add(new Buy("item_spirit_dust", 18)); break;
                case Gearmaker: list.Add(new Buy(Glowstone, 18)); list.Add(new Buy("item_spider_silk", 16)); list.Add(new Buy("item_crawler_chitin", 14)); break;
                default: list.Add(new Buy(Glowstone, 18)); break;
            }
            return list;
        }

        /// <summary>What the ice axe and the crampons are made of besides iron (the user, 2026-11-17: "the climbing gear
        /// that the chapter needs can be made, but only from what the golem drops and an item for the last main quest"):
        /// a shard of the golem's heart-crystal (it gives two, with the medallion), and Vaelor's old climbing irons (Wren
        /// gives two, with his map). So the ice walls open only after the mine and the secret room.</summary>
        public const string HeartShard = "item_c8_heart_shard", MorneIrons = "item_c8_morne_irons";
        /// <summary>The chapter's scroll of teleportation (the user, 2026-11-17: "add a teleportation scroll in this chapter;
        /// it can be bought, or got from a chest in the mine; it takes you back to the village"): read by a fire in the
        /// mountains or by a safe corner's fire in the mine, it sets him down on Emberfall's square.</summary>
        public const string HearthScroll = "item_c8_scroll_emberfall";
        /// <summary>The chance a mine chest holds one.</summary>
        public const float ScrollChestChance = 0.12f;
        /// <summary>Pieces of firewood the crossing's list asks for.</summary>
        public const int ManifestFirewood = 12;
        /// <summary>The flag that ticks a thing off the crossing's list (a to-do line of the quest).</summary>
        public static string GotFlag(string item) => "ch8_got_" + item;

        /// <summary>Everything the manifest asks for (Bram Coldwater's list): the full kit for the high crossing.</summary>
        public static readonly string[] Manifest = { FurHat, FurMittens, FurBoots, FurCloak, IceAxe, Crampons, Rope, Pitons, Goggles };
    }
}
