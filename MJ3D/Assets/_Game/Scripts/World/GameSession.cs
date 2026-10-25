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
    public class GameSession : MonoBehaviour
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
        /// <summary>Chapter IV: the galleon's hold, kept between visits (a cleared deck stays cleared).</summary>
        public DungeonState Hold { get; set; }
        /// <summary>Where the hero should appear in the scene being loaded (null = scene default).</summary>
        public string ArrivalId { get; private set; }
        /// <summary>The arrival id of the most recent scene entry (kept after <see cref="Arrived"/>).</summary>
        public string LastArrivalId { get; private set; }
        public bool IsTraveling { get; private set; }
        /// <summary>The name the player gave the hero (New Game).</summary>
        public string HeroName { get; set; } = "Adventurer";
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
            if (itemId != null && itemId.Contains("*"))
            {
                int n = 0;   // a pattern ("item_fish_*_raw"): any matching item in the bag
                for (int i = 0; i < inv.Bag.Capacity; i++) { var it = inv.Bag[i]; if (it != null && ItemDefinition.IdMatches(itemId, it.Definition.id)) n += it.Count; }
                return n;
            }
            var def = db.FindItem(itemId);
            return def != null ? inv.Bag.CountOf(def) : 0;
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
        /// <summary>The hero as they were when they last walked into the dungeon (null in town).</summary>
        public bool HasDungeonEntrySnapshot => dungeonEntry != null;

        SaveData dungeonEntry;
        SaveData villageExit;
        /// <summary>Chapter III: everything as it was when tonight's dusk began. Dying before dawn puts it all back.</summary>
        SaveData duskSnapshot;
        public bool HasDuskSnapshot => duskSnapshot != null;
        public void TakeDuskSnapshot() { if (Hero.Current != null && Hero.Current.IsAlive && !handlingDeath) duskSnapshot = CaptureState(); }
        public void ClearDuskSnapshot() => duskSnapshot = null;

        /// <summary>
        /// A story checkpoint in Saltreach (the keeper sets off home): if the hero or the one being escorted dies,
        /// everything goes back to this moment and the hero stands where they stood. Wins over the dusk snapshot.
        /// </summary>
        SaveData coastCheckpoint;
        public bool HasCoastCheckpoint => coastCheckpoint != null;
        public void TakeCoastCheckpoint() { if (Hero.Current != null && Hero.Current.IsAlive && !handlingDeath) coastCheckpoint = CaptureState(); }
        public void ClearCoastCheckpoint() => coastCheckpoint = null;

        /// <summary>Back to the coast checkpoint (or, without one, to the start of this dusk). False if there is neither.</summary>
        public bool RewindCoast(string why)
        {
            var snap = coastCheckpoint ?? duskSnapshot;
            if (snap == null) return false;
            Flags.Restore(snap.flags);
            RestoreQuests(snap);
            ApplyHeroState(snap);
            Clock.SetTotalMinutes(snap.clockMinutes);
            if (coastCheckpoint != null)
            {
                LoadPosition = new Vector3(snap.posX, snap.posY, snap.posZ);
                LoadYaw = snap.yaw;
                RewindReason = why;
                Travel(string.IsNullOrEmpty(snap.scene) ? CoastScene : snap.scene, ArriveLoad);   // Saltreach, or the ship at sea
            }
            else { RewindReason = why; Travel(CoastScene, ArriveCoastRespawn); }
            return true;
        }

        /// <summary>Shown once after a rewind (what went wrong).</summary>
        public string RewindReason { get; set; }
        bool handlingDeath;

        /// <summary>
        /// Chapter II: remember the hero exactly as they leave Sunwell. Dying anywhere outside (dunes, temple,
        /// canyon) puts everything back to this moment and wakes them in the village. Null while inside.
        /// </summary>
        public void MarkLeftVillage() { if (Hero.Current != null && Hero.Current.IsAlive) { villageExit = CaptureState(); villageExitAtCamp = false; } }
        public void MarkInVillage() { villageExit = null; villageExitAtCamp = false; }
        /// <summary>Slept in the camp tent: dying out in the desert now returns here (as you were after the night).</summary>
        public void MarkCampCheckpoint() { if (SceneManager.GetActiveScene().name == CoastScene) return; if (Hero.Current != null && Hero.Current.IsAlive && HasCamp) { villageExitAtCamp = true; villageExit = CaptureState(); } }
        bool villageExitAtCamp;

        /// <summary>Chapter II camp tent (saved). Null = not pitched.</summary>
        public Vector3? Camp { get; private set; }
        public bool HasCamp => Camp.HasValue;
        public void SetCamp(Vector3 at) => Camp = at;
        public void ClearCamp() { Camp = null; if (villageExitAtCamp) { villageExit = null; villageExitAtCamp = false; } }
        /// <summary>Where the hero wakes after a camp respawn.</summary>
        public Vector3 RespawnPosition { get; private set; }
        public bool HasVillageExitSnapshot => villageExit != null;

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

        void Update()
        {
            PublishNewDays(Clock.Tick(Time.deltaTime));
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
        }

        void OnDisable()
        {
            EventBus.Unsubscribe<PlayerDiedEvent>(OnPlayerDied);
            EventBus.Unsubscribe<EnemyKilledEvent>(OnEnemyKilled);
            Items.Inventory.GoldAdded -= OnGoldAdded;
        }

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

        /// <summary>New game from the title screen: name the hero and walk out in front of the guild.</summary>
        public void BeginNewGame(string heroName)
        {
            HeroName = string.IsNullOrEmpty(heroName) ? "Adventurer" : heroName;
            WorldStash.Clear();
            villageExit = null; villageExitAtCamp = false; Camp = null;
            Flags.Set(TempleBossV2, true);   // a new game only ever knows the new temple
            Cinematics.Romance.Choose(Flags, WorldSeed != 0 ? WorldSeed : System.Environment.TickCount);
            if (Application.CanStreamedLevelBeLoaded(HomesteadScene)) { BeginChapter0(); return; }
            Travel(TownScene, ArriveNewGame);
        }

        /// <summary>Chapter 0 (the tutorial): a weaker hero — every attribute at 1 with the points to raise them all to 5,
        /// no spells yet (the cellar's books teach them) — on his homestead in the forest. He leaves for Ashvale exactly as
        /// Chapter I used to start him.</summary>
        public void BeginChapter0()
        {
            Flags.Set("chapter0_started", true);
            var hero = Hero.Current;
            if (hero != null)
            {
                var st = hero.Stats;
                var attrs = st.CopyBaseAttributes();
                int points = 0;
                for (int i = 0; i < attrs.Length; i++) { points += Mathf.RoundToInt(attrs[i]) - Chapter0StartAttribute; attrs[i] = Chapter0StartAttribute; }
                st.SetState(st.Level, st.Xp, Mathf.Max(0, points), attrs);
                st.AttributeCap = Chapter0AttributeCap;
                var caster = hero.GetComponent<Skills.SkillCaster>();
                if (caster != null) caster.ForgetAll();
                hero.Damageable.Health.Fill(); hero.Mana.Fill(); hero.Stamina.Fill();
            }
            Travel(HomesteadScene, ArriveChapter0);
        }

        /// <summary>Chapter 0 is over: the cart has left the homestead and Chapter I opens as it always did (the newcomer on the cart).</summary>
        public void BeginChapter1()
        {
            Flags.Set("chapter0_done", true);
            var hero = Hero.Current;
            if (hero != null) hero.Stats.AttributeCap = 0;
            Quests.RemoveWhere(id => id.StartsWith("q_ch0"));
            Travel(TownScene, ArriveNewGame);
        }

        /// <summary>The attribute cap follows the chapter (a loaded Chapter 0 save keeps it; anything later has none).</summary>
        public void ApplyChapterRules()
        {
            var hero = Hero.Current;
            if (hero != null) hero.Stats.AttributeCap = Flags.Has("chapter0_started") && !Flags.Has("chapter0_done") ? Chapter0AttributeCap : 0;
        }

        /// <summary>After the teleport incident: the hero wakes near a desert village far from home (Chapter II).</summary>
        public void BeginChapter2()
        {
            Flags.Set("chapter2_started", true);
            // a new chapter starts with a clean quest log: everything from Ashvale is behind you
            Quests.RemoveWhere(id => !id.StartsWith("q_ch2") && !id.StartsWith("q_ch3"));
            Travel(DesertScene, ArriveChapter2);
        }

        /// <summary>The crossing is over: the hero comes over the last dune above Saltreach (Chapter III).</summary>
        public void BeginChapter3()
        {
            Flags.Set("chapter3_started", true);
            Quests.RemoveWhere(id => !id.StartsWith("q_ch3"));
            if (HasCamp) Desert.CampTent.PackUp();   // the kit back in the bag: in Saltreach it goes up in the town hall
            if (Hero.Current != null && Hero.Current.TryGetComponent(out Survival.HeroDesertNeeds dn)) dn.Restore(0f, Mathf.Max(dn.Water, 0.6f));
            villageExit = null; villageExitAtCamp = false;
            Travel(CoastScene, ArriveChapter3);
        }

        /// <summary>Chapter IV: the morning after the Kittiwake went down, aboard the ghost galleon.</summary>
        public void BeginChapter4()
        {
            Flags.Set("chapter4_started", true);
            Quests.RemoveWhere(id => !id.StartsWith("q_ch4"));
            ClearCoastCheckpoint();
            // the night goes by in the fog: wake at eight the next morning
            double day0 = System.Math.Floor(Clock.TotalMinutes / Survival.GameClock.MinutesPerDay);
            Clock.SetTotalMinutes((day0 + 1) * Survival.GameClock.MinutesPerDay + 8.0 * 60.0);
            villageExit = null; villageExitAtCamp = false;
            Travel(GhostShipScene, ArriveChapter4);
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
            SceneManager.LoadScene(TitleScene);
            Destroy(gameObject);
        }

        // ---------------- saving and loading ----------------

        public SaveData CaptureState()
        {
            var data = GameStateMapper.Capture(Hero.Current, Clock, Dungeon, Statistics);
            data.hold = GameStateMapper.CaptureDungeon(Hold);
            data.worldSeed = WorldSeed;
            data.heroName = HeroName;
            data.flags = Flags.ToList();
            Quests.Capture(data.questIds, data.questStates, data.questCounts, out data.rankPoints);
            data.pendingRankPoints = Quests.PendingRankPoints;
            foreach (var s in shops.Values)
            {
                var sd = new ShopData { id = s.ShopId, stockDay = s.StockDay };
                foreach (var it in s.Items) sd.items.Add(GameStateMapper.ToData(it));
                data.shops.Add(sd);
            }
            WorldStash.Capture(data);
            data.hasCamp = Camp.HasValue;
            if (Camp.HasValue) { data.campX = Camp.Value.x; data.campY = Camp.Value.y; data.campZ = Camp.Value.z; }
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
            if (StartedInScene) return "Saving is off: this game was started straight from a scene in the editor, not from the title screen.";
            if (Desert.VillageSiege.Active || Desert.Chapter2Story.FinaleRunning || (Flags.Has(Desert.Chapter2Story.ChapterDone) && !Flags.Has("chapter3_started"))) return "Not now — Sunwell is falling!";
            if (Voyage.VoyageAttack.Running) return "Not now — they're coming over the side!";
            if (Ghost.BuddyLife.DeathPending) return "Not now.";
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
            RestoreQuests(data);
            shops.Clear();
            Services.TryGet(out GameDatabase shopDb);
            if (data.shops != null)
                foreach (var sd in data.shops)
                {
                    var items = new List<ItemInstance>();
                    foreach (var d in sd.items) { var it = GameStateMapper.FromData(d, shopDb); if (it != null) items.Add(it); }
                    var st = new ShopState(sd.id, sd.stockDay);
                    st.Restore(sd.stockDay, items);
                    shops[sd.id] = st;
                }
            WorldStash.Apply(data);
            Dungeon = GameStateMapper.RestoreDungeon(data.dungeon);
            Hold = GameStateMapper.RestoreDungeon(data.hold);
            dungeonEntry = string.IsNullOrEmpty(data.dungeonEntryJson) ? null : SaveSystem.FromJson(data.dungeonEntryJson);
            villageExit = string.IsNullOrEmpty(data.villageExitJson) ? null : SaveSystem.FromJson(data.villageExitJson);
            villageExitAtCamp = villageExit != null && data.villageExitAtCamp;
            Camp = data.hasCamp ? new Vector3(data.campX, data.campY, data.campZ) : (Vector3?)null;
            ApplyHeroState(data);
            ApplyChapterRules();
            LoadPosition = new Vector3(data.posX, data.posY, data.posZ);
            LoadYaw = data.yaw;
            LoadFloor = Mathf.Max(1, data.floor);
            Travel(string.IsNullOrEmpty(data.scene) ? TownScene : data.scene, ArriveLoad);
            return true;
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
            GameStateMapper.ApplyHero(data, Hero.Current, db);
        }

        // ---------------- death ----------------

        void OnPlayerDied(PlayerDiedEvent e)
        {
            Statistics.Deaths++;
            RecordDeathInSave();
            if (!handlingDeath) StartCoroutine(AfterDeath());
        }

        /// <summary>
        /// Every death counts, wherever it happens (a boss fight, a test of nerve at sea, a rewind to a checkpoint):
        /// the count is written straight into the save file, so neither a reload nor a fight that can't be saved
        /// mid-way loses it. Only the death count changes in the file — nothing else of the save is touched.
        /// </summary>
        void RecordDeathInSave()
        {
            if (Cinematics.CutsceneGallery.Testing || StartedInScene || !SaveSystem.Exists()) return;
            var data = SaveSystem.Read();
            if (data == null || data.statistics == null || data.statistics.deaths >= Statistics.Deaths) return;
            data.statistics.deaths = Statistics.Deaths;
            SaveSystem.Write(data);
        }

        /// <summary>
        /// Died in the dungeon: back to the moment you entered it (XP, loot, gold, used potions, floor
        /// progress all revert; time and statistics keep going) and wake up at the cave in town.
        /// Chapter II, died outside Sunwell: back to the moment you left the village, waking in Sunwell.
        /// Died elsewhere: load the last save, or (no save yet) wake at the guild.
        /// </summary>
        IEnumerator AfterDeath()
        {
            handlingDeath = true;
            yield return new WaitForSeconds(deathScreenSeconds);
            handlingDeath = false;
            refreshAfterDeath = true;   // however it comes back, you wake half-fed, half-rested, healed
            var hero = Hero.Current;
            if (hero == null || hero.IsAlive) yield break;

            if (Desert.SandwormFight.HandleDeath()) yield break;   // the Chapter II opening fight just restarts
            if (Desert.VillageSiege.HandleDeath()) yield break;    // the stand at Sunwell restarts too
            if (Cinematics.BossTest.HandleDeath()) yield break;    // a boss test scene: just back on your feet

            // Chapter IV: died in the hold — back to the moment you went down the black stairs, waking at the top of them
            if (SceneManager.GetActiveScene().name == HoldScene && dungeonEntry != null)
            {
                var snap = dungeonEntry;
                dungeonEntry = null;
                Flags.Restore(snap.flags);
                RestoreQuests(snap);
                ApplyHeroState(snap);
                Hold = GameStateMapper.RestoreDungeon(snap.hold);   // the hold as it was when you went down
                RewindReason = "You wake at the top of the black stairs, gasping, as if you'd never gone down.";
                Travel(GhostShipScene, ArriveFromHold);
                yield break;
            }
            if (DungeonManager.Current != null && dungeonEntry != null)
            {
                var snap = dungeonEntry;
                dungeonEntry = null;
                Dungeon = snap.dungeon.exists ? GameStateMapper.RestoreDungeon(snap.dungeon) : (Dungeon != null ? Dungeon.Fresh() : null);
                Flags.Restore(snap.flags);
                RestoreQuests(snap);
                ApplyHeroState(snap);
                Travel(TownScene, ArriveFromDungeon);
                yield break;
            }
            // Chapter II: died out in the Sunscar (dunes, temple, canyon) — wake in Sunwell, as you were when you left it
            if (villageExit != null)   // only ever set in Chapter II, by leaving Sunwell
            {
                var snap = villageExit;
                bool atCamp = villageExitAtCamp && snap.hasCamp;
                if (!atCamp) villageExit = null;   // the tent stays a checkpoint until you sleep elsewhere or pack it up
                villageExitAtCamp = atCamp;
                if (snap.dungeon != null && snap.dungeon.exists) Dungeon = GameStateMapper.RestoreDungeon(snap.dungeon);
                Flags.Restore(snap.flags);
                RestoreQuests(snap);
                ApplyHeroState(snap);
                Camp = snap.hasCamp ? new Vector3(snap.campX, snap.campY, snap.campZ) : (Vector3?)null;
                RespawnPosition = new Vector3(snap.posX, snap.posY, snap.posZ);
                Travel(DesertScene, atCamp ? ArriveCampRespawn : ArriveVillageRespawn);
                yield break;
            }
            // Chapter III: died in the night in Saltreach — back to the start of this dusk, waking by the fountain
            string here = SceneManager.GetActiveScene().name;
            if ((here == CoastScene || here == VoyageScene) && coastCheckpoint != null && RewindCoast(here == VoyageScene ? "Again. Hold the deck." : "You fall... and wake where it began.")) yield break;
            if (SceneManager.GetActiveScene().name == CoastScene && duskSnapshot != null)
            {
                var snap = duskSnapshot;
                Flags.Restore(snap.flags);
                RestoreQuests(snap);
                ApplyHeroState(snap);
                Clock.SetTotalMinutes(snap.clockMinutes);
                Travel(CoastScene, ArriveCoastRespawn);
                yield break;
            }
            if (LoadGame()) yield break;

            // Nothing to go back to (test scenes, or starving before the first save).
            var dm = DungeonManager.Current;
            var spawn = SpawnPoint.Find(ArriveNewGame);
            hero.Revive(dm != null ? dm.RespawnPosition : spawn != null ? spawn.transform.position : hero.transform.position);
            WakeAfterDeath();
        }

        bool refreshAfterDeath;
        /// <summary>Waking from a death (back at the last save or checkpoint): full health and mana, and food,
        /// energy and water all at half, whatever they were when that save was made.</summary>
        void WakeAfterDeath()
        {
            refreshAfterDeath = false;
            var hero = Hero.Current;
            if (hero == null) return;
            if (hero.TryGetComponent(out Survival.HeroSurvival sv)) sv.Restore(DeathNeeds, 1f - DeathNeeds);
            if (hero.TryGetComponent(out Survival.HeroDesertNeeds dn)) dn.Restore(dn.BodyTemp, DeathNeeds);
            hero.Damageable.Health.Fill();
            hero.Mana.Fill();
            hero.Stamina.Fill();
        }
        public const float DeathNeeds = 0.5f;

        /// <summary>
        /// Spawns the persistent rig once, after the first scene loaded. Scenes that bring their own hero
        /// (the old Sandbox test arena) are left alone.
        /// </summary>
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Bootstrap()
        {
            if (Current != null || FindAnyObjectByType<Hero>() != null) return;
            if (SceneManager.GetActiveScene().name == TitleScene) return;   // the title screen creates the rig itself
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
