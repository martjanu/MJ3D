using Ashvale.VFX;
using UnityEngine;

namespace Ashvale.Throne
{
    /// <summary>
    /// The shadow form (build plan §7c): an earlier boss raised by the Sceptre of Shades wears its own model, but black,
    /// with a violet rim, black flames licking off it and a cold violet light. One shared look for all ten, so no new
    /// boss models are needed. Also the black flames themselves (the pillars' tops, Morwen's blaze, the burning of the
    /// crewmate): real particles, never a primitive.
    /// </summary>
    public static class ShadowForm
    {
        public static readonly Color Body = new Color(0.05f, 0.035f, 0.08f), Rim = new Color(0.55f, 0.28f, 1f), Flame = new Color(0.09f, 0.03f, 0.14f, 0.92f);
        static MaterialPropertyBlock block;

        /// <summary>Turn <paramref name="root"/> (a spawned boss's visual) into a shadow of itself.</summary>
        public static void Apply(GameObject root, float size)
        {
            if (root == null) return;
            if (block == null) block = new MaterialPropertyBlock();
            foreach (var r in root.GetComponentsInChildren<Renderer>(true))
            {
                if (r is ParticleSystemRenderer) continue;
                for (int i = 0; i < Mathf.Max(1, r.sharedMaterials.Length); i++)
                {
                    r.GetPropertyBlock(block, i);
                    block.SetColor("_BaseColor", Body);
                    block.SetColor("_Color", Body);
                    block.SetColor("_EmissionColor", Rim * 0.35f);
                    r.SetPropertyBlock(block, i);
                }
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
            }
            BlackFlames(root.transform, Vector3.up * size * 0.6f, size * 0.55f, size * 0.7f, 26f);
            var l = new GameObject("Shadow Light").AddComponent<Light>();
            l.transform.SetParent(root.transform, false); l.transform.localPosition = Vector3.up * size * 0.9f;
            l.type = LightType.Point; l.range = 3f + size * 2.5f; l.intensity = 1.6f; l.color = Rim; l.shadows = LightShadows.None;
        }

        /// <summary>Black flames rising from a disc of <paramref name="radius"/> at <paramref name="local"/> under
        /// <paramref name="parent"/>: dark, smoky tongues (alpha) over a thin violet glow at their roots (additive), so they
        /// read against stone and against the dark alike.</summary>
        public static GameObject BlackFlames(Transform parent, Vector3 local, float radius, float size, float rate)
        {
            var root = new GameObject("Black Flames");
            root.transform.SetParent(parent, false);
            root.transform.localPosition = local;
            Layer(root.transform, "Glow", VfxAssets.Glow, VfxBlend.Additive, Rim * 0.6f, radius, size * 1.2f, rate * 0.4f, 0.6f, 0.4f, false);
            Layer(root.transform, "Tongues", VfxAssets.Flame, VfxBlend.Alpha, Flame, radius, size, rate, 1.1f, 1.6f, true);
            Layer(root.transform, "Smoke", VfxAssets.Smoke, VfxBlend.Alpha, new Color(0.04f, 0.02f, 0.06f, 0.5f), radius, size * 1.6f, rate * 0.35f, 2.2f, 1.1f, true);
            return root;
        }

        static void Layer(Transform parent, string name, string tex, VfxBlend blend, Color c, float radius, float size, float rate, float life, float speed, bool sheet)
        {
            var g = new GameObject(name); g.transform.SetParent(parent, false);
            var ps = g.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = ps.main;
            main.loop = true; main.playOnAwake = true; main.startLifetime = new ParticleSystem.MinMaxCurve(life * 0.7f, life * 1.2f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(speed * 0.6f, speed); main.startSize = new ParticleSystem.MinMaxCurve(size * 0.6f, size);
            main.startColor = c; main.maxParticles = 220; main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.startRotation = new ParticleSystem.MinMaxCurve(-0.4f, 0.4f);
            var em = ps.emission; em.rateOverTime = rate;
            var sh = ps.shape; sh.shapeType = ParticleSystemShapeType.Circle; sh.radius = Mathf.Max(0.05f, radius); sh.rotation = new Vector3(-90f, 0f, 0f);
            var vel = ps.velocityOverLifetime; vel.enabled = true; vel.space = ParticleSystemSimulationSpace.World; vel.y = new ParticleSystem.MinMaxCurve(speed * 0.4f, speed * 0.9f);
            vel.x = new ParticleSystem.MinMaxCurve(0f, 0f); vel.z = new ParticleSystem.MinMaxCurve(0f, 0f);
            var col = ps.colorOverLifetime; col.enabled = true;
            var grad = new Gradient();
            grad.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                         new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.15f), new GradientAlphaKey(0.7f, 0.6f), new GradientAlphaKey(0f, 1f) });
            col.color = grad;
            var sz = ps.sizeOverLifetime; sz.enabled = true; sz.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 0.7f, 1f, 1.2f));
            if (sheet) { var ts = ps.textureSheetAnimation; ts.enabled = true; ts.numTilesX = 4; ts.numTilesY = 4; }
            var r = g.GetComponent<ParticleSystemRenderer>();
            r.sharedMaterial = VfxAssets.Mat(tex, blend, blend == VfxBlend.Additive ? 1.6f : 1f);
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            ps.Play();
        }

        /// <summary>A burst of black fire (a pillar coming down, the crewmate burned, the amulet waking).</summary>
        public static void Burst(Vector3 at, float radius)
        {
            SpellVfx.Burst(at, radius, Rim);
            var g = new GameObject("Black Fire Burst");
            g.transform.position = at;
            BlackFlames(g.transform, Vector3.zero, radius * 0.6f, radius * 1.2f, 120f);
            Object.Destroy(g, 2.2f);
            foreach (var ps in g.GetComponentsInChildren<ParticleSystem>()) { var em = ps.emission; em.rateOverTime = 0f; ps.Emit(Mathf.RoundToInt(20 * radius)); }
        }
    }
}
