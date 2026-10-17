using System.Collections.Generic;
using Ashvale.Dungeon;
using UnityEngine;
using UnityEngine.AI;

namespace Ashvale.AI
{
    public enum CreatureKind { None, Rat, Spider, Ghost, Golem, Queen }

    /// <summary>
    /// Low-poly creatures assembled from primitives at spawn (no external models): rat, spider,
    /// ghost, bone golem and the spider queen. The component animates them: legs/tail wiggle while
    /// moving, idle breathing, a lunge on attack and a collapse on death.
    /// </summary>
    public class CreatureVisual : MonoBehaviour
    {
        CreatureKind kind;
        NavMeshAgent agent;
        EnemyAI ai;
        SpiderQueen queen;
        Transform body;
        readonly List<Transform> legsL = new List<Transform>(), legsR = new List<Transform>();
        readonly List<Quaternion> baseL = new List<Quaternion>(), baseR = new List<Quaternion>();
        Quaternion tailBase = Quaternion.identity;
        Transform tail;
        float phase, lunge;
        bool dead;
        Vector3 bodyBase;
        Vector3 prev;

        public static CreatureVisual Build(CreatureKind kind, Transform parent, Color tint, float scale)
        {
            var root = new GameObject("Visual");
            root.transform.SetParent(parent, false);
            root.transform.localScale = Vector3.one * scale;
            var v = root.AddComponent<CreatureVisual>();
            v.kind = kind;
            var model = Resources.Load<GameObject>("Creatures/" + kind);
            if (model != null && v.BuildFromModel(model, tint)) return v;
            switch (kind)
            {
                case CreatureKind.Rat: v.BuildRat(tint); break;
                case CreatureKind.Spider: v.BuildSpider(tint, 1f); break;
                case CreatureKind.Queen: v.BuildSpider(tint, 1f); v.BuildCrown(); break;
                case CreatureKind.Ghost: v.BuildGhost(tint); break;
                case CreatureKind.Golem: v.BuildGolem(tint); break;
            }
            return v;
        }

        static GameObject P(PrimitiveType t, string n, Transform p, Vector3 pos, Vector3 s, Color c) => PropFactory.Primitive(t, n, p, pos, s, c);

        /// <summary>Use an authored model (Blender FBX): parts are found by name (Body, Leg_L0.., Leg_R0.., Tail).</summary>
        bool BuildFromModel(GameObject model, Color tint)
        {
            var inst = Instantiate(model, transform);
            inst.name = "Model";
            inst.transform.localPosition = Vector3.zero; inst.transform.localRotation = Quaternion.identity; inst.transform.localScale = Vector3.one;
            body = Find(inst.transform, "Body");
            if (body == null) { Destroy(inst); return false; }
            for (int i = 0; i < 6; i++)
            {
                var l = Find(inst.transform, "Leg_L" + i); if (l != null) legsL.Add(l);
                var r = Find(inst.transform, "Leg_R" + i); if (r != null) legsR.Add(r);
            }
            tail = Find(inst.transform, "Tail");
            bodyBase = body.localPosition;
            var block = new MaterialPropertyBlock();
            // the FBX colours import lighter than authored (linear -> sRGB); the enemy's colour darkens the hide, details stay as authored.
            // Only material slots named as hide (Fur/Chitin/Stone/Ecto/Hide) are tinted; Eye/Fang/Mark/Pink/Shadow keep their colours.
            var hide = Color.Lerp(tint, new Color(Mathf.Sqrt(tint.r), Mathf.Sqrt(tint.g), Mathf.Sqrt(tint.b), 1f), 0.5f); hide.a = 1f;
            var ghostMat = kind == CreatureKind.Ghost ? Resources.Load<Material>("Materials/Ghost") : null;
            foreach (var rend in inst.GetComponentsInChildren<Renderer>())
            {
                rend.shadowCastingMode = kind == CreatureKind.Ghost ? UnityEngine.Rendering.ShadowCastingMode.Off : UnityEngine.Rendering.ShadowCastingMode.On;
                var mats = rend.sharedMaterials;
                bool swapped = false;
                for (int mi = 0; mi < mats.Length; mi++)
                {
                    if (mats[mi] == null) continue;
                    if (!IsHideMaterial(mats[mi].name)) continue;
                    if (ghostMat != null) { mats[mi] = ghostMat; swapped = true; continue; }
                    rend.GetPropertyBlock(block, mi); block.SetColor("_BaseColor", hide); rend.SetPropertyBlock(block, mi);
                }
                if (swapped) rend.sharedMaterials = mats;
            }
            return true;
        }

