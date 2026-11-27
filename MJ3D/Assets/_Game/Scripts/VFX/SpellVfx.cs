using System;
using System.Collections.Generic;
using Ashvale.Combat;
using UnityEngine;

namespace Ashvale.VFX
{
    /// <summary>
    /// Layered particle effects for spells, projectiles, explosions and generic bursts. Every effect is
    /// 3–7 particle layers (focus, detail, atmosphere, aftertaste) plus an animated light, built once from
    /// code with the procedural textures in Resources/VFX, then pooled and replayed. Self-spawning.
    /// </summary>
    public class SpellVfx : MonoBehaviour
    {
        public static SpellVfx Instance { get; private set; }

        const float CullDistance = 70f;
        const int MaxActive = 90;

        readonly Dictionary<string, Stack<VfxEffect>> free = new Dictionary<string, Stack<VfxEffect>>();
        readonly List<VfxEffect> active = new List<VfxEffect>(64);
        readonly Stack<LightningBolt> freeBolts = new Stack<LightningBolt>();
        readonly List<LightningBolt> activeBolts = new List<LightningBolt>();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Spawn()
        {
            if (Instance != null) return;
            var go = new GameObject("Spell VFX");
            DontDestroyOnLoad(go);
            Instance = go.AddComponent<SpellVfx>();
        }

        void Awake()
        {
            Instance = this;
            // pre-warm the common ones so the first cast doesn't hitch
            foreach (var k in new[] { "fire_trail", "explosion_fire", "impact_Lightning", "frost_nova", "holy_light", "burst_magic" })
                Release(Build(k));
        }

        void OnDestroy() { if (Instance == this) Instance = null; }

        // =====================================================================
        // Public API
        // =====================================================================

        /// <summary>Trail that follows a projectile until it hits. Returns the handle to Detach() on impact.</summary>
        public static VfxEffect Trail(Transform target, DamageType type, Color tint, float scale = 1f)
        {
            if (Instance == null) return null;
            var fx = Instance.Play(type == DamageType.Fire ? "fire_trail" : "trail_" + type, target.position, Quaternion.identity, scale, tint, type == DamageType.Physical, true);
            if (fx != null) { fx.follow = target; fx.followOffset = Vector3.zero; }
            return fx;
        }

        /// <summary>Fire explosion on the ground under <paramref name="point"/>, sized to the blast radius.</summary>
        public static void Explosion(Vector3 point, float radius)
        {
            if (Instance == null) return;
            Instance.Play("explosion_fire", Ground(point), Quaternion.identity, Mathf.Clamp(radius / 2.5f, 0.5f, 2.5f), default(Color), false);
            Shake(0.35f * Mathf.Clamp01(radius / 2.5f) + 0.1f, point);
        }

        /// <summary>Small elemental hit (non-exploding projectile, lightning strike on a target).</summary>
        public static void Impact(Vector3 point, DamageType type, float scale = 1f, Color tint = default(Color))
        {
            // Chapter IX's assault: any fire landing on a house of Ashvale sets it alight, the hero's and Vaelor's too
            // (the user, 2026-11-27); nothing burns where there are no such houses
            if (type == DamageType.Fire) Homecoming.BurningHouse.FireballAt(point);
            if (Instance == null) return;
            Instance.Play("impact_" + type, point, Quaternion.identity, scale, tint, type == DamageType.Physical && tint.a > 0f);
        }

        public static void FrostNova(Vector3 center, float radius)
        {
            if (Instance == null) return;
            Instance.Play("frost_nova", Ground(center), Quaternion.identity, Mathf.Clamp(radius / 4f, 0.5f, 2.5f), default(Color), false);
            Shake(0.3f, center);
        }

        public static void HolyLight(Vector3 center, float radius)
        {
            if (Instance == null) return;
            Instance.Play("holy_light", Ground(center), Quaternion.identity, Mathf.Clamp(Mathf.Max(radius, 2f) / 3f, 0.6f, 2f), default(Color), false);
        }

        public static void Blink(Vector3 from, Vector3 to)
        {
            if (Instance == null) return;
            Instance.Play("blink_out", from + Vector3.up, Quaternion.identity, 1f, default(Color), false);
            Instance.Play("blink_in", to + Vector3.up, Quaternion.identity, 1f, default(Color), false);
        }

        /// <summary>Energy gathering at the caster's hand during a cast.</summary>
        public static void CastCharge(Transform caster, DamageType type, float duration)
        {
            if (Instance == null || caster == null || duration <= 0.05f) return;
            var fx = Instance.Play("cast_" + type, caster.position, Quaternion.identity, 1f, default(Color), false, true);
            if (fx == null) return;
            fx.follow = caster;
            fx.followOffset = Vector3.up * 1.35f + caster.forward * 0.55f;
            fx.autoDetachAt = Time.time + duration;
        }

        /// <summary>Jagged lightning arc between two points plus a strike at the end.</summary>
        public static void Bolt(Vector3 a, Vector3 b, Color tint, bool strike = true)
        {
            if (Instance == null) return;
            Instance.PlayBolt(a, b, tint);
            if (strike) Impact(b, DamageType.Lightning);
        }

        /// <summary>
        /// Generic coloured burst (traps, level-up, boss phases). Saturated colours give a magical
        /// ring + motes + sparkles; greys/browns give a dust-and-debris burst.
        /// </summary>
        public static void Burst(Vector3 position, float radius, Color color)
        {
            if (Instance == null) return;
            Color.RGBToHSV(color, out float hue, out float sat, out _);
            // greys, and sand / adobe / earth tones (warm hue, not fiery): a plain dust cloud, never magic sparkles
            bool dust = sat < 0.28f || (hue > 0.03f && hue < 0.17f && sat < 0.65f);
            float scale = Mathf.Clamp(radius / 1.5f, 0.4f, 3f);
            Instance.Play(dust ? "burst_dust" : "burst_magic", position, Quaternion.identity, scale, color, true);
        }

        // ---------- Blue Flame Rune ("spectral wildfire") ----------

        /// <summary>The rune's eruption: flash, a ring of cyan fire racing out over the floor, embers, the cave lit blue.</summary>
        public static void BlueWildfire(Vector3 center, float radius, bool withCircle = true)
        {
            if (Instance == null) return;
            var fx = Instance.Play("blue_wildfire", Ground(center), Quaternion.identity, Mathf.Clamp(radius / 10f, 0.6f, 2.5f), default(Color), false, true);
            if (!withCircle && fx != null)   // the rune circle is saved for the teleport (the Queen's death scene)
                foreach (var ps in fx.GetComponentsInChildren<ParticleSystem>(true)) if (ps.name == "Rune") ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);   // pooled: only this play
            Shake(0.6f, center);
        }

        /// <summary>Tall blue flame tongues wrapped around a creature for <paramref name="seconds"/>.</summary>
        public static VfxEffect BlueFlames(Transform target, float scale, float seconds)
        {
            if (Instance == null || target == null) return null;
            var fx = Instance.Play("blue_flames", target.position, Quaternion.identity, scale, default(Color), false, true);
            if (fx == null) return null;
            fx.follow = target;
            fx.followOffset = Vector3.up * 0.3f * scale;
            fx.autoDetachAt = Time.time + seconds;
            return fx;
        }

        /// <summary>A web patch burning away into sparks.</summary>
        public static void WebBurn(Vector3 position, float scale = 1f)
        {
            if (Instance == null) return;
            Instance.Play("web_burn", position, Quaternion.identity, scale, default(Color), false, true);
        }

        static void Shake(float amount, Vector3 at)
        {
            var rig = CameraSystem.IsoCameraRig.Main;
            var cam = Camera.main;
            if (rig == null || cam == null) return;
            float d = Vector3.Distance(cam.transform.position, at);
            rig.AddTrauma(amount * Mathf.Clamp01(1.4f - d / 40f));
        }

        static readonly RaycastHit[] groundHits = new RaycastHit[4];
        /// <summary>Point on the floor below p (effects that paint the ground start there).</summary>
        static Vector3 Ground(Vector3 p)
        {
            int n = Physics.RaycastNonAlloc(p + Vector3.up * 0.5f, Vector3.down, groundHits, 6f, Core.Layers.GroundMask, QueryTriggerInteraction.Ignore);
            float best = float.MaxValue; Vector3 g = p;
            for (int i = 0; i < n; i++) if (groundHits[i].distance < best) { best = groundHits[i].distance; g = groundHits[i].point; }
            if (n == 0) g.y = p.y - 1.1f;
            return g;
        }

