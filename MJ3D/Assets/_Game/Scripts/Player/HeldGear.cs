using Ashvale.Core;
using Ashvale.Items;
using UnityEngine;

namespace Ashvale.Player
{
    /// <summary>
    /// Puts the equipped weapon in the character's right hand and the off-hand item (shield, torch, lantern)
    /// in the left hand, rebuilt whenever the gear changes. Works on any Kenney mini-character visual
    /// (bones "arm-right" / "arm-left"); <see cref="Dress"/> lets cutscene actors carry items too.
    /// Items are built from kit models where they exist (sword, spear, shields, lantern) and from simple
    /// shapes otherwise (mace, warhammer, dagger, staffs, torch). Sizes are in metres along the grip.
    /// </summary>
    /// <summary>
    /// Keeps a hand grip oriented relative to the body every frame (the mini-character arm bones are rotated by
    /// the animation, so a fixed local angle points items sideways): the item's length axis leans
    /// <see cref="pitch"/> degrees forward from vertical, while the grip still rides on the moving hand.
    /// <see cref="Swing"/> plays a quick overhead-to-forward chop for attacks.
    /// </summary>
    public class GripAligner : MonoBehaviour
    {
        public Transform body;
        public float pitch;
        public bool right;
        /// <summary>A KayKit hand (2026-11-04): its clips swing the arm properly, so the item is set once, while the body
        /// stands at rest, and from then on turns with the hand (the body-relative aim twisted it up to 129° in the fist
        /// during a swing). The procedural chop is left out.</summary>
        public bool followHand;
        float swing = -1f, since;
        bool locked;
        Quaternion held;
        Animator anim;

        public void Swing() { if (!followHand) swing = 0f; }

        void LateUpdate()
        {
            if (body == null) return;
            if (locked) { transform.localRotation = held; return; }
            float p = pitch;
            if (swing >= 0f)
            {
                swing += Time.deltaTime / 0.32f;
                // wind back (-35) then chop through (+85) and settle
                float k = swing;
                p += k < 0.3f ? Mathf.Lerp(0f, -35f, k / 0.3f) : k < 0.6f ? Mathf.Lerp(-35f, 85f, (k - 0.3f) / 0.3f) : Mathf.Lerp(85f, 0f, (k - 0.6f) / 0.4f);
                if (swing >= 1f) swing = -1f;
            }
            Vector3 up = Quaternion.AngleAxis(p, body.right) * body.up;
            Vector3 side = Vector3.ProjectOnPlane(right ? body.right : -body.right, up);
            transform.rotation = Quaternion.LookRotation(side.sqrMagnitude > 0.001f ? side.normalized : body.forward, up);
            if (!followHand) return;
            // lock the hold the first time the body stands at rest (or after a second, whatever it's doing)
            if (anim == null) anim = GetComponentInParent<Animator>();
            since += Time.deltaTime;
            bool resting = anim != null && !anim.IsInTransition(0) && anim.GetCurrentAnimatorStateInfo(0).IsName("Idle");
            if (resting || since > 1f) { held = transform.localRotation; locked = true; }
        }
    }

    public class HeldGear : MonoBehaviour
    {
        // the fist, in arm-bone space (found from the arm vertices of the body mesh)
        static readonly Vector3 RightFist = new Vector3(0.235f, -0.01f, 0.06f);
        static readonly Vector3 LeftFist = new Vector3(-0.235f, -0.01f, 0.06f);

        HeroInventory inv;
        PlayerCombat combat;
        string shownWeapon = "?", shownOff = "?";

        /// <summary>A thing held that isn't gear: a model (scaled so its longest side is <see cref="length"/> metres),
        /// held along its length like a weapon when <see cref="lengthwise"/>, else upright in the palm.</summary>
        public struct Held
        {
            public GameObject model; public float length; public bool lengthwise;
            public Held(GameObject model, float length, bool lengthwise) { this.model = model; this.length = length; this.lengthwise = lengthwise; }
            public string Key => model != null ? model.name + "/" + length + "/" + lengthwise : "";
        }

