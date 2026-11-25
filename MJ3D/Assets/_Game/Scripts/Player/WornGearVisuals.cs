using Ashvale.Core;
using Ashvale.Items;
using UnityEngine;

namespace Ashvale.Player
{
    /// <summary>
    /// Shows worn armour and clothes on the character, like <see cref="HeldGear"/> does for the weapon and the
    /// off-hand: a helmet or hat on the head bone, goggles or a veil on the face, a tunic, mail or robe over the
    /// torso, gloves on the fists, boots on the feet, a wrap or pendant round the neck. Built from simple shapes
    /// in the item's colour (metal for iron and steel), rebuilt when the gear changes. Works on any Kenney
    /// mini-character visual (bones "head", "torso", "arm-left/right", "leg-left/right").
    /// </summary>
    public class WornGearVisuals : MonoBehaviour
    {
        HeroInventory inv;
        string shown = "?";

        void Start()
        {
            inv = GetComponent<HeroInventory>();
            if (inv != null) inv.Changed += Refresh;
            Refresh();
        }

        void OnDestroy() { if (inv != null) inv.Changed -= Refresh; }

        static readonly WornSlot[] Shown = { WornSlot.Helmet, WornSlot.Face, WornSlot.Chest, WornSlot.Gloves, WornSlot.Boots, WornSlot.Amulet };

        void Refresh()
        {
            if (inv == null || inv.Gear == null) return;
            var ids = new string[Shown.Length];
            string key = "";
            for (int i = 0; i < Shown.Length; i++) { var it = inv.Gear[Shown[i]]; ids[i] = it != null ? it.Definition.id : ""; key += ids[i] + "|"; }
            if (key == shown) return;
            shown = key;
            var defs = new ItemDefinition[Shown.Length];
            for (int i = 0; i < Shown.Length; i++) { var it = inv.Gear[Shown[i]]; defs[i] = it != null ? it.Definition : null; }
            Dress(gameObject, defs[0], defs[1], defs[2], defs[3], defs[4], defs[5]);
        }

        // ------------------------------------------------------------------ building

        const string Tag = "Worn ";

        /// <summary>Dress a character visual (any root containing the mini-character bones) in these items.</summary>
        public static void Dress(GameObject root, ItemDefinition helmet, ItemDefinition face, ItemDefinition chest, ItemDefinition gloves, ItemDefinition boots, ItemDefinition neck)
        {
            KayKitRig.Ensure(root);   // a KayKit body gets the Kenney bone names planted where they belong
            Transform head = null, torso = null, armR = null, armL = null, legR = null, legL = null;
            foreach (var t in root.GetComponentsInChildren<Transform>(true))
            {
                switch (t.name)
                {
                    case "head": head = t; break;
                    case "torso": torso = t; break;
                    case "arm-right": armR = t; break;
                    case "arm-left": armL = t; break;
                    case "leg-right": legR = t; break;
                    case "leg-left": legL = t; break;
                }
            }
            if (head == null || torso == null) return;
            foreach (var b in new[] { head, torso, armR, armL, legR, legL }) Clear(b);
            ClearModels(root);
            // the Blender models (Art/Resources/Worn/<item>.fbx, Blender/tools/worn_gear.py, 2026-11-04) on the KayKit
            // body's own bones; the old simple shapes only where an item has no model (a Kenney body, a new item)
            var bones = KayKitBones(root);
            if (helmet != null && !Model(bones, helmet)) Helmet(Holder(head, "Helmet"), helmet);
            if (face != null && !Model(bones, face)) Face(Holder(head, "Face"), face);
            if (chest != null && !Model(bones, chest)) Chest(Holder(torso, "Chest"), chest);
            if (neck != null && !Model(bones, neck)) Neck(Holder(torso, "Neck"), neck);
            if (gloves != null && !Model(bones, gloves) && armR != null && armL != null) { Glove(Holder(armR, "Glove"), gloves, true); Glove(Holder(armL, "Glove"), gloves, false); }
            if (boots != null && !Model(bones, boots) && legR != null && legL != null) { Boot(Holder(legR, "Boot"), boots); Boot(Holder(legL, "Boot"), boots); }
            MarkHat(root, helmet != null);
            HeroLooks.HatOn(root, helmet != null);   // a chosen hero's curls on the crown go under a hat (backlog 1)
        }

        const string HatMarker = "WornHatMarker";

