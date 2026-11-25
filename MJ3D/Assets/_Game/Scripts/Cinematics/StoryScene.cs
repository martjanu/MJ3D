using System.Collections;
using System.Collections.Generic;
using Ashvale.Dialogue;
using Ashvale.Items;
using Ashvale.Player;
using Ashvale.World;
using UnityEngine;

namespace Ashvale.Cinematics
{
    /// <summary>The romance partner of this playthrough (Elin or Lira, picked once per new game).</summary>
    public static class Romance
    {
        public const string ElinFlag = "love_elin", LiraFlag = "love_lira";
        public const string MetFlag = "love_met", Favour1 = "love_favour1", Favour2 = "love_favour2", DateDone = "love_date_done", InLove = "love_scene_done";

        public static bool IsLira => GameSession.Current != null && GameSession.Current.Flags.Has(LiraFlag);
        public static string NpcId => IsLira ? "npc_lira" : "npc_elin";
        public static string Name => IsLira ? "Lira" : "Elin";
        public static Color Cloth => IsLira ? new Color(0.55f, 0.65f, 0.85f) : new Color(0.62f, 0.72f, 0.45f);

        /// <summary>Pick the partner for a new game (deterministic from the world seed).</summary>
        public static void Choose(StoryFlags flags, int seed)
        {
            if (flags == null || flags.Has(ElinFlag) || flags.Has(LiraFlag)) return;
            flags.Set((seed & 1) == 0 ? ElinFlag : LiraFlag, true);
        }
    }

    /// <summary>
    /// Base for the story cutscenes after the opening: actor creation (villagers, the hero dressed in his real
    /// gear), simple acting (walk, face, turn), timed lines and the single Finish path shared by skip and the
    /// natural end.
    /// </summary>
    public abstract class StoryScene : MonoBehaviour
    {
        protected Cutscene cs;
        protected Transform actors;
        protected string heroName = "Adventurer";
        bool finished;

        protected float HeroPitch => Cutscene.VoicePitch("hero_" + heroName);
        protected static float Pitch(string npcId) => Cutscene.VoicePitch(npcId);
        /// <summary>Cutscenes play at whatever time it is in the game (no forced dusk or noon).</summary>
        public static bool IsNight => GameSession.Current != null && GameSession.Current.Clock != null && GameSession.Current.Clock.IsNight;

        protected static T Launch<T>(string name) where T : StoryScene
        {
            T scene = null;
            var c = Cutscene.Begin(name, () => { if (scene != null) scene.Complete(); });
            scene = c.gameObject.AddComponent<T>();
            scene.cs = c;
            scene.heroName = GameSession.Current != null && !string.IsNullOrEmpty(GameSession.Current.HeroName) ? GameSession.Current.HeroName : "Adventurer";
            scene.actors = new GameObject(name + " Actors").transform;
            Cutscene.HeroActorName = scene.heroName;
            scene.actors.SetParent(c.transform, false);
            scene.StartCoroutine(scene.RunThenEnd());
            return scene;
        }

        IEnumerator RunThenEnd()
        {
            yield return Run();
            Complete();
            if (cs != null) cs.End();
        }

        protected abstract IEnumerator Run();

        /// <summary>Jump to the scene's final state (rewards, flags, hero placement). Called once.</summary>
        protected abstract void Finish();

        void Complete()
        {
            if (finished) return;
            finished = true;
            // a skip ends the Cutscene, not this scene's own Run/Shot/Say coroutines: stop them before they write back
            // over what Restore() and Finish() put right (the caller's own code still runs to its end this frame)
            StopAllCoroutines();
            if (actors != null) Destroy(actors.gameObject);
            // actors handed to something that moves (a ship's deck) don't go with the actors' root: they go now
            foreach (var t in carried) if (t != null) Destroy(t.gameObject);
            carried.Clear();
            Finish();
        }

        readonly List<Transform> carried = new List<Transform>();

