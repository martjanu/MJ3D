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
    /// Character screen (key C): worn gear (click to take off), level and XP, attributes with + buttons
    /// for unspent points, and the derived numbers they produce.
    /// </summary>
    public class CharacterWindow : GameWindow
    {
        // a 3 x 4 paper doll: head row, body row, hands and feet, rings (Blank = empty cell)
        const WornSlot Blank = (WornSlot)(-1);
        static readonly WornSlot[] grid =
        {
            WornSlot.Helmet, WornSlot.Face, WornSlot.Amulet,
            WornSlot.Weapon, WornSlot.Chest, WornSlot.OffHand,
            WornSlot.Gloves, WornSlot.Legs, WornSlot.Boots,
            WornSlot.Ring1, Blank, WornSlot.Ring2,
        };
        static readonly string[] attributeHints =
        {
            "Physical damage, carry weight",
            "Attack speed, crit chance",
            "Spell power, mana, mana regen",
            "Max HP, HP regen",
            "Max stamina, stamina regen",
            "Prices and fees, rarer finds",
        };

        Hero hero;
        HeroInventory inv;
        PlayerCombat combat;
        ItemSlotView[] gear;
        GameObject[] gearCaptions;
        Text levelText, pointsText, combatText, derivedText;
        Text[] attrValues;
        Button[] plusButtons;
        UIBar xpBar;
        bool dirty;
        int shownHands = -1;
        readonly StringBuilder sb = new StringBuilder(256);

        protected override string WindowTitle => "Character";
        protected override Vector2 Anchor => new Vector2(0f, 0.5f);
        protected override Vector2 Position => new Vector2(24f, 40f);
        protected override Vector2 Size => new Vector2(660f, 640f);

        // two tabs: the hero sheet and the spells on Q/W/E/R
        readonly SkillAssignPanel skills = new SkillAssignPanel();
        RectTransform charPage, skillsPage;
        Button charTab, skillsTab;
        bool skillsMode;
        protected override bool TogglePressed => GameInput.CharacterPressed;

        protected override void Start()
        {
            hero = Hero.Current != null ? Hero.Current : FindFirstObjectByType<Hero>();
            inv = hero.GetComponent<HeroInventory>();
            combat = hero.GetComponent<PlayerCombat>();
            base.Start();
            inv.Changed += MarkDirty;
            hero.Stats.Changed += MarkDirty;
        }

        protected override void OnDestroy()
        {
            base.OnDestroy();
            if (inv != null) inv.Changed -= MarkDirty;
            if (hero != null && hero.Stats != null) hero.Stats.Changed -= MarkDirty;
        }

        void MarkDirty() => dirty = true;

        protected override void Build(RectTransform root)
        {
            charTab = UIFactory.Button("Character Tab", root, "Character", 15, () => SetTab(false));
            UIFactory.TopLeft((RectTransform)charTab.transform, 0f, 0f, 130f, 28f);
            skillsTab = UIFactory.Button("Skills Tab", root, "Skills (Q W E R)", 15, () => SetTab(true));
            UIFactory.TopLeft((RectTransform)skillsTab.transform, 136f, 0f, 160f, 28f);
            charPage = UIFactory.Rect("Character Page", root, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            charPage.anchorMin = Vector2.zero; charPage.anchorMax = Vector2.one; charPage.pivot = new Vector2(0f, 1f);
            charPage.offsetMin = Vector2.zero; charPage.offsetMax = new Vector2(0f, -40f);
            skillsPage = UIFactory.Rect("Skills Page", root, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            skillsPage.anchorMin = Vector2.zero; skillsPage.anchorMax = Vector2.one; skillsPage.pivot = new Vector2(0f, 1f);
            skillsPage.offsetMin = Vector2.zero; skillsPage.offsetMax = new Vector2(0f, -40f);
            skills.Build(skillsPage);
            BuildSheet(charPage);
            SetTab(false);
        }

        void SetTab(bool toSkills)
        {
            skillsMode = toSkills;
            charPage.gameObject.SetActive(!toSkills);
            skillsPage.gameObject.SetActive(toSkills);
            charTab.GetComponent<Image>().color = toSkills ? UIFactory.ButtonColor : new Color(0.55f, 0.42f, 0.2f);
            skillsTab.GetComponent<Image>().color = toSkills ? new Color(0.55f, 0.42f, 0.2f) : UIFactory.ButtonColor;
            if (toSkills) skills.Refresh(); else dirty = true;
        }

        void BuildSheet(RectTransform c)
        {
            levelText = UIFactory.Text("Level", c, "", 24, new Color(1f, 0.92f, 0.75f), TextAnchor.MiddleLeft);
            UIFactory.TopLeft(levelText.rectTransform, 0f, 0f, 200f, 30f);
            xpBar = new UIBar("XP", c, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(210f, -4f), new Vector2(420f, 22f), new Color(0.55f, 0.35f, 0.85f), "XP", 14);

            // Equipment grid
            const float s = 58f, cellW = 74f, cellH = 76f, top = 44f;
            gear = new ItemSlotView[grid.Length];
            gearCaptions = new GameObject[grid.Length];
            for (int i = 0; i < grid.Length; i++)
            {
                if (grid[i] == Blank) continue;
                float x = (i % 3) * cellW + 3f, y = top + (i / 3) * cellH;
                var v = ItemSlotView.Create(grid[i].ToString(), c, s);
                ((RectTransform)v.transform).anchoredPosition = new Vector2(x, -y);
                var slot = grid[i];
                if (slot == WornSlot.Weapon || slot == WornSlot.OffHand)   // in the Pit: the two hands (HandsOverride)
                    HandsOverride.Wire(v, slot == WornSlot.Weapon ? HandPlace.Main : HandPlace.Off, () => inv.Unequip(slot));
                else v.Clicked += _ => inv.Unequip(slot);
                gear[i] = v;
                var cap = UIFactory.Text("Caption", c, Equipment.Label(slot), 12, new Color(1f, 1f, 1f, 0.55f));
                UIFactory.TopLeft(cap.rectTransform, x - 6f, y + s + 1f, s + 12f, 15f);
                gearCaptions[i] = cap.gameObject;
            }

            combatText = UIFactory.Text("Combat", c, "", 16, Color.white, TextAnchor.UpperLeft);
            combatText.supportRichText = true;
            UIFactory.TopLeft(combatText.rectTransform, 0f, top + 4 * cellH + 4f, 230f, 200f);

            // Attributes
            const float ax = 250f;
            var head = UIFactory.Text("Attributes", c, "Attributes", 20, new Color(1f, 0.92f, 0.75f), TextAnchor.MiddleLeft);
            UIFactory.TopLeft(head.rectTransform, ax, top, 200f, 26f);
            pointsText = UIFactory.Text("Points", c, "", 17, new Color(1f, 0.85f, 0.3f), TextAnchor.MiddleRight);
            UIFactory.TopLeft(pointsText.rectTransform, ax + 170f, top, 210f, 26f);

            attrValues = new Text[StatInfo.AttributeCount];
            plusButtons = new Button[StatInfo.AttributeCount];
            for (int i = 0; i < StatInfo.AttributeCount; i++)
            {
                float y = top + 36f + i * 44f;
                var stat = (Stat)i;
                var name = UIFactory.Text(stat + " Label", c, stat.ToString(), 18, Color.white, TextAnchor.UpperLeft);
                UIFactory.TopLeft(name.rectTransform, ax, y, 160f, 22f);
                var hint = UIFactory.Text(stat + " Hint", c, attributeHints[i], 12, new Color(1f, 1f, 1f, 0.5f), TextAnchor.UpperLeft);
                UIFactory.TopLeft(hint.rectTransform, ax, y + 22f, 260f, 16f);
                attrValues[i] = UIFactory.Text(stat + " Value", c, "", 20, Color.white, TextAnchor.MiddleRight);
                UIFactory.TopLeft(attrValues[i].rectTransform, ax + 250f, y, 80f, 30f);
                plusButtons[i] = UIFactory.Button(stat + " Plus", c, "+", 22, () => hero.Stats.SpendPoint(stat));
                UIFactory.TopLeft((RectTransform)plusButtons[i].transform, ax + 346f, y + 1f, 30f, 30f);
            }

            derivedText = UIFactory.Text("Derived", c, "", 16, Color.white, TextAnchor.UpperLeft);
            derivedText.supportRichText = true;
            UIFactory.TopLeft(derivedText.rectTransform, ax, top + 36f + 6 * 44f + 8f, 380f, 200f);
        }

        protected override void Update()
        {
            base.Update();
            if (!IsOpen || hero == null) return;
            if (skillsMode) { if (Time.frameCount % 20 == 0) skills.Refresh(); return; }
            if (dirty || shownHands != HandsOverride.Version) Refresh();
            xpBar.Set(hero.Stats.Xp, hero.Stats.XpToNext);
        }

        protected override void Refresh()
        {
            dirty = false;
            if (hero == null) return;
            var st = hero.Stats;
            levelText.text = "Level " + st.Level;
            xpBar.Set(st.Xp, st.XpToNext);
            shownHands = HandsOverride.Version;
            for (int i = 0; i < gear.Length; i++) if (gear[i] != null && !HandsOverride.Show(gear[i])) gear[i].Set(inv.Gear[grid[i]]);
            // both hands on a two-handed weapon: the off-hand slot isn't there (not in the Pit, where the two slots are his hands)
            bool noOffHand = inv.Gear.TwoHandsFull && HandsOverride.Current == null;
            for (int i = 0; i < gear.Length; i++)
                if (gear[i] != null && grid[i] == WornSlot.OffHand)
                {
                    if (gear[i].gameObject.activeSelf == noOffHand) gear[i].gameObject.SetActive(!noOffHand);
                    if (gearCaptions[i] != null && gearCaptions[i].activeSelf == noOffHand) gearCaptions[i].SetActive(!noOffHand);
                }

            int pts = st.UnspentPoints;
            pointsText.text = pts > 0 ? pts + (pts == 1 ? " point to spend" : " points to spend") + (st.AttributeCap > 0 ? "  (up to " + st.AttributeCap + " each)" : "") : "";
            for (int i = 0; i < StatInfo.AttributeCount; i++)
            {
                var s = (Stat)i;
                int total = st.GetInt(s), baseV = Mathf.RoundToInt(st.BaseAttribute(s));
                attrValues[i].text = total != baseV ? $"{total} <size=13>({baseV}{(total > baseV ? "+" : "")}{total - baseV})</size>" : total.ToString();
                attrValues[i].supportRichText = true;
                plusButtons[i].gameObject.SetActive(st.CanSpendOn(s));   // (Chapter 0 caps attributes at 5)
            }

            sb.Clear();
            sb.Append("<b>Combat</b>\n");
            sb.Append("Attack  ").Append(combat.AttackDamage.ToString("0.#")).Append(" dmg / ").Append(combat.AttackInterval.ToString("0.00")).Append(" s\n");
            sb.Append("Crit  ").Append((combat.CritChance * 100f).ToString("0.#")).Append("%\n");
            sb.Append("Armor  ").Append(st.Get(Stat.Armor).ToString("0.#")).Append('\n');
            sb.Append("Spell power  ").Append((hero.SpellPower * 100f).ToString("0")).Append("%\n");
            sb.Append("Move speed  ").Append((st.Get(Stat.MoveSpeed) * hero.OverweightMultiplier * 100f).ToString("0")).Append("%");
            if (hero.OverweightMultiplier < 1f) sb.Append(" <color=#FF6A5A>(overweight)</color>");
            combatText.text = sb.ToString();

            sb.Clear();
            sb.Append("Max HP  ").Append(st.Get(Stat.MaxHealth).ToString("0")).Append("    regen ").Append(st.Get(Stat.HealthRegen).ToString("0.##")).Append("/s\n");
            sb.Append("Max mana  ").Append(st.Get(Stat.MaxMana).ToString("0")).Append("    regen ").Append(st.Get(Stat.ManaRegen).ToString("0.##")).Append("/s\n");
            sb.Append("Max stamina  ").Append(st.Get(Stat.MaxStamina).ToString("0")).Append("    regen ").Append(st.Get(Stat.StaminaRegen).ToString("0.#")).Append("/s\n");
            sb.Append("Carry  ").Append(inv.CarriedWeight.ToString("0.#")).Append(" / ").Append(inv.WeightLimit.ToString("0")).Append(" kg");
            derivedText.text = sb.ToString();
        }
    }
}
