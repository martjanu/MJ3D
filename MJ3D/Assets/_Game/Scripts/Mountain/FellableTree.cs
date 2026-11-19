using System.Collections;
using Ashvale.Core;
using Ashvale.Interaction;
using Ashvale.Player;
using UnityEngine;

namespace Ashvale.Mountain
{
    /// <summary>
    /// A tree of the Greyspine he can fell (Chapter VIII; the user, 2026-11-16: "someone can make an axe, and you must be
    /// able to cut trees and get wood"). With the felling axe in his hands: a few strokes, the trunk creaks, leans and
    /// comes down away from him, and where it stood are a stump (Resources/Mountain/TreeStump) and its logs
    /// (<see cref="LogPickup"/>, two or three, 30 kg each: carried to Emberfall's <see cref="ChoppingBlock"/> they're split into
    /// firewood). The tree in the scene is static (batched), so the one that falls is a copy of its model
    /// (<see cref="model"/>). A felled tree never grows back: only its stump stands there, in this save for good (the user,
    /// 2026-11-19), and the logs lying by it go once the logs are taken out of the pile.
    /// </summary>
    public class FellableTree : MonoBehaviour, IInteractable
    {
        /// <summary>The tree's own model (the kit's FBX), to stand in for it while it falls.</summary>
        public GameObject model;
        [Range(1, 3)] public int logs = 2;
        public int strokes = 5;
        /// <summary>How tall it is, for the crash at its top's landing place.</summary>
        public float height = 6f;

        const string StumpPath = "Mountain/TreeStump", LogPath = "Mountain/LogPickup";
        const float FallSeconds = 1.9f;
        /// <summary>Stamina a stroke of the axe costs (felling, and splitting on the block): five strokes fell a tree.</summary>
        public const float StrokeStamina = 10f;
        /// <summary>Sticks off its limbs, into the pack as he limbs it (the user, 2026-11-17).</summary>
        public const int Sticks = 10;

        bool felled, busy;
        readonly System.Collections.Generic.List<GameObject> lying = new System.Collections.Generic.List<GameObject>();
        DroppedPile logPile;
        float nextLook;

        /// <summary>The save's mark for this tree once it's down (by where it stands: the trees are fixed in the scene).</summary>
        public string FelledFlag => FlagFor(transform.position);
        float StumpYaw => Mathf.Repeat(transform.position.x * 73.1f + transform.position.z * 37.7f, 360f);   // (the same every time)
        public const string FlagPrefix = "ch8_felled_";
        public static string FlagFor(Vector3 p) => FlagPrefix + Mathf.RoundToInt(p.x * 10f) + "_" + Mathf.RoundToInt(p.z * 10f);

        void Start()
        {
            if (!GreyspineStory.Has(FelledFlag)) return;
            // felled before: the stump alone
            felled = true;
            foreach (var r in GetComponentsInChildren<Renderer>()) r.enabled = false;
            foreach (var c in GetComponentsInChildren<Collider>()) c.enabled = false;
            Place(StumpPath, transform.position, Quaternion.Euler(0f, StumpYaw, 0f));
        }

        void Update()
        {
            // the logs lying by the stump go when the logs are taken out of the pile
            if (lying.Count == 0 || Time.time < nextLook) return;
            nextLook = Time.time + 0.5f;
            bool logsLeft = false;
            if (logPile != null && logPile.Container != null)
                foreach (var it in logPile.Container.Items) if (it != null && it.Definition != null && it.Definition.id == EmberfallCrafts.Log) { logsLeft = true; break; }
            if (logsLeft) return;
            foreach (var g in lying) if (g != null) Destroy(g);
            lying.Clear();
        }

        public float InteractRange => 2.2f;
        public Vector3 InteractPoint => transform.position;
        public bool CanInteract => !felled && !busy;

        /// <summary>The felling axe is in his hands.</summary>
        public static bool HoldsAxe(Hero hero)
        {
            var inv = hero != null ? hero.GetComponent<HeroInventory>() : null;
            var w = inv != null && inv.Gear != null ? inv.Gear.Weapon : null;
            return w != null && (w.Definition.id == EmberfallCrafts.FellingAxe || w.Definition.id == EmberfallCrafts.OldAxe);
        }

        public void Interact(Hero hero)
        {
            if (felled || busy) return;
            if (!HoldsAxe(hero)) { UIMessageEvent.Show("A sound trunk. With a felling axe in your hands it would come down. Odran, the smith in Emberfall, makes them."); return; }
            if (hero.Stamina.Current < StrokeStamina) { UIMessageEvent.Show("Too winded to swing an axe. Catch your breath first."); return; }
            StartCoroutine(Fell(hero));
        }

