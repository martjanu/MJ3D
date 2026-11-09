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
using Ashvale.Survival;
using UnityEngine;

namespace Ashvale.Ghost
{
    /// <summary>
    /// A source of curses: anything that hurts the hero from an object carrying this also costs sanity
    /// (the Captain's bolts, the howl). <see cref="HeroSanity"/> reads it off the damage's source.
    /// </summary>
    public class CurseSource : MonoBehaviour { public float sanityPerHit = 6f; }

    /// <summary>
    /// A deck of the Dead Men's Stair (hold floors 9–10): the packs the config gives it (the drowned, corsairs, plank
    /// corpses, bone hounds, plague sailors), shadows of your own fear when your sanity is low, and the secret rooms
    /// that are shelf-rooms here — a store of potions, tea and the makings of bombs.
    /// </summary>
    public class DeadDeckStage : MonoBehaviour
    {
        public static DeadDeckStage Build(FloorLayout L, ShipHoldLook look, int masterSeed, Transform parent, EnemyAI prefab, Transform enemiesRoot, Transform staging)
        {
            var go = new GameObject("Dead Men's Deck");
            go.transform.SetParent(parent, false);
            var st = go.AddComponent<DeadDeckStage>();
            go.AddComponent<ShadowSpawner>();
            st.Setup(L, look, masterSeed);
            return st;
        }

        void Setup(FloorLayout L, ShipHoldLook look, int masterSeed)
        {
            var s = World.GameSession.Current;
            var rng = new SeededRandom(masterSeed, "floor:" + L.floor + "/shelves");
            // every secret room on this deck is a shelf room
            int i = 0;
            foreach (var sec in L.secrets)
            {
                var ch = L.chambers[sec.chamber];
                string flag = "c4_shelf_" + L.floor + "_" + sec.id;
                Shelves(L.CellToWorld(ch.center), look, rng, s != null && s.Flags.Has(flag), flag, i++);
            }
            // and if there's none, one shelf stands in a cabin far from the ladder
            if (L.secrets.Count == 0)
            {
                Chamber best = null;
                foreach (var ch in L.chambers) if (ch.radius < 1.7f && ch.radius > 1.2f && (best == null || Vector2.Distance(ch.center, L.stairsUp) > Vector2.Distance(best.center, L.stairsUp))) best = ch;
                if (best != null) Shelves(L.CellToWorld(best.center), look, rng, s != null && s.Flags.Has("c4_shelf_" + L.floor + "_x"), "c4_shelf_" + L.floor + "_x", 0);
            }
        }

        void Shelves(Vector3 at, ShipHoldLook look, SeededRandom rng, bool emptied, string flag, int index)
        {
            var root = PropFactory.InteractableRoot("Shelves", transform, at, new Vector3(2f, 2.2f, 0.8f));
            var wood = look != null ? look.wood : null;
            if (World.PropModels.Local("Galleon/GL_Shelves", root.transform) != null)   // the shelves and their jars (Blender)
            {
                if (!emptied) World.PropModels.Local("Galleon/GL_ShelfJars", root.transform);
            }
            else
            {
                for (int k = 0; k < 4; k++)
                {
                    var g = PropFactory.Primitive(PrimitiveType.Cube, "Shelf", root.transform, new Vector3(0f, 0.3f + k * 0.55f, 0f), new Vector3(2f, 0.05f, 0.5f), new Color(0.35f, 0.27f, 0.18f));
                    if (wood != null) { var r = g.GetComponent<Renderer>(); r.SetPropertyBlock(null); r.sharedMaterial = wood; }
                }
                foreach (float x in new[] { -0.95f, 0.95f }) PropFactory.Primitive(PrimitiveType.Cube, "Upright", root.transform, new Vector3(x, 1.1f, 0f), new Vector3(0.08f, 2.2f, 0.5f), new Color(0.3f, 0.22f, 0.15f));
                if (!emptied)
                    for (int k = 0; k < 7; k++)   // bottles and jars on the shelves
                        PropFactory.Primitive(PrimitiveType.Cylinder, "Jar", root.transform, new Vector3(-0.7f + k * 0.23f, 0.42f + (k % 3) * 0.55f, 0f), new Vector3(0.12f, 0.1f, 0.12f), k % 2 == 0 ? new Color(0.55f, 0.35f, 0.3f) : new Color(0.45f, 0.6f, 0.65f));
            }
            var l = new GameObject("Candle").AddComponent<Light>(); l.transform.SetParent(root.transform, false); l.transform.localPosition = new Vector3(0f, 2.3f, 0.3f);
            l.type = LightType.Point; l.color = new Color(1f, 0.7f, 0.4f); l.intensity = 1f; l.range = 5f; l.shadows = LightShadows.None;
            if (emptied) return;
            var loot = root.AddComponent<Corpse>();
            loot.Fill(null, "Shelves");
            if (Services.TryGet(out GameDatabase db))
            {
                void Add(string id, int n) { var d = db.FindItem(id); if (d != null && n > 0) loot.AddItem(new ItemInstance(d, n)); }
                Add("item_salt_tea", rng.RangeInclusive(2, 3));
                Add("item_minor_health_potion", rng.RangeInclusive(2, 4));
                Add("item_minor_mana_potion", rng.RangeInclusive(1, 3));
                Add("item_regen_draught", rng.RangeInclusive(0, 1));
                Add(HolyBomb.ClothId, rng.RangeInclusive(2, 4));
                Add("item_lantern_oil", rng.RangeInclusive(1, 2));
                Add(HolyBomb.SaltId, rng.RangeInclusive(0, 2));
            }
            loot.Changed += () => { if (loot.IsEmpty) World.GameSession.Current?.Flags.Set(flag, true); };
        }
    }

