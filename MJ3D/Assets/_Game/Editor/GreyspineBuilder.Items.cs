using Ashvale.Items;
using Ashvale.Mountain;
using Ashvale.Stats;
using UnityEditor;
using UnityEngine;

namespace Ashvale.EditorTools
{
    /// <summary>Chapter VIII's items and small prefabs: sticks and flint for a campfire, the campfire itself.</summary>
    public static partial class GreyspineBuilder
    {
        const string ItemDir = "Assets/_Game/Data/Items/Greyspine";
        public const string FlintItem = "item_flint";
        public const string CaveFishRaw = "item_c8_cave_fish_raw", CaveFishCooked = "item_c8_cave_fish_cooked";

        static ItemDefinition Item(string id, string name, string desc, ItemCategory cat, string icon, Color c, int value, float weight, int stack)
        {
            if (!AssetDatabase.IsValidFolder(ItemDir)) AssetDatabase.CreateFolder("Assets/_Game/Data/Items", "Greyspine");
            string path = ItemDir + "/" + id + ".asset";
            var d = AssetDatabase.LoadAssetAtPath<ItemDefinition>(path);
            if (d == null) { d = ScriptableObject.CreateInstance<ItemDefinition>(); AssetDatabase.CreateAsset(d, path); }
            d.id = id; d.displayName = name; d.description = desc; d.category = cat; d.slot = EquipSlot.None;
            d.value = value; d.weight = weight; d.maxStack = stack; d.iconColor = c;
            d.icon = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/_Game/Art/Resources/Icons/" + icon + ".png");
            EditorUtility.SetDirty(d);
            Register(d);
            return d;
        }

