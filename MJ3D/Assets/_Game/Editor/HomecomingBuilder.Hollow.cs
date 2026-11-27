using System.Collections.Generic;
using Ashvale.AI;
using Ashvale.Dialogue;
using Ashvale.Dungeon;
using Ashvale.Homecoming;
using Ashvale.Items;
using Ashvale.Npc;
using Ashvale.Stats;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Ashvale.EditorTools
{
    /// <summary>
    /// Chapter IX's Hollow (build plan step 5): Chapter I's monsters for a hero of level 80–90, the new weapon and armour
    /// tier in their loot and the chests, the Traveller as a boss, Vaelor and her (Elin or Lira) as people to talk to;
    /// wired into the Dungeon scene's manager. Menu "Ashvale/Chapter 9/Build the Hollow (data)".
    /// </summary>
    public static partial class HomecomingBuilder
    {
        const string EnemyDir = "Assets/_Game/Data/Enemies/Hollow9";
        const string LootDir = "Assets/_Game/Data/Loot";
        const string DungeonScenePath = "Assets/_Game/Scenes/Chapter1 Ashvale/Dungeon.unity";
        /// <summary>Chapter I's monsters against a hero come back at level 80–90 ("much, much stronger", the user).</summary>
        const float HollowHp = 3.5f, HollowDamage = 2.8f, HollowXp = 3f;

        public const string Runeblade = "item_c9_runeblade", Fang = "item_c9_mossfang", Maul = "item_c9_bone_maul", Rootstaff = "item_c9_rootheart_staff";
        public const string Helm = "item_c9_deepguard_helm", Hauberk = "item_c9_deepguard_hauberk", Gauntlets = "item_c9_deepguard_gauntlets", Greaves = "item_c9_deepguard_boots",
                            Robe = "item_c9_rootweave_robe";

        [MenuItem("Ashvale/Chapter 9/Build the Hollow (data)")]
        public static void BuildHollow()
        {
            if (EditorApplication.isPlaying) { Debug.LogWarning("[Homecoming] stop play mode first"); return; }
            if (!AssetDatabase.IsValidFolder(EnemyDir)) AssetDatabase.CreateFolder("Assets/_Game/Data/Enemies", "Hollow9");
            if (!AssetDatabase.IsValidFolder(ItemDir)) AssetDatabase.CreateFolder("Assets/_Game/Data/Items", "Homecoming");
            var tier = MakeTier();
            var weapons = new[] { tier[0], tier[1], tier[2], tier[3] };
            var enemies = MakeHollowEnemies(tier);
            var chest = CopyLoot("Loot_Chest", "Loot_c9_Chest", 4f, tier, 0.3f, 0f);
            var rich = CopyLoot("Loot_Chest", "Loot_c9_ChestRich", 6f, tier, 0.75f, 0.35f);
            var traveller = MakeTraveller();
            var vaelor = Person(TravellerFight.VaelorNpc, "Vaelor", "The Traveller", "V5_c1_aldric", VaelorTalk());
            var her = HerTalk();
            HerDay(Person("npc_c9_elin", "Elin", "Stayed behind in Ashvale", "V5_c1_elin", her));
            HerDay(Person("npc_c9_lira", "Lira", "Stayed behind in Ashvale", "V5_c1_lira", her));
            AssetDatabase.SaveAssets();
            var paths = new Dictionary<Object, string>();
            foreach (var o in new Object[] { chest, rich, traveller, vaelor }) paths[o] = AssetDatabase.GetAssetPath(o);
            foreach (var e in enemies) paths[e] = AssetDatabase.GetAssetPath(e);

            // the Dungeon scene's manager
            var open = EditorSceneManager.GetActiveScene().path;
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            var sc = EditorSceneManager.OpenScene(DungeonScenePath, OpenSceneMode.Single);
            var dm = Object.FindFirstObjectByType<DungeonManager>();
            // (opening a scene unloads assets nothing in it refers to yet: load everything again by path)
            T Again<T>(T o) where T : Object => AssetDatabase.LoadAssetAtPath<T>(paths[o]);
            if (dm != null)
            {
                var so = new SerializedObject(dm);
                var list = so.FindProperty("ninthEnemies");
                list.arraySize = enemies.Count;
                for (int i = 0; i < enemies.Count; i++) list.GetArrayElementAtIndex(i).objectReferenceValue = Again(enemies[i]);
                so.FindProperty("ninthChestLoot").objectReferenceValue = Again(chest);
                so.FindProperty("ninthRichLoot").objectReferenceValue = Again(rich);
                so.FindProperty("travellerBoss").objectReferenceValue = Again(traveller);
                so.FindProperty("vaelorNpc").objectReferenceValue = Again(vaelor);
                so.ApplyModifiedPropertiesWithoutUndo();
                EditorSceneManager.MarkSceneDirty(sc);
                EditorSceneManager.SaveScene(sc);
            }
            else Debug.LogWarning("[Homecoming] no DungeonManager in " + DungeonScenePath);
            if (!string.IsNullOrEmpty(open)) EditorSceneManager.OpenScene(open, OpenSceneMode.Single);
            Debug.Log("[Homecoming] the Hollow's data built (" + enemies.Count + " monsters, " + tier.Count + " items)");
        }

        // ------------------------------------------------------------------ the tier (levels 80–90)

        static ItemDefinition Gear(string id, string name, string desc, ItemCategory cat, EquipSlot slot, string icon, Color c, int value, float weight)
        {
            string path = ItemDir + "/" + id + ".asset";
            var d = AssetDatabase.LoadAssetAtPath<ItemDefinition>(path);
            if (d == null) { d = ScriptableObject.CreateInstance<ItemDefinition>(); AssetDatabase.CreateAsset(d, path); }
            d.id = id; d.displayName = name; d.description = desc; d.category = cat; d.slot = slot;
            d.value = value; d.weight = weight; d.maxStack = 1; d.iconColor = c;
            string iconPath = "Assets/_Game/Art/Resources/Icons/" + icon + ".png";
            if (AssetImporter.GetAtPath(iconPath) is TextureImporter ti && (ti.textureType != TextureImporterType.Sprite || ti.spriteImportMode != SpriteImportMode.Single))
            { ti.textureType = TextureImporterType.Sprite; ti.spriteImportMode = SpriteImportMode.Single; ti.alphaIsTransparency = true; ti.mipmapEnabled = false; ti.SaveAndReimport(); }
            d.icon = AssetDatabase.LoadAssetAtPath<Sprite>(iconPath);
            EditorUtility.SetDirty(d);
            AddTo("items", d);
            return d;
        }

        /// <summary>The new tier, found only in the Hollow in Chapter IX (above Emberfall's): four weapons, the Deepguard
        /// mail and a mage's robe. The weapons' held models and icons: Blender/tools/ch9_weapons.py.</summary>
        static List<ItemDefinition> MakeTier()
        {
            var list = new List<ItemDefinition>();
            ItemDefinition Weapon(string id, string name, string desc, string icon, Color c, int value, float weight, GearRole role, bool two, float dmg, float interval, float range, StatRequirement need, params StatBonus[] bonus)
            {
                var d = Gear(id, name, desc, ItemCategory.Weapon, EquipSlot.Weapon, icon, c, value, weight);
                d.role = role; d.twoHanded = two; d.damage = dmg; d.attackInterval = interval; d.range = range;
                d.maxDurability = 100f; d.canRollRarity = true; d.requirements = new[] { need }; d.bonuses = bonus;
                EditorUtility.SetDirty(d); list.Add(d); return d;
            }
            ItemDefinition Wear(string id, string name, string desc, EquipSlot slot, string icon, Color c, int value, float weight, float armor, StatRequirement need, params StatBonus[] bonus)
            {
                var d = Gear(id, name, desc, ItemCategory.Armor, slot, icon, c, value, weight);
                d.armor = armor; d.maxDurability = 100f; d.canRollRarity = true; d.requirements = new[] { need }; d.bonuses = bonus;
                EditorUtility.SetDirty(d); list.Add(d); return d;
            }
            Weapon(Runeblade, "Runeblade of the Deep", "A long straight blade from somewhere far under the Hollow, its fuller cut with runes that still glow faintly blue.",
                   "item_c9_runeblade", new Color(0.55f, 0.75f, 0.95f), 900, 3.4f, GearRole.Warrior, false, 24f, 1.0f, 1.65f, new StatRequirement(Stat.Strength, 28), new StatBonus(Stat.Strength, 4f));
            Weapon(Fang, "Mossfang", "A curved knife ground from something's tooth, green with the Hollow's moss in every groove. Quick and wicked.",
                   "item_c9_mossfang", new Color(0.55f, 0.75f, 0.45f), 880, 1.4f, GearRole.Rogue, false, 17f, 0.58f, 1.4f, new StatRequirement(Stat.Dexterity, 28), new StatBonus(Stat.CritChance, 0.07f));
            Weapon(Maul, "Bone Golem Maul", "A great knuckle of fused bone on an iron haft. Two hands, slow, and nothing it hits stays standing.",
                   "item_c9_bone_maul", new Color(0.88f, 0.84f, 0.72f), 950, 6f, GearRole.Warrior, true, 34f, 1.3f, 1.75f, new StatRequirement(Stat.Strength, 32));
            Weapon(Rootstaff, "Rootheart Staff", "A living root as thick as a wrist, wound round a heart of green crystal. Spells cast through it come out far stronger.",
                   "item_c9_rootheart_staff", new Color(0.45f, 0.85f, 0.55f), 1000, 2.4f, GearRole.Mage, true, 12f, 1.0f, 1.9f, new StatRequirement(Stat.Intelligence, 28),
                   new StatBonus(Stat.SpellPower, 0f, 0.5f), new StatBonus(Stat.MaxMana, 60f));
            Wear(Helm, "Deepguard Helm", "Blackened iron with a guard's crest worn smooth. The guild's deep wardens wore these, once.", EquipSlot.Helmet, "item_iron_helm", new Color(0.35f, 0.38f, 0.42f), 520, 2f, 5f, new StatRequirement(Stat.Strength, 22));
            Wear(Hauberk, "Deepguard Hauberk", "Heavy black mail over padded leather, the deep wardens' sign on the breast.", EquipSlot.Chest, "item_chainmail", new Color(0.35f, 0.38f, 0.42f), 800, 7f, 10f, new StatRequirement(Stat.Strength, 24));
            Wear(Gauntlets, "Deepguard Gauntlets", "Iron-plated gloves, the knuckles dented from use.", EquipSlot.Gloves, "item_iron_gauntlets", new Color(0.35f, 0.38f, 0.42f), 420, 1.5f, 4f, new StatRequirement(Stat.Strength, 22));
            Wear(Greaves, "Deepguard Boots", "Iron-shod boots made for wet stone and long stairs.", EquipSlot.Boots, "item_boarding_boots", new Color(0.35f, 0.38f, 0.42f), 460, 2f, 5f, new StatRequirement(Stat.Strength, 22));
            Wear(Robe, "Rootweave Robe", "Grey cloth woven through with fine living roots. It hums when you call up a spell.", EquipSlot.Chest, "item_apprentice_robe", new Color(0.42f, 0.55f, 0.42f), 820, 2f, 5f, new StatRequirement(Stat.Intelligence, 24),
                 new StatBonus(Stat.SpellPower, 0f, 0.15f), new StatBonus(Stat.MaxMana, 50f));
            return list;
        }

        // ------------------------------------------------------------------ monsters

        /// <summary>Each of Chapter I's Hollow monsters as its Chapter IX self ("c9_…"): ×3.5 health, ×2.8 damage, ×3 XP;
        /// its own loot (the old drops, more gold, a chance at the tier).</summary>
        static List<EnemyDefinition> MakeHollowEnemies(List<ItemDefinition> tier)
        {
            var list = new List<EnemyDefinition>();
            var ids = new[] { "enemy_giant_rat", "enemy_skeleton_warrior", "enemy_skeleton_archer", "enemy_ghost", "enemy_cave_spider", "enemy_goblin_scavenger", "enemy_skeleton_captain", "enemy_bone_golem" };
            foreach (var guid in AssetDatabase.FindAssets("t:EnemyDefinition", new[] { "Assets/_Game/Data/Enemies" }))
            {
                var src = AssetDatabase.LoadAssetAtPath<EnemyDefinition>(AssetDatabase.GUIDToAssetPath(guid));
                if (src == null || System.Array.IndexOf(ids, src.id) < 0) continue;
                string id = DungeonManager.NinthId(src.id), path = EnemyDir + "/" + id + ".asset";
                var d = AssetDatabase.LoadAssetAtPath<EnemyDefinition>(path);
                if (d == null) { d = Object.Instantiate(src); AssetDatabase.CreateAsset(d, path); }
                else EditorUtility.CopySerialized(src, d);
                d.name = id; d.id = id;
                d.maxHealth = Mathf.Round(src.maxHealth * HollowHp);
                d.attackDamage = Mathf.Round(src.attackDamage * HollowDamage);
                d.xp = Mathf.RoundToInt(src.xp * HollowXp);
                bool big = src.id == "enemy_skeleton_captain" || src.id == "enemy_bone_golem";
                if (src.lootTable != null) d.lootTable = CopyLoot(src.lootTable.name, "Loot_c9_" + id.Substring(3), 4f, tier, src.id == "enemy_bone_golem" ? 0.5f : big ? 0.25f : 0.04f, big ? 0.2f : 0f);
                EditorUtility.SetDirty(d);
                list.Add(d);
            }
            return list;
        }

        /// <summary>A copy of a loot table: its drops kept, gold ×<paramref name="gold"/>, the tier as its gear.</summary>
        static LootTable CopyLoot(string from, string to, float gold, List<ItemDefinition> tier, float gearChance, float luck)
        {
            var src = AssetDatabase.LoadAssetAtPath<LootTable>(LootDir + "/" + from + ".asset");
            string path = LootDir + "/" + to + ".asset";
            var t = AssetDatabase.LoadAssetAtPath<LootTable>(path);
            if (t == null) { t = ScriptableObject.CreateInstance<LootTable>(); AssetDatabase.CreateAsset(t, path); }
            if (src != null) { t.entries = src.entries; t.goldMin = Mathf.RoundToInt(src.goldMin * gold); t.goldMax = Mathf.RoundToInt(src.goldMax * gold); }
            t.gearPool = tier.ToArray(); t.gearChance = gearChance; t.luck = luck;
            EditorUtility.SetDirty(t);
            return t;
        }

        /// <summary>The Traveller as the fifth floor's boss: Aldric's look, fire bolts at range; 4,000 health (the medallion
        /// falls at 70 %), his shield on top (<see cref="TravellerSkills"/>). He never dies.</summary>
        static EnemyDefinition MakeTraveller()
        {
            string path = EnemyDir + "/c9_traveller.asset";
            var d = AssetDatabase.LoadAssetAtPath<EnemyDefinition>(path);
            if (d == null) { d = ScriptableObject.CreateInstance<EnemyDefinition>(); AssetDatabase.CreateAsset(d, path); }
            d.id = "c9_traveller"; d.displayName = "The Traveller";
            d.maxHealth = 4000f; d.armor = 12f; d.moveSpeed = 4.2f; d.aggroRange = 40f; d.leashRange = 80f; d.relentless = true; d.packAlertRadius = 0f;
            d.isRanged = true; d.attackRange = 13f; d.projectileSpeed = 20f; d.attackType = Combat.DamageType.Fire; d.projectileColor = new Color(1f, 0.5f, 0.15f);
            d.attackDamage = 60f; d.windup = 0.6f; d.recovery = 0.4f; d.attackCooldown = 1.5f; d.knockback = 0.8f;   // (balance 2026-10-30: 70 → 60)
            d.xp = 0; d.masteryKills = 1; d.lootTable = null; d.scale = 1f; d.creature = CreatureKind.None; d.creatureModel = null;
            d.visualPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Game/Prefabs/Resources/Visuals/V5_c1_aldric.prefab");
            EditorUtility.SetDirty(d);
            return d;
        }

        // ------------------------------------------------------------------ people

        static NpcDefinition Person(string id, string name, string title, string visual, DialogueGraph talk)
        {
            string path = "Assets/_Game/Data/Npcs/" + id + ".asset";
            var d = AssetDatabase.LoadAssetAtPath<NpcDefinition>(path);
            if (d == null) { d = ScriptableObject.CreateInstance<NpcDefinition>(); AssetDatabase.CreateAsset(d, path); }
            d.id = id; d.displayName = name; d.title = title; d.dialogue = talk; d.height = 1f;
            d.visualPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Game/Prefabs/Resources/Visuals/" + visual + ".prefab");
            d.schedule = new ScheduleEntry[0];
            EditorUtility.SetDirty(d);
            return d;
        }

        static DialogueCondition C(ConditionKind k, string key) => new DialogueCondition { kind = k, key = key };
        static DialogueEffect E(EffectKind k, string key) => new DialogueEffect { kind = k, key = key };
        static DialogueChoice Ch(string text, string next, DialogueCondition[] conds = null, params DialogueEffect[] eff) => new DialogueChoice { text = text, next = next, conditions = conds, effects = eff };
        static DialogueNode N(string id, string line, bool entry = false, DialogueCondition[] when = null, params DialogueChoice[] choices) => new DialogueNode { id = id, line = line, entry = entry, entryConditions = when, choices = choices };

        static DialogueGraph Graph(string id, params DialogueNode[] nodes)
        {
            string path = "Assets/_Game/Data/Dialogues/" + id + ".asset";
            var g = AssetDatabase.LoadAssetAtPath<DialogueGraph>(path);
            if (g == null) { g = ScriptableObject.CreateInstance<DialogueGraph>(); AssetDatabase.CreateAsset(g, path); }
            g.id = id; g.nodes = nodes;
            EditorUtility.SetDirty(g);
            return g;
        }

        /// <summary>Vaelor after the medallion (the main quest's talk; the lines are Claude's, the user corrects them): what
        /// he digs for, Aldric, his apprentice (and her hint about the medallion), the posters, then his spellbook.</summary>
        static DialogueGraph VaelorTalk()
        {
            var F = ConditionKind.FlagSet; var NF = ConditionKind.FlagNotSet;
            const string AskedDig = "ch9_vaelor_dig", AskedAldric = "ch9_vaelor_aldric", AskedHer = "ch9_vaelor_her";
            var Custom = EffectKind.Custom;
            return Graph("dlg_c9_vaelor",
                // at the homestead (the base): setting off once the three lessons are done; the lessons; the table
                N("set_off", "That's all nine. You're strong enough now — are we going?", true,
                  System.Array.ConvertAll(HomecomingStory.AllLessons, f => C(F, f)),
                  Ch("Let's go.", null, null, E(Custom, "c9_setoff")), Ch("Not yet.", null)),
                N("others", "Mine are done. Ezra and Nyx have three each for you as well — find them about the place.", true,
                  new[] { C(F, HomecomingStory.ReachedHome), C(F, HomecomingStory.TrainedCourse), C(F, HomecomingStory.TrainedDuel), C(F, HomecomingStory.TrainedFocus) },
                  Ch("All right.", null)),
                N("lessons", "Which one, then? Mind — no one's dying in my yard, but you'll wish you had.", true, new[] { C(F, HomecomingStory.Talked) },
                  Ch("The fold course.", null, new[] { C(NF, HomecomingStory.TrainedCourse) }, E(Custom, "c9_course")),
                  Ch("A duel with you.", null, new[] { C(NF, HomecomingStory.TrainedDuel) }, E(Custom, "c9_duel")),
                  Ch("Holding my focus.", null, new[] { C(NF, HomecomingStory.TrainedFocus) }, E(Custom, "c9_focus"))),
                N("table", "Sit down. We were just getting to the interesting part.", true, new[] { C(F, HomecomingStory.ReachedHome) },
                  Ch("Sit with them.", null, null, E(Custom, "c9_table")), Ch("In a moment.", null)),
                N("after", "Ready? She'll be waiting at the top. Lead the way — I'm right behind you.", true, new[] { C(F, HomecomingStory.TalkedToVaelor) },
                  Ch("Let's go up.", null)),
                N("hello", "Ask, then. My mana's spent and it comes back slowly; we've a little time.", true, null,
                  // (three answers at most: each question goes once asked; then his lesson and the posters)
                  Ch("What are you digging for down here?", "dig", new[] { C(NF, AskedDig) }, E(EffectKind.SetFlag, AskedDig)),
                  Ch("Why Ashvale? Why \"Aldric\"?", "aldric", new[] { C(NF, AskedAldric) }, E(EffectKind.SetFlag, AskedAldric)),
                  Ch("And {love}? She's with you?", "her", new[] { C(NF, AskedHer) }, E(EffectKind.SetFlag, AskedHer)),
                  Ch("Is there anything you can teach me?", "teach", new[] { C(F, AskedDig), C(F, AskedAldric), C(F, AskedHer) }),
                  Ch("The posters say you're a villain.", "posters", new[] { C(F, AskedDig), C(F, AskedAldric), C(F, AskedHer) })),
                N("dig", "The thing that came up out of this hole in the spring wasn't born here. Something under the old queen's nest broke open when the ceiling came down. I came back to see what — and to be sure the government doesn't find it first.", false, null,
                  Ch("And have you found it?", "dig2")),
                N("dig2", "Not yet. Stone by stone, a hand's width a night. ...Ask me something else.", false, null, Ch("All right.", "hello")),
                N("aldric", "Ashvale was the quietest place in the world to hide. A tired old man at the guild, signing up farm boys. Nobody looks twice at Aldric. I liked him, to be honest.", false, null,
                  Ch("You signed me up.", "aldric2")),
                N("aldric2", "I did. I remember thinking you'd not last a week. Shows what I know.", false, null, Ch("Thanks, I think.", "hello")),
                N("her", "My apprentice. The day the ceiling came down I saw what she has in her — more than she knew herself. I've been teaching her ever since. She'll come with us when we go.", false, null,
                  Ch("She sent me down here.", "her2")),
                N("her2", "Did she? ...It was her that told me my medallion might be down here, in the rubble. Funny, the way things turn out. Well. She's been right before.", false, null,
                  Ch("Funny.", "hello")),
                N("posters", "So do yours, these days. {Epithet}, the fourth villain, they're calling you. Welcome. The company's better than the pay.", false, null, Ch("Wonderful.", "hello")),
                N("teach", "One thing, for the road. My own trick: fold the air between here and there, and step through. It drinks mana like a horse drinks water — mind that.", false, null,
                  Ch("Thank you, Vaelor.", "after2", null, E(EffectKind.GiveItem, HomecomingStory.TeleportBook), E(EffectKind.SetFlag, HomecomingStory.TalkedToVaelor))),
                N("after2", "Read it when you've a quiet minute. Now — up. She'll be worried.", false, null, Ch("Let's go.", null)));
        }

        /// <summary>Her, about the town after the meeting (either girl: the lines fit both). She has the shops' keys
        /// (the user, 2026-11-25): asked, she walks him to the alchemist's or the smithy and serves from behind the counter
        /// (<see cref="HerErrands"/>).</summary>
        static DialogueGraph HerTalk()
        {
            var F = ConditionKind.FlagSet;
            var Custom = EffectKind.Custom;
            return Graph("dlg_c9_her",
                N("back", "You're back! Did you find out who it is?", true, new[] { C(F, HomecomingStory.TalkedToVaelor) },
                  Ch("I did. Come and see.", null)),
                N("waiting", "Be careful down there. Whatever came up out of it in the spring is still about. I'll be around the town if you need me.", true, null,
                  Ch("I need to buy a few things.", "shop"),
                  Ch("What happened to everyone?", "town"),
                  Ch("I'll be back.", null)),
                N("shop", "The shopkeepers left me their keys. What do you need: the alchemist's, or Garrick's smithy? Come with me.", false, null,
                  Ch("The alchemist's.", null, null, E(Custom, HerErrands.ToAlchemist)),
                  Ch("The smithy.", null, null, E(Custom, HerErrands.ToSmith)),
                  Ch("Nothing, after all.", "waiting")),
                N("town", "Sent south, to the river towns. The guild went with them, what's left of it. They'll come back when it's safe. If it's ever safe.", false, null,
                  Ch("I need to buy a few things.", "shop"),
                  Ch("I'll be back.", null)));
        }
    }
}