        /// <summary>Does this body wear a hat or helmet now (as last dressed)?</summary>
        public static bool WearsHeadItem(GameObject root) => root != null && root.transform.Find(HatMarker) != null;

        static void MarkHat(GameObject root, bool hat)
        {
            var m = root.transform.Find(HatMarker);
            if (hat && m == null) new GameObject(HatMarker).transform.SetParent(root.transform, false);
            else if (!hat && m != null) { m.SetParent(null, false); Destroy(m.gameObject); }
        }

        // ------------------------------------------------------------------ the Blender models

        static readonly System.Collections.Generic.Dictionary<string, GameObject> models = new System.Collections.Generic.Dictionary<string, GameObject>();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => models.Clear();

        static GameObject WornModel(string id)
        {
            if (!models.TryGetValue(id, out var m)) { m = Resources.Load<GameObject>("Worn/" + id); models[id] = m; }
            return m;
        }

        /// <summary>The KayKit bones by name (none on a Kenney body, so every item falls back to the shapes there).</summary>
        static System.Collections.Generic.Dictionary<string, Transform> KayKitBones(GameObject root)
        {
            var d = new System.Collections.Generic.Dictionary<string, Transform>();
            if (!KayKitRig.IsKayKit(root)) return d;
            foreach (var t in root.GetComponentsInChildren<Transform>(true))
                if (!t.name.StartsWith(Tag) && !d.ContainsKey(t.name)) d[t.name] = t;
            return d;
        }

        /// <summary>The item's model, each piece moved onto the same bone of this body with the place it has on that bone
        /// in the model (both are the same rig in its rest pose). False when there is no model or no KayKit body.</summary>
        static bool Model(System.Collections.Generic.Dictionary<string, Transform> bones, ItemDefinition d)
        {
            if (bones.Count == 0) return false;
            var model = WornModel(d.id);
            if (model == null) return false;
            var inst = Instantiate(model);
            bool any = false;
            foreach (var r in inst.GetComponentsInChildren<MeshRenderer>(true))
            {
                var bone = r.transform.parent;
                if (bone == null || !bones.TryGetValue(bone.name, out var target)) continue;
                var t = r.transform;
                Vector3 lp = t.localPosition; Quaternion lr = t.localRotation; Vector3 ls = t.localScale;
                t.SetParent(target, false);
                t.localPosition = lp; t.localRotation = lr; t.localScale = ls;
                t.gameObject.name = Tag + d.id + " " + t.gameObject.name;
                // the FBX's own materials as the game's lit ones (their colour, metal and glow)
                var mats = r.sharedMaterials;
                for (int i = 0; i < mats.Length; i++)
                {
                    var src = mats[i]; if (src == null) continue;
                    Color c = src.HasProperty("_BaseColor") ? src.GetColor("_BaseColor") : src.color;
                    float metal = src.HasProperty("_Metallic") ? src.GetFloat("_Metallic") : 0f;
                    float smooth = src.HasProperty("_Smoothness") ? src.GetFloat("_Smoothness") : src.HasProperty("_Glossiness") ? src.GetFloat("_Glossiness") : 0.3f;
                    Color e = src.HasProperty("_EmissionColor") ? src.GetColor("_EmissionColor") : Color.black;
                    mats[i] = Core.RuntimeMaterials.SharedLit(c, Mathf.Clamp(smooth, 0.1f, 0.8f), metal, e.maxColorComponent > 0.05f ? 1.5f : 0f);
                }
                r.sharedMaterials = mats;
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
                any = true;
            }
            inst.SetActive(false);
            Destroy(inst);
            return any;
        }

        /// <summary>Every model piece from an earlier dressing (they sit on the KayKit bones, not in the proxies' holders).</summary>
        static void ClearModels(GameObject root)
        {
            foreach (var t in root.GetComponentsInChildren<Transform>(true))
                if (t != null && t.name.StartsWith(Tag) && t.GetComponent<MeshRenderer>() != null && t.parent != null && !t.parent.name.StartsWith(Tag))
                { var g = t.gameObject; g.SetActive(false); g.transform.SetParent(null, false); Destroy(g); }
        }

        /// <summary>Same, by item id (cutscene actors).</summary>
        public static void Dress(GameObject root, string helmet, string face, string chest, string gloves, string boots, string neck)
        {
            Services.TryGet(out GameDatabase db);
            System.Func<string, ItemDefinition> f = id => db != null && !string.IsNullOrEmpty(id) ? db.FindItem(id) : null;
            Dress(root, f(helmet), f(face), f(chest), f(gloves), f(boots), f(neck));
        }

