using System.Collections;
using System.Collections.Generic;
using Ashvale.AI;
using Ashvale.Core;
using Ashvale.Interaction;
using Ashvale.Items;
using Ashvale.Level;
using Ashvale.Player;
using Ashvale.World;
using UnityEngine;

namespace Ashvale.Dungeon
{
    /// <summary>
    /// Runs Mossfang Hollow: generates a floor from the master seed, builds its geometry and NavMesh,
    /// spawns stairs, chests, the safe zone and the enemies still alive according to the floor's diff,
    /// and moves the hero between floors. Only one floor exists in the scene at a time.
    /// </summary>
    public partial class DungeonManager : MonoBehaviour
    {
        [SerializeField] DungeonConfig config;
        [SerializeField] EnemyAI enemyPrefab;
        [Header("Floor 5")]
        [SerializeField] EnemyDefinition spiderQueen;
        [SerializeField] EnemyDefinition spiderling;
        [Tooltip("Parent for floor geometry; needs NavMeshSurface + NavMeshBuilder (build on awake off).")]
        [SerializeField] NavMeshBuilder floorRoot;
        [SerializeField, Range(1, 4)] int startFloor = 1;
        [Tooltip("0 = new random dungeon each play. Any other value always gives the same dungeon (testing).")]
        [SerializeField] int fixedSeed;

        public enum TrapStyle { Hollow, Temple, Canyon, Ship }
        [Header("Expeditions (Chapter II temple / canyon)")]
        [Tooltip("hollow = Mossfang Hollow (saved state, floor 5 boss arena). Anything else is an expedition dungeon generated from the world seed.")]
        public string dungeonId = "hollow";
        public string regionName = "Mossfang Hollow";
        [Range(1, 5)] public int floorCount = 5;
        public string exitScene = "Town";
        public string exitArrival = "dungeon_path";
        [Tooltip("Expedition boss waiting where the last floor's stairs would be.")]
        public EnemyDefinition finalBoss;
        [Tooltip("A mini-boss guarding the stairs down on one floor (temple: the Tomb Warden). Stays dead once killed.")]
        public EnemyDefinition miniBoss;
        [Range(1, 5)] public int miniBossFloor = 2;
        [Tooltip("Body temperature the place pushes toward (+ warm temple, - cold canyon).")]
        [Range(-1f, 1f)] public float ambientTemperature;
        [Tooltip("Doors open with levers / pressure plates somewhere on the floor instead of keys.")]
        public bool leverDoors;
        public TrapStyle trapStyle = TrapStyle.Hollow;
        [Tooltip("Quest started on the first visit and handed in when the boss falls.")]
        public string expeditionQuest;
        [Tooltip("Expedition climate: heat or cold and thirst (temple, canyon). Off = plain city weather (the catacombs).")]
        public bool climate = true;
        [Tooltip("Expedition arrival: the line under the region's name and the advice after it (empty = the climate's own).")]
        public string arrivalPrompt, arrivalLine;
        [Tooltip("The quest is a guild job (Chapter V): taken and paid at the job board, so the expedition neither starts nor hands it in — the boss's fall only completes it.")]
        public bool guildJob;
        [Tooltip("Placed in a dead-end chamber of the last floor, away from the boss (the catacombs' hidden shrine).")]
        public GameObject lastFloorFind;
        [Tooltip("Expedition dressing placed against chamber walls instead of the cave kit (statues, urns, rocks).")]
        public GameObject[] styleDecor;
        [Range(0.3f, 4f)] public float styleDecorScale = 1.4f;
        [Tooltip("Canyon: dark water puddles on the floor.")]
        public Material puddleMaterial;
        public Color styleLight = new Color(1f, 0.7f, 0.4f);
        [Header("Chapter IV: the galleon's hold")]
        [Tooltip("Materials for the hold's ribs, lanterns and clutter (set = this is the ship hold).")]
        public ShipHoldLook holdLook;
        public bool IsHold => dungeonId == "hold";

        /// <summary>A generated floor's layout (the same every time for this game). The mine has five different levels;
        /// the others reuse the 4th layout below it.</summary>
        public FloorLayout GeneratedLayout(int floor) =>
            IsMine ? MineFloors.Build(config, State.MasterSeed, floor, true)   // the old mine's levels are drawn by hand
            : CaveGenerator.Generate(config, State.MasterSeed, Mathf.Min(floor, DungeonConfig.GeneratedFloors), State.SafeZoneFloors.Contains(floor) || !IsHollow);

