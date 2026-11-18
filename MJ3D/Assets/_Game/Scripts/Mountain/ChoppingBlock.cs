using System.Collections;
using Ashvale.Core;
using Ashvale.Interaction;
using Ashvale.Player;
using UnityEngine;

namespace Ashvale.Mountain
{
    /// <summary>
    /// Emberfall's chopping block (Chapter VIII; the user, 2026-11-16: "the village must have one place to split
    /// firewood"): with a log in the pack he splits it here, a few strokes of the block's own axe, into
    /// <see cref="FirewoodPerLog"/> pieces of firewood. Two of them make a campfire (three sticks still do). One log a
    /// click; he goes on as long as he has logs and keeps clicking.
    /// </summary>
    public class ChoppingBlock : MonoBehaviour, IInteractable
    {
        public const int FirewoodPerLog = 6, Strokes = 3;

        bool busy;

        public float InteractRange => 2.4f;
        public Vector3 InteractPoint => transform.position;
        public bool CanInteract => !busy;

        public void Interact(Hero hero)
        {
            if (busy || !Services.TryGet(out Items.GameDatabase db)) return;
            var inv = hero.GetComponent<HeroInventory>();
            var log = db.FindItem(EmberfallCrafts.Log);
            if (inv == null || log == null) return;
            if (inv.CountOf(log) < 1) { UIMessageEvent.Show("The village's chopping block, scarred and split. Bring a log, and an axe in your hands, and you can split it for firewood."); return; }
            // with his own axe in his hands, or not at all (the user, 2026-11-18: "you can't split firewood without an axe in
            // your hands"; the block's own axe is gone)
            if (!FellableTree.HoldsAxe(hero)) { UIMessageEvent.Warn("You need an axe in your hands to split a log. (Felling axe: Odran makes one, Gerd sells one.)"); return; }
            if (hero.Stamina.Current < FellableTree.StrokeStamina) { UIMessageEvent.Show("Too winded to swing an axe. Catch your breath first."); return; }
            StartCoroutine(Split(hero, inv, db, log));
        }

        IEnumerator Split(Hero hero, HeroInventory inv, Items.GameDatabase db, Items.ItemDefinition log)
        {
            busy = true;
            hero.Movement.Stop();
            hero.Movement.AcceptInput = false;
            Vector3 face = transform.position - hero.transform.position; face.y = 0f;
            if (face.sqrMagnitude > 0.01f) hero.transform.rotation = Quaternion.LookRotation(face);
            var anim = hero.GetComponent<CharacterAnimator>();
            Vector3 top = transform.position + Vector3.up * 0.7f;
            for (int i = 0; i < Strokes; i++)
            {
                // every stroke costs breath (the user, 2026-11-16); out of it, he leans on the haft till it comes back
                if (hero.Stamina.Current < FellableTree.StrokeStamina)
                {
                    UIMessageEvent.Show("You lean on the axe and get your breath back.", new Color(0.85f, 0.8f, 0.7f));
                    while (hero != null && hero.IsAlive && hero.Stamina.Current < FellableTree.StrokeStamina) yield return null;
                    if (hero == null || !hero.IsAlive) { busy = false; yield break; }
                }
                hero.Stamina.Spend(FellableTree.StrokeStamina);
                if (anim != null) anim.Swing();
                yield return new WaitForSeconds(CharacterAnimator.ChopLands);
                if (hero == null || !hero.IsAlive) { busy = false; yield break; }
                Audio.AudioDirector.Play(Audio.SfxKind.WoodChop, 0.85f, Random.Range(1.05f, 1.25f), transform.position);
                // his axe wears at every stroke, as at a tree; if it breaks, the log stays whole
                if (hero.TryGetComponent(out HeroInventory worn)) { worn.OnWeaponHit(); if (!FellableTree.HoldsAxe(hero)) { UIMessageEvent.Warn("The axe's haft splits in your hands. The log's still whole."); hero.Movement.AcceptInput = hero.IsAlive; busy = false; yield break; } }
                if (i == Strokes - 1) Audio.AudioDirector.Play(Audio.SfxKind.WoodSnap, 0.6f, 0.9f, transform.position);   // it splits
                VFX.SpellVfx.Burst(top, 0.3f, new Color(0.9f, 0.78f, 0.52f));
                yield return new WaitForSeconds(CharacterAnimator.ChopSeconds - CharacterAnimator.ChopLands);
            }
            hero.Movement.AcceptInput = hero.IsAlive;
            busy = false;
            var wood = db.FindItem(EmberfallCrafts.Firewood);
            if (wood == null || !inv.RemoveItems(log, 1)) yield break;
            int got = inv.Add(new Items.ItemInstance(wood, FirewoodPerLog));
            if (got <= 0) { inv.Add(new Items.ItemInstance(log, 1)); UIMessageEvent.Show("No room in your pack for the firewood."); yield break; }
            int left = inv.CountOf(log);
            UIMessageEvent.Show("The log splits into " + FirewoodPerLog + " pieces of firewood." + (left > 0 ? " (" + left + " more log" + (left > 1 ? "s" : "") + " to split.)" : ""), new Color(0.85f, 0.75f, 0.55f));
        }
    }
}