        /// <summary>While set, the hands show these instead of the worn gear (Chapter VI, the user 2026-11-07: the Pit's two
        /// hands hold dishes, jugs, vials, the rope; an empty hand holds nothing).</summary>
        bool holding;
        Held holdMain, holdOff;

        public void Hold(Held main, Held off) { holding = true; holdMain = main; holdOff = off; Refresh(); }
        public void StopHolding() { if (!holding) return; holding = false; holdMain = holdOff = default(Held); Refresh(); }

        void Start()
        {
            inv = GetComponent<HeroInventory>();
            combat = GetComponent<PlayerCombat>();
            if (inv != null) inv.Changed += Refresh;
            if (combat != null) combat.Swung += OnSwung;
            if (inv != null && GetComponent<WornGearVisuals>() == null) gameObject.AddComponent<WornGearVisuals>();   // armour and clothes too
            Refresh();
        }

        void OnDestroy()
        {
            if (inv != null) inv.Changed -= Refresh;
            if (combat != null) combat.Swung -= OnSwung;
        }

        void OnSwung()
        {
            foreach (var a in GetComponentsInChildren<GripAligner>()) if (a.right) a.Swing();
        }

        void Refresh()
        {
            if (inv == null || inv.Gear == null) return;
            var w = inv.Gear.Weapon != null ? inv.Gear.Weapon.Definition : null;
            var o = inv.Gear[WornSlot.OffHand] != null ? inv.Gear[WornSlot.OffHand].Definition : null;
            string wid = w != null ? w.id : "", oid = o != null ? o.id : "";
            if (holding) { wid = "held:" + holdMain.Key; oid = "held:" + holdOff.Key; }
            if (wid == shownWeapon && oid == shownOff) return;
            shownWeapon = wid; shownOff = oid;
            // the hero's model shows exactly what his hands hold: an empty hand holds nothing (the user, 2026-11-07; the KayKit
            // body's own knife stays only on other people)
            if (!holding) { Dress(gameObject, w, o, false); return; }
            Dress(gameObject, (ItemDefinition)null, (ItemDefinition)null, false);
            HoldModel(gameObject, true, holdMain);
            HoldModel(gameObject, false, holdOff);
        }

        /// <summary>Put <paramref name="h"/> in a hand of any character visual (a Pit prisoner's own lamp, 2026-11-07).</summary>
        public static void HoldOn(GameObject root, bool right, Held h) => HoldModel(root, right, h);

