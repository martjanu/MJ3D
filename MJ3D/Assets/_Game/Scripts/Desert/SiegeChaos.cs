using System.Collections;
using System.Collections.Generic;
using Ashvale.Combat;
using Ashvale.Player;
using Ashvale.VFX;
using UnityEngine;
using UnityEngine.AI;

namespace Ashvale.Desert
{
    /// <summary>
    /// The fall of Sunwell, all around the stand: sandworms tear the village apart for real. Houses shake, crack and
    /// cave in (sinking, tilting, shrinking into rubble, chunks of adobe flying), palms are snapped and fall, wall
    /// segments burst, stalls and totems topple. Villagers run in panic between the houses (NavMesh) and worms burst
    /// up under some of them and swallow them whole. Wander away from the Elder and the worms hunt you too, and a
    /// collapsing house hurts whoever stands next to it. <see cref="ResetAll"/> puts the village back (retries).
    /// </summary>
    public class SiegeChaos : MonoBehaviour
    {
        enum Kind { House, Palm, Wall, Small }

        class Target
        {
            public Transform t;
            public Kind kind;
            public Vector3 pos, scale; public Quaternion rot;
            public Bounds bounds;
            public bool down;
            public Collider[] cols;
        }

        static readonly Color Sand = new Color(0.82f, 0.66f, 0.42f), Adobe = new Color(0.72f, 0.45f, 0.3f), AdobeDark = new Color(0.5f, 0.32f, 0.22f);
        static readonly Color[] Cloths =
        {
            new Color(0.75f, 0.42f, 0.25f), new Color(0.35f, 0.5f, 0.62f), new Color(0.7f, 0.62f, 0.35f),
            new Color(0.55f, 0.3f, 0.4f), new Color(0.45f, 0.55f, 0.35f), new Color(0.8f, 0.72f, 0.6f), new Color(0.6f, 0.25f, 0.2f),
        };

        readonly List<Target> targets = new List<Target>();
        readonly List<Transform> villagers = new List<Transform>();
        readonly List<GameObject> debris = new List<GameObject>();
        readonly List<SandMound> hunters = new List<SandMound>();
        readonly HashSet<Transform> hunting = new HashSet<Transform>();     // villagers with a worm on their trail
        readonly Dictionary<Transform, Vector3> threat = new Dictionary<Transform, Vector3>();   // where the worm is coming from (they run from it)
        Transform elder;
        Vector3 center;
        bool running;
        float nextRampage, nextMeal, nextHunt, nextScream;
        Material debrisMat, debrisDark;
        int villagersEaten;

        /// <summary>The live one (the siege's, or a cutscene's own).</summary>
        public static SiegeChaos Current { get; private set; }
        /// <summary>Falling rubble doesn't hurt the hero (cutscenes).</summary>
        public bool Harmless { get; set; }
        Target great;   // the Elder's Great House: never torn down during the stand (she's in front of it), only in the finale

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetCurrent() => Current = null;

        /// <summary>The children of "Sunwell Village" the worms can bring down (the Great House too, in the finale). They
        /// must not be static-batched: a batched mesh stays where it was baked however its transform moves, so the
        /// house would sink and fall in while you still saw it standing (SunwellDresser clears the flag).</summary>
        public static bool Breakable(string n) =>
            n.EndsWith("House") || n == "Kiva" || n.StartsWith("tree_palm") || n == "Wall"
            || n.Contains("Stall") || n.Contains("Table") || n == "Totem" || n == "Brazier" || n.StartsWith("crops");

        public static SiegeChaos Create(Transform elder)
        {
            var go = new GameObject("Siege Chaos");
            var c = go.AddComponent<SiegeChaos>();
            Current = c;
            c.elder = elder;
            c.Collect();
            return c;
        }