        public bool IsHollow => dungeonId == "hollow";
        /// <summary>Chapter VIII's old mine (five levels of its own; the miner's chart draws itself as you walk).</summary>
        public bool IsMine => dungeonId == "mine";
        /// <summary>Game days for the old mine's dead to be all back.</summary>
        public const int MineRegrowDays = 3;
        static int Today => GameSession.Current != null ? GameSession.Current.Clock.Day : 0;
        public int LastFloor => IsHollow ? BossFloorNumber : floorCount;
        public string BossClearedFlag => dungeonId + "_cleared";

        public static DungeonManager Current { get; private set; }
        public DungeonConfig Config => config;
        public DungeonState State { get; private set; }
        public int CurrentFloor { get; private set; }
        public FloorLayout Layout { get; private set; }
        public bool IsLoading { get; private set; }
        /// <summary>Where the placeholder death screen revives the hero (next to this floor's up stairs).</summary>
        public Vector3 RespawnPosition => Layout != null ? Layout.CellToWorld(StandCell(true)) : transform.position;

        /// <summary>The wall height this floor was built with (the stairways scale to it).</summary>
        public float FloorWallHeight { get; private set; } = 2.2f;

        /// <summary>Where you arrive by the stairs up / down: in front of the stairway in the wall, or beside loose stairs.</summary>
        Vector2Int StandCell(bool up) => up ? (Layout.HasUpNiche ? Layout.upLanding : ArrivalCell(Layout.stairsUp))
                                            : (Layout.HasDownNiche ? Layout.downLanding : ArrivalCell(Layout.stairsDown));
        public float ClearedPercent => State != null && CurrentFloor > 0 ? State.ClearedPercent(CurrentFloor) : 0f;

        Transform propsRoot, enemiesRoot, staging;
        SpiderQueen queen;
        bool arenaSealed;
        public const int BossFloorNumber = BossFloor.Floor;
        public bool IsBossFloor => IsHollow && CurrentFloor == BossFloorNumber;
        readonly List<GameObject> spawned = new List<GameObject>();

        void Awake()
        {
            Current = this;
            var st = new GameObject("Spawn Staging");
            st.SetActive(false);
            staging = st.transform;
            staging.SetParent(transform, false);
        }

        bool regionPromptShown;

        void OnDestroy()
        {
            // left within a moment of arriving: the coroutine that hides the region name died with us
            if (regionPromptShown) UI.ScreenPrompt.Hide();
            EnemyAI.GlobalDamageMultiplier = 1f;
            if (!IsHollow && !IsHold) Survival.HeroDesertNeeds.OverrideAmbient = null;
            if (IsHollow && Ninth) Survival.HeroDesertNeeds.ThirstOnly = false;
            if (IsHold)
            {
                Survival.HeroSanity.LeaveZone(); Survival.HeroDesertNeeds.ThirstOnly = false;
                EventBus.Unsubscribe<ItemPickedUpEvent>(OnHoldPickup);
                if (EnemyAI.LootRolled == (System.Action<EnemyAI, Corpse>)OnHoldLoot) EnemyAI.LootRolled = null;
            }
            if (Current == this) Current = null;
        }

