using System.Collections;
using UnityEngine;

namespace Ashvale.VFX
{
    /// <summary>
    /// Water effects for the Saltreach spells and the sea: splashes (droplets thrown up and falling back, a foam
    /// ring, mist), a geyser column, a whirlpool spiral and a rolling wave. Built from shared particle materials;
    /// each burst cleans itself up.
    /// </summary>
    public static class WaterVfx
    {
        public static readonly Color Deep = new Color(0.12f, 0.42f, 0.75f), Foam = new Color(0.85f, 0.95f, 1f), Spray = new Color(0.55f, 0.8f, 1f);

        static ParticleSystem System(string name, Vector3 at, float life, int max, string tex, VfxBlend blend, float intensity = 1f)
        {
            var go = new GameObject(name);
            go.transform.position = at;
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var m = ps.main; m.loop = false; m.duration = 0.1f; m.playOnAwake = false; m.maxParticles = max;
            m.simulationSpace = ParticleSystemSimulationSpace.World; m.startLifetime = life; m.startSpeed = 0f;
            var em = ps.emission; em.rateOverTime = 0f;
            go.GetComponent<ParticleSystemRenderer>().sharedMaterial = VfxAssets.Mat(tex, blend, intensity);
            Object.Destroy(go, life + 3f);
            return ps;
        }

