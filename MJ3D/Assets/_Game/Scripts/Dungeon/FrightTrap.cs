using System.Collections;
using Ashvale.Audio;
using Ashvale.Player;
using Ashvale.Survival;
using UnityEngine;

namespace Ashvale.Dungeon
{
    public enum FrightKind { Plank, Corpse, DoorSlam, Porthole, GhostThrough, Hanged }

    /// <summary>
    /// A jumpscare in the galleon's hold (Chapter IV). Nothing here hurts — it costs sanity and strikes you with Fear (2 s): a plank gives way under
    /// you (−8), a body drops out of a hatch above (−12), a door slams and the lamp by it goes out (−5), a face
    /// looks in at a porthole and is gone (−8), a ghost runs straight through you (−10), a hanged sailor swings out of
    /// the dark into your face (−12). Each one fires once per visit, with a sound sting and a short camera jolt.
    /// </summary>
    public class FrightTrap : MonoBehaviour
    {
        public FrightKind kind;
        /// <summary>World direction toward the nearest wall (for the porthole, the door, where the ghost comes from).</summary>
        public Vector3 wallDir = Vector3.forward;
        public float wallDist = 2f;
        public float triggerRadius = 1.6f;

        bool fired;
        Transform prop;
        Light lamp;
        static Material glow, paleGlow, dead;

        public static readonly float[] Cost = { 8f, 12f, 5f, 8f, 10f, 12f };

        static Material Glow(Color c)
        {
            var m = new Material(Core.ShaderLibrary.Unlit);
            m.SetColor("_BaseColor", c);
            return m;
        }

        void Start()
        {
            if (glow == null) glow = Glow(new Color(1f, 0.72f, 0.38f));
            if (paleGlow == null) paleGlow = Glow(new Color(0.78f, 0.86f, 0.82f));
            if (dead == null) dead = Glow(new Color(0.06f, 0.05f, 0.045f));
            Prepare();
        }

        void Update()
        {
            if (fired) return;
            var hero = Hero.Current;
            if (hero == null || !hero.IsAlive || Cinematics.Cutscene.Active) return;
            Vector3 d = hero.transform.position - transform.position;
            if (Mathf.Abs(d.y) > 2.5f) return;
            d.y = 0f;
            float r = kind == FrightKind.Porthole ? triggerRadius + 1.4f : triggerRadius;
            if (d.sqrMagnitude > r * r) return;
            fired = true;
            StartCoroutine(Fire(hero));
        }

        Vector3 Along(Vector3 v) => Quaternion.LookRotation(wallDir) * v;

