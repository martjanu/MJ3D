using System.Collections;
using Ashvale.Core;
using Ashvale.Save;
using Ashvale.World;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Ashvale.UI
{
    /// <summary>
    /// Title screen (design A, "Gilded Dusk"): ink panel on the left with the crest, logo and menu
    /// (Continue with save summary, New Game with hero name, Settings, Credits, Quit), key hints and the
    /// version in the corners, the live village at dusk behind it. Starts or loads the game through the
    /// persistent GameRoot rig.
    /// </summary>
    public class TitleMenu : MonoBehaviour
    {
        const float PanelW = 470f, X = 64f, ColW = 342f, ViewTop = 300f, ItemH = 44f;
        const int MaxNameLength = 16;

        [SerializeField] Camera titleCamera;

        RectTransform panel, mainView, newView, settingsView, creditsView;
        RectTransform current;
        MenuGroup mainGroup, newGroup, settingsGroup, creditsGroup, activeGroup;
        MenuItemView continueItem;
        RectTransform saveDetail;
        Text saveLine1, saveLine2, nameError, saveWarning;
        InputField nameField;
        Image fade;
        float fadeAlpha = 1f, fadeTarget = 1f, shownAt;
        bool starting;
        SaveData save;

        void Start()
        {
            LoadingScreen.Boot();   // first launch: a loading card while the title screen gets ready
            Time.timeScale = 1f;
            GameInput.GameplayBlocked = false;
            save = SaveSystem.Read();
            Build();
            Show(mainView, mainGroup);
            shownAt = Time.unscaledTime;
        }

        // ---------------- layout ----------------

        void Build()
        {
            var canvas = MenuStyle.CreateCanvas("Title Canvas", 20, transform);
            var root = canvas.transform;
            MenuStyle.Vignette(root, new Vector2(0.62f, 0.55f), 0.55f, 0.85f);

            var bg = UIFactory.Image("Panel", root, MenuStyle.Ink, true);
            panel = bg.rectTransform;
            panel.anchorMin = new Vector2(0f, 0f); panel.anchorMax = new Vector2(0f, 1f);
            panel.pivot = new Vector2(0f, 0.5f);
            panel.sizeDelta = new Vector2(PanelW, 0f); panel.anchoredPosition = Vector2.zero;
            var edge = UIFactory.Image("Edge", panel, new Color(MenuStyle.GoldLine.r, MenuStyle.GoldLine.g, MenuStyle.GoldLine.b, 0.45f));
            var er = edge.rectTransform; er.anchorMin = new Vector2(1f, 0f); er.anchorMax = new Vector2(1f, 1f); er.pivot = new Vector2(1f, 0.5f);
            er.sizeDelta = new Vector2(1f, 0f); er.anchoredPosition = Vector2.zero;
            var inner = UIFactory.Image("Edge Inner", panel, new Color(MenuStyle.GoldLine.r, MenuStyle.GoldLine.g, MenuStyle.GoldLine.b, 0.22f));
            var ir = inner.rectTransform; ir.anchorMin = new Vector2(1f, 0f); ir.anchorMax = new Vector2(1f, 1f); ir.pivot = new Vector2(1f, 0.5f);
            ir.offsetMin = new Vector2(-9f, 24f); ir.offsetMax = new Vector2(-8f, -24f);

            MenuStyle.Crest(panel, X, 64f, 44f);
            var logo = MenuStyle.Label("Logo", panel, MenuStyle.Spaced("ASHVALE"), MenuStyle.Display, 58, MenuStyle.Gold);
            logo.fontStyle = FontStyle.Bold;
            MenuStyle.At(logo, X - 2f, 120f, 400f, 70f);
            MenuStyle.Ornament(panel, X, 198f, ColW, MenuStyle.GoldLine);
            var sub = MenuStyle.Label("Subtitle", panel, World.TitleScene.SaveInChapter0() ? "Chapter 0 · The Quiet Life" : World.TitleScene.SaveInChapter5() ? "Chapter V · Vellmark" : World.TitleScene.SaveInChapter4() ? "Chapter IV · The Galleon" : World.TitleScene.SaveInChapter3() ? "Chapter III · Saltreach" : World.TitleScene.SaveInChapter2() ? "Chapter II · The Sunscar" : "Chapter I · The Mossfang Hollow", MenuStyle.BodyItalic, 22, MenuStyle.TextBody);
            MenuStyle.At(sub, X, 210f, ColW, 34f);

            var version = MenuStyle.Label("Version", panel, "Version " + Application.version + " · graybox build", MenuStyle.Body, 15, MenuStyle.TextMuted);
            var vr = version.rectTransform; vr.anchorMin = vr.anchorMax = new Vector2(0f, 0f); vr.pivot = new Vector2(0f, 0f);
            vr.anchoredPosition = new Vector2(X, 28f); vr.sizeDelta = new Vector2(ColW, 22f);

            var hints = UIFactory.Rect("Hints", root, new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(-48f, 32f), new Vector2(300f, 26f));
            var h1 = MenuStyle.KeyHint(hints, "ENTER", "SELECT");
            var h2 = MenuStyle.KeyHint(hints, "ESC", "BACK");
            UIFactory.TopLeft(h1, 300f - h1.sizeDelta.x - h2.sizeDelta.x - 24f, 0f, h1.sizeDelta.x, 26f);
            UIFactory.TopLeft(h2, 300f - h2.sizeDelta.x, 0f, h2.sizeDelta.x, 26f);

            BuildMain();
            BuildNewGame();
            BuildSettings();
            BuildCredits();

            fade = UIFactory.Image("Fade", root, Color.black, true);
            UIFactory.Fill(fade.rectTransform);
            fade.transform.SetAsLastSibling();
        }

        RectTransform View(string name)
        {
            var v = UIFactory.Rect(name, panel, new Vector2(0f, 1f), new Vector2(0f, 1f), Vector2.zero, Vector2.zero);
            UIFactory.TopLeft(v, X, ViewTop, ColW, 380f);
            v.gameObject.AddComponent<CanvasGroup>();
            v.gameObject.SetActive(false);
            return v;
        }

        void BuildMain()
        {
            mainView = View("Main View");
            mainGroup = new MenuGroup();
            float y = 0f;
            continueItem = mainGroup.Add(MenuStyle.MenuItem(mainView, "Load Game", 0f, y, ColW, OnContinue, 21));
            y += ItemH;
            if (save == null)
            {
                continueItem.Interactable = false;
                var none = MenuStyle.Label("No Save", mainView, "No saved game yet. The game saves when you return to town, sleep, or pick Save Game in the Esc menu.", MenuStyle.BodyItalic, 16, MenuStyle.TextMuted);
                none.horizontalOverflow = HorizontalWrapMode.Wrap;
                MenuStyle.At(none, 28f, y, ColW - 28f, 44f);
                y += 52f;
            }
            else
            {
                saveDetail = UIFactory.Rect("Save Detail", mainView, new Vector2(0f, 1f), new Vector2(0f, 1f), Vector2.zero, Vector2.zero);
                UIFactory.TopLeft(saveDetail, 28f, y, ColW - 28f, 58f);
                saveLine1 = MenuStyle.Label("Line 1", saveDetail, SaveLine1(save), MenuStyle.Body, 18, MenuStyle.TextSoft);
                saveLine1.fontStyle = FontStyle.Bold;
                MenuStyle.At(saveLine1, 0f, 0f, ColW - 28f, 24f);
                saveLine2 = MenuStyle.Label("Line 2", saveDetail, SaveLine2(save), MenuStyle.BodyItalic, 17, MenuStyle.TextMuted);
                MenuStyle.At(saveLine2, 0f, 23f, ColW - 28f, 24f);
                MenuStyle.Line("Rule", saveDetail, 0f, 54f, ColW - 28f, 1f, new Color(MenuStyle.GoldLine.r, MenuStyle.GoldLine.g, MenuStyle.GoldLine.b, 0.5f));
                y += 66f;
            }
            mainGroup.Add(MenuStyle.MenuItem(mainView, "New Game", 0f, y, ColW, () => Show(newView, newGroup))); y += ItemH + 2f;
            mainGroup.Add(MenuStyle.MenuItem(mainView, "Settings", 0f, y, ColW, () => Show(settingsView, settingsGroup))); y += ItemH + 2f;
            if (save != null || Cinematics.SeenCutscenes.Count > 0 || Cinematics.CutsceneGallery.ShowsEverything)
            {
                mainGroup.Add(MenuStyle.MenuItem(mainView, "Extras", 0f, y, ColW, () => StartCoroutine(OpenGallery()))); y += ItemH + 2f;
            }
            mainGroup.Add(MenuStyle.MenuItem(mainView, "Credits", 0f, y, ColW, () => Show(creditsView, creditsGroup))); y += ItemH + 2f;
            mainGroup.Add(MenuStyle.MenuItem(mainView, "Quit", 0f, y, ColW, Quit));
        }

        void BuildNewGame()
        {
            newView = View("New Game View");
            newGroup = new MenuGroup();
            Heading(newView, "New Game");
            var q = MenuStyle.Label("Question", newView, "What is your name, adventurer?", MenuStyle.BodyItalic, 21, MenuStyle.TextBody);
            MenuStyle.At(q, 0f, 44f, ColW, 30f);

            var box = UIFactory.Image("Name Field", newView, new Color(0.02f, 0.024f, 0.04f, 0.9f), true);
            MenuStyle.At(box, 0f, 84f, ColW, 46f);
            MenuStyle.Frame(box.rectTransform, 0.6f, 4f);
            var text = MenuStyle.Label("Text", box.transform, "", MenuStyle.Display, 20, MenuStyle.TextBright);
            UIFactory.Fill(text.rectTransform, 0f);
            text.rectTransform.offsetMin = new Vector2(16f, 0f); text.rectTransform.offsetMax = new Vector2(-16f, 0f);
            text.supportRichText = false;
            text.horizontalOverflow = HorizontalWrapMode.Wrap;
            var ph = MenuStyle.Label("Placeholder", box.transform, "Your name", MenuStyle.BodyItalic, 20, MenuStyle.TextMuted);
            UIFactory.Fill(ph.rectTransform, 0f);
            ph.rectTransform.offsetMin = new Vector2(16f, 0f); ph.rectTransform.offsetMax = new Vector2(-16f, 0f);
            nameField = box.gameObject.AddComponent<InputField>();
            nameField.textComponent = text;
            nameField.placeholder = ph;
            nameField.characterLimit = MaxNameLength;
            nameField.caretColor = MenuStyle.Gold;
            nameField.selectionColor = new Color(0.79f, 0.64f, 0.36f, 0.35f);
            nameField.customCaretColor = true;
            nameField.onValueChanged.AddListener(_ => nameError.text = "");
            nameField.onSubmit.AddListener(_ => OnBegin());

            nameError = MenuStyle.Label("Error", newView, "", MenuStyle.BodyItalic, 17, MenuStyle.Danger);
            MenuStyle.At(nameError, 0f, 134f, ColW, 24f);
            saveWarning = MenuStyle.Label("Warning", newView, "", MenuStyle.BodyItalic, 16, MenuStyle.TextMuted);
            saveWarning.horizontalOverflow = HorizontalWrapMode.Wrap;
            MenuStyle.At(saveWarning, 0f, 160f, ColW, 44f);
            saveWarning.text = save != null ? "There is one save slot: your current saved game is replaced when you first save this new one." : "";

            newGroup.Add(MenuStyle.MenuItem(newView, "Begin", 0f, 214f, ColW, OnBegin));
            newGroup.Add(MenuStyle.MenuItem(newView, "Back", 0f, 260f, ColW, Back));
        }

        void BuildSettings()
        {
            settingsView = View("Settings View");
            settingsGroup = new MenuGroup();
            Heading(settingsView, "Settings");
            const float ScrollH = 262f;
            var content = UIScroll.Create(settingsView, 0f, 46f, ColW, ScrollH);
            float y = SettingsPanel.Build(content, 0f, 0f, ColW - UIScroll.BarW - 8f);
            UIScroll.SetHeight(content, y);
            settingsGroup.Add(MenuStyle.MenuItem(settingsView, "Back", 0f, 46f + ScrollH + 6f, ColW, Back));
        }

        void BuildCredits()
        {
            creditsView = View("Credits View");
            creditsGroup = new MenuGroup();
            Heading(creditsView, "Credits");
            var t = MenuStyle.Label("Credits Text", creditsView,
                "Ashvale — Chapter I\nA game by Martynas\nMade with Unity 6\n\nFonts: Cinzel by Natanael Gama and\nCormorant Garamond by Christian Thalmann,\nboth under the SIL Open Font License.\nIcons: game-icons.net (CC BY 3.0) by Lorc,\nDelapouite, Willdabeast, Faithtoken,\nSkoll and Sbed.\n3D kits: Kenney (CC0).",
                MenuStyle.Body, 19, MenuStyle.TextBody, TextAnchor.UpperLeft);
            t.lineSpacing = 1.05f;
            MenuStyle.At(t, 0f, 50f, ColW, 260f);
            creditsGroup.Add(MenuStyle.MenuItem(creditsView, "Back", 0f, 314f, ColW, Back));
        }

        static void Heading(Transform view, string caption)
        {
            var h = MenuStyle.Label("Heading", view, MenuStyle.Spaced(caption.ToUpperInvariant()), MenuStyle.Display, 22, MenuStyle.Gold);
            h.fontStyle = FontStyle.Bold;
            MenuStyle.At(h, 0f, 0f, ColW, 34f);
            MenuStyle.Line("Heading Rule", view, 0f, 36f, ColW, 1f, new Color(MenuStyle.GoldLine.r, MenuStyle.GoldLine.g, MenuStyle.GoldLine.b, 0.5f));
        }

        // ---------------- save summary ----------------

        public static string SaveLine1(SaveData d)
        {
            string name = string.IsNullOrEmpty(d.heroName) ? "Adventurer" : d.heroName;
            return name + " · Level " + Mathf.Max(1, d.hero.level);
        }

        public static string SaveLine2(SaveData d)
        {
            int minutes = (int)d.clockMinutes;
            int day = minutes / 1440 + 1, m = minutes % 1440;
            string where = PlaceName(d);
            return "Day " + day + ", " + (m / 60).ToString("00") + ":" + (m % 60).ToString("00") + " · " + where;
        }

        /// <summary>Where the save stands, as the title's save line names it (every scene a save can be made in).</summary>
        public static string PlaceName(SaveData d)
        {
            switch (d.scene)
            {
                case GameSession.HomesteadScene: return "The homestead";
                case GameSession.DungeonScene: return "Mossfang Hollow, floor " + Mathf.Max(1, d.floor);
                case GameSession.DesertScene: return "The Sunscar";
                case "Temple": return "Temple of the Sun, floor " + Mathf.Max(1, d.floor);
                case "Canyon": return "Weeping Canyon, level " + Mathf.Max(1, d.floor);
                case GameSession.CoastScene: return "Saltreach";
                case GameSession.VoyageScene: return "At sea";
                case GameSession.GhostShipScene: return "The ghost galleon";
                case GameSession.HoldScene: return "The galleon's hold, deck " + Mathf.Max(1, d.floor);
                case GameSession.VellmarkScene: return "Vellmark";
                case City.CatacombsJob.Scene: return "Vellmark's catacombs, level " + Mathf.Max(1, d.floor);
                default: return "Ashvale";
            }
        }

        // ---------------- flow ----------------

        void Show(RectTransform view, MenuGroup group)
        {
            if (starting) return;
            foreach (var v in new[] { mainView, newView, settingsView, creditsView })
                if (v != null) v.gameObject.SetActive(v == view);
            current = view;
            activeGroup = group;
            group.SelectFirst();
            if (view == newView)
            {
                nameError.text = "";
                if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(nameField.gameObject);
                nameField.ActivateInputField();
            }
            else if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(null);
            var cg = view.GetComponent<CanvasGroup>();
            cg.alpha = 0f;
            shownAt = Time.unscaledTime;
        }

        void Back() => Show(mainView, mainGroup);

        void OnContinue()
        {
            if (save == null) return;
            StartCoroutine(StartGame(true, save.heroName));
        }

        void OnBegin()
        {
            string n = nameField.text != null ? nameField.text.Trim() : "";
            if (n.Length == 0) { nameError.text = "Enter a name first."; nameField.ActivateInputField(); return; }
            StartCoroutine(StartGame(false, n));
        }

        void Quit()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }

        /// <summary>Extras: the cutscene gallery (the scenes this player has seen). It brings up the game rig itself.</summary>
        IEnumerator OpenGallery()
        {
            if (starting) yield break;
            starting = true;
            fadeTarget = 1f;
            fade.raycastTarget = true;
            while (fadeAlpha < 0.999f) yield return null;
            UnityEngine.SceneManagement.SceneManager.LoadScene(Cinematics.CutsceneGallery.SceneName);
        }

        IEnumerator StartGame(bool load, string heroName)
        {
            if (starting) yield break;
            starting = true;
            fadeTarget = 1f;
            fade.raycastTarget = true;
            while (fadeAlpha < 0.999f) yield return null;

            // Hand over to the game rig: it brings its own camera, listener and event system.
            var es = FindFirstObjectByType<EventSystem>();
            if (es != null) Destroy(es.gameObject);
            if (titleCamera != null)
            {
                titleCamera.enabled = false;
                if (titleCamera.TryGetComponent(out AudioListener l)) l.enabled = false;
            }
            var session = GameSession.CreateRig();
            yield return null;   // let the hero finish Start (starting kit) before a save replaces it
            yield return null;
            if (session == null) yield break;
            if (load && session.LoadGame()) yield break;
            session.BeginNewGame(string.IsNullOrEmpty(heroName) ? "Adventurer" : heroName);
        }

        void Update()
        {
            // Fade: in once the village has loaded (or after a moment), out when starting.
            if (!starting && (TitleScene.Loaded || Time.unscaledTime - shownAt > 4f)) fadeTarget = 0f;
            float speed = fadeTarget > fadeAlpha ? 1.8f : 0.8f;
            fadeAlpha = Mathf.MoveTowards(fadeAlpha, fadeTarget, speed * Time.unscaledDeltaTime);
            if (fade != null)
            {
                fade.color = new Color(0f, 0f, 0f, fadeAlpha);
                fade.raycastTarget = fadeAlpha > 0.5f;
            }
            if (current != null)
            {
                var cg = current.GetComponent<CanvasGroup>();
                if (cg.alpha < 1f) cg.alpha = Mathf.Min(1f, cg.alpha + Time.unscaledDeltaTime * 5f);
            }
            if (starting || fadeAlpha > 0.5f) return;
            if (GameInput.PausePressed && current != mainView) { Back(); return; }
            activeGroup?.Tick();
        }
    }
}
