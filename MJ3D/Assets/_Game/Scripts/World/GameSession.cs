using System.Collections;
using System.Collections.Generic;
using Ashvale.Dialogue;
using Ashvale.Economy;
using Ashvale.Quests;
using Ashvale.CameraSystem;
using Ashvale.Combat;
using Ashvale.Core;
using Ashvale.Dungeon;
using Ashvale.Interaction;
using Ashvale.Items;
using Ashvale.Player;
using Ashvale.Save;
using Ashvale.Survival;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Ashvale.World
{
    /// <summary>Screen goes dark: a scene change is starting.</summary>
    public struct SceneLeavingEvent { public string targetScene; }

    /// <summary>The new location is ready and the hero is placed. Title/subtitle are optional (location banner).</summary>
    public struct SceneEnteredEvent { public string title; public string subtitle; }

    /// <summary>
    /// Root of the persistent game rig (hero, camera, UI, systems). Lives across scene loads, owns the
    /// game-wide state that is not on the hero (the dungeon's seed + floor diffs) and moves the hero
    /// between Town and Dungeon. Created once by <see cref="Bootstrap"/> from Resources/GameRoot.
    /// </summary>
    [DefaultExecutionOrder(-100)]
    public partial class GameSession : MonoBehaviour
    {
        public const string TitleScene = "Title";
        public const string TownScene = "Town";
        public const string DungeonScene = "Dungeon";
        public const string DesertScene = "Desert";
        /// <summary>Chapter III: Saltreach, the drowned port.</summary>
        public const string CoastScene = "Coast";
        /// <summary>Chapter III, the crossing: aboard the Kittiwake at sea.</summary>
        public const string VoyageScene = "Voyage";
        /// <summary>Arriving aboard as she stands out to sea (the end of the farewell cutscene).</summary>
        public const string ArriveVoyage = "voyage";
        /// <summary>Chapter IV: adrift on the ghost galleon in the fog.</summary>
        public const string GhostShipScene = "GhostShip";
        /// <summary>Chapter IV: the generated hold under the galleon (down the black stairs) and its arrivals.</summary>
        public const string HoldScene = "ShipHold", ArriveHoldTop = "hold_top", ArriveFromHold = "from_hold";
        /// <summary>Chapter V: Vellmark, the City of Adventurers (arrival on the middle pier).</summary>
        public const string VellmarkScene = "Vellmark", ArriveChapter5 = "chapter5";
        /// <summary>Chapter VI: the Pit of Ten Thousand Steps (its floors are built at runtime by <see cref="Pit.PitManager"/>).</summary>
        public const string PitScene = "Pit", ArriveChapter6 = "chapter6";
        /// <summary>Chapter VII: the Wildwood (four regions and the hidden hamlet, one scene; <see cref="Wildwood.WildwoodManager"/>).</summary>
        public const string WildwoodScene = "Wildwood", ArriveChapter7 = "chapter7";
        /// <summary>Chapter VIII: the Greyspine (four mountain regions, both ways; <see cref="Mountain.GreyspineManager"/>).</summary>
        public const string GreyspineScene = "Greyspine", ArriveChapter8 = "chapter8";
        /// <summary>Chapter IX: the roads west of the Greyspine (to Ashvale, and the flight home), damaged Ashvale.</summary>
        public const string WestlandsScene = "Westlands", ArriveChapter9 = "chapter9", AshvaleRuinsScene = "AshvaleRuins";
        /// <summary>Chapter X: the camp in the canopy, 1 km up in the jungle.</summary>
        public const string CanopyScene = "Canopy";
        /// <summary>Chapter XI: the jungle on foot (two days), the shore of the Crown Mere, the Capital (the assault).</summary>
        public const string JungleScene = "Jungle", ShoreScene = "Shore", CapitalScene = "Capital";
        /// <summary>Chapter XII: the Keep (the gardens at dawn, the Great Hall, the four levels), and the epilogue (the news, the cemetery, the cliff).</summary>
        public const string KeepScene = "Keep", EpilogueScene = "Epilogue";
        /// <summary>Chapter IV: straight down the black stairs to the Chained Hall; a teleport scroll back up to the deck tent.</summary>
        public const string ArriveHoldHall = "hold_hall", ArriveScrollDeck = "scroll_deck";
        public const string ArriveChapter4 = "chapter4";
        /// <summary>Chapter III: over the last dune, looking down at Saltreach.</summary>
        public const string ArriveChapter3 = "chapter3";
        /// <summary>Chapter III: woke up in the town hall after dying in Saltreach.</summary>
        public const string ArriveCoastRespawn = "coast_respawn";
        public const string ArriveChapter2 = "chapter2";
        public const string ArriveNewGame = "start";
        /// <summary>Chapter 0: the homestead in the forest, where every new game begins (the tutorial).</summary>
        public const string HomesteadScene = "Homestead", ArriveChapter0 = "chapter0";
        /// <summary>The world prologue that plays before Chapter 0 on a new game (Cinematics/PrologueStage).</summary>
        public const string PrologueScene = "Prologue", ArrivePrologue = "prologue";
        /// <summary>Chapter 0 keeps every attribute at this or below; the tutorial's points bring them exactly to Chapter I's 5.</summary>
        public const int Chapter0AttributeCap = 5, Chapter0StartAttribute = 1;
        public const string ArriveFromDungeon = "dungeon_path";
        public const string ArriveDungeonTop = "dungeon_top";
        /// <summary>Loading a save: the hero goes to <see cref="LoadPosition"/> (and <see cref="LoadFloor"/> in the dungeon).</summary>
        public const string ArriveLoad = "load";
        /// <summary>Chapter II: woke up in Sunwell after dying out in the desert.</summary>
        public const string ArriveVillageRespawn = "village_respawn";
        /// <summary>Chapter II: woke up in the camp tent after dying out in the desert.</summary>
        public const string ArriveCampRespawn = "camp_respawn";
        /// <summary>Chapter II: a Scroll of Teleportation read in the temple or canyon lands you in Sunwell.</summary>
        public const string ArriveScrollSunwell = "scroll_sunwell";

        [SerializeField, Range(0.1f, 1f)] float fadeOutSeconds = 0.35f;
        [SerializeField] SurvivalConfig survivalConfig;
        [Tooltip("How long the 'You died' screen shows before the reset.")]
        [SerializeField, Range(1f, 10f)] float deathScreenSeconds = 3f;

        public static GameSession Current { get; private set; }

        /// <summary>Mossfang Hollow for this game (created on first visit, kept between visits).</summary>
        public DungeonState Dungeon { get; private set; }
        /// <summary>Chapter IX: the Hollow starts over from its Chapter I seed (the same maps; everything down there again).</summary>
        public void ReplaceDungeon(DungeonState state) => Dungeon = state;
        /// <summary>Chapter IV: the galleon's hold, kept between visits (a cleared deck stays cleared).</summary>
        public DungeonState Hold { get; set; }
        /// <summary>Chapter VIII: what's drawn on the miner's chart of the old mine (only the explored cells are used).</summary>
        public DungeonState MineChart { get; set; }
        /// <summary>The expedition dungeons' states by dungeon id (DungeonManager keeps them here, the save keeps them).</summary>
        public readonly Dictionary<string, DungeonState> Expeditions = new Dictionary<string, DungeonState>();
        /// <summary>Where the hero should appear in the scene being loaded (null = scene default).</summary>
        public string ArrivalId { get; private set; }
        /// <summary>The arrival id of the most recent scene entry (kept after <see cref="Arrived"/>).</summary>
        public string LastArrivalId { get; private set; }
        public bool IsTraveling { get; private set; }
        /// <summary>The name the player gave the hero (New Game).</summary>
        public string HeroName { get; set; } = "Adventurer";
        /// <summary>Which of the ten heroes the player chose (<see cref="Player.HeroLooks"/>; 0 = the hero of old saves).</summary>
        public int HeroLook { get; private set; }

        /// <summary>Put a look on the hero: the session's choice, and the in-game body re-skinned to it.</summary>
        public void SetHeroLook(int look)
        {
            HeroLook = Player.HeroLooks.Clamp(look);
            DressHeroLook();
        }

        /// <summary>The in-game hero's body as the chosen look (again after a dressing that rebuilt it).</summary>
        public void DressHeroLook()
        {
            if (Hero.Current == null) return;
            var vis = Hero.Current.transform.Find("Visual");
            if (vis == null) return;
            Player.HeroLooks.Apply(vis.gameObject, HeroLook);
            if (Hero.Current.Damageable != null) Hero.Current.Damageable.CacheRenderers();   // the hit flash knows the new pieces (and not the old ones)
        }
        /// <summary>The epithet word he signed at the Vellmark guild (empty until then; see <see cref="HeroEpithet"/>). Never changes once set.</summary>
        public string Epithet { get; private set; } = "";

        /// <summary>The guild's ledger: signs the epithet once (an already signed one stays).</summary>
        public bool SignEpithet(string raw)
        {
            if (!string.IsNullOrEmpty(Epithet) || HeroEpithet.Check(raw, out string word) != null) return false;
            Epithet = word;
            return true;
        }

        /// <summary>A loaded save's epithet; one already past the Vellmark guild (or in a later chapter) without one gets the default.</summary>
        void RestoreEpithet(string saved)
        {
            Epithet = HeroEpithet.FromSave(saved, Flags.Has(City.VellmarkStory.Registered) || CurrentChapter() >= 6);
        }
        /// <summary>Story flags (guild registration, who you met...). Saved; reverted by the death reset like everything else.</summary>
        public StoryFlags Flags { get; private set; } = new StoryFlags();

        /// <summary>The chapter being played: 1 Ashvale, 2 the Sunscar, 3 Saltreach.</summary>
        public int Chapter => Flags.Has("chapter2_done") ? 3 : Flags.Has(StoryFlags.ChapterDone) ? 2 : 1;
        public bool IsRegistered => Flags.Has(StoryFlags.Registered);

        /// <summary>Quests and adventurer rank (Collect objectives read the hero's bag).</summary>
        public QuestLog Quests { get; private set; }
        public int QuestStateOf(string id) => Quests != null ? (int)Quests.StateOf(id) : 0;
        public void StartQuest(string id) { var hq = Hero.Current != null ? Hero.Current.GetComponent<HeroQuests>() : null; if (hq != null) hq.Accept(id); }
        public void CompleteQuest(string id) { var hq = Hero.Current != null ? Hero.Current.GetComponent<HeroQuests>() : null; if (hq != null) hq.TurnIn(id); }
        int BagCount(string itemId)
        {
            var hero = Hero.Current;
            if (hero == null || !hero.TryGetComponent(out HeroInventory inv) || !Services.TryGet(out GameDatabase db)) return 0;
            if (itemId != null && itemId.Contains("*")) return inv.CountMatching(itemId);   // a pattern ("item_fish_*_raw")
            var def = db.FindItem(itemId);
            return def != null ? inv.CountOf(def) : 0;   // bags and quick slots: TurnIn takes from both
        }
        /// <summary>In-game time; runs everywhere (town, dungeon, menus) unless the game is paused.</summary>
        public GameClock Clock { get; private set; }
        public GameStatistics Statistics { get; } = new GameStatistics();
        /// <summary>Random per new game; seeds things that aren't the dungeon (shop stock).</summary>
        public int WorldSeed { get; private set; }
        readonly Dictionary<string, ShopState> shops = new Dictionary<string, ShopState>();
        public Vector3 LoadPosition { get; private set; }
        public float LoadYaw { get; private set; }
        public int LoadFloor { get; private set; }
        void Awake()
        {
            if (Current != null && Current != this) { Destroy(gameObject); return; }
            Current = this;
            DontDestroyOnLoad(gameObject);
            if (GetComponent<UI.LoadingScreen>() == null) gameObject.AddComponent<UI.LoadingScreen>();
            WorldSeed = System.Environment.TickCount ^ 0x2F6B1D3;
            Quests = new QuestLog(BagCount) { FlagIsSet = f => Flags.Has(f) };
            Quests.Changed += (q, i) => EventBus.Publish(new QuestUpdatedEvent { quest = q, objective = i });
            Quests.RankedUp += r => UIMessageEvent.Show("Adventurer rank " + r + "!", new Color(0.95f, 0.85f, 0.55f));
            Clock = new GameClock(survivalConfig.dayLengthSeconds, survivalConfig.startHour, survivalConfig.dayStartHour, survivalConfig.nightStartHour);
        }

        /// <summary>How fast the game clock runs against its normal speed (Chapter XI's march: a slower day). Set by a
        /// scene's manager and put back to 1 when it goes.</summary>
        public static float ClockSpeed { get; set; } = 1f;

        void Update()
        {
            PublishNewDays(Clock.Tick(Time.deltaTime * ClockSpeed * Core.GameSpeed.Factor));   // (the player's time speed, 2026-11-07)
            if (Hero.Current != null && Time.timeScale > 0f) Statistics.PlaySeconds += Time.deltaTime;
            ChapterItems.Tick(this);   // a new chapter leaves the old one's quest items and maps behind
        }

        /// <summary>Jump the clock forward (collapsing, sleeping, working at the inn).</summary>
        public void SkipHours(float hours) => PublishNewDays(Clock.AdvanceHours(hours));

        void PublishNewDays(int count)
        {
            for (int i = 0; i < count; i++) EventBus.Publish(new DayPassedEvent { day = Clock.Day - count + 1 + i });
        }

        void OnDestroy() { if (Current == this) Current = null; }

        void OnEnable()
        {
            EventBus.Subscribe<PlayerDiedEvent>(OnPlayerDied);
            EventBus.Subscribe<EnemyKilledEvent>(OnEnemyKilled);
            Items.Inventory.GoldAdded += OnGoldAdded;
            Dialogue.StoryFlags.Raised += OnFlagRaised;
        }

        void OnDisable()
        {
            EventBus.Unsubscribe<PlayerDiedEvent>(OnPlayerDied);
            EventBus.Unsubscribe<EnemyKilledEvent>(OnEnemyKilled);
            Items.Inventory.GoldAdded -= OnGoldAdded;
            Dialogue.StoryFlags.Raised -= OnFlagRaised;
        }

        /// <summary>Any flag turned on in play reaches the quests' Flag objectives — not only the ones whose setter
        /// remembered to call OnKeyEvent (Chapter IV's "Bring Ezra Up" never completed). A second report is harmless.</summary>
        void OnFlagRaised(string flag) { if (Quests != null && Current == this) Quests.OnKeyEvent(ObjectiveKind.Flag, flag); }

        void OnEnemyKilled(EnemyKilledEvent e) => Statistics.EnemiesKilled++;

        void OnGoldAdded(Items.Inventory bag, int amount)
        {
            var inv = Hero.Current != null ? Hero.Current.GetComponent<HeroInventory>() : null;
            if (inv != null && bag == inv.Bag && !IsTraveling) Statistics.GoldEarned += amount;
        }

        public DungeonState GetOrCreateDungeon(int seed, int safeZones)
        {
            if (Dungeon == null) Dungeon = new DungeonState(seed, safeZones);
            return Dungeon;
        }

        /// <summary>Fade out, load the scene; the scene's manager places the hero and calls <see cref="Arrived"/>.</summary>
        public void Travel(string scene, string arrivalId)
        {
            if (IsTraveling) return;
            StartCoroutine(TravelRoutine(scene, arrivalId));
        }

        IEnumerator TravelRoutine(string scene, string arrivalId)
        {
            IsTraveling = true;
            ArrivalId = arrivalId;
            var hero = Hero.Current;
            // Death reset: remember the hero exactly as they walk into the dungeon; leaving it forgets that.
            if (scene == DungeonScene && arrivalId == ArriveDungeonTop) dungeonEntry = CaptureState();
            else if (scene == TownScene && arrivalId != ArriveLoad) dungeonEntry = null;
            // the hold under the galleon works the same way: a death down there puts you back as you went down
            else if (scene == HoldScene && (arrivalId == ArriveHoldTop || arrivalId == ArriveHoldHall)) dungeonEntry = CaptureState();
            else if (scene == GhostShipScene && arrivalId != ArriveLoad) dungeonEntry = null;
            if (hero != null)
            {
                hero.Movement.Stop();
                hero.Movement.AcceptInput = false;
                if (hero.TryGetComponent(out PlayerInteraction pi)) pi.Cancel();
                if (hero.TryGetComponent(out PlayerCombat pc)) pc.ClearTarget();
            }
            WorldStash.SnapshotScene(SceneManager.GetActiveScene().name);   // sacks left lying here are remembered
            EventBus.Publish(new SceneLeavingEvent { targetScene = scene });
            yield return new WaitForSecondsRealtime(fadeOutSeconds);
            if (hero != null) hero.Movement.Agent.enabled = false;   // old NavMesh is about to disappear
            var op = SceneManager.LoadSceneAsync(scene);
            while (!op.isDone) yield return null;
        }

        /// <summary>Put the hero on the current NavMesh at <paramref name="position"/> and give control back.</summary>
        /// <summary>Set a story flag and tell the quest log (flag objectives). Once only; safe without a session.</summary>
        public static bool Mark(string flag)
        {
            var s = Current;
            if (s == null || string.IsNullOrEmpty(flag) || s.Flags.Has(flag)) return false;
            s.Flags.Set(flag, true);
            s.Quests.OnKeyEvent(global::Ashvale.Quests.ObjectiveKind.Flag, flag);
            return true;
        }

        public static void PlaceHero(Vector3 position, float yaw)
        {
            var hero = Hero.Current;
            if (hero == null) return;
            if (UnityEngine.AI.NavMesh.SamplePosition(position, out var hit, 3f, UnityEngine.AI.NavMesh.AllAreas)) position = hit.position;
            hero.transform.SetPositionAndRotation(position, Quaternion.Euler(0f, yaw, 0f));
            hero.Movement.Agent.enabled = true;
            hero.Movement.Warp(position);
            hero.Movement.AcceptInput = hero.IsAlive;
            if (IsoCameraRig.Main != null) IsoCameraRig.Main.SnapToTarget();
        }

        /// <summary>Called by the scene manager once the hero is placed: ends the travel and fades in.</summary>
        public void Arrived(string title, string subtitle)
        {
            IsTraveling = false;
            if (refreshAfterDeath) WakeAfterDeath();
            LastArrivalId = ArrivalId;
            ArrivalId = null;
            EventBus.Publish(new SceneEnteredEvent { title = title, subtitle = subtitle });
        }

        // ---------------- title screen ----------------

        /// <summary>Spawn the persistent game rig (hero, camera, UI) from Resources/GameRoot.</summary>
        public static GameSession CreateRig()
        {
            if (Current != null) return Current;
            var prefab = Resources.Load<GameObject>("GameRoot");
            if (prefab == null) { Debug.LogError("[GameSession] Resources/GameRoot prefab not found."); return null; }
            // the title scene carries its own EventSystem for its menu; the rig brings the game one (disable first so the new one doesn't warn)
            foreach (var es in FindObjectsByType<UnityEngine.EventSystems.EventSystem>(FindObjectsSortMode.None)) { es.enabled = false; Destroy(es.gameObject); }
            var go = Instantiate(prefab);
            go.name = "GameRoot";
            return go.GetComponent<GameSession>();
        }

        /// <summary>Back to the title screen: fade, drop the whole game rig, load the title scene.</summary>
        public void QuitToTitle()
        {
            if (IsTraveling) return;
            StartCoroutine(QuitToTitleRoutine());
        }

        IEnumerator QuitToTitleRoutine()
        {
            IsTraveling = true;
            Time.timeScale = 1f;
            GameInput.GameplayBlocked = false;
            EventBus.Publish(new SceneLeavingEvent { targetScene = TitleScene });
            yield return new WaitForSecondsRealtime(fadeOutSeconds + 0.1f);
            foreach (var es in GetComponentsInChildren<UnityEngine.EventSystems.EventSystem>()) es.enabled = false;   // the title scene's one takes over
            BlackUntilLoaded();
            SceneManager.LoadScene(TitleScene);
            Destroy(gameObject);
        }

        /// <summary>The rig's camera goes with the rig, and the title takes a moment to load: in between nothing rendered
        /// ("no cameras rendering", 2026-11-06, the user). A black camera holds the screen until the next scene is in.</summary>
        static void BlackUntilLoaded()
        {
            var bridge = new GameObject("Loading Camera").AddComponent<Camera>();
            bridge.clearFlags = CameraClearFlags.SolidColor; bridge.backgroundColor = Color.black;
            bridge.cullingMask = 0; bridge.depth = -100f;
            DontDestroyOnLoad(bridge.gameObject);
            void Loaded(Scene s, LoadSceneMode m) { SceneManager.sceneLoaded -= Loaded; if (bridge != null) Destroy(bridge.gameObject); }
            SceneManager.sceneLoaded += Loaded;
        }

        // ---------------- saving and loading ----------------

        public SaveData CaptureState()
        {
            var data = GameStateMapper.Capture(Hero.Current, Clock, Dungeon, Statistics);
            Assault.PartyControl.PatchCapture(data);   // one of the Three played (Chapter XI): the hero's own state, never the kit
            data.hold = GameStateMapper.CaptureDungeon(Hold);
            data.mineChart = GameStateMapper.CaptureDungeon(MineChart);
            foreach (var kv in Expeditions) { data.expeditionIds.Add(kv.Key); data.expeditions.Add(GameStateMapper.CaptureDungeon(kv.Value)); }
            data.worldSeed = WorldSeed;
            data.heroName = HeroName;
            data.heroEpithet = Epithet;
            data.heroLook = HeroLook;
            data.flags = Flags.ToList();
            Quests.Capture(data.questIds, data.questStates, data.questCounts, out data.rankPoints);
            data.pendingRankPoints = Quests.PendingRankPoints;
            foreach (var s in shops.Values)
            {
                var sd = new ShopData { id = s.ShopId, stockDay = s.StockDay, stockVersion = s.StockVersion };
                foreach (var it in s.Items) sd.items.Add(GameStateMapper.ToData(it));
                data.shops.Add(sd);
            }
            WorldStash.Capture(data);
            data.hasCamp = Camp.HasValue;
            if (Camp.HasValue) { data.campX = Camp.Value.x; data.campY = Camp.Value.y; data.campZ = Camp.Value.z; }
            if (PitState != null) data.pit = PitState;
            return data;
        }

        /// <summary>A shop's current stock; rolled on the first visit and again every few days.</summary>
        public ShopState GetShop(ShopDefinition def, int maxItems)
        {
            if (!shops.TryGetValue(def.id, out var s))
            {
                s = new ShopState(def.id, Clock.Day);
                s.Roll(def, WorldSeed, Clock.Day, maxItems);
                shops[def.id] = s;
            }
            else if (s.NeedsRefresh(def, Clock.Day)) s.Roll(def, WorldSeed, Clock.Day, maxItems);
            return s;
        }

        /// <summary>Why saving is not possible right now (null = it is).</summary>
        public string SaveBlockedReason()
        {
            var hero = Hero.Current;
            if (hero == null) return "No hero to save.";
            if (global::Ashvale.World.TitleScene.Active || SceneManager.GetActiveScene().name == TitleScene) return "Nothing to save on the title screen.";
            if (Cinematics.CutsceneGallery.Testing) return "Saving is off in the cutscene gallery and the test scenes.";
            if (SceneManager.GetActiveScene().name == PrologueScene) return "Not during the prologue.";
            if (StartedInScene) return "Saving is off: this game was started straight from a scene in the editor, not from the title screen.";
            if (Desert.VillageSiege.Active || Desert.Chapter2Story.FinaleRunning || (Flags.Has(Desert.Chapter2Story.ChapterDone) && !Flags.Has("chapter3_started"))) return "Not now — Sunwell is falling!";
            if (Voyage.VoyageAttack.Running) return "Not now — they're coming over the side!";
            if (Homestead.WolvesAtDusk.InProgress) return "Not now — the wolves are at the horse!";
            if (City.DuelController.Active) return "Not during a duel.";
            if (City.CityChase.Active) return "Not now — the whole city is after you!";
            if (Flags.Has(City.RulersDay.CaughtFlag) && !Flags.Has(Pit.PitStory.Started)) return "The chapter is over — your game was saved at its end.";
            if (Flags.Has(Wildwood.WildwoodStory.Done) && !Flags.Has(Mountain.GreyspineStory.Started)) return "The chapter is over — your game was saved at its end.";
            if (Flags.Has(Mountain.GreyspineStory.Done) && !Flags.Has(Homecoming.HomecomingStory.Started)) return "The chapter is over — your game was saved at its end.";
            if (Flags.Has(Homecoming.HomecomingStory.Done) && !Flags.Has(Canopy.CanopyStory.Started)) return "The chapter is over — your game was saved at its end.";
            if (Flags.Has(Canopy.CanopyStory.Done) && !Flags.Has(Assault.AssaultStory.Started)) return "The chapter is over — your game was saved at its end.";
            if (Flags.Has(Assault.AssaultStory.Done) && !Flags.Has(Throne.ThroneStory.Started)) return "The chapter is over — your game was saved at its end.";
            { var end = Throne.GameEnd.SaveBlockedReason(Flags.ToList()); if (end != null) return end; }   // Chapter XII: the story is over
            if (Homecoming.AshvaleAssault.InProgress || Homecoming.HerFight.InProgress) return "Not now — the army is in the streets!";
            if (Flags.Has(Pit.PitStory.Done) && !Flags.Has(Wildwood.WildwoodStory.Started)) return "The chapter is over — your game was saved at its end.";
            if (Ghost.BuddyLife.DeathPending) return "Not now.";
            if (Assault.PartyControl.Lent) return "Not during the assault. The game saves after each part of it.";
            if (Pit.PitManager.Current != null && Pit.PitManager.Current.Aboard) return "Not while riding the platform.";
            if (!hero.IsAlive || handlingDeath) return "You can't save while dead.";
            if (IsTraveling || (DungeonManager.Current != null && DungeonManager.Current.IsLoading)) return "You can't save while travelling.";
            if (hero.TryGetComponent(out HeroSurvival sv) && sv.IsUnconscious) return "You can't save while unconscious.";
            if (hero.TryGetComponent(out HeroRest rest) && rest.IsBusy) return "You can't save right now.";
            return null;
        }

        /// <summary>Write the single save slot (Esc menu, after sleeping, on quit).</summary>
        public bool SaveGame()
        {
            if (SaveBlockedReason() != null) return false;
            var data = CaptureState();
            if (DungeonManager.Current != null && dungeonEntry != null) data.dungeonEntryJson = SaveSystem.ToJson(dungeonEntry);
            if (villageExit != null) { data.villageExitJson = SaveSystem.ToJson(villageExit); data.villageExitAtCamp = villageExitAtCamp; }
            if (greyspineHome != null) data.greyspineHomeJson = SaveSystem.ToJson(greyspineHome);
            return SaveSystem.Write(data);
        }

        /// <summary>Chapter V's end: write the slot past <see cref="SaveBlockedReason"/> (which turns every other save
        /// away from here on). Never in the gallery, the test scenes or a game started from a scene.</summary>
        public bool SaveAtChapterEnd()
        {
            if (Hero.Current == null || Cinematics.CutsceneGallery.Testing || StartedInScene) return false;
            return SaveSystem.Write(CaptureState());
        }

        /// <summary>A story checkpoint (Chapter VI's depth stages): the slot written where he stands; dying loads it.
        /// Never in the gallery, the test scenes or a game started from a scene.</summary>
        public bool SaveCheckpoint()
        {
            if (Hero.Current == null || !Hero.Current.IsAlive || Cinematics.CutsceneGallery.Testing || StartedInScene) return false;
            if (Pit.PitManager.Current != null && Pit.PitManager.Current.Aboard) return false;
            var data = CaptureState();
            if (greyspineHome != null) data.greyspineHomeJson = SaveSystem.ToJson(greyspineHome);   // (a death after loading this still goes back to Emberfall)
            return SaveSystem.Write(data);
        }

        /// <summary>Replace the current game with the save file. False if there is no readable save.</summary>
        public bool LoadGame()
        {
            var data = SaveSystem.Read();
            if (data == null || IsTraveling) return false;
            StopAllCoroutines();
            IsTraveling = false;
            handlingDeath = false;
            Clock.SetTotalMinutes(data.clockMinutes);
            Statistics.FromData(data.statistics);
            if (data.worldSeed != 0) WorldSeed = data.worldSeed;
            if (!string.IsNullOrEmpty(data.heroName)) HeroName = data.heroName;
            Flags.Restore(data.flags);
            RestoreEpithet(data.heroEpithet);
            SetHeroLook(data.heroLook);   // 0 in an old save: the hero as he always was
            RestoreQuests(data);
            shops.Clear();
            Services.TryGet(out GameDatabase shopDb);
            if (data.shops != null)
                foreach (var sd in data.shops)
                {
                    var items = new List<ItemInstance>();
                    foreach (var d in sd.items) { if (GameStateMapper.Retired.ContainsKey(d.id)) continue; var it = GameStateMapper.FromData(d, shopDb); if (it != null) items.Add(it); }   // (a retired item off the shelf, not turned into another)
                    var st = new ShopState(sd.id, sd.stockDay);
                    st.Restore(sd.stockDay, items);
                    st.StockVersion = sd.stockVersion;
                    shops[sd.id] = st;
                }
            WorldStash.Apply(data);
            Dungeon = GameStateMapper.RestoreDungeon(data.dungeon);
            Hold = GameStateMapper.RestoreDungeon(data.hold);
            MineChart = GameStateMapper.RestoreDungeon(data.mineChart);
            Expeditions.Clear();
            if (data.expeditionIds != null && data.expeditions != null)
                for (int i = 0; i < data.expeditionIds.Count && i < data.expeditions.Count; i++)
                {
                    var ex = GameStateMapper.RestoreDungeon(data.expeditions[i]);
                    if (ex != null && !string.IsNullOrEmpty(data.expeditionIds[i])) Expeditions[data.expeditionIds[i]] = ex;
                }
            dungeonEntry = string.IsNullOrEmpty(data.dungeonEntryJson) ? null : SaveSystem.FromJson(data.dungeonEntryJson);
            villageExit = string.IsNullOrEmpty(data.villageExitJson) ? null : SaveSystem.FromJson(data.villageExitJson);
            villageExitAtCamp = villageExit != null && data.villageExitAtCamp;
            greyspineHome = string.IsNullOrEmpty(data.greyspineHomeJson) ? null : SaveSystem.FromJson(data.greyspineHomeJson);
            Camp = data.hasCamp ? new Vector3(data.campX, data.campY, data.campZ) : (Vector3?)null;
            PitState = data.pit != null && data.pit.started ? data.pit : null;
            Wildwood.SearchDirector.PendingHunt = data.wildHunt != null && data.wildHunt.region > 0 ? data.wildHunt : null;
            ApplyHeroState(data);
            ApplyChapterRules();
            Statistics.StartChapter(CurrentChapter(), Clock.Day, true);   // a save from before chapters were recorded: its chapter counts from here
            HandInSelfHandIns();
            Platform.Achievements.Sync(Flags, Hero.Current != null ? Hero.Current.Stats.Level : 1);
            LoadPosition = new Vector3(data.posX, data.posY, data.posZ);
            LoadYaw = data.yaw;
            LoadFloor = Mathf.Max(1, data.floor);
            Travel(string.IsNullOrEmpty(data.scene) ? TownScene : data.scene, ArriveLoad);
            return true;
        }

        /// <summary>On load: flag objectives whose flag is already set are counted, then a no-one-to-report-to quest that
        /// sits complete (Chapter IV's, before they handed themselves in) is handed in, rewards and all — once, since it
        /// is then turned in.</summary>
        void HandInSelfHandIns()
        {
            // a Flag objective whose flag was set without telling the quest (Chapter IV's "Bring Ezra Up" before
            // 2026-10-27) counts now
            var already = new List<string>();
            foreach (var q in Quests.All)
            {
                if (q.Def == null || q.State != QuestState.Active || q.Def.objectives == null) continue;
                foreach (var o in q.Def.objectives) if (o.kind == ObjectiveKind.Flag && !string.IsNullOrEmpty(o.key) && Flags.Has(o.key)) already.Add(o.key);
            }
            foreach (var key in already) Quests.OnKeyEvent(ObjectiveKind.Flag, key);   // (after the loop: a hand-in may start the next quest)
            var hero = Hero.Current;
            if (hero == null || !hero.TryGetComponent(out HeroQuests hq)) return;
            foreach (var id in QuestFlow.SelfHandIn) if (Quests.StateOf(id) == QuestState.Complete) hq.TurnIn(id);
        }

        void RestoreQuests(SaveData data)
        {
            Services.TryGet(out GameDatabase db);
            Quests.Restore(data.questIds, data.questStates, data.questCounts, data.rankPoints, id => db != null ? db.FindQuest(id) : null);
            Quests.PendingRankPoints = data.pendingRankPoints;
            MigrateStory();
        }

        public const string TempleBossV2 = "temple_boss_v2", CanyonRopeFlag = "canyon_rope_tied";

        /// <summary>
        /// Older saves meet the new content once: a Mummy Priest killed before batch 17 waits in his new hall again
        /// (he drops the canyon rope; his quest isn't paid twice), and anyone who already went down into the canyon
        /// keeps the way open without the rope.
        /// </summary>
        void MigrateStory()
        {
            if (!Flags.Has(TempleBossV2))
            {
                if (Flags.Has("temple_cleared")) Flags.Set("temple_cleared", false);
                Flags.Set(TempleBossV2, true);
            }
            if (!Flags.Has(CanyonRopeFlag) && (Flags.Has("canyon_cleared") || Quests.StateOf("q_ch2_giant_snake") >= QuestState.Active))
                Flags.Set(CanyonRopeFlag, true);
        }

        void ApplyHeroState(SaveData data)
        {
            Services.TryGet(out GameDatabase db);
            Assault.PartyControl.Forget();   // the save is the hero's own state
            GameStateMapper.ApplyHero(data, Hero.Current, db);
        }

        /// <summary>
        /// Spawns the persistent rig once, after the first scene loaded. Scenes that bring their own hero
        /// (the old Sandbox test arena) are left alone.
        /// </summary>
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Bootstrap()
        {
            if (Current != null || FindAnyObjectByType<Hero>() != null) return;
            if (SceneManager.GetActiveScene().name == TitleScene) return;   // the title screen creates the rig itself
            if (SceneManager.GetActiveScene().name == "ModelViewer") return;   // the editor's Model Viewer: no game, just the models
            // Play pressed in a game scene (Town, Coast, a test level...): a throwaway new game. It must never
            // autosave over the real save slot.
            StartedInScene = true;
            SceneManager.sceneLoaded -= BackToTitle;
            SceneManager.sceneLoaded += BackToTitle;
            var prefab = Resources.Load<GameObject>("GameRoot");
            if (prefab == null) { Debug.LogWarning("[GameSession] Resources/GameRoot prefab not found."); return; }
            Instantiate(prefab).name = "GameRoot";
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { Current = null; StartedInScene = false; }

        /// <summary>The rig was spawned by <see cref="Bootstrap"/> because Play started in a game scene rather than
        /// the title screen (editor testing). Such a session never writes the save slot.</summary>
        public static bool StartedInScene { get; private set; }

        /// <summary>Quitting to the title screen ends the throwaway game: a game started from there saves normally.</summary>
        static void BackToTitle(Scene scene, LoadSceneMode mode) { if (scene.name == TitleScene) StartedInScene = false; }
    }
}