        static void Clear(Transform bone)
        {
            if (bone == null) return;
            for (int i = bone.childCount - 1; i >= 0; i--)
                if (bone.GetChild(i).name.StartsWith(Tag)) { var g = bone.GetChild(i).gameObject; g.SetActive(false); g.transform.SetParent(null, false); Destroy(g); }   // gone this frame, not at its end
        }

        /// <summary>A child of the bone in world-metre scale (the visual is scaled 2.3).</summary>
        static Transform Holder(Transform bone, string what)
        {
            var g = new GameObject(Tag + what).transform;
            g.SetParent(bone, false);
            var proxy = bone.GetComponent<RigProxy>();
            if (proxy != null) { g.localScale = proxy.gearScale; g.localPosition = proxy.gearOffset; return g; }   // a KayKit stand-in: gear in its own scale and place
            float s = bone.lossyScale.x > 0.0001f ? 1f / bone.lossyScale.x : 1f;
            g.localScale = Vector3.one * s;
            return g;
        }

        static Material Mat(Color c, float smooth = 0.25f, float metal = 0f) => Core.RuntimeMaterials.SharedLit(c, smooth, metal);

        static GameObject Part(PrimitiveType type, Transform parent, Vector3 pos, Vector3 scale, Material m, Vector3 euler = default(Vector3))
        {
            var g = GameObject.CreatePrimitive(type);
            Destroy(g.GetComponent<Collider>());
            g.transform.SetParent(parent, false);
            g.transform.localPosition = pos; g.transform.localScale = scale; g.transform.localRotation = Quaternion.Euler(euler);
            var r = g.GetComponent<Renderer>(); r.sharedMaterial = m;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
            return g;
        }

        static bool IsMetal(ItemDefinition d) => d.id.Contains("iron") || d.id.Contains("chain") || d.id.Contains("steel") || d.id.Contains("plate");
        static Material Main(ItemDefinition d) => IsMetal(d) ? Mat(Color.Lerp(d.iconColor, new Color(0.7f, 0.72f, 0.76f), 0.4f), 0.5f, 0.35f) : Mat(d.iconColor);
        static Material Darker(ItemDefinition d, float k = 0.35f) => Mat(Color.Lerp(d.iconColor, Color.black, k), IsMetal(d) ? 0.5f : 0.2f, IsMetal(d) ? 0.35f : 0f);
        static readonly Color Leather = new Color(0.32f, 0.2f, 0.12f), Gold = new Color(0.9f, 0.72f, 0.3f);

        // The head mesh (measured): from the head bone it rises ~0.97 m, ~1.04 wide, ~0.9 deep, centred 0.05 back.
        const float HeadMid = 0.47f, HeadTop = 0.97f, HeadFront = 0.41f, HeadZ = -0.05f;

