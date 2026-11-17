using System.Collections;
using Ashvale.Core;
using Ashvale.Interaction;
using Ashvale.Player;
using UnityEngine;

namespace Ashvale.Mountain
{
    /// <summary>
    /// A piece of the old mine's woodwork he can smash with his bare hands for firewood (Chapter VIII; the user, 2026-11-18:
    /// "the dungeon's tables and other wooden decorations you can smash bare-handed and break, and you get firewood";
    /// asked: a few blows that cost stamina, the noise draws what's near, firewood by size into a pile, and it stays
    /// broken). Three blows, each a punch's worth of breath (<see cref="FellableTree.StrokeStamina"/>); the last splits it,
    /// it's gone, and its wood lies in a loot pile where it stood. Smashed pieces are kept per floor
    /// (<see cref="Dungeon.FloorDiff.smashedWood"/>), so they stay smashed for good. The roof timbers and the
    /// lift's cage too (the user, with a picture of them: "these too, if they're wooden").
    /// </summary>
    public class SmashableWood : MonoBehaviour, IInteractable
    {
        /// <summary>Firewood it gives.</summary>
        public int firewood = 1;
        /// <summary>Which floor it stands on, and its number there (set as it's placed; -1: not kept).</summary>
        [System.NonSerialized] public int floor = -1, key = -1;

        public const int Blows = 3;
        /// <summary>Numbers of the floor's random decorations start here (the story places' pieces count from 0).</summary>
        public const int DecorKeys = 100000;

        bool smashing, smashed;

        public float InteractRange => 2.2f;
        public Vector3 InteractPoint => transform.position;
        public bool CanInteract => !smashing && !smashed;

        /// <summary>Firewood the mine's woodwork gives, by its model's name (0: not wood, or not to be smashed).</summary>
        public static int YieldOf(string name)
        {
            if (string.IsNullOrEmpty(name)) return 0;
            if (name.Contains("MK_LiftCage")) return 3;   // (the timber frames and the lift's cage too, the user 2026-11-18: "these too, if wooden")
            if (name.Contains("GK_MineSupport")) return 2;
            if (name.Contains("GuardTable") || name.Contains("KitchenTable") || name.Contains("GK_Bunk") || name.Contains("GK_MineCart") || name.Contains("MK_Scaffold")) return 2;
            if (name.Contains("GK_Crates") || name.Contains("ChargeCrates") || name.Contains("PK_Boxes") || name.Contains("GK_Bench") || name.Contains("MK_Trough")) return 1;
            return 0;
        }

        /// <summary>Make a piece smashable (something to click, and this), unless it isn't woodwork. Returns it, or null.</summary>
        public static SmashableWood Make(GameObject piece, int floor, int key)
        {
            int wood = piece != null ? YieldOf(piece.name) : 0;
            if (wood <= 0 || piece.GetComponent<SmashableWood>() != null) return null;
            var rs = piece.GetComponentsInChildren<Renderer>();
            if (rs.Length == 0) return null;
            var b = rs[0].bounds; foreach (var r in rs) b.Encapsulate(r.bounds);
            piece.layer = LayerMask.NameToLayer("Interactable");
            var col = piece.AddComponent<BoxCollider>();
            var s = piece.transform.lossyScale;
            col.center = piece.transform.InverseTransformPoint(b.center);
            // (a box around what it shows, in its own turned frame: wide enough to click, no matter the yaw)
            float side = Mathf.Max(b.size.x, b.size.z);
            col.size = new Vector3(side / Mathf.Max(0.01f, Mathf.Abs(s.x)), Mathf.Max(0.5f, b.size.y) / Mathf.Max(0.01f, Mathf.Abs(s.y)), side / Mathf.Max(0.01f, Mathf.Abs(s.z))) * 0.85f;
            VeinHover.Ensure();
            var sw = piece.AddComponent<SmashableWood>();
            sw.firewood = wood; sw.floor = floor; sw.key = key;
            return sw;
        }

