using Ashvale.AI;
using Ashvale.Homecoming;
using Ashvale.Items;
using Ashvale.World;
using UnityEngine;

namespace Ashvale.Dungeon
{
    /// <summary>
    /// Mossfang Hollow in Chapter IX (build plan step 5): the same five floors from Chapter I's seed, everything down
    /// there again (the state starts over once), Chapter I's monsters as their far stronger "c9_" selves, the new tier
    /// in the chests, the Traveller's cold camps and the hero's memories on floors 1–4, and on the collapsed fifth the
    /// one who digs (<see cref="TravellerFight"/>). The way up leads to ruined Ashvale.
    /// </summary>
    public partial class DungeonManager
    {
        [Header("Chapter IX: the Hollow again")]
        [Tooltip("Chapter I's monsters for a level-80–90 hero; matched by id (enemy_giant_rat → c9_giant_rat).")]
        [SerializeField] EnemyDefinition[] ninthEnemies;
        [SerializeField] LootTable ninthChestLoot, ninthRichLoot;
        [SerializeField] EnemyDefinition travellerBoss;
        [SerializeField] Npc.NpcDefinition vaelorNpc;

        /// <summary>The Hollow, in Chapter IX.</summary>
        public bool Ninth => IsHollow && HomecomingStory.Has(HomecomingStory.Started);
        public const string FreshFlag = "ch9_hollow_fresh";

        public static string NinthId(string id) => "c9_" + (id != null && id.StartsWith("enemy_") ? id.Substring("enemy_".Length) : id);

        EnemyDefinition ForChapter(EnemyDefinition d)
        {
            if (d == null || !Ninth || ninthEnemies == null) return d;
            string want = NinthId(d.id);
            foreach (var e in ninthEnemies) if (e != null && e.id == want) return e;
            return d;
        }

        LootTable NinthLoot(LootTable t, bool rich) => !Ninth || t == null ? t : rich && ninthRichLoot != null ? ninthRichLoot : ninthChestLoot != null ? ninthChestLoot : t;

        /// <summary>The first time down in Chapter IX: the Hollow as it was the day Chapter I's hero first went in.</summary>
        static DungeonState NinthState(GameSession s)
        {
            if (!s.Flags.Has(FreshFlag))
            {
                if (s.Dungeon != null) s.ReplaceDungeon(s.Dungeon.Fresh());
                s.Flags.Set(FreshFlag, true);
            }
            return s.Dungeon;
        }

        /// <summary>A floor key he took whose gate is still shut, and that is in neither his pack nor the storage, lies where
        /// he found it again. (The chapter-item purge of 2026-11-25 took Chapter I's key out of Chapter IX packs, the user's
        /// among them, and left him shut out; it no longer does, and this gives those keys back.) Not the vaults' keys:
        /// their doors are a floor up.</summary>
        void ReturnLostKeys(FloorDiff diff)
        {
            var hero = Player.Hero.Current;
            var inv = hero != null ? hero.GetComponent<Player.HeroInventory>() : null;
            foreach (var k in Layout.keys)
            {
                if (!diff.takenKeys.Contains(k.id) || k.keyId == null || k.keyId.StartsWith("vault:")) continue;
                bool open = false;
                foreach (var d in Layout.doors) if (d.keyId == k.keyId && diff.openedDoors.Contains(d.id)) open = true;
                if (open || Carried(inv, k.keyId)) continue;
                diff.takenKeys.Remove(k.id);
                Debug.Log("[Hollow IX] a lost key put back on floor " + CurrentFloor + " (" + k.keyId + ")");
                Core.UIMessageEvent.Show("The key to this floor's gate lies where you found it — look for its glow.", new Color(0.95f, 0.85f, 0.55f));
            }
        }

        static bool Carried(Player.HeroInventory inv, string keyId)
        {
            if (inv != null) foreach (var it in inv.AllItems()) if (it != null && it.Tag == keyId) return true;
            foreach (var it in WorldStash.Storage) if (it != null && it.Tag == keyId) return true;
            return false;
        }

        // ---------------- the fifth floor: the one who digs

        void SpawnTraveller()
        {
            if (travellerBoss == null) return;
            var go = new GameObject("The Traveller's Fight");
            go.transform.SetParent(propsRoot, false);
            var fight = go.AddComponent<TravellerFight>();
            float r = BossFloor.ArenaRadius * Layout.cellSize;
            fight.Configure(enemyPrefab, travellerBoss, vaelorNpc, Layout.CellToWorld(BossFloor.QueenCell), Layout.CellToWorld(new Vector2Int(BossFloor.ArenaCenter.x, BossFloor.ArenaThreshold)),
                            Layout.CellToWorld(BossFloor.ArenaCenter), r, enemiesRoot, staging);
        }

        // ---------------- traces and memories

        static readonly string[] Memories =
        {
            "The first floor. I came down here with a borrowed sword and shaking hands. ...It all looks smaller now.",
            "The rats were the worst of it, back then. Now they're the size of dogs. Something's changed down here.",
            "The spiders' floor. Someone's been through not long ago — fresh boot prints in the dust.",
            "The way down to the queen's hall. Whoever is digging came this way, and didn't come back up.",
            "The hall where the ceiling came down. Somebody's been moving the rubble, stone by stone.",
        };

