using System.Text;
using Ashvale.Core;
using Ashvale.Items;
using Ashvale.Player;
using Ashvale.Stats;
using UnityEngine;
using UnityEngine.UI;

namespace Ashvale.UI
{
    /// <summary>
    /// Item details on hover: name in rarity colour, damage/armor, bonuses, effects, requirements
    /// (red when not met), durability, weight and value. Follows the mouse on its own top-most canvas.
    /// </summary>
    public class ItemTooltip : MonoBehaviour
    {
        static ItemTooltip instance;

        RectTransform panel, canvasRect;
        Text text;
        Canvas canvas;
        ItemInstance shown;
        readonly StringBuilder sb = new StringBuilder(512);

        void Awake()
        {
            instance = this;
            canvas = UIFactory.CreateCanvas("Tooltip Canvas", 50, transform);
            canvasRect = (RectTransform)canvas.transform;
            var bg = UIFactory.Image("Tooltip", canvas.transform, new Color(0.05f, 0.04f, 0.03f, 0.96f));
            panel = bg.rectTransform;
            panel.anchorMin = panel.anchorMax = Vector2.zero;
            panel.pivot = new Vector2(0f, 1f);
            var outline = bg.gameObject.AddComponent<Outline>();
            outline.effectColor = new Color(0.55f, 0.42f, 0.25f, 0.9f);
            var layout = bg.gameObject.AddComponent<VerticalLayoutGroup>();
            layout.padding = new RectOffset(12, 12, 10, 10);
            layout.childControlWidth = layout.childControlHeight = true;
            layout.childForceExpandHeight = false;
            var fit = bg.gameObject.AddComponent<ContentSizeFitter>();
            fit.horizontalFit = ContentSizeFitter.FitMode.PreferredSize;
            fit.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            text = UIFactory.Text("Text", panel, "", 17, Color.white, TextAnchor.UpperLeft);
            text.supportRichText = true;
            text.horizontalOverflow = HorizontalWrapMode.Wrap;
            var le = text.gameObject.AddComponent<LayoutElement>();
            le.preferredWidth = 300f;
            panel.gameObject.SetActive(false);
        }

        void OnDestroy() { if (instance == this) instance = null; }

        public static void Show(ItemInstance item)
        {
            if (instance == null) return;
            if (item == null) { Hide(); return; }
            instance.shown = item;
            instance.text.text = instance.Build(item);
            instance.panel.gameObject.SetActive(true);
            instance.Follow();
        }

        public static void Hide()
        {
            if (instance == null) return;
            instance.shown = null; instance.plain = false;
            instance.panel.gameObject.SetActive(false);
        }

        /// <summary>Any rich text (a skill card, say), following the mouse like an item tooltip.</summary>
        public static void ShowText(string richText)
        {
            if (instance == null) return;
            if (string.IsNullOrEmpty(richText)) { Hide(); return; }
            instance.shown = null; instance.plain = true;
            instance.text.text = richText;
            instance.panel.gameObject.SetActive(true);
            instance.Follow();
        }
        bool plain;

        void LateUpdate() { if (shown != null || plain) Follow(); }

        void Follow()
        {
            RectTransformUtility.ScreenPointToLocalPointInRectangle(canvasRect, GameInput.MousePosition, null, out var local);
            // local is relative to the canvas centre; panel anchors are bottom-left.
            Vector2 size = canvasRect.rect.size;
            Vector2 p = local + size * 0.5f + new Vector2(18f, -18f);
            Vector2 ps = panel.rect.size;
            if (p.x + ps.x > size.x) p.x = p.x - ps.x - 36f;
            if (p.y - ps.y < 0f) p.y = ps.y + 4f;
            panel.anchoredPosition = p;
        }

        static string C(Color c) => "#" + UIFactory.Hex(c);
        const string Gray = "#A8A29A", Green = "#7CE07C", Red = "#FF6A5A", Gold = "#FFD24D";

