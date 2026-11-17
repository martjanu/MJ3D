using System.Collections;
using Ashvale.Core;
using Ashvale.Interaction;
using Ashvale.Player;
using UnityEngine;

namespace Ashvale.Mountain
{
    /// <summary>
    /// A clump of the mine's glowing mushrooms (Chapter VIII; the user, 2026-11-17, standing by them: "can I dig these
    /// with the iron pickaxe?"; asked: they're picked by hand): a click and he kneels and picks the caps, a few
    /// <see cref="Item"/> each, and the clump goes dark. Like the veins, a picked clump stays picked for the visit (the
    /// mine grows back as its creatures do). Put on the fungus of the mine's grottos by <see cref="MineFeatures"/>.
    /// </summary>
    public class GlowcapPatch : MonoBehaviour, IInteractable
    {
        public const string Item = "item_c8_glowcap";
        public int amount = 2;
        bool picked, picking;

        public float InteractRange => 2.2f;
        public Vector3 InteractPoint => transform.position;
        public bool CanInteract => !picked && !picking;

        /// <summary>Make a clump of fungus pickable: something to click, and this.</summary>
        public static void Make(GameObject fungus, int amount)
        {
            if (fungus == null || fungus.GetComponent<GlowcapPatch>() != null) return;
            fungus.layer = LayerMask.NameToLayer("Interactable");
            var col = fungus.AddComponent<SphereCollider>(); col.radius = 0.7f; col.center = Vector3.up * 0.4f; col.isTrigger = false;
            fungus.AddComponent<GlowcapPatch>().amount = amount;
        }

        public void Interact(Hero hero)
        {
            if (!CanInteract) return;
            StartCoroutine(Pick(hero));
        }

        IEnumerator Pick(Hero hero)
        {
            picking = true;
            hero.Movement.Stop(); hero.Movement.AcceptInput = false;
            if (hero.TryGetComponent(out CharacterAnimator anim)) anim.Interact();
            Audio.AudioDirector.Play(Audio.SfxKind.Gather, 0.6f, 1.2f, transform.position);
            yield return new WaitForSeconds(1.1f);
            hero.Movement.AcceptInput = hero.IsAlive;
            picking = false;
            if (!Services.TryGet(out Items.GameDatabase db)) yield break;
            var def = db.FindItem(Item);
            var inv = hero.GetComponent<HeroInventory>();
            if (def == null || inv == null) yield break;
            if (inv.Add(new Items.ItemInstance(def, amount)) <= 0) { UIMessageEvent.Show("No room in your bags."); yield break; }
            picked = true;
            UIMessageEvent.Show("You pick " + amount + "× " + def.displayName + ". Your fingers glow faintly for a while.", new Color(0.6f, 0.9f, 1f));
            foreach (var r in GetComponentsInChildren<Renderer>()) r.enabled = false;
            foreach (var l in GetComponentsInChildren<Light>()) l.enabled = false;
        }
    }
}
