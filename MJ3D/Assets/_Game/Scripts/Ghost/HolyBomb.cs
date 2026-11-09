using System.Collections;
using System.Collections.Generic;
using Ashvale.AI;
using Ashvale.Audio;
using Ashvale.Combat;
using Ashvale.Core;
using Ashvale.Dungeon;
using Ashvale.Interaction;
using Ashvale.Items;
using Ashvale.Player;
using UnityEngine;

namespace Ashvale.Ghost
{
    /// <summary>
    /// A holy bomb (Chapter IV): a corked bottle of blessed brine with a salt-packed cloth wick, made by the survivor
    /// on deck from sea salt, lantern oil and sailcloth. Right-click it in the bag and it is set down where you stand
    /// as a mine. A ghost (anything with the Ghost tag, the silent patrols above all) that drifts over it sets it off:
    /// everything ghostly the burst reaches (a wide radius) is destroyed outright — and every other bomb lying close
    /// by is doused, so they must be spaced out. Nothing else is harmed. Pick it up again by clicking it.
    /// </summary>
    public class HolyBomb : MonoBehaviour, IInteractable
    {
        public const string ItemId = "item_holy_bomb", SaltId = "item_sea_salt", ClothId = "item_sailcloth", BottleId = "item_empty_bottle";
        /// <summary>Side quest "Salt and Sailcloth": Ezra tells you you'll need them (HintFlag), you ask the survivor
        /// (AskedFlag), he makes your first (MadeFlag) — and it hands itself in.</summary>
        public const string QuestId = "q_c4_holy_bombs", HintFlag = "c4_bomb_hint", AskedFlag = "c4_bomb_asked", MadeFlag = "c4_bomb_made";
        /// <summary>Radius: other bombs in it are doused. BlastRadius: every spirit the burst reaches is destroyed.</summary>
        public const float Radius = 2.6f, BlastRadius = 5.5f, Trigger = 1.1f;
        /// <summary>How close the great ghost must drift to set a bomb off (his own radius added to <see cref="Trigger"/>).</summary>
        public const float BossTrigger = 2.0f;
        /// <summary>One recipe at the crewmate's makes this many.</summary>
        public const int PerCraft = 3;
        public static readonly List<HolyBomb> All = new List<HolyBomb>();

        ItemDefinition def;
        Light glow;
        float born;
        bool spent;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => All.Clear();

        public float InteractRange => 1.6f;
        public Vector3 InteractPoint => transform.position;
        public bool CanInteract => !spent;

        /// <summary>Set one down at this spot (returns false if it couldn't find floor).</summary>
        public static bool Place(ItemDefinition d, Vector3 at)
        {
            if (!UnityEngine.AI.NavMesh.SamplePosition(at, out var hit, 2f, UnityEngine.AI.NavMesh.AllAreas)) return false;
            var go = new GameObject("Holy Bomb");
            go.layer = Layers.Interactable;
            go.transform.position = hit.position;
            var col = go.AddComponent<SphereCollider>(); col.radius = 0.35f; col.center = Vector3.up * 0.2f;
            var b = go.AddComponent<HolyBomb>();
            b.def = d;
            b.Build();
            return true;
        }

        void Build()
        {
            born = Time.time;
            var glass = new Color(0.55f, 0.75f, 0.7f);
            if (World.PropModels.Local("Galleon/GL_HolyBomb", transform) == null)   // the bottle (Blender); primitives if it's missing
            {
                PropFactory.Primitive(PrimitiveType.Cylinder, "Bottle", transform, new Vector3(0f, 0.16f, 0f), new Vector3(0.2f, 0.16f, 0.2f), glass);
                PropFactory.Primitive(PrimitiveType.Cylinder, "Neck", transform, new Vector3(0f, 0.36f, 0f), new Vector3(0.09f, 0.06f, 0.09f), glass);
                PropFactory.Primitive(PrimitiveType.Cylinder, "Cork", transform, new Vector3(0f, 0.43f, 0f), new Vector3(0.08f, 0.03f, 0.08f), new Color(0.5f, 0.38f, 0.22f));
                var wick = PropFactory.Primitive(PrimitiveType.Cube, "Wick", transform, new Vector3(0.04f, 0.5f, 0f), new Vector3(0.05f, 0.14f, 0.03f), new Color(0.85f, 0.85f, 0.8f));
                wick.transform.localRotation = Quaternion.Euler(0f, 0f, -25f);
            }
            var ring = PropFactory.Primitive(PrimitiveType.Cylinder, "Salt Ring", transform, new Vector3(0f, 0.01f, 0f), new Vector3(0.7f, 0.01f, 0.7f), new Color(0.92f, 0.92f, 0.88f));
            glow = new GameObject("Glow").AddComponent<Light>();
            glow.transform.SetParent(transform, false); glow.transform.localPosition = Vector3.up * 0.5f;
            glow.type = LightType.Point; glow.color = new Color(0.7f, 0.95f, 0.9f); glow.intensity = 0.55f; glow.range = 2.2f; glow.shadows = LightShadows.None;
            All.Add(this);
        }

