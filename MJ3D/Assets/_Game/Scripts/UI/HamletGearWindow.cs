using System.Collections.Generic;
using Ashvale.Core;
using Ashvale.Items;
using Ashvale.Player;
using Ashvale.Stats;
using UnityEngine;
using UnityEngine.UI;

namespace Ashvale.UI
{
    /// <summary>
    /// Maren's chests (Chapter VII, design: "a selection window: 2 books, 1 weapon, an outfit, then Confirm; it can't be
    /// changed or gamed"): pick two of the four spellbooks, one weapon and one outfit; food and water come with it.
    /// Confirm puts it all in the bag at once (only when it all fits) and the choice is final.
    /// </summary>
    public class HamletGearWindow : GameWindow
    {
        public static readonly string[] Books = { "item_book_skill_ww_mending_rain", "item_book_skill_ww_ward_thorns", "item_book_skill_ww_shadow_lance", "item_book_skill_ww_hailstorm" };
        public static readonly string[] Weapons = { "item_duelist_sabre", "item_iron_mace", "item_rondel_dagger", "item_ember_staff" };
        public static readonly string[][] Outfits =
        {
            new[] { "item_chainmail", "item_iron_helm", "item_iron_gauntlets", "item_iron_greaves" },          // the fighter's
            new[] { "item_studded_vest", "item_shadow_mask", "item_thief_wraps", "item_swift_boots" },         // the rogue's
            new[] { "item_apprentice_robe", "item_scholars_hat", "item_silk_gloves", "item_soft_slippers" },   // the mage's
        };
        static readonly string[] OutfitNames = { "Fighter's kit: chainmail, iron helm, gauntlets, greaves", "Rogue's kit: studded vest, shadow mask, wraps, swift boots", "Mage's kit: robe, scholar's hat, silk gloves, slippers" };
        public static readonly (string id, int count)[] Supplies = { ("item_bread", 3), ("item_cooked_meat", 2), ("item_waterskin", 2) };
        /// <summary>A pack for the road (he lost his bags in Vellmark): put on at once if a bag slot is free, so it all fits.</summary>
        public const string Pack = "item_soldiers_pack";

        readonly HashSet<int> books = new HashSet<int>();
        int weapon = -1, outfit = -1;
        readonly List<Button> bookButtons = new List<Button>(), weaponButtons = new List<Button>(), outfitButtons = new List<Button>();
        Button confirm;
        Text note;

        protected override string WindowTitle => "Maren's Chests";
        protected override Vector2 Anchor => new Vector2(0.5f, 0.5f);
        protected override Vector2 Position => new Vector2(0f, 20f);
        protected override Vector2 Size => new Vector2(760f, 560f);

        /// <summary>Open the chests (Maren's dialogue), once: after the choice they're shut.</summary>
        public static void Show()
        {
            if (Wildwood.WildwoodStory.Has(Wildwood.HamletStory.GearTaken)) { UIMessageEvent.Show("You've had your pick. The rest is for the next one who comes through the door.", new Color(0.85f, 0.85f, 0.8f)); return; }
            var w = FindFirstObjectByType<HamletGearWindow>(FindObjectsInactive.Include);
            if (w == null)
            {
                var host = FindFirstObjectByType<ShopWindow>(FindObjectsInactive.Include);
                w = (host != null ? host.gameObject : new GameObject("Hamlet Gear")).AddComponent<HamletGearWindow>();
            }
            w.pending = true;
        }

        bool pending;

        protected override void Update()
        {
            base.Update();
            if (pending && Root != null) { pending = false; Open(); }
        }

        static ItemDefinition Def(string id) => Services.TryGet(out GameDatabase db) ? db.FindItem(id) : null;
        static string Name(string id) { var d = Def(id); return d != null ? d.displayName : id; }