        string Build(ItemInstance it)
        {
            var d = it.Definition;
            var hero = Hero.Current;
            sb.Clear();
            sb.Append("<b><size=20><color=").Append(C(it.NameColor)).Append('>').Append(it.Name).Append("</color></size></b>\n");
            if (it.Rarity != Rarity.Common && d.canRollRarity)
                sb.Append("<color=").Append(C(it.NameColor)).Append('>').Append(it.Rarity).Append("</color> <color=").Append(Gray).Append('>').Append(d.displayName).Append("</color>\n");
            sb.Append("<color=").Append(Gray).Append('>').Append(CategoryLine(d)).Append("</color>\n");
            if (d.role != GearRole.Any && d.IsEquippable) sb.Append("<color=").Append(RoleColor(d.role)).Append('>').Append(RoleLine(d)).Append("</color>\n");

            if (d.category == ItemCategory.Weapon)
                sb.Append("Damage <b>").Append(it.Damage.ToString("0.#")).Append("</b> ").Append(d.damageType)
                  .Append("  ·  ").Append(d.attackInterval.ToString("0.0#")).Append(" s per hit  ·  reach ").Append(d.range.ToString("0.#")).Append(" m\n");
            if (it.Armor > 0f) sb.Append("Armor <b>").Append(it.Armor.ToString("0.#")).Append("</b>\n");

            if (d.bonuses != null) foreach (var b in d.bonuses) sb.Append(b).Append('\n');
            foreach (var b in it.Affixes) sb.Append("<color=").Append(Green).Append('>').Append(b).Append("</color>\n");

            if (d.IsConsumable)
            {
                string over = d.overSeconds > 0f ? " over " + d.overSeconds.ToString("0") + " s" : "";
                // shares of max health and mana: shown for this hero
                float hp = d.HealthFor(hero != null ? hero.Damageable.Health.Max : 0f), mana = d.ManaFor(hero != null ? hero.Mana.Max : 0f);
                if (hp > 0f) sb.Append("Restores ").Append(hp.ToString("0")).Append(" HP").Append(over).Append('\n');
                if (mana > 0f) sb.Append("Restores ").Append(mana.ToString("0")).Append(" mana").Append(over).Append('\n');
                if (d.restoreStamina > 0f) sb.Append("Restores ").Append(d.restoreStamina.ToString("0")).Append(" stamina").Append(over).Append('\n');
                if (d.restoreHunger > 0f) sb.Append("Satisfies ").Append((d.restoreHunger * 100f).ToString("0")).Append("% hunger").Append('\n');
            }

            if (d.teachesSkill != null) sb.Append("Teaches ").Append(d.teachesSkill.displayName).Append(" (left click to read)").Append('\n');
            if (d.teleportsToTown) sb.Append("Returns you to town. Use by a safe-zone campfire.").Append('\n');
            if (d.IsBag)
            {
                sb.Append("Bag: <b>+").Append(d.bagSlots).Append(" slots</b>\n");
                if (d.bagWeightFactor <= 0.001f) sb.Append("<color=").Append(Green).Append(">Items inside weigh nothing</color>\n");
                else if (d.bagWeightFactor < 0.999f) sb.Append("<color=").Append(Green).Append(">Items inside weigh ").Append(Mathf.RoundToInt(d.bagWeightFactor * 100f)).Append("%</color>\n");
                if (d.bagNoGear) sb.Append("<color=").Append(Red).Append(">Weapons and armour can't go inside</color>\n");
            }

            if (d.requirements != null && d.requirements.Length > 0)
                foreach (var r in d.requirements)
                {
                    // a requirement the hero already meets is noise: only list what still blocks the item
                    if (hero != null && hero.Stats.Meets(r)) continue;
                    sb.Append("<color=").Append(Red).Append(">Requires ").Append(r.minimum).Append(' ').Append(StatInfo.Label(r.stat))
                      .Append(hero != null ? "  (you have " + Mathf.FloorToInt(hero.Stats.Get(r.stat)) + ")" : "").Append("</color>\n");
                }

            if (d.refillable)
                sb.Append("<color=#8ec5e8>Water ").Append(Mathf.RoundToInt(it.Durability)).Append(" / ").Append(Mathf.RoundToInt(it.MaxDurability)).Append(" drinks — refill at a fountain</color>\n");
            else if (d.refuelLight > 0f)
                sb.Append("<color=#e8c88e>Refills a lantern's oil by ").Append(Mathf.RoundToInt(d.refuelLight * 100f)).Append("%</color>\n");
            if (d.cooksInto != null) sb.Append("<color=#c8b48e>Raw — cook it at a fire</color>\n");
            if (d.rainHat) sb.Append("<color=#8ec5e8>Keeps the rain out of your eyes</color>\n");
            if (d.rainCoat) sb.Append("<color=#8ec5e8>Heavy rain doesn't slow you</color>\n");
            if (d.fishingRod) sb.Append("<color=#8ec5e8>Fish from piers and boats (carry it)</color>\n");
            if (d.Breakable && !d.refillable)
            {
                float pct = it.Durability01;
                string col = pct > 0.5f ? Gray : pct > 0.2f ? Gold : Red;
                sb.Append("<color=").Append(col).Append(">Durability ").Append(Mathf.CeilToInt(it.Durability)).Append(" / ").Append(Mathf.RoundToInt(it.MaxDurability)).Append("</color>\n");
                if (d.IsEquippable && !d.IsLight)
                    sb.Append("<color=").Append(Gray).Append(">").Append(Player.HeroInventory.IsMagicGear(d) ? "Wears out as you cast spells" + (Player.HeroInventory.MagicPower(it) >= 1.6f ? " — fast, its magic is strong" : "")
                        : d.slot == EquipSlot.Weapon ? "Wears out with every blow it lands"
                        : Player.HeroInventory.IsCloth(it) ? "Wears out as you wear it, and tears when you're hit"
                        : "Wears out from blows you take").Append("</color>\n");
            }
            else if (d.IsEquippable) sb.Append("<color=").Append(Gray).Append(">Never breaks</color>\n");

            if (d.id == Ghost.HoldChart.ItemId)
            {
                var decks = Ghost.HoldChart.Covered();
                sb.Append("<color=").Append(Gold).Append(">Level ").Append(decks.Count).Append(" chart — ").Append(decks.Count).Append(decks.Count == 1 ? " deck" : " decks").Append(" of the hold's ").Append(Dungeon.HoldFloors.Count).Append("</color>\n");
                foreach (var f in decks) sb.Append("<color=").Append(Gray).Append(">  · ").Append(Dungeon.HoldFloors.Label(f)).Append("</color>\n");
            }
            if (!string.IsNullOrEmpty(d.description)) sb.Append("<i><color=").Append(Gray).Append('>').Append(d.description).Append("</color></i>\n");

            if (d.plainTooltip) return sb.ToString().TrimEnd('\n');   // the Pit's things: no weight, price or bag clicks there
            sb.Append("<color=").Append(Gray).Append(">Weight ").Append(it.TotalWeight.ToString("0.##")).Append(" kg  ·  </color><color=").Append(Gold).Append('>');
            // at a shop: what it costs there, buying or selling (2026-11-18), not its bare value
            string price = ShopWindow.Current != null ? ShopWindow.Current.PriceLine(it) : null;
            if (price != null) sb.Append(price).Append("</color>");
            else sb.Append(it.UnitValue * it.Count).Append(" gold</color>");
            if (d.IsBag) sb.Append("\n<color=").Append(Gray).Append(">Left click: wear in a bag slot</color>");
            else if (d.IsEquippable) sb.Append("\n<color=").Append(Gray).Append(">Left click: equip</color>");
            else if (d.IsConsumable) sb.Append("\n<color=").Append(Gray).Append(">Left click: use</color>");
            return sb.ToString();
        }