        void Collect()
        {
            var c = DesertClimate.Current;
            center = c != null ? c.villageCenter : Vector3.zero;
            var village = GameObject.Find("Sunwell Village");
            if (village == null) return;
            foreach (Transform t in village.transform)
            {
                string n = t.name;
                Kind kind;
                if (n == "Great House")
                {
                    var gr = t.GetComponentsInChildren<Renderer>();
                    if (gr.Length == 0) continue;
                    var gb = gr[0].bounds; foreach (var r in gr) gb.Encapsulate(r.bounds);
                    great = new Target { t = t, kind = Kind.House, pos = t.position, rot = t.rotation, scale = t.localScale, bounds = gb, cols = t.GetComponentsInChildren<Collider>() };
                    continue;
                }
                if (!Breakable(n)) continue;
                if (n.EndsWith("House")) kind = Kind.House;
                else if (n == "Kiva") kind = Kind.House;
                else if (n.StartsWith("tree_palm")) kind = Kind.Palm;
                else if (n == "Wall") kind = Kind.Wall;
                else kind = Kind.Small;
                var rends = t.GetComponentsInChildren<Renderer>();
                if (rends.Length == 0) continue;
                var b = rends[0].bounds;
                foreach (var r in rends) b.Encapsulate(r.bounds);
                targets.Add(new Target { t = t, kind = kind, pos = t.position, rot = t.rotation, scale = t.localScale, bounds = b, cols = t.GetComponentsInChildren<Collider>() });
            }
            debrisMat = new Material(Core.ShaderLibrary.Lit); debrisMat.SetColor("_BaseColor", Adobe);
            debrisDark = new Material(Core.ShaderLibrary.Lit); debrisDark.SetColor("_BaseColor", AdobeDark);
        }

        // ---------------- control ----------------

        public void Begin()
        {
            running = true;
            nextRampage = Time.time + 1.2f;
            nextMeal = Time.time + 4f;
            nextHunt = Time.time + 9f;
            SpawnVillagers(14);
        }

        public void Stop()
        {
            running = false;
            foreach (var m in hunters) if (m != null) m.Sink();
            hunters.Clear();
        }

        /// <summary>Everything back as it was (the stand restarts, or the siege ends).</summary>
        public void ResetAll()
        {
            StopAllCoroutines();
            Stop();
            // worms and chase mounds cut off mid-move by the reset (their coroutines just stopped)
            foreach (var w in GetComponentsInChildren<Sandworm>(true)) if (w != null) Destroy(w.gameObject);
            for (int i = transform.childCount - 1; i >= 0; i--) { var c = transform.GetChild(i); if (c.name == "Hunting mound") Destroy(c.gameObject); }
            var all = new List<Target>(targets); if (great != null) all.Add(great);
            foreach (var g in all)
            {
                if (g.t == null) continue;
                g.t.position = g.pos; g.t.rotation = g.rot; g.t.localScale = g.scale; g.down = false;
                g.t.gameObject.SetActive(true);
                foreach (var c in g.cols) if (c != null) c.enabled = true;
            }
            foreach (var d in debris) if (d != null) Destroy(d);
            debris.Clear();
            foreach (var v in villagers) if (v != null) Destroy(v.gameObject);
            villagers.Clear();
            hunting.Clear(); threat.Clear();
            villagersEaten = 0;
        }

        void OnDestroy() { if (Current == this) Current = null; ResetAll(); if (debrisMat != null) Destroy(debrisMat); if (debrisDark != null) Destroy(debrisDark); }

        void Update()
        {
            if (!running) return;
            float t = Time.time;
            if (t >= nextRampage)
            {
                var g = PickTarget();
                if (g != null) StartCoroutine(Rampage(g));
                nextRampage = t + Random.Range(3.2f, 4.8f);   // buildings fall too — but the worms are after the people
            }
            if (t >= nextMeal && hunting.Count < 3)
            {
                var v = PickVillager();
                if (v != null) StartCoroutine(HuntVillager(v));
                nextMeal = t + Random.Range(1.2f, 2.4f);
            }
            if (t >= nextHunt)
            {
                Hunt();
                nextHunt = t + Random.Range(5f, 7.5f);
            }
            if (t >= nextScream && villagers.Count > 0)
            {
                var who = villagers[Random.Range(0, villagers.Count)];
                Vector3 at = who != null ? who.position : center;
                Audio.AudioDirector.Play(Audio.SfxKind.VoiceE, 0.35f, Random.Range(1.5f, 1.9f), at);
                nextScream = t + Random.Range(0.6f, 1.4f);
            }
        }

        // ---------------- worms tear down buildings ----------------

        Target PickTarget()
        {
            // the houses go first (and more often), spread around; everything falls in the end
            Target best = null; float bestScore = float.MinValue;
            foreach (var g in targets)
            {
                if (g.down || g.t == null) continue;
                float score = Random.value + (g.kind == Kind.House ? 1.2f : g.kind == Kind.Palm ? 0.5f : g.kind == Kind.Wall ? 0.35f : 0.25f);
                var hero = Hero.Current;
                if (hero != null)
                {
                    float d = Vector3.Distance(Flat(g.bounds.center), Flat(hero.transform.position));
                    if (d < 40f) score += 0.5f;   // on screen is better
                }
                if (score > bestScore) { bestScore = score; best = g; }
            }
            return best;
        }

