using System.Collections.Generic;
using Ashvale.Core;
using Ashvale.Dialogue;
using Ashvale.Quests;
using Ashvale.World;
using UnityEngine;
using UnityEngine.UI;

namespace Ashvale.UI
{
    /// <summary>
    /// Full-screen story card in the Gilded Dusk style: the chapter intro when a new game begins and the
    /// chapter ending (with the run's statistics) after the final quest is turned in. Pauses the game.
    /// </summary>
    public class StoryScreen : MonoBehaviour
    {
        const float W = 860f, X = 70f, ColW = W - 2f * X;

        RectTransform root, card;
        Image overlay;
        Text kicker, title, subtitle, body, stats, stats2;
        readonly List<Canvas> hiddenCanvases = new List<Canvas>();
        MenuGroup group;
        readonly List<MenuItemView> buttons = new List<MenuItemView>();
        float openedAt;
        float previousTimeScale = 1f;

        public static bool IsOpen { get; private set; }

        void Start()
        {
            var canvas = MenuStyle.CreateCanvas("Story Canvas", 40, transform);
            overlay = UIFactory.Image("Story Overlay", canvas.transform, new Color(0.02f, 0.02f, 0.035f, 0.97f), true);
            root = overlay.rectTransform;
            UIFactory.Fill(root);

            var c = UIFactory.Image("Card", root, new Color(0f, 0f, 0f, 0f));
            card = c.rectTransform;
            card.anchorMin = card.anchorMax = new Vector2(0.5f, 0.5f);
            card.pivot = new Vector2(0.5f, 0.5f);
            card.sizeDelta = new Vector2(W, 620f);
            card.anchoredPosition = Vector2.zero;
            MenuStyle.Frame(card, 0.45f, 0f);
            MenuStyle.Crest(card, W / 2f - 22f, 22f, 44f);

            kicker = MenuStyle.Label("Kicker", card, "", MenuStyle.Display, 14, MenuStyle.TextSoft, TextAnchor.MiddleCenter);
            MenuStyle.At(kicker, 0f, 78f, W, 22f);
            title = MenuStyle.Label("Title", card, "", MenuStyle.Display, 40, MenuStyle.Gold, TextAnchor.MiddleCenter);
            title.fontStyle = FontStyle.Bold;
            MenuStyle.At(title, 20f, 102f, W - 40f, 54f);
            title.horizontalOverflow = HorizontalWrapMode.Overflow;   // one line; Show() shrinks long titles to fit
            MenuStyle.Ornament(card, X + 120f, 164f, ColW - 240f, MenuStyle.GoldLine);
            subtitle = MenuStyle.Label("Subtitle", card, "", MenuStyle.BodyItalic, 22, MenuStyle.TextBody, TextAnchor.MiddleCenter);
            MenuStyle.At(subtitle, X, 176f, ColW, 30f);
            subtitle.horizontalOverflow = HorizontalWrapMode.Wrap;
            subtitle.resizeTextForBestFit = true;
            subtitle.resizeTextMinSize = 14;
            subtitle.resizeTextMaxSize = 22;

            body = MenuStyle.Label("Body", card, "", MenuStyle.Body, 20, MenuStyle.TextBody, TextAnchor.UpperCenter);
            body.horizontalOverflow = HorizontalWrapMode.Wrap;
            body.lineSpacing = 1.12f;
            MenuStyle.At(body, X, 222f, ColW, 220f);

            stats = MenuStyle.Label("Stats", card, "", MenuStyle.Body, 19, MenuStyle.TextBright, TextAnchor.UpperCenter);
            stats.supportRichText = true;
            stats.lineSpacing = 1.15f;
            MenuStyle.At(stats, X, 330f, ColW / 2f - 10f, 120f);
            stats2 = MenuStyle.Label("Stats 2", card, "", MenuStyle.Body, 19, MenuStyle.TextBright, TextAnchor.UpperCenter);
            stats2.supportRichText = true;
            stats2.lineSpacing = 1.15f;
            MenuStyle.At(stats2, X + ColW / 2f + 10f, 330f, ColW / 2f - 10f, 120f);

            var hint = MenuStyle.KeyHint(card, "ENTER", "CONTINUE");
            hint.anchorMin = hint.anchorMax = new Vector2(1f, 0f);
            hint.pivot = new Vector2(1f, 0f);
            hint.anchoredPosition = new Vector2(-28f, 22f);

            root.gameObject.SetActive(false);
        }

        void OnEnable()
        {
            EventBus.Subscribe<ChapterEndedEvent>(OnChapterEnded);
            EventBus.Subscribe<SceneEnteredEvent>(OnSceneEntered);
        }

        void OnDisable()
        {
            EventBus.Unsubscribe<ChapterEndedEvent>(OnChapterEnded);
            EventBus.Unsubscribe<SceneEnteredEvent>(OnSceneEntered);
        }

        void OnSceneEntered(SceneEnteredEvent e)
        {
            var s = GameSession.Current;
            if (s == null || s.LastArrivalId != GameSession.ArriveNewGame || s.Flags.Has(StoryFlags.Intro)) return;
            StartCoroutine(ShowIntroSoon());
        }

        System.Collections.IEnumerator ShowIntroSoon()
        {
            yield return null;
            var s = GameSession.Current;
            if (s == null || s.Flags.Has(StoryFlags.Intro)) yield break;
            // the opening cutscene replaces the old text card (ShowIntro kept for reference);
            // its completion path (end or skip) sets the intro flag
            if (!Cinematics.Cutscene.Active) Cinematics.OpeningCutscene.Play(s.HeroName);
        }

