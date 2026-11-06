using Ashvale.AI;
using Ashvale.Core;
using Ashvale.Interaction;
using Ashvale.Player;
using UnityEngine;

namespace Ashvale.Pit
{
    /// <summary>
    /// A blind fish in one of the Bottom's black pools: it circles slowly in the water. Right-click it and the hero
    /// snatches at it with a free hand: about half the time he has it (raw blind fish, food that is a little off), else it
    /// darts away and comes back round. A pool holds its fish for the day; one caught is gone until tomorrow
    /// (<see cref="PitManager"/> counts them).
    /// </summary>
    public class PitFish : MonoBehaviour, IInteractable
    {
        public const float CatchChance = 0.5f, Portions = 1f, Poison = 0.05f;

        PitManager manager;
        Vector3 centre;
        float radius, angle, speed, dart;
        System.Action caught;

        public static PitFish Spawn(PitManager m, Transform parent, Vector3 poolCentre, float poolRadius, int layer, System.Action onCaught)
        {
            var go = new GameObject("Blind Fish") { layer = layer };
            go.transform.SetParent(parent, false);
            var f = go.AddComponent<PitFish>();
            f.manager = m; f.centre = poolCentre; f.radius = poolRadius; f.caught = onCaught;
            f.angle = Random.value * Mathf.PI * 2f; f.speed = Random.Range(0.35f, 0.6f) * (Random.value < 0.5f ? -1f : 1f);
            CreatureVisual.Build(CreatureKind.BlindFish, go.transform, new Color(0.9f, 0.86f, 0.84f), 1f, "BlindFish");
            var col = go.AddComponent<SphereCollider>(); col.radius = 0.35f; col.center = new Vector3(0f, 0.15f, 0f);
            f.Place();
            return f;
        }

        void Place()
        {
            var p = centre + new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle)) * radius;
            var ahead = centre + new Vector3(Mathf.Cos(angle + Mathf.Sign(speed) * 0.2f), 0f, Mathf.Sin(angle + Mathf.Sign(speed) * 0.2f)) * radius;
            transform.position = p;
            if ((ahead - p).sqrMagnitude > 0.0001f) transform.rotation = Quaternion.LookRotation(ahead - p);
        }

        void Update()
        {
            dart = Mathf.MoveTowards(dart, 0f, Time.deltaTime);
            angle += speed * (1f + dart * 4f) * Time.deltaTime / Mathf.Max(0.3f, radius);
            Place();
        }

        public float InteractRange => 1.6f;
        public Vector3 InteractPoint => transform.position;
        public bool CanInteract => manager != null && !manager.Aboard;

        public void Interact(Hero hero)
        {
            if (manager == null) return;
            Audio.PitSounds.FishCaught(transform.position);
            if (Random.value >= CatchChance) { dart = 1f; UIMessageEvent.Show("Your hand closes on black water. It's gone — then back, circling.", new Color(0.75f, 0.8f, 0.85f)); return; }
            var fish = new DishData { id = PitItems.BlindFish, portions = Portions, poison = Poison, sector = -1 };
            if (PitItems.Take(manager.World.Data, fish) == null) { UIMessageEvent.Warn("Your hands and pockets are full."); return; }
            UIMessageEvent.Show("You have it: a blind fish, pale and cold, still twisting.", new Color(0.8f, 0.85f, 0.9f));
            manager.HandsChanged();
            PitStory.Mark(PitStory.FishCaught);
            caught?.Invoke();
            Destroy(gameObject);
        }
    }
}