        IEnumerator Rampage(Target g)
        {
            g.down = true;
            // the worm comes up beside it, on open ground on the plaza side, and smashes into it
            Vector3 c = Flat(g.bounds.center);
            Vector3 toPlaza = Flat(center) - c; if (toPlaza.sqrMagnitude < 1f) toPlaza = Vector3.back; toPlaza.Normalize();
            float reach = Mathf.Max(g.bounds.extents.x, g.bounds.extents.z);
            Vector3 at = Chapter2Story.FlatGround(c + toPlaza * (reach + (g.kind == Kind.House ? 2.5f : 1.8f)));
            StartCoroutine(Worm(at, c, g.kind == Kind.House ? 2.4f : 1.4f));
            yield return new WaitForSeconds(0.8f);
            switch (g.kind)
            {
                case Kind.House: yield return CollapseHouse(g); break;
                case Kind.Palm: yield return Topple(g, 1.1f, 88f); break;
                case Kind.Wall: yield return Burst(g); break;
                default: yield return Topple(g, 0.7f, 80f); break;
            }
        }

        IEnumerator Worm(Vector3 at, Vector3 lookAt, float stay)
        {
            var w = Chapter2Story.DecorWorm(at);
            w.transform.SetParent(transform, true);
            yield return w.Emerge(at, lookAt, stay, true);
            if (w != null) Destroy(w.gameObject);
        }

        IEnumerator CollapseHouse(Target g)
        {
            var tr = g.t;
            float h = g.bounds.size.y;
            Vector3 basePos = g.pos;
            // 1 — it shudders
            for (float e = 0f; e < 0.7f; e += Time.deltaTime)
            {
                if (tr == null) yield break;
                tr.position = basePos + new Vector3(Random.Range(-0.12f, 0.12f), 0f, Random.Range(-0.12f, 0.12f));
                if (Random.value < 0.25f) SpellVfx.Burst(RandomOn(g.bounds) , 1.4f, Sand);
                yield return null;
            }
            Shake(0.45f, g.bounds.center);
            Audio.AudioDirector.Play(Audio.SfxKind.TrapSpikes, 0.9f, 0.45f, g.bounds.center);
            Audio.AudioDirector.Play(Audio.SfxKind.BossRoar, 0.6f, 0.3f, g.bounds.center);
            Audio.AudioDirector.Play(Audio.SfxKind.Collapse, 1f, Mathf.Lerp(1.05f, 0.75f, Mathf.Clamp01(h / 10f)), g.bounds.center);   // bigger houses fall deeper
            HurtNear(g.bounds, 2.5f, 0.18f);
            Chunks(g.bounds, 14, 9f);
            // 2 — it caves in: sinks, leans, squashes into a heap
            Vector3 axis = Vector3.Cross(Vector3.up, Random.insideUnitSphere).normalized;
            float lean = Random.Range(6f, 14f);
            Vector3 s0 = g.scale;
            for (float e = 0f; e < 2.4f; e += Time.deltaTime)
            {
                if (tr == null) yield break;
                float k = Mathf.SmoothStep(0f, 1f, e / 2.4f);
                tr.position = basePos + Vector3.down * h * 0.55f * k + new Vector3(Random.Range(-0.06f, 0.06f), 0f, Random.Range(-0.06f, 0.06f)) * (1f - k);
                tr.rotation = Quaternion.AngleAxis(lean * k, axis) * g.rot;
                tr.localScale = new Vector3(s0.x * (1f + 0.06f * k), s0.y * Mathf.Lerp(1f, 0.35f, k), s0.z * (1f + 0.06f * k));
                if (Random.value < 0.35f) SpellVfx.Burst(RandomOn(g.bounds) + Vector3.up * h * 0.3f * (1f - k), 2.2f, Sand);
                if (Random.value < 0.06f) Chunks(g.bounds, 2, 5f);
                yield return null;
            }
            foreach (var col in g.cols) if (col != null) col.enabled = false;   // rubble: you can walk over the heap
            Audio.AudioDirector.Play(Audio.SfxKind.Thud, 1f, 0.6f, g.bounds.center);   // the heap settling
            Rubble(g.bounds, 9);
            SpellVfx.Burst(Flat(g.bounds.center) + Vector3.up, Mathf.Max(g.bounds.extents.x, g.bounds.extents.z) * 1.2f, Sand);
        }