        public void ShowIntro(string heroName)
        {
            Show("CHAPTER I", "ASHVALE", "The Mossfang Hollow",
                "The cart leaves you at the edge of Ashvale with a dented sword, a few coins and a letter of introduction nobody asked for. " +
                "Below the village, the old mine they call the Mossfang Hollow has started breathing again: rats the size of dogs, " +
                "bones that walk, and something deeper that spins.\n\n" +
                "The Adventurers' Guild takes anyone who can pay the registration fee, " + heroName + ". Lira keeps the ledger. Brannoc keeps the work.",
                null,
                new[] { "Begin" }, new System.Action[] { Close });
        }

        void OnChapterEnded(ChapterEndedEvent e) => StartCoroutine(ShowEndingSoon());

        System.Collections.IEnumerator ShowEndingSoon()
        {
            yield return new WaitForSecondsRealtime(1.5f);
            ShowEnding();
        }

        public void ShowEnding()
        {
            var s = GameSession.Current;
            if (s == null) return;
            var st = s.Statistics;
            int turnedIn = 0, total = 0;
            foreach (var q in s.Quests.All) { total++; if (q.State == QuestState.TurnedIn) turnedIn++; }
            string gold = UIFactory.Hex(MenuStyle.Gold), soft = UIFactory.Hex(MenuStyle.TextSoft);
            var lines =
                TimeRow(1, true, turnedIn, total, soft, gold) + Row("Days in Ashvale", s.Clock.Day.ToString(), soft, gold) +
                Row("Time played", PlayTime(st.PlaySeconds), soft, gold) +
                Row("Enemies slain", st.EnemiesKilled.ToString(), soft, gold) +
                Row("Deaths", st.Deaths.ToString(), soft, gold) + "|" +
                Row("Gold earned", st.GoldEarned.ToString(), soft, gold) +
                Row("Quests finished", turnedIn + " of " + total, soft, gold) +
                Row("Guild rank", s.Quests.CurrentRank.ToString(), soft, gold);
            bool chapter2 = Application.CanStreamedLevelBeLoaded(GameSession.DesertScene);
            Show("CHAPTER I · COMPLETE", "THE TELEPORTATION INCIDENT", Cinematics.IncidentCutscene.Subtitle,
                "The Queen burned in blue fire, the orb tore Ashvale apart and scattered everyone you knew. " +
                Cinematics.Romance.Name + " is out there somewhere. " + (chapter2 ? "Chapter II begins under a burning sky." : "Chapter II — coming soon."),
                lines,
                Cinematics.CutsceneGallery.Active ? new[] { "Back to the gallery" } : chapter2 ? new[] { "Continue to Chapter II", "Quit to title" } : new[] { "Quit to title" },
                Cinematics.CutsceneGallery.Active ? new System.Action[] { Close }   // as the other chapters' cards
                : chapter2 ? new System.Action[] { () => { Close(); if (GameSession.Current != null) GameSession.Current.BeginChapter2(); }, () => { Close(); GameSession.Current?.QuitToTitle(); } }
                : new System.Action[] { () => { Close(); GameSession.Current?.QuitToTitle(); } });
        }

        /// <summary>The end of Chapter II (setting off on the coast road): the chapter's own numbers, like after Chapter I.</summary>
        public static void ShowChapterTwoEnding()
        {
            var screen = FindFirstObjectByType<StoryScreen>();
            if (screen != null) screen.ShowEnding2();
        }

        public void ShowEnding2()
        {
            var s = GameSession.Current;
            if (s == null) return;
            var st = s.Statistics;
            bool b = st.Ch2Set;   // older saves didn't record where the chapter began: totals then
            int turnedIn = 0, total = 0;
            foreach (var q in s.Quests.All)
            {
                if (q.Def == null || !q.Def.id.StartsWith("q_ch2")) continue;
                total++; if (q.State == QuestState.TurnedIn) turnedIn++;
            }
            int worms = s.Flags.Has(Desert.SandwormFight.DoneFlag) ? 1 : 0;
            while (s.Flags.Has("sandworm_kill_" + (worms + 1)) && worms < 999) worms++;
            int bosses = (s.Flags.Has("temple_cleared") ? 1 : 0) + (s.Flags.Has("canyon_cleared") ? 1 : 0) + (s.Flags.Has("temple_warden_dead") ? 1 : 0);
            int places = 0, allPlaces = 0;
            var dm = Desert.DesertManager.Current;
            if (dm != null) foreach (var p in dm.Pois) if (p != null) { allPlaces++; if (p.Discovered) places++; }
            string gold = UIFactory.Hex(MenuStyle.Gold), soft = UIFactory.Hex(MenuStyle.TextSoft);
            var lines =
                Row("Days in the Sunscar", (s.Clock.Day - (b ? st.Ch2Day : 0) + (b ? 1 : 0)).ToString(), soft, gold) +
                TimeRow(2, true, turnedIn, total, soft, gold) +
                Row("Enemies slain", (st.EnemiesKilled - (b ? st.Ch2Kills : 0)).ToString(), soft, gold) +
                Row("Sandworms slain", worms.ToString(), soft, gold) +
                Row("Guardians defeated", bosses + " of 3", soft, gold) + "|" +
                Row("Deaths", (st.Deaths - (b ? st.Ch2Deaths : 0)).ToString(), soft, gold) +
                Row("Gold earned", (st.GoldEarned - (b ? st.Ch2Gold : 0)).ToString(), soft, gold) +
                Row("Places found", allPlaces > 0 ? places + " of " + allPlaces : places.ToString(), soft, gold) +
                Row("Quests finished", turnedIn + " of " + total, soft, gold) +
                Row("Level", s != null && Player.Hero.Current != null ? Player.Hero.Current.Stats.Level.ToString() : "?", soft, gold);
            bool chapter3 = Application.CanStreamedLevelBeLoaded(GameSession.CoastScene);
            Show("CHAPTER II · COMPLETE", "THE SUNSCAR", "Sunwell fell — and you reached the sea",
                "The worms came out of the storm and Sunwell fell. Elder Oshane put her old tent in your arms and sent you north; " +
                "three days and three nights later you smelled salt on the wind. Beyond the last dune: the sea, a harbour, and somewhere past it the way home. " +
                (chapter3 ? "Chapter III begins on the coast." : "Chapter III — coming soon. (Your last save is in Sunwell, just before the worms came.)"),
                lines,
                Cinematics.CutsceneGallery.Active ? new[] { "Back to the gallery" } : chapter3 ? new[] { "Continue to Chapter III", "Quit to title" } : new[] { "Quit to title" },
                Cinematics.CutsceneGallery.Active ? new System.Action[] { Close }
                : chapter3 ? new System.Action[] { () => { Close(); if (GameSession.Current != null) GameSession.Current.BeginChapter3(); }, () => { Close(); GameSession.Current?.QuitToTitle(); } }
                : new System.Action[] { () => { Close(); GameSession.Current?.QuitToTitle(); } });
        }