        void OnDestroy() => All.Remove(this);

        void Update()
        {
            if (spent) return;
            if (glow != null) glow.intensity = 0.45f + 0.15f * Mathf.Sin(Time.time * 4f);
            if (Time.time - born < 0.8f) return;   // a moment's grace after it's set down
            foreach (var e in EnemyAI.All)
            {
                if (e == null || e.IsDead || e.Definition == null || (e.Definition.tags & CreatureTag.Ghost) == 0) continue;
                Vector3 d = e.transform.position - transform.position; d.y = 0f;
                if (d.sqrMagnitude <= Trigger * Trigger) { Detonate(); return; }
            }
            foreach (var g in SilentGhost.All)
            {
                if (g == null || g.Gone) continue;
                Vector3 d = g.transform.position - transform.position; d.y = 0f;
                if (d.sqrMagnitude <= Trigger * Trigger) { Detonate(); return; }
            }
            // the Chaplain (the Still Hall's great ghost) isn't one of the above: without this he drifted straight over
            // the bombs (2026-10-31, the user). He's three times a man's size, so his reach is wider.
            var boss = GreatGhost.Current;
            if (boss != null && !boss.Dead)
            {
                Vector3 d = boss.transform.position - transform.position; d.y = 0f;
                if (d.sqrMagnitude <= BossTrigger * BossTrigger) { Detonate(); return; }
            }
        }

        public void Detonate()
        {
            if (spent) return;
            spent = true;
            Vector3 p = transform.position;
            AudioDirector.Play(SfxKind.HitMagic, 1f, 0.7f, p);
            AudioDirector.Play(SfxKind.Splash, 0.6f, 1.4f, p);
            VFX.SpellVfx.HolyLight(p + Vector3.up * 0.3f, BlastRadius);
            VFX.SpellVfx.Burst(p + Vector3.up * 0.4f, BlastRadius, new Color(0.8f, 1f, 0.95f));
            var flash = new GameObject("Holy Flash").AddComponent<Light>(); flash.transform.position = p + Vector3.up * 1.2f;
            flash.type = LightType.Point; flash.color = new Color(0.85f, 1f, 0.95f); flash.range = BlastRadius * 2.2f; flash.intensity = 5f; flash.shadows = LightShadows.None;
            Destroy(flash.gameObject, 0.35f);
            if (CameraSystem.IsoCameraRig.Main != null) CameraSystem.IsoCameraRig.Main.AddTrauma(0.25f);
            int gone = 0;
            foreach (var e in EnemyAI.All.ToArray())
            {
                if (e == null || e.IsDead || e.Definition == null || (e.Definition.tags & CreatureTag.Ghost) == 0) continue;
                Vector3 d = e.transform.position - p; d.y = 0f;
                float r = BlastRadius + (e.Damageable != null ? e.Damageable.Radius : 0.4f);   // touched by the burst at all
                if (d.sqrMagnitude <= r * r) { e.Damageable.Kill(); gone++; }
            }
            foreach (var g in SilentGhost.All.ToArray())
            {
                if (g == null || g.Gone) continue;
                Vector3 d = g.transform.position - p; d.y = 0f;
                if (d.sqrMagnitude <= (BlastRadius + 0.5f) * (BlastRadius + 0.5f)) { g.Banish(); gone++; }
            }
            var boss = GreatGhost.Current;
            if (boss != null && !boss.Dead) { Vector3 d = boss.transform.position - p; d.y = 0f; if (d.sqrMagnitude <= (BlastRadius + 1.5f) * (BlastRadius + 1.5f)) boss.Hit(); }
            // the brine douses every other bomb in reach
            int lost = 0;
            foreach (var b in All.ToArray())
            {
                if (b == null || b == this || b.spent) continue;
                Vector3 d = b.transform.position - p; d.y = 0f;
                if (d.sqrMagnitude <= Radius * Radius) { b.spent = true; lost++; Destroy(b.gameObject, 0.1f); }
            }
            UIMessageEvent.Show("The holy bomb bursts in a sheet of white salt-light." + (gone > 0 ? " " + gone + (gone == 1 ? " spirit is" : " spirits are") + " torn apart." : "") + (lost > 0 ? " (" + lost + " other bomb" + (lost == 1 ? "" : "s") + " doused by the blast.)" : ""), new Color(0.85f, 1f, 0.95f));
            Destroy(gameObject, 0.1f);
        }

