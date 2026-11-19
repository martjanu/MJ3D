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
    /// <summary>Who lives on a floor: packs, quest enemies, the bosses, and the trap chests that spring monsters.</summary>
    public partial class DungeonManager
    {
        void SpringTrap(Corpse box, EnemyDefinition fallback, int maxCount, int floor, int id)
        {
            State.Floor(floor).lootedChests.Add(id);   // sprung once: an empty box from now on
            Vector3 at = box.transform.position;
            Audio.AudioDirector.Play(Audio.SfxKind.Whisper, 1f, 0.6f, at);
            Audio.AudioDirector.Play(Audio.SfxKind.Wail, 0.8f, 0.8f, at);
            UIMessageEvent.Warn("The lid flies up — the chest is empty. Cold pours out of it, and something comes with it!");
            var hero = Player.Hero.Current;
            if (hero != null && hero.IsAlive) Fear(hero, at);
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
        void Fear(Player.Hero hero, Vector3 from)
        {
            var mind = hero.GetComponent<Survival.HeroSanity>();
            if (mind != null && Survival.HeroSanity.Active) mind.Fright(8f, null, false);
            Survival.FearEffect.Strike(hero, from);
        }

        /// <summary>The last floor's hidden find (<see cref="lastFloorFind"/>): in the dead-end chamber farthest from the boss.</summary>
        void PlaceLastFloorFind()
        {
            if (lastFloorFind == null) return;
            // a dead end if the floor has one (hidden away), else the chamber farthest from the boss; never the arrival
            Chamber best = null; float far = -1f;
            for (int pass = 0; pass < 2 && best == null; pass++)
                for (int i = 0; i < Layout.chambers.Count; i++)
                {
                    var c = Layout.chambers[i];
                    if (i == Layout.arrivalChamber || i == Layout.departureChamber || (pass == 0 && !c.IsDeadEnd)) continue;
                    float d = Vector2Int.Distance(c.center, Layout.stairsDown);
                    if (d > far) { far = d; best = c; }
                }
            if (best == null) { Debug.LogWarning("[Dungeon] no chamber for " + lastFloorFind.name); return; }
            var go = Instantiate(lastFloorFind, Layout.CellToWorld(best.center), Quaternion.Euler(0f, 180f, 0f), propsRoot);
            go.name = lastFloorFind.name;
            AddLight(propsRoot, styleLight, 1.4f, 8f, go.transform.position + Vector3.up * 2.5f);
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
            if (tele != null) so.SetTelegraph(tele.GetComponent<Renderer>());
            var eggs = new Vector3[BossFloor.EggSacCells.Length];
            for (int i = 0; i < eggs.Length; i++) eggs[i] = Layout.CellToWorld(BossFloor.EggSacCells[i]);
            so.ConfigureArena(Layout.CellToWorld(BossFloor.ArenaCenter), BossFloor.ArenaRadius * Layout.cellSize, eggs);
            go.SetActive(true);
            queen.Damageable.Died += () => { State.MarkKilled(BossFloorNumber, 0); State.Floor(BossFloorNumber).cleared = true; arenaSealed = false; };
            diff.totalEnemies = 1;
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
        /// came down and the safe corner, and apart from the other packs. The old mine: the same, anew every time the
        /// level is entered. Elsewhere: where the floor put them.</summary>
        Dictionary<int, Vector2Int> PackOffsets()
        {
            var offsets = new Dictionary<int, Vector2Int>();
            if (!IsHold && !IsMine) return offsets;
            // the old mine: somewhere new every time the level is entered (the user, 2026-11-19: "monsters mustn't spawn in
            // the same places; they must be in different places every time")
            var rng = IsMine ? new System.Random() : new System.Random(visitSeed ^ (CurrentFloor * 7919));
            bool golemHall = IsMine && CurrentFloor >= MineFloors.Levels && Layout.departureChamber >= 0 && Layout.departureChamber < Layout.chambers.Count;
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
                    if (golemHall && Vector2.Distance(c, Layout.chambers[Layout.departureChamber].center) < Layout.chambers[Layout.departureChamber].radius * 1.3f) continue;   // the golem's alone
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
                var e = EnemyFactory.Spawn(enemyPrefab, ForChapter(s.enemy), Layout.CellToWorld(cell), yaw, enemiesRoot, staging);
                int id = s.id;
                e.Damageable.Died += () => State.MarkKilled(floor, id, Today);
            }
        }
    }
}
