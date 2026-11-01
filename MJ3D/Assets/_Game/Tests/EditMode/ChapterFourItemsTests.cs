using Ashvale.AI;
using Ashvale.Items;
using Ashvale.World;
using NUnit.Framework;
using UnityEditor;

namespace Ashvale.Tests
{
    /// <summary>The sanity tea, the holy bombs, the pitch and the planks belong to Chapter IV only (the user, 2026-11-01):
    /// no later enemy drops them, and they leave the pack once Chapter V starts.</summary>
    public class ChapterFourItemsTests
    {
        static readonly string[] GalleonOnly = { "item_salt_tea", "item_holy_bomb", "item_ship_pitch", "item_ship_plank" };

        [Test]
        public void NoChapterFiveEnemy_DropsTheGalleonsThings()
        {
            foreach (var g in AssetDatabase.FindAssets("t:EnemyDefinition"))
            {
                var d = AssetDatabase.LoadAssetAtPath<EnemyDefinition>(AssetDatabase.GUIDToAssetPath(g));
                if (d == null || d.id == null || !d.id.Contains("c5_") || d.lootTable == null || d.lootTable.entries == null) continue;
                foreach (var e in d.lootTable.entries)
                    if (e.item != null) Assert.IsFalse(System.Array.IndexOf(GalleonOnly, e.item.id) >= 0, d.id + " drops " + e.item.id);
            }
        }

        [Test]
        public void TheGalleonsThings_AreStaleFromChapterFive()
        {
            foreach (var id in GalleonOnly)
            {
                var item = AssetDatabase.LoadAssetAtPath<ItemDefinition>("Assets/_Game/Data/Items/" + id + ".asset");
                Assert.IsNotNull(item, id);
                Assert.IsFalse(ChapterItems.Stale(item, 4), id + " in Chapter IV");
                Assert.IsTrue(ChapterItems.Stale(item, 5), id + " in Chapter V");
            }
        }
    }
}
