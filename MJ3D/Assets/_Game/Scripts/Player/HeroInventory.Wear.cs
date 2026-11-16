using System.Collections.Generic;
using Ashvale.Combat;
using Ashvale.Core;
using Ashvale.Items;
using Ashvale.Stats;
using UnityEngine;

namespace Ashvale.Player
{
    /// <summary>Gear wearing out: weapons on hits, magic gear on spells, clothes and jewellery over time, armour on blows.</summary>
    public partial class HeroInventory
    {
        // ---------- wear ----------

        /// <summary>Called by the basic attack when it lands.</summary>
        public void OnWeaponHit() { if (Gear.Weapon != null) Wear(Gear.Weapon, cfg.weaponWearPerHit); }

        /// <summary>
        /// Magic gear (anything made for mages or giving spell power, mana, mana regen or Intelligence — robes, hats,
        /// staffs, amulets, rings) wears from the magic run through it: every spell costs each worn magic piece
        /// MaxDurability × power / <see cref="HeroConfig.magicWearCasts"/>, more for a dear spell, and the stronger the
        /// piece's magic the faster it burns out.
        /// </summary>
        public void OnManaSpent(float mana)
        {
            if (mana <= 0f || cfg.magicWearCasts <= 0f) return;
            float cost = Mathf.Clamp(mana / 40f, 0.5f, 2f);
            for (int i = 0; i < Equipment.SlotCount; i++)
            {
                var it = Gear[(WornSlot)i];
                if (it != null && IsMagicGear(it.Definition) && it.Definition.Breakable && !it.Definition.IsLight)
                    Wear(it, it.MaxDurability * MagicPower(it) * cost / cfg.magicWearCasts);
            }
        }

        static bool MagicStat(Stat s) => s == Stat.SpellPower || s == Stat.MaxMana || s == Stat.ManaRegen || s == Stat.Intelligence;

        /// <summary>Gear made for mages, or carrying magic (spell power, mana, mana regen, Intelligence): wears by spells.</summary>
        public static bool IsMagicGear(ItemDefinition d)
        {
            if (d == null || d.slot == EquipSlot.None || d.IsLight) return false;
            if (d.role == GearRole.Mage) return true;
            if (d.bonuses != null) foreach (var b in d.bonuses) if (MagicStat(b.stat) && (b.flat > 0f || b.percent > 0f)) return true;
            return false;
        }

        /// <summary>How hard spells wear this piece: ~1 for a modest mage piece, up to 3 for a strong one.</summary>
        public static float MagicPower(ItemInstance it)
        {
            float p = 0f;
            foreach (var b in it.AllBonuses())
            {
                switch (b.stat)
                {
                    case Stat.SpellPower: p += b.percent * 10f + b.flat * 0.2f; break;
                    case Stat.ManaRegen: p += b.flat * 2f + b.percent * 5f; break;
                    case Stat.MaxMana: p += b.flat * 0.1f + b.percent * 5f; break;
                    case Stat.Intelligence: p += b.flat * 0.5f; break;
                }
            }
            p += it.Upgrade * 0.3f + ((int)it.Rarity) * 0.2f;
            return Mathf.Clamp(0.5f + 0.35f * p, 0.5f, 3f);
        }

        /// <summary>Soft clothing: hats, coats, wraps, soft boots — no real armour, or made against sun / cold / rain.</summary>
        public static bool IsCloth(ItemInstance it)
        {
            var d = it.Definition;
            if (IsMagicGear(d) || d.slot == EquipSlot.Weapon || d.slot == EquipSlot.OffHand || d.slot == EquipSlot.Ring) return false;
            if (d.heatProtection > 0f || d.coldProtection > 0f || d.stormProtection || d.rainHat || d.rainCoat) return true;
            if (d.slot == EquipSlot.Amulet) return false;
            return it.Armor <= 1.5f;
        }

        static bool IsJewel(ItemDefinition d) => d.slot == EquipSlot.Ring || d.slot == EquipSlot.Amulet;

        // ---- wear over time: clothes most, then jewellery, armour and magic gear ----
        double lastWearMinutes = -1;