        static void Helmet(Transform h, ItemDefinition d)
        {
            if (d.id == "item_sun_hat")
            {
                Part(PrimitiveType.Cylinder, h, new Vector3(0f, HeadTop - 0.16f, HeadZ), new Vector3(1.7f, 0.02f, 1.6f), Main(d));
                Part(PrimitiveType.Cylinder, h, new Vector3(0f, HeadTop - 0.02f, HeadZ), new Vector3(0.95f, 0.13f, 0.85f), Main(d));
                Part(PrimitiveType.Cylinder, h, new Vector3(0f, HeadTop - 0.12f, HeadZ), new Vector3(0.97f, 0.03f, 0.87f), Mat(new Color(0.6f, 0.25f, 0.15f)));
                return;
            }
            if (d.id == "item_sou_wester")
            {
                // a sou'wester: round oilskin crown, the brim long at the back to shed the rain off the neck
                Part(PrimitiveType.Sphere, h, new Vector3(0f, HeadMid + 0.26f, HeadZ), new Vector3(1.1f, 0.74f, 0.94f), Main(d));
                Part(PrimitiveType.Cylinder, h, new Vector3(0f, HeadMid + 0.2f, HeadZ - 0.08f), new Vector3(1.32f, 0.02f, 1.28f), Main(d), new Vector3(-10f, 0f, 0f));
                Part(PrimitiveType.Cylinder, h, new Vector3(0f, HeadMid + 0.22f, HeadZ), new Vector3(1.12f, 0.03f, 0.96f), Darker(d, 0.25f));
                return;
            }
            if (d.id == "item_harbourmaster_cap")
            {
                // a navy peaked cap: flat crown, gold band, black visor
                Part(PrimitiveType.Cylinder, h, new Vector3(0f, HeadTop - 0.06f, HeadZ), new Vector3(1.08f, 0.12f, 1.0f), Main(d));
                Part(PrimitiveType.Cylinder, h, new Vector3(0f, HeadTop - 0.17f, HeadZ), new Vector3(1.0f, 0.05f, 0.9f), Mat(Gold, 0.6f, 0.7f));
                Part(PrimitiveType.Cube, h, new Vector3(0f, HeadTop - 0.2f, HeadFront + 0.06f), new Vector3(0.62f, 0.03f, 0.26f), Mat(new Color(0.06f, 0.06f, 0.08f), 0.7f), new Vector3(12f, 0f, 0f));
                Part(PrimitiveType.Sphere, h, new Vector3(0f, HeadTop - 0.08f, HeadFront + 0.06f), new Vector3(0.14f, 0.1f, 0.04f), Mat(Gold, 0.6f, 0.8f));
                return;
            }
            if (d.id == "item_scholars_hat")
            {
                Part(PrimitiveType.Cylinder, h, new Vector3(0f, HeadTop - 0.12f, HeadZ), new Vector3(1.2f, 0.02f, 1.1f), Main(d));
                var cone = Part(PrimitiveType.Capsule, h, new Vector3(0f, HeadTop + 0.08f, 0.0f), new Vector3(0.7f, 0.32f, 0.62f), Main(d), new Vector3(-12f, 0f, 0f));
                cone.name = "Crown";
                Part(PrimitiveType.Sphere, h, new Vector3(0f, HeadTop + 0.4f, -0.1f), new Vector3(0.12f, 0.12f, 0.12f), Mat(Gold, 0.6f, 0.8f));
                return;
            }
            if (d.id == "item_shadow_mask")
            {
                // a hood and a cloth mask over the mouth
                Part(PrimitiveType.Sphere, h, new Vector3(0f, HeadMid + 0.1f, HeadZ), new Vector3(1.12f, 1.04f, 0.98f), Darker(d, 0.45f));
                Part(PrimitiveType.Cube, h, new Vector3(0f, HeadMid - 0.22f, HeadFront), new Vector3(0.86f, 0.24f, 0.05f), Darker(d, 0.6f));
                return;
            }
            if (IsMetal(d))
            {
                // dome, rim and a nose guard
                Part(PrimitiveType.Sphere, h, new Vector3(0f, HeadMid + 0.2f, HeadZ), new Vector3(1.1f, 0.86f, 0.92f), Main(d));
                Part(PrimitiveType.Cylinder, h, new Vector3(0f, HeadMid + 0.13f, HeadZ), new Vector3(1.13f, 0.03f, 0.95f), Darker(d));
                Part(PrimitiveType.Cube, h, new Vector3(0f, HeadMid + 0.0f, HeadFront + 0.02f), new Vector3(0.07f, 0.3f, 0.05f), Darker(d));
                return;
            }
            // leather cap and anything else: a snug cap
            Part(PrimitiveType.Sphere, h, new Vector3(0f, HeadMid + 0.22f, HeadZ), new Vector3(1.08f, 0.78f, 0.9f), Main(d));
            Part(PrimitiveType.Cylinder, h, new Vector3(0f, HeadMid + 0.16f, HeadZ), new Vector3(1.1f, 0.025f, 0.92f), Darker(d));
        }