        static bool IsHideMaterial(string n)
        {
            n = n.Replace(" (Instance)", "");
            return n.StartsWith("Fur") || n.StartsWith("Chitin") || n.StartsWith("Stone") || n.StartsWith("Ecto") || n.StartsWith("Hide") || n.StartsWith("Pivot");
        }

        static Transform Find(Transform t, string name)
        {
            if (t.name == name) return t;
            foreach (Transform c in t) { var f = Find(c, name); if (f != null) return f; }
            return null;
        }

        void BuildRat(Color c)
        {
            var fur = c; var dark = c * 0.6f; dark.a = 1f; var pink = new Color(0.9f, 0.6f, 0.6f);
            body = P(PrimitiveType.Capsule, "Body", transform, new Vector3(0f, 0.45f, 0f), new Vector3(0.7f, 0.55f, 0.7f), fur).transform;
            body.localRotation = Quaternion.Euler(90f, 0f, 0f);
            body.localScale = new Vector3(0.7f, 0.65f, 0.6f);
            var head = P(PrimitiveType.Sphere, "Head", transform, new Vector3(0f, 0.5f, 0.75f), new Vector3(0.5f, 0.45f, 0.55f), fur).transform;
            P(PrimitiveType.Sphere, "Nose", head, new Vector3(0f, -0.1f, 0.5f), new Vector3(0.18f, 0.18f, 0.18f), pink);
            P(PrimitiveType.Sphere, "Ear L", head, new Vector3(-0.35f, 0.45f, -0.1f), new Vector3(0.45f, 0.45f, 0.15f), pink);
            P(PrimitiveType.Sphere, "Ear R", head, new Vector3(0.35f, 0.45f, -0.1f), new Vector3(0.45f, 0.45f, 0.15f), pink);
            P(PrimitiveType.Sphere, "Eye L", head, new Vector3(-0.22f, 0.2f, 0.4f), new Vector3(0.12f, 0.12f, 0.12f), Color.black);
            P(PrimitiveType.Sphere, "Eye R", head, new Vector3(0.22f, 0.2f, 0.4f), new Vector3(0.12f, 0.12f, 0.12f), Color.black);
            tail = P(PrimitiveType.Capsule, "Tail", transform, new Vector3(0f, 0.3f, -0.6f), new Vector3(0.08f, 0.45f, 0.08f), pink).transform;
            tail.localRotation = Quaternion.Euler(100f, 0f, 0f);
            for (int i = 0; i < 2; i++)
            {
                float z = i == 0 ? 0.3f : -0.3f;
                legsL.Add(P(PrimitiveType.Capsule, "Leg", transform, new Vector3(-0.25f, 0.15f, z), new Vector3(0.12f, 0.15f, 0.12f), dark).transform);
                legsR.Add(P(PrimitiveType.Capsule, "Leg", transform, new Vector3(0.25f, 0.15f, z), new Vector3(0.12f, 0.15f, 0.12f), dark).transform);
            }
            bodyBase = body.localPosition;
        }

        void BuildSpider(Color c, float k)
        {
            var dark = c * 0.7f; dark.a = 1f;
            body = P(PrimitiveType.Sphere, "Body", transform, new Vector3(0f, 0.55f, -0.15f), new Vector3(0.9f, 0.7f, 1.1f), c).transform;
            var head = P(PrimitiveType.Sphere, "Head", transform, new Vector3(0f, 0.5f, 0.55f), new Vector3(0.55f, 0.45f, 0.55f), dark).transform;
            for (int i = 0; i < 4; i++)
            {
                float x = (i % 2 == 0 ? -1f : 1f) * (0.12f + (i / 2) * 0.1f);
                P(PrimitiveType.Sphere, "Eye", head, new Vector3(x, 0.2f + (i / 2) * 0.12f, 0.42f), Vector3.one * 0.12f, new Color(0.9f, 0.15f, 0.1f));
            }
            P(PrimitiveType.Capsule, "Fang L", head, new Vector3(-0.15f, -0.3f, 0.35f), new Vector3(0.1f, 0.18f, 0.1f), new Color(0.9f, 0.9f, 0.8f));
            P(PrimitiveType.Capsule, "Fang R", head, new Vector3(0.15f, -0.3f, 0.35f), new Vector3(0.1f, 0.18f, 0.1f), new Color(0.9f, 0.9f, 0.8f));
            for (int i = 0; i < 4; i++)
            {
                float z = 0.45f - i * 0.3f;
                float ang = 30f + i * 15f;
                var l = P(PrimitiveType.Capsule, "Leg", transform, new Vector3(-0.55f, 0.45f, z), new Vector3(0.09f, 0.55f, 0.09f), dark).transform;
                l.localRotation = Quaternion.Euler(0f, 0f, 60f + ang * 0.2f); legsL.Add(l);
                var r = P(PrimitiveType.Capsule, "Leg", transform, new Vector3(0.55f, 0.45f, z), new Vector3(0.09f, 0.55f, 0.09f), dark).transform;
                r.localRotation = Quaternion.Euler(0f, 0f, -60f - ang * 0.2f); legsR.Add(r);
            }
            bodyBase = body.localPosition;
        }