        IEnumerator Start()
        {
            yield return null;   // let the hero rig and UI finish their Start
            int seed = fixedSeed != 0 ? fixedSeed : System.Environment.TickCount;   // only the master seed is random
            var session = GameSession.Current;
            // The dungeon lives in the session so it stays the same between visits from town.
            bool loading = session != null && session.ArrivalId == GameSession.ArriveLoad;
            bool fromTown = session != null && session.ArrivalId == GameSession.ArriveDungeonTop;
            bool lostState = false;   // a save from before expeditions kept their state: its spot may be behind a gate now shut
            if (IsHollow) State = session != null ? session.GetOrCreateDungeon(seed, config.safeZoneCount) : new DungeonState(seed, config.safeZoneCount);
            if (IsHollow && Ninth && session != null)
            {
                State = NinthState(session);
                Survival.HeroDesertNeeds.ThirstOnly = true;   // Chapter IX keeps food and water down here as in the town above (the user, 2026-11-26)
            }
            else
            {
                // expeditions: generated once per new game from the world seed, always the same layout afterwards
                int ws = session != null && session.WorldSeed != 0 ? session.WorldSeed : seed;
                int es = ws ^ StableHash.Fnv1a("expedition:" + dungeonId);
                if (IsHold && session != null)
                {
                    // the galleon's hold keeps what you did down there: a cleared deck stays cleared, chests stay looted
                    if (session.Hold == null || session.Hold.MasterSeed != es) session.Hold = new DungeonState(es, config.safeZoneCount);
                    State = session.Hold;
                    // a new trip down: the dead walk again (chests, doors and what you've seen stay as you left them)
                    if (!loading) foreach (var kv in State.Floors) { kv.Value.killed.Clear(); kv.Value.cleared = false; kv.Value.clearedDay = -1; }
                }
                else if (session != null)
                {
                    // the other expeditions keep what you did too (a save made in the catacombs loads with its gates
                    // open and its dead dead — it used to come back as new, the hero shut behind a locked gate, the user
                    // 2026-11-01); a new trip down: the dead walk again, doors, keys and chests stay as you left them
                    if (!session.Expeditions.TryGetValue(dungeonId, out var ex) || ex.MasterSeed != es) { session.Expeditions[dungeonId] = ex = new DungeonState(es, config.safeZoneCount); lostState = loading; }
                    State = ex;
                    // (not the old mine: its dead stay dead, and come back over three days: DungeonState.RegrowOver)
                    if (!loading && !IsMine) foreach (var kv in State.Floors) { kv.Value.killed.Clear(); kv.Value.cleared = false; kv.Value.clearedDay = -1; }
                }
                else State = new DungeonState(es, config.safeZoneCount);
                fromTown = !loading;
                if (IsHold)
                {
                    Survival.HeroDesertNeeds.ThirstOnly = true; Survival.HeroSanity.EnterZone();   // the galleon's rules: water, no heat, and the mind
                    EventBus.Subscribe<ItemPickedUpEvent>(OnHoldPickup);
                    EnemyAI.LootRolled = OnHoldLoot;
                }
                else if (climate) Survival.HeroDesertNeeds.OverrideAmbient = ambientTemperature;
                if (!loading) StartCoroutine(BeginExpedition());
            }
            int floor = loading ? Mathf.Clamp(session.LoadFloor, 1, LastFloor) : fromTown ? 1 : startFloor;
            if (IsHold && session != null && session.ArrivalId == GameSession.ArriveHoldHall) floor = ChainedHall.Floor;   // straight down to the hall
            yield return EnterFloor(floor, true, !loading);   // loading a save is not a new visit (no regrowth)
            if (loading && !lostState) GameSession.PlaceHero(session.LoadPosition, session.LoadYaw);   // (lost: left at the floor's stairs up)
            if (session != null) session.Arrived(null, null);
        }

        /// <summary>Use stairs: +1 deeper, -1 up.</summary>
        public void Travel(int direction)
        {
            if (IsLoading) return;
            if (IsHold && Hero.Current != null && !Ghost.EzraEscort.Near(Hero.Current.transform.position)) { UIMessageEvent.Warn(Ghost.EzraEscort.WaitLine); return; }
            int target = CurrentFloor + direction;
            if (IsHold)
            {
                target = direction > 0 ? HoldFloors.Down(CurrentFloor) : HoldFloors.Up(CurrentFloor);
                if (target < 0) { UIMessageEvent.Show("There is no way further from here."); return; }
            }
            if (target < 1)
            {
                if (GameSession.Current != null) GameSession.Current.Travel(IsHollow ? (Ninth ? GameSession.AshvaleRuinsScene : GameSession.TownScene) : exitScene, IsHollow ? GameSession.ArriveFromDungeon : exitArrival);
                else UIMessageEvent.Show("There is no town in this test scene.");
                return;
            }
            if (target > LastFloor) { UIMessageEvent.Show(IsHollow ? "The gate is sealed by the guild's old wards. The road deeper opens in the next chapter." : IsHold ? "The hatch is nailed shut — from below. Something knocks back, slowly, three times." : "There is no way further from here."); return; }
            if (arenaSealed && direction < 0 && IsBossFloor) { UIMessageEvent.Warn("Webs seal the way back. Only the Queen's death opens it."); return; }
            StartCoroutine(EnterFloor(target, direction > 0));
        }