        /// <summary>Saltreach left behind (as far as the story goes for now): a card, then back to the title.</summary>
        public static void ShowChapterThreeSoFar()
        {
            var screen = FindFirstObjectByType<StoryScreen>();
            if (screen != null) screen.ShowEnding3();
        }

        public void ShowEnding3()
        {
            var s = GameSession.Current;
            if (s == null) return;
            var st = s.Statistics;
            int turnedIn = 0, total = 0;
            foreach (var q in s.Quests.All)
            {
                if (q.Def == null || !q.Def.id.StartsWith("q_ch3")) continue;
                total++; if (q.State == QuestState.TurnedIn) turnedIn++;
            }
            string gold = UIFactory.Hex(MenuStyle.Gold), soft = UIFactory.Hex(MenuStyle.TextSoft);
            var lines =
                TimeRow(3, false, turnedIn, total, soft, gold) + Row("Days in Saltreach", s.Clock.Day.ToString(), soft, gold) +
                Row("Enemies slain", st.EnemiesKilled.ToString(), soft, gold) +
                Row("Deaths", st.Deaths.ToString(), soft, gold) + "|" +
                Row("Quests finished", turnedIn + " of " + total, soft, gold) +
                Row("Level", Player.Hero.Current != null ? Player.Hero.Current.Stats.Level.ToString() : "?", soft, gold);
            bool gallery = Cinematics.CutsceneGallery.Active;
            Show("CHAPTER III · TO BE CONTINUED", "THE KITTIWAKE", "Five days across the open sea",
                "You mended the old lamp, and a ship saw it. Tobias Wren stays behind to keep the light; you stand at the rail and watch the harbour of the drowned town fall away. " +
                "Five days and five nights to Port Vell — the voyage is still to come. (Your last save is aboard, just before she cast off.)",
                lines,
                gallery ? new[] { "Back to the gallery" } : new[] { "Quit to title" },
                gallery ? new System.Action[] { () => { Close(); RestoreHero(); } } : new System.Action[] { () => { Close(); GameSession.Current?.QuitToTitle(); } });
        }

        /// <summary>The end of Chapter III: the Kittiwake lost, the ghost galleon carrying you into the fog.</summary>
        public static void ShowChapterThreeEnd()
        {
            var screen = FindFirstObjectByType<StoryScreen>();
            if (screen != null) screen.ShowEnding3Done();
        }

        public void ShowEnding3Done()
        {
            var s = GameSession.Current;
            if (s == null) return;
            var st = s.Statistics;
            int turnedIn = 0, total = 0;
            foreach (var q in s.Quests.All)
            {
                if (q.Def == null || !q.Def.id.StartsWith("q_ch3")) continue;
                total++; if (q.State == QuestState.TurnedIn) turnedIn++;
            }
            string gold = UIFactory.Hex(MenuStyle.Gold), soft = UIFactory.Hex(MenuStyle.TextSoft);
            var lines =
                TimeRow(3, true, turnedIn, total, soft, gold) + Row("Days in Saltreach and at sea", s.Clock.Day.ToString(), soft, gold) +
                Row("Enemies slain", st.EnemiesKilled.ToString(), soft, gold) +
                Row("Deaths", st.Deaths.ToString(), soft, gold) + "|" +
                Row("Quests finished", turnedIn + " of " + total, soft, gold) +
                Row("Level", Player.Hero.Current != null ? Player.Hero.Current.Stats.Level.ToString() : "?", soft, gold);
            bool gallery = Cinematics.CutsceneGallery.Active;
            bool chapter4 = Application.CanStreamedLevelBeLoaded(GameSession.GhostShipScene);
            Show("CHAPTER III · COMPLETE", "THE GHOST SHIP", "The Kittiwake is lost",
                "Four days out from Saltreach the full moon rose, and the dead ship came out of the fog. You held her deck against the drowned, and their champion fell — " +
                "into the arms of something far older. The Kittiwake went down; the only thing still afloat was the galleon that brought them. Now it carries you on, into the fog. " +
                (chapter4 ? "Chapter IV begins aboard the galleon." : "Chapter IV — coming soon. (Your last save is aboard the Kittiwake, on the fourth day.)"),
                lines,
                gallery ? new[] { "Back to the gallery" } : chapter4 ? new[] { "Continue to Chapter IV", "Quit to title" } : new[] { "Quit to title" },
                gallery ? new System.Action[] { () => { Close(); RestoreHero(); } }
                : chapter4 ? new System.Action[] { () => { Close(); if (GameSession.Current != null) GameSession.Current.BeginChapter4(); }, () => { Close(); GameSession.Current?.QuitToTitle(); } }
                : new System.Action[] { () => { Close(); GameSession.Current?.QuitToTitle(); } });
        }