        void BuildCrown()
        {
            // the queen: a pale abdomen marking and a row of spikes
            for (int i = 0; i < 5; i++)
                P(PrimitiveType.Cube, "Spike", body, new Vector3(-0.3f + i * 0.15f, 0.45f, -0.1f + (i % 2) * 0.1f), new Vector3(0.08f, 0.35f, 0.08f), new Color(0.85f, 0.75f, 0.6f));
            P(PrimitiveType.Sphere, "Mark", body, new Vector3(0f, 0.35f, -0.2f), new Vector3(0.5f, 0.2f, 0.6f), new Color(0.75f, 0.2f, 0.25f));
        }

        void BuildGhost(Color c)
        {
            var wisp = new Color(c.r, c.g, c.b, 1f);
            body = P(PrimitiveType.Capsule, "Body", transform, new Vector3(0f, 1.0f, 0f), new Vector3(0.8f, 0.7f, 0.8f), wisp).transform;
            P(PrimitiveType.Sphere, "Head", body, new Vector3(0f, 0.55f, 0f), new Vector3(0.85f, 0.55f, 0.85f), wisp);
            P(PrimitiveType.Sphere, "Eye L", body, new Vector3(-0.18f, 0.6f, 0.4f), new Vector3(0.15f, 0.2f, 0.1f), new Color(0.05f, 0.1f, 0.2f));
            P(PrimitiveType.Sphere, "Eye R", body, new Vector3(0.18f, 0.6f, 0.4f), new Vector3(0.15f, 0.2f, 0.1f), new Color(0.05f, 0.1f, 0.2f));
            for (int i = 0; i < 3; i++)
                tail = P(PrimitiveType.Sphere, "Wisp", body, new Vector3((i - 1) * 0.3f, -0.55f, 0f), new Vector3(0.4f, 0.45f, 0.4f), wisp).transform;
            var mat = Resources.Load<Material>("Materials/Ghost");
            foreach (var r in GetComponentsInChildren<Renderer>()) { r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; if (mat != null) r.sharedMaterial = mat; }
            bodyBase = body.localPosition;
        }

        void BuildGolem(Color c)
        {
            var bone = c; var dark = c * 0.55f; dark.a = 1f;
            P(PrimitiveType.Cube, "Hips", transform, new Vector3(0f, 0.9f, 0f), new Vector3(0.9f, 0.4f, 0.6f), dark);
            body = P(PrimitiveType.Cube, "Chest", transform, new Vector3(0f, 1.55f, 0f), new Vector3(1.3f, 0.9f, 0.8f), bone).transform;
            for (int i = 0; i < 4; i++) P(PrimitiveType.Cube, "Rib", body, new Vector3(0f, 0.3f - i * 0.2f, 0.42f), new Vector3(1.1f - i * 0.1f, 0.06f, 0.08f), dark);
            var head = P(PrimitiveType.Cube, "Skull", transform, new Vector3(0f, 2.25f, 0.1f), new Vector3(0.55f, 0.5f, 0.55f), bone).transform;
            P(PrimitiveType.Cube, "Eye L", head, new Vector3(-0.2f, 0.05f, 0.5f), new Vector3(0.18f, 0.18f, 0.1f), new Color(0.3f, 0.9f, 0.5f));
            P(PrimitiveType.Cube, "Eye R", head, new Vector3(0.2f, 0.05f, 0.5f), new Vector3(0.18f, 0.18f, 0.1f), new Color(0.3f, 0.9f, 0.5f));
            P(PrimitiveType.Cube, "Shoulder L", transform, new Vector3(-0.9f, 1.9f, 0f), new Vector3(0.55f, 0.5f, 0.6f), bone);
            P(PrimitiveType.Cube, "Shoulder R", transform, new Vector3(0.9f, 1.9f, 0f), new Vector3(0.55f, 0.5f, 0.6f), bone);
            legsL.Add(P(PrimitiveType.Cube, "Arm L", transform, new Vector3(-0.95f, 1.1f, 0.05f), new Vector3(0.35f, 1.3f, 0.35f), dark).transform);
            legsR.Add(P(PrimitiveType.Cube, "Arm R", transform, new Vector3(0.95f, 1.1f, 0.05f), new Vector3(0.35f, 1.3f, 0.35f), dark).transform);
            legsR.Add(P(PrimitiveType.Cube, "Leg L", transform, new Vector3(-0.3f, 0.35f, 0f), new Vector3(0.4f, 0.7f, 0.4f), dark).transform);
            legsL.Add(P(PrimitiveType.Cube, "Leg R", transform, new Vector3(0.3f, 0.35f, 0f), new Vector3(0.4f, 0.7f, 0.4f), dark).transform);
            bodyBase = body.localPosition;
        }