    /// <summary>
    /// The Captain's Hall (hold floor 11): the Captain himself — the lich — on his bone throne at the far end, coffins
    /// and bone-heaps along the walls he raises his crew out of, the Captain's Compass on a pedestal behind him.
    /// </summary>
    public class CaptainsHallStage : MonoBehaviour
    {
        public const string KilledFlag = "c4_captain_dead";

        public static CaptainsHallStage Build(FloorLayout L, ShipHoldLook look, Transform parent, EnemyAI prefab, Transform enemiesRoot, Transform staging)
        {
            var go = new GameObject("Captain's Hall");
            go.transform.SetParent(parent, false);
            var st = go.AddComponent<CaptainsHallStage>();
            st.Setup(L, look, prefab, enemiesRoot, staging);
            return st;
        }

        void Setup(FloorLayout L, ShipHoldLook look, EnemyAI prefab, Transform enemiesRoot, Transform staging)
        {
            float cs = L.cellSize;
            var wood = look != null ? look.darkWood : null;
            // the graves: open coffins and heaps of bone along both walls
            foreach (var g in CaptainsHall.Graves)
            {
                Vector3 p = L.CellToWorld(g);
                var turn = Quaternion.Euler(0f, g.x * 17f % 40f - 20f, 0f);
                if (World.PropModels.Place("Galleon/GL_Coffin", transform, p, turn) != null) World.PropModels.Place("Galleon/GL_BoneScatter", transform, p, turn);   // an open coffin, bones round it (Blender)
                else
                {
                    var coffin = PropFactory.Primitive(PrimitiveType.Cube, "Coffin", transform, Vector3.zero, new Vector3(0.9f, 0.5f, 2.2f), new Color(0.2f, 0.15f, 0.11f));
                    coffin.transform.position = p + Vector3.up * 0.25f; coffin.transform.rotation = turn;
                    if (wood != null) { var r = coffin.GetComponent<Renderer>(); r.SetPropertyBlock(null); r.sharedMaterial = wood; }
                    PropFactory.Primitive(PrimitiveType.Cube, "Inside", transform, Vector3.zero, new Vector3(0.7f, 0.1f, 2f), new Color(0.03f, 0.03f, 0.03f)).transform.position = p + Vector3.up * 0.46f;
                    for (int k = 0; k < 4; k++) PropFactory.Primitive(PrimitiveType.Capsule, "Bone", transform, Vector3.zero, new Vector3(0.08f, 0.22f, 0.08f), new Color(0.75f, 0.72f, 0.62f)).transform.SetPositionAndRotation(p + new Vector3(Mathf.Sin(k * 1.9f) * 0.8f, 0.1f, Mathf.Cos(k * 1.3f) * 1.2f), Quaternion.Euler(90f, k * 50f, 0f));
                }
                var gl = new GameObject("Grave Light").AddComponent<Light>(); gl.transform.SetParent(transform, false); gl.transform.position = p + Vector3.up * 1.2f;
                gl.type = LightType.Point; gl.color = new Color(0.45f, 0.8f, 0.5f); gl.intensity = 0.9f; gl.range = 5f; gl.shadows = LightShadows.None;
            }
            // cover: broken masts and a capstan
            int i = 0;
            foreach (var c in CaptainsHall.Cover)
            {
                var centre = new Vector3((c.xMin + c.xMax) * 0.5f * cs, 0f, (c.yMin + c.yMax) * 0.5f * cs);
                if (World.PropModels.Place(i % 2 == 0 ? "Galleon/GL_MastStump" : "Galleon/GL_Capstan", transform, centre, Quaternion.Euler(0f, i * 37f, 0f)) != null) { i++; continue; }
                var post = PropFactory.Primitive(PrimitiveType.Cylinder, i % 2 == 0 ? "Mast Stump" : "Capstan", transform, Vector3.zero, i % 2 == 0 ? new Vector3(1.6f, 2.2f, 1.6f) : new Vector3(2.4f, 0.9f, 2.4f), new Color(0.28f, 0.22f, 0.16f));
                post.transform.position = centre + Vector3.up * (i % 2 == 0 ? 2.2f : 0.9f);
                if (wood != null) { var r = post.GetComponent<Renderer>(); r.SetPropertyBlock(null); r.sharedMaterial = wood; }
                i++;
            }
            // the throne, the compass behind it, the Captain on it
            Vector3 throne = L.CellToWorld(CaptainsHall.Throne);
            if (World.PropModels.Place("Galleon/GL_BoneThrone", transform, throne, Quaternion.identity) == null)   // bones and ship's timbers (Blender)
            {
                PropFactory.Primitive(PrimitiveType.Cube, "Throne", transform, Vector3.zero, new Vector3(2.2f, 0.9f, 1.6f), new Color(0.72f, 0.7f, 0.6f)).transform.position = throne + Vector3.up * 0.45f + Vector3.right * 1.5f;
                PropFactory.Primitive(PrimitiveType.Cube, "Throne Back", transform, Vector3.zero, new Vector3(0.5f, 3.2f, 1.8f), new Color(0.72f, 0.7f, 0.6f)).transform.position = throne + Vector3.up * 1.6f + Vector3.right * 2.4f;
            }
            RelicPedestal.Make(transform, throne + Vector3.right * 3.6f, Seals.All[1].relicId, "c4_compass_taken", KilledFlag, Seals.All[1].glow);
            var s = World.GameSession.Current;
            if (s != null && s.Flags.Has(KilledFlag)) return;
            var c4 = Chapter4Content.Get();
            if (c4 == null || c4.captain == null || prefab == null) return;
            var e = EnemyFactory.Spawn(prefab, c4.captain, throne + Vector3.right * 0.6f, 270f, enemiesRoot, staging);
            if (e == null) return;
            UI.BossBar.Expedition = e;
            var skills = e.gameObject.AddComponent<CaptainSkills>();
            skills.graves = new List<Vector3>(); foreach (var g in CaptainsHall.Graves) skills.graves.Add(L.CellToWorld(g));
            skills.risen = c4.risen; skills.prefab = prefab; skills.root = enemiesRoot; skills.staging = staging;
            e.gameObject.AddComponent<CurseSource>().sanityPerHit = 6f;
            e.Damageable.Died += () =>
            {
                World.GameSession.Mark(KilledFlag);
                UIMessageEvent.Show("The Captain comes apart at the joints and rattles down onto his throne, still at last. The compass is yours.", new Color(1f, 0.85f, 0.5f));
                VFX.SpellVfx.HolyLight(e.transform.position, 5f);
                foreach (var o in EnemyAI.All.ToArray()) if (o != null && o != e && !o.IsDead && o.Definition != null && o.Definition.id == "enemy_plank_corpse") o.Damageable.Kill();
            };
        }
    }

