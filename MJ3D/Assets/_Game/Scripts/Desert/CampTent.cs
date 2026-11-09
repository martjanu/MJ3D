using Ashvale.Core;
using Ashvale.Player;
using Ashvale.World;
using UnityEngine;

namespace Ashvale.Desert
{
    /// <summary>
    /// The camp kit pitched in the desert: a small tent and a fire. Right-click it to rest (sleep until dawn or
    /// dusk, cook, pack up). Sleeping here saves the game and makes the tent the place you wake after dying
    /// out in the Sunscar. One tent at a time; its spot is saved.
    /// </summary>
    public class CampTent : MonoBehaviour
    {
        /// <summary>The kit used from the bag: pitch the tent here, the kit is used up.</summary>
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterAssembliesLoaded)]
        static void RegisterUse() => Items.ItemUse.Register(KitItemId, (inv, i) => { if (Pitch(inv.Owner)) { inv.Bag.TakeAt(i); inv.NotifyChanged(); } });

        public const string KitItemId = "item_camp_kit";
        public const string ServiceId = "tent";
        public static CampTent Current { get; private set; }

        void OnDestroy() { if (Current == this) Current = null; }

        /// <summary>
        /// Use the camp kit from the bag: the kit becomes the tent (true = pitched, the caller removes the kit
        /// from the bag). Only one tent: while it stands somewhere, pack it up there first.
        /// </summary>
        public static bool Pitch(Hero hero)
        {
            var session = GameSession.Current;
            if (hero == null || session == null) return false;
            var climate = DesertClimate.Current;
            var coast = Coast.CoastManager.Current;
            if (coast != null)
            {
                if (!Coast.SaltreachMap.InSquare(hero.transform.position)) { UIMessageEvent.Show("Not out here. Only the walled town square is safe enough to sleep in — pitch the tent there."); return false; }
            }
            else if (DesertManager.Current == null) { UIMessageEvent.Show("The camp kit is for the open desert."); return false; }
            if (climate != null && climate.InVillage) { UIMessageEvent.Show("No need for a tent in Sunwell — there are beds and shade here."); return false; }
            if (Cinematics.Cutscene.Active || SandwormFight.AnyActive) return false;
            if (session.HasCamp) { UIMessageEvent.Warn(coast != null ? "Your tent is already pitched. Pack it up first." : "Your tent is already pitched out in the sand. Walk back and pack it up first."); return false; }
            if (AI.EnemyAI.AwakeEnemyNear(hero.transform.position, 18f)) { UIMessageEvent.Warn("Not with enemies this close!"); return false; }
            Vector3 at = hero.transform.position + hero.transform.forward * 2.5f;
            if (UnityEngine.AI.NavMesh.SamplePosition(at, out var hit, 3f, UnityEngine.AI.NavMesh.AllAreas)) at = hit.position;
            session.SetCamp(at);
            Spawn(at, 0f);
            UIMessageEvent.Show(coast != null ? "You pitch the tent inside the square's walls. A home, of sorts. Right-click it to sleep." : "You pitch the tent and light a small fire. Right-click it to rest, or to pack it up again.", new Color(1f, 0.9f, 0.7f));
            if (coast != null) GameSession.Mark("ch3_tent");
            Audio.AudioDirector.Play(Audio.SfxKind.Pickup, 0.9f, 0.85f);   // canvas shaken out
            Audio.AudioDirector.Play(Audio.SfxKind.Place, 0.9f, 0.9f);    // a stake knocked in
            return true;
        }

        /// <summary>Take the tent down: the camp kit goes back into the bag (or at your feet if the bag is full).</summary>
        public static void PackUp()
        {
            if (Current != null) Destroy(Current.gameObject);
            if (GameSession.Current != null) GameSession.Current.ClearCamp();
            var hero = Hero.Current;
            var inv = hero != null ? hero.GetComponent<HeroInventory>() : null;
            bool hasKit = false;
            if (inv != null) foreach (var it in inv.AllItems()) if (it.Definition.id == KitItemId) { hasKit = true; break; }
            Items.ItemDefinition def = null;
            if (!hasKit && inv != null && Services.TryGet(out Items.GameDatabase db)) def = db.FindItem(KitItemId);
            if (def != null)
            {
                var kit = new Items.ItemInstance(def, 1);
                if (inv.Bag.Add(kit) == 0) { Interaction.DroppedPile.DropMany(hero.transform.position, "Camp Kit", new System.Collections.Generic.List<Items.ItemInstance> { kit }); UIMessageEvent.Warn("Your bag is full: the camp kit is on the sand at your feet."); return; }
            }
            UIMessageEvent.Show("You pack the tent back into the camp kit.");
        }

        /// <summary>Build the tent at a spot (scene load, pitching).</summary>
        public static CampTent Spawn(Vector3 at, float yaw)
        {
            if (Current != null) Destroy(Current.gameObject);
            var root = new GameObject("Camp Tent");
            root.transform.SetPositionAndRotation(at, Quaternion.Euler(0f, yaw, 0f));
            root.layer = Layers.Interactable;
            var box = root.AddComponent<BoxCollider>(); box.center = new Vector3(0f, 0.8f, 0f); box.size = new Vector3(2.4f, 1.6f, 2.6f);
            var sp = root.AddComponent<ServicePoint>(); sp.serviceId = ServiceId; sp.range = 3.2f;
            var t = root.AddComponent<CampTent>();
            Current = t;

            BuildModel(root.transform, true);
            return t;
        }

        /// <summary>The tent's look only (no collider, no service): for the camp itself, the galleon's deck and for
        /// cutscenes. The Blender tent and fire ring (Camp/*, the user 2026-11-09: the same new tent everywhere); the
        /// primitive shapes only when they're missing. The embers and the fire's light are always the game's own.</summary>
        public static void BuildModel(Transform root, bool withFire)
        {
            Color canvas = new Color(0.78f, 0.68f, 0.5f), dark = new Color(0.5f, 0.42f, 0.3f), wood = new Color(0.4f, 0.27f, 0.15f);
            if (PropModels.Local("Camp/Camp_Tent", root) != null)
            {
                if (withFire) Fire(root, new Vector3(0f, 0f, 2.2f), PropModels.Local("Camp/Camp_FireRing", root, new Vector3(0f, 0f, 2.2f), Quaternion.identity) != null);
                return;
            }
            // A-frame: two slanted canvas panels, a ridge pole, the back closed
            Part(PrimitiveType.Cube, root, new Vector3(-0.55f, 0.72f, 0f), new Vector3(0.06f, 1.6f, 2.4f), canvas, new Vector3(0f, 0f, -35f));
            Part(PrimitiveType.Cube, root, new Vector3(0.55f, 0.72f, 0f), new Vector3(0.06f, 1.6f, 2.4f), canvas, new Vector3(0f, 0f, 35f));
            Part(PrimitiveType.Cylinder, root, new Vector3(0f, 1.36f, 0f), new Vector3(0.06f, 1.3f, 0.06f), wood, new Vector3(90f, 0f, 0f));
            var back = Part(PrimitiveType.Cube, root, new Vector3(0f, 0.55f, -1.15f), new Vector3(1.5f, 1.1f, 0.05f), dark, Vector3.zero);
            back.localScale = new Vector3(1.4f, 1.1f, 0.05f);
            Part(PrimitiveType.Cube, root, new Vector3(0f, 0.03f, 0f), new Vector3(1.4f, 0.05f, 2.3f), new Color(0.45f, 0.25f, 0.2f), Vector3.zero);   // bedroll
            if (withFire) Fire(root, new Vector3(0f, 0f, 2.2f), false);
        }

        /// <summary>The fire in front of the opening: the logs and stones (unless the model ring is there), the embers, the light.</summary>
        static void Fire(Transform root, Vector3 f, bool modelled)
        {
            Color wood = new Color(0.4f, 0.27f, 0.15f);
            if (!modelled)
            {
                for (int i = 0; i < 3; i++) Part(PrimitiveType.Cylinder, root, f + new Vector3(0f, 0.08f, 0f), new Vector3(0.08f, 0.35f, 0.08f), wood, new Vector3(90f, i * 60f, 0f));
                for (int i = 0; i < 7; i++) { float a = i / 7f * Mathf.PI * 2f; Part(PrimitiveType.Sphere, root, f + new Vector3(Mathf.Sin(a) * 0.45f, 0.06f, Mathf.Cos(a) * 0.45f), new Vector3(0.22f, 0.14f, 0.22f), new Color(0.45f, 0.42f, 0.4f), Vector3.zero); }
            }
            var ember = Part(PrimitiveType.Sphere, root, f + new Vector3(0f, 0.18f, 0f), new Vector3(0.28f, 0.22f, 0.28f), new Color(1f, 0.5f, 0.15f), Vector3.zero, 3f);
            var lg = new GameObject("Fire Light"); lg.transform.SetParent(root, false); lg.transform.localPosition = f + Vector3.up * 0.7f;
            var l = lg.AddComponent<Light>(); l.type = LightType.Point; l.color = new Color(1f, 0.6f, 0.3f); l.range = 9f; l.intensity = 1.8f; l.shadows = LightShadows.None;
            ember.gameObject.AddComponent<FireFlicker>().fireLight = l;
        }

        static Transform Part(PrimitiveType type, Transform parent, Vector3 pos, Vector3 scale, Color c, Vector3 euler, float emission = 0f)
        {
            var go = GameObject.CreatePrimitive(type);
            Destroy(go.GetComponent<Collider>());
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos; go.transform.localScale = scale; go.transform.localRotation = Quaternion.Euler(euler);
            var m = new Material(Core.ShaderLibrary.Lit) { color = c };
            if (emission > 0f) { m.EnableKeyword("_EMISSION"); m.SetColor("_EmissionColor", c * emission); }
            go.GetComponent<Renderer>().sharedMaterial = m;
            return go.transform;
        }
    }
}
