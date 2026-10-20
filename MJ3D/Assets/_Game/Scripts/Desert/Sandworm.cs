using System.Collections;
using System.Collections.Generic;
using Ashvale.AI;
using Ashvale.Combat;
using Ashvale.Core;
using Ashvale.Player;
using Ashvale.VFX;
using Ashvale.World;
using UnityEngine;
using UnityEngine.AI;

namespace Ashvale.Desert
{
    /// <summary>
    /// The Giant Sandworm that greets the hero in the Sunscar (Chapter II opening fight). It lives under the
    /// sand and can only be hurt while it is up:
    /// <list type="bullet">
    /// <item>I · HUNT (100–66 %): a mound of sand races toward you, a circle warns where it will burst out;
    /// it rears up for a few seconds, lunging along a marked strip, then dives again.</item>
    /// <item>II · SPIT (66–33 %): while up it also spits balls of wet sand at marked spots around you.</item>
    /// <item>III · FRENZY (&lt; 33 %): shorter warnings, it spits more, and sand erupts along its path underground.</item>
    /// </list>
    /// Built from primitives (segmented body, ringed maw with teeth). Dying during the fight restarts it
    /// (<see cref="SandwormFight"/>).
    /// </summary>
    [RequireComponent(typeof(Damageable), typeof(StatusEffects))]
    public class Sandworm : MonoBehaviour
    {
        public const float MaxHealth = 1400f;
        public const string DisplayName = "The Great Sandworm";
        const int Segments = 11;
        static readonly Color Sand = new Color(0.82f, 0.66f, 0.42f), SandDark = new Color(0.55f, 0.4f, 0.24f), Flesh = new Color(0.55f, 0.18f, 0.15f);

        public static Sandworm Current { get; private set; }
        public Damageable Damageable { get; private set; }
        public int Phase => Damageable.Health.Current > MaxHealth * 0.66f ? 1 : Damageable.Health.Current > MaxHealth * 0.33f ? 2 : 3;
        public string PhaseLabel => Phase == 1 ? "HUNT" : Phase == 2 ? "SPIT" : "FRENZY";
        public bool Surfaced { get; private set; }
        /// <summary>A roaming worm (after the opening): the hero's death is an ordinary death, no retry.</summary>
        public bool Roaming { get; set; }
        /// <summary>Hunting the hero right now.</summary>
        public bool Hunting => fighting && !dead && !leaving;
        bool leaving;
        public event System.Action Defeated;

        readonly List<Transform> segs = new List<Transform>();
        Transform head;
        CapsuleCollider body;
        float rise;          // 0 = under the sand, 1 = fully reared
        Vector3 lean = Vector3.forward;
        bool fighting, dead;
        Coroutine loop;

        void Awake()
        {
            Damageable = GetComponent<Damageable>();
            Damageable.Configure(MaxHealth, 0f, 8f, null, CreatureTag.Beast | CreatureTag.Boss);
            Damageable.Died += OnDied;
            gameObject.layer = Layers.Enemy;
            body = gameObject.AddComponent<CapsuleCollider>();
            body.center = new Vector3(0f, 5f, 0f); body.height = 10f; body.radius = 2f;
            BuildBody();
            SetRise(0f);
            Hide(true);
        }