        void Awake()
        {
            agent = GetComponentInParent<NavMeshAgent>();
            ai = GetComponentInParent<EnemyAI>();
            queen = GetComponentInParent<SpiderQueen>();
            prev = transform.position;
            phase = Random.value * 10f;
        }

        void Start()
        {
            baseL.Clear(); baseR.Clear();
            foreach (var l in legsL) baseL.Add(l != null ? l.localRotation : Quaternion.identity);
            foreach (var l in legsR) baseR.Add(l != null ? l.localRotation : Quaternion.identity);
            if (tail != null) tailBase = tail.localRotation;
        }

        void OnEnable()
        {
            if (ai != null) { ai.WindUpStarted += OnWindUp; ai.Damageable.Died += OnDied; }
            else if (queen != null) queen.Damageable.Died += OnDied;
        }

        void OnDisable()
        {
            if (ai != null) { ai.WindUpStarted -= OnWindUp; ai.Damageable.Died -= OnDied; }
            else if (queen != null) queen.Damageable.Died -= OnDied;
        }

        void OnWindUp() => lunge = 1f;

        void OnDied()
        {
            dead = true;
            // collapse: legs splay, body sinks
            foreach (var l in legsL) if (l != null) l.localRotation = Quaternion.Euler(0f, 0f, 85f);
            foreach (var l in legsR) if (l != null) l.localRotation = Quaternion.Euler(0f, 0f, -85f);
            if (body != null) body.localPosition = bodyBase + Vector3.down * 0.25f;
            if (kind == CreatureKind.Golem) transform.localRotation = Quaternion.Euler(80f, 0f, 0f);
        }

        bool queenHooked;

        void Update()
        {
            if (dead || body == null) return;
            if (!queenHooked && ai == null)
            {
                queen = GetComponentInParent<SpiderQueen>();
                if (queen != null) { queen.Damageable.Died += OnDied; queenHooked = true; }
            }
            float speed = agent != null && agent.enabled && agent.isOnNavMesh ? agent.velocity.magnitude : (transform.position - prev).magnitude / Mathf.Max(Time.deltaTime, 0.0001f);
            prev = transform.position;
            float stride = Mathf.Clamp01(speed / 3f);
            phase += Time.deltaTime * (4f + speed * 3f);
            float sw = Mathf.Sin(phase) * stride;
            for (int i = 0; i < legsL.Count && i < baseL.Count; i++) if (legsL[i] != null) legsL[i].localRotation = Quaternion.AngleAxis(sw * 22f * (i % 2 == 0 ? 1f : -1f), Vector3.right) * baseL[i];
            for (int i = 0; i < legsR.Count && i < baseR.Count; i++) if (legsR[i] != null) legsR[i].localRotation = Quaternion.AngleAxis(-sw * 22f * (i % 2 == 0 ? 1f : -1f), Vector3.right) * baseR[i];
            if (tail != null && kind == CreatureKind.Rat) tail.localRotation = tailBase * Quaternion.Euler(0f, Mathf.Sin(phase * 1.3f) * 25f, 0f);
            float bob = kind == CreatureKind.Ghost ? Mathf.Sin(phase * 0.6f) * 0.15f : Mathf.Abs(Mathf.Sin(phase)) * 0.06f * stride + Mathf.Sin(phase * 0.5f) * 0.02f;
            lunge = Mathf.MoveTowards(lunge, 0f, Time.deltaTime * 3f);
            body.localPosition = bodyBase + Vector3.up * bob + Vector3.forward * (lunge * 0.25f);
            if (kind == CreatureKind.Ghost) transform.localRotation = Quaternion.Euler(0f, Mathf.Sin(phase * 0.4f) * 8f, Mathf.Sin(phase * 0.7f) * 5f);
        }
    }
}
