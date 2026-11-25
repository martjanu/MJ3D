using System.Collections.Generic;
using Ashvale.Dungeon;
using UnityEngine;
using UnityEngine.AI;

namespace Ashvale.AI
{
    public enum CreatureKind { None, Rat, Spider, Ghost, Golem, Queen, Scorpion, Snake, Jackal, Scarab, Vulture, RagMan, Centipede, BlindFish, Bat }   // append only (saved in enemy assets)

    /// <summary>
    /// Creatures: an authored model from Resources/Creatures when there is one, else assembled from primitives at
    /// spawn. The component animates them in code: legs/tail wiggle while moving, idle breathing, a rear-back while
    /// the attack winds up and a lunge on the strike, a flinch when hit, and a fall on death that suits the kind.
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
        readonly List<Vector3> footL = new List<Vector3>(), footR = new List<Vector3>();   // the legs' rest positions (for the lift)
        // a model's lower legs (the "Knee" child the importer cuts off each leg, see CreatureKneeSplitter), the axis each
        // bends about (foot back and up), and its rest turn; null where a leg has no knee
        readonly List<Transform> kneeL = new List<Transform>(), kneeR = new List<Transform>();
        readonly List<Vector3> kneeAxisL = new List<Vector3>(), kneeAxisR = new List<Vector3>();
        readonly List<Quaternion> kneeBaseL = new List<Quaternion>(), kneeBaseR = new List<Quaternion>();
        readonly List<Quaternion> kneeFromL = new List<Quaternion>(), kneeFromR = new List<Quaternion>();
        // a rigged snake's bone chain (Spine_1.. from the neck base to the tail tip, Neck_1.. up to the head): a wave
        // runs down the body as it goes, each bone turning about the creature's up axis
        readonly List<Transform> spine = new List<Transform>(), neck = new List<Transform>();
        readonly List<Quaternion> spineBase = new List<Quaternion>(), neckBase = new List<Quaternion>();
        readonly List<Vector3> spineAxis = new List<Vector3>(), neckAxis = new List<Vector3>();
        float slither;
        Quaternion tailBase = Quaternion.identity;
        Transform tail;
        float phase, lunge, bark;
        /// <summary>A bark: the head and chest jerk up and forward, twice (a hound baying at him did it stock-still: the
        /// user, 2026-11-16, "the dogs do no barking animation when they bark").</summary>
        public void Bark() { bark = 1f; }

        // ---- the Model Viewer (editor tool, Ashvale > Model Viewer) drives a creature with no AI ----
        /// <summary>Stand-in speed for the walk cycle (m/s); below 0 the real movement is used.</summary>
        [System.NonSerialized] public float PreviewSpeed = -1f;
        /// <summary>The attack: the rear-back, then the lunge, as a wind-up and a strike would.</summary>
        public void PreviewAttack() { if (!dead) StartCoroutine(PreviewAttackRun()); }
        System.Collections.IEnumerator PreviewAttackRun() { OnWindUp(); yield return new WaitForSeconds(RearTime + 0.1f); OnStruck(); }
        /// <summary>A flinch, as from a hit.</summary>
        public void PreviewHit() { if (!dead) flinch = 1f; }
        /// <summary>The kind's own fall.</summary>
        public void PreviewDie() => OnDied();
        bool dead;
        Vector3 bodyBase;
        Vector3 prev;

