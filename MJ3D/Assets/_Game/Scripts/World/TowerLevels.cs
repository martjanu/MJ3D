using System.Collections.Generic;
using Ashvale.Player;
using UnityEngine;

namespace Ashvale.World
{
    /// <summary>
    /// A round tower you can go inside (the lighthouse). While the hero is in it, everything above the floor they are
    /// on is hidden, and so is the half of the wall between the camera and the hero, so the 45° camera looks into the
    /// room. People, monsters, bodies and loose props on the floors above are hidden too. Floor surfaces you can stand on (and the stairs you click) only take clicks on the hero's own floor.
    /// </summary>
    public class TowerLevels : MonoBehaviour
    {
        public float radius = 7f;
        [Tooltip("Height of each floor above this object's origin, lowest first.")]
        public float[] floorY = new float[0];

        public Renderer[] parts = new Renderer[0];
        [Tooltip("Which floor each part belongs to (index into floorY; floorY.Length = the roof).")]
        public int[] partFloor = new int[0];
        [Tooltip("Outward direction of a wall piece (zero for anything that isn't the outer wall).")]
        public Vector3[] partOutward = new Vector3[0];

        [Tooltip("Floor surfaces and stair clicks: only live on the hero's floor.")]
        public Collider[] picks = new Collider[0];
        public int[] pickFloor = new int[0];

        int shownFloor = -2;
        /// <summary>The hero is inside a tower (under its roof: no rain in there).</summary>
        public static bool HeroInside => heroIn != null;
        static TowerLevels heroIn;
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => heroIn = null;
        Transform cam;

        // anything else standing on a floor above the hero's: props the builder didn't list, people, monsters, bodies
        readonly List<Renderer> extra = new List<Renderer>();
        readonly List<int> extraFloor = new List<int>();
        readonly List<Renderer> hiddenActors = new List<Renderer>();
        readonly List<Billboard> hiddenPlates = new List<Billboard>();
        float nextActors;

        void Start()
        {
            var listed = new HashSet<Renderer>(parts);
            foreach (var r in FindObjectsByType<Renderer>(FindObjectsSortMode.None))
            {
                if (r == null || !r.enabled || listed.Contains(r) || r is ParticleSystemRenderer || r is TrailRenderer || r is LineRenderer || r is SkinnedMeshRenderer) continue;
                if (r.GetComponentInParent<Coast.LighthouseLamp>() != null || IsActor(r.transform)) continue;
                var b = r.bounds;
                Vector3 d = b.center - transform.position;
                if (new Vector2(d.x, d.z).magnitude > radius || b.size.x > radius * 2.5f) continue;
                int f = FloorOf(b.min.y + 0.05f);
                if (b.size.y > 3.5f) continue;   // the tower itself, the spiral stair: things spanning floors stay
                extra.Add(r); extraFloor.Add(f);
            }
        }

        static bool IsActor(Transform t) =>
            t.GetComponentInParent<Hero>() != null || t.GetComponentInParent<Npc.NpcBrain>() != null ||
            t.GetComponentInParent<AI.EnemyAI>() != null || t.GetComponentInParent<Interaction.Corpse>() != null;

        /// <summary>Which floor a world height is on (0 = the ground floor).</summary>
        int FloorOf(float worldY)
        {
            float y = worldY - transform.position.y;
            int f = 0;
            for (int i = 0; i < floorY.Length; i++) if (y >= floorY[i] - 0.6f) f = i;
            return f;
        }

        /// <summary>Is a point at this height hidden right now (on a floor above the one the hero is on)?</summary>
        public bool Hides(float worldY) => shownFloor >= 0 && FloorOf(worldY + 0.05f) > shownFloor;

        bool Inside(Vector3 p, float pad = 0f)
        {
            Vector3 d = p - transform.position;
            return new Vector2(d.x, d.z).magnitude < radius + pad;
        }

