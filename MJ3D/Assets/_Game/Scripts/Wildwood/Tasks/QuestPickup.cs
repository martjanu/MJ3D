using Ashvale.Core;
using Ashvale.Interaction;
using Ashvale.Player;
using UnityEngine;

namespace Ashvale.Wildwood
{
    /// <summary>
    /// Something a task needs, lying where it would be (a coil of rope on a hut's wall, a bundle of planks at the
    /// woodcutters' camp, the fenwort on the mere's island): click to take it, once (<see cref="KeyPrefix"/> + id).
    /// </summary>
    public class QuestPickup : MonoBehaviour, IInteractable
    {
        public const string KeyPrefix = "ch7_got_";
        public string id;
        public string itemId;
        public string line = "You take it.";
        /// <summary>Hidden once taken (the thing itself: a coil, a bundle, a plant).</summary>
        public GameObject visual;

        public float InteractRange => 2.4f;
        public Vector3 InteractPoint => transform.position;
        public bool CanInteract => !Taken;
        public bool Taken => WildTasks.Has(KeyPrefix + id);

        /// <summary>How wide the thing is to a click (m): a plant among the grass is a small thing to hit.</summary>
        public const float ClickRadius = 1.3f;
        ParticleSystem glint;

        void Start()
        {
            if (visual != null) visual.SetActive(!Taken);
            var sc = GetComponent<SphereCollider>();
            if (sc != null && sc.radius < ClickRadius) sc.radius = ClickRadius;
            if (!Taken) Glint();
        }

        /// <summary>A few slow sparks rising off it (the user, 2026-11-14, at the fenwort: "it's only a model, I can't
        /// take it": he could not tell the one plant that can be taken from the growth round it): this is the thing
        /// the task wants, and it can be picked up.</summary>
        void Glint()
        {
            var go = new GameObject("Glint"); go.transform.SetParent(transform, false); go.transform.localPosition = Vector3.up * 0.25f;
            glint = go.AddComponent<ParticleSystem>();
            glint.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var m = glint.main; m.loop = true; m.startLifetime = new ParticleSystem.MinMaxCurve(1.1f, 1.8f); m.startSpeed = new ParticleSystem.MinMaxCurve(0.25f, 0.5f);
            m.startSize = new ParticleSystem.MinMaxCurve(0.1f, 0.2f); m.maxParticles = 40; m.simulationSpace = ParticleSystemSimulationSpace.World;
            m.startColor = new Color(1f, 0.9f, 0.55f, 0.95f);
            var em = glint.emission; em.rateOverTime = 12f;
            var sh = glint.shape; sh.shapeType = ParticleSystemShapeType.Circle; sh.radius = 0.45f; sh.rotation = new Vector3(-90f, 0f, 0f);
            var col = glint.colorOverLifetime; col.enabled = true;
            var g = new Gradient();
            g.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                      new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.25f), new GradientAlphaKey(0f, 1f) });
            col.color = g;
            go.GetComponent<ParticleSystemRenderer>().sharedMaterial = VFX.VfxAssets.Mat(VFX.VfxAssets.Spark, VFX.VfxBlend.Additive, 3f);
            glint.Play();
        }

        public void Interact(Hero hero)
        {
            if (Taken || hero == null || !hero.IsAlive) return;
            if (!WildTasks.Give(hero, itemId)) { UIMessageEvent.Warn("No room in your bag."); return; }
            WildwoodStory.Mark(KeyPrefix + id);
            WildWay.Now();
            if (visual != null) visual.SetActive(false);
            if (glint != null) Destroy(glint.gameObject);
            Audio.AudioDirector.Play(Audio.SfxKind.Pickup, 0.7f, 1f, transform.position);
            UIMessageEvent.Show(line, new Color(0.8f, 0.9f, 0.7f));
        }
    }
}
