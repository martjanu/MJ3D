using Ashvale.Core;
using Ashvale.Save;
using Ashvale.World;
using UnityEngine;
using UnityEngine.UI;

namespace Ashvale.UI
{
    /// <summary>
    /// Esc menu in the Gilded Dusk style: the game stops (time scale 0, gameplay input blocked).
    /// Resume, save, load (confirm), settings, quit to title (confirm), save &amp; quit, plus the running
    /// statistics. Esc first closes open windows, then this; inside Settings it goes back to the list.
    /// </summary>
    public class PauseMenu : MonoBehaviour
    {
        const float W = 460f, H = 640f, X = 52f, ColW = W - 2f * X;

        RectTransform root, listView, settingsView;
        MenuGroup listGroup, settingsGroup, activeGroup;
        MenuItemView saveItem, loadItem, titleItem;
        Text stats, status;
        float previousTimeScale = 1f;
        bool loadArmed, titleArmed;

        public const int PauseOrder = 970;
        public static bool IsOpen { get; private set; }

        void Start()
        {
            // over every other window, map and prompt (the user, 2026-11-19: "the Escape window must be above all other UI"); under the loading screen
            var canvas = MenuStyle.CreateCanvas("Pause Canvas", PauseOrder, transform);
            var dim = UIFactory.Image("Pause Menu", canvas.transform, new Color(0.01f, 0.012f, 0.02f, 0.62f), true);
            UIFactory.Fill(dim.rectTransform);
            root = dim.rectTransform;

            var win = UIFactory.Image("Pause Window", root, MenuStyle.InkSolid, true);
            var wr = win.rectTransform;
            wr.anchorMin = wr.anchorMax = new Vector2(0.5f, 0.5f); wr.pivot = new Vector2(0.5f, 0.5f);
            wr.sizeDelta = new Vector2(W, H); wr.anchoredPosition = Vector2.zero;
            MenuStyle.Frame(wr, 0.55f, 7f);

            MenuStyle.Crest(wr, W / 2f - 16f, 34f, 32f);
            var title = MenuStyle.Label("Title", wr, MenuStyle.Spaced("PAUSED"), MenuStyle.Display, 30, MenuStyle.Gold, TextAnchor.MiddleCenter);
            title.fontStyle = FontStyle.Bold;
            MenuStyle.At(title, 0f, 74f, W, 44f);
            MenuStyle.Ornament(wr, X, 126f, ColW, MenuStyle.GoldLine);

            listView = UIFactory.Rect("List", wr, new Vector2(0f, 1f), new Vector2(0f, 1f), Vector2.zero, Vector2.zero);
            UIFactory.TopLeft(listView, X, 146f, ColW, H - 160f);
            listGroup = new MenuGroup();
            float y = 0f;
            listGroup.Add(MenuStyle.MenuItem(listView, "Resume", 0f, y, ColW, Close)); y += 44f;
            saveItem = listGroup.Add(MenuStyle.MenuItem(listView, "Save Game", 0f, y, ColW, OnSave)); y += 44f;
            loadItem = listGroup.Add(MenuStyle.MenuItem(listView, "Load Game", 0f, y, ColW, OnLoad)); y += 44f;
            listGroup.Add(MenuStyle.MenuItem(listView, "Settings", 0f, y, ColW, ShowSettings)); y += 44f;
            titleItem = listGroup.Add(MenuStyle.MenuItem(listView, "Quit to Title", 0f, y, ColW, OnQuitToTitle)); y += 44f;
            listGroup.Add(MenuStyle.MenuItem(listView, "Save & Quit Game", 0f, y, ColW, OnQuit)); y += 52f;

            MenuStyle.Line("Rule", listView, 0f, y, ColW, 1f, new Color(MenuStyle.GoldLine.r, MenuStyle.GoldLine.g, MenuStyle.GoldLine.b, 0.4f));
            stats = MenuStyle.Label("Statistics", listView, "", MenuStyle.Body, 18, MenuStyle.TextBody, TextAnchor.UpperLeft);
            stats.fontStyle = FontStyle.Bold;
            stats.lineSpacing = 1.05f;
            MenuStyle.At(stats, 0f, y + 12f, ColW, 110f);
            status = MenuStyle.Label("Status", listView, "", MenuStyle.BodyItalic, 17, MenuStyle.TextBright, TextAnchor.UpperLeft);
            status.horizontalOverflow = HorizontalWrapMode.Wrap;
            MenuStyle.At(status, 0f, y + 122f, ColW, 44f);

            settingsView = UIFactory.Rect("Settings", wr, new Vector2(0f, 1f), new Vector2(0f, 1f), Vector2.zero, Vector2.zero);
            UIFactory.TopLeft(settingsView, X, 146f, ColW, H - 160f);
            settingsGroup = new MenuGroup();
            float scrollH = H - 160f - 56f;
            var content = UIScroll.Create(settingsView, 0f, 4f, ColW, scrollH);
            float sy = SettingsPanel.Build(content, 0f, 0f, ColW - UIScroll.BarW - 8f);
            UIScroll.SetHeight(content, sy);
            settingsGroup.Add(MenuStyle.MenuItem(settingsView, "Back", 0f, 4f + scrollH + 6f, ColW, ShowList));

            root.gameObject.SetActive(false);
        }