    /// <summary>
    /// The Captain (the lich of the Dead Men's Stair): he stays at his end of the hall and makes you come to him.
    /// CURSE BOLT — a green bolt down the hall; hit, it hurts and costs sanity (dodge it). RAISE THE WATCH — two of
    /// his dead crawl out of the nearest graves. DREAD — when you're close, a howl: sanity runs out of everyone in
    /// the ring, and he shoves you back. The closer you get the more he throws.
    /// </summary>
    public class CaptainSkills : EnemySkillSet
    {
        public List<Vector3> graves;
        public EnemyDefinition risen;
        public EnemyAI prefab;
        public Transform root, staging;
        float nextBolt, nextRaise, nextDread;
        protected override bool Unstoppable => true;
        protected override float FirstDelay => 1.5f;
        static readonly Color Green = new Color(0.45f, 1f, 0.5f);

        protected override IEnumerator Pick(float distance)
        {
            if (Time.time >= nextDread && distance < 6f) { nextDread = Time.time + 16f; nextSkill = Time.time + 1.5f; return Dread(); }
            if (Time.time >= nextRaise && Alive() < 5) { nextRaise = Time.time + 13f; nextSkill = Time.time + 1.2f; return Raise(); }
            if (Time.time >= nextBolt) { nextBolt = Time.time + Mathf.Lerp(3.6f, 2.2f, 1f - Mathf.Clamp01(distance / 40f)); nextSkill = Time.time + 0.9f; return Bolt(); }
            return null;
        }

