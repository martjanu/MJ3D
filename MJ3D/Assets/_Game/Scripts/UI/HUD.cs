using Ashvale.Player;
using Ashvale.Skills;
using Ashvale.Core;
using UnityEngine;
using UnityEngine.UI;

namespace Ashvale.UI
{
    /// <summary>
    /// Player HUD: HP / mana / stamina bars (bottom left), the Q W E R skill bar (bottom centre) and the two
    /// quick slots (keys 1 / 2) beside it,
    /// with cooldown overlays, not-enough-mana tint and a cast bar. Builds its own placeholder UI.
    /// </summary>
    public class HUD : MonoBehaviour
    {
        [SerializeField] Hero hero;
        [SerializeField] SkillCaster caster;

        static readonly GameAction[] SkillActions = { GameAction.Skill1, GameAction.Skill2, GameAction.Skill3, GameAction.Skill4 };

        UIBar health, mana, stamina, castBar, xp;
        Text levelLabel;
        int shownLevel = -1, shownPoints = -1;
        SkillSlotView[] slots;
        Canvas canvas;
        HeroInventory inv;
        readonly ItemSlotView[] quick = new ItemSlotView[HeroInventory.QuickSlotCount];
        bool quickDirty = true;
        int shownHands = -1;

        public Canvas Canvas => canvas;
        public SkillDefinition SlotSkill(int i) => caster != null && i >= 0 && i < SkillCaster.SlotCount ? caster.GetSlot(i) : null;

        class SkillSlotView
        {
            public Image frame, icon, cooldown;
            public Text label, timer, key;
            public SkillDefinition shown;
            public int lastSeconds = -1;
        }

        void Awake()
        {
            if (hero == null) hero = FindFirstObjectByType<Hero>();
            if (caster == null && hero != null) caster = hero.GetComponent<SkillCaster>();
            Build();
            KeyBindings.Changed += OnKeysChanged;
            inv = hero != null ? hero.GetComponent<HeroInventory>() : null;
            if (inv != null) inv.Changed += MarkQuick;
        }

        void OnDestroy() { KeyBindings.Changed -= OnKeysChanged; if (inv != null) inv.Changed -= MarkQuick; }

        void MarkQuick() => quickDirty = true;

        void OnKeysChanged()
        {
            for (int i = 0; i < slots.Length; i++) slots[i].key.text = KeyBindings.Label(SkillActions[i]);
            for (int q = 0; q < quick.Length; q++) if (quick[q] != null) quick[q].SetKey(QuickKey(q));
            shownLevel = -1;
        }

        void Build()
        {
            canvas = UIFactory.CreateCanvas("HUD Canvas", 10, transform);
            var root = canvas.transform;
            var bl = new Vector2(0f, 0f);
            health = new UIBar("Health", root, bl, bl, new Vector2(28, 92), new Vector2(380, 26), new Color(0.75f, 0.15f, 0.15f), "HP");
            mana = new UIBar("Mana", root, bl, bl, new Vector2(28, 60), new Vector2(380, 26), new Color(0.2f, 0.4f, 0.9f), "MP");
            stamina = new UIBar("Stamina", root, bl, bl, new Vector2(28, 28), new Vector2(380, 26), new Color(0.85f, 0.7f, 0.15f), "SP");

            slots = new SkillSlotView[SkillCaster.SlotCount];
            const float size = 78f, gap = 12f;
            float total = SkillCaster.SlotCount * size + (SkillCaster.SlotCount - 1) * gap;
            for (int i = 0; i < slots.Length; i++)
            {
                var v = new SkillSlotView();
                var rt = UIFactory.Rect("Slot " + i, root, new Vector2(0.5f, 0f), new Vector2(0f, 0f),
                    new Vector2(-total / 2f + i * (size + gap), 28f), new Vector2(size, size));
                v.frame = UIFactory.Image("Frame", rt, new Color(0f, 0f, 0f, 0.7f)); UIFactory.Fill(v.frame.rectTransform);
                v.icon = UIFactory.Image("Icon", rt, new Color(0.15f, 0.15f, 0.15f));   // empty slot until a skill is set
                UIFactory.Fill(v.icon.rectTransform, 4f);
                v.icon.preserveAspect = true;
                v.label = UIFactory.Text("Label", rt, "", 20, Color.white); UIFactory.Fill(v.label.rectTransform);
                v.cooldown = UIFactory.Image("Cooldown", rt, new Color(0f, 0f, 0f, 0.7f)); UIFactory.Fill(v.cooldown.rectTransform, 5f);
                v.cooldown.rectTransform.pivot = new Vector2(0.5f, 1f);
                v.timer = UIFactory.Text("Timer", rt, "", 22, Color.white); UIFactory.Fill(v.timer.rectTransform);
                v.key = UIFactory.Text("Key", rt, KeyBindings.Label(SkillActions[i]), 15, new Color(1f, 1f, 1f, 0.85f), TextAnchor.UpperLeft);
                UIFactory.Fill(v.key.rectTransform, 6f);
                // hover: the skill's card (mana, damage per target, range...)
                var hov = rt.gameObject.AddComponent<SkillSlotHover>(); hov.hud = this; hov.index = i;
                v.frame.raycastTarget = true;
                slots[i] = v;
            }

            // the two quick slots (keys 1 / 2) right of the skill bar
            const float qsize = 58f;
            for (int q = 0; q < quick.Length; q++)
            {
                var v = ItemSlotView.Create("Quick " + q, root, qsize);
                var qr = (RectTransform)v.transform;
                qr.anchorMin = qr.anchorMax = new Vector2(0.5f, 0f); qr.pivot = new Vector2(0f, 0f);
                qr.anchoredPosition = new Vector2(total / 2f + 22f + q * (qsize + 8f), 28f);
                int qi = q;
                HandsOverride.Wire(v, q == 0 ? HandPlace.Pocket1 : HandPlace.Pocket2, () => { if (inv != null) inv.UseQuick(qi); });   // in the Pit: the pockets
                v.SetKey(QuickKey(q));
                quick[q] = v;
            }

            castBar = new UIBar("Cast", root, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 120f),
                new Vector2(260f, 14f), new Color(0.9f, 0.9f, 0.5f), "", 11);
            castBar.SetVisible(false);

