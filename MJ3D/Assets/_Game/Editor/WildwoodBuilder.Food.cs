using System.Collections.Generic;
using Ashvale.Items;
using Ashvale.Wildwood;
using UnityEditor;
using UnityEngine;

namespace Ashvale.EditorTools
{
    /// <summary>
    /// Food and water in Chapter VII's forest (backlog 68, 2026-11-10): berries and mushrooms to pick
    /// (<see cref="ForageSpot"/>), meat on the animals he hunts, supply chests at the camps and posts. Drinking is
    /// <see cref="WaterEdge"/> (the waters' labels are set in WildwoodBuilder.Hills.cs).
    /// </summary>
    public static partial class WildwoodBuilder
    {
        const string ForageItemDir = "Assets/_Game/Data/Items/Wildwood", WildLootDir = "Assets/_Game/Data/Loot/Wildwood";

        /// <summary>The forest's two mushrooms (ids permanent): made from the wild berries' asset, so they're food the same way.</summary>
        static void MakeForageItems()
        {
            var berries = AssetDatabase.LoadAssetAtPath<ItemDefinition>("Assets/_Game/Data/Items/" + ForageSpot.BerriesId + ".asset");
            if (berries == null) { Debug.LogWarning("[Wildwood] the wild berries item is missing"); return; }
            ItemDefinition Make(string id, string name, string desc, float hunger, Color c)
            {
                string path = ForageItemDir + "/" + id + ".asset";
                var d = AssetDatabase.LoadAssetAtPath<ItemDefinition>(path);
                if (d == null) { d = ScriptableObject.CreateInstance<ItemDefinition>(); AssetDatabase.CreateAsset(d, path); }
                EditorUtility.CopySerialized(berries, d);
                d.name = id;
                d.id = id; d.displayName = name; d.description = desc; d.restoreHunger = hunger; d.restoreStamina = 6f; d.iconColor = c; d.shortLabel = "MU";
                var icon = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/_Game/Art/Resources/Icons/" + id + ".png");
                if (icon != null) d.icon = icon;
                EditorUtility.SetDirty(d);
                return d;
            }
            var good = Make(ForageSpot.MushroomsId, "Forest Mushrooms", "Brown caps from under the trees. Eaten raw they're chewy and taste of earth, but they fill a stomach.", 0.09f, new Color(0.62f, 0.45f, 0.3f));
            var pale = Make(ForageSpot.PaleCapsId, "Pale Caps", "Pale mushrooms from the wet ground. They look like the good ones. Mostly. Nyx would know; you don't.", 0.05f, new Color(0.8f, 0.78f, 0.66f));
            var db = AssetDatabase.LoadAssetAtPath<GameDatabase>("Assets/_Game/Data/GameDatabase.asset");
            if (db == null) return;
            var so = new SerializedObject(db);
            var list = so.FindProperty("items");
            foreach (var it in new[] { good, pale })
            {
                bool have = false;
                for (int i = 0; i < list.arraySize; i++) if (list.GetArrayElementAtIndex(i).objectReferenceValue == it) have = true;
                if (have) continue;
                list.arraySize++;
                list.GetArrayElementAtIndex(list.arraySize - 1).objectReferenceValue = it;
            }
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        /// <summary>The animals carry meat: a boar and a deer a good deal, a bear more, a wolf sometimes a little.</summary>
        static void AnimalLoot(List<HunterSpec> specs)
        {
            if (!AssetDatabase.IsValidFolder(WildLootDir)) AssetDatabase.CreateFolder("Assets/_Game/Data/Loot", "Wildwood");
            var raw = AssetDatabase.LoadAssetAtPath<ItemDefinition>("Assets/_Game/Data/Items/item_raw_meat.asset");
            if (raw == null) { Debug.LogWarning("[Wildwood] the raw meat item is missing"); return; }
            LootTable Table(string id, float chance, int min, int max)
            {
                string path = WildLootDir + "/Loot_" + id + ".asset";
                var t = AssetDatabase.LoadAssetAtPath<LootTable>(path);
                if (t == null) { t = ScriptableObject.CreateInstance<LootTable>(); AssetDatabase.CreateAsset(t, path); }
                t.goldMin = 0; t.goldMax = 0; t.gearChance = 0f; t.gearPool = new ItemDefinition[0];
                t.entries = new[] { new LootEntry { item = raw, chance = chance, min = min, max = max } };
                EditorUtility.SetDirty(t);
                return t;
            }
            foreach (var s in specs)
            {
                if (s == null || s.def == null) continue;
                switch (s.kind)
                {
                    case HunterKind.Boar: s.def.lootTable = Table("ww_boar", 1f, 1, 2); break;
                    case HunterKind.Bear: s.def.lootTable = Table("ww_bear", 1f, 3, 4); break;
                    case HunterKind.Wolf: s.def.lootTable = Table("ww_wolf", 0.5f, 1, 1); break;
                    case HunterKind.Deer: s.def.lootTable = Table("ww_deer", 1f, 2, 3); break;
                    default: continue;
                }
                EditorUtility.SetDirty(s.def);
            }
        }

        /// <summary>What the hunters carry (the user, 2026-11-10: "killed, the others can drop things: skill books at a
        /// small chance, but food and other things surely"): each kind his own purse and rations, a potion now and then,
        /// and rarely one of the Wildwood's four skill books. A man only knocked out keeps it all; the dead give it up.
        /// The hounds carry nothing.</summary>
        static void HunterLoot(List<HunterSpec> specs)
        {
            if (!AssetDatabase.IsValidFolder(WildLootDir)) AssetDatabase.CreateFolder("Assets/_Game/Data/Loot", "Wildwood");
            ItemDefinition It(string id)
            {
                var d = AssetDatabase.LoadAssetAtPath<ItemDefinition>("Assets/_Game/Data/Items/" + id + ".asset");
                if (d == null) d = AssetDatabase.LoadAssetAtPath<ItemDefinition>(ForageItemDir + "/" + id + ".asset");
                if (d == null) Debug.LogWarning("[Wildwood] loot item missing: " + id);
                return d;
            }
            string[] books = { "item_book_skill_ww_hailstorm", "item_book_skill_ww_mending_rain", "item_book_skill_ww_shadow_lance", "item_book_skill_ww_ward_thorns" };
            LootTable Table(string id, int goldMin, int goldMax, float bookChance, params (string item, float chance, int min, int max)[] rows)
            {
                string path = WildLootDir + "/Loot_" + id + ".asset";
                var t = AssetDatabase.LoadAssetAtPath<LootTable>(path);
                if (t == null) { t = ScriptableObject.CreateInstance<LootTable>(); AssetDatabase.CreateAsset(t, path); }
                t.goldMin = goldMin; t.goldMax = goldMax; t.gearChance = 0f; t.gearPool = new ItemDefinition[0];
                var list = new List<LootEntry>();
                foreach (var r in rows) { var d = It(r.item); if (d != null) list.Add(new LootEntry { item = d, chance = r.chance, min = r.min, max = r.max }); }
                // one of the four books, each at a quarter of the kind's chance
                foreach (string bk in books) { var d = It(bk); if (d != null && bookChance > 0f) list.Add(new LootEntry { item = d, chance = bookChance / books.Length, min = 1, max = 1 }); }
                t.entries = list.ToArray();
                EditorUtility.SetDirty(t);
                return t;
            }
            foreach (var s in specs)
            {
                if (s == null || s.def == null) continue;
                switch (s.kind)
                {
                    case HunterKind.Volunteer: s.def.lootTable = Table("ww_volunteer", 0, 4, 0f, ("item_bread", 0.5f, 1, 1), ("item_red_apple", 0.4f, 1, 2), ("item_refill_waterskin", 0.45f, 1, 1), ("item_torch", 0.4f, 1, 1)); break;
                    case HunterKind.Guard: s.def.lootTable = Table("ww_guard", 4, 14, 0.03f, ("item_bread", 0.5f, 1, 2), ("item_salted_fish", 0.4f, 1, 2), ("item_cooked_meat", 0.3f, 1, 1), ("item_refill_waterskin", 0.6f, 1, 1), ("item_torch", 0.6f, 1, 1), ("item_lantern", 0.1f, 1, 1), ("item_minor_health_potion", 0.2f, 1, 1)); break;
                    case HunterKind.Adventurer: s.def.lootTable = Table("ww_adventurer", 6, 18, 0.05f, ("item_cooked_meat", 0.45f, 1, 2), ("item_bread", 0.4f, 1, 1), ("item_minor_health_potion", 0.3f, 1, 1), ("item_minor_mana_potion", 0.2f, 1, 1), ("item_refill_waterskin", 0.5f, 1, 1), ("item_torch", 0.6f, 1, 1)); break;
                    case HunterKind.Archer: s.def.lootTable = Table("ww_archer", 4, 14, 0.05f, ("item_salted_fish", 0.45f, 1, 2), ("item_red_apple", 0.4f, 1, 2), ("item_minor_health_potion", 0.2f, 1, 1), ("item_refill_waterskin", 0.45f, 1, 1), ("item_torch", 0.5f, 1, 1)); break;
                    case HunterKind.Tracker: s.def.lootTable = Table("ww_tracker", 3, 10, 0.04f, ("item_cooked_meat", 0.55f, 1, 2), ("item_salted_fish", 0.3f, 1, 1), ("item_refill_waterskin", 0.6f, 1, 1), ("item_torch", 0.6f, 1, 1), ("item_lantern", 0.1f, 1, 1)); break;
                    case HunterKind.Runner: s.def.lootTable = Table("ww_runner", 2, 8, 0.03f, ("item_bread", 0.4f, 1, 1), ("item_red_apple", 0.4f, 1, 2), ("item_refill_waterskin", 0.5f, 1, 1)); break;
                    case HunterKind.Traveller: s.def.lootTable = Table("ww_traveller", 2, 10, 0f, ("item_bread", 0.5f, 1, 2), ("item_red_apple", 0.5f, 1, 2), ("item_refill_waterskin", 0.5f, 1, 1), ("item_lantern", 0.15f, 1, 1)); break;
                    default: continue;
                }
                EditorUtility.SetDirty(s.def);
            }
        }

        /// <summary>What grows to eat in a region: berry bushes, blueberries, mushrooms, and the pale caps that look like them.</summary>
        static void Forage(int index, Transform t, WildwoodMap.Shape s, List<Vector4> clear)
        {
            var root = new GameObject("Forage").transform; root.SetParent(t, false);
            var rng = new System.Random(8800 + index);
            // (model, item, what he's told, how many, min, max)
            (string model, string item, string what, int count, int min, int max)[] kinds =
                index == WildwoodStory.Road ? new[] { ("FK_BerryBush", ForageSpot.BerriesId, "handfuls of berries", 34, 2, 4), ("FK_Mushrooms", ForageSpot.MushroomsId, "mushrooms", 14, 2, 3) }
              : index == WildwoodStory.Pines ? new[] { ("FK_Blueberry", ForageSpot.BerriesId, "handfuls of blueberries", 30, 2, 4), ("FK_Mushrooms", ForageSpot.MushroomsId, "mushrooms", 18, 2, 4), ("FK_Mushrooms", ForageSpot.PaleCapsId, "pale caps", 2, 2, 3) }
              : index == WildwoodStory.Marsh ? new[] { ("FK_BerryBush", ForageSpot.BerriesId, "handfuls of berries", 12, 2, 3), ("FK_Mushrooms", ForageSpot.MushroomsId, "mushrooms", 14, 2, 3), ("FK_Mushrooms", ForageSpot.PaleCapsId, "pale caps", 7, 2, 4) }
              : new[] { ("FK_BerryBush", ForageSpot.BerriesId, "handfuls of berries", 18, 2, 4), ("FK_Mushrooms", ForageSpot.MushroomsId, "mushrooms", 20, 2, 4), ("FK_Mushrooms", ForageSpot.PaleCapsId, "pale caps", 4, 2, 3) };
            int n = 0;
            // the dell at the old wood's end is his refuge (DellRefuge): food grows in its mouth, by the spring
            if (index == WildwoodStory.OldForest)
            {
                var good = AssetDatabase.LoadAssetAtPath<ItemDefinition>(ForageItemDir + "/" + ForageSpot.MushroomsId + ".asset");
                var berry = AssetDatabase.LoadAssetAtPath<ItemDefinition>("Assets/_Game/Data/Items/" + ForageSpot.BerriesId + ".asset");
                void Grow(Vector2 at, string model, ItemDefinition item, string what, string id)
                {
                    if (item == null) { Debug.LogWarning("[Wildwood] forage item missing in the dell"); return; }
                    var g = Kit(model, root, G(s, at.x, at.y), (float)rng.NextDouble() * 360f, model == "FK_Mushrooms" ? 1.5f : 1.15f, false);
                    if (g == null) return;
                    g.name = "Forage " + what;
                    var spot = new GameObject("Forage Spot " + id).AddComponent<ForageSpot>();
                    spot.transform.SetParent(root, false); spot.transform.localPosition = G(s, at.x, at.y);
                    spot.gameObject.layer = interactLayer;
                    spot.gameObject.AddComponent<SphereCollider>().radius = 0.9f;
                    spot.id = id; spot.item = item; spot.what = what; spot.min = 2; spot.max = 4; spot.visual = g.transform;
                    clear.Add(new Vector4(at.x, at.y, 2f, 0f));
                }
                for (int i = 0; i < WildwoodMap.DellMushrooms.Length; i++) Grow(WildwoodMap.DellMushrooms[i], "FK_Mushrooms", good, "mushrooms", "r4_dell_m" + i);
                for (int i = 0; i < WildwoodMap.DellBerries.Length; i++) Grow(WildwoodMap.DellBerries[i], "FK_BerryBush", berry, "handfuls of berries", "r4_dell_b" + i);
            }
            foreach (var k in kinds)
            {
                string dir = k.item == ForageSpot.BerriesId ? "Assets/_Game/Data/Items/" : ForageItemDir + "/";
                var item = AssetDatabase.LoadAssetAtPath<ItemDefinition>(dir + k.item + ".asset");
                if (item == null) { Debug.LogWarning("[Wildwood] forage item missing: " + k.item); continue; }
                for (int i = 0, placed = 0; i < 400 && placed < k.count; i++)
                {
                    float x = (float)(rng.NextDouble() * 2 - 1) * (HH - 20f), z = (float)(rng.NextDouble() * 2 - 1) * (HH - 20f);
                    if (StandBlocked(s, clear, x, z, 2f)) continue;
                    if (index == WildwoodStory.Marsh && WildwoodMap.InBog(x, z)) continue;   // nobody forages in the bog
                    var g = Kit(k.model, root, G(s, x, z), (float)rng.NextDouble() * 360f, k.model == "FK_Mushrooms" ? 1.5f : 1.15f, false);
                    if (g == null) break;
                    g.name = "Forage " + k.what;
                    var spot = new GameObject("Forage Spot r" + index + "_" + n).AddComponent<ForageSpot>();
                    spot.transform.SetParent(root, false); spot.transform.localPosition = G(s, x, z);
                    spot.gameObject.layer = interactLayer;
                    spot.gameObject.AddComponent<SphereCollider>().radius = 0.9f;
                    spot.id = "r" + index + "_" + n; spot.item = item; spot.what = k.what; spot.min = k.min; spot.max = k.max; spot.visual = g.transform;
                    clear.Add(new Vector4(x, z, 2f, 0f));
                    n++; placed++;
                }
            }
        }

        /// <summary>A supply chest at a camp or a post (the hunt's own stores: his for the taking, if nobody's looking).</summary>
        static void SupplyChest(Transform t, Vector3 at, float yaw, string id, string[] items, int[] counts, int gold)
        {
            var chest = Kit("FK_HutChest", t, at, yaw, 1f, false);
            if (chest == null) return;
            chest.name = "Supply Chest " + id;
            chest.layer = interactLayer;
            var bc = chest.AddComponent<BoxCollider>(); bc.size = new Vector3(1.0f, 0.7f, 0.65f); bc.center = new Vector3(0f, 0.35f, 0f);
            chest.AddComponent<Ashvale.Interaction.Corpse>();
            var stash = chest.AddComponent<HutStash>();
            stash.id = id;
            stash.items = System.Array.ConvertAll(items, n => AssetDatabase.LoadAssetAtPath<ItemDefinition>("Assets/_Game/Data/Items/" + n + ".asset"));
            stash.counts = counts; stash.gold = gold;
            foreach (var it in stash.items) if (it == null) Debug.LogWarning("[Wildwood] a supply chest item is missing in " + id);
        }

        static void Supplies(int index, Transform t, WildwoodMap.Shape s)
        {
            switch (index)
            {
                case WildwoodStory.Road:
                    SupplyChest(t, G(s, WildwoodMap.BridgePost.x + 9.5f, WildwoodMap.BridgePost.y - 5.5f), 270f, "sup_r1_post", new[] { "item_bread", "item_cooked_meat", "item_refill_waterskin" }, new[] { 3, 2, 1 }, 18);
                    SupplyChest(t, G(s, WildwoodMap.Crossroads.x + 28f, WildwoodMap.Crossroads.y + 11f), 200f, "sup_r1_cross", new[] { "item_bread", "item_red_apple", "item_minor_health_potion" }, new[] { 2, 3, 1 }, 10);
                    break;
                case WildwoodStory.Pines:
                    SupplyChest(t, G(s, WildwoodMap.PlankCamp.x - 4f, WildwoodMap.PlankCamp.y + 4f), 160f, "sup_r2_plank", new[] { "item_cooked_meat", "item_bread", "item_waterskin" }, new[] { 2, 2, 1 }, 6);
                    SupplyChest(t, G(s, WildwoodMap.BigCamp.x + 9f, WildwoodMap.BigCamp.y - 3f), 40f, "sup_r2_big", new[] { "item_cooked_meat", "item_salted_fish", "item_waterskin", "item_minor_health_potion" }, new[] { 3, 2, 2, 1 }, 15);
                    break;
                case WildwoodStory.Marsh:
                    SupplyChest(t, G(s, WildwoodMap.FireCamp.x - 4.2f, WildwoodMap.FireCamp.y + 3.4f), 150f, "sup_r3_camp", new[] { "item_salted_fish", "item_bread", "item_waterskin" }, new[] { 3, 2, 2 }, 8);
                    break;
                case WildwoodStory.OldForest:
                    SupplyChest(t, G(s, 62f, 57f), 20f, "sup_r4_cache", new[] { "item_cooked_meat", "item_red_apple", "item_waterskin", "item_minor_health_potion" }, new[] { 2, 3, 1, 1 }, 12);
                    // Nyx's people's cache in the dell's mouth, by the spring: apples and bread for whoever she sends
                    SupplyChest(t, G(s, WildwoodMap.DellCache.x, WildwoodMap.DellCache.y), 200f, "sup_r4_dell", new[] { "item_red_apple", "item_bread", "item_refill_waterskin" }, new[] { 5, 2, 1 }, 0);
                    break;
            }
        }
    }
}
