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
        public bool IsBossFloor => CurrentFloor == BossFloorNumber;
        readonly List<GameObject> spawned = new List<GameObject>();

        void Awake()
        {
            Current = this;
            var st = new GameObject("Spawn Staging");
            st.SetActive(false);
            staging = st.transform;
            staging.SetParent(transform, false);
        }

        void OnDestroy()
        {
            EnemyAI.GlobalDamageMultiplier = 1f;
            if (Current == this) Current = null;
        }

        IEnumerator Start()
        {
            yield return null;   // let the hero rig and UI finish their Start
            int seed = fixedSeed != 0 ? fixedSeed : System.Environment.TickCount;   // only the master seed is random
            var session = GameSession.Current;
            // The dungeon lives in the session so it stays the same between visits from town.
            State = session != null ? session.GetOrCreateDungeon(seed, config.safeZoneCount) : new DungeonState(seed, config.safeZoneCount);
            bool fromTown = session != null && session.ArrivalId == GameSession.ArriveDungeonTop;
            bool loading = session != null && session.ArrivalId == GameSession.ArriveLoad;
            int floor = loading ? Mathf.Clamp(session.LoadFloor, 1, BossFloorNumber) : fromTown ? 1 : startFloor;
            yield return EnterFloor(floor, true, !loading);   // loading a save is not a new visit (no regrowth)
            if (loading) GameSession.PlaceHero(session.LoadPosition, session.LoadYaw);
            if (session != null) session.Arrived(null, null);
        }

        /// <summary>Use stairs: +1 deeper, -1 up.</summary>
        public void Travel(int direction)
        {
            if (IsLoading) return;
            int target = CurrentFloor + direction;
            if (target < 1)
            {
                if (GameSession.Current != null) GameSession.Current.Travel(GameSession.TownScene, GameSession.ArriveFromDungeon);
                else UIMessageEvent.Show("There is no town in this test scene.");
                return;
            }
            if (target > BossFloorNumber) { UIMessageEvent.Show("The gate is sealed by the guild's old wards. The road deeper opens in the next chapter."); return; }
            if (arenaSealed && direction < 0 && IsBossFloor) { UIMessageEvent.Warn("Webs seal the way back. Only the Queen's death opens it."); return; }
            StartCoroutine(EnterFloor(target, direction > 0));
        }

        IEnumerator EnterFloor(int floor, bool fromAbove, bool countVisit = true)
        {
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
            Layout = floor == BossFloorNumber ? BossFloor.Build(config) : CaveGenerator.Generate(config, State.MasterSeed, floor, State.SafeZoneFloors.Contains(floor));
            arenaSealed = false;
            queen = null;
            long genMs = sw.ElapsedMilliseconds;
            FloorMeshBuilder.Build(Layout, config, floorRoot.transform);
            Physics.SyncTransforms();
            floorRoot.Build();
            SpawnProps();
            var diff = State.Floor(floor);
            bool first = diff.visits == 0;
            if (countVisit) State.OnEnter(floor, Layout.enemies.Count, config.regrowth * (IsNight ? config.nightRegrowthMultiplier : 1f));
            else diff.totalEnemies = Layout.enemies.Count;
            if (IsBossFloor) SpawnBoss(diff); else SpawnEnemies(diff);
            SpawnPlacedLights(diff);
            ApplyLighting();
            Debug.Log($"[Dungeon] Floor {floor} seed {Layout.seed} (attempt {Layout.attempts}): gen {genMs} ms, total {sw.ElapsedMilliseconds} ms, " +
                      $"{Layout.chambers.Count} chambers, {Layout.enemies.Count} enemies, {Layout.chests.Count} chests, safe zone {Layout.HasSafeZone}");

            if (hero != null)
            {
                var arrive = Layout.CellToWorld(ArrivalCell(fromAbove ? Layout.stairsUp : Layout.stairsDown));
                if (UnityEngine.AI.NavMesh.SamplePosition(arrive, out var hit, 3f, UnityEngine.AI.NavMesh.AllAreas)) arrive = hit.position;
                hero.transform.position = arrive;   // move first so the agent attaches to the new NavMesh
                hero.Movement.Agent.enabled = true;
                hero.Movement.Warp(arrive);
                hero.Movement.AcceptInput = hero.IsAlive;
                if (CameraSystem.IsoCameraRig.Main != null) CameraSystem.IsoCameraRig.Main.SnapToTarget();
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
            var up = PropFactory.InteractableRoot("Stairs Up", propsRoot, Layout.CellToWorld(Layout.stairsUp), new Vector3(2.4f, 1.2f, 2.4f));
            if (KitProps.Spawn("Stairs", up.transform, new Vector3(0f, 0f, 0.6f), 180f, 0.85f) == null)
                for (int i = 0; i < 3; i++)
                    PropFactory.Primitive(PrimitiveType.Cube, "Step " + i, up.transform, new Vector3(0f, 0.2f + i * 0.3f, -0.6f + i * 0.5f),
                        new Vector3(2f, 0.4f + i * 0.6f, 0.6f), new Color(0.62f, 0.58f, 0.5f));
            var su = up.AddComponent<Stairs>(); su.direction = -1; su.manager = this;

            var down = PropFactory.InteractableRoot("Stairs Down", propsRoot, Layout.CellToWorld(Layout.stairsDown), new Vector3(2.6f, 0.6f, 2.6f));
            PropFactory.Primitive(PrimitiveType.Cylinder, "Rim", down.transform, new Vector3(0f, 0.05f, 0f), new Vector3(2.8f, 0.05f, 2.8f), new Color(0.35f, 0.3f, 0.25f));
            PropFactory.Primitive(PrimitiveType.Cylinder, "Hole", down.transform, new Vector3(0f, 0.08f, 0f), new Vector3(2.2f, 0.05f, 2.2f), new Color(0.02f, 0.02f, 0.02f));
            var sd = down.AddComponent<Stairs>(); sd.direction = 1; sd.manager = this;
            AddLight(down.transform, new Color(0.5f, 0.6f, 1f), 1.5f, 6f);
            if (IsBossFloor)
            {
                // The sealed gate deeper: a dark door between two pillars instead of a hole.
                down.name = "Sealed Gate";
                foreach (Transform c in down.transform) Destroy(c.gameObject);
                PropFactory.Primitive(PrimitiveType.Cube, "Door", down.transform, new Vector3(0f, 1.6f, 0f), new Vector3(2.6f, 3.2f, 0.4f), new Color(0.12f, 0.1f, 0.14f));
                PropFactory.Primitive(PrimitiveType.Cube, "Pillar L", down.transform, new Vector3(-1.7f, 1.8f, 0f), new Vector3(0.8f, 3.6f, 0.8f), new Color(0.3f, 0.28f, 0.3f));
                PropFactory.Primitive(PrimitiveType.Cube, "Pillar R", down.transform, new Vector3(1.7f, 1.8f, 0f), new Vector3(0.8f, 3.6f, 0.8f), new Color(0.3f, 0.28f, 0.3f));
                foreach (var w in BossFloor.WebCells)
                {
                    var web = PropFactory.Primitive(PrimitiveType.Cylinder, "Web", propsRoot, Layout.CellToWorld(w) + Vector3.up * 0.03f, new Vector3(2.6f, 0.02f, 2.6f), new Color(0.85f, 0.85f, 0.8f));
                    web.AddComponent<WebPatch>();
                }
            }

            // Chests (loot rolled from the seed, so a chest holds the same thing every time until looted)
            var fs = config.Floor(CurrentFloor);
            var diff = State.Floor(CurrentFloor);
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
                loot.Fill(fs.chestLoot, "Chest", new SeededRandom(State.MasterSeed, "floor:" + CurrentFloor + "/chest:" + c.id).Raw);
                int id = c.id, floor = CurrentFloor;
                loot.Changed += () => { if (loot.IsEmpty) State.Floor(floor).lootedChests.Add(id); };
            }

            SpawnFeatures(diff);
            SpawnDecorations();

            // Safe zone campfire
            if (Layout.HasSafeZone)
            {
                var fire = PropFactory.InteractableRoot("Safe Zone", propsRoot, Layout.CellToWorld(Layout.safeZoneCell), new Vector3(1.6f, 1.2f, 1.6f));
                var sp = fire.AddComponent<ServicePoint>();
                sp.serviceId = ServicePoint.Campfire;
                sp.range = 2.2f;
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
                var ob = root.GetComponent<UnityEngine.AI.NavMeshObstacle>();
                ob.size = new Vector3(span, 2.4f, 0.8f); ob.center = new Vector3(0f, 1.2f, 0f);
                int id = d.id;
                door.Opened += _ => State.Floor(floor).openedDoors.Add(id);
            }
            // Keys
            foreach (var k in Layout.keys)
            {
                if (diff.takenKeys.Contains(k.id)) continue;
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
            foreach (var t in Layout.traps)
            {
                var go = new GameObject("Trap " + t.id);
                go.transform.SetParent(propsRoot, false);
                go.transform.position = Layout.CellToWorld(t.cell);
                if (t.kind == TrapKind.Gas || KitProps.Spawn("Trap", go.transform, Vector3.zero, 0f, 1.4f) == null)
                    PropFactory.Primitive(PrimitiveType.Cylinder, "Plate", go.transform, new Vector3(0f, 0.02f, 0f), new Vector3(1.8f, 0.02f, 1.8f),
                        t.kind == TrapKind.Gas ? new Color(0.3f, 0.36f, 0.28f) : new Color(0.3f, 0.29f, 0.31f));
                var trap = go.AddComponent<Trap>();
                trap.kind = t.kind; trap.damage = config.spikeDamage; trap.poisonPerSecond = config.gasPoisonPerSecond; trap.poisonSeconds = config.gasSeconds; trap.rearm = config.trapRearm;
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
                node.Gathered += _ => State.Floor(floor).gatheredNodes.Add(id);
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
                    KitProps.Spawn(kind, root, pos, rng.Range(0f, 360f), kind == "Column" ? 1.2f : 1f);
                }
            }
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
            State.Floor(CurrentFloor).lanterns.Add(new KeyValuePair<string, Vector3>(item.Definition.id, position));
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
                var def = db != null ? db.FindItem(l.Key) : null;
                if (def == null) continue;
                SpawnPlacedLight(new ItemInstance(def), l.Value);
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
                    diff.explored.Add(y * Layout.width + x);
                }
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
                if (night && !IsLoading) UIMessageEvent.Show("Night falls over the Hollow. The creatures grow bolder.", new Color(0.75f, 0.7f, 0.95f));
            }
        }

        void SpawnEnemies(FloorDiff diff)
        {
            var rng = new SeededRandom(State.MasterSeed, "floor:" + CurrentFloor + "/facing");
            int floor = CurrentFloor;
            foreach (var s in Layout.enemies)
            {
                float yaw = rng.Range(0f, 360f);
                if (diff.killed.Contains(s.id) || s.enemy == null) continue;
                var e = EnemyFactory.Spawn(enemyPrefab, s.enemy, Layout.CellToWorld(s.cell), yaw, enemiesRoot, staging);
                int id = s.id;
                e.Damageable.Died += () => State.MarkKilled(floor, id);
            }
        }
    }
}
