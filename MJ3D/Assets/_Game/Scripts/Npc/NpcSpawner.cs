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

        void Start()
        {
            if (residents == null) return;
            var parent = new GameObject("Residents").transform;
            parent.SetParent(transform, false);
            foreach (var def in residents) if (def != null) Spawn(def, parent);
        }

        public static NpcBrain Spawn(NpcDefinition def, Transform parent)
        {
            var go = new GameObject(def.displayName);
            go.layer = Layers.Interactable;
            go.transform.SetParent(parent, false);
            var spot = NpcSpot.Find(def.Current(12f).spot);
            go.transform.position = spot != null ? spot.transform.position : Vector3.zero;

            float h = 1.8f * def.height;
            var visualPrefab = Resources.Load<GameObject>("Visuals/VillagerVisual");
            if (visualPrefab != null)
            {
                var vis = Object.Instantiate(visualPrefab, go.transform);
                vis.name = "Visual";
                vis.transform.localPosition = Vector3.zero; vis.transform.localScale = Vector3.one * def.height;
                CharacterVisual.Tint(vis, def.bodyColor);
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