        /// <summary>The hover label (<see cref="VeinHover"/>).</summary>
        public string Label() => "<b>Old woodwork</b>" + (char)10 + "Smash it with your fists: " + firewood + (firewood == 1 ? " piece" : " pieces") + " of firewood.";

        /// <summary>Smashed already on this floor (kept in the save).</summary>
        public static bool WasSmashed(int floor, int key)
        {
            var dm = Dungeon.DungeonManager.Current;
            return dm != null && dm.State != null && floor > 0 && dm.State.Floor(floor).smashedWood.Contains(key);
        }

        public void Interact(Hero hero)
        {
            if (!CanInteract) return;
            if (hero.Stamina.Current < FellableTree.StrokeStamina) { UIMessageEvent.Show("Too winded to break anything. Catch your breath first."); return; }
            StartCoroutine(Smash(hero));
        }

        IEnumerator Smash(Hero hero)
        {
            smashing = true;
            hero.Movement.Stop();
            hero.Movement.AcceptInput = false;
            Vector3 to = transform.position - hero.transform.position; to.y = 0f;
            if (to.sqrMagnitude > 0.01f) hero.transform.rotation = Quaternion.LookRotation(to.normalized);
            var anim = hero.GetComponent<CharacterAnimator>();
            for (int i = 0; i < Blows; i++)
            {
                if (hero.Stamina.Current < FellableTree.StrokeStamina)
                {
                    UIMessageEvent.Show("You stop to get your breath back.", new Color(0.85f, 0.8f, 0.7f));
                    while (hero != null && hero.IsAlive && hero.Stamina.Current < FellableTree.StrokeStamina) yield return null;
                    if (hero == null || !hero.IsAlive) { smashing = false; yield break; }
                }
                hero.Stamina.Spend(FellableTree.StrokeStamina);
                if (anim != null) anim.Strike();
                yield return new WaitForSeconds(0.35f);   // the blow lands
                if (hero == null || !hero.IsAlive) { smashing = false; yield break; }
                bool last = i == Blows - 1;
                Audio.AudioDirector.Play(last ? Audio.SfxKind.WoodSnap : Audio.SfxKind.WoodChop, last ? 1f : 0.7f, Random.Range(last ? 0.8f : 1.1f, last ? 0.95f : 1.3f), transform.position);
                VFX.SpellVfx.Burst(transform.position + Vector3.up * 0.6f, last ? 0.9f : 0.35f, new Color(0.7f, 0.55f, 0.35f));   // splinters
                // the racket carries: whatever's near comes to look
                foreach (var e in AI.EnemyAI.All) if (e != null && !e.IsDead && (e.transform.position - transform.position).sqrMagnitude < 16f * 16f) e.Notice(false);
                yield return new WaitForSeconds(0.45f);
            }
            hero.Movement.AcceptInput = hero.IsAlive;
            Break();
            Vector3 away = transform.position - hero.transform.position; away.y = 0f;
            if (Services.TryGet(out Items.GameDatabase db))
            {
                var def = db.FindItem(EmberfallCrafts.Firewood);
                if (def != null) DroppedPile.Drop(hero.transform.position + (away.sqrMagnitude > 0.01f ? away.normalized : hero.transform.forward) * 0.8f, away.sqrMagnitude > 0.01f ? away.normalized : hero.transform.forward, new Items.ItemInstance(def, firewood));
            }
            UIMessageEvent.Show("It splits apart under your fists: " + firewood + (firewood == 1 ? " piece" : " pieces") + " of firewood.", new Color(0.85f, 0.75f, 0.55f));
            smashing = false;
        }

        /// <summary>Gone for good: out of sight, out of the way, and remembered on this floor.</summary>
        void Break()
        {
            smashed = true;
            var dm = Dungeon.DungeonManager.Current;
            if (dm != null && dm.State != null && floor > 0 && key >= 0) dm.State.Floor(floor).smashedWood.Add(key);
            gameObject.SetActive(false);
        }
    }
}
