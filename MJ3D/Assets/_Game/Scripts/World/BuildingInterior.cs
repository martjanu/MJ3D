using Ashvale.Player;
using UnityEngine;

namespace Ashvale.World
{
    /// <summary>
    /// Walk-in building: while the hero stands inside, the roof and the walls between the camera and the
    /// room are hidden so the interior is visible from the 45° camera (follows camera rotation).
    /// </summary>
    public class BuildingInterior : MonoBehaviour
    {
        [Tooltip("Interior floor area in local space (x/z size; height is ignored).")]
        public Vector3 interiorSize = new Vector3(8f, 4f, 8f);
        public Renderer[] roof;
        public Renderer[] walls;
        [Tooltip("Outward normal (local) of each wall in 'walls'.")]
        public Vector3[] wallNormals;
        [Tooltip("Hidden too while inside (name plate above the roof).")]
        public GameObject[] hideWhenInside;
        [Tooltip("How far below the floor still counts as inside (a cellar).")]
        public float below = 1f;

        /// <summary>Set by a cutscene filmed from inside the room (Chapter VIII's secret room): the roof and every wall
        /// stay up, whoever stands in it.</summary>
        [System.NonSerialized] public bool keepWhole;

        bool inside, whole;
        Transform cam;

        public static readonly System.Collections.Generic.List<BuildingInterior> All = new System.Collections.Generic.List<BuildingInterior>();
        void OnEnable() => All.Add(this);
        void OnDisable() => All.Remove(this);

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => All.Clear();

        public bool HeroInside => inside;

        void Update()
        {
            var hero = Hero.Current;
            if (keepWhole != whole)
            {
                whole = keepWhole;
                if (whole) { foreach (var r in roof) if (r != null) r.enabled = true; foreach (var w in walls) if (w != null) w.enabled = true; }
                inside = false;   // (when it's let go, the next frame sorts the roof and walls out again)
            }
            if (whole) return;
            bool now = hero != null && Contains(hero.transform.position);
            if (now != inside)
            {
                inside = now;
                foreach (var r in roof) if (r != null) r.enabled = !inside;
                if (hideWhenInside != null) foreach (var g in hideWhenInside) if (g != null) g.SetActive(!inside);
                if (!inside) foreach (var w in walls) if (w != null) w.enabled = true;
            }
            if (!inside) return;

            if (cam == null) { var c = Camera.main; if (c == null) return; cam = c.transform; }
            for (int i = 0; i < walls.Length; i++)
                if (walls[i] != null)
                    walls[i].enabled = !FacesCamera(transform.TransformDirection(wallNormals[i]), cam.forward);
        }

        /// <summary>Is this point inside the room (small margin so the doorway counts as inside)?</summary>
        public bool Contains(Vector3 world)
        {
            var p = transform.InverseTransformPoint(world);
            return Mathf.Abs(p.x) <= interiorSize.x * 0.5f + 0.3f && Mathf.Abs(p.z) <= interiorSize.z * 0.5f + 0.3f && p.y > -below && p.y < Mathf.Max(4f, interiorSize.y + 0.5f);
        }

        /// <summary>A wall whose outside points back toward the camera stands between the camera and the room.</summary>
        public static bool FacesCamera(Vector3 outwardNormal, Vector3 cameraForward)
        {
            outwardNormal.y = 0f; cameraForward.y = 0f;
            if (outwardNormal.sqrMagnitude < 1e-6f || cameraForward.sqrMagnitude < 1e-6f) return false;
            return Vector3.Dot(outwardNormal.normalized, -cameraForward.normalized) > 0.2f;
        }
    }
}
