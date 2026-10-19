using System.Collections.Generic;
using Ashvale.Items;
using UnityEngine;

namespace Ashvale.Interaction
{
    /// <summary>
    /// Items the hero dropped from the bag, lying on the ground. A <see cref="Corpse"/>-style container, so a
    /// right click opens the loot window to take things back. What lies there is shown clearly: a leather
    /// sack, the item icons floating above it (up to three, facing the camera, gently bobbing, "+N" for more),
    /// a glowing ring in the best item's rarity colour and a small light so drops are visible underground.
    /// Drops close to an existing pile join it; the pile disappears once emptied. Not saved.
    /// </summary>
    [RequireComponent(typeof(Corpse))]
    public class DroppedPile : MonoBehaviour
    {
        const float MergeRadius = 1.8f;
        const int MaxIcons = 3;
        const float IconSize = 0.62f, IconSpacing = 0.62f, IconHeight = 1.25f;

        static readonly List<DroppedPile> all = new List<DroppedPile>();
        static Sprite discSprite;
        static Material sackMaterial;

        Corpse container;
        public Corpse Container => container;
        public static IReadOnlyList<DroppedPile> All => all;
        /// <summary>Game time (TotalMinutes) of the last item put in. In town, sacks go missing a day later.</summary>
        public double DroppedAt { get; private set; }
        float nextExpiryCheck;
        Transform iconRoot;
        readonly List<SpriteRenderer> icons = new List<SpriteRenderer>();
        readonly List<SpriteRenderer> discs = new List<SpriteRenderer>();
        TextMesh moreLabel;
        Renderer ring;
        Light glow;
        MaterialPropertyBlock block;
        Color ringColor = Color.white;
        float phase;

        public static void Drop(Vector3 heroPosition, Vector3 heroForward, ItemInstance item)
        {
            if (item == null) return;
            DroppedPile target = null;
            foreach (var p in all)
            {
                if (p == null) continue;
                var d = p.transform.position - heroPosition; d.y = 0f;
                if (d.magnitude <= MergeRadius) { target = p; break; }
            }
            if (target == null) target = Create(LandingSpot(heroPosition, heroForward));
            target.container.AddItem(item);
            target.DroppedAt = World.WorldStash.Now;
        }

        /// <summary>Drop a worn bag: it lands as its own sack, still holding everything that was inside.</summary>
        public static Corpse DropBag(Vector3 heroPosition, Vector3 heroForward, ItemInstance bag, List<ItemInstance> contents)
        {
            var pile = Create(LandingSpot(heroPosition, heroForward));
            pile.container.SetTitle(bag.Name + (contents.Count > 0 ? " (" + contents.Count + " inside)" : ""));
            pile.container.AddItem(bag);
            foreach (var c in contents) pile.container.AddItem(c);
            return pile.container;
        }

        /// <summary>A sack holding several items at once (load overflow, robbery leftovers...).</summary>
        public static Corpse DropMany(Vector3 position, string title, List<ItemInstance> items)
        {
            var pile = Create(LandingSpot(position, Vector3.forward));
            pile.container.SetTitle(title);
            foreach (var c in items) pile.container.AddItem(c);
            return pile.container;
        }

        // land on the camera side of the hero so the hero's body never hides the pile
        static Vector3 LandingSpot(Vector3 heroPosition, Vector3 heroForward)
        {
            Vector3 toCam = heroForward;
            var cam = Camera.main;
            if (cam != null) { toCam = -cam.transform.forward; toCam.y = 0f; }
            if (toCam.sqrMagnitude < 0.01f) toCam = heroForward;
            toCam.Normalize();
            Vector3 side = Vector3.Cross(Vector3.up, toCam) * Random.Range(-0.5f, 0.5f);
            return heroPosition + toCam * 1.3f + side;
        }

        /// <summary>A remembered sack coming back when its scene loads.</summary>
        public static Corpse Restore(Vector3 position, string title, List<ItemInstance> items, double droppedAt)
        {
            var pile = Create(position);
            if (!string.IsNullOrEmpty(title)) pile.container.SetTitle(title);
            foreach (var c in items) pile.container.AddItem(c);
            pile.DroppedAt = droppedAt;
            return pile.container;
        }