        /// <summary>What's there before it fires (a loose plank, an open door and its lamp, a porthole).</summary>
        void Prepare()
        {
            var wood = new Color(0.27f, 0.2f, 0.14f);
            switch (kind)
            {
                case FrightKind.Plank:
                {
                    var turn = Quaternion.Euler(0f, Random.Range(-8f, 8f), 1.5f);
                    var plank = World.PropModels.Local(Model + "GL_FrightPlank", transform, new Vector3(0f, 0.03f, 0f), turn);
                    prop = plank != null ? plank.transform : PropFactory.Primitive(PrimitiveType.Cube, "Loose Plank", transform, new Vector3(0f, 0.03f, 0f), new Vector3(0.45f, 0.05f, 1.9f), new Color(0.3f, 0.24f, 0.17f)).transform;
                    prop.localRotation = turn;
                    break;
                }
                case FrightKind.DoorSlam:
                {
                    // a door standing open against the wall, and a lantern burning beside it
                    var hinge = new GameObject("Door Hinge").transform;
                    hinge.SetParent(transform, false);
                    hinge.position = transform.position + wallDir * (wallDist - 0.35f) + Along(Vector3.right) * 0.9f;
                    hinge.rotation = Quaternion.LookRotation(-wallDir) * Quaternion.Euler(0f, 90f, 0f);
                    if (World.PropModels.Local(Model + "GL_CabinDoor", hinge) == null)
                    {
                        PropFactory.Primitive(PrimitiveType.Cube, "Door", hinge, new Vector3(-0.85f, 1.15f, 0f), new Vector3(1.7f, 2.3f, 0.1f), wood);
                        PropFactory.Primitive(PrimitiveType.Cube, "Band", hinge, new Vector3(-0.85f, 1.8f, 0.06f), new Vector3(1.6f, 0.1f, 0.03f), new Color(0.15f, 0.14f, 0.13f));
                        PropFactory.Primitive(PrimitiveType.Cube, "Band", hinge, new Vector3(-0.85f, 0.5f, 0.06f), new Vector3(1.6f, 0.1f, 0.03f), new Color(0.15f, 0.14f, 0.13f));
                    }
                    prop = hinge;
                    var l = new GameObject("Lantern").transform;
                    l.SetParent(transform, false);
                    l.position = transform.position + wallDir * (wallDist - 0.3f) + Along(Vector3.left) * 1.1f + Vector3.up * 1.9f;
                    l.rotation = Quaternion.LookRotation(-wallDir);
                    if (World.PropModels.Local(Model + "GL_WallLantern", l) == null)
                    {
                        var box = PropFactory.Primitive(PrimitiveType.Cube, "Glass", l, Vector3.zero, new Vector3(0.22f, 0.3f, 0.22f), Color.white);
                        box.GetComponent<Renderer>().sharedMaterial = glow;
                        PropFactory.Primitive(PrimitiveType.Cube, "Cap", l, new Vector3(0f, 0.19f, 0f), new Vector3(0.26f, 0.06f, 0.26f), new Color(0.12f, 0.11f, 0.1f));
                    }
                    lamp = new GameObject("Light").AddComponent<Light>();
                    lamp.transform.SetParent(l, false);
                    lamp.type = LightType.Point; lamp.color = new Color(1f, 0.66f, 0.36f); lamp.intensity = 1.4f; lamp.range = 7f; lamp.shadows = LightShadows.None;
                    break;
                }
                case FrightKind.Porthole:
                {
                    var p = new GameObject("Porthole").transform;
                    p.SetParent(transform, false);
                    p.position = transform.position + wallDir * (wallDist - 0.06f) + Vector3.up * 1.6f;
                    p.rotation = Quaternion.LookRotation(-wallDir);
                    if (World.PropModels.Local(Model + "GL_Porthole", p) == null)
                    {
                        var rim = PropFactory.Primitive(PrimitiveType.Cylinder, "Rim", p, Vector3.zero, new Vector3(0.75f, 0.04f, 0.75f), new Color(0.48f, 0.38f, 0.2f));
                        rim.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
                        var glass = PropFactory.Primitive(PrimitiveType.Cylinder, "Glass", p, new Vector3(0f, 0f, 0.02f), new Vector3(0.6f, 0.02f, 0.6f), new Color(0.03f, 0.04f, 0.05f));
                        glass.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
                    }
                    // the face behind the glass, hidden until it looks in
                    var face = new GameObject("Face").transform;
                    face.SetParent(p, false);
                    face.localPosition = new Vector3(0f, 0f, 0.035f);
                    var head = PropFactory.Primitive(PrimitiveType.Sphere, "Head", face, Vector3.zero, new Vector3(0.42f, 0.5f, 0.04f), Color.white);
                    head.GetComponent<Renderer>().sharedMaterial = paleGlow;
                    PropFactory.Primitive(PrimitiveType.Sphere, "Eye", face, new Vector3(-0.09f, 0.07f, 0.03f), new Vector3(0.1f, 0.12f, 0.02f), Color.black);
                    PropFactory.Primitive(PrimitiveType.Sphere, "Eye", face, new Vector3(0.09f, 0.07f, 0.03f), new Vector3(0.1f, 0.12f, 0.02f), Color.black);
                    PropFactory.Primitive(PrimitiveType.Sphere, "Mouth", face, new Vector3(0f, -0.13f, 0.03f), new Vector3(0.12f, 0.16f, 0.02f), Color.black);
                    face.gameObject.SetActive(false);
                    prop = face;
                    break;
                }
            }
        }