        /// <summary>The end of Chapter IV: off the galleon by moonlight, into the harbour of the City of Adventurers.</summary>
        public static void ShowChapterFourEnding()
        {
            var screen = FindFirstObjectByType<StoryScreen>();
            if (screen != null) screen.ShowEnding4();
        }

        public void ShowEnding4()
        {
            var s = GameSession.Current;
            if (s == null) return;
            var st = s.Statistics;
            int turnedIn = 0, total = 0;
            foreach (var q in s.Quests.All)
            {
                if (q.Def == null || !q.Def.id.StartsWith("q_c4")) continue;
                total++; if (q.State == QuestState.TurnedIn || q.State == QuestState.Complete) turnedIn++;
            }
            string gold = UIFactory.Hex(MenuStyle.Gold), soft = UIFactory.Hex(MenuStyle.TextSoft);
            var lines =
                TimeRow(4, true, turnedIn, total, soft, gold) + Row("Days on the galleon", s.Clock.Day.ToString(), soft, gold) +
                Row("Enemies slain", st.EnemiesKilled.ToString(), soft, gold) +
                Row("Deaths", st.Deaths.ToString(), soft, gold) + "|" +
                Row("Quests finished", turnedIn + " of " + total, soft, gold) +
                Row("Level", Player.Hero.Current != null ? Player.Hero.Current.Stats.Level.ToString() : "?", soft, gold);
            bool gallery = Cinematics.CutsceneGallery.Active;
            Show("CHAPTER IV · COMPLETE", "THE GHOST GALLEON", "Out of the fog",
                "Four seals broken, four chains on the planks, and the man who hung in them walking free beside you. The fog that had hidden her for a hundred years is gone; " +
                "under a full moon you lowered a boat of her own planks and rowed away from an old dead ship. Three days later the City of Adventurers rose out of the sea. " +
                "Chapter V begins on the arrival pier.",
                lines,
                gallery ? new[] { "Back to the gallery" } : new[] { "Continue to Chapter V", "Quit to title" },
                gallery ? new System.Action[] { () => { Close(); RestoreHero(); } }
                        : new System.Action[] { () => { Close(); GameSession.Current?.BeginChapter5(); }, () => { Close(); GameSession.Current?.QuitToTitle(); } });
        }

        /// <summary>The end of Chapter V: taken in a dead-end street, everything gone, the cart to the Pit.</summary>
        public static void ShowChapterFiveEnding()
        {
            var screen = FindFirstObjectByType<StoryScreen>();
            if (screen != null) screen.ShowEnding5();
        }

        public void ShowEnding5()
        {
            var s = GameSession.Current;
            if (s == null) return;
            var st = s.Statistics;
            int turnedIn = 0, total = 0;
            foreach (var q in s.Quests.All)
            {
                if (q.Def == null || !q.Def.id.StartsWith("q_ch5")) continue;
                total++; if (q.State == QuestState.TurnedIn || q.State == QuestState.Complete) turnedIn++;
            }
            string gold = UIFactory.Hex(MenuStyle.Gold), soft = UIFactory.Hex(MenuStyle.TextSoft);
            var lines =
                TimeRow(5, true, turnedIn, total, soft, gold) + Row("Days in Vellmark", s.Clock.Day.ToString(), soft, gold) +
                Row("Enemies slain", st.EnemiesKilled.ToString(), soft, gold) +
                Row("Deaths", st.Deaths.ToString(), soft, gold) + "|" +
                Row("Quests finished", turnedIn + " of " + total, soft, gold) +
                Row("Gold taken by the Watch", WorldStash.ConfiscatedGold + " g", soft, gold) +
                Row("Level", Player.Hero.Current != null ? Player.Hero.Current.Stats.Level.ToString() : "?", soft, gold);
            bool gallery = Cinematics.CutsceneGallery.Active;
            Show("CHAPTER V · COMPLETE", "THE FALL", "Ruler's Day ends in blood",
                "You fought your way to the last bout of the lists, and the man you set free walked in through the great gate. The Lady Governor is dead; " +
                "the whole city saw him thank you for it. They ran you down in a dead-end street, took your gear, your bag and every coin, " +
                "and at dawn the prison cart carried you out of the north gate — to the Pit.",
                lines,
                gallery ? new[] { "Back to the gallery" } : new[] { "Continue to Chapter VI", "Quit to title" },
                gallery ? new System.Action[] { () => { Close(); RestoreHero(); } }
                        : new System.Action[] { () => { Close(); GameSession.Current?.BeginChapter6(); }, () => { Close(); GameSession.Current?.QuitToTitle(); } });
        }

        /// <summary>The end of Chapter VI: out of the Pit through the staff door, with Nyx.</summary>
        public static void ShowChapterSixEnding()
        {
            var screen = FindFirstObjectByType<StoryScreen>();
            if (screen != null) screen.ShowEnding6();
        }