        static DroppedPile Create(Vector3 position)
        {
            if (UnityEngine.AI.NavMesh.SamplePosition(position, out var hit, 1.5f, UnityEngine.AI.NavMesh.AllAreas)) position = hit.position;
            var go = new GameObject("Dropped Items");
            go.transform.position = position;
            go.layer = LayerMask.NameToLayer("Corpse");
            var col = go.AddComponent<BoxCollider>();
            col.center = new Vector3(0f, 0.6f, 0f); col.size = new Vector3(1f, 1.2f, 1f);

            // a leather sack, tied at the neck
            if (sackMaterial == null)
            {
                sackMaterial = new Material(Shader.Find("Universal Render Pipeline/Lit"));
                sackMaterial.SetColor("_BaseColor", new Color(0.66f, 0.47f, 0.27f));
                sackMaterial.SetFloat("_Smoothness", 0.25f);
            }
            Part(PrimitiveType.Sphere, "Sack", go.transform, new Vector3(0f, 0.24f, 0f), new Vector3(0.6f, 0.5f, 0.55f), sackMaterial);
            Part(PrimitiveType.Cylinder, "Neck", go.transform, new Vector3(0f, 0.52f, 0f), new Vector3(0.17f, 0.07f, 0.17f), sackMaterial);
            Part(PrimitiveType.Sphere, "Top", go.transform, new Vector3(0f, 0.62f, 0f), new Vector3(0.22f, 0.12f, 0.22f), sackMaterial);

            var corpse = go.AddComponent<Corpse>();
            corpse.SetTitle("Dropped items");
            var pile = go.AddComponent<DroppedPile>();
            pile.container = corpse;
            pile.DroppedAt = World.WorldStash.Now;
            return pile;
        }

        static void Part(PrimitiveType type, string name, Transform parent, Vector3 pos, Vector3 scale, Material m)
        {
            var p = GameObject.CreatePrimitive(type);
            Object.Destroy(p.GetComponent<Collider>());
            p.name = name; p.transform.SetParent(parent, false);
            p.transform.localPosition = pos; p.transform.localScale = scale;
            p.GetComponent<Renderer>().sharedMaterial = m;
        }

        void Awake()
        {
            container = GetComponent<Corpse>();
            container.Changed += OnChanged;
            all.Add(this);
            block = new MaterialPropertyBlock();
            phase = Random.value * 6f;
            BuildVisuals();
        }

        void OnDestroy() { all.Remove(this); if (container != null) container.Changed -= OnChanged; }

        void OnChanged()
        {
            if (container.IsEmpty) { Destroy(gameObject); return; }
            RefreshIcons();
        }

        void Start() => RefreshIcons();

        void Update()
        {
            if (Time.time < nextExpiryCheck) return;
            nextExpiryCheck = Time.time + 3f;
            // left in town or the desert for a day: someone walks off with it while you aren't looking
            string scene = gameObject.scene.name;
            if (!World.WorldStash.KeepsPiles(scene) || World.WorldStash.Now - DroppedAt < World.WorldStash.PileLifetimeMinutes) return;
            var hero = Player.Hero.Current;
            if (hero != null && (hero.transform.position - transform.position).sqrMagnitude < 22f * 22f) return;
            Destroy(gameObject);
        }

        // ---------------- visuals ----------------

        void BuildVisuals()
        {
            // glowing ring on the floor (additive, coloured by the best item's rarity)
            var q = GameObject.CreatePrimitive(PrimitiveType.Quad);
            Object.Destroy(q.GetComponent<Collider>());
            q.name = "Ring"; q.transform.SetParent(transform, false);
            q.transform.localPosition = new Vector3(0f, 0.04f, 0f);
            q.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            q.transform.localScale = Vector3.one * 1.7f;
            ring = q.GetComponent<Renderer>();
            ring.sharedMaterial = VFX.VfxAssets.Mat(VFX.VfxAssets.Ring, VFX.VfxBlend.Additive, 1.6f);
            ring.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            ring.receiveShadows = false;

            var lg = new GameObject("Glow");
            lg.transform.SetParent(transform, false);
            lg.transform.localPosition = new Vector3(0f, 0.9f, 0f);
            glow = lg.AddComponent<Light>();
            glow.type = LightType.Point; glow.range = 4f; glow.intensity = 1.3f; glow.shadows = LightShadows.None;

            iconRoot = new GameObject("Icons").transform;
            iconRoot.SetParent(transform, false);
            iconRoot.localPosition = new Vector3(0f, IconHeight, 0f);
            for (int i = 0; i < MaxIcons; i++)
            {
                var d = new GameObject("Disc " + i).AddComponent<SpriteRenderer>();
                d.transform.SetParent(iconRoot, false);
                d.sprite = Disc();
                d.sortingOrder = 10;
                discs.Add(d);
                var s = new GameObject("Icon " + i).AddComponent<SpriteRenderer>();
                s.transform.SetParent(d.transform, false);
                s.transform.localPosition = new Vector3(0f, 0f, -0.01f);
                s.sortingOrder = 11;
                icons.Add(s);
            }
            var lbl = new GameObject("More");
            lbl.transform.SetParent(iconRoot, false);
            moreLabel = lbl.AddComponent<TextMesh>();
            var font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            moreLabel.font = font;
            lbl.GetComponent<MeshRenderer>().sharedMaterial = font.material;
            moreLabel.anchor = TextAnchor.MiddleLeft;
            moreLabel.characterSize = 0.06f; moreLabel.fontSize = 48;
            moreLabel.color = new Color(1f, 0.9f, 0.6f);
            lbl.GetComponent<MeshRenderer>().sortingOrder = 12;
        }