        int Alive() { int n = 0; foreach (var e in EnemyAI.All) if (e != null && !e.IsDead && e.Definition != null && e.Definition.id == "enemy_plank_corpse") n++; return n; }

        IEnumerator Bolt()
        {
            Face(ToHero);
            VFX.SpellVfx.CastCharge(transform, DamageType.Necrotic, 0.7f);
            yield return Wait(0.7f);
            if (hero == null) yield break;
            // three bolts in a loose fan: the middle one at you, the others a little aside
            for (int i = -1; i <= 1; i++)
            {
                var dir = Rotate(ToHero.normalized, i * 9f);
                Arrow(dir, 30f, 15f, 60f, Green, 0.45f, DamageType.Necrotic);
            }
            AudioDirector.Play(SfxKind.HitMagic, 0.9f, 0.6f, transform.position);
        }

        IEnumerator Raise()
        {
            AudioDirector.Play(SfxKind.BossRoar, 0.7f, 0.7f, transform.position);
            UIMessageEvent.Show("The Captain: \"All hands... ON DECK.\"", new Color(0.6f, 0.95f, 0.6f));
            yield return Wait(0.6f);
            if (graves == null || risen == null || prefab == null) yield break;
            // the two graves nearest the hero
            graves.Sort((a, b) => (a - hero.transform.position).sqrMagnitude.CompareTo((b - hero.transform.position).sqrMagnitude));
            for (int i = 0; i < 2 && i < graves.Count; i++)
            {
                Vector3 p = graves[i] + new Vector3(Random.Range(-0.6f, 0.6f), 0f, Random.Range(-0.6f, 0.6f));
                var e = EnemyFactory.Spawn(prefab, risen, p, Random.Range(0f, 360f), root, staging);
                if (e != null) { e.NoLoot = true; e.Notice(false); VFX.SpellVfx.Burst(p + Vector3.up * 0.5f, 1.2f, Green); }
                yield return Wait(0.3f);
            }
        }

        IEnumerator Dread()
        {
            Face(ToHero);
            VFX.SpellVfx.CastCharge(transform, DamageType.Spirit, 0.9f);
            AudioDirector.Play(SfxKind.Wail, 1f, 0.45f, transform.position);
            yield return Wait(0.9f);
            VFX.SpellVfx.Burst(transform.position + Vector3.up, 7f, new Color(0.3f, 0.5f, 0.3f));
            if (HeroWithin(transform.position, 7f))
            {
                var mind = hero.GetComponent<HeroSanity>();
                if (mind != null) mind.Fright(12f, "The Captain's howl goes through you like a wave of cold water.");
                var info = Hit(25f, DamageType.Spirit); info.knockback = 4.5f;
                hero.Damageable.ApplyDamage(info);
            }
        }
    }
}
