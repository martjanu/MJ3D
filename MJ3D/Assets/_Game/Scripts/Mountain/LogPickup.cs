using Ashvale.Core;
using Ashvale.Interaction;
using Ashvale.Player;
using UnityEngine;

namespace Ashvale.Mountain
{
    /// <summary>A log lying where a tree was felled (Chapter VIII, <see cref="FellableTree"/>): picked up into the pack
    /// (30 kg: one is a load), to be carried to Emberfall's chopping block. Gone once taken.</summary>
    public class LogPickup : MonoBehaviour, IInteractable
    {
        public float InteractRange => 2.4f;
        public Vector3 InteractPoint => transform.position;
        public bool CanInteract => true;

        public void Interact(Hero hero)
        {
            if (!Services.TryGet(out Items.GameDatabase db)) return;
            var def = db.FindItem(EmberfallCrafts.Log);
            var inv = hero.GetComponent<HeroInventory>();
            if (def == null || inv == null) return;
            if (inv.Add(new Items.ItemInstance(def, 1)) <= 0) { UIMessageEvent.Show("No room in your pack for a log."); return; }
            UIMessageEvent.Show("You heave the log onto your shoulder. It's heavy. Emberfall has a block to split it on.", new Color(0.85f, 0.75f, 0.55f));
            Audio.AudioDirector.Play(Audio.SfxKind.WoodSnap, 0.5f, 0.7f);
            Destroy(gameObject);
        }
    }
}
