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
    /// (Continue the newest save with its summary, Load Game — the four save slots, each can be deleted after a
    /// confirmation — New Game into a chosen slot with hero name, Settings, Extras, Credits, Quit), key hints and the
    /// version in the corners, the live village at dusk behind it. Starts or loads the game through the
    /// persistent GameRoot rig.
    /// </summary>
    public class TitleMenu : MonoBehaviour
    {
        const float PanelW = 470f, X = 64f, ColW = 342f, ViewTop = 300f, ItemH = 44f;
        const int MaxNameLength = 16;

        [SerializeField] Camera titleCamera;

        RectTransform panel, mainView, newView, settingsView, creditsView, slotsView, confirmView;
        RectTransform current;
        MenuGroup mainGroup, newGroup, settingsGroup, creditsGroup, slotsGroup, confirmGroup, activeGroup;
        /// <summary>The slot list is open to start a new game (else to load one); the slot the new game goes in.</summary>
        bool slotsForNew;
        int newSlot = 1;
        Text confirmText;
        MenuItemView confirmYes;
        System.Action confirmed;
        MenuItemView continueItem;
        RectTransform saveDetail;
        Text saveLine1, saveLine2, nameError, saveWarning;
        InputField nameField;
        /// <summary>The hero being chosen on the New Game screen (<see cref="Player.HeroLooks"/>).</summary>
        int heroLook;
        Text heroCaption;
        HeroPreview preview;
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
            var sub = MenuStyle.Label("Subtitle", panel, World.TitleScene.SaveIsComplete() ? "The End · Ashvale" : World.TitleScene.SaveInChapter12() ? "Chapter XII · The Throne" : World.TitleScene.SaveInChapter11() ? "Chapter XI · The Assault" : World.TitleScene.SaveInChapter10() ? "Chapter X · The Camp in the Canopy" : World.TitleScene.SaveInChapter9() ? "Chapter IX · Ashvale Again" : World.TitleScene.SaveInChapter8() ? "Chapter VIII · The Greyspine" : World.TitleScene.SaveInChapter7() ? "Chapter VII · The Wildwood" : World.TitleScene.SaveInChapter0() ? "Chapter 0 · The Quiet Life" : World.TitleScene.SaveInChapter6() ? "Chapter VI · The Pit" : World.TitleScene.SaveInChapter5() ? "Chapter V · Vellmark" : World.TitleScene.SaveInChapter4() ? "Chapter IV · The Galleon" : World.TitleScene.SaveInChapter3() ? "Chapter III · Saltreach" : World.TitleScene.SaveInChapter2() ? "Chapter II · The Sunscar" : "Chapter I · The Mossfang Hollow", MenuStyle.BodyItalic, 22, MenuStyle.TextBody);
            MenuStyle.At(sub, X, 210f, ColW, 34f);

            var version = MenuStyle.Label("Version", panel, "Version " + Application.version, MenuStyle.Body, 15, MenuStyle.TextMuted);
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
            continueItem = mainGroup.Add(MenuStyle.MenuItem(mainView, "Continue", 0f, y, ColW, OnContinue, 21));
            y += ItemH;
            // a finished story can't be continued: the slot reads "Story complete" (the user, 2026-11-01)
            if (save != null && Throne.GameEnd.IsComplete(save.flags))
            {
                continueItem.Interactable = false;
                var done = MenuStyle.Label("Story Complete", mainView, "Story complete  ·  " + Played(save) + ". Start a new game, or delete the slot to free it.", MenuStyle.BodyItalic, 16, MenuStyle.TextMuted);
                done.horizontalOverflow = HorizontalWrapMode.Wrap;
                MenuStyle.At(done, 28f, y, ColW - 28f, 44f);
                y += 52f;
            }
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
                Player.HeroLooks.PortraitImage(saveDetail, save.heroLook, -28f - 62f, -2f, 56f);   // the hero of this save, left of its lines
                y += 66f;
            }
            if (save != null) { mainGroup.Add(MenuStyle.MenuItem(mainView, "Load Game", 0f, y, ColW, () => ShowSlots(false))); y += ItemH + 2f; }
            mainGroup.Add(MenuStyle.MenuItem(mainView, "New Game", 0f, y, ColW, () => ShowSlots(true))); y += ItemH + 2f;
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
            // the hero: ten to choose from, browsed with the arrows (the body turns beside the panel; backlog 1)
            const float PickY = 46f, Sh = 50f;
            newGroup.Add(MenuStyle.MenuItem(newView, "\u25C0", 0f, PickY, 52f, () => StepHero(-1), 20, 40f));
            heroCaption = MenuStyle.Label("Hero", newView, "", MenuStyle.Display, 19, MenuStyle.TextBright, TextAnchor.MiddleCenter);
            MenuStyle.At(heroCaption, 56f, PickY, ColW - 112f, 40f);
            newGroup.Add(MenuStyle.MenuItem(newView, "\u25B6", ColW - 52f, PickY, 52f, () => StepHero(1), 20, 40f));
            var q = MenuStyle.Label("Question", newView, "What is your name, adventurer?", MenuStyle.BodyItalic, 21, MenuStyle.TextBody);
            MenuStyle.At(q, 0f, 44f + Sh, ColW, 30f);

            var box = UIFactory.Image("Name Field", newView, new Color(0.02f, 0.024f, 0.04f, 0.9f), true);
            MenuStyle.At(box, 0f, 84f + Sh, ColW, 46f);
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
            MenuStyle.At(nameError, 0f, 134f + Sh, ColW, 24f);
            saveWarning = MenuStyle.Label("Warning", newView, "", MenuStyle.BodyItalic, 16, MenuStyle.TextMuted);
            saveWarning.horizontalOverflow = HorizontalWrapMode.Wrap;
            MenuStyle.At(saveWarning, 0f, 160f + Sh, ColW, 44f);
            saveWarning.text = "";

            newGroup.Add(MenuStyle.MenuItem(newView, "Begin", 0f, 214f + Sh, ColW, OnBegin));
            newGroup.Add(MenuStyle.MenuItem(newView, "Back", 0f, 260f + Sh, ColW, () => ShowSlots(true)));

            // the body itself, standing beside the panel over the backdrop
            preview = HeroPreview.Create(panel.parent, new Vector2(520f, 700f));
            var prt = (RectTransform)preview.transform;
            prt.anchorMin = prt.anchorMax = new Vector2(0f, 0.5f); prt.pivot = new Vector2(0f, 0.5f);
            prt.anchoredPosition = new Vector2(PanelW + 40f, -10f);
            preview.gameObject.SetActive(false);
            ShowHero();
        }

        /// <summary>The next or previous of the ten heroes (wraps round).</summary>
        void StepHero(int d)
        {
            heroLook = (heroLook + d + Player.HeroLooks.Count) % Player.HeroLooks.Count;
            ShowHero();
        }

        void ShowHero()
        {
            heroCaption.text = MenuStyle.Spaced(Player.HeroLooks.Sex(heroLook).ToUpperInvariant()) + "   " + (heroLook % 5 + 1) + " / 5";
            if (preview != null) preview.Show(heroLook);
        }

        // ---------------- save slots ----------------

        const float SlotRowH = 70f, DeleteW = 92f;

        /// <summary>The four slots: load one, or pick one for a new game; delete a saved one (asks first).
        /// Rebuilt every time it opens, so it always shows what is on disk.</summary>
        void ShowSlots(bool forNew)
        {
            if (starting) return;
            slotsForNew = forNew;
            if (slotsView != null) Destroy(slotsView.gameObject);
            slotsView = View("Slots View");
            slotsGroup = new MenuGroup();
            Heading(slotsView, forNew ? "New Game · Choose a Slot" : "Load Game");
            float y = 46f;
            for (int s = 1; s <= SaveSystem.SlotCount; s++)
            {
                int slot = s;
                var d = SaveSystem.Exists(SaveSystem.SlotPath(slot)) ? SaveSystem.Read(SaveSystem.SlotPath(slot)) : null;
                bool full = d != null;
                var item = slotsGroup.Add(MenuStyle.MenuItem(slotsView, "", 0f, y, full ? ColW - DeleteW - 6f : ColW, () => PickSlot(slot), 17, 38f));
                item.SetPlainText("Slot " + slot + "  ·  " + (full ? (string.IsNullOrEmpty(d.heroName) ? "Adventurer" : d.heroName) : "empty"));
                bool finished = full && Throne.GameEnd.IsComplete(d.flags);
                item.Interactable = (full && (!finished || forNew)) || forNew;   // a finished story: can be overwritten or deleted, not loaded
                var info = MenuStyle.Label("Slot Info", slotsView, finished ? "Story complete  ·  " + Played(d) + "  ·  Level " + Mathf.Max(1, d.hero.level) : full ? "Level " + Mathf.Max(1, d.hero.level) + "  ·  " + ChapterName(d) + " · " + PlaceName(d) : forNew ? "A new adventure starts here." : "", MenuStyle.BodyItalic, 14, MenuStyle.TextMuted);
                info.horizontalOverflow = HorizontalWrapMode.Overflow;
                MenuStyle.At(info, 28f, y + 38f, ColW - 28f, 22f);
                if (full) slotsGroup.Add(MenuStyle.MenuItem(slotsView, "Delete", ColW - DeleteW, y, DeleteW, () => AskDelete(slot, d), 15, 38f));
                if (full) Player.HeroLooks.PortraitImage(slotsView, d.heroLook, -58f, y + 4f, 52f);   // the slot's hero
                y += SlotRowH;
            }
            slotsGroup.Add(MenuStyle.MenuItem(slotsView, "Back", 0f, y + 4f, ColW, () => Show(mainView, mainGroup)));
            Show(slotsView, slotsGroup);
        }

        void PickSlot(int slot)
        {
            string path = SaveSystem.SlotPath(slot);
            if (!slotsForNew)
            {
                var d = SaveSystem.Read(path); if (d == null) return;
                if (Throne.GameEnd.IsComplete(d.flags)) { Audio.AudioDirector.Play(Audio.SfxKind.Refuse, 0.7f); return; }   // the story is over
                SaveSystem.ActiveSlot = slot;
                StartCoroutine(StartGame(true, d.heroName));
                return;
            }
            newSlot = slot;
            if (!SaveSystem.Exists(path)) { ShowNewGame(); return; }
            var old = SaveSystem.Read(path);
            Ask("Slot " + slot + " holds " + (old != null ? SaveLine1(old) : "a saved game") + ".\nA new game here replaces it the first time it saves.", "Use this slot", ShowNewGame, () => ShowSlots(true));
        }

        void ShowNewGame()
        {
            saveWarning.text = "Slot " + newSlot + (SaveSystem.Exists(SaveSystem.SlotPath(newSlot)) ? ": the saved game there is replaced when this one first saves." : ".");
            Show(newView, newGroup);
        }

        void AskDelete(int slot, SaveData d)
        {
            Ask("Delete slot " + slot + " — " + SaveLine1(d) + ", " + SaveLine2(d) + "?\nThis can't be undone. Cutscenes you have seen stay unlocked.", "Yes, delete it", () =>
            {
                SaveSystem.Delete(slot);
                // the title's backdrop and Continue follow the newest save that is left
                int newest = SaveSystem.NewestSlot();
                if (newest > 0) SaveSystem.ActiveSlot = newest;
                ReloadTitle();
            }, () => ShowSlots(slotsForNew));
        }

        /// <summary>A yes / no question in the panel (deleting a slot, starting over a saved game).</summary>
        void Ask(string question, string yes, System.Action onYes, System.Action onNo)
        {
            if (confirmView == null)
            {
                confirmView = View("Confirm View");
                confirmGroup = new MenuGroup();
                Heading(confirmView, "Are you sure?");
                confirmText = MenuStyle.Label("Question", confirmView, "", MenuStyle.BodyItalic, 19, MenuStyle.TextBody);
                confirmText.horizontalOverflow = HorizontalWrapMode.Wrap;
                MenuStyle.At(confirmText, 0f, 50f, ColW, 120f);
                confirmYes = confirmGroup.Add(MenuStyle.MenuItem(confirmView, "Yes", 0f, 180f, ColW, () => confirmed?.Invoke()));
                confirmGroup.Add(MenuStyle.MenuItem(confirmView, "No", 0f, 226f, ColW, () => declined?.Invoke()));
            }
            confirmText.text = question;
            confirmYes.SetText(yes);
            confirmed = onYes; declined = onNo;
            Show(confirmView, confirmGroup);
            confirmGroup.Select(1);   // "No" first: a stray Enter never deletes anything
        }

        System.Action declined;

        /// <summary>After a delete: the title starts over, so its backdrop, music and save summary match what is left.</summary>
        void ReloadTitle()
        {
            starting = true;
            UnityEngine.SceneManagement.SceneManager.LoadScene(UnityEngine.SceneManagement.SceneManager.GetActiveScene().name);
        }

        static string ChapterName(SaveData d)
        {
            bool F(string f) => d.flags != null && d.flags.Contains(f);
            if (Throne.GameEnd.IsComplete(d.flags)) return "The End";
            if (World.TitleScene.InChapter12(d)) return "Chapter XII";
            if (World.TitleScene.InChapter11(d)) return "Chapter XI";
            if (d.scene == GameSession.CanopyScene || F(Canopy.CanopyStory.Started)) return "Chapter X";
            if (d.scene == GameSession.WestlandsScene || d.scene == GameSession.AshvaleRuinsScene || F(Homecoming.HomecomingStory.Started)) return "Chapter IX";
            if (d.scene == GameSession.GreyspineScene || F(Mountain.GreyspineStory.Started)) return "Chapter VIII";
            if (d.scene == GameSession.WildwoodScene || F(Wildwood.WildwoodStory.Started)) return "Chapter VII";
            if (d.scene == GameSession.PitScene || F(Pit.PitStory.Started)) return "Chapter VI";
            if (d.scene == GameSession.VellmarkScene || d.scene == City.VellmarkInteriors.Scene || d.scene == City.CatacombsJob.Scene || F("chapter5_started")) return "Chapter V";
            if (d.scene == GameSession.GhostShipScene || d.scene == GameSession.HoldScene || F("chapter4_started")) return "Chapter IV";
            if (d.scene == GameSession.CoastScene || F("chapter3_started")) return "Chapter III";
            if (d.scene == GameSession.DesertScene || d.scene == "Temple" || d.scene == "Canyon" || F("chapter2_started") || F("ch2_arrived")) return "Chapter II";
            if (F("chapter0_started") && !F("chapter0_done") && d.scene == GameSession.HomesteadScene) return "Chapter 0";
            return "Chapter I";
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
                case City.VellmarkInteriors.Scene: return "Vellmark, indoors";
                case City.CatacombsJob.Scene: return "Vellmark's catacombs, level " + Mathf.Max(1, d.floor);
                default: return "Ashvale";
            }
        }

        // ---------------- flow ----------------

        void Show(RectTransform view, MenuGroup group)
        {
            if (starting) return;
            foreach (var v in new[] { mainView, newView, settingsView, creditsView, slotsView, confirmView })
                if (v != null) v.gameObject.SetActive(v == view);
            current = view;
            activeGroup = group;
            group.SelectFirst();
            if (preview != null) preview.gameObject.SetActive(view == newView);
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

        /// <summary>"12 h 40 min played".</summary>
        static string Played(SaveData d)
        {
            float sec = d != null && d.statistics != null ? d.statistics.playSeconds : 0f;
            int h = Mathf.FloorToInt(sec / 3600f), m = Mathf.FloorToInt(sec % 3600f / 60f);
            return (h > 0 ? h + " h " : "") + m + " min played";
        }

        void OnContinue()
        {
            if (save == null || Throne.GameEnd.IsComplete(save.flags)) return;
            StartCoroutine(StartGame(true, save.heroName));
        }

        void OnBegin()
        {
            string n = nameField.text != null ? nameField.text.Trim() : "";
            if (n.Length == 0) { nameError.text = "Enter a name first."; nameField.ActivateInputField(); return; }
            SaveSystem.ActiveSlot = newSlot;   // the new game saves into the slot picked for it
            StartCoroutine(StartGame(false, n, heroLook));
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

        IEnumerator StartGame(bool load, string heroName, int look = 0)
        {
            if (starting) yield break;
            starting = true;
            fadeTarget = 1f;
            fade.raycastTarget = true;
            // the loading card first, and only then the heavy work (the rig, the save, the world): a bare black screen
            // that hitched read as the game hanging (the user, 2026-11-15)
            LoadingScreen.Cover();
            float waited = 0f;
            while (!LoadingScreen.Covered && waited < 1.5f) { waited += Time.unscaledDeltaTime; yield return null; }
            yield return null;   // one frame with the card fully drawn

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
            session.BeginNewGame(string.IsNullOrEmpty(heroName) ? "Adventurer" : heroName, look);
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
            // the arrow keys (or A / D) browse the heroes while the name box isn't being typed in
            if (current == newView && !nameField.isFocused && UnityEngine.InputSystem.Keyboard.current != null)
            {
                var kb = UnityEngine.InputSystem.Keyboard.current;
                if (kb.leftArrowKey.wasPressedThisFrame || kb.aKey.wasPressedThisFrame) StepHero(-1);
                else if (kb.rightArrowKey.wasPressedThisFrame || kb.dKey.wasPressedThisFrame) StepHero(1);
            }
            activeGroup?.Tick();
        }
    }
}
