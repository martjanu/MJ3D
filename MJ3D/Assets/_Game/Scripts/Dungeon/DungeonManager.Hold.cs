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
    /// <summary>Chapter IV, the galleon's hold: its stages, ladders and hatches, salt circles, frights, and the Hold Chart finds.</summary>
    public partial class DungeonManager
    {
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
            var turn = Quaternion.Euler(0f, rng.Range(0f, 360f), 0f);
            if (World.PropModels.Local("Galleon/GL_ChartPage", root.transform, Vector3.zero, turn) == null)
                PropFactory.Primitive(PrimitiveType.Cube, "Page", root.transform, new Vector3(0f, 0.03f, 0f), new Vector3(0.42f, 0.02f, 0.55f), new Color(0.82f, 0.74f, 0.56f)).transform.localRotation = turn;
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

        // ---------------- Chapter IV: the galleon's hold ----------------

        /// <summary>A ship's ladder up through a square of dim light (the deck above), against the stern bulkhead.</summary>
        void HoldLadder(Transform at)
        {
            var wood = new Color(0.3f, 0.22f, 0.15f);
            if (World.PropModels.Local("Galleon/GL_HoldLadder", at) != null) { AddLight(at, new Color(0.62f, 0.68f, 0.75f), 1.1f, 6f, at.position + Vector3.up * 3.2f); return; }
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
            if (World.PropModels.Local(nailed ? "Galleon/GL_HoldHatchNailed" : "Galleon/GL_HoldHatch", at) != null)
            {
                if (!nailed) AddLight(at, new Color(0.35f, 0.45f, 0.5f), 0.7f, 4f, at.position + Vector3.down * 0.5f);
                return;
            }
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
            if (World.PropModels.Local("Galleon/GL_SaltRing", at) != null && World.PropModels.Local("Galleon/GL_SaltLantern", at) != null)
            {
                AddLight(at, new Color(1f, 0.78f, 0.5f), 2.2f, 9f, at.position + Vector3.up * 1.1f);
                return;
            }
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
            used.Add(Layout.stairsUp); used.Add(Layout.stairsDown); used.Add(Layout.UpStand); used.Add(Layout.DownStand);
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
    }
}