            // XP bar under the skill bar, level badge to its left
            xp = new UIBar("XP", root, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 6f),
                new Vector2(total, 16f), new Color(0.55f, 0.35f, 0.85f), "XP", 12);
            levelLabel = UIFactory.Text("Level", root, "", 18, new Color(1f, 0.92f, 0.75f), TextAnchor.MiddleRight);
            var lr = levelLabel.rectTransform;
            lr.anchorMin = lr.anchorMax = new Vector2(0.5f, 0f); lr.pivot = new Vector2(1f, 0f);
            lr.anchoredPosition = new Vector2(-total / 2f - 10f, 2f); lr.sizeDelta = new Vector2(200f, 24f);
            levelLabel.supportRichText = true;
        }

        void Update()
        {
            if (hero == null) return;
            health.Set(hero.Damageable.Health.Current, hero.Damageable.Health.Max);
            mana.Set(hero.Mana.Current, hero.Mana.Max);
            stamina.Set(hero.Stamina.Current, hero.Stamina.Max);
            if (caster != null) UpdateSlots();
            if ((quickDirty || shownHands != HandsOverride.Version) && inv != null)
            {
                quickDirty = false; shownHands = HandsOverride.Version;
                for (int q = 0; q < quick.Length; q++)
                {
                    if (HandsOverride.Show(quick[q])) continue;   // the Pit's pockets
                    var d = inv.QuickItem(q); int n = inv.QuickCount(q); quick[q].ShowStock(n > 0 ? d : null, n);   // nothing left: no icon
                }
            }

            var st = hero.Stats;
            xp.Set(st.Xp, st.XpToNext);
            if (st.Level != shownLevel || st.UnspentPoints != shownPoints)
            {
                shownLevel = st.Level; shownPoints = st.UnspentPoints;
                levelLabel.text = shownPoints > 0 ? $"<color=#FFD24D>+{shownPoints} ({KeyBindings.Label(GameAction.Character)})</color>  Lv {shownLevel}" : $"Lv {shownLevel}";
            }
        }

        static string QuickKey(int q) => KeyBindings.Label(q == 0 ? GameAction.QuickSlot1 : GameAction.QuickSlot2);

        void UpdateSlots()
        {
            for (int i = 0; i < slots.Length; i++)
            {
                var v = slots[i];
                var s = caster.GetSlot(i);
                if (s != v.shown)
                {
                    v.shown = s;
                    var sprite = s != null ? s.Icon : null;
                    v.icon.sprite = sprite;
                    v.label.text = s != null && sprite == null ? s.shortLabel : "";   // the label only when there's no icon
                    v.icon.color = s == null ? new Color(0.15f, 0.15f, 0.15f) : sprite != null ? Color.white : Color.Lerp(s.color, Color.black, 0.35f);
                }
                if (s == null) { v.cooldown.rectTransform.anchorMin = new Vector2(0f, 1f); v.timer.text = ""; continue; }

                float cd = caster.Cooldown01(i);
                v.cooldown.rectTransform.anchorMin = new Vector2(0f, 1f - cd);   // overlay shrinks from the top
                int secs = Mathf.CeilToInt(caster.CooldownRemaining(i));
                if (secs != v.lastSeconds) { v.lastSeconds = secs; v.timer.text = secs > 0 ? secs.ToString() : ""; }

                bool noMana = hero.Mana.Current < s.manaCost;
                v.frame.color = caster.CastingSlot == i ? new Color(1f, 0.9f, 0.4f, 0.95f)
                              : noMana ? new Color(0.5f, 0.05f, 0.05f, 0.85f) : new Color(0f, 0f, 0f, 0.7f);
            }

            bool casting = caster.IsCasting;
            castBar.SetVisible(casting);
            if (casting) castBar.Set(caster.CastProgress01 * 100f, 100f);
        }
    }

    /// <summary>Mouse over a skill-bar slot: show that skill's card; off it: hide.</summary>
    public class SkillSlotHover : MonoBehaviour, UnityEngine.EventSystems.IPointerEnterHandler, UnityEngine.EventSystems.IPointerExitHandler
    {
        public HUD hud; public int index;
        public void OnPointerEnter(UnityEngine.EventSystems.PointerEventData e)
        {
            var s = hud != null ? hud.SlotSkill(index) : null;
            if (s != null) ItemTooltip.ShowText(SkillTooltip.Describe(s, Hero.Current));
        }
        public void OnPointerExit(UnityEngine.EventSystems.PointerEventData e) => ItemTooltip.Hide();
    }
}