        IEnumerator Fire(Hero hero)
        {
            var mind = hero.GetComponent<HeroSanity>();
            float cost = Cost[(int)kind];
            switch (kind)
            {
                case FrightKind.Plank:
                {
                    AudioDirector.Play(SfxKind.Creak, 1f, 1.3f, transform.position);
                    AudioDirector.Play(SfxKind.Thud, 0.8f, 1.2f, transform.position);
                    FearEffect.Strike(hero, transform.position); if (mind != null) mind.Fright(cost, "A plank gives way under you — you catch yourself on the edge of the hole.");
                    hero.Movement.Stop();
                    bool had = hero.Movement.AcceptInput;
                    hero.Movement.AcceptInput = false;
                    var hole = PropFactory.Primitive(PrimitiveType.Cube, "Hole", transform, new Vector3(0f, 0.012f, 0f), new Vector3(0.5f, 0.01f, 1.9f), new Color(0.01f, 0.01f, 0.01f));
                    hole.transform.localRotation = prop != null ? prop.localRotation : Quaternion.identity;
                    for (float t = 0f; t < 0.6f && prop != null; t += Time.deltaTime)
                    {
                        prop.localPosition += Vector3.down * Time.deltaTime * 4f * (0.3f + t);
                        prop.localRotation *= Quaternion.Euler(Time.deltaTime * 140f, 0f, 0f);
                        yield return null;
                    }
                    if (prop != null) prop.gameObject.SetActive(false);
                    yield return new WaitForSeconds(0.25f);
                    if (hero != null && hero.IsAlive) hero.Movement.AcceptInput = had || hero.Movement.AcceptInput;
                    break;
                }
                case FrightKind.Corpse:
                {
                    Vector3 fwd = hero.transform.forward; fwd.y = 0f; if (fwd.sqrMagnitude < 0.01f) fwd = Vector3.forward;
                    Vector3 land = hero.transform.position + fwd.normalized * 1.3f;
                    var b = Body("Drowned Body", new Color(0.42f, 0.47f, 0.44f));
                    b.position = land + Vector3.up * 5.5f;
                    b.rotation = Quaternion.LookRotation(fwd) * Quaternion.Euler(0f, 0f, 70f);
                    AudioDirector.Play(SfxKind.Creak, 0.6f, 1.4f, b.position);
                    for (float t = 0f; t < 0.42f; t += Time.deltaTime)
                    {
                        b.position = Vector3.Lerp(land + Vector3.up * 5.5f, land + Vector3.up * 0.25f, (t / 0.42f) * (t / 0.42f));
                        b.rotation *= Quaternion.Euler(Time.deltaTime * 160f, 0f, 0f);
                        yield return null;
                    }
                    b.position = land + Vector3.up * 0.22f;
                    b.rotation = Quaternion.LookRotation(fwd) * Quaternion.Euler(90f, 0f, 20f);
                    AudioDirector.Play(SfxKind.Thud, 1f, 0.85f, land);
                    FearEffect.Strike(hero, transform.position); if (mind != null) mind.Fright(cost, "A body drops out of the hatch above — right in front of you. Its eyes are open.");
                    break;
                }
                case FrightKind.DoorSlam:
                {
                    AudioDirector.Play(SfxKind.Creak, 0.7f, 1.6f, transform.position);
                    for (float t = 0f; t < 0.22f && prop != null; t += Time.deltaTime)
                    {
                        prop.localRotation *= Quaternion.Euler(0f, -Time.deltaTime * 90f / 0.22f, 0f);
                        yield return null;
                    }
                    AudioDirector.Play(SfxKind.Thud, 1f, 1.1f, transform.position);
                    FearEffect.Strike(hero, transform.position); if (mind != null) mind.Fright(cost, "The door slams. The lamp beside it gutters... and goes out.");
                    for (int i = 0; i < 5 && lamp != null; i++)
                    {
                        lamp.intensity = i % 2 == 0 ? 0.2f : 1.1f;
                        yield return new WaitForSeconds(0.08f + i * 0.04f);
                    }
                    if (lamp != null)
                    {
                        lamp.enabled = false;
                        var g = lamp.transform.parent.Find("Glass");
                        if (g != null) g.GetComponent<Renderer>().sharedMaterial = dead;
                        else World.PropModels.Swap(lamp.transform.parent.gameObject, "GL_LanternGlow", dead);   // the model's glass goes dark
                    }
                    break;
                }
                case FrightKind.Porthole:
                {
                    if (prop == null) break;
                    prop.gameObject.SetActive(true);
                    AudioDirector.Play(SfxKind.Whisper, 0.9f, 0.7f, prop.position);
                    FearEffect.Strike(hero, transform.position); if (mind != null) mind.Fright(cost, "A white face at the porthole, looking in at you — then there's only black glass.");
                    yield return new WaitForSeconds(0.4f);
                    prop.gameObject.SetActive(false);
                    break;
                }
                case FrightKind.GhostThrough:
                {
                    Vector3 from = transform.position + wallDir * wallDist + Vector3.up * 0.2f;
                    Vector3 to = hero.transform.position - wallDir * 7f + Vector3.up * 0.2f;
                    var ghost = new GameObject("Running Ghost").transform;
                    ghost.SetParent(transform, false);
                    ghost.position = from;
                    AI.CreatureVisual.Build(AI.CreatureKind.Ghost, ghost, new Color(0.75f, 0.85f, 0.9f), 1f);
                    ghost.rotation = Quaternion.LookRotation(Flat(to - from));
                    AudioDirector.Play(SfxKind.Wail, 1f, 1.25f, hero.transform.position);
                    bool hit = false;
                    for (float t = 0f; t < 0.75f; t += Time.deltaTime)
                    {
                        ghost.position = Vector3.Lerp(from, to, t / 0.75f);
                        if (!hit && (ghost.position - hero.transform.position).sqrMagnitude < 1.2f)
                        {
                            hit = true;
                            FearEffect.Strike(hero, transform.position); if (mind != null) mind.Fright(cost, "Something cold runs straight through you — through you — and on into the wall.");
                        }
                        yield return null;
                    }
                    if (!hit && mind != null) mind.Fright(cost, "Something cold runs straight through you and on into the wall.");
                    Destroy(ghost.gameObject);
                    break;
                }
                case FrightKind.Hanged:
                {
                    Vector3 fwd = Flat(hero.transform.forward); if (fwd.sqrMagnitude < 0.01f) fwd = Vector3.forward;
                    Vector3 pivot = hero.transform.position + fwd * 1.6f + Vector3.up * 5.2f;
                    var swing = new GameObject("Gallows Rope").transform;
                    swing.SetParent(transform, false);
                    swing.position = pivot;
                    swing.rotation = Quaternion.LookRotation(-fwd);
                    // the rope down to the noose round his neck (the model's noose sits at 2.12 m; his neck is 2.33 m down)
                    if (World.PropModels.Local(Model + "GL_GallowsRope", swing, Vector3.zero, Quaternion.identity, new Vector3(1f, 1.1f, 1f)) == null)
                        PropFactory.Primitive(PrimitiveType.Cylinder, "Rope", swing, new Vector3(0f, -1.5f, 0f), new Vector3(0.04f, 1.5f, 0.04f), new Color(0.42f, 0.35f, 0.22f));
                    var b = Body("Hanged Sailor", new Color(0.4f, 0.45f, 0.42f));
                    b.SetParent(swing, false);
                    b.localPosition = new Vector3(0f, -3.95f, 0f);
                    b.localRotation = Quaternion.identity;
                    AudioDirector.Play(SfxKind.Creak, 1f, 0.75f, pivot);
                    // it comes swinging out of the dark above and behind, into your face, and keeps swinging
                    float start = -95f;
                    for (float t = 0f; t < 0.55f; t += Time.deltaTime)
                    {
                        swing.localRotation = Quaternion.LookRotation(-fwd) * Quaternion.Euler(Mathf.Lerp(start, 0f, Mathf.SmoothStep(0f, 1f, t / 0.55f)), 0f, 0f);
                        yield return null;
                    }
                    FearEffect.Strike(hero, transform.position); if (mind != null) mind.Fright(cost, "A hanged man swings out of the dark into your face, rope creaking.");
                    var sway = swing.gameObject.AddComponent<Sway>();
                    sway.baseRot = Quaternion.LookRotation(-fwd);
                    break;
                }
            }
        }