        void RefreshIcons()
        {
            if (container == null || iconRoot == null) return;
            var items = container.Items;
            int shown = Mathf.Min(MaxIcons, items.Count);
            Rarity best = Rarity.Common;
            for (int i = 0; i < items.Count; i++) if (items[i] != null && items[i].Rarity > best) best = items[i].Rarity;
            for (int i = 0; i < MaxIcons; i++)
            {
                bool on = i < shown && items[i] != null;
                discs[i].gameObject.SetActive(on);
                if (!on) continue;
                var it = items[i];
                var sprite = it.Definition.Icon;
                icons[i].sprite = sprite;
                icons[i].color = Color.Lerp(Color.white, it.NameColor, it.Rarity > Rarity.Common ? 0.35f : 0f);
                float k = sprite != null ? IconSize / (sprite.rect.width / sprite.pixelsPerUnit) : 1f;
                icons[i].transform.localScale = Vector3.one * k;
                float dk = IconSize * 1.25f / (Disc().rect.width / Disc().pixelsPerUnit);
                discs[i].transform.localScale = Vector3.one * dk;
                icons[i].transform.localScale = Vector3.one * (k / dk);
                // rim tinted by rarity (commons stay gold)
                discs[i].color = it.Rarity > Rarity.Common ? Color.Lerp(Color.white, it.NameColor, 0.75f) : Color.white;
                discs[i].transform.localPosition = new Vector3((i - (shown - 1) * 0.5f) * IconSpacing, 0f, 0f);
            }
            int more = items.Count - shown;
            moreLabel.gameObject.SetActive(more > 0);
            moreLabel.text = "+" + more;
            moreLabel.transform.localPosition = new Vector3(((shown - 1) * 0.5f) * IconSpacing + IconSize * 0.7f, 0f, 0f);

            ringColor = best > Rarity.Common ? RarityInfo.Color(best) : new Color(1f, 0.82f, 0.45f);
            if (glow != null) glow.color = Color.Lerp(new Color(1f, 0.85f, 0.6f), ringColor, 0.6f);
        }

        void LateUpdate()
        {
            float t = Time.time + phase;
            var cam = Camera.main;
            if (iconRoot != null)
            {
                iconRoot.localPosition = new Vector3(0f, IconHeight + Mathf.Sin(t * 2.2f) * 0.07f, 0f);
                if (cam != null) iconRoot.rotation = cam.transform.rotation;   // billboard: always faces the camera
            }
            if (ring != null)
            {
                float pulse = 0.75f + 0.25f * Mathf.Sin(t * 3f);
                block.SetColor("_BaseColor", new Color(ringColor.r * 1.6f * pulse, ringColor.g * 1.6f * pulse, ringColor.b * 1.6f * pulse, 1f));
                ring.SetPropertyBlock(block);
                ring.transform.localRotation = Quaternion.Euler(90f, t * 20f, 0f);
            }
            // brighter underground, where the pile has to be found in the dark
            float baseGlow = Dungeon.DungeonManager.Current != null ? 2.2f : 1.1f;
            if (glow != null) glow.intensity = baseGlow + 0.3f * Mathf.Sin(t * 3f);
        }

        /// <summary>Dark round plate with a gold rim behind each icon (generated once).</summary>
        static Sprite Disc()
        {
            if (discSprite != null) return discSprite;
            const int n = 128;
            var tex = new Texture2D(n, n, TextureFormat.RGBA32, true) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
            var px = new Color32[n * n];
            for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                {
                    float dx = (x + 0.5f) / n * 2f - 1f, dy = (y + 0.5f) / n * 2f - 1f;
                    float d = Mathf.Sqrt(dx * dx + dy * dy);
                    Color c;
                    if (d > 1f) c = new Color(0f, 0f, 0f, 0f);
                    else if (d > 0.86f)
                    {
                        float edge = Mathf.Clamp01((1f - d) / 0.03f);
                        float shade = 0.75f + 0.25f * (-dy);           // lit from the top
                        c = new Color(0.93f * shade, 0.76f * shade, 0.42f * shade, edge);
                    }
                    else
                    {
                        float v = Mathf.Lerp(0.16f, 0.07f, d);
                        c = new Color(v * 0.9f, v * 0.8f, v * 0.7f, 0.88f);
                    }
                    px[y * n + x] = c;
                }
            tex.SetPixels32(px);
            tex.Apply(true);
            discSprite = Sprite.Create(tex, new Rect(0, 0, n, n), new Vector2(0.5f, 0.5f), 100f);
            return discSprite;
        }
    }
}