        public static CreatureVisual Build(CreatureKind kind, Transform parent, Color tint, float scale, string modelName = null)
        {
            var root = new GameObject("Visual");
            root.transform.SetParent(parent, false);
            root.transform.localScale = Vector3.one * scale;
            var v = root.AddComponent<CreatureVisual>();
            v.kind = kind;
            var model = Resources.Load<GameObject>("Creatures/" + (string.IsNullOrEmpty(modelName) ? kind.ToString() : modelName));
            if (model != null && v.BuildFromModel(model, tint)) return v;
            switch (kind)
            {
                case CreatureKind.Rat: v.BuildRat(tint); break;
                case CreatureKind.Spider: v.BuildSpider(tint, 1f); break;
                case CreatureKind.Queen: v.BuildSpider(tint, 1f); v.BuildCrown(); break;
                case CreatureKind.Ghost: v.BuildGhost(tint); break;
                case CreatureKind.RagMan: v.BuildRagMan(tint); break;
                case CreatureKind.Golem: v.BuildGolem(tint); break;
                case CreatureKind.Scorpion: v.BuildScorpion(tint); break;
                case CreatureKind.Snake: v.BuildSnake(tint); break;
                case CreatureKind.Jackal: v.BuildJackal(tint); break;
                case CreatureKind.Scarab: v.BuildScarab(tint); break;
                case CreatureKind.Vulture: v.BuildVulture(tint); break;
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
            fromModel = true;
            for (int i = 0; i < 6; i++)
            {
                var l = Find(inst.transform, "Leg_L" + i); if (l != null) legsL.Add(l);
                var r = Find(inst.transform, "Leg_R" + i); if (r != null) legsR.Add(r);
            }
            tail = Find(inst.transform, "Tail");
            for (int i = 1; i <= 24; i++) { var b = Find(inst.transform, "Spine_" + i); if (b == null) break; spine.Add(b); }
            for (int i = 1; i <= 8; i++) { var b = Find(inst.transform, "Neck_" + i); if (b == null) break; neck.Add(b); }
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
            if (n.StartsWith("C4_")) n = n.Substring(3);
            return n.StartsWith("Fur") || n.StartsWith("Chitin") || n.StartsWith("Stone") || n.StartsWith("Ecto") || n.StartsWith("Hide") || n.StartsWith("Pivot");
        }

        /// <summary>The part called <paramref name="name"/>, or Blender's numbered copy of it ("Body.006": several creatures
        /// built in one .blend export their parts with a suffix).</summary>
        static Transform Find(Transform t, string name)
        {
            if (IsPart(t.name, name)) return t;
            foreach (Transform c in t) { var f = Find(c, name); if (f != null) return f; }
            return null;
        }

        public static bool IsPart(string have, string name)
        {
            if (have == name) return true;
            if (have.Length <= name.Length + 1 || !have.StartsWith(name) || have[name.Length] != '.') return false;
            for (int i = name.Length + 1; i < have.Length; i++) if (!char.IsDigit(have[i])) return false;
            return true;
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

        /// <summary>
        /// The Rag Man (Chapter IV): a scarecrow of the galleon — a spar for a spine with a yard across it for arms,
        /// torn sailcloth hung over it, a rope belt, a stitched sack for a head with two dull button eyes, straw
        /// sticking out of the cuffs. No legs: it doesn't walk so much as get nearer.
        /// </summary>
        void BuildRagMan(Color c)
        {
            var cloth = c; cloth.a = 1f;
            var dark = new Color(c.r * 0.55f, c.g * 0.55f, c.b * 0.55f, 1f);
            var wood = new Color(0.22f, 0.15f, 0.1f);
            var sack = new Color(0.52f, 0.43f, 0.3f);
            var straw = new Color(0.62f, 0.52f, 0.28f);
            var rope = new Color(0.45f, 0.38f, 0.25f);
            P(PrimitiveType.Cylinder, "Spar", transform, new Vector3(0f, 1.15f, 0f), new Vector3(0.11f, 1.15f, 0.11f), wood);
            body = new GameObject("Body").transform; body.SetParent(transform, false); body.localPosition = new Vector3(0f, 1.55f, 0f);
            var yard = P(PrimitiveType.Cylinder, "Yard", body, new Vector3(0f, 0.32f, 0f), new Vector3(0.08f, 0.85f, 0.08f), wood);
            yard.transform.localRotation = Quaternion.Euler(0f, 0f, 90f);
            P(PrimitiveType.Cube, "Coat", body, new Vector3(0f, -0.05f, 0f), new Vector3(0.7f, 0.95f, 0.32f), cloth);
            // rags hanging from the yard and the coat's hem, each at its own angle
            for (int i = 0; i < 9; i++)
            {
                float x = -0.8f + i * 0.2f;
                bool arm = Mathf.Abs(x) > 0.36f;
                var rag = P(PrimitiveType.Cube, "Rag", body, new Vector3(x, arm ? 0.08f : -0.62f, (i % 2) * 0.06f - 0.03f), new Vector3(0.17f, arm ? 0.5f : 0.45f + (i % 3) * 0.12f, 0.03f), i % 3 == 0 ? dark : cloth);
                rag.transform.localRotation = Quaternion.Euler((i % 2) * 8f - 4f, 0f, ((i * 37) % 21) - 10f);
                if (arm) tailParts.Add(rag.transform);
            }
            P(PrimitiveType.Cylinder, "Belt", body, new Vector3(0f, -0.38f, 0f), new Vector3(0.74f, 0.04f, 0.36f), rope);
            for (int s = -1; s <= 1; s += 2)
                for (int k = 0; k < 3; k++)
                {
                    var tuft = P(PrimitiveType.Cylinder, "Straw", body, new Vector3(s * (0.92f + k * 0.02f), 0.3f - k * 0.04f, k * 0.04f - 0.04f), new Vector3(0.025f, 0.12f, 0.025f), straw);
                    tuft.transform.localRotation = Quaternion.Euler(k * 20f - 20f, 0f, s * (70f + k * 12f));
                }
            var head = P(PrimitiveType.Sphere, "Sack", body, new Vector3(0f, 0.78f, 0.02f), new Vector3(0.5f, 0.56f, 0.48f), sack).transform;
            head.localRotation = Quaternion.Euler(0f, 0f, 14f);   // lolling to one side
            P(PrimitiveType.Cylinder, "Neck Rope", body, new Vector3(0f, 0.5f, 0f), new Vector3(0.26f, 0.04f, 0.26f), rope);
            P(PrimitiveType.Cylinder, "Eye L", head, new Vector3(-0.17f, 0.08f, 0.47f), new Vector3(0.2f, 0.03f, 0.2f), new Color(0.04f, 0.04f, 0.05f)).transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            P(PrimitiveType.Cylinder, "Eye R", head, new Vector3(0.17f, 0.1f, 0.47f), new Vector3(0.2f, 0.03f, 0.2f), new Color(0.04f, 0.04f, 0.05f)).transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            for (int k = 0; k < 6; k++)   // a stitched mouth
                P(PrimitiveType.Cube, "Stitch", head, new Vector3(-0.2f + k * 0.08f, -0.2f, 0.46f), new Vector3(0.02f, 0.1f, 0.02f), new Color(0.12f, 0.08f, 0.06f));
            P(PrimitiveType.Cube, "Seam", head, new Vector3(0f, -0.2f, 0.47f), new Vector3(0.44f, 0.015f, 0.01f), new Color(0.12f, 0.08f, 0.06f));
            bodyBase = body.localPosition;
        }
        readonly List<Transform> tailParts = new List<Transform>();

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

        // ---------------- desert creatures (Chapter II) ----------------

        void BuildScorpion(Color c)
        {
            var dark = c * 0.6f; dark.a = 1f; var sting = new Color(0.25f, 0.12f, 0.08f);
            body = P(PrimitiveType.Sphere, "Body", transform, new Vector3(0f, 0.35f, 0f), new Vector3(0.8f, 0.35f, 1.1f), c).transform;
            P(PrimitiveType.Sphere, "Head", body, new Vector3(0f, 0.05f, 0.55f), new Vector3(0.7f, 0.7f, 0.5f), dark);
            for (int i = 0; i < 2; i++) P(PrimitiveType.Sphere, "Eye", body, new Vector3(i == 0 ? -0.12f : 0.12f, 0.35f, 0.62f), Vector3.one * 0.12f, new Color(0.95f, 0.3f, 0.1f));
            // pincers
            foreach (float sx in new[] { -1f, 1f })
            {
                var arm = P(PrimitiveType.Capsule, "Arm", transform, new Vector3(sx * 0.45f, 0.35f, 0.65f), new Vector3(0.12f, 0.3f, 0.12f), dark).transform;
                arm.localRotation = Quaternion.Euler(70f, sx * 30f, 0f);
                P(PrimitiveType.Sphere, "Claw", transform, new Vector3(sx * 0.55f, 0.35f, 1.0f), new Vector3(0.28f, 0.16f, 0.35f), c);
            }
            // segmented tail curling over the back
            Transform prevSeg = transform;
            tail = P(PrimitiveType.Sphere, "Tail", transform, new Vector3(0f, 0.45f, -0.55f), Vector3.one * 0.26f, c).transform;
            for (int i = 1; i < 5; i++)
                P(PrimitiveType.Sphere, "Seg", tail, new Vector3(0f, 0.9f * i, -0.6f * (i < 3 ? 1f : 3f - i)), Vector3.one * (1f - i * 0.08f), i == 4 ? sting : c);
            for (int i = 0; i < 4; i++)
            {
                float z = 0.3f - i * 0.22f;
                var l = P(PrimitiveType.Capsule, "Leg", transform, new Vector3(-0.42f, 0.2f, z), new Vector3(0.06f, 0.3f, 0.06f), dark).transform;
                l.localRotation = Quaternion.Euler(0f, 0f, 65f); legsL.Add(l);
                var r = P(PrimitiveType.Capsule, "Leg", transform, new Vector3(0.42f, 0.2f, z), new Vector3(0.06f, 0.3f, 0.06f), dark).transform;
                r.localRotation = Quaternion.Euler(0f, 0f, -65f); legsR.Add(r);
            }
            bodyBase = body.localPosition;
        }

        void BuildSnake(Color c)
        {
            var belly = Color.Lerp(c, new Color(0.9f, 0.85f, 0.6f), 0.5f);
            body = P(PrimitiveType.Sphere, "Body", transform, new Vector3(0f, 0.25f, 0f), new Vector3(0.45f, 0.35f, 0.45f), c).transform;
            var head = P(PrimitiveType.Sphere, "Head", transform, new Vector3(0f, 0.75f, 0.35f), new Vector3(0.38f, 0.26f, 0.5f), c).transform;
            P(PrimitiveType.Sphere, "Hood", head, new Vector3(0f, -0.3f, -0.5f), new Vector3(1.9f, 1.4f, 0.4f), belly);
            for (int i = 0; i < 2; i++) P(PrimitiveType.Sphere, "Eye", head, new Vector3(i == 0 ? -0.3f : 0.3f, 0.3f, 0.3f), Vector3.one * 0.22f, new Color(0.95f, 0.85f, 0.1f));
            P(PrimitiveType.Capsule, "Neck", transform, new Vector3(0f, 0.45f, 0.22f), new Vector3(0.24f, 0.3f, 0.24f), c);
            // coils trail behind as a tail chain
            tail = new GameObject("Tail").transform; tail.SetParent(transform, false); tail.localPosition = new Vector3(0f, 0.15f, -0.2f);
            for (int i = 0; i < 7; i++)
                P(PrimitiveType.Sphere, "Coil", tail, new Vector3(Mathf.Sin(i * 0.9f) * 0.35f, 0f, -i * 0.28f), Vector3.one * (0.34f - i * 0.03f), i % 2 == 0 ? c : belly);
            bodyBase = body.localPosition;
        }

        void BuildJackal(Color c)
        {
            var dark = c * 0.65f; dark.a = 1f;
            body = P(PrimitiveType.Capsule, "Body", transform, new Vector3(0f, 0.7f, 0f), new Vector3(0.45f, 0.5f, 0.45f), c).transform;
            body.localRotation = Quaternion.Euler(90f, 0f, 0f);
            var head = P(PrimitiveType.Sphere, "Head", transform, new Vector3(0f, 0.95f, 0.55f), new Vector3(0.36f, 0.34f, 0.42f), c).transform;
            P(PrimitiveType.Capsule, "Snout", head, new Vector3(0f, -0.15f, 0.6f), new Vector3(0.45f, 0.45f, 0.45f), dark).transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            P(PrimitiveType.Cube, "Ear L", head, new Vector3(-0.28f, 0.6f, -0.1f), new Vector3(0.18f, 0.5f, 0.1f), dark);
            P(PrimitiveType.Cube, "Ear R", head, new Vector3(0.28f, 0.6f, -0.1f), new Vector3(0.18f, 0.5f, 0.1f), dark);
            for (int i = 0; i < 2; i++) P(PrimitiveType.Sphere, "Eye", head, new Vector3(i == 0 ? -0.2f : 0.2f, 0.12f, 0.42f), Vector3.one * 0.12f, new Color(0.95f, 0.75f, 0.2f));
            tail = P(PrimitiveType.Capsule, "Tail", transform, new Vector3(0f, 0.7f, -0.55f), new Vector3(0.12f, 0.3f, 0.12f), dark).transform;
            tail.localRotation = Quaternion.Euler(130f, 0f, 0f);
            for (int i = 0; i < 2; i++)
            {
                float z = i == 0 ? 0.32f : -0.32f;
                legsL.Add(P(PrimitiveType.Capsule, "Leg", transform, new Vector3(-0.16f, 0.3f, z), new Vector3(0.11f, 0.3f, 0.11f), dark).transform);
                legsR.Add(P(PrimitiveType.Capsule, "Leg", transform, new Vector3(0.16f, 0.3f, z), new Vector3(0.11f, 0.3f, 0.11f), dark).transform);
            }
            bodyBase = body.localPosition;
        }

        void BuildScarab(Color c)
        {
            var shell = c; var dark = c * 0.5f; dark.a = 1f;
            body = P(PrimitiveType.Sphere, "Body", transform, new Vector3(0f, 0.3f, 0f), new Vector3(0.7f, 0.4f, 0.9f), shell).transform;
            P(PrimitiveType.Cube, "Seam", body, new Vector3(0f, 0.45f, -0.05f), new Vector3(0.04f, 0.1f, 0.9f), dark);
            P(PrimitiveType.Sphere, "Head", transform, new Vector3(0f, 0.25f, 0.45f), new Vector3(0.4f, 0.25f, 0.3f), dark);
            P(PrimitiveType.Cube, "Horn", transform, new Vector3(0f, 0.38f, 0.62f), new Vector3(0.08f, 0.25f, 0.08f), dark).transform.localRotation = Quaternion.Euler(-30f, 0f, 0f);
            for (int i = 0; i < 3; i++)
            {
                float z = 0.2f - i * 0.2f;
                var l = P(PrimitiveType.Capsule, "Leg", transform, new Vector3(-0.38f, 0.15f, z), new Vector3(0.05f, 0.2f, 0.05f), dark).transform; l.localRotation = Quaternion.Euler(0f, 0f, 60f); legsL.Add(l);
                var r = P(PrimitiveType.Capsule, "Leg", transform, new Vector3(0.38f, 0.15f, z), new Vector3(0.05f, 0.2f, 0.05f), dark).transform; r.localRotation = Quaternion.Euler(0f, 0f, -60f); legsR.Add(r);
            }
            bodyBase = body.localPosition;
        }

        void BuildVulture(Color c)
        {
            var dark = c * 0.55f; dark.a = 1f; var skin = new Color(0.85f, 0.55f, 0.5f);
            body = P(PrimitiveType.Sphere, "Body", transform, new Vector3(0f, 1.6f, 0f), new Vector3(0.6f, 0.55f, 0.9f), dark).transform;
            var neck = P(PrimitiveType.Capsule, "Neck", body, new Vector3(0f, 0.35f, 0.55f), new Vector3(0.25f, 0.4f, 0.25f), skin).transform;
            neck.localRotation = Quaternion.Euler(50f, 0f, 0f);
            var head = P(PrimitiveType.Sphere, "Head", body, new Vector3(0f, 0.65f, 0.9f), new Vector3(0.35f, 0.3f, 0.4f), skin).transform;
            P(PrimitiveType.Cube, "Beak", head, new Vector3(0f, -0.2f, 0.55f), new Vector3(0.25f, 0.25f, 0.6f), new Color(0.9f, 0.85f, 0.6f));
            var wl = P(PrimitiveType.Cube, "Wing L", body, new Vector3(-1.1f, 0.1f, -0.1f), new Vector3(1.9f, 0.08f, 0.9f), dark).transform;
            var wr = P(PrimitiveType.Cube, "Wing R", body, new Vector3(1.1f, 0.1f, -0.1f), new Vector3(1.9f, 0.08f, 0.9f), dark).transform;
            legsL.Add(wl); legsR.Add(wr);
            tail = P(PrimitiveType.Cube, "Tail", body, new Vector3(0f, -0.05f, -0.75f), new Vector3(0.6f, 0.06f, 0.5f), dark).transform;
            bodyBase = body.localPosition;
        }

        // ---------------------------------------------------------------- animation

        const float RearTime = 0.35f, FallTime = 0.5f, BounceTime = 0.22f;
        Combat.Damageable hooked;
        bool winding, struckSeen, squashed, fromModel;
        /// <summary>How high a swinging leg rises (the visual's own units: about a hand's height on a wolf).</summary>
        const float LegLift = 0.07f;
        /// <summary>How far a swinging leg's knee bends at the top of its step, and how far it folds in a fall (degrees).</summary>
        const float KneeBend = 40f, KneeFold = 55f;
        bool IsWinged => kind == CreatureKind.Vulture || kind == CreatureKind.Bat;
        float rear, flinch;
        Vector3 restScale;
        Quaternion restRot;

        // the death fall: the visual turns about its middle and lands with that middle at the right height
        float deathT;
        Vector3 fallFromPos, fallCentre, fallCentreTo;
        Quaternion fallFromRot, fallToRot;
        readonly List<Quaternion> legsFromL = new List<Quaternion>(), legsFromR = new List<Quaternion>();
        readonly List<Quaternion> legsToL = new List<Quaternion>(), legsToR = new List<Quaternion>();
        Vector3 bodyFrom, bodyTo;

        void Awake()
        {
            agent = GetComponentInParent<NavMeshAgent>();
            ai = GetComponentInParent<EnemyAI>();
            queen = GetComponentInParent<SpiderQueen>();
            prev = transform.position;
            phase = Random.value * 10f;
            restScale = transform.localScale;
            restRot = transform.localRotation;
        }

        void Start()
        {
            baseL.Clear(); baseR.Clear();
            foreach (var l in legsL) baseL.Add(l != null ? l.localRotation : Quaternion.identity);
            foreach (var l in legsR) baseR.Add(l != null ? l.localRotation : Quaternion.identity);
            footL.Clear(); footR.Clear();
            foreach (var l in legsL) footL.Add(l != null ? l.localPosition : Vector3.zero);
            foreach (var l in legsR) footR.Add(l != null ? l.localPosition : Vector3.zero);
            if (tail != null) tailBase = tail.localRotation;
            FindKnees(legsL, kneeL, kneeAxisL, kneeBaseL);
            FindKnees(legsR, kneeR, kneeAxisR, kneeBaseR);
            ChainSetup(spine, spineBase, spineAxis);
            ChainSetup(neck, neckBase, neckAxis);
        }

        void ChainSetup(List<Transform> bones, List<Quaternion> bases, List<Vector3> axes)
        {
            bases.Clear(); axes.Clear();
            foreach (var b in bones) { bases.Add(b.localRotation); axes.Add(b.InverseTransformDirection(transform.up).normalized); }
        }

        /// <summary>A rigged snake slithers: a wave travels from the neck to the tail tip, bigger while it moves; the neck
        /// sways a little against it so the head stays on its line.</summary>
        void Slither(float stride)
        {
            slither += Time.deltaTime * (1.6f + stride * 4.5f);
            float amp = Mathf.Lerp(5f, 17f, stride) * (1f - 0.6f * Mathf.SmoothStep(0f, 1f, rear));
            for (int i = 0; i < spine.Count; i++)
                spine[i].localRotation = Quaternion.AngleAxis(amp * Mathf.Sin(slither - i * 0.85f), spineAxis[i]) * spineBase[i];
            for (int i = 0; i < neck.Count; i++)
                neck[i].localRotation = Quaternion.AngleAxis(-amp * 0.25f * Mathf.Sin(slither + 0.6f - i * 0.5f), neckAxis[i]) * neckBase[i];
        }

        /// <summary>Each leg's knee, and the axis that swings its foot back and a little up (whatever way the leg hangs:
        /// straight down on a wolf, out to the side on a spider).</summary>
        void FindKnees(List<Transform> legs, List<Transform> knees, List<Vector3> axes, List<Quaternion> bases)
        {
            knees.Clear(); axes.Clear(); bases.Clear();
            foreach (var l in legs)
            {
                var k = l != null && fromModel && !IsWinged ? l.Find("Knee") : null;
                var axis = Vector3.zero;
                if (k != null)
                {
                    var dir = k.localPosition.sqrMagnitude > 1e-6f ? k.localPosition.normalized : Vector3.down;
                    var toward = l.InverseTransformDirection(transform.TransformDirection(new Vector3(0f, 0.3f, -0.7f))).normalized;
                    axis = Vector3.Cross(dir, toward);
                    if (axis.sqrMagnitude < 1e-4f) k = null; else axis.Normalize();
                }
                knees.Add(k); axes.Add(axis); bases.Add(k != null ? k.localRotation : Quaternion.identity);
            }
        }

        static void BendKnee(List<Transform> knees, List<Vector3> axes, List<Quaternion> bases, int i, float degrees)
        {
            if (i < knees.Count && knees[i] != null) knees[i].localRotation = Quaternion.AngleAxis(degrees, axes[i]) * bases[i];
        }

        void OnEnable()
        {
            if (ai != null) { ai.WindUpStarted += OnWindUp; ai.Struck += OnStruck; Hook(ai.Damageable); }
            else if (queen != null) Hook(queen.Damageable);
        }

        void OnDisable()
        {
            if (ai != null) { ai.WindUpStarted -= OnWindUp; ai.Struck -= OnStruck; }
            Hook(null);
        }

        void Hook(Combat.Damageable d)
        {
            if (hooked != null) { hooked.Died -= OnDied; hooked.Damaged -= OnDamaged; }
            hooked = d;
            if (hooked != null) { hooked.Died += OnDied; hooked.Damaged += OnDamaged; }
        }

        void OnWindUp() { winding = true; struckSeen = false; }

        void OnStruck() { winding = false; struckSeen = true; lunge = 1f; }

        void OnDamaged(Combat.DamageResult r, Combat.DamageInfo info)
        {
            if (dead || r.immune || r.killed || r.final <= 0f) return;
            flinch = 1f;
        }

        void OnDied()
        {
            if (dead) return;
            dead = true;
            if (squashed) transform.localScale = restScale;
            BeginFall();
        }

        /// <summary>How each kind goes down: a turn of the whole visual (local axes: +Z forward, +X right) and where
        /// its legs end up. Rats and jackals drop on their side, spiders roll onto their back with the legs curled, the
        /// queen, scorpions and beetles splay flat, the golem topples on its face, the rag man falls back, snakes flop
        /// sideways, vultures drop with the wings spread, ghosts slump into a low wisp.</summary>
        void BeginFall()
        {
            float side = Random.value < 0.5f ? -1f : 1f;
            Quaternion to = restRot;
            float legSplay = 85f;   // a model's legs hang down and out: + folds them under the body; a built leg (a Y-up
                                    // stick) is laid out flat to that angle (as before)
            switch (kind)
            {
                case CreatureKind.Rat: case CreatureKind.Jackal: to = restRot * Quaternion.Euler(0f, 0f, 88f * side); legSplay = 25f; break;
                case CreatureKind.Spider: to = restRot * Quaternion.Euler(0f, 0f, 178f * side); legSplay = 60f; break;
                case CreatureKind.Golem: to = restRot * Quaternion.Euler(84f, 0f, 0f); legSplay = 20f; break;
                case CreatureKind.RagMan: to = restRot * Quaternion.Euler(-80f, 0f, 0f); legSplay = 30f; break;
                case CreatureKind.Snake: to = restRot * Quaternion.Euler(0f, 0f, 80f * side); break;
                case CreatureKind.Vulture: case CreatureKind.Bat: to = restRot * Quaternion.Euler(8f, 0f, 14f * side); legSplay = 0f; break;   // down, wings spread
                case CreatureKind.Centipede: to = restRot * Quaternion.Euler(0f, 0f, 178f * side); legSplay = 60f; break;   // onto its back, legs curling
                case CreatureKind.BlindFish: to = restRot * Quaternion.Euler(0f, 0f, 80f * side); break;   // a flop onto its side
                case CreatureKind.Ghost: break;
                default:   // Queen, Scorpion, Scarab: splay flat (a model's legs hang down and out: a smaller lift lays them flat)
                    to = restRot * Quaternion.Euler(6f, 0f, 0f);
                    if (fromModel) legSplay = 30f;
                    break;
            }
            // the visual's own size, from its meshes in their rest pose (exact, whatever the root is turned to)
            var b = LocalBounds();
            var s = transform.localScale;
            fallCentre = Vector3.Scale(b.center, s);   // the middle, in the visual's own (unscaled) frame
            var size = Vector3.Scale(b.size, s);
            fallFromPos = transform.localPosition;
            fallFromRot = transform.localRotation;
            fallToRot = to;
            var centreFrom = fallFromPos + fallFromRot * fallCentre;
            // once turned, the middle sits half the new height above the ground (a little lower: the bounds are boxy)
            var m = Matrix4x4.Rotate(to);
            float half = 0.5f * (Mathf.Abs(m.m10) * size.x + Mathf.Abs(m.m11) * size.y + Mathf.Abs(m.m12) * size.z);
            fallCentreTo = new Vector3(centreFrom.x, kind == CreatureKind.Ghost ? half * 0.35f : half * 0.88f, centreFrom.z);

            legsFromL.Clear(); legsFromR.Clear(); legsToL.Clear(); legsToR.Clear();
            for (int i = 0; i < legsL.Count; i++) { var l = legsL[i]; legsFromL.Add(l != null ? l.localRotation : Quaternion.identity); legsToL.Add(LegTo(baseL, i, legSplay)); }
            for (int i = 0; i < legsR.Count; i++) { var l = legsR[i]; legsFromR.Add(l != null ? l.localRotation : Quaternion.identity); legsToR.Add(LegTo(baseR, i, -legSplay)); }
            kneeFromL.Clear(); kneeFromR.Clear();
            foreach (var k in kneeL) kneeFromL.Add(k != null ? k.localRotation : Quaternion.identity);
            foreach (var k in kneeR) kneeFromR.Add(k != null ? k.localRotation : Quaternion.identity);
            bodyFrom = body != null ? body.localPosition : Vector3.zero;
            // a built body sinks between its splayed legs; a model's legs hang from the body, so it stays with them
            bodyTo = bodyBase + (!fromModel && (kind == CreatureKind.Queen || kind == CreatureKind.Scorpion || kind == CreatureKind.Scarab) ? Vector3.down * 0.25f : Vector3.zero);
            deathT = 0f;
        }

        Quaternion LegTo(List<Quaternion> bases, int i, float angle) => fromModel && i < bases.Count ? bases[i] * Quaternion.Euler(0f, 0f, angle) : Quaternion.Euler(0f, 0f, angle);

        /// <summary>The bounds of every mesh under the visual, in the visual's local space.</summary>
        Bounds LocalBounds()
        {
            var toLocal = transform.worldToLocalMatrix;
            bool any = false;
            var b = new Bounds();
            var meshes = new List<KeyValuePair<Mesh, Transform>>();
            foreach (var mf in GetComponentsInChildren<MeshFilter>()) meshes.Add(new KeyValuePair<Mesh, Transform>(mf.sharedMesh, mf.transform));
            foreach (var sk in GetComponentsInChildren<SkinnedMeshRenderer>()) meshes.Add(new KeyValuePair<Mesh, Transform>(sk.sharedMesh, sk.transform));   // a rigged snake (bind pose)
            foreach (var kv in meshes)
            {
                if (kv.Key == null) continue;
                var mb = kv.Key.bounds;
                var mat = toLocal * kv.Value.localToWorldMatrix;
                for (int c = 0; c < 8; c++)
                {
                    var corner = mb.center + Vector3.Scale(mb.extents, new Vector3((c & 1) == 0 ? -1f : 1f, (c & 2) == 0 ? -1f : 1f, (c & 4) == 0 ? -1f : 1f));
                    var p = mat.MultiplyPoint3x4(corner);
                    if (!any) { b = new Bounds(p, Vector3.zero); any = true; } else b.Encapsulate(p);
                }
            }
            return any ? b : new Bounds(Vector3.up * 0.5f, Vector3.one);
        }

        void Fall()
        {
            if (deathT >= FallTime + BounceTime) return;
            deathT += Time.deltaTime;
            float t = Mathf.Clamp01(deathT / FallTime);
            float e = t * t;   // gravity: slow to tip, fast to land
            float bounce = deathT > FallTime ? Mathf.Sin(Mathf.Clamp01((deathT - FallTime) / BounceTime) * Mathf.PI) * 0.06f : 0f;
            var rot = Quaternion.Slerp(fallFromRot, fallToRot, e);
            var centreFrom = fallFromPos + fallFromRot * fallCentre;
            var centre = Vector3.Lerp(centreFrom, fallCentreTo, e) + Vector3.up * (bounce * fallCentreTo.y);
            transform.localRotation = rot;
            transform.localPosition = centre - rot * fallCentre;
            if (kind == CreatureKind.Ghost) transform.localScale = new Vector3(restScale.x * (1f + 0.25f * e), restScale.y * Mathf.Lerp(1f, 0.4f, e), restScale.z * (1f + 0.25f * e));
            float le = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(deathT / (FallTime * 0.8f)));
            for (int i = 0; i < legsL.Count; i++) if (legsL[i] != null) legsL[i].localRotation = Quaternion.Slerp(legsFromL[i], legsToL[i], le);
            for (int i = 0; i < legsR.Count; i++) if (legsR[i] != null) legsR[i].localRotation = Quaternion.Slerp(legsFromR[i], legsToR[i], le);
            // the knees fold as it goes down
            for (int i = 0; i < kneeL.Count && i < kneeFromL.Count; i++) if (kneeL[i] != null) kneeL[i].localRotation = Quaternion.Slerp(kneeFromL[i], Quaternion.AngleAxis(KneeFold, kneeAxisL[i]) * kneeBaseL[i], le);
            for (int i = 0; i < kneeR.Count && i < kneeFromR.Count; i++) if (kneeR[i] != null) kneeR[i].localRotation = Quaternion.Slerp(kneeFromR[i], Quaternion.AngleAxis(KneeFold, kneeAxisR[i]) * kneeBaseR[i], le);
            if (body != null) body.localPosition = Vector3.Lerp(bodyFrom, bodyTo, le);
        }

        void Update()
        {
            if (body == null) return;
            if (dead) { Fall(); return; }
            if (hooked == null && ai == null)
            {
                queen = GetComponentInParent<SpiderQueen>();
                if (queen != null) Hook(queen.Damageable);
            }
            float speed = PreviewSpeed >= 0f ? PreviewSpeed
                        : agent != null && agent.enabled && agent.isOnNavMesh ? agent.velocity.magnitude : (transform.position - prev).magnitude / Mathf.Max(Time.deltaTime, 0.0001f);
            prev = transform.position;
            float stride = Mathf.Clamp01(speed / 3f);
            phase += Time.deltaTime * (4f + speed * 3f);
            float sw = Mathf.Sin(phase) * stride;
            // a leg swinging forward is lifted off the ground (rigid legs can't bend, so the whole leg rises), one on the
            // ground stays down: the feet no longer paddle along the floor (2026-11-04)
            float lift = LegLift * stride, cs = Mathf.Cos(phase);
            for (int i = 0; i < legsL.Count && i < baseL.Count; i++) if (legsL[i] != null)
            {
                float sgn = i % 2 == 0 ? 1f : -1f;
                legsL[i].localRotation = Quaternion.AngleAxis(sw * 22f * sgn, Vector3.right) * baseL[i];
                if (i < footL.Count && !IsWinged) legsL[i].localPosition = footL[i] + Vector3.up * Mathf.Max(0f, -cs * sgn) * lift;
                BendKnee(kneeL, kneeAxisL, kneeBaseL, i, Mathf.Max(0f, -cs * sgn) * stride * KneeBend);
            }
            for (int i = 0; i < legsR.Count && i < baseR.Count; i++) if (legsR[i] != null)
            {
                float sgn = i % 2 == 0 ? 1f : -1f;
                legsR[i].localRotation = Quaternion.AngleAxis(-sw * 22f * sgn, Vector3.right) * baseR[i];
                if (i < footR.Count && !IsWinged) legsR[i].localPosition = footR[i] + Vector3.up * Mathf.Max(0f, cs * sgn) * lift;
                BendKnee(kneeR, kneeAxisR, kneeBaseR, i, Mathf.Max(0f, cs * sgn) * stride * KneeBend);
            }
            if (tail != null && kind == CreatureKind.Rat) tail.localRotation = tailBase * Quaternion.Euler(0f, Mathf.Sin(phase * 1.3f) * 25f, 0f);
            if (kind == CreatureKind.Vulture || kind == CreatureKind.Bat)
            {
                // wings flap instead of walking legs
                float flap = Mathf.Sin(Time.time * (kind == CreatureKind.Bat ? 16f : 7f)) * (kind == CreatureKind.Bat ? 38f : 28f);   // a bat beats fast and deep
                if (legsL.Count > 0 && legsL[0] != null) legsL[0].localRotation = Quaternion.Euler(0f, 0f, flap);
                if (legsR.Count > 0 && legsR[0] != null) legsR[0].localRotation = Quaternion.Euler(0f, 0f, -flap);
            }
            if (tail != null && kind == CreatureKind.Snake) tail.localRotation = Quaternion.Euler(0f, Mathf.Sin(phase * 0.8f) * 30f, 0f);
            if (tail != null && kind == CreatureKind.BlindFish) tail.localRotation = tailBase * Quaternion.Euler(0f, Mathf.Sin(phase * 1.6f) * 28f, 0f);

            // the attack: rear back while winding up (the front lifts, the body draws back), then lunge on the strike
            if (winding && ai != null && !ai.IsWindingUp && !struckSeen) winding = false;   // cancelled (stunned)
            rear = Mathf.MoveTowards(rear, winding ? 1f : 0f, Time.deltaTime / (winding ? RearTime : 0.12f));
            float rearE = Mathf.SmoothStep(0f, 1f, rear);
            lunge = Mathf.MoveTowards(lunge, 0f, Time.deltaTime * 3f);
            float lungeE = lunge * lunge * (3f - 2f * lunge);
            flinch = Mathf.MoveTowards(flinch, 0f, Time.deltaTime * 4.5f);
            float fl = Mathf.Sin(flinch * Mathf.PI * 0.5f);   // snaps in, eases out

            if (tail != null && kind == CreatureKind.Scorpion) tail.localRotation = Quaternion.Euler(Mathf.Sin(phase * 0.5f) * 8f + rearE * 25f - lungeE * 50f, 0f, 0f);
            float bob = kind == CreatureKind.Ghost || kind == CreatureKind.Vulture || kind == CreatureKind.Bat ? Mathf.Sin(phase * 0.6f) * 0.15f : Mathf.Abs(Mathf.Sin(phase)) * 0.06f * stride + Mathf.Sin(phase * 0.5f) * 0.02f;
            // a bark: two quick jerks of the whole front, nose up
            bark = Mathf.MoveTowards(bark, 0f, Time.deltaTime * 2.6f);
            float barkE = bark > 0f ? Mathf.Abs(Mathf.Sin(bark * Mathf.PI * 2f)) * Mathf.Clamp01(bark * 2f) : 0f;
            body.localPosition = bodyBase + Vector3.up * (bob + rearE * 0.08f + barkE * 0.07f) + Vector3.forward * (lungeE * 0.32f - rearE * 0.18f - fl * 0.12f + barkE * 0.14f);

            // the whole visual: nose up while rearing, nose down in the lunge, knocked back by a hit
            float pitch = -rearE * 12f + lungeE * 10f - fl * 9f - barkE * 16f;
            var sway = Quaternion.identity;
            if (kind == CreatureKind.Ghost) sway = Quaternion.Euler(0f, Mathf.Sin(phase * 0.4f) * 8f, Mathf.Sin(phase * 0.7f) * 5f);
            // snakes (and the crocodile, built as one) wind from side to side as they go, the body swinging off the line
            if (spine.Count > 0) Slither(stride);   // a rigged snake bends itself; no swinging the whole visual
            else if (kind == CreatureKind.Snake)
            {
                sway = Quaternion.Euler(0f, Mathf.Sin(phase * 0.55f) * 14f * stride, 0f);
                body.localPosition += Vector3.right * Mathf.Sin(phase * 0.55f + 1.2f) * 0.12f * stride;
            }
            // the rag man lurches rather than walks: a tilt from side to side, the arm-rags flapping
            if (kind == CreatureKind.RagMan)
            {
                sway = Quaternion.Euler(Mathf.Sin(phase * 0.9f) * 4f * stride, 0f, Mathf.Sin(phase * 1.7f) * 9f * stride);
                for (int i = 0; i < tailParts.Count; i++) tailParts[i].localRotation = Quaternion.Euler(Mathf.Sin(phase * 2f + i) * 18f * stride, 0f, ((i * 37) % 21) - 10f);
            }
            transform.localRotation = restRot * sway * Quaternion.Euler(pitch, 0f, 0f);
            // a hit squashes the body for a moment (scale left alone otherwise: the ghosts' own scripts grow and fade it)
            if (fl > 0f || squashed)
            {
                transform.localScale = new Vector3(restScale.x * (1f + 0.1f * fl), restScale.y * (1f - 0.13f * fl), restScale.z * (1f + 0.1f * fl));
                squashed = fl > 0f;
            }
        }
    }
}