        static void Face(Transform h, ItemDefinition d)
        {
            if (d.stormProtection)
            {
                // goggles: two smoked lenses in leather, a strap round the head
                var glass = Mat(new Color(0.12f, 0.16f, 0.18f), 0.9f, 0.2f);
                var rim = Mat(new Color(0.55f, 0.42f, 0.25f), 0.5f, 0.6f);
                for (int s = -1; s <= 1; s += 2)
                {
                    Part(PrimitiveType.Cylinder, h, new Vector3(0.2f * s, HeadMid - 0.06f, HeadFront + 0.01f), new Vector3(0.3f, 0.04f, 0.3f), rim, new Vector3(90f, 0f, 0f));
                    Part(PrimitiveType.Cylinder, h, new Vector3(0.2f * s, HeadMid - 0.06f, HeadFront + 0.04f), new Vector3(0.24f, 0.01f, 0.24f), glass, new Vector3(90f, 0f, 0f));
                }
                Part(PrimitiveType.Cylinder, h, new Vector3(0f, HeadMid - 0.06f, HeadZ), new Vector3(1.08f, 0.035f, 0.94f), Mat(Leather));
                return;
            }
            // a veil: cloth over nose and mouth, tied behind
            Part(PrimitiveType.Cube, h, new Vector3(0f, HeadMid - 0.18f, HeadFront - 0.01f), new Vector3(0.9f, 0.34f, 0.05f), Main(d));
            Part(PrimitiveType.Cylinder, h, new Vector3(0f, HeadMid - 0.08f, HeadZ), new Vector3(1.07f, 0.03f, 0.93f), Main(d));
        }

        // Torso bone (measured): the chest spans -0.02 .. 0.40 up from it, 0.70 wide, 0.63 deep, front face at +0.30.
        static void Chest(Transform t, ItemDefinition d)
        {
            var main = Main(d);
            if (d.id == "item_oilskin_coat")
            {
                // a long oilskin: glossy, high collar, buttons, the skirt down to the knees
                var oil = Mat(d.iconColor, 0.75f);
                Part(PrimitiveType.Cube, t, new Vector3(0f, 0.2f, -0.015f), new Vector3(0.8f, 0.46f, 0.72f), oil);
                Part(PrimitiveType.Cylinder, t, new Vector3(0f, -0.2f, 0.0f), new Vector3(0.86f, 0.22f, 0.76f), oil);
                Part(PrimitiveType.Cylinder, t, new Vector3(0f, 0.44f, -0.015f), new Vector3(0.66f, 0.07f, 0.6f), Darker(d, 0.2f));
                Part(PrimitiveType.Cube, t, new Vector3(0f, 0.04f, 0.37f), new Vector3(0.025f, 0.8f, 0.01f), Darker(d, 0.4f));
                for (int i = 0; i < 4; i++) Part(PrimitiveType.Sphere, t, new Vector3(0.06f, 0.36f - i * 0.16f, 0.37f), Vector3.one * 0.05f, Mat(new Color(0.15f, 0.12f, 0.1f), 0.6f));
                return;
            }
            bool robe = d.id.Contains("robe");
            Part(PrimitiveType.Cube, t, new Vector3(0f, 0.2f, -0.015f), new Vector3(0.76f, 0.44f, 0.69f), main);
            if (robe)
            {
                // a long skirt over the legs and a sash
                Part(PrimitiveType.Cylinder, t, new Vector3(0f, -0.15f, 0.0f), new Vector3(0.84f, 0.16f, 0.74f), main);
                Part(PrimitiveType.Cube, t, new Vector3(0f, 0.04f, -0.015f), new Vector3(0.79f, 0.07f, 0.72f), Darker(d, 0.45f));
                return;
            }
            if (IsMetal(d))
            {
                // mail with a belt and round pauldrons
                Part(PrimitiveType.Cube, t, new Vector3(0f, 0.03f, -0.015f), new Vector3(0.8f, 0.07f, 0.72f), Mat(Leather));
                for (int s = -1; s <= 1; s += 2) Part(PrimitiveType.Sphere, t, new Vector3(0.4f * s, 0.38f, -0.02f), new Vector3(0.3f, 0.2f, 0.4f), Darker(d, 0.2f));
                return;
            }
            // tunic / vest: belt and a collar stripe
            Part(PrimitiveType.Cube, t, new Vector3(0f, 0.04f, -0.015f), new Vector3(0.79f, 0.07f, 0.72f), Mat(Leather));
            Part(PrimitiveType.Cube, t, new Vector3(0f, 0.26f, 0.325f), new Vector3(0.1f, 0.28f, 0.01f), Darker(d));
            if (d.id.Contains("studded")) for (int i = 0; i < 4; i++) Part(PrimitiveType.Sphere, t, new Vector3(-0.21f + i * 0.14f, 0.32f, 0.325f), Vector3.one * 0.06f, Mat(new Color(0.75f, 0.75f, 0.8f), 0.6f, 0.5f));
        }

