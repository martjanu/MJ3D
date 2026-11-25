using Ashvale.Core;
using Ashvale.Interaction;
using Ashvale.Player;
using Ashvale.World;
using UnityEngine;

namespace Ashvale.Wildwood
{
    /// <summary>
    /// Drinking in the forest (the user, 2026-11-10: "is there anywhere to get food and water in the wood?"; backlog 68):
    /// whenever the hero comes within a few steps of a river, a stream or a pool (<see cref="WildwoodWater"/>), a small
    /// drop mark appears at the water's edge nearest him. Click it: drink, and fill the waterskins (the same window as a
    /// town's fountain). The fen's standing water is foul: it can be drunk in need, and sickens; to carry it, boil it at
    /// a hidden camp's fire. One mark for the whole forest, moved to wherever he is.
    /// </summary>
    public class WaterEdge : MonoBehaviour, IInteractable
    {
        public const float ShowWithin = 5.5f;
        /// <summary>The mark stands at the nearest drinkable water from this far (m): a whole region.</summary>
        public const float SeenFrom = 1200f;
        /// <summary>The drop's picture (the springs' standing marks use it too: <see cref="WaterMark"/>).</summary>
        public static Texture2D DropTexture => Drop();
        static WaterEdge instance;
        static Texture2D dropTex;
        static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { instance = null; dropTex = null; }

        WildwoodWater water;
        MeshRenderer mr;
        SphereCollider col;
        Transform badge;
        MaterialPropertyBlock block;
        float nextLook;

        public float InteractRange => 3f;
        public Vector3 InteractPoint => transform.position;
        public bool CanInteract => water != null;
        /// <summary>The caves' river (the user, 2026-11-24: "make the water's click area smaller: if I light a fire I can't click
        /// on it"): only a click on the drop itself counts, its collider no bigger than the drop, and no near misses.</summary>
        public bool ExactOnly => water != null && water.dryAbove > 0f;

        /// <summary>The water beside the hero is the fen's (foul unless boiled).</summary>
        public static bool FoulNear => instance != null && instance.water != null && instance.water.foul && instance.mr.enabled;

        /// <summary>Makes the forest's one water mark (the manager calls it when a region begins).</summary>
        public static void Ensure(Transform parent)
        {
            WaterMark.AttachAll();   // (the springs' own standing marks, seen from anywhere)
            if (instance != null) return;
            var go = new GameObject("Water's Edge") { layer = LayerMask.NameToLayer("Interactable") };
            go.transform.SetParent(parent, false);
            instance = go.AddComponent<WaterEdge>();
        }

        void Awake()
        {
            col = gameObject.AddComponent<SphereCollider>();
            col.radius = 1.1f; col.center = Vector3.up * 0.6f; col.enabled = false;
            var b = new GameObject("Mark");
            badge = b.transform; badge.SetParent(transform, false); badge.localPosition = Vector3.up * 1.5f;
            var mf = b.AddComponent<MeshFilter>();
            var quad = new Mesh { name = "Drop Quad" };
            quad.vertices = new[] { new Vector3(-0.5f, -0.5f), new Vector3(-0.5f, 0.5f), new Vector3(0.5f, 0.5f), new Vector3(0.5f, -0.5f) };
            quad.uv = new[] { new Vector2(0f, 0f), new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(1f, 0f) };
            quad.triangles = new[] { 0, 1, 2, 0, 2, 3 };
            mf.sharedMesh = RuntimeAssetOwner.Own(gameObject, quad);
            mr = b.AddComponent<MeshRenderer>();
            mr.sharedMaterial = Resources.Load<Material>("Materials/HidingMark");
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; mr.receiveShadows = false;
            block = new MaterialPropertyBlock();
            block.SetTexture("_BaseMap", Drop());
            block.SetColor(BaseColorId, new Color(0.6f, 0.86f, 1f, 0.95f));
            mr.SetPropertyBlock(block);
            mr.enabled = false;
        }

        void OnDestroy() { if (instance == this) instance = null; }

