using Ashvale.Player;
using UnityEngine;

namespace Ashvale.Throne
{
    /// <summary>
    /// Chapter XII's props on people (Blender models in Resources/ThroneProps, held weapons in Resources/HeldWeapons): the
    /// Sceptre of Shades in Morwen's hand; the Ember of Night at her throat; Gravesong; the crown; violet crystal spears out
    /// of the floor; her shield, a shell of violet light (particles, not a mesh).
    /// </summary>
    public static class ThroneProps
    {
        public const string Sceptre = "item_c12_sceptre", Ember = "TP_EmberOfNight", Crown = "TP_Crown", Spike = "TP_CrystalSpike";

        /// <summary>An item held in the right hand of an actor or body (<paramref name="root"/> or its visual child).</summary>
        public static void Hold(Transform root, string itemId)
        {
            if (root == null) return;
            var vis = root.childCount > 0 ? root.GetChild(0).gameObject : root.gameObject;
            HeldGear.Dress(vis, itemId, null);
        }

        static Transform Bone(Transform root, string name)
        {
            foreach (var t in root.GetComponentsInChildren<Transform>(true)) if (t.name == name) return t;
            return null;
        }

        /// <summary>A small model worn on the body: the Ember at the torso's front, the crown on the head.</summary>
        public static GameObject Wear(Transform root, string model)
        {
            if (root == null) return null;
            KayKitRig.Ensure(root.gameObject);
            var src = Resources.Load<GameObject>("ThroneProps/" + model);
            bool head = model == Crown;
            var bone = Bone(root, head ? "head" : "torso");
            var g = src != null ? Object.Instantiate(src) : new GameObject(model);
            g.name = model;
            foreach (var c in g.GetComponentsInChildren<Collider>()) Object.Destroy(c);
            if (bone != null)
            {
                g.transform.SetParent(bone, false);
                g.transform.localPosition = head ? new Vector3(0f, 0.32f, 0f) : new Vector3(0f, 0.18f, 0.2f);
                g.transform.localRotation = Quaternion.identity;
                // world-metre size whatever the bone's scale
                var ls = bone.lossyScale; g.transform.localScale = new Vector3(1f / Mathf.Max(0.001f, ls.x), 1f / Mathf.Max(0.001f, ls.y), 1f / Mathf.Max(0.001f, ls.z));
            }
            else { g.transform.SetParent(root, false); g.transform.localPosition = Vector3.up * (head ? 1.85f : 1.35f) + (head ? Vector3.zero : Vector3.forward * 0.2f); }
            if (!head)
            {
                var l = new GameObject("Ember Glow").AddComponent<Light>();
                l.transform.SetParent(g.transform, false);
                l.type = LightType.Point; l.range = 2.4f; l.intensity = 2.4f; l.color = ShadowForm.Rim; l.shadows = LightShadows.None;
            }
            return g;
        }

        /// <summary>Her shield in phase 1: a shell of violet light round her, shimmering (particles on a sphere's surface).</summary>
        public static GameObject Shield(Transform parent, float radius)
        {
            var g = new GameObject("Shadow Shield");
            g.transform.SetParent(parent, false);
            g.transform.localPosition = Vector3.up * 1.1f;
            var ps = g.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = ps.main; main.loop = true; main.startLifetime = 1.4f; main.startSpeed = 0f; main.startSize = new ParticleSystem.MinMaxCurve(0.25f, 0.55f);
            main.startColor = new Color(ShadowForm.Rim.r, ShadowForm.Rim.g, ShadowForm.Rim.b, 0.55f); main.maxParticles = 900; main.simulationSpace = ParticleSystemSimulationSpace.Local;
            var em = ps.emission; em.rateOverTime = 520f;
            var sh = ps.shape; sh.shapeType = ParticleSystemShapeType.Sphere; sh.radius = radius; sh.radiusThickness = 0f;
            var col = ps.colorOverLifetime; col.enabled = true;
            var grad = new Gradient();
            grad.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) }, new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.3f), new GradientAlphaKey(0f, 1f) });
            col.color = grad;
            var r = g.GetComponent<ParticleSystemRenderer>();
            r.sharedMaterial = VFX.VfxAssets.Mat(VFX.VfxAssets.Glow, VFX.VfxBlend.Additive, 1.4f);
            ps.Play();
            var l = new GameObject("Shield Light").AddComponent<Light>();
            l.transform.SetParent(g.transform, false);
            l.type = LightType.Point; l.range = radius * 4f; l.intensity = 2f; l.color = ShadowForm.Rim; l.shadows = LightShadows.None;
            return g;
        }

        /// <summary>A violet crystal spear bursting up out of the floor, then crumbling (its model; a burst until it exists).</summary>
        public static void CrystalSpike(Vector3 at, float height)
        {
            var src = Resources.Load<GameObject>("ThroneProps/" + Spike);
            VFX.SpellVfx.Burst(at + Vector3.up * 0.4f, 1.6f, ShadowForm.Rim);
            if (src == null) return;
            var g = Object.Instantiate(src, at, Quaternion.Euler(Random.Range(-8f, 8f), Random.Range(0f, 360f), Random.Range(-8f, 8f)));
            g.AddComponent<SpikeLife>().height = height;
        }

        class SpikeLife : MonoBehaviour
        {
            public float height = 2.4f;
            float t;
            Vector3 baseScale;
            void Start() { baseScale = transform.localScale; transform.localScale = new Vector3(baseScale.x, 0.01f, baseScale.z); }
            void Update()
            {
                t += Time.deltaTime;
                float k = t < 0.15f ? t / 0.15f : t < 1.6f ? 1f : Mathf.Max(0f, 1f - (t - 1.6f) / 0.5f);
                transform.localScale = new Vector3(baseScale.x, baseScale.y * Mathf.Max(0.01f, k) * height / 2.4f, baseScale.z);
                if (t > 2.15f) Destroy(gameObject);
            }
        }
    }
}
