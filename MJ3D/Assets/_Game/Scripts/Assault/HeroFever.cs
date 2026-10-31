using Ashvale.Core;
using Ashvale.Player;
using Ashvale.World;
using UnityEngine;
using UnityEngine.UI;

namespace Ashvale.Assault
{
    /// <summary>
    /// The mosquito fever on the hero (Chapter XI's jungle, design §10): bites add up (<see cref="FeverMeter"/>); with a
    /// fever the screen's edges swim and blur and his stamina comes back slowly, until the herb (or a healing potion)
    /// clears it. Kept in the story flags, so a save carries it. Only on in the jungle (<see cref="Active"/>).
    /// </summary>
    public class HeroFever : MonoBehaviour
    {
        public const string SickFlag = "ch11_fever_sick";

        /// <summary>The jungle is on (mosquitoes bite, the fever counts).</summary>
        public static bool Active { get; set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => Active = false;

        Hero hero;
        FeverMeter meter;
        RawImage edges;
        float shown;
        int persisted = -1;

        public bool Sick => meter != null && meter.Sick;
        public float Value => meter != null ? meter.Value : 0f;

        /// <summary>The hero's fever (added the first time it's needed).</summary>
        public static HeroFever On(Hero h)
        {
            if (h == null) return null;
            var f = h.GetComponent<HeroFever>();
            return f != null ? f : h.gameObject.AddComponent<HeroFever>();
        }

        void Awake() => hero = GetComponent<Hero>();

        void Load()
        {
            var s = GameSession.Current;
            meter = new FeverMeter(s != null ? s.Flags.Number(AssaultStory.FeverKey) / 100f : 0f, s != null && s.Flags.Has(SickFlag));
            persisted = Mathf.RoundToInt(meter.Value * 100f);
        }

        /// <summary>A mosquito's bite.</summary>
        public void Bite()
        {
            if (!Active) return;
            if (meter == null) Load();
            if (meter.Bite()) UIMessageEvent.Show("Your skin burns and your head swims. Fever. Nyx would know the herb for it.", new Color(0.85f, 0.9f, 0.6f));
            Persist();
        }

        /// <summary>The herb, the draught or a potion: clear it.</summary>
        public void Cure()
        {
            if (meter == null) Load();
            bool was = meter.Sick;
            meter.Cure();
            Persist();
            if (was) UIMessageEvent.Show("The bitter taste, then the fever breaks. Your head clears.", new Color(0.75f, 0.95f, 0.75f));
        }

        void Update()
        {
            if (meter == null) Load();
            if (Active) meter.Tick(Time.deltaTime);
            bool sick = Active && meter.Sick;
            if (hero != null) hero.StaminaRegenMultiplier = sick ? FeverMeter.SickStaminaRegen : 1f;
            float want = sick ? 0.55f + 0.2f * Mathf.Sin(Time.time * 1.7f) : 0f;
            shown = Mathf.MoveTowards(shown, want, Time.deltaTime * 0.6f);
            if (shown > 0.001f && edges == null) BuildEdges();
            if (edges != null) edges.color = new Color(0.62f, 0.68f, 0.42f, shown);
            if (Time.frameCount % 30 == 0) Persist();
        }

        void OnDisable() { if (hero != null) hero.StaminaRegenMultiplier = 1f; if (edges != null) edges.color = Color.clear; }

        void OnDestroy() { if (edges != null) Destroy(edges.canvas.gameObject); }

        void Persist()
        {
            var s = GameSession.Current;
            if (s == null || meter == null) return;
            int v = Mathf.RoundToInt(meter.Value * 100f);
            if (v != persisted) { persisted = v; s.Flags.SetNumber(AssaultStory.FeverKey, v); }
            if (meter.Sick != s.Flags.Has(SickFlag)) s.Flags.Set(SickFlag, meter.Sick);
        }

        /// <summary>A blurred, swimming rim: the same soft frame as the heat and cold edges, sickly green.</summary>
        void BuildEdges()
        {
            var go = new GameObject("Fever Edges");
            var canvas = go.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 6;
            var img = new GameObject("Edges", typeof(RectTransform));
            img.transform.SetParent(go.transform, false);
            var rt = (RectTransform)img.transform; rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one; rt.offsetMin = rt.offsetMax = Vector2.zero;
            edges = img.AddComponent<RawImage>();
            edges.raycastTarget = false;
            const int N = 96;
            var t = new Texture2D(N, N, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            for (int y = 0; y < N; y++)
                for (int x = 0; x < N; x++)
                {
                    float u = (x + 0.5f) / N * 2f - 1f, v = (y + 0.5f) / N * 2f - 1f;
                    float d = Mathf.Sqrt(u * u + v * v);
                    float a = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.55f, 1.25f, d)) * (0.75f + 0.25f * Mathf.PerlinNoise(x * 0.09f, y * 0.09f));
                    t.SetPixel(x, y, new Color(1f, 1f, 1f, a));
                }
            t.Apply();
            edges.texture = t;
        }
    }
}