        void LateUpdate()
        {
            var hero = Hero.Current;
            if (Time.time >= nextLook)
            {
                nextLook = Time.time + 0.2f;
                water = null;
                if (hero != null && hero.IsAlive && !Cinematics.Cutscene.Active && RoadCart.Riding == null && mr.sharedMaterial != null)
                {
                    // the nearest water he can drink, however far (the user, 2026-11-14: "the water marks must always be
                    // visible": the mark showed only within a few steps of the water)
                    float best = SeenFrom;
                    Vector3 at = Vector3.zero;
                    foreach (var w in WildwoodWater.Everything)
                    {
                        if (w == null || !w.isActiveAndEnabled) continue;
                        if (w.foul) continue;   // nobody drinks the fen (the user, 2026-11-14: "drinking from the bog is nonsense": its mark led him into the bog itself)
                        Vector3 p = w.Nearest(hero.transform.position);
                        float d = Vector3.Distance(new Vector3(p.x, 0f, p.z), new Vector3(hero.transform.position.x, 0f, hero.transform.position.z));
                        if (d < best) { best = d; water = w; at = p; }
                    }
                    if (water != null) transform.position = new Vector3(at.x, Mathf.Max(at.y, WildwoodGround.Y(at)), at.z);
                }
                // (the caves' river is everywhere: standing in it, the mark would sit on his head the whole way. He drinks and
                // fills from the edge, up on an islet or the planks, 2026-11-24)
                if (water != null && water.dryAbove > 0f && WildwoodWater.HeroIn) water = null;
                bool show = water != null;
                if (mr.enabled != show) { mr.enabled = show; col.enabled = show; }
            }
            if (!mr.enabled) return;
            var cam = Camera.main;
            if (cam != null) badge.rotation = Quaternion.LookRotation(cam.transform.forward, cam.transform.up);
            // the same size on the screen from anywhere, like the hiding places' marks
            float far = cam != null ? Vector3.Distance(cam.transform.position, badge.position) : 15f;
            float size = Mathf.Clamp(far / 15f, 1f, 70f);
            badge.localScale = Vector3.one * size * (0.85f + Mathf.Sin(Time.time * 2.2f) * 0.05f);
            badge.localPosition = Vector3.up * (1.5f + (size - 1f) * 0.5f);
            if (ExactOnly) { col.radius = 0.4f * size; col.center = badge.localPosition; }   // (the caves: only the drop itself, 2026-11-24)
            else { col.radius = 1.1f * Mathf.Min(size, 4f); col.center = badge.localPosition - Vector3.up * 0.9f; }
        }

        public void Interact(Hero hero)
        {
            if (water == null || hero == null || !hero.IsAlive) return;
            if (!water.foul)
            {
                EventBus.Publish(new ServiceRequestedEvent { serviceId = ServicePoint.Fountain, label = water.label, at = transform.position });
                return;
            }
            // the fen: brown, still, full of things. He can drink it if he must.
            if (!hero.TryGetComponent(out Survival.HeroDesertNeeds dn)) return;
            if (dn.Water >= 0.995f) { UIMessageEvent.Show("You're not thirsty. And this is fen water."); return; }
            dn.Drink(0.4f);
            Audio.AudioDirector.Play(Audio.SfxKind.Eat, 0.6f, 1.2f);
            if (hero.Status != null) hero.Status.ApplyPoison(2f, 6f, gameObject);
            UIMessageEvent.Show("Brown, warm, and it tastes of rot. Your stomach turns. Fen water wants boiling: a hidden camp's fire would do it.", new Color(0.75f, 0.8f, 0.55f));
        }

        /// <summary>At a hidden camp in the fen: boil its water and fill every waterskin.</summary>
        public static bool BoilAndFill(Hero hero)
        {
            int filled = hero != null && hero.TryGetComponent(out HeroInventory inv) ? inv.RefillDrinks() : 0;
            if (hero != null && hero.TryGetComponent(out Survival.HeroDesertNeeds dn)) dn.Drink(1f);
            Audio.AudioDirector.Play(Audio.SfxKind.Pour, 0.7f, 1f);   // water running into the skin
            UIMessageEvent.Show(filled > 0 ? "You boil fen water over the embers, drink your fill, and pour the rest into your waterskin" + (filled > 1 ? "s." : ".")
                                           : "You boil fen water over the embers and drink your fill.", new Color(0.6f, 0.85f, 1f));
            return true;
        }

        /// <summary>The badge: a dark disc with a pale rim and a drop of water on it.</summary>
        static Texture2D Drop()
        {
            if (dropTex != null) return dropTex;
            const int n = 96;
            dropTex = new Texture2D(n, n, TextureFormat.RGBA32, true) { name = "Water Mark", wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.HideAndDontSave };
            var px = new Color32[n * n];
            for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                {
                    float u = (x + 0.5f) / n * 2f - 1f, v = (y + 0.5f) / n * 2f - 1f;
                    float r = Mathf.Sqrt(u * u + v * v);
                    float disc = Mathf.Clamp01((0.94f - r) * 40f);
                    float rim = Mathf.Clamp01((0.07f - Mathf.Abs(r - 0.86f)) * 40f);
                    // the drop: a circle below, drawn up to a point above
                    float body = Mathf.Sqrt(u * u + (v + 0.16f) * (v + 0.16f));
                    float drop = Mathf.Clamp01((0.36f - body) * 30f);
                    if (v > -0.02f && v < 0.56f) drop = Mathf.Max(drop, Mathf.Clamp01((0.36f * (1f - (v + 0.02f) / 0.58f) - Mathf.Abs(u)) * 30f));
                    float light = Mathf.Max(rim, drop);
                    float g = Mathf.Lerp(0.07f, 1f, light);
                    px[y * n + x] = new Color(g, g, g, Mathf.Max(disc * 0.62f, light));
                }
            dropTex.SetPixels32(px);
            dropTex.Apply(true);
            return dropTex;
        }
    }
}
