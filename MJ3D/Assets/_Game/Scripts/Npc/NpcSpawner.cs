using Ashvale.Core;
using Ashvale.Dungeon;
using UnityEngine;
using UnityEngine.AI;

namespace Ashvale.Npc
{
    /// <summary>
    /// Creates the village residents (graybox capsules with a name plate) when the town loads. Lives in
    /// the town scene; the list of residents is data on the GameDatabase.
    /// </summary>
    public class NpcSpawner : MonoBehaviour
    {
        [SerializeField] NpcDefinition[] residents;
        [Tooltip("Also spawn GameDatabase residents missing from this list (Ashvale). Off for other regions.")]
        [SerializeField] bool includeDatabaseResidents = true;

        Transform parent;
        readonly System.Collections.Generic.Dictionary<NpcDefinition, NpcBrain> live = new System.Collections.Generic.Dictionary<NpcDefinition, NpcBrain>();
        float nextCheck;

        void Start()
        {
            // the database is the source of truth (story residents are added there by the story builder)
            if (includeDatabaseResidents && Services.TryGet(out Items.GameDatabase db) && db.residents != null)
            {
                var all = new System.Collections.Generic.List<NpcDefinition>();
                if (residents != null) foreach (var r in residents) if (r != null && !all.Contains(r)) all.Add(r);
                foreach (var r in db.residents) if (r != null && !all.Contains(r)) all.Add(r);
                residents = all.ToArray();
            }
            if (residents == null) return;
            parent = new GameObject("Residents").transform;
            parent.SetParent(transform, false);
            Refresh();
        }

        static Dialogue.StoryFlags Flags => World.GameSession.Current != null ? World.GameSession.Current.Flags : null;

        /// <summary>Story residents come and go with flags (the stranger arrives with the orb).</summary>
        void Refresh()
        {
            var flags = Flags;
            foreach (var def in residents)
            {
                if (def == null) continue;
                bool want = def.PresentNow(flags) && NpcSpot.Find(def.Current(12f).spot) != null;   // only residents of this region
                live.TryGetValue(def, out var brain);
                if (want && brain == null) live[def] = Spawn(def, parent);
                else if (!want && brain != null) { Destroy(brain.gameObject); live.Remove(def); }
            }
        }

        void Update()
        {
            if (parent == null || Time.unscaledTime < nextCheck) return;
            nextCheck = Time.unscaledTime + 2f;
            if (Cinematics.Cutscene.Active) return;
            Refresh();
        }

        /// <summary>The live brain of a resident (null if not in town right now).</summary>
        public static NpcBrain Find(string npcId)
        {
            foreach (var b in FindObjectsByType<NpcBrain>(FindObjectsSortMode.None)) if (b.Definition != null && b.Definition.id == npcId) return b;
            return null;
        }

        public static NpcBrain Spawn(NpcDefinition def, Transform parent)
        {
            var go = new GameObject(def.displayName);
            go.layer = Layers.Interactable;
            go.transform.SetParent(parent, false);
            var spot = NpcSpot.Find(def.Current(12f).spot);
            go.transform.position = spot != null ? spot.transform.position : Vector3.zero;

            float h = 1.8f * def.height;
            var visualPrefab = def.visualPrefab != null ? def.visualPrefab : Resources.Load<GameObject>("Visuals/VillagerVisual");
            if (visualPrefab != null)
            {
                var vis = Object.Instantiate(visualPrefab, go.transform);
                vis.name = "Visual";
                vis.transform.localPosition = Vector3.zero; vis.transform.localScale = Vector3.one * def.height;
                if (def.visualPrefab == null) CharacterVisual.Tint(vis, def.bodyColor);
                go.AddComponent<Player.CharacterAnimator>();
            }
            else
            {
                PropFactory.Primitive(PrimitiveType.Capsule, "Body", go.transform, new Vector3(0f, h / 2f, 0f), new Vector3(0.7f * def.height, h / 2f, 0.7f * def.height), def.bodyColor);
                PropFactory.Primitive(PrimitiveType.Sphere, "Head", go.transform, new Vector3(0f, h + 0.12f, 0f), Vector3.one * 0.46f * def.height, Color.Lerp(def.bodyColor, new Color(0.95f, 0.8f, 0.68f), 0.7f));
                PropFactory.Primitive(PrimitiveType.Cube, "Nose", go.transform, new Vector3(0f, h + 0.1f, 0.22f * def.height), new Vector3(0.08f, 0.08f, 0.12f), new Color(0.9f, 0.7f, 0.6f));
            }

            var col = go.AddComponent<CapsuleCollider>();
            col.center = new Vector3(0f, h / 2f + 0.1f, 0f);
            col.height = h + 0.5f;
            col.radius = 0.4f;

            var agent = go.AddComponent<NavMeshAgent>();
            agent.radius = 0.35f;
            agent.height = h;

            var plate = new GameObject("Name Plate");
            plate.transform.SetParent(go.transform, false);
            plate.transform.localPosition = new Vector3(0f, h + 0.75f, 0f);
            var tm = plate.AddComponent<TextMesh>();
            tm.text = def.displayName;
            tm.fontSize = 48;
            tm.characterSize = 0.07f;
            tm.anchor = TextAnchor.MiddleCenter;
            tm.alignment = TextAlignment.Center;
            tm.color = new Color(1f, 0.93f, 0.78f);
            tm.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            plate.GetComponent<MeshRenderer>().sharedMaterial = tm.font.material;
            plate.AddComponent<World.Billboard>();

            var brain = go.AddComponent<NpcBrain>();
            brain.Configure(def);
            return brain;
        }
    }
}
