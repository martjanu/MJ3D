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
    /// Something left behind in Saltreach — a sea chest, a pantry shelf, a crate on the quay, a lantern on a hook.
    /// Searching it once puts its contents in the bag (the rest at your feet if the bag is full); remembered by the
    /// story flag "stash_&lt;id&gt;" so it stays empty after loading.
    /// </summary>
    public class SaltStash : MonoBehaviour, IInteractable
    {
        public string id = "stash";
        public string label = "an old sea chest";
        public string[] itemIds = new string[0];
        public int[] counts = new int[0];
        [Tooltip("Shown on searching (optional).")]
        [TextArea] public string note;
        [Tooltip("Hidden once searched (a lantern on a hook, a rod by the door); chests stay.")]
        public bool vanish;
        public float range = 2.6f;

        public string Flag => "stash_" + id;
        public bool Searched => GameSession.Current != null && GameSession.Current.Flags.Has(Flag);
        public float InteractRange => range;
        public Vector3 InteractPoint => transform.position;
        public bool CanInteract => !Searched;

        void Start() { if (vanish && Searched) gameObject.SetActive(false); }

        public void Interact(Hero hero)
        {
            if (hero == null || Searched) return;
            var s = GameSession.Current;
            if (s == null || !Services.TryGet(out GameDatabase db)) return;
            var inv = hero.GetComponent<HeroInventory>();
            var names = new List<string>();
            var spill = new List<ItemInstance>();
            for (int i = 0; i < itemIds.Length; i++)
            {
                var def = db.FindItem(itemIds[i]);
                if (def == null) continue;
                int n = i < counts.Length ? Mathf.Max(1, counts[i]) : 1;
                var it = new ItemInstance(def, n);
                int added = inv != null ? inv.Bag.Add(it) : 0;
                if (added < n) spill.Add(new ItemInstance(def, n - added));
                names.Add(n > 1 ? n + " × " + def.displayName : def.displayName);
            }
            if (spill.Count > 0) DroppedPile.DropMany(hero.transform.position, "Found", spill);
            s.Flags.Set(Flag, true);
            Audio.AudioDirector.Play(Audio.SfxKind.Pickup, 0.8f, 0.95f);
            string found = names.Count > 0 ? "You search " + label + ": " + string.Join(", ", names.ToArray()) + "." : "You search " + label + ". Nothing.";
            UIMessageEvent.Show(found + (spill.Count > 0 ? " (Your bag is full — the rest is at your feet.)" : ""), new Color(0.85f, 0.8f, 0.65f));
            if (!string.IsNullOrEmpty(note)) UIMessageEvent.Show(note, new Color(0.75f, 0.85f, 0.95f));
            if (vanish) gameObject.SetActive(false);
        }
    }
}