        public void ShowEnding6()
        {
            var s = GameSession.Current;
            if (s == null) return;
            bool gallery = Cinematics.CutsceneGallery.Active;
            var st = s.Statistics;
            string gold = UIFactory.Hex(MenuStyle.Gold), soft = UIFactory.Hex(MenuStyle.TextSoft);
            int days = s.PitState != null ? s.PitState.day : 0;
            var lines =
                TimeRow(6, true, -1, -1, soft, gold) + Row("Days in the Pit", days.ToString(), soft, gold) +
                Row("Enemies slain", st.EnemiesKilled.ToString(), soft, gold) +
                Row("Deaths", st.Deaths.ToString(), soft, gold) + "|" +
                Row("Level", Player.Hero.Current != null ? Player.Hero.Current.Stats.Level.ToString() : "?", soft, gold);
            Show("CHAPTER VI · COMPLETE", "THE PIT OF TEN THOUSAND STEPS", "Out through the staff door",
                "Eighty floors down and up again. At the bottom you found a woman the Pit had been keeping alive on purpose, and you fed her until she could stand. " +
                "She remembered every trick they never took from her: floor 0's guards learned it the hard way. One kick, and the staff door gave; the passage behind it ran up and up through the dark — " +
                "and then there were trees, and wind, and the Wildwood.",
                lines, gallery ? new[] { "Back to the gallery" } : new[] { Application.CanStreamedLevelBeLoaded(GameSession.WildwoodScene) ? "Continue to Chapter VII" : "Continue" },
                gallery ? new System.Action[] { () => { Close(); RestoreHero(); } }
                        : new System.Action[] { () => { Close(); if (Application.CanStreamedLevelBeLoaded(GameSession.WildwoodScene)) GameSession.Current?.BeginChapter7(); else ShowToBeContinued("VII"); } });
            if (!gallery && !Cinematics.CutsceneGallery.Testing && !GameSession.StartedInScene) Cinematics.SeenCutscenes.Mark(Cinematics.CutsceneGallery.ChapterSixEndKey);   // the gallery opens Chapter VI's page with it
        }

        public static void ShowChapterSevenEnding()
        {
            var screen = FindFirstObjectByType<StoryScreen>();
            if (screen != null) screen.ShowEnding7();
        }

        public static void ShowChapterEightEnding()
        {
            var screen = FindFirstObjectByType<StoryScreen>();
            if (screen != null) screen.ShowEnding8();
        }

        /// <summary>Chapter VIII's card: over the Greyspine, down Vaelor's line, and the way home ahead.</summary>
        public void ShowEnding8()
        {
            var s = GameSession.Current;
            if (s == null) return;
            bool gallery = Cinematics.CutsceneGallery.Active;
            var st = s.Statistics;
            string gold = UIFactory.Hex(MenuStyle.Gold), soft = UIFactory.Hex(MenuStyle.TextSoft);
            var lines =
                TimeRow(8, true, -1, -1, soft, gold) + Row("Enemies slain", st.EnemiesKilled.ToString(), soft, gold) +
                Row("Deaths", st.Deaths.ToString(), soft, gold) + "|" +
                Row("The yeti", s.Flags.Has("ch8_killed_yeti") ? "slain" : "—", soft, gold) +
                Row("Level", Player.Hero.Current != null ? Player.Hero.Current.Stats.Level.ToString() : "?", soft, gold);
            Show("CHAPTER VIII · COMPLETE", "THE GREYSPINE", "Over the mountains",
                "Snow and silence, a village of mages with its lamps lit against the winter, a mine that tried to bury you, and a sister who trusted you with her brother's secrets. " +
                "You came down the far face on Vaelor's line, hand under hand. Now his map points west, over the meadows: two days to Ashvale. Time to go home.",
                lines, gallery ? new[] { "Back to the gallery" } : new[] { "Continue" },
                gallery ? new System.Action[] { () => { Close(); RestoreHero(); } } : new System.Action[] { () => { Close(); if (Application.CanStreamedLevelBeLoaded(GameSession.WestlandsScene)) GameSession.Current?.BeginChapter9(); else ShowToBeContinued("IX"); } });
        }

        public static void ShowChapterNineEnding()
        {
            var screen = FindFirstObjectByType<StoryScreen>();
            if (screen != null) screen.ShowEnding9();
        }

        /// <summary>Chapter IX's card: home, betrayed, hunted, and home again, with three "villains" at the table.</summary>
        public void ShowEnding9()
        {
            var s = GameSession.Current;
            if (s == null) return;
            bool gallery = Cinematics.CutsceneGallery.Active;
            var st = s.Statistics;
            string gold = UIFactory.Hex(MenuStyle.Gold), soft = UIFactory.Hex(MenuStyle.TextSoft);
            var lines =
                TimeRow(9, true, -1, -1, soft, gold) + Row("Enemies slain", st.EnemiesKilled.ToString(), soft, gold) +
                Row("Deaths", st.Deaths.ToString(), soft, gold) + "|" +
                Row(Homecoming.HomecomingStory.HerName, s.Flags.Has(Homecoming.HomecomingStory.HerDead) ? "fallen" : "—", soft, gold) +
                Row("Level", Player.Hero.Current != null ? Player.Hero.Current.Stats.Level.ToString() : "?", soft, gold);
            Show("CHAPTER IX · COMPLETE", "ASHVALE AGAIN", "The fourth villain",
                "You came home to a broken town and the girl you'd missed, and found the Traveller digging at the bottom of the Hollow. Your medallion stopped the fight: it was his mother's. " +
                "She had been the government's all along. Ashvale burned around you while you cut your way out, and three days of hunters chased you to your own front door, " +
                "where Ezra had his feet on your table. Now there is an army to raise.",
                lines, gallery ? new[] { "Back to the gallery" } : new[] { "Continue" },
                gallery ? new System.Action[] { () => { Close(); RestoreHero(); } } : new System.Action[] { () => { Close(); if (Application.CanStreamedLevelBeLoaded(GameSession.CanopyScene)) GameSession.Current?.BeginChapter10(); else ShowToBeContinued("X"); } });
        }

