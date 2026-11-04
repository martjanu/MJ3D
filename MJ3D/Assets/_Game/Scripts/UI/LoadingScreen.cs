using Ashvale.Core;
using Ashvale.World;
using UnityEngine;
using UnityEngine.UI;

namespace Ashvale.UI
{
    /// <summary>
    /// Gilded Dusk loading card for the big jumps (new game, loading a save, a new chapter): covers the screen
    /// from the moment the old scene fades until the new one has settled (villagers placed, props built), so
    /// the world is never seen assembling itself. Lives on the session rig.
    /// </summary>
    public class LoadingScreen : MonoBehaviour
    {
        const float SettleSeconds = 1.4f, FadeSeconds = 0.6f;
        static readonly string[] Tips =
        {
            "Villagers lock their doors at night. Come back in the morning.",
            "Leave nothing lying in town — someone will pick it up. The guild chest keeps things safe.",
            "Monsters creep back into cleared floors, half of the missing ones each day.",
            "A quest's monsters are always somewhere on the floors where they live.",
            "Esc closes every open window at once.",
            "Drag items in the bag to move or swap them. Right click drops them.",
            "In the desert, follow the stone cairns. People stack them where people walk.",
            "Drink before you're thirsty. The Sunscar does not forgive.",
        };

        CanvasGroup group;
        Text place, tip, dots;
        RectTransform spinner;
        bool showing, entered;
        float enteredAt;

        /// <summary>The Resources name of the shader variants warmed up behind the boot card.</summary>
        public const string WarmupCollection = "ShaderWarmup";

        public static bool IsShowing { get; private set; }
        static bool booted;
        bool bootMode;

