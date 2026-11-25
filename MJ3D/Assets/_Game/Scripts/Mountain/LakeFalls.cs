using Ashvale.Core;
using Ashvale.Interaction;
using Ashvale.Player;
using Ashvale.World;
using UnityEngine;

namespace Ashvale.Mountain
{
    /// <summary>
    /// The way back up beside the falls at the lake below the mountain (Chapter VIII; the user, 2026-11-24: "once I've
    /// unlocked it I can climb up, and it lets me back into level 6"): steps cut in the rock and iron rungs, up to the dark
    /// mouth the caves' river pours out of. Once he has been down in the caves (<see cref="CavesManager.Reached"/>) he
    /// climbs it and comes out beside the falls at the caves' far end; before that he doesn't know where it goes.
    /// </summary>
    public class LakeFalls : MonoBehaviour, IInteractable
    {
        public float InteractRange => 3f;
        public Vector3 InteractPoint => transform.position;
        public bool CanInteract => true;

        /// <summary>Can he go up (the pure rule).</summary>
        public static bool Open(bool beenDown) => beenDown;

        public void Interact(Hero hero)
        {
            var s = GameSession.Current;
            if (s == null || hero == null || !hero.IsAlive || Cinematics.Cutscene.Active) return;
            // (a save from before 2026-11-24 has no such flag: the golem's body emptied means the cave-in took him down)
            if (!Open(GreyspineStory.Has(CavesManager.Reached) || GreyspineStory.Has(MineIncident.GolemBookGiven)))
            {
                UIMessageEvent.Show("Steps cut in the rock beside the falls, and iron rungs, climb to a black mouth high up where the water pours out. Whoever cut them, it was long ago. You've no idea where it leads, and the rungs are slick with ice.");
                return;
            }
            Audio.AudioDirector.Play(Audio.SfxKind.Splash, 0.5f, 1.1f, transform.position);
            UIMessageEvent.Show("You climb the cut steps and the iced rungs beside the falls, into the river's black mouth...", new Color(0.75f, 0.85f, 1f));
            s.Travel(MineIncident.CavesScene, CavesManager.BackArrival);
        }
    }
}
