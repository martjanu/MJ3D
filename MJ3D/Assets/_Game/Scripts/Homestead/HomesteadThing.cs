using Ashvale.Interaction;
using Ashvale.Player;
using UnityEngine;

namespace Ashvale.Homestead
{
    /// <summary>
    /// Something on the homestead the hero can use: the bed, the pantry, the cellar hatch and its ladder, the chest,
    /// the harness peg, the apple tree, the berry bush, the horse. Clicking it hands the id to the
    /// <see cref="HomesteadManager"/>, which knows what each one does at this point of the tutorial.
    /// </summary>
    public class HomesteadThing : MonoBehaviour, IInteractable
    {
        public string id;
        public string label;
        public float range = 2.4f;
        [Tooltip("Where the hero walks to (the thing's own position when zero).")]
        public Vector3 standAt;

        public float InteractRange => range;
        public Vector3 InteractPoint => standAt != Vector3.zero ? transform.TransformPoint(standAt) : transform.position;
        public bool CanInteract => HomesteadManager.Current != null;

        public void Interact(Hero hero)
        {
            if (HomesteadManager.Current != null) HomesteadManager.Current.Use(id, hero, this);
        }
    }
}