        IEnumerator Topple(Target g, float seconds, float angle)
        {
            var tr = g.t;
            Vector3 pivot = new Vector3(g.bounds.center.x, g.bounds.min.y, g.bounds.center.z);
            Vector3 dir = Random.insideUnitSphere; dir.y = 0f; if (dir.sqrMagnitude < 0.01f) dir = Vector3.right; dir.Normalize();
            Vector3 axis = Vector3.Cross(Vector3.up, dir);
            Vector3 offset = g.pos - pivot;
            Audio.AudioDirector.Play(Audio.SfxKind.HitPhysical, 0.8f, 0.5f, pivot);
            Chunks(g.bounds, 4, 5f);
            for (float e = 0f; e < seconds; e += Time.deltaTime)
            {
                if (tr == null) yield break;
                float k = e / seconds; k = k * k;   // falls faster and faster
                var q = Quaternion.AngleAxis(angle * k, axis);
                tr.rotation = q * g.rot;
                tr.position = pivot + q * offset;
                yield return null;
            }
            SpellVfx.Burst(pivot + dir * g.bounds.size.y * 0.7f, 2f, Sand);
            Audio.AudioDirector.Play(Audio.SfxKind.Thud, g.kind == Kind.Palm ? 1f : 0.7f, g.kind == Kind.Palm ? 0.7f : 0.95f, pivot + dir * g.bounds.size.y * 0.7f);   // it hits the ground
            Shake(0.15f, pivot);
            HurtNear(new Bounds(pivot + dir * g.bounds.size.y * 0.5f, new Vector3(2f, 2f, 2f)), 1.5f, 0.1f);
            foreach (var col in g.cols) if (col != null) col.enabled = false;
        }

        IEnumerator Burst(Target g)
        {
            var tr = g.t;
            Chunks(g.bounds, 8, 8f);
            SpellVfx.Burst(g.bounds.center, 2.6f, Sand);
            Audio.AudioDirector.Play(Audio.SfxKind.TrapSpikes, 0.7f, 0.55f, g.bounds.center);
            Audio.AudioDirector.Play(Audio.SfxKind.Collapse, 0.7f, 1.25f, g.bounds.center);   // a stretch of wall bursting apart
            Vector3 s0 = g.scale;
            for (float e = 0f; e < 0.6f; e += Time.deltaTime)
            {
                if (tr == null) yield break;
                float k = e / 0.6f;
                tr.localScale = new Vector3(s0.x * Mathf.Lerp(1f, 0.6f, k), s0.y * Mathf.Lerp(1f, 0.25f, k), s0.z);
                tr.position = g.pos + Vector3.down * 0.6f * k;
                yield return null;
            }
            foreach (var col in g.cols) if (col != null) col.enabled = false;
            Rubble(g.bounds, 3);
        }

        // ---------------- debris ----------------

        void Chunks(Bounds b, int n, float force)
        {
            for (int i = 0; i < n; i++)
            {
                // a Blender piece (mud bricks, a broken roof beam, a lump of adobe) with a box round it; the old
                // adobe cube if the models are missing
                var c = Cinematics.CutsceneProps.Debris(Random.Range(0, 3));
                float s = Random.Range(0.35f, 1.1f);
                if (c != null) { c.AddComponent<BoxCollider>(); c.transform.localScale = Vector3.one * s * Random.Range(0.8f, 1.15f); }
                else
                {
                    c = GameObject.CreatePrimitive(PrimitiveType.Cube);
                    c.transform.localScale = new Vector3(s, s * Random.Range(0.4f, 0.9f), s * Random.Range(0.6f, 1.2f));
                    c.GetComponent<Renderer>().sharedMaterial = Random.value < 0.5f ? debrisMat : debrisDark;
                }
                c.name = "Debris";
                c.layer = 2;   // Ignore Raycast: never in the way of clicks or the camera
                c.transform.position = RandomOn(b) + Vector3.up * Random.Range(0f, b.extents.y);
                c.transform.rotation = Random.rotation;
                var rb = c.AddComponent<Rigidbody>();
                rb.mass = 2f;
                Vector3 v = (c.transform.position - b.center).normalized * force * Random.Range(0.4f, 1f) + Vector3.up * force * Random.Range(0.5f, 1f);
                rb.linearVelocity = v;
                rb.angularVelocity = Random.insideUnitSphere * 8f;
                debris.Add(c);
                Destroy(c.GetComponent<Collider>(), 6f);   // tumbles, then stays put as scenery
                Destroy(rb, 6f);
            }
        }

