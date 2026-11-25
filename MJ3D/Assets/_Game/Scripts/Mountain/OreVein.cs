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
        /// <summary>The chance a violet crystal vein lets out gas when it's dug, and how long the gas hangs there (real seconds).</summary>
        public const float CrystalGasChance = 0.25f, CrystalGasSeconds = 600f;
        public int amount = 2;
        public int strikes = 3;
        /// <summary>Which floor's vein this is, and its place in that floor's list (set as it's placed; -1: not tracked).</summary>
        [System.NonSerialized] public int floor = -1, index = -1;
        /// <summary>A story flag kept once it's dug, so it stays dug for good (the caves' crystals; empty: not kept).</summary>
        public string persistId = "";
        /// <summary>What shows once it's dug (the caves' crystal: broken, dull stumps); null: it's simply gone.</summary>
        public GameObject dugModel;

        bool dug, digging;
        ParticleSystem glints;

        /// <summary>The colour its glints catch the light in, by its ore.</summary>
        public static Color GlintColor(string ore) =>
            ore == EmberfallCrafts.SilverOre ? new Color(0.9f, 0.95f, 1f) : ore == EmberfallCrafts.CrystalShard ? new Color(0.8f, 0.5f, 1f)
            : ore == EmberfallCrafts.Glowstone ? new Color(0.6f, 0.9f, 1f) : new Color(1f, 0.62f, 0.35f);

        /// <summary>What the hover label says (its name, and what digs it).</summary>
        public string Label()
        {
            string name = "Ore";
            if (Core.Services.TryGet(out Items.GameDatabase db)) { var d = db.FindItem(ore); if (d != null) name = d.displayName; }
            return "<b>" + name + " vein</b>\n" + (tier >= 2 ? "Dig it with an iron pickaxe in your hands." : "Dig it with a pickaxe in your hands.");
        }

        /// <summary>
        /// Glints on the rock (the user, 2026-11-17: "the ores must plainly show they can be mined"): small sparks of the
        /// ore's colour wink on and off over it till it's dug; and the label under the mouse (<see cref="VeinHover"/>).
        /// </summary>
        void Start()
        {
            VeinHover.Ensure();
            if (!string.IsNullOrEmpty(persistId) && GreyspineStory.Has(persistId)) { dug = true; ShowDug(); }
            var go = new GameObject("Glints"); go.transform.SetParent(transform, false); go.transform.localPosition = new Vector3(0f, 0.6f, 0f);
            glints = go.AddComponent<ParticleSystem>();
            glints.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var m = glints.main; m.loop = true; m.startLifetime = new ParticleSystem.MinMaxCurve(0.35f, 0.7f); m.startSpeed = 0f;
            m.startSize = new ParticleSystem.MinMaxCurve(0.14f, 0.26f); m.maxParticles = 40; m.simulationSpace = ParticleSystemSimulationSpace.Local;
            m.startColor = GlintColor(ore);
            var em = glints.emission; em.rateOverTime = 10f;
            var sh = glints.shape; sh.shapeType = ParticleSystemShapeType.Sphere; sh.radius = 0.55f; sh.radiusThickness = 0.15f;
            var col = glints.colorOverLifetime; col.enabled = true;
            var g = new Gradient();
            g.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                      new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.3f), new GradientAlphaKey(0f, 1f) });
            col.color = g;
            var r = go.GetComponent<ParticleSystemRenderer>(); r.sharedMaterial = VFX.VfxAssets.Mat(VFX.VfxAssets.Spark, VFX.VfxBlend.Additive, 3.5f);
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            if (!dug) glints.Play();
        }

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
            // the ore falls at his feet, to be gathered up like any loot (the user, 2026-11-17)
            Interaction.DroppedPile.Drop(hero.transform.position, hero.transform.forward, new Items.ItemInstance(def, amount));
            dug = true;
            if (!string.IsNullOrEmpty(persistId)) GreyspineStory.Mark(persistId);
            var dmState = Dungeon.DungeonManager.Current != null ? Dungeon.DungeonManager.Current.State : null;
            if (dmState != null && floor > 0 && index >= 0) dmState.Floor(floor).dugVeins.Add(index);   // (for good)
            UIMessageEvent.Show(amount + "× " + def.displayName + " breaks out of the rock and falls at your feet.", new Color(0.85f, 0.85f, 0.75f));
            // violet crystal sits in pockets of bad air (the user, 2026-11-18: "digging violet crystal, there can be a gas
            // trap: gas in that place for 10 minutes, and the crystal falls out, I can pick it up; but not the first two on
            // level 2 by the way in"; asked: 1 in 4, ten real minutes)
            if (ore == EmberfallCrafts.CrystalShard && !MineFeatures.IsEarlyCrystal(floor, index) && Random.value < CrystalGasChance)
            {
                var gas = new GameObject("Crystal Gas");
                // out on the walkable ground in front of the vein, not in the rock it was cut from (2026-11-19)
                Vector3 at = transform.position;
                if (UnityEngine.AI.NavMesh.SamplePosition(at, out var ground, 4f, UnityEngine.AI.NavMesh.AllAreas)) at = ground.position + (ground.position - transform.position).normalized * 1.5f;
                if (UnityEngine.AI.NavMesh.SamplePosition(at, out var g2, 2f, UnityEngine.AI.NavMesh.AllAreas)) at = g2.position;
                gas.transform.position = at;
                if (Dungeon.DungeonManager.Current != null) gas.transform.SetParent(Dungeon.DungeonManager.Current.transform, true);
                gas.AddComponent<GasPocket>();
                Destroy(gas, CrystalGasSeconds);
                Audio.AudioDirector.Play(Audio.SfxKind.TrapGas, 1f, 0.8f, transform.position);
                UIMessageEvent.Warn("The crystal cracks free and gas hisses out of the pocket behind it! Get clear: it will hang here a long while.");
            }
            ShowDug();
        }

        /// <summary>Dug out: the ore is gone, its light with it (the caves' crystal: "once mined it doesn't glow", the user
        /// 2026-11-24), and the broken rock left behind if it has one.</summary>
        void ShowDug()
        {
            foreach (var r in GetComponentsInChildren<Renderer>()) if (dugModel == null || !r.transform.IsChildOf(dugModel.transform)) r.enabled = false;
            foreach (var l in GetComponentsInChildren<Light>()) l.enabled = false;
            if (dugModel != null) dugModel.SetActive(true);
            if (TryGetComponent(out CrystalAura aura)) aura.GoOut();   // its warmth goes with it (the user, 2026-11-24)
            if (glints != null) glints.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        }
    }
}