        static readonly string[] Traces =
        {
            "A cold fire and a scrap of paper in a careful hand: \"...the wards still hold on the fourth. Below them, the rubble. It has to be there.\"",
            "Candle stubs and a tin cup. A list: \"Rope. Oil. Bread. Patience.\"",
            "A torn page: \"Twelve days. The stone moves a hand's width a night. If it's under there, I'll find it.\"",
            "Fresh pick marks and a satchel of tools. A note, folded small: \"She says it may be down here. She's been right before.\"",
        };

        /// <summary>The floor in Chapter IX: the hero remembers (first visit), the Traveller's camp on floors 1–4, the
        /// collapsed hall's rubble on the fifth.</summary>
        void NinthDress(int floor, bool firstVisit)
        {
            string memFlag = "ch9_hollow_memory_" + floor;
            if (!HomecomingStory.Has(memFlag)) { HomecomingStory.Mark(memFlag); StartCoroutine(Remember(Memories[Mathf.Clamp(floor - 1, 0, Memories.Length - 1)])); }
            if (floor == BossFloorNumber) { Rubble(); return; }
            // the camp: by the way down, a few steps off it
            var cell = Layout.DownStand;
            Vector2Int camp = cell;
            for (int r = 3; r <= 6 && camp == cell; r++)
                foreach (var d in new[] { new Vector2Int(r, 0), new Vector2Int(-r, 0), new Vector2Int(0, r), new Vector2Int(0, -r), new Vector2Int(r, r), new Vector2Int(-r, -r) })
                    if (Layout.IsOpen(cell + d) && Layout.IsOpen(cell + d / 2)) { camp = cell + d; break; }
            Vector3 at = Layout.CellToWorld(camp);
            var root = PropFactory.InteractableRoot("The Traveller's Camp", propsRoot, at, new Vector3(1.6f, 0.8f, 1.6f));
            KitProps.Spawn("Campfire", root.transform, Vector3.zero, floor * 47f, 0.9f);
            KitProps.Spawn("Pot", root.transform, new Vector3(1.1f, 0f, 0.5f), floor * 13f, 0.8f);
            if (floor >= 3) KitProps.Spawn("Lantern", root.transform, new Vector3(-1f, 0f, 0.6f), 0f, 0.8f);
            var trace = root.AddComponent<HollowTrace>();
            trace.flag = "ch9_hollow_trace_" + floor;
            trace.text = Traces[Mathf.Clamp(floor - 1, 0, Traces.Length - 1)];
        }

        System.Collections.IEnumerator Remember(string line)
        {
            yield return new WaitForSeconds(1.2f);
            Core.UIMessageEvent.Show(line, new Color(0.85f, 0.88f, 0.95f));
        }

        static void Glow(Transform parent, Vector3 at, Color c, float range, float intensity)
        {
            var l = new GameObject("Light").AddComponent<Light>();
            l.transform.SetParent(parent, false); l.transform.position = at;
            l.type = LightType.Point; l.color = c; l.range = range; l.intensity = intensity; l.shadows = LightShadows.None;
        }

        /// <summary>The collapsed hall: heaps of fallen stone round the arena's edge and over the old gate.</summary>
        void Rubble()
        {
            var root = new GameObject("Collapse").transform;
            root.SetParent(propsRoot, false);
            var rng = new SeededRandom(State.MasterSeed, "ch9:rubble");
            Vector3 c = Layout.CellToWorld(BossFloor.ArenaCenter);
            float r = BossFloor.ArenaRadius * Layout.cellSize;
            for (int i = 0; i < 22; i++)
            {
                float a = rng.Range(0f, Mathf.PI * 2f);
                if (Mathf.Abs(Mathf.Sin(a)) > 0.92f && Mathf.Sin(a) < 0f) continue;   // never across the way in
                Vector3 p = c + new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * (r - rng.Range(0.5f, 2.5f));
                KitProps.Spawn(i % 3 == 0 ? "Stones" : "Rocks", root, p - root.position, rng.Range(0f, 360f), rng.Range(1.2f, 2.2f));
            }
            Vector3 gate = Layout.CellToWorld(BossFloor.GateCell);
            for (int i = 0; i < 6; i++) KitProps.Spawn("Rocks", root, gate + new Vector3(rng.Range(-3f, 3f), 0f, rng.Range(-2f, 2f)) - root.position, rng.Range(0f, 360f), rng.Range(1.6f, 2.6f));
            // where he digs: a lantern on the stones, his tools
            Vector3 dig = Layout.CellToWorld(BossFloor.QueenCell) + new Vector3(0f, 0f, 3f);
            Vector3 lamp = Layout.CellToWorld(BossFloor.QueenCell) + new Vector3(1.8f, 0f, -2.4f);   // set down in front of where he digs
            KitProps.Spawn("Lantern", root, lamp - root.position, 0f, 0.9f);
            KitProps.Spawn("Pot", root, dig + new Vector3(-1.5f, 0f, -0.4f) - root.position, 30f, 0.8f);
            // his lantern lights the hall; a cold glow where the ceiling broke through
            Glow(root, lamp + new Vector3(0f, 1.4f, 0f), new Color(1f, 0.68f, 0.35f), 22f, 2.8f);
            Glow(root, c + new Vector3(0f, 7f, 0f), new Color(0.55f, 0.65f, 0.9f), 26f, 1.2f);
        }
    }
}