        void Rubble(Bounds b, int n)
        {
            for (int i = 0; i < n; i++)
            {
                var c = GameObject.CreatePrimitive(PrimitiveType.Cube);
                Destroy(c.GetComponent<Collider>());
                c.name = "Rubble";
                Vector3 p = RandomOn(b); p.y = b.min.y + Random.Range(0.1f, 0.5f);
                c.transform.position = p;
                float s = Random.Range(1.2f, 3f);
                c.transform.localScale = new Vector3(s, s * 0.45f, s * Random.Range(0.7f, 1.3f));
                c.transform.rotation = Quaternion.Euler(Random.Range(-15f, 15f), Random.Range(0f, 360f), Random.Range(-15f, 15f));
                c.GetComponent<Renderer>().sharedMaterial = Random.value < 0.5f ? debrisMat : debrisDark;
                debris.Add(c);
            }
        }

        /// <summary>Sunwell's pool (no running through it, no worms out of the water).</summary>
        bool InPool(Vector3 p) { Vector3 d = p - center; return Mathf.Abs(d.x) < 8.5f && d.z > 1.5f && d.z < 14.5f; }

        static Vector3 RandomOn(Bounds b) => new Vector3(Random.Range(b.min.x, b.max.x), b.min.y + 0.3f, Random.Range(b.min.z, b.max.z));
        static Vector3 Flat(Vector3 v) { v.y = 0f; return v; }

        void Shake(float amount, Vector3 at)
        {
            var rig = CameraSystem.IsoCameraRig.Main;
            var hero = Hero.Current;
            if (rig == null) return;
            float d = hero != null ? Vector3.Distance(Flat(at), Flat(hero.transform.position)) : 20f;
            rig.AddTrauma(amount * Mathf.Clamp01(1.3f - d / 45f));
        }

        void HurtNear(Bounds b, float margin, float share)
        {
            var hero = Hero.Current;
            if (Harmless || hero == null || !hero.IsAlive) return;
            var big = b; big.Expand(margin * 2f);
            Vector3 p = hero.transform.position; p.y = b.center.y;
            if (!big.Contains(p)) return;
            var info = DamageInfo.Simple(hero.Damageable.Health.Max * share, DamageType.Physical, gameObject);
            info.knockback = 4f; info.hitPoint = hero.transform.position + Vector3.up;
            hero.Damageable.ApplyDamage(info);
            Core.UIMessageEvent.Warn("Falling rubble!");
        }

        // ---------------- for the finale cutscene ----------------

        /// <summary>A worm tears down one standing building, the one best seen looking from <paramref name="from"/>
        /// along <paramref name="dir"/> (inside the cone, between the distances), else any. False when all are down.</summary>
        public bool RampageToward(Vector3 from, Vector3 dir, float minDist = 12f, float maxDist = 90f, float coneDeg = 40f)
        {
            Target best = null; float bestScore = float.MinValue;
            dir = Flat(dir); if (dir.sqrMagnitude < 0.01f) dir = Vector3.forward; dir.Normalize();
            foreach (var g in targets)
            {
                if (g.down || g.t == null) continue;
                Vector3 to = Flat(g.bounds.center) - Flat(from);
                float d = to.magnitude;
                float score = Random.value * 0.6f + (g.kind == Kind.House ? 0.8f : g.kind == Kind.Palm ? 0.4f : 0.2f);
                if (d >= minDist && d <= maxDist && Vector3.Angle(dir, to) <= coneDeg) score += 3f;
                if (score > bestScore) { bestScore = score; best = g; }
            }
            if (best == null) return false;
            StartCoroutine(Rampage(best));
            return true;
        }

        /// <summary>The Great House, centre and bounds (for framing the shot).</summary>
        public Bounds GreatHouseBounds => great != null ? great.bounds : new Bounds(center, Vector3.one);