        protected override void Build(RectTransform content)
        {
            var hint = UIFactory.Text("Hint", content, "Take what you need for the mountains. A pack, food and water come with it.", 16, new Color(0.9f, 0.86f, 0.78f), TextAnchor.UpperLeft);
            UIFactory.TopLeft(hint.rectTransform, 4f, 0f, 720f, 24f);
            float y = 34f;
            Heading(content, "Spellbooks (choose two)", y); y += 28f;
            for (int i = 0; i < Books.Length; i++)
            {
                int k = i;
                var b = Pick(content, Name(Books[i]), 4f + (i % 2) * 362f, y + (i / 2) * 40f, 354f, () => ToggleBook(k));
                b.gameObject.AddComponent<HoverTip>().text = () => BookTip(Books[k]);
                bookButtons.Add(b);
            }
            y += 92f;
            Heading(content, "A weapon (choose one)", y); y += 28f;
            for (int i = 0; i < Weapons.Length; i++)
            {
                int k = i;
                var b = Pick(content, Name(Weapons[i]), 4f + (i % 2) * 362f, y + (i / 2) * 40f, 354f, () => { weapon = k; Refresh(); });
                var wd = Def(Weapons[i]);
                if (wd != null) b.gameObject.AddComponent<HoverTip>().item = new ItemInstance(wd, 1);
                weaponButtons.Add(b);
            }
            y += 92f;
            Heading(content, "Clothes (choose one kit)", y); y += 28f;
            for (int i = 0; i < Outfits.Length; i++)
            {
                int k = i;
                var b = Pick(content, OutfitNames[i], 4f, y + i * 40f, 720f, () => { outfit = k; Refresh(); });
                b.gameObject.AddComponent<HoverTip>().text = () => KitTip(k);
                outfitButtons.Add(b);
            }
            y += 128f;
            note = UIFactory.Text("Note", content, "", 15, new Color(1f, 0.85f, 0.6f), TextAnchor.MiddleLeft);
            UIFactory.TopLeft(note.rectTransform, 4f, y, 520f, 36f);
            confirm = UIFactory.Button("Confirm", content, "Take these", 18, Confirm);
            UIFactory.TopLeft((RectTransform)confirm.transform, 540f, y, 184f, 38f);
        }

        /// <summary>What a spellbook is (the user, 2026-11-16: "when I talk to the leader and it shows what I can take,
        /// there must be a hover window that explains what the skills are, their stats and the rest"): the spell's own
        /// card, as on the skill bar, for the hero as he stands.</summary>
        static string BookTip(string id)
        {
            var d = Def(id);
            if (d == null) return "";
            if (d.teachesSkill == null) return "<b>" + d.displayName + "</b>" + (string.IsNullOrEmpty(d.description) ? "" : "\n<color=#C9BFA8>" + d.description + "</color>");
            return SkillTooltip.Describe(d.teachesSkill, Hero.Current) + "\n<color=#A8A29A>A spellbook: read it from your bag to learn the spell for good.</color>";
        }

        /// <summary>What a kit is: each of its four pieces with its armour, what it adds, who it suits and what it asks.</summary>
        static string KitTip(int k)
        {
            var sb = new System.Text.StringBuilder(512);
            var hero = Hero.Current;
            float armour = 0f;
            foreach (var id in Outfits[k])
            {
                var d = Def(id);
                if (d == null) continue;
                var it = new ItemInstance(d, 1);
                armour += it.Armor;
                sb.Append("<b>").Append(d.displayName).Append("</b>");
                if (it.Armor > 0f) sb.Append("  <color=#A8A29A>Armor ").Append(it.Armor.ToString("0.#")).Append("</color>");
                sb.Append('\n');
                if (d.bonuses != null) foreach (var b in d.bonuses) sb.Append("   ").Append(b).Append('\n');
                if (d.requirements != null)
                    foreach (var r in d.requirements)
                        if (hero == null || !hero.Stats.Meets(r))
                            sb.Append("   <color=#E07060>Requires ").Append(r.minimum).Append(' ').Append(StatInfo.Label(r.stat)).Append(hero != null ? "  (you have " + Mathf.FloorToInt(hero.Stats.Get(r.stat)) + ")" : "").Append("</color>\n");
            }
            sb.Append("\n<color=#C9BFA8>The whole kit: armor ").Append(armour.ToString("0.#")).Append("</color>");
            return sb.ToString();
        }