        static void Fade(ParticleSystem ps, float peakAt = 0.15f)
        {
            var col = ps.colorOverLifetime; col.enabled = true;
            var g = new Gradient();
            g.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                      new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, peakAt), new GradientAlphaKey(0f, 1f) });
            col.color = g;
        }

        static void Burst(ParticleSystem ps, int count) { ps.Emit(count); ps.Play(); }

        /// <summary>Droplets flung up that fall back, a widening ring of foam on the ground and a puff of spray.</summary>
        public static void Splash(Vector3 at, float size = 1f)
        {
            size = Mathf.Max(0.3f, size);
            // droplets
            var drops = System("Splash Drops", at + Vector3.up * 0.2f, 1.1f, 120, VfxAssets.Glow, VfxBlend.Additive, 1.3f);
            var m = drops.main;
            m.startSpeed = new ParticleSystem.MinMaxCurve(3f * size, 7f * size);
            m.startSize = new ParticleSystem.MinMaxCurve(0.08f * size, 0.22f * size);
            m.startColor = new ParticleSystem.MinMaxGradient(Spray, Foam);
            m.startLifetime = new ParticleSystem.MinMaxCurve(0.6f, 1.1f);
            m.gravityModifier = 1.4f;
            var sh = drops.shape; sh.enabled = true; sh.shapeType = ParticleSystemShapeType.Cone; sh.angle = 35f; sh.radius = 0.25f * size; sh.rotation = new Vector3(-90f, 0f, 0f);
            var r = drops.GetComponent<ParticleSystemRenderer>(); r.renderMode = ParticleSystemRenderMode.Stretch; r.velocityScale = 0.06f; r.lengthScale = 1.2f;
            Fade(drops, 0.05f);
            Burst(drops, Mathf.RoundToInt(28 * Mathf.Clamp(size, 0.6f, 3f)));
            // foam ring
            var ring = System("Splash Ring", at + Vector3.up * 0.06f, 0.8f, 4, VfxAssets.Ring, VfxBlend.Alpha);
            var rm = ring.main; rm.startSize = 0.6f * size; rm.startColor = new Color(Foam.r, Foam.g, Foam.b, 0.8f);
            var rs = ring.sizeOverLifetime; rs.enabled = true; rs.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.EaseInOut(0f, 0.4f, 1f, 3.2f));
            ring.GetComponent<ParticleSystemRenderer>().renderMode = ParticleSystemRenderMode.HorizontalBillboard;
            Fade(ring, 0.05f);
            Burst(ring, 2);
            // mist
            var mist = System("Splash Mist", at + Vector3.up * 0.5f * size, 1.2f, 20, VfxAssets.Smoke, VfxBlend.Alpha);
            var mm = mist.main; mm.startSize = new ParticleSystem.MinMaxCurve(0.8f * size, 1.6f * size); mm.startColor = new Color(0.8f, 0.9f, 1f, 0.35f);
            mm.startSpeed = new ParticleSystem.MinMaxCurve(0.3f, 1.2f); mm.startRotation = new ParticleSystem.MinMaxCurve(0f, 6.28f);
            var ms = mist.shape; ms.enabled = true; ms.shapeType = ParticleSystemShapeType.Sphere; ms.radius = 0.5f * size;
            var ts = mist.textureSheetAnimation; ts.enabled = true; ts.mode = ParticleSystemAnimationMode.Grid; ts.numTilesX = 4; ts.numTilesY = 4; ts.frameOverTime = new ParticleSystem.MinMaxCurve(0f); ts.startFrame = new ParticleSystem.MinMaxCurve(0f, 15f);
            Fade(mist, 0.2f);
            Burst(mist, 6);
        }

        /// <summary>A geyser: the ground wells up (a ring), then a column of water bursts straight up and rains back down.</summary>
        public static void Geyser(Vector3 at, float radius, float warning)
        {
            var host = new GameObject("Geyser");
            host.transform.position = at;
            Object.Destroy(host, warning + 4f);
            host.AddComponent<Runner>().Run(GeyserRoutine(at, radius, warning));
        }

        static IEnumerator GeyserRoutine(Vector3 at, float radius, float warning)
        {
            // bubbling where it will burst
            for (float t = 0f; t < warning; t += 0.12f)
            {
                var b = System("Geyser Bubbles", at + Random.insideUnitSphere * radius * 0.6f + Vector3.up * 0.1f, 0.5f, 6, VfxAssets.Ring, VfxBlend.Alpha);
                var bm = b.main; bm.startSize = new ParticleSystem.MinMaxCurve(0.2f, 0.5f); bm.startColor = new Color(0.8f, 0.92f, 1f, 0.7f);
                var bs = b.sizeOverLifetime; bs.enabled = true; bs.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 0.3f, 1f, 1.6f));
                b.GetComponent<ParticleSystemRenderer>().renderMode = ParticleSystemRenderMode.HorizontalBillboard;
                Fade(b, 0.1f);
                Burst(b, 2);
                yield return new WaitForSeconds(0.12f);
            }
            // the column
            var col = System("Geyser Column", at, 1.3f, 300, VfxAssets.Glow, VfxBlend.Additive, 1.2f);
            var m = col.main;
            m.startSpeed = new ParticleSystem.MinMaxCurve(10f, 17f);
            m.startSize = new ParticleSystem.MinMaxCurve(0.25f, 0.7f);
            m.startColor = new ParticleSystem.MinMaxGradient(Spray, Foam);
            m.startLifetime = new ParticleSystem.MinMaxCurve(0.8f, 1.3f);
            m.gravityModifier = 1.6f;
            var sh = col.shape; sh.enabled = true; sh.shapeType = ParticleSystemShapeType.Cone; sh.angle = 6f; sh.radius = radius * 0.35f; sh.rotation = new Vector3(-90f, 0f, 0f);
            var r = col.GetComponent<ParticleSystemRenderer>(); r.renderMode = ParticleSystemRenderMode.Stretch; r.velocityScale = 0.08f; r.lengthScale = 1.5f;
            Fade(col, 0.05f);
            Burst(col, 220);
            Splash(at, radius * 0.9f);
            yield return new WaitForSeconds(0.9f);
            Splash(at, radius * 0.6f);   // and it falls back
        }

        /// <summary>A whirlpool: water spirals in toward the centre around it for a moment, foam rings shrinking.</summary>
        public static void Whirlpool(Vector3 center, float radius, float seconds = 1.2f)
        {
            var sw = System("Whirlpool", center + Vector3.up * 0.3f, 1f, 400, VfxAssets.Glow, VfxBlend.Additive, 1.2f);
            var m = sw.main; m.duration = seconds; m.startLifetime = new ParticleSystem.MinMaxCurve(0.6f, 1f);
            m.startSize = new ParticleSystem.MinMaxCurve(0.12f, 0.3f); m.startColor = new ParticleSystem.MinMaxGradient(Spray, Foam);
            var sh = sw.shape; sh.enabled = true; sh.shapeType = ParticleSystemShapeType.Circle; sh.radius = radius; sh.radiusThickness = 0.15f; sh.rotation = new Vector3(90f, 0f, 0f);
            var vel = sw.velocityOverLifetime; vel.enabled = true; vel.space = ParticleSystemSimulationSpace.Local;
            vel.orbitalY = new ParticleSystem.MinMaxCurve(6f); vel.radial = new ParticleSystem.MinMaxCurve(-radius * 0.9f); vel.y = new ParticleSystem.MinMaxCurve(0.4f, 1.4f);
            var r = sw.GetComponent<ParticleSystemRenderer>(); r.renderMode = ParticleSystemRenderMode.Stretch; r.velocityScale = 0.05f; r.lengthScale = 1f;
            Fade(sw, 0.15f);
            var em = sw.emission; em.rateOverTime = 260f;
            sw.Play();
            Object.Destroy(sw.gameObject, seconds + 2f);
            // shrinking foam rings
            var ring = System("Whirlpool Rings", center + Vector3.up * 0.05f, 0.9f, 10, VfxAssets.Ring, VfxBlend.Alpha);
            var rm = ring.main; rm.startSize = radius * 2.2f; rm.startColor = new Color(0.8f, 0.92f, 1f, 0.6f); rm.duration = seconds;
            var rs = ring.sizeOverLifetime; rs.enabled = true; rs.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.EaseInOut(0f, 1f, 1f, 0.15f));
            var rot = ring.rotationOverLifetime; rot.enabled = true; rot.z = new ParticleSystem.MinMaxCurve(4f);
            ring.GetComponent<ParticleSystemRenderer>().renderMode = ParticleSystemRenderMode.HorizontalBillboard;
            var re = ring.emission; re.rateOverTime = 4f / Mathf.Max(0.3f, seconds) * 2f;
            Fade(ring, 0.2f);
            ring.Play();
            Splash(center, radius * 0.5f);
        }

        /// <summary>A wave rolling out along a line: foam and spray racing from <paramref name="from"/> to <paramref name="to"/>.</summary>
        public static void Wave(Vector3 from, Vector3 to, float width)
        {
            var host = new GameObject("Wave");
            Object.Destroy(host, 3f);
            host.AddComponent<Runner>().Run(WaveRoutine(from, to, width));
        }

        static IEnumerator WaveRoutine(Vector3 from, Vector3 to, float width)
        {
            Vector3 dir = to - from; dir.y = 0f;
            float len = dir.magnitude; if (len < 0.1f) yield break;
            dir /= len;
            Vector3 side = Vector3.Cross(Vector3.up, dir);
            int steps = Mathf.Clamp(Mathf.RoundToInt(len / 1.6f), 3, 14);
            for (int i = 0; i <= steps; i++)
            {
                Vector3 p = from + dir * (len * i / steps);
                var crest = System("Wave Crest", p + Vector3.up * 0.3f, 0.7f, 60, VfxAssets.Glow, VfxBlend.Additive, 1.2f);
                var m = crest.main; m.startSpeed = new ParticleSystem.MinMaxCurve(2f, 5f); m.startSize = new ParticleSystem.MinMaxCurve(0.15f, 0.4f);
                m.startColor = new ParticleSystem.MinMaxGradient(Spray, Foam); m.gravityModifier = 1.2f;
                var sh = crest.shape; sh.enabled = true; sh.shapeType = ParticleSystemShapeType.Box; sh.scale = new Vector3(width, 0.2f, 0.4f);
                crest.transform.rotation = Quaternion.LookRotation(dir) * Quaternion.Euler(-60f, 0f, 0f);
                var r = crest.GetComponent<ParticleSystemRenderer>(); r.renderMode = ParticleSystemRenderMode.Stretch; r.velocityScale = 0.06f;
                Fade(crest, 0.05f);
                Burst(crest, 18);
                if (i % 2 == 0)
                {
                    var foam = System("Wave Foam", p + Vector3.up * 0.06f, 0.9f, 4, VfxAssets.Smoke, VfxBlend.Alpha);
                    var fm = foam.main; fm.startSize = width * 1.1f; fm.startColor = new Color(0.85f, 0.95f, 1f, 0.45f); fm.startRotation = new ParticleSystem.MinMaxCurve(0f, 6.28f);
                    foam.GetComponent<ParticleSystemRenderer>().renderMode = ParticleSystemRenderMode.HorizontalBillboard;
                    var ts = foam.textureSheetAnimation; ts.enabled = true; ts.mode = ParticleSystemAnimationMode.Grid; ts.numTilesX = 4; ts.numTilesY = 4; ts.frameOverTime = new ParticleSystem.MinMaxCurve(0f); ts.startFrame = new ParticleSystem.MinMaxCurve(0f, 15f);
                    Fade(foam, 0.1f);
                    Burst(foam, 1);
                }
                yield return new WaitForSeconds(0.035f);
            }
            Splash(to, width * 0.6f);
        }

        /// <summary>Tiny host that runs one coroutine for an effect.</summary>
        class Runner : MonoBehaviour { public void Run(IEnumerator r) => StartCoroutine(r); }
    }
}