        // =====================================================================
        // Pooling
        // =====================================================================

        VfxEffect Play(string key, Vector3 pos, Quaternion rot, float scale, Color tint, bool useTint, bool force = false)
        {
            var cam = Camera.main;
            if (!force && cam != null && (cam.transform.position - pos).sqrMagnitude > CullDistance * CullDistance) return null;
            if (!force && active.Count >= MaxActive) return null;
            Stack<VfxEffect> stack;
            VfxEffect fx = free.TryGetValue(key, out stack) && stack.Count > 0 ? stack.Pop() : Build(key);
            if (fx == null) return null;
            fx.gameObject.SetActive(true);
            fx.Play(pos, rot, scale, tint, useTint);
            active.Add(fx);
            return fx;
        }

        void Release(VfxEffect fx)
        {
            if (fx == null) return;
            fx.StopAll();
            fx.gameObject.SetActive(false);
            Stack<VfxEffect> stack;
            if (!free.TryGetValue(fx.key, out stack)) free[fx.key] = stack = new Stack<VfxEffect>();
            stack.Push(fx);
        }

        void Update()
        {
            float now = Time.time;
            for (int i = active.Count - 1; i >= 0; i--)
            {
                var fx = active[i];
                if (fx == null) { active.RemoveAt(i); continue; }
                if (!fx.Tick(now)) { active.RemoveAt(i); Release(fx); }
            }
            for (int i = activeBolts.Count - 1; i >= 0; i--)
            {
                var b = activeBolts[i];
                if (!b.Tick(now)) { activeBolts.RemoveAt(i); b.gameObject.SetActive(false); freeBolts.Push(b); }
            }
        }

        void LateUpdate()
        {
            // follow after movement so trails sit exactly on their projectile
            for (int i = 0; i < active.Count; i++)
            {
                var fx = active[i];
                if (fx != null && fx.Following) fx.transform.position = fx.follow.position + fx.followOffset;
            }
        }

        void PlayBolt(Vector3 a, Vector3 b, Color tint)
        {
            var bolt = freeBolts.Count > 0 ? freeBolts.Pop() : LightningBolt.Create(transform);
            bolt.gameObject.SetActive(true);
            bolt.Play(a, b, tint);
            activeBolts.Add(bolt);
        }

        // =====================================================================
        // Recipes
        // =====================================================================

        struct Palette { public Color a, b, c; public Palette(Color a, Color b, Color c) { this.a = a; this.b = b; this.c = c; } }

        static Palette PaletteFor(DamageType t)
        {
            switch (t)
            {
                case DamageType.Fire: return new Palette(new Color(1f, 0.54f, 0.12f), new Color(1f, 0.85f, 0.5f), new Color(0.75f, 0.16f, 0.1f));
                case DamageType.Lightning: return new Palette(new Color(0.6f, 0.84f, 1f), Color.white, new Color(0.5f, 0.42f, 1f));
                case DamageType.Ice: return new Palette(new Color(0.66f, 0.85f, 1f), new Color(0.93f, 0.97f, 1f), new Color(0.2f, 0.45f, 0.7f));
                case DamageType.Water: return new Palette(new Color(0.35f, 0.7f, 1f), new Color(0.8f, 0.93f, 1f), new Color(0.1f, 0.35f, 0.7f));
                case DamageType.Holy: return new Palette(new Color(1f, 0.85f, 0.38f), Color.white, new Color(1f, 0.95f, 0.76f));
                case DamageType.Necrotic: return new Palette(new Color(0.55f, 0.85f, 0.28f), new Color(0.85f, 1f, 0.5f), new Color(0.22f, 0.4f, 0.1f));
                case DamageType.Spirit: return new Palette(new Color(0.68f, 0.52f, 1f), new Color(0.88f, 0.8f, 1f), new Color(0.32f, 0.2f, 0.7f));
                default: return new Palette(new Color(1f, 0.84f, 0.6f), Color.white, new Color(0.6f, 0.5f, 0.4f));
            }
        }

        VfxEffect Build(string key)
        {
            var go = new GameObject("VFX " + key);
            go.transform.SetParent(transform, false);
            var fx = go.AddComponent<VfxEffect>();
            fx.key = key;
            DamageType el;
            if (key == "fire_trail") FireTrail(fx);
            else if (key == "explosion_fire") FireExplosion(fx);
            else if (key == "frost_nova") FrostNovaFx(fx);
            else if (key == "holy_light") HolyLightFx(fx);
            else if (key == "blink_out") BlinkFx(fx, true);
            else if (key == "blink_in") BlinkFx(fx, false);
            else if (key == "burst_magic") MagicBurst(fx);
            else if (key == "burst_dust") DustBurst(fx);
            else if (key == "blue_wildfire") BlueWildfireFx(fx);
            else if (key == "blue_flames") BlueFlamesFx(fx);
            else if (key == "web_burn") WebBurnFx(fx);
            else if (key.StartsWith("trail_") && Enum.TryParse(key.Substring(6), out el)) ElementTrail(fx, el);
            else if (key.StartsWith("impact_") && Enum.TryParse(key.Substring(7), out el)) ElementImpact(fx, el);
            else if (key.StartsWith("cast_") && Enum.TryParse(key.Substring(5), out el)) CastFx(fx, el);
            else { Destroy(go); return null; }
            go.SetActive(false);
            return fx;
        }

        // ---------- blue flame rune ----------

        static readonly Color SpectralWhite = new Color(0.85f, 0.97f, 1f);
        static readonly Color SpectralCyan = new Color(0.3f, 0.85f, 1f);
        static readonly Color SpectralBlue = new Color(0.12f, 0.38f, 1f);
        static readonly Color SpectralDeep = new Color(0.06f, 0.08f, 0.45f);

