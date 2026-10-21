using System.Collections.Generic;
using Ashvale.Coast;
using Ashvale.Combat;
using Ashvale.Items;
using Ashvale.Quests;
using Ashvale.Skills;
using Ashvale.Stats;
using UnityEditor;
using UnityEngine;

namespace Ashvale.EditorTools
{
    /// <summary>
    /// Chapter III: Saltreach. "Ashvale/Build Coast Data" creates the coast items (the refillable waterskin, the
    /// fishing rod and the fish, lantern oil and the storm lantern, found food, the new coast gear), the four water
    /// spell tomes and the first quest; "Ashvale/Build Coast Scene" builds Coast.unity (see CoastBuilder.Scene.cs).
    /// Run Data first. Both are safe to run again.
    /// </summary>
    public static partial class CoastBuilder
    {
        const string ItemDir = "Assets/_Game/Data/Items", QuestDir = "Assets/_Game/Data/Quests";
        const string IconDir = "Assets/_Game/Art/Resources/Icons", SkillIconDir = "Assets/_Game/Art/Resources/SkillIcons";

        [MenuItem("Ashvale/Build Coast Data")]
        public static void BuildData()
        {
            var db = AssetDatabase.LoadAssetAtPath<GameDatabase>("Assets/_Game/Data/GameDatabase.asset");
            FixIconImports();
            var items = new List<ItemDefinition>();

            ItemDefinition I(string id, string name, ItemCategory cat, string desc, int value, float weight, Color c, int stack = 1, string copyFrom = null)
            {
                string p = ItemDir + "/" + id + ".asset";
                var d = AssetDatabase.LoadAssetAtPath<ItemDefinition>(p);
                if (d == null) { d = ScriptableObject.CreateInstance<ItemDefinition>(); AssetDatabase.CreateAsset(d, p); }
                if (copyFrom != null)
                {
                    var src = AssetDatabase.LoadAssetAtPath<ItemDefinition>(ItemDir + "/" + copyFrom + ".asset");
                    if (src != null) { EditorUtility.CopySerialized(src, d); d.name = id; }
                    else Debug.LogWarning("[Coast] no template item " + copyFrom);
                }
                d.id = id; d.displayName = name; d.category = cat; d.description = desc; d.value = value; d.weight = weight; d.iconColor = c; d.maxStack = stack;
                d.shortLabel = name.Substring(0, 2).ToUpperInvariant();
                if (copyFrom == null) d.slot = EquipSlot.None;
                d.icon = AssetDatabase.LoadAssetAtPath<Sprite>(IconDir + "/" + id + ".png");
                d.refillable = false; d.refuelLight = 0f; d.cooksInto = null; d.rainHat = false; d.rainCoat = false; d.fishingRod = false;
                EditorUtility.SetDirty(d);
                items.Add(d); return d;
            }

            // ---- survival
            var skin = I("item_refill_waterskin", "Sailor's Waterskin", ItemCategory.Consumable,
                "A tarred leather skin with a wooden stopper. Holds five good drinks, and can be filled again at any fountain or well.", 25, 0.8f, new Color(0.45f, 0.6f, 0.8f));
            skin.refillable = true; skin.maxDurability = 5f; skin.restoreWater = 0.45f;
            var rod = I("item_fishing_rod", "Fishing Rod", ItemCategory.Misc,
                "Ash wood, a brass reel and a good hook. Hold it in both hands, go out on a pier or the breakwater and click the water to cast. Wait for the bite, strike, then pull — fast.", 40, 1.2f, new Color(0.6f, 0.45f, 0.3f));
            rod.fishingRod = true; rod.slot = EquipSlot.Weapon; rod.twoHanded = true;   // in both hands (a lantern still fits in the other)
            var oil = I("item_lantern_oil", "Lantern Oil", ItemCategory.Consumable,
                "A stoppered flask of whale oil: a minute of light in a storm lantern. Left-click it to fill your lantern.", 12, 0.4f, new Color(0.85f, 0.7f, 0.35f), 100);
            oil.refuelLight = 1f;   // any value > 0 marks it as lamp oil; one flask = ItemDefinition.OilSeconds of light
            var lantern = I("item_storm_lantern", "Storm Lantern", ItemCategory.Misc,
                "A ship's lantern in a brass cage, made to burn in wind and rain. It burns whenever you hold it in your off-hand, a flask of oil a minute (holds 30). Click it in your off-hand to set it down; click it on the ground to pick it up again.",
                120, 1.2f, new Color(0.95f, 0.75f, 0.35f), 1, "item_lantern");
            lantern.category = ItemCategory.Misc; lantern.maxDurability = 100f; lantern.burnSeconds = 1800f; lantern.lightRange = 14f;   /* 30 flasks of oil */ lantern.lightIntensity = 1.6f;
            lantern.lightColor = new Color(1f, 0.8f, 0.5f); lantern.placeable = false; lantern.slot = EquipSlot.OffHand;

            // ---- fish: raw (cook at a fire) and cooked
            ItemDefinition Fish(string key, string raw, string cooked, string rawDesc, string cookedDesc, int value, float hunger, Color c)
            {
                var done = I("item_fish_" + key + "_cooked", cooked, ItemCategory.Consumable, cookedDesc, value * 2, 0.3f, Color.Lerp(c, new Color(0.75f, 0.5f, 0.3f), 0.5f), 10);
                done.restoreHunger = hunger;
                var r = I("item_fish_" + key + "_raw", raw, ItemCategory.Material, rawDesc + " Cook it at a fire before you eat it.", value, 0.4f, c, 10);
                r.cooksInto = done;
                return r;
            }
            Fish("herring", "Raw Herring", "Grilled Herring", "A small silver herring, still flapping.", "Crisp skin, salt, smoke. Simple and good.", 3, 0.22f, new Color(0.7f, 0.78f, 0.85f));
            Fish("mackerel", "Raw Mackerel", "Smoked Mackerel", "A striped mackerel, fat from the autumn sea.", "Oily, rich and filling.", 5, 0.32f, new Color(0.45f, 0.65f, 0.7f));
            Fish("cod", "Raw Cod", "Baked Cod", "A heavy cod from deep water.", "White flakes that fall apart on the tongue. A real meal.", 9, 0.5f, new Color(0.62f, 0.6f, 0.5f));
            var eel = Fish("eel", "Raw Eel", "Fried Eel", "A black eel that only bites after dark. It's still twisting.", "Fried in strips. Better than it sounds — and it keeps you going.", 8, 0.36f, new Color(0.25f, 0.28f, 0.3f));
            var eelCooked = AssetDatabase.LoadAssetAtPath<ItemDefinition>(ItemDir + "/item_fish_eel_cooked.asset");
            if (eelCooked != null) eelCooked.restoreStamina = 25f;
            I("item_pearl", "Sea Pearl", ItemCategory.Material, "A pearl the size of a pea, faintly pink. Worth something to someone, somewhere.", 60, 0.05f, new Color(0.95f, 0.88f, 0.9f), 20);
            var salted = I("item_salted_fish", "Salted Fish", ItemCategory.Consumable, "Hard as wood and twice as salty. It keeps forever.", 6, 0.3f, new Color(0.7f, 0.65f, 0.55f), 10);
            salted.restoreHunger = 0.3f;
            var biscuit = I("item_ship_biscuit", "Ship's Biscuit", ItemCategory.Consumable, "Hardtack. Soak it first if you value your teeth.", 4, 0.2f, new Color(0.85f, 0.75f, 0.55f), 10);
            biscuit.restoreHunger = 0.2f;
            var apple = I("item_red_apple", "Red Apple", ItemCategory.Consumable, "From a cellar barrel. Wrinkled, but sweet.", 3, 0.2f, new Color(0.8f, 0.25f, 0.2f), 10);
            apple.restoreHunger = 0.12f; apple.restoreStamina = 10f;

            // ---- coast gear (new looks: see WornGearVisuals / HeldGear)
            ItemDefinition Gear(string id, string name, string template, string desc, int value, Color c) => I(id, name, ItemCategory.Armor, desc, value, 1f, c, 1, template);
            var souwester = Gear("item_sou_wester", "Sou'wester", "item_leather_cap",
                "A yellow oilskin hat with a long back brim. In a downpour you can still see where you're going.", 70, new Color(0.92f, 0.78f, 0.25f));
            souwester.category = ItemCategory.Armor; souwester.rainHat = true; souwester.armor = 1f; souwester.weight = 0.4f;
            var coat = Gear("item_oilskin_coat", "Oilskin Coat", "item_padded_tunic",
                "A long fisherman's coat, oiled until it shines. Heavy rain no longer slows you down.", 140, new Color(0.9f, 0.74f, 0.2f));
            coat.category = ItemCategory.Armor; coat.rainCoat = true; coat.armor = 3f; coat.weight = 2.2f;
            var boots = Gear("item_sea_boots", "Sea Boots", "item_leather_boots",
                "Tall boots of tarred leather, up to the knee. Wet decks and slick piers don't bother you.", 90, new Color(0.18f, 0.2f, 0.22f));
            boots.category = ItemCategory.Armor; boots.armor = 2.5f; boots.bonuses = new[] { new StatBonus { stat = Stat.MoveSpeed, percent = 0.04f } };
            var cap = Gear("item_harbourmaster_cap", "Harbourmaster's Cap", "item_leather_cap",
                "Navy wool with a tarnished gold band. Whoever wore it gave orders here, once.", 110, new Color(0.14f, 0.18f, 0.32f));
            cap.category = ItemCategory.Armor; cap.armor = 1.5f; cap.bonuses = new[] { new StatBonus { stat = Stat.Intelligence, flat = 1f }, new StatBonus { stat = Stat.Strength, flat = 1f } };
            var coral = I("item_coral_charm", "Coral Charm", ItemCategory.Accessory,
                "A twig of red coral on a cord. Sailors swear it keeps the sea from taking you. It does seem to steady the mind.", 150, 0.1f, new Color(0.95f, 0.4f, 0.35f), 1, "item_bone_amulet");
            coral.category = ItemCategory.Accessory; coral.bonuses = new[] { new StatBonus { stat = Stat.Intelligence, flat = 2f }, new StatBonus { stat = Stat.MaxMana, flat = 20f } };
            var ring = I("item_pearl_ring", "Pearl Ring", ItemCategory.Accessory,
                "A silver band set with three small pearls. Light on the hand, quick on the draw.", 170, 0.05f, new Color(0.92f, 0.9f, 0.95f), 1, "item_copper_ring");
            ring.category = ItemCategory.Accessory; ring.bonuses = new[] { new StatBonus { stat = Stat.Dexterity, flat = 2f }, new StatBonus { stat = Stat.CritChance, flat = 0.02f } };

            var harpoon = I("item_harpoon", "Whaler's Harpoon", ItemCategory.Weapon,
                "Barbed iron on a long ash shaft. Made for whales — it works on anything that comes out of the sea.", 220, 3.5f, new Color(0.5f, 0.42f, 0.32f), 1, "item_hunting_spear");
            harpoon.category = ItemCategory.Weapon; harpoon.damage = 20f; harpoon.attackInterval = 1.25f; harpoon.range = 2.6f; harpoon.twoHanded = true;
            var hook = I("item_boathook", "Boathook", ItemCategory.Weapon,
                "A pole with a spike and a hook, for fending off and hauling in. Long reach, quick jabs.", 70, 2.5f, new Color(0.4f, 0.3f, 0.22f), 1, "item_hunting_spear");
            hook.category = ItemCategory.Weapon; hook.damage = 12f; hook.attackInterval = 0.95f; hook.range = 2.4f; hook.twoHanded = true;
            var cutlass = I("item_sailors_cutlass", "Sailor's Cutlass", ItemCategory.Weapon,
                "Short, broad and curved, with a brass basket guard. A sailor's sword: made for crowded decks.", 180, 1.6f, new Color(0.75f, 0.75f, 0.8f), 1, "item_duelist_sabre");
            cutlass.category = ItemCategory.Weapon; cutlass.damage = 13f; cutlass.attackInterval = 0.8f; cutlass.range = 1.5f; cutlass.twoHanded = false;
            var anchor = I("item_anchor_shield", "Anchor Shield", ItemCategory.Armor,
                "A round shield of oak and iron plate, an anchor beaten into its face.", 160, 3f, new Color(0.25f, 0.32f, 0.4f), 1, "item_wooden_shield");
            anchor.category = ItemCategory.Armor; anchor.armor = 5f;

            // ---- water spells (Saltreach)
            var skills = new List<SkillDefinition>();
            var books = new List<ItemDefinition>();
            var water = new Color(0.3f, 0.65f, 1f);
            void Book(string baseSkill, string id, string name, string desc, float dmgMul, float manaMul, SpellStyle style, System.Action<SkillDefinition> tweak)
            {
                SkillDefinition src = null;
                foreach (var g in AssetDatabase.FindAssets("t:SkillDefinition")) { var s0 = AssetDatabase.LoadAssetAtPath<SkillDefinition>(AssetDatabase.GUIDToAssetPath(g)); if (s0 != null && s0.id == baseSkill) { src = s0; break; } }
                if (src == null) { Debug.LogWarning("[Coast] base skill missing " + baseSkill); return; }
                string path = System.IO.Path.GetDirectoryName(AssetDatabase.GetAssetPath(src)).Replace('\\', '/') + "/" + id + ".asset";
                var sk = AssetDatabase.LoadAssetAtPath<SkillDefinition>(path);
                if (sk == null) { sk = Object.Instantiate(src); AssetDatabase.CreateAsset(sk, path); }
                else EditorUtility.CopySerialized(src, sk);
                sk.name = id; sk.id = id; sk.displayName = name; sk.description = desc;
                sk.baseDamage = src.baseDamage * dmgMul; sk.manaCost = src.manaCost * manaMul;
                sk.element = DamageType.Water; sk.color = water; sk.style = style; sk.shortLabel = name.Substring(0, 2).ToUpperInvariant();
                tweak(sk);
                EditorUtility.SetDirty(sk);
                skills.Add(sk);
                var b = I("item_book_" + id, "Tome: " + name, ItemCategory.SkillBook, "A water spell from a drowned town's library. " + desc, 260, 1f, water, 5);
                b.teachesSkill = sk;
                books.Add(b);
            }
            Book("skill_fireball_1", "skill_tide_bolt", "Tide Bolt", "A fist of sea water that bursts on impact and shoves enemies back.", 1.3f, 1.1f, SpellStyle.Tide,
                 s => { s.radius = 1.8f; s.knockback = 5f; s.projectileScale = 0.55f; s.projectileSpeed = Mathf.Max(18f, s.projectileSpeed); });
            Book("skill_frostnova_1", "skill_whirlpool", "Whirlpool", "Water spins up around you, drags enemies in and slows them.", 1.5f, 1.4f, SpellStyle.Whirlpool,
                 s => { s.radius = Mathf.Max(6f, s.radius * 1.3f); s.rootSeconds = 0f; s.slowFactor = 0.55f; s.slowSeconds = 3f; });
            Book("skill_meteor", "skill_geyser", "Geyser", "The ground bubbles at the cursor — then a geyser erupts and throws everything on it into the air.", 1.2f, 1f, SpellStyle.Geyser,
                 s => { s.delay = 0.9f; s.radius = Mathf.Max(3f, s.radius); s.stunSeconds = 1.4f; });
            Book("skill_frost_lance", "skill_riptide", "Riptide", "A wave rolls out in a straight line, hitting and slowing everything in its path.", 1.25f, 1.1f, SpellStyle.Riptide,
                 s => { s.projectileRadius = Mathf.Max(1.4f, s.projectileRadius * 1.5f); s.slowFactor = 0.5f; s.slowSeconds = 2.5f; s.range = Mathf.Max(14f, s.range); });

            // ---- the lighthouse lamp's missing parts (Chapter III quest items, hidden in five houses)
            foreach (var part in new[]
            {
                new[] { "item_lamp_prism", "Lamp Prism", "A heavy ring of cut glass, wrapped in oilcloth: one of the great lens's prisms. Tobias will want this." },
                new[] { "item_lamp_burner", "Brass Burner", "A lighthouse burner with three wicks, its brass gone green. Tobias will want this." },
                new[] { "item_lamp_chimney", "Lamp Chimney", "A tall glass chimney, not a crack in it — a small miracle. Tobias will want this." },
                new[] { "item_lamp_reflector", "Silvered Reflector", "A curved silvered mirror the size of a shield, still bright under the dust. Tobias will want this." },
                new[] { "item_lamp_clockwork", "Clockwork Drive", "Gears, a spring and a governor in an iron case: what turns a lighthouse lamp. Tobias will want this." },
            })
                I(part[0], part[1], ItemCategory.Quest, part[2], 0, 1.5f, new Color(0.85f, 0.75f, 0.45f));

            // ---- what the harbour gives back instead of fish (junk: worth a copper or two to Tobias)
            I("item_junk_boot", "Old Boot", ItemCategory.Misc, "A sea boot, full of water and one very surprised crab. Someone's foot was in this once.", 2, 0.8f, new Color(0.3f, 0.2f, 0.12f));
            I("item_junk_bottle", "Green Bottle", ItemCategory.Misc, "A green glass bottle with the cork still in. Empty — no message, sadly.", 3, 0.4f, new Color(0.25f, 0.5f, 0.3f));
            I("item_junk_tin", "Rusty Tin", ItemCategory.Misc, "A tin of something long gone to rust and brine.", 1, 0.3f, new Color(0.55f, 0.35f, 0.25f));
            I("item_junk_net", "Tangled Net", ItemCategory.Misc, "A wad of old net and weed. Might be mended, by someone with a lot of patience.", 4, 1.2f, new Color(0.45f, 0.42f, 0.3f));
            I("item_junk_driftwood", "Driftwood", ItemCategory.Misc, "A sea-bleached branch, smooth as bone.", 1, 1.0f, new Color(0.6f, 0.55f, 0.45f));
            // ---- Tobias's map of the town, with the houses where the lamp parts went (given with "Mending the Light")
            I(UI.SketchMap.ItemId, "Tobias's Sketch Map", ItemCategory.Quest,
              "The town drawn from memory in pencil on the back of a log page, five houses circled in red. Left-click it (or press Tab) to look.", 0, 0.1f, new Color(0.85f, 0.78f, 0.6f));

            // ---- the first quest: survive
            var q = Quest(CoastManager.SurviveQuest, "Salt and Silence", true, "Yourself",
                "Saltreach is empty: no people, no smoke, no boats moving. Before anything else you have to stay alive here — water, food, a place to sleep. The town square looks like the safest place in town.",
                "You can survive here. For now.", Rw(0, 220),
                Obj(ObjectiveKind.Flag, "ch3_waterskin", 1, "Find something to carry water in"),
                Obj(ObjectiveKind.Flag, "ch3_filled_skin", 1, "Fill it at the fountain in the square"),
                Obj(ObjectiveKind.Flag, "ch3_rod", 1, "Find a fishing rod (a fisherman's hut by the west pier?)"),
                Obj(ObjectiveKind.Flag, "ch3_caught", 1, "Catch a fish from a pier"),
                Obj(ObjectiveKind.Flag, "ch3_cooked", 1, "Cook it at your camp fire (pitch the tent in the square)"),
                Obj(ObjectiveKind.Flag, "ch3_tent", 1, "Pitch your camp kit in the town square (right-click it in the bag)"));

            // ---- the second: is anyone left? (the keeper in the lighthouse)
            var q2 = Quest(CoastManager.SurvivorQuest, "Is Anyone Left?", true, "Yourself",
                "A whole town can't simply vanish. Someone must still be here — at night a lamp burns at the top of the lighthouse at the end of the breakwater.",
                "You're not alone in Saltreach after all.", Rw(0, 200),
                Obj(ObjectiveKind.Flag, "met_keeper", 1, "Find a survivor (a light burns in the lighthouse at night)"));

            // ---- fishmen, the keeper's two jobs and his shop (CoastBuilder.Fishmen.cs)
            var moreQuests = new List<Object>(); var shopList = new List<Object>(); var enemyList = new List<Object>();
            BuildFishmenData(moreQuests, shopList, enemyList);

            var so = new SerializedObject(db);
            Append(so.FindProperty("items"), items.ToArray());
            Append(so.FindProperty("skills"), skills.ToArray());
            var allQuests = new List<Object> { q, q2 }; allQuests.AddRange(moreQuests);
            Append(so.FindProperty("quests"), allQuests.ToArray());
            Append(so.FindProperty("shops"), shopList.ToArray());
            var enemiesProp = so.FindProperty("enemies");
            if (enemiesProp != null) Append(enemiesProp, enemyList.ToArray());
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(db);
            AssetDatabase.SaveAssets();
            Debug.Log("[Coast] data: " + items.Count + " items, " + skills.Count + " water spells, " + allQuests.Count + " quests, the fishmen and the keeper's shop.");
        }

