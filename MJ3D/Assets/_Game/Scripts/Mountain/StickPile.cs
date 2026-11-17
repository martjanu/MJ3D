using Ashvale.Core;
using Ashvale.Interaction;
using Ashvale.Player;
using UnityEngine;

namespace Ashvale.Mountain
{
    /// <summary>Dry fallen wood under the trees: a handful of sticks for a fire. It's there again a day later.</summary>
    public class StickPile : MonoBehaviour, IInteractable
    {
        public const string SticksItem = "item_sticks";
        public int count = 3;
        float readyAtHour = -1f;
        Renderer[] looks;

        public float InteractRange => 2.4f;
        public Vector3 InteractPoint => transform.position;
        public bool CanInteract => Now() >= readyAtHour;

        ParticleSystem glints;

        /// <summary>
        /// Plain to see and to pick up (the user, 2026-11-18: "the piles of sticks must be clearly visible and pickable"):
        /// the bundle half again as big and lifted out of the snow, a wide click target, a few warm glints over it while
        /// there's wood to take, and its name under the mouse (<see cref="VeinHover"/>).
        /// </summary>
        void Awake()
        {
            foreach (Transform c in transform) { c.localScale *= 1.6f; c.localPosition += Vector3.up * 0.06f; }
            looks = GetComponentsInChildren<Renderer>();
            if (TryGetComponent(out SphereCollider col)) { col.radius = Mathf.Max(col.radius, 1f); col.center = Vector3.up * 0.35f; }
            var go = new GameObject("Glints"); go.transform.SetParent(transform, false); go.transform.localPosition = Vector3.up * 0.35f;
            glints = go.AddComponent<ParticleSystem>();
            glints.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var m = glints.main; m.loop = true; m.startLifetime = new ParticleSystem.MinMaxCurve(0.4f, 0.8f); m.startSpeed = 0f;
            m.startSize = new ParticleSystem.MinMaxCurve(0.12f, 0.22f); m.maxParticles = 20; m.simulationSpace = ParticleSystemSimulationSpace.Local;
            m.startColor = new Color(1f, 0.78f, 0.45f);
            var em = glints.emission; em.rateOverTime = 5f;
            var sh = glints.shape; sh.shapeType = ParticleSystemShapeType.Sphere; sh.radius = 0.5f;
            var colr = glints.colorOverLifetime; colr.enabled = true;
            var g = new Gradient();
            g.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                      new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.3f), new GradientAlphaKey(0f, 1f) });
            colr.color = g;
            var r = go.GetComponent<ParticleSystemRenderer>(); r.sharedMaterial = VFX.VfxAssets.Mat(VFX.VfxAssets.Spark, VFX.VfxBlend.Additive, 2.5f);
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            glints.Play();
            VeinHover.Ensure();
        }

        /// <summary>The hover label.</summary>
        public string Label() => "<b>Dry sticks</b>\nGather them: " + count + " for a fire.";

        static float Now() { var s = World.GameSession.Current; return s != null && s.Clock != null ? (s.Clock.Day - 1) * 24f + s.Clock.Hour : Time.time / 37.5f; }

        void Update()
        {
            bool show = Now() >= readyAtHour;
            if (looks != null && looks.Length > 0 && looks[0].enabled != show) foreach (var r in looks) r.enabled = show;
            if (glints != null) { if (show && !glints.isPlaying) glints.Play(); else if (!show && glints.isPlaying) glints.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear); }
        }

        public void Interact(Hero hero)
        {
            if (Now() < readyAtHour) return;
            if (!Services.TryGet(out Items.GameDatabase db)) return;
            var def = db.FindItem(SticksItem);
            var inv = hero.GetComponent<HeroInventory>();
            if (def == null || inv == null) return;
            if (inv.Add(new Items.ItemInstance(def, count)) <= 0) return;
            readyAtHour = Now() + 24f;
            UIMessageEvent.Show("You gather an armful of dry sticks (" + count + ").", new Color(0.85f, 0.75f, 0.55f));
            Audio.AudioDirector.Play(Audio.SfxKind.WoodSnap, 0.5f, 1.1f);
        }
    }
}