        void BlueWildfireFx(VfxEffect fx)
        {
            // 1 rune flash: a white-cyan sun for an instant
            var flash = Layer(fx, "Flash", VfxAssets.Core, VfxBlend.Additive, 6f, y: 1.4f);
            Main(flash, life: 0.3f, size: 9f, speed: 0f, max: 1);
            Bursts(flash, 1);
            ColorLife(flash, Fade(SpectralWhite, 0f, 0.6f));
            SizeLife(flash, Curve(0f, 0.3f, 0.25f, 1f, 1f, 1.3f));
            fx.AddLayer(flash);
            // 2 the rune circle burning into the floor
            var rune = Layer(fx, "Rune", VfxAssets.Circle, VfxBlend.Additive, 4f, y: 0.1f);
            Main(rune, life: 3.2f, size: 9f, speed: 0f, max: 1, rot: R(0f, 6.28f));
            Bursts(rune, 1); Flat(rune); RotLife(rune, R(0.6f, 0.6f));
            ColorLife(rune, Ramp(new[] { SpectralWhite, SpectralCyan, SpectralBlue }, new[] { 0f, 0.3f, 1f }, 0.04f, 0.55f));
            SizeLife(rune, Curve(0f, 0.2f, 0.15f, 1f, 1f, 1.15f));
            fx.AddLayer(rune);
            // 3 the wildfire: flame tongues standing up, racing outward over the floor and dying on the walls
            var wild = Layer(fx, "Wildfire", VfxAssets.Flame, VfxBlend.Additive, 2.5f, y: 0.5f);
            Main(wild, life: R(1.1f, 1.9f), size: R(1.6f, 3f), speed: R(7f, 12f), max: 420, rot: R(-0.25f, 0.25f), delay: 0.05f);
            Bursts(wild, 260, 300); Circle(wild, 0.6f, 0f); Drag(wild, 0.22f);
            ColorLife(wild, Ramp(new[] { Color.white, SpectralCyan, SpectralBlue, SpectralDeep }, new[] { 0f, 0.18f, 0.55f, 1f }, 0.05f, 0.55f));
            SizeLife(wild, Curve(0f, 0.4f, 0.25f, 1.1f, 1f, 0.5f));
            Sheet(wild, true); Upright(wild);
            fx.AddLayer(wild, 0f, true);
            // 4 a second, lower wave of licking fire behind the first
            var wave2 = Layer(fx, "Wildfire Low", VfxAssets.Flame, VfxBlend.Additive, 2.4f, y: 0.3f);
            Main(wave2, life: R(1.4f, 2.4f), size: R(0.9f, 1.7f), speed: R(3f, 7f), max: 320, rot: R(-0.3f, 0.3f), delay: 0.25f);
            Bursts(wave2, 200, 240); Circle(wave2, 1.5f, 0.4f); Drag(wave2, 0.3f);
            ColorLife(wave2, Ramp(new[] { SpectralWhite, SpectralCyan, SpectralBlue, SpectralDeep }, new[] { 0f, 0.2f, 0.6f, 1f }, 0.06f, 0.5f));
            SizeLife(wave2, Curve(0f, 0.5f, 0.3f, 1f, 1f, 0.4f));
            Sheet(wave2, true); Upright(wave2);
            fx.AddLayer(wave2, 0f, true);
            // 5 floor shockwave ring
            var ring = Layer(fx, "Shockwave", VfxAssets.Ring, VfxBlend.Additive, 4f, y: 0.15f);
            Main(ring, life: 1.3f, size: 44f, speed: 0f, max: 1);
            Bursts(ring, 1); Flat(ring);
            ColorLife(ring, Fade(SpectralCyan, 0f, 0.6f, 0.9f));
            SizeLife(ring, EaseOut(0.03f, 1f));
            fx.AddLayer(ring);
            // 6 white-hot pillar at the heart
            var pillar = Layer(fx, "Pillar", VfxAssets.Flame, VfxBlend.Additive, 4f, y: 1f);
            Main(pillar, life: R(0.9f, 1.6f), size: R(3f, 5.5f), speed: R(2f, 5f), max: 40, gravity: -0.6f);
            Bursts(pillar, 26, 32); Sphere(pillar, 0.6f);
            ColorLife(pillar, Ramp(new[] { Color.white, SpectralWhite, SpectralCyan, SpectralBlue }, new[] { 0f, 0.2f, 0.5f, 1f }, 0.04f, 0.5f));
            Sheet(pillar, true); Upright(pillar);
            fx.AddLayer(pillar, 0f, true);
            // 7 drifting blue embers filling the cave
            var embers = Layer(fx, "Embers", VfxAssets.Glow, VfxBlend.Additive, 3.4f, y: 0.6f);
            Main(embers, life: R(2.5f, 4.5f), size: R(0.06f, 0.16f), speed: R(1f, 6f), max: 500, gravity: -0.12f, delay: 0.1f);
            Bursts(embers, 220, 260); Circle(embers, 3f, 1f); Noise(embers, 1.4f, 0.6f); Drag(embers, 0.25f);
            ColorLife(embers, Ramp(new[] { Color.white, SpectralCyan, SpectralBlue }, new[] { 0f, 0.4f, 1f }, 0.05f, 0.6f));
            fx.AddLayer(embers, 0f, true);
            // 8 sparks
            var sparks = Layer(fx, "Sparks", VfxAssets.Spark, VfxBlend.Additive, 3.5f, y: 1f);
            Main(sparks, life: R(0.5f, 1.1f), size: R(0.12f, 0.24f), speed: R(8f, 18f), max: 160, gravity: 0.8f);
            Bursts(sparks, 90, 120); Sphere(sparks, 0.6f); Drag(sparks, 0.12f);
            ColorLife(sparks, Ramp(new[] { Color.white, SpectralCyan, SpectralBlue }, new[] { 0f, 0.3f, 1f }, 0f, 0.7f));
            Stretch(sparks, 0.06f, 1.6f);
            fx.AddLayer(sparks, 0f, true);
            // 9 cold smoke rolling after
            var smoke = Layer(fx, "Smoke", VfxAssets.Smoke, VfxBlend.Alpha, 1f, y: 1.4f);
            Main(smoke, life: R(2.6f, 4f), size: R(3f, 5f), speed: R(1f, 3.5f), max: 40, gravity: -0.05f, rot: R(0f, 6.28f), color: new Color(0.16f, 0.2f, 0.32f), delay: 0.4f);
            Bursts(smoke, 18, 24); Circle(smoke, 3f, 1f); Drag(smoke, 0.4f);
            ColorLife(smoke, Fade(Color.white, 0.15f, 0.5f, 0.45f));
            SizeLife(smoke, Curve(0f, 0.6f, 1f, 1.6f));
            Sheet(smoke, false); Sort(smoke);
            fx.AddLayer(smoke, 0f, true);
            AddLight(fx, new Color(0.35f, 0.7f, 1f), peak: 10f, range: 48f, duration: 5.5f, flicker: 0.3f, y: 3f);
            fx.lifetime = 6f;
        }

        void BlueFlamesFx(VfxEffect fx)
        {
            // body: tall licking tongues wrapped around the creature
            var flames = Layer(fx, "Flames", VfxAssets.Flame, VfxBlend.Additive, 3f);
            Main(flames, life: R(0.45f, 0.85f), size: R(0.9f, 1.8f), speed: R(1.2f, 2.8f), max: 160, gravity: -0.4f, rot: R(-0.3f, 0.3f));
            Rate(flames, 70f); Sphere(flames, 0.9f, 0.6f);
            ColorLife(flames, Ramp(new[] { Color.white, SpectralCyan, SpectralBlue, SpectralDeep }, new[] { 0f, 0.2f, 0.6f, 1f }, 0.06f, 0.5f));
            SizeLife(flames, Curve(0f, 0.5f, 0.3f, 1f, 1f, 0.2f));
            Sheet(flames, true); Upright(flames);
            fx.AddLayer(flames);
            // focus: white-hot cores flickering inside
            var core = Layer(fx, "Cores", VfxAssets.Core, VfxBlend.Additive, 4.5f);
            Main(core, life: R(0.15f, 0.3f), size: R(0.6f, 1.2f), speed: R(0.2f, 0.8f), max: 40);
            Rate(core, 22f); Sphere(core, 0.6f);
            ColorLife(core, Fade(SpectralWhite, 0.05f, 0.4f));
            fx.AddLayer(core);
            // embers rising off
            var embers = Layer(fx, "Embers", VfxAssets.Glow, VfxBlend.Additive, 3.2f);
            Main(embers, life: R(0.8f, 1.8f), size: R(0.05f, 0.12f), speed: R(1f, 3f), max: 120, gravity: -0.5f);
            Rate(embers, 40f); Sphere(embers, 0.8f); Noise(embers, 1f, 1.2f);
            ColorLife(embers, Ramp(new[] { Color.white, SpectralCyan, SpectralBlue }, new[] { 0f, 0.4f, 1f }, 0.05f, 0.6f));
            fx.AddLayer(embers);
            // thin cold smoke
            var smoke = Layer(fx, "Smoke", VfxAssets.Smoke, VfxBlend.Alpha, 1f, y: 1f);
            Main(smoke, life: R(1.2f, 2f), size: R(1f, 1.8f), speed: R(0.4f, 1f), max: 30, gravity: -0.15f, rot: R(0f, 6.28f), color: new Color(0.18f, 0.22f, 0.32f));
            Rate(smoke, 8f); Sphere(smoke, 0.6f);
            ColorLife(smoke, Fade(Color.white, 0.2f, 0.5f, 0.35f));
            SizeLife(smoke, Curve(0f, 0.6f, 1f, 1.8f));
            Sheet(smoke, false); Sort(smoke);
            fx.AddLayer(smoke);
            AddLight(fx, SpectralCyan, peak: 3.2f, range: 9f, duration: 1f, flicker: 0.35f, y: 1f);
            fx.lifetime = 120f;
        }

        void WebBurnFx(VfxEffect fx)
        {
            var flash = Layer(fx, "Flash", VfxAssets.Glow, VfxBlend.Additive, 4f, y: 0.3f);
            Main(flash, life: 0.35f, size: 3.2f, speed: 0f, max: 1);
            Bursts(flash, 1); Flat(flash);
            ColorLife(flash, Fade(SpectralCyan, 0f, 0.4f));
            fx.AddLayer(flash);
            var sparks = Layer(fx, "Sparks", VfxAssets.Spark, VfxBlend.Additive, 3.5f, y: 0.3f);
            Main(sparks, life: R(0.4f, 0.9f), size: R(0.08f, 0.18f), speed: R(2f, 6f), max: 60, gravity: -0.3f);
            Bursts(sparks, 30, 45); Circle(sparks, 1f, 1f);
            ColorLife(sparks, Ramp(new[] { Color.white, SpectralCyan, SpectralBlue }, new[] { 0f, 0.4f, 1f }, 0f, 0.6f));
            Stretch(sparks, 0.08f, 1.2f);
            fx.AddLayer(sparks, 0f, true);
            var tongues = Layer(fx, "Tongues", VfxAssets.Flame, VfxBlend.Additive, 2.6f, y: 0.2f);
            Main(tongues, life: R(0.5f, 1f), size: R(0.5f, 1f), speed: R(0.5f, 1.5f), max: 40, gravity: -0.4f);
            Bursts(tongues, 16, 22); Circle(tongues, 1.1f, 1f);
            ColorLife(tongues, Ramp(new[] { Color.white, SpectralCyan, SpectralBlue }, new[] { 0f, 0.3f, 1f }, 0.05f, 0.5f));
            Sheet(tongues, true); Upright(tongues);
            fx.AddLayer(tongues, 0f, true);
            fx.lifetime = 1.6f;
        }

