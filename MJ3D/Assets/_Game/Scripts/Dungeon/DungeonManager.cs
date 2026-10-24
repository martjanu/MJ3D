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
    public class DungeonManager : MonoBehaviour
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

        public bool IsHollow => dungeonId == "hollow";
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
        public Vector3 RespawnPosition => Layout != null ? Layout.CellToWorld(ArrivalCell(Layout.stairsUp)) : transform.position;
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
            if (IsHollow) State = session != null ? session.GetOrCreateDungeon(seed, config.safeZoneCount) : new DungeonState(seed, config.safeZoneCount);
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
                else State = new DungeonState(es, config.safeZoneCount);
                fromTown = !loading;
                if (IsHold)
                {
                    Survival.HeroDesertNeeds.ThirstOnly = true; Survival.HeroSanity.EnterZone();   // the galleon's rules: water, no heat, and the mind
                    EventBus.Subscribe<ItemPickedUpEvent>(OnHoldPickup);
                    EnemyAI.LootRolled = OnHoldLoot;
                }
                else Survival.HeroDesertNeeds.OverrideAmbient = ambientTemperature;
                if (!loading) StartCoroutine(BeginExpedition());
            }
            int floor = loading ? Mathf.Clamp(session.LoadFloor, 1, LastFloor) : fromTown ? 1 : startFloor;
            if (IsHold && session != null && session.ArrivalId == GameSession.ArriveHoldHall) floor = ChainedHall.Floor;   // straight down to the hall
            yield return EnterFloor(floor, true, !loading);   // loading a save is not a new visit (no regrowth)
            if (loading) GameSession.PlaceHero(session.LoadPosition, session.LoadYaw);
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
                if (GameSession.Current != null) GameSession.Current.Travel(IsHollow ? GameSession.TownScene : exitScene, IsHollow ? GameSession.ArriveFromDungeon : exitArrival);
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
        public string FloorLabel => IsHold ? HoldFloors.Label(CurrentFloor) : "Floor " + CurrentFloor;

        FloorLayout HoldLayout(int floor) => HoldFloors.BuildLayout(config, State.MasterSeed, floor);
        bool Handmade(int floor) { var k = HoldFloors.Of(floor); return IsHold && (k == HoldFloors.Kind.Hall || k == HoldFloors.Kind.GreatGhost || k == HoldFloors.Kind.Lich || k == HoldFloors.Kind.Chapel); }

        /// <summary>
        /// A ghost chest opens: empty — cold pours out of it, fear takes the hero (they turn and stagger away from it
        /// for a second, no control, slowed, and it costs some sanity), and one to three of the monsters that walk
        /// this floor come up out of it (so the deeper the floor, the worse they are).
        /// </summary>
        /// <summary>When every chest is locked: the share of them that hold the richer haul.</summary>
        const float RichChestShare = 0.35f;

        void SpringTrap(Corpse box, EnemyDefinition fallback, int maxCount, int floor, int id)
        {
            State.Floor(floor).lootedChests.Add(id);   // sprung once: an empty box from now on
            Vector3 at = box.transform.position;
            Audio.AudioDirector.Play(Audio.SfxKind.Whisper, 1f, 0.6f, at);
            Audio.AudioDirector.Play(Audio.SfxKind.Wail, 0.8f, 0.8f, at);
            UIMessageEvent.Warn("The lid flies up — the chest is empty. Cold pours out of it, and something comes with it!");
            var hero = Player.Hero.Current;
            if (hero != null && hero.IsAlive) StartCoroutine(Fear(hero, at));
            // the floor's own monsters: whatever walks here (not its bosses, nor the phantoms of a broken mind)
            var kinds = new List<EnemyDefinition>();
            foreach (var e in EnemyAI.All)
            {
                var d = e != null ? e.Definition : null;
                if (d == null || kinds.Contains(d) || d.xp <= 0 || d.xp >= 700) continue;
                if (d.spook == SpookKind.Phantom || d.spook == SpookKind.Shadow) continue;
                kinds.Add(d);
            }
            if (kinds.Count == 0 && fallback != null) kinds.Add(fallback);
            if (kinds.Count == 0) return;
            int count = Random.Range(1, Mathf.Max(1, maxCount) + 1);
            Vector3 centre = hero != null ? hero.transform.position : at;
            for (int i = 0; i < count; i++)
            {
                var def = kinds[Random.Range(0, kinds.Count)];
                float ang = i * 360f / count + Random.Range(0f, 60f);
                Vector3 p = at + Quaternion.Euler(0f, ang, 0f) * Vector3.forward * 1.8f;
                var e = EnemyFactory.Spawn(enemyPrefab, def, p, Mathf.Atan2(centre.x - p.x, centre.z - p.z) * Mathf.Rad2Deg, enemiesRoot, staging);
                if (e != null) VFX.SpellVfx.Burst(p + Vector3.up, 0.9f, new Color(0.7f, 0.9f, 0.95f));
            }
        }

        /// <summary>Fear: the hero wheels round away from the chest and staggers off for a second, slowly, beyond control.</summary>
        IEnumerator Fear(Player.Hero hero, Vector3 from)
        {
            var mind = hero.GetComponent<Survival.HeroSanity>();
            if (mind != null && Survival.HeroSanity.Active) mind.Fright(8f, null, false);
            Vector3 away = hero.transform.position - from; away.y = 0f;
            away = away.sqrMagnitude > 0.01f ? away.normalized : -hero.transform.forward;
            hero.transform.rotation = Quaternion.LookRotation(away, Vector3.up);
            hero.Movement.AcceptInput = false;
            var pc = hero.GetComponent<Player.PlayerCombat>(); if (pc != null) pc.ClearTarget();
            hero.Status.ApplySlow(0.4f, 1.2f);
            hero.Status.ApplyFear(1f);   // no attacks, no spells while it lasts
            hero.Movement.MoveTo(hero.transform.position + away * 2.5f);
            UIMessageEvent.Show("FEAR — your legs carry you away from it.", new Color(0.8f, 0.85f, 1f));
            yield return new WaitForSeconds(1f);
            if (hero != null && hero.IsAlive) { hero.Movement.Stop(); hero.Movement.AcceptInput = true; }
        }

        // ---------------- the Hold Chart (Chapter IV) ----------------

        void OnHoldPickup(ItemPickedUpEvent e) => Ghost.HoldChart.OnPickedUp(e.itemId);

        /// <summary>Now and then one of a deck's monsters carries that deck's chart leaf (while you still want it).</summary>
        void OnHoldLoot(EnemyAI enemy, Corpse corpse)
        {
            if (IsLoading || corpse == null || Random.value >= Ghost.HoldChart.LeafDropChance) return;
            var inv = Hero.Current != null ? Hero.Current.GetComponent<HeroInventory>() : null;
            if (!Ghost.HoldChart.LeafWanted(CurrentFloor, inv) || !Services.TryGet(out GameDatabase db)) return;
            var leaf = db.FindItem(Ghost.HoldChart.LeafId(CurrentFloor));
            foreach (var it in corpse.Items) if (it.Definition == leaf) return;
            if (leaf != null) corpse.AddItem(new ItemInstance(leaf, 1));
        }

        /// <summary>Every deck below the Gun Deck: its chart leaf, lying somewhere in the middle of the deck, while the
        /// book has no page of it and you carry no leaf of it. (The book itself is bound by the crewmate.)</summary>
        void PlaceChartFinds(List<Corpse> plainChests)
        {
            var s = GameSession.Current;
            if (s == null || !Services.TryGet(out GameDatabase db)) return;
            var inv = Hero.Current != null ? Hero.Current.GetComponent<HeroInventory>() : null;
            // the book itself isn't found down here: your crewmate binds it (his crafting window)
            if (Ghost.HoldChart.LeafWanted(CurrentFloor, inv))
            {
                var leaf = db.FindItem(Ghost.HoldChart.LeafId(CurrentFloor));
                if (leaf != null) ChartFind(leaf, "A Torn Chart Leaf");
            }
        }

        /// <summary>A single find lying on the deck (not saved: the hold is rebuilt every visit): a little glowing marker.</summary>
        void ChartFind(ItemDefinition def, string title)
        {
            // somewhere in the middle of the deck: between 35 % and 75 % of the way from the stairs you came down
            var rng = new SeededRandom(State.MasterSeed, "floor:" + CurrentFloor + "/chartleaf");
            int max = 0;
            for (int i = 0; i < Layout.distance.Length; i++) max = Mathf.Max(max, Layout.distance[i]);
            var cells = new List<Vector2Int>();
            for (int y = 1; y < Layout.height - 1; y++)
                for (int x = 1; x < Layout.width - 1; x++)
                {
                    int d = Layout.Distance(new Vector2Int(x, y));
                    if (d < max * 0.35f || d > max * 0.75f) continue;
                    if (!Layout.IsOpen(x + 1, y) || !Layout.IsOpen(x - 1, y) || !Layout.IsOpen(x, y + 1) || !Layout.IsOpen(x, y - 1)) continue;
                    cells.Add(new Vector2Int(x, y));
                }
            if (cells.Count == 0) cells.Add(Layout.HasSafeZone ? Layout.safeZoneCell : Layout.stairsUp);
            var cell = cells[rng.Range(0, cells.Count)];
            var root = PropFactory.InteractableRoot(title, propsRoot, Layout.CellToWorld(cell), new Vector3(0.9f, 0.6f, 0.9f));
            var page = PropFactory.Primitive(PrimitiveType.Cube, "Page", root.transform, new Vector3(0f, 0.03f, 0f), new Vector3(0.42f, 0.02f, 0.55f), new Color(0.82f, 0.74f, 0.56f));
            page.transform.localRotation = Quaternion.Euler(0f, rng.Range(0f, 360f), 0f);
            root.AddComponent<Ghost.ChartFindMarker>().Show(def.Icon);
            var box = root.AddComponent<Corpse>();
            box.SetTitle(title);
            box.AddItem(new ItemInstance(def, 1));
            box.Changed += () => { if (box != null && box.IsEmpty) Destroy(box.gameObject); };
        }

        /// <summary>Straight to a floor (the hall's branch stairs, test panels).</summary>
        /// <summary>Into the Chained Hall: up out of one of its three stairways = at the foot of that stairway; otherwise
        /// (down from the decks, a scroll) on the gallery at the near end.</summary>
        Vector3 HallArrival(int from)
        {
            if (IsHold)
                for (int b = 0; b < ChainedHall.Branches.Length; b++)
                    if (from > 0 && from == HoldFloors.BranchStart(b))
                    {
                        var c = ChainedHall.Branches[b];
                        return Layout.CellToWorld(new Vector2Int(c.x - 3, c.y));
                    }
            return ChainedHall.Arrival(Layout);
        }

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
                   : CaveGenerator.Generate(config, State.MasterSeed, Mathf.Min(floor, DungeonConfig.GeneratedFloors), State.SafeZoneFloors.Contains(floor) || !IsHollow);
            arenaSealed = false;
            queen = null;
            long genMs = sw.ElapsedMilliseconds;
            if (dungeonId == "temple" && floor == LastFloor) TempleFeatures.CarveHall(Layout);   // a hall big enough for the giant priest
            FloorMeshBuilder.Build(Layout, config, floorRoot.transform, IsHallFloor(floor) ? ChainedHall.WallHeight : Handmade(floor) ? 4.5f : config.wallHeight);
            if (IsHallFloor(floor)) ChainedHall.Geometry(Layout, holdLook, floorRoot.transform, propsRoot);
            Physics.SyncTransforms();
            floorRoot.Build();
            SpawnProps();
            var diff = State.Floor(floor);
            bool first = diff.visits == 0;
            if (countVisit) State.Regrow(floor, Today, !(IsHollow && floor == BossFloorNumber));
            if (countVisit) State.OnEnter(floor, Layout.enemies.Count, config.regrowth * (IsNight ? config.nightRegrowthMultiplier : 1f));
            else diff.totalEnemies = Layout.enemies.Count;
            if (!IsBossFloor) EnsureQuestEnemies(diff);
            if (IsBossFloor) SpawnBoss(diff); else if (!Handmade(floor)) SpawnEnemies(diff);
            if (IsHold) HoldStage(floor);
            if (!IsHollow && floor == LastFloor) SpawnExpeditionBoss();
            if (!IsHollow && miniBoss != null && floor == miniBossFloor) TempleFeatures.SpawnWarden(enemyPrefab, miniBoss, Layout, enemiesRoot, staging);
            SpawnPlacedLights(diff);
            RestorePiles(floor);
            ApplyLighting();
            Debug.Log($"[Dungeon] Floor {floor} seed {Layout.seed} (attempt {Layout.attempts}): gen {genMs} ms, total {sw.ElapsedMilliseconds} ms, " +
                      $"{Layout.chambers.Count} chambers, {Layout.enemies.Count} enemies, {Layout.chests.Count} chests, safe zone {Layout.HasSafeZone}");

            if (hero != null)
            {
                var arrive = IsHallFloor(floor) ? HallArrival(prevFloor) : Layout.CellToWorld(ArrivalCell(fromAbove ? Layout.stairsUp : Layout.stairsDown));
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
            }
            IsLoading = false;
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

        void SpawnProps()
        {
            // Stairs
            var up = PropFactory.InteractableRoot(IsHold ? "Ladder Up" : "Stairs Up", propsRoot, Layout.CellToWorld(Layout.stairsUp), new Vector3(2.4f, 1.2f, 2.4f));
            if (IsHold) HoldLadder(up.transform);
            else if (KitProps.Spawn("Stairs", up.transform, new Vector3(0f, 0f, 0.6f), 180f, 0.85f) == null)
                for (int i = 0; i < 3; i++)
                    PropFactory.Primitive(PrimitiveType.Cube, "Step " + i, up.transform, new Vector3(0f, 0.2f + i * 0.3f, -0.6f + i * 0.5f),
                        new Vector3(2f, 0.4f + i * 0.6f, 0.6f), new Color(0.62f, 0.58f, 0.5f));
            var su = up.AddComponent<Stairs>(); su.direction = -1; su.manager = this;

            bool lastExpedition = !IsHollow && CurrentFloor >= LastFloor;
            var down = PropFactory.InteractableRoot(IsHold ? "Hatch Down" : lastExpedition ? "Boss Hall" : "Stairs Down", propsRoot, Layout.CellToWorld(Layout.stairsDown), new Vector3(2.6f, 0.6f, 2.6f));
            if (IsHold) HoldHatch(down.transform, lastExpedition);
            else
            {
                PropFactory.Primitive(PrimitiveType.Cylinder, "Rim", down.transform, new Vector3(0f, 0.05f, 0f), new Vector3(2.8f, 0.05f, 2.8f), new Color(0.35f, 0.3f, 0.25f));
                PropFactory.Primitive(PrimitiveType.Cylinder, "Hole", down.transform, new Vector3(0f, 0.08f, 0f), new Vector3(2.2f, 0.05f, 2.2f), new Color(0.02f, 0.02f, 0.02f));
            }
            var sd = down.AddComponent<Stairs>(); sd.direction = 1; sd.manager = this;
            if (!IsHold) AddLight(down.transform, new Color(0.5f, 0.6f, 1f), 1.5f, 6f);
            if (lastExpedition && !IsHold) { foreach (Transform c in down.transform) Destroy(c.gameObject); Destroy(sd); down.layer = 0; }
            if (IsHallFloor(CurrentFloor)) { Destroy(down); up.transform.position += Vector3.up * ChainedHall.Gallery; }   // the hall: the ladder is up on the gallery, the ways on are the three stairs
            else if (IsHold && HoldFloors.Down(CurrentFloor) < 0) Destroy(down);   // the end of a branch
            if (IsBossFloor)
            {
                // The sealed gate deeper: a dark door between two pillars instead of a hole.
                down.name = "Sealed Gate";
                foreach (Transform c in down.transform) Destroy(c.gameObject);
                PropFactory.Primitive(PrimitiveType.Cube, "Door", down.transform, new Vector3(0f, 1.6f, 0f), new Vector3(2.6f, 3.2f, 0.4f), new Color(0.12f, 0.1f, 0.14f));
                PropFactory.Primitive(PrimitiveType.Cube, "Pillar L", down.transform, new Vector3(-1.7f, 1.8f, 0f), new Vector3(0.8f, 3.6f, 0.8f), new Color(0.3f, 0.28f, 0.3f));
                PropFactory.Primitive(PrimitiveType.Cube, "Pillar R", down.transform, new Vector3(1.7f, 1.8f, 0f), new Vector3(0.8f, 3.6f, 0.8f), new Color(0.3f, 0.28f, 0.3f));
                var webMat = new Material(VFX.VfxAssets.Mat("vfx_web", VFX.VfxBlend.Alpha, 0.85f)); AI.BossTelegraphs.NoSoft(webMat);
                foreach (var w in BossFloor.WebCells)
                {
                    var web = GameObject.CreatePrimitive(PrimitiveType.Quad);
                    Destroy(web.GetComponent<Collider>());
                    web.name = "Web"; web.transform.SetParent(propsRoot, false);
                    web.transform.position = Layout.CellToWorld(w) + Vector3.up * 0.05f;
                    web.transform.rotation = Quaternion.Euler(90f, w.x * 37f, 0f);
                    web.transform.localScale = Vector3.one * 3.2f;
                    var wr = web.GetComponent<Renderer>(); wr.sharedMaterial = webMat; wr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                    web.AddComponent<WebPatch>();
                    web.AddComponent<BurnableWeb>();
                }
                BossArena.Dress(propsRoot, Layout);
            }

            // Chests (loot rolled from the seed, so a chest holds the same thing every time until looted)
            var fs = config.Floor(CurrentFloor);
            var diff = State.Floor(CurrentFloor);
            var plainChests = new List<Corpse>();
            foreach (var c in Layout.chests)
            {
                if (diff.lootedChests.Contains(c.id)) continue;
                var root = PropFactory.InteractableRoot("Chest", propsRoot, Layout.CellToWorld(c.cell), new Vector3(1.2f, 1f, 0.9f));
                if (KitProps.Spawn("Chest", root.transform, Vector3.zero, new SeededRandom(State.MasterSeed, "floor:" + CurrentFloor + "/chestyaw:" + c.id).Range(0f, 360f), 1.1f) == null)
                {
                    PropFactory.Primitive(PrimitiveType.Cube, "Box", root.transform, new Vector3(0f, 0.35f, 0f), new Vector3(1.1f, 0.7f, 0.75f), new Color(0.5f, 0.32f, 0.15f));
                    PropFactory.Primitive(PrimitiveType.Cube, "Lid", root.transform, new Vector3(0f, 0.75f, 0f), new Vector3(1.15f, 0.12f, 0.8f), new Color(0.75f, 0.6f, 0.2f));
                }
                var loot = root.AddComponent<Corpse>();
                // some chests are locked: a key opens one (and is spent), and they hold better things
                bool locked = fs.lockedChance > 0f && fs.chestKey != null && fs.lockedChestLoot != null
                              && new SeededRandom(State.MasterSeed, "floor:" + CurrentFloor + "/chestlock:" + c.id).Float01() < fs.lockedChance;
                // and some are traps: nothing inside, and ghosts come up out of it
                bool trap = fs.trapChance > 0f && fs.trapEnemy != null && fs.trapCount > 0
                            && new SeededRandom(State.MasterSeed, "floor:" + CurrentFloor + "/chesttrap:" + c.id).Float01() < fs.trapChance;
                // every chest locked (the hold): most hold an ordinary chest's things, some the richer haul
                bool rich = locked && (fs.lockedChance < 0.999f || fs.chestLoot == null || new SeededRandom(State.MasterSeed, "floor:" + CurrentFloor + "/chestrich:" + c.id).Float01() < RichChestShare);
                loot.Fill(trap ? null : rich ? fs.lockedChestLoot : fs.chestLoot, locked ? "Locked Chest" : "Chest", new SeededRandom(State.MasterSeed, "floor:" + CurrentFloor + "/chest:" + c.id).Raw);
                if (!trap) plainChests.Add(loot);
                if (trap)
                {
                    int tid = c.id, tfloor = CurrentFloor;
                    var tdef = fs.trapEnemy; int tcount = Mathf.Max(1, fs.trapCount);
                    loot.sprung = (box, hero) => SpringTrap(box, tdef, tcount, tfloor, tid);
                }
                if (locked)
                {
                    loot.unlockFlag = dungeonId + "_unlocked_f" + CurrentFloor + "_c" + c.id;
                    loot.lockedWithKey = fs.chestKey.id;
                    if (loot.Locked)
                    {
                        var lockGo = PropFactory.Primitive(PrimitiveType.Cube, "Padlock", root.transform, new Vector3(0f, 0.5f, 0.42f), new Vector3(0.18f, 0.22f, 0.08f), new Color(0.35f, 0.3f, 0.25f));
                        PropFactory.Primitive(PrimitiveType.Cylinder, "Shackle", lockGo.transform, new Vector3(0f, 0.75f, 0f), new Vector3(0.7f, 0.12f, 0.4f), new Color(0.3f, 0.27f, 0.24f)).transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
                        loot.padlock = lockGo;
                    }
                }
                int id = c.id, floor = CurrentFloor;
                // opened before and not emptied: exactly what you left in it, not a fresh roll
                if (!trap && diff.chestLeft.TryGetValue(id, out var left))
                {
                    var saved = JsonUtility.FromJson<Save.ItemList>(left);
                    Services.TryGet(out GameDatabase cdb);
                    var items = new List<ItemInstance>();
                    if (saved != null && saved.items != null) foreach (var d in saved.items) { if (d.id == Ghost.HoldChart.ItemId) continue; var it = Save.GameStateMapper.FromData(d, cdb); if (it != null) items.Add(it); }   // (the book no longer lies in chests)
                    loot.Restore(items, saved != null ? saved.gold : 0);
                }
                loot.Changed += () =>
                {
                    var fd = State.Floor(floor);
                    if (loot.IsEmpty) { fd.lootedChests.Add(id); fd.chestLeft.Remove(id); return; }
                    var keep = new Save.ItemList { gold = loot.Gold };
                    foreach (var it in loot.Items) keep.items.Add(Save.GameStateMapper.ToData(it));
                    fd.chestLeft[id] = JsonUtility.ToJson(keep);
                };
            }

            if (IsHold) PlaceChartFinds(plainChests);
            SpawnFeatures(diff);
            if (Handmade(CurrentFloor)) { } else if (IsHold) DressHold(); else SpawnDecorations();
            if (dungeonId == "temple")
            {
                TempleFeatures.SunChests(Layout, propsRoot, CurrentFloor);
                if (CurrentFloor == LastFloor) TempleFeatures.BossHall(Layout, propsRoot);
            }

            // Safe zone campfire
            if (Layout.HasSafeZone)
            {
                var fire = PropFactory.InteractableRoot("Safe Zone", propsRoot, Layout.CellToWorld(Layout.safeZoneCell), new Vector3(1.6f, 1.2f, 1.6f));
                var sp = fire.AddComponent<ServicePoint>();
                sp.serviceId = ServicePoint.Campfire;
                sp.range = 2.2f;
                if (IsHold) { SaltCircle(fire.transform); var hz = fire.AddComponent<SafeZone>(); hz.enemyCheckRadius = config.safeRadius; if (IsHallFloor(CurrentFloor)) hz.radius = 10f; }
                else
                {
                if (KitProps.Spawn("Campfire", fire.transform, Vector3.zero, 0f, 1.6f) == null)
                    for (int i = 0; i < 3; i++)
                    {
                        var log = PropFactory.Primitive(PrimitiveType.Cylinder, "Log", fire.transform, new Vector3(0f, 0.12f, 0f), new Vector3(0.18f, 0.5f, 0.18f), new Color(0.35f, 0.22f, 0.1f));
                        log.transform.localRotation = Quaternion.Euler(90f, i * 60f, 0f);
                    }
                PropFactory.Primitive(PrimitiveType.Sphere, "Flame", fire.transform, new Vector3(0f, 0.35f, 0f), new Vector3(0.45f, 0.6f, 0.45f), new Color(1f, 0.55f, 0.15f));
                AddLight(fire.transform, new Color(1f, 0.6f, 0.3f), 3f, 10f);
                var sz = fire.AddComponent<SafeZone>();
                sz.enemyCheckRadius = config.safeRadius;
                }
            }
        }

        void SpawnFeatures(FloorDiff diff)
        {
            int floor = CurrentFloor;
            var stone = new Color(0.32f, 0.3f, 0.3f);
            // Locked doors
            foreach (var d in Layout.doors)
            {
                if (diff.openedDoors.Contains(d.id)) continue;
                var cells = FloorFeatures.DoorCells(Layout, d.cell, d.along);
                var root = new GameObject("Locked Door " + d.id);
                root.layer = Layers.Interactable;
                root.transform.SetParent(propsRoot, false);
                root.transform.position = Layout.CellToWorld(d.cell);
                var perp = new Vector3(d.along.y, 0f, d.along.x);
                float span = cells.Count * Layout.cellSize;
                var centre = Vector3.zero;
                foreach (var c in cells) centre += Layout.CellToWorld(c);
                centre /= cells.Count;
                root.transform.position = centre;
                root.transform.rotation = Quaternion.LookRotation(new Vector3(d.along.x, 0f, d.along.y));
                var col = root.AddComponent<BoxCollider>();
                col.size = new Vector3(span, 2.4f, 0.6f);
                col.center = new Vector3(0f, 1.2f, 0f);
                for (int i = 0; i < Mathf.CeilToInt(span / 0.5f); i++)
                    PropFactory.Primitive(PrimitiveType.Cube, "Bar", root.transform, new Vector3(-span / 2f + 0.25f + i * 0.5f, 1.1f, 0f), new Vector3(0.16f, 2.2f, 0.16f), new Color(0.2f, 0.18f, 0.16f));
                PropFactory.Primitive(PrimitiveType.Cube, "Beam", root.transform, new Vector3(0f, 2.25f, 0f), new Vector3(span, 0.25f, 0.3f), new Color(0.25f, 0.2f, 0.15f));
                var lockBox = PropFactory.Primitive(PrimitiveType.Cube, "Lock", root.transform, new Vector3(0f, 1.1f, 0.2f), new Vector3(0.4f, 0.4f, 0.2f), new Color(0.85f, 0.7f, 0.3f));
                var door = root.AddComponent<LockedDoor>();
                door.keyId = d.keyId; door.doorId = d.id;
                // a lantern over the gate so it can be found in the dark (canyon, deep floors)
                AddLight(root.transform, new Color(1f, 0.72f, 0.38f), 2.2f, 8f, centre + Vector3.up * 2.8f + root.transform.forward * 0.6f);
                var ob = root.GetComponent<UnityEngine.AI.NavMeshObstacle>();
                ob.size = new Vector3(span, 2.4f, 0.8f); ob.center = new Vector3(0f, 1.2f, 0f);
                int id = d.id;
                door.Opened += _ => State.Floor(floor).openedDoors.Add(id);
            }
            // Keys (or, in the temple, levers and pressure plates that open the doors from afar)
            foreach (var k in Layout.keys)
            {
                if (diff.takenKeys.Contains(k.id)) continue;
                if (leverDoors) { SpawnDoorLever(k, floor); continue; }
                var root = PropFactory.InteractableRoot("Key " + k.id, propsRoot, Layout.CellToWorld(k.cell), new Vector3(0.8f, 0.8f, 0.8f));
                if (KitProps.Spawn("Key", root.transform, new Vector3(0f, 0.3f, 0f), 0f, 1f) == null)
                {
                    PropFactory.Primitive(PrimitiveType.Cube, "Bow", root.transform, new Vector3(0f, 0.5f, 0f), new Vector3(0.3f, 0.3f, 0.08f), new Color(0.9f, 0.75f, 0.3f));
                    PropFactory.Primitive(PrimitiveType.Cube, "Shaft", root.transform, new Vector3(0f, 0.3f, 0f), new Vector3(0.08f, 0.4f, 0.08f), new Color(0.9f, 0.75f, 0.3f));
                }
                AddLight(root.transform, new Color(1f, 0.85f, 0.4f), 2.6f, 6f);   // a clear golden glow so the key can be found in the dark
                var kp = root.AddComponent<KeyPickup>();
                kp.keyId = k.keyId; kp.keyIndex = k.id; kp.keyItem = config.keyItem;
                int id = k.id;
                kp.Taken += _ => State.Floor(floor).takenKeys.Add(id);
            }
            // Traps
            if (trapStyle == TrapStyle.Ship) SpawnFrights();
            else foreach (var t in Layout.traps)
            {
                var go = new GameObject("Trap " + t.id);
                go.transform.SetParent(propsRoot, false);
                go.transform.position = Layout.CellToWorld(t.cell);
                if (t.kind == TrapKind.Gas || KitProps.Spawn("Trap", go.transform, Vector3.zero, 0f, 1.4f) == null)
                    PropFactory.Primitive(PrimitiveType.Cylinder, "Plate", go.transform, new Vector3(0f, 0.02f, 0f), new Vector3(1.8f, 0.02f, 1.8f),
                        t.kind == TrapKind.Gas ? new Color(0.3f, 0.36f, 0.28f) : new Color(0.3f, 0.29f, 0.31f));
                var trap = go.AddComponent<Trap>();
                trap.kind = StyledTrap(t.kind, t.id);
                trap.hidden = trapStyle != TrapStyle.Hollow;
                if (trap.hidden) foreach (var r in go.GetComponentsInChildren<Renderer>()) r.enabled = false;
                trap.damage = config.spikeDamage; trap.poisonPerSecond = config.gasPoisonPerSecond; trap.poisonSeconds = config.gasSeconds; trap.rearm = config.trapRearm;
            }
            // Resource nodes
            var nodeRng = new SeededRandom(State.MasterSeed, "floor:" + floor + "/nodes").Raw;
            foreach (var n in Layout.nodes)
            {
                if (diff.gatheredNodes.Contains(n.id)) continue;
                var root = PropFactory.InteractableRoot("Node " + n.id, propsRoot, Layout.CellToWorld(n.cell), new Vector3(1.2f, 1.2f, 1.2f));
                ItemDefinition item;
                if (n.kind == NodeKind.Ore)
                {
                    if (KitProps.Spawn("Ore", root.transform, Vector3.zero, nodeRng.Next(0, 360), 1f) == null)
                        PropFactory.Primitive(PrimitiveType.Cube, "Ore", root.transform, new Vector3(0f, 0.4f, 0f), new Vector3(0.9f, 0.8f, 0.9f), new Color(0.45f, 0.4f, 0.38f)).transform.localRotation = Quaternion.Euler(0f, 30f, 0f);
                    PropFactory.Primitive(PrimitiveType.Cube, "Vein", root.transform, new Vector3(0.1f, 0.55f, 0.3f), new Vector3(0.3f, 0.3f, 0.3f), new Color(0.75f, 0.55f, 0.3f));
                    item = config.oreItem;
                }
                else if (n.kind == NodeKind.Herb)
                {
                    if (KitProps.Spawn("Herb", root.transform, Vector3.zero, nodeRng.Next(0, 360), 1f) == null)
                        for (int i = 0; i < 3; i++) PropFactory.Primitive(PrimitiveType.Capsule, "Leaf", root.transform, new Vector3((i - 1) * 0.25f, 0.3f, (i % 2) * 0.2f), new Vector3(0.18f, 0.3f, 0.18f), new Color(0.35f, 0.65f, 0.3f));
                    item = config.herbItem;
                }
                else
                {
                    PropFactory.Primitive(PrimitiveType.Cube, "Crystal", root.transform, new Vector3(0f, 0.5f, 0f), new Vector3(0.3f, 1f, 0.3f), new Color(0.55f, 0.75f, 1f)).transform.localRotation = Quaternion.Euler(10f, 45f, 15f);
                    PropFactory.Primitive(PrimitiveType.Cube, "Crystal 2", root.transform, new Vector3(0.25f, 0.35f, 0.1f), new Vector3(0.2f, 0.7f, 0.2f), new Color(0.6f, 0.8f, 1f)).transform.localRotation = Quaternion.Euler(-15f, 20f, -20f);
                    AddLight(root.transform, new Color(0.5f, 0.7f, 1f), 1.5f, 5f);
                    item = config.crystalItem;
                }
                var node = root.AddComponent<ResourceNode>();
                node.kind = n.kind; node.nodeId = n.id; node.item = item; node.rng = nodeRng;
                node.min = n.kind == NodeKind.Crystal ? 1 : 1; node.max = n.kind == NodeKind.Crystal ? 2 : 3;
                int id = n.id;
                node.Gathered += _ => State.MarkGathered(floor, id, Today);
            }
            // Secret rooms
            foreach (var sec in Layout.secrets)
            {
                int id = sec.id;
                if (!diff.revealedSecrets.Contains(sec.id))
                {
                    var cells = FloorFeatures.DoorCells(Layout, sec.wallCell, sec.along);
                    var centre = Vector3.zero;
                    foreach (var c in cells) centre += Layout.CellToWorld(c);
                    centre /= cells.Count;
                    float span = cells.Count * Layout.cellSize;
                    var wall = new GameObject("Secret Wall " + sec.id);
                    wall.layer = Layers.Wall;
                    wall.transform.SetParent(propsRoot, false);
                    wall.transform.position = centre;
                    wall.transform.rotation = Quaternion.LookRotation(new Vector3(sec.along.x, 0f, sec.along.y));
                    var block = PropFactory.Primitive(PrimitiveType.Cube, "Stone", wall.transform, new Vector3(0f, config.wallHeight / 2f, 0f), new Vector3(span, config.wallHeight, 0.9f), new Color(0.36f, 0.34f, 0.33f), true);
                    block.layer = Layers.Wall;
                    var sw = wall.AddComponent<SecretWall>();
                    sw.secretId = sec.id;
                    var ob = wall.GetComponent<UnityEngine.AI.NavMeshObstacle>();
                    ob.size = new Vector3(span, config.wallHeight, 1f); ob.center = new Vector3(0f, config.wallHeight / 2f, 0f);
                    sw.Revealed += _ => State.Floor(floor).revealedSecrets.Add(id);

                    var lever = PropFactory.InteractableRoot("Lever " + sec.id, propsRoot, Layout.CellToWorld(sec.leverCell), new Vector3(0.8f, 1.6f, 0.8f));
                    PropFactory.Primitive(PrimitiveType.Cube, "Base", lever.transform, new Vector3(0f, 0.5f, 0f), new Vector3(0.35f, 1f, 0.35f), stone);
                    var handle = PropFactory.Primitive(PrimitiveType.Cube, "Handle", lever.transform, new Vector3(0f, 1.1f, 0f), new Vector3(0.1f, 0.7f, 0.1f), new Color(0.7f, 0.55f, 0.3f));
                    handle.transform.localRotation = Quaternion.Euler(40f, 0f, 0f);
                    var lv = lever.AddComponent<Lever>();
                    lv.target = sw;
                }
            }
        }

        // ---------------- Chapter IV: the galleon's hold ----------------

        /// <summary>A ship's ladder up through a square of dim light (the deck above), against the stern bulkhead.</summary>
        void HoldLadder(Transform at)
        {
            var wood = new Color(0.3f, 0.22f, 0.15f);
            foreach (int s in new[] { -1, 1 })
            {
                var rail = PropFactory.Primitive(PrimitiveType.Cube, "Rail", at, new Vector3(s * 0.45f, 1.6f, -0.4f), new Vector3(0.1f, 3.4f, 0.1f), wood);
                rail.transform.localRotation = Quaternion.Euler(-18f, 0f, 0f);
            }
            for (int i = 0; i < 7; i++)
                PropFactory.Primitive(PrimitiveType.Cube, "Rung", at, new Vector3(0f, 0.25f + i * 0.45f, -0.4f - (0.25f + i * 0.45f) * 0.32f + 0.5f), new Vector3(0.9f, 0.07f, 0.12f), wood);
            AddLight(at, new Color(0.62f, 0.68f, 0.75f), 1.1f, 6f, at.position + Vector3.up * 3.2f);   // a little grey light from the hatch above
        }

        /// <summary>The hatch down: a dark square framed in heavy timber (on the last deck, nailed shut with planks).</summary>
        void HoldHatch(Transform at, bool nailed)
        {
            var wood = new Color(0.25f, 0.18f, 0.12f);
            PropFactory.Primitive(PrimitiveType.Cube, "Hole", at, new Vector3(0f, 0.02f, 0f), new Vector3(1.9f, 0.02f, 1.9f), new Color(0.01f, 0.01f, 0.012f));
            foreach (var o in new[] { new Vector3(0f, 0f, 1.05f), new Vector3(0f, 0f, -1.05f), new Vector3(1.05f, 0f, 0f), new Vector3(-1.05f, 0f, 0f) })
                PropFactory.Primitive(PrimitiveType.Cube, "Coaming", at, o + Vector3.up * 0.12f, o.x != 0f ? new Vector3(0.22f, 0.25f, 2.3f) : new Vector3(2.3f, 0.25f, 0.22f), wood);
            if (nailed)
                for (int i = 0; i < 4; i++)
                    PropFactory.Primitive(PrimitiveType.Cube, "Plank", at, new Vector3(-0.66f + i * 0.44f, 0.28f, 0f), new Vector3(0.38f, 0.05f, 2.25f), new Color(0.33f, 0.25f, 0.17f)).transform.localRotation = Quaternion.Euler(0f, (i - 1.5f) * 4f, 0f);
            else
                AddLight(at, new Color(0.35f, 0.45f, 0.5f), 0.7f, 4f, at.position + Vector3.down * 0.5f);   // a cold glimmer from below
        }

        /// <summary>The hold's safe corner: a ring of salt on the planks and a lantern burning steady inside it.</summary>
        void SaltCircle(Transform at)
        {
            for (int i = 0; i < 20; i++)
            {
                float a = i * Mathf.PI * 2f / 20f;
                var g = PropFactory.Primitive(PrimitiveType.Cube, "Salt", at, new Vector3(Mathf.Cos(a) * 1.5f, 0.02f, Mathf.Sin(a) * 1.5f), new Vector3(0.5f, 0.02f, 0.14f), new Color(0.9f, 0.9f, 0.86f));
                g.transform.localRotation = Quaternion.Euler(0f, -a * Mathf.Rad2Deg + 90f, 0f);
                if (holdLook != null && holdLook.salt != null) { var r = g.GetComponent<Renderer>(); r.SetPropertyBlock(null); r.sharedMaterial = holdLook.salt; }
            }
            PropFactory.Primitive(PrimitiveType.Cylinder, "Lantern Stand", at, new Vector3(0f, 0.4f, 0f), new Vector3(0.12f, 0.4f, 0.12f), new Color(0.2f, 0.18f, 0.16f));
            var glass = PropFactory.Primitive(PrimitiveType.Cube, "Lantern", at, new Vector3(0f, 0.98f, 0f), new Vector3(0.26f, 0.34f, 0.26f), new Color(1f, 0.8f, 0.5f));
            if (holdLook != null && holdLook.lanternGlass != null) { var r = glass.GetComponent<Renderer>(); r.SetPropertyBlock(null); r.sharedMaterial = holdLook.lanternGlass; }
            AddLight(at, new Color(1f, 0.78f, 0.5f), 2.2f, 9f, at.position + Vector3.up * 1.1f);
        }

        /// <summary>What lives on each of the hold's floors beyond the plain decks.</summary>
        void HoldStage(int floor)
        {
            switch (HoldFloors.Of(floor))
            {
                case HoldFloors.Kind.Hall: Ghost.ChainedHallStage.Build(Layout, holdLook, propsRoot); break;
                case HoldFloors.Kind.Silent: Ghost.SilentDeckStage.Build(Layout, holdLook, State.MasterSeed, propsRoot); break;
                case HoldFloors.Kind.GreatGhost: Ghost.StillHallStage.Build(Layout, holdLook, propsRoot); break;
                case HoldFloors.Kind.Dead: Ghost.DeadDeckStage.Build(Layout, holdLook, State.MasterSeed, propsRoot, enemyPrefab, enemiesRoot, staging); break;
                case HoldFloors.Kind.Lich: Ghost.CaptainsHallStage.Build(Layout, holdLook, propsRoot, enemyPrefab, enemiesRoot, staging); break;
                case HoldFloors.Kind.Chapel: Ghost.ChapelStage.Build(Layout, holdLook, propsRoot); break;
            }
        }

        void DressHold()
        {
            var used = new HashSet<Vector2Int>();
            foreach (var e in Layout.enemies) used.Add(e.cell);
            foreach (var c in Layout.chests) used.Add(c.cell);
            foreach (var k in Layout.keys) used.Add(k.cell);
            foreach (var t in Layout.traps) used.Add(t.cell);
            foreach (var d in Layout.doors) foreach (var c in FloorFeatures.DoorCells(Layout, d.cell, d.along)) used.Add(c);
            foreach (var sec in Layout.secrets) { used.Add(sec.leverCell); used.Add(sec.wallCell); }
            used.Add(Layout.stairsUp); used.Add(Layout.stairsDown);
            ShipHoldDress.Build(Layout, holdLook, propsRoot, new SeededRandom(State.MasterSeed, "floor:" + CurrentFloor + "/dress"), used, config.wallHeight);
        }

        /// <summary>The hold's traps are frights: one of each kind in turn (shuffled by the seed), facing the nearest wall.</summary>
        void SpawnFrights()
        {
            var rng = new SeededRandom(State.MasterSeed, "floor:" + CurrentFloor + "/frights");
            var kinds = new List<FrightKind> { FrightKind.Plank, FrightKind.Corpse, FrightKind.DoorSlam, FrightKind.Porthole, FrightKind.GhostThrough, FrightKind.Hanged };
            rng.Shuffle(kinds);
            int i = 0;
            foreach (var t in Layout.traps)
            {
                var go = new GameObject("Fright " + t.id);
                go.transform.SetParent(propsRoot, false);
                go.transform.position = Layout.CellToWorld(t.cell);
                var f = go.AddComponent<FrightTrap>();
                f.kind = kinds[(i++ + CurrentFloor) % kinds.Count];
                // the nearest wall, straight along the grid
                float best = 99f; Vector3 dir = Vector3.forward;
                foreach (var d in new[] { Vector2Int.up, Vector2Int.down, Vector2Int.left, Vector2Int.right })
                {
                    int n = 1;
                    while (n < 8 && Layout.IsOpen(t.cell + d * n)) n++;
                    float dist = (n - 0.5f) * Layout.cellSize;
                    if (dist < best) { best = dist; dir = new Vector3(d.x, 0f, d.y); }
                }
                f.wallDir = dir; f.wallDist = best;
            }
        }

        /// <summary>Purely visual clutter in chambers: barrels, pots, columns, banners, bones (seeded, no colliders).</summary>
        void SpawnDecorations()
        {
            if (!KitProps.Has("Barrel")) return;
            var rng = new SeededRandom(State.MasterSeed, "floor:" + CurrentFloor + "/decor");
            string[] kinds = { "Barrel", "Pot", "Column", "Banner", "Stones", "Rocks", "Table" };
            var used = new HashSet<Vector2Int>();
            foreach (var e in Layout.enemies) used.Add(e.cell);
            foreach (var c in Layout.chests) used.Add(c.cell);
            foreach (var k in Layout.keys) used.Add(k.cell);
            foreach (var n in Layout.nodes) used.Add(n.cell);
            foreach (var t in Layout.traps) used.Add(t.cell);
            used.Add(Layout.stairsUp); used.Add(Layout.stairsDown);
            var root = new GameObject("Decor").transform;
            root.SetParent(propsRoot, false);
            for (int ci = 0; ci < Layout.chambers.Count; ci++)
            {
                var ch = Layout.chambers[ci];
                int count = rng.Range(0, 3);
                for (int i = 0; i < count; i++)
                {
                    // against the chamber edge: walk from the centre outward until the next cell is wall
                    float ang = rng.Range(0f, Mathf.PI * 2f);
                    var dir = new Vector2(Mathf.Cos(ang), Mathf.Sin(ang));
                    Vector2Int last = ch.center;
                    for (int s = 1; s < 14; s++)
                    {
                        var c = new Vector2Int(Mathf.RoundToInt(ch.center.x + dir.x * s), Mathf.RoundToInt(ch.center.y + dir.y * s));
                        if (!Layout.IsOpen(c)) break;
                        last = c;
                    }
                    if (last == ch.center || used.Contains(last) || Layout.Distance(last) < 0) continue;
                    used.Add(last);
                    string kind = kinds[rng.Range(0, kinds.Length)];
                    if (ci == Layout.arrivalChamber && (kind == "Column" || kind == "Banner")) kind = "Barrel";
                    var pos = Layout.CellToWorld(last) + new Vector3(rng.Range(-0.4f, 0.4f), 0f, rng.Range(-0.4f, 0.4f));
                    if (styleDecor != null && styleDecor.Length > 0)
                    {
                        var pf = styleDecor[rng.Range(0, styleDecor.Length)];
                        if (pf != null)
                        {
                            var d = Instantiate(pf, pos, Quaternion.Euler(0f, rng.Range(0f, 360f), 0f), root);
                            d.transform.localScale *= styleDecorScale * rng.Range(0.85f, 1.15f);
                            foreach (var col in d.GetComponentsInChildren<Collider>()) Destroy(col);
                        }
                        continue;
                    }
                    KitProps.Spawn(kind, root, pos, rng.Range(0f, 360f), kind == "Column" ? 1.2f : 1f);
                }
                if (styleDecor != null && styleDecor.Length > 0 && rng.Range(0, 2) == 0)
                    AddLight(root, styleLight, 1.3f, 9f, Layout.CellToWorld(ch.center) + Vector3.up * 1.2f);
                // the canyon: still black water in the low places
                if (puddleMaterial != null)
                    for (int i = rng.Range(1, 4); i > 0; i--)
                    {
                        var c = ch.center + new Vector2Int(rng.Range(-3, 4), rng.Range(-3, 4));
                        if (!Layout.IsOpen(c) || used.Contains(c)) continue;
                        var q = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                        q.name = "Puddle"; Destroy(q.GetComponent<Collider>());
                        q.transform.SetParent(root, false);
                        q.transform.position = Layout.CellToWorld(c) + new Vector3(rng.Range(-0.5f, 0.5f), 0.015f, rng.Range(-0.5f, 0.5f));
                        float w = rng.Range(1.2f, 3.2f);
                        q.transform.localScale = new Vector3(w, 0.01f, w * rng.Range(0.6f, 1f));
                        q.transform.rotation = Quaternion.Euler(0f, rng.Range(0f, 360f), 0f);
                        q.GetComponent<Renderer>().sharedMaterial = puddleMaterial;
                    }
            }
        }

        static void AddLight(Transform parent, Color color, float intensity, float range, Vector3 worldPos)
        {
            AddLight(parent, color, intensity, range);
            parent.GetChild(parent.childCount - 1).position = worldPos;
        }

        static void AddLight(Transform parent, Color color, float intensity, float range)
        {
            var go = new GameObject("Light");
            go.transform.SetParent(parent, false);
            go.transform.localPosition = new Vector3(0f, 1.5f, 0f);
            var l = go.AddComponent<Light>();
            l.type = LightType.Point; l.color = color; l.intensity = intensity; l.range = range;
            l.shadows = LightShadows.None;
        }

        System.Collections.IEnumerator BeginExpedition()
        {
            yield return new WaitForSeconds(0.8f);
            UI.ScreenPrompt.Show(regionName.ToUpperInvariant(), IsHold ? "Black, wet timber. Somewhere ahead, something drags itself across the planks." : ambientTemperature > 0f ? "Hot, still air. Every step echoes." : "Cold, wet stone. Water drips somewhere below.", IsHold ? new Color(0.72f, 0.8f, 0.85f) : new Color(1f, 0.82f, 0.55f));
            regionPromptShown = true;
            yield return new WaitForSecondsRealtime(2.6f);
            UI.ScreenPrompt.Hide();
            regionPromptShown = false;
            var hq = Hero.Current != null ? Hero.Current.GetComponent<Quests.HeroQuests>() : null;
            var s = GameSession.Current;
            if (hq != null && !string.IsNullOrEmpty(expeditionQuest) && s != null && !s.Flags.Has(BossClearedFlag)) hq.Accept(expeditionQuest);
            UIMessageEvent.Show(IsHold ? "Keep a light burning. The dark down here gets into your head." : ambientTemperature > 0f ? "The heat inside is heavy. Come by night, drink often." : "The cold creeps into your bones. Warm clothes, and go by day.", new Color(1f, 0.9f, 0.7f));
        }

        System.Collections.IEnumerator HandInExpedition()
        {
            yield return new WaitForSeconds(2.5f);
            var hq = Hero.Current != null ? Hero.Current.GetComponent<Quests.HeroQuests>() : null;
            if (hq != null && !string.IsNullOrEmpty(expeditionQuest))
            {
                hq.Accept(expeditionQuest);
                var s = GameSession.Current;
                if (s != null) s.Quests.OnKeyEvent(Quests.ObjectiveKind.Flag, BossClearedFlag);
                hq.TurnIn(expeditionQuest);
            }
        }

        TrapKind StyledTrap(TrapKind k, int id)
        {
            if (trapStyle == TrapStyle.Temple) return id % 3 == 0 ? TrapKind.Arrows : id % 3 == 1 ? TrapKind.Spikes : TrapKind.Statue;
            if (trapStyle == TrapStyle.Canyon) return id % 2 == 0 ? TrapKind.Rockfall : TrapKind.Flood;
            return k;
        }

        void SpawnDoorLever(KeySpawn k, int floor)
        {
            bool plate = k.id % 2 == 0;
            var root = PropFactory.InteractableRoot((plate ? "Pressure Plate " : "Lever ") + k.id, propsRoot, Layout.CellToWorld(k.cell), new Vector3(1.4f, 1f, 1.4f));
            if (plate) PropFactory.Primitive(PrimitiveType.Cube, "Plate", root.transform, new Vector3(0f, 0.05f, 0f), new Vector3(1.2f, 0.1f, 1.2f), new Color(0.75f, 0.62f, 0.4f));
            else
            {
                PropFactory.Primitive(PrimitiveType.Cube, "Base", root.transform, new Vector3(0f, 0.3f, 0f), new Vector3(0.5f, 0.6f, 0.4f), new Color(0.6f, 0.5f, 0.35f));
                var h = PropFactory.Primitive(PrimitiveType.Cylinder, "Handle", root.transform, new Vector3(0f, 0.75f, 0f), new Vector3(0.1f, 0.4f, 0.1f), new Color(0.75f, 0.6f, 0.3f));
                h.transform.localRotation = Quaternion.Euler(35f, 0f, 0f);
            }
            AddLight(root.transform, new Color(1f, 0.75f, 0.4f), 1.6f, 5f);
            var dl = root.AddComponent<DoorLever>();
            dl.keyId = k.keyId; dl.plate = plate;
            int id = k.id;
            dl.Used += () => State.Floor(floor).takenKeys.Add(id);
        }

        void SpawnExpeditionBoss()
        {
            var s = GameSession.Current;
            if (finalBoss == null || (s != null && s.Flags.Has(BossClearedFlag))) return;
            var pos = Layout.CellToWorld(Layout.stairsDown);
            var e = EnemyFactory.Spawn(enemyPrefab, finalBoss, pos, 180f, enemiesRoot, staging);
            UI.BossBar.Expedition = e;
            AddLight(enemiesRoot, styleLight, 2.2f, 14f, pos + Vector3.up * 3f);
            e.Damageable.Died += () =>
            {
                var ss = GameSession.Current;
                if (ss != null) { ss.Flags.Set(BossClearedFlag, true); ss.Quests.OnKeyEvent(Quests.ObjectiveKind.Flag, BossClearedFlag); }
                UIMessageEvent.Show(finalBoss.displayName + " falls. " + regionName + " is quiet at last.", new Color(1f, 0.85f, 0.5f));
                VFX.SpellVfx.HolyLight(e.transform.position, 4f);
                StartCoroutine(HandInExpedition());
            };
        }

        void SpawnBoss(FloorDiff diff)
        {
            if (diff.cleared || spiderQueen == null) return;   // she stays dead once killed
            var nooks = new Vector3[BossFloor.SpawnNooks.Length];
            for (int i = 0; i < nooks.Length; i++) nooks[i] = Layout.CellToWorld(BossFloor.SpawnNooks[i]);
            var e = EnemyFactory.Spawn(enemyPrefab, spiderQueen, Layout.CellToWorld(BossFloor.QueenCell), 180f, enemiesRoot, staging);
            var ai = e.GetComponent<EnemyAI>();
            var go = e.gameObject;
            go.SetActive(false);
            Destroy(ai);
            queen = go.AddComponent<SpiderQueen>();
            var tele = go.transform.Find("Telegraph");
            var so = queen;
            so.Configure(spiderQueen, spiderling, enemyPrefab, nooks, enemiesRoot, staging);
            if (tele != null) typeof(SpiderQueen).GetField("telegraph", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).SetValue(so, tele.GetComponent<Renderer>());
            var eggs = new Vector3[BossFloor.EggSacCells.Length];
            for (int i = 0; i < eggs.Length; i++) eggs[i] = Layout.CellToWorld(BossFloor.EggSacCells[i]);
            so.ConfigureArena(Layout.CellToWorld(BossFloor.ArenaCenter), BossFloor.ArenaRadius * Layout.cellSize, eggs);
            go.SetActive(true);
            queen.Damageable.Died += () => { State.MarkKilled(BossFloorNumber, 0); State.Floor(BossFloorNumber).cleared = true; arenaSealed = false; };
            diff.totalEnemies = 1;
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

        // ---------------- light & map ----------------

        float nextExplore;

        /// <summary>Set a carried light down on the floor (remembered in the floor diff).</summary>
        public void PlaceLight(ItemInstance item, Vector3 position)
        {
            SpawnPlacedLight(item, position);
            State.Floor(CurrentFloor).lanterns.Add(new KeyValuePair<string, Vector3>(LanternKey(item), position));
        }

        /// <summary>A set-down lantern as remembered in the floor diff: its id and how much oil is left ("id|oil";
        /// older saves have the id alone = full).</summary>
        public static string LanternKey(ItemInstance item) => item.Definition.id + "|" + item.Durability.ToString("0.###", System.Globalization.CultureInfo.InvariantCulture);

        public static ItemInstance LanternFromKey(string key, GameDatabase db)
        {
            if (string.IsNullOrEmpty(key) || db == null) return null;
            int bar = key.IndexOf('|');
            var def = db.FindItem(bar < 0 ? key : key.Substring(0, bar));
            if (def == null) return null;
            float dur = -1f;
            if (bar >= 0) float.TryParse(key.Substring(bar + 1), System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out dur);
            return new ItemInstance(def, 1, Rarity.Common, null, dur);
        }

        void SpawnPlacedLight(ItemInstance item, Vector3 position)
        {
            var go = new GameObject("Placed " + item.Definition.displayName);
            go.transform.SetParent(propsRoot, false);
            go.transform.position = position;
            go.AddComponent<PlacedLight>().Configure(item, CurrentFloor);
        }

        void SpawnPlacedLights(FloorDiff diff)
        {
            Services.TryGet(out GameDatabase db);
            foreach (var l in diff.lanterns)
            {
                var it = LanternFromKey(l.Key, db);
                if (it != null) SpawnPlacedLight(it, l.Value);
            }
        }

        /// <summary>Cells around the hero are marked explored and saved per floor (shown on Tab).</summary>
        void UpdateMap()
        {
            if (IsLoading || Layout == null || Time.time < nextExplore) return;
            nextExplore = Time.time + 0.25f;
            var hero = Hero.Current;
            if (hero == null) return;   // explored cells are always remembered (the map item reveals whole floors)
            var diff = State.Floor(CurrentFloor);
            int cx = Mathf.FloorToInt(hero.transform.position.x / Layout.cellSize);
            int cy = Mathf.FloorToInt(hero.transform.position.z / Layout.cellSize);
            int r = config.exploreRadius;
            for (int y = cy - r; y <= cy + r; y++)
                for (int x = cx - r; x <= cx + r; x++)
                {
                    if (x < 0 || y < 0 || x >= Layout.width || y >= Layout.height) continue;
                    if ((x - cx) * (x - cx) + (y - cy) * (y - cy) > r * r) continue;
                    if (diff.explored.Add(y * Layout.width + x) && IsHold) Ghost.HoldChart.MarkSeen(CurrentFloor, Layout, x, y);   // the hold forgets between visits; the chart remembers
                }
            if (IsHold) Ghost.HoldChart.NoticeNear(CurrentFloor, Layout, hero.transform.position);   // stairs and chests go in once you've been close
        }

        public static bool HeroHasMap(Hero hero)
        {
            var inv = hero != null ? hero.GetComponent<HeroInventory>() : null;
            if (inv == null) return false;
            foreach (var it in inv.AllItems()) if (it.Definition.revealsMap) return true;
            return false;
        }

        void ApplyLighting()
        {
            // pitch black underground: only carried/placed lights, campfires and glowing things show anything
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
            RenderSettings.ambientLight = config.ambientLight;
            RenderSettings.ambientIntensity = 0f;
            RenderSettings.reflectionIntensity = 0f;
            RenderSettings.defaultReflectionMode = UnityEngine.Rendering.DefaultReflectionMode.Custom;
            RenderSettings.fog = false;
            foreach (var l in FindObjectsByType<Light>(FindObjectsSortMode.None))
                if (l.type == LightType.Directional) { l.intensity = config.sunIntensity; l.enabled = config.sunIntensity > 0f; }
            var cam = Camera.main;
            if (cam != null) { cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = Color.black; }
        }

        bool IsNight => GameSession.Current != null && GameSession.Current.Clock != null && GameSession.Current.Clock.IsNight;
        bool nightApplied;

        /// <summary>At night the creatures of the Hollow hit harder; the HUD gets a warning when it turns.</summary>
        void UpdateNight()
        {
            bool night = IsNight;
            EnemyAI.GlobalDamageMultiplier = night ? config.nightDamageMultiplier : 1f;
            if (night != nightApplied)
            {
                nightApplied = night;
                if (night && !IsLoading) UIMessageEvent.Show(IsHold ? "Night falls outside. You can feel it through the hull — they're bolder now." : "Night falls over the Hollow. The creatures grow bolder.", new Color(0.75f, 0.7f, 0.95f));
            }
        }

        /// <summary>
        /// Quest monsters are always there: if an active quest still needs kills of (or drops from) a creature
        /// that lives on this floor, enough of them are present — dead ones of that kind come back first, then
        /// other creatures of the floor take their place. Only for this visit; the floor's own layout is unchanged.
        /// </summary>
        void EnsureQuestEnemies(FloorDiff diff)
        {
            if (config.packs == null || Layout.enemies.Count == 0) return;
            var here = new List<EnemyDefinition>();
            foreach (var t in config.packs)
                if (Layout.floor >= t.minFloor && Layout.floor <= Mathf.Max(t.minFloor, t.maxFloor) && t.members != null)
                    foreach (var m in t.members) if (m.enemy != null && !here.Contains(m.enemy)) here.Add(m.enemy);
            var wanted = Quests.QuestNeeds.WantedEnemies(Quests.QuestNeeds.CurrentLog, here);
            if (wanted.Count == 0) return;
            var taken = new HashSet<int>();   // spawn indices already counted for some quest
            foreach (var kv in wanted)
            {
                int need = Mathf.Min(kv.Value, Quests.QuestNeeds.MaxForcedPerFloor);
                for (int i = 0; i < Layout.enemies.Count && need > 0; i++)
                    if (Layout.enemies[i].enemy == kv.Key && !diff.killed.Contains(Layout.enemies[i].id)) { taken.Add(i); need--; }
                // pass 0: dead of the same kind come back; 1: dead others return as this kind; 2: living others turn into it
                for (int pass = 0; pass < 3 && need > 0; pass++)
                    for (int i = 0; i < Layout.enemies.Count && need > 0; i++)
                    {
                        if (taken.Contains(i)) continue;
                        var s = Layout.enemies[i];
                        bool dead = diff.killed.Contains(s.id), same = s.enemy == kv.Key;
                        if (pass == 0 && !(dead && same)) continue;
                        if (pass == 1 && !(dead && !same)) continue;
                        if (pass == 2 && (dead || same || wanted.ContainsKey(s.enemy))) continue;
                        if (dead) State.Revive(CurrentFloor, s.id);
                        s.enemy = kv.Key;
                        Layout.enemies[i] = s;
                        taken.Add(i); need--;
                    }
            }
        }

        /// <summary>The hold: each trip down the packs stand somewhere new (the same for the whole trip).</summary>
        readonly int visitSeed = System.Environment.TickCount ^ 0x5bd1e995;

        /// <summary>Where each pack stands this trip (the hold): its own spot on the deck, away from the stairs you
        /// came down and the safe corner, and apart from the other packs. Elsewhere: where the floor put them.</summary>
        Dictionary<int, Vector2Int> PackOffsets()
        {
            var offsets = new Dictionary<int, Vector2Int>();
            if (!IsHold) return offsets;
            var rng = new System.Random(visitSeed ^ (CurrentFloor * 7919));
            var centres = new Dictionary<int, Vector2Int>();
            foreach (var s in Layout.enemies) if (!centres.ContainsKey(s.pack)) centres[s.pack] = s.cell;
            var spots = new List<Vector2Int>();
            for (int y = 1; y < Layout.height - 1; y++)
                for (int x = 1; x < Layout.width - 1; x++)
                {
                    var c = new Vector2Int(x, y);
                    if (!Layout.IsOpen(c) || Layout.Distance(c) < 0) continue;
                    if ((c - Layout.stairsUp).sqrMagnitude < 12 * 12) continue;   // never right where you come down
                    if (Layout.HasSafeZone && (c - Layout.safeZoneCell).sqrMagnitude < 7 * 7) continue;
                    spots.Add(c);
                }
            var placed = new List<Vector2Int>();
            foreach (var kv in centres)
            {
                Vector2Int pick = kv.Value;
                for (int tries = 0; tries < 40 && spots.Count > 0; tries++)
                {
                    var c = spots[rng.Next(spots.Count)];
                    bool apart = true;
                    foreach (var p in placed) if ((p - c).sqrMagnitude < 8 * 8) { apart = false; break; }
                    if (apart || tries == 39) { pick = c; break; }
                }
                placed.Add(pick);
                offsets[kv.Key] = pick - kv.Value;
            }
            return offsets;
        }

        /// <summary>The open cell nearest to <paramref name="c"/> (a pack member shifted into a wall steps out of it).</summary>
        Vector2Int NearestOpen(Vector2Int c, Vector2Int fallback)
        {
            if (Layout.IsOpen(c)) return c;
            for (int r = 1; r <= 4; r++)
                for (int dy = -r; dy <= r; dy++)
                    for (int dx = -r; dx <= r; dx++)
                        if (Layout.IsOpen(c.x + dx, c.y + dy)) return new Vector2Int(c.x + dx, c.y + dy);
            return fallback;
        }

        void SpawnEnemies(FloorDiff diff)
        {
            var rng = new SeededRandom(State.MasterSeed, "floor:" + CurrentFloor + "/facing");
            int floor = CurrentFloor;
            var moved = PackOffsets();
            foreach (var s in Layout.enemies)
            {
                float yaw = rng.Range(0f, 360f);
                if (diff.killed.Contains(s.id) || s.enemy == null) continue;
                var cell = s.cell;
                if (moved.TryGetValue(s.pack, out var off)) cell = NearestOpen(s.cell + off, s.cell);
                var e = EnemyFactory.Spawn(enemyPrefab, s.enemy, Layout.CellToWorld(cell), yaw, enemiesRoot, staging);
                int id = s.id;
                e.Damageable.Died += () => State.MarkKilled(floor, id, Today);
            }
        }
    }
}
