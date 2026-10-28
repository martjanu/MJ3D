using Ashvale.Core;
using Ashvale.Interaction;
using Ashvale.Player;
using UnityEngine;

namespace Ashvale.Pit
{
    /// <summary>
    /// A dead prisoner (or rat) lying on a floor of the Pit. The starving eat from it — the hero too: right-click it,
    /// and a moment later he has eaten a portion of its meat, which fills him but poisons him. A prisoner's body keeps
    /// its meat in the save (<see cref="PrisonerData.corpseMeat"/>) until the guards carry it out at the next gassing;
    /// a rat's lasts only while he stays.
    /// </summary>
    public class PitBody : MonoBehaviour, IInteractable
    {
        PitManager manager;
        PrisonerData prisoner;
        float ratMeat;
        float poisonPerPortion;

        public float Meat => prisoner != null ? prisoner.corpseMeat : ratMeat;

        /// <summary>On an object that already has a body's look (a killed prisoner or rat), or on a stand-in.</summary>
        public static PitBody Attach(GameObject go, PitManager m, PrisonerData p, float ratMeat, float poison)
        {
            if (!go.TryGetComponent(out PitBody b)) b = go.AddComponent<PitBody>();   // not ?? : a missing component is Unity's fake null
            b.manager = m; b.prisoner = p; b.ratMeat = ratMeat; b.poisonPerPortion = poison;
            return b;
        }

        public float InteractRange => 1.4f;
        public Vector3 InteractPoint => transform.position;
        public bool CanInteract => manager != null && !manager.Aboard && Meat > 0.001f;

        public void Interact(Hero hero)
        {
            if (hero == null || PitHero.Busy) return;
            string why = PitHero.CantUse(hero, PitItems.Corpse);
            if (why != null) { if (why.Length > 0) UIMessageEvent.Warn(why); return; }
            manager.StartCoroutine(PitHero.Consume(hero, EatOne));
        }

        bool EatOne()
        {
            if (Meat <= 0.001f || Hero.Current == null) return false;
            float take = Mathf.Min(1f, Meat);
            if (prisoner != null) prisoner.corpseMeat -= take; else ratMeat -= take;
            PitHero.Apply(Hero.Current, PitUse.Eat, PitItems.Corpse, poisonPerPortion * take, manager.World.Tuning);
            if (prisoner != null) PitStory.Mark(PitStory.AteTheDead);   // a man, not a rat
            if (Meat <= 0.001f) UIMessageEvent.Show("Nothing left on the bones.", new Color(0.7f, 0.65f, 0.6f));
            return true;
        }

        /// <summary>A starving prisoner eats here (off-screen rules: fills to the brim if there's enough, poisons as much).</summary>
        public void EatenBy(PrisonerData p, PitTuning t)
        {
            if (p == null || Meat <= 0.001f) return;
            float take = Mathf.Min(Meat, (1f - p.satiety) / t.portionSatiety);
            if (prisoner != null) prisoner.corpseMeat -= take; else ratMeat -= take;
            p.satiety = Mathf.Min(1f, p.satiety + take * t.portionSatiety);
            p.poison = Mathf.Min(1f, p.poison + take * poisonPerPortion);
        }
    }
}
