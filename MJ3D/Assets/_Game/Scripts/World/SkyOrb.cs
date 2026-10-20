using Ashvale.Dialogue;
using Ashvale.VFX;
using UnityEngine;

namespace Ashvale.World
{
    /// <summary>
    /// The dark orb hanging over the Hollow's entrance after the second main quest. A black sphere with a
    /// thin violet rim, violet motes swirling into it and a cold violet light on the yard below. It grows
    /// at each story beat (flags orb_stage_1..3, then queen_dead): head-sized at first, huge after the Queen.
    /// It never throws lightning until the teleport incident, where it crackles and finally bursts (driven by
    /// the incident cutscene). Self-spawns in the town scene.
    /// </summary>
    public class SkyOrb : MonoBehaviour
    {
        public const string Stage1 = "orb_stage_1", Stage2 = "orb_stage_2", Stage3 = "orb_stage_3";
        /// <summary>The Spider Queen is dead (set by her death scene): the orb swells to its full, frightening size.</summary>
        public const string Stage4 = "queen_dead";
        /// <summary>
        /// Where it hangs: right over the dirt path to the Hollow, low enough that walking to the cave you pass
        /// beneath it — impossible to miss from the village camera.
        /// </summary>
        public static readonly Vector3 Anchor = new Vector3(18.5f, 4.8f, 19f);
        // it starts no bigger than a man's head and grows at every story beat; only after the Queen is it huge
        static readonly float[] Radius = { 0f, 0.22f, 0.5f, 0.95f, 2.1f };

        public static SkyOrb Current { get; private set; }
        public int Stage { get; private set; }
        public float Crackle { get; set; }   // 0..1: lightning intensity (incident)

        Transform core, rim, rim2;
        ParticleSystem motes;
        Light glow;
        float size, nextBolt, nextCheck;
        Material coreMat;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Hook()
        {
            UnityEngine.SceneManagement.SceneManager.sceneLoaded -= OnLoaded;
            UnityEngine.SceneManagement.SceneManager.sceneLoaded += OnLoaded;
        }

        static void OnLoaded(UnityEngine.SceneManagement.Scene s, UnityEngine.SceneManagement.LoadSceneMode m)
        {
            if (s.name != GameSession.TownScene || Current != null) return;
            new GameObject("Sky Orb").AddComponent<SkyOrb>();
        }

        public static int StageFromFlags()
        {
            var f = GameSession.Current != null ? GameSession.Current.Flags : null;
            if (f == null) return 0;
            return f.Has(Stage4) && f.Has(Stage1) ? 4 : f.Has(Stage3) ? 3 : f.Has(Stage2) ? 2 : f.Has(Stage1) ? 1 : 0;
        }

        void Awake()
        {
            Current = this;
            transform.position = Anchor;
            coreMat = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            coreMat.SetColor("_BaseColor", new Color(0.02f, 0.01f, 0.03f));
            coreMat.SetFloat("_Smoothness", 0.85f);
            coreMat.EnableKeyword("_EMISSION");
            coreMat.SetColor("_EmissionColor", new Color(0.05f, 0.0f, 0.09f));
            var c = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            Destroy(c.GetComponent<Collider>());
            c.name = "Core"; core = c.transform; core.SetParent(transform, false);
            c.GetComponent<Renderer>().sharedMaterial = coreMat;
            rim = RimQuad("Rim", 2.35f, 2.2f);
            rim2 = RimQuad("Rim Haze", 3.1f, 0.9f);

            var go = new GameObject("Motes");
            go.transform.SetParent(transform, false);
            motes = go.AddComponent<ParticleSystem>();
            motes.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = motes.main; main.loop = true; main.startLifetime = new ParticleSystem.MinMaxCurve(2f, 3.5f);
            main.startSpeed = 0f; main.startSize = new ParticleSystem.MinMaxCurve(0.08f, 0.22f); main.maxParticles = 220;
            main.startColor = new Color(0.65f, 0.35f, 1f); main.simulationSpace = ParticleSystemSimulationSpace.Local;
            var em = motes.emission; em.rateOverTime = 50f;
            var sh = motes.shape; sh.shapeType = ParticleSystemShapeType.Sphere; sh.radius = 2.5f; sh.radiusThickness = 0.2f;
            var vel = motes.velocityOverLifetime; vel.enabled = true; vel.space = ParticleSystemSimulationSpace.Local;
            vel.orbitalY = new ParticleSystem.MinMaxCurve(0.8f); vel.radial = new ParticleSystem.MinMaxCurve(-0.9f);
            vel.x = vel.y = vel.z = new ParticleSystem.MinMaxCurve(0f);
            var col = motes.colorOverLifetime; col.enabled = true;
            var g = new Gradient();
            g.SetKeys(new[] { new GradientColorKey(new Color(0.8f, 0.6f, 1f), 0f), new GradientColorKey(new Color(0.4f, 0.1f, 0.8f), 1f) },
                      new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.2f), new GradientAlphaKey(0f, 1f) });
            col.color = g;
            var r = go.GetComponent<ParticleSystemRenderer>();
            r.sharedMaterial = VfxAssets.Mat(VfxAssets.Glow, VfxBlend.Additive, 2.5f);

