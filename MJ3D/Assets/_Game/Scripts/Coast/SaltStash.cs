using System.Collections.Generic;
using Ashvale.Core;
using Ashvale.Interaction;
using Ashvale.Items;
using Ashvale.Player;
using Ashvale.World;
using UnityEngine;

namespace Ashvale.Coast
{
    /// <summary>
    /// Something left behind in Saltreach — a sea chest, a pantry, a wardrobe, a desk drawer. Clicking it opens the
    /// loot window (like a body: take items one by one or "Take all"). What has been taken is remembered in story
    /// flags ("stash_&lt;id&gt;_&lt;n&gt;", gold "stash_&lt;id&gt;_g", all of it "stash_&lt;id&gt;"), so it stays taken after loading.
    /// </summary>
    public class SaltStash : MonoBehaviour, IInteractable
    {
        public string id = "stash";
        public string label = "an old sea chest";
        public string[] itemIds = new string[0];
        public int[] counts = new int[0];
        public int gold;
        [Tooltip("Shown the first time it is opened (optional).")]
        [TextArea] public string note;
        [Tooltip("Hidden once emptied (a lantern on a hook, a rod by the door); furniture stays.")]
        public bool vanish;
        public float range = 2.6f;

        Corpse box;
        readonly Dictionary<ItemInstance, int> entry = new Dictionary<ItemInstance, int>();

        public string Flag => "stash_" + id;
        static Dialogue.StoryFlags Flags => GameSession.Current != null ? GameSession.Current.Flags : null;
        public bool Searched => Flags != null && Flags.Has(Flag);
        public float InteractRange => range;
        public Vector3 InteractPoint => transform.position;
        public bool CanInteract => !Searched;

        void Start()
        {
            if (Searched) { if (vanish) gameObject.SetActive(false); return; }
            Fill();
        }

        void Fill()
        {
            if (box != null) return;
            box = gameObject.AddComponent<Corpse>();
            box.IsContainer = true;
            box.SetTitle(Capital(label));
            var f = Flags;
            Services.TryGet(out GameDatabase db);
            for (int i = 0; i < itemIds.Length; i++)
            {
                if (f != null && f.Has(Flag + "_" + i)) continue;
                var def = db != null ? db.FindItem(itemIds[i]) : null;
                if (def == null) continue;
                var it = new ItemInstance(def, i < counts.Length ? Mathf.Max(1, counts[i]) : 1);
                entry[it] = i;
                box.AddItem(it);
            }
            if (gold > 0 && (f == null || !f.Has(Flag + "_g"))) box.SetGold(gold);
            box.Changed += Remember;
        }

        static string Capital(string s) => string.IsNullOrEmpty(s) ? s : char.ToUpperInvariant(s[0]) + s.Substring(1);

        /// <summary>After every take: mark what has gone; all gone = searched.</summary>
        void Remember()
        {
            var f = Flags;
            if (f == null || box == null) return;
            var left = new HashSet<ItemInstance>(box.Items);
            foreach (var kv in entry) if (!left.Contains(kv.Key)) f.Set(Flag + "_" + kv.Value, true);
            if (gold > 0 && box.Gold <= 0) f.Set(Flag + "_g", true);
            if (box.IsEmpty)
            {
                f.Set(Flag, true);
                if (vanish) Invoke(nameof(Hide), 0.3f);
            }
        }

        void Hide() => gameObject.SetActive(false);

        public const string RodId = "item_fishing_rod", LanternId = "item_storm_lantern", SkinId = "item_refill_waterskin";

        /// <summary>
        /// The few things nobody gets far without in Saltreach. Every first look into something counts: the 10th
        /// search always turns up a fishing rod and the 20th a storm lantern (the 5th a sailor's waterskin) (later ones too, until the hero owns one),
        /// so wherever you start searching, the first quest can always be done.
        /// </summary>
        public const int SkinAt = 5, RodAt = 10, LanternAt = 20;

        void Lifeline(Hero hero, Dialogue.StoryFlags f)
        {
            if (f == null || box == null || f.Has(Flag + "_o")) return;
            f.Set(Flag + "_o", true);
            int n = 0;
            foreach (var x in f.ToList()) if (x.StartsWith("stash_") && x.EndsWith("_o")) n++;
            var inv = hero.GetComponent<HeroInventory>();
            if (inv == null || !Services.TryGet(out GameDatabase db)) return;
            if (n >= SkinAt && !Owns(inv, SkinId) && !Waiting(SkinId)) Give(db, SkinId);
            if (n >= RodAt && !inv.HasFishingRod() && !Waiting(RodId)) Give(db, RodId);
            if (n >= LanternAt && !Owns(inv, LanternId) && !Waiting(LanternId)) Give(db, LanternId);
        }

        /// <summary>One already lies in a searched chest, not taken yet (go back for it): don't hand out another.</summary>
        static bool Waiting(string itemId)
        {
            var f = Flags;
            foreach (var st in FindObjectsByType<SaltStash>(FindObjectsSortMode.None))
                if (st.box != null && f != null && f.Has(st.Flag + "_o") && st.Holds(itemId)) return true;   // only chests already opened
            return false;
        }

        bool Holds(string itemId) { foreach (var it in box.Items) if (it.Definition.id == itemId) return true; return false; }

        static bool Owns(HeroInventory inv, string itemId) { foreach (var it in inv.AllItems()) if (it.Definition.id == itemId) return true; return false; }

        void Give(GameDatabase db, string itemId)
        {
            var def = db.FindItem(itemId);
            if (def == null) return;
            var it = new ItemInstance(def, 1);
            if (def.refillable) it.Wear(it.MaxDurability);   // a waterskin turns up empty: fill it at the fountain
            box.AddItem(it);
        }

        public void Interact(Hero hero)
        {
            if (hero == null || Searched) return;
            Fill();
            var f = Flags;
            if (f != null && !string.IsNullOrEmpty(note) && !f.Has(Flag + "_seen"))
            {
                f.Set(Flag + "_seen", true);
                UIMessageEvent.Show(note, new Color(0.75f, 0.85f, 0.95f));
            }
            Lifeline(hero, f);
            Audio.AudioDirector.Play(Audio.SfxKind.DoorOpen, 0.5f, 1.3f);
            if (box.IsEmpty) { UIMessageEvent.Show("You search " + label + ". Nothing.", new Color(0.85f, 0.8f, 0.65f)); f?.Set(Flag, true); return; }
            box.Interact(hero);
        }
    }
}
