using System.Collections;
using UnityEngine;

namespace Ashvale.VFX
{
    /// <summary>
    /// Each spell its own look (the user, 2026-11-24: "every spell must have its own icon and its own effect, never reused,
    /// not a recolour of the same shape"; Chapter VIII's Ice Spike looked exactly like the lightning bolts). Spells that
    /// shared a kind's one stock effect (every lance was the lightning <see cref="SpellVfx.Bolt"/>, eight novas the same
    /// burst...) get their own here, picked by the spell's id; a spell not listed keeps its kind's effect. Built from code,
    /// in layers (focus, atmosphere, detail, aftertaste), each one-shot system cleaning itself up.
    /// </summary>
    public static class SpellLooks
    {
        // ---------------------------------------------------------------- what has its own look

        public static bool HasLance(string id) => id == IceSpike || id == FrostLance || id == CrystalLance || id == SaltLance || id == ShadowLance;
        public const string IceSpike = "skill_c8_ice_spike", FrostLance = "skill_frost_lance", CrystalLance = "skill_c8m_crystal_lance",
            SaltLance = "skill_salt_lance", ShadowLance = "skill_ww_shadow_lance";

        // ---------------------------------------------------------------- one-shot particle layers

        struct Layer
        {
            public string tex; public VfxBlend blend; public float glow;
            public int count; public Vector2 life, speed, size; public Color from, to;
            public float gravity; public ParticleSystemShapeType shape; public float radius, arc; public Vector3 scale;
            public bool stretch, flat, local; public float growTo, noise, rate, duration;
        }

        /// <summary>Particle sizes are authored at body scale; the camera sits high above, so they're drawn this much bigger,
        /// and additive layers this much brighter (read in a dark cave and in daylight).</summary>
        const float SizeScale = 2.2f, AdditiveGlow = 2.5f;

        static Layer L(string tex, VfxBlend blend, int count, Vector2 life, Vector2 speed, Vector2 size, Color from, Color to)
            => new Layer { tex = tex, blend = blend, glow = 1f, count = count, life = life, speed = speed, size = size, from = from, to = to,
                           shape = ParticleSystemShapeType.Sphere, radius = 0.2f, arc = 360f, scale = Vector3.one, growTo = 1f };