        const string Model = "Galleon/";

        static Vector3 Flat(Vector3 v) { v.y = 0f; return v.sqrMagnitude > 0.0001f ? v.normalized : Vector3.forward; }

        /// <summary>A dead sailor: grey skin, a torn shirt, slack limbs (the galleon's model; primitives if it's missing).</summary>
        Transform Body(string name, Color skin)
        {
            var root = new GameObject(name).transform;
            root.SetParent(transform, false);
            if (World.PropModels.Local(Model + "GL_DeadSailor", root) != null) return root;
            var shirt = new Color(0.36f, 0.33f, 0.28f);
            var breeches = new Color(0.17f, 0.17f, 0.2f);
            PropFactory.Primitive(PrimitiveType.Capsule, "Torso", root, new Vector3(0f, 1.25f, 0f), new Vector3(0.48f, 0.42f, 0.3f), shirt);
            PropFactory.Primitive(PrimitiveType.Sphere, "Head", root, new Vector3(0.05f, 1.86f, 0.02f), new Vector3(0.32f, 0.36f, 0.32f), skin).transform.localRotation = Quaternion.Euler(0f, 0f, 25f);
            PropFactory.Primitive(PrimitiveType.Capsule, "Arm L", root, new Vector3(-0.32f, 1.12f, 0f), new Vector3(0.14f, 0.38f, 0.14f), skin);
            PropFactory.Primitive(PrimitiveType.Capsule, "Arm R", root, new Vector3(0.32f, 1.12f, 0f), new Vector3(0.14f, 0.38f, 0.14f), skin);
            PropFactory.Primitive(PrimitiveType.Capsule, "Leg L", root, new Vector3(-0.12f, 0.42f, 0f), new Vector3(0.17f, 0.45f, 0.17f), breeches);
            PropFactory.Primitive(PrimitiveType.Capsule, "Leg R", root, new Vector3(0.12f, 0.42f, 0.03f), new Vector3(0.17f, 0.45f, 0.17f), breeches);
            return root;
        }

        /// <summary>Keeps a hanged body swinging slowly after it has come to rest.</summary>
        class Sway : MonoBehaviour
        {
            public Quaternion baseRot;
            float t;
            void Update() { t += Time.deltaTime; transform.localRotation = baseRot * Quaternion.Euler(Mathf.Sin(t * 1.4f) * 14f * Mathf.Exp(-t * 0.15f), 0f, Mathf.Sin(t * 0.9f) * 4f); }
        }
    }
}