        /// <summary>Stand an actor on something that moves (a ship): it rides with it, and still goes when the scene ends
        /// (skipped or not).</summary>
        protected void Carry(Transform actor, Transform by)
        {
            if (actor == null || by == null) return;
            actor.SetParent(by, true);
            if (!carried.Contains(actor)) carried.Add(actor);
        }

        // ---------------- actors ----------------

        protected Transform Actor(string prefabName, string name, Vector3 pos, Color tint, float scale = 1f)
        {
            var root = new GameObject(name).transform;
            root.SetParent(actors, false);
            root.position = pos;
            root.localScale = Vector3.one * scale;
            // the rule: a named person looks the same everywhere — their own model from the table when they have
            // one (then no tint), the hero's body for the hero, the plain villager otherwise
            bool own = false;
            var prefab = prefabName == "HeroVisual" ? CharacterVisuals.Hero
                       : prefabName == "VillagerVisual" ? CharacterVisuals.ForNameOrVillager(name == "Stranger" ? "Aldric" : name, out own)
                       : Resources.Load<GameObject>("Visuals/" + prefabName);
            if (prefabName == "VillagerVisual" && !own && DesertPeople) { var d = CharacterVisuals.DesertExtra(name.GetHashCode() & 0x7fff); if (d != null) { prefab = d; own = true; } }
            if (prefab != null)
            {
                var v = Instantiate(prefab, root);
                v.transform.localPosition = Vector3.zero; v.transform.localRotation = Quaternion.identity;
                KayKitRig.Ensure(v);
                if (prefabName == "HeroVisual") HeroLooks.Apply(v, HeroLooks.Current);   // the hero the player chose
                TalkingMouth.Attach(v);
                if (tint != Color.white && !own && prefabName != "HeroVisual") CharacterVisual.Tint(v, tint);
                var anim = root.gameObject.AddComponent<CharacterAnimator>();
                anim.Bind(v.GetComponentInChildren<Animator>());
            }
            return root;
        }

        protected Transform Villager(string name, Vector3 pos, Color cloth, float scale = 1f) => Actor("VillagerVisual", name, pos, cloth, scale);

        /// <summary>The nameless villagers of this scene are Sunwell's people (Chapter II): robes and head-wraps, not the tinted mini-villager.</summary>
        protected virtual bool DesertPeople => false;

        /// <summary>The hero as an actor, dressed exactly like the player: weapon and off-hand in hand, and the worn
        /// hat, face gear, robe or armour, gloves, boots and neck wrap (see <see cref="TravelOutfit"/>).</summary>
        protected Transform HeroActor(Vector3 pos)
        {
            var t = Actor("HeroVisual", heroName, pos, Color.white);
            var inv = Hero.Current != null ? Hero.Current.GetComponent<HeroInventory>() : null;
            ItemDefinition w = null, o = null;
            var worn = new ItemDefinition[6];   // helmet, face, chest, gloves, boots, neck
            if (inv != null && inv.Gear != null)
            {
                if (inv.Gear.Weapon != null) w = inv.Gear.Weapon.Definition;
                var off = inv.Gear[WornSlot.OffHand];
                if (off != null) o = off.Definition;
                WornSlot[] slots = { WornSlot.Helmet, WornSlot.Face, WornSlot.Chest, WornSlot.Gloves, WornSlot.Boots, WornSlot.Amulet };
                for (int i = 0; i < slots.Length; i++) { var it = inv.Gear[slots[i]]; worn[i] = it != null ? it.Definition : null; }
            }
            if (TravelOutfit && Core.Services.TryGet(out GameDatabase db))
            {
                // the crossing: always the whole desert outfit (the chapter's last quest has you wear it to leave)
                System.Func<string, ItemDefinition> f = id => db.FindItem(id);
                worn[0] = f("item_sun_hat") ?? worn[0];
                bool faceOk = worn[1] != null && (worn[1].id == "item_sand_goggles" || worn[1].id == "item_sand_veil");
                if (!faceOk) worn[1] = f("item_sand_goggles") ?? worn[1];
                worn[2] = f("item_desert_robe") ?? worn[2];
                worn[4] = f("item_furlined_boots") ?? worn[4];
                worn[5] = f("item_wool_wrap") ?? worn[5];
            }
            HeldGear.Dress(t.gameObject, w, o);
            WornGearVisuals.Dress(t.gameObject, worn[0], worn[1], worn[2], worn[3], worn[4], worn[5]);
            return t;
        }