        // ---------- fire ----------

        void FireTrail(VfxEffect fx)
        {
            var p = PaletteFor(DamageType.Fire);
            // focus: white-hot core that bloom turns into a ball of light
            var core = Layer(fx, "Core", VfxAssets.Core, VfxBlend.Additive, 5f, local: true);
            Main(core, life: R(0.08f, 0.12f), size: R(0.8f, 1f), speed: 0f, max: 20);
            Rate(core, 40f);
            ColorLife(core, Fade(new Color(1f, 0.8f, 0.5f), 0.05f, 0.5f));
            fx.AddLayer(core);
            // body: licking flames from the flipbook
            var flames = Layer(fx, "Flames", VfxAssets.Flame, VfxBlend.Additive, 2.6f);
            Main(flames, life: R(0.22f, 0.4f), size: R(0.55f, 0.95f), speed: R(0.2f, 0.9f), max: 60, rot: R(-0.4f, 0.4f));
            Rate(flames, 80f); Sphere(flames, 0.15f);
            ColorLife(flames, Ramp(new[] { Color.white, p.b, p.a, p.c }, new[] { 0f, 0.15f, 0.5f, 1f }, 0.05f, 0.6f));
            SizeLife(flames, Curve(0f, 1f, 1f, 0.2f));
            Sheet(flames, true);
            fx.AddLayer(flames);
            // detail: embers peeling off
            var embers = Layer(fx, "Embers", VfxAssets.Glow, VfxBlend.Additive, 3f);
            Main(embers, life: R(0.35f, 0.8f), size: R(0.05f, 0.11f), speed: R(0.5f, 2f), max: 80, gravity: -0.35f);
            Rate(embers, 25f, 6f); Sphere(embers, 0.2f); Noise(embers, 0.8f, 1.5f);
            ColorLife(embers, Ramp(new[] { p.b, p.a, p.c }, new[] { 0f, 0.5f, 1f }, 0.05f, 0.5f));
            fx.AddLayer(embers);
            // aftertaste: thin smoke left in the air
            var smoke = Layer(fx, "Smoke", VfxAssets.Smoke, VfxBlend.Alpha, 1f);
            Main(smoke, life: R(0.8f, 1.3f), size: R(0.5f, 0.9f), speed: R(0.1f, 0.4f), max: 40, gravity: -0.08f, rot: R(0f, 6.28f), color: new Color(0.14f, 0.12f, 0.11f));
            Rate(smoke, 0f, 2.5f); Sphere(smoke, 0.1f);
            ColorLife(smoke, Fade(Color.white, 0.15f, 0.6f, 0.5f));
            SizeLife(smoke, Curve(0f, 0.8f, 1f, 2f));
            Sheet(smoke, false);
            Sort(smoke);
            fx.AddLayer(smoke);
            AddLight(fx, p.a, peak: 3.6f, range: 7f, duration: 0.3f, flicker: 0.25f);
            fx.lifetime = 1.4f;
        }

        void FireExplosion(VfxEffect fx)
        {
            var p = PaletteFor(DamageType.Fire);
            // 1 flash (focus, first 0.1 s)
            var flash = Layer(fx, "Flash", VfxAssets.Core, VfxBlend.Additive, 6f, y: 1.1f);
            Main(flash, life: 0.14f, size: 5.5f, speed: 0f, max: 1);
            Bursts(flash, 1);
            ColorLife(flash, Fade(new Color(1f, 0.9f, 0.7f), 0f, 1f));
            SizeLife(flash, Curve(0f, 0.5f, 1f, 1.2f));
            fx.AddLayer(flash);
            // 2 fireball: billowing additive flipbook with a white→orange→red ramp
            var ball = Layer(fx, "Fireball", VfxAssets.Smoke, VfxBlend.Additive, 3f, y: 1f);
            Main(ball, life: R(0.55f, 0.95f), size: R(1.6f, 2.6f), speed: R(1.5f, 4f), max: 30, rot: R(0f, 6.28f));
            Bursts(ball, 14, 18); Sphere(ball, 0.5f); Drag(ball, 0.25f);
            ColorLife(ball, Ramp(new[] { Color.white, p.b, p.a, p.c, new Color(0.25f, 0.06f, 0.03f) }, new[] { 0f, 0.1f, 0.3f, 0.62f, 1f }, 0f, 0.62f));
            SizeLife(ball, Curve(0f, 0.45f, 0.4f, 1.1f, 1f, 1.3f));
            RotLife(ball, R(-1.5f, 1.5f));
            Sheet(ball, true);
            fx.AddLayer(ball, 0f, true);
            // 3 sparks
            var sparks = Layer(fx, "Sparks", VfxAssets.Spark, VfxBlend.Additive, 3.5f, y: 1f);
            Main(sparks, life: R(0.35f, 0.85f), size: R(0.12f, 0.24f), speed: R(6f, 14f), max: 80, gravity: 1.2f);
            Bursts(sparks, 28, 40); Sphere(sparks, 0.3f); Drag(sparks, 0.15f);
            ColorLife(sparks, Ramp(new[] { Color.white, p.b, p.a }, new[] { 0f, 0.3f, 1f }, 0f, 0.7f));
            Stretch(sparks, 0.06f, 1.5f);
            fx.AddLayer(sparks, 0f, true);
            // 4 shockwave ring on the floor
            var ring = Layer(fx, "Shockwave", VfxAssets.Ring, VfxBlend.Additive, 3.5f, y: 0.12f);
            Main(ring, life: 0.42f, size: 7f, speed: 0f, max: 1);
            Bursts(ring, 1); Flat(ring);
            ColorLife(ring, Fade(p.b, 0f, 1f, 0.9f));
            SizeLife(ring, EaseOut(0.08f, 1f));
            fx.AddLayer(ring);
            // 5 scorch glow left on the ground
            var scorch = Layer(fx, "Scorch", VfxAssets.Glow, VfxBlend.Additive, 1.6f, y: 0.08f);
            Main(scorch, life: 1.6f, size: 4.5f, speed: 0f, max: 1);
            Bursts(scorch, 1); Flat(scorch);
            ColorLife(scorch, Ramp(new[] { p.b, p.a, p.c }, new[] { 0f, 0.3f, 1f }, 0f, 0.8f, 0.7f));
            fx.AddLayer(scorch);
            // 6 smoke (aftertaste)
            var smoke = Layer(fx, "Smoke", VfxAssets.Smoke, VfxBlend.Alpha, 1f, y: 1.2f);
            Main(smoke, life: R(1.6f, 2.6f), size: R(1.8f, 2.8f), speed: R(0.5f, 1.5f), max: 16, gravity: -0.08f, rot: R(0f, 6.28f), color: new Color(0.2f, 0.18f, 0.16f), delay: 0.1f);
            Bursts(smoke, 9, 11); Sphere(smoke, 0.6f); Drag(smoke, 0.5f);
            ColorLife(smoke, Fade(Color.white, 0.15f, 0.55f, 0.8f));
            SizeLife(smoke, Curve(0f, 0.6f, 1f, 1.7f));
            RotLife(smoke, R(-0.4f, 0.4f));
            Sheet(smoke, false); Sort(smoke);
            fx.AddLayer(smoke, 0f, true);
            // 7 embers drifting up (aftertaste)
            var embers = Layer(fx, "Embers", VfxAssets.Glow, VfxBlend.Additive, 3f, y: 1f);
            Main(embers, life: R(1.2f, 2.4f), size: R(0.06f, 0.14f), speed: R(1f, 4f), max: 40, gravity: -0.12f, delay: 0.12f);
            Bursts(embers, 16, 22); Sphere(embers, 0.6f); Noise(embers, 0.7f, 1.2f); Drag(embers, 0.4f);
            ColorLife(embers, Ramp(new[] { p.b, p.a, p.c }, new[] { 0f, 0.4f, 1f }, 0.05f, 0.5f));
            fx.AddLayer(embers, 0f, true);
            AddLight(fx, new Color(1f, 0.6f, 0.25f), peak: 9f, range: 12f, duration: 0.7f, flicker: 0.15f, y: 1.5f);
            fx.lifetime = 3f;
        }