        IEnumerator Fell(Hero hero)
        {
            busy = true;
            hero.Movement.Stop();
            hero.Movement.AcceptInput = false;
            Vector3 away = transform.position - hero.transform.position; away.y = 0f;
            if (away.sqrMagnitude < 0.01f) away = hero.transform.forward;
            away.Normalize();
            hero.transform.rotation = Quaternion.LookRotation(away);
            var anim = hero.GetComponent<CharacterAnimator>();
            Vector3 cut = transform.position + Vector3.up * 0.6f - away * 0.25f;
            for (int i = 0; i < strokes; i++)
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
                yield return new WaitForSeconds(CharacterAnimator.ChopLands);   // the axe lands
                if (hero == null || !hero.IsAlive) { busy = false; yield break; }
                Audio.AudioDirector.Play(Audio.SfxKind.WoodChop, 0.85f, Random.Range(0.9f, 1.08f), transform.position);
                // the axe wears at every stroke; if it breaks, the tree stays up
                if (hero.TryGetComponent(out HeroInventory worn)) { worn.OnWeaponHit(); if (!HoldsAxe(hero)) { UIMessageEvent.Warn("The axe's haft splits in your hands. The tree still stands."); hero.Movement.AcceptInput = hero.IsAlive; busy = false; yield break; } }
                VFX.SpellVfx.Burst(cut, 0.35f, new Color(0.85f, 0.7f, 0.45f));   // chips
                // the strokes carry: whatever's near comes to look
                foreach (var e in AI.EnemyAI.All) if (e != null && !e.IsDead && (e.transform.position - transform.position).sqrMagnitude < 16f * 16f) e.Notice(false);
                yield return new WaitForSeconds(CharacterAnimator.ChopSeconds - CharacterAnimator.ChopLands);
            }
            felled = true;
            GreyspineStory.Mark(FelledFlag);   // never grows back
            hero.Movement.AcceptInput = hero.IsAlive;
            // the standing tree goes; a copy of it falls
            foreach (var r in GetComponentsInChildren<Renderer>()) r.enabled = false;
            foreach (var c in GetComponentsInChildren<Collider>()) c.enabled = false;
            Transform falling = null;
            if (model != null)
            {
                var copy = Instantiate(model, transform.position, transform.rotation);
                copy.transform.localScale = transform.lossyScale;
                foreach (var c in copy.GetComponentsInChildren<Collider>()) c.enabled = false;
                falling = copy.transform;
            }
            Audio.AudioDirector.Play(Audio.SfxKind.TreeCreak, 0.8f, 0.9f, transform.position);
            Vector3 axis = Vector3.Cross(Vector3.up, away);
            Quaternion from = transform.rotation;
            bool crashed = false;
            for (float t = 0f; t < FallSeconds; t += Time.deltaTime)
            {
                float k = t / FallSeconds;
                float angle = 86f * k * k * k;   // slow to lean, then all at once
                if (falling != null) falling.rotation = Quaternion.AngleAxis(angle, axis) * from;
                if (!crashed && k > 0.72f) { crashed = true; Audio.AudioDirector.Play(Audio.SfxKind.TreeFall, 1f, 1f, transform.position); }
                yield return null;
            }
            Vector3 top = transform.position + away * height * 0.7f;
            VFX.SpellVfx.Burst(top + Vector3.up * 0.4f, 1.6f, new Color(0.92f, 0.94f, 0.98f));   // snow and dust where the crown lands
            VFX.SpellVfx.Burst(transform.position + away * height * 0.35f + Vector3.up * 0.3f, 1.2f, new Color(0.92f, 0.94f, 0.98f));
            yield return new WaitForSeconds(0.9f);
            if (falling != null) Destroy(falling.gameObject);
            // what's left: the stump, and the trunk limbed into logs lying where it fell
            Place(StumpPath, transform.position, Quaternion.Euler(0f, StumpYaw, 0f));
            for (int i = 0; i < logs; i++)
            {
                Vector3 at = transform.position + away * (1.6f + i * 2.4f) + axis * Random.Range(-0.2f, 0.2f);   // end to end along the fall
                if (UnityEngine.AI.NavMesh.SamplePosition(at, out var hit, 3f, UnityEngine.AI.NavMesh.AllAreas)) at = hit.position;
                var log = Place(LogPath, at, Quaternion.LookRotation(axis) * Quaternion.Euler(0f, Random.Range(-12f, 12f), 0f));
                // (only to look at now: the logs themselves are in the pile, 2026-11-18)
                if (log != null) { foreach (var lp in log.GetComponentsInChildren<LogPickup>()) Destroy(lp); foreach (var c in log.GetComponentsInChildren<Collider>()) Destroy(c); lying.Add(log); }
            }
            // the logs and its limbs' sticks are gathered up from a pile by the trunk, in the loot window (the user, 2026-11-18:
            // "a felled tree must have a loot window too, and you gather the logs"); they used to be picked up one log at a
            // time, and the sticks went straight into the pack
            if (Services.TryGet(out Items.GameDatabase db))
            {
                Vector3 pileAt = transform.position + away * 1.2f;
                var logDef = db.FindItem(EmberfallCrafts.Log); var stickDef = db.FindItem(StickPile.SticksItem);
                if (logDef != null)
                {
                    Interaction.DroppedPile.Drop(pileAt, away, new Items.ItemInstance(logDef, logs));
                    float best = float.MaxValue;   // the pile they went into (the nearest)
                    foreach (var p in DroppedPile.All) { if (p == null) continue; float d = (p.transform.position - pileAt).sqrMagnitude; if (d < best) { best = d; logPile = p; } }
                }
                if (stickDef != null) Interaction.DroppedPile.Drop(pileAt, away, new Items.ItemInstance(stickDef, Sticks));
            }
            UIMessageEvent.Show("The tree comes down. You limb it and cut it through: " + logs + (logs == 1 ? " log" : " logs") + " and " + Sticks + " sticks off its branches, by the trunk.", new Color(0.85f, 0.75f, 0.55f));
            busy = false;
        }

        GameObject Place(string path, Vector3 at, Quaternion rot)
        {
            var prefab = Resources.Load<GameObject>(path);
            if (prefab == null) return null;
            var go = Instantiate(prefab, at, rot, transform.parent);
            go.name = prefab.name;
            return go;
        }
    }
}