        /// <summary>Scenes of the desert crossing dress the hero in the full desert outfit, whatever is worn now.</summary>
        protected virtual bool TravelOutfit => false;

        // ---------------- acting ----------------

        protected IEnumerator Walk(Transform t, Vector3 from, Vector3 to, float seconds)
        {
            t.position = from;
            // turn into the walk over a moment rather than in one frame; a quick hop backwards is a dodge, facing on
            Vector3 d = to - from; d.y = 0f;
            Quaternion q0 = t.rotation, q1 = d.sqrMagnitude > 0.0001f ? Quaternion.LookRotation(d) : t.rotation;
            bool hop = d.magnitude > 0.3f && d.magnitude / Mathf.Max(seconds, 0.01f) > 3.5f && Vector3.Angle(t.forward, d) > 120f;
            if (hop) Player.AnimCue.Fire(t, "Dodge");
            for (float e = 0f; e < seconds; e += Time.unscaledDeltaTime)
            {
                if (t == null) yield break;
                if (!hop) t.rotation = Quaternion.Slerp(q0, q1, Mathf.SmoothStep(0f, 1f, e / Mathf.Min(0.3f, seconds * 0.5f)));
                float k = e / seconds;
                k = k < 0.12f ? k * k / 0.24f : (k > 0.88f ? 1f - (1f - k) * (1f - k) / 0.24f : k);
                t.position = Vector3.Lerp(from, to, Mathf.Clamp01(k));
                yield return null;
            }
            if (t != null) { t.position = to; if (!hop) t.rotation = q1; }
        }

        protected static void Face(Transform t, Vector3 target)
        {
            Vector3 d = target - t.position; d.y = 0f;
            if (d.sqrMagnitude > 0.001f) t.rotation = Quaternion.LookRotation(d);
        }

        protected IEnumerator TurnTo(Transform t, Vector3 target, float seconds, float delay = 0f)
        {
            yield return Cutscene.Wait(delay);
            Quaternion from = t.rotation;
            Vector3 d = target - t.position; d.y = 0f;
            if (d.sqrMagnitude < 0.001f) yield break;
            Quaternion to = Quaternion.LookRotation(d);
            for (float e = 0f; e < seconds; e += Time.unscaledDeltaTime)
            {
                if (t == null) yield break;
                t.rotation = Quaternion.Slerp(from, to, Mathf.SmoothStep(0f, 1f, e / seconds));
                yield return null;
            }
            if (t != null) t.rotation = to;
        }

        protected IEnumerator SayAfter(float delay, string who, string text, float pitch, float hold)
        {
            yield return Cutscene.Wait(delay);
            yield return cs.Say(who, text, pitch, hold);
        }

        protected string N(string text) => World.HeroEpithet.Fill(text.Replace("{name}", heroName).Replace("{love}", Romance.Name));