        public static void ShowChapterTenEnding()
        {
            var screen = FindFirstObjectByType<StoryScreen>();
            if (screen != null) screen.ShowEnding10();
        }

        /// <summary>Chapter X's card: a camp a kilometre up, a plan for the Capital, and a night of fire.</summary>
        public void ShowEnding10()
        {
            var s = GameSession.Current;
            if (s == null) return;
            bool gallery = Cinematics.CutsceneGallery.Active;
            var st = s.Statistics;
            string gold = UIFactory.Hex(MenuStyle.Gold), soft = UIFactory.Hex(MenuStyle.TextSoft);
            int spars = 0;
            foreach (var who in new[] { "ezra", "nyx", "vaelor" }) if (s.Flags.Has(Canopy.CanopyStory.SparWonPrefix + who)) spars++;
            var lines =
                TimeRow(10, true, -1, -1, soft, gold) + Row("Enemies slain", st.EnemiesKilled.ToString(), soft, gold) +
                Row("Deaths", st.Deaths.ToString(), soft, gold) + "|" +
                Row("Spars won", spars + " of 3", soft, gold) +
                Row("Level", Player.Hero.Current != null ? Player.Hero.Current.Stats.Level.ToString() : "?", soft, gold);
            Show("CHAPTER X · COMPLETE", "THE CAMP IN THE CANOPY", "A kilometre up",
                "Every rebel who meant to march on the Capital, in a camp a kilometre up in the jungle. You earned their trust one errand at a time, carried their news, and sat at their war council: " +
                "boats by night, the cisterns, the Water Gate burning at dawn. The government found the camp first. It burned, the tree went over with the four of you on it, " +
                "and the river carried you out. No boats now, no army. Only the four of you, and the Capital.",
                lines, gallery ? new[] { "Back to the gallery" } : new[] { "Continue" },
                gallery ? new System.Action[] { () => { Close(); RestoreHero(); } } : new System.Action[] { () => { Close(); if (Application.CanStreamedLevelBeLoaded(GameSession.JungleScene)) GameSession.Current?.BeginChapter11(); else ShowToBeContinued("XI"); } });
        }

        public static void ShowChapterElevenEnding()
        {
            var screen = FindFirstObjectByType<StoryScreen>();
            if (screen != null) screen.ShowEnding11();
        }

        /// <summary>Chapter XI's card: two days through the jungle, one night, four missions, two walls, and the Golden Gate.</summary>
        public void ShowEnding11()
        {
            var s = GameSession.Current;
            if (s == null) return;
            bool gallery = Cinematics.CutsceneGallery.Active;
            var st = s.Statistics;
            string gold = UIFactory.Hex(MenuStyle.Gold), soft = UIFactory.Hex(MenuStyle.TextSoft);
            var lines =
                TimeRow(11, true, -1, -1, soft, gold) + Row("Enemies slain", st.EnemiesKilled.ToString(), soft, gold) +
                Row("Deaths", st.Deaths.ToString(), soft, gold) + "|" +
                Row("Walls behind you", "2 of 3", soft, gold) +
                Row("Level", Player.Hero.Current != null ? Player.Hero.Current.Stats.Level.ToString() : "?", soft, gold);
            Show("CHAPTER XI · COMPLETE", "THE ASSAULT", "Four against the walls",
                "Out of the river with nothing but the four of you. Two days through the jungle, a ridge over the lake, a cold night in the reeds. " +
                "Then dusk, the rain, and one night played four times: the bell silenced, the Water Gate broken, the ward undone, the Iron Gate opened from below. " +
                "The ward cost the Traveller everything he had; he died at the gate he opened. Three wardens stood at the last wall, and fell to the three of you. The gardens are open, and the Keep is waiting.",
                lines, gallery ? new[] { "Back to the gallery" } : new[] { "Continue" },
                gallery ? new System.Action[] { () => { Close(); RestoreHero(); } } : new System.Action[] { () => { Close(); if (Application.CanStreamedLevelBeLoaded(GameSession.KeepScene)) GameSession.Current?.BeginChapter12(); else ShowToBeContinued("XII"); } });
        }

        public void ShowEnding7()
        {
            var s = GameSession.Current;
            if (s == null) return;
            bool gallery = Cinematics.CutsceneGallery.Active;
            var st = s.Statistics;
            string gold = UIFactory.Hex(MenuStyle.Gold), soft = UIFactory.Hex(MenuStyle.TextSoft);
            bool varek = s.Flags.Has(Wildwood.WildwoodStory.VarekFled);
            var lines =
                TimeRow(7, true, -1, -1, soft, gold) + Row("Days in the Wildwood", Mathf.Max(1, s.Clock.Day - (s.Flags.Number(Wildwood.WildwoodWeather.StartHourKey) / 24)).ToString(), soft, gold) +
                Row("Enemies slain", st.EnemiesKilled.ToString(), soft, gold) +
                Row("Deaths", st.Deaths.ToString(), soft, gold) + "|" +
                Row("Varek Thorne", varek ? "driven off" : "—", soft, gold) +
                Row("Level", Player.Hero.Current != null ? Player.Hero.Current.Stats.Level.ToString() : "?", soft, gold);
            Show("CHAPTER VII · COMPLETE", "THE WILDWOOD", "Nyx's people",
                "Four regions of forest with half the country out looking for you: the road and its wardens, the pines, the fen, the old wood. " +
                "A bounty hunter on your heels the whole way, and a door in a hill that opened for Nyx's marks. Maren Grau read her letter and asked no more than he had to. " +
                "Now there is a map in your pack, and between you and home, the Greyspine.",
                lines, gallery ? new[] { "Back to the gallery" } : new[] { "Continue" },
                gallery ? new System.Action[] { () => { Close(); RestoreHero(); } } : new System.Action[] { () => { Close(); if (Application.CanStreamedLevelBeLoaded(GameSession.GreyspineScene)) GameSession.Current?.BeginChapter8(); else ShowToBeContinued("VIII"); } });
        }