        // ---------- generic element projectile + impact ----------

        void ElementTrail(VfxEffect fx, DamageType el)
        {
            var p = PaletteFor(el);
            var core = Layer(fx, "Core", VfxAssets.Core, VfxBlend.Additive, 4f, local: true);
            Main(core, life: R(0.08f, 0.12f), size: R(0.6f, 0.8f), speed: 0f, max: 20);
            Rate(core, 40f);
            ColorLife(core, Fade(Color.Lerp(p.a, p.b, 0.5f), 0.05f, 0.5f));
            fx.AddLayer(core, 0.8f);
            var wisps = Layer(fx, "Wisps", VfxAssets.Wisp, VfxBlend.Additive, 2.2f);
            Main(wisps, life: R(0.25f, 0.5f), size: R(0.4f, 0.7f), speed: R(0.1f, 0.5f), max: 50, rot: R(0f, 6.28f));
            Rate(wisps, 45f); Sphere(wisps, 0.12f);
            ColorLife(wisps, Ramp(new[] { p.b, p.a, p.c }, new[] { 0f, 0.4f, 1f }, 0.05f, 0.5f));
            SizeLife(wisps, Curve(0f, 1f, 1f, 0.2f));
            fx.AddLayer(wisps, 0.8f);
            var motes = Layer(fx, "Motes", VfxAssets.Glow, VfxBlend.Additive, 3f);
            Main(motes, life: R(0.4f, 0.9f), size: R(0.05f, 0.12f), speed: R(0.3f, 1.2f), max: 50, gravity: el == DamageType.Necrotic ? 0.6f : -0.05f);
            Rate(motes, 22f, 4f); Sphere(motes, 0.2f); Noise(motes, 0.6f, 1.5f);
            ColorLife(motes, Ramp(new[] { p.b, p.a, p.c }, new[] { 0f, 0.5f, 1f }, 0.05f, 0.5f));
            fx.AddLayer(motes, 0.8f);
            AddLight(fx, p.a, peak: 2.6f, range: 5f, duration: 0.25f, flicker: el == DamageType.Lightning ? 0.4f : 0.1f);
            fx.lifetime = 1f;
        }

        void ElementImpact(VfxEffect fx, DamageType el)
        {
            var p = PaletteFor(el);
            var flash = Layer(fx, "Flash", VfxAssets.Core, VfxBlend.Additive, 2.4f);
            Main(flash, life: 0.1f, size: 0.75f, speed: 0f, max: 1);
            Bursts(flash, 1);
            ColorLife(flash, Fade(Color.Lerp(p.a, p.b, 0.4f), 0f, 1f));
            SizeLife(flash, Curve(0f, 0.6f, 1f, 1.3f));
            fx.AddLayer(flash, 0.8f);
            var sparks = Layer(fx, "Sparks", VfxAssets.Spark, VfxBlend.Additive, 3.5f);
            Main(sparks, life: R(0.18f, 0.45f), size: R(0.08f, 0.16f), speed: R(3f, 8f), max: 30, gravity: el == DamageType.Fire ? 1f : 0.3f);
            Bursts(sparks, 12, 18); Sphere(sparks, 0.15f);
            ColorLife(sparks, Ramp(new[] { Color.white, p.a, p.c }, new[] { 0f, 0.4f, 1f }, 0f, 0.6f));
            Stretch(sparks, 0.05f, 1.3f);
            fx.AddLayer(sparks, 0.8f);
            var ring = Layer(fx, "Ring", VfxAssets.Ring, VfxBlend.Additive, 2f);
            Main(ring, life: 0.25f, size: 2.2f, speed: 0f, max: 1);
            Bursts(ring, 1);
            ColorLife(ring, Fade(p.a, 0f, 1f, 0.8f));
            SizeLife(ring, EaseOut(0.15f, 1f));
            fx.AddLayer(ring, 0.8f);
            var motes = Layer(fx, "Motes", VfxAssets.Glow, VfxBlend.Additive, 3f);
            Main(motes, life: R(0.4f, 0.9f), size: R(0.05f, 0.11f), speed: R(0.5f, 1.8f), max: 20, gravity: -0.05f, delay: 0.05f);
            Bursts(motes, 8, 12); Sphere(motes, 0.25f); Noise(motes, 0.5f, 1.5f); Drag(motes, 0.4f);
            ColorLife(motes, Ramp(new[] { p.b, p.a, p.c }, new[] { 0f, 0.5f, 1f }, 0.05f, 0.5f));
            fx.AddLayer(motes, 0.8f);
            AddLight(fx, p.a, peak: 3.5f, range: 5f, duration: 0.3f, flicker: el == DamageType.Lightning ? 0.5f : 0f);
            fx.lifetime = 1.1f;
        }

        void CastFx(VfxEffect fx, DamageType el)
        {
            var p = PaletteFor(el);
            var core = Layer(fx, "Core", VfxAssets.Core, VfxBlend.Additive, 3.5f, local: true);
            Main(core, life: 0.12f, size: R(0.35f, 0.5f), speed: 0f, max: 10);
            Rate(core, 30f);
            ColorLife(core, Fade(Color.Lerp(p.a, p.b, 0.5f), 0.1f, 0.5f));
            fx.AddLayer(core);
            // motes pulled inward toward the hand (negative speed from a sphere shell)
            var gather = Layer(fx, "Gather", VfxAssets.Glow, VfxBlend.Additive, 3f, local: true);
            Main(gather, life: 0.3f, size: R(0.05f, 0.1f), speed: -3f, max: 40);
            Rate(gather, 45f); Sphere(gather, 0.9f, 0f);
            ColorLife(gather, Ramp(new[] { p.c, p.a, p.b }, new[] { 0f, 0.5f, 1f }, 0.3f, 0.95f));
            Stretch(gather, 0.06f, 1f);
            fx.AddLayer(gather);
            var glyph = Layer(fx, "Glyph", VfxAssets.Circle, VfxBlend.Additive, 1.6f, local: true, y: -1.3f);
            Main(glyph, life: 0.45f, size: 1.6f, speed: 0f, max: 4);
            Rate(glyph, 6f); Flat(glyph);
            ColorLife(glyph, Fade(p.a, 0.3f, 0.6f, 0.6f));
            RotLife(glyph, 1.2f);
            fx.AddLayer(glyph);
            AddLight(fx, p.a, peak: 1.6f, range: 3.5f, duration: 0.2f, flicker: 0.15f);
            fx.lifetime = 0.8f;
        }

        // ---------- frost ----------

