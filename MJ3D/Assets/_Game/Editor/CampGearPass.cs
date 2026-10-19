using Ashvale.Items;
using UnityEditor;
using UnityEngine;

namespace Ashvale.EditorTools
{
    /// <summary>
    /// The wool night wrap is worn round the neck in the amulet slot (much warmer at night, but no real amulet
    /// while it's on), and both it and the camp kit become expensive. Safe to run again.
    /// </summary>
    public static class CampGearPass
    {
        const string ItemDir = "Assets/_Game/Data/Items";

        [MenuItem("Ashvale/Apply Camp Gear (wrap on the neck, camp kit tent)")]
        public static void Run()
        {
            var wrap = AssetDatabase.LoadAssetAtPath<ItemDefinition>(ItemDir + "/item_wool_wrap.asset");
            var kit = AssetDatabase.LoadAssetAtPath<ItemDefinition>(ItemDir + "/item_camp_kit.asset");
            if (wrap != null)
            {
                wrap.category = ItemCategory.Armor;
                wrap.slot = EquipSlot.Amulet;
                wrap.travelGear = false;
                wrap.coldProtection = 0.5f;
                wrap.maxStack = 1;
                wrap.value = 160;
                wrap.description = "A heavy wool blanket-cloak, knotted round the neck like an amulet. Wear it and the desert night can't get through — but no real amulet while you do.";
                EditorUtility.SetDirty(wrap);
            }
            if (kit != null)
            {
                kit.value = 380;
                kit.description = "Tent, flint, pot and a bedroll. Use it in the open desert to pitch camp: sleep safely, save, and wake there if the Sunscar kills you. Needed for the coast road.";
                EditorUtility.SetDirty(kit);
            }
            AssetDatabase.SaveAssets();
            Debug.Log("[CampGear] wrap " + (wrap != null) + ", camp kit " + (kit != null));
        }
    }
}