        /// <summary>Chapter IV: the hold's floor 4 is the handmade Chained Hall.</summary>
        public bool IsHallFloor(int floor) => IsHold && floor == ChainedHall.Floor;
        public HoldFloors.Kind HoldKind => IsHold ? HoldFloors.Of(CurrentFloor) : HoldFloors.Kind.Deck;
        /// <summary>What the HUD calls this floor.</summary>
        public string FloorLabel => IsHold ? HoldFloors.Label(CurrentFloor) : IsMine ? MineFloors.Label(CurrentFloor) : "Floor " + CurrentFloor;

        FloorLayout HoldLayout(int floor) => HoldFloors.BuildLayout(config, State.MasterSeed, floor);
        bool Handmade(int floor) { var k = HoldFloors.Of(floor); return IsHold && (k == HoldFloors.Kind.Hall || k == HoldFloors.Kind.GreatGhost || k == HoldFloors.Kind.Lich || k == HoldFloors.Kind.Chapel); }

        /// <summary>
        /// A ghost chest opens: empty — cold pours out of it, fear takes the hero (they turn and stagger away from it
        /// for a second, no control, slowed, and it costs some sanity), and one to three of the monsters that walk
        /// this floor come up out of it (so the deeper the floor, the worse they are).
        /// </summary>
        /// <summary>When every chest is locked: the share of them that hold the richer haul.</summary>
        const float RichChestShare = 0.35f;

        /// <summary>Build the floor you're on again from scratch (Ezra fell in the Chained Hall: wake there).</summary>
        public void RebuildCurrent()
        {
            if (IsLoading || CurrentFloor < 1) return;
            StartCoroutine(EnterFloor(CurrentFloor, true, false));
        }

        public void GoToFloor(int floor)
        {
            if (IsLoading || floor < 1 || floor > LastFloor) return;
            StartCoroutine(EnterFloor(floor, true));
        }
        public void DebugGoTo(int floor) => GoToFloor(floor);

        /// <summary>The gallery and boss tests: build a floor and wait for it (a visit, arriving from above).</summary>
        public IEnumerator EnterFloorForTest(int floor) => EnterFloor(floor, true, true);

        /// <summary>Sacks dropped on each floor this visit (not saved: leave the dungeon and they're gone). A floor's own
        /// sacks are put away when you leave it and come back with it — never on another floor.</summary>
        readonly Dictionary<int, List<(Vector3 pos, string title, List<ItemInstance> items, double at)>> floorPiles = new Dictionary<int, List<(Vector3, string, List<ItemInstance>, double)>>();

        void StashPiles(int floor)
        {
            var list = new List<(Vector3, string, List<ItemInstance>, double)>();
            foreach (var p in new List<Interaction.DroppedPile>(Interaction.DroppedPile.All))
            {
                if (p == null) continue;
                if (floor > 0 && p.Container != null && !p.Container.IsEmpty)
                    list.Add((p.transform.position, p.Container.Title, new List<ItemInstance>(p.Container.Items), p.DroppedAt));
                Destroy(p.gameObject);
            }
            if (floor > 0) floorPiles[floor] = list;
        }

        void RestorePiles(int floor)
        {
            if (!floorPiles.TryGetValue(floor, out var list)) return;
            foreach (var p in list) Interaction.DroppedPile.Restore(p.pos, p.title, p.items, p.at);
            floorPiles.Remove(floor);
        }

