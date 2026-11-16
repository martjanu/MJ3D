using Ashvale.Player;
using UnityEngine;

namespace Ashvale.Mountain
{
    /// <summary>Under a roof in the mountains (his house in Emberfall, a hut): while the hero stands inside this box the
    /// cold and the snow stay out and he dries (<see cref="MountainClimate.Sheltered"/>). The box is the collider's bounds.</summary>
    [RequireComponent(typeof(BoxCollider))]
    public class ShelterZone : MonoBehaviour
    {
        /// <summary>The guest house: its roof keeps the cold out only while this hearth burns. Out, it is a cold roof
        /// (<see cref="MountainClimate.ColdRoof"/>): no snow, no wind, warmer than the open, and still cold.</summary>
        public GuestHearth hearth;
        BoxCollider box;
        bool inside;

        void Awake() { box = GetComponent<BoxCollider>(); box.isTrigger = true; }
        void OnDisable() { if (inside) { inside = false; MountainClimate.Sheltered = false; if (hearth != null) MountainClimate.ColdRoof = false; } }

        void Update()
        {
            var hero = Hero.Current;
            bool now = false;
            if (hero != null)
            {
                Vector3 l = transform.InverseTransformPoint(hero.transform.position) - box.center, half = box.size * 0.5f;
                now = Mathf.Abs(l.x) <= half.x && Mathf.Abs(l.y) <= half.y + 1f && Mathf.Abs(l.z) <= half.z;
            }
            if (hearth != null) MountainClimate.ColdRoof = now && !hearth.Lit;
            if (now == inside) return;
            inside = now;
            MountainClimate.Sheltered = now;
        }
    }
}