        void FrostNovaFx(VfxEffect fx)
        {
            var p = PaletteFor(DamageType.Ice);
            // rune circle flaring under the caster (atmosphere + wind-up read)
            var glyph = Layer(fx, "Glyph", VfxAssets.Circle, VfxBlend.Additive, 2.2f, y: 0.06f);
            Main(glyph, life: 1f, size: 8.4f, speed: 0f, max: 1);
            Bursts(glyph, 1); Flat(glyph);
            ColorLife(glyph, Fade(p.a, 0.08f, 0.45f));
            SizeLife(glyph, Curve(0f, 0.55f, 0.25f, 1f, 1f, 1.04f));
            RotLife(glyph, 0.5f);
            fx.AddLayer(glyph);
            // focus: expanding shock ring
            var ring = Layer(fx, "Ring", VfxAssets.Ring, VfxBlend.Additive, 2.2f, y: 0.15f);
            Main(ring, life: 0.38f, size: 8.8f, speed: 0f, max: 1, delay: 0.04f);
            Bursts(ring, 1); Flat(ring);
            ColorLife(ring, Fade(Color.Lerp(p.a, p.b, 0.4f), 0f, 0.95f));
            SizeLife(ring, EaseOut(0.06f, 1f));
            fx.AddLayer(ring);
            var ring2 = Layer(fx, "Ring2", VfxAssets.Ring, VfxBlend.Additive, 2f, y: 0.1f);
            Main(ring2, life: 0.55f, size: 7.6f, speed: 0f, max: 1, delay: 0.12f);
            Bursts(ring2, 1); Flat(ring2);
            ColorLife(ring2, Fade(p.c, 0f, 0.9f, 0.8f));
            SizeLife(ring2, EaseOut(0.05f, 1f));
            fx.AddLayer(ring2);
            // detail: ice shards skating outward along the ground
            var shards = Layer(fx, "Shards", VfxAssets.Shard, VfxBlend.Additive, 1.2f, y: 0.35f);
            Main(shards, life: R(0.24f, 0.36f), size: R(0.5f, 0.85f), speed: R(11f, 15f), max: 40, color: new Color(0.8f, 0.93f, 1f));
            Bursts(shards, 28); Circle(shards, 0.3f);
            ColorLife(shards, Fade(Color.white, 0f, 0.65f));
            Stretch(shards, 0.04f, 1.2f);
            fx.AddLayer(shards, 0f, true);
            // ice spikes standing where the ring passed
            var spikes = Layer(fx, "Spikes", VfxAssets.Shard, VfxBlend.Alpha, 1.25f, y: 0.45f);
            Main(spikes, life: R(0.9f, 1.4f), size: R(0.7f, 1.3f), speed: 0f, max: 30, color: new Color(0.78f, 0.92f, 1f), delay: 0.16f);
            Bursts(spikes, 18, 22); Circle(spikes, 3.4f, 0.35f);
            ColorLife(spikes, Fade(Color.white, 0.05f, 0.7f, 0.9f));
            SizeLife(spikes, Curve(0f, 0f, 0.12f, 1.1f, 0.25f, 1f, 1f, 0.7f));
            Upright(spikes);
            fx.AddLayer(spikes, 0f, true);
            var spikeGlow = Layer(fx, "SpikeGlow", VfxAssets.Shard, VfxBlend.Additive, 1.4f, y: 0.45f);
            Main(spikeGlow, life: R(0.5f, 0.8f), size: R(0.8f, 1.3f), speed: 0f, max: 30, color: p.a, delay: 0.16f);
            Bursts(spikeGlow, 18, 22); Circle(spikeGlow, 3.4f, 0.35f);
            ColorLife(spikeGlow, Fade(Color.white, 0.05f, 0.4f, 0.8f));
            Upright(spikeGlow);
            fx.AddLayer(spikeGlow, 0f, true);
            // atmosphere: cold mist rolling out
            var mist = Layer(fx, "Mist", VfxAssets.Smoke, VfxBlend.Alpha, 1f, y: 0.35f);
            Main(mist, life: R(1f, 1.6f), size: R(1.6f, 2.6f), speed: R(1.5f, 3f), max: 20, rot: R(0f, 6.28f), color: new Color(0.78f, 0.9f, 1f), delay: 0.05f);
            Bursts(mist, 12, 14); Circle(mist, 0.8f); Drag(mist, 0.6f);
            ColorLife(mist, Fade(Color.white, 0.1f, 0.5f, 0.38f));
            SizeLife(mist, Curve(0f, 0.6f, 1f, 1.6f));
            Sheet(mist, false); Sort(mist);
            fx.AddLayer(mist, 0f, true);
            // aftertaste: frost motes drifting down
            var motes = Layer(fx, "Frost", VfxAssets.Star, VfxBlend.Additive, 2.5f, y: 1.6f);
            Main(motes, life: R(1.2f, 2.2f), size: R(0.08f, 0.2f), speed: R(0f, 0.3f), max: 50, gravity: 0.03f, rot: R(0f, 6.28f), delay: 0.1f);
            Bursts(motes, 26, 34); Circle(motes, 3.6f); Noise(motes, 0.35f, 0.8f);
            ColorLife(motes, Ramp(new[] { Color.white, p.a, p.c }, new[] { 0f, 0.5f, 1f }, 0.1f, 0.6f));
            fx.AddLayer(motes, 0f, true);
            AddLight(fx, new Color(0.55f, 0.8f, 1f), peak: 7f, range: 11f, duration: 0.8f, y: 1.2f);
            fx.lifetime = 2.6f;
        }

        // ---------- holy ----------

        void HolyLightFx(VfxEffect fx)
        {
            var p = PaletteFor(DamageType.Holy);
            var pillar = Layer(fx, "Pillar", VfxAssets.Wisp, VfxBlend.Additive, 3.2f, y: 3.4f);
            Main(pillar, life: 0.7f, size: 1f, speed: 0f, max: 3);
            var pm = pillar.main; pm.startSize3D = true;
            pm.startSizeX = new ParticleSystem.MinMaxCurve(2.4f); pm.startSizeY = new ParticleSystem.MinMaxCurve(7.5f); pm.startSizeZ = new ParticleSystem.MinMaxCurve(1f);
            Bursts(pillar, 2);
            ColorLife(pillar, Fade(new Color(1f, 0.93f, 0.7f), 0.08f, 0.5f));
            var psz = pillar.sizeOverLifetime; psz.enabled = true; psz.separateAxes = true;
            psz.x = new ParticleSystem.MinMaxCurve(1f, Curve(0f, 1.2f, 1f, 0.2f)); psz.y = new ParticleSystem.MinMaxCurve(1f, Curve(0f, 1f, 1f, 1f)); psz.z = new ParticleSystem.MinMaxCurve(1f, Curve(0f, 1f, 1f, 1f));
            Upright(pillar);
            fx.AddLayer(pillar);
            var flash = Layer(fx, "Flash", VfxAssets.Core, VfxBlend.Additive, 4f, y: 1.2f);
            Main(flash, life: 0.2f, size: 3.2f, speed: 0f, max: 1);
            Bursts(flash, 1);
            ColorLife(flash, Fade(p.b, 0f, 1f));
            fx.AddLayer(flash);
            var circle = Layer(fx, "Circle", VfxAssets.Circle, VfxBlend.Additive, 2f, y: 0.06f);
            Main(circle, life: 1.2f, size: 6f, speed: 0f, max: 1);
            Bursts(circle, 1); Flat(circle);
            ColorLife(circle, Fade(p.a, 0.12f, 0.5f, 0.9f));
            SizeLife(circle, Curve(0f, 0.7f, 0.3f, 1f, 1f, 1.05f));
            RotLife(circle, -0.4f);
            fx.AddLayer(circle);
            // rings rising around the caster
            var rings = Layer(fx, "Rings", VfxAssets.Ring, VfxBlend.Additive, 2.4f, y: 0.2f);
            Main(rings, life: 0.75f, size: 2.4f, speed: 0f, max: 4);
            var em = rings.emission;
            em.SetBursts(new[] { new ParticleSystem.Burst(0f, 1), new ParticleSystem.Burst(0.12f, 1), new ParticleSystem.Burst(0.24f, 1) });
            Flat(rings);
            var vel = rings.velocityOverLifetime; vel.enabled = true; vel.space = ParticleSystemSimulationSpace.World;
            vel.x = new ParticleSystem.MinMaxCurve(0f); vel.y = new ParticleSystem.MinMaxCurve(2.8f); vel.z = new ParticleSystem.MinMaxCurve(0f);
            ColorLife(rings, Fade(p.b, 0.05f, 0.4f));
            SizeLife(rings, Curve(0f, 0.6f, 1f, 1.2f));
            fx.AddLayer(rings);
            // motes spiralling up
            var motes = Layer(fx, "Motes", VfxAssets.Glow, VfxBlend.Additive, 3f, y: 0.2f);
            Main(motes, life: R(1f, 1.8f), size: R(0.07f, 0.15f), speed: 0f, max: 60, delay: 0.05f);
            Bursts(motes, 34, 40); Circle(motes, 1.3f);
            var mv = motes.velocityOverLifetime; mv.enabled = true; mv.space = ParticleSystemSimulationSpace.Local;
            mv.x = new ParticleSystem.MinMaxCurve(0f, 0f); mv.z = new ParticleSystem.MinMaxCurve(0f, 0f);   // all three axes must share a curve mode
            mv.y = new ParticleSystem.MinMaxCurve(1.4f, 2.6f); mv.orbitalY = new ParticleSystem.MinMaxCurve(1.6f); mv.radial = new ParticleSystem.MinMaxCurve(-0.15f);
            ColorLife(motes, Ramp(new[] { Color.white, p.a, p.c }, new[] { 0f, 0.5f, 1f }, 0.1f, 0.55f));
            fx.AddLayer(motes);
            var stars = Layer(fx, "Sparkles", VfxAssets.Star, VfxBlend.Additive, 2.6f, y: 1.1f);
            Main(stars, life: R(0.5f, 0.9f), size: R(0.3f, 0.6f), speed: R(0.2f, 0.6f), max: 12, rot: R(0f, 0.8f), delay: 0.15f);
            Bursts(stars, 8); Sphere(stars, 1.2f);
            ColorLife(stars, Fade(p.c, 0.2f, 0.6f));
            SizeLife(stars, Curve(0f, 0f, 0.3f, 1f, 1f, 0f));
            fx.AddLayer(stars);
            AddLight(fx, new Color(1f, 0.85f, 0.45f), peak: 6f, range: 9f, duration: 0.9f, y: 2f);
            fx.lifetime = 2.4f;
        }