        /// <summary>A violet rune circle on the ground (teleport magic — the same violet as the orb's rim).</summary>
        protected static GameObject VioletCircle(Transform parent, Vector3 pos, float size)
        {
            var q = GameObject.CreatePrimitive(PrimitiveType.Quad);
            Destroy(q.GetComponent<Collider>());
            q.name = "Teleport Circle";
            q.transform.SetParent(parent, false);
            q.transform.position = pos + Vector3.up * 0.06f;
            q.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
            q.transform.localScale = Vector3.one * size;
            var m = new Material(VFX.VfxAssets.Mat(VFX.VfxAssets.Circle, VFX.VfxBlend.Additive, 1f));
            m.SetColor("_BaseColor", new Color(1.6f, 0.7f, 3.2f, 1f));
            AI.BossTelegraphs.NoSoft(m);
            q.GetComponent<Renderer>().sharedMaterial = m;
            var l = new GameObject("Light").AddComponent<Light>();
            l.transform.SetParent(q.transform.parent, false);
            l.transform.position = pos + Vector3.up * 1.2f;
            l.type = LightType.Point; l.color = new Color(0.65f, 0.35f, 1f); l.range = 8f; l.intensity = 3f; l.shadows = LightShadows.None;
            l.transform.SetParent(q.transform, true);
            return q;
        }

        /// <summary>Camera spot over <paramref name="from"/>'s shoulder, looking at <paramref name="to"/>'s face.</summary>
        protected static Vector3 OverShoulder(Transform from, Transform to, float side = 0.7f, float back = 1.1f, float height = 1.75f)
        {
            Vector3 d = to.position - from.position; d.y = 0f;
            if (d.sqrMagnitude < 0.001f) d = from.forward;
            d.Normalize();
            Vector3 right = Vector3.Cross(Vector3.up, d);
            return from.position - d * back + right * side + Vector3.up * height;
        }

        /// <summary>The orb's spot on the ground (it hangs over the Hollow path) and the flat direction from it toward the village well.</summary>
        protected static Vector3 OrbGround => Desert.Sandworm.Ground(new Vector3(SkyOrb.Anchor.x, 0f, SkyOrb.Anchor.z));
        protected static Vector3 OrbToVillage { get { Vector3 d = new Vector3(2.5f, 0f, -2.5f) - SkyOrb.Anchor; d.y = 0f; return d.normalized; } }
        /// <summary>A grounded spot on the village side of the orb, <paramref name="dist"/> metres out (+ sideways).</summary>
        protected static Vector3 OrbView(float dist, float sideways = 0f)
            => Desert.Sandworm.Ground(OrbGround + OrbToVillage * dist + Vector3.Cross(Vector3.up, OrbToVillage) * sideways);

        protected static Vector3 Head(Transform t, float h = 1.45f) => t.position + Vector3.up * h;

        /// <summary>Where a body lies (between its hips and head, at the actor's ground height): a fall moves the body away from its
        /// transform (2026-11-06, the cutscene moves), so a shot of someone lying aims here.</summary>
        protected static Vector3 Body(Transform t)
        {
            if (t == null) return Vector3.zero;
            Transform hips = null, head = null;
            foreach (var b in t.GetComponentsInChildren<Transform>()) { if (b.name == "hips") hips = b; else if (b.name == "head") head = b; }
            if (hips == null) return t.position;
            Vector3 mid = head != null ? (hips.position + head.position) * 0.5f : hips.position;   // the middle of the body, not its feet
            return new Vector3(mid.x, t.position.y, mid.z);
        }

        protected IEnumerator Spin(Transform t, float degPerSec, float seconds)
        {
            for (float e = 0f; e < seconds; e += Time.unscaledDeltaTime)
            {
                if (t == null) yield break;
                t.Rotate(0f, degPerSec * Time.unscaledDeltaTime, 0f, Space.Self);   // turning on the spot (yaw — a roll put him face-down in the sand)
                yield return null;
            }
        }

        protected static List<Vector3> Ring(Vector3 center, int n, float radius, float startDeg, float spanDeg)
        {
            var l = new List<Vector3>();
            for (int i = 0; i < n; i++)
            {
                float a = (startDeg + spanDeg * (n == 1 ? 0.5f : i / (float)(n - 1))) * Mathf.Deg2Rad;
                l.Add(center + new Vector3(Mathf.Sin(a) * radius, 0f, Mathf.Cos(a) * radius));
            }
            return l;
        }
    }
}