            var lg = new GameObject("Glow");
            lg.transform.SetParent(transform, false);
            lg.transform.localPosition = Vector3.down * 3f;
            glow = lg.AddComponent<Light>();
            glow.type = LightType.Point; glow.color = new Color(0.55f, 0.3f, 1f); glow.range = 22f; glow.intensity = 1.6f; glow.shadows = LightShadows.None;

            Stage = StageFromFlags();
            size = Radius[Stage];
            Apply(size);
            gameObject.SetActive(true);
        }

        Transform RimQuad(string name, float scale, float intensity)
        {
            var q = GameObject.CreatePrimitive(PrimitiveType.Quad);
            Destroy(q.GetComponent<Collider>());
            q.name = name; q.transform.SetParent(transform, false);
            q.transform.localScale = Vector3.one * scale;
            var m = new Material(VfxAssets.Mat(VfxAssets.Ring, VfxBlend.Additive, 1f));
            m.SetColor("_BaseColor", new Color(0.55f * intensity, 0.22f * intensity, 1f * intensity, 1f));
            q.GetComponent<Renderer>().sharedMaterial = m;
            q.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            return q.transform;
        }

        void OnDestroy() { if (Current == this) Current = null; }

        /// <summary>Start from nothing and grow to the current stage again (the orb-appears cutscene).</summary>
        public void ReplayGrowth(float from = 0f) { size = from; Stage = StageFromFlags(); Apply(size); }

        /// <summary>Metres of radius per second it swells toward its stage size (slower in a cutscene).</summary>
        public float GrowRate { get; set; } = 0.6f;

        /// <summary>The radius of a stage (0..3).</summary>
        public static float StageRadius(int stage) => Radius[Mathf.Clamp(stage, 0, 4)];

        void Apply(float radius)
        {
            bool on = radius > 0.01f;
            core.gameObject.SetActive(on); rim.gameObject.SetActive(on); rim2.gameObject.SetActive(on);
            glow.enabled = on;
            if (on && !motes.isPlaying) motes.Play(); else if (!on && motes.isPlaying) motes.Stop();
            core.localScale = Vector3.one * radius * 2f;
            rim.localScale = Vector3.one * radius * 2.35f;
            rim2.localScale = Vector3.one * radius * 3.2f;
            var sh = motes.shape; sh.radius = radius * 1.8f;
            glow.range = 10f + radius * 6f;
        }

        void Update()
        {
            if (Time.unscaledTime >= nextCheck)
            {
                nextCheck = Time.unscaledTime + 1f;
                int st = StageFromFlags();
                if (st > Stage) { Stage = st; if (st == 1 && !Cinematics.Cutscene.Active) Core.UIMessageEvent.Warn("A dark orb has appeared over the Hollow..."); }
            }
            float target = Radius[Mathf.Clamp(Stage, 0, 4)] * (1f + Crackle * 0.25f);
            size = Mathf.MoveTowards(size, target, Time.unscaledDeltaTime * GrowRate);
            float pulse = 1f + 0.03f * Mathf.Sin(Time.time * 1.7f) + Crackle * 0.06f * Mathf.Sin(Time.time * 23f);
            Apply(size * pulse);
            // the rim faces the camera
            var cam = Camera.main;
            if (cam != null) { rim.rotation = rim2.rotation = Quaternion.LookRotation(rim.position - cam.transform.position); }
            rim2.Rotate(0f, 0f, Time.deltaTime * 12f, Space.Self);
            glow.intensity = 1.6f + Crackle * 3f * Mathf.PerlinNoise(Time.time * 9f, 0.3f);
            if (Crackle > 0.01f && size > 0.1f && Time.time >= nextBolt)
            {
                nextBolt = Time.time + Mathf.Lerp(0.9f, 0.08f, Crackle) * Random.Range(0.6f, 1.4f);
                Vector3 from = transform.position + Random.onUnitSphere * size;
                Vector3 to = Random.value < 0.5f
                    ? transform.position + Random.onUnitSphere * size * Random.Range(2f, 4f)
                    : new Vector3(transform.position.x + Random.Range(-14f, 14f), 0.1f, transform.position.z + Random.Range(-16f, 6f));
                SpellVfx.Bolt(from, to, new Color(0.75f, 0.5f, 1f), to.y < 1f);
            }
        }
    }
}
