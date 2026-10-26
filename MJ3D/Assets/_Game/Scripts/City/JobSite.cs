using Ashvale.Core;
using Ashvale.Interaction;
using Ashvale.Player;
using UnityEngine;

namespace Ashvale.City
{
    /// <summary>
    /// A place a Chapter V guild job uses: the bell tower's door, the stair down from the belfry, the river grate, the
    /// catacombs gate. Clicking it asks the job that owns <see cref="id"/> (<see cref="Handlers"/>); with nobody to answer
    /// it shows <see cref="idleMessage"/>.
    /// </summary>
    public class JobSite : MonoBehaviour, IInteractable
    {
        public string id;
        [TextArea] public string idleMessage;
        public float range = 2.6f;

        public float InteractRange => range;
        public Vector3 InteractPoint => transform.position;
        public bool CanInteract => true;

        /// <summary>Site id → what a click does. A handler returns false to fall back to the idle message.</summary>
        public static readonly System.Collections.Generic.Dictionary<string, System.Func<Hero, bool>> Handlers = new System.Collections.Generic.Dictionary<string, System.Func<Hero, bool>>();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => Handlers.Clear();

        public static JobSite Find(string siteId)
        {
            foreach (var s in FindObjectsByType<JobSite>(FindObjectsSortMode.None)) if (s.id == siteId) return s;
            return null;
        }

        public void Interact(Hero hero)
        {
            if (Handlers.TryGetValue(id ?? "", out var h) && h != null && h(hero)) return;
            if (!string.IsNullOrEmpty(idleMessage)) UIMessageEvent.Show(idleMessage, new Color(0.85f, 0.8f, 0.7f));
        }
    }
}
