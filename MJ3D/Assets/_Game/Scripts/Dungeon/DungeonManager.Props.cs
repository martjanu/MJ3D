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
    /// <summary>Building a floor's things: stairs, chests, doors and keys, traps, levers, decorations and their lights.</summary>
    public partial class DungeonManager
    {
        /// <summary>The old mine's chest: a miners' crate of oil, food and water (Resources; GreyspineBuilder.Wood).</summary>
        public const string MinerCratePath = "Mountain/MinerCrate";

        void SpawnProps()
        {
            // Stairs: set into a wall where StairNiche found one (a stairway / the hold's ladder), else loose as before
            var up = PropFactory.InteractableRoot(IsHold ? "Ladder Up" : "Stairs Up", propsRoot, Layout.CellToWorld(Layout.stairsUp), new Vector3(2.4f, 1.2f, 2.4f));
            if (Layout.HasUpNiche && InNiche(up.transform, Layout.upNiche, Layout.upLanding, IsHold ? "DG_HoldLadderUp" : "DG_StairwayUp"))
            {
                if (IsHold) AddLight(up.transform, new Color(0.62f, 0.68f, 0.75f), 1.1f, 6f, NichePoint(Layout.upNiche, Layout.upLanding, 0f, 2.7f, -0.4f));   // grey light from the hatch above
                else { var torch = NichePoint(Layout.upNiche, Layout.upLanding, -0.85f, 1.85f, 1.35f); AddLight(up.transform, new Color(1f, 0.66f, 0.36f), 1.3f, 6f, torch); TorchSound(up.transform, torch); }   // the torch at the arch
            }
            else if (IsHold) HoldLadder(up.transform);
            else if (KitProps.Spawn("Stairs", up.transform, new Vector3(0f, 0f, 0.6f), 180f, 0.85f) == null)
                for (int i = 0; i < 3; i++)
                    PropFactory.Primitive(PrimitiveType.Cube, "Step " + i, up.transform, new Vector3(0f, 0.2f + i * 0.3f, -0.6f + i * 0.5f),
                        new Vector3(2f, 0.4f + i * 0.6f, 0.6f), new Color(0.62f, 0.58f, 0.5f));
            var su = up.AddComponent<Stairs>(); su.direction = -1; su.manager = this;

            bool lastExpedition = !IsHollow && CurrentFloor >= LastFloor;
            var down = PropFactory.InteractableRoot(IsHold ? "Hatch Down" : lastExpedition ? "Boss Hall" : "Stairs Down", propsRoot, Layout.CellToWorld(Layout.stairsDown), new Vector3(2.6f, 0.6f, 2.6f));
            bool downInWall = Layout.HasDownNiche && InNiche(down.transform, Layout.downNiche, Layout.downLanding, IsHold ? "DG_HoldStairsDown" : "DG_StairwayDown");
            if (downInWall)
            {
                if (IsHold && lastExpedition) NailShut(down.transform);   // the last deck's way down: planked over
                else if (IsHold) AddLight(down.transform, new Color(0.35f, 0.45f, 0.5f), 0.7f, 4f, NichePoint(Layout.downNiche, Layout.downLanding, 0f, -0.8f, 0f));   // a cold glimmer from below
                else { var torch = NichePoint(Layout.downNiche, Layout.downLanding, -0.85f, 1.85f, 1.35f); AddLight(down.transform, new Color(1f, 0.66f, 0.36f), 1.3f, 6f, torch); TorchSound(down.transform, torch); }
            }
            else if (IsHold) HoldHatch(down.transform, lastExpedition);
            else
            {
                PropFactory.Primitive(PrimitiveType.Cylinder, "Rim", down.transform, new Vector3(0f, 0.05f, 0f), new Vector3(2.8f, 0.05f, 2.8f), new Color(0.35f, 0.3f, 0.25f));
                PropFactory.Primitive(PrimitiveType.Cylinder, "Hole", down.transform, new Vector3(0f, 0.08f, 0f), new Vector3(2.2f, 0.05f, 2.2f), new Color(0.02f, 0.02f, 0.02f));
            }
            var sd = down.AddComponent<Stairs>(); sd.direction = 1; sd.manager = this;
            if (!IsHold && downInWall) AddLight(down.transform, new Color(0.5f, 0.6f, 1f), 1.5f, 6f, NichePoint(Layout.downNiche, Layout.downLanding, 0f, -0.6f, 0f));   // the cold glow from below
            else if (!IsHold) AddLight(down.transform, new Color(0.5f, 0.6f, 1f), 1.5f, 6f);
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
                var webMat = Core.RuntimeAssetOwner.Own(propsRoot.gameObject, new Material(VFX.VfxAssets.Mat("vfx_web", VFX.VfxBlend.Alpha, 0.85f))); AI.BossTelegraphs.NoSoft(webMat);
                foreach (var w in Ninth ? new Vector2Int[0] : BossFloor.WebCells)   // (Chapter IX: the nest burnt and buried)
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
                if (!Ninth) BossArena.Dress(propsRoot, Layout);
            }

            // Chests (loot rolled from the seed, so a chest holds the same thing every time until looted)
            var fs = config.Floor(CurrentFloor);
            var diff = State.Floor(CurrentFloor);
            var plainChests = new List<Corpse>();
            foreach (var c in Layout.chests)
            {
                if (diff.lootedChests.Contains(c.id)) continue;
                var root = PropFactory.InteractableRoot("Chest", propsRoot, Layout.CellToWorld(c.cell), new Vector3(1.2f, 1f, 0.9f));
                float chestYaw = new SeededRandom(State.MasterSeed, "floor:" + CurrentFloor + "/chestyaw:" + c.id).Range(0f, 360f);
                GameObject chestLook;
                if (IsHold) { root.transform.rotation = Quaternion.Euler(0f, chestYaw, 0f); chestLook = World.PropModels.Local("Galleon/GL_SeaChest", root.transform); }   // the galleon's own sea-chest, turned with its padlock
                else if (IsMine) { root.transform.rotation = Quaternion.Euler(0f, chestYaw, 0f); chestLook = World.PropModels.Local(MinerCratePath, root.transform); }   // the old mine: a miners' crate (Blender gk_crate.py, 2026-11-19)
                else chestLook = KitProps.Spawn("Chest", root.transform, Vector3.zero, chestYaw, 1.1f);
                if (chestLook == null)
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
                // a vault's chests (behind its door, the key from the floor below): never traps, the richer haul when there is one
                bool vault = c.id >= FloorFeatures.VaultChestId;
                if (vault) { trap = false; locked = false; rich = fs.lockedChestLoot != null; }
                loot.Fill(trap ? null : NinthLoot(rich ? fs.lockedChestLoot : fs.chestLoot, rich), vault ? "Vault Chest" : locked ? "Locked Chest" : IsMine ? "Miner's Crate" : "Chest", new SeededRandom(State.MasterSeed, "floor:" + CurrentFloor + "/chest:" + c.id).Raw);
                if (vault) loot.AddRoll(NinthLoot(rich ? fs.lockedChestLoot : fs.chestLoot, rich), new SeededRandom(State.MasterSeed, "floor:" + CurrentFloor + "/vault:" + c.id).Raw);
                // the old mine (Chapter VIII): a chest may hold one of the mine's skill books (10 %, more with Luck)
                if (!trap && IsMine) Mountain.MineBooks.MaybeAdd(loot, new SeededRandom(State.MasterSeed, "floor:" + CurrentFloor + "/book:" + c.id).Raw);
                if (!trap && IsMine) Mountain.MineBooks.MaybeAddScroll(loot, new SeededRandom(State.MasterSeed, "floor:" + CurrentFloor + "/scroll:" + c.id).Raw);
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
                        var lockGo = IsHold ? World.PropModels.Local("Galleon/GL_Padlock", root.transform, new Vector3(0f, 0.42f, 0.37f), Quaternion.identity, Vector3.one * 0.6f) : null;
                        if (lockGo == null)
                        {
                            lockGo = PropFactory.Primitive(PrimitiveType.Cube, "Padlock", root.transform, new Vector3(0f, 0.5f, 0.42f), new Vector3(0.18f, 0.22f, 0.08f), new Color(0.35f, 0.3f, 0.25f));
                            PropFactory.Primitive(PrimitiveType.Cylinder, "Shackle", lockGo.transform, new Vector3(0f, 0.75f, 0f), new Vector3(0.7f, 0.12f, 0.4f), new Color(0.3f, 0.27f, 0.24f)).transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
                        }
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
                if (!IsHold || !HoldGate(root.transform, span))
                {
                    for (int i = 0; i < Mathf.CeilToInt(span / 0.5f); i++)
                        PropFactory.Primitive(PrimitiveType.Cube, "Bar", root.transform, new Vector3(-span / 2f + 0.25f + i * 0.5f, 1.1f, 0f), new Vector3(0.16f, 2.2f, 0.16f), new Color(0.2f, 0.18f, 0.16f));
                    PropFactory.Primitive(PrimitiveType.Cube, "Beam", root.transform, new Vector3(0f, 2.25f, 0f), new Vector3(span, 0.25f, 0.3f), new Color(0.25f, 0.2f, 0.15f));
                    PropFactory.Primitive(PrimitiveType.Cube, "Lock", root.transform, new Vector3(0f, 1.1f, 0.2f), new Vector3(0.4f, 0.4f, 0.2f), new Color(0.85f, 0.7f, 0.3f));
                }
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
            if (Ninth) ReturnLostKeys(diff);
            foreach (var k in Layout.keys)
            {
                if (diff.takenKeys.Contains(k.id)) continue;
                if (leverDoors) { SpawnDoorLever(k, floor); continue; }
                var root = PropFactory.InteractableRoot("Key " + k.id, propsRoot, Layout.CellToWorld(k.cell), new Vector3(0.8f, 0.8f, 0.8f));
                if ((IsHold ? World.PropModels.Local("Galleon/GL_ShipsKey", root.transform, new Vector3(0f, 0.3f, 0f), Quaternion.identity)
                            : KitProps.Spawn("Key", root.transform, new Vector3(0f, 0.3f, 0f), 0f, 1f)) == null)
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
                if (IsMine) { trap.hidden = true; trap.warnSeconds = Trap.MineWarning; trap.lingerSeconds = Trap.MineLinger; foreach (var r in go.GetComponentsInChildren<Renderer>()) r.enabled = false; }   // (1 s to get off it; it holds 5 s in all: the user, 2026-11-18/19)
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
                node.min = 1; node.max = n.kind == NodeKind.Crystal ? 2 : 3;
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

                    if (sec.plate)
                    {
                        // a worn stone plate in the floor, further off: step on it and the wall grinds open somewhere
                        var pl = PropFactory.InteractableRoot("Pressure Plate " + sec.id, propsRoot, Layout.CellToWorld(sec.plateCell), new Vector3(1.2f, 0.4f, 1.2f));
                        PropFactory.Primitive(PrimitiveType.Cube, "Plate", pl.transform, new Vector3(0f, 0.04f, 0f), new Vector3(1.1f, 0.08f, 1.1f), new Color(0.42f, 0.4f, 0.37f));
                        var lp = pl.AddComponent<Lever>();
                        lp.target = sw; lp.plate = true;
                        continue;
                    }
                    var lever = PropFactory.InteractableRoot("Lever " + sec.id, propsRoot, Layout.CellToWorld(sec.leverCell), new Vector3(0.8f, 1.6f, 0.8f));
                    PropFactory.Primitive(PrimitiveType.Cube, "Base", lever.transform, new Vector3(0f, 0.5f, 0f), new Vector3(0.35f, 1f, 0.35f), stone);
                    var handle = PropFactory.Primitive(PrimitiveType.Cube, "Handle", lever.transform, new Vector3(0f, 1.1f, 0f), new Vector3(0.1f, 0.7f, 0.1f), new Color(0.7f, 0.55f, 0.3f));
                    handle.transform.localRotation = Quaternion.Euler(40f, 0f, 0f);
                    var lv = lever.AddComponent<Lever>();
                    lv.target = sw;
                }
            }
        }

        /// <summary>How many of the eight cells round <paramref name="c"/> are open floor.</summary>
        int OpenAround(Vector2Int c)
        {
            int n = 0;
            for (int dy = -1; dy <= 1; dy++) for (int dx = -1; dx <= 1; dx++) if ((dx != 0 || dy != 0) && Layout.IsOpen(c.x + dx, c.y + dy)) n++;
            return n;
        }

        /// <summary>A decoration nobody walks through: a carving obstacle the size of what it shows (a little smaller, so
        /// it doesn't catch a shoulder in passing).</summary>
        static void Solidify(GameObject d)
        {
            var rs = d.GetComponentsInChildren<Renderer>();
            if (rs.Length == 0) return;
            var b = rs[0].bounds; foreach (var r in rs) b.Encapsulate(r.bounds);
            if (b.size.x < 0.25f && b.size.z < 0.25f) return;   // (a scatter of pebbles)
            var ob = d.AddComponent<UnityEngine.AI.NavMeshObstacle>();
            ob.shape = UnityEngine.AI.NavMeshObstacleShape.Box;
            var inv = d.transform.lossyScale;
            ob.center = d.transform.InverseTransformPoint(b.center);
            ob.size = new Vector3(b.size.x / Mathf.Max(0.01f, inv.x), b.size.y / Mathf.Max(0.01f, inv.y), b.size.z / Mathf.Max(0.01f, inv.z)) * 0.8f;
            ob.carving = true; ob.carveOnlyStationary = true;
        }

        /// <summary>Clutter in chambers: barrels, pots, columns, banners, bones (seeded). Solid since 2026-11-17 (the user:
        /// "I can walk straight through the dungeon's decorations"): each carves its place out of the walking mesh
        /// (<see cref="Solidify"/>), and none stands where the floor is narrow, so no way is ever shut.</summary>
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
            used.Add(Layout.stairsUp); used.Add(Layout.stairsDown); used.Add(Layout.UpStand); used.Add(Layout.DownStand);
            var root = new GameObject("Decor").transform;
            root.SetParent(propsRoot, false);
            int woodNo = Mountain.SmashableWood.DecorKeys;   // (the old mine's woodwork is smashed for firewood, and stays so: 2026-11-18)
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
                    bool roomy = OpenAround(last) >= 7;   // (in a corridor's mouth it would shut the way: then nothing stands there)
                    if (styleDecor != null && styleDecor.Length > 0)
                    {
                        var pf = styleDecor[rng.Range(0, styleDecor.Length)];
                        float yaw = rng.Range(0f, 360f), sc = styleDecorScale * rng.Range(0.85f, 1.15f);
                        int no = woodNo++;
                        bool smashable = dungeonId == "mine" && pf != null && Mountain.SmashableWood.YieldOf(pf.name) > 0;
                        if (pf != null && roomy && !(smashable && Mountain.SmashableWood.WasSmashed(CurrentFloor, no)))
                        {
                            var d = Instantiate(pf, pos, Quaternion.Euler(0f, yaw, 0f), root);
                            d.transform.localScale *= sc;
                            foreach (var col in d.GetComponentsInChildren<Collider>()) Destroy(col);
                            Solidify(d);
                            if (smashable) Mountain.SmashableWood.Make(d, CurrentFloor, no);
                        }
                        continue;
                    }
                    float kyaw = rng.Range(0f, 360f);
                    if (!roomy) continue;
                    var kd = KitProps.Spawn(kind, root, pos, kyaw, kind == "Column" ? 1.2f : 1f);
                    if (kd != null && kind != "Banner") Solidify(kd);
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

        /// <summary>A stairway set into the wall cell <paramref name="niche"/>, opening onto <paramref name="landing"/>: the model
        /// fills the cell (scaled to this floor's walls, its "DG_Main" faces in the dungeon's own wall material); the click
        /// target <paramref name="root"/> moves into the arch's mouth. False if the model is missing (loose stairs then).</summary>
        bool InNiche(Transform root, Vector2Int niche, Vector2Int landing, string model)
        {
            var prefab = Resources.Load<GameObject>("Stairways/" + model);
            if (prefab == null) { Debug.LogWarning("[Dungeon] missing stairway " + model); return false; }
            Vector3 at = Layout.CellToWorld(niche), dir = Layout.CellToWorld(landing) - at; dir.y = 0f; dir.Normalize();
            var face = Quaternion.LookRotation(dir);
            root.SetPositionAndRotation(at + dir * (Layout.cellSize * 0.5f + 0.2f), face);
            var go = Instantiate(prefab, root);
            go.name = model;
            go.transform.SetPositionAndRotation(at, face);
            go.transform.localScale = new Vector3(1f, NicheScale, 1f);   // authored for a 3 m wall: lower walls squeeze it, a hair under the wall top
            if (FloorWallHeight > NicheHeight + 0.05f)
            {
                // taller walls (the canyon's 5 m) keep the stairway at its own size: rock fills the wall above it
                float top = FloorWallHeight - 0.03f;
                var fill = PropFactory.Primitive(PrimitiveType.Cube, "Wall Above", go.transform, Vector3.zero, Vector3.one, Color.gray);
                fill.transform.SetPositionAndRotation(at + Vector3.up * ((NicheHeight + top) * 0.5f), face);
                fill.transform.localScale = new Vector3(Layout.cellSize, top - NicheHeight, Layout.cellSize);   // the model's scale is 1 here
                var fr = fill.GetComponent<Renderer>(); fr.SetPropertyBlock(null); if (config.wallMaterial != null) fr.sharedMaterial = config.wallMaterial;
            }
            // it fades like the wall it's set into when it hides the hero: a Wall-layer box over the cell (added after
            // the NavMesh bake, so walking is unchanged) and the whole stairway as one fade group
            go.layer = Layers.Wall;
            var box = go.AddComponent<BoxCollider>();
            float localTop = FloorWallHeight / NicheScale;
            box.size = new Vector3(Layout.cellSize, localTop, Layout.cellSize * 0.9f); box.center = new Vector3(0f, localTop * 0.5f, 0f);
            go.AddComponent<OcclusionGroup>();
            foreach (var r in go.GetComponentsInChildren<Renderer>())
            {
                var mats = r.sharedMaterials;
                for (int i = 0; i < mats.Length; i++) if (mats[i] != null && mats[i].name.StartsWith("DG_Main") && config.wallMaterial != null) mats[i] = config.wallMaterial;
                r.sharedMaterials = mats;
            }
            return true;
        }

        /// <summary>The stairway models' own height (Blender/tools/stairways.py).</summary>
        const float NicheHeight = 3f;
        /// <summary>Their height scale on this floor: squeezed under a lower wall, their own size under a taller one.</summary>
        float NicheScale => Mathf.Min(FloorWallHeight - 0.03f, NicheHeight) / NicheHeight;

        /// <summary>A point in a niche's own frame: x across (+ = its left as you face it), y up (authored for a 3 m wall), z toward the room.</summary>
        Vector3 NichePoint(Vector2Int niche, Vector2Int landing, float x, float y, float z)
        {
            Vector3 at = Layout.CellToWorld(niche), dir = Layout.CellToWorld(landing) - at; dir.y = 0f; dir.Normalize();
            return at + Quaternion.LookRotation(dir) * new Vector3(x, y * NicheScale, z);
        }

        /// <summary>The crackle of a stairway's torch (heard when you come near).</summary>
        static void TorchSound(Transform parent, Vector3 at)
        {
            var go = new GameObject("Torch Sound"); go.transform.SetParent(parent, false); go.transform.position = at;
            Audio.FireSound.Add(go, Audio.FireSound.Size.Torch);
        }

        /// <summary>The hold's barred gate (the galleon's models): timber uprights shod with iron every half metre, a
        /// cross-beam over them and a brass padlock. False when the models are missing.</summary>
        static bool HoldGate(Transform root, float span)
        {
            if (!World.PropModels.Has("Galleon/GL_GateBar") || !World.PropModels.Has("Galleon/GL_GateBeam") || !World.PropModels.Has("Galleon/GL_Padlock")) return false;
            for (int i = 0; i < Mathf.CeilToInt(span / 0.5f); i++)
                World.PropModels.Local("Galleon/GL_GateBar", root, new Vector3(-span / 2f + 0.25f + i * 0.5f, 0f, 0f), Quaternion.Euler(0f, i * 7f, 0f));
            World.PropModels.Local("Galleon/GL_GateBeam", root, new Vector3(0f, 2.25f, 0f), Quaternion.identity, new Vector3(span, 1f, 1f));
            World.PropModels.Local("Galleon/GL_Padlock", root, new Vector3(0f, 1.1f, 0.14f), Quaternion.identity);
            return true;
        }

        /// <summary>Planks nailed across a stairway's mouth (the hold's last deck: the way down is shut).</summary>
        static void NailShut(Transform root)
        {
            for (int i = 0; i < 4; i++)
            {
                var tilt = Quaternion.Euler(0f, 0f, (i % 2 == 0 ? 1f : -1f) * (6f + i * 2f));
                var at = new Vector3(0f, 0.45f + i * 0.5f, -0.25f);
                // the galleon's own deck plank (Blender), laid across: its length along x, its face toward the room
                if (World.PropModels.Local("Galleon/GL_FrightPlank", root, at, tilt * Quaternion.LookRotation(Vector3.right, Vector3.back), new Vector3(0.44f, 1.2f, 0.9f)) != null) continue;
                var p = PropFactory.Primitive(PrimitiveType.Cube, "Plank", root, at, new Vector3(1.7f, 0.2f, 0.06f), new Color(0.33f, 0.25f, 0.17f));
                p.transform.localRotation = tilt;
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
    }
}
