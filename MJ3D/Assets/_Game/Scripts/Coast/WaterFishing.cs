using Ashvale.Core;
using Ashvale.Player;
using UnityEngine;
using UnityEngine.AI;

namespace Ashvale.Coast
{
    /// <summary>
    /// Fishing anywhere out over the water: with the rod in your hands, stand out on a pier or the breakwater
    /// (well away from the shore) and click the water — the hero casts right there. Deeper water off the breakwater
    /// and the lighthouse has the deep-water catch.
    /// </summary>
    public class WaterFishing : MonoBehaviour
    {
        const float MinCast = 3f, MaxCast = 15f;
        FishingSpot temp;

        void Update()
        {
            if (temp != null && !FishingGame.Running) { Destroy(temp.gameObject); temp = null; }
            var hero = Hero.Current;
            if (hero == null || !hero.IsAlive || FishingGame.Running || Cinematics.Cutscene.Active) return;
            if (!GameInput.SelectPressed && !GameInput.MovePressed) return;
            var inv = hero.GetComponent<HeroInventory>();
            if (inv == null || !inv.HoldingFishingRod) return;
            var cam = Camera.main;
            if (cam == null) return;

            // where on the sea surface did the click land?
            var ray = GameInput.MouseRay(cam);
            var sea = new Plane(Vector3.up, new Vector3(0f, SaltreachMap.SeaLevel, 0f));
            if (!sea.Raycast(ray, out float enter)) return;
            Vector3 at = ray.GetPoint(enter);
            // a click on the ground (a pier deck, the quay) is a walk, not a cast
            if (Physics.Raycast(ray, out var hit, enter, Layers.GroundMask, QueryTriggerInteraction.Ignore)) return;
            if (NavMesh.SamplePosition(at, out _, 1.2f, NavMesh.AllAreas)) return;

            Vector3 hp = hero.transform.position;
            if (!OutOverWater(hp)) { UIMessageEvent.Show("Too close to the shore — go out on a pier or the breakwater to fish."); return; }
            Vector3 d = at - hp; d.y = 0f;
            float dist = d.magnitude;
            if (dist < MinCast || dist > MaxCast) { UIMessageEvent.Show(dist < MinCast ? "Cast a little further out." : "Too far to cast — get closer to that water."); return; }

            hero.Movement.Stop();
            var go = new GameObject("Cast (water)");
            go.transform.position = hp;
            go.transform.rotation = Quaternion.LookRotation(d);
            temp = go.AddComponent<FishingSpot>();
            temp.castDistance = dist;
            temp.label = "the water";
            temp.water = DeepWater(hp) ? FishingSpot.Water.Deep : FishingSpot.Water.Pier;
            FishingGame.Begin(hero, temp);
        }

        /// <summary>Out on a pier, the breakwater or the lighthouse rock — not standing on the quay.</summary>
        public static bool OutOverWater(Vector3 p) => AtSea || p.z > SaltreachMap.QuayZ + 3f;

        /// <summary>Aboard a ship at sea (Chapter IV): all of it is deep water, cast from the rail.</summary>
        public static bool AtSea { get; set; }

        static bool DeepWater(Vector3 p) => AtSea || p.z > SaltreachMap.PierEndZ - 2f || p.x > 125f;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => AtSea = false;
    }
}