        /// <summary>The end of the Elder's Great House: <paramref name="worms"/> worms burst out of the sand all round
        /// it and tear into it, and it caves in.</summary>
        public IEnumerator FallOfTheGreatHouse(int worms)
        {
            if (great == null || great.down || great.t == null) yield break;
            great.down = true;
            var b = great.bounds;
            Vector3 c = Flat(b.center);
            float off = Random.Range(0f, 360f);
            for (int i = 0; i < worms; i++)
            {
                float a = (off + i * 360f / worms + Random.Range(-12f, 12f)) * Mathf.Deg2Rad;
                Vector3 at = c + new Vector3(Mathf.Cos(a) * (b.extents.x + 2.5f), 0f, Mathf.Sin(a) * (b.extents.z + 2.5f));
                at = Chapter2Story.FlatGround(at);
                StartCoroutine(Worm(at, c + Random.insideUnitSphere * 3f, Random.Range(2.6f, 3.6f)));
                Shake(0.25f, at);
                yield return new WaitForSeconds(Random.Range(0.12f, 0.3f));
            }
            yield return new WaitForSeconds(0.5f);
            for (int k = 0; k < 3; k++) { Chunks(b, 10, 10f); yield return new WaitForSeconds(0.15f); }
            yield return CollapseHouse(great);
        }

        // ---------------- villagers ----------------

        void SpawnVillagers(int n)
        {
            for (int i = 0; i < n; i++)
            {
                var prefab = CharacterVisuals.DesertExtra(i) ?? CharacterVisuals.Villager;
                Vector3 p = RandomPlazaPoint();
                var root = new GameObject("Panicking villager " + i).transform;
                root.SetParent(transform, false);
                root.position = p;
                if (prefab != null)
                {
                    var v = Instantiate(prefab, root);
                    if (!KayKitRig.IsKayKit(v)) CharacterVisual.Tint(v, Cloths[i % Cloths.Length]);
                    root.gameObject.AddComponent<CharacterAnimator>().Bind(v.GetComponentInChildren<Animator>());
                }
                var agent = root.gameObject.AddComponent<NavMeshAgent>();
                agent.speed = Random.Range(4.2f, 6.2f); agent.acceleration = 30f; agent.angularSpeed = 720f;
                agent.radius = 0.35f; agent.height = 1.6f; agent.autoBraking = false;
                agent.obstacleAvoidanceType = ObstacleAvoidanceType.LowQualityObstacleAvoidance;
                villagers.Add(root);
                StartCoroutine(Panic(root, agent));
            }
        }

        Vector3 RandomPlazaPoint()
        {
            for (int k = 0; k < 8; k++)
            {
                Vector2 r = Random.insideUnitCircle * 36f;
                Vector3 p = center + new Vector3(r.x, 0f, r.y);
                if (InPool(p)) continue;
                if (NavMesh.SamplePosition(p, out var hit, 3f, NavMesh.AllAreas) && !InPool(hit.position)) return hit.position;
            }
            return Sandworm.Ground(center + Vector3.back * 6f);
        }

        IEnumerator Panic(Transform v, NavMeshAgent agent)
        {
            yield return null;
            float baseSpeed = agent != null ? agent.speed : 5f;
            // some keep their heads (they dodge well), some don't
            float wits = Random.value;
            while (v != null)
            {
                if (agent == null || !agent.isOnNavMesh) { yield return new WaitForSeconds(0.5f); continue; }
                Vector3 from;
                if (threat.TryGetValue(v, out from))
                {
                    // a mound racing at them: once they notice, they break sideways and sprint
                    Vector3 away = v.position - from; away.y = 0f;
                    if (away.magnitude < 7f + wits * 6f)
                    {
                        Vector3 side = Vector3.Cross(Vector3.up, away.normalized) * (Random.value < 0.5f ? 1f : -1f);
                        Vector3 dest = v.position + (away.normalized * 0.6f + side).normalized * Random.Range(5f, 9f);
                        if (NavMesh.SamplePosition(dest, out var hit, 3f, NavMesh.AllAreas) && !InPool(hit.position)) agent.SetDestination(hit.position);
                        agent.speed = baseSpeed * (1.1f + wits * 0.5f);
                        agent.isStopped = false;
                        yield return new WaitForSeconds(Mathf.Lerp(1.1f, 0.4f, wits));   // the slow-witted change course late
                        continue;
                    }
                }
                agent.speed = baseSpeed;
                agent.SetDestination(RandomPlazaPoint());
                float until = Time.time + Random.Range(1.5f, 4f);
                while (v != null && Time.time < until && !threat.ContainsKey(v) && (agent.pathPending || agent.remainingDistance > 1.2f)) yield return null;
                // a frozen moment: turn, flail, run again
                if (v != null && !threat.ContainsKey(v) && Random.value < 0.25f)
                {
                    agent.isStopped = true;
                    var a = v.GetComponent<CharacterAnimator>(); if (a != null) a.Interact();
                    yield return new WaitForSeconds(Random.Range(0.3f, 0.8f));
                    if (agent != null) agent.isStopped = false;
                }
                yield return null;   // always at least a frame per loop (a far-off threat would otherwise spin here forever)
            }
        }

