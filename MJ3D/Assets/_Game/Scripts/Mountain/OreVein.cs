using System.Collections;
using Ashvale.Core;
using Ashvale.Interaction;
using Ashvale.Player;
using UnityEngine;

namespace Ashvale.Mountain
{
    /// <summary>
    /// A vein in the mine's wall (Chapter VIII): dig it with a pickaxe in your hands — a few strikes, chips flying, the
    /// ring of iron on stone — and it gives its ore. A stone pick cuts iron and glowstone; silver and the crystal's shards
    /// need an iron one. A glowstone vein lights the tunnel round it until it's dug out. Dug veins stay dug for the visit.
    /// </summary>
    public class OreVein : MonoBehaviour, IInteractable
    {
        public string ore = EmberfallCrafts.IronOre;
        /// <summary>1 = a stone pick will do, 2 = needs an iron pick.</summary>
        public int tier = 1;
        public int amount = 2;
        public int strikes = 3;

        bool dug, digging;

        public float InteractRange => 2.4f;
        public Vector3 InteractPoint => transform.position;
        public bool CanInteract => !dug && !digging;

        static int PickTier(Hero hero)
        {
            var inv = hero.GetComponent<HeroInventory>();
            var w = inv != null && inv.Gear != null ? inv.Gear.Weapon : null;
            if (w == null) return 0;
            if (w.Definition.id == EmberfallCrafts.IronPickaxe) return 2;
            if (w.Definition.id == EmberfallCrafts.StonePickaxe) return 1;
            return 0;
        }

        public void Interact(Hero hero)
        {
            if (dug || digging) return;
            int have = PickTier(hero);
            if (have == 0) { UIMessageEvent.Show("You'll need a pickaxe in your hands to dig this out."); return; }
            if (have < tier) { UIMessageEvent.Show("Your stone pick just bounces off. This needs an iron one."); Audio.AudioDirector.Play(Audio.SfxKind.HitPhysical, 0.5f, 1.6f, transform.position); return; }
            StartCoroutine(Dig(hero));
        }

        IEnumerator Dig(Hero hero)
        {
            digging = true;
            hero.Movement.Stop();
            hero.Movement.AcceptInput = false;
            var face = transform.position - hero.transform.position; face.y = 0f;
            if (face.sqrMagnitude > 0.01f) hero.transform.rotation = Quaternion.LookRotation(face);
            var anim = hero.GetComponent<CharacterAnimator>();
            for (int i = 0; i < strikes; i++)
            {
                if (anim != null) anim.Swing();   // the pick comes over (he stood still and the ore rang: 2026-11-16)
                yield return new WaitForSeconds(CharacterAnimator.ChopLands);
                if (hero == null || !hero.IsAlive) { digging = false; yield break; }
                Audio.AudioDirector.Play(Audio.SfxKind.HitPhysical, 0.7f, Random.Range(1.5f, 1.8f), transform.position);   // iron on stone
                VFX.SpellVfx.Burst(transform.position + Vector3.up * 0.6f, 0.5f, new Color(0.6f, 0.58f, 0.55f));
                // the pick wears at every stroke; if it breaks, the vein keeps its ore
                if (hero.TryGetComponent(out HeroInventory worn)) { worn.OnWeaponHit(); if (PickTier(hero) == 0) { UIMessageEvent.Warn("The pick breaks on the rock."); hero.Movement.AcceptInput = hero.IsAlive; digging = false; yield break; } }
                // the ringing carries down the tunnels: whatever's near comes to look
                foreach (var e in AI.EnemyAI.All) if (e != null && !e.IsDead && (e.transform.position - transform.position).sqrMagnitude < 14f * 14f) e.Notice(false);
                yield return new WaitForSeconds(CharacterAnimator.ChopSeconds - CharacterAnimator.ChopLands);   // the stroke ends before the next
            }
            hero.Movement.AcceptInput = hero.IsAlive;
            digging = false;
            if (!Services.TryGet(out Items.GameDatabase db)) yield break;
            var def = db.FindItem(ore);
            var inv = hero.GetComponent<HeroInventory>();
            if (def == null || inv == null) yield break;
            if (inv.Add(new Items.ItemInstance(def, amount)) <= 0) { UIMessageEvent.Show("No room in your bags."); yield break; }
            dug = true;
            UIMessageEvent.Show("You break out " + amount + "× " + def.displayName + ".", new Color(0.85f, 0.85f, 0.75f));
            foreach (var r in GetComponentsInChildren<Renderer>()) r.enabled = false;
            foreach (var l in GetComponentsInChildren<Light>()) l.enabled = false;
        }
    }
}
