using Ashvale.Combat;
using Ashvale.Core;
using Ashvale.Interaction;
using Ashvale.Player;
using UnityEngine;

namespace Ashvale.Wildwood
{
    /// <summary>
    /// A wild hive in the pinewood's meadow (region 2): the hero breaks out a honeycomb, and the bees make him pay for
    /// it. One comb at a time; the honey is what brings the bear (<see cref="Barricade"/>).
    /// </summary>
    public class Beehive : MonoBehaviour, IInteractable
    {
        public float InteractRange => 2.4f;
        public Vector3 InteractPoint => transform.position;
        public bool CanInteract => true;

        /// <summary>The hive hums: heard from this near (m), a low drone every few seconds.</summary>
        public const float HumWithin = 14f;
        float nextHum;

        void Update()
        {
            if (Time.time < nextHum) return;
            nextHum = Time.time + 2.4f + Random.value * 1.2f;
            var hero = Hero.Current;
            if (hero == null || (hero.transform.position - transform.position).sqrMagnitude > HumWithin * HumWithin) return;
            Audio.AudioDirector.Play(Audio.SfxKind.Buzz, 0.35f, 0.5f, transform.position);
        }

        public void Interact(Hero hero)
        {
            if (hero == null || !hero.IsAlive) return;
            if (WildTasks.Count(hero, WildTasks.Honeycomb) > 0) { UIMessageEvent.Show("One comb is enough. The bees agree.", new Color(0.85f, 0.85f, 0.8f)); return; }
            if (!WildTasks.Give(hero, WildTasks.Honeycomb)) { UIMessageEvent.Warn("No room in your bag."); return; }
            Audio.AudioDirector.Play(Audio.SfxKind.Gather, 0.8f, 1.2f, transform.position);
            Audio.AudioDirector.Play(Audio.SfxKind.Buzz, 1f, 0.6f, transform.position);   // the swarm, roused
            nextHum = Time.time + 1.2f;
            hero.Damageable.ApplyDamage(DamageInfo.Simple(Mathf.Max(4f, hero.Damageable.Health.Max * 0.05f), DamageType.Physical, gameObject));
            UIMessageEvent.Show("You break out a dripping comb and run for it, bees in your hair. It smells of summer from ten paces. Something with a nose would smell it from a mile.", new Color(0.95f, 0.85f, 0.5f));
        }
    }
}