        /// <summary>Put <paramref name="h"/> in a hand (its grip already cleared by <see cref="Dress"/>).</summary>
        static void HoldModel(GameObject root, bool right, Held h)
        {
            if (h.model == null) return;
            Transform arm = null;
            foreach (var t in root.GetComponentsInChildren<Transform>(true)) if (t.name == (right ? "arm-right" : "arm-left")) { arm = t; break; }
            if (arm == null) return;
            var g = Grip(arm, right ? "Grip R" : "Grip L", right ? RightFist : LeftFist, right);
            var m = Kit(h.model, g, Vector3.zero, Vector3.zero, h.length);
            if (m == null) return;
            // the model's own box, in its own space
            var mt = m.transform;
            bool any = false; Bounds b = default(Bounds);
            foreach (var mf in m.GetComponentsInChildren<MeshFilter>())
            {
                if (mf.sharedMesh == null) continue;
                var mb = mf.sharedMesh.bounds;
                for (int i = 0; i < 8; i++)
                {
                    var c = mb.center + Vector3.Scale(mb.extents, new Vector3((i & 1) == 0 ? -1 : 1, (i & 2) == 0 ? -1 : 1, (i & 4) == 0 ? -1 : 1));
                    var p = mt.InverseTransformPoint(mf.transform.TransformPoint(c));
                    if (!any) { b = new Bounds(p, Vector3.zero); any = true; } else b.Encapsulate(p);
                }
            }
            if (!any) return;
            Quaternion turn = Quaternion.identity;
            if (h.lengthwise)
            {
                // the longest side becomes the grip's length axis (+Y), held a third of the way along
                Vector3 axis = b.size.x >= b.size.y && b.size.x >= b.size.z ? Vector3.right : b.size.z >= b.size.y ? Vector3.forward : Vector3.up;
                turn = Quaternion.FromToRotation(axis, Vector3.up);
            }
            // a flat thing (a coil of rope, a loaf, a plate) lying on its back would ring the fist like a cuff: stood on its
            // edge it shows its face to the front (the grip's X runs front–back), held by its top rim
            bool flat = !h.lengthwise && b.size.y < 0.6f * Mathf.Max(b.size.x, b.size.z);
            if (flat) turn = Quaternion.Euler(0f, 0f, 90f) * (b.size.x >= b.size.z ? Quaternion.Euler(0f, 90f, 0f) : Quaternion.identity);
            mt.localRotation = turn;
            Vector3 centre = mt.localRotation * Vector3.Scale(b.center, mt.localScale);
            float along = h.lengthwise ? h.length * 0.3f : 0f;
            if (!h.lengthwise)
            {
                // hanging under the fist (a chibi fist is ~0.2 m and would swallow it), a little to the front
                float tall = Mathf.Abs((mt.localRotation * Vector3.Scale(b.size, mt.localScale)).y);
                along = -(tall * 0.5f + 0.07f);
            }
            Vector3 front = right ? Vector3.left : Vector3.right;   // the grip's X runs back (right hand) or front (left)
            mt.localPosition = -centre + Vector3.up * along + (h.lengthwise ? Vector3.zero : front * 0.04f);
            Align(g, root.transform, h.lengthwise ? 55f : 0f, right);
        }

        // ------------------------------------------------------------------ building

        /// <summary>Equip a character visual (any root that contains the arm bones) with these items.</summary>
        public static void Dress(GameObject root, ItemDefinition weapon, ItemDefinition offHand) => Dress(root, weapon, offHand, true);

        /// <summary>Same; without <paramref name="knifeWhenUnarmed"/> the KayKit body's own knife never shows (the hero).</summary>
        public static void Dress(GameObject root, ItemDefinition weapon, ItemDefinition offHand, bool knifeWhenUnarmed)
        {
            KayKitRig.Ensure(root);
            Transform armR = null, armL = null;
            foreach (var t in root.GetComponentsInChildren<Transform>(true))
            {
                if (t.name == "arm-right") armR = t;
                else if (t.name == "arm-left") armL = t;
            }
            if (armR == null || armL == null) return;
            // the old fixed sword baked into the visual prefab
            foreach (Transform c in armR) if (c.name == "Sword") c.gameObject.SetActive(false);
            // the knife the KayKit body carries in its right hand slot: not there when a weapon is
            foreach (var t in root.GetComponentsInChildren<Transform>(true))
                if (t.name.EndsWith("_Knife") && t.parent != null && t.parent.name.StartsWith("handslot")) t.gameObject.SetActive(weapon == null && knifeWhenUnarmed);
            Clear(armR, "Grip R"); Clear(armL, "Grip L");
            if (weapon != null) { var g = Grip(armR, "Grip R", RightFist, true); float p = Build(weapon, g, true); Align(g, root.transform, p, true); }
            if (offHand != null) { var g = Grip(armL, "Grip L", LeftFist, false); float p = Build(offHand, g, false); Align(g, root.transform, p, false); }
            // a two-hander is held in both hands, across the body (2026-11-18): the KayKit stance over the arms
            var anim = root.GetComponentInChildren<Animator>(true);
            if (anim != null)
            {
                bool both = weapon != null && CharacterAnimator.AttackKindFor(weapon) == CharacterAnimator.AttackKind.TwoHanded;
                var pose = anim.GetComponent<TwoHandPose>();
                if (both && pose == null) anim.gameObject.AddComponent<TwoHandPose>();
                else if (!both && pose != null) Destroy(pose);
            }
        }