        void LateUpdate()
        {
            var s = World.GameSession.Current;
            if (s == null || s.Clock == null || World.TitleScene.Active || Gear == null) return;
            // a save from when a light could be held beside a two-handed weapon: the light goes back into the pack
            if (Gear.TwoHandsFull && Gear[WornSlot.OffHand] != null && UI.HandsOverride.Current == null)
            {
                var off = Gear.Unequip(WornSlot.OffHand);
                if (off != null)
                {
                    hero.Stats.RemoveModifiersFrom(off);
                    if (Add(off) <= 0) Interaction.DroppedPile.Drop(transform.position, transform.forward, off);
                    Core.UIMessageEvent.Show("Both hands are on your weapon: you put away " + off.Name + ".", new Color(0.85f, 0.8f, 0.7f));
                    OnContentsChanged();
                }
            }
            double now = s.Clock.TotalMinutes;
            if (lastWearMinutes < 0 || now < lastWearMinutes) { lastWearMinutes = now; return; }
            double dm = now - lastWearMinutes;
            if (dm < 6.0) return;   // every few game minutes (and once after a sleep)
            lastWearMinutes = now;
            float hours = (float)System.Math.Min(dm / 60.0, 24.0);
            for (int i = 0; i < Equipment.SlotCount; i++)
            {
                var it = Gear[(WornSlot)i];
                if (it == null || !it.Definition.Breakable || it.Definition.IsLight || it.Definition.refillable || i == (int)WornSlot.Weapon && !IsMagicGear(it.Definition)) continue;
                float life = IsCloth(it) ? cfg.clothLifeHours : IsMagicGear(it.Definition) ? cfg.magicLifeHours : IsJewel(it.Definition) ? cfg.jewelLifeHours : cfg.armorLifeHours;
                if (life > 0f) Wear(it, it.MaxDurability * hours / life);
                if (Gear == null) return;
            }
        }

        void OnHeroDamaged(DamageResult r, DamageInfo info)
        {
            if (r.immune || r.final <= 0f) return;
            bool physical = info.type == DamageType.Physical;
            // Every piece of clothing takes a physical blow hard: it tears.
            if (physical && cfg.clothHitWear > 0f)
                for (int i = 0; i < Equipment.SlotCount; i++)
                {
                    var it = Gear[(WornSlot)i];
                    if (it == null || !it.Definition.Breakable || it.Definition.IsLight || !IsCloth(it)) continue;
                    Wear(it, cfg.clothHitWear * (1f + r.final / 40f));
                }
            if (cfg.armorWearPerHit <= 0f) return;
            // One random worn piece of armour takes the wear (magic gear wears from spells, clothes above).
            int count = 0;
            ItemInstance pick = null;
            for (int i = 0; i < Equipment.SlotCount; i++)
            {
                var it = Gear[(WornSlot)i];
                if (it == null || i == (int)WornSlot.Weapon) continue;
                var d = it.Definition;
                if (!d.Breakable || d.IsLight || IsMagicGear(d) || IsCloth(it) || IsJewel(d)) continue;
                count++;
                if (Random.Range(0, count) == 0) pick = it;   // reservoir pick, no allocation
            }
            if (pick != null) Wear(pick, cfg.armorWearPerHit);
        }

        void Wear(ItemInstance it, float amount)
        {
            if (!it.Definition.Breakable) return;
            bool broke = it.Wear(amount);
            if (broke)
            {
                Gear.Remove(it);
                hero.Stats.RemoveModifiersFrom(it);
                warnedLow.Remove(it);
                UIMessageEvent.Warn(IsMagicGear(it.Definition) ? $"The magic burns through your {it.Definition.displayName}: it crumbles to nothing!"
                                    : it.Armor <= 0f ? $"Your {it.Definition.displayName} falls apart in shreds!" : $"Your {it.Definition.displayName} broke apart and is gone!");
            }
            else if (it.Durability01 <= 0.2f && warnedLow.Add(it))
                UIMessageEvent.Warn($"{it.Definition.displayName} is almost worn through. It can't be mended.");
            Changed?.Invoke();
        }
    }
}
