using Ashvale.Combat;
using Ashvale.Core;
using Ashvale.Interaction;
using Ashvale.Player;
using UnityEngine;

namespace Ashvale.Dungeon
{
    /// <summary>Stairs between floors. Right-click to walk over and use them.</summary>
    public class Stairs : MonoBehaviour, IInteractable
    {
        public int direction;   // +1 = down (deeper), -1 = up
        public DungeonManager manager;

        public float InteractRange => 2.4f;
        public Vector3 InteractPoint => transform.position;
        public bool CanInteract => manager != null && !manager.IsLoading;
        public void Interact(Hero hero)
        {
            if (!AI.EnemyAI.CheckSafeToLeave(hero.transform.position)) return;
            manager.Travel(direction);
        }
    }
}