        // ---------- blink ----------

        void BlinkFx(VfxEffect fx, bool vanish)
        {
            var p = PaletteFor(DamageType.Spirit);
            var flash = Layer(fx, "Flash", VfxAssets.Core, VfxBlend.Additive, 4f);
            Main(flash, life: 0.18f, size: 2.4f, speed: 0f, max: 1);
            Bursts(flash, 1);
            ColorLife(flash, Fade(p.b, 0f, 1f));
            SizeLife(flash, vanish ? Curve(0f, 1.2f, 1f, 0.1f) : Curve(0f, 0.2f, 1f, 1.3f));
            fx.AddLayer(flash);
            var motes = Layer(fx, "Motes", VfxAssets.Glow, VfxBlend.Additive, 3f);
            Main(motes, life: R(0.25f, 0.5f), size: R(0.06f, 0.13f), speed: vanish ? -4f : 4f, max: 40);
            Bursts(motes, 26, 32); Sphere(motes, vanish ? 1.3f : 0.2f, vanish ? 0f : 1f);
            ColorLife(motes, Ramp(new[] { p.b, p.a, p.c }, new[] { 0f, 0.5f, 1f }, 0f, 0.6f));
            Stretch(motes, 0.05f, 1f);
            fx.AddLayer(motes);
            var wisps = Layer(fx, "Wisps", VfxAssets.Wisp, VfxBlend.Additive, 2f);
            Main(wisps, life: R(0.4f, 0.7f), size: R(0.6f, 1.1f), speed: R(0.5f, 1.5f), max: 10, rot: R(0f, 6.28f));
            Bursts(wisps, 6); Sphere(wisps, 0.4f);
            ColorLife(wisps, Fade(p.a, 0.1f, 0.5f, 0.8f));
            fx.AddLayer(wisps);
            var ring = Layer(fx, "Ring", VfxAssets.Ring, VfxBlend.Additive, 2f, y: -0.9f);
            Main(ring, life: 0.35f, size: 2.6f, speed: 0f, max: 1);
            Bursts(ring, 1); Flat(ring);
            ColorLife(ring, Fade(p.a, 0f, 1f));
            SizeLife(ring, vanish ? Curve(0f, 1f, 1f, 0.1f) : EaseOut(0.1f, 1f));
            fx.AddLayer(ring);
            AddLight(fx, p.a, peak: 3.5f, range: 6f, duration: 0.35f);
            fx.lifetime = 1f;
        }

        // ---------- generic bursts (tintable) ----------

        void MagicBurst(VfxEffect fx)
        {
            var flash = Layer(fx, "Flash", VfxAssets.Core, VfxBlend.Additive, 3.5f);
            Main(flash, life: 0.16f, size: 2.6f, speed: 0f, max: 1, color: Color.white);
            Bursts(flash, 1);
            ColorLife(flash, Fade(Color.white, 0f, 1f));
            fx.AddLayer(flash, 0.6f);
            var ring = Layer(fx, "Ring", VfxAssets.Ring, VfxBlend.Additive, 2.4f, y: -0.25f);
            Main(ring, life: 0.45f, size: 3.4f, speed: 0f, max: 1);
            Bursts(ring, 1); Flat(ring);
            ColorLife(ring, Fade(Color.white, 0f, 1f, 0.9f));
            SizeLife(ring, EaseOut(0.1f, 1f));
            fx.AddLayer(ring, 1f);
            var motes = Layer(fx, "Motes", VfxAssets.Glow, VfxBlend.Additive, 3f);
            Main(motes, life: R(0.5f, 1.2f), size: R(0.06f, 0.14f), speed: R(1.5f, 4f), max: 50, gravity: -0.1f);
            Bursts(motes, 20, 26); Sphere(motes, 0.4f); Drag(motes, 0.5f); Noise(motes, 0.4f, 1.2f);
            ColorLife(motes, Fade(Color.white, 0.05f, 0.55f));
            fx.AddLayer(motes, 1f, true);
            var stars = Layer(fx, "Sparkles", VfxAssets.Star, VfxBlend.Additive, 2.4f);
            Main(stars, life: R(0.4f, 0.8f), size: R(0.25f, 0.5f), speed: R(0.2f, 0.8f), max: 12, rot: R(0f, 0.8f), delay: 0.1f);
            Bursts(stars, 6); Sphere(stars, 0.9f);
            ColorLife(stars, Fade(Color.white, 0.2f, 0.6f));
            SizeLife(stars, Curve(0f, 0f, 0.3f, 1f, 1f, 0f));
            fx.AddLayer(stars, 0.6f);
            AddLight(fx, Color.white, peak: 4f, range: 7f, duration: 0.5f);
            fx.lifetime = 1.6f;
        }

        void DustBurst(VfxEffect fx)
        {
            var dust = Layer(fx, "Dust", VfxAssets.Smoke, VfxBlend.Alpha, 1f);
            Main(dust, life: R(0.9f, 1.6f), size: R(1f, 1.8f), speed: R(1f, 2.6f), max: 20, rot: R(0f, 6.28f), gravity: -0.03f);
            Bursts(dust, 9, 12); Sphere(dust, 0.5f); Drag(dust, 0.6f);
            ColorLife(dust, Fade(Color.white, 0.1f, 0.5f, 0.55f));
            SizeLife(dust, Curve(0f, 0.6f, 1f, 1.6f));
            Sheet(dust, false); Sort(dust);
            fx.AddLayer(dust, 0.85f, true);
            var chips = Layer(fx, "Chips", VfxAssets.Chip, VfxBlend.Alpha, 1f);
            Main(chips, life: R(0.6f, 1.1f), size: R(0.12f, 0.28f), speed: R(3f, 6f), max: 30, gravity: 2.2f, rot: R(0f, 6.28f));
            Bursts(chips, 10, 14); Sphere(chips, 0.3f, 1f);
            ColorLife(chips, Fade(Color.white, 0f, 0.8f));
            RotLife(chips, R(-6f, 6f));
            fx.AddLayer(chips, 0.6f, true);
            var ring = Layer(fx, "Ring", VfxAssets.Ring, VfxBlend.Alpha, 1f, y: -0.25f);
            Main(ring, life: 0.5f, size: 3.2f, speed: 0f, max: 1);
            Bursts(ring, 1); Flat(ring);
            ColorLife(ring, Fade(Color.white, 0f, 1f, 0.6f));
            SizeLife(ring, EaseOut(0.1f, 1f));
            fx.AddLayer(ring, 0.85f);
            fx.lifetime = 1.8f;
        }

        // =====================================================================
        // Builder helpers
        // =====================================================================

        static ParticleSystem Layer(VfxEffect fx, string name, string tex, VfxBlend blend, float intensity, bool local = false, float y = 0f)
        {
            var go = new GameObject(name);
            go.transform.SetParent(fx.transform, false);
            go.transform.localPosition = new Vector3(0f, y, 0f);
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = ps.main;
            main.loop = false; main.playOnAwake = false; main.duration = 1f;
            main.simulationSpace = local ? ParticleSystemSimulationSpace.Local : ParticleSystemSimulationSpace.World;
            main.scalingMode = ParticleSystemScalingMode.Local;
            var em = ps.emission; em.rateOverTime = 0f;
            var sh = ps.shape; sh.enabled = false;
            var r = go.GetComponent<ParticleSystemRenderer>();
            r.sharedMaterial = VfxAssets.Mat(tex, blend, intensity);
            r.renderMode = ParticleSystemRenderMode.Billboard;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            r.receiveShadows = false;
            r.maxParticleSize = 3f;
            r.sortingFudge = blend == VfxBlend.Additive ? 0f : 2f;
            return ps;
        }