        /// <summary>Same, by item id (cutscene actors).</summary>
        public static void Dress(GameObject root, string weaponId, string offHandId)
        {
            Services.TryGet(out GameDatabase db);
            Dress(root, db != null && !string.IsNullOrEmpty(weaponId) ? db.FindItem(weaponId) : null,
                        db != null && !string.IsNullOrEmpty(offHandId) ? db.FindItem(offHandId) : null);
        }

        static void Align(Transform grip, Transform body, float pitch, bool right)
        {
            var a = grip.gameObject.AddComponent<GripAligner>();
            a.body = body; a.pitch = pitch; a.right = right;
            var proxy = grip.parent != null ? grip.parent.GetComponent<RigProxy>() : null;
            a.followHand = proxy != null && proxy.hasFist;
        }

        static void Clear(Transform arm, string name)
        {
            for (int i = arm.childCount - 1; i >= 0; i--)
                if (arm.GetChild(i).name == name) Destroy(arm.GetChild(i).gameObject);
        }

        /// <summary>A grip at the fist with world-metre scale; its +Y is the item's length axis.</summary>
        static Transform Grip(Transform arm, string name, Vector3 fist, bool right)
        {
            var g = new GameObject(name).transform;
            g.SetParent(arm, false);
            var proxy = arm.GetComponent<RigProxy>();
            if (proxy != null && proxy.hasFist) { g.localPosition = proxy.fist; g.localScale = proxy.gearScale; return g; }   // a KayKit hand: the proxy is the fist
            g.localPosition = fist;
            float s = arm.lossyScale.x > 0.0001f ? 1f / arm.lossyScale.x : 1f;
            g.localScale = Vector3.one * s;
            return g;
        }

        static Material Mat(Color c, float emission = 0f) => Core.RuntimeMaterials.SharedLit(c, 0.35f, 0f, emission);

        static readonly Color Wood = new Color(0.45f, 0.3f, 0.17f), DarkWood = new Color(0.26f, 0.17f, 0.1f);
        static readonly Color Iron = new Color(0.62f, 0.64f, 0.68f), Steel = new Color(0.78f, 0.8f, 0.84f), Leather = new Color(0.36f, 0.22f, 0.13f);

        static GameObject Part(PrimitiveType type, Transform parent, Vector3 pos, Vector3 scale, Material m, Vector3 euler = default(Vector3))
        {
            var g = GameObject.CreatePrimitive(type);
            Object.Destroy(g.GetComponent<Collider>());
            g.transform.SetParent(parent, false);
            g.transform.localPosition = pos; g.transform.localScale = scale; g.transform.localRotation = Quaternion.Euler(euler);
            var r = g.GetComponent<Renderer>(); r.sharedMaterial = m;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
            return g;
        }

        static GameObject Kit(GameObject prefab, Transform parent, Vector3 pos, Vector3 euler, float length)
        {
            if (prefab == null) return null;
            var g = Object.Instantiate(prefab, parent);
            g.transform.localPosition = pos; g.transform.localRotation = Quaternion.Euler(euler);
            // scale so the model's longest side is `length` metres
            var rs = g.GetComponentsInChildren<Renderer>();
            if (rs.Length > 0)
            {
                Bounds b = rs[0].bounds; foreach (var r in rs) b.Encapsulate(r.bounds);
                float longest = Mathf.Max(b.size.x, Mathf.Max(b.size.y, b.size.z));
                if (longest > 0.0001f) g.transform.localScale *= length / longest;
            }
            foreach (var c in g.GetComponentsInChildren<Collider>()) Object.Destroy(c);
            return g;
        }

        /// <summary>How far a modelled weapon tips forward in the fist (staffs and long hafts stand up straighter).</summary>
        static float ModelPitch(string id) => id.Contains("staff") ? 8f : id.Contains("axe") || id.Contains("maul") ? 30f : id.Contains("pickaxe") ? 35f : id.Contains("sabre") ? 45f : id.Contains("mossfang") ? 70f : 50f;

