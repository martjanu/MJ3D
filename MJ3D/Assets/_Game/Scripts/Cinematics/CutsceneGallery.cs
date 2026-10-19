using System.Collections;
using System.Collections.Generic;
using Ashvale.AI;
using Ashvale.Core;
using Ashvale.Dungeon;
using Ashvale.Player;
using Ashvale.UI;
using Ashvale.World;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Ashvale.Cinematics
{
    /// <summary>
    /// Test scene "CutsceneGallery": a Gilded Dusk menu listing every story cutscene of the game. Pick one and it
    /// loads the scene it belongs to (town, Hollow floor 5, desert), stages what it needs (flags, the Queen's rune
    /// finale, the orb) and plays it; when it ends (or SKIP / Esc) you come back here. "Play all" runs them in order.
    /// While the gallery is active nothing is saved and the story consequences (travel after the Queen, quest
    /// hand-in, chapter-end screen after the incident) are suppressed so every scene can be replayed on its own.
    /// </summary>
    public class CutsceneGallery : MonoBehaviour
    {
        public const string SceneName = "CutsceneGallery";
        const string Arrival = "gallery";

        public static bool Active { get; private set; }
        static CutsceneGallery instance;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { Active = false; instance = null; }

        class Entry
        {
            public string title, where, note;
            public System.Func<IEnumerator> play;
        }

        readonly List<Entry> entries = new List<Entry>();
        Canvas canvas;
        GameObject menu;
        Text status, loveLabel;
        bool busy, playAll, lira;

        void Awake()
        {
            if (instance != null && instance != this)
            {
                // back in the gallery scene: the persistent controller takes over again
                instance.OnGalleryLoaded();
                Destroy(gameObject);
                return;
            }
            instance = this;
            Active = true;
            transform.SetParent(null);
            DontDestroyOnLoad(gameObject);
            Define();
            BuildMenu();
        }

        IEnumerator Start()
        {
            // the persistent game rig (hero, camera, UI) spawns itself after the first scene load
            for (int i = 0; i < 30 && GameSession.Current == null; i++) yield return null;
            if (GameSession.Current == null) GameSession.CreateRig();
            yield return null;
            OnGalleryLoaded();
        }

        void OnDestroy()
        {
            if (instance == this) { instance = null; Active = false; }
        }

        void OnGalleryLoaded()
        {
            var h = Hero.Current;
            if (h != null) { h.Damageable.Invulnerable = true; h.RestoreAll(); }
            var sp = SpawnPoint.Find(Arrival);
            if (sp != null) GameSession.PlaceHero(sp.transform.position, sp.transform.eulerAngles.y);
            var s = GameSession.Current;
            if (s != null && s.IsTraveling) s.Arrived(null, null);   // this scene has no manager of its own to end the travel
            Time.timeScale = 1f;
            GameInput.GameplayBlocked = true;   // the hero just stands in the gallery
            if (!busy) ShowMenu(true);
        }

        // ================================================================= the list

        void Define()
        {
            Add("Opening", "Ashvale · new game", "Corwin Hale's last descent, the newcomer arrives", () => InTown(() => OpeningCutscene.Play(HeroName())));
            Add("The orb appears", "Ashvale · Hollow path", "Right after the bones are handed in: the orb blooms over the path", () => InTown(() =>
            {
                SetFlags(SkyOrb.Stage1);
                OrbCutscene.Play();
            }));
            Add("Fennick & the stranger", "Ashvale · cave yard", "The orb above the Hollow, Aldric gives the Blue Flame Rune", () => InTown(() =>
            {
                SetFlags(SkyOrb.Stage1, SkyOrb.Stage2, "stranger_arrived");
                RuneCutscene.Play();
            }));
            Add("Falling in love", "Ashvale · bench by the well", "After the date — with the chosen girl (toggle below)", () => InTown(() =>
            {
                SetFlags(Romance.MetFlag, Romance.Favour1, Romance.Favour2, Romance.DateDone);
                LoveCutscene.Play();
            }));
            Add("The Queen's death", "Mossfang Hollow · floor 5", "Blue Flame Rune finale, the Queen dies, the cave collapses", QueenDeath);
            Add("The teleport incident", "Ashvale · cave yard", "The orb bursts and takes the whole village", Incident);
            Add("Chapter I ending screen", "Ashvale", "Statistics card after the incident", EndingScreen);
            Add("Chapter II: finding Sunwell", "The Sunscar · south of the village", "After the long walk: walls, palms — civilization, finally", FindSunwell);
            Add("Chapter II: waking in the sand", "The Sunscar", "The hero wakes, the Great Sandworm bursts out (the fight is skipped here)", DesertArrival);
        }

        void Add(string title, string where, string note, System.Func<IEnumerator> play) =>
            entries.Add(new Entry { title = title, where = where, note = note, play = play });

        static string HeroName()
        {
            var s = GameSession.Current;
            return s != null && !string.IsNullOrEmpty(s.HeroName) ? s.HeroName : "Adventurer";
        }

        void SetFlags(params string[] flags)
        {
            var s = GameSession.Current;
            if (s == null) return;
            foreach (var f in flags) s.Flags.Set(f, true);
        }

        void ApplyRomance()
        {
            var s = GameSession.Current;
            if (s == null) return;
            s.Flags.Set(Romance.LiraFlag, lira);
            s.Flags.Set(Romance.ElinFlag, !lira);
        }

        // ================================================================= staging

        IEnumerator Go(string scene, string arrival)
        {
            var s = GameSession.Current;
            if (s == null) yield break;
            ApplyRomance();
            s.Travel(scene, arrival);
            yield return null;
            while (s != null && (s.IsTraveling || SceneManager.GetActiveScene().name != scene)) yield return null;
            yield return new WaitForSecondsRealtime(0.6f);
            var h = Hero.Current;
            if (h != null) { h.Damageable.Invulnerable = true; h.RestoreAll(); }
        }

        IEnumerator InTown(System.Action start)
        {
            yield return Go(GameSession.TownScene, Arrival);
            start();
            yield return WaitForCutscene(5f);
        }

        IEnumerator QueenDeath()
        {
            yield return Go(GameSession.DungeonScene, GameSession.ArriveDungeonTop);
            var dm = DungeonManager.Current;
            for (float t = 0f; t < 10f && (dm == null || dm.IsLoading || dm.CurrentFloor < 1); t += Time.unscaledDeltaTime) { dm = DungeonManager.Current; yield return null; }
            if (dm == null) { Status("The dungeon didn't load."); yield break; }
            var enter = typeof(DungeonManager).GetMethod("EnterFloor", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Public);
            if (enter == null) { Status("Can't reach floor 5."); yield break; }
            yield return dm.StartCoroutine((IEnumerator)enter.Invoke(dm, new object[] { DungeonManager.BossFloorNumber, true, true }));
            yield return new WaitForSecondsRealtime(0.5f);
            var q = SpiderQueen.Current;
            if (q == null) { Status("The Queen didn't spawn."); yield break; }
            // stand the hero in the arena facing her, then fire the rune
            Vector3 qp = q.transform.position;
            Vector3 at = qp + q.transform.forward * 7f;
            if (UnityEngine.AI.NavMesh.SamplePosition(at, out var hit, 4f, UnityEngine.AI.NavMesh.AllAreas)) at = hit.position;
            Vector3 look = qp - at;
            GameSession.PlaceHero(at, Mathf.Atan2(look.x, look.z) * Mathf.Rad2Deg);
            yield return new WaitForSecondsRealtime(0.8f);
            q.PlayRuneFinaleForGallery();
            yield return WaitForCutscene(12f);
        }

        IEnumerator Incident()
        {
            var s = GameSession.Current;
            if (s == null) yield break;
            SetFlags(SkyOrb.Stage1, SkyOrb.Stage2, SkyOrb.Stage3);
            // the town plays it by itself when the hero arrives through the teleport
            yield return Go(GameSession.TownScene, QueenDeathCutscene.IncidentArrival);
            yield return WaitForCutscene(5f);
        }

        IEnumerator EndingScreen()
        {
            yield return Go(GameSession.TownScene, Arrival);
            var screen = FindAnyObjectByType<StoryScreen>();
            if (screen == null) { Status("No story screen in the rig."); yield break; }
            screen.ShowEnding();
            yield return null;
            Status("Close the screen to come back (the Chapter II button travels on).");
            while (StoryScreen.IsOpen) yield return null;
            var s = GameSession.Current;
            while (s != null && s.IsTraveling) yield return null;
            if (s != null && SceneManager.GetActiveScene().name == GameSession.DesertScene) yield return new WaitForSecondsRealtime(6f);
        }

        IEnumerator FindSunwell()
        {
            var s = GameSession.Current;
            if (s == null) yield break;
            SetFlags("ch2_arrived", Desert.SandwormFight.DoneFlag, "poi_village");   // already found: no second trigger
            yield return Go(GameSession.DesertScene, "gallery_desert");
            Vector3 at = Desert.Sandworm.Ground(new Vector3(6f, 0f, -72f));
            GameSession.PlaceHero(at, 0f);
            yield return new WaitForSecondsRealtime(0.3f);
            SunwellCutscene.Play(at);
            yield return WaitForCutscene(3f);
        }

        IEnumerator DesertArrival()
        {
            var s = GameSession.Current;
            if (s == null) yield break;
            s.Flags.Set("ch2_arrived", false);
            yield return Go(GameSession.DesertScene, GameSession.ArriveChapter2);
            yield return WaitForCutscene(8f);
        }

        IEnumerator WaitForCutscene(float startTimeout)
        {
            float t = 0f;
            while (!Cutscene.Active && t < startTimeout) { t += Time.unscaledDeltaTime; yield return null; }
            if (!Cutscene.Active) { Status("The cutscene didn't start."); yield break; }
            while (Cutscene.Active) yield return null;
            yield return new WaitForSecondsRealtime(0.8f);
        }

        // ================================================================= running

        void Play(int index, bool all)
        {
            if (busy) return;
            playAll = all;
            StartCoroutine(Run(index));
        }

        IEnumerator Run(int index)
        {
            busy = true;
            ShowMenu(false);
            for (int i = index; i < entries.Count; i++)
            {
                if (GameSession.Current == null) break;
                Status("");
                yield return entries[i].play();
                if (!playAll) break;
            }
            busy = false;
            var s = GameSession.Current;
            if (s == null) { Destroy(gameObject); yield break; }   // quit to title from a screen
            while (s.IsTraveling) yield return null;
            if (SceneManager.GetActiveScene().name != SceneName) s.Travel(SceneName, Arrival);
            else OnGalleryLoaded();
        }

        void Status(string msg)
        {
            if (status != null) status.text = msg;
            if (!string.IsNullOrEmpty(msg)) Debug.Log("[Gallery] " + msg);
        }

        // ================================================================= menu

        void ShowMenu(bool on)
        {
            if (menu != null) menu.SetActive(on);
            GameInput.GameplayBlocked = true;
        }

        void BuildMenu()
        {
            canvas = MenuStyle.CreateCanvas("Cutscene Gallery", 900, transform);
            menu = new GameObject("Menu", typeof(RectTransform));
            menu.transform.SetParent(canvas.transform, false);
            var root = (RectTransform)menu.transform;
            root.anchorMin = Vector2.zero; root.anchorMax = Vector2.one; root.offsetMin = root.offsetMax = Vector2.zero;

            var bg = UIFactory.Image("Background", root, new Color(0.02f, 0.022f, 0.04f, 1f), true);
            UIFactory.Fill(bg.rectTransform);
            MenuStyle.Vignette(root, new Vector2(0.5f, 0.55f), 0.35f, 0.7f);

            var panel = UIFactory.Image("Panel", root, MenuStyle.Ink, true);
            var prt = panel.rectTransform;
            prt.anchorMin = prt.anchorMax = prt.pivot = new Vector2(0.5f, 0.5f);
            prt.anchoredPosition = Vector2.zero; prt.sizeDelta = new Vector2(700f, 660f);
            MenuStyle.Frame(panel.rectTransform, 0.55f, 6f);

            var title = MenuStyle.Label("Title", panel.transform, MenuStyle.Spaced("CUTSCENE GALLERY"), MenuStyle.Display, 26, MenuStyle.Gold, TextAnchor.MiddleCenter);
            MenuStyle.At(title, 0f, 22f, 700f, 40f);
            var sub = MenuStyle.Label("Sub", panel.transform, "Every story scene, for checking how it looks. SKIP or Esc ends a scene early.", MenuStyle.BodyItalic, 16, MenuStyle.TextSoft, TextAnchor.MiddleCenter);
            MenuStyle.At(sub, 0f, 62f, 700f, 24f);
            MenuStyle.Ornament(panel.transform, 230f, 94f, 240f, MenuStyle.GoldLine);

            float y = 112f;
            for (int i = 0; i < entries.Count; i++)
            {
                int idx = i;
                var e = entries[i];
                MenuStyle.MenuItem(panel.transform, (i + 1) + ".  " + e.title, 40f, y, 620f, () => Play(idx, false), 19, 34f);
                var note = MenuStyle.Label("Note " + i, panel.transform, e.where + "  ·  " + e.note, MenuStyle.Body, 14, MenuStyle.TextMuted, TextAnchor.UpperLeft);
                MenuStyle.At(note, 74f, y + 31f, 600f, 20f);
                y += 54f;
            }

            MenuStyle.Line("Rule", panel.transform, 40f, y + 6f, 620f, 1f, new Color(MenuStyle.GoldLine.r, MenuStyle.GoldLine.g, MenuStyle.GoldLine.b, 0.35f));
            MenuStyle.MenuItem(panel.transform, "Play all in order", 40f, y + 16f, 300f, () => Play(0, true), 18, 38f);
            var love = MenuStyle.MenuItem(panel.transform, "Girl", 380f, y + 16f, 280f, ToggleLove, 18, 38f);
            loveLabel = love.GetComponentInChildren<Text>();
            UpdateLove();
            MenuStyle.MenuItem(panel.transform, "Quit to title", 40f, y + 58f, 300f, Quit, 16, 34f);

            status = MenuStyle.Label("Status", panel.transform, "", MenuStyle.BodyItalic, 16, MenuStyle.Danger, TextAnchor.MiddleCenter);
            MenuStyle.At(status, 0f, y + 96f, 700f, 26f);
            prt.sizeDelta = new Vector2(700f, y + 130f);   // grows with the number of scenes
        }

        void ToggleLove() { lira = !lira; UpdateLove(); }
        void UpdateLove() { if (loveLabel != null) loveLabel.text = MenuStyle.Spaced(lira ? "GIRL: LIRA" : "GIRL: ELIN"); }

        void Quit()
        {
            var s = GameSession.Current;
            Active = false;
            Destroy(gameObject);
            if (s != null) s.QuitToTitle();
            else SceneManager.LoadScene(GameSession.TitleScene);
        }
    }
}