        void Update()
        {
            if (root == null) return;
            if (GameInput.PausePressed && !GameWindow.EscConsumedThisFrame && !Cinematics.Cutscene.Active && !Ghost.ReadablePage.IsOpen)
            {
                if (IsOpen)
                {
                    GameWindow.ConsumeEsc();
                    if (settingsView.gameObject.activeSelf) ShowList(); else Close();
                    return;
                }
                if (GameWindow.HandleEsc()) return;   // Esc first closes every open window / panel
                if (!GameWindow.AnythingOpen) { GameWindow.ConsumeEsc(); Open(); return; }
            }
            if (IsOpen && activeGroup != null) activeGroup.Tick();
        }

        public void Open()
        {
            var session = GameSession.Current;
            if (session == null || session.IsTraveling) return;
            IsOpen = true;
            previousTimeScale = Time.timeScale > 0f ? Time.timeScale : 1f;
            Time.timeScale = 0f;
            GameInput.GameplayBlocked = true;
            root.gameObject.SetActive(true);
            ItemTooltip.Hide();
            loadArmed = titleArmed = false;
            status.text = "";
            ShowList();
        }

        public void Close()
        {
            if (!IsOpen) return;
            IsOpen = false;
            Time.timeScale = previousTimeScale;
            GameInput.GameplayBlocked = false;
            root.gameObject.SetActive(false);
        }

        void ShowList()
        {
            listView.gameObject.SetActive(true);
            settingsView.gameObject.SetActive(false);
            activeGroup = listGroup;
            Refresh();
            listGroup.SelectFirst();
        }

        void ShowSettings()
        {
            listView.gameObject.SetActive(false);
            settingsView.gameObject.SetActive(true);
            activeGroup = settingsGroup;
            settingsGroup.SelectFirst();
        }

        void Refresh()
        {
            var s = GameSession.Current;
            string blocked = s != null ? s.SaveBlockedReason() : "No game session.";
            saveItem.Interactable = blocked == null;
            loadItem.Interactable = SaveSystem.Exists();
            loadItem.SetText(loadArmed ? "Confirm Load" : "Load Game");
            titleItem.SetText(titleArmed ? "Confirm Quit" : "Quit to Title");
            if (s == null) { stats.text = ""; return; }
            var st = s.Statistics;
            stats.text = s.HeroName + "  ·  Day " + s.Clock.Day + ", " + s.Clock.TimeLabel() + "\n" +
                         "Enemies defeated: " + st.EnemiesKilled + "\n" +
                         "Deaths: " + st.Deaths;
            if (blocked != null && string.IsNullOrEmpty(status.text)) status.text = blocked;
            if (!SaveSystem.Exists() && string.IsNullOrEmpty(status.text)) status.text = "No saved game yet: the game saves automatically when you enter the village, or use Save Game.";
        }

        void OnSave()
        {
            var s = GameSession.Current;
            if (s == null) return;
            status.text = s.SaveGame() ? "Game saved." : (s.SaveBlockedReason() ?? "Saving failed (see the log).");
            loadArmed = titleArmed = false;
            Refresh();
        }

        void OnLoad()
        {
            titleArmed = false;
            if (!loadArmed)
            {
                loadArmed = true;
                status.text = "Load the saved game? Progress since your last save will be lost.";
                Refresh();
                return;
            }
            var s = GameSession.Current;
            Close();
            if (s == null || !s.LoadGame()) UIMessageEvent.Warn("No saved game to load.");
        }

        void OnQuitToTitle()
        {
            loadArmed = false;
            if (!titleArmed)
            {
                titleArmed = true;
                status.text = "Return to the title screen? Progress since your last save will be lost.";
                Refresh();
                return;
            }
            var s = GameSession.Current;
            Close();
            if (s != null) s.QuitToTitle();
        }

        void OnQuit()
        {
            var s = GameSession.Current;
            if (s != null) s.SaveGame();
            Close();
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }

        void OnDestroy()
        {
            if (IsOpen) { Time.timeScale = previousTimeScale; GameInput.GameplayBlocked = false; }
            IsOpen = false;
        }
    }
}
