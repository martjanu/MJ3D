using System.Collections.Generic;
using System.Linq;
using Ashvale.Items;
using Ashvale.Stats;
using NUnit.Framework;
using UnityEditor;

namespace Ashvale.Tests
{
    /// <summary>
    /// Gear roles over the real item assets: role gear needs its role's attribute, heavy armour protects
    /// more than light, light more than cloth, and each role's gear boosts what that role cares about.
    /// </summary>
    public class GearRoleTests
    {
        static List<ItemDefinition> Gear()
        {
            return AssetDatabase.FindAssets("t:ItemDefinition", new[] { "Assets/_Game/Data/Items" })
                .Select(g => AssetDatabase.LoadAssetAtPath<ItemDefinition>(AssetDatabase.GUIDToAssetPath(g)))
                .Where(d => d != null && d.IsEquippable).ToList();
        }

        static bool Starter(ItemDefinition d) => d.id == "item_worn_shortsword";

        [Test]
        public void RoleGear_RequiresItsRoleAttribute()
        {
            foreach (var d in Gear())
            {
                if (d.role == GearRole.Any || Starter(d)) continue;
                Assert.IsNotNull(d.requirements, d.id);
                Assert.IsTrue(d.requirements.Any(r => r.stat == d.RoleStat && r.minimum > 5), d.id + " should need more than 5 " + d.RoleStat);
                Assert.IsFalse(d.requirements.Any(r => StatInfo.IsAttribute(r.stat) && r.stat != d.RoleStat), d.id + " asks for another role's attribute");
            }
        }

        [Test]
        public void RoleStat_MatchesRole()
        {
            var d = UnityEngine.ScriptableObject.CreateInstance<ItemDefinition>();
            d.role = GearRole.Warrior; Assert.AreEqual(Stat.Strength, d.RoleStat);
            d.role = GearRole.Rogue; Assert.AreEqual(Stat.Dexterity, d.RoleStat);
            d.role = GearRole.Mage; Assert.AreEqual(Stat.Intelligence, d.RoleStat);
            d.role = GearRole.Any; Assert.AreEqual(Stat.Strength, d.RoleStat);
            UnityEngine.Object.DestroyImmediate(d);
        }

        [Test]
        public void ArmourPerSlot_HeavyBeatsLightBeatsCloth()
        {
            var gear = Gear();
            foreach (var slot in new[] { EquipSlot.Helmet, EquipSlot.Chest, EquipSlot.Gloves, EquipSlot.Boots })
            {
                float Best(GearRole r) => gear.Where(d => d.slot == slot && d.role == r).Select(d => d.armor).DefaultIfEmpty(-1f).Max();
                float w = Best(GearRole.Warrior), ro = Best(GearRole.Rogue), m = Best(GearRole.Mage);
                Assert.Greater(w, 0f, "warrior " + slot + " missing");
                Assert.Greater(ro, 0f, "rogue " + slot + " missing");
                Assert.Greater(m, 0f, "mage " + slot + " missing");
                Assert.Greater(w, ro, slot + ": heavy should out-armour light");
                Assert.Greater(ro, m, slot + ": light should out-armour cloth");
            }
        }

        [Test]
        public void EachRole_HasAWeaponAndJewellery()
        {
            var gear = Gear();
            foreach (var r in new[] { GearRole.Warrior, GearRole.Rogue, GearRole.Mage })
            {
                Assert.IsTrue(gear.Any(d => d.role == r && d.category == ItemCategory.Weapon), r + " weapon");
                Assert.IsTrue(gear.Any(d => d.role == r && d.category == ItemCategory.Accessory), r + " ring/amulet");
            }
        }

        [Test]
        public void MageArmour_BoostsMagic_RogueArmour_BoostsSpeedOrCrit()
        {
            foreach (var d in Gear())
            {
                if (d.category != ItemCategory.Armor && d.category != ItemCategory.Accessory) continue;
                var stats = (d.bonuses ?? new StatBonus[0]).Select(b => b.stat).ToList();
                if (d.role == GearRole.Mage)
                    Assert.IsTrue(stats.Any(s => s == Stat.SpellPower || s == Stat.MaxMana || s == Stat.ManaRegen || s == Stat.Intelligence), d.id);
                if (d.role == GearRole.Rogue && d.slot != EquipSlot.OffHand)
                    Assert.IsTrue(stats.Any(s => s == Stat.CritChance || s == Stat.AttackSpeed || s == Stat.MoveSpeed || s == Stat.Dexterity), d.id);
            }
        }
    }
}
