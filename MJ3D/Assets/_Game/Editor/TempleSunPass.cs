using System.Collections.Generic;
using Ashvale.AI;
using Ashvale.Combat;
using Ashvale.Dungeon;
using Ashvale.Items;
using Ashvale.Skills;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Ashvale.EditorTools
{
    /// <summary>
    /// Batch 17, the Temple of the Sun (safe to run again):
    /// - stronger temple dwellers; the Mummy Priest becomes a giant (skills in MummyPriestSkills);
    /// - the Tomb Warden archer mini-boss on floor 2 (skills in ArcherSkills);
    /// - five temple spells and their tomes for the sun-sealed chests: Fireball II, Chain Lightning II and three new
    ///   kinds (Meteor, Life Drain, Frost Lance);
    /// - the new / restyled icons (Art/Resources/Icons, SkillIcons) imported as sprites and assigned.
    /// </summary>
    public static class TempleSunPass
    {
        const string ItemDir = "Assets/_Game/Data/Items", EnemyDir = "Assets/_Game/Data/Enemies", LootDir = "Assets/_Game/Data/Loot", SkillDir = "Assets/_Game/Data/Skills";
        const string IconDir = "Assets/_Game/Art/Resources/Icons", SkillIconDir = "Assets/_Game/Art/Resources/SkillIcons";
        const string TempleScene = "Assets/_Game/Scenes/Chapter2 Sunscar/Temple.unity";

        [MenuItem("Ashvale/Apply Temple of the Sun (bosses, warden, temple spells, icons)")]
        public static void Run()
        {
            if (EditorApplication.isPlaying) { Debug.LogWarning("Stop play mode first."); return; }
            ImportIcons();
            var log = new List<string>();

            // ---- stronger temple dwellers
            Tune("Mummy", 250f, 10f, 27f, log);
            Tune("CursedSkeleton", 165f, 5f, 21f, log);
            Tune("SandSpirit", 125f, 0f, 19f, log);
            var priest = Load<EnemyDefinition>(EnemyDir + "/MummyPriest.asset");
            if (priest != null)
            {
                priest.maxHealth = 3600f; priest.armor = 20f; priest.attackDamage = 46f;
                priest.scale = 4.6f;                 // about three times the height he had: a giant in his hall
                priest.attackRange = 2.6f; priest.knockback = 3f; priest.moveSpeed = 2.7f;
                priest.windup = 0.85f; priest.attackCooldown = 1.8f; priest.aggroRange = 16f; priest.relentless = true;
                // a mummy, not an orc: the wrapped body of the mummies, bandage-pale, gilded by MummyPriestSkills
                var mummy = Load<EnemyDefinition>(EnemyDir + "/Mummy.asset");
                if (mummy != null && mummy.visualPrefab != null) priest.visualPrefab = mummy.visualPrefab;
                priest.visualTint = new Color(0.94f, 0.87f, 0.68f); priest.color = priest.visualTint;
                EditorUtility.SetDirty(priest);
                log.Add("priest");
            }

            // ---- the Tomb Warden
            var warden = Warden();
            if (warden != null) log.Add("warden");

            // ---- temple spells and tomes
            var skills = new List<SkillDefinition>();
            var tomes = new List<ItemDefinition>();
            Spell("skill_fireball_1", "skill_fireball_2", "Fireball II", "A heavier fireball from the sun-priests' archive: more damage, a wider blast.", skills, tomes, 280, s =>
            {
                s.baseDamage *= 1.6f; s.manaCost *= 1.35f; s.radius = 3.2f; s.projectileScale = Mathf.Min(1.2f, s.projectileScale * 1.35f);
            });
            Spell("skill_chainlightning_1", "skill_chainlightning_2", "Chain Lightning II", "Lightning that leaps further, between more foes, and hits harder.", skills, tomes, 280, s =>
            {
                s.baseDamage *= 1.5f; s.manaCost *= 1.35f; s.chainJumps += 3; s.chainRange *= 1.25f; s.chainFalloff = Mathf.Min(0.9f, s.chainFalloff + 0.08f);
            });
            Spell("skill_fireball_1", "skill_meteor", "Meteor", "Mark a spot: a second later a burning stone falls from the sky on it, crushing and stunning everything there.", skills, tomes, 340, s =>
            {
                s.kind = SkillKind.Meteor; s.element = DamageType.Fire; s.baseDamage = 74f; s.manaCost = 42f; s.cooldown = 9f; s.castTime = 0.45f;
                s.radius = 4.2f; s.range = 16f; s.delay = 1.1f; s.stunSeconds = 0.9f; s.knockback = 2f; s.color = new Color(1f, 0.38f, 0.12f); s.shortLabel = "ME";
            });
            Spell("skill_spiritbolt_1", "skill_life_drain", "Life Drain", "Tear the life out of the enemy nearest your cursor: it takes dark damage and you heal for 60 % of it.", skills, tomes, 320, s =>
            {
                s.kind = SkillKind.Drain; s.element = DamageType.Necrotic; s.baseDamage = 30f; s.manaCost = 24f; s.cooldown = 3f; s.castTime = 0.25f;
                s.range = 12f; s.drainShare = 0.6f; s.radius = 0f; s.color = new Color(0.86f, 0.16f, 0.27f); s.shortLabel = "LD";
            });
            Spell("skill_frostnova_1", "skill_frost_lance", "Frost Lance", "A lance of ice that flies straight through every enemy in a line, slowing them all.", skills, tomes, 320, s =>
            {
                s.kind = SkillKind.Lance; s.element = DamageType.Ice; s.baseDamage = 40f; s.manaCost = 26f; s.cooldown = 4f; s.castTime = 0.3f;
                s.range = 18f; s.projectileRadius = 0.8f; s.radius = 0f; s.slowFactor = 0.5f; s.slowSeconds = 3f; s.rootSeconds = 0f;
                s.color = new Color(0.55f, 0.85f, 1f); s.shortLabel = "FL";
            });
            log.Add(skills.Count + " spells");

            // ---- icons for items that shared a picture
            SetIcon("item_book_frostnova_1"); SetIcon("item_book_holylight_1");
            foreach (var id in new[] { "item_desert_robe", "item_sand_veil", "item_sunscar_map", "item_furlined_boots" }) SetIcon(id);

            // ---- register
            var db = Load<GameDatabase>("Assets/_Game/Data/GameDatabase.asset");
            var so = new SerializedObject(db);
            Append(so.FindProperty("items"), tomes.ToArray());
            Append(so.FindProperty("skills"), skills.ToArray());
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(db);
            AssetDatabase.SaveAssets();

            // ---- the temple scene gets its mini-boss
            if (warden != null)
            {
                string before = EditorSceneManager.GetActiveScene().path;
                var scene = EditorSceneManager.OpenScene(TempleScene, OpenSceneMode.Single);
                var dm = Object.FindAnyObjectByType<DungeonManager>();
                if (dm != null)
                {
                    dm.miniBoss = warden; dm.miniBossFloor = 2;
                    EditorUtility.SetDirty(dm);
                    EditorSceneManager.MarkSceneDirty(scene);
                    EditorSceneManager.SaveScene(scene);
                    log.Add("scene");
                }
                if (!string.IsNullOrEmpty(before) && before != TempleScene) EditorSceneManager.OpenScene(before, OpenSceneMode.Single);
            }
            Debug.Log("[TempleSun] " + string.Join(", ", log.ToArray()));
        }

        static T Load<T>(string path) where T : Object => AssetDatabase.LoadAssetAtPath<T>(path);

        static void Tune(string asset, float hp, float armor, float dmg, List<string> log)
        {
            var d = Load<EnemyDefinition>(EnemyDir + "/" + asset + ".asset");
            if (d == null) return;
            d.maxHealth = hp; d.armor = armor; d.attackDamage = dmg;
            EditorUtility.SetDirty(d);
            log.Add(asset);
        }

        static EnemyDefinition Warden()
        {
            var proto = Load<EnemyDefinition>(EnemyDir + "/CursedSkeleton.asset");
            if (proto == null) return null;
            string p = EnemyDir + "/TombWarden.asset";
            var d = Load<EnemyDefinition>(p);
            if (d == null) { d = Object.Instantiate(proto); AssetDatabase.CreateAsset(d, p); }
            else EditorUtility.CopySerialized(proto, d);
            d.name = "TombWarden"; d.id = EnemySkillSet.TombWardenId; d.displayName = "The Tomb Warden";
            d.maxHealth = 1150f; d.armor = 9f; d.attackDamage = 26f; d.moveSpeed = 3.2f; d.scale = 1.55f;
            d.aggroRange = 15f; d.leashRange = 30f; d.relentless = true; d.attackCooldown = 1.5f; d.packAlertRadius = 12f;
            d.attackType = DamageType.Fire; d.projectileColor = new Color(1f, 0.7f, 0.3f); d.projectileSpeed = 18f;
            d.visualTint = new Color(1f, 0.72f, 0.3f); d.color = d.visualTint;
            d.xp = 380; d.masteryKills = 999; d.tags = CreatureTag.Undead;
            string lp = LootDir + "/Loot_TombWarden.asset";
            var loot = Load<LootTable>(lp);
            if (loot == null) { loot = ScriptableObject.CreateInstance<LootTable>(); AssetDatabase.CreateAsset(loot, lp); }
            var src = Load<LootTable>(LootDir + "/Loot_CursedSkeleton.asset");
            if (src != null) loot.gearPool = src.gearPool;
            loot.goldMin = 120; loot.goldMax = 200; loot.gearChance = 1f;
            loot.entries = new[]
            {
                new LootEntry { item = Load<ItemDefinition>(ItemDir + "/item_minor_health_potion.asset"), chance = 1f, min = 2, max = 3 },
                new LootEntry { item = Load<ItemDefinition>(ItemDir + "/item_minor_mana_potion.asset"), chance = 1f, min = 2, max = 3 },
                new LootEntry { item = Load<ItemDefinition>(ItemDir + "/item_regen_draught.asset"), chance = 0.6f, min = 1, max = 1 },
            };
            EditorUtility.SetDirty(loot);
            d.lootTable = loot;
            EditorUtility.SetDirty(d);
            return d;
        }

        static void Spell(string baseId, string id, string name, string desc, List<SkillDefinition> skills, List<ItemDefinition> tomes, int value, System.Action<SkillDefinition> tweak)
        {
            SkillDefinition src = null;
            foreach (var g in AssetDatabase.FindAssets("t:SkillDefinition"))
            {
                var s0 = Load<SkillDefinition>(AssetDatabase.GUIDToAssetPath(g));
                if (s0 != null && s0.id == baseId) { src = s0; break; }
            }
            if (src == null) { Debug.LogWarning("[TempleSun] base skill missing " + baseId); return; }
            string path = SkillDir + "/" + id + ".asset";
            var sk = Load<SkillDefinition>(path);
            if (sk == null) { sk = Object.Instantiate(src); AssetDatabase.CreateAsset(sk, path); }
            else EditorUtility.CopySerialized(src, sk);
            sk.name = id; sk.id = id; sk.displayName = name; sk.description = desc;
            tweak(sk);
            EditorUtility.SetDirty(sk);
            skills.Add(sk);

            string bid = "item_book_" + id;
            string bp = ItemDir + "/" + bid + ".asset";
            var b = Load<ItemDefinition>(bp);
            if (b == null) { b = ScriptableObject.CreateInstance<ItemDefinition>(); AssetDatabase.CreateAsset(b, bp); }
            b.id = bid; b.displayName = "Tome: " + name; b.category = ItemCategory.SkillBook;
            b.description = "A sun-priest's tome from the Temple of the Sun. " + desc;
            b.value = value; b.weight = 1f; b.maxStack = 5; b.iconColor = sk.color; b.shortLabel = name.Substring(0, 2).ToUpperInvariant();
            b.slot = EquipSlot.None; b.teachesSkill = sk;
            b.icon = Load<Sprite>(IconDir + "/" + bid + ".png");
            EditorUtility.SetDirty(b);
            tomes.Add(b);
        }

        static void SetIcon(string id)
        {
            var d = Load<ItemDefinition>(ItemDir + "/" + id + ".asset");
            var sp = Load<Sprite>(IconDir + "/" + id + ".png");
            if (d == null || sp == null) return;
            d.icon = sp;
            EditorUtility.SetDirty(d);
        }

        /// <summary>Every icon PNG imports as an uncompressed sprite (new files come in as plain textures).</summary>
        static void ImportIcons()
        {
            foreach (var dir in new[] { IconDir, SkillIconDir })
                foreach (var g in AssetDatabase.FindAssets("t:Texture2D", new[] { dir }))
                {
                    string p = AssetDatabase.GUIDToAssetPath(g);
                    var ti = AssetImporter.GetAtPath(p) as TextureImporter;
                    if (ti == null || (ti.textureType == TextureImporterType.Sprite && ti.spriteImportMode == SpriteImportMode.Single && !ti.mipmapEnabled)) continue;
                    ti.textureType = TextureImporterType.Sprite;
                    ti.spriteImportMode = SpriteImportMode.Single;
                    ti.alphaIsTransparency = true;
                    ti.mipmapEnabled = false;
                    ti.textureCompression = TextureImporterCompression.Uncompressed;
                    ti.SaveAndReimport();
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
    }
}