        /// <summary>Spawn one layer at a point, facing <paramref name="rot"/> (the shape's +Z is its direction).</summary>
        static ParticleSystem Play(Layer l, Vector3 at, Quaternion rot, Transform follow = null, float delay = 0f)
        {
            var go = new GameObject("SpellLook");
            go.transform.SetPositionAndRotation(at, rot);
            if (follow != null) go.transform.SetParent(follow, true);
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var m = ps.main;
            m.loop = false; m.playOnAwake = false; m.duration = Mathf.Max(0.05f, l.duration); m.startDelay = delay;
            m.startLifetime = new ParticleSystem.MinMaxCurve(l.life.x, l.life.y);
            m.startSpeed = new ParticleSystem.MinMaxCurve(l.speed.x, l.speed.y);
            m.startSize = new ParticleSystem.MinMaxCurve(l.size.x * SizeScale, l.size.y * SizeScale);   // (read from the game's high camera)
            m.startColor = Color.white; m.gravityModifier = l.gravity; m.maxParticles = Mathf.Max(8, l.count * 2);
            m.simulationSpace = l.local ? ParticleSystemSimulationSpace.Local : ParticleSystemSimulationSpace.World;
            m.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
            var em = ps.emission;
            if (l.rate > 0f) em.rateOverTime = l.rate;
            else { em.rateOverTime = 0f; em.SetBursts(new[] { new ParticleSystem.Burst(0f, (short)l.count) }); }
            var sh = ps.shape; sh.enabled = true; sh.shapeType = l.shape; sh.radius = Mathf.Max(0.01f, l.radius); sh.arc = l.arc; sh.scale = l.scale;
            if (l.shape == ParticleSystemShapeType.Cone) sh.angle = 25f;
            var col = ps.colorOverLifetime; col.enabled = true;
            var g = new Gradient();
            g.SetKeys(new[] { new GradientColorKey(l.from, 0f), new GradientColorKey(l.to, 1f) },
                      new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(l.from.a, 0.1f), new GradientAlphaKey(l.to.a, 0.6f), new GradientAlphaKey(0f, 1f) });
            col.color = g;
            var sz = ps.sizeOverLifetime; sz.enabled = true;
            sz.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.EaseInOut(0f, 1f, 1f, l.growTo));
            if (l.noise > 0f) { var n = ps.noise; n.enabled = true; n.strength = l.noise; n.frequency = 0.8f; n.scrollSpeed = 0.4f; }
            var r = go.GetComponent<ParticleSystemRenderer>();
            r.sharedMaterial = VfxAssets.Mat(l.tex, l.blend, l.blend == VfxBlend.Additive ? Mathf.Max(l.glow, AdditiveGlow) : l.glow);
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            if (l.stretch) { r.renderMode = ParticleSystemRenderMode.Stretch; r.velocityScale = 0.08f; r.lengthScale = 1.6f; }
            else if (l.flat) r.renderMode = ParticleSystemRenderMode.HorizontalBillboard;
            if (l.blend == VfxBlend.Alpha) r.sortMode = ParticleSystemSortMode.Distance;
            ps.Play();
            Object.Destroy(go, delay + Mathf.Max(0.05f, l.duration) + l.life.y + 0.5f);
            return ps;
        }

        static ParticleSystem Play(Layer l, Vector3 at) => Play(l, at, Quaternion.identity);

        /// <summary>A short flash of light (an effect's one light), fading out.</summary>
        static void Flash(Vector3 at, Color c, float intensity, float range, float seconds)
        {
            var go = new GameObject("SpellLook Light");
            go.transform.position = at;
            var li = go.AddComponent<Light>(); li.type = LightType.Point; li.color = c; li.range = range; li.intensity = intensity; li.shadows = LightShadows.None;
            go.AddComponent<FadeLight>().Begin(intensity, seconds);
        }

        static Color A(Color c, float a) { c.a = a; return c; }
        static Color Hdr(Color c, float k) => new Color(c.r * k, c.g * k, c.b * k, c.a);
        static Quaternion Along(Vector3 dir) => dir.sqrMagnitude > 0.0001f ? Quaternion.LookRotation(dir) : Quaternion.identity;
        static Quaternion Up => Quaternion.Euler(-90f, 0f, 0f);

        // ---------------------------------------------------------------- lances

        /// <summary>A lance's look from <paramref name="from"/> to <paramref name="to"/> (at chest height). False: not one of these.</summary>
        public static bool Lance(string id, Vector3 from, Vector3 to, Color tint, MonoBehaviour host)
        {
            switch (id)
            {
                case IceSpike: host.StartCoroutine(IceSpikeFlight(from, to)); return true;
                case FrostLance: host.StartCoroutine(FrostRay(from, to)); return true;
                case CrystalLance: host.StartCoroutine(CrystalSpikes(from, to)); return true;
                case SaltLance: SaltSpray(from, to); return true;
                case ShadowLance: ShadowSpear(from, to); return true;
            }
            return false;
        }

        static readonly Color Ice = new Color(0.66f, 0.85f, 1f), IceWhite = new Color(0.92f, 0.97f, 1f), IceDeep = new Color(0.18f, 0.44f, 0.66f);

        /// <summary>Ice Spike: a spear of ice flies out, shedding frost and splinters, and bursts in a ring of frost where it ends.</summary>
        static IEnumerator IceSpikeFlight(Vector3 from, Vector3 to)
        {
            Vector3 dir = to - from; float len = dir.magnitude; dir = len > 0.01f ? dir / len : Vector3.forward;
            // the spear itself: a long pale shard with a bright core, travelling
            var body = new GameObject("Ice Spike");
            body.transform.SetPositionAndRotation(from, Along(dir));
            // (a stretched shard needs a speed of its own to draw long: the spear's facets fly with it, along its way)
            var core = L(VfxAssets.Shard, VfxBlend.Additive, 0, new Vector2(0.12f, 0.18f), new Vector2(18f, 24f), new Vector2(0.35f, 0.5f), Hdr(IceWhite, 3f), Hdr(Ice, 1.5f));
            core.rate = 90f; core.duration = 0.4f; core.shape = ParticleSystemShapeType.Cone; core.radius = 0.02f; core.stretch = true;
            Play(core, from, Along(dir), body.transform);
            var head = L(VfxAssets.Core, VfxBlend.Additive, 0, new Vector2(0.06f, 0.08f), Vector2.zero, new Vector2(0.45f, 0.6f), Hdr(IceWhite, 3f), Hdr(Ice, 2f));
            head.rate = 80f; head.duration = 0.4f; head.local = true; head.radius = 0.01f;
            Play(head, from, Quaternion.identity, body.transform);
            // its frost trail: white motes left behind, drifting down; and a cold mist
            var trail = L(VfxAssets.Glow, VfxBlend.Additive, 0, new Vector2(0.4f, 0.8f), new Vector2(0f, 0.3f), new Vector2(0.12f, 0.3f), Hdr(IceWhite, 1.6f), A(Ice, 0.6f));
            trail.rate = 90f; trail.duration = 0.4f; trail.gravity = 0.15f; trail.radius = 0.15f;
            Play(trail, from, Quaternion.identity, body.transform);
            var mist = L(VfxAssets.Smoke, VfxBlend.Alpha, 0, new Vector2(0.6f, 1.1f), new Vector2(0f, 0.2f), new Vector2(0.5f, 0.9f), A(IceWhite, 0.35f), A(Ice, 0f));
            mist.rate = 30f; mist.duration = 0.4f; mist.growTo = 2f;
            Play(mist, from, Quaternion.identity, body.transform);
            var li = body.AddComponent<Light>(); li.type = LightType.Point; li.color = Ice; li.range = 5f; li.intensity = 2.2f; li.shadows = LightShadows.None;
            float t = 0f, dur = Mathf.Max(0.12f, len / 55f);
            while (t < dur)
            {
                t += Time.deltaTime;
                if (body == null) yield break;
                body.transform.position = Vector3.Lerp(from, to, t / dur);
                yield return null;
            }
            // shatter: a flat ring of frost, splinters flung out, snow settling, a cold flash
            if (body != null) { foreach (Transform c in body.transform) c.SetParent(null, true); Object.Destroy(body); }
            FrostBurst(to, 1.6f);
        }

        /// <summary>Where ice breaks: a frost ring on the ground, splinters, a few flakes drifting down, a cold flash.</summary>
        public static void FrostBurst(Vector3 at, float r)
        {
            Vector3 ground = new Vector3(at.x, at.y - 1.05f, at.z);
            var ring = L(VfxAssets.Ring, VfxBlend.Additive, 1, new Vector2(0.45f, 0.45f), Vector2.zero, new Vector2(r * 0.6f, r * 0.6f), Hdr(IceWhite, 1.8f), A(Ice, 0f));
            ring.flat = true; ring.growTo = 3.2f; ring.radius = 0.01f;
            Play(ring, ground + Vector3.up * 0.08f);
            var shards = L(VfxAssets.Shard, VfxBlend.Additive, 16, new Vector2(0.3f, 0.6f), new Vector2(4f, 8f), new Vector2(0.12f, 0.28f), Hdr(IceWhite, 2f), A(Ice, 0.5f));
            shards.stretch = true; shards.gravity = 0.8f; shards.radius = 0.2f;
            Play(shards, at);
            var flakes = L(VfxAssets.Star, VfxBlend.Additive, 14, new Vector2(1f, 1.8f), new Vector2(0.2f, 0.8f), new Vector2(0.06f, 0.14f), IceWhite, A(Ice, 0.3f));
            flakes.gravity = 0.06f; flakes.radius = r * 0.6f; flakes.noise = 0.25f;
            Play(flakes, at + Vector3.up * 0.4f);
            Flash(at, Ice, 3f, 6f, 0.3f);
        }

        /// <summary>Frost Lance: a white-blue ray, and ice crystals growing up along it one after another, then shattering.</summary>
        static IEnumerator FrostRay(Vector3 from, Vector3 to)
        {
            Vector3 dir = to - from; float len = dir.magnitude; dir = len > 0.01f ? dir / len : Vector3.forward;
            Combat.CombatFx.StraightLine(from, to, IceWhite, 0.35f);   // the ray, white, a breath long
            int n = Mathf.Clamp(Mathf.RoundToInt(len / 1.2f), 3, 14);
            for (int i = 0; i < n; i++)
            {
                Vector3 p = from + dir * (len * (i + 0.5f) / n);
                Vector3 g = new Vector3(p.x, p.y - 1.05f, p.z);
                var crystal = L(VfxAssets.Shard, VfxBlend.Additive, 3, new Vector2(0.6f, 0.9f), new Vector2(0.05f, 0.1f), new Vector2(0.5f, 0.9f), Hdr(IceWhite, 1.8f), A(IceDeep, 0.4f));
                crystal.radius = 0.25f; crystal.shape = ParticleSystemShapeType.Circle;
                Play(crystal, g + Vector3.up * 0.35f, Up);
                var rime = L(VfxAssets.Glow, VfxBlend.Additive, 5, new Vector2(0.5f, 0.9f), new Vector2(0.1f, 0.4f), new Vector2(0.15f, 0.3f), A(IceWhite, 0.8f), A(Ice, 0f));
                rime.radius = 0.4f;
                Play(rime, g + Vector3.up * 0.2f);
                yield return new WaitForSeconds(0.025f);
            }
            var mist = L(VfxAssets.Smoke, VfxBlend.Alpha, 8, new Vector2(1f, 1.6f), new Vector2(0.1f, 0.3f), new Vector2(0.8f, 1.3f), A(IceWhite, 0.3f), A(Ice, 0f));
            mist.shape = ParticleSystemShapeType.Box; mist.scale = new Vector3(0.6f, 0.2f, len); mist.growTo = 1.8f;
            Play(mist, (from + to) * 0.5f - Vector3.up * 0.8f, Along(dir));
            Flash((from + to) * 0.5f, Ice, 2.2f, len * 0.6f + 2f, 0.35f);
        }

        static readonly Color Violet = new Color(0.72f, 0.42f, 1f), VioletDeep = new Color(0.35f, 0.12f, 0.6f);

        /// <summary>Crystal Lance: violet crystal spikes break up out of the floor along the line, with grit and a violet glow.</summary>
        static IEnumerator CrystalSpikes(Vector3 from, Vector3 to)
        {
            Vector3 dir = to - from; float len = dir.magnitude; dir = len > 0.01f ? dir / len : Vector3.forward;
            int n = Mathf.Clamp(Mathf.RoundToInt(len / 1.6f), 3, 10);
            for (int i = 0; i < n; i++)
            {
                Vector3 p = from + dir * (len * (i + 0.5f) / n);
                Vector3 g = new Vector3(p.x, p.y - 1.05f, p.z);
                var spikes = L(VfxAssets.Shard, VfxBlend.Additive, 4, new Vector2(0.55f, 0.8f), new Vector2(3f, 5f), new Vector2(0.25f, 0.45f), Hdr(Violet, 2.4f), A(VioletDeep, 0.5f));
                spikes.stretch = true; spikes.shape = ParticleSystemShapeType.Cone; spikes.radius = 0.3f; spikes.gravity = 1.4f;
                Play(spikes, g + Vector3.up * 0.05f, Up);
                var grit = L(VfxAssets.Chip, VfxBlend.Alpha, 6, new Vector2(0.5f, 0.9f), new Vector2(2f, 4f), new Vector2(0.06f, 0.12f), new Color(0.4f, 0.32f, 0.45f), A(new Color(0.25f, 0.2f, 0.28f), 0.6f));
                grit.gravity = 1.6f; grit.shape = ParticleSystemShapeType.Hemisphere; grit.radius = 0.3f;
                Play(grit, g + Vector3.up * 0.05f, Up);
                yield return new WaitForSeconds(0.04f);
            }
            var glow = L(VfxAssets.Glow, VfxBlend.Additive, 10, new Vector2(0.8f, 1.4f), new Vector2(0.2f, 0.6f), new Vector2(0.15f, 0.3f), Hdr(Violet, 1.6f), A(VioletDeep, 0f));
            glow.shape = ParticleSystemShapeType.Box; glow.scale = new Vector3(0.6f, 0.4f, len);
            Play(glow, (from + to) * 0.5f - Vector3.up * 0.7f, Along(dir));
            Flash((from + to) * 0.5f, Violet, 2.4f, len * 0.6f + 2f, 0.4f);
        }

        /// <summary>Salt Lance: a hissing stream of white salt grains, a crust-white puff where it stops.</summary>
        static void SaltSpray(Vector3 from, Vector3 to)
        {
            Vector3 dir = to - from; float len = dir.magnitude; dir = len > 0.01f ? dir / len : Vector3.forward;
            Color salt = new Color(0.96f, 0.95f, 0.9f), brine = new Color(0.75f, 0.82f, 0.85f);
            var grains = L(VfxAssets.Spark, VfxBlend.Additive, 60, new Vector2(0.15f, 0.3f), new Vector2(len * 3f, len * 4f), new Vector2(0.05f, 0.1f), Hdr(salt, 1.5f), A(brine, 0.4f));
            grains.stretch = true; grains.shape = ParticleSystemShapeType.Cone; grains.radius = 0.15f;
            Play(grains, from, Along(dir));
            var puff = L(VfxAssets.Smoke, VfxBlend.Alpha, 7, new Vector2(0.7f, 1.2f), new Vector2(0.4f, 1f), new Vector2(0.5f, 0.9f), A(salt, 0.55f), A(brine, 0f));
            puff.growTo = 2.2f;
            Play(puff, to);
            var crumbs = L(VfxAssets.Chip, VfxBlend.Alpha, 10, new Vector2(0.5f, 0.9f), new Vector2(1.5f, 3f), new Vector2(0.05f, 0.1f), salt, A(brine, 0.5f));
            crumbs.gravity = 1.5f;
            Play(crumbs, to);
        }

        /// <summary>Shadow Lance: a spear of black smoke with a dim violet heart, wisps torn off it, dark where it strikes.</summary>
        static void ShadowSpear(Vector3 from, Vector3 to)
        {
            Vector3 dir = to - from; float len = dir.magnitude; dir = len > 0.01f ? dir / len : Vector3.forward;
            Color black = new Color(0.06f, 0.04f, 0.08f), heart = new Color(0.5f, 0.25f, 0.7f);
            var smoke = L(VfxAssets.Smoke, VfxBlend.Alpha, 26, new Vector2(0.6f, 1f), new Vector2(0.1f, 0.4f), new Vector2(0.35f, 0.6f), A(black, 0.85f), A(black, 0f));
            smoke.shape = ParticleSystemShapeType.Box; smoke.scale = new Vector3(0.25f, 0.25f, len); smoke.growTo = 1.8f; smoke.noise = 0.4f;
            Play(smoke, (from + to) * 0.5f, Along(dir));
            var core = L(VfxAssets.Wisp, VfxBlend.Additive, 18, new Vector2(0.3f, 0.5f), new Vector2(len * 2.5f, len * 3f), new Vector2(0.2f, 0.35f), Hdr(heart, 1.6f), A(heart, 0f));
            core.stretch = true; core.shape = ParticleSystemShapeType.Cone; core.radius = 0.05f;
            Play(core, from, Along(dir));
            var wisps = L(VfxAssets.Wisp, VfxBlend.Alpha, 10, new Vector2(0.8f, 1.4f), new Vector2(0.5f, 1.2f), new Vector2(0.25f, 0.45f), A(black, 0.8f), A(heart, 0f));
            wisps.noise = 0.8f;
            Play(wisps, to);
        }

        // ---------------------------------------------------------------- novas

        public static bool Nova(string id, Vector3 c, float r)
        {
            Vector3 g = c + Vector3.up * 0.08f;
            switch (id)
            {
                case "skill_c11_ground_slam":   // a stamp: fiery cracks race out over the ground, dust and chips thrown up
                {
                    var cracks = L(VfxAssets.Spark, VfxBlend.Additive, 26, new Vector2(0.25f, 0.45f), new Vector2(r * 3f, r * 4.5f), new Vector2(0.12f, 0.2f), Hdr(new Color(1f, 0.6f, 0.2f), 2f), A(new Color(0.7f, 0.2f, 0.05f), 0.5f));
                    cracks.stretch = true; cracks.shape = ParticleSystemShapeType.Circle; cracks.radius = 0.3f;
                    Play(cracks, g, Up);
                    var dust = L(VfxAssets.Smoke, VfxBlend.Alpha, 14, new Vector2(0.8f, 1.4f), new Vector2(r * 0.8f, r * 1.4f), new Vector2(0.8f, 1.4f), A(new Color(0.55f, 0.45f, 0.35f), 0.6f), A(new Color(0.4f, 0.32f, 0.25f), 0f));
                    dust.shape = ParticleSystemShapeType.Circle; dust.radius = 0.5f; dust.growTo = 2f;
                    Play(dust, g, Up);
                    var chips = L(VfxAssets.Chip, VfxBlend.Alpha, 16, new Vector2(0.6f, 1.1f), new Vector2(3f, 6f), new Vector2(0.08f, 0.16f), new Color(0.45f, 0.38f, 0.3f), A(new Color(0.3f, 0.25f, 0.2f), 0.6f));
                    chips.gravity = 2f; chips.shape = ParticleSystemShapeType.Hemisphere; chips.radius = 0.4f;
                    Play(chips, g, Up);
                    Flash(c + Vector3.up, new Color(1f, 0.6f, 0.25f), 3f, r + 3f, 0.25f);
                    return true;
                }
                case "skill_c11_smoke":   // a smoke bomb: a thick grey cloud billows out and hangs
                {
                    var cloud = L(VfxAssets.Smoke, VfxBlend.Alpha, 24, new Vector2(2.2f, 3.4f), new Vector2(r * 0.5f, r * 0.9f), new Vector2(1.2f, 2f), A(new Color(0.42f, 0.42f, 0.45f), 0.8f), A(new Color(0.3f, 0.3f, 0.32f), 0f));
                    cloud.growTo = 2.2f; cloud.noise = 0.3f; cloud.radius = 0.4f;
                    Play(cloud, c + Vector3.up * 0.6f);
                    var low = L(VfxAssets.Smoke, VfxBlend.Alpha, 12, new Vector2(2.6f, 3.6f), new Vector2(r * 0.6f, r), new Vector2(1f, 1.6f), A(new Color(0.35f, 0.35f, 0.38f), 0.7f), A(new Color(0.25f, 0.25f, 0.28f), 0f));
                    low.shape = ParticleSystemShapeType.Circle; low.radius = 0.4f; low.growTo = 2f;
                    Play(low, g, Up);
                    return true;
                }
                case "skill_c11_war_cry":   // a roar: three red-gold shockwaves one after another, and fire-motes rising from the warrior
                {
                    for (int i = 0; i < 3; i++)
                    {
                        var wave = L(VfxAssets.Ring, VfxBlend.Additive, 1, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(1f, 1f), Hdr(new Color(1f, 0.45f, 0.2f), 1.8f), A(new Color(0.8f, 0.15f, 0.08f), 0f));
                        wave.flat = true; wave.growTo = r * 2.2f; wave.radius = 0.01f;
                        Play(wave, g + Vector3.up * (0.3f + i * 0.4f), Quaternion.identity, null, i * 0.12f);
                    }
                    var motes = L(VfxAssets.Glow, VfxBlend.Additive, 20, new Vector2(0.8f, 1.4f), new Vector2(1f, 2.4f), new Vector2(0.1f, 0.22f), Hdr(new Color(1f, 0.7f, 0.3f), 1.6f), A(new Color(0.8f, 0.2f, 0.1f), 0f));
                    motes.shape = ParticleSystemShapeType.Cone; motes.radius = 0.5f;
                    Play(motes, c + Vector3.up * 0.4f, Up);
                    Flash(c + Vector3.up, new Color(1f, 0.5f, 0.2f), 2.5f, r + 2f, 0.3f);
                    return true;
                }
                case "skill_c8_frozen_ground":   // the floor freezes: rime spreads in a flat sheet, small ice spikes stand up, frost hangs over it
                {
                    var sheet = L(VfxAssets.Circle, VfxBlend.Additive, 1, new Vector2(1.4f, 1.4f), Vector2.zero, new Vector2(r * 0.4f, r * 0.4f), A(IceWhite, 0.75f), A(Ice, 0f));
                    sheet.flat = true; sheet.growTo = 5f; sheet.radius = 0.01f;
                    Play(sheet, g);
                    var spikes = L(VfxAssets.Shard, VfxBlend.Additive, 22, new Vector2(0.9f, 1.4f), new Vector2(0.02f, 0.06f), new Vector2(0.3f, 0.6f), Hdr(IceWhite, 1.6f), A(IceDeep, 0.4f));
                    spikes.shape = ParticleSystemShapeType.Circle; spikes.radius = r * 0.85f;
                    Play(spikes, g + Vector3.up * 0.25f, Up);
                    var rime = L(VfxAssets.Smoke, VfxBlend.Alpha, 12, new Vector2(1.4f, 2.2f), new Vector2(0.1f, 0.3f), new Vector2(0.8f, 1.3f), A(IceWhite, 0.35f), A(Ice, 0f));
                    rime.shape = ParticleSystemShapeType.Circle; rime.radius = r * 0.7f; rime.growTo = 1.6f;
                    Play(rime, g + Vector3.up * 0.2f, Up);
                    Flash(c + Vector3.up * 0.5f, Ice, 2f, r + 2f, 0.5f);
                    return true;
                }
                case "skill_c8m_chokedust":   // a choking yellow-grey dust rolls out low over the floor and hangs
                {
                    Color dustC = new Color(0.72f, 0.66f, 0.42f);
                    var roll = L(VfxAssets.Smoke, VfxBlend.Alpha, 20, new Vector2(1.8f, 2.8f), new Vector2(r * 0.7f, r * 1.1f), new Vector2(0.9f, 1.5f), A(dustC, 0.7f), A(new Color(0.55f, 0.5f, 0.32f), 0f));
                    roll.shape = ParticleSystemShapeType.Circle; roll.radius = 0.4f; roll.growTo = 2.2f; roll.noise = 0.35f;
                    Play(roll, g + Vector3.up * 0.3f, Up);
                    var motes = L(VfxAssets.Chip, VfxBlend.Alpha, 30, new Vector2(1.4f, 2.4f), new Vector2(0.3f, 0.9f), new Vector2(0.03f, 0.06f), dustC, A(dustC, 0f));
                    motes.radius = r * 0.7f; motes.noise = 0.5f; motes.gravity = 0.05f;
                    Play(motes, c + Vector3.up * 0.8f);
                    return true;
                }
                case "skill_c8m_rockbreaker":   // stone bursts: heavy chips flung out with gravity, a dust ring, a few hot sparks off the rock
                {
                    var chips = L(VfxAssets.Chip, VfxBlend.Alpha, 26, new Vector2(0.7f, 1.3f), new Vector2(4f, 8f), new Vector2(0.12f, 0.24f), new Color(0.5f, 0.46f, 0.42f), A(new Color(0.35f, 0.32f, 0.3f), 0.7f));
                    chips.gravity = 2.4f; chips.shape = ParticleSystemShapeType.Hemisphere; chips.radius = 0.4f;
                    Play(chips, g, Up);
                    var ring = L(VfxAssets.Smoke, VfxBlend.Alpha, 16, new Vector2(0.9f, 1.5f), new Vector2(r * 1f, r * 1.5f), new Vector2(0.7f, 1.2f), A(new Color(0.55f, 0.52f, 0.48f), 0.6f), A(new Color(0.4f, 0.38f, 0.35f), 0f));
                    ring.shape = ParticleSystemShapeType.Circle; ring.radius = 0.3f; ring.growTo = 1.8f;
                    Play(ring, g, Up);
                    var sparks = L(VfxAssets.Spark, VfxBlend.Additive, 14, new Vector2(0.2f, 0.4f), new Vector2(6f, 10f), new Vector2(0.05f, 0.09f), Hdr(new Color(1f, 0.7f, 0.3f), 2f), A(new Color(1f, 0.4f, 0.1f), 0f));
                    sparks.stretch = true; sparks.shape = ParticleSystemShapeType.Hemisphere; sparks.gravity = 1f;
                    Play(sparks, g + Vector3.up * 0.3f, Up);
                    return true;
                }
                case "skill_lamplight":   // a lantern's warm light swells round the caster: soft gold orbs drifting up, a mellow ring
                {
                    Color warm = new Color(1f, 0.82f, 0.45f);
                    var orbs = L(VfxAssets.Glow, VfxBlend.Additive, 16, new Vector2(1.4f, 2.2f), new Vector2(0.3f, 0.8f), new Vector2(0.25f, 0.45f), Hdr(warm, 1.8f), A(new Color(1f, 0.6f, 0.25f), 0f));
                    orbs.shape = ParticleSystemShapeType.Circle; orbs.radius = r * 0.6f; orbs.gravity = -0.05f; orbs.noise = 0.2f;
                    Play(orbs, c + Vector3.up * 0.6f, Up);
                    var ring = L(VfxAssets.Ring, VfxBlend.Additive, 1, new Vector2(0.9f, 0.9f), Vector2.zero, new Vector2(1f, 1f), A(warm, 0.8f), A(warm, 0f));
                    ring.flat = true; ring.growTo = r * 1.6f; ring.radius = 0.01f;
                    Play(ring, g);
                    Flash(c + Vector3.up * 1.2f, warm, 2.4f, r + 4f, 1.1f);
                    return true;
                }
            }
            return false;
        }

        // ---------------------------------------------------------------- drains

        public static bool Drain(string id, Vector3 victim, Vector3 caster, MonoBehaviour host)
        {
            switch (id)
            {
                case "skill_c11_poison_cut":   // a green slash on the victim, venom dripping, a sour mist
                    Slash(victim, new Color(0.55f, 0.95f, 0.3f), new Color(0.25f, 0.45f, 0.1f));
                    { var drips = L(VfxAssets.Glow, VfxBlend.Additive, 12, new Vector2(0.5f, 0.9f), new Vector2(0.3f, 1f), new Vector2(0.08f, 0.14f), Hdr(new Color(0.6f, 1f, 0.3f), 1.4f), A(new Color(0.25f, 0.5f, 0.1f), 0f));
                      drips.gravity = 1.4f; Play(drips, victim); }
                    { var mist = L(VfxAssets.Smoke, VfxBlend.Alpha, 6, new Vector2(1f, 1.6f), new Vector2(0.1f, 0.3f), new Vector2(0.6f, 1f), A(new Color(0.45f, 0.7f, 0.25f), 0.4f), A(new Color(0.3f, 0.45f, 0.15f), 0f));
                      mist.growTo = 1.8f; Play(mist, victim); }
                    return true;
                case "skill_c8m_bloodletter":   // a red cut, blood thrown out and drawn back to the caster in drops
                    Slash(victim, new Color(0.95f, 0.15f, 0.12f), new Color(0.35f, 0.02f, 0.02f));
                    { var spray = L(VfxAssets.Glow, VfxBlend.Alpha, 14, new Vector2(0.4f, 0.8f), new Vector2(2f, 4f), new Vector2(0.06f, 0.12f), new Color(0.7f, 0.05f, 0.05f), A(new Color(0.3f, 0.01f, 0.01f), 0.6f));
                      spray.gravity = 1.6f; spray.shape = ParticleSystemShapeType.Hemisphere; Play(spray, victim); }
                    host.StartCoroutine(Stream(victim, caster, VfxAssets.Glow, new Color(0.85f, 0.08f, 0.08f), 0.45f, 10, false));
                    return true;
                case "skill_soul_tether":   // teal soul-wisps pulled out of the victim and drawn into the caster, a ghostly ring on each
                    host.StartCoroutine(Stream(victim, caster, VfxAssets.Wisp, new Color(0.5f, 1f, 0.88f), 0.7f, 16, true));
                    { var ring = L(VfxAssets.Ring, VfxBlend.Additive, 1, new Vector2(0.6f, 0.6f), Vector2.zero, new Vector2(0.6f, 0.6f), Hdr(new Color(0.5f, 1f, 0.88f), 1.6f), A(new Color(0.2f, 0.4f, 0.6f), 0f));
                      ring.flat = true; ring.growTo = 2.5f; Play(ring, victim - Vector3.up * 0.9f); }
                    Flash(victim, new Color(0.5f, 1f, 0.88f), 1.8f, 4f, 0.5f);
                    return true;
            }
            return false;
        }

        static void Slash(Vector3 at, Color c, Color dark)
        {
            var arc = L(VfxAssets.Spark, VfxBlend.Additive, 10, new Vector2(0.12f, 0.22f), new Vector2(7f, 11f), new Vector2(0.18f, 0.3f), Hdr(c, 2f), A(dark, 0f));
            arc.stretch = true; arc.shape = ParticleSystemShapeType.Circle; arc.arc = 120f; arc.radius = 0.2f;
            Play(arc, at, Quaternion.Euler(Random.Range(-30f, 30f), Random.Range(0f, 360f), 90f));
            Flash(at, c, 1.6f, 3.5f, 0.2f);
        }

        /// <summary>Motes travelling from one point to another (a drain's pull): emitted over <paramref name="seconds"/>.</summary>
        static IEnumerator Stream(Vector3 from, Vector3 to, string tex, Color c, float seconds, int count, bool sway)
        {
            float step = seconds / Mathf.Max(1, count);
            for (int i = 0; i < count; i++)
            {
                var go = new GameObject("SpellLook Mote");
                go.transform.position = from;
                var mote = L(tex, VfxBlend.Additive, 0, new Vector2(0.3f, 0.3f), Vector2.zero, new Vector2(0.25f, 0.35f), Hdr(c, 1.8f), A(c, 0f));
                mote.rate = 40f; mote.duration = 0.5f; mote.radius = 0.05f;
                Play(mote, from, Quaternion.identity, go.transform);
                var fly = go.AddComponent<MoteFlight>(); fly.Begin(from, to, 0.45f, sway ? 0.6f : 0.15f);
                yield return new WaitForSeconds(step);
            }
        }

        // ---------------------------------------------------------------- dashes

        public static bool Dash(string id, Vector3 from, Vector3 to)
        {
            Vector3 dir = to - from; float len = dir.magnitude; dir = len > 0.01f ? dir / len : Vector3.forward;
            switch (id)
            {
                case "skill_c11_charge":   // a burning rush: a streak of flame laid along the path, embers kicked up, a stamp at the end
                {
                    var streak = L(VfxAssets.Flame, VfxBlend.Additive, 22, new Vector2(0.35f, 0.6f), new Vector2(0.2f, 0.6f), new Vector2(0.5f, 0.9f), Hdr(new Color(1f, 0.6f, 0.2f), 1.8f), A(new Color(0.7f, 0.15f, 0.05f), 0f));
                    streak.shape = ParticleSystemShapeType.Box; streak.scale = new Vector3(0.4f, 0.2f, len);
                    Play(streak, (from + to) * 0.5f + Vector3.up * 0.5f, Along(dir));
                    var embers = L(VfxAssets.Spark, VfxBlend.Additive, 24, new Vector2(0.5f, 1f), new Vector2(1f, 3f), new Vector2(0.04f, 0.08f), Hdr(new Color(1f, 0.75f, 0.3f), 2f), A(new Color(1f, 0.3f, 0.1f), 0f));
                    embers.stretch = true; embers.shape = ParticleSystemShapeType.Box; embers.scale = new Vector3(0.4f, 0.1f, len); embers.gravity = -0.2f;
                    Play(embers, (from + to) * 0.5f + Vector3.up * 0.3f, Along(dir));
                    var stamp = L(VfxAssets.Smoke, VfxBlend.Alpha, 10, new Vector2(0.7f, 1.2f), new Vector2(2f, 3.5f), new Vector2(0.6f, 1f), A(new Color(0.5f, 0.42f, 0.35f), 0.6f), A(new Color(0.35f, 0.3f, 0.25f), 0f));
                    stamp.shape = ParticleSystemShapeType.Circle; stamp.radius = 0.3f; stamp.growTo = 1.8f;
                    Play(stamp, to + Vector3.up * 0.1f, Up);
                    Flash(to + Vector3.up, new Color(1f, 0.55f, 0.2f), 2.5f, 6f, 0.3f);
                    return true;
                }
                case "skill_c8m_tunnel_rush":   // a miner's rush: dust and stone kicked up all along the way, low and brown
                {
                    var dust = L(VfxAssets.Smoke, VfxBlend.Alpha, 18, new Vector2(0.9f, 1.5f), new Vector2(0.2f, 0.6f), new Vector2(0.6f, 1.1f), A(new Color(0.58f, 0.5f, 0.42f), 0.65f), A(new Color(0.4f, 0.35f, 0.3f), 0f));
                    dust.shape = ParticleSystemShapeType.Box; dust.scale = new Vector3(0.6f, 0.1f, len); dust.growTo = 1.9f;
                    Play(dust, (from + to) * 0.5f + Vector3.up * 0.3f, Along(dir));
                    var stones = L(VfxAssets.Chip, VfxBlend.Alpha, 20, new Vector2(0.5f, 0.9f), new Vector2(1.5f, 3.5f), new Vector2(0.06f, 0.12f), new Color(0.45f, 0.4f, 0.36f), A(new Color(0.3f, 0.27f, 0.24f), 0.6f));
                    stones.gravity = 2f; stones.shape = ParticleSystemShapeType.Box; stones.scale = new Vector3(0.5f, 0.1f, len);
                    Play(stones, (from + to) * 0.5f + Vector3.up * 0.2f, Along(dir));
                    return true;
                }
            }
            return false;
        }

        // ---------------------------------------------------------------- heals, meteors, chains, wards, hail, sun

        /// <summary>Hearthglow: a hearth's warmth, not the church's light: an ember-ring that rises and embers swirling up round him.</summary>
        public static bool Holy(string id, Vector3 c, float r)
        {
            if (id != "skill_c8m_hearthglow") return false;
            Color ember = new Color(1f, 0.55f, 0.2f), coal = new Color(0.7f, 0.2f, 0.05f);
            var ring = L(VfxAssets.Ring, VfxBlend.Additive, 1, new Vector2(0.9f, 0.9f), Vector2.zero, new Vector2(1f, 1f), Hdr(ember, 1.8f), A(coal, 0f));
            ring.flat = true; ring.growTo = r * 1.8f; ring.radius = 0.01f;
            Play(ring, c + Vector3.up * 0.1f);
            var swirl = L(VfxAssets.Spark, VfxBlend.Additive, 40, new Vector2(1f, 1.8f), new Vector2(0.5f, 1.6f), new Vector2(0.05f, 0.1f), Hdr(new Color(1f, 0.75f, 0.35f), 2f), A(coal, 0f));
            swirl.shape = ParticleSystemShapeType.Circle; swirl.radius = 1f; swirl.gravity = -0.25f; swirl.noise = 0.6f;
            Play(swirl, c + Vector3.up * 0.2f, Up);
            var heat = L(VfxAssets.Glow, VfxBlend.Additive, 10, new Vector2(1f, 1.5f), new Vector2(0.3f, 0.8f), new Vector2(0.5f, 0.9f), A(ember, 0.6f), A(coal, 0f));
            heat.radius = 0.8f;
            Play(heat, c + Vector3.up);
            Flash(c + Vector3.up, ember, 3f, r + 4f, 1f);
            return true;
        }

        /// <summary>The falling thing for a meteor-kind spell, and its landing. False: the stock meteor.</summary>
        public static bool MeteorLanding(string id, Vector3 at, float r)
        {
            switch (id)
            {
                case "skill_c8m_cave_in":   // the roof comes down: stones dropping, a dust cloud rolling out, grit
                {
                    var rocks = L(VfxAssets.Chip, VfxBlend.Alpha, 18, new Vector2(0.5f, 0.8f), new Vector2(0.5f, 1.5f), new Vector2(0.3f, 0.6f), new Color(0.42f, 0.38f, 0.34f), A(new Color(0.3f, 0.27f, 0.24f), 0.8f));
                    rocks.gravity = 3f; rocks.shape = ParticleSystemShapeType.Circle; rocks.radius = r * 0.7f;
                    Play(rocks, at + Vector3.up * 6f, Up);
                    var cloud = L(VfxAssets.Smoke, VfxBlend.Alpha, 20, new Vector2(1.2f, 2f), new Vector2(r * 0.6f, r * 1.1f), new Vector2(1f, 1.6f), A(new Color(0.55f, 0.5f, 0.44f), 0.7f), A(new Color(0.4f, 0.36f, 0.32f), 0f));
                    cloud.shape = ParticleSystemShapeType.Circle; cloud.radius = r * 0.4f; cloud.growTo = 2f;
                    Play(cloud, at + Vector3.up * 0.3f, Up, null, 0.5f);
                    Audio.AudioDirector.Play(Audio.SfxKind.Collapse, 0.8f, 1.1f, at);
                    return true;
                }
                case "skill_drowned_bell":   // a drowned bell tolls: rings of sea water ripple out, a column of spray, a cold green glow
                {
                    Color sea = new Color(0.35f, 0.85f, 0.75f), deep = new Color(0.1f, 0.35f, 0.4f);
                    for (int i = 0; i < 3; i++)
                    {
                        var ripple = L(VfxAssets.Ring, VfxBlend.Additive, 1, new Vector2(0.8f, 0.8f), Vector2.zero, new Vector2(1f, 1f), Hdr(sea, 1.6f), A(deep, 0f));
                        ripple.flat = true; ripple.growTo = r * 2.2f; ripple.radius = 0.01f;
                        Play(ripple, at + Vector3.up * 0.08f, Quaternion.identity, null, i * 0.25f);
                    }
                    var spray = L(VfxAssets.Glow, VfxBlend.Additive, 30, new Vector2(0.7f, 1.2f), new Vector2(4f, 8f), new Vector2(0.08f, 0.16f), Hdr(new Color(0.75f, 1f, 0.95f), 1.6f), A(sea, 0f));
                    spray.gravity = 1.5f; spray.shape = ParticleSystemShapeType.Cone; spray.radius = 0.4f;
                    Play(spray, at, Up);
                    Flash(at + Vector3.up, sea, 3f, r + 4f, 0.8f);
                    Audio.AudioDirector.Play(Audio.SfxKind.Bell, 0.7f, 0.6f, at);
                    return true;
                }
            }
            return false;
        }

        /// <summary>A meteor-kind spell that drops no burning rock (the cave-in, the bell).</summary>
        public static bool NoRock(string id) => id == "skill_c8m_cave_in" || id == "skill_drowned_bell";

        /// <summary>Corposant: St Elmo's fire: a pale green-blue flame clings to each target, joined by soft wavering threads.</summary>
        public static bool ChainHop(string id, Vector3 from, Vector3 to)
        {
            if (id != "skill_corposant") return false;
            Color elmo = new Color(0.45f, 1f, 0.85f), cold = new Color(0.25f, 0.55f, 0.9f);
            Combat.CombatFx.Line(from, to, A(elmo, 0.6f), 0.35f);
            var flame = L(VfxAssets.Flame, VfxBlend.Additive, 14, new Vector2(0.5f, 0.9f), new Vector2(0.4f, 1.2f), new Vector2(0.3f, 0.55f), Hdr(elmo, 2f), A(cold, 0f));
            flame.shape = ParticleSystemShapeType.Sphere; flame.radius = 0.35f; flame.gravity = -0.3f;
            Play(flame, to);
            var glints = L(VfxAssets.Star, VfxBlend.Additive, 8, new Vector2(0.4f, 0.8f), new Vector2(0.5f, 1.5f), new Vector2(0.08f, 0.14f), Hdr(Color.white, 1.5f), A(elmo, 0f));
            Play(glints, to);
            Flash(to, elmo, 2f, 4f, 0.35f);
            return true;
        }

        /// <summary>Portal Shield: a violet ring of light turning round him, glyph-motes on it.</summary>
        public static bool Ward(string id, Transform hero)
        {
            if (id != "skill_c11_portal_shield") return false;
            Color v = new Color(0.65f, 0.45f, 1f), deep = new Color(0.25f, 0.1f, 0.55f);
            Vector3 c = hero.position;
            for (int i = 0; i < 2; i++)
            {
                var ring = L(VfxAssets.Ring, VfxBlend.Additive, 1, new Vector2(1.2f, 1.2f), Vector2.zero, new Vector2(2.4f, 2.4f), Hdr(v, 1.8f), A(deep, 0f));
                ring.flat = true; ring.growTo = 1.1f; ring.radius = 0.01f;
                Play(ring, c + Vector3.up * (0.4f + i * 0.9f), Quaternion.identity, hero, i * 0.1f);
            }
            var glyphs = L(VfxAssets.Star, VfxBlend.Additive, 16, new Vector2(1f, 1.6f), new Vector2(0f, 0.2f), new Vector2(0.12f, 0.2f), Hdr(v, 1.6f), A(deep, 0f));
            glyphs.shape = ParticleSystemShapeType.Circle; glyphs.radius = 1.2f; glyphs.local = true;
            Play(glyphs, c + Vector3.up * 0.9f, Up, hero);
            Flash(c + Vector3.up, v, 2.2f, 5f, 0.6f);
            return true;
        }

        /// <summary>Hailstones: white pellets falling at a slant onto <paramref name="p"/>, bouncing up in chips of ice.</summary>
        public static void Hail(Vector3 p, Color tint)
        {
            Vector3 sky = p + new Vector3(-0.6f, 6f, -0.4f);
            var stone = L(VfxAssets.Glow, VfxBlend.Additive, 0, new Vector2(0.28f, 0.28f), Vector2.zero, new Vector2(0.14f, 0.2f), Hdr(IceWhite, 1.6f), A(Ice, 0.8f));
            stone.rate = 0f; stone.count = 1; stone.local = true;
            var go = new GameObject("Hailstone"); go.transform.position = sky;
            Play(stone, sky, Quaternion.identity, go.transform);
            var streak = L(VfxAssets.Spark, VfxBlend.Additive, 0, new Vector2(0.12f, 0.12f), Vector2.zero, new Vector2(0.06f, 0.08f), A(IceWhite, 0.8f), A(Ice, 0f));
            streak.rate = 60f; streak.duration = 0.25f;
            Play(streak, sky, Quaternion.identity, go.transform);
            go.AddComponent<MoteFlight>().Begin(sky, p + Vector3.up * 0.05f, 0.25f, 0f, () =>
            {
                var bounce = L(VfxAssets.Shard, VfxBlend.Additive, 5, new Vector2(0.2f, 0.4f), new Vector2(1.5f, 3f), new Vector2(0.05f, 0.09f), Hdr(IceWhite, 1.4f), A(Ice, 0f));
                bounce.stretch = true; bounce.gravity = 1.5f; bounce.shape = ParticleSystemShapeType.Hemisphere; bounce.radius = 0.05f;
                Play(bounce, p + Vector3.up * 0.05f, Up);
            });
        }

        /// <summary>A shaft of sunlight standing on <paramref name="c"/> (Radiance): a wide soft column, motes in it.</summary>
        public static void SunShaft(Vector3 c, float r)
        {
            Color gold = new Color(1f, 0.85f, 0.4f);
            var shaft = L(VfxAssets.Glow, VfxBlend.Additive, 60, new Vector2(0.7f, 1f), new Vector2(0f, 0.1f), new Vector2(0.9f, 1.4f), Hdr(gold, 1.2f), A(gold, 0f));
            shaft.shape = ParticleSystemShapeType.Box; shaft.scale = new Vector3(1.2f, 1.2f, 9f);
            Play(shaft, c + Vector3.up * 4.5f, Up);   // (the box's length stands up: a column of soft light)
            var dust = L(VfxAssets.Glow, VfxBlend.Additive, 24, new Vector2(1f, 1.6f), new Vector2(0.2f, 0.6f), new Vector2(0.06f, 0.12f), Hdr(new Color(1f, 0.95f, 0.75f), 1.5f), A(gold, 0f));
            dust.shape = ParticleSystemShapeType.Circle; dust.radius = 0.8f; dust.gravity = -0.05f;
            Play(dust, c + Vector3.up * 0.3f, Up);
        }

        /// <summary>Mending Rain, one beat: glowing drops falling softly round him, ripples where they land, a green-gold shimmer.</summary>
        public static void HealingRain(Vector3 c)
        {
            Color drop = new Color(0.6f, 1f, 0.85f), gold = new Color(0.95f, 0.95f, 0.55f);
            var rain = L(VfxAssets.Spark, VfxBlend.Additive, 14, new Vector2(0.4f, 0.55f), new Vector2(0.5f, 1f), new Vector2(0.05f, 0.08f), Hdr(drop, 1.6f), A(drop, 0.4f));
            rain.stretch = true; rain.gravity = 2.2f; rain.shape = ParticleSystemShapeType.Circle; rain.radius = 1.2f;
            Play(rain, c + Vector3.up * 3f, Up);
            var ripples = L(VfxAssets.Ring, VfxBlend.Additive, 4, new Vector2(0.5f, 0.7f), Vector2.zero, new Vector2(0.2f, 0.3f), A(drop, 0.8f), A(drop, 0f));
            ripples.flat = true; ripples.growTo = 3f; ripples.shape = ParticleSystemShapeType.Circle; ripples.radius = 1.1f;
            Play(ripples, c + Vector3.up * 0.06f, Up, null, 0.35f);
            var shimmer = L(VfxAssets.Glow, VfxBlend.Additive, 5, new Vector2(0.8f, 1.2f), new Vector2(0.2f, 0.5f), new Vector2(0.15f, 0.25f), Hdr(gold, 1.4f), A(drop, 0f));
            shimmer.radius = 0.6f; shimmer.gravity = -0.1f;
            Play(shimmer, c + Vector3.up * 0.8f);
        }

        /// <summary>Fold the Air: a violet seam folds shut where he stood and opens where he stands, the air swirling in and out.</summary>
        public static void FoldAir(Vector3 from, Vector3 to)
        {
            Color v = new Color(0.75f, 0.6f, 1f), deep = new Color(0.3f, 0.15f, 0.6f);
            foreach (var p in new[] { from, to })
            {
                bool closing = p == from;
                var seam = L(VfxAssets.Ring, VfxBlend.Additive, 1, new Vector2(0.4f, 0.4f), Vector2.zero, new Vector2(closing ? 2.4f : 0.4f, closing ? 2.4f : 0.4f), Hdr(v, 2f), A(deep, 0f));
                seam.growTo = closing ? 0.1f : 6f; seam.radius = 0.01f;
                Play(seam, p + Vector3.up * 1f);
                var swirl = L(VfxAssets.Wisp, VfxBlend.Additive, 16, new Vector2(0.4f, 0.7f), new Vector2(closing ? -3f : 2f, closing ? -2f : 3.5f), new Vector2(0.15f, 0.3f), Hdr(v, 1.5f), A(deep, 0f));
                swirl.shape = ParticleSystemShapeType.Circle; swirl.radius = closing ? 1.4f : 0.2f; swirl.noise = 0.5f;
                Play(swirl, p + Vector3.up * 0.9f, Up);
            }
            Flash(to + Vector3.up, v, 2.2f, 5f, 0.35f);
        }
    }
}
