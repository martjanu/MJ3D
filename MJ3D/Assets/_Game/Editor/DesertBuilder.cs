using System.Collections.Generic;
using Ashvale.AI;
using Ashvale.Combat;
using Ashvale.Desert;
using Ashvale.Dialogue;
using Ashvale.Economy;
using Ashvale.Items;
using Ashvale.Npc;
using Ashvale.Quests;
using Ashvale.Skills;
using Ashvale.Stats;
using Ashvale.World;
using Unity.AI.Navigation;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Ashvale.EditorTools
{
    /// <summary>
    /// Chapter II: the Sunscar desert. "Ashvale/Build Desert Data" creates the items, enemies, loot, shops, advanced
    /// skill books, residents, dialogues and quests; "Ashvale/Build Desert Scene" builds Desert.unity — a 640 m sand
    /// terrain ringed by a deep chasm, the pueblo village of Sunwell around its pool, points of interest (red rocks,
    /// the bone field, a far oasis, the sealed Temple of the Sun and the Weeping Canyon), the climate, the
    /// wandering-enemy spawner, NPC spots and shops, a baked NavMesh and the painted world map. Run Data first.
    /// </summary>
    public static partial class DesertBuilder
    {
        const string ScenePath = "Assets/_Game/Scenes/Chapter2 Sunscar/Desert.unity";
        const string ItemDir = "Assets/_Game/Data/Items", EnemyDir = "Assets/_Game/Data/Enemies", LootDir = "Assets/_Game/Data/Loot";
        const string ShopDir = "Assets/_Game/Data/Shops", SkillDir = "Assets/_Game/Data/Skills", NpcDir = "Assets/_Game/Data/Npcs", DlgDir = "Assets/_Game/Data/Dialogues", QuestDir = "Assets/_Game/Data/Quests";
        const string MatDir = "Assets/_Game/Materials/Desert";
        public const float Half = 320f;

        // ====================================================================== DATA

        [MenuItem("Ashvale/Build Desert Data")]
        public static void BuildData()
        {
            var db = AssetDatabase.LoadAssetAtPath<GameDatabase>("Assets/_Game/Data/GameDatabase.asset");
            var items = new List<ItemDefinition>();
            ItemDefinition I(string id, string name, ItemCategory cat, string desc, int value, float weight, Color c, int stack = 1)
            {
                var d = Item(id); d.displayName = name; d.category = cat; d.description = desc; d.value = value; d.weight = weight; d.iconColor = c; d.maxStack = stack;
                d.shortLabel = name.Substring(0, 2).ToUpperInvariant(); d.slot = EquipSlot.None; d.icon = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/_Game/Art/Resources/Icons/" + id + ".png");
                items.Add(d); return d;
            }
            var water = I("item_waterskin", "Waterskin", ItemCategory.Consumable, "A goatskin of cool well water. The desert takes it back fast.", 6, 1f, new Color(0.45f, 0.65f, 0.9f), 5);
            water.restoreWater = 0.6f;
            var pulp = I("item_cactus_pulp", "Cactus Pulp", ItemCategory.Consumable, "Sticky, bitter, wonderfully cold. Cools the body and wets the throat.", 3, 0.3f, new Color(0.45f, 0.75f, 0.4f), 10);
            pulp.bodyTemperature = -0.35f; pulp.restoreWater = 0.12f;
            var tea = I("item_hot_tea", "Desert Sage Tea", ItemCategory.Consumable, "Brewed hot in a clay flask. Warms you through on a freezing night.", 5, 0.5f, new Color(0.8f, 0.5f, 0.3f), 5);
            tea.bodyTemperature = 0.4f; tea.restoreWater = 0.2f;
            var dates = I("item_dried_dates", "Dried Dates", ItemCategory.Consumable, "Sweet and keeps for months. Travellers' bread.", 3, 0.3f, new Color(0.55f, 0.32f, 0.18f), 10);
            dates.restoreHunger = 0.3f;
            var map = I("item_sunscar_map", "Map of the Sunscar", ItemCategory.Misc, "Pell's best map, only slightly wrong. Press Tab to study it.", 60, 0.2f, new Color(0.85f, 0.75f, 0.5f));
            var robe = I("item_desert_robe", "Desert Robe", ItemCategory.Armor, "Layered pale linen that breathes. Keeps the sun off your skin.", 70, 2f, new Color(0.9f, 0.85f, 0.7f));
            robe.slot = EquipSlot.Chest; robe.armor = 2f; robe.heatProtection = 0.35f; robe.coldProtection = 0.1f; robe.maxDurability = 80f;
            var hat = I("item_sun_hat", "Wide Sun Hat", ItemCategory.Armor, "Woven reed, wide as a cart wheel. Shade you can wear.", 35, 0.6f, new Color(0.85f, 0.7f, 0.4f));
            hat.slot = EquipSlot.Helmet; hat.armor = 0.5f; hat.heatProtection = 0.2f; hat.maxDurability = 60f;
            var boots = I("item_furlined_boots", "Fur-lined Boots", ItemCategory.Armor, "Hot by day, a blessing by night.", 45, 1.4f, new Color(0.55f, 0.4f, 0.28f));
            boots.slot = EquipSlot.Boots; boots.armor = 1.5f; boots.coldProtection = 0.15f; boots.heatProtection = 0.05f; boots.maxDurability = 80f;
            var veil = I("item_sand_veil", "Sand Veil", ItemCategory.Misc, "A fine veil for the face. Travel gear: protects from the heat while carried.", 25, 0.2f, new Color(0.8f, 0.75f, 0.65f));
            veil.travelGear = true; veil.heatProtection = 0.1f;
            var goggles = I("item_sand_goggles", "Sand Goggles", ItemCategory.Misc, "Smoked glass in leather. Travel gear: sandstorms can't blind or slow you while you carry them.", 90, 0.3f, new Color(0.4f, 0.35f, 0.3f));
            goggles.travelGear = true; goggles.stormProtection = true;
            var wrap = I("item_wool_wrap", "Wool Night Wrap", ItemCategory.Armor, "A heavy wool blanket-cloak, knotted round the neck like an amulet. Wear it and the desert night can't get through — but no real amulet while you do.", 160, 1.5f, new Color(0.6f, 0.35f, 0.3f));
            wrap.slot = EquipSlot.Amulet; wrap.travelGear = false; wrap.coldProtection = 0.5f; wrap.maxStack = 1;
            var camp = I("item_camp_kit", "Camp Kit", ItemCategory.Misc, "Tent, flint, pot and a bedroll. Use it in the open desert to pitch camp: sleep safely, save, and wake there if the Sunscar kills you. Needed for the coast road.", 380, 4f, new Color(0.55f, 0.5f, 0.35f));
            var chart = I("item_star_chart", "Star Chart", ItemCategory.Quest, "Yara's chart of the night sky. In the desert, the stars are the only road.", 0, 0.1f, new Color(0.5f, 0.6f, 0.95f));
            var sting = I("item_scorpion_stinger", "Scorpion Stinger", ItemCategory.Material, "Still dripping. Mesa uses the venom in antidotes.", 8, 0.2f, new Color(0.45f, 0.25f, 0.15f), 20);
            var skin = I("item_snake_skin", "Snake Skin", ItemCategory.Material, "A shed cobra skin, patterned like sunlight on water.", 10, 0.2f, new Color(0.6f, 0.55f, 0.3f), 20);
            var pelt = I("item_jackal_pelt", "Jackal Pelt", ItemCategory.Material, "Rough, sandy fur. Ahrin makes warm wraps from it.", 9, 0.8f, new Color(0.7f, 0.5f, 0.3f), 20);
            var shell = I("item_scarab_shell", "Scarab Shell", ItemCategory.Material, "Iridescent green-gold. Children trade them like coins.", 5, 0.1f, new Color(0.3f, 0.6f, 0.4f), 20);

            // advanced spells (the desert is far deadlier than the Hollow)
            var books = new List<ItemDefinition>();
            var skills = new List<SkillDefinition>();
            void Book(string baseSkill, string id, string name, string desc, float dmgMul, float manaMul, System.Action<SkillDefinition> tweak)
            {
                var src = AssetDatabase.LoadAssetAtPath<SkillDefinition>(SkillDir + "/" + baseSkill + ".asset");
                if (src == null) { foreach (var g in AssetDatabase.FindAssets("t:SkillDefinition")) { var s0 = AssetDatabase.LoadAssetAtPath<SkillDefinition>(AssetDatabase.GUIDToAssetPath(g)); if (s0.id == baseSkill) { src = s0; break; } } }
                if (src == null) { Debug.LogWarning("[Desert] base skill missing " + baseSkill); return; }
                string path = System.IO.Path.GetDirectoryName(AssetDatabase.GetAssetPath(src)).Replace('\\', '/') + "/" + id + ".asset";
                var sk = AssetDatabase.LoadAssetAtPath<SkillDefinition>(path);
                if (sk == null) { sk = Object.Instantiate(src); AssetDatabase.CreateAsset(sk, path); }
                else EditorUtility.CopySerialized(src, sk);
                sk.name = id; sk.id = id; sk.displayName = name; sk.description = desc;
                sk.baseDamage = src.baseDamage * dmgMul; sk.manaCost = src.manaCost * manaMul; sk.healAmount = src.healAmount * dmgMul;
                tweak(sk);
                EditorUtility.SetDirty(sk);
                skills.Add(sk);
                var b = I("item_book_" + id, "Tome: " + name, ItemCategory.SkillBook, "An advanced spell from the desert schools. " + desc, 240, 1f, sk.color, 5);
                b.teachesSkill = sk;
                books.Add(b);
            }
            Book("skill_fireball_1", "skill_inferno", "Inferno Orb", "A slow sun of fire that bursts over a wide area.", 2.1f, 1.8f, s => { s.radius = Mathf.Max(3.5f, s.radius * 1.6f); s.projectileScale = Mathf.Min(1.5f, s.projectileScale * 1.6f); s.cooldown = Mathf.Max(s.cooldown, 2.5f); });
            Book("skill_chainlightning_1", "skill_storm_chain", "Storm Chain", "Lightning that leaps between six foes.", 1.8f, 1.6f, s => { s.chainJumps = 6; s.chainRange = s.chainRange * 1.3f; });
            Book("skill_frostnova_1", "skill_glacial_burst", "Glacial Burst", "A wide ring of ice that freezes enemies solid for a moment.", 1.9f, 1.6f, s => { s.radius = s.radius * 1.5f; s.rootSeconds = Mathf.Max(2.5f, s.rootSeconds); });
            Book("skill_holylight_1", "skill_radiance", "Radiance", "A pillar of sunlight that heals you and sears the dead.", 1.9f, 1.5f, s => { s.radius = Mathf.Max(4f, s.radius * 1.4f); });

            // enemies
            var proto = AssetDatabase.LoadAssetAtPath<EnemyDefinition>(EnemyDir + "/CaveSpider.asset");
            if (proto == null) foreach (var g in AssetDatabase.FindAssets("t:EnemyDefinition")) { proto = AssetDatabase.LoadAssetAtPath<EnemyDefinition>(AssetDatabase.GUIDToAssetPath(g)); break; }
            var gear = new List<ItemDefinition>();
            var cap = AssetDatabase.LoadAssetAtPath<LootTable>(LootDir + "/Loot_SkeletonCaptain.asset");
            if (cap != null && cap.gearPool != null) gear.AddRange(cap.gearPool);
            gear.Add(robe); gear.Add(hat); gear.Add(boots);
            LootTable Loot(string name, int gmin, int gmax, float gearChance, params LootEntry[] e)
            {
                string p = LootDir + "/" + name + ".asset";
                var t = AssetDatabase.LoadAssetAtPath<LootTable>(p);
                if (t == null) { t = ScriptableObject.CreateInstance<LootTable>(); AssetDatabase.CreateAsset(t, p); }
                t.goldMin = gmin; t.goldMax = gmax; t.entries = e; t.gearChance = gearChance; t.gearPool = gear.ToArray();
                EditorUtility.SetDirty(t); return t;
            }
            LootEntry E(ItemDefinition it, float ch, int mn = 1, int mx = 1) => new LootEntry { item = it, chance = ch, min = mn, max = mx };
            EnemyDefinition Enemy(string asset, string id, string name, CreatureKind kind, Color color, float hp, float armor, float speed, float dmg, float range, float windup, float cd,
                                  float poison, int xp, float scale, LootTable loot, CreatureTag tags = CreatureTag.Beast)
            {
                string p = EnemyDir + "/" + asset + ".asset";
                var d = AssetDatabase.LoadAssetAtPath<EnemyDefinition>(p);
                if (d == null) { d = Object.Instantiate(proto); AssetDatabase.CreateAsset(d, p); }
                else EditorUtility.CopySerialized(proto, d);
                d.name = asset; d.id = id; d.displayName = name; d.creature = kind; d.color = color; d.visualPrefab = null; d.tags = tags;
                d.maxHealth = hp; d.armor = armor; d.moveSpeed = speed; d.attackDamage = dmg; d.attackRange = range; d.windup = windup; d.attackCooldown = cd;
                d.poisonPerSecond = poison; d.poisonSeconds = poison > 0f ? 4f : 0f; d.xp = xp; d.scale = scale; d.lootTable = loot;
                d.isRanged = false; d.aggroRange = 13f; d.leashRange = 45f; d.relentless = false; d.role = EnemyRole.None;
                EditorUtility.SetDirty(d); return d;
            }
            var lScorp = Loot("Loot_Scorpion", 4, 12, 0.06f, E(sting, 0.6f), E(water, 0.15f));
            var lGiant = Loot("Loot_GiantScorpion", 25, 60, 0.35f, E(sting, 1f, 2, 3), E(goggles, 0.08f));
            var lCobra = Loot("Loot_Cobra", 4, 12, 0.06f, E(skin, 0.6f), E(pulp, 0.2f));
            var lJackal = Loot("Loot_Jackal", 2, 8, 0.04f, E(pelt, 0.55f));
            var lScarab = Loot("Loot_Scarab", 0, 3, 0.01f, E(shell, 0.4f));
            var lVulture = Loot("Loot_Vulture", 2, 6, 0.03f, E(dates, 0.2f));
            var scorpion = Enemy("Scorpion", "enemy_scorpion", "Sand Scorpion", CreatureKind.Scorpion, new Color(0.7f, 0.5f, 0.28f), 110f, 6f, 3.6f, 14f, 1.4f, 0.55f, 1.6f, 4f, 30, 1.15f, lScorp);
            var giant = Enemy("GiantScorpion", "enemy_giant_scorpion", "Giant Scorpion", CreatureKind.Scorpion, new Color(0.45f, 0.22f, 0.15f), 340f, 12f, 3.2f, 26f, 2.2f, 0.75f, 2f, 6f, 95, 2f, lGiant);
            var cobra = Enemy("Cobra", "enemy_cobra", "Desert Cobra", CreatureKind.Snake, new Color(0.62f, 0.55f, 0.25f), 80f, 2f, 4f, 16f, 1.6f, 0.4f, 1.5f, 6f, 28, 1.2f, lCobra);
            var jackal = Enemy("Jackal", "enemy_jackal", "Jackal", CreatureKind.Jackal, new Color(0.75f, 0.55f, 0.32f), 70f, 2f, 5.6f, 11f, 1.3f, 0.35f, 1.2f, 0f, 18, 1.1f, lJackal);
            var scarab = Enemy("Scarab", "enemy_scarab", "Scarab", CreatureKind.Scarab, new Color(0.2f, 0.45f, 0.3f), 26f, 4f, 4.6f, 5f, 1f, 0.3f, 1f, 0f, 6, 0.8f, lScarab);
            var vulture = Enemy("Vulture", "enemy_vulture", "Vulture", CreatureKind.Vulture, new Color(0.35f, 0.3f, 0.28f), 60f, 1f, 6f, 9f, 1.6f, 0.4f, 1.4f, 0f, 16, 1f, lVulture);
            giant.knockback = 3f;

            // shops
            ShopDefinition Shop(string id, string name, string keeper, string greet, ItemCategory[] buys, params StockEntry[] stock)
            {
                string p = ShopDir + "/" + id + ".asset";
                var s = AssetDatabase.LoadAssetAtPath<ShopDefinition>(p);
                if (s == null) { s = ScriptableObject.CreateInstance<ShopDefinition>(); AssetDatabase.CreateAsset(s, p); }
                s.id = id; s.shopName = name; s.keeper = keeper; s.greeting = greet; s.buys = buys; s.stock = stock; s.refreshDays = 2; s.repairs = id == "shop_desert_outfitter";
                EditorUtility.SetDirty(s); return s;
            }
            StockEntry S(ItemDefinition it, int mn, int mx, float ch = 1f) => new StockEntry { item = it, min = mn, max = mx, chance = ch };
            var bags = new List<StockEntry>();
            foreach (var bid in new[] { "item_small_bag", "item_soldiers_pack", "item_thiefs_satchel", "item_arcane_satchel" }) { var b = Item(bid, false); if (b != null) bags.Add(S(b, 1, 1, 0.8f)); }
            var trader = Shop("shop_desert_trader", "Pell's Caravan Goods", "Pell", "Water, dates, maps, and everything a fool needs to cross the Sunscar. Buy twice what you think.", new ItemCategory[0],
                S(water, 4, 8), S(dates, 4, 8), S(pulp, 3, 6), Always(S(map, 1, 1)), S(veil, 1, 2), S(goggles, 1, 1, 0.8f), S(camp, 1, 1), S(Item("item_torch", false), 2, 4));
            var outfit = new List<StockEntry> { S(robe, 1, 2), S(hat, 1, 2), S(boots, 1, 2), S(wrap, 1, 2), S(veil, 1, 1) };
            outfit.AddRange(bags);
            var outfitter = Shop("shop_desert_outfitter", "Ahrin's Loom", "Ahrin", "Cloth for the sun, wool for the night, and bags for everything between.", new[] { ItemCategory.Armor, ItemCategory.Material },
                outfit.ToArray());
            var healerStock = new List<StockEntry> { S(tea, 2, 5), S(pulp, 2, 4) };
            foreach (var pid in new[] { "item_minor_health_potion", "item_minor_mana_potion", "item_regen_draught", "item_stamina_tonic" }) { var it = Item(pid, false); if (it != null) healerStock.Add(S(it, 2, 5)); }
            foreach (var b in books) healerStock.Add(S(b, 1, 1, 0.85f));
            var healer = Shop("shop_desert_healer", "Mesa's Remedies", "Mesa", "Remedies for the body, and for those who can read, the old desert spells.", new[] { ItemCategory.Consumable, ItemCategory.Material, ItemCategory.SkillBook },
                healerStock.ToArray());

            // residents
            var npcs = new List<NpcDefinition>();
            npcs.Add(Npc("oshane", "Elder Oshane", "Elder of Sunwell", "Old, unhurried, remembers every storm. Knows more of the world than she lets on.", new Color(0.6f, 0.3f, 0.25f), 0.95f, "elder_seat", "on the terrace", ElderDialogue()));
            npcs.Add(Npc("pell", "Pell", "Caravan trader", "A talker, a haggler, a collector of rumours from every caravan.", new Color(0.35f, 0.5f, 0.6f), 1.05f, "pell_stall", "at his stall", PellDialogue(), "shop_desert_trader"));
            npcs.Add(Npc("ahrin", "Ahrin", "Weaver and outfitter", "Quiet, exact, measures you with her eyes before you speak.", new Color(0.65f, 0.25f, 0.35f), 0.95f, "ahrin_stall", "at the loom", AhrinDialogue(), "shop_desert_outfitter"));
            npcs.Add(Npc("mesa", "Mesa", "Healer", "Warm, blunt, smells of sage. Has seen what the sun does to foolish travellers.", new Color(0.4f, 0.55f, 0.35f), 1f, "mesa_door", "at her door", MesaDialogue(), "shop_desert_healer"));
            npcs.Add(Npc("talo", "Talo", "Keeper of the pool", "Young, serious, guards the village's water like treasure. Because it is.", new Color(0.3f, 0.45f, 0.75f), 1.05f, "talo_pool", "by the pool", TaloDialogue()));
            npcs.Add(Npc("yara", "Yara", "Scout", "Lean, sun-dark, laughs at danger and never at the desert.", new Color(0.55f, 0.45f, 0.3f), 1f, "yara_gate", "at the south gate", YaraDialogue()));
            npcs.Add(Npc("pip_desert", "Pip", "Smith's apprentice (far from home)", "Pip from Ashvale! Scared, sunburnt, very glad to see a familiar face.", new Color(0.6f, 0.5f, 0.3f), 0.85f, "pip_plaza", "in the plaza", PipDialogue()));

            // quests
            var quests = new List<QuestDefinition>();
            quests.Add(Quest(DesertManager.FindVillageQuest, "Find Shelter", true, "Yourself",
                "Sand in every direction and the sun climbing. You won't last long out here. Someone has piled stones into cairns — people pass this way. Follow them and find shelter before the heat finds you.",
                "You made it.", null, null, Rw(0, 120, 0, null, 0),
                Obj(ObjectiveKind.Flag, "poi_village", 1, "Follow the stone cairns to a village")));
            quests.Add(Quest(DesertManager.ReturnHomeQuest, "Return Home", true, "Yourself",
                "The light threw you across the world, into a desert under a burning sky. Ashvale is somewhere far to the north, and so — maybe — is everyone you know. Find a way home.",
                "There is no road home yet. Prepare for the crossing.", null, null, Rw(0, 0, 0, null, 0),
                Obj(ObjectiveKind.Flag, "ch2_outfit_ready", 1, "Gather a full outfit for the crossing (robe, hat, boots, wrap, veil, goggles, camp kit)"),
                Obj(ObjectiveKind.Flag, "ch3_departure", 1, "Cross the Sunscar to the port (Chapter III)")));
            quests.Add(Quest("q_ch2_land", "The Lay of the Land", true, "Elder Oshane",
                "Oshane wants you to learn the desert before it learns you. See the red rocks, the bone field and the far oasis with your own eyes. Pell sells maps.",
                "Tell Elder Oshane what you saw.", null, "ch2_arrived", Rw(60, 180, 20, null, 0),
                Obj(ObjectiveKind.Flag, "poi_redrocks", 1, "Find the Red Rocks (east)"),
                Obj(ObjectiveKind.Flag, "poi_bones", 1, "Find the Bone Field (south-west)"),
                Obj(ObjectiveKind.Flag, "poi_far_oasis", 1, "Find the Far Oasis (north-west)")));
            quests.Add(Quest("q_ch2_tracks", "Tracks in the Sand", false, "Yara",
                "Jackal packs have been circling the village at night. Yara wants five of them gone before they get brave.",
                "Tell Yara at the south gate.", null, "ch2_arrived", Rw(45, 150, 15, "item_dried_dates", 4),
                Obj(ObjectiveKind.Kill, "enemy_jackal", 5, "Kill jackals")));
            quests.Add(Quest("q_ch2_temple", "The Temple of the Sun", true, "Yara",
                "Yara has seen a temple in the dunes, east beyond the red rocks, where the old sun-priests buried their dead. Whatever you need to get home, the villagers say, starts there.",
                "Tell Elder Oshane.", "q_ch2_tracks", null, Rw(50, 200, 25, null, 0),
                Obj(ObjectiveKind.Flag, "poi_temple", 1, "Find the Temple of the Sun (far east, past the Red Rocks)")));
            quests.Add(Quest("q_ch2_well", "The Well Road", false, "Talo",
                "Scorpions nest along the water-carriers' road. Talo needs six of them cleared.",
                "Tell Talo at the pool.", null, "ch2_arrived", Rw(50, 160, 15, "item_waterskin", 3),
                Obj(ObjectiveKind.Kill, "enemy_scorpion", 6, "Kill sand scorpions")));
            quests.Add(Quest("q_ch2_canyon", "The Weeping Canyon", false, "Talo",
                "There's a canyon to the north-west where water weeps out of the rock. Talo's grandfather swore it was cold as winter down there. Find it.",
                "Tell Talo.", "q_ch2_well", null, Rw(30, 140, 15, null, 0),
                Obj(ObjectiveKind.Flag, "poi_canyon", 1, "Find the Weeping Canyon (north-west)")));
            quests.Add(Quest("q_ch2_pelts", "Wool for the Night", false, "Ahrin",
                "Ahrin can line a night wrap with jackal fur — if someone brings her the pelts.",
                "Bring them to Ahrin.", null, "ch2_arrived", Rw(20, 120, 10, "item_wool_wrap", 1),
                Obj(ObjectiveKind.Collect, "item_jackal_pelt", 4, "Bring 4 jackal pelts")));
            quests.Add(Quest("q_ch2_venom", "Antivenom", false, "Mesa",
                "Mesa needs scorpion stingers to brew antivenom before the caravan season.",
                "Bring them to Mesa.", null, "ch2_arrived", Rw(40, 130, 10, "item_minor_health_potion", 3),
                Obj(ObjectiveKind.Collect, "item_scorpion_stinger", 4, "Bring 4 scorpion stingers")));

            // register everything
            var so = new SerializedObject(db);
            Append(so.FindProperty("items"), items.ToArray());
            Append(so.FindProperty("skills"), skills.ToArray());
            Append(so.FindProperty("shops"), new Object[] { trader, outfitter, healer });
            Append(so.FindProperty("quests"), quests.ToArray());
            Append(so.FindProperty("residents"), npcs.ToArray());
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(db);
            AssetDatabase.SaveAssets();
            Debug.Log("[Desert] data: " + items.Count + " items, " + skills.Count + " skills, " + npcs.Count + " residents, " + quests.Count + " quests.");
        }

        // ---------------- dialogues ----------------

        static DialogueGraph ElderDialogue()
        {
            var n = new List<DialogueNode>();
            n.AddRange(QuestNodes("q_ch2_temple", null, null,
                "The Temple of the Sun. So it still stands. The sun-priests sealed it when they left, and their seals do not care for visitors... yet. When it opens, child, you will want to be ready."));
            n.AddRange(QuestNodes("q_ch2_land",
                "Before you go anywhere, learn the land. Find the red rocks to the east, the bone field to the south-west and the far oasis to the north-west. Walk at dawn or at dusk. Midday kills, and so does the night.",
                "The red rocks, the bones, the far oasis. Dawn and dusk.",
                "You saw them all, and you came back. Good. Now you know three places where you won't die. That is how the desert is learned: one place at a time."));
            n.Add(Node("stranger", true, Cond(ConditionKind.FlagNotSet, "ch2_elder_name"),
                "Sit. You came out of the light, they say. Ashvale. Far north. I have heard of Ashvale... and of a violet star that fell on it. Tell me, child: did a stranger give you anything, before the light took you?",
                Choice("A pale traveller. Aldric. He gave me a rune.", "stranger2")));
            n.Add(Node("stranger2", false, null,
                "Aldric. A borrowed name. The caravans have whispered of him for forty years: pale, polite, violet in the eyes. His true name is Vaelor Morne. One of the Three — the mage, the warrior and the rogue — who are older than any kingdom and kinder to none.",
                Choice("He helped me. He gave me the rune that killed the Queen.", "stranger3")));
            n.Add(Node("stranger3", false, null,
                "He needed you alive, then. That light that brought you here was his. A gift from Vaelor Morne is a hook in the mouth, child. Be careful where it pulls you.",
                Choice("...I'll remember.", "", null, Fx(EffectKind.SetFlag, "ch2_elder_name", 0), Fx(EffectKind.GiveXp, "", 50))));
            n.Add(Node("start", true, null,
                "Welcome to Sunwell, traveller. Drink from the pool, sit in the shade, and speak to Talo before you touch the water. The Sunscar is generous to no one, but the village is.",
                Choice("How do I get home from here?", "home"), Choice("Thank you, Elder.", "")));
            n.Add(Node("home", false, null,
                "North, across the whole of the Sunscar, to the port at Saltreach, and then by ship. Three days and three nights of sand. You will need cloth for the sun, wool for the night, water for both, and a reason to keep walking. Help the village, and the village will help you.",
                Choice("Then I'll start helping.", "")));
            return Graph("oshane", n.ToArray());
        }

        static DialogueGraph PellDialogue()
        {
            var n = new List<DialogueNode>();
            n.Add(Node("rumour", true, Cond(ConditionKind.FlagNotSet, "ch2_love_rumour"),
                "Ah, the one from the light! A caravan from the north came through last week. They say Ashvale's people are scattered all over the world, turning up in strange towns. One of them, a young woman, was asking everyone about a '{name}'. Alive and asking, friend. Alive and asking.",
                Choice("Where was she? Who was it?", "rumour2")));
            n.Add(Node("rumour2", false, null,
                "Somewhere north, past the sea. The caravaneer didn't remember the name of the town, only that she wouldn't stop asking. If you want to find her, you'll need to cross the Sunscar first. My goods are at your disposal. At a fair price.",
                Choice("Then I'll cross it.", "", null, Fx(EffectKind.SetFlag, "ch2_love_rumour", 0))));
            n.Add(Node("start", true, null,
                "Water, dates, maps, goggles, everything a sensible person carries and a fool forgets. You look like neither, which is promising.",
                Choice("Let's trade.", "", null, Fx(EffectKind.OpenService, "shop_desert_trader", 0)),
                Choice("What do I need to cross the desert?", "kit"), Choice("Later.", "")));
            n.Add(Node("kit", false, null,
                "A robe and a hat for the day, boots and a wool wrap for the night, a veil, goggles for the storms, a camp kit, and more water than you can carry. Ahrin makes the clothes. I sell the rest. Mesa keeps you alive between.",
                Choice("Thanks, Pell.", "")));
            return Graph("pell", n.ToArray());
        }

        static DialogueGraph AhrinDialogue()
        {
            var n = new List<DialogueNode>();
            n.AddRange(QuestNodes("q_ch2_pelts",
                "Your cloth is wrong for this land. Bring me four jackal pelts and I will line a night wrap for you, and teach you what to wear.",
                "Four pelts.",
                "Good pelts. Here is your wrap. Wear the robe by day, carry the wrap by night, and never sleep on the open sand."));
            n.Add(Node("start", true, null, "Cloth for the sun. Wool for the night. Bags for everything.",
                Choice("Show me.", "", null, Fx(EffectKind.OpenService, "shop_desert_outfitter", 0)), Choice("Another time.", "")));
            return Graph("ahrin", n.ToArray());
        }

        static DialogueGraph MesaDialogue()
        {
            var n = new List<DialogueNode>();
            n.AddRange(QuestNodes("q_ch2_venom",
                "Scorpions everywhere this season, and not enough antivenom. Bring me four stingers. Carefully. By the fat end.",
                "Four stingers.",
                "Fat end first, good. Here, health draughts. You'll need them more than I will."));
            n.Add(Node("start", true, null,
                "Sit down before you fall down. Heatstroke is a quiet killer: first you feel fine, then you feel nothing. Drink before you're thirsty. And if you read, I keep the old desert spells too.",
                Choice("Show me your remedies.", "", null, Fx(EffectKind.OpenService, "shop_desert_healer", 0)), Choice("Thank you.", "")));
            return Graph("mesa", n.ToArray());
        }

        static DialogueGraph TaloDialogue()
        {
            var n = new List<DialogueNode>();
            n.AddRange(QuestNodes("q_ch2_canyon",
                "Have you heard of the Weeping Canyon? North-west, where water runs out of the rock. Grandfather swore it was cold as winter down there. Find it, so I know he wasn't lying.",
                "I'll find it.",
                "It's real. It's real! Then there's water out there that isn't ours to guard. Thank you, stranger."));
            n.AddRange(QuestNodes("q_ch2_well",
                "The water-carriers' road is crawling with scorpions. Six of them, and the carriers can walk again. I'll pay in water. Water is worth more than gold here.",
                "Six scorpions.",
                "The carriers are singing on the road again. Three full skins, from the pool itself."));
            n.Add(Node("start", true, null,
                "Drink as much as you like from the pool, traveller. It's the one thing in Sunwell nobody pays for. Just don't wash your feet in it.",
                Choice("Thank you.", "")));
            return Graph("talo", n.ToArray());
        }

        static DialogueGraph YaraDialogue()
        {
            var n = new List<DialogueNode>();
            n.AddRange(QuestNodes("q_ch2_temple",
                "You want a way home? There's a temple out east, past the red rocks, half under the dunes. Sun-priests, gold, curses, all of that. If anything out here can help you, it's in there. Go and look. Carefully.",
                "East, past the red rocks.",
                "You found it! And came back. Most don't. Here — this is a chart of the night stars. Out there, they're the only road.",
                Fx(EffectKind.GiveItem, "item_star_chart", 1)));
            n.AddRange(QuestNodes("q_ch2_tracks",
                "Jackals. Every night, closer. Kill five and the rest will think twice. They hunt at night, so that's when you'll find them.",
                "Five jackals.",
                "Five! The rest ran off howling. You fight like someone who has a reason to get home."));
            n.Add(Node("start", true, null,
                "Morning is for walking, midday is for shade, evening is for walking again and night is for the jackals. Remember that and you might live long enough to annoy me.",
                Choice("Noted.", "")));
            return Graph("yara", n.ToArray());
        }

        static DialogueGraph PipDialogue()
        {
            var n = new List<DialogueNode>();
            n.Add(Node("first", true, Cond(ConditionKind.FlagNotSet, "ch2_met_pip"),
                "{name}?! {name}! It's you! It's really you! The light took me too, I woke up in the sand and a lady with a big hat found me. Have you seen Garrick? Anyone? Is everyone... is everyone all right?",
                Choice("I don't know, Pip. But we'll find them.", "first2")));
            n.Add(Node("first2", false, null,
                "We will? We will. Pell says people from Ashvale turn up in towns all over. I'm staying here till I'm braver. You go first, and... and write to me? Do people write letters out here?",
                Choice("They will now.", "", null, Fx(EffectKind.SetFlag, "ch2_met_pip", 0), Fx(EffectKind.GiveXp, "", 20))));
            n.Add(Node("start", true, null,
                "Ahrin's teaching me to weave. It's like smithing, but with fewer burns. More burns, actually. The sun burns.",
                Choice("Hang in there, Pip.", "")));
            return Graph("pip_desert", n.ToArray());
        }

        // ====================================================================== SCENE

        static Material mSand, mRock, mAdobe, mAdobeDark, mWood, mCloth1, mCloth2, mCloth3, mWater, mStone, mBone, mDark, mSandstone;
        static int groundLayer, wallLayer, interactLayer;

        [MenuItem("Ashvale/Build Desert Scene")]
        public static void BuildScene()
        {
            groundLayer = LayerMask.NameToLayer("Ground"); wallLayer = LayerMask.NameToLayer("Wall"); interactLayer = LayerMask.NameToLayer("Interactable");
            MakeMaterials();
            var scene = BuilderUtil.NewEmptyScene();

            var sunGo = new GameObject("Sun");
            var sun = sunGo.AddComponent<Light>();
            sun.type = LightType.Directional; sun.intensity = 1.6f; sun.color = new Color(1f, 0.93f, 0.8f); sun.shadows = LightShadows.Soft;
            sunGo.transform.rotation = Quaternion.Euler(55f, -35f, 0f);
            RenderSettings.sun = sun;
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.55f, 0.48f, 0.4f);
            var dn = sunGo.AddComponent<DayNightLighting>();
            var dso = new SerializedObject(dn);
            dso.FindProperty("sun").objectReferenceValue = sun;
            dso.FindProperty("dayIntensity").floatValue = 1.6f;
            dso.FindProperty("noonColor").colorValue = new Color(1f, 0.93f, 0.8f);
            dso.FindProperty("lowSunColor").colorValue = new Color(1f, 0.55f, 0.3f);
            dso.FindProperty("ambientDay").colorValue = new Color(0.58f, 0.5f, 0.42f);
            dso.FindProperty("ambientNight").colorValue = new Color(0.1f, 0.11f, 0.2f);
            dso.FindProperty("skyDay").colorValue = new Color(0.85f, 0.78f, 0.62f);
            dso.FindProperty("skyDusk").colorValue = new Color(0.9f, 0.55f, 0.35f);
            dso.FindProperty("skyNight").colorValue = new Color(0.04f, 0.04f, 0.1f);
            dso.FindProperty("fogStart").floatValue = 70f;
            dso.FindProperty("fogEnd").floatValue = 230f;
            dso.ApplyModifiedPropertiesWithoutUndo();

            var root = new GameObject("Desert");
            var surface = root.AddComponent<NavMeshSurface>();
            surface.collectObjects = CollectObjects.Children;
            surface.useGeometry = UnityEngine.AI.NavMeshCollectGeometry.PhysicsColliders;
            surface.layerMask = (1 << groundLayer) | (1 << wallLayer);
            var t = root.transform;

            var terrain = BuildTerrain(t);
            var village = new GameObject("Sunwell Village").transform; village.SetParent(t, false);
            BuildVillage(village, terrain);
            var lamps = Lamps(village);
            var lp = dso.FindProperty("lamps");
            lp.arraySize = lamps.Count;
            for (int i = 0; i < lamps.Count; i++) lp.GetArrayElementAtIndex(i).objectReferenceValue = lamps[i];
            dso.ApplyModifiedPropertiesWithoutUndo();
            BuildPois(t, terrain);
            Scatter(t, terrain);

            var mgr = new GameObject("Desert Manager");
            mgr.AddComponent<DesertManager>();
            var climate = mgr.AddComponent<DesertClimate>();
            climate.villageCenter = Vector3.zero; climate.villageRadius = 55f;
            BuildSpawner(mgr);

            var spawn = new GameObject("Spawn - chapter2").AddComponent<SpawnPoint>();
            spawn.id = GameSession.ArriveChapter2;
            spawn.transform.position = new Vector3(0f, H(terrain, 0f, -88f), -88f);

            // residents (desert only)
            var spawner = new GameObject("Residents").AddComponent<NpcSpawner>();
            var db = AssetDatabase.LoadAssetAtPath<GameDatabase>("Assets/_Game/Data/GameDatabase.asset");
            var list = new List<NpcDefinition>();
            foreach (var id in new[] { "oshane", "pell", "ahrin", "mesa", "talo", "yara", "pip_desert" })
            { var d = AssetDatabase.LoadAssetAtPath<NpcDefinition>(NpcDir + "/npc_" + id + ".asset"); if (d != null) list.Add(d); }
            var sso = new SerializedObject(spawner);
            var arr = sso.FindProperty("residents"); arr.arraySize = list.Count;
            for (int i = 0; i < list.Count; i++) arr.GetArrayElementAtIndex(i).objectReferenceValue = list[i];
            sso.FindProperty("includeDatabaseResidents").boolValue = false;
            sso.ApplyModifiedPropertiesWithoutUndo();

            Physics.SyncTransforms();
            surface.BuildNavMesh();
            if (!AssetDatabase.IsValidFolder("Assets/_Game/Scenes/Chapter2 Sunscar/Desert")) AssetDatabase.CreateFolder("Assets/_Game/Scenes/Chapter2 Sunscar", "Desert");
            const string navPath = "Assets/_Game/Scenes/Chapter2 Sunscar/Desert/NavMesh-Desert.asset";
            AssetDatabase.DeleteAsset(navPath);
            AssetDatabase.CreateAsset(surface.navMeshData, navPath);

            BakeMapTexture(terrain);
            EditorSceneManager.SaveScene(scene, ScenePath);
            AddToBuildSettings();
            AssetDatabase.SaveAssets();
            Debug.Log("[Desert] scene built: " + ScenePath);
        }

        // ---------------- terrain ----------------

        const float TerrainHeight = 70f, BaseY = 20f;   // world y 0 = BaseY above the terrain bottom

        static float Fbm(float x, float z, int oct)
        {
            float s = 0f, a = 1f, f = 1f, tot = 0f;
            for (int i = 0; i < oct; i++) { s += Mathf.PerlinNoise(x * f + 31.7f * i, z * f + 17.3f * i) * a; tot += a; a *= 0.5f; f *= 2f; }
            return s / tot;
        }

        /// <summary>Desert height (world y) at x,z: dunes, a flattened village basin and the chasm ring.</summary>
        public static float HeightAt(float x, float z)
        {
            float r = Mathf.Sqrt(x * x + z * z);
            float edge = Mathf.Max(Mathf.Abs(x), Mathf.Abs(z));
            // long dune ridges running north-east, with fbm detail
            float ridge = 1f - Mathf.Abs(Mathf.Sin((x * 0.6f + z * 0.8f) * 0.035f + Fbm(x * 0.01f, z * 0.01f, 3) * 3f));
            float dunes = Mathf.Pow(ridge, 2.2f) * 7f + Fbm(x * 0.02f, z * 0.02f, 4) * 3f - 1.5f;
            float flatten = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(62f, 110f, r));   // the village basin
            float y = dunes * flatten;
            // POI clearings
            foreach (var p in PoiSpots) { float d = Vector2.Distance(new Vector2(x, z), p); y *= Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(14f, 34f, d)); }
            // the Weeping Canyon rift
            float cd = Vector2.Distance(new Vector2(x, z), CanyonCenter);
            if (cd < 42f) y = Mathf.Lerp(y, -14f, Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(42f, 20f, cd)));
            // the chasm ring at the world's edge: a sheer drop, the far side rising again
            if (edge > 268f) y = Mathf.Lerp(y, -19f, Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(268f, 274f, edge)));
            if (edge > 296f) y = Mathf.Lerp(-19f, 9f, Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(296f, 304f, edge))) + Fbm(x * 0.03f, z * 0.03f, 3) * 6f;
            return y;
        }

        public static readonly Vector2 Village = Vector2.zero;
        public static readonly Vector2 RedRocks = new Vector2(120f, 55f);
        public static readonly Vector2 BoneField = new Vector2(-135f, -95f);
        public static readonly Vector2 FarOasis = new Vector2(-70f, 165f);
        public static readonly Vector2 Temple = new Vector2(205f, 150f);
        public static readonly Vector2 CanyonCenter = new Vector2(-195f, 115f);
        static readonly Vector2[] PoiSpots = { RedRocks, BoneField, FarOasis, Temple, new Vector2(-170f, 95f) };

        static Terrain BuildTerrain(Transform parent)
        {
            var data = new TerrainData();
            const int res = 513;
            data.heightmapResolution = res;
            data.size = new Vector3(Half * 2f, TerrainHeight, Half * 2f);
            var h = new float[res, res];
            for (int iz = 0; iz < res; iz++)
                for (int ix = 0; ix < res; ix++)
                {
                    float x = -Half + ix / (float)(res - 1) * Half * 2f, z = -Half + iz / (float)(res - 1) * Half * 2f;
                    h[iz, ix] = Mathf.Clamp01((HeightAt(x, z) + BaseY) / TerrainHeight);
                }
            data.SetHeights(0, 0, h);
            var sand = Layer("Sand", 6f); var rock = Layer("DesertRock", 9f);
            data.terrainLayers = new[] { sand, rock };
            data.alphamapResolution = 256;
            var al = new float[256, 256, 2];
            for (int iz = 0; iz < 256; iz++)
                for (int ix = 0; ix < 256; ix++)
                {
                    float nx = ix / 255f, nz = iz / 255f;
                    float steep = data.GetSteepness(nx, nz);
                    float rk = Mathf.Clamp01((steep - 28f) / 14f);
                    al[iz, ix, 0] = 1f - rk; al[iz, ix, 1] = rk;
                }
            data.SetAlphamaps(0, 0, al);
            if (!AssetDatabase.IsValidFolder("Assets/_Game/Scenes/Chapter2 Sunscar/Desert")) AssetDatabase.CreateFolder("Assets/_Game/Scenes/Chapter2 Sunscar", "Desert");
            AssetDatabase.DeleteAsset("Assets/_Game/Scenes/Chapter2 Sunscar/Desert/Terrain-Desert.asset");
            AssetDatabase.CreateAsset(data, "Assets/_Game/Scenes/Chapter2 Sunscar/Desert/Terrain-Desert.asset");
            var go = Terrain.CreateTerrainGameObject(data);
            go.name = "Sand";
            go.transform.SetParent(parent, false);
            go.transform.position = new Vector3(-Half, -BaseY, -Half);
            go.layer = groundLayer;
            var terrain = go.GetComponent<Terrain>();
            var tm = AssetDatabase.LoadAssetAtPath<Material>("Packages/com.unity.render-pipelines.universal/Runtime/Materials/TerrainLit.mat");
            if (tm == null) { var sh = Shader.Find("Universal Render Pipeline/Terrain/Lit"); if (sh != null) { tm = new Material(sh); AssetDatabase.CreateAsset(tm, MatDir + "/TerrainDesert.mat"); } }
            if (tm != null) terrain.materialTemplate = tm;
            terrain.heightmapPixelError = 4f;
            terrain.basemapDistance = 400f;
            return terrain;
        }

        static TerrainLayer Layer(string tex, float tile)
        {
            string p = MatDir + "/" + tex + ".terrainlayer";
            var l = AssetDatabase.LoadAssetAtPath<TerrainLayer>(p);
            if (l == null) { l = new TerrainLayer(); AssetDatabase.CreateAsset(l, p); }
            l.diffuseTexture = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/_Game/Art/Textures/Desert/" + tex + "_Albedo.png");
            l.normalMapTexture = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/_Game/Art/Textures/Desert/" + tex + "_Normal.png");
            l.tileSize = new Vector2(tile, tile);
            l.normalScale = 0.8f;
            EditorUtility.SetDirty(l);
            return l;
        }

        static float H(Terrain t, float x, float z) => t.SampleHeight(new Vector3(x, 0f, z)) + t.transform.position.y;

        // ---------------- materials ----------------

        static Material Mat(string name, Color c, string tex = null, float smooth = 0.15f)
        {
            if (!AssetDatabase.IsValidFolder(MatDir)) { AssetDatabase.CreateFolder("Assets/_Game/Materials", "Desert"); }
            string p = MatDir + "/" + name + ".mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(p);
            if (m == null) { m = new Material(Shader.Find("Universal Render Pipeline/Lit")); AssetDatabase.CreateAsset(m, p); }
            m.SetColor("_BaseColor", c);
            m.SetFloat("_Smoothness", smooth);
            if (tex != null)
            {
                var a = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/_Game/Art/Textures/Desert/" + tex + "_Albedo.png");
                var n = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/_Game/Art/Textures/Desert/" + tex + "_Normal.png");
                if (a != null) m.SetTexture("_BaseMap", a);
                if (n != null) { m.SetTexture("_BumpMap", n); m.EnableKeyword("_NORMALMAP"); }
            }
            EditorUtility.SetDirty(m);
            return m;
        }

        static void MakeMaterials()
        {
            if (!AssetDatabase.IsValidFolder(MatDir)) AssetDatabase.CreateFolder("Assets/_Game/Materials", "Desert");
            NormalMap("Sand"); NormalMap("DesertRock"); NormalMap("Adobe"); NormalMap("Sandstone");
            mAdobe = Mat("Adobe", new Color(1.05f, 0.98f, 0.95f), "Adobe");
            mAdobeDark = Mat("Adobe Dark", new Color(0.82f, 0.7f, 0.62f), "Adobe");
            mSandstone = Mat("Sandstone", Color.white, "Sandstone");
            mRock = Mat("Desert Rock", new Color(1f, 0.95f, 0.9f), "DesertRock");
            mWood = Mat("Desert Wood", new Color(0.45f, 0.32f, 0.2f));
            mCloth1 = Mat("Cloth Red", new Color(0.7f, 0.22f, 0.18f));
            mCloth2 = Mat("Cloth Teal", new Color(0.15f, 0.5f, 0.52f));
            mCloth3 = Mat("Cloth Saffron", new Color(0.9f, 0.62f, 0.15f));
            mStone = Mat("Rim Stone", new Color(0.62f, 0.55f, 0.45f));
            mBone = Mat("Old Bone", new Color(0.88f, 0.84f, 0.72f));
            mDark = Mat("Doorway Dark", new Color(0.04f, 0.03f, 0.02f));
            mWater = Mat("Pool Water", new Color(0.07f, 0.24f, 0.3f), null, 0.95f);
            mWater.SetFloat("_Metallic", 0.2f);
        }

        static void NormalMap(string tex)
        {
            var imp = AssetImporter.GetAtPath("Assets/_Game/Art/Textures/Desert/" + tex + "_Normal.png") as TextureImporter;
            if (imp != null && imp.textureType != TextureImporterType.NormalMap) { imp.textureType = TextureImporterType.NormalMap; imp.SaveAndReimport(); }
        }

        static GameObject Box(string name, Transform parent, Vector3 pos, Vector3 size, Material m, int layer, float yaw = 0f, bool collide = true)
        {
            var g = GameObject.CreatePrimitive(PrimitiveType.Cube);
            g.name = name; g.transform.SetParent(parent, false);
            g.transform.position = pos; g.transform.rotation = Quaternion.Euler(0f, yaw, 0f); g.transform.localScale = size;
            g.GetComponent<Renderer>().sharedMaterial = m;
            if (!collide) Object.DestroyImmediate(g.GetComponent<Collider>()); else g.layer = layer;
            if (m != null && m.GetTexture("_BaseMap") != null) g.AddComponent<WorldTiling>();
            return g;
        }

        static GameObject Cyl(string name, Transform parent, Vector3 pos, Vector3 size, Material m, int layer, bool collide = true, Vector3? euler = null)
        {
            var g = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            g.name = name; g.transform.SetParent(parent, false);
            g.transform.position = pos; g.transform.localScale = size;
            if (euler.HasValue) g.transform.rotation = Quaternion.Euler(euler.Value);
            g.GetComponent<Renderer>().sharedMaterial = m;
            if (!collide) Object.DestroyImmediate(g.GetComponent<Collider>()); else g.layer = layer;
            return g;
        }

        static GameObject Kit(string file, Transform parent, Vector3 pos, float yaw, float scale, Material overrideMat = null, bool collide = false)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Game/Art/Kenney/Desert/" + file + ".fbx");
            if (prefab == null) return null;
            var g = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
            g.transform.position = pos; g.transform.rotation = Quaternion.Euler(0f, yaw, 0f); g.transform.localScale = Vector3.one * scale;
            if (overrideMat != null) foreach (var r in g.GetComponentsInChildren<Renderer>()) { var ms = r.sharedMaterials; for (int i = 0; i < ms.Length; i++) ms[i] = overrideMat; r.sharedMaterials = ms; }
            if (collide)
            {
                var b = new Bounds(pos, Vector3.zero); bool any = false;
                foreach (var r in g.GetComponentsInChildren<Renderer>()) { if (!any) { b = r.bounds; any = true; } else b.Encapsulate(r.bounds); }
                var c = new GameObject("Collider"); c.transform.SetParent(g.transform, true); c.transform.position = b.center; c.layer = wallLayer;
                var bc = c.AddComponent<CapsuleCollider>(); bc.radius = Mathf.Min(b.extents.x, b.extents.z) * 0.6f / scale; bc.height = b.size.y / scale;
            }
            return g;
        }

        // ---------------- the pueblo ----------------

        /// <summary>A terraced adobe house: tiers stepping back, vigas, ladders, doors and windows.</summary>
        static void Pueblo(Transform parent, string name, Vector3 c, float yaw, float w, float d, int tiers, Terrain terrain, Material wall = null)
        {
            wall = wall ?? mAdobe;
            var root = new GameObject(name).transform; root.SetParent(parent, false);
            root.position = c; root.rotation = Quaternion.Euler(0f, yaw, 0f);
            float y = 0f, tierH = 3.4f;
            float cw = w, cd = d, zoff = 0f;
            var rng = new System.Random(name.GetHashCode());
            for (int t = 0; t < tiers; t++)
            {
                var b = Box("Tier " + t, root, Vector3.zero, new Vector3(cw, tierH, cd), t % 2 == 0 ? wall : mAdobeDark, wallLayer);
                b.transform.localPosition = new Vector3(0f, y + tierH / 2f, zoff);
                b.transform.localRotation = Quaternion.identity;
                // parapet lip
                var lip = Box("Lip", root, Vector3.zero, new Vector3(cw + 0.3f, 0.35f, cd + 0.3f), mAdobeDark, 0, 0f, false);
                lip.transform.localPosition = new Vector3(0f, y + tierH + 0.12f, zoff); lip.transform.localRotation = Quaternion.identity;
                // vigas: roof beams poking out the front
                int beams = Mathf.Max(3, Mathf.RoundToInt(cw / 2.2f));
                for (int i = 0; i < beams; i++)
                {
                    float x = -cw / 2f + 1f + i * (cw - 2f) / Mathf.Max(1, beams - 1);
                    var v = Cyl("Viga", root, Vector3.zero, new Vector3(0.22f, 0.55f, 0.22f), mWood, 0, false);
                    v.transform.localPosition = new Vector3(x, y + tierH - 0.35f, zoff - cd / 2f - 0.35f);
                    v.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
                }
                // door and windows on the front face
                float face = zoff - cd / 2f - 0.02f;
                if (t == 0)
                {
                    var door = Box("Door", root, Vector3.zero, new Vector3(1.3f, 2.2f, 0.1f), mDark, 0, 0f, false);
                    door.transform.localPosition = new Vector3((float)(rng.NextDouble() - 0.5) * cw * 0.4f, 1.1f, face); door.transform.localRotation = Quaternion.identity;
                    var lintel = Box("Lintel", root, Vector3.zero, new Vector3(1.8f, 0.22f, 0.25f), mWood, 0, 0f, false);
                    lintel.transform.localPosition = door.transform.localPosition + new Vector3(0f, 1.2f, -0.05f); lintel.transform.localRotation = Quaternion.identity;
                }
                int wins = Mathf.Max(1, Mathf.RoundToInt(cw / 5f));
                for (int i = 0; i < wins; i++)
                {
                    var win = Box("Window", root, Vector3.zero, new Vector3(0.7f, 0.6f, 0.1f), mDark, 0, 0f, false);
                    win.transform.localPosition = new Vector3(-cw / 2f + (i + 0.5f) * cw / wins + 0.8f, y + 2.2f, face); win.transform.localRotation = Quaternion.identity;
                }
                // ladder up to the next terrace
                if (t < tiers - 1)
                {
                    float lx = cw * 0.3f, lz = zoff - cd / 2f - 0.6f, top = y + tierH + 1.2f;
                    for (int s = -1; s <= 1; s += 2)
                    {
                        var rail = Cyl("Rail", root, Vector3.zero, new Vector3(0.09f, (top - y) / 2f, 0.09f), mWood, 0, false);
                        rail.transform.localPosition = new Vector3(lx + s * 0.32f, y + (top - y) / 2f, lz); rail.transform.localRotation = Quaternion.Euler(-12f, 0f, 0f);
                    }
                    for (float ry = y + 0.4f; ry < top - 0.3f; ry += 0.45f)
                    {
                        var rung = Cyl("Rung", root, Vector3.zero, new Vector3(0.06f, 0.33f, 0.06f), mWood, 0, false);
                        rung.transform.localPosition = new Vector3(lx, ry, lz - (ry - y) * 0.21f + 0.1f); rung.transform.localRotation = Quaternion.Euler(0f, 0f, 90f);
                    }
                }
                y += tierH;
                zoff += cd * 0.18f;
                cw *= 0.7f; cd *= 0.62f;
            }
            // a hanging cloth over the door
            var cloth = Box("Cloth", root, Vector3.zero, new Vector3(2.4f, 0.06f, 1.6f), rng.Next(3) == 0 ? mCloth1 : rng.Next(2) == 0 ? mCloth2 : mCloth3, 0, 0f, false);
            cloth.transform.localPosition = new Vector3(0f, 2.9f, -d / 2f - 0.75f); cloth.transform.localRotation = Quaternion.Euler(-14f, 0f, 0f);
        }

        static void Kiva(Transform parent, Vector3 c)
        {
            var k = new GameObject("Kiva").transform; k.SetParent(parent, false); k.position = c;
            Cyl("Kiva Wall", k, c + Vector3.up * 0.7f, new Vector3(8f, 0.7f, 8f), mAdobeDark, wallLayer);
            Cyl("Kiva Roof", k, c + Vector3.up * 1.45f, new Vector3(8.3f, 0.06f, 8.3f), mWood, 0, false);
            for (int s = -1; s <= 1; s += 2) Cyl("Ladder", k, c + new Vector3(s * 0.35f, 2.6f, 0f), new Vector3(0.1f, 1.6f, 0.1f), mWood, 0, false);
            for (int i = 0; i < 5; i++) Cyl("Rung", k, c + new Vector3(0f, 1.7f + i * 0.45f, 0f), new Vector3(0.06f, 0.36f, 0.06f), mWood, 0, false, new Vector3(0f, 0f, 90f));
        }

        static void Totem(Transform parent, Vector3 c, int seed)
        {
            var rng = new System.Random(seed);
            var mats = new[] { mCloth1, mCloth2, mCloth3, mWood };
            var tr = new GameObject("Totem").transform; tr.SetParent(parent, false); tr.position = c;
            float y = 0f;
            for (int i = 0; i < 5; i++)
            {
                float h = 0.8f + (float)rng.NextDouble() * 0.5f;
                Cyl("Carving", tr, c + Vector3.up * (y + h / 2f), new Vector3(0.75f - i * 0.04f, h / 2f, 0.75f - i * 0.04f), mats[rng.Next(mats.Length)], i == 0 ? wallLayer : 0, i == 0);
                if (i == 3) { var wing = Box("Wings", tr, c + Vector3.up * (y + h * 0.6f), new Vector3(3.2f, 0.35f, 0.18f), mats[rng.Next(3)], 0, (float)rng.NextDouble() * 180f, false); }
                if (i % 2 == 1) { Box("Eyes", tr, c + new Vector3(0f, y + h * 0.6f, -0.38f), new Vector3(0.45f, 0.12f, 0.06f), mDark, 0, 0f, false); }
                y += h;
            }
        }

        static void Stall(Transform parent, string name, Vector3 c, float yaw, Material cloth, string serviceId, string label)
        {
            var s = new GameObject(name).transform; s.SetParent(parent, false); s.position = c; s.rotation = Quaternion.Euler(0f, yaw, 0f);
            var counter = Box("Counter", s, c, new Vector3(3.2f, 1f, 1f), mAdobeDark, wallLayer, yaw);
            counter.transform.position = c + Quaternion.Euler(0f, yaw, 0f) * new Vector3(0f, 0.5f, 0f);
            foreach (var x in new[] { -1.5f, 1.5f })
                foreach (var z in new[] { -0.5f, 1.4f })
                    Cyl("Post", s, c + Quaternion.Euler(0f, yaw, 0f) * new Vector3(x, 1.4f, z), new Vector3(0.12f, 1.4f, 0.12f), mWood, 0, false);
            var awn = Box("Awning", s, c + Quaternion.Euler(0f, yaw, 0f) * new Vector3(0f, 2.85f, 0.45f), new Vector3(3.6f, 0.06f, 2.4f), cloth, 0, yaw, false);
            awn.transform.rotation = Quaternion.Euler(-8f, yaw, 0f);
            // pots and goods
            Kit("pot_large", s, c + Quaternion.Euler(0f, yaw, 0f) * new Vector3(-1.9f, 0f, 0.2f), yaw, 1.4f);
            Kit("pot_small", s, c + Quaternion.Euler(0f, yaw, 0f) * new Vector3(1.9f, 0f, -0.2f), yaw, 1.4f);
            var sp = new GameObject(label);
            sp.transform.SetParent(s, false);
            sp.transform.position = c + Quaternion.Euler(0f, yaw, 0f) * new Vector3(0f, 0f, -1.1f);
            sp.layer = interactLayer;
            var bc = sp.AddComponent<BoxCollider>(); bc.center = new Vector3(0f, 0.8f, 0f); bc.size = new Vector3(3.2f, 1.6f, 1.2f);
            var point = sp.AddComponent<ServicePoint>(); point.serviceId = serviceId; point.range = 3.2f; point.needsKeeper = false;
        }

        static void BuildVillage(Transform v, Terrain terrain)
        {
            // the plaza and its pool (the oasis that made the village)
            Box("Plaza Floor", v, new Vector3(0f, 0.02f, 2f), new Vector3(46f, 0.1f, 44f), mSandstone, groundLayer);
            var pool = new GameObject("Pool").transform; pool.SetParent(v, false); pool.position = new Vector3(0f, 0f, 8f);
            Box("Pool Rim N", pool, new Vector3(0f, 0.35f, 13.2f), new Vector3(15f, 0.7f, 0.8f), mStone, wallLayer);
            Box("Pool Rim S", pool, new Vector3(0f, 0.35f, 2.8f), new Vector3(15f, 0.7f, 0.8f), mStone, wallLayer);
            Box("Pool Rim W", pool, new Vector3(-7.1f, 0.35f, 8f), new Vector3(0.8f, 0.7f, 11f), mStone, wallLayer);
            Box("Pool Rim E", pool, new Vector3(7.1f, 0.35f, 8f), new Vector3(0.8f, 0.7f, 11f), mStone, wallLayer);
            Box("Pool Water", pool, new Vector3(0f, 0.3f, 8f), new Vector3(13.4f, 0.04f, 9.6f), mWater, 0, 0f, false);
            Box("Pool Bottom", pool, new Vector3(0f, 0.12f, 8f), new Vector3(13.4f, 0.2f, 9.6f), mWallFill(), wallLayer);
            var drink = new GameObject("Drink from the pool"); drink.transform.SetParent(pool, false); drink.transform.position = new Vector3(0f, 0f, 2.1f);
            drink.layer = interactLayer;
            var dc = drink.AddComponent<BoxCollider>(); dc.center = new Vector3(0f, 0.6f, 0f); dc.size = new Vector3(13f, 1.2f, 1.2f);
            drink.AddComponent<WaterSource>().label = "the village pool";
            foreach (var p in new[] { new Vector3(-9f, 0f, 14f), new Vector3(9.5f, 0f, 13f), new Vector3(-9.5f, 0f, 3f), new Vector3(10f, 0f, 3.5f), new Vector3(-4f, 0f, 15.5f), new Vector3(5f, 0f, 15.8f) })
                Kit(p.x < 0 ? "tree_palmDetailedTall" : "tree_palmTall", v, p, Random.Range(0f, 360f), 2.6f, null, true);

            // terraced houses ring the plaza
            Pueblo(v, "Great House", new Vector3(0f, 0f, 34f), 180f, 34f, 14f, 3, terrain);
            Pueblo(v, "West House", new Vector3(-31f, 0f, 10f), 90f, 22f, 11f, 2, terrain);
            Pueblo(v, "East House", new Vector3(31f, 0f, 8f), -90f, 22f, 11f, 2, terrain);
            Pueblo(v, "Healer's House", new Vector3(-27f, 0f, -18f), 45f, 12f, 9f, 2, terrain);
            Pueblo(v, "Weaver's House", new Vector3(-12f, 0f, -30f), 0f, 13f, 9f, 1, terrain);
            Pueblo(v, "Trader's House", new Vector3(16f, 0f, -29f), 0f, 13f, 9f, 2, terrain);
            Pueblo(v, "Southeast House", new Vector3(29f, 0f, -16f), -45f, 11f, 8f, 1, terrain, mAdobeDark);
            SunwellDresser.DressAll();   // the approved Blender adobe kit over the tiers (they stay as colliders)
            Kiva(v, new Vector3(-15f, 0f, 22f));
            Totem(v, new Vector3(-13f, 0f, -12f), 1); Totem(v, new Vector3(13f, 0f, -12f), 2); Totem(v, new Vector3(17f, 0f, 20f), 3);

            Stall(v, "Pell's Stall", new Vector3(13f, 0f, -4f), -90f, mCloth2, "shop_desert_trader", "Pell's Goods");
            Stall(v, "Ahrin's Stall", new Vector3(-13f, 0f, -4f), 90f, mCloth1, "shop_desert_outfitter", "Ahrin's Loom");
            Stall(v, "Mesa's Table", new Vector3(-21f, 0f, -12f), 45f, mCloth3, "shop_desert_healer", "Mesa's Remedies");

            // low adobe wall with four gaps
            for (int i = 0; i < 48; i++)
            {
                float a = i / 48f * Mathf.PI * 2f;
                float deg = a * Mathf.Rad2Deg;
                if (Mathf.Abs(Mathf.DeltaAngle(deg, 0f)) < 9f || Mathf.Abs(Mathf.DeltaAngle(deg, 90f)) < 9f || Mathf.Abs(Mathf.DeltaAngle(deg, 180f)) < 9f || Mathf.Abs(Mathf.DeltaAngle(deg, 270f)) < 9f) continue;
                var p = new Vector3(Mathf.Sin(a) * 47f, 0f, Mathf.Cos(a) * 47f);
                Box("Wall", v, p + Vector3.up * 0.9f, new Vector3(6.5f, 1.8f, 0.9f), mAdobeDark, wallLayer, deg);
            }
            // corn field and fences to the east
            for (int x = 0; x < 5; x++) for (int z = 0; z < 4; z++) Kit("crops_cornStageD", v, new Vector3(52f + x * 2.4f, H(terrain, 52f + x * 2.4f, 18f + z * 2.4f), 18f + z * 2.4f), 0f, 2.2f);
            // NPC spots
            Spot(v, "elder_seat", new Vector3(0f, 0f, 24.5f));
            Spot(v, "pell_stall", new Vector3(14.6f, 0f, -4f));
            Spot(v, "ahrin_stall", new Vector3(-14.6f, 0f, -4f));
            Spot(v, "mesa_door", new Vector3(-22.4f, 0f, -13.4f));
            Spot(v, "talo_pool", new Vector3(8.8f, 0f, 1.8f));
            Spot(v, "yara_gate", new Vector3(3f, 0f, -45f));
            // the coast road signpost (Chapter III gate: checks the travel outfit, water and food)
            var road = new GameObject("Coast Road Sign"); road.transform.SetParent(v, false);
            road.transform.position = new Vector3(7.5f, H(terrain, 7.5f, -47f), -47f); road.layer = interactLayer;
            var rc = road.AddComponent<BoxCollider>(); rc.center = new Vector3(0f, 1f, 0f); rc.size = new Vector3(1.6f, 2f, 1.6f);
            road.AddComponent<TravelKitGate>();
            Kit("sign", road.transform, road.transform.position, 200f, 2.2f, null, false);
            Spot(v, "pip_plaza", new Vector3(-5f, 0f, -7f));
        }

        static Material mWallFill() => mStone;

        static List<Light> Lamps(Transform v)
        {
            var lamps = new List<Light>();
            var spots = new[] { new Vector3(-8f, 0f, -10f), new Vector3(8f, 0f, -10f), new Vector3(-10f, 0f, 18f), new Vector3(10f, 0f, 18f), new Vector3(0f, 0f, -43f), new Vector3(-20f, 0f, 2f), new Vector3(20f, 0f, 2f) };
            foreach (var p in spots)
            {
                var b = new GameObject("Brazier").transform; b.SetParent(v, false); b.position = p;
                Cyl("Bowl", b, p + Vector3.up * 1f, new Vector3(0.9f, 0.18f, 0.9f), mStone, 0, false);
                Cyl("Stand", b, p + Vector3.up * 0.5f, new Vector3(0.25f, 0.5f, 0.25f), mStone, wallLayer);
                var lg = new GameObject("Fire Light"); lg.transform.SetParent(b, false); lg.transform.position = p + Vector3.up * 1.6f;
                var l = lg.AddComponent<Light>(); l.type = LightType.Point; l.color = new Color(1f, 0.6f, 0.3f); l.range = 12f; l.intensity = 2.4f; l.shadows = LightShadows.None;
                lamps.Add(l);
                var fire = KitFire(b, p + Vector3.up * 1.1f);
            }
            return lamps;
        }

        static GameObject KitFire(Transform parent, Vector3 p)
        {
            var go = new GameObject("Flames"); go.transform.SetParent(parent, false); go.transform.position = p;
            var ps = go.AddComponent<ParticleSystem>();
            var m = ps.main; m.startLifetime = new ParticleSystem.MinMaxCurve(0.4f, 0.8f); m.startSpeed = new ParticleSystem.MinMaxCurve(0.5f, 1.5f);
            m.startSize = new ParticleSystem.MinMaxCurve(0.4f, 0.8f); m.startColor = new Color(1f, 0.7f, 0.35f); m.maxParticles = 60;
            var em = ps.emission; em.rateOverTime = 26f;
            var sh = ps.shape; sh.shapeType = ParticleSystemShapeType.Circle; sh.radius = 0.3f; sh.rotation = new Vector3(-90f, 0f, 0f);
            var col = ps.colorOverLifetime; col.enabled = true;
            var g = new Gradient(); g.SetKeys(new[] { new GradientColorKey(new Color(1f, 0.9f, 0.6f), 0f), new GradientColorKey(new Color(1f, 0.35f, 0.1f), 1f) },
                new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.15f), new GradientAlphaKey(0f, 1f) }); col.color = g;
            var tsa = ps.textureSheetAnimation; tsa.enabled = true; tsa.mode = ParticleSystemAnimationMode.Grid; tsa.numTilesX = 4; tsa.numTilesY = 4;
            go.GetComponent<ParticleSystemRenderer>().sharedMaterial = VFX.VfxAssets.Mat(VFX.VfxAssets.Flame, VFX.VfxBlend.Additive, 2.2f);
            return go;
        }

        static void Spot(Transform parent, string id, Vector3 pos)
        {
            var go = new GameObject("Spot " + id); go.transform.SetParent(parent, false); go.transform.position = pos;
            var s = go.AddComponent<NpcSpot>(); s.id = id; s.indoors = false;
        }

        // ---------------- points of interest ----------------

        static DesertPoi Poi(Transform parent, string id, string name, string icon, Vector2 at, float radius, string msg)
        {
            var go = new GameObject("POI " + name); go.transform.SetParent(parent, false); go.transform.position = new Vector3(at.x, 0f, at.y);
            var p = go.AddComponent<DesertPoi>(); p.id = id; p.displayName = name; p.icon = icon; p.discoverRadius = radius; p.discoverMessage = msg;
            return p;
        }

        static void BuildPois(Transform t, Terrain terrain)
        {
            var root = new GameObject("Points of Interest").transform; root.SetParent(t, false);
            Poi(root, "village", "Sunwell", "map_safe_zone", Village, 60f, null);
            // red rocks: a ring of tall red stone pillars
            Poi(root, "redrocks", "The Red Rocks", "map_door", RedRocks, 30f, "Wind-carved pillars. Yara said the temple lies further east.");
            var rr = new GameObject("Red Rocks").transform; rr.SetParent(root, false);
            var rng = new System.Random(5);
            for (int i = 0; i < 9; i++)
            {
                float a = i / 9f * Mathf.PI * 2f, d = 10f + (float)rng.NextDouble() * 8f;
                var p = new Vector3(RedRocks.x + Mathf.Sin(a) * d, 0f, RedRocks.y + Mathf.Cos(a) * d); p.y = H(terrain, p.x, p.z);
                Kit(i % 2 == 0 ? "rock_tallB" : "rock_tallD", rr, p, (float)rng.NextDouble() * 360f, 5f + (float)rng.NextDouble() * 3f, mRock, true);
            }
            // bone field: the ribs of something enormous
            Poi(root, "bones", "The Bone Field", "map_boss", BoneField, 30f, "The bones of something that walked here before the sand.");
            var bf = new GameObject("Bone Field").transform; bf.SetParent(root, false);
            Vector3 bc = new Vector3(BoneField.x, H(terrain, BoneField.x, BoneField.y), BoneField.y);
            for (int i = 0; i < 9; i++)
            {
                float z = -12f + i * 3f;
                for (int s = -1; s <= 1; s += 2)
                {
                    var rib = Cyl("Rib", bf, bc + new Vector3(s * 3.6f, 3f, z), new Vector3(0.6f, 3.6f, 0.6f), mBone, wallLayer, true, new Vector3(0f, 0f, s * -28f));
                }
            }
            Cyl("Spine", bf, bc + new Vector3(0f, 0.6f, 0f), new Vector3(0.9f, 15f, 0.9f), mBone, wallLayer, true, new Vector3(90f, 0f, 0f));
            var skull = GameObject.CreatePrimitive(PrimitiveType.Sphere); skull.name = "Skull"; skull.transform.SetParent(bf, false);
            skull.transform.position = bc + new Vector3(0f, 2f, 17f); skull.transform.localScale = new Vector3(5f, 4f, 7f); skull.GetComponent<Renderer>().sharedMaterial = mBone; skull.layer = wallLayer;
            // far oasis: water, palms, reeds
            Poi(root, "far_oasis", "The Far Oasis", "map_safe_zone", FarOasis, 28f, "Green, impossible, wonderful. The water is drinkable.");
            var fo = new GameObject("Far Oasis").transform; fo.SetParent(root, false);
            Vector3 oc = new Vector3(FarOasis.x, H(terrain, FarOasis.x, FarOasis.y), FarOasis.y);
            Box("Oasis Water", fo, oc + new Vector3(0f, 0.08f, 0f), new Vector3(16f, 0.04f, 11f), mWater, 0, 20f, false);
            var od = new GameObject("Drink from the oasis"); od.transform.SetParent(fo, false); od.transform.position = oc + new Vector3(0f, 0f, -6f); od.layer = interactLayer;
            var odc = od.AddComponent<BoxCollider>(); odc.center = new Vector3(0f, 0.6f, 0f); odc.size = new Vector3(10f, 1.2f, 1.5f);
            od.AddComponent<WaterSource>().label = "the oasis";
            for (int i = 0; i < 8; i++)
            {
                float a = i / 8f * Mathf.PI * 2f; var p = oc + new Vector3(Mathf.Sin(a) * 11f, 0f, Mathf.Cos(a) * 8f);
                Kit(i % 2 == 0 ? "tree_palmBend" : "tree_palmDetailedShort", fo, p, i * 45f, 2.4f, null, true);
            }
            // the Temple of the Sun (sealed for now)
            Poi(root, "temple", "Temple of the Sun", "map_portal", Temple, 40f, "Sandstone columns and stone faces half buried in the dunes. The bronze doors stand ajar.");
            BuildTempleExterior(root, terrain);
            // the Weeping Canyon (sealed for now)
            Poi(root, "canyon", "The Weeping Canyon", "map_stairs_down", CanyonCenter, 45f, "A rift where water seeps out of the red rock. A path winds down into cold shadow.");
            var cv = new GameObject("Canyon Path").transform; cv.SetParent(root, false);
            Vector3 cp = new Vector3(CanyonCenter.x + 30f, 0f, CanyonCenter.y - 18f); cp.y = H(terrain, cp.x, cp.z);
            var gate = new GameObject("Way Down"); gate.transform.SetParent(cv, false); gate.transform.position = cp; gate.layer = interactLayer;
            var gc = gate.AddComponent<BoxCollider>(); gc.center = new Vector3(0f, 1f, 0f); gc.size = new Vector3(4f, 2f, 2f);
            var gd = gate.AddComponent<Doorway>(); gd.kind = Doorway.Kind.Travel; gd.targetScene = CanyonScene; gd.arrivalId = ArriveExpedition; gd.range = 3.5f;
            ExitSpawn(cv, "canyon_exit", cp + new Vector3(0f, 0.2f, -4f), 180f);
            Kit("rock_largeA", cv, cp + new Vector3(0f, 0f, 2f), 30f, 3.5f, mRock, true);
            Kit("rock_largeC", cv, cp + new Vector3(2.5f, 0f, 1f), 80f, 2.6f, mRock, true);
        }

        static void BuildTempleExterior(Transform parent, Terrain terrain)
        {
            var t = new GameObject("Temple of the Sun").transform; t.SetParent(parent, false);
            Vector3 c = new Vector3(Temple.x, H(terrain, Temple.x, Temple.y), Temple.y);
            t.position = c;
            // a broad stepped platform (not a pyramid): two terraces and a columned hall on top
            Box("Platform", t, c + new Vector3(0f, 1f, 0f), new Vector3(40f, 2f, 30f), mSandstone, groundLayer);   // walked on: Ground (clicks only hit Ground)
            Box("Terrace", t, c + new Vector3(0f, 3f, 3f), new Vector3(30f, 2f, 20f), mSandstone, groundLayer);
            Box("Hall", t, c + new Vector3(0f, 7f, 6f), new Vector3(20f, 6f, 12f), mSandstone, wallLayer);
            Box("Roof", t, c + new Vector3(0f, 10.4f, 5f), new Vector3(24f, 0.8f, 16f), mSandstone, 0, 0f, false);
            for (int i = 0; i < 6; i++) Cyl("Column", t, c + new Vector3(-10f + i * 4f, 7f, -1.5f), new Vector3(1.4f, 3.3f, 1.4f), mSandstone, wallLayer);
            Box("Door", t, c + new Vector3(0f, 6.5f, -0.05f), new Vector3(4f, 5f, 0.2f), mDark, 0, 0f, false);
            // stairs up the front (two flights) and drop links so creatures can jump down
            TempleStairsPass.Build(t, c, mSandstone, groundLayer);
            // statues and a sun disc
            Kit("statue_head", t, c + new Vector3(-9f, 2f, -13f), 180f, 4f, mSandstone, true);
            Kit("statue_head", t, c + new Vector3(9f, 2f, -13f), 180f, 4f, mSandstone, true);
            Kit("statue_obelisk", t, c + new Vector3(-17f, 0f, -17f), 0f, 4f, mSandstone, true);
            Kit("statue_obelisk", t, c + new Vector3(17f, 0f, -17f), 0f, 4f, mSandstone, true);
            Cyl("Sun Disc", t, c + new Vector3(0f, 12.6f, 5f), new Vector3(4f, 0.2f, 4f), Mat("Sun Gold", new Color(0.95f, 0.75f, 0.3f), null, 0.6f), 0, false, new Vector3(90f, 0f, 0f));
            // sand drifts against the walls
            for (int i = 0; i < 6; i++) Kit("rock_largeE", t, c + new Vector3(-20f + i * 8f, 0f, 15f), i * 50f, 3f, Mat("Drift Sand", new Color(0.86f, 0.72f, 0.5f)));
            var seal = new GameObject("Sealed Doors"); seal.transform.SetParent(t, false); seal.transform.position = c + new Vector3(0f, 4f, -1f); seal.layer = interactLayer;
            var sc = seal.AddComponent<BoxCollider>(); sc.center = new Vector3(0f, 1.5f, 0f); sc.size = new Vector3(5f, 3f, 2f);
            var sd = seal.AddComponent<Doorway>(); sd.kind = Doorway.Kind.Travel; sd.targetScene = TempleScene; sd.arrivalId = ArriveExpedition; sd.range = 3.5f;
            ExitSpawn(t, "temple_exit", c + new Vector3(0f, 0.3f, -25f), 180f);
        }

        static void Scatter(Transform t, Terrain terrain)
        {
            var root = new GameObject("Desert Scatter").transform; root.SetParent(t, false);
            var rng = new System.Random(77);
            string[] cacti = { "cactus_tall", "cactus_short" };
            string[] rocks = { "rock_largeA", "rock_largeB", "rock_largeC", "rock_largeD", "rock_smallA", "rock_smallC", "rock_tallA", "rock_tallC" };
            for (int i = 0; i < 420; i++)
            {
                float x = (float)(rng.NextDouble() * 2 - 1) * 262f, z = (float)(rng.NextDouble() * 2 - 1) * 262f;
                if (new Vector2(x, z).magnitude < 50f) continue;
                bool rock = rng.NextDouble() < 0.45;
                var file = rock ? rocks[rng.Next(rocks.Length)] : cacti[rng.Next(cacti.Length)];
                float s = rock ? 1.5f + (float)rng.NextDouble() * 3f : 1.6f + (float)rng.NextDouble() * 1.4f;
                var g = Kit(file, root, new Vector3(x, H(terrain, x, z) - 0.1f, z), (float)rng.NextDouble() * 360f, s, rock ? mRock : null, rock && s > 2.5f);
                if (g != null && !rock && rng.NextDouble() < 0.5)
                {
                    // harvestable cacti: pulp to cool down
                    g.AddComponent<CactusHarvest>();
                    var c = g.AddComponent<SphereCollider>(); c.radius = 0.6f / s; c.center = Vector3.up * 0.5f; g.layer = interactLayer;
                }
            }
        }

        static void BuildSpawner(GameObject mgr)
        {
            var sp = mgr.AddComponent<DesertSpawner>();
            EnemyAI prefab = null;
            foreach (var g in AssetDatabase.FindAssets("t:Prefab"))
            {
                var go = AssetDatabase.LoadAssetAtPath<GameObject>(AssetDatabase.GUIDToAssetPath(g));
                if (go != null && go.GetComponent<EnemyAI>() != null) { prefab = go.GetComponent<EnemyAI>(); break; }
            }
            sp.enemyPrefab = prefab;
            EnemyDefinition E(string n) => AssetDatabase.LoadAssetAtPath<EnemyDefinition>(EnemyDir + "/" + n + ".asset");
            sp.packs = new[]
            {
                new DesertSpawner.Pack { enemy = E("Scorpion"), min = 1, max = 3, weight = 2.2f },
                new DesertSpawner.Pack { enemy = E("Cobra"), min = 1, max = 2, weight = 1.6f },
                new DesertSpawner.Pack { enemy = E("Scarab"), min = 4, max = 7, weight = 1.2f },
                new DesertSpawner.Pack { enemy = E("Vulture"), min = 1, max = 3, weight = 1f },
                new DesertSpawner.Pack { enemy = E("Jackal"), min = 3, max = 5, weight = 2.5f, nightOnly = true },
                new DesertSpawner.Pack { enemy = E("GiantScorpion"), min = 1, max = 1, weight = 0.35f },
            };
            sp.villageCenter = Vector3.zero;
        }

        // ---------------- the painted world map ----------------

        static void BakeMapTexture(Terrain terrain)
        {
            const int N = 512;
            var tex = new Texture2D(N, N, TextureFormat.RGB24, false);
            var sand = new Color(0.86f, 0.74f, 0.52f); var dune = new Color(0.78f, 0.62f, 0.4f); var chasm = new Color(0.25f, 0.15f, 0.1f); var ink = new Color(0.35f, 0.22f, 0.12f);
            for (int iy = 0; iy < N; iy++)
                for (int ix = 0; ix < N; ix++)
                {
                    float x = -Half + (ix + 0.5f) / N * Half * 2f, z = -Half + (iy + 0.5f) / N * Half * 2f;
                    float h = HeightAt(x, z);
                    Color c = h < -6f ? Color.Lerp(chasm, dune, Mathf.InverseLerp(-19f, -6f, h)) : Color.Lerp(sand, dune, Mathf.Clamp01(h / 7f));
                    float hx = HeightAt(x + 2f, z) - h;
                    c *= 1f - Mathf.Clamp(hx * 0.12f, -0.12f, 0.2f);
                    if (new Vector2(x, z).magnitude < 47f) c = Color.Lerp(c, new Color(0.82f, 0.55f, 0.38f), 0.5f);
                    if (Mathf.Abs(new Vector2(x, z).magnitude - 47f) < 1.2f) c = ink;
                    // parchment grain
                    c *= 0.94f + Mathf.PerlinNoise(ix * 0.08f, iy * 0.08f) * 0.1f;
                    tex.SetPixel(ix, iy, c);
                }
            tex.Apply();
            if (!AssetDatabase.IsValidFolder("Assets/_Game/Art/Resources/Maps")) AssetDatabase.CreateFolder("Assets/_Game/Art/Resources", "Maps");
            System.IO.File.WriteAllBytes("Assets/_Game/Art/Resources/Maps/Sunscar.png", tex.EncodeToPNG());
            AssetDatabase.ImportAsset("Assets/_Game/Art/Resources/Maps/Sunscar.png");
        }

        static void AddToBuildSettings()
        {
            var scenes = new List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
            if (!scenes.Exists(s => s.path == ScenePath)) scenes.Add(new EditorBuildSettingsScene(ScenePath, true));
            EditorBuildSettings.scenes = scenes.ToArray();
        }

        // ====================================================================== helpers

        static ItemDefinition Item(string id, bool create = true)
        {
            string p = ItemDir + "/" + id + ".asset";
            var d = AssetDatabase.LoadAssetAtPath<ItemDefinition>(p);
            if (d == null && create) { d = ScriptableObject.CreateInstance<ItemDefinition>(); AssetDatabase.CreateAsset(d, p); }
            if (d != null) { d.id = id; EditorUtility.SetDirty(d); }
            return d;
        }

        static void Append(SerializedProperty arr, Object[] items)
        {
            var have = new HashSet<Object>();
            for (int i = 0; i < arr.arraySize; i++) have.Add(arr.GetArrayElementAtIndex(i).objectReferenceValue);
            foreach (var it in items)
            {
                if (it == null || have.Contains(it)) continue;
                arr.arraySize++;
                arr.GetArrayElementAtIndex(arr.arraySize - 1).objectReferenceValue = it;
            }
        }

        static NpcDefinition Npc(string id, string name, string title, string personality, Color color, float height, string spot, string activity, DialogueGraph dlg, string runs = "")
        {
            string path = NpcDir + "/npc_" + id + ".asset";
            var n = AssetDatabase.LoadAssetAtPath<NpcDefinition>(path);
            if (n == null) { n = ScriptableObject.CreateInstance<NpcDefinition>(); AssetDatabase.CreateAsset(n, path); }
            n.id = "npc_" + id; n.displayName = name; n.title = title; n.personality = personality; n.bodyColor = color; n.height = height;
            n.runsService = runs; n.dialogue = dlg;
            n.schedule = new[] { new ScheduleEntry { startHour = 0f, spot = spot, activity = activity } };
            n.appearsWithFlag = ""; n.goneWithFlag = "";
            EditorUtility.SetDirty(n);
            return n;
        }

        static DialogueGraph Graph(string id, DialogueNode[] nodes)
        {
            string path = DlgDir + "/dlg_" + id + ".asset";
            var g = AssetDatabase.LoadAssetAtPath<DialogueGraph>(path);
            if (g == null) { g = ScriptableObject.CreateInstance<DialogueGraph>(); AssetDatabase.CreateAsset(g, path); }
            g.id = "dlg_" + id; g.nodes = nodes;
            EditorUtility.SetDirty(g);
            return g;
        }

        /// <summary>Turn-in, active and offer entries for a quest (offer omitted when offerLine is null).</summary>
        static List<DialogueNode> QuestNodes(string q, string offer, string yes, string done, params DialogueEffect[] turnInFx)
        {
            var l = new List<DialogueNode>();
            var fx = new List<DialogueEffect> { Fx(EffectKind.CompleteQuest, q, 0) };
            if (turnInFx != null) fx.AddRange(turnInFx);
            l.Add(new DialogueNode { id = "turnin_" + q, entry = true, entryConditions = new[] { QS(q, QuestState.Complete) }, line = done, onEnter = fx.ToArray(), choices = new[] { Choice("Thank you.", "") } });
            l.Add(new DialogueNode { id = "active_" + q, entry = true, entryConditions = new[] { QS(q, QuestState.Active) }, line = offer != null ? "Still here? " + yes : "Go on, then.", choices = new[] { Choice("On my way.", "") } });
            if (offer != null)
                l.Add(new DialogueNode { id = "offer_" + q, entry = true, entryConditions = new[] { QS(q, QuestState.Unavailable) }, line = offer,
                    choices = new[] { Choice(yes, "", null, Fx(EffectKind.StartQuest, q, 0)), Choice("Not now.", "") } });
            return l;
        }

        static DialogueCondition QS(string q, QuestState s) => new DialogueCondition { kind = ConditionKind.QuestState, key = q, value = (int)s };

        static QuestDefinition Quest(string id, string title, bool main, string giver, string desc, string hint, string requires, string requiresFlag, QuestReward reward, params QuestObjective[] objectives)
        {
            string path = QuestDir + "/" + id + ".asset";
            var q = AssetDatabase.LoadAssetAtPath<QuestDefinition>(path);
            if (q == null) { q = ScriptableObject.CreateInstance<QuestDefinition>(); AssetDatabase.CreateAsset(q, path); }
            q.id = id; q.title = title; q.main = main; q.giver = giver; q.description = desc; q.turnInHint = hint;
            q.requires = requires; q.requiresFlag = requiresFlag; q.reward = reward; q.objectives = objectives; q.endsChapter = false;
            EditorUtility.SetDirty(q);
            return q;
        }

        static QuestObjective Obj(ObjectiveKind kind, string key, int count, string text) => new QuestObjective { kind = kind, key = key, count = count, text = text };

        static QuestReward Rw(int gold, int xp, int rank, string itemId, int count)
        {
            var item = itemId != null ? AssetDatabase.LoadAssetAtPath<ItemDefinition>(ItemDir + "/" + itemId + ".asset") : null;
            return new QuestReward { gold = gold, xp = xp, rankPoints = rank, item = item, itemCount = Mathf.Max(1, count) };
        }

        static StockEntry Always(StockEntry e) { e.always = true; return e; }

        static DialogueNode Node(string id, bool entry, DialogueCondition[] conds, string line, params DialogueChoice[] choices)
            => new DialogueNode { id = id, entry = entry, entryConditions = conds, line = line, choices = choices };
        static DialogueChoice Choice(string text, string next, DialogueCondition[] conditions = null, params DialogueEffect[] effects)
            => new DialogueChoice { text = text, next = next, conditions = conditions, effects = effects };
        static DialogueCondition[] Cond(ConditionKind kind, string key) => new[] { new DialogueCondition { kind = kind, key = key } };
        static DialogueEffect Fx(EffectKind kind, string key, int value) => new DialogueEffect { kind = kind, key = key, value = value };
    }
}
