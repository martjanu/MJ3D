using System.Collections.Generic;
using Ashvale.Dungeon;
using UnityEngine;
using UnityEngine.AI;

namespace Ashvale.AI
{
    public enum CreatureKind { None, Rat, Spider, Ghost, Golem, Queen, Scorpion, Snake, Jackal, Scarab, Vulture, RagMan }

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
            if (n.StartsWith("C4_")) n = n.Substring(3);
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
            if (kind == CreatureKind.Vulture)
            {
                // wings flap instead of walking legs
                float flap = Mathf.Sin(Time.time * 7f) * 28f;
                if (legsL.Count > 0 && legsL[0] != null) legsL[0].localRotation = Quaternion.Euler(0f, 0f, flap);
                if (legsR.Count > 0 && legsR[0] != null) legsR[0].localRotation = Quaternion.Euler(0f, 0f, -flap);
            }
            if (tail != null && kind == CreatureKind.Snake) tail.localRotation = Quaternion.Euler(0f, Mathf.Sin(phase * 0.8f) * 30f, 0f);
            if (tail != null && kind == CreatureKind.Scorpion) tail.localRotation = Quaternion.Euler(Mathf.Sin(phase * 0.5f) * 8f - lunge * 35f, 0f, 0f);
            float bob = kind == CreatureKind.Ghost || kind == CreatureKind.Vulture ? Mathf.Sin(phase * 0.6f) * 0.15f : Mathf.Abs(Mathf.Sin(phase)) * 0.06f * stride + Mathf.Sin(phase * 0.5f) * 0.02f;
            lunge = Mathf.MoveTowards(lunge, 0f, Time.deltaTime * 3f);
            body.localPosition = bodyBase + Vector3.up * bob + Vector3.forward * (lunge * 0.25f);
            if (kind == CreatureKind.Ghost) transform.localRotation = Quaternion.Euler(0f, Mathf.Sin(phase * 0.4f) * 8f, Mathf.Sin(phase * 0.7f) * 5f);
            // the rag man lurches rather than walks: a tilt from side to side, the arm-rags flapping
            if (kind == CreatureKind.RagMan)
            {
                transform.localRotation = Quaternion.Euler(Mathf.Sin(phase * 0.9f) * 4f * stride, 0f, Mathf.Sin(phase * 1.7f) * 9f * stride);
                for (int i = 0; i < tailParts.Count; i++) tailParts[i].localRotation = Quaternion.Euler(Mathf.Sin(phase * 2f + i) * 18f * stride, 0f, ((i * 37) % 21) - 10f);
            }
        }
    }
}