        void OnEnable() => Current = this;
        void OnDisable() { if (Current == this) Current = null; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => Current = null;

        // ---------------- body ----------------

        void BuildBody()
        {
            var mSand = Mat(Sand, 0.25f); var mDark = Mat(SandDark, 0.2f); var mFlesh = Mat(Flesh, 0.5f);
            var mTooth = Mat(new Color(0.93f, 0.9f, 0.8f), 0.6f); var mMaw = Mat(new Color(0.08f, 0.02f, 0.02f), 0.3f);
            for (int i = 0; i < Segments; i++)
            {
                float t = i / (float)(Segments - 1);
                float r = Mathf.Lerp(3.1f, 2.3f, t);
                // long overlapping ovals make one smooth, ringed body
                var s = Prim(PrimitiveType.Sphere, "Segment " + i, transform, Vector3.zero, new Vector3(r, r * 1.45f, r), i % 2 == 0 ? mSand : mDark);
                // a thin plated ring where the segments meet
                Prim(PrimitiveType.Cylinder, "Ridge", s.transform, new Vector3(0f, -0.3f, 0f), new Vector3(1.04f, 0.035f, 1.04f), mDark);
                segs.Add(s.transform);
            }
            head = segs[segs.Count - 1];
            // the maw: a dark throat ringed with fleshy lips and two rows of teeth
            Prim(PrimitiveType.Cylinder, "Lips", head, new Vector3(0f, 0.38f, 0f), new Vector3(1.05f, 0.08f, 1.05f), mFlesh);
            Prim(PrimitiveType.Cylinder, "Throat", head, new Vector3(0f, 0.42f, 0f), new Vector3(0.72f, 0.06f, 0.72f), mMaw);
            for (int ring = 0; ring < 2; ring++)
                for (int k = 0; k < 12; k++)
                {
                    float a = (k + ring * 0.5f) / 12f * Mathf.PI * 2f;
                    float rr = ring == 0 ? 0.42f : 0.3f;
                    var tooth = Prim(PrimitiveType.Capsule, "Tooth", head, new Vector3(Mathf.Cos(a) * rr, 0.48f, Mathf.Sin(a) * rr), new Vector3(0.07f, 0.16f, 0.07f), mTooth);
                    tooth.transform.localRotation = Quaternion.Euler(Mathf.Sin(a) * -35f, 0f, Mathf.Cos(a) * 35f);
                }
        }

        static Material Mat(Color c, float smooth)
        {
            var m = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            m.SetColor("_BaseColor", c); m.SetFloat("_Smoothness", smooth);
            return m;
        }

        static GameObject Prim(PrimitiveType t, string name, Transform parent, Vector3 pos, Vector3 scale, Material m)
        {
            var g = GameObject.CreatePrimitive(t);
            Destroy(g.GetComponent<Collider>());
            g.name = name; g.transform.SetParent(parent, false);
            g.transform.localPosition = pos; g.transform.localScale = scale;
            g.GetComponent<Renderer>().sharedMaterial = m;
            return g;
        }

        /// <summary>Lay the segments along a rising, leaning arc (rise 0 = all below the sand).</summary>
        void SetRise(float r)
        {
            rise = Mathf.Clamp01(r);
            float height = Mathf.Lerp(-12f, 10f, rise);
            Vector3 flatLean = lean; flatLean.y = 0f; if (flatLean.sqrMagnitude < 0.01f) flatLean = Vector3.forward; flatLean.Normalize();
            float sway = Mathf.Sin(Time.time * 1.7f) * 0.5f * rise;
            for (int i = 0; i < segs.Count; i++)
            {
                float t = i / (float)(segs.Count - 1);
                float y = height - (1f - t) * 12f;
                Vector3 side = Vector3.Cross(Vector3.up, flatLean) * Mathf.Sin(t * 3.1f + Time.time * 2f) * 0.35f * rise;
                Vector3 p = new Vector3(0f, y, 0f) + flatLean * (t * t * 5f * rise) + side + flatLean * sway * t;
                segs[i].localPosition = p;
                // each segment faces along the body
                Vector3 next = i < segs.Count - 1 ? segs[Mathf.Min(i + 1, segs.Count - 1)].localPosition - p : flatLean * 0.6f + Vector3.up;
                if (i == segs.Count - 1) next = Vector3.up * 0.4f + flatLean * (0.5f + rise);
                if (next.sqrMagnitude > 0.001f) segs[i].localRotation = Quaternion.FromToRotation(Vector3.up, next.normalized);
            }
            body.center = new Vector3(0f, Mathf.Max(1f, height * 0.55f), 0f);
            body.height = Mathf.Max(2f, height + 1f);
            body.enabled = rise > 0.55f && !dead;   // only targetable while it is up
        }

        void Hide(bool hidden) { foreach (var s in segs) s.gameObject.SetActive(!hidden); }

        Vector3 HeadWorld => head.position;

        // ---------------- fight ----------------

        public void StartFight()
        {
            if (fighting || dead) return;
            fighting = true;
            StopAllCoroutines();          // a skipped cutscene may have left it half out of the sand
            Surfaced = false;
            SetRise(0f); Hide(true);
            EventBus.Publish(new BossEvent { boss = null, what = "wake" });
            UI.BossBar.Custom = this;
            loop = StartCoroutine(Fight());
        }

        /// <summary>Hero died: put everything back to the start of the fight.</summary>
        public void ResetFight(Vector3 at)
        {
            if (loop != null) StopCoroutine(loop);
            StopAllCoroutines();
            dead = false; fighting = false; Surfaced = false;
            Damageable.Revive();
            Damageable.Invulnerable = true;
            transform.position = Ground(at);
            Hide(true); SetRise(0f);
        }

        /// <summary>Gives up the hunt: dives (if up) and leaves for good. Not a kill: no reward.</summary>
        public void Retreat()
        {
            if (dead || leaving) return;
            leaving = true; fighting = false;
            StopAllCoroutines();
            Damageable.Invulnerable = true;
            if (UI.BossBar.Custom == this) UI.BossBar.Custom = null;
            EventBus.Publish(new BossEvent { boss = null, what = "gone" });
            StartCoroutine(LeaveRoutine());
        }

        IEnumerator LeaveRoutine()
        {
            if (rise > 0.05f) yield return Dive(0.8f);
            // a last mound of sand racing away into the dunes
            var hero = Hero.Current;
            Vector3 away = hero != null ? transform.position - hero.transform.position : Vector3.forward;
            away.y = 0f; if (away.sqrMagnitude < 0.1f) away = Vector3.forward; away.Normalize();
            Vector3 pos = transform.position;
            for (float t = 0f; t < 2.5f; t += 0.12f)
            {
                pos = Ground(pos + away * 1.6f);
                SpellVfx.Burst(pos + Vector3.up * 0.2f, 1.2f, Sand);
                yield return new WaitForSeconds(0.12f);
            }
            Destroy(gameObject);
        }

        /// <summary>Played by the opening cutscene: burst out of the sand at a point, roar, sink again.</summary>
        public IEnumerator Emerge(Vector3 at, Vector3 faceTo, float stay, bool exact = false)
        {
            transform.position = exact ? at : Ground(at);   // exact: the caller already picked open ground (no snapping onto a roof)
            lean = faceTo - transform.position;
            SandBurst(transform.position, 4f);
            Audio.AudioDirector.Play(Audio.SfxKind.BossRoar, 1f, 0.45f, transform.position);
            Hide(false);
            for (float t = 0f; t < 1f; t += Time.unscaledDeltaTime / 0.9f) { SetRise(Ease(t)); yield return null; }
            SetRise(1f);
            Audio.AudioDirector.Play(Audio.SfxKind.BossRoar, 1f, 0.6f, transform.position);
            for (float t = 0f; t < stay; t += Time.unscaledDeltaTime) { SetRise(1f); yield return null; }
            yield return Dive(0.7f);
        }

        IEnumerator Fight()
        {
            Damageable.Invulnerable = true;
            yield return new WaitForSeconds(2.5f);   // a moment to get your bearings (and after a retry)
            while (fighting && !dead)
            {
                var hero = Hero.Current;
                if (hero == null || !hero.IsAlive) { yield return null; continue; }
                int ph = Phase;
                // 1) travel under the sand toward the hero (a moving mound; eruptions in frenzy)
                yield return Tunnel(hero, ph);
                if (dead) yield break;
                // 2) warning circle where the hero stands, then burst out
                Vector3 spot = Ground(hero.transform.position);
                float warn = ph == 3 ? 0.75f : ph == 2 ? 0.95f : 1.15f;
                BossTelegraphs.Circle(spot, 3.2f, warn, new Color(1f, 0.6f, 0.2f));
                Rumble(spot, warn);
                yield return new WaitForSeconds(warn);
                transform.position = spot;
                lean = hero.transform.position - spot; if (lean.sqrMagnitude < 0.5f) lean = Random.insideUnitSphere;
                Hide(false);
                SandBurst(spot, 4.5f);
                Audio.AudioDirector.Play(Audio.SfxKind.BossRoar, 1f, 0.5f, spot);
                HitHero(spot, 3.2f, 45f, 4f);
                for (float t = 0f; t < 1f; t += Time.deltaTime / 0.45f) { SetRise(Ease(t)); yield return null; }
                SetRise(1f);
                Surfaced = true;
                Damageable.Invulnerable = false;
                // 3) up: lunges and spit
                float up = ph == 1 ? 4.6f : ph == 2 ? 4.2f : 3.6f;
                float end = Time.time + up;
                float nextLunge = Time.time + 0.9f, nextSpit = Time.time + (ph >= 2 ? 0.6f : 999f);
                while (Time.time < end && !dead)
                {
                    SetRise(1f);
                    hero = Hero.Current;
                    if (hero != null)
                    {
                        Vector3 to = hero.transform.position - transform.position; to.y = 0f;
                        lean = Vector3.Slerp(lean, to, Time.deltaTime * 2f);
                        if (Time.time >= nextLunge && to.magnitude < 11f) { yield return Lunge(to.normalized, ph); nextLunge = Time.time + (ph == 3 ? 1.3f : 1.8f); }
                        if (Time.time >= nextSpit) { StartCoroutine(Spit(hero, ph)); nextSpit = Time.time + (ph == 3 ? 1.6f : 2.4f); }
                    }
                    yield return null;
                }
                if (dead) yield break;
                yield return Dive(0.6f);
            }
        }

        IEnumerator Tunnel(Hero hero, int ph)
        {
            Vector3 pos = transform.position;
            float speed = ph == 3 ? 15f : 11f;
            float t0 = Time.time, nextPuff = 0f, nextErupt = Time.time + 0.6f;
            while (!dead && Time.time - t0 < 4.5f)
            {
                Vector3 target = hero.transform.position;
                Vector3 d = target - pos; d.y = 0f;
                if (d.magnitude < 5f) break;
                pos += d.normalized * speed * Time.deltaTime;
                pos = Ground(pos);
                if (Time.time >= nextPuff) { SpellVfx.Burst(pos + Vector3.up * 0.2f, 1.4f, Sand); nextPuff = Time.time + 0.12f; }
                if (ph == 3 && Time.time >= nextErupt) { StartCoroutine(Eruption(pos)); nextErupt = Time.time + 0.45f; }
                yield return null;
            }
            transform.position = pos;
        }

        IEnumerator Eruption(Vector3 at)
        {
            BossTelegraphs.Circle(at, 1.8f, 0.6f, new Color(1f, 0.7f, 0.3f));
            yield return new WaitForSeconds(0.6f);
            SandBurst(at, 2f);
            HitHero(at, 1.8f, 20f, 2f);
        }

        IEnumerator Lunge(Vector3 dir, int ph)
        {
            float warn = ph == 3 ? 0.5f : 0.7f;
            BossTelegraphs.Strip(transform.position, dir, 10f, 3f, warn, new Color(1f, 0.35f, 0.25f));
            lean = dir;
            yield return new WaitForSeconds(warn);
            Audio.AudioDirector.Play(Audio.SfxKind.BossRoar, 0.7f, 0.9f, transform.position);
            // the head slams down along the strip
            for (float t = 0f; t < 1f; t += Time.deltaTime / 0.25f) { lean = dir * (1f + t * 2.5f); SetRise(1f - t * 0.35f); yield return null; }
            var hero = Hero.Current;
            if (hero != null)
            {
                Vector3 rel = hero.transform.position - transform.position; rel.y = 0f;
                float along = Vector3.Dot(rel, dir), across = Vector3.Cross(dir, rel).magnitude;
                if (along > -1f && along < 10f && across < 1.8f) HitHero(hero.transform.position, 0.5f, 35f, 3f, true);
            }
            SandBurst(transform.position + dir * 7f, 2.5f);
            for (float t = 0f; t < 1f; t += Time.deltaTime / 0.4f) { lean = dir * Mathf.Lerp(3.5f, 1f, t); SetRise(Mathf.Lerp(0.65f, 1f, t)); yield return null; }
        }

        IEnumerator Spit(Hero hero, int ph)
        {
            int n = ph == 3 ? 5 : 3;
            for (int i = 0; i < n && !dead; i++)
            {
                Vector3 target = Ground(hero.transform.position + (i == 0 ? Vector3.zero : Random.insideUnitSphere * 4.5f));
                StartCoroutine(SandBall(HeadWorld, target));
                yield return new WaitForSeconds(0.18f);
            }
        }

        IEnumerator SandBall(Vector3 from, Vector3 to)
        {
            const float flight = 0.95f;
            BossTelegraphs.Circle(to, 1.9f, flight, new Color(0.95f, 0.8f, 0.4f));
            var ball = Prim(PrimitiveType.Sphere, "Sand Ball", null, from, Vector3.one * 0.7f, Mat(SandDark, 0.4f)).transform;
            for (float t = 0f; t < 1f; t += Time.deltaTime / flight)
            {
                if (ball == null) yield break;
                ball.position = Vector3.Lerp(from, to, t) + Vector3.up * Mathf.Sin(t * Mathf.PI) * 5f;
                yield return null;
            }
            if (ball != null) Destroy(ball.gameObject);
            SandBurst(to, 2f);
            HitHero(to, 1.9f, 22f, 1.5f);
        }

        IEnumerator Dive(float seconds)
        {
            Surfaced = false;
            Damageable.Invulnerable = true;
            float from = rise;
            for (float t = 0f; t < 1f; t += Time.deltaTime / Mathf.Max(0.05f, seconds)) { SetRise(Mathf.Lerp(from, 0f, Ease(t))); yield return null; }
            SetRise(0f);
            SandBurst(transform.position, 3f);
            Hide(true);
        }

        // ---------------- helpers ----------------

        void HitHero(Vector3 at, float radius, float dmg, float knock, bool direct = false)
        {
            var hero = Hero.Current;
            if (hero == null || !hero.IsAlive) return;
            Vector3 d = hero.transform.position - at; d.y = 0f;
            if (!direct && d.magnitude > radius) return;
            var info = DamageInfo.Simple(dmg, DamageType.Physical, gameObject);
            info.knockback = knock;
            info.hitPoint = hero.transform.position + Vector3.up;
            hero.Damageable.ApplyDamage(info);
            CameraShake(0.35f);
        }

        static void CameraShake(float amount)
        {
            if (CameraSystem.IsoCameraRig.Main != null) CameraSystem.IsoCameraRig.Main.AddTrauma(amount);
        }

        void Rumble(Vector3 at, float seconds) => StartCoroutine(RumbleRoutine(at, seconds));

        IEnumerator RumbleRoutine(Vector3 at, float seconds)
        {
            for (float t = 0f; t < seconds; t += 0.15f)
            {
                SpellVfx.Burst(at + Random.insideUnitSphere * 2f + Vector3.up * 0.1f, 1f, Sand);
                yield return new WaitForSeconds(0.15f);
            }
        }

        static void SandBurst(Vector3 at, float radius)
        {
            SpellVfx.Burst(at + Vector3.up * 0.3f, radius, Sand);
            SpellVfx.Burst(at + Vector3.up * 1.2f, radius * 0.7f, SandDark);
            CameraShake(0.25f);
        }

        public static Vector3 Ground(Vector3 p)
        {
            if (NavMesh.SamplePosition(p + Vector3.up * 3f, out var hit, 8f, NavMesh.AllAreas)) return hit.position;
            var terrain = Terrain.activeTerrain;
            if (terrain != null) p.y = terrain.SampleHeight(p) + terrain.transform.position.y;
            return p;
        }

        static float Ease(float t) { t = Mathf.Clamp01(t); return t * t * (3f - 2f * t); }

        void Update()
        {
            if (Surfaced && !dead) SetRise(rise);   // keeps the idle sway alive between coroutine steps
        }

        void OnDied()
        {
            if (dead) return;
            dead = true; fighting = false;
            StopAllCoroutines();
            StartCoroutine(DeathRoutine());
        }

        IEnumerator DeathRoutine()
        {
            Audio.AudioDirector.Play(Audio.SfxKind.BossRoar, 1f, 0.35f, transform.position);
            CameraShake(0.8f);
            for (float t = 0f; t < 1f; t += Time.deltaTime / 1.6f)
            {
                lean = Vector3.Slerp(lean, lean + Vector3.down * 0.5f, t);
                SetRise(Mathf.Lerp(1f, 0.1f, Ease(t)));
                if (Random.value < 0.25f) SandBurst(HeadWorld, 2f);
                yield return null;
            }
            SandBurst(transform.position, 6f);
            Hide(true);
            if (UI.BossBar.Custom == this) UI.BossBar.Custom = null;
            EventBus.Publish(new BossEvent { boss = null, what = "dead" });
            Defeated?.Invoke();
        }
    }
}
