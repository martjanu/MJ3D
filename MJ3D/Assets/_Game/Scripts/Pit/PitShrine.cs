using System.Collections;
using Ashvale.Core;
using Ashvale.Interaction;
using Ashvale.Player;
using UnityEngine;

namespace Ashvale.Pit
{
    /// <summary>
    /// The prisoners' shrine on a shrine floor (2026-11-07, <see cref="PitFloors"/>): right-click it and he kneels and
    /// prays a while. Once a day it does him some good: a little health (5 % of his max) and a little poison out (5 %).
    /// Candlelight round it.
    /// </summary>
    public class PitShrine : MonoBehaviour, IInteractable
    {
        public const float Heal = 0.05f, Cure = 0.05f;
        PitManager manager;
        bool praying;

        public void Init(PitManager m)
        {
            manager = m;
            var l = new GameObject("Candlelight").AddComponent<Light>();
            l.transform.SetParent(transform, false); l.transform.localPosition = new Vector3(0f, 1.1f, 0.6f);
            l.type = LightType.Point; l.color = new Color(1f, 0.7f, 0.4f); l.range = 5f; l.intensity = 1.6f; l.shadows = LightShadows.None;
        }

        public float InteractRange => 1.8f;
        public Vector3 InteractPoint => transform.position + transform.forward * 0.9f;
        public bool CanInteract => manager != null && !manager.Aboard && !praying;

        public void Interact(Hero hero)
        {
            if (hero == null || !CanInteract || PitHero.Busy) return;
            StartCoroutine(Pray(hero));
        }

        IEnumerator Pray(Hero hero)
        {
            praying = true;
            var anim = hero.GetComponentInChildren<Animator>();
            hero.Movement.Stop();
            var to = transform.position - hero.transform.position; to.y = 0f;
            if (to.sqrMagnitude > 0.01f) hero.transform.rotation = Quaternion.LookRotation(to);
            if (AnimCue.HasState(hero.transform, "Mx_Pray")) AnimCue.Fire(anim, "Mx_Pray", "SitFloor"); else AnimCue.Fire(anim, "SitFloor", "Interact");
            UIMessageEvent.Show("You kneel among the candle stubs. Someone has scratched names into the stones. You add nothing; you just breathe.", new Color(0.85f, 0.8f, 0.7f));
            yield return new WaitForSeconds(3f);
            AnimCue.Fire(anim, "Stand", null);
            var d = manager.World.Data;
            if (d.lastPrayDay == d.day) UIMessageEvent.Show("The quiet helps. That's all it does today.", new Color(0.75f, 0.72f, 0.66f));
            else
            {
                d.lastPrayDay = d.day;
                var hp = hero.Damageable.Health; hp.Restore(hp.Max * Heal);
                if (Survival.HeroPoison.Current != null) Survival.HeroPoison.Current.Cure(Cure);
                UIMessageEvent.Show("You get up steadier than you knelt. Something eases in you.", new Color(0.85f, 0.85f, 0.7f));
            }
            praying = false;
        }
    }
}