        Transform PickVillager()
        {
            villagers.RemoveAll(x => x == null);
            if (villagers.Count == 0) return null;
            // prefer ones the hero can see
            var hero = Hero.Current;
            Transform best = null; float bestD = float.MaxValue;
            for (int i = 0; i < 4; i++)
            {
                var v = villagers[Random.Range(0, villagers.Count)];
                float d = hero != null ? Vector3.Distance(v.position, hero.transform.position) : 0f;
                if (v == null || InPool(v.position) || hunting.Contains(v)) continue;
                if (d > 4f && d < bestD) { bestD = d; best = v; }
            }
            return best;
        }

        /// <summary>
        /// A worm goes after one villager: a mound of sand races at them along the ground, following where they run.
        /// Close enough, the sand boils under the spot they're on — and the worm comes straight up. If they've
        /// dodged out of the circle by then, its jaws snap on air; if not, they're flung up into its mouth and gone.
        /// </summary>
        IEnumerator HuntVillager(Transform v)
        {
            hunting.Add(v);
            Vector3 dir = Random.insideUnitSphere; dir.y = 0f; if (dir.sqrMagnitude < 0.01f) dir = Vector3.forward; dir.Normalize();
            Vector3 pos = v.position - dir * Random.Range(16f, 22f);
            pos.y = v.position.y;
            var mound = MoundVisual(pos);
            float speed = Random.Range(7f, 9f), give = Time.time + 9f;
            float nextPuff = 0f;
            // the chase
            while (v != null && Time.time < give)
            {
                threat[v] = pos;
                Vector3 to = v.position - pos; to.y = 0f;
                if (to.magnitude < 2.2f) break;
                pos += to.normalized * speed * Time.deltaTime;
                pos.y = v.position.y;
                if (mound != null) { mound.position = pos; mound.rotation = Quaternion.LookRotation(to.normalized); }
                if (Time.time >= nextPuff) { SpellVfx.Burst(pos + Vector3.up * 0.3f, 1.5f, Sand); nextPuff = Time.time + 0.1f; }
                yield return null;
            }
            if (v == null || Time.time >= give) { if (mound != null) Destroy(mound.gameObject); if (v != null) { threat.Remove(v); hunting.Remove(v); } yield break; }
            // the strike: a circle on the spot they're on right now — they've got a heartbeat to get out
            Vector3 at = v.position;
            float warn = Random.Range(0.45f, 0.65f);
            AI.BossTelegraphs.Circle(at, 1.9f, warn, new Color(1f, 0.35f, 0.2f));
            if (mound != null) Destroy(mound.gameObject);
            for (float e = 0f; e < warn; e += 0.1f)
            {
                SpellVfx.Burst(at + Random.insideUnitSphere * 1.3f + Vector3.up * 0.1f, 1f, Sand);
                yield return new WaitForSeconds(0.1f);
            }
            threat.Remove(v);
            bool caught = v != null && Flat(v.position - at).magnitude < 1.9f;
            StartCoroutine(Worm(at, caught && v != null ? at + v.forward : at + dir * 3f, caught ? 1.2f : 0.9f));
            Shake(0.12f, at);
            if (!caught)
            {
                hunting.Remove(v);
                Audio.AudioDirector.Play(Audio.SfxKind.HitPhysical, 0.6f, 0.45f, at);   // jaws snapping shut on nothing
                yield break;
            }
            // caught: flung up into the rising jaws and swallowed whole, in the air — nothing is left on the ground
            villagers.Remove(v);
            var agent = v.GetComponent<NavMeshAgent>();
            if (agent != null) agent.enabled = false;
            Audio.AudioDirector.Play(Audio.SfxKind.VoiceE, 0.9f, 1.85f, at);
            for (float e = 0f; e < 0.55f; e += Time.deltaTime)
            {
                if (v == null) yield break;
                float k = e / 0.55f;
                v.position = at + Vector3.up * Mathf.Lerp(0f, 7.5f, Mathf.Sqrt(k));
                v.Rotate(Time.deltaTime * 420f, Time.deltaTime * 700f, 0f);
                yield return null;
            }
            if (v != null)
            {
                Audio.AudioDirector.Play(Audio.SfxKind.Eat, 1f, 0.5f, v.position);   // gulp
                SpellVfx.Burst(v.position, 1.2f, new Color(0.55f, 0.08f, 0.06f));
                Destroy(v.gameObject);
            }
            hunting.Remove(v);
            villagersEaten++;
            if (villagersEaten == 1) Core.UIMessageEvent.Warn("A worm swallows a villager whole!");
            // more keep running out of the houses
            if (villagersEaten % 3 == 0 && villagers.Count < 12) SpawnVillagers(2);
        }