        static string RoleColor(GearRole r) => r == GearRole.Warrior ? "#E0A070" : r == GearRole.Rogue ? "#9FD67A" : "#B79CFF";

        /// <summary>"Warrior · heavy armour", "Rogue blade · damage grows with Dexterity", "Mage staff · +3% spell power per Intelligence".</summary>
        static string RoleLine(ItemDefinition d)
        {
            if (d.category == ItemCategory.Weapon)
            {
                switch (d.role)
                {
                    case GearRole.Warrior: return "Warrior weapon · damage grows with Strength";
                    case GearRole.Rogue: return "Rogue weapon · damage and crit grow with Dexterity";
                    case GearRole.Mage: return "Mage weapon · spell power grows with Intelligence";
                }
            }
            switch (d.role)
            {
                case GearRole.Warrior: return d.category == ItemCategory.Accessory ? "Warrior" : "Warrior · heavy armour";
                case GearRole.Rogue: return d.category == ItemCategory.Accessory ? "Rogue" : "Rogue · light armour";
                case GearRole.Mage: return d.category == ItemCategory.Accessory ? "Mage" : "Mage · cloth";
            }
            return "";
        }

        static string CategoryLine(ItemDefinition d)
        {
            switch (d.category)
            {
                case ItemCategory.Weapon: return d.twoHanded ? "Two-handed weapon" : "One-handed weapon";
                case ItemCategory.Armor: return d.slot == EquipSlot.OffHand ? "Off-hand" : "Armor · " + d.slot;
                case ItemCategory.Accessory: return d.slot.ToString();
                case ItemCategory.Consumable: return "Consumable";
                case ItemCategory.Material: return "Material";
                case ItemCategory.SkillBook: return "Skill book";
                case ItemCategory.Quest: return d.IsBoundQuestItem ? "Quest item" : "Keepsake (no longer needed)";
                default: return "Item";
            }
        }
    }
}