        void HideActors(int heroFloor)
        {
            if (Time.time < nextActors) return;
            nextActors = Time.time + 0.1f;
            foreach (var r in hiddenActors) if (r != null) r.enabled = true;
            hiddenActors.Clear();
            foreach (var b in hiddenPlates) if (b != null) b.ForceHidden = false;
            hiddenPlates.Clear();
            if (heroFloor < 0) return;
            foreach (var n in Npc.NpcBrain.All) if (n != null) HideIfAbove(n.transform, heroFloor);
            foreach (var e in AI.EnemyAI.All) if (e != null) HideIfAbove(e.transform, heroFloor);
            foreach (var c in FindObjectsByType<Interaction.Corpse>(FindObjectsSortMode.None)) if (c != null && c.GetComponent<AI.EnemyAI>() == null) HideIfAbove(c.transform, heroFloor);
        }

        void HideIfAbove(Transform t, int heroFloor)
        {
            if (!Inside(t.position) || FloorOf(t.position.y + 0.1f) == heroFloor) return;   // anyone on another floor, above or below
            foreach (var b in t.GetComponentsInChildren<Billboard>()) { b.ForceHidden = true; hiddenPlates.Add(b); }
            foreach (var r in t.GetComponentsInChildren<Renderer>())
                if (r.enabled && r.GetComponent<Billboard>() == null) { r.enabled = false; hiddenActors.Add(r); }
        }

        void OnDisable() { if (heroIn == this) heroIn = null; foreach (var b in hiddenPlates) if (b != null) b.ForceHidden = false; hiddenPlates.Clear(); foreach (var r in hiddenActors) if (r != null) r.enabled = true; hiddenActors.Clear(); }

        void Update()
        {
            var hero = Hero.Current;
            int floor = -1;   // -1 = outside
            if (hero != null)
            {
                Vector3 d = hero.transform.position - transform.position;
                float top = floorY.Length > 0 ? floorY[floorY.Length - 1] + 5f : 5f;
                if (new Vector2(d.x, d.z).magnitude < radius && d.y > -1.5f && d.y < top)
                {
                    // standing on a floor: that floor. On the stairs between two: still the floor you came from —
                    // the next room shows only once you're all the way up (or down) the last step
                    int on = -1;
                    for (int i = 0; i < floorY.Length; i++) if (d.y > floorY[i] - 0.15f && d.y < floorY[i] + 0.6f) on = i;
                    if (on >= 0) floor = on;
                    else if (shownFloor >= 0) floor = shownFloor;
                    else { floor = 0; for (int i = 0; i < floorY.Length; i++) if (d.y >= floorY[i] - 0.6f) floor = i; }
                }
            }
            if (cam == null && Camera.main != null) cam = Camera.main.transform;
            HideActors(floor);
            if (floor >= 0) heroIn = this; else if (heroIn == this) heroIn = null;
            if (floor < 0)
            {
                if (shownFloor != -1) ShowAll();
                return;
            }
            for (int i = 0; i < extra.Count; i++) if (extra[i] != null) extra[i].enabled = extraFloor[i] == floor;   // only your own floor's things
            Vector3 toCam = cam != null ? cam.position - transform.position : -Vector3.forward;
            toCam.y = 0f; toCam.Normalize();
            for (int i = 0; i < parts.Length; i++)
            {
                var r = parts[i];
                if (r == null) continue;
                int pf = i < partFloor.Length ? partFloor[i] : 0;
                bool on = pf <= floor;
                Vector3 o = i < partOutward.Length ? partOutward[i] : Vector3.zero;
                if (on && pf == floor && o.sqrMagnitude > 0.01f && Vector3.Dot(o, toCam) > 0.2f) on = false;   // the camera's side of your own floor's wall (the storeys below stay closed)
                r.enabled = on;
            }
            if (floor != shownFloor)
            {
                shownFloor = floor;
                for (int i = 0; i < picks.Length; i++)
                    if (picks[i] != null) picks[i].enabled = (i < pickFloor.Length ? pickFloor[i] : 0) == floor;
            }
        }

        void ShowAll()
        {
            shownFloor = -1;
            foreach (var r in parts) if (r != null) r.enabled = true;
            foreach (var r in extra) if (r != null) r.enabled = true;
            // from outside only the ground floor takes clicks (the door, the foot of the stairs)
            for (int i = 0; i < picks.Length; i++)
                if (picks[i] != null) picks[i].enabled = (i < pickFloor.Length ? pickFloor[i] : 0) == 0;
        }
    }
}