        void ShowToBeContinued() => ShowToBeContinued("VI");

        void ShowToBeContinued(string next)
        {
            string prev = next == "XII" ? "XI" : next == "XI" ? "X" : next == "X" ? "IX" : next == "IX" ? "VIII" : next == "VIII" ? "VII" : next == "VII" ? "VI" : "V";
            Show("THE STORY CONTINUES", "TO BE CONTINUED", "Chapter " + next + " — coming soon",
                "Your game is saved at the end of Chapter " + prev + ". Loading it brings you back here, to wait for the next chapter.",
                null, new[] { "Quit to title" }, new System.Action[] { () => { Close(); GameSession.Current?.QuitToTitle(); } });
        }

        static void RestoreHero()
        {
            foreach (var h in FindObjectsByType<Player.Hero>(FindObjectsInactive.Include, FindObjectsSortMode.None)) h.gameObject.SetActive(true);
        }

        static string Row(string label, string value, string labelHex, string valueHex) =>
            "<color=#" + labelHex + ">" + label + "</color>   <color=#" + valueHex + "><b>" + value + "</b></color>\n";

        /// <summary>The names the chapter cards give them, 0 (the Quiet Life) to XII.</summary>
        public static readonly string[] ChapterNames =
        {
            "The Quiet Life", "Ashvale", "The Sunscar", "The Kittiwake", "The Ghost Galleon", "Vellmark", "The Pit of Ten Thousand Steps",
            "The Wildwood", "The Greyspine", "Ashvale Again", "The Camp in the Canopy", "The Assault", "The Throne"
        };
        static readonly string[] Numerals = { "0", "I", "II", "III", "IV", "V", "VI", "VII", "VIII", "IX", "X", "XI", "XII" };

        /// <summary>The end of the whole game (Chapter XII's last card calls this, 2026-10-31): every chapter's own numbers —
        /// real time, enemies slain, deaths, quests — and the game's totals.</summary>
        public static void ShowGameComplete()
        {
            var screen = FindFirstObjectByType<StoryScreen>();
            if (screen != null) screen.ShowEndingGame();
        }

        public void ShowEndingGame()
        {
            var s = GameSession.Current;
            if (s == null) return;
            var st = s.Statistics;
            if (!Cinematics.CutsceneGallery.Active)
            {
                int done = 0, all = 0;
                foreach (var q in s.Quests.All) { all++; if (q.State == QuestState.TurnedIn || q.State == QuestState.Complete) done++; }
                st.EndChapter(12, s.Clock.Day, done, all);
            }
            string gold = UIFactory.Hex(MenuStyle.Gold), soft = UIFactory.Hex(MenuStyle.TextSoft);
            // the chapters in the two columns (0–V left, VI–XII right), two short lines each; the totals in the text above
            var left = new System.Text.StringBuilder(); var right = new System.Text.StringBuilder();
            int quests = 0, questsAll = 0;
            for (int n = 0; n < Save.GameStatistics.ChapterCount; n++)
            {
                var c = st.Chapter(n);
                if (c == null || !c.started) continue;
                bool open = !c.ended;
                int kills = open ? st.EnemiesKilled - c.startKills : c.kills, deaths = open ? st.Deaths - c.startDeaths : c.deaths;
                if (c.quests > 0) quests += c.quests;
                if (c.questsTotal > 0) questsAll += c.questsTotal;
                var col = n <= 5 ? left : right;
                col.Append("<color=#" + gold + "><b>" + Numerals[n] + "</b></color>  <color=#" + soft + ">" + ChapterNames[n] + "</color>   <color=#" + gold + "><b>" +
                           PlayTime(st.ChapterSeconds(n)) + (c.partial ? "+" : "") + "</b></color>\n");
                col.Append("<size=14><color=#" + soft + ">      " + kills + " slain · " + deaths + (deaths == 1 ? " death" : " deaths") +
                           (c.questsTotal > 0 ? " · " + c.quests + "/" + c.questsTotal + " quests" : "") + "</color></size>\n");
            }
            string totals = "In all: " + PlayTime(st.PlaySeconds) + " played over " + s.Clock.Day + " days. " + st.EnemiesKilled + " enemies slain, " + st.Deaths +
                            (st.Deaths == 1 ? " death" : " deaths") + ", " + st.GoldEarned + " gold earned, " + (questsAll > 0 ? quests + " of " + questsAll : quests.ToString()) +
                            " quests finished. Level " + (Player.Hero.Current != null ? Player.Hero.Current.Stats.Level.ToString() : "?") + ".";
            var lines = left.ToString() + "|" + right.ToString();
            bool gallery = Cinematics.CutsceneGallery.Active;
            Show("THE END", "ASHVALE", "Every chapter, as you played it", totals, lines,
                gallery ? new[] { "Back to the gallery" } : new[] { "Quit to title" },
                gallery ? new System.Action[] { () => { Close(); RestoreHero(); } } : new System.Action[] { () => { Close(); GameSession.Current?.QuitToTitle(); } });
        }