        IEnumerator EnterFloor(int floor, bool fromAbove, bool countVisit = true)
        {
            int prevFloor = CurrentFloor;
            StashPiles(prevFloor);
            IsLoading = true;
            bool first = false;
            try   // whatever goes wrong while building, the dungeon must not stay "loading" (stairs and saving wait on it)
            {
                EventBus.Publish(new FloorLoadingEvent { floor = floor });
                var hero = Hero.Current;
                if (hero != null)
                {
                    hero.Movement.AcceptInput = false;
                    hero.Movement.Agent.enabled = false;
                    if (hero.TryGetComponent(out PlayerInteraction pi)) pi.Cancel();
                    if (hero.TryGetComponent(out PlayerCombat pc)) pc.ClearTarget();
                }
                ClearFloor();
                yield return null;   // destroyed colliders are gone before the NavMesh bake

                var sw = System.Diagnostics.Stopwatch.StartNew();
                CurrentFloor = floor;
                Layout = IsHollow && floor == BossFloorNumber ? BossFloor.Build(config)
                       : IsHold ? HoldLayout(floor)
                       : GeneratedLayout(floor);
                arenaSealed = false;
                queen = null;
                long genMs = sw.ElapsedMilliseconds;
                if (dungeonId == "temple" && floor == LastFloor) TempleFeatures.CarveHall(Layout);   // a hall big enough for the giant priest
                FloorWallHeight = IsHallFloor(floor) ? ChainedHall.WallHeight : Handmade(floor) ? 4.5f : config.wallHeight;
                // the stairs go into a wall near where they'd stand (not on the Chained Hall, whose ways are its own stairs;
                // no way down at a branch's end, the boss floor's sealed gate or an expedition's last floor)
                bool lastExp = !IsHollow && floor >= LastFloor;
                StairNiche.Assign(Layout, !IsHallFloor(floor),
                    !IsHallFloor(floor) && !IsBossFloor && !(lastExp && !IsHold) && !(IsHold && HoldFloors.Down(floor) < 0));
                FloorMeshBuilder.Build(Layout, config, floorRoot.transform, FloorWallHeight);
                if (IsHallFloor(floor)) ChainedHall.Geometry(Layout, holdLook, floorRoot.transform, propsRoot);
                Physics.SyncTransforms();
                floorRoot.Build();
                SpawnProps();
                var diff = State.Floor(floor);
                first = diff.visits == 0;
                if (countVisit && IsMine) State.RegrowOver(floor, Today, MineRegrowDays);
                else if (countVisit) State.Regrow(floor, Today, !(IsHollow && floor == BossFloorNumber));
                if (countVisit) State.OnEnter(floor, Layout.enemies.Count, IsMine ? 0f : config.regrowth * (IsNight ? config.nightRegrowthMultiplier : 1f));
                else diff.totalEnemies = Layout.enemies.Count;
                if (!IsBossFloor) EnsureQuestEnemies(diff);
                if (IsBossFloor) { if (Ninth) SpawnTraveller(); else SpawnBoss(diff); } else if (!Handmade(floor)) SpawnEnemies(diff);
                if (Ninth) NinthDress(floor, first);
                if (IsHold) HoldStage(floor);
                if (!IsHollow && floor == LastFloor) { SpawnExpeditionBoss(); PlaceLastFloorFind(); }
                if (!IsHollow && miniBoss != null && floor == miniBossFloor) TempleFeatures.SpawnWarden(enemyPrefab, miniBoss, Layout, enemiesRoot, staging);
                SpawnPlacedLights(diff);
                RestorePiles(floor);
                ApplyLighting();
                Debug.Log($"[Dungeon] Floor {floor} seed {Layout.seed} (attempt {Layout.attempts}): gen {genMs} ms, total {sw.ElapsedMilliseconds} ms, " +
                          $"{Layout.chambers.Count} chambers, {Layout.enemies.Count} enemies, {Layout.chests.Count} chests, safe zone {Layout.HasSafeZone}");

                if (hero != null)
                {
                    var arrive = IsHallFloor(floor) ? HallArrival(prevFloor) : Layout.CellToWorld(fromAbove ? StandCell(true) : StandCell(false));
                    if (UnityEngine.AI.NavMesh.SamplePosition(arrive, out var hit, 3f, UnityEngine.AI.NavMesh.AllAreas)) arrive = hit.position;
                    hero.transform.position = arrive;   // move first so the agent attaches to the new NavMesh
                    hero.Movement.Agent.enabled = true;
                    hero.Movement.Warp(arrive);
                    hero.Movement.AcceptInput = hero.IsAlive;
                    if (CameraSystem.IsoCameraRig.Main != null) CameraSystem.IsoCameraRig.Main.SnapToTarget();
                    // Chapter IV's end: Ezra walks up through the hold with you
                    if (IsHold && Ghost.Escape.Escorting)
                    {
                        bool fell = Ghost.EzraEscort.WakeInHall;
                        Ghost.EzraEscort.WakeInHall = false;
                        var ez = Ghost.EzraEscort.SpawnNear(propsRoot, hero.transform.position, hero.transform.forward);
                        if (ez != null) ez.HealFully();
                        if (fell) UIMessageEvent.Warn("...You come to on the gallery of the Chained Hall, Ezra beside you, both of you breathing. Start the climb again — and keep them off him.");
                    }
                    // Chapter IX: after his talk, Vaelor climbs up through the Hollow with you (on the fifth floor the
                    // fight's own Vaelor falls in behind you)
                    if (Ninth && !IsBossFloor && Homecoming.TravellerFight.WalksUp) Homecoming.VaelorCompanion.Join(vaelorNpc, propsRoot, true);
                }
            }
            finally { IsLoading = false; }
            EventBus.Publish(new FloorEnteredEvent { floor = floor, firstVisit = first });
        }

