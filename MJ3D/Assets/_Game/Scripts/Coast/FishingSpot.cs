using Ashvale.Core;
using Ashvale.Interaction;
using Ashvale.Player;
using UnityEngine;

namespace Ashvale.Coast
{
    /// <summary>A place to fish from (a pier end, the quay, later the rowboat). Needs a fishing rod in the bag.</summary>
    public class FishingSpot : MonoBehaviour, IInteractable
    {
        public enum Water { Pier, Deep, Pond }

        public string label = "the pier";
        public Water water = Water.Pier;
        [Tooltip("How far out the line lands (along this spot's forward).")]
        public float castDistance = 7f;
        public float range = 3.2f;
        [Tooltip("Somebody's rod is already here (the crewmate's, propped at the rail): no rod of your own needed.")]
        public bool rodHere;
        [Tooltip("The water surface here; NaN = the Saltreach sea level.")]
        public float waterLevel = float.NaN;

        public float InteractRange => range;
        public Vector3 InteractPoint => transform.position;
        public bool CanInteract => !FishingGame.Running;

        /// <summary>Where the bobber lands: out in front of the spot, on the sea surface.</summary>
        public Vector3 BobberPoint
        {
            get
            {
                var p = transform.position + transform.forward * castDistance;
                p.y = (float.IsNaN(waterLevel) ? SaltreachMap.SeaLevel : waterLevel) + 0.05f;
                return p;
            }
        }

        public void Interact(Hero hero)
        {
            if (hero == null || !hero.IsAlive || FishingGame.Running || Cinematics.Cutscene.Active) return;
            var inv = hero.GetComponent<HeroInventory>();
            if (!rodHere)
            {
                if (inv == null || !inv.HasFishingRod()) { UIMessageEvent.Show("Good water for fishing — if only you had a rod."); return; }
                if (!inv.HoldingFishingRod) { UIMessageEvent.Show("Take the fishing rod in your hands first (equip it), then click the water."); return; }
            }
            if (AI.EnemyAI.AwakeEnemyNear(hero.transform.position, 14f)) { UIMessageEvent.Warn("Not with enemies this close!"); return; }
            FishingGame.Begin(hero, this);
        }
    }
}