        static void Register(ItemDefinition d)
        {
            var db = AssetDatabase.LoadAssetAtPath<GameDatabase>("Assets/_Game/Data/GameDatabase.asset");
            if (db == null) return;
            var so = new SerializedObject(db);
            var list = so.FindProperty("items");
            for (int i = 0; i < list.arraySize; i++) if (list.GetArrayElementAtIndex(i).objectReferenceValue == d) return;
            list.arraySize++;
            list.GetArrayElementAtIndex(list.arraySize - 1).objectReferenceValue = d;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        static void MakeItems()
        {
            Item(StickPile.SticksItem, "Dry Sticks", "Dead wood from under the trees, dry enough to burn. Three of them and a flint make a campfire.",
                 ItemCategory.Material, "item_sticks", new Color(0.55f, 0.42f, 0.28f), 1, 0.3f, 30);   // (own icons for the three woods, 2026-11-17)
            var flint = Item(FlintItem, "Flint and Steel", "A striker and a chip of flint in a leather pouch. Use it with three dry sticks in your pack to light a fire where you stand: " +
                 "it warms you, dries you, and you can rest and save by it while it burns.", ItemCategory.Consumable, "item_gunner_flint", new Color(0.6f, 0.6f, 0.62f), 15, 0.2f, 1);
            flint.firestarter = true;
            EditorUtility.SetDirty(flint);
            MakeCraftItems();
            MakeSpells();
        }

        /// <summary>The mountain's materials, and what Emberfall's craftspeople make from them (<see cref="EmberfallCrafts"/>).</summary>
        static void MakeCraftItems()
        {
            var M = ItemCategory.Material;
            Item(EmberfallCrafts.WolfPelt, "Snow Wolf Pelt", "Thick white fur off a snow wolf. The furrier makes hats and cloaks of it; the gear-maker braids rope.", M, "item_jackal_pelt", new Color(0.86f, 0.86f, 0.88f), 22, 1f, 10);
            Item(EmberfallCrafts.RamFleece, "Ram Fleece", "Coarse, oily mountain wool. Warm even when wet.", M, "item_wool_wrap", new Color(0.82f, 0.78f, 0.66f), 16, 0.8f, 10);
            Item(EmberfallCrafts.BearPelt, "Bear Pelt", "A great heavy hide. Enough for a cloak.", M, "item_jackal_pelt", new Color(0.36f, 0.26f, 0.18f), 60, 3f, 5);
            Item(EmberfallCrafts.CatPelt, "Mountain Cat Pelt", "Soft, spotted, very warm. Good for mittens and goggle straps.", M, "item_jackal_pelt", new Color(0.7f, 0.66f, 0.56f), 25, 0.7f, 10);
            Item(EmberfallCrafts.YetiFur, "Yeti Fur", "Long, coarse, grey-white hair off the thing that walks the high crossing. Nothing in the Greyspine is warmer.", M, "item_jackal_pelt", new Color(0.88f, 0.9f, 0.94f), 140, 2f, 5);
            // (iron ore is Chapter I's item_iron_ore, reused)
            Item(EmberfallCrafts.SilverOre, "Silver Ore", "Grey rock veined with bright metal. Only an iron pick cuts it.", M, "item_iron_ore", new Color(0.78f, 0.8f, 0.84f), 22, 1.5f, 20);
            Item(EmberfallCrafts.CrystalShard, "Violet Crystal Shard", "A sliver of the bad crystal the government mined out. It hums faintly and stings the skin. The mages pay for it.", M, "item_glow_crystal", new Color(0.62f, 0.3f, 0.85f), 25, 0.3f, 10);
            Item(EmberfallCrafts.BlueCrystal, "Blue Cave Crystal", "A clean blue crystal from caves the mine never reached. The mages prize it. Light as a feather; you keep it close.", M, "item_glow_crystal", new Color(0.4f, 0.65f, 1f), 35, 0.02f, 10);   // (light, and kept: 2026-11-18)
            Item(GlowcapPatch.Item, "Glowcap", "A cap of the pale fungus that grows in the mine's grottos. It glows a soft blue-green, even picked. The tower pays for them.", M, GlowcapPatch.Item, new Color(0.55f, 0.95f, 0.9f), 18, 0.1f, 30);   // (18 g since 2026-11-17: "too cheap" next to pelts and wood)   // (picked by hand, 2026-11-17)
            // the blind fish of the cave river are food (the user, 2026-11-24): raw, cook it at a fire like the trout
            var caveFishCooked = Item(CaveFishCooked, "Cooked Cave Fish", "A pale cave fish done over the fire. Soft, white and a little sweet. Better than it looks.",
                 ItemCategory.Consumable, CaveFishCooked, new Color(0.9f, 0.8f, 0.62f), 6, 0.3f, 100);
            caveFishCooked.restoreHunger = 0.22f; EditorUtility.SetDirty(caveFishCooked);
            var caveFishRaw = Item(CaveFishRaw, "Raw Cave Fish", "A blind white fish from the river under the mountain, no eyes at all. Cook it at a fire before you eat it.",
                 M, CaveFishRaw, new Color(0.84f, 0.87f, 0.93f), 3, 0.4f, 20);
            caveFishRaw.cooksInto = caveFishCooked; EditorUtility.SetDirty(caveFishRaw);
            Item(EmberfallCrafts.Glowstone, "Glowstone", "A lump of rock that glows a soft blue-white on its own.", M, "item_glow_crystal", new Color(0.6f, 0.9f, 1f), 18, 0.8f, 10);

            ItemDefinition Wear(string id, string name, string desc, EquipSlot slot, string icon, Color c, int value, float cold, float armor, bool storm = false)
            {
                var d = Item(id, name, desc, ItemCategory.Armor, icon, c, value, 1f, 1);
                // (they wear out: over the days, and torn by blows, as cloth does everywhere in the game: HeroInventory.Wear.
                // The user, 2026-11-17: "clothes must wear with time, and more when something does physical damage")
                d.slot = slot; d.coldProtection = cold; d.armor = armor; d.stormProtection = storm; d.maxDurability = 100f;
                EditorUtility.SetDirty(d); return d;
            }
            Wear(EmberfallCrafts.FurHat, "Fur Hat", "Snow-wolf fur with ear flaps. Keeps the cold off your head.", EquipSlot.Helmet, "item_leather_cap", new Color(0.86f, 0.86f, 0.88f), 60, 0.12f, 2f);
            Wear(EmberfallCrafts.FurMittens, "Fur Mittens", "Cat fur inside, leather out. Your fingers still work.", EquipSlot.Gloves, "item_leather_gloves", new Color(0.72f, 0.66f, 0.56f), 45, 0.1f, 1f);
            Wear(EmberfallCrafts.FurTrousers, "Fur Trousers", "Wolf fur over a fleece lining, from waist to boot. The wind can't get up your legs.", EquipSlot.Legs, "item_c8_fur_trousers", new Color(0.6f, 0.52f, 0.42f), 70, 0.12f, 2f);   // (the legs' slot, 2026-11-19)
            Wear(EmberfallCrafts.FurBoots, "Fur Boots", "Fleece-lined to the calf. Dry feet are live feet.", EquipSlot.Boots, "item_furlined_boots", new Color(0.62f, 0.5f, 0.38f), 60, 0.12f, 2f);
            Wear(EmberfallCrafts.FurCloak, "Fur Cloak", "Bear hide with a wolf-fur hood. Sees you through most mountain nights.", EquipSlot.Chest, "item_fur_cloak", new Color(0.45f, 0.34f, 0.24f), 160, 0.3f, 4f);
            // (trousers since 2026-11-24, the user: "it's like trousers: a trousers icon and name, not a cloak"; the id stays
            // item_yeti_cloak for the saves. The warmest legs on the mountain: more than the fur trousers' 0.12.)
            Wear(EmberfallCrafts.YetiCloak, "Yeti-Fur Trousers", "Long grey-white hair over a bear's hide, waist to boot. Nothing in the Greyspine keeps your legs warmer.", EquipSlot.Legs, "item_yeti_cloak", new Color(0.86f, 0.88f, 0.92f), 400, 0.2f, 4f);
            Wear(EmberfallCrafts.WoolCap, "Wool Cap", "Knitted, a little thin. Better than nothing.", EquipSlot.Helmet, "item_leather_cap", new Color(0.55f, 0.24f, 0.2f), 40, 0.05f, 0.5f);
            Wear(EmberfallCrafts.WoolCloak, "Wool Cloak", "A plain wool cloak. It keeps a little warmth in, until the wind finds it.", EquipSlot.Chest, "item_wool_cloak", new Color(0.4f, 0.38f, 0.42f), 120, 0.12f, 1f);   // (120: bought, 300 g, dearer than the pelts and fee of a fur cloak; 2026-11-18)
            Wear(EmberfallCrafts.Goggles, "Snow Goggles", "Silver rims, smoked glass. You see further in a blizzard and the snow can't blind you.", EquipSlot.Face, "item_sand_goggles", new Color(0.75f, 0.78f, 0.82f), 70, 0.02f, 0f, true);
            var hat = Wear(EmberfallCrafts.MinerHat, "Miner's Hat", "A leather cap with an oil lamp on the front. Lights the way while both hands are busy. Refill it with lantern oil.", EquipSlot.Helmet, "item_miner_hat", new Color(0.5f, 0.38f, 0.22f), 80, 0.04f, 2f);   // (its own icon, 2026-11-18: the cap's looked like bones)
            // a cone of light ahead (HeroLight's head lamp), burning as long as a lantern on a fill of oil (2026-11-17)
            // (half a lantern's oil, 2026-11-18, the user: "the miner's hat works like a lantern, only less oil fits"; it doesn't
            // wear, its bar is its oil)
            hat.lightRange = 11f; hat.lightIntensity = 1.6f; hat.burnSeconds = 900f; hat.secondsPerFlask = 180f; hat.maxDurability = 100f;   // (a flask: 3 min, the user 2026-11-18)
            EditorUtility.SetDirty(hat);

            ItemDefinition Gear(string id, string name, string desc, string icon, Color c, int value, float weight)
            {
                var d = Item(id, name, desc, ItemCategory.Misc, icon, c, value, weight, 1);
                d.travelGear = true; EditorUtility.SetDirty(d); return d;
            }
            Gear(EmberfallCrafts.IceAxe, "Ice Axe", "A short haft with a pick and an adze. With it you can climb ice walls.", "item_boarding_axe", new Color(0.6f, 0.62f, 0.66f), 90, 1.2f);
            // the fur boots with Odran's spikes riveted on (2026-11-25): worn on the feet, as warm as the fur boots
            Wear(EmberfallCrafts.Crampons, "Fur Boots with Crampons", "Your fur boots with iron spikes riveted under the soles. As warm as ever, and the ice won't throw you any more.", EquipSlot.Boots, "item_crampons", new Color(0.62f, 0.52f, 0.42f), 150, 0.12f, 2.5f);
            Gear(EmberfallCrafts.Rope, "Climbing Rope", "Thirty fathoms of braided hide. Lets you get down drops and through the places a rope opens.", "item_sunpriest_rope", new Color(0.62f, 0.5f, 0.34f), 70, 2f);
            Gear(EmberfallCrafts.Pitons, "Pitons", "Iron pegs to hammer into the rock and hang a rope from.", "item_iron_ore", new Color(0.6f, 0.6f, 0.62f), 60, 0.8f);
            Gear(EmberfallCrafts.MineChartItem, "Miner's Chart", "A scraped hide on a board, charcoal and a little compass. Carry it in the old mine and you draw each tunnel as you walk it; Tab to look.", "item_saltreach_sketch", new Color(0.72f, 0.62f, 0.45f), 50, 0.5f);
            // worn on the face, and only worn it works (the user, 2026-11-19; it used to work from the pack)
            var mask = Wear(EmberfallCrafts.GasMask, "Gas Mask", "Leather and a glowstone filter, worn over the face. In the mine's poison pockets it breathes for you.", EquipSlot.Face, "item_gas_mask", new Color(0.4f, 0.36f, 0.3f), 100, 0f, 0f);   // (its own icon, 2026-11-19: the salt mask looked like carnival glasses)
            mask.weight = 0.6f; mask.travelGear = false; EditorUtility.SetDirty(mask);

            ItemDefinition Pick(string id, string name, string desc, Color c, int value, float damage)
            {
                var d = Item(id, name, desc, ItemCategory.Weapon, id, c, value, 3f, 1);   // (their own icons since 2026-11-17: a pick looked like an axe)
                // (the picks and the felling axe wear: at every blow in a fight, and at every stroke of work: the user, 2026-11-17)
                d.slot = EquipSlot.Weapon; d.twoHanded = true; d.damage = damage; d.attackInterval = 1.25f; d.range = 1.6f; d.maxDurability = 100f;
                EditorUtility.SetDirty(d); return d;
            }
            ItemDefinition Weapon(string id, string name, string desc, string icon, Color c, int value, float weight, GearRole role, bool twoHanded,
                                  float damage, float interval, float range, StatRequirement need, params StatBonus[] bonus)
            {
                var d = Item(id, name, desc, ItemCategory.Weapon, icon, c, value, weight, 1);
                d.slot = EquipSlot.Weapon; d.role = role; d.twoHanded = twoHanded; d.damage = damage; d.attackInterval = interval; d.range = range;
                d.maxDurability = 100f; d.canRollRarity = false; d.requirements = new[] { need }; d.bonuses = bonus;
                EditorUtility.SetDirty(d); return d;
            }
            // Chapter VIII's weapon tier (Emberfall's forge and tower): above Maren's and the Pit's, below the champions' prizes
            Weapon(EmberfallCrafts.Broadsword, "Greyspine Broadsword", "Odran Kell's work: a wide blade of mountain iron with silver in the edge, and a blue stone in the pommel.",
                   "item_worn_shortsword", new Color(0.72f, 0.75f, 0.82f), 420, 3.6f, GearRole.Warrior, false, 18f, 1.0f, 1.6f, new StatRequirement(Stat.Strength, 20), new StatBonus(Stat.Strength, 3f));
            Weapon(EmberfallCrafts.SilverSabre, "Silver Sabre", "A curved silver blade with a shell guard. Light and very quick: a sabre for a fast hand.",
                   "item_duelist_sabre", new Color(0.8f, 0.84f, 0.9f), 420, 2.6f, GearRole.Rogue, false, 13f, 0.62f, 1.45f, new StatRequirement(Stat.Dexterity, 20), new StatBonus(Stat.CritChance, 0.05f));
            Weapon(EmberfallCrafts.WarAxe, "Mountain War Axe", "A long ash haft and a broad bearded head. Two hands, slow, and it hits like a falling tree.",
                   "item_boarding_axe", new Color(0.6f, 0.62f, 0.66f), 480, 5.5f, GearRole.Warrior, true, 26f, 1.3f, 1.7f, new StatRequirement(Stat.Strength, 24));
            Weapon(EmberfallCrafts.CrystalStaff, "Blue Crystal Staff", "Blackwood and iron claws holding a shard of clean blue crystal. Every spell cast through it comes out stronger.",
                   "item_ember_staff", new Color(0.55f, 0.75f, 1f), 500, 2.4f, GearRole.Mage, true, 9f, 1.0f, 1.9f, new StatRequirement(Stat.Intelligence, 20),
                   new StatBonus(Stat.SpellPower, 0f, 0.35f), new StatBonus(Stat.MaxMana, 40f));
            // woodcutting (2026-11-16): the felling axe (in the hands, two-handed like the picks), logs and firewood
            // a worn old axe in the guest house's chest (the user, 2026-11-18: "a chest has an axe, but one that's enough to
            // fell a couple of trees and then breaks"): a tree takes 5 strokes at 0.5 wear each, so 6 lasts two trees and
            // gives out early in the third
            var oldAxe = Pick(EmberfallCrafts.OldAxe, "Old Felling Axe", "Someone's worn-out woodcutter's axe, the haft cracked and bound with wire. A couple of trees left in it, no more. Two hands.", new Color(0.5f, 0.45f, 0.38f), 12, 9f);
            oldAxe.maxDurability = 6f; EditorUtility.SetDirty(oldAxe);
            var axe = Pick(EmberfallCrafts.FellingAxe, "Felling Axe", "A woodcutter's axe: an ash haft and one good bit. With it in your hands a sound tree comes down, and leaves logs. Two hands.", new Color(0.6f, 0.52f, 0.4f), 70, 10f);
            axe.weight = 2.5f; EditorUtility.SetDirty(axe);
            Item(EmberfallCrafts.Log, "Log", "A felled tree's trunk, limbed and cut through. Very heavy. Split it on Emberfall's chopping block for firewood.", M, "item_c8_log", new Color(0.42f, 0.3f, 0.2f), 20, 30f, 4);   // (30 kg: the user, 2026-11-16; first 15)
            var hearthScroll = Item(EmberfallCrafts.HearthScroll, "Scroll of the Hearth", "A strip of birch bark written in soot and sealed with pine pitch, the Emberfall way. Read it anywhere in the old mine and it carries you back to Emberfall's square. Under the open sky it won't take hold.",
                                    ItemCategory.Misc, "item_scroll_teleport", new Color(0.6f, 0.8f, 1f), 10, 0.15f, 5);
            hearthScroll.teleportsToTown = true;   // (worth 10: 25 g at Gerd's, 2026-11-18) hearthScroll.shortLabel = "EMB"; EditorUtility.SetDirty(hearthScroll);
            Item(EmberfallCrafts.Firewood, "Firewood", "Split, dry firewood. Two pieces and a flint make a campfire.", M, "item_c8_firewood", new Color(0.85f, 0.7f, 0.45f), 9, 2.5f, 30);   // (2.5 kg: the six from a log weigh 15 kg, the user, 2026-11-17)
            Pick(EmberfallCrafts.StonePickaxe, "Stone Pickaxe", "A stone head lashed to a haft. Cuts iron ore and glowstone; breaks on anything harder. Two hands.", new Color(0.5f, 0.48f, 0.45f), 30, 7f);
            Pick(EmberfallCrafts.IronPickaxe, "Iron Pickaxe", "A proper iron head. Cuts silver and the crystal's last shards. Two hands, and it hits like a hammer.", new Color(0.62f, 0.64f, 0.68f), 120, 13f);
        }

        /// <summary>Resources/Mountain/MadeCampfire: the forest kit's ring of stones with a few logs; the fire, light and
        /// sound are added by <see cref="MadeCampfire"/> at runtime.</summary>
        static void MakeCampfirePrefab()
        {
            const string dir = "Assets/_Game/Art/Resources/Mountain";
            if (!AssetDatabase.IsValidFolder(dir)) AssetDatabase.CreateFolder("Assets/_Game/Art/Resources", "Mountain");
            var root = new GameObject("MadeCampfire");
            var ring = AssetDatabase.LoadAssetAtPath<GameObject>(ForestKitSetup.Dir + "/FK_CampRing.fbx");
            if (ring != null) { var r = (GameObject)PrefabUtility.InstantiatePrefab(ring, root.transform); r.transform.localScale = Vector3.one * 0.8f; PrefabUtility.UnpackPrefabInstance(r, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction); }
            root.layer = LayerMask.NameToLayer("Interactable");
            var col = root.AddComponent<SphereCollider>(); col.radius = 0.8f; col.center = Vector3.up * 0.3f; col.isTrigger = false;
            root.AddComponent<WarmthSource>().radius = 3.5f;
            root.AddComponent<MadeCampfire>();
            PrefabUtility.SaveAsPrefabAsset(root, dir + "/MadeCampfire.prefab");
            Object.DestroyImmediate(root);
        }

        /// <summary>Piles of dry sticks under the trees of a region (fewer up in the snow).</summary>
        static void StickPiles(Transform parent, Shape sh)
        {
            var f = new GameObject("Stick Piles").transform; f.SetParent(parent, false);
            var src = AssetDatabase.LoadAssetAtPath<GameObject>(GreyspineKitSetup.Dir + "/GK_StickBundle.fbx");
            var rng = new System.Random(8300 + sh.index);
            float H = RegionHalf;
            int want = sh.index == GreyspineStory.Foothills ? 26 : sh.index == GreyspineStory.HighPass ? 20 : 12, n = 0;
            for (int i = 0; i < want * 20 && n < want; i++)
            {
                // near the way, so they're found: 6–20 m off it
                float z = (float)(rng.NextDouble() * 2 - 1) * (H - 40f);
                float x = sh.WayX(z) + (rng.NextDouble() < 0.5 ? -1f : 1f) * (6f + (float)rng.NextDouble() * 14f);
                if (sh.shelfR > 0f && new Vector2(x - sh.shelf.x, z - sh.shelf.y).magnitude < sh.shelfR) continue;
                float dx = sh.HeightAt(x + 1f, z) - sh.HeightAt(x - 1f, z), dz = sh.HeightAt(x, z + 1f) - sh.HeightAt(x, z - 1f);
                if (Mathf.Atan(Mathf.Sqrt(dx * dx + dz * dz) * 0.5f) * Mathf.Rad2Deg > 28f) continue;
                var go = new GameObject("Sticks");
                go.transform.SetParent(f, false);
                go.transform.localPosition = new Vector3(x, sh.HeightAt(x, z), z);
                go.transform.localRotation = Quaternion.Euler(0f, (float)rng.NextDouble() * 360f, 0f);
                if (src != null) { var m = (GameObject)PrefabUtility.InstantiatePrefab(src, go.transform); m.transform.localScale = Vector3.one; }
                go.layer = LayerMask.NameToLayer("Interactable");
                var c = go.AddComponent<SphereCollider>(); c.radius = 0.7f; c.center = Vector3.up * 0.25f; c.isTrigger = false;
                go.AddComponent<StickPile>();
                n++;
            }
        }

        /// <summary>A traveller who didn't make it, near the foothills' start: his pack still holds flint and some sticks.</summary>
        static void StartCache(Transform parent, Shape sh)
        {
            float z = -RegionHalf + 62f, x = sh.WayX(z) + 5f;
            var go = new GameObject("Frozen Traveller's Pack");
            go.transform.SetParent(parent, false);
            go.transform.localPosition = new Vector3(x, sh.HeightAt(x, z), z);
            var bag = AssetDatabase.LoadAssetAtPath<GameObject>(GreyspineKitSetup.Dir + "/GK_Pack.fbx");
            if (bag != null) PrefabUtility.InstantiatePrefab(bag, go.transform);
            go.layer = LayerMask.NameToLayer("Interactable");
            var c = go.AddComponent<SphereCollider>(); c.radius = 0.9f; c.center = Vector3.up * 0.3f; c.isTrigger = false;
            var fi = go.AddComponent<FoundItem>();
            fi.id = "start_pack"; fi.items = new[] { FlintItem, StickPile.SticksItem }; fi.counts = new[] { 1, 3 };
            fi.message = "A pack by the trail, half under the frost. Whoever carried it never got further. Inside: flint and steel, and a few dry sticks.";
        }
    }
}
