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
        /// <summary>The gallery or a boss test scene: nothing is saved and story consequences (travel, hand-ins, chains) are off.</summary>
        public static bool Testing => Active || BossTest.Active;
        static CutsceneGallery instance;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { Active = false; instance = null; }

        class Entry
        {
            public int chapter;
            public string title, where, note;
            public System.Func<IEnumerator> play;
        }

        /// <summary>Gallery entry → the name its cutscene starts with (<see cref="SeenCutscenes"/>). An ending screen
        /// opens with the chapter's last scene.</summary>
        static readonly Dictionary<string, string> SeenAs = new Dictionary<string, string>
        {
            { "Aldane (the prologue)", "Aldane" }, { "Nothing ever happens here", "Nothing Ever Happens Here" }, { "Wolves at dusk", "Wolves at Dusk" }, { "Departure", "Departure" },
            { "Opening", "Opening" }, { "The orb appears", "Orb" }, { "The orb grows", "Orb Grows" }, { "Fennick & the stranger", "Rune" },
            { "Falling in love", "Love" }, { "The Queen's death", "Queen Death" }, { "The teleport incident", "Incident" }, { "Chapter I ending screen", "Incident" },
            { "Waking in the sand", "Chapter II Opening" }, { "Finding Sunwell", "Sunwell" }, { "The storm rolls in", "Storm Rolls In" },
            { "A tremor", "Tremor" }, { "The great quake", "Great Quake" }, { "The worms come", "Siege" }, { "Back on your feet", "Siege Again" },
            { "Sunwell falls", "Sunwell Falls" }, { "Three days of sand", "The Crossing" }, { "Chapter II ending screen", "The Crossing" },
            { "The last dune", "Saltreach" }, { "The keeper's window", "The Tide" }, { "Mending the lamp", "The Lamp" }, { "The light", "The Light" },
            { "The full moon", "The Full Moon" }, { "Homeward", "Homeward" }, { "A ship!", "The Ship" }, { "Farewell", "Farewell" },
            { "The ghost ship", "The Ghost Ship" }, { "The Moonbound", "The Moonbound" }, { "The kraken", "The Kraken" }, { "Abandon ship", "Abandon Ship" },
            { "Taken down with her", "Taken Down With Her" }, { "She goes down", "The Kittiwake Goes Down" },
            { "Adrift", "Adrift" }, { "He collapses", "He Collapses" }, { "Ezra collapses", "Ezra Collapses" }, { "Alone", "Alone" }, { "The Chained Hall", "The Chained Hall" },
            { "A Seal Breaks", "A Seal Breaks" }, { "Free", "Free" }, { "Clear Water", "Clear Water" }, { "By Moonlight", "By Moonlight" },
            { "The City of Adventurers", "The City of Adventurers" }, { "Separate ways", "Separate Ways" },
            { "Ruler's Day", "Ruler's Day" }, { "The Governor's Speech", "The Governor's Speech" }, { "Kael", "Kael" }, { "Rennick", "Rennick" },
            { "The quarter-final: Old Mordecai Venn", "Ruler's Day · Quarter-final" }, { "The semi-final: Kael Draven", "Ruler's Day · Semi-final" }, { "The final: Rennick Hale", "Ruler's Day · The Final" }, { "The Fall", "The Fall" }, { "The Irons", "The Irons" }, { "Taken", "Taken" }, { "Chapter V ending screen", "Taken" },
            { "The Crown Council", "The Crown Council" }, { "The Ride In", "The Ride In" },
            { "The Pit", "The Pit" }, { "Gassed", "Gassed" }, { "Over the Edge", "Over the Edge" }, { "The First Platform", "The First Platform" }, { "A Rider", "A Rider" },
            { "The Drip", "The Drip" }, { "The Rot", "The Rot" }, { "The Hungry", "The Hungry" }, { "The Bottom", "The Bottom" },
            { "In the Dark", "In the Dark" }, { "Nyx Stands", "Nyx Stands" }, { "Out", "Out" },
            { "Chapter VI ending screen", ChapterSixEndKey },
            { "The Council", "The Council" }, { "Wanted", "Wanted" }, { "Across the River", "Across the River" }, { "Nyx's Map", "Nyx's Map" }, { "The Bridge Post", "The Bridge Post" },
            { "The Pinewood", "The Pinewood" }, { "The Fenmire", "The Fenmire" }, { "The Old Wood", "The Old Wood" }, { "The Fen Fire", "The Fen Fire" }, { "Varek Thorne", "Varek Thorne" },
            { "The Door in the Hill", "The Door in the Hill" }, { "The Letter", "The Letter" }, { "Over the Greyspine", "Over the Greyspine" },
            { "Chapter VII ending screen", "Over the Greyspine" },
            { "Into the Mountains", "Into the Mountains" }, { "First Snow", "First Snow" }, { "Emberfall", "Emberfall" },
            { "The Crystal Golem", "The Crystal Golem" }, { "The Cave-in", "The Cave-in" }, { "The Waterfall", "The Waterfall" },
            { "The Secret Room", "The Secret Room" }, { "Leaving Emberfall", "Leaving Emberfall" }, { "The Way Down", "The Way Down" },
            { "Time to Go Home", "Time to Go Home" },
            { "Chapter VIII ending screen", "Time to Go Home" },
            { "The Fourth Villain", "The Fourth Villain" },
            { "The News Goes Round", "The News Goes Round" },
            { "Ashvale Again", "Ashvale Again" },
            { "At the Hollow's Mouth", "At the Hollow's Mouth" },
            { "The One Who Digs", "The One Who Digs" },
            { "The Medallion", "The Medallion" },
            { "Thank You, Hero", "Thank You, Hero" },
            { "She Stands in the Way", "She Stands in the Way" },
            { "Vane Sees Everything", "Vane Sees Everything" },
            { "The Invitation", "The Invitation" },
            { "Home, Sweet Base", "Home, Sweet Base" },
            { "Feet on the Table", "Feet on the Table" },
            { "The War Council", "The War Council" },
            { "The Horizon", "The Horizon" },
            { "Into the Canopy", "Into the Canopy" }, { "You're Alive", "You're Alive" }, { "The Plan", "The Plan" },
            { "The Night", "The Night" }, { "The Tree Leans", "The Tree Leans" }, { "The River", "The River" },
            { "My Lady", "My Lady" }, { "The Bell", "The Bell" },
            { "Out of the River", "Out of the River" }, { "Vaelor Keeps His Word", "Vaelor Keeps His Word" }, { "The Ridge", "The Ridge" },
            { "The Rain", "The Rain" }, { "The Split", "The Split" }, { "The Bell Guard", "The Bell Guard" }, { "In the Reeds", "In the Reeds" },
            { "The Pull", "The Pull" }, { "Pulled Out", "Pulled Out" }, { "Through the Iron Gate", "Through the Iron Gate" }, { "The Traveller's Last Fold", "The Traveller's Last Fold" },
            { "Dawn in the Gardens", "Dawn in the Gardens" }, { "The Great Doors", "The Great Doors" }, { "The Marshal", "The Marshal" }, { "Ezra and Caddoc", "Ezra and Caddoc" }, { "The Archives", "The Archives" }, { "The Vault", "The Vault" }, { "The Court", "The Court" }, { "Nyx and Severine", "Nyx and Severine" }, { "The Stairs", "The Stairs" }, { "The Observatory", "The Observatory" }, { "The Face", "The Face" }, { "The Clerk", "The Clerk" }, { "The Ember of Night", "The Ember of Night" }, { "The Opening", "The Opening" }, { "Morwen", "Morwen" }, { "The Crown", "The Crown" }, { "Ezra", "Ezra" }, { "The News", "The News" }, { "The Cemetery", "The Cemetery" }, { "The Cliff", "The Cliff" },
            { "The Wardens", "The Wardens" }, { "The Golden Gate", "The Golden Gate" },
        };

        /// <summary>Chapter VI has no scenes of its own yet (the user's notes come later): its card, once shown in a game, opens its page.</summary>
        public const string ChapterSixEndKey = "Chapter VI Card";

        /// <summary>Editor and development builds show every scene; a player sees the ones watched, plus every scene of
        /// a chapter the save has already left behind.</summary>
        public static bool ShowsEverything => Application.isEditor || Debug.isDebugBuild;
        int savedChapter = -1;

        bool Unlocked(Entry e)
        {
            if (ShowsEverything || e.chapter < savedChapter) return true;
            return SeenAs.TryGetValue(e.title, out var key) && SeenCutscenes.Has(key);
        }

        /// <summary>Gallery entries without a <see cref="SeenAs"/> key (tests: every entry can be unlocked).</summary>
        public static IEnumerable<string> TitlesWithoutKey(IEnumerable<string> titles) { foreach (var t in titles) if (!SeenAs.ContainsKey(t)) yield return t; }
        public static IEnumerable<string> Keys => SeenAs.Values;

        static readonly string[] ChapterNames = { "CHAPTER 0", "CHAPTER I", "CHAPTER II", "CHAPTER III", "CHAPTER IV", "CHAPTER V", "CHAPTER VI", "CHAPTER VII",
            "CHAPTER VIII", "CHAPTER IX", "CHAPTER X", "CHAPTER XI", "CHAPTER XII" };
        static readonly string[] ChapterSubs = { "The homestead · the quiet life", "Ashvale · the Mossfang Hollow", "The Sunscar · Sunwell", "Saltreach · the coast", "The ghost galleon · the fog", "Vellmark · Ruler's Day", "The Pit · eighty floors down", "The Wildwood · hunted to the Greyspine",
            "The Greyspine · over the mountains in winter", "Ashvale again · the fourth villain", "The camp in the canopy · a kilometre up", "The assault · four against the walls", "The throne · the Keep, and after" };

        readonly List<Entry> entries = new List<Entry>();
        Canvas canvas;
        GameObject menu;
        Text status, listTitle;
        GameObject chaptersPage, listPage;
        RectTransform listContent;
        int chapter = 1;
        readonly List<int> queue = new List<int>();
        bool busy, lira;
        /// <summary>The time of day the gallery opened at; every entry starts from it (2026-11-02: the Fen Fire's 23:00
        /// used to stay on, and Ruler's Day, The Fall, First Snow and The Way Down then played at night).</summary>
        double startMinute = -1;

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
            savedChapter = World.TitleScene.SavedChapter();
            Define();
            BuildMenu();
            BuildCurtain();
        }

        // ================================================================= the curtain

        Canvas curtainCanvas;
        Image curtain;
        Text curtainText;
        float sceneSince = -1f;

        /// <summary>A black curtain over everything while scenes play (2026-10-28): from the moment one ends until the
        /// next has opened, so not a frame of the next scene, the game camera or the hero standing about shows between
        /// them — and a "Loading…" line while the gallery travels to the next scene's place.</summary>
        void BuildCurtain()
        {
            curtainCanvas = MenuStyle.CreateCanvas("Gallery Curtain", 32000, transform);
            curtain = UIFactory.Image("Curtain", curtainCanvas.transform, Color.black, false);
            Fill(curtain.rectTransform);
            curtainText = MenuStyle.Label("Loading", curtainCanvas.transform, "", MenuStyle.BodyItalic, 18, MenuStyle.TextMuted, TextAnchor.LowerRight);
            var rt = curtainText.rectTransform;
            rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(1f, 0f);
            rt.anchoredPosition = new Vector2(-40f, 30f); rt.sizeDelta = new Vector2(400f, 30f);
            SetCurtain(0f);
        }

        void SetCurtain(float a)
        {
            curtain.color = new Color(0f, 0f, 0f, a);
            curtainCanvas.enabled = a > 0.001f;
        }

        void LateUpdate()
        {
            if (curtain == null) return;
            bool playing = busy || (menu != null && !menu.activeSelf);   // a scene running, or on the way to or from one
            float target = 0f;
            if (playing && !StoryScreen.IsOpen)   // (a chapter's card at a scene's end is shown, not curtained)
            {
                if (!Cutscene.Active) { target = 1f; sceneSince = -1f; }
                else
                {
                    if (sceneSince < 0f) sceneSince = Time.unscaledTime;
                    target = Time.unscaledTime - sceneSince < 0.5f ? 1f : 0f;   // its own first frames stay hidden
                }
            }
            float a = curtain.color.a;
            a = target >= a ? target : Mathf.MoveTowards(a, target, Time.unscaledDeltaTime / 0.4f);   // black at once, lifts gently
            SetCurtain(a);
            curtainText.text = a > 0.99f && playing && !Cutscene.Active ? "Loading…" : "";
        }

        IEnumerator Start()
        {
            // the persistent game rig (hero, camera, UI) spawns itself after the first scene load
            for (int i = 0; i < 30 && GameSession.Current == null; i++) yield return null;
            if (GameSession.Current == null) GameSession.CreateRig();
            yield return null;
            // the scenes star the hero of the save the title follows (backlog 1); the hero row on the chapters page changes it
            if (GameSession.Current != null) GameSession.Current.SetHeroLook(TitleScene.SavedHeroLook());
            ShowHeroChoice();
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
            if (s != null && s.Clock != null && startMinute < 0) startMinute = s.Clock.TotalMinutes % Survival.GameClock.MinutesPerDay;
            Time.timeScale = 1f;
            GameInput.GameplayBlocked = true;   // the hero just stands in the gallery
            if (!busy) { ShowMenu(true); if (listPage != null && listPage.activeSelf) OpenChapter(chapter); }
        }

        // ================================================================= the list

        void Define()
        {
            chapterOf = 0;
            Add("Aldane (the prologue)", "The world, long ago", "Four councillors, an empty throne, the violet crystals — and the night the council fell", () => OnPrologue(() => PrologueScene.Play()));
            Add("Nothing ever happens here", "The homestead · dawn", "The pond, the horse, the house in the clearing — and the hero waking to the same old morning", () => OnHomestead(() => HomesteadOpening.Play()));
            Add("Wolves at dusk", "The homestead · the meadow", "The chores done, the light going: howling, eyes in the trees, the wolves come for the horse", () => OnHomestead(() => WolvesAtDuskCutscene.Play()));
            Add("Departure", "The homestead · the yard gate", "The horse hitched, the cart rolls down the forest road toward Ashvale", () => OnHomestead(() => HomesteadDeparture.Play()));

            chapterOf = 1;
            Add("Opening", "Ashvale · new game", "Corwin Hale's last descent, the newcomer arrives", () => InTown(() => OpeningCutscene.Play(HeroName())));
            Add("The orb appears", "Ashvale · Hollow path", "Right after the bones are handed in: the orb blooms over the path", () => InTown(() =>
            {
                SetFlags(SkyOrb.Stage1);
                OrbCutscene.Play();
            }));
            Add("The orb grows", "Ashvale · the square", "After \"Deeper\": the hero steps out of the Guild and the orb swells", () => InTown(() =>
            {
                SetFlags(SkyOrb.Stage1, SkyOrb.Stage2);
                OrbGrowsCutscene.Play();
            }));
            Add("Fennick & the stranger", "Ashvale · cave yard", "The orb above the Hollow, Aldric gives the Blue Flame Rune", () => InTown(() =>
            {
                SetFlags(SkyOrb.Stage1, SkyOrb.Stage2, "stranger_arrived");
                RuneCutscene.Play();
            }));
            Add("Falling in love", "Ashvale · bench by the well", "After the date, on the bench by the well", () => InTown(() =>
            {
                SetFlags(Romance.MetFlag, Romance.Favour1, Romance.Favour2, Romance.DateDone);
                LoveCutscene.Play();
            }));
            Add("The Queen's death", "Mossfang Hollow · floor 5", "Blue Flame Rune finale, the Queen dies, the cave collapses", QueenDeath);
            Add("The teleport incident", "Ashvale · cave yard", "The orb bursts and takes the whole village", Incident);
            Add("Chapter I ending screen", "Ashvale", "Statistics card after the incident", EndingScreen);

            chapterOf = 2;
            Add("Waking in the sand", "The Sunscar", "The hero wakes, the Great Sandworm bursts out", DesertArrival);
            Add("Finding Sunwell", "The Sunscar · south of the village", "After the long walk: walls, palms — civilization, finally", FindSunwell);
            Add("The storm rolls in", "Sunwell", "After \"The Lay of the Land\": a wall of sand from the south", () => InSunwell(() => StormRollsIn.Play()));
            Add("A tremor", "Sunwell", "After the Mummy Priest: the ground shakes for the first time", () => InSunwell(() => Tremor.Play(false)));
            Add("The great quake", "Sunwell", "After the Serpent: a far bigger quake, something rises in the storm", () => InSunwell(() => Tremor.Play(true)));
            Add("The worms come", "Sunwell · the plaza", "The Elder digs for her tent — worms out of the storm on every side", () => InSunwell(() => SiegeOpening.Play(StageElder())));
            Add("Back on your feet", "Sunwell · the plaza", "The short intro after a failed stand: up, and again", () => InSunwell(() => SiegeAgain.Play(StageElder())));
            Add("Sunwell falls", "Sunwell · the north gate", "The Elder's farewell, the run through the falling village", () => InSunwell(() => SunwellFalls.Play(StageElder())));
            Add("Three days of sand", "The Sunscar · the north", "Day and night, the storm, spiders in the dark, dawn", () => InSunwell(() => CrossingMontage.Play()));
            Add("Chapter II ending screen", "The Sunscar", "Statistics card at the end of the chapter", EndingScreen2);

            chapterOf = 3;
            Add("The last dune", "Saltreach · the dune", "Hoping for a port — and the harbour below is dead", () => OnCoast(() => SaltreachReveal.Play()));
            Add("The keeper's window", "Saltreach · the lighthouse", "\"Show me what you mean.\" — the fishmen crawl up out of the harbour", () => OnCoast(() => KeeperWindowCutscene.Play()));
            Add("Mending the lamp", "Saltreach · the lamp room", "After \"Mending the Light\": the five parts go in, the clockwork turns", () => OnCoast(() => LampRepairCutscene.Play()));
            Add("The light", "Saltreach · the lighthouse", "Twenty flasks of oil, a match — the beam goes out over the sea", () => OnCoast(() => LampLitCutscene.Play()));
            Add("The full moon", "Saltreach · the camp", "The night by the tent: fog on the sea and a wreck of a ship gliding past", () => OnCoast(() => FullMoonCutscene.Play()));
            Add("Homeward", "Saltreach · the camp", "Tobias remembers his lamp and sets off home alone", () => OnCoast(() => KeeperHomewardCutscene.Play()));
            Add("A ship!", "Saltreach · the west quay", "Before dawn the crew see the light turning; the morning after she comes in — and the captain meets you at the gangway", () => ShipArrivesThenGreeting());
            Add("Farewell", "Saltreach · aboard", "She casts off; Tobias waves from his window", () => OnCoast(() =>
            {
                if (Coast.RescueShip.Current != null && Coast.RescueShip.Current.Ship == null) Coast.RescueShip.Current.Moor(true);
                SailAwayCutscene.Play();
            }));
            Add("The ghost ship", "At sea · the fourth night", "The full moon, the fog — the galleon grinds alongside and the plank comes down", () => OnVoyage(Voyage.VoyageAttack.Phase.Intro));
            Add("The Moonbound", "At sea · the Kittiwake", "Full night: their champion leaps across from the galleon", () => OnVoyage(Voyage.VoyageAttack.Phase.BossIntro));
            Add("The kraken", "At sea · the Kittiwake", "Beaten to his knees — and something takes him from below", () => OnVoyage(Voyage.VoyageAttack.Phase.KrakenIntro));
            Add("Abandon ship", "At sea · the Kittiwake", "The captain calls it: the last sailor runs the plank — then twenty seconds for you", () => OnVoyage(Voyage.VoyageAttack.Phase.Abandon));
            Add("Taken down with her", "At sea · the Kittiwake", "Too late for the plank: the arms drag her under, and you with her", () => OnVoyage(Voyage.VoyageAttack.Phase.Drowned));
            Add("She goes down", "At sea · the galleon", "Across the plank: the Kittiwake sinks, the ghost ship slips into the fog", () => OnVoyage(Voyage.VoyageAttack.Phase.Ending));

            chapterOf = 4;
            Add("Adrift", "The ghost galleon", "The morning after: fog all round, and the survivor makes camp on her deck", OnGhostShip);
            Add("He collapses", "The ghost galleon · the rail", "Nothing to eat: the survivor goes down at the rail — two hours to feed him", () => OnDeck(() => BuddyFaintCutscene.Play(true, 120)));
            Add("Alone", "The ghost galleon · the rail", "Nobody fed him: he's dead, and without him there's no way off the ship", () => OnDeck(() => BuddyDeathCutscene.Play()));
            Add("The Chained Hall", "The hold · the Chained Hall", "Down out of the hold: the four seals, the chains, and Ezra Holloway hanging in them", ChainedHallScene);
            Add("A Seal Breaks", "The hold · the Chained Hall", "A relic pressed to a seal: the runes blaze, and the chain snaps off the pillar", SealBreakScene);
            Add("Free", "The hold · the Chained Hall", "The last chain falls: Ezra stands up out of it — and doesn't know the way out", FreedScene);
            Add("Ezra collapses", "The ghost galleon · the deckhouse", "Nothing to eat: Ezra goes down by the deckhouse — eight hours to feed him", () => OnDeck(() => EzraFaintCutscene.Play(true, 480)));
            Add("Clear Water", "The ghost galleon · the deck", "Up on deck with Ezra: the fog is gone, and a boat is the only way off — by a full moon", () => OnDeck(() => DeckClearCutscene.Play()));
            Add("By Moonlight", "The ghost galleon · the port rail", "The boat goes down, the three of you row away from her — and on to the harbour", () => OnDeck(() => LowerBoatCutscene.Play()));

            chapterOf = 5;
            // arriving in Vellmark opens Chapter V's page (the user, 2026-10-28)
            Add("The City of Adventurers", "Vellmark · the harbour", "Three days later: in through the sea gate of the real city", () => OnVellmark(() => HarbourCutscene.Play()));
            Add("Separate ways", "Vellmark · the arrival pier", "Ashore at last: your crewmate wants a desk, Ezra his unfinished business — they row on without you", () => OnVellmark(() => PartingCutscene.Play()));
            Add("Ruler's Day", "Vellmark · Lantern Way and the square", "The first morning: bunting, stalls, and the herald calling the lists", () => OnVellmark(festive: true, start: () => FestivalOpeningCutscene.Play()));
            Add("The Governor's Speech", "Vellmark · the Market Square", "Noon on Day 1: Lady Seraphine Dorr under Aurelian Vane's statue", () => OnVellmark(festive: true, start: () => GovernorSpeechCutscene.Play()));
            Add("Kael", "Vellmark · the festival crowd", "An hour after the speech, Kael Draven finds you in the crowd", () => OnVellmark(festive: true, start: () => KaelTauntCutscene.Play()));
            Add("Rennick", "Vellmark · Lantern Way", "The champion at his father's statue, before the final", () => OnVellmark(festive: true, start: () => RennickTalkCutscene.Play()));
            Add("The quarter-final: Old Mordecai Venn", "Vellmark · the arena", "Alone on the sand, waiting: who walks out of the gate?", () => OnVellmark(festive: true, start: () => Intro(City.Duels.MordecaiRound(), "V5_mordecai")));
            Add("The semi-final: Kael Draven", "Vellmark · the arena", "The semi-final: someone you've beaten before comes out for more", () => OnVellmark(festive: true, start: () => Intro(City.Duels.KaelRematch(), "V5_kael")));
            Add("The final: Rennick Hale", "Vellmark · the arena", "The herald brings out the city's champion for the last bout of the lists", () => OnVellmark(festive: true, start: () => Intro(City.Duels.RennickFinal(), "V5_rennick")));
            Add("The Fall", "Vellmark · the arena", "The final: the great gate bursts, Ezra walks in, and the Governor dies", () => OnVellmark(festive: true, start: () => EzraAttackCutscene.Play()));
            Add("The Irons", "Vellmark · the arena", "The guards get the irons on {him}; {he} breaks free with the chain on {his} wrists and runs", () => OnVellmark(festive: true, start: () => ArenaIronsCutscene.Play()));
            Add("Taken", "Vellmark · the alley behind the roofs", "The dead end, Captain Hask, the irons, and the cart to the Pit", () => OnVellmark(festive: true, start: () => CaptureCutscene.Play()));
            Add("Chapter V ending screen", "Vellmark", "Statistics card at the end of the chapter", EndingScreen5);

            chapterOf = 6;
            // the user's notes for Chapter VI (2026-10-28)
            Add("The Crown Council", "The Pit · the opening", "In shadow, the Crown Council: the governor dead, the Sword gone, and the one who freed him for the Pit", () => OnPit(6, pm => PitCouncilScene.Play()));
            Add("The Ride In", "The Pit · the opening", "Hask walks the cart up to one small stone house; a joke, a cudgel, black", () => OnPit(6, pm => PitRideScene.Play()));
            Add("The Pit", "The Pit · floor 6", "{He} comes to on the cold stone and tries to understand where {he} is", () => OnPit(6, pm => PitArrivalScene.Play()));
            Add("Gassed", "The Pit · floor 24", "After the gas: {he} comes to on another floor and finds its number on the wall", () => OnPit(24, pm => PitWokenScene.Play()));
            Add("Over the Edge", "The Pit · the hole", "One look down the hole: the drop, floor after floor, to the Bottom and two eyes", () => OnPit(6, pm => PitDiveScene.Play()));
            Add("The First Platform", "The Pit · floor 6", "The slab comes down the shaft on its chains, the food laid out on it", () => OnPit(6, pm => { pm.StagePlatform(6); PitFirstPlatformScene.Play(); }));
            Add("A Rider", "The Pit · floor 6", "Someone riding the slab on down, past the food", () => OnPit(6, pm => { pm.StagePlatform(6); pm.AddTestRider(); PitRiderScene.Play(); }));
            Add("The Drip", "The Pit · floors 13 to 32", "The first floor of a new depth: water down every wall", () => OnPit(15, pm => PitStageScene.Play(Pit.PitScenes.StageDrip)));
            Add("The Rot", "The Pit · floors 33 to 56", "The first floor of a new depth: what reaches it has gone bad", () => OnPit(40, pm => PitStageScene.Play(Pit.PitScenes.StageRot)));
            Add("The Hungry", "The Pit · floors 57 to 80", "The first floor of a new depth: nothing comes this far", () => OnPit(64, pm => PitStageScene.Play(Pit.PitScenes.StageHungry)));
            Add("The Bottom", "The Pit · the Bottom", "Below the last floor: the black", () => OnPit(81, pm => PitStageScene.Play(Pit.PitScenes.StageBottom)));
            Add("In the Dark", "The Pit · the Bottom", "Two eyes in the black; a light; a woman sitting against the wall", () => OnPit(81, pm => { NearNyx(pm); NyxFoundScene.Play(); }));
            Add("Nyx Stands", "The Pit · the Bottom", "Fed and clean, Nyx gets to her feet", () => OnPit(81, pm => { NearNyx(pm); NyxStandsScene.Play(); }));
            Add("Out", "The Pit · floor 0", "The guards go for {him}; Nyx kills them all, and kicks the staff door open", () => OnPit(0, pm => { pm.EnsureNyx(true); PitEscapeScene.Play(); }));
            Add("Chapter VI ending screen", "The Pit", "Statistics card at the end of the chapter", EndingScreen6);

            chapterOf = 7;
            Add("The Council", "A hall far from anywhere", "Four rulers in the dark; two messengers: the Sword still not found, the Shadow out of the Pit", () => OnWildwood(Wildwood.WildwoodStory.Road, null, () => CouncilScene.Play()));
            Add("Wanted", "The Wildwood · the crossroads", "{His} face on the post, wardens on the road", () => OnWildwood(Wildwood.WildwoodStory.Road, null, () => WantedScene.Play()));
            Add("Across the River", "The Wildwood · the river", "By night, out of Vellmark with Nyx: across the water and in under the trees", () => OnWildwood(Wildwood.WildwoodStory.Road, null, () => FlightScene.Play()));
            Add("Nyx's Map", "The Wildwood · the River Road", "A map, a sealed letter, the words for their chief; then she goes her own way", () => OnWildwood(Wildwood.WildwoodStory.Road, null, () => NyxFarewellScene.Play()));
            Add("The Bridge Post", "The Wildwood · the Cleft's bridge", "{He} looks the wardens' post over, and the bar at the bridge's far end", () => OnWildwood(Wildwood.WildwoodStory.Road, NearBridgePost, () => BridgePostScene.Play()));
            Add("The Pinewood", "The Wildwood · the pines", "The second region, and Varek Thorne reading {his} tracks", () => OnWildwood(Wildwood.WildwoodStory.Pines, null, () => RegionScene.Play(Wildwood.WildwoodStory.Pines)));
            Add("The Fenmire", "The Wildwood · the fen", "The third region; Varek loses {him} in the water, and finds the reeds", () => OnWildwood(Wildwood.WildwoodStory.Marsh, null, () => RegionScene.Play(Wildwood.WildwoodStory.Marsh)));
            Add("The Fen Fire", "The Wildwood · the fen, by night", "A hunting party's torch falls in the dry reeds, and the fen goes up", () => OnWildwood(Wildwood.WildwoodStory.Marsh, NearFenCamp, () => FenFireScene.Play()));
            Add("The Old Wood", "The Wildwood · the old wood", "The fourth region; Varek wonders where {he}'s going", () => OnWildwood(Wildwood.WildwoodStory.OldForest, null, () => RegionScene.Play(Wildwood.WildwoodStory.OldForest)));
            Add("Varek Thorne", "The Wildwood · the clearing before the hill", "The bounty hunter and his hound step out of the trees", () => OnWildwood(Wildwood.WildwoodStory.OldForest, NearVarek, () => VarekArrivalScene.Play(null)));
            Add("The Door in the Hill", "The Wildwood · the hill", "Nyx's marks in the right order: the boulder rolls aside", () => OnWildwood(Wildwood.WildwoodStory.OldForest, NearDoor, () => { var d = FindFirstObjectByType<Wildwood.HiddenDoor>(); if (d != null) d.Replay(); }));
            Add("The Letter", "The hidden hamlet", "Maren Grau reads Nyx's letter and burns it", () => OnWildwood(Wildwood.WildwoodStory.Village, NearMaren, () => MarenLetterScene.Play()));
            Add("Over the Greyspine", "The hidden hamlet", "Maren's farewell, and the back way up into the cold", () => OnWildwood(Wildwood.WildwoodStory.Village, NearMaren, () => HamletFarewellScene.Play(null)));
            Add("Chapter VII ending screen", "The hidden hamlet", "Statistics card at the end of the chapter", EndingScreen7);

            chapterOf = 8;
            Add("Into the Mountains", "The Greyspine · the foothills", "The end of the road, and the snow on every top", () => OnGreyspine(Mountain.GreyspineStory.Foothills, null, () => EnterMountainsScene.Play()));
            Add("First Snow", "The Greyspine · the high pass", "Snow out of a grey sky, and the cold for what it is", () => OnGreyspine(Mountain.GreyspineStory.HighPass, null, () => FirstSnowScene.Play()));
            Add("Emberfall", "The Greyspine · the Snowfields", "The last town under the crossing, and Wren Morne", () => OnGreyspine(Mountain.GreyspineStory.Plateau, () => NearEmberfall(30f), () => EmberfallArrivalScene.Play()));
            Add("The Crystal Golem", "The old mine · level 5", "The heap of violet crystal in the hall stands up", () => OnMine(g => GolemWakesScene.Play(g)));
            Add("The Cave-in", "The old mine · level 5", "The government's charges go off, and the floor gives way", () => OnMine(g => { g.gameObject.SetActive(false); CaveInScene.Play(null); }));
            Add("The Waterfall", "Under the mine", "The river goes over the edge into the dark, and so does {he}", OnWaterfall);
            Add("The Secret Room", "Emberfall · his house", "Under the boards, Vaelor's room: the truth about the Three, and his map of the way down", () => OnGreyspine(Mountain.GreyspineStory.Plateau, null, () => SecretRoomScene.Play()));
            Add("Leaving Emberfall", "The Greyspine · the way up to the crossing", "A last look back at the town's lights", () => OnGreyspine(Mountain.GreyspineStory.Plateau, () => NearEmberfall(60f), () => LeaveEmberfallScene.Play(null)));
            Add("The Way Down", "The Greyspine · the far edge", "Ropes and pitons, and down Vaelor's line into the cloud", () => OnGreyspine(Mountain.GreyspineStory.Crossing, NearEdge, () => DescentScene.Play(Edge())));
            Add("Time to Go Home", "Below the Greyspine", "Down at last: Vaelor's map, and the long way west to Ashvale", () => OnGreyspine(Mountain.GreyspineStory.Crossing, NearEdge, () => TimeToGoHomeScene.Play()));
            Add("Chapter VIII ending screen", "The Greyspine", "Statistics card at the end of the chapter", EndingScreen8);

            chapterOf = 9;
            Add("The Fourth Villain", "A hall far from anywhere", "The council names {him} before the world, and has a plan for the Traveller", () => OnWestlands(Homecoming.HomecomingStory.Meadows, () => CouncilNineScene.Play()));
            Add("The News Goes Round", "Vellmark · the Wildwood · Emberfall · Saltreach · Sunwell", "The posters go up, and everyone who knew {him} has something to say", () => OnWestlands(Homecoming.HomecomingStory.Meadows, () => FourthVillainMontage.Play()));
            Add("Ashvale Again", "Ashvale · the south gate", "Home after two days on the road: half the roofs gone, and nobody answers", () => OnAshvaleRuins(() => AshvaleArrivalScene.Play()));
            Add("At the Hollow's Mouth", "Ashvale · the way down", "She stayed behind; someone's been digging at the bottom", () => OnAshvaleRuins(() => MeetHerScene.Play()));
            Add("The One Who Digs", "Mossfang Hollow · the collapsed hall", "Aldric, of all people, and he doesn't want to talk", () => OnHollowNine(() => TravellerIntroScene.Play()));
            Add("The Medallion", "Mossfang Hollow · the collapsed hall", "A silver medallion on the stones, and the fight stops", () => OnHollowNine(() => MedallionScene.Play()));
            Add("Thank You, Hero", "Ashvale · the Hollow's mouth", "The army all round, and her laughing", () => OnAshvaleRuins(() => BetrayalScene.Play()));
            Add("She Stands in the Way", "Ashvale · the south gate", "The army breaks; she doesn't, and the chains come out", () => OnAshvaleRuins(() => { GameSession.PlaceHero(new Vector3(24f, 0f, -27f), 180f); InTheWayScene.Play(); }));
            Add("Vane Sees Everything", "Ashvale · the south gate", "Proud to the last", () => OnAshvaleRuins(() => { GameSession.PlaceHero(new Vector3(24f, 0f, -35f), 180f); HerDeathScene.Play(new Vector3(24f, 0f, -37f)); }));
            Add("The Invitation", "Ashvale · the south gate", "An old house past the farms, three days on foot, and the whole country after them", () => OnAshvaleRuins(() => InvitationScene.Play()));
            Add("Home, Sweet Base", "The homestead", "Sacks on {his} fence, crates in {his} yard, and a map on {his} table", () => OnHomeBase(() => HomeArrivalScene.Play(false)));
            Add("Feet on the Table", "The homestead · inside", "Ezra's boots on the table, and a pair of eyes in the dark", () => OnHomeBase(() => FeetOnTheTableScene.Play()));
            Add("The War Council", "The Keep · level 1", "The governors close the book on Ashvale, and a messenger opens it again", () => OnHomeBase(() => WarCouncilScene.Play()));
            Add("The Horizon", "The homestead · the road", "All four out through the gate; Vaelor's circle, and the horizon", () => OnHomeBase(() => HorizonScene.Play()));

            chapterOf = 10;
            Add("Into the Canopy", "The camp · the Command Tree", "Out of the white onto a deck in the trees, and a kilometre of jungle underneath", () => OnCanopy(() => IntoTheCanopyScene.Play()));
            Add("You're Alive", "The camp · the armoury", "The smith from Ashvale, a kilometre up a tree", () => OnCanopy(() => YoureAliveScene.Play()));
            Add("The Plan", "The camp · the plans table", "The island, the walls, the cisterns, and dawn", () => OnCanopy(() => ThePlanScene.Play()));
            Add("The Night", "The camp · the Sleeping Tree", "A storm, a horn far below, saws, and fire climbing the trunks", () => OnCanopy(() => TheNightScene.Play(null)));
            Add("The Tree Leans", "The camp · the Training Tree", "The trunk cracks, and the whole crown goes over", () => OnCanopy(() => TreeLeansScene.Play(null)));
            Add("The River", "Under the trees · the river bank", "The plan's ash. So they go now", () => OnCanopy(() => RiverScene.Play(null)));

            chapterOf = 11;
            Add("My Lady", "The Keep · level 1", "The dead counted, and the woman past the lamp steps into its light", () => OnHomeBase(() => MyLadyScene.Play()));
            Add("Out of the River", "The jungle · a sandbank", "Four heads come up out of the black water; far upstream, the canopy still burns", () => OnJungle(Assault.AssaultStory.Lowlands, () => OutOfTheRiverScene.Play()));
            Add("Vaelor Keeps His Word", "The jungle · the march", "Dusk, and no camp: a portal over your head, and a stone", () => OnJungle(Assault.AssaultStory.Lowlands, () => VaelorKeepsHisWordScene.Play()));
            Add("The Ridge", "The high forest · the ridge", "The Crown Mere, the island, three walls and the Keep", () => OnJungle(Assault.AssaultStory.HighForest, () => RidgeScene.Play()));
            Add("The Rain", "The shore · the old pier", "Dusk on the third day, and the rain comes in over the lake", () => OnShore(() => TheRainScene.Play()));
            Add("The Split", "The Capital · the outfall", "The hero lowered into the shaft; the others go their own ways", () => OnCapital(() => TheSplitScene.Play(Assault.PartyMember.Hero)));
            Add("In the Reeds", "The Capital · the Water Gate", "Ezra in the reeds: the tremor under the water, and a wave from the wall", () => OnCapital(() => { PlaceHere(Assault.CapitalLayout.Polar(246f, 174f)); InTheReedsScene.Play(); }));
            Add("The Bell Guard", "The Capital · the bell tower", "Her hand over his mouth, and the rope caught before it sways", () => OnCapital(() => { BellGuardScene.At = Assault.CapitalLayout.Polar(Assault.CapitalLayout.HarbourR, 160f) + Vector3.up * 10.2f; BellGuardScene.Play(); }));
            Add("The Pull", "The Capital · a drain in Ring II", "Vaelor opens a portal down into the flooding tunnel", () => OnCapital(() => { ThePullScene.At = new Vector3(100f, 0f, -62f); ThePullScene.Play(); }));
            Add("Pulled Out", "The Capital · under the streets", "The water over {his} head, a violet light, a hand", () => OnCapital(() => { PulledOutScene.At = new Vector3(60f, -30f, -118f); PulledOutScene.To = null; PulledOutScene.Play(); }));
            Add("Through the Iron Gate", "The Capital · the Iron Gate", "Ezra in the wreck, Nyx off the wall, and no sign of the Traveller", () => OnCapital(() => ThroughTheIronGateScene.Play()));
            Add("The Traveller's Last Fold", "The Capital · the Iron Gate", "Vaelor out of the air, burning; the ward's price, paid at a gate", () => OnCapital(() => TravellersLastFoldScene.Play()));
            Add("The Wardens", "The Capital · the Golden Gate", "Three come out of the last gate to meet them", () => OnCapital(() => TheWardensScene.Play()));
            Add("The Golden Gate", "The Capital · the gardens", "The last gate pushed open, and a woman at a high window", () => OnCapital(() => TheGoldenGateScene.Play()));

            chapterOf = 12;
            Add("Dawn in the Gardens", "The Keep · the gardens", "Through the Golden Gate as the rain stops; the Royal Guard forms on the avenue", () => OnKeep(Throne.ThroneStory.Gardens, () => DawnInTheGardensScene.Play()));
            Add("The Great Doors", "The Keep · the Great Doors", "The captain down, and Ezra knocks", () => OnKeep(Throne.ThroneStory.Gardens, () => TheGreatDoorsScene.Play()));
            Add("The Marshal", "The Keep · level 1", "The Marshal at his table; Ser Caddoc in the Hall of Banners", () => OnKeep(Throne.ThroneStory.War, () => TheWarCouncilScene.Play()));
            Add("Ezra and Caddoc", "The Keep · the Hall of Banners", "The champion who never lost a duel", () => OnKeep(Throne.ThroneStory.War, () => EzraAndCaddocScene.Play()));
            Add("The Archives", "The Keep · level 2", "A lamp among the shelves, an old crewmate at a desk, and a name", () => OnKeep(Throne.ThroneStory.Law, () => TheArchivesScene.Play()));
            Add("The Vault", "The Keep · the wall of ledgers", "The Crown's purse, and every crate of crystal signed for", () => OnKeep(Throne.ThroneStory.Law, () => TheVaultScene.Play()));
            Add("The Court", "The Keep · the courtroom", "The Chancellor passes sentence; Nyx sees an old friend", () => OnKeep(Throne.ThroneStory.Law, () => TheCourtScene.Play()));
            Add("Nyx and Severine", "The Keep · the Interrogation rooms", "A brand returned", () => OnKeep(Throne.ThroneStory.Law, () => NyxAndSeverineScene.Play()));
            Add("The Stairs", "The Keep · level 3", "Ezra and Nyx hold the stairs; the hero goes on alone", () => OnKeep(Throne.ThroneStory.Magic, () => TheStairsScene.Play()));
            Add("The Observatory", "The Keep · under the dome", "The Archmagister, and light being patient", () => OnKeep(Throne.ThroneStory.Magic, () => TheObservatoryScene.Play()));
            Add("The Face", "The Keep · the Throne Hall", "Aurelian Vane on his knees: only the face", () => OnKeep(Throne.ThroneStory.Throne, () => TheFaceScene.Play()));
            Add("The Clerk", "The Keep · the Sanctum", "He goes in alone with a report; ten old enemies come up out of the floor", () => OnKeep(Throne.ThroneStory.Throne, () => TheClerkScene.Play()));
            Add("The Ember of Night", "The Keep · the Throne Hall", "The last pillar down, and the amulet that doesn't let go", () => OnKeep(Throne.ThroneStory.Throne, () => EmberOfNightScene.Play()));
            Add("The Opening", "The Keep · the Throne Hall", "A shadow strike, an eye, Ezra in the black fire — and Gravesong", () => OnKeep(Throne.ThroneStory.Throne, () => TheOpeningScene.Play()));
            Add("Morwen", "The Keep · her past", "A palace in ruins, a village's bread, the crypts, the crystals, one night in this hall", () => OnKeep(Throne.ThroneStory.Throne, () => MorwenPastScene.Play()));
            Add("The Crown", "The Keep · the Throne Hall", "The crown she never wore", () => OnKeep(Throne.ThroneStory.Throne, () => CrownScene.Play()));
            Add("Ezra", "The Keep · the Throne Hall", "Thank you for the whole stupid road", () => OnKeep(Throne.ThroneStory.Throne, () => EzraScene.Play()));
            Add("The News", "Aldane · everywhere", "Bells, a statue coming down, a door opening in the Pit", () => OnEpilogue(() => TheNewsScene.Play()));
            Add("The Cemetery", "Aldane · the cemetery", "The named and the nameless; two graves apart; flowers", () => OnEpilogue(() => TheCemeteryScene.Play()));
            Add("The Cliff", "Aldane · the mountains at sunset", "Stay a while", () => OnEpilogue(() => TheCliffScene.Play()));
        }

        /// <summary>To Chapter IX's Ashvale (nothing saved, nobody's scene starting on its own), then the scene.</summary>
        IEnumerator OnAshvaleRuins(System.Action play)
        {
            if (!Application.CanStreamedLevelBeLoaded(GameSession.AshvaleRuinsScene)) { Status("Ashvale in ruins isn't built yet."); yield break; }
            var gs = GameSession.Current;
            if (gs == null) yield break;
            SetFlags(Homecoming.HomecomingStory.Started, Homecoming.HomecomingStory.ReachedAshvale, Homecoming.HomecomingStory.MetHer);
            gs.Flags.Set(Homecoming.HomecomingStory.Betrayed, false);
            if (SceneManager.GetActiveScene().name != GameSession.AshvaleRuinsScene || gs.IsTraveling) yield return Go(GameSession.AshvaleRuinsScene, "gallery_ashvale_ruins");
            for (float t = 0f; t < 8f && Homecoming.AshvaleRuins.Current == null; t += Time.unscaledDeltaTime) yield return null;
            yield return new WaitForSecondsRealtime(0.6f);
            play();
            yield return WaitForCutscene(3f);
            gs.Flags.Set(Homecoming.HomecomingStory.Started, false);   // (the Hollow stays Chapter I's for the other entries)
        }

        /// <summary>To Chapter X's camp in the canopy (nothing saved, the opening not playing), then the scene.</summary>
        IEnumerator OnCanopy(System.Action play)
        {
            var gs = GameSession.Current;
            if (gs == null) yield break;
            if (!Application.CanStreamedLevelBeLoaded(GameSession.CanopyScene)) { Status("The canopy isn't built yet."); yield break; }
            SetFlags(Canopy.CanopyStory.Started, Canopy.CanopyStory.Arrived);
            if (SceneManager.GetActiveScene().name != GameSession.CanopyScene || gs.IsTraveling || Canopy.CanopyManager.Current == null) yield return Go(GameSession.CanopyScene, "gallery_canopy");
            for (float t = 0f; t < 8f && Canopy.CanopyManager.Current == null; t += Time.unscaledDeltaTime) yield return null;
            yield return new WaitForSecondsRealtime(0.8f);
            play();
            yield return WaitForCutscene(3f);
            gs.Flags.Set(Canopy.CanopyStory.Started, false);
        }

        /// <summary>To Chapter XI's jungle at <paramref name="region"/> (nothing saved, the opening not playing), then the scene.</summary>
        IEnumerator OnJungle(int region, System.Action play)
        {
            var gs = GameSession.Current;
            if (gs == null) yield break;
            if (!Application.CanStreamedLevelBeLoaded(GameSession.JungleScene)) { Status("The jungle isn't built yet."); yield break; }
            SetFlags(Assault.AssaultStory.Started, Assault.AssaultStory.CouncilSeen, Assault.JungleManager.CampMadeFlag);
            gs.Flags.SetNumber(Assault.AssaultStory.RegionKey, region);
            yield return Go(GameSession.JungleScene, "gallery_jungle");
            for (float t = 0f; t < 8f && Assault.JungleManager.Current == null; t += Time.unscaledDeltaTime) yield return null;
            yield return new WaitForSecondsRealtime(0.8f);
            play();
            yield return WaitForCutscene(3f);
            gs.Flags.Set(Assault.AssaultStory.Started, false);
        }

        /// <summary>To Chapter XI's shore (the third day), then the scene.</summary>
        IEnumerator OnShore(System.Action play)
        {
            var gs = GameSession.Current;
            if (gs == null) yield break;
            if (!Application.CanStreamedLevelBeLoaded(GameSession.ShoreScene)) { Status("The shore isn't built yet."); yield break; }
            SetFlags(Assault.AssaultStory.Started, Assault.AssaultStory.ReedNightDone);
            yield return Go(GameSession.ShoreScene, "gallery_shore");
            for (float t = 0f; t < 8f && Assault.ShoreManager.Current == null; t += Time.unscaledDeltaTime) yield return null;
            yield return new WaitForSecondsRealtime(0.8f);
            play();
            yield return WaitForCutscene(3f);
            gs.Flags.Set(Assault.AssaultStory.Started, false);
        }

        /// <summary>To Chapter XI's Capital on the night of the assault (the night not starting), then the scene.</summary>
        IEnumerator OnCapital(System.Action play)
        {
            var gs = GameSession.Current;
            if (gs == null) yield break;
            if (!Application.CanStreamedLevelBeLoaded(GameSession.CapitalScene)) { Status("The Capital isn't built yet."); yield break; }
            SetFlags(Assault.AssaultStory.Started);
            yield return Go(GameSession.CapitalScene, "gallery_capital");
            for (float t = 0f; t < 8f && Assault.CapitalManager.Current == null; t += Time.unscaledDeltaTime) yield return null;
            yield return new WaitForSecondsRealtime(0.8f);
            play();
            yield return WaitForCutscene(3f);
            gs.Flags.Set(Assault.AssaultStory.Started, false);
        }

        static void PlaceHere(Vector3 at) { if (Hero.Current != null) GameSession.PlaceHero(at, 0f); }

        /// <summary>To the homestead as Chapter IX's base (nothing saved, nobody's scene starting on its own), then the scene.</summary>
        IEnumerator OnHomeBase(System.Action play)
        {
            var gs = GameSession.Current;
            if (gs == null) yield break;
            SetFlags(Homecoming.HomecomingStory.Started, Homecoming.HomecomingStory.ReachedHome);
            if (SceneManager.GetActiveScene().name != GameSession.HomesteadScene || gs.IsTraveling || Homecoming.HomeBase.Current == null) yield return Go(GameSession.HomesteadScene, "gallery_homestead");
            for (float t = 0f; t < 8f && Homecoming.HomeBase.Current == null; t += Time.unscaledDeltaTime) yield return null;
            yield return new WaitForSecondsRealtime(0.8f);
            play();
            yield return WaitForCutscene(3f);
            gs.Flags.Set(Homecoming.HomecomingStory.Started, false);   // (Chapter 0's homestead stays its own for the other entries)
        }

        /// <summary>To the Hollow's collapsed fifth floor in Chapter IX, the Traveller there and not yet fought, then the scene.</summary>
        IEnumerator OnHollowNine(System.Action play)
        {
            var gs = GameSession.Current;
            if (gs == null) yield break;
            SetFlags(Homecoming.HomecomingStory.Started);
            gs.Flags.Set(Homecoming.HomecomingStory.MedallionFell, false);
            yield return Go(GameSession.DungeonScene, GameSession.ArriveDungeonTop);
            var dm = DungeonManager.Current;
            for (float t = 0f; t < 10f && (dm == null || dm.IsLoading || dm.CurrentFloor < 1); t += Time.unscaledDeltaTime) { dm = DungeonManager.Current; yield return null; }
            if (dm == null) { Status("The dungeon didn't load."); gs.Flags.Set(Homecoming.HomecomingStory.Started, false); yield break; }
            yield return dm.StartCoroutine(dm.EnterFloorForTest(DungeonManager.BossFloorNumber));
            yield return new WaitForSecondsRealtime(0.5f);
            var fight = Homecoming.TravellerFight.Current;
            if (fight == null || fight.Boss == null) { Status("The Traveller didn't spawn."); gs.Flags.Set(Homecoming.HomecomingStory.Started, false); yield break; }
            Vector3 look = fight.Home - fight.Entry;
            GameSession.PlaceHero(fight.Entry + look.normalized * 6f, Mathf.Atan2(look.x, look.z) * Mathf.Rad2Deg);
            yield return new WaitForSecondsRealtime(0.6f);
            play();
            yield return WaitForCutscene(3f);
            gs.Flags.Set(Homecoming.HomecomingStory.Started, false);
        }

        /// <summary>To Chapter IX's roads at <paramref name="region"/> (nothing saved, the opening not chained), then the scene.</summary>
        IEnumerator OnWestlands(int region, System.Action play)
        {
            if (!Application.CanStreamedLevelBeLoaded(GameSession.WestlandsScene)) { Status("The Westlands aren't built yet."); yield break; }
            var gs = GameSession.Current;
            if (gs == null) yield break;
            gs.Flags.Set(Homecoming.HomecomingStory.Done, false);
            gs.Flags.Set(Homecoming.HomecomingStory.SawOpening, true);   // the roads don't start the opening on their own
            var wm = Wildwood.WildwoodManager.Current;
            if (SceneManager.GetActiveScene().name != GameSession.WestlandsScene || gs.IsTraveling || wm == null || wm.Region != region)
            {
                gs.Flags.SetNumber(Homecoming.HomecomingStory.RegionKey, region);
                yield return Go(GameSession.WestlandsScene, GameSession.ArriveChapter9);
            }
            for (float t = 0f; t < 8f && (Wildwood.WildwoodManager.Current == null || Wildwood.WildwoodManager.Current.ActiveRegion == null); t += Time.unscaledDeltaTime) yield return null;
            if (Wildwood.WildwoodManager.Current == null) { Status("The Westlands didn't load."); yield break; }
            yield return new WaitForSecondsRealtime(0.5f);
            play();
            yield return WaitForCutscene(3f);
        }

        /// <summary>To the Greyspine at <paramref name="region"/> (nothing saved), the hero placed, then the scene.</summary>
        IEnumerator OnGreyspine(int region, System.Action place, System.Action play)
        {
            if (!Application.CanStreamedLevelBeLoaded(GameSession.GreyspineScene)) { Status("The Greyspine isn't built yet."); yield break; }
            var gs = GameSession.Current;
            if (gs == null) yield break;
            gs.Flags.Set(Mountain.GreyspineStory.Done, false);
            var gm = Mountain.GreyspineManager.Current;
            if (SceneManager.GetActiveScene().name != GameSession.GreyspineScene || gs.IsTraveling || gm == null || gm.Region != region)
            {
                gs.Flags.SetNumber(Mountain.GreyspineStory.RegionKey, region);
                yield return Go(GameSession.GreyspineScene, GameSession.ArriveChapter8);
            }
            for (float t = 0f; t < 8f && (Mountain.GreyspineManager.Current == null || Mountain.GreyspineManager.Current.ActiveRegion == null); t += Time.unscaledDeltaTime) yield return null;
            if (Mountain.GreyspineManager.Current == null) { Status("The Greyspine didn't load."); yield break; }
            yield return new WaitForSecondsRealtime(0.5f);
            if (place != null) { place(); if (CameraSystem.IsoCameraRig.Main != null) CameraSystem.IsoCameraRig.Main.SnapToTarget(); yield return new WaitForSecondsRealtime(0.3f); }
            play();
            yield return WaitForCutscene(3f);
        }

        static void NearEmberfall(float back)
        {
            var town = FindFirstObjectByType<Mountain.EmberfallPeople>();
            if (town == null) return;
            Vector3 at = town.transform.position + Vector3.back * back;
            if (UnityEngine.AI.NavMesh.SamplePosition(at, out var hit, 20f, UnityEngine.AI.NavMesh.AllAreas)) at = hit.position;
            GameSession.PlaceHero(at, 0f);
        }

        static Transform Edge() { var e = FindFirstObjectByType<Mountain.FinalDescent>(); return e != null ? e.transform : null; }

        static void NearEdge()
        {
            var e = Edge();
            if (e == null) return;
            Vector3 at = e.position - e.forward * 3f;
            if (UnityEngine.AI.NavMesh.SamplePosition(at, out var hit, 6f, UnityEngine.AI.NavMesh.AllAreas)) at = hit.position;
            GameSession.PlaceHero(at, e.eulerAngles.y);
        }

        /// <summary>Down the old mine to its last level (nothing saved), the hero in front of the crystal golem, then the scene.</summary>
        IEnumerator OnMine(System.Action<Transform> play)
        {
            if (!Application.CanStreamedLevelBeLoaded(Mountain.MineEntrance.Scene)) { Status("The mine isn't built yet."); yield break; }
            var gs = GameSession.Current;
            if (gs == null) yield break;
            gs.Flags.Set(Mountain.GreyspineStory.MineCleared, false);
            gs.Flags.Set(Mountain.GreyspineStory.SawGolem, true);   // the gallery plays the scene itself
            yield return Go(Mountain.MineEntrance.Scene, Mountain.MineEntrance.Arrival);
            var dm = DungeonManager.Current;
            for (float t = 0f; t < 10f && (dm == null || dm.IsLoading || dm.CurrentFloor < 1); t += Time.unscaledDeltaTime) { dm = DungeonManager.Current; yield return null; }
            if (dm == null) { Status("The mine didn't load."); yield break; }
            yield return dm.StartCoroutine(dm.EnterFloorForTest(dm.floorCount));
            yield return new WaitForSecondsRealtime(0.5f);
            AI.EnemyAI golem = null;
            foreach (var e in AI.EnemyAI.All) if (e != null && !e.IsDead && e.Definition != null && e.Definition.id == Mountain.MineIncident.GolemId) golem = e;
            if (golem == null) { Status("The golem didn't spawn."); yield break; }
            Vector3 gp = golem.transform.position, at = gp + golem.transform.forward * 9f;
            if (UnityEngine.AI.NavMesh.SamplePosition(at, out var hit, 5f, UnityEngine.AI.NavMesh.AllAreas)) at = hit.position;
            Vector3 look = gp - at;
            GameSession.PlaceHero(at, Mathf.Atan2(look.x, look.z) * Mathf.Rad2Deg);
            yield return new WaitForSecondsRealtime(0.6f);
            play(golem.transform);
            yield return WaitForCutscene(3f);
        }

        /// <summary>The caves under the mine (nothing saved), the hero by the waterfall, then the scene.</summary>
        IEnumerator OnWaterfall()
        {
            if (!Application.CanStreamedLevelBeLoaded(Mountain.MineIncident.CavesScene)) { Status("The caves aren't built yet."); yield break; }
            yield return Go(Mountain.MineIncident.CavesScene, Mountain.MineIncident.CavesArrival);
            for (float t = 0f; t < 5f && FindFirstObjectByType<Mountain.WaterfallExit>() == null; t += Time.unscaledDeltaTime) yield return null;
            var w = FindFirstObjectByType<Mountain.WaterfallExit>();
            if (w == null) { Status("The caves didn't load."); yield break; }
            yield return new WaitForSecondsRealtime(0.5f);
            Vector3 at = w.transform.position - Vector3.forward * 5f;
            if (UnityEngine.AI.NavMesh.SamplePosition(at, out var hit, 6f, UnityEngine.AI.NavMesh.AllAreas)) at = hit.position;
            GameSession.PlaceHero(at, 0f);
            yield return new WaitForSecondsRealtime(0.4f);
            WaterfallScene.Play(w.transform, null);
            yield return WaitForCutscene(3f);
        }

        /// <summary>The Chapter VIII card (the gallery's version: nothing saved, back to the gallery).</summary>
        IEnumerator EndingScreen8()
        {
            yield return OnGreyspine(Mountain.GreyspineStory.Crossing, null, () => StoryScreen.ShowChapterEightEnding());
            yield return null;
            Status("Close the screen to come back.");
            while (StoryScreen.IsOpen) yield return null;
        }

        /// <summary>To the Wildwood at <paramref name="region"/> (nothing saved, the opening not chained), the hero
        /// placed, then the scene.</summary>
        IEnumerator OnWildwood(int region, System.Action place, System.Action play)
        {
            if (!Application.CanStreamedLevelBeLoaded(GameSession.WildwoodScene)) { Status("The Wildwood isn't built yet."); yield break; }
            var gs = GameSession.Current;
            if (gs == null) yield break;
            gs.Flags.Set(Wildwood.WildwoodStory.Done, false);
            gs.Flags.Set(Wildwood.WildwoodStory.VarekFled, true);   // no fight in the gallery (the clearing would start it)
            gs.Flags.Set(Wildwood.HiddenDoor.OpenFlag, region >= Wildwood.WildwoodStory.Village);
            gs.Flags.Set(Wildwood.FenFire.BurnedFlag, false);   // the fen unburnt (its scene needs it)
            // nobody is looking for him: the stars a hunter raised in the last scene's forest would carry over, and from four
            // of them the hunt posts a watch at the region's way out (two of them stood at the door in its own scene)
            gs.Flags.SetNumber(Wildwood.WildwoodStory.StarsKey, 0);
            gs.Flags.Set(Wildwood.WildwoodStory.AtFive, false);
            var wm = Wildwood.WildwoodManager.Current;
            if (SceneManager.GetActiveScene().name != GameSession.WildwoodScene || gs.IsTraveling || wm == null || wm.Region != region)
            {
                gs.Flags.SetNumber(Wildwood.WildwoodStory.RegionKey, region);
                yield return Go(GameSession.WildwoodScene, GameSession.ArriveChapter7);
            }
            for (float t = 0f; t < 8f && (Wildwood.WildwoodManager.Current == null || Wildwood.WildwoodManager.Current.ActiveRegion == null); t += Time.unscaledDeltaTime) yield return null;
            if (Wildwood.WildwoodManager.Current == null) { Status("The Wildwood didn't load."); yield break; }
            yield return new WaitForSecondsRealtime(0.5f);
            if (place != null) { place(); if (CameraSystem.IsoCameraRig.Main != null) CameraSystem.IsoCameraRig.Main.SnapToTarget(); yield return new WaitForSecondsRealtime(0.3f); }
            play();
            yield return WaitForCutscene(3f);
        }

        /// <summary>Night, the fen's fire not yet burned, the hero in the reeds 22 m short of the party's camp.</summary>
        static void NearFenCamp()
        {
            var gs = GameSession.Current;
            if (gs != null) gs.Clock.SetTotalMinutes(System.Math.Floor(gs.Clock.TotalMinutes / Survival.GameClock.MinutesPerDay) * Survival.GameClock.MinutesPerDay + 23.0 * 60.0);
            var f = Wildwood.FenFire.Current;
            if (f == null) return;
            GameSession.PlaceHero(f.CampWorld - Vector3.forward * 22f, 0f);
        }

        /// <summary>On the great road, some thirty metres short of the Cleft's bridge post, facing it.</summary>
        static void NearBridgePost()
        {
            var wm = Wildwood.WildwoodManager.Current;
            if (wm == null || wm.ActiveRegion == null) return;
            Vector2 post = Wildwood.WildwoodMap.BridgePost;
            GameSession.PlaceHero(Wildwood.WildwoodGround.At(wm.ActiveRegion, post.x - 6f, post.y - 30f), 10f);
        }

        static void NearVarek()
        {
            var f = Wildwood.VarekFight.Current;
            if (f == null) return;
            Vector3 at = f.transform.TransformPoint(new Vector3(0f, 0f, -4f));
            GameSession.PlaceHero(at, f.transform.eulerAngles.y);
        }

        static void NearDoor()
        {
            var d = FindFirstObjectByType<Wildwood.HiddenDoor>();
            if (d == null) return;
            GameSession.PlaceHero(d.transform.position + d.transform.forward * 6f, d.transform.eulerAngles.y + 180f);
        }

        static void NearMaren()
        {
            var m = WildwoodScenes.Person(Wildwood.HamletStory.MarenNpc);
            if (m == null) return;
            GameSession.PlaceHero(m.position + m.forward * 2.2f, m.eulerAngles.y + 180f);
        }

        /// <summary>The Chapter VII card, in the hamlet (the gallery's version: nothing saved, back to the gallery).</summary>
        IEnumerator EndingScreen7()
        {
            yield return OnWildwood(Wildwood.WildwoodStory.Village, null, () => StoryScreen.ShowChapterSevenEnding());
            yield return null;
            Status("Close the screen to come back.");
            while (StoryScreen.IsOpen) yield return null;
        }

        /// <summary>To the galleon with the camp up (no intro), then the scene.</summary>
        IEnumerator OnDeck(System.Action start)
        {
            var s = GameSession.Current;
            if (s == null) yield break;
            bool any = false;
            foreach (var f in s.Flags.ToList()) if (f.StartsWith(Ghost.GhostShipManager.BuddyPrefix)) any = true;
            if (!any) s.Flags.Set(Ghost.GhostShipManager.BuddyPrefix + "npc_voy_jory", true);
            s.Flags.Set(Ghost.GhostShipManager.CampFlag, true);
            s.Flags.Set(Ghost.BuddyLife.DeadFlag, false); s.Flags.Set(Ghost.BuddyLife.DownFlag, false);
            if (SceneManager.GetActiveScene().name != GameSession.GhostShipScene || s.IsTraveling) yield return Go(GameSession.GhostShipScene, GameSession.ArriveChapter4);
            for (float t = 0f; t < 5f && (Ghost.GhostShipManager.Current == null || Ghost.GhostShipManager.Current.Buddy == null); t += Time.unscaledDeltaTime) yield return null;
            yield return new WaitForSecondsRealtime(0.5f);
            start();
            yield return WaitForCutscene(3f);
            var m = Ghost.GhostShipManager.Current;
            if (m != null && m.Buddy != null) { var bf = m.Buddy.GetComponent<Ghost.BuddyFisher>(); if (bf != null) bf.Lying = false; }
        }

        IEnumerator ChainedHallScene()
        {
            var s = GameSession.Current;
            if (s != null) s.Flags.Set(Ghost.Seals.HallSeenFlag, false);   // the hall plays it on the first visit
            yield return Go(GameSession.HoldScene, GameSession.ArriveHoldHall);
            // it waits until he's in sight: walk the hero most of the way to him
            for (float t = 0f; t < 8f && Ghost.ChainedHallStage.Current == null; t += Time.unscaledDeltaTime) yield return null;
            var st = Ghost.ChainedHallStage.Current; var h = Player.Hero.Current;
            if (st != null && h != null)
            {
                Vector3 from = h.transform.position; from.y = st.EzraPos.y;
                h.Movement.Warp(st.EzraPos + (from - st.EzraPos).normalized * 10f);
                if (CameraSystem.IsoCameraRig.Main != null) CameraSystem.IsoCameraRig.Main.SnapToTarget();
            }
            yield return WaitForCutscene(12f);
        }

        /// <summary>Straight to the hall (its own scene already seen), then the first seal still standing breaks — nothing saved.</summary>
        IEnumerator SealBreakScene()
        {
            var s = GameSession.Current;
            if (s != null) s.Flags.Set(Ghost.Seals.HallSeenFlag, true);
            yield return Go(GameSession.HoldScene, GameSession.ArriveHoldHall);
            for (float t = 0f; t < 8f && Ghost.ChainedHallStage.Current == null; t += Time.unscaledDeltaTime) yield return null;
            yield return new WaitForSecondsRealtime(0.8f);
            if (Ghost.ChainedHallStage.Current == null) { Status("The hall didn't load."); yield break; }
            int pick = 0;
            for (int i = 0; i < Ghost.Seals.All.Length; i++) if (!Ghost.ChainedHallStage.Current.IsBroken(i)) { pick = i; break; }
            SealBreakCutscene.Play(pick, false);
            yield return WaitForCutscene(3f);
        }

        /// <summary>To the hall (its own scene seen, Ezra still in his chains), then he's freed — nothing saved.</summary>
        IEnumerator FreedScene()
        {
            var s = GameSession.Current;
            if (s != null) { s.Flags.Set(Ghost.Seals.HallSeenFlag, true); s.Flags.Set(Ghost.Escape.FreeFlag, false); s.Flags.Set(Ghost.Escape.EscortFlag, false); }
            yield return Go(GameSession.HoldScene, GameSession.ArriveHoldHall);
            for (float t = 0f; t < 8f && (Ghost.ChainedHallStage.Current == null || Ghost.ChainedHallStage.Current.Ezra == null); t += Time.unscaledDeltaTime) yield return null;
            yield return new WaitForSecondsRealtime(0.8f);
            if (Ghost.ChainedHallStage.Current == null) { Status("The hall didn't load."); yield break; }
            EzraFreedCutscene.Play(false);
            yield return WaitForCutscene(3f);
        }

        IEnumerator OnGhostShip()
        {
            var s = GameSession.Current;
            if (s != null)
            {
                bool any = false;
                foreach (var f in s.Flags.ToList()) if (f.StartsWith(Ghost.GhostShipManager.BuddyPrefix)) any = true;
                if (!any) s.Flags.Set(Ghost.GhostShipManager.BuddyPrefix + "npc_voy_jory", true);
                s.Flags.Set(Ghost.GhostShipManager.CampFlag, false);
                s.Clock.SetTotalMinutes(System.Math.Floor(s.Clock.TotalMinutes / Survival.GameClock.MinutesPerDay) * Survival.GameClock.MinutesPerDay + 9.0 * 60.0);
            }
            yield return Go(GameSession.GhostShipScene, GameSession.ArriveChapter4);
            yield return WaitForCutscene(8f);
        }

        IEnumerator OnVoyage(Voyage.VoyageAttack.Phase phase)
        {
            yield return Go(GameSession.VoyageScene, GameSession.ArriveVoyage);
            Voyage.VoyageAttack.SetupTestEvening();
            for (float t = 0f; t < 5f && Voyage.VoyageAttack.Current == null; t += Time.unscaledDeltaTime) yield return null;
            yield return new WaitForSecondsRealtime(0.5f);
            if (Voyage.VoyageAttack.Current == null) { Status("The voyage didn't load."); yield break; }
            Voyage.VoyageAttack.Current.DebugJump(phase);
            yield return WaitForCutscene(8f);
        }

        int chapterOf = 1;

        void Add(string title, string where, string note, System.Func<IEnumerator> play) =>
            entries.Add(new Entry { chapter = chapterOf, title = title, where = where, note = note, play = play });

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

        /// <summary>To Chapter XII's Keep at a level (nothing saved, the manager's own story off in the gallery), then the scene.</summary>
        IEnumerator OnKeep(int level, System.Action play)
        {
            var gs = GameSession.Current;
            if (gs == null) yield break;
            if (!Application.CanStreamedLevelBeLoaded(GameSession.KeepScene)) { Status("The Keep isn't built yet."); yield break; }
            SetFlags(Throne.ThroneStory.Started);
            yield return Go(GameSession.KeepScene, LevelArrival(level));
            for (float t = 0f; t < 8f && Throne.KeepManager.Current == null; t += Time.unscaledDeltaTime) yield return null;
            yield return new WaitForSecondsRealtime(0.8f);
            play();
            yield return WaitForCutscene(3f);
            gs.Flags.Set(Throne.ThroneStory.Started, false);
        }

        static string LevelArrival(int level) => level == Throne.ThroneStory.Gardens ? Throne.ThroneStory.ArriveGardens : level == Throne.ThroneStory.GreatHall ? Throne.ThroneStory.ArriveGreatHall
            : level == Throne.ThroneStory.War ? Throne.ThroneStory.ArriveWar : level == Throne.ThroneStory.Law ? Throne.ThroneStory.ArriveLaw
            : level == Throne.ThroneStory.Magic ? Throne.ThroneStory.ArriveMagic : Throne.ThroneStory.ArriveThrone;

        /// <summary>To the epilogue's sets (its story off in the gallery), then the scene.</summary>
        IEnumerator OnEpilogue(System.Action play)
        {
            var gs = GameSession.Current;
            if (gs == null) yield break;
            if (!Application.CanStreamedLevelBeLoaded(GameSession.EpilogueScene)) { Status("The epilogue isn't built yet."); yield break; }
            yield return Go(GameSession.EpilogueScene, Throne.ThroneStory.ArriveEpilogue);
            for (float t = 0f; t < 8f && Throne.EpilogueManager.Current == null; t += Time.unscaledDeltaTime) yield return null;
            yield return new WaitForSecondsRealtime(0.8f);
            play();
            yield return WaitForCutscene(3f);
        }

        IEnumerator OnPrologue(System.Action start)
        {
            var s = GameSession.Current;
            if (s == null) yield break;
            if (!Application.CanStreamedLevelBeLoaded(GameSession.PrologueScene)) { Status("The prologue isn't built yet."); yield break; }
            if (SceneManager.GetActiveScene().name != GameSession.PrologueScene || s.IsTraveling) yield return Go(GameSession.PrologueScene, Arrival);
            yield return new WaitForSecondsRealtime(0.5f);
            start();
            yield return WaitForCutscene(3f);
        }

        IEnumerator OnHomestead(System.Action start)
        {
            var s = GameSession.Current;
            if (s == null) yield break;
            if (!Application.CanStreamedLevelBeLoaded(GameSession.HomesteadScene)) { Status("The homestead isn't built yet."); yield break; }
            if (SceneManager.GetActiveScene().name != GameSession.HomesteadScene || s.IsTraveling) yield return Go(GameSession.HomesteadScene, "gallery_homestead");
            yield return new WaitForSecondsRealtime(0.5f);
            start();
            yield return WaitForCutscene(3f);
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
            yield return dm.StartCoroutine(dm.EnterFloorForTest(DungeonManager.BossFloorNumber));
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
            SetFlags(SkyOrb.Stage1, SkyOrb.Stage2, SkyOrb.Stage3, SkyOrb.Stage4);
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
            Status("Close the screen to come back.");
            while (StoryScreen.IsOpen) yield return null;
            var s = GameSession.Current;
            while (s != null && s.IsTraveling) yield return null;
            if (s != null && SceneManager.GetActiveScene().name == GameSession.DesertScene) yield return new WaitForSecondsRealtime(6f);
        }

        // ---------------- Chapter II staging

        readonly List<GameObject> hiddenNpcs = new List<GameObject>();
        GameObject stagedElder;

        /// <summary>To the desert (only if not already there), Sunwell's plaza, then the scene; the village comes back after.</summary>
        IEnumerator InSunwell(System.Action start)
        {
            SetFlags("ch2_arrived", Desert.SandwormFight.DoneFlag, "poi_village");
            var s = GameSession.Current;
            if (s == null) yield break;
            if (SceneManager.GetActiveScene().name != GameSession.DesertScene || s.IsTraveling) yield return Go(GameSession.DesertScene, "gallery_desert");
            GameSession.PlaceHero(Desert.Sandworm.Ground(Desert.VillageSiege.HeroSpot), 0f);
            yield return new WaitForSecondsRealtime(0.3f);
            start();
            yield return WaitForCutscene(3f);
            if (stagedElder != null) Destroy(stagedElder);
            foreach (var g in hiddenNpcs) if (g != null) g.SetActive(true);
            hiddenNpcs.Clear();
        }

        /// <summary>The Elder for the siege scenes (as in the game: the real villagers step off stage).</summary>
        Transform StageElder()
        {
            foreach (var n in Npc.NpcBrain.All.ToArray())
                if (n != null && n.gameObject.activeSelf) { n.gameObject.SetActive(false); hiddenNpcs.Add(n.gameObject); }
            var root = new GameObject("Elder (gallery)");
            root.transform.position = Desert.Sandworm.Ground(Desert.VillageSiege.ElderSpot);
            var prefab = CharacterVisuals.ForNameOrVillager("Elder Oshane", out bool own);
            if (prefab != null)
            {
                var v = Instantiate(prefab, root.transform);
                TalkingMouth.Attach(v);
                if (!own) CharacterVisual.Tint(v, new Color(0.86f, 0.82f, 0.74f));
                root.AddComponent<CharacterAnimator>().Bind(v.GetComponentInChildren<Animator>());
            }
            stagedElder = root;
            return root.transform;
        }

        /// <summary>To Saltreach (Chapter III), then the scene.</summary>
        IEnumerator ShipArrivesThenGreeting()
        {
            yield return OnCoast(() => ShipArrivesCutscene.Play());
            var rs = Coast.RescueShip.Current;
            if (rs != null && rs.Ship != null && Hero.Current != null) GameSession.PlaceHero(rs.GangwayFoot + new Vector3(-1.5f, 0f, -3f), 0f);
            yield return new WaitForSecondsRealtime(0.5f);
            ShipGreetingCutscene.Play();
            yield return WaitForCutscene(3f);
        }

        IEnumerator OnVellmark(System.Action start, bool festive = false)
        {
            var s = GameSession.Current;
            if (s == null) yield break;
            // the city dressed for Ruler's Day (banners, stalls, garlands) for the festival's scenes, plain otherwise
            foreach (var f in new[] { City.RulersDay.AnnouncedFlag, City.RulersDay.EveFlag, City.RulersDay.OnFlag }) s.Flags.Set(f, festive);
            if (!Application.CanStreamedLevelBeLoaded(GameSession.VellmarkScene)) { Status("Vellmark isn't built yet."); yield break; }
            if (SceneManager.GetActiveScene().name != GameSession.VellmarkScene || s.IsTraveling) yield return Go(GameSession.VellmarkScene, "gallery_vellmark");
            yield return new WaitForSecondsRealtime(0.5f);
            start();
            yield return WaitForCutscene(3f);
        }

        IEnumerator OnCoast(System.Action start)
        {
            var s = GameSession.Current;
            if (s == null) yield break;
            if (!Application.CanStreamedLevelBeLoaded(GameSession.CoastScene)) { Status("Saltreach isn't built yet."); yield break; }
            if (SceneManager.GetActiveScene().name != GameSession.CoastScene || s.IsTraveling) yield return Go(GameSession.CoastScene, "gallery_coast");
            yield return new WaitForSecondsRealtime(0.3f);
            start();
            yield return WaitForCutscene(3f);
        }

        IEnumerator EndingScreen2()
        {
            SetFlags("ch2_arrived", Desert.SandwormFight.DoneFlag, "poi_village");
            var gs = GameSession.Current;
            if (gs != null && (SceneManager.GetActiveScene().name != GameSession.DesertScene || gs.IsTraveling)) yield return Go(GameSession.DesertScene, "gallery_desert");
            StoryScreen.ShowChapterTwoEnding();
            yield return null;
            Status("Close the screen to come back.");
            while (StoryScreen.IsOpen) yield return null;
        }

        /// <summary>The final's intro on the arena sand: the hero and Rennick on either side of the middle.</summary>
        /// <summary>A Ruler's Day bout's intro, from where the fight itself puts them (DuelController.Spots).</summary>
        static void Intro(City.DuelSpec spec, string look)
        {
            Vector3 c = spec.center;
            System.Func<Vector3, Vector3> ground = p => UnityEngine.AI.NavMesh.SamplePosition(p + Vector3.up, out var hit, 6f, UnityEngine.AI.NavMesh.AllAreas) ? hit.position : p;
            OpponentIntroCutscene.Play(spec, look, ground(c + new Vector3(0f, 0f, -spec.startGap / 2f)), ground(c + new Vector3(0f, 0f, spec.startGap / 2f)), c, null);
        }

        /// <summary>The Chapter V card, in Vellmark (the gallery's version: no confiscation, no save, back to the gallery).</summary>
        IEnumerator EndingScreen5()
        {
            var gs = GameSession.Current;
            if (!Application.CanStreamedLevelBeLoaded(GameSession.VellmarkScene)) { Status("Vellmark isn't built yet."); yield break; }
            if (gs != null && (SceneManager.GetActiveScene().name != GameSession.VellmarkScene || gs.IsTraveling)) yield return Go(GameSession.VellmarkScene, "gallery_vellmark");
            StoryScreen.ShowChapterFiveEnding();
            yield return null;
            Status("Close the screen to come back.");
            while (StoryScreen.IsOpen) yield return null;
        }

        /// <summary>To the Pit (a throwaway game: nothing saved), onto a floor, then the scene.</summary>
        IEnumerator OnPit(int floor, System.Action<Pit.PitManager> play)
        {
            if (!Application.CanStreamedLevelBeLoaded(GameSession.PitScene)) { Status("The Pit isn't built yet."); yield break; }
            var gs = GameSession.Current;
            if (gs != null && (SceneManager.GetActiveScene().name != GameSession.PitScene || gs.IsTraveling)) yield return Go(GameSession.PitScene, GameSession.ArriveChapter6);
            for (float t = 0f; t < 8f && (Pit.PitManager.Current == null || Pit.PitManager.Current.World == null); t += Time.unscaledDeltaTime) yield return null;
            var pm = Pit.PitManager.Current;
            if (pm == null || pm.World == null) { Status("The Pit didn't load."); yield break; }
            yield return new WaitForSecondsRealtime(0.3f);
            if (pm.HeroFloor != floor || pm.Aboard) pm.GoToFloor(floor);
            yield return new WaitForSecondsRealtime(0.5f);
            play(pm);
            yield return WaitForCutscene(3f);
        }

        /// <summary>Nyx sitting in her nest, and the hero a few steps from her.</summary>
        static void NearNyx(Pit.PitManager pm)
        {
            var nyx = pm.EnsureNyx(false);
            if (nyx == null) return;
            var nest = pm.FloorCenter(pm.World.Bottom) + Pit.PitRoom.NyxNest;
            GameSession.PlaceHero(nest + new Vector3(-3.4f, 0f, -3.4f), 45f);
        }

        /// <summary>The Chapter VI card, in the Pit (the gallery's version: nothing saved, back to the gallery).</summary>
        IEnumerator EndingScreen6()
        {
            var gs = GameSession.Current;
            if (!Application.CanStreamedLevelBeLoaded(GameSession.PitScene)) { Status("The Pit isn't built yet."); yield break; }
            if (gs != null && (SceneManager.GetActiveScene().name != GameSession.PitScene || gs.IsTraveling)) yield return Go(GameSession.PitScene, GameSession.ArriveChapter6);
            for (float t = 0f; t < 5f && Pit.PitManager.Current == null; t += Time.unscaledDeltaTime) yield return null;
            yield return new WaitForSecondsRealtime(0.3f);
            StoryScreen.ShowChapterSixEnding();
            yield return null;
            Status("Close the screen to come back.");
            while (StoryScreen.IsOpen) yield return null;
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
            // a scene that ends by travelling somewhere and going on there (the galleon's boat → Vellmark's harbour)
            var gs = GameSession.Current;
            if (gs != null && gs.IsTraveling)
            {
                while (gs.IsTraveling) yield return null;
                float t2 = 0f;
                while (!Cutscene.Active && t2 < 6f) { t2 += Time.unscaledDeltaTime; yield return null; }
                while (Cutscene.Active) yield return null;
            }
            yield return new WaitForSecondsRealtime(0.8f);
        }

        // ================================================================= running

        /// <summary>Play one scene, or (all) every scene of the open chapter in order.</summary>
        void Play(int index, bool all)
        {
            // (not before the game rig is up: a run with no session takes the gallery for a quit to title; and not while
            // it's still travelling back here, or the scene's own trip waits for a scene change that never comes)
            if (busy || GameSession.Current == null || GameSession.Current.IsTraveling || SceneManager.GetActiveScene().name != SceneName) return;
            queue.Clear();
            if (all) { for (int i = 0; i < entries.Count; i++) if (entries[i].chapter == chapter && Unlocked(entries[i])) queue.Add(i); }
            else if (Unlocked(entries[index])) queue.Add(index);
            if (queue.Count == 0) return;
            StartCoroutine(Run());
        }

        IEnumerator Run()
        {
            busy = true;
            ShowMenu(false);
            foreach (int i in queue)
            {
                if (GameSession.Current == null) break;
                Status("");
                ResetClock();
                yield return entries[i].play();
                // a scene that ends on a chapter's card (the harbour, Chapter IV's last): wait until it's closed, or the
                // menu comes up over a card that still takes every click
                while (StoryScreen.IsOpen) yield return null;
            }
            busy = false;
            var s = GameSession.Current;
            if (s == null) { Destroy(gameObject); yield break; }   // quit to title from a screen
            while (s.IsTraveling) yield return null;
            if (SceneManager.GetActiveScene().name != SceneName) s.Travel(SceneName, Arrival);
            else OnGalleryLoaded();
        }

        /// <summary>Back to the opening time of day, same day: a scene that wants night (the Fen Fire) sets it itself.</summary>
        void ResetClock()
        {
            var c = GameSession.Current != null ? GameSession.Current.Clock : null;
            if (c == null || startMinute < 0) return;
            c.SetTotalMinutes(System.Math.Floor(c.TotalMinutes / Survival.GameClock.MinutesPerDay) * Survival.GameClock.MinutesPerDay + startMinute);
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

        const float PanelW = 720f, PanelH = 700f;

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
            prt.anchoredPosition = Vector2.zero; prt.sizeDelta = new Vector2(PanelW, PanelH);
            MenuStyle.Frame(panel.rectTransform, 0.55f, 6f);

            var title = MenuStyle.Label("Title", panel.transform, MenuStyle.Spaced("CUTSCENE GALLERY"), MenuStyle.Display, 26, MenuStyle.Gold, TextAnchor.MiddleCenter);
            MenuStyle.At(title, 0f, 22f, PanelW, 40f);
            var sub = MenuStyle.Label("Sub", panel.transform, "Every story scene you have seen, to watch again. SKIP or Esc ends a scene early.", MenuStyle.BodyItalic, 16, MenuStyle.TextSoft, TextAnchor.MiddleCenter);
            MenuStyle.At(sub, 0f, 62f, PanelW, 24f);
            MenuStyle.Ornament(panel.transform, PanelW / 2f - 120f, 94f, 240f, MenuStyle.GoldLine);

            // page 1: the chapters
            chaptersPage = new GameObject("Chapters", typeof(RectTransform));
            chaptersPage.transform.SetParent(panel.transform, false);
            Fill((RectTransform)chaptersPage.transform);
            // the chapters scroll (twelve of them in the end, 2026-10-29), the furthest one reached in view
            var chapterList = UIScroll.Create(chaptersPage.transform, 40f, 110f, PanelW - 80f, PanelH - 230f);
            float y = 4f, reachedY = 0f;
            for (int c = 0; c < ChapterNames.Length; c++)
            {
                int ch = c;
                int count = 0, open = 0; foreach (var e in entries) if (e.chapter == c) { count++; if (Unlocked(e)) open++; }
                var item = MenuStyle.MenuItem(chapterList, open > 0 ? ChapterNames[c] : "? ? ?", 40f, y, 560f, () => OpenChapter(ch), 26, 50f);
                item.Interactable = open > 0;
                string seenText = count == 0 ? "" : "  ·  " + (open == count ? count + " scenes" : open + " of " + count + " scenes seen");
                var n = MenuStyle.Label("Chapter Note " + c, chapterList, (open > 0 ? ChapterSubs[c] : "Not reached yet") + seenText, MenuStyle.Body, 16, MenuStyle.TextMuted, TextAnchor.UpperLeft);
                MenuStyle.At(n, 78f, y + 48f, 520f, 22f);
                if (open > 0) reachedY = y;
                y += 76f;
            }
            UIScroll.SetHeight(chapterList, y + 4f);
            float view = PanelH - 230f;
            if (reachedY + 76f > view) chapterList.anchoredPosition = new Vector2(chapterList.anchoredPosition.x, Mathf.Min(reachedY + 76f - view, y + 4f - view));
            MenuStyle.Line("Rule", chaptersPage.transform, 50f, PanelH - 110f, PanelW - 100f, 1f, new Color(MenuStyle.GoldLine.r, MenuStyle.GoldLine.g, MenuStyle.GoldLine.b, 0.35f));
            MenuStyle.MenuItem(chaptersPage.transform, "Quit to title", 50f, PanelH - 96f, 300f, Quit, 16, 34f);
            // which of the ten heroes plays the scenes (backlog 1)
            MenuStyle.MenuItem(chaptersPage.transform, "◀", PanelW - 360f, PanelH - 96f, 44f, () => StepHero(-1), 16, 34f);
            heroLabel = MenuStyle.Label("Hero", chaptersPage.transform, "", MenuStyle.Body, 16, MenuStyle.TextSoft, TextAnchor.MiddleCenter);
            MenuStyle.At(heroLabel, PanelW - 312f, PanelH - 96f, 180f, 34f);
            MenuStyle.MenuItem(chaptersPage.transform, "▶", PanelW - 128f, PanelH - 96f, 44f, () => StepHero(1), 16, 34f);
            heroFace = new GameObject("Hero Face", typeof(RectTransform)).AddComponent<RawImage>();
            heroFace.transform.SetParent(chaptersPage.transform, false);
            var hf = heroFace.rectTransform; hf.anchorMin = hf.anchorMax = hf.pivot = new Vector2(0f, 1f);
            hf.anchoredPosition = new Vector2(PanelW - 78f, -(PanelH - 104f)); hf.sizeDelta = new Vector2(50f, 50f);
            heroFace.raycastTarget = false;
            ShowHeroChoice();

            // page 2: the scenes of one chapter (scrolls)
            listPage = new GameObject("Scenes", typeof(RectTransform));
            listPage.transform.SetParent(panel.transform, false);
            Fill((RectTransform)listPage.transform);
            listTitle = MenuStyle.Label("Chapter Title", listPage.transform, "", MenuStyle.Display, 20, MenuStyle.Gold, TextAnchor.MiddleCenter);
            MenuStyle.At(listTitle, 0f, 104f, PanelW, 30f);
            listContent = UIScroll.Create(listPage.transform, 40f, 140f, PanelW - 80f, PanelH - 270f);
            MenuStyle.Line("Rule", listPage.transform, 50f, PanelH - 120f, PanelW - 100f, 1f, new Color(MenuStyle.GoldLine.r, MenuStyle.GoldLine.g, MenuStyle.GoldLine.b, 0.35f));
            MenuStyle.MenuItem(listPage.transform, "Play all in order", 50f, PanelH - 110f, 300f, () => Play(0, true), 18, 38f);
            MenuStyle.MenuItem(listPage.transform, "Back to chapters", 380f, PanelH - 110f, 290f, ShowChapters, 18, 38f);

            status = MenuStyle.Label("Status", panel.transform, "", MenuStyle.BodyItalic, 16, MenuStyle.Danger, TextAnchor.MiddleCenter);
            MenuStyle.At(status, 0f, PanelH - 52f, PanelW, 26f);
            ShowChapters();
        }

        Text heroLabel; RawImage heroFace;

        void StepHero(int d)
        {
            var s = GameSession.Current; if (s == null) return;
            s.SetHeroLook((s.HeroLook + d + HeroLooks.Count) % HeroLooks.Count);
            ShowHeroChoice();
        }

        void ShowHeroChoice()
        {
            int look = HeroLooks.Current;
            if (heroLabel != null) heroLabel.text = "Hero: " + HeroLooks.Sex(look) + " " + (look % 5 + 1) + " / 5";
            if (heroFace != null) heroFace.texture = HeroLooks.Portrait(look);
        }

        static void Fill(RectTransform r) { r.anchorMin = Vector2.zero; r.anchorMax = Vector2.one; r.offsetMin = r.offsetMax = Vector2.zero; }

        void ShowChapters()
        {
            chaptersPage.SetActive(true);
            listPage.SetActive(false);
        }

        void OpenChapter(int c)
        {
            chapter = c;
            chaptersPage.SetActive(false);
            listPage.SetActive(true);
            listTitle.text = MenuStyle.Spaced(ChapterNames[c]) + "   ·   " + ChapterSubs[c];
            for (int i = listContent.childCount - 1; i >= 0; i--) Destroy(listContent.GetChild(i).gameObject);
            float y = 4f;
            int n = 0;
            for (int i = 0; i < entries.Count; i++)
            {
                var e = entries[i];
                if (e.chapter != c) continue;
                int idx = i;
                n++;
                bool open = Unlocked(e);
                var item = MenuStyle.MenuItem(listContent, n + ".  " + (open ? e.title : "? ? ?"), 0f, y, PanelW - 110f, () => Play(idx, false), 19, 34f);
                item.Interactable = open;
                var note = MenuStyle.Label("Note " + i, listContent, open ? e.where + "  ·  " + World.HeroPronouns.Fill(e.note) : "Not seen yet", MenuStyle.Body, 14, MenuStyle.TextMuted, TextAnchor.UpperLeft);
                MenuStyle.At(note, 34f, y + 31f, PanelW - 150f, 20f);
                y += 58f;
            }
            UIScroll.SetHeight(listContent, y + 8f);
        }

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
