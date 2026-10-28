using Ashvale.Core;
using Ashvale.Interaction;
using Ashvale.Player;
using UnityEngine;

namespace Ashvale.Pit
{
    /// <summary>
    /// Some prisoner, long ago, scratched a spell into this wall: marks and a few words. Right-click it and the hero
    /// stands reading for a while; often enough he makes it out and learns it, sometimes the marks swim and he has to
    /// try again. Which spell depends on the floor (built by <see cref="PitRoom"/>, stand-in strokes until step G).
    /// </summary>
    public class PitWallWriting : MonoBehaviour, IInteractable
    {
        public const float ReadSeconds = 3f, MakeOutChance = 0.6f;
        string spell;
        PitManager manager;

        public void Init(PitManager m, string skillId) { manager = m; spell = skillId; }

        public float InteractRange => 1.6f;
        public Vector3 InteractPoint => transform.position - transform.forward * 1.1f;
        public bool CanInteract => manager != null && !manager.Aboard;

        public void Interact(Hero hero)
        {
            if (hero == null || PitHero.Busy) return;
            if (PitHero.Knows(hero, spell)) { UIMessageEvent.Show("Marks you know by heart now.", new Color(0.75f, 0.7f, 0.65f)); return; }
            UIMessageEvent.Show("You trace the scratches with a finger, mouthing the words...", new Color(0.8f, 0.75f, 0.9f));
            Audio.PitSounds.WallScratch(transform.position);
            manager.StartCoroutine(PitHero.Channel(hero, () => Random.value < MakeOutChance && PitHero.Learn(hero, spell), ReadSeconds,
                                                   "The marks swim in the dark. You'll have to try again."));
        }
    }
}
