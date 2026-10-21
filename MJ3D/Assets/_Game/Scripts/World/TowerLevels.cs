using Ashvale.Player;
using UnityEngine;

namespace Ashvale.World
{
    /// <summary>
    /// A round tower you can go inside (the lighthouse). While the hero is in it, everything above the floor they are
    /// on is hidden, and so is the half of the wall between the camera and the hero, so the 45° camera looks into the
    /// room. Floor surfaces you can stand on (and the stairs you click) only take clicks on the hero's own floor.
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
        Transform cam;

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
                    floor = 0;
                    for (int i = 0; i < floorY.Length; i++) if (d.y >= floorY[i] - 0.6f) floor = i;
                }
            }
            if (cam == null && Camera.main != null) cam = Camera.main.transform;
            if (floor < 0)
            {
                if (shownFloor != -1) ShowAll();
                return;
            }
            Vector3 toCam = cam != null ? cam.position - transform.position : -Vector3.forward;
            toCam.y = 0f; toCam.Normalize();
            for (int i = 0; i < parts.Length; i++)
            {
                var r = parts[i];
                if (r == null) continue;
                int pf = i < partFloor.Length ? partFloor[i] : 0;
                bool on = pf <= floor;
                Vector3 o = i < partOutward.Length ? partOutward[i] : Vector3.zero;
                if (on && o.sqrMagnitude > 0.01f && Vector3.Dot(o, toCam) > 0.2f) on = false;   // the camera's side of the wall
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
            // from outside only the ground floor takes clicks (the door, the foot of the stairs)
            for (int i = 0; i < picks.Length; i++)
                if (picks[i] != null) picks[i].enabled = (i < pickFloor.Length ? pickFloor[i] : 0) == 0;
        }
    }
}
