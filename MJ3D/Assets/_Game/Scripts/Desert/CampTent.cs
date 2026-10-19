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
        public const string KitItemId = "item_camp_kit";
        public const string ServiceId = "tent";
        public static CampTent Current { get; private set; }

        void OnDestroy() { if (Current == this) Current = null; }

        /// <summary>Use the camp kit from the bag: pitch the tent here (moves an old one).</summary>
        public static void Pitch(Hero hero)
        {
            var session = GameSession.Current;
            if (hero == null || session == null) return;
            var climate = DesertClimate.Current;
            if (DesertManager.Current == null) { UIMessageEvent.Show("The camp kit is for the open desert."); return; }
            if (climate != null && climate.InVillage) { UIMessageEvent.Show("No need for a tent in Sunwell — there are beds and shade here."); return; }
            if (Cinematics.Cutscene.Active || SandwormFight.InProgress) return;
            if (AI.EnemyAI.AwakeEnemyNear(hero.transform.position, 18f)) { UIMessageEvent.Warn("Not with enemies this close!"); return; }
            Vector3 at = hero.transform.position + hero.transform.forward * 2.5f;
            if (UnityEngine.AI.NavMesh.SamplePosition(at, out var hit, 3f, UnityEngine.AI.NavMesh.AllAreas)) at = hit.position;
            bool moved = Current != null;
            session.SetCamp(at);
            Spawn(at, 0f);
            UIMessageEvent.Show(moved ? "You pack up the old camp and pitch the tent here. Right-click it to rest."
                                      : "You pitch the tent and light a small fire. Right-click it to rest.", new Color(1f, 0.9f, 0.7f));
            Audio.AudioDirector.Play(Audio.SfxKind.Gather, 0.6f, 0.8f);
        }

        public static void PackUp()
        {
            if (Current != null) Destroy(Current.gameObject);
            if (GameSession.Current != null) GameSession.Current.ClearCamp();
            UIMessageEvent.Show("You pack the tent back into the kit.");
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

            Color canvas = new Color(0.78f, 0.68f, 0.5f), dark = new Color(0.5f, 0.42f, 0.3f), wood = new Color(0.4f, 0.27f, 0.15f);
            // A-frame: two slanted canvas panels, a ridge pole, the back closed
            Part(PrimitiveType.Cube, root.transform, new Vector3(-0.55f, 0.72f, 0f), new Vector3(0.06f, 1.6f, 2.4f), canvas, new Vector3(0f, 0f, -35f));
            Part(PrimitiveType.Cube, root.transform, new Vector3(0.55f, 0.72f, 0f), new Vector3(0.06f, 1.6f, 2.4f), canvas, new Vector3(0f, 0f, 35f));
            Part(PrimitiveType.Cylinder, root.transform, new Vector3(0f, 1.36f, 0f), new Vector3(0.06f, 1.3f, 0.06f), wood, new Vector3(90f, 0f, 0f));
            var back = Part(PrimitiveType.Cube, root.transform, new Vector3(0f, 0.55f, -1.15f), new Vector3(1.5f, 1.1f, 0.05f), dark, Vector3.zero);
            back.localScale = new Vector3(1.4f, 1.1f, 0.05f);
            Part(PrimitiveType.Cube, root.transform, new Vector3(0f, 0.03f, 0f), new Vector3(1.4f, 0.05f, 2.3f), new Color(0.45f, 0.25f, 0.2f), Vector3.zero);   // bedroll
            // the fire in front of the opening
            Vector3 f = new Vector3(0f, 0f, 2.2f);
            for (int i = 0; i < 3; i++) Part(PrimitiveType.Cylinder, root.transform, f + new Vector3(0f, 0.08f, 0f), new Vector3(0.08f, 0.35f, 0.08f), wood, new Vector3(90f, i * 60f, 0f));
            for (int i = 0; i < 7; i++) { float a = i / 7f * Mathf.PI * 2f; Part(PrimitiveType.Sphere, root.transform, f + new Vector3(Mathf.Sin(a) * 0.45f, 0.06f, Mathf.Cos(a) * 0.45f), new Vector3(0.22f, 0.14f, 0.22f), new Color(0.45f, 0.42f, 0.4f), Vector3.zero); }
            var ember = Part(PrimitiveType.Sphere, root.transform, f + new Vector3(0f, 0.18f, 0f), new Vector3(0.28f, 0.22f, 0.28f), new Color(1f, 0.5f, 0.15f), Vector3.zero, 3f);
            var lg = new GameObject("Fire Light"); lg.transform.SetParent(root.transform, false); lg.transform.localPosition = f + Vector3.up * 0.7f;
            var l = lg.AddComponent<Light>(); l.type = LightType.Point; l.color = new Color(1f, 0.6f, 0.3f); l.range = 9f; l.intensity = 1.8f; l.shadows = LightShadows.None;
            ember.gameObject.AddComponent<FireFlicker>().fireLight = l;
            return t;
        }

        static Transform Part(PrimitiveType type, Transform parent, Vector3 pos, Vector3 scale, Color c, Vector3 euler, float emission = 0f)
        {
            var go = GameObject.CreatePrimitive(type);
            Destroy(go.GetComponent<Collider>());
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos; go.transform.localScale = scale; go.transform.localRotation = Quaternion.Euler(euler);
            var m = new Material(Shader.Find("Universal Render Pipeline/Lit")) { color = c };
            if (emission > 0f) { m.EnableKeyword("_EMISSION"); m.SetColor("_EmissionColor", c * emission); }
            go.GetComponent<Renderer>().sharedMaterial = m;
            return go.transform;
        }
    }
}