        static ParticleSystem.MinMaxCurve R(float a, float b) { return new ParticleSystem.MinMaxCurve(a, b); }

        static void Main(ParticleSystem ps, ParticleSystem.MinMaxCurve life, ParticleSystem.MinMaxCurve size, ParticleSystem.MinMaxCurve speed,
            int max, float gravity = 0f, ParticleSystem.MinMaxCurve? rot = null, Color? color = null, float delay = 0f)
        {
            var m = ps.main;
            m.startLifetime = life; m.startSize = size; m.startSpeed = speed;
            m.maxParticles = max; m.gravityModifier = gravity; m.startDelay = delay;
            if (rot.HasValue) m.startRotation = rot.Value;
            m.startColor = color ?? Color.white;
            float longest = life.mode == ParticleSystemCurveMode.TwoConstants ? life.constantMax : life.constant;
            m.duration = Mathf.Max(0.05f, Mathf.Min(1f, longest));
        }

        static void Rate(ParticleSystem ps, float perSecond, float perMeter = 0f)
        {
            var m = ps.main; m.loop = true;
            var em = ps.emission; em.rateOverTime = perSecond; em.rateOverDistance = perMeter;
        }

        static void Bursts(ParticleSystem ps, int min, int max = -1)
        {
            var em = ps.emission;
            em.SetBursts(new[] { new ParticleSystem.Burst(0f, (short)min, (short)(max < 0 ? min : max)) });
        }

        static void Sphere(ParticleSystem ps, float radius, float thickness = 1f)
        {
            var sh = ps.shape; sh.enabled = true; sh.shapeType = ParticleSystemShapeType.Sphere;
            sh.radius = radius; sh.radiusThickness = thickness;
        }

        /// <summary>Horizontal circle (XZ plane): particles fly outward along the ground.</summary>
        static void Circle(ParticleSystem ps, float radius, float thickness = 1f)
        {
            var sh = ps.shape; sh.enabled = true; sh.shapeType = ParticleSystemShapeType.Circle;
            sh.radius = radius; sh.radiusThickness = thickness;
            sh.rotation = new Vector3(90f, 0f, 0f);
        }

        static void Noise(ParticleSystem ps, float strength, float frequency)
        {
            var n = ps.noise; n.enabled = true; n.strength = strength; n.frequency = frequency;
            n.scrollSpeed = 0.5f; n.damping = true; n.quality = ParticleSystemNoiseQuality.Low;
        }

        /// <summary>Air drag: particles burst fast and coast to a stop instead of flying away at constant speed.</summary>
        static void Drag(ParticleSystem ps, float amount)
        {
            var l = ps.limitVelocityOverLifetime; l.enabled = true;
            l.limit = new ParticleSystem.MinMaxCurve(1000f); l.dampen = 0f;
            l.drag = new ParticleSystem.MinMaxCurve(amount * 6f);
            l.multiplyDragByParticleSize = false; l.multiplyDragByParticleVelocity = false;
        }

        static void ColorLife(ParticleSystem ps, Gradient g)
        {
            var c = ps.colorOverLifetime; c.enabled = true; c.color = new ParticleSystem.MinMaxGradient(g);
        }

        static void SizeLife(ParticleSystem ps, AnimationCurve curve)
        {
            var s = ps.sizeOverLifetime; s.enabled = true; s.size = new ParticleSystem.MinMaxCurve(1f, curve);
        }

        static void RotLife(ParticleSystem ps, ParticleSystem.MinMaxCurve radPerSec)
        {
            var r = ps.rotationOverLifetime; r.enabled = true; r.z = radPerSec;
        }

        static void Sheet(ParticleSystem ps, bool animate)
        {
            var t = ps.textureSheetAnimation; t.enabled = true;
            t.mode = ParticleSystemAnimationMode.Grid; t.numTilesX = 4; t.numTilesY = 4;
            t.animation = ParticleSystemAnimationType.WholeSheet;
            if (animate)
            {
                t.frameOverTime = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 0f, 1f, 1f));
                t.startFrame = new ParticleSystem.MinMaxCurve(0f, 4f);
                t.cycleCount = 1;
            }
            else
            {
                t.frameOverTime = new ParticleSystem.MinMaxCurve(0f);
                t.startFrame = new ParticleSystem.MinMaxCurve(0f, 15f);
            }
        }

        static void Stretch(ParticleSystem ps, float velocityScale, float lengthScale)
        {
            var r = ps.GetComponent<ParticleSystemRenderer>();
            r.renderMode = ParticleSystemRenderMode.Stretch; r.velocityScale = velocityScale; r.lengthScale = lengthScale;
        }

        static void Flat(ParticleSystem ps)
        {
            var r = ps.GetComponent<ParticleSystemRenderer>();
            r.renderMode = ParticleSystemRenderMode.HorizontalBillboard;
            r.maxParticleSize = 50f;
        }

        static void Upright(ParticleSystem ps)
        {
            var r = ps.GetComponent<ParticleSystemRenderer>();
            r.renderMode = ParticleSystemRenderMode.VerticalBillboard;
            r.maxParticleSize = 50f;
        }

        static void Sort(ParticleSystem ps)
        {
            ps.GetComponent<ParticleSystemRenderer>().sortMode = ParticleSystemSortMode.Distance;
        }

        static void AddLight(VfxEffect fx, Color c, float peak, float range, float duration, float flicker = 0f, float y = 0.6f)
        {
            var go = new GameObject("Light");
            go.transform.SetParent(fx.transform, false);
            go.transform.localPosition = new Vector3(0f, y, 0f);
            var l = go.AddComponent<Light>();
            l.type = LightType.Point; l.shadows = LightShadows.None; l.enabled = false;
            l.renderMode = LightRenderMode.ForcePixel;
            fx.fxLight = l; fx.lightColor = c; fx.lightPeak = peak; fx.lightRange = range;
            fx.lightDuration = duration; fx.lightFlicker = flicker;
        }

        static AnimationCurve Curve(params float[] tv)
        {
            var keys = new Keyframe[tv.Length / 2];
            for (int i = 0; i < keys.Length; i++) keys[i] = new Keyframe(tv[i * 2], tv[i * 2 + 1]);
            var c = new AnimationCurve(keys);
            for (int i = 0; i < keys.Length; i++) c.SmoothTangents(i, 0f);
            return c;
        }

        /// <summary>0→1 with a fast start and soft landing (rings, shockwaves).</summary>
        static AnimationCurve EaseOut(float from, float to)
        {
            var c = new AnimationCurve(new Keyframe(0f, from, 3f, 3f), new Keyframe(1f, to, 0f, 0f));
            return c;
        }

        /// <summary>Single colour, alpha fades in by <paramref name="inEnd"/> and out from <paramref name="outStart"/>.</summary>
        static Gradient Fade(Color c, float inEnd, float outStart, float peakAlpha = 1f)
        {
            var g = new Gradient();
            var alphas = inEnd <= 0f
                ? new[] { new GradientAlphaKey(peakAlpha, 0f), new GradientAlphaKey(peakAlpha, Mathf.Max(0.01f, outStart)), new GradientAlphaKey(0f, 1f) }
                : new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(peakAlpha, inEnd), new GradientAlphaKey(peakAlpha, Mathf.Max(inEnd + 0.01f, outStart)), new GradientAlphaKey(0f, 1f) };
            g.SetKeys(new[] { new GradientColorKey(c, 0f), new GradientColorKey(c, 1f) }, alphas);
            return g;
        }

        /// <summary>Colour ramp over life with the same fade-in / fade-out alpha shape.</summary>
        static Gradient Ramp(Color[] colors, float[] times, float inEnd, float outStart, float peakAlpha = 1f)
        {
            var g = new Gradient();
            var ck = new GradientColorKey[colors.Length];
            for (int i = 0; i < colors.Length; i++) ck[i] = new GradientColorKey(colors[i], times[i]);
            var f = Fade(Color.white, inEnd, outStart, peakAlpha);
            g.SetKeys(ck, f.alphaKeys);
            return g;
        }
    }
}