        /// <summary>New icon PNGs import as sprites (single, no mipmaps), like the rest.</summary>
        static void FixIconImports()
        {
            foreach (var dir in new[] { IconDir, SkillIconDir })
                foreach (var g in AssetDatabase.FindAssets("t:Texture2D", new[] { dir }))
                {
                    var p = AssetDatabase.GUIDToAssetPath(g);
                    var imp = AssetImporter.GetAtPath(p) as TextureImporter;
                    if (imp == null || imp.textureType == TextureImporterType.Sprite) continue;
                    imp.textureType = TextureImporterType.Sprite; imp.spriteImportMode = SpriteImportMode.Single; imp.mipmapEnabled = false; imp.alphaIsTransparency = true;
                    imp.SaveAndReimport();
                }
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

        static QuestDefinition Quest(string id, string title, bool main, string giver, string desc, string hint, QuestReward reward, params QuestObjective[] objectives)
        {
            string path = QuestDir + "/" + id + ".asset";
            var q = AssetDatabase.LoadAssetAtPath<QuestDefinition>(path);
            if (q == null) { q = ScriptableObject.CreateInstance<QuestDefinition>(); AssetDatabase.CreateAsset(q, path); }
            q.id = id; q.title = title; q.main = main; q.giver = giver; q.description = desc; q.turnInHint = hint;
            q.requires = null; q.requiresFlag = null; q.reward = reward; q.objectives = objectives; q.endsChapter = false;
            EditorUtility.SetDirty(q);
            return q;
        }

        static QuestObjective Obj(ObjectiveKind kind, string key, int count, string text) => new QuestObjective { kind = kind, key = key, count = count, text = text };
        static QuestReward Rw(int gold, int xp) => new QuestReward { gold = gold, xp = xp, rankPoints = 0, item = null, itemCount = 1 };
    }
}
