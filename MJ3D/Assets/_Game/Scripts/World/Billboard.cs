using UnityEngine;

namespace Ashvale.World
{
    /// <summary>Keeps a world-space label (building name plate) turned toward the rotating camera.</summary>
    public class Billboard : MonoBehaviour
    {
        [Tooltip("Hidden when the camera is closer than this (a plate right in front of the lens looks huge).")]
        [SerializeField] float hideCloserThan = 16f;

        Transform cam;
        Renderer rend;
        BuildingInterior building;
        float nextRoomCheck;

        /// <summary>Kept hidden by someone else (its owner is on a hidden floor of the lighthouse).</summary>
        public bool ForceHidden { get; set; }
        /// <summary>Kept hidden by a ship: its owner is in a cabin under a deck the hero isn't in.</summary>
        public bool HiddenByShip { get; set; }

        void Awake() => rend = GetComponent<Renderer>();

        void LateUpdate()
        {
            if (cam == null)
            {
                var c = Camera.main;
                if (c == null) return;
                cam = c.transform;
            }
            transform.rotation = Quaternion.LookRotation(cam.forward, Vector3.up);
            bool visible = (transform.position - cam.position).sqrMagnitude > hideCloserThan * hideCloserThan;
            // A plate inside a building shows only while the hero is in that building too (the roof hides it otherwise).
            if (Time.time >= nextRoomCheck)
            {
                nextRoomCheck = Time.time + 0.5f;
                building = null;
                foreach (var b in BuildingInterior.All) if (b.Contains(transform.position)) { building = b; break; }
            }
            if (building != null && !building.HeroInside) visible = false;
            if (ForceHidden || HiddenByShip) visible = false;
            if (visible && !NightNames.Visible(transform.position)) visible = false;   // at night, only names within reach of your light
            if (rend != null) rend.enabled = visible;
        }
    }
}