        /// <summary>
        /// The card that covers the very first start of the game while the title screen gets ready
        /// (once per launch). Removes itself after fading out.
        /// </summary>
        public static void Boot()
        {
            if (booted) return;
            booted = true;
            var go = new GameObject("Boot Loading");
            go.AddComponent<LoadingScreen>().bootMode = true;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { booted = false; IsShowing = false; }

        void Start()
        {
            var canvas = MenuStyle.CreateCanvas("Loading Canvas", 980, transform);
            var bg = UIFactory.Image("Loading", canvas.transform, new Color(0.02f, 0.02f, 0.035f, 1f), true);
            UIFactory.Fill(bg.rectTransform);
            group = bg.gameObject.AddComponent<CanvasGroup>();

            var card = UIFactory.Image("Card", bg.transform, new Color(0f, 0f, 0f, 0f)).rectTransform;
            card.anchorMin = card.anchorMax = card.pivot = new Vector2(0.5f, 0.5f);
            card.sizeDelta = new Vector2(720f, 300f);
            MenuStyle.Frame(card, 0.4f, 0f);
            MenuStyle.Crest(card, 360f - 22f, 26f, 44f);
            place = MenuStyle.Label("Place", card, "", MenuStyle.Display, 34, MenuStyle.Gold, TextAnchor.MiddleCenter);
            place.fontStyle = FontStyle.Bold;
            place.resizeTextForBestFit = true; place.resizeTextMinSize = 18; place.resizeTextMaxSize = 34;
            MenuStyle.At(place, 30f, 88f, 660f, 50f);
            MenuStyle.Ornament(card, 200f, 148f, 320f, MenuStyle.GoldLine);
            tip = MenuStyle.Label("Tip", card, "", MenuStyle.BodyItalic, 21, MenuStyle.TextBody, TextAnchor.MiddleCenter);
            tip.horizontalOverflow = HorizontalWrapMode.Wrap;
            MenuStyle.At(tip, 60f, 166f, 600f, 64f);
            spinner = MenuStyle.DiamondAt("Spinner", card, 332f, 262f, 14f, MenuStyle.Gold);
            dots = MenuStyle.Label("Loading", card, "", MenuStyle.Display, 15, MenuStyle.TextSoft, TextAnchor.MiddleLeft);
            MenuStyle.At(dots, 348f, 251f, 200f, 22f);
            bg.gameObject.SetActive(false);
            if (bootMode) StartCoroutine(BootRoutine());
        }

        System.Collections.IEnumerator BootRoutine()
        {
            place.text = MenuStyle.Spaced("ASHVALE");
            tip.text = Tips[Random.Range(0, Tips.Length)];
            group.alpha = 1f;
            group.gameObject.SetActive(true);
            showing = true; entered = false; IsShowing = true;
            // let the title scene build its menu, load fonts and warm the shaders behind the card
            for (int i = 0; i < 10; i++) yield return null;
            // the recorded variants (Ashvale › Shader Warm-up), a few per frame. Not Shader.WarmupAllShaders: it trips
            // "incompatible keyword space" asserts on every URP shader, and on DX12 it corrupted the constant buffers
            // (editor crash, 2026-10-26). Only on DX11 / OpenGL, where a warm-up compiles the real GPU program.
            var api = SystemInfo.graphicsDeviceType;
            var warm = Resources.Load<ShaderVariantCollection>(WarmupCollection);
            if (warm != null && (api == UnityEngine.Rendering.GraphicsDeviceType.Direct3D11 || api == UnityEngine.Rendering.GraphicsDeviceType.OpenGLCore))
                while (!warm.WarmUpProgressively(24)) yield return null;
            yield return new WaitForSecondsRealtime(0.6f);
            entered = true;
            enteredAt = Time.unscaledTime;
        }

        void OnEnable()
        {
            if (bootMode) return;
            EventBus.Subscribe<SceneLeavingEvent>(OnLeaving);
            EventBus.Subscribe<SceneEnteredEvent>(OnEntered);
        }

        void OnDisable()
        {
            EventBus.Unsubscribe<SceneLeavingEvent>(OnLeaving);
            EventBus.Unsubscribe<SceneEnteredEvent>(OnEntered);
        }

        void OnLeaving(SceneLeavingEvent e)
        {
            var s = GameSession.Current;
            if (bootMode || group == null || s == null || e.targetScene == GameSession.TitleScene) return;
            string a = s.ArrivalId;
            if (a != GameSession.ArriveNewGame && a != GameSession.ArriveLoad && a != GameSession.ArriveChapter2) return;
            place.text = MenuStyle.Spaced(PlaceName(e.targetScene));
            tip.text = Tips[Random.Range(0, Tips.Length)];
            group.alpha = 0f;
            group.gameObject.SetActive(true);
            showing = true; entered = false;
            IsShowing = true;
        }

        void OnEntered(SceneEnteredEvent e)
        {
            if (!showing) return;
            entered = true;
            enteredAt = Time.unscaledTime;
        }

        static string PlaceName(string scene)
        {
            if (scene == GameSession.DesertScene) return "THE SUNSCAR";
            if (scene == GameSession.CoastScene) return "SALTREACH";
            if (scene == GameSession.DungeonScene) return "MOSSFANG HOLLOW";
            return "ASHVALE";
        }

        void Update()
        {
            if (!showing || group == null) return;
            spinner.localRotation = Quaternion.Euler(0f, 0f, 45f + Time.unscaledTime * 120f);
            dots.text = MenuStyle.Spaced("LOADING" + new string('.', 1 + (int)(Time.unscaledTime * 2.5f) % 3));
            if (!entered) { group.alpha = Mathf.MoveTowards(group.alpha, 1f, Time.unscaledDeltaTime / 0.25f); return; }
            // hold while the new scene settles, then fade away
            if (Time.unscaledTime - enteredAt < SettleSeconds) { group.alpha = Mathf.MoveTowards(group.alpha, 1f, Time.unscaledDeltaTime / 0.25f); return; }
            group.alpha = Mathf.MoveTowards(group.alpha, 0f, Time.unscaledDeltaTime / FadeSeconds);
            if (group.alpha <= 0f)
            {
                showing = false; IsShowing = false; group.gameObject.SetActive(false);
                if (bootMode) Destroy(gameObject);
            }
        }
    }
}
