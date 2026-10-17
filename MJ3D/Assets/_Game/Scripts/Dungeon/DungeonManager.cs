using System.Collections;
using System.Collections.Generic;
using Ashvale.AI;
using Ashvale.Core;
using Ashvale.Interaction;
using Ashvale.Level;
using Ashvale.Player;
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
        [Tooltip("Parent for floor geometry; needs NavMeshSurface + NavMeshBuilder (build on awake off).")]
        [SerializeField] NavMeshBuilder floorRoot;
        [SerializeField, Range(1, 4)] int startFloor = 1;
        [Tooltip("0 = new random dungeon each play. Any other value always gives the same dungeon (testing).")]
        [SerializeField] int fixedSeed;

        public static DungeonManager Current { get; private set; }
        public DungeonState State { get; private set; }
        public int CurrentFloor { get; private set; }
        public FloorLayout Layout { get; private set; }
        public bool IsLoading { get; private set; }
        /// <summary>Where the placeholder death screen revives the hero (next to this floor's up stairs).</summary>
        public Vector3 RespawnPosition => Layout != null ? Layout.CellToWorld(ArrivalCell(Layout.stairsUp)) : transform.position;
        public float ClearedPercent => State != null && CurrentFloor > 0 ? State.ClearedPercent(CurrentFloor) : 0f;

        Transform propsRoot, enemiesRoot, staging;
        readonly List<GameObject> spawned = new List<GameObject>();

        void Awake()
        {
            Current = this;
            int seed = fixedSeed != 0 ? fixedSeed : System.Environment.TickCount;   // only the master seed is random
            State = new DungeonState(seed, config.safeZoneCount);
            var st = new GameObject("Spawn Staging");
            st.SetActive(false);
            staging = st.transform;
            staging.SetParent(transform, false);
        }

        void OnDestroy() { if (Current == this) Current = null; }

        IEnumerator Start()
        {
            yield return null;   // let the hero and UI finish their Start
            yield return EnterFloor(startFloor, true);
        }

        /// <summary>Use stairs: +1 deeper, -1 up.</summary>
        public void Travel(int direction)
        {
            if (IsLoading) return;
            int target = CurrentFloor + direction;
            if (target < 1) { UIMessageEvent.Show("The way back up to Ashvale opens once the town is built (next step)."); return; }
            if (target > DungeonConfig.GeneratedFloors) { UIMessageEvent.Show("Floor 5, the Spider Queen's lair, comes with the boss step."); return; }
            StartCoroutine(EnterFloor(target, direction > 0));
        }

        IEnumerator EnterFloor(int floor, bool fromAbove)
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
            Layout = CaveGenerator.Generate(config, State.MasterSeed, floor, State.SafeZoneFloors.Contains(floor));
            long genMs = sw.ElapsedMilliseconds;
            FloorMeshBuilder.Build(Layout, config, floorRoot.transform);
            Physics.SyncTransforms();
            floorRoot.Build();
            SpawnProps();
            var diff = State.Floor(floor);
            bool first = diff.visits == 0;
            State.OnEnter(floor, Layout.enemies.Count, config.regrowth);
            SpawnEnemies(diff);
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
            for (int i = 0; i < 3; i++)
                PropFactory.Primitive(PrimitiveType.Cube, "Step " + i, up.transform, new Vector3(0f, 0.2f + i * 0.3f, -0.6f + i * 0.5f),
                    new Vector3(2f, 0.4f + i * 0.6f, 0.6f), new Color(0.62f, 0.58f, 0.5f));
            var su = up.AddComponent<Stairs>(); su.direction = -1; su.manager = this;

            var down = PropFactory.InteractableRoot("Stairs Down", propsRoot, Layout.CellToWorld(Layout.stairsDown), new Vector3(2.6f, 0.6f, 2.6f));
            PropFactory.Primitive(PrimitiveType.Cylinder, "Rim", down.transform, new Vector3(0f, 0.05f, 0f), new Vector3(2.8f, 0.05f, 2.8f), new Color(0.35f, 0.3f, 0.25f));
            PropFactory.Primitive(PrimitiveType.Cylinder, "Hole", down.transform, new Vector3(0f, 0.08f, 0f), new Vector3(2.2f, 0.05f, 2.2f), new Color(0.02f, 0.02f, 0.02f));
            var sd = down.AddComponent<Stairs>(); sd.direction = 1; sd.manager = this;
            AddLight(down.transform, new Color(0.5f, 0.6f, 1f), 1.5f, 6f);

            // Chests (loot rolled from the seed, so a chest holds the same thing every time until looted)
            var fs = config.Floor(CurrentFloor);
            var diff = State.Floor(CurrentFloor);
            foreach (var c in Layout.chests)
            {
                if (diff.lootedChests.Contains(c.id)) continue;
                var root = PropFactory.InteractableRoot("Chest", propsRoot, Layout.CellToWorld(c.cell), new Vector3(1.2f, 1f, 0.9f));
                PropFactory.Primitive(PrimitiveType.Cube, "Box", root.transform, new Vector3(0f, 0.35f, 0f), new Vector3(1.1f, 0.7f, 0.75f), new Color(0.5f, 0.32f, 0.15f));
                PropFactory.Primitive(PrimitiveType.Cube, "Lid", root.transform, new Vector3(0f, 0.75f, 0f), new Vector3(1.15f, 0.12f, 0.8f), new Color(0.75f, 0.6f, 0.2f));
                var loot = root.AddComponent<Corpse>();
                loot.Fill(fs.chestLoot, "Chest", new SeededRandom(State.MasterSeed, "floor:" + CurrentFloor + "/chest:" + c.id).Raw);
                int id = c.id, floor = CurrentFloor;
                loot.Changed += () => { if (loot.IsEmpty) State.Floor(floor).lootedChests.Add(id); };
            }

            // Safe zone campfire
            if (Layout.HasSafeZone)
            {
                var fire = new GameObject("Safe Zone");
                fire.transform.SetParent(propsRoot, false);
                fire.transform.position = Layout.CellToWorld(Layout.safeZoneCell);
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

        static void AddLight(Transform parent, Color color, float intensity, float range)
        {
            var go = new GameObject("Light");
            go.transform.SetParent(parent, false);
            go.transform.localPosition = new Vector3(0f, 1.5f, 0f);
            var l = go.AddComponent<Light>();
            l.type = LightType.Point; l.color = color; l.intensity = intensity; l.range = range;
            l.shadows = LightShadows.None;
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
