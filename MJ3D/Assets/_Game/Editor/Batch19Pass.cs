using System.Collections.Generic;
using System.Linq;
using Ashvale.Desert;
using Ashvale.Items;
using Ashvale.Skills;
using Ashvale.Survival;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Ashvale.EditorTools
{
    /// <summary>
    /// Batch 19 (safe to run again; every change sets absolute values): the economy (monsters drop little gold but
    /// more materials to sell, chests hold the gold, spell books and key gear cost a fortune, heavier packs), the
    /// spells (bigger areas, weaker heals with longer cooldowns, advanced spells with their own look), tougher
    /// clothes and magic gear, faster tiredness, maps held in the off hand (minimap), and in the Sunscar a real
    /// pool at the Far Oasis and a big coast-road signpost at Sunwell's north gate.
    /// </summary>
    public static class Batch19Pass
    {
        const string ItemDir = "Assets/_Game/Data/Items", LootDir = "Assets/_Game/Data/Loot", IconDir = "Assets/_Game/Art/Resources/Icons";
        const string DesertScene = "Assets/_Game/Scenes/Chapter2 Sunscar/Desert.unity";

        [MenuItem("Ashvale/Apply Batch 19 (economy, spells, oasis pool, coast sign)")]
        public static void Run()
        {
            if (EditorApplication.isPlaying) { Debug.LogWarning("Stop play mode first."); return; }
            var log = new List<string>();
            var db = AssetDatabase.LoadAssetAtPath<GameDatabase>("Assets/_Game/Data/GameDatabase.asset");

            // ---------------- new sellable materials ----------------
            ImportIcons();
            var tooth = Material(db, "item_worm_tooth", "Sandworm Tooth", "A tooth as long as your hand, still gritty with sand. Bone-carvers in any port pay well for these.", 45, 0.6f, new Color(0.95f, 0.9f, 0.78f), "WT");
            var linen = Material(db, "item_mummy_linen", "Grave Linen", "Old burial wrappings soaked in resin. Weavers and healers buy it by the armful.", 14, 0.3f, new Color(0.85f, 0.78f, 0.6f), "GL");
            var chitin = Material(db, "item_crawler_chitin", "Crawler Chitin", "A curved plate of canyon-crawler shell, hard as horn. Armourers like it.", 16, 0.5f, new Color(0.45f, 0.5f, 0.42f), "CC");
            var feather = Material(db, "item_vulture_feather", "Vulture Feather", "A long dark flight feather. Fletchers pay a little for good ones.", 7, 0.05f, new Color(0.35f, 0.3f, 0.28f), "VF");
            var dust = Material(db, "item_spirit_dust", "Spirit Dust", "Glittering sand left where a sand spirit came apart. It still hums faintly.", 18, 0.05f, new Color(0.95f, 0.8f, 0.45f), "SD");
            log.Add("5 materials");

            // ---------------- loot: little gold from monsters, more materials; chests hold the gold ----------------
            var bossGold = new Dictionary<string, Vector2Int>
            {
                { "Loot_MummyPriest", new Vector2Int(60, 110) }, { "Loot_GiantSnake", new Vector2Int(80, 140) },
                { "Loot_SpiderQueen", new Vector2Int(60, 100) }, { "Loot_TombWarden", new Vector2Int(50, 90) },
                { "Loot_GiantScorpion", new Vector2Int(6, 15) }, { "Loot_BoneGolem", new Vector2Int(8, 18) },
                { "Loot_Chest", new Vector2Int(40, 110) },
            };
            var extra = new Dictionary<string, ItemDefinition>
            {
                { "Loot_Mummy", linen }, { "Loot_CanyonCrawler", chitin }, { "Loot_Vulture", feather }, { "Loot_SandSpirit", dust },
            };
            // the original gold ranges, kept so running the pass again doesn't shrink them twice
            var baseGold = new Dictionary<string, Vector2Int>
            {
                { "Loot_CanyonCrawler", new Vector2Int(4, 12) }, { "Loot_CaveSpider", new Vector2Int(1, 6) }, { "Loot_Cobra", new Vector2Int(4, 12) },
                { "Loot_CursedSkeleton", new Vector2Int(8, 20) }, { "Loot_Ghost", new Vector2Int(4, 10) }, { "Loot_GiantRat", new Vector2Int(0, 2) },
                { "Loot_GoblinScavenger", new Vector2Int(6, 16) }, { "Loot_Jackal", new Vector2Int(2, 8) }, { "Loot_Mummy", new Vector2Int(6, 18) },
                { "Loot_SandSpirit", new Vector2Int(4, 14) }, { "Loot_Scarab", new Vector2Int(0, 3) }, { "Loot_Scorpion", new Vector2Int(4, 12) },
                { "Loot_SkeletonArcher", new Vector2Int(2, 6) }, { "Loot_SkeletonCaptain", new Vector2Int(10, 24) }, { "Loot_SkeletonWarrior", new Vector2Int(2, 6) },
                { "Loot_Spiderling", new Vector2Int(0, 2) }, { "Loot_Vulture", new Vector2Int(2, 6) },
            };
            var baseChance = new Dictionary<string, float>
            {
                { "Loot_CaveSpider/item_spider_silk", 0.6f }, { "Loot_Cobra/item_snake_skin", 0.6f }, { "Loot_Ghost/item_ectoplasm", 0.75f },
                { "Loot_GiantRat/item_raw_meat", 0.7f }, { "Loot_Jackal/item_jackal_pelt", 0.55f }, { "Loot_Scarab/item_scarab_shell", 0.4f },
                { "Loot_Scorpion/item_scorpion_stinger", 0.6f }, { "Loot_SkeletonArcher/item_bones", 0.7f }, { "Loot_SkeletonWarrior/item_bones", 0.8f },
                { "Loot_SkeletonCaptain/item_bones", 0.9f }, { "Loot_Spiderling/item_spider_silk", 0.25f },
            };
            int tables = 0;
            foreach (var guid in AssetDatabase.FindAssets("t:LootTable", new[] { LootDir }))
            {
                var t = AssetDatabase.LoadAssetAtPath<LootTable>(AssetDatabase.GUIDToAssetPath(guid));
                if (t == null) continue;
                Vector2Int g;
                if (bossGold.TryGetValue(t.name, out g)) { t.goldMin = g.x; t.goldMax = g.y; }
                else if (baseGold.TryGetValue(t.name, out g)) { t.goldMin = Mathf.FloorToInt(g.x * 0.25f); t.goldMax = Mathf.Max(1, Mathf.CeilToInt(g.y * 0.25f)); }
                var entries = (t.entries ?? new LootEntry[0]).ToList();
                for (int i = 0; i < entries.Count; i++)
                {
                    var e = entries[i];   // a struct: write it back
                    if (e.item == null) continue;
                    float c;
                    if (baseChance.TryGetValue(t.name + "/" + e.item.id, out c)) { e.chance = Mathf.Min(1f, c * 1.35f); entries[i] = e; }
                }
                ItemDefinition add;
                if (extra.TryGetValue(t.name, out add) && add != null && !entries.Any(e => e.item == add))
                    entries.Insert(0, new LootEntry { item = add, chance = 0.6f, min = 1, max = 2 });
                t.entries = entries.ToArray();
                EditorUtility.SetDirty(t);
                tables++;
            }
            log.Add(tables + " loot tables");

            // ---------------- prices and weights ----------------
            var value = new Dictionary<string, int>
            {
                // spell books: a fortune
                { "item_book_spiritbolt_1", 350 }, { "item_book_frostnova_1", 450 }, { "item_book_holylight_1", 450 }, { "item_book_blink_1", 600 },
                { "item_book_skill_fireball_2", 1400 }, { "item_book_skill_chainlightning_2", 1400 }, { "item_book_skill_glacial_burst", 1500 },
                { "item_book_skill_inferno", 1700 }, { "item_book_skill_storm_chain", 1700 }, { "item_book_skill_radiance", 1700 },
                { "item_book_skill_frost_lance", 1800 }, { "item_book_skill_life_drain", 1800 }, { "item_book_skill_meteor", 2200 },
                // gear you can't do without
                { "item_camp_kit", 1200 }, { "item_sunscar_map", 260 }, { "item_hollow_map", 180 }, { "item_sand_goggles", 420 },
                { "item_wool_wrap", 480 }, { "item_furlined_boots", 260 }, { "item_desert_robe", 240 }, { "item_sun_hat", 150 }, { "item_sand_veil", 120 },
                { "item_small_bag", 220 }, { "item_soldiers_pack", 520 }, { "item_thiefs_satchel", 520 }, { "item_arcane_satchel", 560 },
                { "item_lantern", 180 }, { "item_scroll_teleport", 140 }, { "item_regen_draught", 45 },
                // materials: what a hunter lives on now
                { "item_scorpion_stinger", 12 }, { "item_jackal_pelt", 12 }, { "item_snake_skin", 14 }, { "item_scarab_shell", 7 }, { "item_bones", 4 },
                { "item_spider_silk", 12 }, { "item_ectoplasm", 14 },
            };
            var weight = new Dictionary<ItemCategory, float> { { ItemCategory.Consumable, 1.7f }, { ItemCategory.Material, 1.6f }, { ItemCategory.Armor, 1.4f }, { ItemCategory.Weapon, 1.3f }, { ItemCategory.SkillBook, 2f }, { ItemCategory.Misc, 1.5f } };
            int priced = 0, weighed = 0;
            foreach (var guid in AssetDatabase.FindAssets("t:ItemDefinition", new[] { ItemDir }))
            {
                var path = AssetDatabase.GUIDToAssetPath(guid);
                var d = AssetDatabase.LoadAssetAtPath<ItemDefinition>(path);
                if (d == null) continue;
                int v;
                if (value.TryGetValue(d.id, out v)) { d.value = v; priced++; }
                float k;
                if (weight.TryGetValue(d.category, out k))
                {
                    // the weight before this pass is remembered in the asset's user data so a rerun doesn't stack
                    var imp = AssetImporter.GetAtPath(path);
                    float baseW;
                    if (imp == null || !float.TryParse(imp.userData, System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out baseW))
                    {
                        baseW = d.weight;
                        // only the .meta is written: a reimport would reload the asset from disk and drop the price
                        // set above before it is saved
                        if (imp != null) { imp.userData = baseW.ToString(System.Globalization.CultureInfo.InvariantCulture); AssetDatabase.WriteImportSettingsIfDirty(path); }
                    }
                    d.weight = Mathf.Round(baseW * k * 100f) / 100f;
                    weighed++;
                }
                // maps go in the off hand (a minimap shows while held); they never wear out
                if (d.id == "item_sunscar_map" || d.id == "item_hollow_map") d.slot = EquipSlot.OffHand;
                EditorUtility.SetDirty(d);
            }
            log.Add(priced + " prices, " + weighed + " weights, maps held in the off hand");

            var hero = AssetDatabase.LoadAssetAtPath<Player.HeroConfig>("Assets/_Game/Data/HeroConfig.asset");
            if (hero == null) { var hg = AssetDatabase.FindAssets("t:HeroConfig"); if (hg.Length > 0) hero = AssetDatabase.LoadAssetAtPath<Player.HeroConfig>(AssetDatabase.GUIDToAssetPath(hg[0])); }
            if (hero != null)
            {
                hero.formulas.carryBase = 20f; hero.formulas.carryPerStrength = 2f;
                hero.magicWearManaLife = 12000f;
                hero.clothWearFactor = 0.12f;
                EditorUtility.SetDirty(hero);
                log.Add("carry 20 + 2/Str, magic gear x3, cloth x8 tougher");
            }
            var sg = AssetDatabase.FindAssets("t:SurvivalConfig");
            if (sg.Length > 0)
            {
                var sc = AssetDatabase.LoadAssetAtPath<SurvivalConfig>(AssetDatabase.GUIDToAssetPath(sg[0]));
                sc.secondsRestedToCollapse = 420f;
                EditorUtility.SetDirty(sc);
                log.Add("energy 420 s");
            }

            // ---------------- spells ----------------
            Skill("skill_fireball_1", s => s.radius = 3f);
            Skill("skill_fireball_2", s => { s.radius = 4.3f; s.style = SpellStyle.Twin; s.color = new Color(1f, 0.6f, 0.15f); });
            Skill("skill_inferno", s => { s.radius = 4.8f; s.style = SpellStyle.Lob; s.color = new Color(0.55f, 0.8f, 1f); });
            Skill("skill_frostnova_1", s => s.radius = 6f);
            Skill("skill_glacial_burst", s => { s.radius = 9f; s.style = SpellStyle.ShardRing; s.color = new Color(0.45f, 0.75f, 1f); });
            Skill("skill_meteor", s => s.radius = 5.7f);
            Skill("skill_holylight_1", s => { s.radius = 6.75f; s.healAmount = 18f; s.cooldown = 16f; });
            Skill("skill_radiance", s => { s.radius = 9.5f; s.healAmount = 33f; s.cooldown = 16f; s.style = SpellStyle.SunPillar; });
            Skill("skill_life_drain", s => { s.drainShare = 0.3f; s.cooldown = 5f; s.style = SpellStyle.Shadow; s.color = new Color(0.45f, 0.05f, 0.16f); });
            Skill("skill_chainlightning_2", s => { s.style = SpellStyle.WhiteArc; s.color = new Color(0.86f, 0.9f, 1f); });
            Skill("skill_storm_chain", s => { s.style = SpellStyle.SkyStrike; s.color = new Color(1f, 0.82f, 0.45f); });
            log.Add("spells");
            AssetDatabase.SaveAssets();

            // ---------------- the Sunscar: oasis pool, coast-road sign ----------------
            string before = EditorSceneManager.GetActiveScene().path;
            var scene = BuilderUtil.OpenScene(DesertScene);
            log.Add(OasisPool());
            log.Add(CoastSign());
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            if (!string.IsNullOrEmpty(before) && before != DesertScene) BuilderUtil.OpenScene(before);
            Debug.Log("[Batch19] " + string.Join(", ", log.ToArray()));
        }

        static void Skill(string id, System.Action<SkillDefinition> edit)
        {
            foreach (var guid in AssetDatabase.FindAssets("t:SkillDefinition"))
            {
                var s = AssetDatabase.LoadAssetAtPath<SkillDefinition>(AssetDatabase.GUIDToAssetPath(guid));
                if (s == null || s.id != id) continue;
                edit(s);
                EditorUtility.SetDirty(s);
                return;
            }
            Debug.LogWarning("[Batch19] missing skill " + id);
        }

        static void ImportIcons()
        {
            foreach (var n in new[] { "item_worm_tooth", "item_mummy_linen", "item_crawler_chitin", "item_vulture_feather", "item_spirit_dust" })
            {
                var ti = AssetImporter.GetAtPath(IconDir + "/" + n + ".png") as TextureImporter;
                if (ti == null || ti.textureType == TextureImporterType.Sprite) continue;
                ti.textureType = TextureImporterType.Sprite; ti.alphaIsTransparency = true; ti.mipmapEnabled = false;
                ti.SaveAndReimport();
            }
        }

        static ItemDefinition Material(GameDatabase db, string id, string name, string desc, int value, float weight, Color color, string label)
        {
            string path = ItemDir + "/" + id + ".asset";
            var d = AssetDatabase.LoadAssetAtPath<ItemDefinition>(path);
            if (d == null) { d = ScriptableObject.CreateInstance<ItemDefinition>(); AssetDatabase.CreateAsset(d, path); }
            d.id = id; d.displayName = name; d.description = desc; d.category = ItemCategory.Material; d.slot = EquipSlot.None;
            d.value = value; d.weight = weight; d.maxStack = 20; d.iconColor = color; d.shortLabel = label;
            d.icon = AssetDatabase.LoadAssetAtPath<Sprite>(IconDir + "/" + id + ".png");
            EditorUtility.SetDirty(d);
            var so = new SerializedObject(db);
            var items = so.FindProperty("items");
            bool have = false;
            for (int i = 0; i < items.arraySize; i++) if (items.GetArrayElementAtIndex(i).objectReferenceValue == d) have = true;
            if (!have) { items.arraySize++; items.GetArrayElementAtIndex(items.arraySize - 1).objectReferenceValue = d; so.ApplyModifiedPropertiesWithoutUndo(); }
            return d;
        }

        static GameObject Prim(PrimitiveType t, string name, Transform parent, Vector3 pos, Vector3 scale, Material m, float yaw = 0f)
        {
            var g = GameObject.CreatePrimitive(t);
            Object.DestroyImmediate(g.GetComponent<Collider>());
            g.name = name; g.transform.SetParent(parent, false);
            g.transform.position = pos; g.transform.localScale = scale; g.transform.rotation = Quaternion.Euler(0f, yaw, 0f);
            g.GetComponent<Renderer>().sharedMaterial = m;
            GameObjectUtility.SetStaticEditorFlags(g, StaticEditorFlags.BatchingStatic);
            return g;
        }

        static float H(Vector3 p)
        {
            var t = Terrain.activeTerrain;
            return t != null ? t.SampleHeight(p) + t.transform.position.y : 0f;
        }

        static Material Mat(string objectName, Material fallback)
        {
            var go = GameObject.Find(objectName);
            var r = go != null ? go.GetComponent<Renderer>() : null;
            return r != null ? r.sharedMaterial : fallback;
        }

        /// <summary>The Far Oasis: a stone-ringed pool of clear water with reeds (like Sunwell's, wild).</summary>
        static string OasisPool()
        {
            var fo = GameObject.Find("Far Oasis");
            if (fo == null) return "no Far Oasis";
            var old = fo.transform.Find("Oasis Water"); if (old != null) Object.DestroyImmediate(old.gameObject);
            var oldPool = fo.transform.Find("Oasis Pool"); if (oldPool != null) Object.DestroyImmediate(oldPool.gameObject);
            Vector2 c2 = DesertBuilder.FarOasis;
            Vector3 c = new Vector3(c2.x, 0f, c2.y); c.y = H(c);
            var lit = Shader.Find("Universal Render Pipeline/Lit");
            var fallback = new Material(lit);
            var mWater = Mat("Pool Water", fallback);
            var mStone = Mat("Pool Rim N", fallback);
            var mBottom = Mat("Pool Bottom", fallback);
            var mReed = AssetDatabase.LoadAssetAtPath<Material>("Assets/_Game/Art/Materials/Reed.mat");
            if (mReed == null)
            {
                mReed = new Material(lit); mReed.SetColor("_BaseColor", new Color(0.38f, 0.52f, 0.22f)); mReed.SetFloat("_Smoothness", 0.15f);
                EnsureFolder();
                AssetDatabase.CreateAsset(mReed, "Assets/_Game/Art/Materials/Reed.mat");
            }
            var pool = new GameObject("Oasis Pool").transform; pool.SetParent(fo.transform, false); pool.position = c;
            const float rx = 7.6f, rz = 5.4f;
            Prim(PrimitiveType.Cylinder, "Pool Bed", pool, c + Vector3.up * 0.1f, new Vector3(rx * 2f, 0.08f, rz * 2f), mBottom);
            Prim(PrimitiveType.Cylinder, "Pool Water", pool, c + Vector3.up * 0.26f, new Vector3(rx * 2f - 0.4f, 0.02f, rz * 2f - 0.4f), mWater);
            var rng = new System.Random(19);
            const int Stones = 26;
            for (int i = 0; i < Stones; i++)
            {
                float a = i / (float)Stones * Mathf.PI * 2f;
                Vector3 p = c + new Vector3(Mathf.Sin(a) * rx, 0f, Mathf.Cos(a) * rz);
                p.y = H(p) + 0.18f;
                float s = 0.8f + (float)rng.NextDouble() * 0.6f;
                var st = Prim(PrimitiveType.Sphere, "Rim Stone", pool, p, new Vector3(1.5f * s, 0.55f * s, 1f * s), mStone, a * Mathf.Rad2Deg + 90f);
                st.transform.rotation *= Quaternion.Euler((float)rng.NextDouble() * 10f, 0f, (float)rng.NextDouble() * 10f);
            }
            for (int k = 0; k < 7; k++)
            {
                float a = (k * 51f + 20f) * Mathf.Deg2Rad;
                Vector3 b = c + new Vector3(Mathf.Sin(a) * (rx - 0.6f), 0f, Mathf.Cos(a) * (rz - 0.6f));
                for (int j = 0; j < 6; j++)
                {
                    Vector3 p = b + new Vector3((float)rng.NextDouble() - 0.5f, 0f, (float)rng.NextDouble() - 0.5f) * 1.4f;
                    float h = 0.9f + (float)rng.NextDouble() * 0.9f;
                    p.y = c.y + 0.2f + h * 0.5f;
                    var reed = Prim(PrimitiveType.Cylinder, "Reed", pool, p, new Vector3(0.06f, h * 0.5f, 0.06f), mReed);
                    reed.transform.rotation = Quaternion.Euler(((float)rng.NextDouble() - 0.5f) * 16f, 0f, ((float)rng.NextDouble() - 0.5f) * 16f);
                }
            }
            // drink / bathe at the south edge (WaterSource: cool by day, ice-cold at night like Sunwell's pool)
            var drink = fo.transform.Find("Drink from the oasis");
            if (drink != null)
            {
                drink.position = new Vector3(c.x, c.y, c.z - rz + 0.4f);
                var bc = drink.GetComponent<BoxCollider>();
                if (bc != null) { bc.center = new Vector3(0f, 0.6f, 0f); bc.size = new Vector3(rx * 1.6f, 1.2f, 1.6f); }
            }
            return "oasis pool";
        }

        /// <summary>The coast-road signpost: moved to the north gate (the road home runs north), big, lit at night.</summary>
        static string CoastSign()
        {
            var road = GameObject.Find("Coast Road Sign");
            if (road == null) return "no coast sign";
            Vector3 at = new Vector3(6.5f, 0f, 51f); at.y = H(at);
            road.transform.position = at;
            road.transform.rotation = Quaternion.identity;
            var col = road.GetComponent<BoxCollider>();
            if (col != null) { col.center = new Vector3(0f, 2f, 0f); col.size = new Vector3(3.2f, 4f, 3.2f); }
            var sign = road.transform.Find("sign");
            if (sign != null) { sign.position = at; sign.localScale = Vector3.one * 4.6f; sign.rotation = Quaternion.Euler(0f, 200f, 0f); }
            var extras = road.transform.Find("Coast Road Extras"); if (extras != null) Object.DestroyImmediate(extras.gameObject);
            var ex = new GameObject("Coast Road Extras").transform; ex.SetParent(road.transform, false);
            var lit = Shader.Find("Universal Render Pipeline/Lit");
            var wood = new Material(lit); wood.SetColor("_BaseColor", new Color(0.42f, 0.28f, 0.16f));
            var cloth = new Material(lit); cloth.SetColor("_BaseColor", new Color(0.78f, 0.25f, 0.12f));
            var glow = new Material(lit); glow.SetColor("_BaseColor", new Color(1f, 0.8f, 0.45f)); glow.EnableKeyword("_EMISSION"); glow.SetColor("_EmissionColor", new Color(1f, 0.7f, 0.3f) * 2.5f);
            SaveMat(ref wood, "CoastSignWood"); SaveMat(ref cloth, "CoastSignBanner"); SaveMat(ref glow, "CoastSignLamp");
            // two tall banner poles either side and a lamp on top: seen from across the village
            foreach (float side in new[] { -2.2f, 2.2f })
            {
                Vector3 p = at + new Vector3(side, 0f, 0f);
                Prim(PrimitiveType.Cylinder, "Banner Pole", ex, p + Vector3.up * 2.6f, new Vector3(0.16f, 2.6f, 0.16f), wood);
                Prim(PrimitiveType.Cube, "Banner", ex, p + new Vector3(side > 0 ? -0.45f : 0.45f, 4.1f, 0f), new Vector3(0.8f, 1.6f, 0.05f), cloth);
                Prim(PrimitiveType.Sphere, "Lamp", ex, p + Vector3.up * 5.35f, Vector3.one * 0.35f, glow);
            }
            var lg = new GameObject("Sign Light"); lg.transform.SetParent(ex, false); lg.transform.position = at + Vector3.up * 4.5f;
            var l = lg.AddComponent<Light>(); l.type = LightType.Point; l.color = new Color(1f, 0.75f, 0.45f); l.intensity = 3f; l.range = 12f; l.shadows = LightShadows.None;
            return "coast sign at the north gate";
        }

        static void SaveMat(ref Material m, string name)
        {
            string path = "Assets/_Game/Art/Materials/" + name + ".mat";
            var have = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (have != null) { have.CopyPropertiesFromMaterial(m); EditorUtility.SetDirty(have); m = have; return; }
            EnsureFolder();
            AssetDatabase.CreateAsset(m, path);
        }

        static void EnsureFolder()
        {
            if (!AssetDatabase.IsValidFolder("Assets/_Game/Art/Materials")) AssetDatabase.CreateFolder("Assets/_Game/Art", "Materials");
        }
    }
}