        static float Build(ItemDefinition d, Transform grip, bool right)
        {
            var hm = HeldModels.Get();
            string id = d.id;
            float pitch = d.category == ItemCategory.Weapon ? 55f : 0f;
            var model = Resources.Load<GameObject>("HeldWeapons/" + id);
            if (model != null)
            {
                var g = Object.Instantiate(model, grip);
                g.transform.localPosition = Vector3.zero; g.transform.localRotation = Quaternion.identity;
                foreach (var c in g.GetComponentsInChildren<Collider>()) Object.Destroy(c);
                if (id.Contains("rootheart"))
                {
                    var l = new GameObject("Crystal Glow").AddComponent<Light>(); l.transform.SetParent(g.transform, false); l.transform.localPosition = new Vector3(0f, 1.4f, 0f);
                    l.type = LightType.Point; l.color = new Color(0.45f, 1f, 0.55f); l.range = 3f; l.intensity = 1.1f; l.shadows = LightShadows.None;
                }
                if (id.Contains("crystal"))
                {
                    var l = new GameObject("Crystal Glow").AddComponent<Light>(); l.transform.SetParent(g.transform, false); l.transform.localPosition = new Vector3(0f, 1.47f, 0f);
                    l.type = LightType.Point; l.color = new Color(0.5f, 0.75f, 1f); l.range = 3f; l.intensity = 1.1f; l.shadows = LightShadows.None;
                }
                return ModelPitch(id);
            }
            switch (id)
            {
                case "item_worn_shortsword":
                    pitch = 50f;
                    if (Kit(hm != null ? hm.sword : null, grip, new Vector3(0f, 0.04f, 0f), Vector3.zero, 0.78f) == null) Blade(grip, 0.62f, 0.07f, Iron);
                    break;
                case "item_duelist_sabre":
                    pitch = 45f;
                    Blade(grip, 0.78f, 0.05f, Steel, 8f);
                    break;
                case "item_rondel_dagger":
                    pitch = 70f;
                    Blade(grip, 0.36f, 0.04f, Steel);
                    break;
                case "item_hunting_spear":
                    pitch = 12f;
                    if (Kit(hm != null ? hm.spear : null, grip, new Vector3(0f, 0.2f, 0f), Vector3.zero, 1.75f) == null) Pole(grip, 1.7f, Wood, Iron, 0.18f);
                    break;
                case "item_iron_mace":
                    pitch = 40f;
                    Part(PrimitiveType.Cylinder, grip, new Vector3(0f, 0.2f, 0f), new Vector3(0.05f, 0.3f, 0.05f), Mat(Wood));
                    Part(PrimitiveType.Sphere, grip, new Vector3(0f, 0.5f, 0f), new Vector3(0.16f, 0.16f, 0.16f), Mat(Iron));
                    for (int i = 0; i < 4; i++) Part(PrimitiveType.Cube, grip, new Vector3(0f, 0.5f, 0f), new Vector3(0.22f, 0.12f, 0.03f), Mat(Iron), new Vector3(0f, i * 45f, 0f));
                    break;
                case "item_warhammer":
                    pitch = 25f;
                    Part(PrimitiveType.Cylinder, grip, new Vector3(0f, 0.32f, 0f), new Vector3(0.055f, 0.5f, 0.055f), Mat(DarkWood));
                    Part(PrimitiveType.Cube, grip, new Vector3(0f, 0.8f, 0f), new Vector3(0.36f, 0.17f, 0.17f), Mat(Iron));
                    Part(PrimitiveType.Cube, grip, new Vector3(0f, 0.8f, 0f), new Vector3(0.4f, 0.06f, 0.06f), Mat(Steel));
                    break;
                case "item_apprentice_staff":
                    pitch = 8f;
                    Part(PrimitiveType.Cylinder, grip, new Vector3(0f, 0.22f, 0f), new Vector3(0.045f, 0.75f, 0.045f), Mat(Wood));
                    Part(PrimitiveType.Sphere, grip, new Vector3(0f, 1.0f, 0f), new Vector3(0.13f, 0.13f, 0.13f), Mat(new Color(0.55f, 0.6f, 1f), 2.5f));
                    break;
                case "item_ember_staff":
                    pitch = 8f;
                    Part(PrimitiveType.Cylinder, grip, new Vector3(0f, 0.22f, 0f), new Vector3(0.05f, 0.75f, 0.05f), Mat(DarkWood));
                    Part(PrimitiveType.Cylinder, grip, new Vector3(0f, 0.92f, 0f), new Vector3(0.12f, 0.03f, 0.12f), Mat(Iron));
                    var orb = Part(PrimitiveType.Sphere, grip, new Vector3(0f, 1.04f, 0f), new Vector3(0.16f, 0.16f, 0.16f), Mat(new Color(1f, 0.45f, 0.12f), 4f));
                    var l = orb.AddComponent<Light>(); l.type = LightType.Point; l.color = new Color(1f, 0.55f, 0.25f); l.range = 3f; l.intensity = 1.2f; l.shadows = LightShadows.None;
                    break;
                case "item_wooden_shield":
                    if (Kit(hm != null ? hm.shieldRound : null, grip, new Vector3(0f, 0.05f, -0.08f), new Vector3(0f, 200f, 0f), 0.62f) == null) ShieldDisc(grip, 0.6f, Wood);
                    break;
                case "item_kite_shield":
                    if (Kit(hm != null ? hm.shieldRect : null, grip, new Vector3(0f, 0.05f, -0.08f), new Vector3(0f, 200f, 0f), 0.85f) == null) ShieldDisc(grip, 0.8f, Iron);
                    break;
                case "item_torch":
                    Part(PrimitiveType.Cylinder, grip, new Vector3(0f, 0.18f, 0f), new Vector3(0.045f, 0.24f, 0.045f), Mat(Wood));
                    Part(PrimitiveType.Cylinder, grip, new Vector3(0f, 0.42f, 0f), new Vector3(0.07f, 0.05f, 0.07f), Mat(Leather));
                    Flame(grip, new Vector3(0f, 0.5f, 0f));
                    break;
                case "item_lantern":
                    if (Kit(hm != null ? hm.lantern : null, grip, new Vector3(0f, -0.2f, 0f), Vector3.zero, 0.34f) == null)
                        Part(PrimitiveType.Cube, grip, new Vector3(0f, 0f, 0.12f), new Vector3(0.18f, 0.24f, 0.18f), Mat(new Color(1f, 0.8f, 0.4f), 2f));
                    break;
                // ---- Saltreach (Chapter III)
                case "item_harpoon":
                    // a whaler's harpoon: long ash shaft, rope lashing, a barbed iron head
                    pitch = 14f;
                    Part(PrimitiveType.Cylinder, grip, new Vector3(0f, 0.45f, 0f), new Vector3(0.05f, 0.95f, 0.05f), Mat(Wood));
                    for (int i = 0; i < 3; i++) Part(PrimitiveType.Cylinder, grip, new Vector3(0f, 1.05f + i * 0.05f, 0f), new Vector3(0.065f, 0.018f, 0.065f), Mat(new Color(0.72f, 0.62f, 0.42f)));
                    Part(PrimitiveType.Cube, grip, new Vector3(0f, 1.52f, 0f), new Vector3(0.05f, 0.34f, 0.018f), Mat(Iron), new Vector3(0f, 45f, 0f));
                    Part(PrimitiveType.Cube, grip, new Vector3(0.05f, 1.42f, 0f), new Vector3(0.025f, 0.14f, 0.015f), Mat(Iron), new Vector3(0f, 0f, 35f));
                    Part(PrimitiveType.Cube, grip, new Vector3(-0.05f, 1.42f, 0f), new Vector3(0.025f, 0.14f, 0.015f), Mat(Iron), new Vector3(0f, 0f, -35f));
                    break;
                case "item_boathook":
                    // a boathook: a pole with a spike and a curled hook
                    pitch = 14f;
                    Part(PrimitiveType.Cylinder, grip, new Vector3(0f, 0.4f, 0f), new Vector3(0.045f, 0.85f, 0.045f), Mat(DarkWood));
                    Part(PrimitiveType.Cube, grip, new Vector3(0f, 1.33f, 0f), new Vector3(0.03f, 0.2f, 0.03f), Mat(Iron));
                    Part(PrimitiveType.Cube, grip, new Vector3(0.07f, 1.26f, 0f), new Vector3(0.14f, 0.03f, 0.03f), Mat(Iron));
                    Part(PrimitiveType.Cube, grip, new Vector3(0.13f, 1.2f, 0f), new Vector3(0.03f, 0.12f, 0.03f), Mat(Iron));
                    break;
                case "item_sailors_cutlass":
                    // a cutlass: short, broad, curved, with a brass basket guard
                    pitch = 45f;
                    Blade(grip, 0.62f, 0.08f, Steel, 10f);
                    Part(PrimitiveType.Sphere, grip, new Vector3(0f, 0.0f, 0.04f), new Vector3(0.12f, 0.16f, 0.06f), Mat(new Color(0.8f, 0.62f, 0.28f)));
                    break;
                case "item_anchor_shield":
                    // round iron-rimmed shield with an anchor on its face
                    ShieldDisc(grip, 0.66f, new Color(0.22f, 0.3f, 0.38f));
                    Part(PrimitiveType.Cube, grip, new Vector3(-0.075f, 0.12f, 0f), new Vector3(0.012f, 0.32f, 0.04f), Mat(Iron));
                    Part(PrimitiveType.Cube, grip, new Vector3(-0.075f, 0.24f, 0f), new Vector3(0.012f, 0.03f, 0.16f), Mat(Iron));
                    Part(PrimitiveType.Cube, grip, new Vector3(-0.075f, -0.02f, 0f), new Vector3(0.012f, 0.04f, 0.22f), Mat(Iron));
                    break;
                case "item_storm_lantern":
                    // a ship's storm lantern: brass cage, a glass chimney, a ring on top
                    Part(PrimitiveType.Cylinder, grip, new Vector3(0f, -0.08f, 0.1f), new Vector3(0.16f, 0.02f, 0.16f), Mat(new Color(0.7f, 0.55f, 0.25f)));
                    Part(PrimitiveType.Cylinder, grip, new Vector3(0f, -0.2f, 0.1f), new Vector3(0.12f, 0.1f, 0.12f), Mat(new Color(1f, 0.82f, 0.45f), 2.2f));
                    Part(PrimitiveType.Cylinder, grip, new Vector3(0f, -0.32f, 0.1f), new Vector3(0.17f, 0.025f, 0.17f), Mat(new Color(0.7f, 0.55f, 0.25f)));
                    Part(PrimitiveType.Cylinder, grip, new Vector3(0f, 0.0f, 0.1f), new Vector3(0.06f, 0.06f, 0.06f), Mat(new Color(0.55f, 0.42f, 0.2f)));
                    break;
                case "item_fishing_rod":
                    pitch = 30f;
                    Part(PrimitiveType.Cylinder, grip, new Vector3(0f, 0.6f, 0f), new Vector3(0.03f, 1.1f, 0.03f), Mat(new Color(0.42f, 0.3f, 0.18f)));
                    Part(PrimitiveType.Cylinder, grip, new Vector3(0.05f, 0.05f, 0f), new Vector3(0.09f, 0.02f, 0.09f), Mat(Iron), new Vector3(0f, 0f, 90f));
                    break;
                case "item_sunscar_map":
                case "item_hollow_map":
                    // a rolled map: parchment scroll with two dark caps
                    Part(PrimitiveType.Cylinder, grip, new Vector3(0f, 0.08f, 0.02f), new Vector3(0.07f, 0.17f, 0.07f), Mat(new Color(0.88f, 0.8f, 0.6f)));
                    Part(PrimitiveType.Cylinder, grip, new Vector3(0f, 0.25f, 0.02f), new Vector3(0.085f, 0.012f, 0.085f), Mat(DarkWood));
                    Part(PrimitiveType.Cylinder, grip, new Vector3(0f, -0.09f, 0.02f), new Vector3(0.085f, 0.012f, 0.085f), Mat(DarkWood));
                    break;
                default:
                    // unknown gear: a generic blade for weapons, a small shield for anything else in the off hand
                    if (d.category == ItemCategory.Weapon) Blade(grip, 0.6f, 0.06f, Iron);
                    else if (d.slot == EquipSlot.OffHand && !d.IsLight) ShieldDisc(grip, 0.55f, Wood);
                    break;
            }
            return pitch;
        }

