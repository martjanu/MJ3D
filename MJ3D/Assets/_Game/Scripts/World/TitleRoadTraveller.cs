using Ashvale.Player;
using UnityEngine;

namespace Ashvale.World
{
    /// <summary>
    /// Chapter VII's title backdrop: someone on the great road by night (backlog 67: "a road through the middle, with NPCs
    /// travelling along it"). A person (Resources/Visuals), an animal (Resources/Creatures, the hound at its tracker's
    /// heel) or a covered wagon walks the <see cref="path"/> to its end, turns and walks back. A torch or a lantern lights
    /// the way; a wagon's hooves and wheels are heard. Only scenery: nothing here sees or hunts.
    /// </summary>
    public class TitleRoadTraveller : MonoBehaviour
    {
        public enum Lamp { None, Torch, Lantern }

        /// <summary>A person's look (Resources/Visuals/&lt;name&gt;), or the wagon ("Wagon").</summary>
        public string visual = "V5_ww_traveller";
        /// <summary>An animal's model (Resources/Creatures/&lt;name&gt;) instead of a person.</summary>
        public string creature;
        public Color creatureTint = Color.white;
        public Lamp lamp = Lamp.None;
        /// <summary>The road, in world space (the builder sets it).</summary>
        public Vector3[] path;
        public float speed = 1.2f;
        /// <summary>How far along the road it starts (m) and which way.</summary>
        public float startAt;
        public bool startBackwards;
        /// <summary>Walks beside the road's line (m, to its right going forward), so two can walk side by side.</summary>
        public float side;

        Light lampLight;
        int next;
        bool back;
        float seed, nextSound;
        bool wagon;

        void Start()
        {
            wagon = visual == "Wagon";
            if (!string.IsNullOrEmpty(creature))
                AI.CreatureVisual.Build(AI.CreatureKind.Jackal, transform, creatureTint, 1f, creature);
            else
            {
                var prefab = Resources.Load<GameObject>("Visuals/" + visual);
                if (prefab != null)
                {
                    var v = Instantiate(prefab, transform);
                    v.transform.localPosition = Vector3.zero; v.transform.localRotation = Quaternion.identity;
                    foreach (var c in v.GetComponentsInChildren<Collider>()) Destroy(c);
                    if (!wagon)
                    {
                        KayKitRig.Ensure(v);
                        gameObject.AddComponent<CharacterAnimator>().Bind(v.GetComponentInChildren<Animator>());
                    }
                }
            }
            if (lamp != Lamp.None)
            {
                var go = new GameObject(lamp == Lamp.Torch ? "Torch" : "Lantern");
                go.transform.SetParent(transform, false);
                go.transform.localPosition = wagon ? new Vector3(0.6f, 2.3f, 2.3f) : new Vector3(0.35f, lamp == Lamp.Torch ? 1.9f : 1.2f, 0.25f);
                lampLight = go.AddComponent<Light>();
                lampLight.type = LightType.Point; lampLight.shadows = LightShadows.None;
                lampLight.range = lamp == Lamp.Torch ? 13f : 10f;
                lampLight.color = lamp == Lamp.Torch ? new Color(1f, 0.6f, 0.28f) : new Color(1f, 0.78f, 0.45f);
            }
            seed = Random.value * 10f;
            if (path == null || path.Length < 2) { enabled = false; return; }
            back = startBackwards;
            // start part-way along, so the travellers don't move in step
            float along = startAt;
            next = path.Length - 1;
            for (int i = 0; i + 1 < path.Length; i++)
            {
                float len = Vector3.Distance(path[i], path[i + 1]);
                if (along <= len) { transform.position = Vector3.Lerp(path[i], path[i + 1], len > 0f ? along / len : 0f); next = back ? i : i + 1; break; }
                along -= len;
            }
            Vector3 d = path[next] - transform.position; d.y = 0f;
            if (d.sqrMagnitude > 0.01f) transform.rotation = Quaternion.LookRotation(d);
            transform.position = Target(transform.position);
        }

        /// <summary>A point on the road's line moved to this traveller's side of it.</summary>
        Vector3 Target(Vector3 onLine)
        {
            int a = Mathf.Clamp(back ? next + 1 : next - 1, 0, path.Length - 1), b = next;
            Vector3 d = path[b] - path[a]; d.y = 0f;
            if (d.sqrMagnitude < 0.0001f) return onLine;
            Vector3 right = Vector3.Cross(Vector3.up, d.normalized);
            return onLine + right * side;
        }

        void Update()
        {
            if (lampLight != null)
            {
                float flicker = lamp == Lamp.Torch ? 0.15f : 0.06f;
                lampLight.intensity = (lamp == Lamp.Torch ? 4.2f : 3.2f) * (1f - flicker + flicker * Mathf.PerlinNoise(Time.time * 6f, seed));
            }
            Vector3 to = Target(path[next]);
            Vector3 d = to - transform.position; d.y = 0f;
            if (d.magnitude < 0.25f)
            {
                // the road's end: turn round and go back
                if (!back && next == path.Length - 1) back = true;
                else if (back && next == 0) back = false;
                next = Mathf.Clamp(next + (back ? -1 : 1), 0, path.Length - 1);
                return;
            }
            transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(d), (wagon ? 45f : 120f) * Time.deltaTime);
            transform.position = Vector3.MoveTowards(transform.position, new Vector3(to.x, transform.position.y, to.z), speed * Time.deltaTime);
            if (wagon && Time.time >= nextSound)
            {
                nextSound = Time.time + 0.55f;
                Audio.AudioDirector.Play(Audio.SfxKind.StepDirt, 0.35f, 0.7f, transform.position);   // hooves on the road
                if (Random.value < 0.25f) Audio.AudioDirector.Play(Audio.SfxKind.Creak, 0.25f, 0.9f, transform.position);   // the wheels
            }
        }
    }
}