        /// <summary>"Time on this chapter": the real time played in it. On its closing card (<paramref name="end"/>) the
        /// chapter's numbers are fixed in the statistics, once, with its quests (-1: not counted) — never from the gallery.
        /// A "+" marks a chapter begun before chapters were recorded (counted only from that load on).</summary>
        static string TimeRow(int chapter, bool end, int quests, int questsTotal, string soft, string gold)
        {
            var s = GameSession.Current;
            if (s == null) return "";
            var st = s.Statistics;
            if (quests < 0)
            {
                // the log holds only this chapter's quests (each chapter clears the last one's)
                quests = 0; questsTotal = 0;
                foreach (var q in s.Quests.All) { questsTotal++; if (q.State == QuestState.TurnedIn || q.State == QuestState.Complete) quests++; }
            }
            if (end && !Cinematics.CutsceneGallery.Active) st.EndChapter(chapter, s.Clock.Day, quests, questsTotal);
            var c = st.Chapter(chapter);
            return Row("Time on this chapter", PlayTime(st.ChapterSeconds(chapter)) + (c != null && c.partial ? "+" : ""), soft, gold);
        }

        static string PlayTime(float seconds)
        {
            int m = Mathf.FloorToInt(seconds / 60f);
            return m >= 60 ? (m / 60) + " h " + (m % 60) + " min" : m + " min";
        }

        void Show(string kickerText, string titleText, string subtitleText, string bodyText, string statsText, string[] labels, System.Action[] actions)
        {
            if (root == null) return;
            IsOpen = true;
            openedAt = Time.unscaledTime;
            previousTimeScale = Time.timeScale > 0f ? Time.timeScale : 1f;
            Time.timeScale = 0f;
            GameInput.GameplayBlocked = true;
            root.gameObject.SetActive(true);
            kicker.text = MenuStyle.Spaced(kickerText);
            title.text = MenuStyle.Spaced(titleText);
            title.fontSize = 40;   // long titles shrink until they fit on one line inside the frame
            while (title.fontSize > 20 && title.preferredWidth > W - 70f) title.fontSize -= 2;
            subtitle.text = subtitleText;
            body.text = bodyText;
            bool hasStats = !string.IsNullOrEmpty(statsText);
            stats.gameObject.SetActive(hasStats);
            stats2.gameObject.SetActive(hasStats);
            var cols = (statsText ?? "").Split('|');
            stats.text = cols[0].TrimEnd('\n');
            stats2.text = cols.Length > 1 ? cols[1].TrimEnd('\n') : "";
            // stack everything top-down from the real text heights so nothing overlaps
            float y = 220f;
            MenuStyle.At(body, X, y, ColW, 40f);
            float bodyH = Mathf.Ceil(body.preferredHeight) + 4f;
            MenuStyle.At(body, X, y, ColW, bodyH);
            y += bodyH + 22f;
            if (hasStats)
            {
                MenuStyle.At(stats, X, y, ColW / 2f - 10f, 40f);
                MenuStyle.At(stats2, X + ColW / 2f + 10f, y, ColW / 2f - 10f, 40f);
                float sh = Mathf.Ceil(Mathf.Max(stats.preferredHeight, stats2.preferredHeight)) + 4f;
                MenuStyle.At(stats, X, y, ColW / 2f - 10f, sh);
                MenuStyle.At(stats2, X + ColW / 2f + 10f, y, ColW / 2f - 10f, sh);
                y += sh + 26f;
            }
            else y += 20f;
            HideOtherUi(true);

            foreach (var b in buttons) if (b != null) Destroy(b.gameObject);
            buttons.Clear();
            group = new MenuGroup();
            // spaced Cinzel caps need ~22 px per letter at size 20 ("CONTINUE TO CHAPTER II" overflowed 240 px)
            float gap = 24f, total = -gap;
            var widths = new float[labels.Length];
            for (int i = 0; i < labels.Length; i++) { widths[i] = Mathf.Max(220f, 40f + labels[i].Length * 22f); total += widths[i] + gap; }
            bool stack = total > W - 40f;   // too wide for one row: one button per row, centred
            int rows = stack ? labels.Length : 1;
            card.sizeDelta = new Vector2(W, y + rows * 46f + 64f);   // room for the ENTER hint under the buttons
            float x = (W - total) / 2f;
            for (int i = 0; i < labels.Length; i++)
            {
                var action = actions[i];
                float bx = stack ? (W - widths[i]) / 2f : x, by = stack ? y + i * 46f : y;
                var item = MenuStyle.MenuItem(card, labels[i], bx, by, widths[i], action, 20);
                x += widths[i] + gap;
                buttons.Add(item);
                group.Add(item);
            }
            group.SelectFirst();
        }

        void Update()
        {
            if (!IsOpen || group == null) return;
            if (Time.unscaledTime - openedAt < 0.4f) return;
            group.Tick();
        }

        public void Close()
        {
            if (!IsOpen) return;
            IsOpen = false;
            Time.timeScale = previousTimeScale;
            GameInput.GameplayBlocked = false;
            root.gameObject.SetActive(false);
            HideOtherUi(false);
        }

        /// <summary>The HUD (skill bar, toasts, bars) is switched off behind the card so nothing shows through it.</summary>
        void HideOtherUi(bool hide)
        {
            if (hide)
            {
                hiddenCanvases.Clear();
                foreach (var hud in FindObjectsByType<HUD>(FindObjectsSortMode.None))
                    if (hud.Canvas != null && hud.Canvas.enabled) { hud.Canvas.enabled = false; hiddenCanvases.Add(hud.Canvas); }
            }
            else
            {
                foreach (var c in hiddenCanvases) if (c != null) c.enabled = true;
                hiddenCanvases.Clear();
            }
        }

        void OnDestroy() { if (IsOpen) { Time.timeScale = previousTimeScale; GameInput.GameplayBlocked = false; } }
    }
}