        static void Blade(Transform grip, float length, float width, Color c, float curve = 0f)
        {
            Part(PrimitiveType.Cube, grip, new Vector3(0f, -0.04f, 0f), new Vector3(0.035f, 0.14f, 0.035f), Mat(Leather));     // grip
            Part(PrimitiveType.Cube, grip, new Vector3(0f, 0.04f, 0f), new Vector3(width * 2.6f, 0.03f, 0.05f), Mat(Iron));    // guard
            var blade = Part(PrimitiveType.Cube, grip, new Vector3(0f, 0.06f + length * 0.5f, 0f), new Vector3(width, length, 0.015f), Mat(c));
            if (curve != 0f) blade.transform.localRotation = Quaternion.Euler(0f, 0f, curve);
        }

        static void Pole(Transform grip, float length, Color shaft, Color tip, float tipLen)
        {
            Part(PrimitiveType.Cylinder, grip, new Vector3(0f, length * 0.25f, 0f), new Vector3(0.045f, length * 0.5f, 0.045f), Mat(shaft));
            Part(PrimitiveType.Cube, grip, new Vector3(0f, length * 0.75f + tipLen * 0.5f, 0f), new Vector3(0.07f, tipLen, 0.02f), Mat(tip), new Vector3(0f, 45f, 0f));
        }