        Transform MoundVisual(Vector3 at)
        {
            var m = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            Destroy(m.GetComponent<Collider>());
            m.name = "Hunting mound";
            m.transform.SetParent(transform, false);
            m.transform.position = at;
            m.transform.localScale = new Vector3(2.2f, 1f, 2.8f);
            m.GetComponent<Renderer>().sharedMaterial = debrisDark;
            return m.transform;
        }

        // ---------------- the Elder's worms eat whoever is in the way ----------------

        /// <summary>The nearest running villager within <paramref name="radius"/> of a point (not one already being eaten).</summary>
        public Transform VillagerNear(Vector3 p, float radius)
        {
            Transform best = null; float bestD = radius;
            foreach (var v in villagers)
            {
                if (v == null || hunting.Contains(v)) continue;
                float d = Flat(v.position - p).magnitude;
                if (d < bestD) { bestD = d; best = v; }
            }
            if (best != null) { hunting.Add(best); threat[best] = p; }   // claimed: no other worm goes for them
            return best;
        }

        /// <summary>A worm that had picked this villager is gone: they're just running again.</summary>
        public void ReleaseVillager(Transform v) { if (v == null) return; hunting.Remove(v); threat.Remove(v); }

        /// <summary>Swallowed on the spot: one bite and they're gone (no dodge, no body).</summary>
        public void DevourNow(Transform v)
        {
            if (v == null) return;
            StartCoroutine(SwallowNow(v));
        }

        IEnumerator SwallowNow(Transform v)
        {
            threat.Remove(v);
            villagers.Remove(v);
            var agent = v.GetComponent<NavMeshAgent>();
            if (agent != null) agent.enabled = false;
            Vector3 at = v.position;
            Audio.AudioDirector.Play(Audio.SfxKind.VoiceE, 0.9f, 1.85f, at);
            StartCoroutine(Worm(at, at + v.forward * 2f, 1f));
            for (float e = 0f; e < 0.5f; e += Time.deltaTime)
            {
                if (v == null) yield break;
                v.position = at + Vector3.up * Mathf.Lerp(0f, 7f, Mathf.Sqrt(e / 0.5f));
                v.Rotate(Time.deltaTime * 420f, Time.deltaTime * 700f, 0f);
                yield return null;
            }
            if (v != null)
            {
                Audio.AudioDirector.Play(Audio.SfxKind.Eat, 1f, 0.5f, v.position);
                SpellVfx.Burst(v.position, 1.2f, new Color(0.55f, 0.08f, 0.06f));
                Destroy(v.gameObject);
            }
            hunting.Remove(v);
            villagersEaten++;
            if (villagersEaten % 3 == 0 && villagers.Count < 12) SpawnVillagers(2);
        }

        // ---------------- the hero is prey too ----------------

        void Hunt()
        {
            var hero = Hero.Current;
            if (hero == null || !hero.IsAlive || elder == null) return;
            float fromElder = Vector3.Distance(Flat(hero.transform.position), Flat(elder.position));
            if (fromElder < 9f && Random.value < 0.6f) return;   // close to her: they mostly go for her
            Vector2 r = Random.insideUnitCircle.normalized * 16f;
            Vector3 from = hero.transform.position + new Vector3(r.x, 0f, r.y);
            from.y = hero.transform.position.y;
            float atk = hero.Stats.Get(Stats.Stat.AttackDamage) + hero.Stats.Get(Stats.Stat.SpellPower) * 6f;
            var m = SandMound.Spawn(from, hero.transform, 5.2f, Mathf.Max(45f, atk * 2.4f));
            m.HuntHero();
            hunters.Add(m);
        }
    }
}