        /// <summary>An open cell next to the stairs so the hero doesn't stand on them.</summary>
        Vector2Int ArrivalCell(Vector2Int stairs)
        {
            var dirs = new[] { new Vector2Int(2, 0), new Vector2Int(-2, 0), new Vector2Int(0, 2), new Vector2Int(0, -2), new Vector2Int(1, 1), new Vector2Int(-1, -1) };
            foreach (var d in dirs) if (Layout.IsOpen(stairs + d) && Layout.IsOpen(stairs + d / 2)) return stairs + d;
            return stairs;
        }

        void ClearFloor()
        {
            foreach (Transform c in floorRoot.transform) Destroy(c.gameObject);
            foreach (var go in spawned) if (go != null) Destroy(go);
            spawned.Clear();
            if (propsRoot != null) Destroy(propsRoot.gameObject);
            if (enemiesRoot != null) Destroy(enemiesRoot.gameObject);
            propsRoot = new GameObject("Props").transform;
            enemiesRoot = new GameObject("Enemies").transform;
            propsRoot.SetParent(transform, false);
            enemiesRoot.SetParent(transform, false);
        }

        System.Collections.IEnumerator BeginExpedition()
        {
            yield return new WaitForSeconds(0.8f);
            UI.ScreenPrompt.Show(regionName.ToUpperInvariant(), !string.IsNullOrEmpty(arrivalPrompt) ? arrivalPrompt : IsHold ? "Black, wet timber. Somewhere ahead, something drags itself across the planks." : ambientTemperature > 0f ? "Hot, still air. Every step echoes." : "Cold, wet stone. Water drips somewhere below.", IsHold ? new Color(0.72f, 0.8f, 0.85f) : new Color(1f, 0.82f, 0.55f));
            regionPromptShown = true;
            yield return new WaitForSecondsRealtime(2.6f);
            UI.ScreenPrompt.Hide();
            regionPromptShown = false;
            var hq = Hero.Current != null ? Hero.Current.GetComponent<Quests.HeroQuests>() : null;
            var s = GameSession.Current;
            if (hq != null && !guildJob && !string.IsNullOrEmpty(expeditionQuest) && s != null && !s.Flags.Has(BossClearedFlag)) hq.Accept(expeditionQuest);
            UIMessageEvent.Show(!string.IsNullOrEmpty(arrivalLine) ? arrivalLine : IsHold ? "Keep a light burning. The dark down here gets into your head." : ambientTemperature > 0f ? "The heat inside is heavy. Come by night, drink often." : "The cold creeps into your bones. Warm clothes, and go by day.", new Color(1f, 0.9f, 0.7f));
        }

        System.Collections.IEnumerator HandInExpedition()
        {
            yield return new WaitForSeconds(2.5f);
            var hq = Hero.Current != null ? Hero.Current.GetComponent<Quests.HeroQuests>() : null;
            if (guildJob) yield break;   // the boss flag completed the job; its pay waits at the guild's board
            if (hq != null && !string.IsNullOrEmpty(expeditionQuest))
            {
                hq.Accept(expeditionQuest);
                var s = GameSession.Current;
                if (s != null) s.Quests.OnKeyEvent(Quests.ObjectiveKind.Flag, BossClearedFlag);
                hq.TurnIn(expeditionQuest);
            }
        }

        void Update()
        {
            UpdateNight();
            UpdateMap();
            if (!IsBossFloor || queen == null || queen.IsAwake || queen.IsDead || IsLoading) return;
            var hero = Hero.Current;
            if (hero == null) return;
            var cell = new Vector2Int(Mathf.FloorToInt(hero.transform.position.x / Layout.cellSize), Mathf.FloorToInt(hero.transform.position.z / Layout.cellSize));
            if (cell.y >= BossFloor.ArenaThreshold + 2)
            {
                queen.Wake();
                arenaSealed = true;
            }
        }
    }
}