        void Heading(RectTransform content, string text, float y)
        {
            var t = UIFactory.Text("Heading", content, text, 17, MenuStyle.Gold, TextAnchor.MiddleLeft);
            t.fontStyle = FontStyle.Bold;
            UIFactory.TopLeft(t.rectTransform, 4f, y, 720f, 24f);
        }

        Button Pick(RectTransform content, string label, float x, float y, float w, System.Action click)
        {
            var b = UIFactory.Button("Pick", content, label, 16, click);
            UIFactory.TopLeft((RectTransform)b.transform, x, y, w, 34f);
            return b;
        }

        void ToggleBook(int k)
        {
            if (books.Contains(k)) books.Remove(k);
            else if (books.Count < 2) books.Add(k);
            else { note.text = "Two books, no more. Put one back first."; return; }
            Refresh();
        }

        protected override void Refresh()
        {
            if (confirm == null) return;
            for (int i = 0; i < bookButtons.Count; i++) Mark(bookButtons[i], books.Contains(i));
            for (int i = 0; i < weaponButtons.Count; i++) Mark(weaponButtons[i], weapon == i);
            for (int i = 0; i < outfitButtons.Count; i++) Mark(outfitButtons[i], outfit == i);
            bool ready = books.Count == 2 && weapon >= 0 && outfit >= 0;
            confirm.interactable = ready;
            if (note != null && ready) note.text = "Sure? Once you take them, that's your pick.";
            else if (note != null && note.text.StartsWith("Sure")) note.text = "";
        }

        static void Mark(Button b, bool on)
        {
            var inner = b.transform.Find("Edge/Inner");
            if (inner != null && inner.TryGetComponent(out Image img)) img.color = on ? new Color(0.28f, 0.22f, 0.1f) : UIFactory.ButtonColor;
        }

        void Confirm()
        {
            var hero = Hero.Current;
            var inv = hero != null ? hero.GetComponent<HeroInventory>() : null;
            if (inv == null || !(books.Count == 2 && weapon >= 0 && outfit >= 0)) return;
            var take = new List<ItemInstance>();
            foreach (int k in books) { var d = Def(Books[k]); if (d != null) take.Add(new ItemInstance(d, 1)); }
            { var d = Def(Weapons[weapon]); if (d != null) take.Add(new ItemInstance(d, 1)); }
            foreach (var id in Outfits[outfit]) { var d = Def(id); if (d != null) take.Add(new ItemInstance(d, 1)); }
            foreach (var (id, n) in Supplies) { var d = Def(id); if (d != null) take.Add(new ItemInstance(d, n)); }
            var pack = Def(Pack);
            int free = 0; for (int i = 0; i < inv.Bag.Capacity; i++) if (inv.Bag[i] == null) free++;
            bool packOn = pack != null && (inv.WornBag(0) == null || inv.WornBag(1) == null);
            if (packOn) free += pack.bagSlots; else if (pack != null) take.Add(new ItemInstance(pack, 1));
            if (free < take.Count) { note.text = "Your bag can't hold it all: " + take.Count + " places needed, " + free + " free. Drop or stow something first."; return; }
            if (packOn) inv.WearBagNow(pack);
            foreach (var it in take) inv.Add(it);
            Wildwood.HamletStory.GearChosen();
            Audio.AudioDirector.Play(Audio.SfxKind.Pickup, 0.8f);
            UIMessageEvent.Show("You pack it all into a soldier's pack from the stores: two spellbooks, a weapon, a set of clothes, bread, meat and water. Go and tell Maren you're ready.", new Color(0.85f, 0.9f, 0.75f));
            Close();
        }
    }
}
