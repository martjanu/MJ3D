using Ashvale.Core;
using Ashvale.Interaction;
using Ashvale.Player;
using Ashvale.World;
using UnityEngine;

namespace Ashvale.Mountain
{
    /// <summary>
    /// The end of the caves (Chapter VIII): the underground river pours over a lip into the dark. Jump into its current
    /// and it carries you out — down through the mountain and out into the lake at the foot of the mountain, soaked to the
    /// bone (the Foothills, entry 3, since 2026-11-24; it was below Emberfall).
    /// </summary>
    public class WaterfallExit : MonoBehaviour, IInteractable
    {
        public const string Arrival = "lake_exit";

        public float InteractRange => 3.5f;
        public Vector3 InteractPoint => transform.position;
        public bool CanInteract => true;

        public void Interact(Hero hero)
        {
            var s = GameSession.Current;
            if (s == null) return;
            if (Cinematics.Cutscene.Active) return;
            Cinematics.WaterfallScene.Play(transform, () =>
            {
                var h = Hero.Current;
                if (h != null && h.TryGetComponent(out Survival.HeroWetness w)) w.Soak(1f);
                if (GameSession.Current != null) GameSession.Current.Travel(GameSession.GreyspineScene, Arrival);
            });
        }
    }
}