        /// <summary>Pick it back up.</summary>
        public void Interact(Hero hero)
        {
            if (hero == null || spent) return;
            var inv = hero.GetComponent<HeroInventory>();
            if (inv == null || def == null) return;
            if (inv.Bag.Add(new ItemInstance(def, 1)) <= 0) { UIMessageEvent.Warn("Your bag is full."); return; }
            spent = true;
            AudioDirector.Play(SfxKind.Pickup, 0.6f, 1f, transform.position);
            Destroy(gameObject);
        }

        // ---------------- making them ----------------

        /// <summary>He's made some (dialogue or his crafting window): the side quest's steps are done, and it hands itself in.</summary>
        public static void OnMade()
        {
            World.GameSession.Mark(AskedFlag);
            World.GameSession.Mark(MadeFlag);
            var gs = World.GameSession.Current;
            var hero = Hero.Current;
            var hq = hero != null ? hero.GetComponent<Quests.HeroQuests>() : null;
            if (gs != null && hq != null && gs.Quests.StateOf(QuestId) == Quests.QuestState.Complete) hq.TurnIn(QuestId);
        }

        /// <summary>The survivor makes one from a pinch of salt, a flask of oil and a strip of sailcloth.</summary>
        public static void Craft()
        {
            var hero = Hero.Current;
            var inv = hero != null ? hero.GetComponent<HeroInventory>() : null;
            if (inv == null || !Services.TryGet(out GameDatabase db)) return;
            var salt = db.FindItem(SaltId); var oil = db.FindItem("item_lantern_oil"); var cloth = db.FindItem(ClothId); var bomb = db.FindItem(ItemId);
            string who = GhostShipManager.Current != null ? GhostShipManager.Current.BuddyName : "He";
            var col = new Color(0.95f, 0.85f, 0.7f);
            if (salt == null || oil == null || cloth == null || bomb == null) return;
            int can = Mathf.Min(inv.CountOf(salt), inv.CountOf(oil), inv.CountOf(cloth));
            if (can <= 0)
            {
                UIMessageEvent.Show(who + ": \"Salt, lamp oil and a strip of sailcloth — one of each for every bomb. Scrape the salt off the filter's cloth; the hold's full of rags.\" (You have " + inv.CountOf(salt) + " salt, " + inv.CountOf(oil) + " oil, " + inv.CountOf(cloth) + " cloth.)", col);
                return;
            }
            int made = 0;
            for (int i = 0; i < can; i++)
            {
                if (inv.Bag.SpaceFor(new ItemInstance(bomb, PerCraft)) < PerCraft) break;
                inv.Bag.Add(new ItemInstance(bomb, PerCraft));
                inv.RemoveItems(salt, 1); inv.RemoveItems(oil, 1); inv.RemoveItems(cloth, 1);
                made++;
            }
            if (made == 0) { UIMessageEvent.Warn("Your bag is full."); return; }
            AudioDirector.Play(SfxKind.Pickup, 0.8f, 1f, hero.transform.position);   // cloth wrapped, a cork pushed in
            OnMade();
            UIMessageEvent.Show(who + " packs the salt into the cloth, soaks it in oil and corks it into a bottle of brine. \"Don't shake it. Set it down where they walk, and get clear.\" (" + made * PerCraft + " holy bombs)", col);
        }
    }
}
