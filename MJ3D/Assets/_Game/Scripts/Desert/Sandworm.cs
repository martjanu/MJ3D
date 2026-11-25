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

        readonly List<Transform> segs = new List<Transform>();   // [0] = tail .. [last] = head
        readonly List<Vector3> segScale = new List<Vector3>();
        readonly List<float> segRadius = new List<float>();
        Transform head, lips, throat;
        readonly List<Transform> teeth = new List<Transform>();
        readonly List<float> toothAngle = new List<float>(), toothRing = new List<float>();
        Vector3 lipsScale, throatScale;
        CapsuleCollider body;
        float rise;          // 0 = under the sand, 1 = fully reared (pose mode)
        float reach = 1f;    // how far the head stretches forward (a lunge)
        Vector3 lean = Vector3.forward;
        bool fighting, dead;
        Coroutine loop;
        // pose mode: reared up and swaying (SetRise); otherwise the body follows a path through the sand
        bool posed, running;
        float blend = 1f; Vector3[] blendFrom;
        float mouth = 0.3f, mouthTarget = 0.3f, nextSnap;
        const float Spacing = 1.3f;
        float BodyLength => Spacing * (Segments - 1);
        static float Dt(bool real) => real ? Time.unscaledDeltaTime : Time.deltaTime;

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
            nextSnap = Time.unscaledTime + Random.Range(1.5f, 3f);
            // the game-wide bar over every monster (2026-11-25), over its head while it is up out of the sand; the
            // boss bar at the top stays as well
            UI.EnemyHealthBars.Track(Damageable, DisplayName, () => head.position + Vector3.up * 2.6f,
                () => head != null && head.gameObject.activeInHierarchy);
        }

        void OnEnable() => Current = this;
        void OnDisable() { if (Current == this) Current = null; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { Current = null; modelsLoaded = false; segModel = null; headModel = null; }

        // ---------------- body ----------------

        /// <summary>The approved Blender worm (2026-10-27): a plated body segment and a head whose "Lips", "Throat" and
        /// "Tooth" children the mouth animation drives. Missing models: the old sphere build.</summary>
        static GameObject segModel, headModel;
        static bool modelsLoaded;

        void BuildBody()
        {
            if (!modelsLoaded) { modelsLoaded = true; segModel = Resources.Load<GameObject>("Creatures/SandwormSegment"); headModel = Resources.Load<GameObject>("Creatures/SandwormHead"); }
            var mSand = Own(Mat(Sand, 0.25f)); var mDark = Own(Mat(SandDark, 0.2f)); var mFlesh = Own(Mat(Flesh, 0.5f));
            var mTooth = Own(Mat(new Color(0.93f, 0.9f, 0.8f), 0.6f)); var mMaw = Own(Mat(new Color(0.08f, 0.02f, 0.02f), 0.3f));
            bool model = segModel != null && headModel != null;
            for (int i = 0; i < Segments; i++)
            {
                float t = i / (float)(Segments - 1);
                float r = Mathf.Lerp(3.1f, 2.3f, t);
                // long overlapping ovals make one smooth, ringed body
                var sc = new Vector3(r, r * 1.45f, r);
                GameObject s;
                if (model)
                {
                    s = Instantiate(i == Segments - 1 ? headModel : segModel, transform);
                    s.name = "Segment " + i; s.transform.localPosition = Vector3.zero; s.transform.localScale = sc;
                }
                else
                {
                    s = Prim(PrimitiveType.Sphere, "Segment " + i, transform, Vector3.zero, sc, i % 2 == 0 ? mSand : mDark);
                    // a thin plated ring where the segments meet
                    Prim(PrimitiveType.Cylinder, "Ridge", s.transform, new Vector3(0f, -0.3f, 0f), new Vector3(1.04f, 0.035f, 1.04f), mDark);
                }
                segs.Add(s.transform); segScale.Add(sc); segRadius.Add(r * 0.5f);
            }
            head = segs[segs.Count - 1];
            if (!model) AddMaw(head, mFlesh, mMaw, mTooth);
            foreach (Transform c in head)
            {
                if (c.name == "Lips") { lips = c; lipsScale = c.localScale; }
                else if (c.name == "Throat") { throat = c; throatScale = c.localScale; }
                else if (c.name.StartsWith("Tooth"))   // the model's are Tooth, Tooth.001…
                {
                    teeth.Add(c);
                    var lp = c.localPosition;
                    toothAngle.Add(Mathf.Atan2(lp.z, lp.x));
                    toothRing.Add(new Vector2(lp.x, lp.z).magnitude);
                }
            }
        }

        /// <summary>The maw on top of a head segment (a unit sphere scaled into an oval): a dark throat ringed with
        /// fleshy lips and two rows of teeth. Every worm that shows its head has one.</summary>
        static Material sFlesh, sMaw, sTooth;

        public static void AddMaw(Transform head, Material flesh = null, Material maw = null, Material tooth = null)
        {
            if (sFlesh == null) { sFlesh = Mat(Flesh, 0.5f); sMaw = Mat(new Color(0.08f, 0.02f, 0.02f), 0.3f); sTooth = Mat(new Color(0.93f, 0.9f, 0.8f), 0.6f); }   // shared by the small bite-worms
            flesh = flesh ?? sFlesh; maw = maw ?? sMaw; tooth = tooth ?? sTooth;
            Prim(PrimitiveType.Cylinder, "Lips", head, new Vector3(0f, 0.38f, 0f), new Vector3(1.05f, 0.08f, 1.05f), flesh);
            Prim(PrimitiveType.Cylinder, "Throat", head, new Vector3(0f, 0.42f, 0f), new Vector3(0.72f, 0.06f, 0.72f), maw);
            for (int ring = 0; ring < 2; ring++)
                for (int k = 0; k < 12; k++)
                {
                    float a = (k + ring * 0.5f) / 12f * Mathf.PI * 2f;
                    float rr = ring == 0 ? 0.42f : 0.3f;
                    var t = Prim(PrimitiveType.Capsule, "Tooth", head, new Vector3(Mathf.Cos(a) * rr, 0.48f, Mathf.Sin(a) * rr), new Vector3(0.07f, 0.16f, 0.07f), tooth);
                    t.transform.localRotation = Quaternion.Euler(Mathf.Sin(a) * -35f, 0f, Mathf.Cos(a) * 35f);
                }
        }

        /// <summary>This worm's own materials go with it (the siege spawns worms all the time).</summary>
        Material Own(Material m) => Core.RuntimeAssetOwner.Own(gameObject, m);

        static Material Mat(Color c, float smooth)
        {
            var m = new Material(Core.ShaderLibrary.Lit);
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

        /// <summary>The reared-up pose (rise 0 = all below the sand): a leaning arc that ripples, sways and heaves.</summary>
        Vector3[] PosePoints(float r)
        {
            var pts = new Vector3[segs.Count];
            float height = Mathf.Lerp(-12f, 10f, r);
            Vector3 flatLean = lean; flatLean.y = 0f; if (flatLean.sqrMagnitude < 0.01f) flatLean = Vector3.forward; flatLean.Normalize();
            float leanLen = Mathf.Clamp(reach, 1f, 2.2f);
            Vector3 side = Vector3.Cross(Vector3.up, flatLean);
            float time = Time.time;
            float sway = Mathf.Sin(time * 1.7f) * 0.6f * r;
            for (int i = 0; i < segs.Count; i++)
            {
                float t = i / (float)(segs.Count - 1);
                float y = height - (1f - t) * 12f;
                // a wave running up the body, stronger toward the head, and a slow heave
                float wave = Mathf.Sin(t * 5.5f - time * 3.4f) * 0.6f * r * t + Mathf.Sin(t * 3.1f + time * 2f) * 0.2f * r;
                float heave = Mathf.Sin(time * 1.3f + t) * 0.45f * r * t * t;
                pts[i] = transform.position + new Vector3(0f, y + heave, 0f) + flatLean * (t * t * 5f * r * leanLen) + side * wave + flatLean * sway * t;
            }
            return pts;
        }

        /// <summary>Stand reared up (pose mode).</summary>
        void SetRise(float r)
        {
            rise = Mathf.Clamp01(r);
            posed = true;
            var pts = PosePoints(rise);
            if (blend < 1f && blendFrom != null)
            {
                blend = Mathf.Min(1f, blend + Time.unscaledDeltaTime / 0.25f);
                float k = Ease(blend);
                for (int i = 0; i < pts.Length; i++) pts[i] = Vector3.Lerp(blendFrom[i], pts[i], k);
            }
            Vector3 flatLean = lean; flatLean.y = 0f; if (flatLean.sqrMagnitude < 0.01f) flatLean = Vector3.forward; flatLean.Normalize();
            Apply(pts, Vector3.up * 0.4f + flatLean * (0.5f + rise));
        }

        /// <summary>Put the segments on these points (tail → head), facing along the body, breathing; buried ones hidden.</summary>
        void Apply(Vector3[] pts, Vector3 headDir)
        {
            float time = Time.time;
            int visible = 0; Vector3 sum = Vector3.zero; float lo = float.MaxValue, hi = float.MinValue;
            for (int i = 0; i < segs.Count; i++)
            {
                var sgm = segs[i];
                sgm.position = pts[i];
                Vector3 dir = i < segs.Count - 1 ? pts[i + 1] - pts[i] : headDir;
                if (dir.sqrMagnitude > 0.0001f) sgm.rotation = Quaternion.FromToRotation(Vector3.up, dir.normalized);
                float pulse = 1f + 0.05f * Mathf.Sin(time * 3f - i * 0.7f);   // it breathes
                var sc = segScale[i]; sgm.localScale = new Vector3(sc.x * pulse, sc.y, sc.z * pulse);
                bool up = pts[i].y > GroundY(pts[i]) - segRadius[i] * 1.6f;
                if (sgm.gameObject.activeSelf != up) sgm.gameObject.SetActive(up);
                if (up && pts[i].y > GroundY(pts[i]) + 0.5f) { visible++; sum += pts[i]; lo = Mathf.Min(lo, pts[i].y); hi = Mathf.Max(hi, pts[i].y); }
            }
            // the hit capsule wraps what's above the sand
            if (visible >= 3 && !dead)
            {
                body.enabled = true;
                var c = transform.InverseTransformPoint(sum / visible);
                body.center = c; body.height = Mathf.Max(4f, hi - lo + 3f); body.radius = 2.2f;
            }
            else body.enabled = false;
        }

        static float GroundY(Vector3 p)
        {
            var t = Terrain.activeTerrain;
            return t != null ? t.SampleHeight(p) + t.transform.position.y : 0f;
        }

        void Hide(bool hidden) { foreach (var s in segs) s.gameObject.SetActive(!hidden); if (hidden) body.enabled = false; }

        Vector3 HeadWorld => head.position;

        Vector3[] CurrentPoints() { var p = new Vector3[segs.Count]; for (int i = 0; i < segs.Count; i++) p[i] = segs[i].position; return p; }

        // ---------------- moving through the sand ----------------

        /// <summary>The body follows its head along a path: each segment sits Spacing metres behind the next.</summary>
        IEnumerator RunPath(List<Vector3> path, float sFrom, float sTo, float speed, bool real, System.Action<float> onHead = null)
        {
            posed = false; running = true;
            var cum = Cumulative(path);
            for (float s = sFrom; s < sTo; s += speed * Dt(real))
            {
                PlaceOnPath(path, cum, s);
                onHead?.Invoke(s);
                yield return null;
            }
            PlaceOnPath(path, cum, sTo);
            onHead?.Invoke(sTo);
            running = false;
        }

        void PlaceOnPath(List<Vector3> path, float[] cum, float s)
        {
            var pts = new Vector3[segs.Count];
            for (int i = 0; i < segs.Count; i++) pts[i] = Sample(path, cum, s - (segs.Count - 1 - i) * Spacing);
            Vector3 hd = Sample(path, cum, s + 0.6f) - pts[segs.Count - 1];
            Apply(pts, hd.sqrMagnitude > 0.0001f ? hd : Vector3.up);
        }

        static float[] Cumulative(List<Vector3> path)
        {
            var c = new float[path.Count];
            for (int i = 1; i < path.Count; i++) c[i] = c[i - 1] + Vector3.Distance(path[i - 1], path[i]);
            return c;
        }

        static Vector3 Sample(List<Vector3> path, float[] cum, float s)
        {
            if (s <= 0f) { var d = (path[1] - path[0]).normalized; return path[0] + d * s; }
            int n = path.Count;
            if (s >= cum[n - 1]) { var d = (path[n - 1] - path[n - 2]).normalized; return path[n - 1] + d * (s - cum[n - 1]); }
            int lo = 0, hi = n - 1;
            while (hi - lo > 1) { int mid = (lo + hi) / 2; if (cum[mid] <= s) lo = mid; else hi = mid; }
            float seg = cum[hi] - cum[lo];
            return Vector3.Lerp(path[lo], path[hi], seg > 0.0001f ? (s - cum[lo]) / seg : 0f);
        }

        /// <summary>Where along the path the point first crosses the sand (going up, or going down after <paramref name="after"/>).</summary>
        static float Crossing(List<Vector3> path, float[] cum, bool goingUp, float after = 0f)
        {
            for (int i = 1; i < path.Count; i++)
            {
                if (cum[i] < after) continue;
                float g0 = GroundY(path[i - 1]), g1 = GroundY(path[i]);
                bool a = path[i - 1].y > g0, b = path[i].y > g1;
                if (goingUp ? (!a && b) : (a && !b)) return cum[i];
            }
            return goingUp ? 0f : cum[cum.Length - 1];
        }

        /// <summary>
        /// Out of the sand in a great arc and back in: the head breaks the surface at <paramref name="from"/>, climbs to
        /// <paramref name="apex"/> metres and dives back in at <paramref name="to"/>; the body pours after it until the
        /// tail whips out of the first hole and follows it down.
        /// </summary>
        public IEnumerator Breach(Vector3 from, Vector3 to, float apex, float speed = 16f, bool realTime = true, System.Action onOut = null, System.Action onIn = null)
        {
            if (dead) yield break;
            Vector3 flat = to - from; flat.y = 0f;
            if (flat.sqrMagnitude < 1f) flat = Vector3.forward * 8f;
            transform.position = from;
            lean = flat;
            var path = new List<Vector3>();
            const int N = 90;
            for (int i = 0; i <= N; i++)
            {
                float u = Mathf.Lerp(-0.42f, 1.42f, i / (float)N);
                Vector3 p = from + flat * u;
                float g = Mathf.Lerp(from.y, to.y, Mathf.Clamp01(u));
                p.y = Mathf.Max(g - 16f, g + apex * 4f * u * (1f - u));
                path.Add(p);
            }
            // tunnels: straight on into the deep at both ends, so the body is hidden before and after
            Vector3 d0 = (path[0] - path[1]).normalized, d1 = (path[N] - path[N - 1]).normalized;
            path.Insert(0, path[0] + d0 * (BodyLength + 6f));
            path.Add(path[path.Count - 1] + d1 * (BodyLength + 6f));
            var cum = Cumulative(path);
            float sOut = Crossing(path, cum, true), sIn = Crossing(path, cum, false, sOut + 2f);
            bool outFx = false, inFx = false, tailFx = false, bit = false;
            mouthTarget = 1f;
            Hide(false);
            yield return RunPath(path, sOut - 1.5f, sIn + BodyLength + 2f, speed, realTime, s =>
            {
                if (!outFx && s >= sOut) { outFx = true; SandBurst(Sample(path, cum, sOut), 4f); Audio.AudioDirector.Play(Audio.SfxKind.BossRoar, 0.8f, 0.5f, Sample(path, cum, sOut)); onOut?.Invoke(); }
                if (!bit && s > (sOut + sIn) * 0.5f) { bit = true; StartCoroutine(Snap()); }   // a bite at the top of the arc
                if (!inFx && s >= sIn) { inFx = true; SandBurst(Sample(path, cum, sIn), 4f); onIn?.Invoke(); }
                if (!tailFx && s - BodyLength >= sOut) { tailFx = true; SandBurst(Sample(path, cum, sOut), 2.5f); }
            });
            transform.position = to;
            Hide(true);
        }

        /// <summary>Up out of the sand at <paramref name="at"/> into the reared pose (the body follows the head up the hole).</summary>
        IEnumerator RiseAt(Vector3 at, Vector3 faceTo, float seconds, bool real)
        {
            transform.position = at;
            lean = faceTo - at; lean.y = 0f; if (lean.sqrMagnitude < 0.01f) lean = Vector3.forward;
            var pose = PosePoints(1f);
            var path = new List<Vector3>();
            float tunnel = BodyLength + 6f;
            for (int i = 6; i >= 1; i--) path.Add(pose[0] + Vector3.down * tunnel * i / 6f);
            path.AddRange(pose);
            var cum = Cumulative(path);
            float sEnd = cum[cum.Length - 1], sStart = Crossing(path, cum, true) - 1f;
            Hide(false);
            mouthTarget = 0.9f;
            yield return RunPath(path, sStart, sEnd, Mathf.Max(4f, (sEnd - sStart) / Mathf.Max(0.1f, seconds)), real);
            blendFrom = CurrentPoints(); blend = 0f;   // settle into the living pose
            SetRise(1f);
        }

        /// <summary>Down into the sand head first, forward along <paramref name="dir"/> in an arc; the rest follows it in.</summary>
        IEnumerator DiveForward(Vector3 dir, float seconds, bool real)
        {
            dir.y = 0f; if (dir.sqrMagnitude < 0.01f) dir = lean; dir.y = 0f; if (dir.sqrMagnitude < 0.01f) dir = Vector3.forward; dir.Normalize();
            var path = new List<Vector3>(CurrentPoints());
            Vector3 h = path[path.Count - 1];
            Vector3 hd = head.up; if (hd.y < -0.2f) hd = dir;
            Vector3 g = h + dir * (6f + Mathf.Max(0f, h.y - GroundY(h)) * 0.3f); g.y = GroundY(g);
            Vector3 c1 = h + hd * 3.5f + dir * 1.5f;
            for (int i = 1; i <= 16; i++) { float t = i / 16f; path.Add((1 - t) * (1 - t) * h + 2f * (1 - t) * t * c1 + t * t * g); }   // over and down
            Vector3 down = (g - c1).normalized;
            for (int i = 1; i <= 8; i++) path.Add(g + (down + dir * 0.4f).normalized * (BodyLength + 6f) * i / 8f);
            var cum = Cumulative(path);
            float sStart = cum[segs.Count - 1], sIn = Crossing(path, cum, false, sStart), sEnd = sIn + BodyLength + 2f;
            bool fx = false;
            Surfaced = false;
            mouthTarget = 0.8f;
            yield return RunPath(path, sStart, sEnd, Mathf.Max(5f, (sEnd - sStart) / Mathf.Max(0.1f, seconds)), real,
                s => { if (!fx && s >= sIn) { fx = true; SandBurst(g, 3.5f); } });
            transform.position = g;
            Hide(true);
        }

        /// <summary>The jaws: open wide, then snap shut.</summary>
        IEnumerator Snap()
        {
            mouthTarget = 1f;
            yield return new WaitForSecondsRealtime(0.28f);
            mouthTarget = 0.02f;
            yield return new WaitForSecondsRealtime(0.18f);
            mouthTarget = 0.35f;
        }

        void AnimateMouth()
        {
            float dt = Time.unscaledDeltaTime;
            if (posed && Time.unscaledTime >= nextSnap) { nextSnap = Time.unscaledTime + Random.Range(2.2f, 4f); StartCoroutine(Snap()); }
            mouth = Mathf.MoveTowards(mouth, mouthTarget, dt * (mouthTarget < mouth ? 10f : 4f));
            float m = mouth + 0.05f * Mathf.Sin(Time.time * 6f);
            if (lips != null) lips.localScale = new Vector3(lipsScale.x * (0.9f + 0.25f * m), lipsScale.y, lipsScale.z * (0.9f + 0.25f * m));
            if (throat != null) throat.localScale = new Vector3(throatScale.x * (0.45f + 0.75f * m), throatScale.y, throatScale.z * (0.45f + 0.75f * m));
            for (int i = 0; i < teeth.Count; i++)
            {
                float a = toothAngle[i], rr = toothRing[i] * (0.8f + 0.35f * m), k = 0.35f + 1.3f * m;   // teeth splay out as it opens
                teeth[i].localPosition = new Vector3(Mathf.Cos(a) * rr, 0.48f, Mathf.Sin(a) * rr);
                teeth[i].localRotation = Quaternion.Euler(Mathf.Sin(a) * -35f * k, 0f, Mathf.Cos(a) * 35f * k);
            }
        }

        // ---------------- fight ----------------

        public void StartFight()
        {
            if (fighting || dead) return;
            fighting = true;
            StopAllCoroutines();          // a skipped cutscene may have left it half out of the sand
            Surfaced = false; running = false; posed = false;
            Hide(true);
            EventBus.Publish(new BossEvent { boss = null, what = "wake" });
            UI.BossBar.Custom = this;
            loop = StartCoroutine(Fight());
        }

        /// <summary>Hero died: put everything back to the start of the fight.</summary>
        public void ResetFight(Vector3 at)
        {
            if (loop != null) StopCoroutine(loop);
            StopAllCoroutines();
            dead = false; fighting = false; Surfaced = false; running = false; posed = false;
            Damageable.Revive();
            Damageable.Invulnerable = true;
            transform.position = Ground(at);
            Hide(true);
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
            var hero = Hero.Current;
            Vector3 away = hero != null ? transform.position - hero.transform.position : Vector3.forward;
            away.y = 0f; if (away.sqrMagnitude < 0.1f) away = Vector3.forward; away.Normalize();
            if (posed && segs[segs.Count - 1].gameObject.activeSelf) yield return DiveForward(away, 0.9f, false);
            // a last mound of sand racing away into the dunes
            Vector3 pos = transform.position;
            for (float t = 0f; t < 2.5f; t += 0.12f)
            {
                pos = Ground(pos + away * 1.6f);
                SpellVfx.Burst(pos + Vector3.up * 0.2f, 1.2f, Sand);
                yield return new WaitForSeconds(0.12f);
            }
            Destroy(gameObject);
        }

        /// <summary>
        /// Cutscenes and the siege: burst out of the sand at a point and rear up, alive (swaying, snapping), then
        /// plunge forward into the ground toward <paramref name="faceTo"/> — onto a house, or over a victim.
        /// </summary>
        public IEnumerator Emerge(Vector3 at, Vector3 faceTo, float stay, bool exact = false)
        {
            at = exact ? at : Ground(at);   // exact: the caller already picked open ground (no snapping onto a roof)
            SandBurst(at, 4f);
            Audio.AudioDirector.Play(Audio.SfxKind.BossRoar, 1f, 0.45f, at);
            yield return RiseAt(at, faceTo, 0.8f, true);
            Audio.AudioDirector.Play(Audio.SfxKind.BossRoar, 1f, 0.6f, at);
            StartCoroutine(Snap());
            for (float t = 0f; t < stay; t += Time.unscaledDeltaTime) { SetRise(1f); yield return null; }
            yield return DiveForward(faceTo - at, 1.1f, true);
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
                // 2b) from SPIT on, sometimes it breaches clean over you instead: a red line on the ground, a great
                // arc, and the head comes down where the line ends (hit it while its body is out of the sand)
                if (ph >= 2 && Random.value < (ph == 3 ? 0.6f : 0.45f))
                {
                    yield return BreachAttack(hero, ph);
                    if (dead) yield break;
                    continue;
                }
                // 2) warning circle where the hero stands, then burst out
                Vector3 spot = Ground(hero.transform.position);
                float warn = ph == 3 ? 0.75f : ph == 2 ? 0.95f : 1.15f;
                BossTelegraphs.Circle(spot, 3.2f, warn, new Color(1f, 0.6f, 0.2f));
                Rumble(spot, warn);
                yield return new WaitForSeconds(warn);
                Vector3 toHero = hero.transform.position - spot; if (toHero.sqrMagnitude < 0.5f) toHero = Random.insideUnitSphere;
                SandBurst(spot, 4.5f);
                Audio.AudioDirector.Play(Audio.SfxKind.BossRoar, 1f, 0.5f, spot);
                HitHero(spot, 3.2f, 45f, 4f);
                yield return RiseAt(spot, spot + toHero, 0.45f, false);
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
                var h2 = Hero.Current;
                Vector3 diveDir = h2 != null ? h2.transform.position - transform.position : lean;
                yield return DiveForward(Random.value < 0.5f ? diveDir : Vector3.Cross(Vector3.up, diveDir), 0.7f, false);   // over you, or off to the side
            }
        }

        /// <summary>The breach attack: a strip warns of the arc, a circle where the head comes down.</summary>
        IEnumerator BreachAttack(Hero hero, int ph)
        {
            Vector3 hp = Ground(hero.transform.position);
            Vector3 dir = hp - transform.position; dir.y = 0f; if (dir.sqrMagnitude < 1f) dir = Random.insideUnitSphere; dir.y = 0f; dir.Normalize();
            float half = ph == 3 ? 10f : 9f;
            Vector3 from = Ground(hp - dir * half), to = Ground(hp + dir * half);
            float warn = ph == 3 ? 0.8f : 1.0f;
            BossTelegraphs.Strip(from, dir, half * 2f, 2.6f, warn, new Color(1f, 0.35f, 0.25f));
            BossTelegraphs.Circle(to, 3.4f, warn + 0.7f, new Color(1f, 0.25f, 0.15f));
            Rumble(from, warn);
            yield return new WaitForSeconds(warn);
            yield return Breach(from, to, ph == 3 ? 11f : 9f, ph == 3 ? 22f : 18f, false,
                () => { Damageable.Invulnerable = false; Surfaced = true; HitHero(from, 3f, 35f, 4f); },
                () => { HitHero(to, 3.4f, 50f, 5f); });
            Surfaced = false;
            Damageable.Invulnerable = true;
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
            for (float t = 0f; t < 1f; t += Time.deltaTime / 0.25f) { lean = dir; reach = 1f + t * 1.2f; SetRise(1f - t * 0.35f); yield return null; }
            var hero = Hero.Current;
            if (hero != null)
            {
                Vector3 rel = hero.transform.position - transform.position; rel.y = 0f;
                float along = Vector3.Dot(rel, dir), across = Vector3.Cross(dir, rel).magnitude;
                if (along > -1f && along < 10f && across < 1.8f) HitHero(hero.transform.position, 0.5f, 35f, 3f, true);
            }
            SandBurst(transform.position + dir * 7f, 2.5f);
            for (float t = 0f; t < 1f; t += Time.deltaTime / 0.4f) { lean = dir; reach = Mathf.Lerp(2.2f, 1f, t); SetRise(Mathf.Lerp(0.65f, 1f, t)); yield return null; }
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
            var ballMat = Mat(SandDark, 0.4f);
            var ball = Prim(PrimitiveType.Sphere, "Sand Ball", null, from, Vector3.one * 0.7f, ballMat).transform;
            Core.RuntimeAssetOwner.Own(ball.gameObject, ballMat);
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
            // the ground heaving and the sand thrown up, every time it breaks the surface (out or back in)
            float k = Mathf.Clamp01(radius / 4.5f);
            Audio.AudioDirector.Play(Audio.SfxKind.Rumble, 0.6f + 0.4f * k, Random.Range(0.85f, 1.05f), at);
            Audio.AudioDirector.Play(Audio.SfxKind.Thud, 0.5f + 0.4f * k, Random.Range(0.55f, 0.7f), at);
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
            if (posed && !running && !dead && head.gameObject.activeSelf) SetRise(rise);   // keeps it alive (sway, ripple, breath) between coroutine steps
            AnimateMouth();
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