        static void ShieldDisc(Transform grip, float size, Color c)
        {
            Part(PrimitiveType.Cylinder, grip, new Vector3(-0.06f, 0.1f, 0f), new Vector3(size, 0.02f, size), Mat(c), new Vector3(0f, 0f, 90f));
        }

        static void Flame(Transform grip, Vector3 pos)
        {
            var go = new GameObject("Flame");
            go.transform.SetParent(grip, false); go.transform.localPosition = pos;
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = ps.main; main.loop = true; main.startLifetime = new ParticleSystem.MinMaxCurve(0.25f, 0.45f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.2f, 0.6f); main.startSize = new ParticleSystem.MinMaxCurve(0.12f, 0.22f);
            main.simulationSpace = ParticleSystemSimulationSpace.World; main.maxParticles = 40; main.gravityModifier = -0.15f;
            main.scalingMode = ParticleSystemScalingMode.Shape;
            var em = ps.emission; em.rateOverTime = 40f;
            var sh = ps.shape; sh.shapeType = ParticleSystemShapeType.Sphere; sh.radius = 0.03f;
            var col = ps.colorOverLifetime; col.enabled = true;
            var g = new Gradient();
            g.SetKeys(new[] { new GradientColorKey(new Color(1f, 0.9f, 0.6f), 0f), new GradientColorKey(new Color(1f, 0.5f, 0.15f), 0.5f), new GradientColorKey(new Color(0.7f, 0.15f, 0.05f), 1f) },
                      new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.15f), new GradientAlphaKey(0f, 1f) });
            col.color = g;
            var sz = ps.sizeOverLifetime; sz.enabled = true; sz.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 1f, 1f, 0.2f));
            var tsa = ps.textureSheetAnimation; tsa.enabled = true; tsa.numTilesX = 4; tsa.numTilesY = 4;
            tsa.frameOverTime = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 0f, 1f, 1f));
            var r = go.GetComponent<ParticleSystemRenderer>();
            r.sharedMaterial = VFX.VfxAssets.Mat(VFX.VfxAssets.Flame, VFX.VfxBlend.Additive, 2.4f);
            ps.Play();
        }
    }
}
