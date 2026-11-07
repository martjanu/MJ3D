using System.Collections.Generic;
using Ashvale.Core;
using Ashvale.Items;
using UnityEngine;

namespace Ashvale.Pit
{
    /// <summary>
    /// The Pit's things (dishes, the jug, potions, scrolls, the dead's meat, the blind fish) as items the hands and pockets
    /// can draw (2026-11-06): built at run time, never saved as assets; the icon is Resources/Icons/&lt;id&gt; (Blender/tools/
    /// pit_icons.py). A weapon is the database's own item (it's the hero's weapon too).
    /// </summary>
    public static class PitThings
    {
        static readonly Dictionary<string, ItemDefinition> defs = new Dictionary<string, ItemDefinition>();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => defs.Clear();

        /// <summary>A Pit thing to draw (null when it's empty), its tooltip telling what it does and whether it's gone off
        /// (the user, 2026-11-06: hover shows what it is, how much food, how much poison). The count is the portions or
        /// drinks left.</summary>
        public static ItemInstance Shown(DishData h, bool inLoot = false)
        {
            if (PitItems.IsEmpty(h)) return null;
            int n = Mathf.Max(1, Mathf.CeilToInt(h.portions - 0.001f));
            var d = PitItems.IsWeapon(h.id) ? Def(h.id) : Described(h, n, inLoot);
            return d != null ? new ItemInstance(d, n) : null;
        }

        /// <summary>One definition per thing and state (portions, poison, where it's shown), so two dishes of one kind can
        /// say different things.</summary>
        static ItemDefinition Described(DishData h, int n, bool inLoot)
        {
            string key = h.id + "|" + n + "|" + Mathf.RoundToInt(h.poison * 100f) + (inLoot ? "|loot" : "");
            if (defs.TryGetValue(key, out var d) && d != null) return d;
            var baseDef = Def(h.id);
            if (baseDef == null) return null;
            d = Object.Instantiate(baseDef);
            d.hideFlags = HideFlags.DontSave; d.name = h.id; d.plainTooltip = true;   // (not copied: it isn't serialized)
            d.description = Tell(h, n) + (inLoot ? "\n\nClick to take it." : "\n\nClick to use, right click to put down, drag between your hands and pockets.");
            defs[key] = d;
            return d;
        }

        /// <summary>What it does, in numbers: food and water filled per portion, what the potions do, the spell a scroll
        /// teaches, and its poison (always shown: the user's choice, 2026-11-06).</summary>
        public static string Tell(DishData h, int n)
        {
            var t = PitManager.Current != null && PitManager.Current.World != null ? PitManager.Current.World.Tuning : null;
            float food = t != null ? t.portionSatiety : 0.5f, cure = t != null ? t.antidoteCure : 0.4f, heal = t != null ? t.potionHeal : 0.5f;
            var use = PitItems.UseOf(h.id);
            var sb = new System.Text.StringBuilder();
            switch (use)
            {
                case PitUse.Eat: sb.Append(n == 1 ? "1 portion" : n + " portions").Append(".  Each: +").Append(Pct(food)).Append(" food."); break;
                case PitUse.Drink: sb.Append(n == 1 ? "1 drink" : n + " drinks").Append(" left.  Each: +").Append(Pct(PitItems.DrinkWater)).Append(" water."); break;
                case PitUse.Antidote: sb.Append("Takes ").Append(h.id == PitWorld.PureAntidote ? "all" : Pct(h.id == PitWorld.BitterMoss ? PitWorld.MossCure : cure)).Append(" of your poison away."); break;
                case PitUse.Heal: sb.Append("Heals ").Append(Pct(heal)).Append(" of your health."); break;
                case PitUse.Rope: sb.Append("Use it at the hole's edge: the hook goes over, and the rope hangs to the floor below. Climb down it, then tug it down after you."); break;
                case PitUse.Read:
                    var spell = PitHero.SpellOfScroll(h.id);
                    var sd = Services.TryGet(out GameDatabase db) ? db.FindSkill(spell) : null;
                    sb.Append("Teaches ").Append(sd != null ? sd.displayName : spell).Append('.');
                    break;
            }
            if (use == PitUse.Eat || use == PitUse.Drink)
                sb.Append(h.poison > 0.001f ? "\n<color=#9BCB4E>Gone off: +" + Pct(h.poison) + " poison each (lowers your max health).</color>" : "\nClean.");
            return sb.ToString();
        }

        static string Pct(float v) => Mathf.RoundToInt(v * 100f) + " %";

        public static ItemDefinition Def(string id)
        {
            if (string.IsNullOrEmpty(id)) return null;
            if (PitItems.IsWeapon(id) && Services.TryGet(out GameDatabase db)) { var w = db.FindItem(id); if (w != null) return w; }
            if (defs.TryGetValue(id, out var d) && d != null) return d;
            d = ScriptableObject.CreateInstance<ItemDefinition>();
            d.hideFlags = HideFlags.DontSave;
            d.name = id; d.id = id;   // the asset name finds the icon (ItemDefinition.Icon)
            d.displayName = PitItems.Name(id);
            var use = PitItems.UseOf(id);
            d.description = "";   // each shown thing gets its own (Described)
            d.category = ItemCategory.Consumable; d.maxStack = 99; d.canRollRarity = false;
            d.weight = 0f; d.value = 0; d.plainTooltip = true;
            d.iconColor = Tint(id, use);
            d.shortLabel = d.displayName.Length >= 2 ? d.displayName.Substring(0, 2).ToUpperInvariant() : d.displayName;
            defs[id] = d;
            return d;
        }

        static Color Tint(string id, PitUse use)
        {
            switch (use)
            {
                case PitUse.Drink: return new Color(0.45f, 0.65f, 0.85f);
                case PitUse.Antidote: return id == PitWorld.PureAntidote ? new Color(0.95f, 0.8f, 0.35f) : id == PitWorld.BitterMoss ? new Color(0.55f, 0.65f, 0.3f) : new Color(0.5f, 0.8f, 0.4f);
                case PitUse.Heal: return new Color(0.85f, 0.35f, 0.3f);
                case PitUse.Read: return new Color(0.85f, 0.75f, 0.5f);
                default: return id == PitItems.Corpse ? new Color(0.6f, 0.3f, 0.3f) : new Color(0.75f, 0.6f, 0.4f);
            }
        }
    }
}