        static void Neck(Transform t, ItemDefinition d)
        {
            if (d.id == "item_wool_wrap")
            {
                // a heavy wool wrap knotted round the neck, hanging down the back
                Part(PrimitiveType.Cylinder, t, new Vector3(0f, 0.42f, -0.015f), new Vector3(0.82f, 0.08f, 0.74f), Main(d));
                Part(PrimitiveType.Cube, t, new Vector3(0f, 0.2f, -0.37f), new Vector3(0.66f, 0.42f, 0.05f), Main(d));
                Part(PrimitiveType.Sphere, t, new Vector3(0.14f, 0.36f, 0.33f), new Vector3(0.15f, 0.15f, 0.12f), Darker(d));
                return;
            }
            if (d.id == "item_coral_charm")
            {
                // a branch of red coral on a cord
                Part(PrimitiveType.Cylinder, t, new Vector3(0f, 0.41f, -0.015f), new Vector3(0.74f, 0.012f, 0.68f), Mat(Leather));
                var coral = Mat(new Color(0.95f, 0.38f, 0.32f), 0.5f);
                Part(PrimitiveType.Cylinder, t, new Vector3(0f, 0.27f, 0.335f), new Vector3(0.03f, 0.07f, 0.03f), coral);
                Part(PrimitiveType.Cylinder, t, new Vector3(0.04f, 0.31f, 0.335f), new Vector3(0.022f, 0.05f, 0.022f), coral, new Vector3(0f, 0f, -35f));
                Part(PrimitiveType.Cylinder, t, new Vector3(-0.04f, 0.3f, 0.335f), new Vector3(0.022f, 0.045f, 0.022f), coral, new Vector3(0f, 0f, 35f));
                return;
            }
            // amulet: a cord and a pendant on the chest
            Part(PrimitiveType.Cylinder, t, new Vector3(0f, 0.41f, -0.015f), new Vector3(0.74f, 0.012f, 0.68f), Mat(Leather));
            Part(PrimitiveType.Sphere, t, new Vector3(0f, 0.28f, 0.33f), new Vector3(0.1f, 0.12f, 0.05f), Mat(d.iconColor, 0.7f, 0.4f));
        }

        // Arm bones (measured): the arm runs ~0.7 m out along the bone's x, about 0.3 thick; the hand is the end.
        static void Glove(Transform a, ItemDefinition d, bool right)
        {
            float s = right ? 1f : -1f;
            var proxy = a.parent != null ? a.parent.GetComponent<RigProxy>() : null;
            if (proxy != null && proxy.hasFist)
            {
                // a KayKit hand: the proxy is the fist itself, the forearm runs up and in from it
                Part(PrimitiveType.Cube, a, proxy.fist, new Vector3(0.3f, 0.3f, 0.32f), Main(d));
                Part(PrimitiveType.Cube, a, proxy.fist + new Vector3(0f, 0.2f, 0f), new Vector3(0.3f, 0.08f, 0.34f), Darker(d));   // cuff
                return;
            }
            Part(PrimitiveType.Cube, a, new Vector3(0.6f * s, -0.01f, 0.05f), new Vector3(0.24f, 0.32f, 0.36f), Main(d));
            Part(PrimitiveType.Cube, a, new Vector3(0.46f * s, -0.01f, 0.05f), new Vector3(0.07f, 0.34f, 0.38f), Darker(d));   // cuff
        }

        // Leg bones (measured): the leg is 0.24 wide, 0.5 deep and reaches 0.41 m down to the sole.
        static void Boot(Transform l, ItemDefinition d)
        {
            Part(PrimitiveType.Cube, l, new Vector3(0f, -0.31f, 0.06f), new Vector3(0.3f, 0.21f, 0.58f), Main(d));
            Part(PrimitiveType.Cube, l, new Vector3(0f, -0.19f, 0.05f), new Vector3(0.31f, 0.05f, 0.56f), Darker(d));      // cuff
            if (d.id == "item_sea_boots") Part(PrimitiveType.Cube, l, new Vector3(0f, -0.1f, 0.04f), new Vector3(0.3f, 0.22f, 0.5f), Main(d));   // tall shafts to the knee
            if (d.id.Contains("fur")) Part(PrimitiveType.Cube, l, new Vector3(0f, -0.16f, 0.05f), new Vector3(0.34f, 0.06f, 0.6f), Mat(new Color(0.85f, 0.8f, 0.7f)));
        }
    }
}
