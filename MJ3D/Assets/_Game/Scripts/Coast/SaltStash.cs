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

        public const string RodId = "item_fishing_rod", LanternId = "item_storm_lantern";

        /// <summary>
        /// The few things nobody gets far without in Saltreach. Every first look into something counts; while the hero
        /// has no fishing rod, the n-th search finds one with chance n/10 (the 10th is certain), and a storm lantern
        /// the same way by the 8th. So wherever you start searching, the first quest can always be done.
        /// </summary>
        void Lifeline(Hero hero, Dialogue.StoryFlags f)
        {
            if (f == null || box == null || f.Has(Flag + "_o")) return;
            f.Set(Flag + "_o", true);
            int n = 0;
            foreach (var x in f.ToList()) if (x.StartsWith("stash_") && x.EndsWith("_o")) n++;
            var inv = hero.GetComponent<HeroInventory>();
            if (inv == null || !Services.TryGet(out GameDatabase db)) return;
            if (!inv.HasFishingRod() && !Holds(RodId) && Random.value < n / 10f) Give(db, RodId);
            if (!Owns(inv, LanternId) && !Holds(LanternId) && Random.value < n / 8f) Give(db, LanternId);
        }

        bool Holds(string itemId) { foreach (var it in box.Items) if (it.Definition.id == itemId) return true; return false; }

        static bool Owns(HeroInventory inv, string itemId) { foreach (var it in inv.AllItems()) if (it.Definition.id == itemId) return true; return false; }

        void Give(GameDatabase db, string itemId)
        {
            var def = db.FindItem(itemId);
            if (def != null) box.AddItem(new ItemInstance(def, 1));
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
